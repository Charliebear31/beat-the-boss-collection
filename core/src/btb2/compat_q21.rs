//! Helpers for the tk2d port of job q21 (tk2dUI* controls, tk2dUtil, tk2dUpdateManager, tile-map builders,
//! SpriteCollectionGenerator) that neither engine/ nor btb2/unity_compat.rs provide yet.
//! Several are adapted from BTB1's reviewed tk2d helpers (btb1::compat_p15, compat_p12); BTB2 code never calls
//! into crate::btb1.

use std::any::{Any, TypeId};
use std::cell::RefCell;
use std::collections::HashMap;
use std::rc::{Rc, Weak};

use crate::btb2::unity_compat as uc;
use crate::engine::physics::Collider;
use crate::engine::render::{Material, Mesh};
use crate::engine::scene::{Component, GameObject, Transform};
use crate::engine::{Gc, Vec2, Vec3, Vec4};

// ------------------------------------------------------------------ Unity null checks

/// Unity's `(bool)comp` / `comp != null` on an optional component: present and not destroyed.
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

/// Unity's `mesh != null` on an optional Mesh: present and not destroyed.
pub fn mesh_alive(m: &Option<Gc<Mesh>>) -> bool {
    match m {
        Some(m) => !m.destroyed,
        None => false,
    }
}

/// Reference equality of two optional objects (C# `a == b` on class references / Unity objects).
pub fn same<T: ?Sized>(a: &Option<Gc<T>>, b: &Option<Gc<T>>) -> bool {
    match (a, b) {
        (Some(a), Some(b)) => a.addr() == b.addr(),
        (None, None) => true,
        _ => false,
    }
}

// ------------------------------------------------------------------ Debug

/// `Debug.LogError(msg)`.
pub fn log_error(msg: &str) { crate::error!("{msg}"); }
/// `Debug.LogWarning(msg)`.
pub fn log_warning(msg: &str) { crate::warn!("{msg}"); }

// ------------------------------------------------------------------ events with method-group handlers
// (same scheme as BTB1's compat_p12: method-group delegates compare by target object + method)

thread_local! {
    /// Handler (by address) -> (target object address, method name, `Weak<F>` to check the address is
    /// still that handler).
    static HANDLERS: RefCell<HashMap<usize, (usize, &'static str, Box<dyn Any>)>> = RefCell::new(HashMap::new());
}

fn rc_addr<F: ?Sized>(f: &Rc<F>) -> usize { Rc::as_ptr(f) as *const u8 as usize }

fn is_handler<F: ?Sized + 'static>(f: &Rc<F>, target: usize, method: &'static str) -> bool {
    let a = rc_addr(f);
    HANDLERS.with(|h| match h.borrow().get(&a) {
        Some((t, m, w)) if *t == target && *m == method => match w.downcast_ref::<Weak<F>>().and_then(|w| w.upgrade()) {
            Some(live) => Rc::ptr_eq(&live, f),
            None => false,
        },
        _ => false,
    })
}

/// `Event += target.Method;`: appends the handler, remembering which (target, method) it stands for.
pub fn event_add<F: ?Sized + 'static>(list: &mut Vec<Rc<F>>, target: usize, method: &'static str, f: Rc<F>) {
    let w: Weak<F> = Rc::downgrade(&f);
    HANDLERS.with(|h| h.borrow_mut().insert(rc_addr(&f), (target, method, Box::new(w) as Box<dyn Any>)));
    list.push(f);
}

/// `Event -= target.Method;`: removes the last handler that stands for the same (target, method), as
/// Delegate.Remove does.
pub fn event_remove<F: ?Sized + 'static>(list: &mut Vec<Rc<F>>, target: usize, method: &'static str) {
    let mut i = list.len();
    while i > 0 {
        i -= 1;
        if is_handler(&list[i], target, method) {
            let f = list.remove(i);
            let a = rc_addr(&f);
            HANDLERS.with(|h| h.borrow_mut().remove(&a));
            return;
        }
    }
}

// ------------------------------------------------------------------ Object / GameObject / Component

