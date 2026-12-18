//! Helpers for the BTB2 tk2d port (job q19) that neither engine/ nor btb2/unity_compat.rs provide yet.
//! Most are BTB1's compat_p15 helpers (same tk2d runtime), rewritten for btb2.

use crate::engine::render::{Material, Mesh};
use crate::engine::scene::{Component, GameObject};
use crate::engine::{Gc, Vec2, Vec3, Vec4};

/// `go.AddComponent<T>()` for a script type with a Default value (Awake runs inside, like Unity).
pub fn add_component_default<T: Component + Default>(go: &Gc<GameObject>) -> Gc<T> {
    crate::engine::scene::add_component(go, T::default())
}

/// `[RequireComponent(typeof(MeshFilter))] [RequireComponent(typeof(MeshRenderer))]`: AddComponent of such a
/// script adds the missing ones first (Unity).
pub fn require_mesh_components(go: &Gc<GameObject>) {
    if go.get_component::<crate::engine::builtin::MeshFilter>().is_none() {
        crate::engine::scene::add_component(go, crate::engine::builtin::MeshFilter::new(None));
    }
    if go.get_component::<crate::engine::render::MeshRenderer>().is_none() {
        crate::engine::scene::add_component(go, crate::engine::render::MeshRenderer::empty());
    }
}

/// `GetComponent<BoxCollider>()` (live components only: a destroyed one is Unity null).
pub fn get_box_collider(go: &Gc<GameObject>) -> Option<Gc<crate::engine::physics::Collider>> {
    go.get_components::<crate::engine::physics::Collider>().into_iter().find(|c| c.is_box() && !c.base().is_destroyed())
}
/// `GetComponent<MeshCollider>()` (live components only).
pub fn get_mesh_collider(go: &Gc<GameObject>) -> Option<Gc<crate::engine::physics::Collider>> {
    go.get_components::<crate::engine::physics::Collider>().into_iter().find(|c| c.is_mesh() && !c.base().is_destroyed())
}
/// `base.collider` (any live Collider).
pub fn get_collider(go: &Gc<GameObject>) -> Option<Gc<crate::engine::physics::Collider>> {
    go.get_components::<crate::engine::physics::Collider>().into_iter().find(|c| !c.base().is_destroyed())
}
/// `gameObject.AddComponent<BoxCollider>()`: Unity fits a new BoxCollider to the MeshFilter's mesh bounds
/// (unit box without one).
pub fn add_box_collider(go: &Gc<GameObject>) -> Gc<crate::engine::physics::Collider> {
    let (c, s) = match go.get_component::<crate::engine::builtin::MeshFilter>().and_then(|f| f.mesh.clone()) {
        Some(m) if !m.vertices.is_empty() => ((m.bounds_min + m.bounds_max) * 0.5, m.bounds_max - m.bounds_min),
        _ => (Vec3::ZERO, Vec3::ONE),
    };
    crate::engine::scene::add_component(go, crate::engine::physics::Collider::new_box(c, s))
}
/// `gameObject.AddComponent<MeshCollider>()`: Unity takes the MeshFilter's mesh as sharedMesh.
pub fn add_mesh_collider(go: &Gc<GameObject>) -> Gc<crate::engine::physics::Collider> {
    let m = go.get_component::<crate::engine::builtin::MeshFilter>().and_then(|f| f.mesh.clone()).unwrap_or_else(Mesh::new);
    crate::engine::scene::add_component(go, crate::engine::physics::Collider::new_mesh(m, false))
}
/// `boxCollider.extents = e` (size = 2e).
pub fn box_set_extents(c: &Gc<crate::engine::physics::Collider>, e: Vec3) {
    if let crate::engine::physics::ColliderShape::Box { size, .. } = &mut c.m().shape { *size = e * 2.0; }
}
/// `boxCollider.size = s`.
pub fn box_set_size(c: &Gc<crate::engine::physics::Collider>, s: Vec3) {
    if let crate::engine::physics::ColliderShape::Box { size, .. } = &mut c.m().shape { *size = s; }
}
/// `boxCollider.size`.
pub fn box_size(c: &Gc<crate::engine::physics::Collider>) -> Vec3 {
    if let crate::engine::physics::ColliderShape::Box { size, .. } = &c.shape { *size } else { Vec3::ZERO }
}
/// `boxCollider.center = v`.
pub fn box_set_center(c: &Gc<crate::engine::physics::Collider>, v: Vec3) { c.m().set_center(v); }

