//! Unity's abstract base classes as generic references, so game code can hold "a Renderer", "a Joint",
//! "a Behaviour", "a Graphic", "a Selectable" or "a TMP_Text" without knowing the concrete type:
//! `RendererRef`, `JointAny`, `TmpTextRef`, plus `ui::graphic::GraphicRef` / `ui::selectable::SelectableRef`
//! (the UI's own). Every one can be made from a `CompSlot` (what the generated code stores for such fields),
//! and `CompSlot` gets Behaviour-style helpers (`enabled`, `set_enabled`, `is_active_and_enabled`).

use super::gc::Gc;
use super::legacy_particles::ParticleRenderer as LegacyParticleRenderer;
use super::lines::LineRenderer;
use super::particles::ParticleSystemRenderer;
use super::physics::joints::{CharacterJoint, ConfigurableJoint, FixedJoint, HingeJoint, SpringJoint};
use super::physics::{Bounds, Collider, Rigidbody};
use super::render::{Material, MaterialPropertyBlock, MeshRenderer};
use super::scene::{self, Base, CompSlot, GameObject, Transform};
use super::skinning::{aabb_transform, SkinnedMeshRenderer};
use super::ui::font::FontAsset;
use super::ui::graphic::GraphicRef;
use super::ui::selectable::SelectableRef;
use super::ui::text::{TextAlignment, TextMeshPro, TextMeshProUgui};
use glam::{Vec3, Vec4};

// ---------------------------------------------------------------- Behaviour / Component on a slot

impl CompSlot {
    /// `behaviour.enabled` (renderers/colliders too: their `enabled` flag).
    pub fn enabled(&self) -> bool { self.c.base().enabled }
    /// `behaviour.enabled = v` (OnEnable/OnDisable like Unity).
    pub fn set_enabled(&self, v: bool) { scene::set_enabled(&self.c, v) }
    /// `behaviour.isActiveAndEnabled`.
    pub fn is_active_and_enabled(&self) -> bool {
        let b = self.c.base();
        b.enabled && !b.destroyed && b.game_object.upgrade().map(|g| g.active_in_hierarchy()).unwrap_or(false)
    }
    pub fn game_object(&self) -> Gc<GameObject> { self.c.base().game_object() }
    pub fn transform(&self) -> Gc<Transform> { self.c.base().transform() }
    pub fn base(&self) -> &Base { self.c.base() }
    /// `component == null` (destroyed counts as null).
    pub fn is_destroyed(&self) -> bool { self.c.base().destroyed }
    /// The concrete component, if it is a T.
    pub fn get<T: scene::Component>(&self) -> Option<Gc<T>> { Gc::<T>::from_any(&self.any) }
    pub fn renderer(&self) -> Option<RendererRef> { RendererRef::of_slot(self) }
    pub fn collider(&self) -> Option<Gc<Collider>> { self.get::<Collider>() }
    pub fn joint(&self) -> Option<JointAny> { JointAny::of_slot(self) }
    pub fn graphic(&self) -> Option<GraphicRef> { GraphicRef::of_slot(self) }
    pub fn selectable(&self) -> Option<SelectableRef> { SelectableRef::of_slot(self) }
    pub fn tmp_text(&self) -> Option<TmpTextRef> { TmpTextRef::of_slot(self) }
}

// ---------------------------------------------------------------- Renderer

/// UnityEngine.Renderer: MeshRenderer, SkinnedMeshRenderer, LineRenderer, ParticleSystemRenderer and the
/// Unity 4 legacy ParticleRenderer.
#[derive(Clone)]
pub enum RendererRef {
    Mesh(Gc<MeshRenderer>),
    Skinned(Gc<SkinnedMeshRenderer>),
    Line(Gc<LineRenderer>),
    Particle(Gc<ParticleSystemRenderer>),
    Legacy(Gc<LegacyParticleRenderer>),
}

macro_rules! each_r {
    ($s:expr, $r:ident => $e:expr) => {
        match $s {
            RendererRef::Mesh($r) => $e,
            RendererRef::Skinned($r) => $e,
            RendererRef::Line($r) => $e,
            RendererRef::Particle($r) => $e,
            RendererRef::Legacy($r) => $e,
        }
    };
}

