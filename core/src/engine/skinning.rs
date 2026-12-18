//! UnityEngine.SkinnedMeshRenderer with CPU skinning.
//!
//! Unity skins `sharedMesh` with `bones[i].localToWorldMatrix * sharedMesh.bindposes[i]` and draws the result
//! in world space (the renderer's own Transform only matters when there are no bones). Here the skinning runs
//! once per rendered frame, only for renderers whose bounds touch a camera's frustum (or every frame with
//! `update_when_offscreen`, which in Unity means "recompute bounds every frame"; we skin lazily either way,
//! since nothing reads the skinned vertices except the draw). Inputs are kept as SoA arrays, one-bone vertices
//! are split from blended ones, and the result goes to the host with `mesh_update` (vertex data only).
//!
//! Bone weights: up to 4 per vertex like Unity's BoneWeight; `set_quality_skin_weights(n)` is
//! QualitySettings.skinWeights (1, 2 or 4; the game's quality levels use 2 for Very Low..High and 4 for Very
//! High/Ultra). The strongest n are kept and renormalised.
//! Blend shapes (Mesh.blendShapes, SetBlendShapeWeight): one frame per shape at weight 100 is supported (no mesh
//! in the game or in Stuff/*.glb has any, so this path is only unit-tested).

use super::gc::Gc;
use super::host::{self, Cmds, Vertex};
use super::render::{Blend, Camera, Material, Mesh};
use super::scene::{Base, Component, GameObject, Transform};
use glam::{Mat4, Vec3, Vec4};
use std::cell::Cell;

/// UnityEngine.BoneWeight.
#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct BoneWeight {
    pub weight0: f32,
    pub weight1: f32,
    pub weight2: f32,
    pub weight3: f32,
    pub bone_index0: i32,
    pub bone_index1: i32,
    pub bone_index2: i32,
    pub bone_index3: i32,
}

impl BoneWeight {
    pub fn weights(&self) -> [f32; 4] { [self.weight0, self.weight1, self.weight2, self.weight3] }
    pub fn indices(&self) -> [i32; 4] { [self.bone_index0, self.bone_index1, self.bone_index2, self.bone_index3] }
    pub fn from_arrays(i: [i32; 4], w: [f32; 4]) -> Self {
        BoneWeight { weight0: w[0], weight1: w[1], weight2: w[2], weight3: w[3], bone_index0: i[0], bone_index1: i[1], bone_index2: i[2], bone_index3: i[3] }
    }
}

/// One blend shape (Mesh.AddBlendShapeFrame with a single frame; weight in Unity's 0..100 units).
#[derive(Clone, Debug, Default)]
pub struct BlendShape {
    pub name: String,
    pub frame_weight: f32,
    pub delta_vertices: Vec<Vec3>,
    pub delta_normals: Vec<Vec3>,
}

thread_local! {
    static SKIN_WEIGHTS: Cell<u32> = const { Cell::new(4) };
    static STATS: Cell<(u32, u32)> = const { Cell::new((0, 0)) };
}
/// QualitySettings.skinWeights (1, 2 or 4).
pub fn set_quality_skin_weights(n: u32) { SKIN_WEIGHTS.with(|c| c.set(n.clamp(1, 4))) }
pub fn quality_skin_weights() -> u32 { SKIN_WEIGHTS.with(|c| c.get()) }
/// (renderers skinned, vertices skinned) in the last rendered frame.
pub fn last_frame_stats() -> (u32, u32) { STATS.with(|c| c.get()) }

/// 3x4 affine matrix, rows (the layout the host draw command also uses).
#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct M34(pub [f32; 12]);

impl M34 {
    pub fn from_mat4(m: &Mat4) -> M34 {
        let c = m.to_cols_array();
        M34([c[0], c[4], c[8], c[12], c[1], c[5], c[9], c[13], c[2], c[6], c[10], c[14]])
    }
    #[inline(always)]
    pub fn point(&self, x: f32, y: f32, z: f32) -> [f32; 3] {
        let m = &self.0;
        [m[0] * x + m[1] * y + m[2] * z + m[3], m[4] * x + m[5] * y + m[6] * z + m[7], m[8] * x + m[9] * y + m[10] * z + m[11]]
    }
    #[inline(always)]
    pub fn vector(&self, x: f32, y: f32, z: f32) -> [f32; 3] {
        let m = &self.0;
        [m[0] * x + m[1] * y + m[2] * z, m[4] * x + m[5] * y + m[6] * z, m[8] * x + m[9] * y + m[10] * z]
    }
}

