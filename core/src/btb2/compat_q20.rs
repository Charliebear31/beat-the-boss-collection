//! Helpers for the BTB2 tk2d / tk2dUI port (job q20) that neither engine/ nor btb2/unity_compat.rs provide yet.
//! Several are the BTB1 tk2d job's helpers (btb1/compat_p15.rs) brought over for BTB2.

use crate::btb2::unity_compat as uc;
use crate::engine::render::{Material, Mesh};
use crate::engine::scene::{CompSlot, Component, GameObject, Transform};
use crate::engine::{Gc, Vec2, Vec3, Vec4};
use std::cell::RefCell;
use std::collections::HashMap;

/// `Resources.Load(path, typeof(T)) as T` for a non-GameObject asset (ScriptableObject / MonoBehaviour asset).
/// BTB2's Resources hold no tk2d/ assets (no tk2dSystem.asset, no tk2d_<guid> resource objects), so Unity returns
/// null here too. PORT: the engine loads no ScriptableObject assets from Resources; if one is ever found it is
/// reported and null is returned.
pub fn resources_load_object<T: 'static>(path: &str) -> Option<Gc<T>> {
    let found = crate::engine::assets::resources_find(path);
    if !found.is_empty() {
        crate::warn!("compat_q20: Resources.Load({path}) of a ScriptableObject is not supported by the engine yet");
    }
    None
}

/// C# string indexing (`str[i]`, `str.Length`): UTF-16 code units.
pub fn utf16(s: &str) -> Vec<u16> { s.encode_utf16().collect() }
/// UTF-16 code units back to a string (`StringBuilder.ToString()`).
pub fn from_utf16(v: &[u16]) -> String { String::from_utf16_lossy(v) }
/// `str.Substring(start)` on UTF-16 units.
pub fn substring_from(s: &str, start: usize) -> String {
    let u = utf16(s);
    if start > u.len() { panic!("ArgumentOutOfRangeException: Substring({start}) of length {}", u.len()); }
    from_utf16(&u[start..])
}

/// Unity's `Vector2 ==` / `Vector3 ==` / `Vector4 ==` (and `Color ==`): squared distance under 9.99999944E-11.
pub fn v2_eq(a: Vec2, b: Vec2) -> bool { (a - b).length_squared() < 9.99999944E-11 }
pub fn v3_eq(a: Vec3, b: Vec3) -> bool { (a - b).length_squared() < 9.99999944E-11 }
pub fn v4_eq(a: Vec4, b: Vec4) -> bool { (a - b).length_squared() < 9.99999944E-11 }

/// `Mathf.Clamp(int, int, int)` (no panic when min > max, like Unity).
pub fn clamp_i(v: i32, min: i32, max: i32) -> i32 { if v < min { min } else if v > max { max } else { v } }
/// `Mathf.Clamp(float, float, float)`.
pub fn clamp_f(v: f32, min: f32, max: f32) -> f32 { if v < min { min } else if v > max { max } else { v } }
/// `Mathf.Clamp01`.
pub fn clamp01(v: f32) -> f32 { clamp_f(v, 0.0, 1.0) }
/// `Mathf.Sign` (0 counts as positive, like Unity).
pub fn sign(f: f32) -> f32 { if f >= 0.0 { 1.0 } else { -1.0 } }
/// `Mathf.Lerp` (t clamped).
pub fn lerp(a: f32, b: f32, t: f32) -> f32 { a + (b - a) * clamp01(t) }
/// `Mathf.Approximately`.
pub fn approximately(a: f32, b: f32) -> bool {
    (b - a).abs() < (1E-06f32 * a.abs().max(b.abs())).max(1.17549435E-38f32 * 8.0)
}

