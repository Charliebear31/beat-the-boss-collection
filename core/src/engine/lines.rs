//! UnityEngine.LineRenderer (5 in the export: Wand of Kinesis, Grappling Plunger, TestRoom, ToiletRealm x2;
//! scripts: Wand, GrapplingPlunger, SwirlyD). All of them use: world space, no loop, alignment View,
//! texture mode Stretch, 0 corner / 0 cap vertices, a width curve, a colour gradient. That is what this
//! implements: a camera-facing ribbon built on the CPU each frame into reused buffers (`host::mesh_update`).
//! (MyLineRenderer is a game script that builds its own mesh; it is ported with the scripts.)
//! TrailRenderer (Unity 4: time, startWidth, endWidth, 5 colours, minVertexDistance, autodestruct; BTB1's
//! MacheteWithTrailPrefab) is here too: points dropped where the object moves, aged out after `time`.

use super::curves::{AnimationCurve, Gradient, Keyframe};
use super::gc::{Gc, WeakGc};
use super::host::{self, Cmds, Vertex};
use super::particles::{DynMeshes, ViewCtx};
use super::render::{Blend, Material};
use super::scene::{Base, Component};
use super::uyaml::Node;
use glam::{Vec3, Vec4};
use std::cell::RefCell;

/// LineAlignment.
#[derive(Clone, Copy, Debug, PartialEq, Eq, Default)]
pub enum LineAlignment {
    #[default]
    View = 0,
    TransformZ = 1,
}

pub struct LineRenderer {
    pub base: Base,
    positions: Vec<Vec3>,
    pub use_world_space: bool,
    pub loop_: bool,
    pub width_curve: AnimationCurve,
    pub width_multiplier: f32,
    pub color_gradient: Gradient,
    pub alignment: LineAlignment,
    /// 0 Stretch, 1 Tile, 2 DistributePerSegment, 3 RepeatPerSegment.
    pub texture_mode: i32,
    pub material: Option<Gc<Material>>,
    pub force_rendering_off: bool,
    /// Unity 4 LineRenderer: interpolate width / colour / texture u by vertex index, not by length.
    pub vertex_index_t: bool,
    verts: Vec<Vertex>,
    idx: Vec<u32>,
    host_meshes: DynMeshes,
}

/// A two-key linear gradient (Unity 4 start / end colours).
fn two_key_gradient(a: Vec4, b: Vec4) -> Gradient {
    Gradient::new(vec![(0.0, [a.x, a.y, a.z]), (1.0, [b.x, b.y, b.z])], vec![(0.0, a.w), (1.0, b.w)])
}

thread_local! {
    static LINES: RefCell<Vec<WeakGc<LineRenderer>>> = const { RefCell::new(Vec::new()) };
}

impl Default for LineRenderer {
    fn default() -> Self {
        LineRenderer {
            base: Base::default(),
            positions: vec![Vec3::ZERO, Vec3::Z],
            use_world_space: true,
            loop_: false,
            width_curve: AnimationCurve::constant(0.0, 1.0, 1.0),
            width_multiplier: 1.0,
            color_gradient: Gradient::default(),
            alignment: LineAlignment::View,
            texture_mode: 0,
            material: None,
            force_rendering_off: false,
            vertex_index_t: false,
            verts: Vec::new(),
            idx: Vec::new(),
            host_meshes: DynMeshes::default(),
        }
    }
}

impl Clone for LineRenderer {
    fn clone(&self) -> Self {
        LineRenderer {
            base: Base { enabled: self.base.enabled, ..Base::default() },
            positions: self.positions.clone(),
            use_world_space: self.use_world_space,
            loop_: self.loop_,
            width_curve: self.width_curve.clone(),
            width_multiplier: self.width_multiplier,
            color_gradient: self.color_gradient.clone(),
            alignment: self.alignment,
            texture_mode: self.texture_mode,
            material: self.material.clone(),
            force_rendering_off: self.force_rendering_off,
            vertex_index_t: self.vertex_index_t,
            ..Default::default()
        }
    }
}

