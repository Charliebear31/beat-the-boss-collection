//! Built-in Unity components as the asset loader (assets.rs) creates them: every class id / Unity script
//! the game's scenes and prefabs use is made as the REAL engine component (audio::AudioSource,
//! particles::ParticleSystem, physics joints, ui::Image / TextMeshProUGUI / Button..., animation::Animator,
//! skinning::SkinnedMeshRenderer, lines::LineRenderer) and filled from its serialized fields, so game code's
//! `GetComponent<AudioSource>()` etc. finds them. Materials go through shader_table (assets::material).
//! What has no engine type of its own lives here: MeshFilter, Light (feeds the render Globals),
//! CanvasRenderer, and BuiltinComponent (ReflectionProbe, LensFlare, ConstantForce...: raw fields).
//! `assets::register_builtin::<T>(id)` still replaces any of these. Every loaded component also keeps its
//! full field tree (`assets::serialized_fields`).

use super::animation;
use super::assets::{self, Factory, LoadCtx, LoadFields, MeshAsset, ObjFile, Value};
use super::audio;
use super::curves::AnimationCurve;
use super::gc::{Gc, WeakGc};
use super::lines;
use super::particles;
use super::physics::joints::{self as pj, ConfigurableJointMotion};
use super::physics::{Collider, ColliderShape, Rigidbody};
use super::render::{Camera, Globals, Material, Mesh, MeshRenderer};
use super::scene::{Base, CompSlot, Component, GameObject, Remap, Transform};
use super::skinning;
use super::ui;
use glam::{Vec2, Vec3, Vec4};
use std::cell::RefCell;
use std::rc::Rc;

// ---------------------------------------------------------------- generic

/// Any built-in component without an engine type (ReflectionProbe, LensFlare, ConstantForce...).
/// Fields via `fields()`.
#[derive(Default, Clone)]
pub struct BuiltinComponent {
    pub base: Base,
    pub class_id: u32,
    pub type_name: String,
    pub source: Option<(Rc<ObjFile>, u32)>,
}
impl BuiltinComponent {
    pub fn fields(&self) -> Option<&Value> { self.source.as_ref().map(|(f, i)| &f.objs[*i as usize].value) }
}
impl Component for BuiltinComponent {
    crate::component_base!(BuiltinComponent, 0);
    fn clone_box(&self) -> Option<Box<dyn Component>> { Some(Box::new(BuiltinComponent { base: fresh(&self.base), ..self.clone() })) }
}
impl LoadFields for BuiltinComponent {
    fn load_fields(self: &Gc<Self>, _f: &Value, _cx: &LoadCtx) {
        let s = self.m();
        let slot = CompSlot::of(self);
        if let Some((file, i)) = assets::serialized_fields(&slot) {
            let o = &file.objs[i as usize];
            s.class_id = o.class_id as u32;
            s.type_name = o.type_name.to_string();
            s.source = Some((file.clone(), i));
        }
    }
}

/// A Base for an Instantiate copy (same enabled flag, nothing run yet).
fn fresh(b: &Base) -> Base { Base { enabled: b.enabled, ..Base::default() } }

// ---------------------------------------------------------------- rendering

/// UnityEngine.MeshFilter. `mesh` is the render::Mesh the MeshRenderer on this GameObject draws (read every
/// frame, MeshRenderer::current_mesh), so scripts can build or edit meshes at runtime (MarchedSurface,
/// NewWorld chunks, DynaMesh, Wiggle...).
#[derive(Default, Clone)]
pub struct MeshFilter {
    pub base: Base,
    /// The mesh (sharedMesh, or the instance `mesh()` made / `set_mesh` assigned).
    pub mesh: Option<Gc<Mesh>>,
    /// The pack asset the shared mesh came from (submesh topology, uv2-7, tangents...).
    pub asset: Option<Rc<MeshAsset>>,
    /// True once `mesh` is this filter's own (Unity: MeshFilter.mesh duplicates the shared mesh once).
    owns_mesh: bool,
}
impl MeshFilter {
    pub fn new(mesh: Option<Gc<Mesh>>) -> Self { MeshFilter { mesh, ..Default::default() } }
    /// `meshFilter.sharedMesh`.
    pub fn shared_mesh(&self) -> Option<Gc<Mesh>> { self.mesh.clone() }
    /// `meshFilter.sharedMesh = m`.
    pub fn set_shared_mesh(self: &Gc<Self>, m: Option<Gc<Mesh>>) {
        let s = self.m();
        s.mesh = m;
        s.asset = None;
        s.owns_mesh = false;
    }
    /// `meshFilter.mesh`: the filter's own copy (made from the shared mesh on first access; a new empty mesh
    /// when there is none), so editing it does not touch other users of the asset.
    pub fn mesh(self: &Gc<Self>) -> Gc<Mesh> {
        let s = self.m();
        if !s.owns_mesh || s.mesh.is_none() {
            let m = match &s.mesh {
                Some(src) => {
                    let c = src.clone_mesh();
                    c.m().name = format!("{} Instance", src.name);
                    c
                }
                None => Mesh::new(),
            };
            s.mesh = Some(m);
            s.owns_mesh = true;
        }
        s.mesh.clone().unwrap()
    }
    /// `meshFilter.mesh = m` (used as it is from now on).
    pub fn set_mesh(self: &Gc<Self>, m: Option<Gc<Mesh>>) {
        let s = self.m();
        s.mesh = m;
        s.asset = None;
        s.owns_mesh = true;
    }
}
impl Component for MeshFilter {
    crate::component_base!(MeshFilter, 0);
    // Instantiate copies the reference; the copy's `mesh()` makes its own instance (Unity).
    fn clone_box(&self) -> Option<Box<dyn Component>> { Some(Box::new(MeshFilter { base: fresh(&self.base), owns_mesh: false, ..self.clone() })) }
}
impl LoadFields for MeshFilter {
    fn load_fields(self: &Gc<Self>, f: &Value, cx: &LoadCtx) {
        let s = self.m();
        s.asset = cx.mesh(f.get("m_Mesh"));
        s.mesh = s.asset.as_ref().map(|m| m.mesh.clone());
        s.owns_mesh = false;
    }
}

/// Renderer fields every renderer type has (shadows, sorting, probes...).
#[derive(Default, Clone)]
pub struct RendererCommon {
    pub cast_shadows: i32,
    pub receive_shadows: bool,
    pub sorting_layer: i32,
    pub sorting_order: i32,
    pub rendering_layer_mask: u32,
}
impl RendererCommon {
    pub fn read(f: &Value) -> Self {
        RendererCommon {
            cast_shadows: f.get("m_CastShadows").i32(),
            receive_shadows: f.get("m_ReceiveShadows").bool(),
            sorting_layer: f.get("m_SortingLayer").i32(),
            sorting_order: f.get("m_SortingOrder").i32(),
            rendering_layer_mask: f.get("m_RenderingLayerMask").u32(),
        }
    }
}

fn create_mesh_renderer() -> CompSlot { CompSlot::of(&Gc::new(MeshRenderer::empty())) }
fn load_mesh_renderer(slot: &CompSlot, f: &Value, cx: &LoadCtx) {
    let Some(g) = Gc::<MeshRenderer>::from_any(&slot.any) else { return };
    let s = g.m();
    s.materials = cx.materials(f.get("m_Materials"));
    // The mesh comes from the MeshFilter on the same GameObject (read from its fields: it may load later).
    // MeshRenderer::current_mesh prefers the live MeshFilter; this is the fallback.
    let go = s.base.game_object();
    for c in &go.comps {
        if let Some((file, i)) = assets::serialized_fields(c) {
            let o = &file.objs[i as usize];
            if o.class_id == 33 {
                s.mesh = cx.mesh(o.value.get("m_Mesh")).map(|m| m.mesh.clone());
            }
        }
    }
}

fn create_camera() -> CompSlot { CompSlot::of(&Gc::new(Camera::new())) }
fn load_camera(slot: &CompSlot, f: &Value, _cx: &LoadCtx) {
    let Some(g) = Gc::<Camera>::from_any(&slot.any) else { return };
    let s = g.m();
    s.fov = f.get("field of view").f32();
    s.near = f.get("near clip plane").f32();
    s.far = f.get("far clip plane").f32();
    s.clear_color = f.get("m_BackGroundColor").color();
    s.depth = f.get("m_Depth").f32();
    s.culling_mask = f.get("m_CullingMask").bits();
    s.clear_flags = f.get("m_ClearFlags").i32();
    s.orthographic = f.get("orthographic").bool();
    s.orthographic_size = f.get("orthographic size").f32();
    let r = f.get("m_NormalizedViewPortRect");
    if r.has("width") { s.rect = Vec4::new(r.get("x").f32(), r.get("y").f32(), r.get("width").f32(), r.get("height").f32()); }
    s.target_texture = f.get("m_TargetTexture").obj_ref().and_then(render_texture_asset);
    s.allow_hdr = f.get("m_HDR").bool();
    s.allow_msaa = f.get("m_AllowMSAA").bool();
    s.use_occlusion_culling = f.get("m_OcclusionCulling").bool();
}

thread_local! {
    static RT_ASSETS: RefCell<Vec<(assets::ObjRef, Gc<super::render::Texture>)>> = const { RefCell::new(Vec::new()) };
}

/// A RenderTexture asset (class 84) as an engine render texture (one per asset, shared like Unity).
pub fn render_texture_asset(r: assets::ObjRef) -> Option<Gc<super::render::Texture>> {
    if let Some(t) = RT_ASSETS.with(|c| c.borrow().iter().find(|(k, _)| *k == r).map(|(_, t)| t.clone())) { return Some(t); }
    let (file, i) = assets::object(r)?;
    let o = &file.objs[i as usize];
    if o.class_id != 84 { return None; }
    let v = &o.value;
    let depth = match v.get("m_DepthFormat").i32() { 0 => 0, 1 => 16, _ => 24 };
    let t = super::render::Texture::render_texture(v.get("m_Width").u32().max(1), v.get("m_Height").u32().max(1), depth);
    {
        let m = t.m();
        m.name = v.get("m_Name").str();
        m.point = v.get("m_TextureSettings").get("m_FilterMode").i32() == 0;
    }
    RT_ASSETS.with(|c| c.borrow_mut().push((r, t.clone())));
    Some(t)
}

/// Camera fields render::Camera does not have (clear flags, orthographic, viewport, target texture).
pub struct CameraExtra {
    /// 1 Skybox, 2 SolidColor, 3 Depth, 4 Nothing
    pub clear_flags: i32,
    pub orthographic: bool,
    pub orthographic_size: f32,
    pub rect: Vec4,
    pub target_texture: Option<assets::ObjRef>,
    pub target_display: i32,
}
/// Reads the extra Camera fields of a loaded camera.
pub fn camera_extra(c: &CompSlot) -> Option<CameraExtra> {
    let (file, i) = assets::serialized_fields(c)?;
    let f = &file.objs[i as usize].value;
    let r = f.get("m_NormalizedViewPortRect");
    Some(CameraExtra {
        clear_flags: f.get("m_ClearFlags").i32(),
        orthographic: f.get("orthographic").bool(),
        orthographic_size: f.get("orthographic size").f32(),
        rect: Vec4::new(r.get("x").f32(), r.get("y").f32(), r.get("width").f32(), r.get("height").f32()),
        target_texture: f.get("m_TargetTexture").obj_ref(),
        target_display: f.get("m_TargetDisplay").i32(),
    })
}