/// Unity's `(bool)obj` / `obj != null` on an optional component: present and not destroyed.
pub fn alive<T: Component>(c: &Option<Gc<T>>) -> bool {
    match c {
        Some(c) => !c.base().is_destroyed(),
        None => false,
    }
}
/// Unity's `go != null` on an optional GameObject: present and not destroyed.
pub fn go_alive(g: &Option<Gc<GameObject>>) -> bool {
    match g {
        Some(g) => !g.destroyed,
        None => false,
    }
}
/// Unity's `transform != null`.
pub fn tr_alive(t: &Option<Gc<Transform>>) -> bool {
    match t {
        Some(t) => t.game_object.upgrade().map(|g| !g.destroyed).unwrap_or(false),
        None => false,
    }
}
/// Unity's `mesh != null` (a destroyed mesh compares equal to null).
pub fn mesh_alive(m: &Option<Gc<Mesh>>) -> bool { m.as_ref().map(|m| !m.destroyed).unwrap_or(false) }
/// Unity `==` on two optional component references (by identity; a destroyed object equals null).
pub fn same<T: ?Sized>(a: &Option<Gc<T>>, b: &Option<Gc<T>>) -> bool {
    match (a, b) {
        (Some(a), Some(b)) => Gc::ptr_eq(a, b),
        (None, None) => true,
        _ => false,
    }
}

/// `Debug.LogError(msg)`.
pub fn log_error(msg: &str) { crate::error!("{msg}"); }
/// `Debug.LogWarning(msg)`.
pub fn log_warning(msg: &str) { crate::warn!("{msg}"); }
/// `Debug.Log(msg)`.
pub fn log(msg: &str) { crate::info!("{msg}"); }

/// Implicit `Color -> Color32` (Unity 4: `(byte)(Mathf.Clamp01(c) * 255f)`, truncating).
pub fn color32_from(c: Vec4) -> uc::Color32 {
    let b = |v: f32| (clamp01(v) * 255.0) as u8;
    uc::Color32::new(b(c.x), b(c.y), b(c.z), b(c.w))
}
/// Implicit `Color32 -> Color` (`c / 255f`).
pub fn color_from32(c: uc::Color32) -> Vec4 { c.to_color() }

/// `mesh.uv = uvs` (Vector2[] -> engine uv pairs).
pub fn mesh_set_uv(m: &Gc<Mesh>, uvs: &[Vec2]) { m.m().set_uv(uvs.iter().map(|u| [u.x, u.y]).collect()); }
/// `mesh.uv2 = uvs` (engine Mesh::set_uv2, which throws like Unity on a length mismatch).
pub fn mesh_set_uv2(m: &Gc<Mesh>, uvs: &[Vec2]) { m.m().set_uv2(uvs.iter().map(|u| [u.x, u.y]).collect()); }
/// `mesh.triangles = indices`.
pub fn mesh_set_triangles(m: &Gc<Mesh>, indices: &[i32]) { m.m().set_triangles(indices.iter().map(|&i| i as u32).collect(), 0); }
/// `mesh.SetTriangles(indices, sub)`.
pub fn mesh_set_triangles_sub(m: &Gc<Mesh>, indices: &[i32], sub: i32) {
    m.m().set_triangles(indices.iter().map(|&i| i as u32).collect(), sub as usize);
}
/// `mesh.subMeshCount = n`.
pub fn mesh_set_sub_mesh_count(m: &Gc<Mesh>, n: i32) {
    m.m().submeshes.resize(n.max(0) as usize, Vec::new());
    m.m().mark_dirty();
}
/// `mesh.colors32 = c` (the engine mesh keeps float colours: c / 255).
pub fn mesh_set_colors32(m: &Gc<Mesh>, c: &[uc::Color32]) { m.m().set_colors(c.iter().map(|c| c.to_color()).collect()); }
/// `mesh.colors = c`.
pub fn mesh_set_colors(m: &Gc<Mesh>, c: &[Vec4]) { m.m().set_colors(c.to_vec()); }
/// `mesh.normals = n`. PORT: tangents are not stored by the engine mesh (no tk2d shader uses them).
pub fn mesh_set_normals(m: &Gc<Mesh>, n: &[Vec3]) { m.m().set_normals(n.to_vec()); }
pub fn mesh_set_tangents(_m: &Gc<Mesh>, _t: &[Vec4]) {}
/// `mesh.bounds`.
pub fn mesh_bounds(m: &Gc<Mesh>) -> crate::engine::physics::Bounds { crate::engine::physics::Bounds { min: m.bounds_min, max: m.bounds_max } }
/// `mesh.bounds = b`.
pub fn mesh_set_bounds(m: &Gc<Mesh>, b: crate::engine::physics::Bounds) {
    let s = m.m();
    s.bounds_min = b.min;
    s.bounds_max = b.max;
}
/// `new Mesh()` with `hideFlags = DontSave` (hide flags have no meaning here).
pub fn new_mesh() -> Gc<Mesh> { Mesh::new() }
/// `Object.DestroyImmediate(mesh)`.
pub fn destroy_mesh_immediate(m: &Gc<Mesh>) { m.m().destroy(); }