/// `GetComponent<MeshFilter>().mesh = m`.
pub fn set_mesh_filter_mesh(go: &Gc<GameObject>, m: Option<Gc<Mesh>>) {
    if let Some(f) = go.get_component::<crate::engine::builtin::MeshFilter>() {
        f.set_mesh(m);
    } else {
        crate::warn!("compat_q19: no MeshFilter on {}", go.name);
    }
}

/// `component.renderer` (Unity 4 shortcut property): the GameObject's Renderer.
pub fn renderer(go: &Gc<GameObject>) -> Option<crate::engine::generic::RendererRef> {
    crate::engine::generic::RendererRef::of(go)
}
/// The GameObject's Renderer as a component slot (`_cachedRenderer = base.renderer`).
pub fn renderer_slot(go: &Gc<GameObject>) -> Option<crate::engine::scene::CompSlot> {
    go.comps.iter().filter(|s| !s.c.base().destroyed).find(|s| crate::engine::generic::RendererRef::of_slot(s).is_some()).cloned()
}

/// `renderer.sharedMaterial` (C# throws on a missing renderer).
pub fn renderer_shared_material(go: &Gc<GameObject>) -> Option<Gc<Material>> {
    renderer(go).expect("MissingComponentException: no Renderer").shared_material()
}

/// `renderer.material = m` (assigns, no copy).
pub fn renderer_set_material(go: &Gc<GameObject>, m: Option<Gc<Material>>) {
    renderer(go).expect("MissingComponentException: no Renderer").set_shared_material(m);
}

/// `renderer.sharedMaterials = ms`. PORT: null entries are dropped (the engine renderer holds no null slots).
pub fn renderer_set_shared_materials(go: &Gc<GameObject>, ms: &[Option<Gc<Material>>]) {
    renderer(go).expect("MissingComponentException: no Renderer").set_shared_materials(ms.iter().filter_map(|m| m.clone()).collect());
}

thread_local! {
    /// Renderer address -> sortingOrder (ENGINE-GAP: the engine renderers have no sortingOrder field).
    static SORTING_ORDER: std::cell::RefCell<std::collections::HashMap<usize, i32>> = std::cell::RefCell::new(std::collections::HashMap::new());
    /// 2D collider address -> (enabled, points, center, size) (ENGINE-GAP: the engine has no 2D physics; the
    /// btb2 unity_compat 2D collider types are empty components).
    static COLLIDER2D: std::cell::RefCell<std::collections::HashMap<usize, Collider2DState>> = std::cell::RefCell::new(std::collections::HashMap::new());
}

/// `renderer.sortingOrder`.
/// ENGINE-GAP: Renderer.sortingOrder (Unity 4.3+) is not on the engine renderers; it is kept here per renderer
/// (0 by default, as in Unity for a renderer that never set it) and does not change the draw order yet.
pub fn renderer_sorting_order(r: &crate::engine::scene::CompSlot) -> i32 {
    let a = r.c.addr();
    SORTING_ORDER.with(|m| m.borrow().get(&a).copied().unwrap_or(0))
}
/// `renderer.sortingOrder = v` (ENGINE-GAP, see `renderer_sorting_order`).
pub fn renderer_set_sorting_order(r: &crate::engine::scene::CompSlot, v: i32) {
    let a = r.c.addr();
    SORTING_ORDER.with(|m| { m.borrow_mut().insert(a, v); });
}