/// `go.AddComponent<T>()` for the generic `tk2dUtil.AddComponent<T>`: built-in components the tk2d code adds
/// (MeshFilter, MeshRenderer, EdgeCollider2D, PolygonCollider2D) are made directly, scripts through the
/// registry by class name (Awake runs inside, like Unity). MeshCollider is a `physics::Collider` with a mesh
/// shape: use `add_mesh_collider`.
pub fn add_component_generic<T: Component>(go: &Gc<GameObject>) -> Option<Gc<T>> {
    let tid = TypeId::of::<T>();
    let boxed: Option<Box<dyn Any>> = if tid == TypeId::of::<crate::engine::builtin::MeshFilter>() {
        Some(Box::new(crate::engine::builtin::MeshFilter::new(None)))
    } else if tid == TypeId::of::<crate::engine::render::MeshRenderer>() {
        Some(Box::new(crate::engine::render::MeshRenderer::empty()))
    } else if tid == TypeId::of::<uc::EdgeCollider2D>() {
        Some(Box::new(uc::EdgeCollider2D::default()))
    } else if tid == TypeId::of::<uc::PolygonCollider2D>() {
        Some(Box::new(uc::PolygonCollider2D::default()))
    } else {
        None
    };
    if let Some(b) = boxed {
        if let Ok(v) = b.downcast::<T>() {
            return Some(crate::engine::scene::add_component(go, *v));
        }
    }
    let full = std::any::type_name::<T>();
    let name = full.rsplit("::").next().unwrap_or(full);
    match crate::engine::assets::add_component_by_name(go, name) {
        Some(slot) => Gc::<T>::from_any(&slot.any),
        None => {
            log_warning(&format!("compat_q21: AddComponent<{name}>: no such component class"));
            None
        }
    }
}

/// `GetComponent<MeshCollider>()`.
pub fn get_mesh_collider(go: &Gc<GameObject>) -> Option<Gc<Collider>> {
    go.get_components::<Collider>().into_iter().find(|c| c.is_mesh())
}

/// `gameObject.AddComponent<MeshCollider>()`: Unity takes the MeshFilter's mesh as sharedMesh.
pub fn add_mesh_collider(go: &Gc<GameObject>) -> Gc<Collider> {
    let m = go.get_component::<crate::engine::builtin::MeshFilter>().and_then(|f| f.mesh.clone()).unwrap_or_else(Mesh::new);
    crate::engine::scene::add_component(go, Collider::new_mesh(m, false))
}

/// `Object.DestroyImmediate(gameObject)`.
pub fn destroy_go_immediate(go: &Gc<GameObject>) { crate::engine::scene::destroy_now(go); }

/// `Object.DestroyImmediate(mesh)`.
pub fn destroy_mesh_immediate(m: &Gc<Mesh>) { m.m().destroy(); }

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
pub fn set_parent(t: &Gc<Transform>, p: Option<&Gc<Transform>>) {
    crate::engine::scene::set_parent(t, p, true);
}

/// `(T)Object.FindObjectOfType(typeof(T))`: the first active one.
pub fn find_object_of_type<T: Component>() -> Option<Gc<T>> {
    crate::engine::scene::find_objects_of_type::<T>().into_iter().next()
}

/// `gameObject.hideFlags = HideFlags.HideInHierarchy | HideFlags.HideInInspector`.
/// PORT: editor-only flags (hierarchy / inspector visibility); the engine has no editor, nothing to store.
pub fn set_hide_flags_hide_in_hierarchy_and_inspector(_go: &Gc<GameObject>) {}

/// `Object.DontDestroyOnLoad(go)`.
pub fn dont_destroy_on_load(go: &Gc<GameObject>) { crate::engine::assets::dont_destroy_on_load(go); }

// ------------------------------------------------------------------ Renderer / Material / Mesh

/// `go.renderer` (Unity 4 shortcut).
pub fn renderer(go: &Gc<GameObject>) -> Option<crate::engine::generic::RendererRef> {
    crate::engine::generic::RendererRef::of(go)
}

/// `component.renderer.bounds.extents.x` (C# throws on a missing renderer).
pub fn renderer_bounds_extents(go: &Gc<GameObject>) -> Vec3 {
    let b = renderer(go).expect("MissingComponentException: no Renderer").bounds();
    (b.max - b.min) * 0.5
}

/// `renderer.materials = ms` (assigns the array). PORT: null entries are dropped (the engine renderer holds no
/// null slots).
pub fn renderer_set_materials(go: &Gc<GameObject>, ms: &[Option<Gc<Material>>]) {
    renderer(go).expect("MissingComponentException: no Renderer").set_shared_materials(ms.iter().filter_map(|m| m.clone()).collect());
}

/// `renderer.sortingLayerName = name; renderer.sortingOrder = order;`
/// ENGINE-GAP: Renderer.sortingLayerName / sortingOrder (Unity 4.3+). The engine's MeshRenderer has no
/// sorting layer/order; 3D renderers in Unity 4.5 sort transparent geometry by distance unless set, so the
/// closest behaviour available is to leave the draw order to the engine.
pub fn renderer_set_sorting(_r: &crate::engine::generic::RendererRef, _layer_name: &str, _order: i32) {}