/// `new Bounds(center, size)`.
pub fn bounds_new(center: Vec3, size: Vec3) -> crate::engine::physics::Bounds {
    crate::engine::physics::Bounds { min: center - size * 0.5, max: center + size * 0.5 }
}
pub fn bounds_center(b: &crate::engine::physics::Bounds) -> Vec3 { (b.min + b.max) * 0.5 }
pub fn bounds_size(b: &crate::engine::physics::Bounds) -> Vec3 { b.max - b.min }
pub fn bounds_extents(b: &crate::engine::physics::Bounds) -> Vec3 { (b.max - b.min) * 0.5 }
/// `bounds.Encapsulate(p)`.
pub fn bounds_encapsulate(b: &mut crate::engine::physics::Bounds, p: Vec3) {
    b.min = b.min.min(p);
    b.max = b.max.max(p);
}

/// `GetComponent<MeshFilter>()`.
pub fn mesh_filter(go: &Gc<GameObject>) -> Option<Gc<crate::engine::builtin::MeshFilter>> {
    go.get_component::<crate::engine::builtin::MeshFilter>()
}
/// `GetComponent<MeshFilter>().mesh = m`.
pub fn set_mesh_filter_mesh(go: &Gc<GameObject>, m: Option<Gc<Mesh>>) {
    if let Some(f) = mesh_filter(go) {
        f.set_mesh(m);
    } else {
        panic!("NullReferenceException: no MeshFilter on {}", go.name);
    }
}