#[derive(Clone, Default)]
struct Collider2DState {
    disabled: bool,
    points: Vec<Vec2>,
    center: Vec2,
    size: Vec2,
}
fn c2d<R>(addr: usize, f: impl FnOnce(&mut Collider2DState) -> R) -> R {
    COLLIDER2D.with(|m| f(m.borrow_mut().entry(addr).or_default()))
}
/// `collider2D.enabled` (ENGINE-GAP: no 2D physics in the engine; the state is kept, nothing collides).
pub fn collider2d_enabled<T: Component>(c: &Gc<T>) -> bool { c2d(c.addr(), |s| !s.disabled) }
/// `collider2D.enabled = v` (ENGINE-GAP, see `collider2d_enabled`).
pub fn collider2d_set_enabled<T: Component>(c: &Gc<T>, v: bool) { c2d(c.addr(), |s| s.disabled = !v) }
/// `polygonCollider2D.points` / `edgeCollider2D.points` (ENGINE-GAP).
pub fn collider2d_points<T: Component>(c: &Gc<T>) -> Vec<Vec2> { c2d(c.addr(), |s| s.points.clone()) }
/// `polygonCollider2D.points = p` / `edgeCollider2D.points = p` (ENGINE-GAP).
pub fn collider2d_set_points<T: Component>(c: &Gc<T>, p: Vec<Vec2>) { c2d(c.addr(), |s| s.points = p) }
/// `boxCollider2D.center = v` (ENGINE-GAP).
pub fn box2d_set_center(c: &Gc<crate::btb2::unity_compat::BoxCollider2D>, v: Vec2) { c2d(c.addr(), |s| s.center = v) }
/// `boxCollider2D.size = v` (ENGINE-GAP).
pub fn box2d_set_size(c: &Gc<crate::btb2::unity_compat::BoxCollider2D>, v: Vec2) { c2d(c.addr(), |s| s.size = v) }

/// `GetComponent<T>()` for a component type, as a live (not destroyed) reference.
pub fn get_comp<T: Component>(go: &Gc<GameObject>) -> Option<Gc<T>> {
    go.get_component::<T>().filter(|c| !c.base().is_destroyed())
}

/// `new Material(Shader.Find(name))`: the shader's defaults through engine shader_table (a DEV stand-in
/// when the shader has no translation).
pub fn new_material_for_shader(name: &str) -> Gc<Material> {
    match crate::engine::assets::shader_def_for(name) {
        Some(def) => {
            let mut m = crate::engine::shader_table::material(def);
            m.shader_name = name.to_string();
            Gc::new(m)
        }
        None => {
            crate::warn!("compat_q19: Shader.Find({name}): no host shader");
            let m = Material::clone_gc(&crate::engine::assets::default_material());
            m.m().shader_name = name.to_string();
            m
        }
    }
}

/// `mesh.uv = uvs` (Vector2[] -> engine uv pairs).
pub fn mesh_set_uv(m: &Gc<Mesh>, uvs: &[Vec2]) {
    m.m().set_uv(uvs.iter().map(|u| [u.x, u.y]).collect());
}
/// `mesh.uv2 = uvs` (second UV set; engine Mesh::set_uv2).
pub fn mesh_set_uv2(m: &Gc<Mesh>, uvs: &[Vec2]) { m.m().set_uv2(uvs.iter().map(|u| [u.x, u.y]).collect()); }
/// `mesh.triangles = indices`.
pub fn mesh_set_triangles(m: &Gc<Mesh>, indices: &[i32]) {
    m.m().set_triangles(indices.iter().map(|&i| i as u32).collect(), 0);
}
/// `mesh.SetTriangles(indices, sub)`.
pub fn mesh_set_triangles_sub(m: &Gc<Mesh>, indices: &[i32], sub: i32) {
    m.m().set_triangles(indices.iter().map(|&i| i as u32).collect(), sub as usize);
}
/// `mesh.subMeshCount = n`.
pub fn mesh_set_sub_mesh_count(m: &Gc<Mesh>, n: i32) {
    m.m().submeshes.resize(n.max(0) as usize, Vec::new());
    m.m().mark_dirty();
}
/// `mesh.bounds = b`.
pub fn mesh_set_bounds(m: &Gc<Mesh>, b: crate::engine::physics::Bounds) {
    let s = m.m();
    s.bounds_min = b.min;
    s.bounds_max = b.max;
}
/// `mesh.bounds`.
pub fn mesh_bounds(m: &Gc<Mesh>) -> crate::engine::physics::Bounds {
    crate::engine::physics::Bounds { min: m.bounds_min, max: m.bounds_max }
}
/// `mesh.normals = n`. PORT: tangents are not stored by the engine mesh (no tk2d shader of BTB2 uses them).
pub fn mesh_set_normals(m: &Gc<Mesh>, n: &[Vec3]) { m.m().set_normals(n.to_vec()); }
pub fn mesh_set_tangents(_m: &Gc<Mesh>, _t: &[Vec4]) {}
/// `mesh.colors32 = c` (bytes -> engine float colours, c / 255 like Unity's shader input).
pub fn mesh_set_colors32(m: &Gc<Mesh>, c: &[crate::btb2::unity_compat::Color32]) {
    m.m().set_colors(c.iter().map(|c| c.to_color()).collect());
}