impl RendererRef {
    pub fn of_slot(s: &CompSlot) -> Option<RendererRef> {
        if let Some(r) = Gc::<MeshRenderer>::from_any(&s.any) { return Some(RendererRef::Mesh(r)); }
        if let Some(r) = Gc::<SkinnedMeshRenderer>::from_any(&s.any) { return Some(RendererRef::Skinned(r)); }
        if let Some(r) = Gc::<LineRenderer>::from_any(&s.any) { return Some(RendererRef::Line(r)); }
        if let Some(r) = Gc::<ParticleSystemRenderer>::from_any(&s.any) { return Some(RendererRef::Particle(r)); }
        if let Some(r) = Gc::<LegacyParticleRenderer>::from_any(&s.any) { return Some(RendererRef::Legacy(r)); }
        None
    }
    /// `go.GetComponent<Renderer>()`.
    pub fn of(go: &GameObject) -> Option<RendererRef> {
        go.comps.iter().filter(|s| !s.c.base().destroyed).find_map(RendererRef::of_slot)
    }
    /// `go.GetComponentsInChildren<Renderer>(includeInactive)`.
    pub fn in_children(go: &GameObject, include_inactive: bool) -> Vec<RendererRef> {
        let mut out = Vec::new();
        fn walk(g: &GameObject, inc: bool, out: &mut Vec<RendererRef>) {
            if !inc && !g.active_in_hierarchy() { return; }
            out.extend(g.comps.iter().filter(|s| !s.c.base().destroyed).filter_map(RendererRef::of_slot));
            for c in &g.transform.children { walk(&c.game_object(), inc, out); }
        }
        walk(go, include_inactive, &mut out);
        out
    }
    pub fn base(&self) -> &Base { each_r!(self, r => &r.base) }
    pub fn game_object(&self) -> Gc<GameObject> { self.base().game_object() }
    pub fn addr(&self) -> usize { each_r!(self, r => r.addr()) }
    /// `renderer.enabled`.
    pub fn enabled(&self) -> bool { self.base().enabled }
    pub fn set_enabled(&self, v: bool) { each_r!(self, r => r.m().base.enabled = v) }
    /// `renderer.sharedMaterials`.
    pub fn shared_materials(&self) -> Vec<Gc<Material>> {
        match self {
            RendererRef::Mesh(r) => r.materials.clone(),
            RendererRef::Skinned(r) => r.materials.clone(),
            RendererRef::Line(r) => r.material.clone().into_iter().collect(),
            RendererRef::Particle(r) => r.material.clone().into_iter().chain(r.trail_material.clone()).collect(),
            RendererRef::Legacy(r) => r.materials.clone(),
        }
    }
    pub fn set_shared_materials(&self, m: Vec<Gc<Material>>) {
        match self {
            RendererRef::Mesh(r) => r.m().materials = m,
            RendererRef::Skinned(r) => r.m().materials = m,
            RendererRef::Line(r) => r.m().material = m.into_iter().next(),
            RendererRef::Particle(r) => {
                let mut it = m.into_iter();
                let s = r.m();
                s.material = it.next();
                if let Some(t) = it.next() { s.trail_material = Some(t); }
            }
            RendererRef::Legacy(r) => r.m().materials = m,
        }
    }
    /// `renderer.sharedMaterial`.
    pub fn shared_material(&self) -> Option<Gc<Material>> { self.shared_materials().into_iter().next() }
    pub fn set_shared_material(&self, m: Option<Gc<Material>>) {
        let mut all = self.shared_materials();
        match m {
            Some(m) => { if all.is_empty() { all.push(m) } else { all[0] = m } }
            None => { if !all.is_empty() { all.remove(0); } }
        }
        self.set_shared_materials(all);
    }
    /// `renderer.material`: this renderer's own copy of material 0 (made on first access and then kept,
    /// like Unity: the next access returns the same copy).
    pub fn material(&self) -> Option<Gc<Material>> {
        let owner = self.addr();
        match self {
            RendererRef::Mesh(r) => Some(r.m().material()),
            RendererRef::Skinned(r) => if r.materials.is_empty() { None } else { Some(r.m().material()) },
            RendererRef::Line(r) => {
                let s = r.m();
                let m = Material::instance_for(owner, s.material.as_ref()?);
                s.material = Some(m.clone());
                Some(m)
            }
            RendererRef::Particle(r) => {
                let s = r.m();
                let m = Material::instance_for(owner, s.material.as_ref()?);
                s.material = Some(m.clone());
                Some(m)
            }
            RendererRef::Legacy(r) => {
                let s = r.m();
                let m = Material::instance_for(owner, s.materials.first()?);
                s.materials[0] = m.clone();
                Some(m)
            }
        }
    }
    /// `renderer.materials`: this renderer's own copies of every material (made once, then kept, Unity).
    pub fn materials(&self) -> Vec<Gc<Material>> {
        let owner = self.addr();
        let m: Vec<Gc<Material>> = self.shared_materials().iter().map(|x| Material::instance_for(owner, x)).collect();
        self.set_shared_materials(m.clone());
        m
    }
    /// `renderer.bounds` (world-space AABB).
    pub fn bounds(&self) -> Bounds {
        match self {
            RendererRef::Mesh(r) => {
                let m = r.base.transform().local_to_world();
                match r.current_mesh() {
                    Some(mesh) => { let (lo, hi) = aabb_transform(&m, mesh.bounds_min, mesh.bounds_max); Bounds { min: lo, max: hi } }
                    None => { let p = m.transform_point3(Vec3::ZERO); Bounds { min: p, max: p } }
                }
            }
            RendererRef::Skinned(r) => match r.m().update_bounds() {
                Some((lo, hi)) => Bounds { min: lo, max: hi },
                None => { let p = r.base.transform().position(); Bounds { min: p, max: p } }
            },
            RendererRef::Line(r) => {
                let t = r.base.transform();
                let pts: Vec<Vec3> = r.positions().iter().map(|p| if r.use_world_space { *p } else { t.transform_point(*p) }).collect();
                let mut lo = Vec3::splat(f32::MAX);
                let mut hi = Vec3::splat(f32::MIN);
                for p in &pts { lo = lo.min(*p); hi = hi.max(*p); }
                if pts.is_empty() { let p = t.position(); Bounds { min: p, max: p } } else { Bounds { min: lo, max: hi } }
            }
            RendererRef::Particle(r) => { let p = r.base.transform().position(); Bounds { min: p, max: p } }
            RendererRef::Legacy(r) => {
                // The live particles' positions (world or emitter-local) grown by their sizes.
                let go = r.base.game_object();
                match go.get_component::<super::legacy_particles::ParticleEmitter>() {
                    Some(e) if !e.particles_ref().is_empty() => {
                        let to_world = if e.use_world_space { glam::Mat4::IDENTITY } else { go.transform.local_to_world() };
                        let mut lo = Vec3::splat(f32::MAX);
                        let mut hi = Vec3::splat(f32::MIN);
                        for p in e.particles_ref() {
                            let c = to_world.transform_point3(p.position);
                            let h = Vec3::splat(p.size * 0.5);
                            lo = lo.min(c - h);
                            hi = hi.max(c + h);
                        }
                        Bounds { min: lo, max: hi }
                    }
                    _ => { let p = r.base.transform().position(); Bounds { min: p, max: p } }
                }
            }
        }
    }
    /// `renderer.isVisible`: enabled, active, and its bounds inside the view of an enabled camera that
    /// renders its layer (Unity: seen by any camera last frame; frustum only, no occlusion).
    pub fn is_visible(&self) -> bool {
        if !self.enabled() || !self.game_object().active_in_hierarchy() { return false; }
        let b = self.bounds();
        let layer = 1u32 << (self.game_object().layer as u32 & 31);
        super::render::Camera::all_cameras().iter().filter(|c| c.culling_mask & layer != 0).any(|c| {
            let vp = c.projection_matrix() * c.world_to_camera();
            aabb_visible(&vp, b.min, b.max)
        })
    }
    /// `renderer.SetPropertyBlock(block)` (None clears).
    pub fn set_property_block(&self, b: Option<&MaterialPropertyBlock>) { super::render::set_property_block(self.addr(), b) }
    /// `renderer.GetPropertyBlock(block)`.
    pub fn get_property_block(&self, out: &mut MaterialPropertyBlock) { super::render::get_property_block(self.addr(), out) }
    pub fn has_property_block(&self) -> bool { super::render::has_property_block(self.addr()) }
    /// `renderer.sortingOrder` etc. are not drawn differently (PORT); `renderer.shadowCastingMode` likewise.
    /// `renderer.localToWorldMatrix`.
    pub fn local_to_world_matrix(&self) -> glam::Mat4 { self.base().transform().local_to_world() }
}