fn create_skinned() -> CompSlot { CompSlot::of(&Gc::new(skinning::SkinnedMeshRenderer::new(None, Vec::new()))) }
fn load_skinned(slot: &CompSlot, f: &Value, cx: &LoadCtx) {
    let Some(g) = Gc::<skinning::SkinnedMeshRenderer>::from_any(&slot.any) else { return };
    let s = g.m();
    s.shared_mesh = cx.render_mesh(f.get("m_Mesh"));
    s.materials = cx.materials(f.get("m_Materials"));
    s.bones = f.get("m_Bones").seq().iter().map(|b| cx.transform(b)).collect();
    s.root_bone = cx.transform(f.get("m_RootBone"));
    s.update_when_offscreen = f.get("m_UpdateWhenOffscreen").bool();
    let ab = f.get("m_AABB");
    if ab.has("m_Center") { s.local_bounds = Some((ab.get("m_Center").vec3(), ab.get("m_Extent").vec3())); }
    for (i, w) in f.get("m_BlendShapeWeights").seq().iter().enumerate() { s.set_blend_shape_weight(i, w.f32()); }
}

fn create_line() -> CompSlot { CompSlot::of(&Gc::new(lines::LineRenderer::default())) }
fn load_line(slot: &CompSlot, f: &Value, cx: &LoadCtx) {
    let Some(g) = Gc::<lines::LineRenderer>::from_any(&slot.any) else { return };
    let mat = cx.materials(f.get("m_Materials")).into_iter().next();
    let s = g.m();
    let base = std::mem::take(&mut s.base);
    *s = lines::LineRenderer::from_yaml(&f.to_node(), mat);
    s.base = base;
}

// ---------------------------------------------------------------- Light

/// UnityEngine.Light. Directional / point lights feed the shader globals every frame (`apply_lights`):
/// the RenderSettings sun (or the brightest active directional light) is `_WorldSpaceLightPos0` /
/// `_LightColor0`, the nearest point light in range the forward-add light (`point_light_pos/color`).
#[derive(Default, Clone)]
pub struct Light {
    pub base: Base,
    /// 0 Spot, 1 Directional, 2 Point, 3 Area
    pub kind: i32,
    pub color: Vec4,
    pub intensity: f32,
    pub range: f32,
    pub spot_angle: f32,
    pub inner_spot_angle: f32,
    /// 0 None, 1 Hard, 2 Soft
    pub shadows: i32,
    pub shadow_strength: f32,
    pub culling_mask: u32,
    pub render_mode: i32,
    pub bounce_intensity: f32,
    pub cookie: Option<Rc<assets::TextureAsset>>,
    pub flare: Option<assets::ObjRef>,
    pub draw_halo: bool,
    /// Light.shadowBias / shadowNormalBias / shadowNearPlane / shadowResolution (kept for scripts: the
    /// renderer has no shadow maps, PORT).
    pub shadow_bias: f32,
    pub shadow_normal_bias: f32,
    pub shadow_near_plane: f32,
    pub shadow_resolution: i32,
    pub cookie_size: f32,
}
impl Light {
    /// `AddComponent<Light>()` defaults (point light, white, range 10).
    pub fn new() -> Self {
        Light {
            kind: 2,
            color: Vec4::ONE,
            intensity: 1.0,
            range: 10.0,
            spot_angle: 30.0,
            inner_spot_angle: 21.8,
            shadow_strength: 1.0,
            culling_mask: !0,
            bounce_intensity: 1.0,
            shadow_bias: 0.05,
            shadow_normal_bias: 0.4,
            shadow_near_plane: 0.2,
            shadow_resolution: -1,
            cookie_size: 10.0,
            ..Default::default()
        }
    }
    /// `light.type` as LightType (0 Spot, 1 Directional, 2 Point, 3 Area).
    pub fn light_type(&self) -> i32 { self.kind }
    pub fn set_light_type(&mut self, t: i32) { self.kind = t }
    fn live(&self) -> bool { self.base.enabled && !self.base.destroyed && self.base.game_object.upgrade().map(|g| g.active_in_hierarchy()).unwrap_or(false) }
}
thread_local! {
    static LIGHTS: RefCell<Vec<WeakGc<Light>>> = const { RefCell::new(Vec::new()) };
    static SUN: RefCell<Option<WeakGc<Light>>> = const { RefCell::new(None) };
}
impl Component for Light {
    crate::component_base!(Light, 0);
    fn awake(self: Gc<Self>) { LIGHTS.with(|l| l.borrow_mut().push(self.downgrade())); }
    fn clone_box(&self) -> Option<Box<dyn Component>> { Some(Box::new(Light { base: fresh(&self.base), ..self.clone() })) }
}
impl LoadFields for Light {
    fn load_fields(self: &Gc<Self>, f: &Value, cx: &LoadCtx) {
        let s = self.m();
        s.kind = f.get("m_Type").i32();
        s.color = f.get("m_Color").color();
        s.intensity = f.get("m_Intensity").f32();
        s.range = f.get("m_Range").f32();
        s.spot_angle = f.get("m_SpotAngle").f32();
        s.inner_spot_angle = f.get("m_InnerSpotAngle").f32();
        s.shadows = f.get("m_Shadows").get("m_Type").i32();
        s.shadow_strength = f.get("m_Shadows").get("m_Strength").f32();
        s.culling_mask = f.get("m_CullingMask").bits();
        s.render_mode = f.get("m_RenderMode").i32();
        s.bounce_intensity = f.get("m_BounceIntensity").f32();
        s.cookie = cx.texture(f.get("m_Cookie"));
        s.flare = f.get("m_Flare").obj_ref();
        s.draw_halo = f.get("m_DrawHalo").bool();
        let sh = f.get("m_Shadows");
        if sh.has("m_Bias") { s.shadow_bias = sh.get("m_Bias").f32(); }
        if sh.has("m_NormalBias") { s.shadow_normal_bias = sh.get("m_NormalBias").f32(); }
        if sh.has("m_NearPlane") { s.shadow_near_plane = sh.get("m_NearPlane").f32(); }
        if sh.has("m_Resolution") { s.shadow_resolution = sh.get("m_Resolution").i32(); }
        if f.has("m_CookieSize") { s.cookie_size = f.get("m_CookieSize").f32(); }
    }
}

// ---------------------------------------------------------------- ReflectionProbe

/// UnityEngine.ReflectionProbe (fields only: the renderer has one constant probe radiance in the
/// globals, render::Globals::probe; `intensity` of the probe a script sets is kept here, PORT).
#[derive(Clone)]
pub struct ReflectionProbe {
    pub base: Base,
    /// ReflectionProbeMode: 0 Baked, 1 Realtime, 2 Custom.
    pub mode: i32,
    pub intensity: f32,
    pub box_projection: bool,
    pub size: Vec3,
    pub center: Vec3,
    pub importance: i32,
    pub refresh_mode: i32,
    pub time_slicing_mode: i32,
    pub resolution: i32,
    pub hdr: bool,
    pub clear_flags: i32,
    pub background_color: Vec4,
    pub culling_mask: u32,
    pub near_clip_plane: f32,
    pub far_clip_plane: f32,
    pub blend_distance: f32,
    pub shadow_distance: f32,
    /// customBakedTexture / bakedTexture (a cubemap; PORT: cubemaps are not in the pack, so None unless set).
    pub custom_baked_texture: Option<Gc<super::render::Texture>>,
}
impl Default for ReflectionProbe {
    fn default() -> Self {
        ReflectionProbe {
            base: Base::default(),
            mode: 0,
            intensity: 1.0,
            box_projection: false,
            size: Vec3::splat(10.0),
            center: Vec3::ZERO,
            importance: 1,
            refresh_mode: 0,
            time_slicing_mode: 0,
            resolution: 128,
            hdr: true,
            clear_flags: 1,
            background_color: Vec4::new(0.192, 0.302, 0.475, 0.0),
            culling_mask: !0,
            near_clip_plane: 0.3,
            far_clip_plane: 1000.0,
            blend_distance: 1.0,
            shadow_distance: 100.0,
            custom_baked_texture: None,
        }
    }
}
impl ReflectionProbe {
    /// `RenderProbe()` (PORT: no cube render targets; returns a render id like Unity, nothing is drawn).
    pub fn render_probe(&self) -> i32 { 1 }
    /// `bounds` (world AABB of the box).
    pub fn bounds(&self) -> super::physics::Bounds {
        let c = self.base.transform().position() + self.center;
        super::physics::Bounds { min: c - self.size * 0.5, max: c + self.size * 0.5 }
    }
}
impl Component for ReflectionProbe {
    crate::component_base!(ReflectionProbe, 0);
    fn clone_box(&self) -> Option<Box<dyn Component>> { Some(Box::new(ReflectionProbe { base: fresh(&self.base), ..self.clone() })) }
}
impl LoadFields for ReflectionProbe {
    fn load_fields(self: &Gc<Self>, f: &Value, cx: &LoadCtx) {
        let s = self.m();
        s.mode = f.get("m_Mode").i32();
        s.refresh_mode = f.get("m_RefreshMode").i32();
        s.time_slicing_mode = f.get("m_TimeSlicingMode").i32();
        s.resolution = f.get("m_Resolution").i32();
        s.hdr = f.get("m_HDR").bool();
        s.shadow_distance = f.get("m_ShadowDistance").f32();
        s.clear_flags = f.get("m_ClearFlags").i32();
        s.background_color = f.get("m_BackGroundColor").color();
        s.culling_mask = f.get("m_CullingMask").bits();
        s.intensity = f.get("m_IntensityMultiplier").f32();
        s.blend_distance = f.get("m_BlendDistance").f32();
        s.box_projection = f.get("m_BoxProjection").bool();
        s.size = f.get("m_BoxSize").vec3();
        s.center = f.get("m_BoxOffset").vec3();
        s.near_clip_plane = f.get("m_NearClip").f32();
        s.far_clip_plane = f.get("m_FarClip").f32();
        s.importance = f.get("m_Importance").i32();
        s.custom_baked_texture = cx.tex(f.get("m_CustomBakedTexture"));
    }
}

// ---------------------------------------------------------------- ConstantForce