/// `component.renderer` (Unity 4 shortcut property): the GameObject's Renderer.
pub fn renderer(go: &Gc<GameObject>) -> Option<crate::engine::generic::RendererRef> { crate::engine::generic::RendererRef::of(go) }
/// The Renderer as a component slot (fields typed `Renderer` are CompSlots in the skeletons).
pub fn renderer_slot(go: &Gc<GameObject>) -> Option<CompSlot> {
    let r = renderer(go)?;
    let a = r.addr();
    go.comps.iter().find(|s| s.c.addr() == a).cloned()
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
/// `renderer.enabled` / `renderer.enabled = v` on a Renderer slot.
pub fn slot_renderer_enabled(r: &CompSlot) -> bool { r.c.base().enabled }

thread_local! {
    static SORTING_ORDER: RefCell<HashMap<usize, i32>> = RefCell::new(HashMap::new());
}
/// `renderer.sortingOrder`.
/// ENGINE-GAP: Renderer.sortingOrder (Unity 4.3+) is not kept by the engine renderers; the value is stored here
/// by renderer address so scripts read back what they wrote (drawing order is unaffected).
pub fn renderer_sorting_order(r: &CompSlot) -> i32 { SORTING_ORDER.with(|m| m.borrow().get(&r.c.addr()).copied().unwrap_or(0)) }
pub fn renderer_set_sorting_order(r: &CompSlot, v: i32) { SORTING_ORDER.with(|m| { m.borrow_mut().insert(r.c.addr(), v); }); }

/// `go.AddComponent<T>()` for a script type with a Default value (Awake runs inside, like Unity).
pub fn add_component_default<T: Component + Default>(go: &Gc<GameObject>) -> Gc<T> {
    crate::engine::scene::add_component(go, T::default())
}

/// `transform.parent = p` (keeps the world position, like Unity's setter).
pub fn set_parent(t: &Gc<Transform>, p: Option<&Gc<Transform>>) { crate::engine::scene::set_parent(t, p, true); }

/// `transform.localScale` etc. helpers.
pub fn local_position(t: &Gc<Transform>) -> Vec3 { t.local_position }
pub fn set_local_position(t: &Gc<Transform>, v: Vec3) { t.m().local_position = v; }
pub fn set_position(t: &Gc<Transform>, v: Vec3) { t.m().set_position(v); }

/// `Object.DestroyImmediate(component)`.
/// PORT: the engine only destroys components at the end of the frame (`scene::destroy_component`).
pub fn destroy_component_immediate<T: Component>(c: &Gc<T>) {
    let go = c.base().game_object();
    let addr = c.addr();
    if let Some(slot) = go.comps.iter().find(|s| s.c.addr() == addr).cloned() {
        crate::engine::scene::destroy_component(&slot);
    }
}
/// `Object.Destroy(component)`.
pub fn destroy_component<T: Component>(c: &Gc<T>) { destroy_component_immediate(c) }

/// `Array.Sort(array, comparison)`.
/// PORT: Mono's Array.Sort is an unstable introsort; this is a stable merge sort. Only the order of elements
/// that compare equal can differ.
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

/// `GetComponent<MeshCollider>()`.
pub fn get_mesh_collider(go: &Gc<GameObject>) -> Option<Gc<crate::engine::physics::Collider>> {
    go.get_components::<crate::engine::physics::Collider>().into_iter().find(|c| c.is_mesh())
}
/// `GetComponent<BoxCollider>()`.
pub fn get_box_collider(go: &Gc<GameObject>) -> Option<Gc<crate::engine::physics::Collider>> {
    go.get_components::<crate::engine::physics::Collider>().into_iter().find(|c| c.is_box())
}
/// `base.collider` (any Collider).
pub fn get_collider(go: &Gc<GameObject>) -> Option<Gc<crate::engine::physics::Collider>> {
    go.get_component::<crate::engine::physics::Collider>()
}
/// `gameObject.AddComponent<MeshCollider>()`: Unity takes the MeshFilter's mesh as sharedMesh.
pub fn add_mesh_collider(go: &Gc<GameObject>) -> Gc<crate::engine::physics::Collider> {
    let m = go.get_component::<crate::engine::builtin::MeshFilter>().and_then(|f| f.mesh.clone()).unwrap_or_else(Mesh::new);
    crate::engine::scene::add_component(go, crate::engine::physics::Collider::new_mesh(m, false))
}
/// `gameObject.AddComponent<BoxCollider>()`: Unity fits a new BoxCollider to the MeshFilter's mesh bounds.
pub fn add_box_collider(go: &Gc<GameObject>) -> Gc<crate::engine::physics::Collider> {
    let (c, s) = match go.get_component::<crate::engine::builtin::MeshFilter>().and_then(|f| f.mesh.clone()) {
        Some(m) if !m.vertices.is_empty() => ((m.bounds_min + m.bounds_max) * 0.5, m.bounds_max - m.bounds_min),
        _ => (Vec3::ZERO, Vec3::ONE),
    };
    crate::engine::scene::add_component(go, crate::engine::physics::Collider::new_box(c, s))
}
/// `boxCollider.size` / `.center`.
pub fn box_size(c: &Gc<crate::engine::physics::Collider>) -> Vec3 {
    if let crate::engine::physics::ColliderShape::Box { size, .. } = &c.shape { *size } else { Vec3::ZERO }
}
pub fn box_set_size(c: &Gc<crate::engine::physics::Collider>, s: Vec3) {
    if let crate::engine::physics::ColliderShape::Box { size, .. } = &mut c.m().shape { *size = s; }
}
pub fn box_center(c: &Gc<crate::engine::physics::Collider>) -> Vec3 { c.center() }
pub fn box_set_center(c: &Gc<crate::engine::physics::Collider>, v: Vec3) { c.m().set_center(v); }

/// `gameObject.AddComponent<EdgeCollider2D>()`.
/// ENGINE-GAP: no 2D physics in the engine; the component is the opaque uc::EdgeCollider2D (BTB2's sprites use
/// 3D colliders, Physics2D sprites are not in its data).
pub fn add_edge_collider2d(go: &Gc<GameObject>) -> Gc<uc::EdgeCollider2D> {
    crate::engine::scene::add_component(go, uc::EdgeCollider2D::default())
}
/// `edgeCollider2D.points = p`. ENGINE-GAP: no 2D physics (see add_edge_collider2d); the points are dropped.
pub fn edge_collider2d_set_points(_c: &Gc<uc::EdgeCollider2D>, _p: &[Vec2]) {}

/// The component slot of a component given by its Base and address (works for `Gc<dyn Trait>` references).
pub fn slot_of(base: &crate::engine::scene::Base, addr: usize) -> Option<CompSlot> {
    let go = base.game_object.upgrade()?;
    go.comps.iter().find(|s| s.c.addr() == addr).cloned()
}
/// `behaviour.enabled = v` (OnEnable/OnDisable run like Unity).
pub fn set_enabled_base(base: &crate::engine::scene::Base, addr: usize, v: bool) {
    match slot_of(base, addr) {
        Some(s) => s.set_enabled(v),
        None => panic!("NullReferenceException: component not attached"),
    }
}
/// `behaviour.enabled = v` for a typed component.
pub fn set_enabled<T: Component>(c: &Gc<T>, v: bool) { set_enabled_base(c.base(), c.addr(), v) }
/// `behaviour.isActiveAndEnabled`-free `behaviour.enabled`.
pub fn enabled<T: Component>(c: &Gc<T>) -> bool { c.base().enabled }

/// Raises a C# event with no arguments (`if (E != null) E();`): every handler, in subscription order.
/// The list is copied first, as a delegate invocation list is immutable while it runs.
pub fn fire0(ev: &Vec<std::rc::Rc<dyn Fn()>>) {
    let list = ev.clone();
    for h in list.iter() { h(); }
}
/// Raises a C# event with one argument.
pub fn fire1<A: Clone>(ev: &Vec<std::rc::Rc<dyn Fn(A)>>, a: A) {
    let list = ev.clone();
    for h in list.iter() { h(a.clone()); }
}
/// `ev += h` for a handler identified by `Rc` (C# delegates compare by target + method; here by pointer).
pub fn ev_add<F: ?Sized>(ev: &mut Vec<std::rc::Rc<F>>, h: std::rc::Rc<F>) { ev.push(h); }
/// `ev -= h`: removes the last matching subscription, like `Delegate.Remove`.
pub fn ev_remove<F: ?Sized>(ev: &mut Vec<std::rc::Rc<F>>, h: &std::rc::Rc<F>) {
    if let Some(i) = ev.iter().rposition(|x| std::ptr::addr_eq(std::rc::Rc::as_ptr(x), std::rc::Rc::as_ptr(h))) { ev.remove(i); }
}

thread_local! {
    static DELEGATES: std::cell::RefCell<std::collections::HashMap<(usize, &'static str), std::rc::Rc<dyn std::any::Any>>> = std::cell::RefCell::new(std::collections::HashMap::new());
}
/// A C# method-group delegate (`target.Method`): the same (target address, method name) always gives the
/// same `Rc`, so `ev -= Method` removes what `ev += Method` added (C# delegate equality = target + method).
pub fn delegate0(target: usize, method: &'static str, make: impl FnOnce() -> std::rc::Rc<dyn Fn()>) -> std::rc::Rc<dyn Fn()> {
    DELEGATES.with(|d| {
        let mut d = d.borrow_mut();
        if let Some(x) = d.get(&(target, method)) {
            if let Some(r) = x.downcast_ref::<std::rc::Rc<dyn Fn()>>() { return r.clone(); }
        }
        let r = make();
        d.insert((target, method), std::rc::Rc::new(r.clone()));
        r
    })
}
/// One-argument form of `delegate0`.
pub fn delegate1<A: 'static>(target: usize, method: &'static str, make: impl FnOnce() -> std::rc::Rc<dyn Fn(A)>) -> std::rc::Rc<dyn Fn(A)> {
    DELEGATES.with(|d| {
        let mut d = d.borrow_mut();
        if let Some(x) = d.get(&(target, method)) {
            if let Some(r) = x.downcast_ref::<std::rc::Rc<dyn Fn(A)>>() { return r.clone(); }
        }
        let r = make();
        d.insert((target, method), std::rc::Rc::new(r.clone()));
        r
    })
}

/// `go.SendMessage(name, obj, options)` with a component (or other object) argument.
pub fn send_message_obj<T: 'static>(go: &Gc<GameObject>, name: &str, obj: Gc<T>, require_receiver: bool) {
    use crate::engine::messages::{send_message, SendMessageOptions};
    let arg: crate::engine::messages::Arg = Some(std::rc::Rc::new(obj) as std::rc::Rc<dyn std::any::Any>);
    send_message(go, name, arg, if require_receiver { SendMessageOptions::RequireReceiver } else { SendMessageOptions::DontRequireReceiver });
}