/// A world AABB against a view-projection: false only when all 8 corners are outside one clip plane.
fn aabb_visible(vp: &glam::Mat4, lo: Vec3, hi: Vec3) -> bool {
    let cs: Vec<glam::Vec4> = (0..8)
        .map(|k| *vp * glam::Vec4::new(if k & 1 == 0 { lo.x } else { hi.x }, if k & 2 == 0 { lo.y } else { hi.y }, if k & 4 == 0 { lo.z } else { hi.z }, 1.0))
        .collect();
    let out = |f: &dyn Fn(&glam::Vec4) -> bool| cs.iter().all(|c| f(c));
    !(out(&|c| c.x < -c.w) || out(&|c| c.x > c.w) || out(&|c| c.y < -c.w) || out(&|c| c.y > c.w) || out(&|c| c.z < -c.w) || out(&|c| c.z > c.w))
}

// ---------------------------------------------------------------- Joint

/// UnityEngine.Joint: Configurable, Character, Hinge, Fixed, Spring.
#[derive(Clone)]
pub enum JointAny {
    Cfg(Gc<ConfigurableJoint>),
    Char(Gc<CharacterJoint>),
    Hinge(Gc<HingeJoint>),
    Fixed(Gc<FixedJoint>),
    Spring(Gc<SpringJoint>),
}