/// UnityEngine.ConstantForce: adds its forces to the Rigidbody on the same GameObject every fixed step
/// (ForceMode.Force; the relative ones in the body's local frame), like PhysX's.
#[derive(Clone, Default)]
pub struct ConstantForce {
    pub base: Base,
    pub force: Vec3,
    pub relative_force: Vec3,
    pub torque: Vec3,
    pub relative_torque: Vec3,
}
impl Component for ConstantForce {
    crate::component_base!(ConstantForce, super::scene::MSG_FIXED);
    fn fixed_update(self: Gc<Self>) {
        let go = self.base.game_object();
        let Some(rb) = go.get_component::<Rigidbody>() else { return };
        let q = rb.base.transform().rotation();
        use super::physics::ForceMode;
        if self.force != Vec3::ZERO { rb.add_force(self.force, ForceMode::Force); }
        if self.relative_force != Vec3::ZERO { rb.add_force(q * self.relative_force, ForceMode::Force); }
        if self.torque != Vec3::ZERO { rb.add_torque(self.torque, ForceMode::Force); }
        if self.relative_torque != Vec3::ZERO { rb.add_torque(q * self.relative_torque, ForceMode::Force); }
    }
    fn clone_box(&self) -> Option<Box<dyn Component>> { Some(Box::new(ConstantForce { base: fresh(&self.base), ..self.clone() })) }
}
impl LoadFields for ConstantForce {
    fn load_fields(self: &Gc<Self>, f: &Value, _cx: &LoadCtx) {
        let s = self.m();
        s.force = f.get("m_Force").vec3();
        s.relative_force = f.get("m_RelativeForce").vec3();
        s.torque = f.get("m_Torque").vec3();
        s.relative_torque = f.get("m_RelativeTorque").vec3();
    }
}

// ---------------------------------------------------------------- Halo

/// UnityEngine.Halo (class 122, a Behaviour): a glow of `size` world units in `color` around the object
/// (Unity 4 packs the colour as ColorRGBA32). `halos()` lists the live ones for a renderer.
#[derive(Clone, Default)]
pub struct Halo {
    pub base: Base,
    pub color: Vec4,
    pub size: f32,
}
thread_local! {
    static HALOS: RefCell<Vec<WeakGc<Halo>>> = const { RefCell::new(Vec::new()) };
}
impl Component for Halo {
    crate::component_base!(Halo, 0);
    fn awake(self: Gc<Self>) { HALOS.with(|l| l.borrow_mut().push(self.downgrade())); }
    fn clone_box(&self) -> Option<Box<dyn Component>> { Some(Box::new(Halo { base: fresh(&self.base), ..self.clone() })) }
}
impl LoadFields for Halo {
    fn load_fields(self: &Gc<Self>, f: &Value, _cx: &LoadCtx) {
        let s = self.m();
        s.color = f.get("m_Color").color();
        s.size = f.get("m_Size").f32();
    }
}
/// Live, enabled halos on active objects.
pub fn halos() -> Vec<Gc<Halo>> {
    HALOS.with(|l| {
        let mut v = l.borrow_mut();
        v.retain(|w| w.upgrade().map(|g| !g.base.destroyed).unwrap_or(false));
        v.iter().filter_map(|w| w.upgrade()).filter(|h| h.base.enabled && h.base.game_object.upgrade().map(|g| g.active_in_hierarchy()).unwrap_or(false)).collect()
    })
}

// ---------------------------------------------------------------- GameObject.CreatePrimitive

/// UnityEngine.PrimitiveType.
#[repr(i32)]
#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub enum PrimitiveType {
    Sphere = 0,
    Capsule = 1,
    Cylinder = 2,
    Cube = 3,
    Plane = 4,
    Quad = 5,
}

/// Unity's winding: a front face (a, b, c) has cross(b - a, c - a) along its outward normal (left-handed,
/// clockwise seen from the front). Flips any triangle that points against its vertices' normals.
fn fix_winding(v: &[Vec3], n: &[Vec3], idx: &mut [u32]) {
    for t in idx.chunks_exact_mut(3) {
        let (a, b, c) = (t[0] as usize, t[1] as usize, t[2] as usize);
        let f = (v[b] - v[a]).cross(v[c] - v[a]);
        if f.dot(n[a] + n[b] + n[c]) < 0.0 { t.swap(1, 2); }
    }
}

fn build_mesh(name: &str, v: Vec<Vec3>, n: Vec<Vec3>, uv: Vec<[f32; 2]>, mut idx: Vec<u32>) -> Gc<Mesh> {
    fix_winding(&v, &n, &mut idx);
    let m = Mesh::new();
    {
        let s = m.m();
        s.name = name.to_string();
        s.set_vertices(v);
        s.set_normals(n);
        s.set_uv(uv);
        s.set_triangles(idx, 0);
        s.recalculate_bounds();
    }
    m
}

/// A latitude/longitude solid of revolution around Y: `profile` gives (radius, y, normal) per ring.
fn lathe(profile: &[(f32, f32, Vec3)], segs: u32) -> (Vec<Vec3>, Vec<Vec3>, Vec<[f32; 2]>, Vec<u32>) {
    let (mut v, mut n, mut uv, mut idx) = (Vec::new(), Vec::new(), Vec::new(), Vec::new());
    let rings = profile.len() as u32;
    for (ri, (r, y, nn)) in profile.iter().enumerate() {
        for s in 0..=segs {
            let a = s as f32 / segs as f32 * core::f32::consts::TAU;
            let (sa, ca) = (a.sin(), a.cos());
            v.push(Vec3::new(r * ca, *y, r * sa));
            let nh = Vec3::new(nn.x * ca, nn.y, nn.x * sa);
            n.push(nh.normalize_or_zero());
            uv.push([s as f32 / segs as f32, ri as f32 / (rings - 1).max(1) as f32]);
        }
    }
    let row = segs + 1;
    for r in 0..rings - 1 {
        for s in 0..segs {
            let (a, b, c, d) = (r * row + s, r * row + s + 1, (r + 1) * row + s, (r + 1) * row + s + 1);
            idx.extend_from_slice(&[a, c, b, b, c, d]);
        }
    }
    (v, n, uv, idx)
}

thread_local! {
    static PRIMITIVE_MESHES: RefCell<Vec<(PrimitiveType, Gc<Mesh>)>> = const { RefCell::new(Vec::new()) };
}

/// The shared mesh of a primitive (Unity's built-in "Cube", "Sphere"... meshes; same sizes: unit cube,
/// sphere radius 0.5, capsule radius 0.5 height 2, cylinder radius 0.5 height 2, plane 10 x 10 (10 x 10
/// quads), quad 1 x 1 facing -Z).
pub fn primitive_mesh(kind: PrimitiveType) -> Gc<Mesh> {
    if let Some(m) = PRIMITIVE_MESHES.with(|p| p.borrow().iter().find(|(k, _)| *k == kind).map(|(_, m)| m.clone())) { return m; }
    let m = match kind {
        PrimitiveType::Cube => {
            let (mut v, mut n, mut uv, mut idx) = (Vec::new(), Vec::new(), Vec::new(), Vec::new());
            for (axis, sign) in [(0, 1.0f32), (0, -1.0), (1, 1.0), (1, -1.0), (2, 1.0), (2, -1.0)] {
                let mut nn = Vec3::ZERO;
                nn[axis] = sign;
                let (u, w) = ((axis + 1) % 3, (axis + 2) % 3);
                let base = v.len() as u32;
                for (i, (a, b)) in [(-0.5f32, -0.5f32), (0.5, -0.5), (-0.5, 0.5), (0.5, 0.5)].into_iter().enumerate() {
                    let mut p = nn * 0.5;
                    p[u] = a;
                    p[w] = b;
                    v.push(p);
                    n.push(nn);
                    uv.push([(i & 1) as f32, (i >> 1) as f32]);
                }
                idx.extend_from_slice(&[base, base + 3, base + 1, base + 3, base, base + 2]);
            }
            build_mesh("Cube", v, n, uv, idx)
        }
        PrimitiveType::Sphere => {
            let rings = 16;
            let prof: Vec<(f32, f32, Vec3)> = (0..=rings).map(|i| {
                let t = i as f32 / rings as f32 * core::f32::consts::PI;
                let (r, y) = (0.5 * t.sin(), -0.5 * t.cos());
                (r, y, Vec3::new(t.sin(), -t.cos(), 0.0))
            }).collect();
            let (v, n, uv, idx) = lathe(&prof, 24);
            build_mesh("Sphere", v, n, uv, idx)
        }
        PrimitiveType::Capsule => {
            let half = 8;
            let mut prof = Vec::new();
            for i in 0..=half {
                let t = i as f32 / half as f32 * core::f32::consts::FRAC_PI_2;
                prof.push((0.5 * t.sin(), -0.5 - 0.5 * t.cos(), Vec3::new(t.sin(), -t.cos(), 0.0)));
            }
            for i in 0..=half {
                let t = core::f32::consts::FRAC_PI_2 + i as f32 / half as f32 * core::f32::consts::FRAC_PI_2;
                prof.push((0.5 * t.sin(), 0.5 - 0.5 * t.cos(), Vec3::new(t.sin(), -t.cos(), 0.0)));
            }
            let (v, n, uv, idx) = lathe(&prof, 24);
            build_mesh("Capsule", v, n, uv, idx)
        }
        PrimitiveType::Cylinder => {
            let (mut v, mut n, mut uv, mut idx) = lathe(&[(0.5, -1.0, Vec3::X), (0.5, 1.0, Vec3::X)], 24);
            for (y, ny) in [(-1.0f32, -1.0f32), (1.0, 1.0)] {
                let c = v.len() as u32;
                v.push(Vec3::new(0.0, y, 0.0));
                n.push(Vec3::new(0.0, ny, 0.0));
                uv.push([0.5, 0.5]);
                for s in 0..=24u32 {
                    let a = s as f32 / 24.0 * core::f32::consts::TAU;
                    v.push(Vec3::new(0.5 * a.cos(), y, 0.5 * a.sin()));
                    n.push(Vec3::new(0.0, ny, 0.0));
                    uv.push([0.5 + 0.5 * a.cos(), 0.5 + 0.5 * a.sin()]);
                }
                for s in 0..24u32 { idx.extend_from_slice(&[c, c + 1 + s, c + 2 + s]); }
            }
            build_mesh("Cylinder", v, n, uv, idx)
        }
        PrimitiveType::Plane => {
            let (mut v, mut n, mut uv, mut idx) = (Vec::new(), Vec::new(), Vec::new(), Vec::new());
            for j in 0..=10u32 {
                for i in 0..=10u32 {
                    v.push(Vec3::new(5.0 - i as f32, 0.0, 5.0 - j as f32));
                    n.push(Vec3::Y);
                    // Unity's Plane: uv (0, 0) at the +X +Z corner (u = (5 - x) / 10, v = (5 - z) / 10).
                    uv.push([i as f32 / 10.0, j as f32 / 10.0]);
                }
            }
            for j in 0..10u32 {
                for i in 0..10u32 {
                    let (a, b, c, d) = (j * 11 + i, j * 11 + i + 1, (j + 1) * 11 + i, (j + 1) * 11 + i + 1);
                    idx.extend_from_slice(&[a, b, c, b, d, c]);
                }
            }
            build_mesh("Plane", v, n, uv, idx)
        }
        PrimitiveType::Quad => {
            let v = vec![Vec3::new(-0.5, -0.5, 0.0), Vec3::new(0.5, -0.5, 0.0), Vec3::new(-0.5, 0.5, 0.0), Vec3::new(0.5, 0.5, 0.0)];
            build_mesh("Quad", v, vec![-Vec3::Z; 4], vec![[0.0, 0.0], [1.0, 0.0], [0.0, 1.0], [1.0, 1.0]], vec![0, 3, 1, 3, 0, 2])
        }
    };
    PRIMITIVE_MESHES.with(|p| p.borrow_mut().push((kind, m.clone())));
    m
}