/// Precomputed, mesh-derived data (rebuilt when the shared mesh or the quality setting changes).
#[derive(Default)]
pub struct SkinCache {
    key: (usize, usize, usize, usize, u32),
    pub px: Vec<f32>,
    pub py: Vec<f32>,
    pub pz: Vec<f32>,
    pub nx: Vec<f32>,
    pub ny: Vec<f32>,
    pub nz: Vec<f32>,
    /// Vertices with one influence: vertex, bone.
    pub one_v: Vec<u32>,
    pub one_b: Vec<u16>,
    /// Vertices with 2..4 influences (weights renormalised, unused slots weight 0 / bone 0).
    pub multi_v: Vec<u32>,
    pub multi_b: Vec<[u16; 4]>,
    pub multi_w: Vec<[f32; 4]>,
    /// Vertices whose weights are all 0 (Unity leaves them at the origin of the skin space).
    pub zero_v: Vec<u32>,
    /// Per bone: AABB of the vertices it influences, in that bone's bind space; None = no vertex.
    pub bone_boxes: Vec<Option<(Vec3, Vec3)>>,
    /// Output vertices (uv/color filled once, pos/normal written each skinned frame).
    pub out: Vec<Vertex>,
    pub palette: Vec<M34>,
    host_ids: Vec<u32>,
    last_frame: u64,
    /// World AABB of the last skinned (or bounds-only) evaluation.
    pub world_min: Vec3,
    pub world_max: Vec3,
}

impl Drop for SkinCache {
    fn drop(&mut self) { for id in self.host_ids.drain(..) { host::mesh_free(id) } }
}

impl SkinCache {
    /// Builds the SoA inputs and influence groups from a mesh.
    pub fn build(&mut self, mesh: &Mesh, max_w: u32) {
        for id in self.host_ids.drain(..) { host::mesh_free(id) }
        let n = mesh.vertices.len();
        self.key = (mesh as *const Mesh as usize, n, mesh.bone_weights.len(), mesh.bindposes.len(), max_w);
        self.px = mesh.vertices.iter().map(|v| v.x).collect();
        self.py = mesh.vertices.iter().map(|v| v.y).collect();
        self.pz = mesh.vertices.iter().map(|v| v.z).collect();
        let nrm = |i: usize| mesh.normals.get(i).copied().unwrap_or(Vec3::Y);
        self.nx = (0..n).map(|i| nrm(i).x).collect();
        self.ny = (0..n).map(|i| nrm(i).y).collect();
        self.nz = (0..n).map(|i| nrm(i).z).collect();
        self.one_v.clear();
        self.one_b.clear();
        self.multi_v.clear();
        self.multi_b.clear();
        self.multi_w.clear();
        self.zero_v.clear();
        let nb = mesh.bindposes.len();
        let mut boxes: Vec<Option<(Vec3, Vec3)>> = vec![None; nb];
        for i in 0..n {
            let bw = mesh.bone_weights.get(i).copied().unwrap_or_default();
            let (b, w, k) = normalise_weights(&bw, max_w, nb);
            match k {
                0 => self.zero_v.push(i as u32),
                1 => { self.one_v.push(i as u32); self.one_b.push(b[0]); }
                _ => { self.multi_v.push(i as u32); self.multi_b.push(b); self.multi_w.push(w); }
            }
            for j in 0..k {
                let bi = b[j] as usize;
                let p = mesh.bindposes[bi].transform_point3(mesh.vertices[i]);
                boxes[bi] = Some(match boxes[bi] { Some((lo, hi)) => (lo.min(p), hi.max(p)), None => (p, p) });
            }
        }
        self.bone_boxes = boxes;
        self.out = (0..n)
            .map(|i| Vertex {
                pos: mesh.vertices[i].to_array(),
                normal: nrm(i).to_array(),
                uv: mesh.uv.get(i).copied().unwrap_or([0.0, 0.0]),
                color: mesh.colors.get(i).copied().unwrap_or(Vec4::ONE).to_array(),
            })
            .collect();
        self.last_frame = u64::MAX;
    }