impl Component for LineRenderer {
    crate::component_base!(LineRenderer, 0);
    fn awake(self: Gc<Self>) { LINES.with(|l| l.borrow_mut().push(self.downgrade())); }
    fn clone_box(&self) -> Option<Box<dyn Component>> { Some(Box::new(self.clone())) }
}

impl LineRenderer {
    pub fn position_count(&self) -> usize { self.positions.len() }
    /// `positionCount = n` (new points are zero, like Unity).
    pub fn set_position_count(&mut self, n: usize) { self.positions.resize(n, Vec3::ZERO) }
    pub fn set_position(&mut self, i: usize, p: Vec3) { if i < self.positions.len() { self.positions[i] = p } }
    pub fn get_position(&self, i: usize) -> Vec3 { self.positions.get(i).copied().unwrap_or(Vec3::ZERO) }
    /// `SetPositions(array)`: copies min(array.Length, positionCount) points.
    pub fn set_positions(&mut self, ps: &[Vec3]) {
        let n = ps.len().min(self.positions.len());
        self.positions[..n].copy_from_slice(&ps[..n]);
    }
    pub fn positions(&self) -> &[Vec3] { &self.positions }
    pub fn start_width(&self) -> f32 { self.width_curve.evaluate(0.0) * self.width_multiplier }
    pub fn end_width(&self) -> f32 { self.width_curve.evaluate(1.0) * self.width_multiplier }
    /// `startWidth = w`: Unity rewrites the width curve; here it becomes a line from start to end width.
    pub fn set_start_width(&mut self, w: f32) {
        let e = self.end_width();
        self.width_multiplier = 1.0;
        self.width_curve = AnimationCurve::linear(0.0, w, 1.0, e);
    }
    pub fn set_end_width(&mut self, w: f32) {
        let s = self.start_width();
        self.width_multiplier = 1.0;
        self.width_curve = AnimationCurve::linear(0.0, s, 1.0, w);
    }
    pub fn start_color(&self) -> Vec4 { self.color_gradient.evaluate(0.0) }
    pub fn end_color(&self) -> Vec4 { self.color_gradient.evaluate(1.0) }
    /// Unity 4 `SetColors(start, end)`: a linear blend from the first to the last vertex.
    pub fn set_colors(&mut self, start: Vec4, end: Vec4) { self.color_gradient = two_key_gradient(start, end); }
    /// `startColor = c` / `endColor = c`.
    pub fn set_start_color(&mut self, c: Vec4) { let e = self.end_color(); self.set_colors(c, e) }
    pub fn set_end_color(&mut self, c: Vec4) { let s = self.start_color(); self.set_colors(s, c) }
    /// Unity 4 `SetWidth(start, end)`.
    pub fn set_width(&mut self, start: f32, end: f32) {
        self.width_multiplier = 1.0;
        self.width_curve = AnimationCurve::linear(0.0, start, 1.0, end);
    }
    /// Unity 4 `SetVertexCount(n)` (= positionCount).
    pub fn set_vertex_count(&mut self, n: usize) { self.set_position_count(n) }