/// `GameObject.CreatePrimitive(type)`: MeshFilter + MeshRenderer (Default-Material) + the matching
/// collider (Box / Sphere / Capsule; Cylinder gets a Capsule like Unity; Plane / Quad a MeshCollider).
pub fn create_primitive(kind: PrimitiveType) -> Gc<GameObject> {
    let name = match kind {
        PrimitiveType::Sphere => "Sphere",
        PrimitiveType::Capsule => "Capsule",
        PrimitiveType::Cylinder => "Cylinder",
        PrimitiveType::Cube => "Cube",
        PrimitiveType::Plane => "Plane",
        PrimitiveType::Quad => "Quad",
    };
    let go = GameObject::new(name);
    let mesh = primitive_mesh(kind);
    super::scene::add_component(&go, MeshFilter::new(Some(mesh.clone())));
    let mut r = MeshRenderer::empty();
    r.materials.push(assets::default_material());
    super::scene::add_component(&go, r);
    let col = match kind {
        PrimitiveType::Cube => Collider::new_box(Vec3::ZERO, Vec3::ONE),
        PrimitiveType::Sphere => Collider::new_sphere(Vec3::ZERO, 0.5),
        PrimitiveType::Capsule | PrimitiveType::Cylinder => Collider::new_capsule(Vec3::ZERO, 0.5, 2.0, 1),
        PrimitiveType::Plane | PrimitiveType::Quad => Collider::new_mesh(mesh, false),
    };
    super::scene::add_component(&go, col);
    go
}

/// RenderSettings.sun of the active scene (assets.rs apply_settings_sun).
pub fn set_render_settings_sun(l: Option<&Gc<Light>>) { SUN.with(|s| *s.borrow_mut() = l.map(|l| l.downgrade())); }
pub fn render_settings_sun() -> Option<Gc<Light>> { SUN.with(|s| s.borrow().as_ref().and_then(|w| w.upgrade())) }

/// Every live Light (enabled, active).
pub fn lights() -> Vec<Gc<Light>> {
    LIGHTS.with(|l| {
        let mut l = l.borrow_mut();
        l.retain(|w| w.upgrade().map(|x| !x.base.destroyed).unwrap_or(false));
        l.iter().filter_map(|w| w.upgrade()).filter(|x| x.live()).collect()
    })
}

/// Scene lights -> the shader globals for one camera. Nothing changes when no Light exists (DEV modes
/// set the globals themselves). PORT: spot lights are lit as point lights (no cone), one point light per
/// camera (the nearest one in range), no shadows.
pub fn apply_lights(g: &mut Globals, cam_pos: Vec3, _cam_mask: u32) {
    let any = LIGHTS.with(|l| l.borrow().iter().any(|w| w.upgrade().map(|x| !x.base.destroyed).unwrap_or(false)));
    // No Light in the scene: Unity's base pass gets a black _LightColor0 (BTB1's PlayScene has none; the lit
    // Diffuse then shows only its ambient term). The Globals default sun is a DEV value, not Unity's.
    g.sun2_color = Vec4::ZERO;
    if !any {
        g.sun_color = Vec4::new(0.0, 0.0, 0.0, 1.0);
        return;
    }
    let all = lights();
    let sun = SUN.with(|s| s.borrow().as_ref().and_then(|w| w.upgrade())).filter(|l| l.live() && l.kind == 1).or_else(|| {
        all.iter().filter(|l| l.kind == 1).max_by(|a, b| a.intensity.partial_cmp(&b.intensity).unwrap_or(core::cmp::Ordering::Equal)).cloned()
    });
    match &sun {
        Some(li) => {
            let t = li.base.transform();
            g.sun_dir = -(t.rotation() * Vec3::Z);
            g.sun_color = (li.color * li.intensity).truncate().extend(1.0);
        }
        None => g.sun_color = Vec4::new(0.0, 0.0, 0.0, 1.0),
    }
    // A second directional light (BTB2's PlayScene: "Primary Light" 0.5 + "Secondary Light" 0.2): the
    // brightest other live directional one.
    // PORT: Unity 4 (pixelLightCount 1 on the game's quality levels) folds a non-important directional light
    // into the base pass's spherical harmonics; here it is lit per pixel like the main one (Lambert * 2), which
    // matches the SH result on the lit side and leaves out the SH's small wrap onto the unlit side.
    let sun2 = all
        .iter()
        .filter(|l| l.kind == 1 && sun.as_ref().map_or(true, |s| !Gc::ptr_eq(s, l)))
        .max_by(|a, b| a.intensity.partial_cmp(&b.intensity).unwrap_or(core::cmp::Ordering::Equal));
    if let Some(li) = sun2 {
        g.sun2_dir = -(li.base.transform().rotation() * Vec3::Z);
        g.sun2_color = (li.color * li.intensity).truncate().extend(1.0);
    }
    // Point/spot lights are chosen per renderer (render.rs ObjLights, Unity's per-object forward light
    // selection); the camera-wide globals carry none.
    let _ = cam_pos;
    g.point_light_pos = Vec4::ZERO;
    g.point_light_color = Vec4::ZERO;
}

/// One point or spot light (spots drawn as points) for render.rs's per-renderer selection.
#[derive(Clone, Copy)]
pub struct PointLight {
    pub pos: Vec3,
    pub range: f32,
    /// colour * intensity (gamma, as _LightColor0)
    pub color: Vec3,
    pub culling_mask: u32,
}

/// The live point and spot lights a camera with `cam_mask` can show.
pub fn point_lights(cam_mask: u32) -> Vec<PointLight> {
    lights()
        .iter()
        .filter(|l| (l.kind == 0 || l.kind == 2) && l.culling_mask & cam_mask != 0 && l.range > 0.0 && l.intensity > 0.0)
        .map(|l| PointLight { pos: l.base.transform().position(), range: l.range, color: (l.color * l.intensity).truncate(), culling_mask: l.culling_mask })
        .collect()
}

// ---------------------------------------------------------------- particles

fn create_ps() -> CompSlot { CompSlot::of(&Gc::new(particles::ParticleSystem::default())) }
fn load_ps(slot: &CompSlot, f: &Value, cx: &LoadCtx) {
    let Some(g) = Gc::<particles::ParticleSystem>::from_any(&slot.any) else { return };
    let s = g.m();
    let base = std::mem::take(&mut s.base);
    // A parent system loaded earlier may already have marked this one as its sub-emitter.
    let was_sub = s.is_sub_emitter;
    *s = particles::ParticleSystem::from_yaml(&f.to_node());
    s.base = base;
    if was_sub {
        s.is_sub_emitter = true;
        s.main.simulation_space = particles::SimulationSpace::World;
    }
    // Object references (Unity 4 CollisionModule planes, SubModule emitters).
    let cm = f.get("CollisionModule");
    // A plane may be a Transform of another prefab asset (BTB2's fire alarm water collides with Ground.prefab's root).
    let planes: Vec<Gc<Transform>> = (0..6).filter_map(|k| cx.transform_any(cm.get(&format!("plane{k}")))).collect();
    let sm = f.get("SubModule");
    let subs = |a: &str| -> Vec<Gc<particles::ParticleSystem>> {
        [a.to_string(), format!("{a}1")].iter().filter_map(|k| cx.component::<particles::ParticleSystem>(sm.get(k))).filter(|p| !Gc::ptr_eq(p, &g)).collect()
    };
    let (birth, collision, death) = (subs("subEmitterBirth"), subs("subEmitterCollision"), subs("subEmitterDeath"));
    g.m().resolve_refs(planes, birth, collision, death);
}
fn create_psr() -> CompSlot { CompSlot::of(&Gc::new(particles::ParticleSystemRenderer::default())) }
fn load_psr(slot: &CompSlot, f: &Value, cx: &LoadCtx) {
    let Some(g) = Gc::<particles::ParticleSystemRenderer>::from_any(&slot.any) else { return };
    let mats: Vec<Option<Gc<Material>>> = f.get("m_Materials").seq().iter().map(|m| cx.material(m)).collect();
    let mesh = cx.render_mesh(f.get("m_Mesh"));
    let s = g.m();
    let base = std::mem::take(&mut s.base);
    *s = particles::ParticleSystemRenderer::from_yaml(&f.to_node(), mats, mesh);
    s.base = base;
}

// ---------------------------------------------------------------- animation

fn create_animation() -> CompSlot { CompSlot::of(&Gc::new(animation::Animation::new())) }
/// Legacy `Animation` (class 111): its clips are AnimationClip assets (class 74) in the pack.
fn load_animation(slot: &CompSlot, f: &Value, _cx: &LoadCtx) {
    let Some(g) = Gc::<animation::Animation>::from_any(&slot.any) else { return };
    let s = g.m();
    s.clips = f.get("m_Animations").seq().iter().filter_map(|v| v.obj_ref()).filter_map(animation::legacy_clip).collect();
    s.clip = f.get("m_Animation").obj_ref().and_then(animation::legacy_clip);
    if let Some(c) = &s.clip {
        if !s.clips.iter().any(|x| Gc::ptr_eq(x, c)) { s.clips.push(c.clone()); }
    }
    s.wrap_mode = animation::wrap_mode_from_unity(f.get("m_WrapMode").i32());
    s.play_automatically = f.get("m_PlayAutomatically").bool();
}

fn create_animator() -> CompSlot { CompSlot::of(&Gc::new(animation::Animator::new(None))) }
fn load_animator(slot: &CompSlot, f: &Value, _cx: &LoadCtx) {
    let Some(g) = Gc::<animation::Animator>::from_any(&slot.any) else { return };
    let s = g.m();
    // PORT: no AnimatorController asset is converted (every Animator in the shipped data has m_Controller 0).
    if f.get("m_Controller").obj_ref().is_some() { crate::warn!("Animator on '{}': controller assets are not converted", s.base.game_object().name); }
    s.culling_mode = f.get("m_CullingMode").i32();
    s.apply_root_motion = f.get("m_ApplyRootMotion").bool();
}

// ---------------------------------------------------------------- UI (Canvas + CanvasRenderer)