    fn matches(&self, mesh: &Mesh, max_w: u32) -> bool {
        self.key == (mesh as *const Mesh as usize, mesh.vertices.len(), mesh.bone_weights.len(), mesh.bindposes.len(), max_w)
    }

    /// Skins every vertex with `palette` (bone matrices already multiplied by their bindposes and by the
    /// inverse of the output space). Writes `out[..].pos/normal`.
    pub fn skin(&mut self, shapes: Option<(&[BlendShape], &[f32])>) {
        let pal = &self.palette;
        let out = &mut self.out;
        // Blend shapes first (in mesh space), into scratch copies only when some weight is non-zero.
        let mut tmp: Option<(Vec<f32>, Vec<f32>, Vec<f32>, Vec<f32>, Vec<f32>, Vec<f32>)> = None;
        if let Some((sh, wts)) = shapes {
            for (s, &w) in sh.iter().zip(wts) {
                if w == 0.0 { continue; }
                let t = tmp.get_or_insert_with(|| (self.px.clone(), self.py.clone(), self.pz.clone(), self.nx.clone(), self.ny.clone(), self.nz.clone()));
                let f = w / if s.frame_weight != 0.0 { s.frame_weight } else { 100.0 };
                for (i, d) in s.delta_vertices.iter().enumerate().take(t.0.len()) { t.0[i] += d.x * f; t.1[i] += d.y * f; t.2[i] += d.z * f; }
                for (i, d) in s.delta_normals.iter().enumerate().take(t.3.len()) { t.3[i] += d.x * f; t.4[i] += d.y * f; t.5[i] += d.z * f; }
            }
        }
        let (px, py, pz, nx, ny, nz): (&[f32], &[f32], &[f32], &[f32], &[f32], &[f32]) = match &tmp {
            Some(t) => (&t.0, &t.1, &t.2, &t.3, &t.4, &t.5),
            None => (&self.px, &self.py, &self.pz, &self.nx, &self.ny, &self.nz),
        };
        for (k, &v) in self.one_v.iter().enumerate() {
            let m = &pal[self.one_b[k] as usize];
            let v = v as usize;
            let o = &mut out[v];
            o.pos = m.point(px[v], py[v], pz[v]);
            o.normal = norm3(m.vector(nx[v], ny[v], nz[v]));
        }
        for (k, &v) in self.multi_v.iter().enumerate() {
            let b = self.multi_b[k];
            let w = self.multi_w[k];
            let (a0, a1, a2, a3) = (&pal[b[0] as usize].0, &pal[b[1] as usize].0, &pal[b[2] as usize].0, &pal[b[3] as usize].0);
            let mut m = [0.0f32; 12];
            for j in 0..12 { m[j] = a0[j] * w[0] + a1[j] * w[1] + a2[j] * w[2] + a3[j] * w[3]; }
            let m = M34(m);
            let v = v as usize;
            let o = &mut out[v];
            o.pos = m.point(px[v], py[v], pz[v]);
            o.normal = norm3(m.vector(nx[v], ny[v], nz[v]));
        }
        for &v in &self.zero_v {
            let o = &mut out[v as usize];
            o.pos = [0.0; 3];
        }
    }
}

#[inline(always)]
fn norm3(v: [f32; 3]) -> [f32; 3] {
    let l = (v[0] * v[0] + v[1] * v[1] + v[2] * v[2]).sqrt();
    if l > 1e-20 { [v[0] / l, v[1] / l, v[2] / l] } else { v }
}

/// The strongest `max_w` influences with valid bones, renormalised. Returns (bones, weights, count).
pub fn normalise_weights(bw: &BoneWeight, max_w: u32, nbones: usize) -> ([u16; 4], [f32; 4], usize) {
    let mut inf: Vec<(i32, f32)> = bw
        .indices()
        .into_iter()
        .zip(bw.weights())
        .filter(|(i, w)| *w > 0.0 && *i >= 0 && (*i as usize) < nbones)
        .collect();
    // Stable sort by weight, highest first (Unity stores them sorted already).
    inf.sort_by(|a, b| b.1.partial_cmp(&a.1).unwrap_or(core::cmp::Ordering::Equal));
    inf.truncate(max_w as usize);
    let sum: f32 = inf.iter().map(|x| x.1).sum();
    let mut b = [0u16; 4];
    let mut w = [0.0f32; 4];
    for (j, (i, x)) in inf.iter().enumerate() {
        b[j] = *i as u16;
        w[j] = if sum > 0.0 { x / sum } else { 0.0 };
    }
    (b, w, inf.len())
}