    /// From a `LineRenderer:` body; `material` is the resolved m_Materials[0]. Unity 4 bodies have
    /// `m_Parameters: {startWidth, endWidth, m_StartColor, m_EndColor}` (packed colours) instead of the
    /// width curve and colour gradient; those lines interpolate by vertex index.
    pub fn from_yaml(b: &Node, material: Option<Gc<Material>>) -> LineRenderer {
        let p = b.at("m_Parameters");
        let unity4 = p.has("startWidth") && !p.has("widthCurve");
        if unity4 {
            let mut l = LineRenderer {
                base: Base { enabled: b.at("m_Enabled").bool(), ..Base::default() },
                positions: b.at("m_Positions").list().iter().map(|n| Vec3::from_array(n.vec3())).collect(),
                use_world_space: b.at("m_UseWorldSpace").bool(),
                material,
                vertex_index_t: true,
                ..Default::default()
            };
            l.set_width(p.at("startWidth").f32(), p.at("endWidth").f32());
            l.set_colors(Vec4::from_array(p.at("m_StartColor").color()), Vec4::from_array(p.at("m_EndColor").color()));
            return l;
        }
        let mut wc = AnimationCurve::from_yaml(p.at("widthCurve"));
        if wc.keys.is_empty() { wc = AnimationCurve::new(vec![Keyframe::new(0.0, 1.0)]); }
        LineRenderer {
            base: Base { enabled: b.at("m_Enabled").bool(), ..Base::default() },
            positions: b.at("m_Positions").list().iter().map(|n| Vec3::from_array(n.vec3())).collect(),
            use_world_space: b.at("m_UseWorldSpace").bool(),
            loop_: b.at("m_Loop").bool(),
            width_curve: wc,
            width_multiplier: p.at("widthMultiplier").f32_or(1.0),
            color_gradient: Gradient::from_yaml(p.at("colorGradient")),
            alignment: if p.at("alignment").i32() == 1 { LineAlignment::TransformZ } else { LineAlignment::View },
            texture_mode: p.at("textureMode").i32(),
            material,
            ..Default::default()
        }
    }

    /// Builds the ribbon (world space) into the reused buffers. Pure data apart from `l2w`.
    pub fn build(&mut self, l2w: Option<glam::Mat4>, fwd: Vec3, cam_pos: Vec3) -> Option<Vec3> {
        self.verts.clear();
        self.idx.clear();
        let mut pts: Vec<Vec3> = match l2w {
            Some(m) if !self.use_world_space => self.positions.iter().map(|p| m.transform_point3(*p)).collect(),
            _ => self.positions.clone(),
        };
        if self.loop_ && pts.len() > 2 { pts.push(pts[0]); }
        let n = pts.len();
        if n < 2 { return None; }
        let seg: Vec<f32> = (1..n).map(|i| (pts[i] - pts[i - 1]).length()).collect();
        let total: f32 = seg.iter().sum::<f32>().max(1e-6);
        let mut run = 0.0;
        let mut center = Vec3::ZERO;
        for i in 0..n {
            if i > 0 { run += seg[i - 1]; }
            // Unity 4: width, colour and the stretched texture go by vertex index; later Unity by length.
            let t = if self.vertex_index_t { i as f32 / (n - 1) as f32 } else { run / total };
            let d_prev = if i > 0 { (pts[i] - pts[i - 1]).normalize_or_zero() } else { Vec3::ZERO };
            let d_next = if i + 1 < n { (pts[i + 1] - pts[i]).normalize_or_zero() } else { Vec3::ZERO };
            let dir = (d_prev + d_next).normalize_or_zero();
            let normal = match self.alignment {
                LineAlignment::View => (cam_pos - pts[i]).normalize_or_zero(),
                LineAlignment::TransformZ => fwd,
            };
            let side = dir.cross(normal).normalize_or_zero();
            let w = self.width_curve.evaluate(t) * self.width_multiplier * 0.5;
            let c = self.color_gradient.evaluate(t);
            let u = match self.texture_mode {
                1 => run,
                2 | 3 => i as f32,
                _ => t,
            };
            self.verts.push(Vertex { pos: (pts[i] - side * w).to_array(), normal: normal.to_array(), uv: [u, 0.0], color: c.to_array() });
            self.verts.push(Vertex { pos: (pts[i] + side * w).to_array(), normal: normal.to_array(), uv: [u, 1.0], color: c.to_array() });
            center += pts[i];
        }
        for k in 0..(n as u32 - 1) {
            let a = k * 2;
            self.idx.extend_from_slice(&[a, a + 1, a + 3, a, a + 3, a + 2]);
        }
        Some(center / n as f32)
    }
}

// ---------------------------------------------------------------- TrailRenderer

thread_local! {
    static TRAILS: RefCell<Vec<WeakGc<TrailRenderer>>> = const { RefCell::new(Vec::new()) };
}