fn create_canvas() -> CompSlot { CompSlot::of(&Gc::new(ui::Canvas::default())) }
fn load_canvas(slot: &CompSlot, f: &Value, cx: &LoadCtx) {
    let Some(g) = Gc::<ui::Canvas>::from_any(&slot.any) else { return };
    let s = g.m();
    s.render_mode = ui::RenderMode::from_i32(f.get("m_RenderMode").i32());
    s.world_camera = cx.component::<Camera>(f.get("m_Camera")).map(|c| c.downgrade());
    s.plane_distance = f.get("m_PlaneDistance").f32();
    s.pixel_perfect = f.get("m_PixelPerfect").bool();
    s.override_sorting = f.get("m_OverrideSorting").bool();
    s.sorting_order = f.get("m_SortingOrder").i32();
}

#[derive(Default, Clone)]
pub struct CanvasRenderer {
    pub base: Base,
    pub cull_transparent_mesh: bool,
}
impl Component for CanvasRenderer {
    crate::component_base!(CanvasRenderer, 0);
    fn clone_box(&self) -> Option<Box<dyn Component>> { Some(Box::new(CanvasRenderer { base: fresh(&self.base), ..self.clone() })) }
}
impl LoadFields for CanvasRenderer {
    fn load_fields(self: &Gc<Self>, f: &Value, _cx: &LoadCtx) {
        self.m().cull_transparent_mesh = f.get("m_CullTransparentMesh").bool();
    }
}

// ---------------------------------------------------------------- audio

fn curve(v: &Value) -> AnimationCurve { AnimationCurve::from_yaml(&v.to_node()) }

fn create_audio_source() -> CompSlot { CompSlot::of(&Gc::new(audio::AudioSource::new())) }
fn load_audio_source(slot: &CompSlot, f: &Value, cx: &LoadCtx) {
    let Some(g) = Gc::<audio::AudioSource>::from_any(&slot.any) else { return };
    g.set_clip(cx.clip(f.get("m_audioClip")));
    let s = g.m();
    // PORT: AudioMixer groups are not loaded from the pack yet (one mixer asset, see NOTES.md).
    s.play_on_awake = f.get("m_PlayOnAwake").bool();
    s.volume = f.get("m_Volume").f32();
    s.pitch = f.get("m_Pitch").f32();
    s.loop_ = f.get("Loop").bool();
    s.mute = f.get("Mute").bool();
    s.spatialize = f.get("Spatialize").bool();
    s.spatialize_post_effects = f.get("SpatializePostEffects").bool();
    s.priority = f.get("Priority").i32();
    s.doppler_level = f.get("DopplerLevel").f32();
    s.min_distance = f.get("MinDistance").f32();
    s.max_distance = f.get("MaxDistance").f32();
    s.pan_stereo = f.get("Pan2D").f32();
    s.rolloff_mode = match f.get("rolloffMode").i32() { 1 => audio::AudioRolloffMode::Linear, 2 => audio::AudioRolloffMode::Custom, _ => audio::AudioRolloffMode::Logarithmic };
    s.bypass_effects = f.get("BypassEffects").bool();
    s.bypass_listener_effects = f.get("BypassListenerEffects").bool();
    s.bypass_reverb_zones = f.get("BypassReverbZones").bool();
    for (k, c) in [
        ("rolloffCustomCurve", &mut s.rolloff_custom_curve),
        ("panLevelCustomCurve", &mut s.pan_level_custom_curve),
        ("spreadCustomCurve", &mut s.spread_custom_curve),
        ("reverbZoneMixCustomCurve", &mut s.reverb_zone_mix_custom_curve),
    ] {
        let v = f.get(k);
        if !v.get("m_Curve").seq().is_empty() { *c = curve(v); }
    }
}

fn reverb_params(f: &Value, zone: bool) -> audio::ReverbParams {
    let mut p = audio::ReverbParams::default();
    if !zone { p.dry_level = f.get("m_DryLevel").f32(); }
    p.room = f.get("m_Room").f32();
    p.room_hf = f.get("m_RoomHF").f32();
    p.room_lf = f.get("m_RoomLF").f32();
    p.decay_time = f.get("m_DecayTime").f32();
    p.decay_hf_ratio = f.get("m_DecayHFRatio").f32();
    p.reflections_level = f.get(if zone { "m_Reflections" } else { "m_ReflectionsLevel" }).f32();
    p.reflections_delay = f.get("m_ReflectionsDelay").f32();
    p.reverb_level = f.get(if zone { "m_Reverb" } else { "m_ReverbLevel" }).f32();
    p.reverb_delay = f.get("m_ReverbDelay").f32();
    p.hf_reference = f.get("m_HFReference").f32();
    p.lf_reference = f.get("m_LFReference").f32();
    p.diffusion = f.get("m_Diffusion").f32();
    p.density = f.get("m_Density").f32();
    p
}
fn create_reverb_filter() -> CompSlot { CompSlot::of(&Gc::new(audio::AudioReverbFilter::default())) }
fn load_reverb_filter(slot: &CompSlot, f: &Value, _cx: &LoadCtx) {
    let Some(g) = Gc::<audio::AudioReverbFilter>::from_any(&slot.any) else { return };
    let s = g.m();
    s.set_reverb_preset(f.get("m_ReverbPreset").i32());
    s.params = reverb_params(f, false);
}
fn create_reverb_zone() -> CompSlot { CompSlot::of(&Gc::new(audio::AudioReverbZone::default())) }
fn load_reverb_zone(slot: &CompSlot, f: &Value, _cx: &LoadCtx) {
    let Some(g) = Gc::<audio::AudioReverbZone>::from_any(&slot.any) else { return };
    let s = g.m();
    s.min_distance = f.get("m_MinDistance").f32();
    s.max_distance = f.get("m_MaxDistance").f32();
    s.set_reverb_preset(f.get("m_ReverbPreset").i32());
    s.params = reverb_params(f, true);
}
fn create_lowpass() -> CompSlot { CompSlot::of(&Gc::new(audio::AudioLowPassFilter::default())) }
fn load_lowpass(slot: &CompSlot, f: &Value, _cx: &LoadCtx) {
    let Some(g) = Gc::<audio::AudioLowPassFilter>::from_any(&slot.any) else { return };
    let s = g.m();
    s.lowpass_resonance_q = f.get("m_LowpassResonanceQ").f32();
    // PORT: cutoffFrequency is serialized as lowpassLevelCustomCurve (first key, normalised by 22 kHz).
    let c = curve(f.get("lowpassLevelCustomCurve"));
    if !c.keys.is_empty() { s.cutoff_frequency = c.constant_value() * 22000.0; }
}
fn create_listener() -> CompSlot { CompSlot::of(&Gc::new(audio::AudioListener::new())) }
fn load_nothing(_slot: &CompSlot, _f: &Value, _cx: &LoadCtx) {}

// ---------------------------------------------------------------- physics (the real engine::physics types)

fn create_rigidbody() -> CompSlot {
    CompSlot::of(&Gc::new(Rigidbody::new()))
}
fn load_rigidbody(slot: &CompSlot, f: &Value, _cx: &LoadCtx) {
    use super::physics::{CollisionDetectionMode, RigidbodyInterpolation};
    let Some(g) = Gc::<Rigidbody>::from_any(&slot.any) else { return };
    let s = g.m();
    s.mass = f.get("m_Mass").f32();
    s.drag = f.get("m_Drag").f32();
    s.angular_drag = f.get("m_AngularDrag").f32();
    s.use_gravity = f.get("m_UseGravity").bool();
    s.is_kinematic = f.get("m_IsKinematic").bool();
    s.constraints = f.get("m_Constraints").i32().max(0) as u32;
    s.interpolation = match f.get("m_Interpolate").i32() {
        1 => RigidbodyInterpolation::Interpolate,
        2 => RigidbodyInterpolation::Extrapolate,
        _ => RigidbodyInterpolation::None,
    };
    s.collision_detection_mode = match f.get("m_CollisionDetection").i32() {
        1 => CollisionDetectionMode::Continuous,
        2 => CollisionDetectionMode::ContinuousDynamic,
        3 => CollisionDetectionMode::ContinuousSpeculative,
        _ => CollisionDetectionMode::Discrete,
    };
}

/// Rigidbody fields as serialized (also on physics::Rigidbody now; kept for callers of the raw values).
pub struct RigidbodyExtra {
    /// 0 None, 1 Interpolate, 2 Extrapolate
    pub interpolate: i32,
    /// RigidbodyConstraints bits (2 freeze pos x ... 64 freeze rot z)
    pub constraints: i32,
    /// 0 Discrete, 1 Continuous, 2 ContinuousDynamic, 3 ContinuousSpeculative
    pub collision_detection: i32,
}
pub fn rigidbody_extra(c: &CompSlot) -> Option<RigidbodyExtra> {
    let (file, i) = assets::serialized_fields(c)?;
    let f = &file.objs[i as usize].value;
    Some(RigidbodyExtra { interpolate: f.get("m_Interpolate").i32(), constraints: f.get("m_Constraints").i32(), collision_detection: f.get("m_CollisionDetection").i32() })
}

fn create_collider() -> CompSlot {
    let mut c = Collider::new_box(Vec3::ZERO, Vec3::ONE);
    c.shape = ColliderShape::Mesh;
    CompSlot::of(&Gc::new(c))
}
fn load_collider(slot: &CompSlot, f: &Value, cx: &LoadCtx) {
    let Some(g) = Gc::<Collider>::from_any(&slot.any) else { return };
    let s = g.m();
    s.is_trigger = f.get("m_IsTrigger").bool();
    let class = assets::serialized_fields(slot).map(|(fl, i)| fl.objs[i as usize].class_id).unwrap_or(0);
    s.shape = match class {
        65 => ColliderShape::Box { center: f.get("m_Center").vec3(), size: f.get("m_Size").vec3() },
        135 => ColliderShape::Sphere { center: f.get("m_Center").vec3(), radius: f.get("m_Radius").f32() },
        136 => ColliderShape::Capsule { center: f.get("m_Center").vec3(), radius: f.get("m_Radius").f32(), height: f.get("m_Height").f32(), direction: f.get("m_Direction").i32() as u8 },
        _ => ColliderShape::Mesh,
    };
    if class == 64 {
        s.mesh = cx.render_mesh(f.get("m_Mesh"));
        s.convex = f.get("m_Convex").bool();
        s.smooth_sphere_collisions = f.get("m_SmoothSphereCollisions").bool();
    }
    if let Some(m) = cx.physic_material(f.get("m_Material")) { s.shared_material = Some(m); }
}
/// The PhysicMaterial asset of a loaded collider (m_Material), raw values.
pub fn collider_material(c: &CompSlot) -> Option<PhysicMaterial> {
    let (file, i) = assets::serialized_fields(c)?;
    let r = file.objs[i as usize].value.get("m_Material").obj_ref()?;
    let (mf, mi) = assets::object(r)?;
    let v = &mf.objs[mi as usize].value;
    Some(PhysicMaterial {
        name: v.get("m_Name").str(),
        dynamic_friction: v.get("dynamicFriction").f32(),
        static_friction: v.get("staticFriction").f32(),
        bounciness: v.get("bounciness").f32(),
        friction_combine: v.get("frictionCombine").i32(),
        bounce_combine: v.get("bounceCombine").i32(),
    })
}
pub struct PhysicMaterial {
    pub name: String,
    pub dynamic_friction: f32,
    pub static_friction: f32,
    pub bounciness: f32,
    pub friction_combine: i32,
    pub bounce_combine: i32,
}