/// `new tk2dUITouch(Touch touch)`: phase, fingerId and position; deltaPosition/deltaTime self-assign in the
/// C# constructor and so stay zero.
// PORT: uc::Touch is opaque (Input.touches comes from the engine), so the struct constructor is used directly.
pub fn ui_touch_from(t: &crate::engine::input::Touch) -> crate::btb2::assembly_c_sharp::tk2d_ui_touch::tk2dUITouch {
    crate::btb2::assembly_c_sharp::tk2d_ui_touch::tk2dUITouch::new(uc::TouchPhase::from_i32(t.phase as i32), t.finger_id, t.position, Vec2::ZERO, 0.0)
}

/// `Object.Destroy(gameObject)`.
pub fn destroy_go(go: &Gc<GameObject>) { crate::engine::scene::destroy(go) }

/// `Screen.width` / `Screen.height`.
pub fn screen_width() -> i32 { crate::engine::render::screen_size().0 as i32 }
pub fn screen_height() -> i32 { crate::engine::render::screen_size().1 as i32 }

/// `Vector3.Lerp(a, b, t)` (Unity 4: t clamped to 0..1).
pub fn v3_lerp(a: Vec3, b: Vec3, t: f32) -> Vec3 { let t = clamp01(t); Vec3::new(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t, a.z + (b.z - a.z) * t) }
/// `Vector2.Lerp(a, b, t)` (t clamped).
pub fn v2_lerp(a: Vec2, b: Vec2, t: f32) -> Vec2 { let t = clamp01(t); Vec2::new(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t) }
/// `Vector3.normalized` (zero below magnitude 1E-05, like Unity).
pub fn v3_normalized(v: Vec3) -> Vec3 { let m = v.length(); if m > 1E-05 { v / m } else { Vec3::ZERO } }
/// `Mathf.SmoothStep`.
pub fn smooth_step(from: f32, to: f32, t: f32) -> f32 { crate::engine::umath3::mathf::smooth_step(from, to, t) }
/// `Mathf.Repeat`.
pub fn repeat(t: f32, length: f32) -> f32 { t - (t / length).floor() * length }