/// UnityEngine.SkinnedMeshRenderer.
pub struct SkinnedMeshRenderer {
    pub base: Base,
    pub shared_mesh: Option<Gc<Mesh>>,
    pub materials: Vec<Gc<Material>>,
    /// Unity allows missing (null) bones; their vertices then use the renderer's transform.
    pub bones: Vec<Option<Gc<Transform>>>,
    pub root_bone: Option<Gc<Transform>>,
    pub update_when_offscreen: bool,
    /// m_AABB: bounds in the root bone's (or the renderer's) space, used for culling when not
    /// update_when_offscreen. None = computed from the bones.
    pub local_bounds: Option<(Vec3, Vec3)>,
    blend_shape_weights: Vec<f32>,
    pub cache: SkinCache,
}

impl Component for SkinnedMeshRenderer {
    crate::component_base!(SkinnedMeshRenderer, 0);
    fn clone_box(&self) -> Option<Box<dyn Component>> {
        let mut c = SkinnedMeshRenderer::new(self.shared_mesh.clone(), self.materials.clone());
        c.base.enabled = self.base.enabled;
        c.bones = self.bones.clone();
        c.root_bone = self.root_bone.clone();
        c.update_when_offscreen = self.update_when_offscreen;
        c.local_bounds = self.local_bounds;
        c.blend_shape_weights = self.blend_shape_weights.clone();
        Some(Box::new(c))
    }
    fn remap(&mut self, map: &super::scene::Remap) {
        for b in self.bones.iter_mut() { if let Some(t) = b { *t = map.transform(t); } }
        if let Some(t) = &self.root_bone { self.root_bone = Some(map.transform(t)); }
    }
}

impl SkinnedMeshRenderer {
    pub fn new(mesh: Option<Gc<Mesh>>, materials: Vec<Gc<Material>>) -> Self {
        SkinnedMeshRenderer {
            base: Base::default(),
            shared_mesh: mesh,
            materials,
            bones: Vec::new(),
            root_bone: None,
            update_when_offscreen: false,
            local_bounds: None,
            blend_shape_weights: Vec::new(),
            cache: SkinCache::default(),
        }
    }
    /// Unity's `.material`: a per-renderer copy of material 0 on first access.
    pub fn material(&mut self) -> Gc<Material> {
        let m = Material::instance_for(self as *const Self as *const u8 as usize, &self.materials[0]);
        self.materials[0] = m.clone();
        m
    }
    pub fn set_blend_shape_weight(&mut self, i: usize, w: f32) {
        if self.blend_shape_weights.len() <= i { self.blend_shape_weights.resize(i + 1, 0.0); }
        self.blend_shape_weights[i] = w;
    }
    pub fn get_blend_shape_weight(&self, i: usize) -> f32 { self.blend_shape_weights.get(i).copied().unwrap_or(0.0) }
    /// `renderer.sharedMaterial`.
    pub fn shared_material(&self) -> Option<Gc<Material>> { self.materials.first().cloned() }
    /// `smr.sharedMesh = m` (the skin cache rebuilds on the next frame).
    pub fn set_shared_mesh(&mut self, m: Option<Gc<Mesh>>) { self.shared_mesh = m; }

    /// The bone palette in world space (bone L2W * bindpose); missing bones use the renderer transform.
    pub fn world_palette(&self, mesh: &Mesh) -> Vec<Mat4> {
        let own = self.base.transform().local_to_world();
        (0..mesh.bindposes.len())
            .map(|i| {
                let b = self.bones.get(i).and_then(|b| b.as_ref()).map(|t| t.local_to_world()).unwrap_or(own);
                b * mesh.bindposes[i]
            })
            .collect()
    }