fn drive(v: &Value) -> pj::JointDrive {
    pj::JointDrive { position_spring: v.get("positionSpring").f32(), position_damper: v.get("positionDamper").f32(), maximum_force: v.get("maximumForce").f32() }
}
fn soft(v: &Value) -> pj::SoftJointLimit { pj::SoftJointLimit { limit: v.get("limit").f32(), bounciness: v.get("bounciness").f32(), contact_distance: v.get("contactDistance").f32() } }
fn soft_spring(v: &Value) -> pj::SoftJointLimitSpring { pj::SoftJointLimitSpring { spring: v.get("spring").f32(), damper: v.get("damper").f32() } }
fn motion(v: &Value) -> ConfigurableJointMotion { ConfigurableJointMotion::from_i32(v.i32()) }

/// The fields every Joint serializes.
macro_rules! joint_common {
    ($s:expr, $f:expr, $cx:expr) => {{
        $s.connected_body = $cx.component::<Rigidbody>($f.get("m_ConnectedBody"));
        $s.anchor = $f.get("m_Anchor").vec3();
        // Unity 4 (PhysX 2) serializes none of autoConfigureConnectedAnchor / connectedAnchor / mass scales /
        // enablePreprocessing: the connected anchor was always computed and the scales were 1.
        $s.auto_configure_connected_anchor = if $f.has("m_AutoConfigureConnectedAnchor") { $f.get("m_AutoConfigureConnectedAnchor").bool() } else { true };
        $s.connected_anchor = $f.get("m_ConnectedAnchor").vec3();
        $s.break_force = $f.get("m_BreakForce").f32();
        $s.break_torque = $f.get("m_BreakTorque").f32();
        $s.enable_collision = $f.get("m_EnableCollision").bool();
        $s.enable_preprocessing = if $f.has("m_EnablePreprocessing") { $f.get("m_EnablePreprocessing").bool() } else { true };
        $s.mass_scale = if $f.has("m_MassScale") { $f.get("m_MassScale").f32() } else { 1.0 };
        $s.connected_mass_scale = if $f.has("m_ConnectedMassScale") { $f.get("m_ConnectedMassScale").f32() } else { 1.0 };
    }};
}

fn create_cfg() -> CompSlot { CompSlot::of(&Gc::new(pj::ConfigurableJoint::new())) }
fn load_cfg(slot: &CompSlot, f: &Value, cx: &LoadCtx) {
    let Some(g) = Gc::<pj::ConfigurableJoint>::from_any(&slot.any) else { return };
    let s = g.m();
    joint_common!(s, f, cx);
    s.axis = f.get("m_Axis").vec3();
    s.secondary_axis = f.get("m_SecondaryAxis").vec3();
    s.x_motion = motion(f.get("m_XMotion"));
    s.y_motion = motion(f.get("m_YMotion"));
    s.z_motion = motion(f.get("m_ZMotion"));
    s.angular_x_motion = motion(f.get("m_AngularXMotion"));
    s.angular_y_motion = motion(f.get("m_AngularYMotion"));
    s.angular_z_motion = motion(f.get("m_AngularZMotion"));
    // Unity 4: no *LimitSpring fields; each SoftJointLimit carries its own spring/damper (what Unity 5's upgrade
    // moved into linearLimitSpring / angularXLimitSpring / angularYZLimitSpring).
    let u4 = !f.has("m_LinearLimitSpring");
    s.linear_limit_spring = soft_spring(f.get(if u4 { "m_LinearLimit" } else { "m_LinearLimitSpring" }));
    s.linear_limit = soft(f.get("m_LinearLimit"));
    s.angular_x_limit_spring = soft_spring(f.get(if u4 { "m_LowAngularXLimit" } else { "m_AngularXLimitSpring" }));
    s.low_angular_x_limit = soft(f.get("m_LowAngularXLimit"));
    s.high_angular_x_limit = soft(f.get("m_HighAngularXLimit"));
    // PORT: Unity 4 has separate Y and Z limit springs; the newer joint (and the engine) has one for both: the
    // limited axis' spring is used (Z when both are limited, as BTB1's boss joints only limit Z).
    s.angular_yz_limit_spring = if u4 {
        let z_limited = f.get("m_AngularZMotion").i32() == 1;
        soft_spring(f.get(if z_limited { "m_AngularZLimit" } else { "m_AngularYLimit" }))
    } else { soft_spring(f.get("m_AngularYZLimitSpring")) };
    s.angular_y_limit = soft(f.get("m_AngularYLimit"));
    s.angular_z_limit = soft(f.get("m_AngularZLimit"));
    s.target_position = f.get("m_TargetPosition").vec3();
    s.target_velocity = f.get("m_TargetVelocity").vec3();
    s.x_drive = drive(f.get("m_XDrive"));
    s.y_drive = drive(f.get("m_YDrive"));
    s.z_drive = drive(f.get("m_ZDrive"));
    s.target_rotation = f.get("m_TargetRotation").quat();
    s.target_angular_velocity = f.get("m_TargetAngularVelocity").vec3();
    s.rotation_drive_mode = if f.get("m_RotationDriveMode").i32() == 1 { pj::RotationDriveMode::Slerp } else { pj::RotationDriveMode::XYAndZ };
    s.angular_x_drive = drive(f.get("m_AngularXDrive"));
    s.angular_yz_drive = drive(f.get("m_AngularYZDrive"));
    s.slerp_drive = drive(f.get("m_SlerpDrive"));
    s.projection_mode = match f.get("m_ProjectionMode").i32() { 1 => pj::JointProjectionMode::PositionAndRotation, 2 => pj::JointProjectionMode::PositionOnly, _ => pj::JointProjectionMode::None };
    s.projection_distance = f.get("m_ProjectionDistance").f32();
    s.projection_angle = f.get("m_ProjectionAngle").f32();
    s.configured_in_world_space = f.get("m_ConfiguredInWorldSpace").bool();
    s.swap_bodies = f.get("m_SwapBodies").bool();
}

fn create_char() -> CompSlot { CompSlot::of(&Gc::new(pj::CharacterJoint::new())) }
fn load_char(slot: &CompSlot, f: &Value, cx: &LoadCtx) {
    let Some(g) = Gc::<pj::CharacterJoint>::from_any(&slot.any) else { return };
    let s = g.m();
    joint_common!(s, f, cx);
    s.axis = f.get("m_Axis").vec3();
    s.swing_axis = f.get("m_SwingAxis").vec3();
    s.twist_limit_spring = soft_spring(f.get("m_TwistLimitSpring"));
    s.low_twist_limit = soft(f.get("m_LowTwistLimit"));
    s.high_twist_limit = soft(f.get("m_HighTwistLimit"));
    s.swing_limit_spring = soft_spring(f.get("m_SwingLimitSpring"));
    s.swing1_limit = soft(f.get("m_Swing1Limit"));
    s.swing2_limit = soft(f.get("m_Swing2Limit"));
    s.enable_projection = f.get("m_EnableProjection").bool();
    s.projection_distance = f.get("m_ProjectionDistance").f32();
    s.projection_angle = f.get("m_ProjectionAngle").f32();
}

fn create_hinge() -> CompSlot { CompSlot::of(&Gc::new(pj::HingeJoint::new())) }
fn load_hinge(slot: &CompSlot, f: &Value, cx: &LoadCtx) {
    let Some(g) = Gc::<pj::HingeJoint>::from_any(&slot.any) else { return };
    let s = g.m();
    joint_common!(s, f, cx);
    s.axis = f.get("m_Axis").vec3();
    s.use_spring = f.get("m_UseSpring").bool();
    let sp = f.get("m_Spring");
    s.spring = pj::JointSpring { spring: sp.get("spring").f32(), damper: sp.get("damper").f32(), target_position: sp.get("targetPosition").f32() };
    s.use_motor = f.get("m_UseMotor").bool();
    let m = f.get("m_Motor");
    s.motor = pj::JointMotor { target_velocity: m.get("targetVelocity").f32(), force: m.get("force").f32(), free_spin: m.get("freeSpin").bool() };
    s.use_limits = f.get("m_UseLimits").bool();
    let l = f.get("m_Limits");
    // Unity 4 JointLimits have minBounce / maxBounce instead of one bounciness.
    // PORT: PhysX 3 has one restitution per limit; the larger of the two is used.
    let bounciness = if l.has("bounciness") { l.get("bounciness").f32() } else { l.get("minBounce").f32().max(l.get("maxBounce").f32()) };
    s.limits = pj::JointLimits { min: l.get("min").f32(), max: l.get("max").f32(), bounciness, bounce_min_velocity: l.get("bounceMinVelocity").f32(), contact_distance: l.get("contactDistance").f32() };
}

fn create_fixed() -> CompSlot { CompSlot::of(&Gc::new(pj::FixedJoint::new())) }
fn load_fixed(slot: &CompSlot, f: &Value, cx: &LoadCtx) {
    let Some(g) = Gc::<pj::FixedJoint>::from_any(&slot.any) else { return };
    let s = g.m();
    joint_common!(s, f, cx);
}

fn create_spring() -> CompSlot { CompSlot::of(&Gc::new(pj::SpringJoint::new())) }
fn load_spring(slot: &CompSlot, f: &Value, cx: &LoadCtx) {
    let Some(g) = Gc::<pj::SpringJoint>::from_any(&slot.any) else { return };
    let s = g.m();
    joint_common!(s, f, cx);
    s.spring = f.get("m_Spring").f32();
    s.damper = f.get("m_Damper").f32();
    s.min_distance = f.get("m_MinDistance").f32();
    s.max_distance = f.get("m_MaxDistance").f32();
    s.tolerance = f.get("m_Tolerance").f32();
}

// ---------------------------------------------------------------- UI scripts (UnityEngine.UI, TMPro)

fn graphic(f: &Value) -> ui::graphic::GraphicBase {
    let mut g = ui::graphic::GraphicBase::default();
    g.color = f.get("m_Color").color();
    g.raycast_target = f.get("m_RaycastTarget").bool();
    g.raycast_padding = f.get("m_RaycastPadding").vec4();
    g.maskable = f.get("m_Maskable").bool();
    g
}