macro_rules! each_j {
    ($s:expr, $j:ident => $e:expr) => {
        match $s {
            JointAny::Cfg($j) => $e,
            JointAny::Char($j) => $e,
            JointAny::Hinge($j) => $e,
            JointAny::Fixed($j) => $e,
            JointAny::Spring($j) => $e,
        }
    };
}

impl JointAny {
    pub fn of_slot(s: &CompSlot) -> Option<JointAny> {
        if let Some(j) = Gc::<ConfigurableJoint>::from_any(&s.any) { return Some(JointAny::Cfg(j)); }
        if let Some(j) = Gc::<CharacterJoint>::from_any(&s.any) { return Some(JointAny::Char(j)); }
        if let Some(j) = Gc::<HingeJoint>::from_any(&s.any) { return Some(JointAny::Hinge(j)); }
        if let Some(j) = Gc::<FixedJoint>::from_any(&s.any) { return Some(JointAny::Fixed(j)); }
        if let Some(j) = Gc::<SpringJoint>::from_any(&s.any) { return Some(JointAny::Spring(j)); }
        None
    }
    /// `go.GetComponents<Joint>()`.
    pub fn all_of(go: &GameObject) -> Vec<JointAny> { go.comps.iter().filter(|s| !s.c.base().destroyed).filter_map(JointAny::of_slot).collect() }
    pub fn base(&self) -> &Base { each_j!(self, j => &j.base) }
    pub fn game_object(&self) -> Gc<GameObject> { self.base().game_object() }
    pub fn addr(&self) -> usize { each_j!(self, j => j.addr()) }
    /// The slot on its GameObject (for Destroy).
    pub fn slot(&self) -> Option<CompSlot> { let a = self.addr(); self.game_object().comps.iter().find(|s| s.c.addr() == a).cloned() }
    pub fn connected_body(&self) -> Option<Gc<Rigidbody>> { each_j!(self, j => j.connected_body.clone()) }
    pub fn set_connected_body(&self, b: Option<Gc<Rigidbody>>) { each_j!(self, j => j.m().connected_body = b) }
    pub fn anchor(&self) -> Vec3 { each_j!(self, j => j.anchor) }
    pub fn set_anchor(&self, v: Vec3) { each_j!(self, j => j.m().anchor = v) }
    pub fn connected_anchor(&self) -> Vec3 { each_j!(self, j => j.connected_anchor) }
    pub fn set_connected_anchor(&self, v: Vec3) { each_j!(self, j => j.m().connected_anchor = v) }
    pub fn auto_configure_connected_anchor(&self) -> bool { each_j!(self, j => j.auto_configure_connected_anchor) }
    pub fn set_auto_configure_connected_anchor(&self, v: bool) { each_j!(self, j => j.m().auto_configure_connected_anchor = v) }
    pub fn axis(&self) -> Vec3 {
        match self { JointAny::Cfg(j) => j.axis, JointAny::Char(j) => j.axis, JointAny::Hinge(j) => j.axis, _ => Vec3::X }
    }
    pub fn set_axis(&self, v: Vec3) {
        match self { JointAny::Cfg(j) => j.m().axis = v, JointAny::Char(j) => j.m().axis = v, JointAny::Hinge(j) => j.m().axis = v, _ => {} }
    }
    pub fn break_force(&self) -> f32 { each_j!(self, j => j.break_force) }
    pub fn set_break_force(&self, v: f32) { each_j!(self, j => j.m().break_force = v) }
    pub fn break_torque(&self) -> f32 { each_j!(self, j => j.break_torque) }
    pub fn set_break_torque(&self, v: f32) { each_j!(self, j => j.m().break_torque = v) }
    pub fn enable_collision(&self) -> bool { each_j!(self, j => j.enable_collision) }
    pub fn set_enable_collision(&self, v: bool) { each_j!(self, j => j.m().enable_collision = v) }
    pub fn enable_preprocessing(&self) -> bool { each_j!(self, j => j.enable_preprocessing) }
    pub fn set_enable_preprocessing(&self, v: bool) { each_j!(self, j => j.m().enable_preprocessing = v) }
    pub fn mass_scale(&self) -> f32 { each_j!(self, j => j.mass_scale) }
    pub fn set_mass_scale(&self, v: f32) { each_j!(self, j => j.m().mass_scale = v) }
    pub fn connected_mass_scale(&self) -> f32 { each_j!(self, j => j.connected_mass_scale) }
    pub fn set_connected_mass_scale(&self, v: f32) { each_j!(self, j => j.m().connected_mass_scale = v) }
    pub fn current_force(&self) -> Vec3 { each_j!(self, j => j.current_force()) }
    pub fn current_torque(&self) -> Vec3 { each_j!(self, j => j.current_torque()) }
}