/// `new Bounds(center, size)`.
pub fn bounds_new(center: Vec3, size: Vec3) -> crate::engine::physics::Bounds {
    crate::engine::physics::Bounds { min: center - size * 0.5, max: center + size * 0.5 }
}
/// `bounds.center`.
pub fn bounds_center(b: &crate::engine::physics::Bounds) -> Vec3 { (b.min + b.max) * 0.5 }
/// `bounds.size`.
pub fn bounds_size(b: &crate::engine::physics::Bounds) -> Vec3 { b.max - b.min }
/// `bounds.extents`.
pub fn bounds_extents(b: &crate::engine::physics::Bounds) -> Vec3 { (b.max - b.min) * 0.5 }
/// `bounds.center = c` (keeps the extents).
pub fn bounds_set_center(b: &mut crate::engine::physics::Bounds, c: Vec3) {
    let e = bounds_extents(b);
    b.min = c - e;
    b.max = c + e;
}

/// Unity's `Vector2 ==` / `Vector3 ==` / `Vector4 ==` (and `Color ==`): squared distance under 9.99999944E-11.
pub fn v2_eq(a: Vec2, b: Vec2) -> bool { (a - b).length_squared() < 9.99999944E-11 }
pub fn v3_eq(a: Vec3, b: Vec3) -> bool { (a - b).length_squared() < 9.99999944E-11 }
pub fn v4_eq(a: Vec4, b: Vec4) -> bool { (a - b).length_squared() < 9.99999944E-11 }

/// `Vector3.Scale(a, b)`.
pub fn v3_scale(a: Vec3, b: Vec3) -> Vec3 { Vec3::new(a.x * b.x, a.y * b.y, a.z * b.z) }
/// `Vector2.Scale(a, (Vector2)b)`.
pub fn v2_scale(a: Vec2, b: Vec2) -> Vec2 { Vec2::new(a.x * b.x, a.y * b.y) }

/// `Mathf.Clamp(int, int, int)` (no panic when min > max, like Unity).
pub fn clamp_i(v: i32, min: i32, max: i32) -> i32 { if v < min { min } else if v > max { max } else { v } }
/// `Mathf.Clamp(float, float, float)`.
pub fn clamp_f(v: f32, min: f32, max: f32) -> f32 { if v < min { min } else if v > max { max } else { v } }
/// `Mathf.Sign` (0 counts as positive, like Unity).
pub fn sign(f: f32) -> f32 { if f >= 0.0 { 1.0 } else { -1.0 } }

/// Unity's `(bool)obj` / `obj != null` on an optional engine component: present and not destroyed.
pub fn alive<T: Component + ?Sized>(c: &Option<Gc<T>>) -> bool {
    match c {
        Some(c) => !c.base().is_destroyed(),
        None => false,
    }
}
/// Unity's `go != null` / `(bool)go` on an optional GameObject: present and not destroyed.
pub fn go_alive(g: &Option<Gc<GameObject>>) -> bool {
    match g {
        Some(g) => !g.destroyed,
        None => false,
    }
}

/// `Debug.LogError(msg)`.
pub fn log_error(msg: &str) { crate::error!("{msg}"); }
/// `Debug.LogWarning(msg)`.
pub fn log_warning(msg: &str) { crate::warn!("{msg}"); }
/// `Debug.Log(msg)`.
pub fn log(msg: &str) { crate::info!("{msg}"); }

/// Implicit `Color -> Color32` (Unity 4.5: `(byte)(Mathf.Clamp01(c) * 255f)`, truncating).
pub fn color32_from(c: Vec4) -> crate::btb2::unity_compat::Color32 {
    let b = |v: f32| (clamp_f(v, 0.0, 1.0) * 255.0) as u8;
    crate::btb2::unity_compat::Color32::new(b(c.x), b(c.y), b(c.z), b(c.w))
}
/// `Color32 ==` is not defined in Unity (struct equality on the bytes when compared field by field).
pub fn color32_eq(a: crate::btb2::unity_compat::Color32, b: crate::btb2::unity_compat::Color32) -> bool {
    a.r == b.r && a.g == b.g && a.b == b.b && a.a == b.a
}