fn selectable(f: &Value, cx: &LoadCtx) -> ui::selectable::Selectable {
    use ui::selectable::{ColorBlock, Navigation, NavigationMode, Selectable, SpriteState, Transition};
    let n = f.get("m_Navigation");
    let c = f.get("m_Colors");
    let sp = f.get("m_SpriteState");
    let mut s = Selectable::default();
    s.navigation = Navigation {
        mode: NavigationMode::from_i32(n.get("m_Mode").i32()),
        wrap_around: n.get("m_WrapAround").bool(),
        select_on_up: cx.weak_go(n.get("m_SelectOnUp")),
        select_on_down: cx.weak_go(n.get("m_SelectOnDown")),
        select_on_left: cx.weak_go(n.get("m_SelectOnLeft")),
        select_on_right: cx.weak_go(n.get("m_SelectOnRight")),
    };
    s.transition = match f.get("m_Transition").i32() { 0 => Transition::None, 2 => Transition::SpriteSwap, 3 => Transition::Animation, _ => Transition::ColorTint };
    s.colors = ColorBlock {
        normal: c.get("m_NormalColor").color(),
        highlighted: c.get("m_HighlightedColor").color(),
        pressed: c.get("m_PressedColor").color(),
        selected: c.get("m_SelectedColor").color(),
        disabled: c.get("m_DisabledColor").color(),
        color_multiplier: c.get("m_ColorMultiplier").f32(),
        fade_duration: c.get("m_FadeDuration").f32(),
    };
    s.sprite_state = SpriteState {
        highlighted: cx.ui_sprite(sp.get("m_HighlightedSprite")),
        pressed: cx.ui_sprite(sp.get("m_PressedSprite")),
        selected: cx.ui_sprite(sp.get("m_SelectedSprite")),
        disabled: cx.ui_sprite(sp.get("m_DisabledSprite")),
    };
    s.interactable = f.get("m_Interactable").bool();
    s.target_graphic = cx.weak_go(f.get("m_TargetGraphic"));
    s
}

fn tmp_text(t: &mut ui::text::TmpText, f: &Value, cx: &LoadCtx) {
    use ui::text::{Overflow, TextAlignment};
    t.text = f.get("m_text").str();
    t.font = cx.font(f.get("m_fontAsset"));
    t.font_size = f.get("m_fontSize").f32();
    t.auto_size = f.get("m_enableAutoSizing").bool();
    t.font_size_min = f.get("m_fontSizeMin").f32();
    t.font_size_max = f.get("m_fontSizeMax").f32();
    t.font_style = f.get("m_fontStyle").u32();
    t.alignment = TextAlignment::from_serialized(f.get("m_textAlignment").u32(), f.get("m_HorizontalAlignment").u32(), f.get("m_VerticalAlignment").u32());
    t.word_wrapping = f.get("m_enableWordWrapping").bool();
    t.overflow = Overflow::from_i32(f.get("m_overflowMode").i32());
    t.character_spacing = f.get("m_characterSpacing").f32();
    t.word_spacing = f.get("m_wordSpacing").f32();
    t.line_spacing = f.get("m_lineSpacing").f32();
    t.paragraph_spacing = f.get("m_paragraphSpacing").f32();
    t.margin = f.get("m_margin").vec4();
    t.rich_text = f.get("m_isRichText").bool();
    if f.has("m_maxVisibleCharacters") { t.max_visible_characters = f.get("m_maxVisibleCharacters").i32(); }
    if f.has("m_maxVisibleLines") { t.max_visible_lines = f.get("m_maxVisibleLines").i32(); }
    t.first_visible_character = f.get("m_firstVisibleCharacter").i32();
    t.color = f.get("m_fontColor").color();
    t.extra_padding = f.get("m_enableExtraPadding").bool();
    // TMP vertex colour gradient (no preset asset is used by the game's texts: m_fontColorGradientPreset 0).
    t.vertex_gradient = if f.get("m_enableVertexGradient").bool() {
        let g = f.get("m_fontColorGradient");
        Some([g.get("bottomLeft").color(), g.get("topLeft").color(), g.get("topRight").color(), g.get("bottomRight").color()]
            .map(|c| Vec4::from(c)))
    } else { None };
    t.cache = None;
}

macro_rules! ui_factory {
    ($t:ty, $load:ident) => {
        Factory {
            create: || CompSlot::of(&Gc::new(<$t>::default())),
            load: |s: &CompSlot, f: &Value, cx: &LoadCtx| {
                if let Some(g) = Gc::<$t>::from_any(&s.any) { $load(&g, f, cx); }
            },
        }
    };
}

fn ld_image(g: &Gc<ui::Image>, f: &Value, cx: &LoadCtx) {
    use ui::graphic::{FillMethod, ImageType};
    let s = g.m();
    s.g = graphic(f);
    s.sprite = cx.ui_sprite(f.get("m_Sprite"));
    s.image_type = ImageType::from_i32(f.get("m_Type").i32());
    s.preserve_aspect = f.get("m_PreserveAspect").bool();
    s.fill_center = f.get("m_FillCenter").bool();
    s.fill_method = FillMethod::from_i32(f.get("m_FillMethod").i32());
    s.fill_amount = f.get("m_FillAmount").f32();
    s.fill_clockwise = f.get("m_FillClockwise").bool();
    s.fill_origin = f.get("m_FillOrigin").i32();
    if f.has("m_PixelsPerUnitMultiplier") { s.pixels_per_unit_multiplier = f.get("m_PixelsPerUnitMultiplier").f32(); }
}
fn ld_raw_image(g: &Gc<ui::RawImage>, f: &Value, cx: &LoadCtx) {
    let s = g.m();
    s.g = graphic(f);
    // A RenderTexture asset: the RawImage samples the render target its cameras draw into.
    s.texture = cx.tex(f.get("m_Texture")).or_else(|| f.get("m_Texture").obj_ref().and_then(render_texture_asset));
    let r = f.get("m_UVRect");
    s.uv_rect = ui::Rect { x: r.get("x").f32(), y: r.get("y").f32(), width: r.get("width").f32(), height: r.get("height").f32() };
}
fn ld_tmp_ugui(g: &Gc<ui::TextMeshProUgui>, f: &Value, cx: &LoadCtx) {
    let s = g.m();
    s.g = graphic(f);
    s.g.color = f.get("m_fontColor").color();
    tmp_text(&mut s.t, f, cx);
    s.t.is_orthographic = true;
}
fn ld_tmp_3d(g: &Gc<ui::TextMeshPro>, f: &Value, cx: &LoadCtx) {
    let s = g.m();
    tmp_text(&mut s.t, f, cx);
    s.t.is_orthographic = false;
}
fn ld_button(g: &Gc<ui::Button>, f: &Value, cx: &LoadCtx) {
    let s = g.m();
    s.sel = selectable(f, cx);
    s.on_click = ui::UnityEvent::from_value(f.get("m_OnClick"), cx);
}
fn ld_toggle(g: &Gc<ui::Toggle>, f: &Value, cx: &LoadCtx) {
    use ui::widgets::ToggleTransition;
    let s = g.m();
    s.sel = selectable(f, cx);
    s.toggle_transition = if f.get("toggleTransition").i32() == 0 { ToggleTransition::None } else { ToggleTransition::Fade };
    s.graphic = cx.weak_go(f.get("graphic"));
    s.group = cx.component::<ui::ToggleGroup>(f.get("m_Group"));
    s.is_on = f.get("m_IsOn").bool();
    s.on_value_changed = ui::UnityEvent::from_value(f.get("onValueChanged"), cx);
}
fn ld_slider(g: &Gc<ui::Slider>, f: &Value, cx: &LoadCtx) {
    let s = g.m();
    s.sel = selectable(f, cx);
    s.fill_rect = cx.transform(f.get("m_FillRect"));
    s.handle_rect = cx.transform(f.get("m_HandleRect"));
    s.direction = ui::widgets::Direction::from_i32(f.get("m_Direction").i32());
    s.min_value = f.get("m_MinValue").f32();
    s.max_value = f.get("m_MaxValue").f32();
    s.whole_numbers = f.get("m_WholeNumbers").bool();
    s.value = f.get("m_Value").f32();
    s.on_value_changed = ui::UnityEvent::from_value(f.get("m_OnValueChanged"), cx);
}
fn ld_scrollbar(g: &Gc<ui::Scrollbar>, f: &Value, cx: &LoadCtx) {
    let s = g.m();
    s.sel = selectable(f, cx);
    s.handle_rect = cx.transform(f.get("m_HandleRect"));
    s.direction = ui::widgets::Direction::from_i32(f.get("m_Direction").i32());
    s.value = f.get("m_Value").f32();
    s.size = f.get("m_Size").f32();
    s.number_of_steps = f.get("m_NumberOfSteps").i32();
    s.on_value_changed = ui::UnityEvent::from_value(f.get("m_OnValueChanged"), cx);
}
fn ld_scroll_rect(g: &Gc<ui::ScrollRect>, f: &Value, cx: &LoadCtx) {
    use ui::scroll::{MovementType, ScrollbarVisibility};
    let vis = |v: &Value| match v.i32() { 1 => ScrollbarVisibility::AutoHide, 2 => ScrollbarVisibility::AutoHideAndExpandViewport, _ => ScrollbarVisibility::Permanent };
    let s = g.m();
    s.content = cx.transform(f.get("m_Content"));
    s.horizontal = f.get("m_Horizontal").bool();
    s.vertical = f.get("m_Vertical").bool();
    s.movement_type = match f.get("m_MovementType").i32() { 0 => MovementType::Unrestricted, 2 => MovementType::Clamped, _ => MovementType::Elastic };
    s.elasticity = f.get("m_Elasticity").f32();
    s.inertia = f.get("m_Inertia").bool();
    s.deceleration_rate = f.get("m_DecelerationRate").f32();
    s.scroll_sensitivity = f.get("m_ScrollSensitivity").f32();
    s.viewport = cx.transform(f.get("m_Viewport"));
    s.horizontal_scrollbar = cx.component::<ui::Scrollbar>(f.get("m_HorizontalScrollbar"));
    s.vertical_scrollbar = cx.component::<ui::Scrollbar>(f.get("m_VerticalScrollbar"));
    s.horizontal_scrollbar_visibility = vis(f.get("m_HorizontalScrollbarVisibility"));
    s.vertical_scrollbar_visibility = vis(f.get("m_VerticalScrollbarVisibility"));
    s.horizontal_scrollbar_spacing = f.get("m_HorizontalScrollbarSpacing").f32();
    s.vertical_scrollbar_spacing = f.get("m_VerticalScrollbarSpacing").f32();
    s.on_value_changed = ui::UnityEvent::from_value(f.get("m_OnValueChanged"), cx);
}
fn ld_dropdown(g: &Gc<ui::TmpDropdown>, f: &Value, cx: &LoadCtx) {
    let s = g.m();
    s.sel = selectable(f, cx);
    s.template = cx.transform(f.get("m_Template"));
    s.caption_text = cx.weak_go(f.get("m_CaptionText"));
    s.caption_image = cx.weak_go(f.get("m_CaptionImage"));
    s.item_text = cx.weak_go(f.get("m_ItemText"));
    s.item_image = cx.weak_go(f.get("m_ItemImage"));
    s.options = f.get("m_Options").get("m_Options").seq().iter().map(|o| ui::dropdown::OptionData { text: o.get("m_Text").str(), image: cx.ui_sprite(o.get("m_Image")) }).collect();
    s.value = f.get("m_Value").i32();
    s.alpha_fade_speed = f.get("m_AlphaFadeSpeed").f32();
    s.on_value_changed = ui::UnityEvent::from_value(f.get("m_OnValueChanged"), cx);
}
fn ld_input(g: &Gc<ui::TmpInputField>, f: &Value, cx: &LoadCtx) {
    use ui::input_field::{ContentType, LineType};
    let s = g.m();
    s.sel = selectable(f, cx);
    s.text = f.get("m_Text").str();
    s.text_component = cx.weak_go(f.get("m_TextComponent"));
    s.placeholder = cx.weak_go(f.get("m_Placeholder"));
    s.content_type = ContentType::from_i32(f.get("m_ContentType").i32());
    s.line_type = match f.get("m_LineType").i32() { 1 => LineType::MultiLineSubmit, 2 => LineType::MultiLineNewline, _ => LineType::SingleLine };
    s.character_limit = f.get("m_CharacterLimit").i32();
    s.read_only = f.get("m_ReadOnly").bool();
    s.asterisk_char = char::from_u32(f.get("m_AsteriskChar").u32()).unwrap_or('*');
    s.on_value_changed = ui::UnityEvent::from_value(f.get("m_OnValueChanged"), cx);
    s.on_end_edit = ui::UnityEvent::from_value(f.get("m_OnEndEdit"), cx);
    s.on_submit = ui::UnityEvent::from_value(f.get("m_OnSubmit"), cx);
    s.on_select = ui::UnityEvent::from_value(f.get("m_OnSelect"), cx);
    s.on_deselect = ui::UnityEvent::from_value(f.get("m_OnDeselect"), cx);
}
fn ld_mask(g: &Gc<ui::Mask>, f: &Value, _cx: &LoadCtx) { g.m().show_mask_graphic = f.get("m_ShowMaskGraphic").bool(); }
fn ld_rect_mask(g: &Gc<ui::RectMask2D>, f: &Value, _cx: &LoadCtx) {
    let s = g.m();
    s.padding = f.get("m_Padding").vec4();
    s.softness = f.get("m_Softness").vec2();
}
fn ld_scaler(g: &Gc<ui::CanvasScaler>, f: &Value, _cx: &LoadCtx) {
    use ui::canvas::{ScaleMode, ScreenMatchMode};
    let s = g.m();
    s.ui_scale_mode = match f.get("m_UiScaleMode").i32() { 1 => ScaleMode::ScaleWithScreenSize, 2 => ScaleMode::ConstantPhysicalSize, _ => ScaleMode::ConstantPixelSize };
    s.scale_factor = f.get("m_ScaleFactor").f32();
    s.reference_resolution = f.get("m_ReferenceResolution").vec2();
    s.screen_match_mode = match f.get("m_ScreenMatchMode").i32() { 1 => ScreenMatchMode::Expand, 2 => ScreenMatchMode::Shrink, _ => ScreenMatchMode::MatchWidthOrHeight };
    s.match_width_or_height = f.get("m_MatchWidthOrHeight").f32();
    s.reference_pixels_per_unit = f.get("m_ReferencePixelsPerUnit").f32();
    s.dynamic_pixels_per_unit = f.get("m_DynamicPixelsPerUnit").f32();
}
fn ld_raycaster(g: &Gc<ui::GraphicRaycaster>, f: &Value, _cx: &LoadCtx) { g.m().ignore_reversed_graphics = f.get("m_IgnoreReversedGraphics").bool(); }
fn ld_event_system(g: &Gc<ui::EventSystem>, f: &Value, cx: &LoadCtx) {
    let s = g.m();
    s.first_selected = cx.weak_go(f.get("m_FirstSelected"));
    s.send_navigation_events = f.get("m_sendNavigationEvents").bool();
    s.pixel_drag_threshold = f.get("m_DragThreshold").f32();
}
fn ld_canvas_group(g: &Gc<ui::CanvasGroup>, f: &Value, _cx: &LoadCtx) {
    let s = g.m();
    s.alpha = f.get("m_Alpha").f32();
    s.interactable = f.get("m_Interactable").bool();
    s.blocks_raycasts = f.get("m_BlocksRaycasts").bool();
    s.ignore_parent_groups = f.get("m_IgnoreParentGroups").bool();
}
fn ld_toggle_group(g: &Gc<ui::ToggleGroup>, f: &Value, _cx: &LoadCtx) { g.m().allow_switch_off = f.get("m_AllowSwitchOff").bool(); }