// ---------------------------------------------------------------- Graphic / Selectable

impl GraphicRef {
    pub fn of_slot(s: &CompSlot) -> Option<GraphicRef> {
        use super::ui::graphic::{Image, RawImage};
        if let Some(i) = Gc::<Image>::from_any(&s.any) { return Some(GraphicRef::Image(i)); }
        if let Some(i) = Gc::<RawImage>::from_any(&s.any) { return Some(GraphicRef::Raw(i)); }
        if let Some(i) = Gc::<TextMeshProUgui>::from_any(&s.any) { return Some(GraphicRef::Text(i)); }
        None
    }
    /// `graphic.color` (for a TMP text: its font colour, TMP_Text.color).
    pub fn color(&self) -> Vec4 {
        match self { GraphicRef::Text(t) => t.t.color, _ => self.g().color }
    }
    pub fn set_color(&self, c: Vec4) {
        match self {
            GraphicRef::Text(t) => { let m = t.m(); m.t.color = c; m.g.color = c; }
            _ => self.g().color = c,
        }
    }
    pub fn raycast_target(&self) -> bool { self.g().raycast_target }
    pub fn set_raycast_target(&self, v: bool) { self.g().raycast_target = v }
    pub fn enabled(&self) -> bool { self.base().enabled }
    pub fn set_enabled(&self, v: bool) {
        let a = self.addr();
        if let Some(s) = self.game_object().comps.iter().find(|s| s.c.addr() == a).cloned() { scene::set_enabled(&s.c, v); }
    }
}