/// `transform.eulerAngles`.
pub fn euler_angles(t: &Gc<Transform>) -> Vec3 { crate::engine::umath3::euler_angles(t.rotation()) }
/// `transform.localEulerAngles`.
pub fn local_euler_angles(t: &Gc<Transform>) -> Vec3 { crate::engine::umath3::euler_angles(t.local_rotation) }
/// `transform.localEulerAngles = v`.
pub fn set_local_euler_angles(t: &Gc<Transform>, v: Vec3) { t.m().local_rotation = crate::engine::umath3::euler(v); }
/// `transform.Rotate(axis, angle)` (Space.Self): localRotation *= AngleAxis(angle, axis). A zero axis is no rotation.
pub fn rotate_axis(t: &Gc<Transform>, axis: Vec3, angle: f32) {
    let n = axis.normalize_or_zero();
    if n == Vec3::ZERO { return; }
    let q = crate::engine::Quat::from_axis_angle(n, angle * crate::engine::umath3::DEG2RAD);
    let lr = t.local_rotation;
    t.m().local_rotation = (lr * q).normalize();
}
/// `transform.localToWorldMatrix.MultiplyPoint(p)`.
pub fn local_to_world_point(t: &Gc<Transform>, p: Vec3) -> Vec3 { t.local_to_world().transform_point3(p) }
/// `transform.localToWorldMatrix.MultiplyVector(v)`.
pub fn local_to_world_vector(t: &Gc<Transform>, v: Vec3) -> Vec3 { t.local_to_world().transform_vector3(v) }
/// `transform.worldToLocalMatrix.MultiplyPoint(p)`.
pub fn world_to_local_point(t: &Gc<Transform>, p: Vec3) -> Vec3 { t.world_to_local().transform_point3(p) }
/// `transform.worldToLocalMatrix.MultiplyVector(v)`.
pub fn world_to_local_vector(t: &Gc<Transform>, v: Vec3) -> Vec3 { t.world_to_local().transform_vector3(v) }
/// `t.gameObject.SetActive(v)`.
pub fn tr_set_active(t: &Gc<Transform>, v: bool) { crate::engine::scene::set_active(&t.game_object(), v) }