/// Unity's own MonoBehaviours (by script class name) made as engine components.
pub fn engine_script_factories() -> Vec<(&'static str, Factory)> {
    vec![
        ("UnityEngine.UI.Image", ui_factory!(ui::Image, ld_image)),
        ("UnityEngine.UI.RawImage", ui_factory!(ui::RawImage, ld_raw_image)),
        ("TMPro.TextMeshProUGUI", ui_factory!(ui::TextMeshProUgui, ld_tmp_ugui)),
        ("TMPro.TextMeshPro", ui_factory!(ui::TextMeshPro, ld_tmp_3d)),
        ("UnityEngine.UI.Button", ui_factory!(ui::Button, ld_button)),
        ("UnityEngine.UI.Toggle", ui_factory!(ui::Toggle, ld_toggle)),
        ("UnityEngine.UI.ToggleGroup", ui_factory!(ui::ToggleGroup, ld_toggle_group)),
        ("UnityEngine.UI.Slider", ui_factory!(ui::Slider, ld_slider)),
        ("UnityEngine.UI.Scrollbar", ui_factory!(ui::Scrollbar, ld_scrollbar)),
        ("UnityEngine.UI.ScrollRect", ui_factory!(ui::ScrollRect, ld_scroll_rect)),
        ("TMPro.TMP_Dropdown", ui_factory!(ui::TmpDropdown, ld_dropdown)),
        ("TMPro.TMP_InputField", ui_factory!(ui::TmpInputField, ld_input)),
        ("UnityEngine.UI.Mask", ui_factory!(ui::Mask, ld_mask)),
        ("UnityEngine.UI.RectMask2D", ui_factory!(ui::RectMask2D, ld_rect_mask)),
        ("UnityEngine.UI.CanvasScaler", ui_factory!(ui::CanvasScaler, ld_scaler)),
        ("UnityEngine.UI.GraphicRaycaster", ui_factory!(ui::GraphicRaycaster, ld_raycaster)),
        ("UnityEngine.EventSystems.EventSystem", ui_factory!(ui::EventSystem, ld_event_system)),
        ("UnityEngine.CanvasGroup", ui_factory!(ui::CanvasGroup, ld_canvas_group)),
    ]
}

// ---------------------------------------------------------------- table

fn typed<T: LoadFields + Default>() -> Factory {
    fn c<T: LoadFields + Default>() -> CompSlot { CompSlot::of(&Gc::new(T::default())) }
    fn l<T: LoadFields>(s: &CompSlot, f: &Value, cx: &LoadCtx) {
        if let Some(g) = Gc::<T>::from_any(&s.any) { g.load_fields(f, cx); }
    }
    Factory { create: c::<T>, load: l::<T> }
}

fn light_factory() -> Factory {
    Factory {
        create: || CompSlot::of(&Gc::new(Light::new())),
        load: |s: &CompSlot, f: &Value, cx: &LoadCtx| { if let Some(g) = Gc::<Light>::from_any(&s.any) { g.load_fields(f, cx); } },
    }
}

/// Class id -> factory for every built-in component the data uses.
pub fn default_factories() -> Vec<(u32, Factory)> {
    let collider = Factory { create: create_collider, load: load_collider };
    vec![
        (20, Factory { create: create_camera, load: load_camera }),
        (23, Factory { create: create_mesh_renderer, load: load_mesh_renderer }),
        (33, typed::<MeshFilter>()),
        (54, Factory { create: create_rigidbody, load: load_rigidbody }),
        (59, Factory { create: create_hinge, load: load_hinge }),
        (64, collider),
        (65, collider),
        (135, collider),
        (136, collider),
        (81, Factory { create: create_listener, load: load_nothing }),
        (82, Factory { create: create_audio_source, load: load_audio_source }),
        (95, Factory { create: create_animator, load: load_animator }),
        (108, light_factory()),
        (120, Factory { create: create_line, load: load_line }),
        (137, Factory { create: create_skinned, load: load_skinned }),
        (138, Factory { create: create_fixed, load: load_fixed }),
        (144, Factory { create: create_char, load: load_char }),
        (145, Factory { create: create_spring, load: load_spring }),
        (153, Factory { create: create_cfg, load: load_cfg }),
        (164, Factory { create: create_reverb_filter, load: load_reverb_filter }),
        (167, Factory { create: create_reverb_zone, load: load_reverb_zone }),
        (169, Factory { create: create_lowpass, load: load_lowpass }),
        (182, typed::<ConstantForce>()),
        // Unity 4.x class ids (BTB2): ConstantForce is 75 there (182 is WindZone in later versions).
        (75, typed::<ConstantForce>()),
        (76, typed::<super::legacy_particles::WorldParticleCollider>()),
        (122, typed::<Halo>()),
        (215, typed::<ReflectionProbe>()),
        // Unity 4 legacy particles (engine/legacy_particles.rs).
        (15, typed::<super::legacy_particles::ParticleEmitter>()),
        (12, typed::<super::legacy_particles::ParticleAnimator>()),
        (26, typed::<super::legacy_particles::ParticleRenderer>()),
        (96, typed::<lines::TrailRenderer>()),
        (111, Factory { create: create_animation, load: load_animation }),
        (198, Factory { create: create_ps, load: load_ps }),
        (199, Factory { create: create_psr, load: load_psr }),
        (222, typed::<CanvasRenderer>()),
        (223, Factory { create: create_canvas, load: load_canvas }),
        (225, ui_factory!(ui::CanvasGroup, ld_canvas_group)),
    ]
}

/// Debug: one line per object of a loaded hierarchy.
pub fn dump_hierarchy(go: &Gc<GameObject>, depth: usize, out: &mut String) {
    out.push_str(&format!("{}{} [{}]", "  ".repeat(depth), go.name, go.comps.iter().map(|c| c.c.type_name()).collect::<Vec<_>>().join(", ")));
    out.push('\n');
    for c in &go.transform.children { dump_hierarchy(&c.game_object(), depth + 1, out); }
}

#[allow(unused)]
fn _uses(_: Vec2, _: Option<Transform>, _: &Remap) {}