/// `new Material(Shader.Find(name))`: the shader's defaults through engine shader_table (a stand-in material
/// with a warning when the shader has no translation).
pub fn new_material_for_shader(name: &str) -> Gc<Material> {
    match crate::engine::assets::shader_def_for(name) {
        Some(def) => {
            let mut m = crate::engine::shader_table::material(def);
            m.shader_name = name.to_string();
            Gc::new(m)
        }
        None => {
            crate::warn!("compat_q21: Shader.Find({name}): no host shader");
            let m = Material::clone_gc(&crate::engine::assets::default_material());
            m.m().shader_name = name.to_string();
            m
        }
    }
}

/// `mesh.uv = uvs`.
pub fn mesh_set_uv(m: &Gc<Mesh>, uvs: &[Vec2]) {
    m.m().set_uv(uvs.iter().map(|u| [u.x, u.y]).collect());
}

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

// ------------------------------------------------------------------ 2D physics

/// `edgeCollider.points = pts`.
/// ENGINE-GAP: EdgeCollider2D (Box2D, Unity 4.3+) is an opaque component in unity_compat; the engine has no
/// 2D physics, so the points are not stored. tk2d tile maps only build 2D colliders when the sprite
/// collection's physics engine is Physics2D.
pub fn edge_collider_set_points(_c: &Gc<uc::EdgeCollider2D>, _points: &[Vec2]) {
    crate::warn!("compat_q21: EdgeCollider2D.points: no 2D physics in the engine");
}

/// `collider2D.sharedMaterial = m`. ENGINE-GAP: no 2D physics (see `edge_collider_set_points`).
pub fn collider2d_set_shared_material(_c: &Gc<uc::EdgeCollider2D>, _m: Option<Gc<uc::PhysicsMaterial2D>>) {}

// ------------------------------------------------------------------ math

/// `Mathf.Sign` (0 counts as positive, like Unity).
pub fn sign(f: f32) -> f32 { if f >= 0.0 { 1.0 } else { -1.0 } }
/// `Mathf.Clamp01`.
pub fn clamp01(v: f32) -> f32 { if v < 0.0 { 0.0 } else if v > 1.0 { 1.0 } else { v } }
/// `Mathf.Clamp(int, int, int)`.
pub fn clamp_i(v: i32, min: i32, max: i32) -> i32 { if v < min { min } else if v > max { max } else { v } }

/// `Vector2.normalized` (zero below magnitude 1E-05, like Unity).
pub fn v2_normalized(v: Vec2) -> Vec2 {
    let m = (v.x * v.x + v.y * v.y).sqrt();
    if m > 1E-05 { v / m } else { Vec2::ZERO }
}
/// `Vector2.Dot` (x*x + y*y left to right).
pub fn v2_dot(a: Vec2, b: Vec2) -> f32 { a.x * b.x + a.y * b.y }

/// `Vector3.Lerp(a, b, t)` (t clamped to 0..1).
pub fn v3_lerp(a: Vec3, b: Vec3, t: f32) -> Vec3 {
    let t = clamp01(t);
    Vec3::new(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t, a.z + (b.z - a.z) * t)
}

/// `Color.Lerp(a, b, t)` (t clamped to 0..1).
pub fn color_lerp(a: Vec4, b: Vec4, t: f32) -> Vec4 {
    let t = clamp01(t);
    Vec4::new(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t, a.z + (b.z - a.z) * t, a.w + (b.w - a.w) * t)
}

/// Implicit `Color -> Color32` (Unity 4: `(byte)(Mathf.Clamp01(c) * 255f)`, truncating).
pub fn color32_from(c: Vec4) -> uc::Color32 {
    let b = |v: f32| (clamp01(v) * 255.0) as u8;
    uc::Color32::new(b(c.x), b(c.y), b(c.z), b(c.w))
}

/// `Array.Sort<T>(array, comparison)` as Unity 4's Mono 2.6 runs it (Array.cs `qsort<T>`: middle pivot,
/// walls moved in, recursion on both halves), so elements that compare equal under tk2d's tolerance-based
/// comparers end up in the same order as in the original. The wall loops are bounded by low0/high0, so an
/// inconsistent comparer cannot run off the array.
pub fn array_sort_by<T: Clone>(a: &mut [T], cmp: &mut dyn FnMut(&T, &T) -> i32) {
    if a.len() <= 1 { return; }
    mono_qsort(a, 0, a.len() as isize - 1, cmp);
}

fn mono_qsort<T: Clone>(a: &mut [T], low0: isize, high0: isize, cmp: &mut dyn FnMut(&T, &T) -> i32) {
    if low0 >= high0 { return; }
    let mut low = low0;
    let mut high = high0;
    let mid = low + ((high - low) / 2);
    let key_pivot = a[mid as usize].clone();
    loop {
        while low < high0 && cmp(&a[low as usize], &key_pivot) < 0 { low += 1; }
        while high > low0 && cmp(&key_pivot, &a[high as usize]) < 0 { high -= 1; }
        if low <= high {
            a.swap(low as usize, high as usize);
            low += 1;
            high -= 1;
        } else {
            break;
        }
    }
    if low0 < high { mono_qsort(a, low0, high, cmp); }
    if low < high0 { mono_qsort(a, low, high0, cmp); }
}