/// `Object.DestroyImmediate(component)`.
/// PORT: the engine only destroys components at the end of the frame (`scene::destroy_component`).
pub fn destroy_component_immediate<T: Component>(c: &Gc<T>) {
    let go = c.base().game_object();
    let addr = c.addr();
    if let Some(slot) = go.comps.iter().find(|s| s.c.addr() == addr).cloned() {
        crate::engine::scene::destroy_component(&slot);
    }
}

/// `transform.parent = p` (keeps the world position, like Unity's setter).
pub fn set_parent(t: &Gc<crate::engine::scene::Transform>, p: Option<&Gc<crate::engine::scene::Transform>>) {
    crate::engine::scene::set_parent(t, p, true);
}

/// `new Texture2D(4, 4, ARGB32, mipmap); texture.LoadImage(bytes); filterMode = f; Apply(mipmap, true)`:
/// a texture decoded from PNG/JPG bytes (LoadImage replaces the size with the image's). A file that does not
/// decode leaves Unity's 8x8 red-and-white "?" texture; here the 4x4 grey texture stays (PORT).
pub fn texture_from_png(bytes: &[u8], mip_maps: bool, point: bool) -> Gc<crate::engine::render::Texture> {
    match crate::engine::gltf_import::decode_image(bytes, "") {
        Some((w, h, px)) => {
            if point {
                crate::engine::render::Texture::from_rgba_point("", w, h, &px, false)
            } else {
                crate::engine::render::Texture::from_rgba("", w, h, &px, mip_maps, false)
            }
        }
        None => {
            log_warning("Texture2D.LoadImage: image did not decode");
            let t = crate::engine::render::Texture::new_2d_opts(4, 4, mip_maps);
            t.m().set_filter_point(point);
            t
        }
    }
}

/// `Mathf.Log(f, p)` = `(float)Math.Log(f, p)` (computed in double).
pub fn mathf_log(f: f32, p: f32) -> f32 { ((f as f64).ln() / (p as f64).ln()) as f32 }

/// `camera.rect` (engine Camera.rect is a Vec4 x, y, width, height).
pub fn camera_rect(c: &Gc<crate::engine::render::Camera>) -> crate::engine::ui::Rect {
    crate::engine::ui::Rect::new(c.rect.x, c.rect.y, c.rect.z, c.rect.w)
}
/// `camera.rect = r`.
pub fn camera_set_rect(c: &Gc<crate::engine::render::Camera>, r: crate::engine::ui::Rect) {
    c.m().rect = Vec4::new(r.x, r.y, r.width, r.height);
}
/// `camera.projectionMatrix` as Unity returns it (right-handed camera space looking down -Z): the engine keeps
/// its matrices for a +Z view space (`Camera::set_projection_matrix` stores m * diag(1, 1, -1, 1)), so the same
/// factor converts back.
pub fn camera_projection_matrix(c: &Gc<crate::engine::render::Camera>) -> crate::engine::Mat4 {
    c.projection_matrix() * crate::engine::Mat4::from_diagonal(Vec4::new(1.0, 1.0, -1.0, 1.0))
}
/// Unity's `Matrix4x4 ==` (Unity 4.5: column by column with `Vector4 ==`).
pub fn m4_eq(a: crate::engine::Mat4, b: crate::engine::Mat4) -> bool {
    v4_eq(a.x_axis, b.x_axis) && v4_eq(a.y_axis, b.y_axis) && v4_eq(a.z_axis, b.z_axis) && v4_eq(a.w_axis, b.w_axis)
}

/// `transform != null` (Unity null: the GameObject is gone or destroyed).
pub fn transform_alive(t: &Option<Gc<crate::engine::scene::Transform>>) -> bool {
    t.as_ref().and_then(|t| t.game_object.upgrade()).map(|g| !g.destroyed).unwrap_or(false)
}

/// `boxCollider.center`.
pub fn box_center(c: &Gc<crate::engine::physics::Collider>) -> Vec3 {
    if let crate::engine::physics::ColliderShape::Box { center, .. } = &c.shape { *center } else { Vec3::ZERO }
}