impl SelectableRef {
    pub fn of_slot(s: &CompSlot) -> Option<SelectableRef> {
        use super::ui::{Button, Scrollbar, Slider, TmpDropdown, TmpInputField, Toggle};
        if let Some(x) = Gc::<Button>::from_any(&s.any) { return Some(SelectableRef::Button(x)); }
        if let Some(x) = Gc::<Toggle>::from_any(&s.any) { return Some(SelectableRef::Toggle(x)); }
        if let Some(x) = Gc::<Slider>::from_any(&s.any) { return Some(SelectableRef::Slider(x)); }
        if let Some(x) = Gc::<Scrollbar>::from_any(&s.any) { return Some(SelectableRef::Scrollbar(x)); }
        if let Some(x) = Gc::<TmpDropdown>::from_any(&s.any) { return Some(SelectableRef::Dropdown(x)); }
        if let Some(x) = Gc::<TmpInputField>::from_any(&s.any) { return Some(SelectableRef::InputField(x)); }
        None
    }
    /// `selectable.interactable`.
    pub fn interactable(&self) -> bool { self.sel().interactable }
    pub fn set_interactable(&self, v: bool) {
        if self.sel().interactable == v { return; }
        self.sel().interactable = v;
        self.evaluate_and_transition();
    }
}

// ---------------------------------------------------------------- TMP_Text

/// TMPro.TMP_Text: TextMeshProUGUI or TextMeshPro (3D).
#[derive(Clone)]
pub enum TmpTextRef {
    Ugui(Gc<TextMeshProUgui>),
    World(Gc<TextMeshPro>),
}

impl TmpTextRef {
    pub fn of_slot(s: &CompSlot) -> Option<TmpTextRef> {
        if let Some(t) = Gc::<TextMeshProUgui>::from_any(&s.any) { return Some(TmpTextRef::Ugui(t)); }
        if let Some(t) = Gc::<TextMeshPro>::from_any(&s.any) { return Some(TmpTextRef::World(t)); }
        None
    }
    /// `go.GetComponent<TMP_Text>()`.
    pub fn of(go: &GameObject) -> Option<TmpTextRef> { go.comps.iter().filter(|s| !s.c.base().destroyed).find_map(TmpTextRef::of_slot) }
    pub fn base(&self) -> &Base { match self { TmpTextRef::Ugui(t) => &t.base, TmpTextRef::World(t) => &t.base } }
    fn tt(&self) -> &mut super::ui::text::TmpText { match self { TmpTextRef::Ugui(t) => &mut t.m().t, TmpTextRef::World(t) => &mut t.m().t } }
    pub fn game_object(&self) -> Gc<GameObject> { self.base().game_object() }
    pub fn text(&self) -> String { self.tt().text.clone() }
    pub fn set_text(&self, s: &str) { match self { TmpTextRef::Ugui(t) => t.set_text(s), TmpTextRef::World(t) => t.set_text(s) } }
    pub fn color(&self) -> Vec4 { self.tt().color }
    pub fn set_color(&self, c: Vec4) {
        self.tt().color = c;
        if let TmpTextRef::Ugui(t) = self { t.m().g.color = c; }
    }
    pub fn font_size(&self) -> f32 { self.tt().font_size }
    pub fn set_font_size(&self, v: f32) { self.tt().font_size = v }
    pub fn font(&self) -> Option<Gc<FontAsset>> { self.tt().font.clone() }
    pub fn set_font(&self, f: Option<Gc<FontAsset>>) { self.tt().font = f }
    pub fn alignment(&self) -> TextAlignment { self.tt().alignment }
    pub fn set_alignment(&self, a: TextAlignment) { self.tt().alignment = a }
    pub fn font_style(&self) -> u32 { self.tt().font_style }
    pub fn set_font_style(&self, v: u32) { self.tt().font_style = v }
    pub fn enabled(&self) -> bool { self.base().enabled }
}