/// UnityEngine.TrailRenderer (Unity 4.0).
pub struct TrailRenderer {
    pub base: Base,
    /// Seconds a point lives.
    pub time: f32,
    pub start_width: f32,
    pub end_width: f32,
    /// Colours from the head (0) to the end of the trail (4), over a point's age.
    pub colors: [Vec4; 5],
    pub min_vertex_distance: f32,
    pub autodestruct: bool,
    pub materials: Vec<Gc<Material>>,
    /// (world position, Time.time it was dropped), oldest first.
    points: Vec<(Vec3, f32)>,
    /// Time.time the object last moved far enough to drop a point.
    last_move: Option<f32>,
    /// Where the last point was dropped.
    last_drop: Option<Vec3>,
    verts: Vec<Vertex>,
    idx: Vec<u32>,
    host_meshes: DynMeshes,
}

impl Default for TrailRenderer {
    fn default() -> Self {
        TrailRenderer {
            base: Base::default(),
            time: 5.0,
            start_width: 1.0,
            end_width: 1.0,
            colors: [Vec4::ONE; 5],
            min_vertex_distance: 0.1,
            autodestruct: false,
            materials: Vec::new(),
            points: Vec::new(),
            last_move: None,
            last_drop: None,
            verts: Vec::new(),
            idx: Vec::new(),
            host_meshes: DynMeshes::default(),
        }
    }
}

impl Clone for TrailRenderer {
    fn clone(&self) -> Self {
        TrailRenderer {
            base: Base { enabled: self.base.enabled, ..Base::default() },
            time: self.time,
            start_width: self.start_width,
            end_width: self.end_width,
            colors: self.colors,
            min_vertex_distance: self.min_vertex_distance,
            autodestruct: self.autodestruct,
            materials: self.materials.clone(),
            ..Default::default()
        }
    }
}

impl Component for TrailRenderer {
    crate::component_base!(TrailRenderer, 0);
    fn awake(self: Gc<Self>) { TRAILS.with(|l| l.borrow_mut().push(self.downgrade())); }
    fn clone_box(&self) -> Option<Box<dyn Component>> { Some(Box::new(self.clone())) }
}

impl super::assets::LoadFields for TrailRenderer {
    fn load_fields(self: &Gc<Self>, f: &super::assets::Value, cx: &super::assets::LoadCtx) {
        let mats = cx.materials(f.get("m_Materials"));
        let s = self.m();
        s.materials = mats;
        s.time = f.get("m_Time").f32();
        s.start_width = f.get("m_StartWidth").f32();
        s.end_width = f.get("m_EndWidth").f32();
        let cols = f.get("m_Colors");
        for i in 0..5 {
            let c = cols.get(&format!("m_Color[{i}]"));
            if c.has("rgba") {
                let b = c.get("rgba").i64() as u32;
                s.colors[i] = Vec4::new((b & 255) as f32 / 255.0, (b >> 8 & 255) as f32 / 255.0, (b >> 16 & 255) as f32 / 255.0, (b >> 24 & 255) as f32 / 255.0);
            } else if !c.is_null() {
                s.colors[i] = c.color();
            }
        }
        s.min_vertex_distance = f.get("m_MinVertexDistance").f32();
        s.autodestruct = f.get("m_Autodestruct").bool();
    }
}

impl TrailRenderer {
    /// Colour at age fraction `t` (0 = head, 1 = end): linear between the 5 colours.
    pub fn color_at(&self, t: f32) -> Vec4 {
        let x = t.clamp(0.0, 1.0) * 4.0;
        let i = (x.floor() as usize).min(3);
        self.colors[i].lerp(self.colors[i + 1], x - i as f32)
    }
    pub fn width_at(&self, t: f32) -> f32 { self.start_width + (self.end_width - self.start_width) * t.clamp(0.0, 1.0) }
    /// Number of dropped points (without the moving head).
    pub fn point_count(&self) -> usize { self.points.len() }