/// `transform.Rotate(axis, angle)` (Space.Self, degrees): localRotation * AngleAxis(angle, axis).
pub fn rotate_axis(t: &Gc<crate::engine::scene::Transform>, axis: Vec3, angle_deg: f32) {
    let q = crate::engine::Quat::from_axis_angle(axis.normalize_or_zero(), angle_deg.to_radians());
    let lr = t.local_rotation;
    t.m().local_rotation = lr * q;
}

/// `Input.mousePosition`.
pub fn mouse_position() -> Vec3 {
    let p = crate::engine::input::mouse_position();
    Vec3::new(p.x, p.y, 0.0)
}

/// `Physics.Raycast(ray)` (no hit out): infinite distance, Physics.DefaultRaycastLayers (-5).
pub fn physics_raycast_any(origin: Vec3, dir: Vec3) -> bool {
    crate::engine::physics::raycast(origin, dir, f32::INFINITY, -5, crate::engine::physics::QueryTriggerInteraction::UseGlobal).is_some()
}

/// `Application.LoadLevel(Application.loadedLevel)`: reloads the active scene.
pub fn reload_loaded_level() {
    let name = crate::engine::assets::active_scene_name();
    crate::engine::assets::load_scene(&name, false);
}

/// `GetComponent<tk2dSpriteAnimator>()`: the first live tk2dSpriteAnimator (any subclass) on `go`.
pub fn get_sprite_animator(go: &Gc<GameObject>) -> Option<Gc<dyn crate::btb2::assembly_c_sharp::tk2d_sprite_animator::tk2dSpriteAnimatorVirtual>> {
    go.comps.iter().filter(|s| !s.c.base().is_destroyed()).find_map(|s| crate::btb2::assembly_c_sharp::tk2d_sprite_animator::tk2dSpriteAnimator::dyn_from_slot(s))
}

/// The `Action<tk2dSpriteAnimator, tk2dSpriteAnimationClip, int>` delegate type of AnimationEventTriggered.
pub type AnimEventFn = dyn Fn(
    Option<Gc<dyn crate::btb2::assembly_c_sharp::tk2d_sprite_animator::tk2dSpriteAnimatorVirtual>>,
    Option<Gc<crate::btb2::assembly_c_sharp::tk2d_sprite_animation_clip::tk2dSpriteAnimationClip>>,
    i32,
);
/// `Delegate.Combine(a, b)` for AnimationEventTriggered: a's targets run first, then b.
pub fn combine_anim_event(a: Option<std::rc::Rc<AnimEventFn>>, b: Option<std::rc::Rc<AnimEventFn>>) -> Option<std::rc::Rc<AnimEventFn>> {
    match (a, b) {
        (None, b) => b,
        (a, None) => a,
        (Some(a), Some(b)) => Some(std::rc::Rc::new(move |s, c, f| {
            a(s.clone(), c.clone(), f);
            b(s, c, f);
        })),
    }
}

/// IMGUI `GUILayout` (only the tk2d demo controllers call it; none of them is in a BTB2 scene/prefab).
/// ENGINE-GAP: the engine has no immediate-mode GUI. Layout calls draw nothing and `GUILayout.Button`
/// returns false (never clicked), so the code behind the buttons does not run.
pub mod gui_layout {
    pub fn begin_vertical() {}
    pub fn begin_vertical_style(_style: &str) {}
    pub fn end_vertical() {}
    pub fn begin_horizontal() {}
    pub fn end_horizontal() {}
    pub fn label(_text: &str) {}
    pub fn space(_pixels: f32) {}
    /// `GUILayout.MaxWidth(w)` (a layout option).
    pub fn max_width(w: f32) -> f32 { w }
    pub fn button(_text: &str) -> bool { false }
    pub fn button_opt(_text: &str, _max_width: f32) -> bool { false }
}

/// `base.enabled = v` for a component known only by address (generic `this` that cannot coerce to
/// `Gc<dyn Component>`): finds its slot on `go` and goes through scene::set_enabled.
pub fn component_set_enabled(go: &Gc<GameObject>, addr: usize, v: bool) {
    if let Some(slot) = go.comps.iter().find(|s| s.c.addr() == addr).cloned() {
        crate::engine::scene::set_enabled(&slot.c, v);
    }
}