    /// Recomputes the world AABB (from per-bone boxes, or local_bounds on the root bone) and returns it.
    /// Rebuilds the cache if the mesh changed.
    pub fn update_bounds(&mut self) -> Option<(Vec3, Vec3)> {
        let mesh = self.shared_mesh.clone()?;
        let q = quality_skin_weights();
        if !self.cache.matches(&mesh, q) { self.cache.build(&mesh, q); }
        let skinned = !mesh.bindposes.is_empty() && !self.bones.is_empty();
        let (lo, hi) = if !skinned {
            let m = self.base.transform().local_to_world();
            aabb_transform(&m, mesh.bounds_min, mesh.bounds_max)
        } else if let (false, Some((c, e)), Some(rb)) = (self.update_when_offscreen, self.local_bounds, self.root_bone.as_ref()) {
            aabb_transform(&rb.local_to_world(), c - e, c + e)
        } else {
            let mut lo = Vec3::splat(f32::MAX);
            let mut hi = Vec3::splat(f32::MIN);
            let own = self.base.transform().local_to_world();
            for (i, bx) in self.cache.bone_boxes.iter().enumerate() {
                let Some((a, b)) = bx else { continue };
                let w = self.bones.get(i).and_then(|b| b.as_ref()).map(|t| t.local_to_world()).unwrap_or(own);
                let (l, h) = aabb_transform(&w, *a, *b);
                lo = lo.min(l);
                hi = hi.max(h);
            }
            if lo.x > hi.x { (Vec3::ZERO, Vec3::ZERO) } else { (lo, hi) }
        };
        self.cache.world_min = lo;
        self.cache.world_max = hi;
        Some((lo, hi))
    }

    /// Skins into world space now (once per frame; again only if `frame` changed).
    pub fn skin_now(&mut self, frame: u64) -> usize {
        let Some(mesh) = self.shared_mesh.clone() else { return 0 };
        let q = quality_skin_weights();
        if !self.cache.matches(&mesh, q) { self.cache.build(&mesh, q); }
        if self.cache.last_frame == frame { return 0; }
        self.cache.last_frame = frame;
        if mesh.bindposes.is_empty() || self.bones.is_empty() {
            // Not skinned (blend shapes only): mesh space, drawn with the renderer's transform.
            let pal = vec![M34::from_mat4(&Mat4::IDENTITY)];
            self.cache.palette = pal;
            let n = self.cache.out.len();
            self.cache.one_v = (0..n as u32).collect();
            self.cache.one_b = vec![0; n];
            self.cache.multi_v.clear();
            self.cache.multi_b.clear();
            self.cache.multi_w.clear();
            self.cache.zero_v.clear();
        } else {
            self.cache.palette = self.world_palette(&mesh).iter().map(M34::from_mat4).collect();
        }
        let shapes = if mesh.blend_shapes.is_empty() { None } else { Some((&mesh.blend_shapes[..], &self.blend_shape_weights[..])) };
        self.cache.skin(shapes);
        mesh.vertices.len()
    }

    /// The model matrix the skinned vertices are drawn with.
    fn draw_matrix(&self) -> Mat4 {
        match &self.shared_mesh {
            Some(m) if !m.bindposes.is_empty() && !self.bones.is_empty() => Mat4::IDENTITY,
            _ => self.base.transform().local_to_world(),
        }
    }

    /// Host mesh ids for each submesh, created on first use, vertices refreshed with mesh_update.
    fn upload(&mut self, fresh: bool) -> Vec<u32> {
        let Some(mesh) = self.shared_mesh.clone() else { return Vec::new() };
        if self.cache.host_ids.len() != mesh.submeshes.len() {
            for id in self.cache.host_ids.drain(..) { host::mesh_free(id) }
            for sm in &mesh.submeshes { self.cache.host_ids.push(host::mesh_create(&self.cache.out, sm)); }
        } else if fresh {
            for id in &self.cache.host_ids { host::mesh_update_verts(*id, &self.cache.out); }
        }
        self.cache.host_ids.clone()
    }

    /// Skinned world-space positions as of the last skin (for colliders / BakeMesh-like uses).
    pub fn skinned_positions(&self) -> Vec<Vec3> { self.cache.out.iter().map(|v| Vec3::from_array(v.pos)).collect() }
}

/// World AABB of a local box under `m`.
pub fn aabb_transform(m: &Mat4, lo: Vec3, hi: Vec3) -> (Vec3, Vec3) {
    let c = (lo + hi) * 0.5;
    let e = (hi - lo) * 0.5;
    let wc = m.transform_point3(c);
    let a = m.x_axis.truncate().abs() * e.x + m.y_axis.truncate().abs() * e.y + m.z_axis.truncate().abs() * e.z;
    (wc - a, wc + a)
}