// ------------------------------------------------------------------ strings

/// `int.Parse(s)` (invariant: optional surrounding white space, optional sign, decimal digits; throws
/// FormatException / OverflowException like .NET).
pub fn int_parse(s: &str) -> i32 {
    let t = s.trim_matches(|c: char| c.is_whitespace());
    let (neg, digits) = match t.as_bytes().first() {
        Some(b'-') => (true, &t[1..]),
        Some(b'+') => (false, &t[1..]),
        _ => (false, t),
    };
    if digits.is_empty() || !digits.bytes().all(|b| b.is_ascii_digit()) {
        panic!("FormatException: Input string was not in the correct format ({s:?})");
    }
    let mut v: i64 = 0;
    for b in digits.bytes() {
        v = v * 10 + (b - b'0') as i64;
        if v > i32::MAX as i64 + 1 { panic!("OverflowException: Value was either too large or too small for an Int32 ({s:?})"); }
    }
    let v = if neg { -v } else { v };
    if v > i32::MAX as i64 || v < i32::MIN as i64 { panic!("OverflowException: Value was either too large or too small for an Int32 ({s:?})"); }
    v as i32
}

/// `text.Split()` (no separators: splits on every white-space char, empty entries kept).
pub fn split_whitespace_keep_empty(s: &str) -> Vec<String> {
    s.split(|c: char| c.is_whitespace()).map(|p| p.to_string()).collect()
}

/// `new StringReader(s)` + `ReadLine()` until null: lines end at "\n", "\r" or "\r\n"; a final line without
/// an ending is returned, an empty string after the last ending is not.
pub fn read_lines(s: &str) -> Vec<String> {
    let mut out = Vec::new();
    let b: Vec<char> = s.chars().collect();
    let mut i = 0;
    let mut cur = String::new();
    while i < b.len() {
        let c = b[i];
        if c == '\n' || c == '\r' {
            out.push(std::mem::take(&mut cur));
            if c == '\r' && i + 1 < b.len() && b[i + 1] == '\n' { i += 1; }
        } else {
            cur.push(c);
        }
        i += 1;
    }
    if !cur.is_empty() { out.push(cur); }
    out
}

/// `Vector2.ToString()` (Unity 4: "(x, y)" with one decimal).
pub fn v2_to_string(v: Vec2) -> String {
    format!("({}, {})", crate::engine::clr::f32_fixed(v.x, 1), crate::engine::clr::f32_fixed(v.y, 1))
}

// ------------------------------------------------------------------ Application / Input

/// UnityEngine.RuntimePlatform values the tk2d code compares with.
pub const RUNTIME_PLATFORM_OSX_EDITOR: i32 = 0;
pub const RUNTIME_PLATFORM_WINDOWS_EDITOR: i32 = 7;

/// `Application.platform`.
pub fn application_platform() -> i32 { crate::engine::application::platform() }

/// The fields of a `UnityEngine.Touch` value: (phase, fingerId, position).
/// ENGINE-GAP: `uc::Touch` is an opaque struct in unity_compat (the engine's touch is engine::input::Touch);
/// until unity_compat maps it, nothing can be read from it, so this returns Unity's default Touch.
pub fn touch_parts(_t: &uc::Touch) -> (uc::TouchPhase, i32, Vec2) {
    (uc::TouchPhase::Began, 0, Vec2::ZERO)
}

// ------------------------------------------------------------------ tk2dUIToggleButton as `this`

/// A `tk2dUIToggleButton` (or subclass) behind `Rc<dyn Any>` back as `Gc<dyn tk2dUIToggleButtonVirtual>`
/// (C# passes `this` to the OnToggle event).
pub fn toggle_button_dyn(a: Rc<dyn Any>) -> Option<Gc<dyn crate::btb2::assembly_c_sharp::tk2d_ui_toggle_button::tk2dUIToggleButtonVirtual>> {
    use crate::btb2::assembly_c_sharp::tk2d_ui_toggle_button::tk2dUIToggleButton;
    use crate::btb2::assembly_c_sharp::tk2d_ui_toggle_control::tk2dUIToggleControl;
    if let Some(g) = Gc::<tk2dUIToggleButton>::from_any(&a) { return Some(g); }
    if let Some(g) = Gc::<tk2dUIToggleControl>::from_any(&a) { return Some(g); }
    None
}
