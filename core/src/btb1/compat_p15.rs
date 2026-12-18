//! Helpers for the tk2d port (job p15) that neither engine/ nor unity_compat.rs provide yet.

use crate::engine::render::{Material, Mesh};
use crate::engine::scene::{Component, GameObject};
use crate::engine::{Gc, Vec2, Vec3, Vec4};

/// `Resources.Load(path, typeof(T)) as T` for a non-GameObject asset (ScriptableObject / MonoBehaviour asset).
/// BTB1's Resources hold no tk2d/ assets (no tk2dSystem.asset, no tk2d_<guid> resource objects), so Unity returns
/// null here too. PORT: the engine loads no ScriptableObject assets from Resources; if one is ever found it is
/// reported and null is returned.
pub fn resources_load_object<T: 'static>(path: &str) -> Option<Gc<T>> {
    let found = crate::engine::assets::resources_find(path);
    if !found.is_empty() {
        crate::warn!("compat_p15: Resources.Load({path}) of a ScriptableObject is not supported by the engine yet");
    }
    None
}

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

/// `GetComponent<BoxCollider>()`.
pub fn get_box_collider(go: &Gc<GameObject>) -> Option<Gc<crate::engine::physics::Collider>> {
    go.get_components::<crate::engine::physics::Collider>().into_iter().find(|c| c.is_box())
}
/// `GetComponent<MeshCollider>()`.
pub fn get_mesh_collider(go: &Gc<GameObject>) -> Option<Gc<crate::engine::physics::Collider>> {
    go.get_components::<crate::engine::physics::Collider>().into_iter().find(|c| c.is_mesh())
}
/// `base.collider` (any Collider).
pub fn get_collider(go: &Gc<GameObject>) -> Option<Gc<crate::engine::physics::Collider>> {
    go.get_component::<crate::engine::physics::Collider>()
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
/// `boxCollider.extents` (size / 2; zero for a non-box).
pub fn box_extents(c: &Gc<crate::engine::physics::Collider>) -> Vec3 {
    if let crate::engine::physics::ColliderShape::Box { size, .. } = &c.shape { *size * 0.5 } else { Vec3::ZERO }
}
/// `boxCollider.size = s`.
pub fn box_set_size(c: &Gc<crate::engine::physics::Collider>, s: Vec3) {
    if let crate::engine::physics::ColliderShape::Box { size, .. } = &mut c.m().shape { *size = s; }
}
/// `boxCollider.center = v`.
pub fn box_set_center(c: &Gc<crate::engine::physics::Collider>, v: Vec3) { c.m().set_center(v); }

/// `GetComponent<MeshFilter>().mesh = m`.
pub fn set_mesh_filter_mesh(go: &Gc<GameObject>, m: Option<Gc<Mesh>>) {
    if let Some(f) = go.get_component::<crate::engine::builtin::MeshFilter>() {
        f.set_mesh(m);
    } else {
        crate::warn!("compat_p15: no MeshFilter on {}", go.name);
    }
}

/// `component.renderer` (Unity 4 shortcut property): the GameObject's Renderer.
pub fn renderer(go: &Gc<GameObject>) -> Option<crate::engine::generic::RendererRef> {
    crate::engine::generic::RendererRef::of(go)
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
            crate::warn!("compat_p15: Shader.Find({name}): no host shader");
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

/// `mesh.uv1 = uvs` (second UV set, used by tk2d font texture gradients; engine Mesh::set_uv2, which throws
/// like Unity on a length mismatch).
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

/// `mesh.normals = n`. PORT: tangents are not stored by the engine mesh (no shader of BTB1's tk2d uses them).
pub fn mesh_set_normals(m: &Gc<Mesh>, n: &[Vec3]) { m.m().set_normals(n.to_vec()); }
pub fn mesh_set_tangents(_m: &Gc<Mesh>, _t: &[Vec4]) {}

/// `new Bounds(center, size)`.
pub fn bounds_new(center: Vec3, size: Vec3) -> crate::engine::physics::Bounds {
    crate::engine::physics::Bounds { min: center - size * 0.5, max: center + size * 0.5 }
}

/// Unity's `Vector2 ==` / `Vector3 ==` / `Vector4 ==` (and `Color ==`, which is Vector4's): squared distance
/// under 9.99999944E-11.
pub fn v2_eq(a: Vec2, b: Vec2) -> bool { (a - b).length_squared() < 9.99999944E-11 }
pub fn v3_eq(a: Vec3, b: Vec3) -> bool { (a - b).length_squared() < 9.99999944E-11 }
pub fn v4_eq(a: Vec4, b: Vec4) -> bool { (a - b).length_squared() < 9.99999944E-11 }

/// `camera.projectionMatrix = m` (engine Camera::set_projection_matrix).
pub fn camera_set_projection_matrix(cam: &Gc<crate::engine::render::Camera>, m: crate::engine::Mat4) {
    cam.m().set_projection_matrix(m);
}

/// `Mathf.Clamp(int, int, int)` (no panic when min > max, like Unity).
pub fn clamp_i(v: i32, min: i32, max: i32) -> i32 { if v < min { min } else if v > max { max } else { v } }
/// `Mathf.Clamp(float, float, float)`.
pub fn clamp_f(v: f32, min: f32, max: f32) -> f32 { if v < min { min } else if v > max { max } else { v } }

/// `Mathf.Sign` (0 counts as positive, like Unity).
pub fn sign(f: f32) -> f32 { if f >= 0.0 { 1.0 } else { -1.0 } }

/// Unity's `(bool)obj` / `obj != null` on an optional engine object: present and not destroyed.
pub fn alive<T: Component>(c: &Option<Gc<T>>) -> bool {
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

/// `GetComponent<tk2dBaseSprite>()`: the first tk2d sprite subclass on the object.
/// PORT: the engine has no registered tk2dBaseSprite interface lookup, so the concrete subclasses are tried in turn
/// (a GameObject carries at most one sprite in tk2d).
pub fn get_base_sprite(go: &Gc<GameObject>) -> Option<Gc<dyn crate::btb1::assembly_c_sharp::tk2d_base_sprite::tk2dBaseSpriteVirtual>> {
    use crate::btb1::assembly_c_sharp::{tk2d_sprite::tk2dSprite, tk2d_animated_sprite::tk2dAnimatedSprite, tk2d_sliced_sprite::tk2dSlicedSprite};
    if let Some(s) = go.get_component_iface::<dyn crate::btb1::assembly_c_sharp::tk2d_sprite::tk2dSpriteVirtual>() { return Some(s); }
    if let Some(s) = go.get_component::<tk2dAnimatedSprite>() { return Some(s); }
    if let Some(s) = go.get_component::<tk2dSlicedSprite>() { return Some(s); }
    None
}

/// `GameObject.SendMessage(name)` (engine/messages.rs, RequireReceiver). tk2dButton is the only caller and its
/// one BTB1 use (LanguagePanelPrefab) has no targetObject.
pub fn send_message(go: &Gc<GameObject>, name: &str) {
    use crate::engine::messages::{send_message, SendMessageOptions};
    send_message(go, name, None, SendMessageOptions::RequireReceiver);
}
/// Implicit `Color -> Color32` (Unity 4: `(byte)(Mathf.Clamp01(c) * 255f)`, truncating).
pub fn color32_from(c: Vec4) -> crate::btb1::unity_compat::Color32 {
    let b = |v: f32| (clamp_f(v, 0.0, 1.0) * 255.0) as u8;
    crate::btb1::unity_compat::Color32::new(b(c.x), b(c.y), b(c.z), b(c.w))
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
/// `Array.Sort(array, comparison)`.
/// PORT: Mono's Array.Sort is an unstable quicksort; this is a stable merge sort (never panics on the
/// tolerance-based comparers tk2d uses). Only the order of elements that compare equal can differ.
pub fn array_sort_by<T: Clone>(a: &mut [T], cmp: &mut dyn FnMut(&T, &T) -> i32) {
    let n = a.len();
    if n < 2 { return; }
    let mid = n / 2;
    array_sort_by(&mut a[..mid], cmp);
    array_sort_by(&mut a[mid..], cmp);
    let left: Vec<T> = a[..mid].to_vec();
    let right: Vec<T> = a[mid..].to_vec();
    let (mut i, mut j, mut k) = (0, 0, 0);
    while i < left.len() && j < right.len() {
        if cmp(&right[j], &left[i]) < 0 { a[k] = right[j].clone(); j += 1; } else { a[k] = left[i].clone(); i += 1; }
        k += 1;
    }
    while i < left.len() { a[k] = left[i].clone(); i += 1; k += 1; }
    while j < right.len() { a[k] = right[j].clone(); j += 1; k += 1; }
}

/// `Object.Instantiate(tilePrefab, Vector3.zero, Quaternion.identity) as GameObject` for a tk2d tile prefab.
/// PORT: the engine has no loader for untyped `UnityEngine.Object` references (uc::UnityEngine_Object is opaque),
/// so tk2dTileMapData.tilePrefabs entries are always null and BuilderUtil skips them before reaching this; it
/// logs if it is ever reached.
pub fn instantiate_tile_prefab(_o: &Gc<crate::btb1::unity_compat::UnityEngine_Object>) -> Option<Gc<GameObject>> {
    log_warning("tk2d tile prefab instantiate: tile prefabs are not loaded");
    None
}

/// `transform.parent = p` (keeps the world position, like Unity's setter).
pub fn set_parent(t: &Gc<crate::engine::scene::Transform>, p: Option<&Gc<crate::engine::scene::Transform>>) {
    crate::engine::scene::set_parent(t, p, true);
}