/// True when an AABB is (possibly) inside the clip volume of `vp`.
pub fn aabb_in_frustum(vp: &Mat4, lo: Vec3, hi: Vec3) -> bool {
    let mut out = [0u32; 6];
    for i in 0..8 {
        let p = Vec3::new(if i & 1 != 0 { hi.x } else { lo.x }, if i & 2 != 0 { hi.y } else { lo.y }, if i & 4 != 0 { hi.z } else { lo.z });
        let c = *vp * p.extend(1.0);
        if c.x < -c.w { out[0] += 1 }
        if c.x > c.w { out[1] += 1 }
        if c.y < -c.w { out[2] += 1 }
        if c.y > c.w { out[3] += 1 }
        if c.z < -c.w { out[4] += 1 }
        if c.z > c.w { out[5] += 1 }
    }
    !out.iter().any(|&n| n == 8)
}

/// A skinned renderer's draws for one camera.
pub struct SkinnedDraw {
    pub r: Gc<SkinnedMeshRenderer>,
    pub ids: Vec<u32>,
    pub model: Mat4,
}

/// Called by render_frame once per frame: skins every enabled SkinnedMeshRenderer that some camera sees.
/// `views` = (view-projection, culling mask) of each camera that will draw.
pub fn prepare_frame(views: &[(Mat4, u32)]) -> Vec<SkinnedDraw> {
    let frame = super::time::frame_count();
    let mut out = Vec::new();
    let (mut nr, mut nv) = (0u32, 0u32);
    for r in super::scene::find_objects_of_type::<SkinnedMeshRenderer>() {
        if !r.base.enabled { continue; }
        let rm = r.m();
        let go: Gc<GameObject> = rm.base.game_object();
        let bit = 1u32 << (go.layer as u32 & 31);
        let Some((lo, hi)) = rm.update_bounds() else { continue };
        let seen = views.iter().any(|(vp, mask)| mask & bit != 0 && aabb_in_frustum(vp, lo, hi));
        if !seen { continue; }
        let n = rm.skin_now(frame);
        if n > 0 { nr += 1; nv += n as u32; }
        let ids = rm.upload(n > 0);
        out.push(SkinnedDraw { model: rm.draw_matrix(), r: r.clone(), ids });
    }
    STATS.with(|c| c.set((nr, nv)));
    out
}

/// Draws the prepared skinned renderers for one camera: opaque now, transparent ones returned with their
/// squared camera distance for the caller's back-to-front pass.
/// `lights(cmds, world_min, world_max, layer)` runs before a renderer's opaque draws (render.rs per-renderer
/// light selection).
pub fn draw_for_camera(cmds: &mut Cmds, list: &[SkinnedDraw], cam: &Camera, vp: &Mat4, cp: Vec3, model_rows: fn(&Mat4) -> [f32; 12],
                       lights: &mut dyn FnMut(&mut Cmds, Vec3, Vec3, i32)) -> Vec<(Vec3, usize, usize)> {
    let mut transparent = Vec::new();
    for (k, d) in list.iter().enumerate() {
        let go = d.r.base.game_object();
        if (1u32 << (go.layer as u32 & 31)) & cam.culling_mask == 0 { continue; }
        if !aabb_in_frustum(vp, d.r.cache.world_min, d.r.cache.world_max) { continue; }
        let mut lit = false;
        for (i, mat) in d.r.materials.iter().enumerate() {
            if mat.blend != Blend::Opaque {
                // World centre: the caller sorts it together with the camera's other transparent renderers.
                let c = (d.r.cache.world_min + d.r.cache.world_max) * 0.5;
                let _ = cp;
                transparent.push((c, k, i));
                continue;
            }
            if !lit { lights(cmds, d.r.cache.world_min, d.r.cache.world_max, go.layer); lit = true; }
            draw_one(cmds, d, i, model_rows);
        }
    }
    transparent
}

pub fn draw_one(cmds: &mut Cmds, d: &SkinnedDraw, i: usize, model_rows: fn(&Mat4) -> [f32; 12]) {
    let mat = &d.r.materials[i];
    let sub = i.min(d.ids.len().saturating_sub(1));
    let Some(&id) = d.ids.get(sub) else { return };
    // (Renderer.SetPropertyBlock applies here too.)
    super::render::draw_material(cmds, id, mat, d.r.addr(), &model_rows(&d.model));
}