/// `Mathf.SmoothDamp(current, target, ref currentVelocity, smoothTime, maxSpeed, deltaTime)` (Unity's code).
pub fn smooth_damp(current: f32, target: f32, current_velocity: &mut f32, smooth_time: f32, max_speed: f32, delta_time: f32) -> f32 {
    let smooth_time = smooth_time.max(0.0001);
    let num = 2.0 / smooth_time;
    let num2 = num * delta_time;
    let num3 = 1.0 / (1.0 + num2 + 0.48 * num2 * num2 + 0.235 * num2 * num2 * num2);
    let mut num4 = current - target;
    let num5 = target;
    let num6 = max_speed * smooth_time;
    num4 = clamp_f(num4, -num6, num6);
    let target = current - num4;
    let num7 = (*current_velocity + num * num4) * delta_time;
    *current_velocity = (*current_velocity - num * num7) * num3;
    let mut num8 = target + (num4 + num7) * num3;
    if (num5 - current > 0.0) == (num8 > num5) {
        num8 = num5;
        *current_velocity = (num8 - num5) / delta_time;
    }
    num8
}

/// The method-group delegate `this.Method` (no arguments) for `ev += Method` / `ev -= Method`: the same
/// (object, method) gives the same `Rc` (see delegate0). The handler holds the object weakly.
pub fn handler0<T: 'static>(this: &Gc<T>, method: &'static str, f: fn(&Gc<T>)) -> std::rc::Rc<dyn Fn()> {
    let w = this.downgrade();
    handler_cached(this, method, move || std::rc::Rc::new(move || { if let Some(s) = w.upgrade() { f(&s) } }) as std::rc::Rc<dyn Fn()>)
}
/// One-argument form of `handler0`.
pub fn handler1<T: 'static, A: 'static>(this: &Gc<T>, method: &'static str, f: fn(&Gc<T>, A)) -> std::rc::Rc<dyn Fn(A)> {
    let w = this.downgrade();
    handler_cached(this, method, move || std::rc::Rc::new(move |a: A| { if let Some(s) = w.upgrade() { f(&s, a) } }) as std::rc::Rc<dyn Fn(A)>)
}
/// Two-argument form of `handler0` (`Action<A, B>` events such as tk2dUILayout.OnReshape).
pub fn handler2<T: 'static, A: 'static, B: 'static>(this: &Gc<T>, method: &'static str, f: fn(&Gc<T>, A, B)) -> std::rc::Rc<dyn Fn(A, B)> {
    let w = this.downgrade();
    handler_cached(this, method, move || std::rc::Rc::new(move |a: A, b: B| { if let Some(s) = w.upgrade() { f(&s, a, b) } }) as std::rc::Rc<dyn Fn(A, B)>)
}
thread_local! {
    static HANDLERS: std::cell::RefCell<std::collections::HashMap<(usize, &'static str), Box<dyn std::any::Any>>> = std::cell::RefCell::new(std::collections::HashMap::new());
}
/// Cache of method-group delegates by (object, method); an entry whose object died is replaced (a new object
/// can reuse the address).
fn handler_cached<T: 'static, R: Clone + 'static>(this: &Gc<T>, method: &'static str, make: impl FnOnce() -> R) -> R {
    HANDLERS.with(|h| {
        let mut h = h.borrow_mut();
        let key = (this.addr(), method);
        if let Some(x) = h.get(&key) {
            if let Some((w, r)) = x.downcast_ref::<(crate::engine::gc::WeakGc<T>, R)>() {
                if w.upgrade().map(|g| Gc::ptr_eq(&g, this)).unwrap_or(false) { return r.clone(); }
            }
        }
        let r = make();
        h.insert(key, Box::new((this.downgrade(), r.clone())));
        r
    })
}
/// Raises a C# event with two arguments.
pub fn fire2<A: Clone, B: Clone>(ev: &Vec<std::rc::Rc<dyn Fn(A, B)>>, a: A, b: B) {
    let list = ev.clone();
    for h in list.iter() { h(a.clone(), b.clone()); }
}

/// `GetComponent<T>()` where T has subclasses (`T::dyn_from_slot`): the first live component that is a T.
pub fn get_component_dyn<D: ?Sized>(go: &Gc<GameObject>, conv: fn(&CompSlot) -> Option<Gc<D>>) -> Option<Gc<D>> {
    go.comps.iter().filter(|s| !s.c.base().is_destroyed()).find_map(|s| conv(s))
}
/// `Object.Instantiate(component) as T` for a component referenced through a subclass trait object: copies its
/// GameObject tree and returns the copy of the component.
pub fn instantiate_dyn<D: ?Sized>(base: &crate::engine::scene::Base, addr: usize, conv: fn(&CompSlot) -> Option<Gc<D>>) -> Option<Gc<D>> {
    let go = base.game_object();
    let (_, map) = crate::engine::scene::instantiate_live(&go, None, None, false);
    map.slot_at(addr).and_then(|s| conv(&s))
}
/// Unity's `obj != null` for a component held as a subclass trait object (`base` reaches its Base).
pub fn alive_dyn<D: ?Sized>(x: &Option<Gc<D>>, base: impl Fn(&D) -> &crate::engine::scene::Base) -> bool {
    match x {
        Some(g) => !base(&**g).is_destroyed(),
        None => false,
    }
}
/// `obj != null` for an optional tk2dUILayout (or subclass).
pub fn layout_alive(x: &Option<Gc<dyn crate::btb2::assembly_c_sharp::tk2d_ui_layout::tk2dUILayoutVirtual>>) -> bool {
    alive_dyn(x, |l| &l.tk2d_ui_layout().base)
}
/// `transform.Find(name)`.
pub fn tr_find(t: &Gc<Transform>, name: &str) -> Option<Gc<Transform>> { t.find(name) }

/// `float.CompareTo(float)`.
pub fn f32_compare_to(a: f32, b: f32) -> i32 {
    if a < b { -1 } else if a > b { 1 } else if a == b { 0 } else if a.is_nan() { if b.is_nan() { 0 } else { -1 } } else { 1 }
}