    /// One frame: drops a point where the object is when it moved more than minVertexDistance from the last
    /// one, removes points older than `time`. Returns true when autodestruct asks for the object to go (it
    /// has not moved for `time` seconds and the trail is empty).
    pub fn update(&mut self, pos: Vec3, now: f32) -> bool {
        let life = self.time;
        self.points.retain(|p| now - p.1 < life);
        let moved = self.last_drop.map(|l| (pos - l).length() > self.min_vertex_distance).unwrap_or(true);
        if moved {
            self.points.push((pos, now));
            self.last_drop = Some(pos);
            self.last_move = Some(now);
        }
        // PORT: Unity 4's autodestruct ("destroyed when idle for Time seconds") is checked here per frame.
        self.autodestruct && self.points.is_empty() && self.last_move.map(|t| now - t >= life).unwrap_or(false)
    }

    /// The camera-facing ribbon from the object (head, age 0) back through the dropped points.
    pub fn build(&mut self, head: Vec3, now: f32, cam_pos: Vec3, ortho_fwd: Option<Vec3>) -> Option<Vec3> {
        self.verts.clear();
        self.idx.clear();
        let mut pts: Vec<(Vec3, f32)> = Vec::with_capacity(self.points.len() + 1);
        pts.push((head, 0.0));
        for p in self.points.iter().rev() {
            if (p.0 - pts.last().unwrap().0).length_squared() < 1e-12 { continue; }
            pts.push((p.0, (now - p.1).max(0.0)));
        }
        let n = pts.len();
        if n < 2 { return None; }
        let life = self.time.max(1e-6);
        let mut center = Vec3::ZERO;
        let total: f32 = (1..n).map(|i| (pts[i].0 - pts[i - 1].0).length()).sum::<f32>().max(1e-6);
        let mut run = 0.0;
        for i in 0..n {
            if i > 0 { run += (pts[i].0 - pts[i - 1].0).length(); }
            let d_prev = if i > 0 { (pts[i - 1].0 - pts[i].0).normalize_or_zero() } else { Vec3::ZERO };
            let d_next = if i + 1 < n { (pts[i].0 - pts[i + 1].0).normalize_or_zero() } else { Vec3::ZERO };
            let dir = (d_prev + d_next).normalize_or_zero();
            let normal = match ortho_fwd { Some(f) => -f, None => (cam_pos - pts[i].0).normalize_or_zero() };
            let side = dir.cross(normal).normalize_or_zero();
            let t = pts[i].1 / life;
            let w = self.width_at(t) * 0.5;
            let c = self.color_at(t);
            let u = run / total;
            self.verts.push(Vertex { pos: (pts[i].0 - side * w).to_array(), normal: normal.to_array(), uv: [u, 0.0], color: c.to_array() });
            self.verts.push(Vertex { pos: (pts[i].0 + side * w).to_array(), normal: normal.to_array(), uv: [u, 1.0], color: c.to_array() });
            center += pts[i].0;
        }
        for k in 0..(n as u32 - 1) {
            let a = k * 2;
            self.idx.extend_from_slice(&[a, a + 1, a + 3, a, a + 3, a + 2]);
        }
        Some(center / n as f32)
    }
}

pub fn trail_renderers() -> Vec<Gc<TrailRenderer>> {
    TRAILS.with(|s| {
        let mut v = s.borrow_mut();
        v.retain(|w| w.upgrade().map(|g| !g.base.destroyed).unwrap_or(false));
        v.iter().filter_map(|w| w.upgrade()).collect()
    })
}

/// Trail points for this frame (after LateUpdate, where Unity updates its trails).
pub fn update_trails() {
    let now = super::time::time();
    for t in trail_renderers() {
        if !t.base.enabled { continue; }
        let Some(go) = t.base.game_object.upgrade() else { continue };
        if !go.active_in_hierarchy() { continue; }
        if t.m().update(go.transform.position(), now) { super::scene::destroy(&go); }
    }
}

pub fn line_renderers() -> Vec<Gc<LineRenderer>> {
    LINES.with(|s| {
        let mut v = s.borrow_mut();
        v.retain(|w| w.upgrade().map(|g| !g.base.destroyed).unwrap_or(false));
        v.iter().filter_map(|w| w.upgrade()).collect()
    })
}

/// Draws the visible line renderers for one camera (transparent ones back to front).
pub fn render_camera(cmds: &mut Cmds, v: &ViewCtx) {
    let mut list: Vec<(f32, bool, u32, Gc<Material>)> = Vec::new();
    for l in line_renderers() {
        if !l.base.enabled || l.force_rendering_off { continue; }
        let Some(go) = l.base.game_object.upgrade() else { continue };
        if !go.active_in_hierarchy() { continue; }
        if (1u32 << (go.layer as u32 & 31)) & v.culling_mask == 0 { continue; }
        let Some(mat) = l.material.clone() else { continue };
        let t = go.transform.clone();
        let lm = l.m();
        let Some(c) = lm.build(Some(t.local_to_world()), t.forward(), v.pos) else { continue };
        let id = lm.host_meshes.upload(v.slot, &lm.verts, &lm.idx);
        list.push(((c - v.pos).length_squared(), mat.blend == Blend::Opaque, id, mat));
    }
    let now = super::time::time();
    for tr in trail_renderers() {
        if !tr.base.enabled || tr.materials.is_empty() { continue; }
        let Some(go) = tr.base.game_object.upgrade() else { continue };
        if !go.active_in_hierarchy() { continue; }
        if (1u32 << (go.layer as u32 & 31)) & v.culling_mask == 0 { continue; }
        let tm = tr.m();
        let Some(c) = tm.build(go.transform.position(), now, v.pos, None) else { continue };
        let id = tm.host_meshes.upload(v.slot, &tm.verts, &tm.idx);
        for mat in tm.materials.clone() {
            list.push(((c - v.pos).length_squared(), mat.blend == Blend::Opaque, id, mat));
        }
    }
    list.sort_by(|a, b| b.1.cmp(&a.1).then(b.0.partial_cmp(&a.0).unwrap_or(core::cmp::Ordering::Equal)));
    let m = [1.0, 0.0, 0.0, 0.0, 0.0, 1.0, 0.0, 0.0, 0.0, 0.0, 1.0, 0.0];
    for (_, _, id, mat) in list {
        let tex: Vec<u32> = mat.textures.iter().map(|t| t.as_ref().map(|t| t.m().gpu_id()).unwrap_or(0)).collect();
        // Lines are two-sided ribbons in Unity's default line materials.
        cmds.draw(id, mat.shader, mat.state() | host::STATE_CULL_NONE, &m, &mat.params, &tex);
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn ribbon_width_and_color_follow_length() {
        let mut l = LineRenderer::default();
        l.set_position_count(3);
        l.set_positions(&[Vec3::ZERO, Vec3::new(1.0, 0.0, 0.0), Vec3::new(4.0, 0.0, 0.0)]);
        l.width_curve = AnimationCurve::linear(0.0, 2.0, 1.0, 0.0);
        l.color_gradient = Gradient::new(vec![(0.0, [1.0, 0.0, 0.0]), (1.0, [0.0, 1.0, 0.0])], vec![(0.0, 1.0)]);
        let c = l.build(None, Vec3::Z, Vec3::new(0.0, 0.0, -10.0)).unwrap();
        assert!((c.x - 5.0 / 3.0).abs() < 1e-5);
        assert_eq!(l.verts.len(), 6);
        assert_eq!(l.idx.len(), 12);
        // At x=1 (t = 0.25) the half width is 0.75 along y (line on x, camera on -z).
        let y = l.verts[2].pos[1].abs();
        assert!((y - 0.75).abs() < 1e-4, "{y}");
        assert!((l.verts[2].color[0] - 0.75).abs() < 1e-4);
        // Wand: positionCount = 0 hides the line.
        l.set_position_count(0);
        assert!(l.build(None, Vec3::Z, Vec3::ZERO).is_none());
        // GrapplingPlunger: start = end = 0.125.
        l.set_start_width(0.125);
        l.set_end_width(0.125);
        assert!((l.start_width() - 0.125).abs() < 1e-6 && (l.end_width() - 0.125).abs() < 1e-6);
    }
}

#[cfg(test)]
mod trail_tests {
    use super::*;

    #[test]
    fn trail_drops_points_and_ages_them_out() {
        let mut t = TrailRenderer::default();
        t.time = 0.5;
        t.min_vertex_distance = 0.1;
        t.start_width = 0.5;
        t.end_width = 0.1;
        t.autodestruct = true;
        assert!(!t.update(Vec3::ZERO, 0.0));
        // Too close: no new point.
        t.update(Vec3::new(0.05, 0.0, 0.0), 0.1);
        assert_eq!(t.point_count(), 1);
        t.update(Vec3::new(1.0, 0.0, 0.0), 0.2);
        assert_eq!(t.point_count(), 2);
        assert!((t.width_at(0.5) - 0.3).abs() < 1e-6);
        // Ribbon: head + 2 points (the head equals the last point and is merged) -> 2 points = 4 vertices.
        let c = t.build(Vec3::new(1.0, 0.0, 0.0), 0.2, Vec3::new(0.0, 0.0, -10.0), None);
        assert!(c.is_some());
        assert_eq!(t.verts.len(), 4);
        // After `time` without moving, everything is gone and autodestruct fires.
        assert!(!t.update(Vec3::new(1.0, 0.0, 0.0), 0.6));
        assert!(t.update(Vec3::new(1.0, 0.0, 0.0), 0.8));
        assert_eq!(t.point_count(), 0);
    }

    #[test]
    fn unity4_line_renderer_widths_colours_by_vertex_index() {
        // BTB2 FruitNinjaPrefab's LineRenderer (Unity 4.5): 5 positions, 0.08 -> 0 wide, packed colours.
        let n = crate::engine::uyaml::parse_lines(&[
            "m_Enabled: 1",
            "m_Positions:",
            "- {x: 0, y: 0, z: 0}",
            "- {x: 0, y: 0, z: 1}",
            "- {x: 0, y: 0, z: 4}",
            "m_Parameters:",
            "  startWidth: 0.08",
            "  endWidth: 0",
            "  m_StartColor:",
            "    serializedVersion: 2",
            "    rgba: 4278222847",
            "  m_EndColor:",
            "    serializedVersion: 2",
            "    rgba: 4278255615",
            "m_UseWorldSpace: 1",
        ]);
        let mut l = LineRenderer::from_yaml(&n, None);
        assert_eq!(l.position_count(), 3);
        assert!((l.start_width() - 0.08).abs() < 1e-6 && l.end_width().abs() < 1e-6);
        let s = l.start_color();
        let e = l.end_color();
        // 0xFF007FFF -> (1, 127/255, 0, 1); 0xFFFFFFFF... 4278255615 = 0xFF00FFFF -> (1, 1, 0, 1).
        assert!((s.y - 127.0 / 255.0).abs() < 1e-5 && s.z == 0.0 && s.w == 1.0, "{s:?}");
        assert!((e.x - 1.0).abs() < 1e-6 && (e.y - 1.0).abs() < 1e-6 && e.z == 0.0, "{e:?}");
        // The middle vertex is at index 1 of 3 (t = 0.5), though only 1/4 of the length along.
        l.build(None, Vec3::Z, Vec3::new(10.0, 0.0, 1.0)).unwrap();
        let w_mid = (Vec3::from_array(l.verts[3].pos) - Vec3::from_array(l.verts[2].pos)).length();
        assert!((w_mid - 0.04).abs() < 1e-5, "{w_mid}");
        l.set_colors(Vec4::ONE, Vec4::ZERO);
        assert_eq!(l.end_color(), Vec4::ZERO);
        l.set_width(1.0, 2.0);
        assert!((l.end_width() - 2.0).abs() < 1e-6);
    }
}