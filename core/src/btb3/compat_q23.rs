//! Helpers for job q23 (BTB2 Assembly-CSharp-firstpass: JNI, Kiip, MiniJSONOld, MiniJsonExtensions,
//! MiniJSON.Json; Assembly-UnityScript-firstpass: the decompiled UnityScript effect scripts): storage for the
//! opaque `uc::Hashtable`, C# `object` boxing conventions, a .NET `StringReader`, and Unity API shims.

// PORT: BTB3 copy of btb2/compat_q23.rs (same helpers, typed to BTB3's unity_compat).
use crate::btb3::unity_compat as uc;
use crate::engine::generic::RendererRef;
use crate::engine::render::Material;
use crate::engine::scene::{self, GameObject, Transform};
use crate::engine::{umath3, Gc, Quat, Vec3};
use std::any::Any;
use std::cell::{RefCell, UnsafeCell};
use std::collections::HashMap;
use std::rc::{Rc, Weak};

// ================================================================ null checks

/// A C# dereference of a reference that may be null: throws NullReferenceException there.
pub fn nn<T: ?Sized>(x: &Option<Gc<T>>) -> Gc<T> {
    x.clone().expect("NullReferenceException")
}

// ================================================================ System.Collections.Hashtable

// ENGINE-GAP: btb2's `uc::Hashtable` is an opaque stub (no storage). BTB1's unity_compat has the real one
// (`entries: Vec<(Rc<dyn Any>, Object)>` + get/set/contains/iter, box_hashtable, as_hashtable, object_key_eq);
// until btb2's gets it, the entries of each table live here, keyed by the table's address (a weak reference
// tells a reused address from the same table). Entries are in insertion order (.NET's Hashtable enumerates in
// bucket order: PORT, as in BTB1).

struct HtStore {
    owner: Weak<UnsafeCell<uc::Hashtable>>,
    entries: Vec<(Rc<dyn Any>, uc::Object)>,
}

thread_local! {
    static HT: RefCell<HashMap<usize, HtStore>> = RefCell::new(HashMap::new());
}

fn with_entries<R>(h: &Gc<uc::Hashtable>, f: impl FnOnce(&mut Vec<(Rc<dyn Any>, uc::Object)>) -> R) -> R {
    let addr = h.addr();
    HT.with(|m| {
        let mut m = m.borrow_mut();
        let same = match m.get(&addr) {
            Some(s) => s.owner.upgrade().map_or(false, |o| Rc::ptr_eq(&o, &h.0)),
            None => false,
        };
        if !same {
            if m.len() > 1024 { m.retain(|_, s| s.owner.strong_count() > 0); }
            m.insert(addr, HtStore { owner: Rc::downgrade(&h.0), entries: Vec::new() });
        }
        f(&mut m.get_mut(&addr).unwrap().entries)
    })
}

/// .NET `object.Equals` for boxed keys (strings and numbers by value, other objects by reference).
pub fn object_key_eq(a: &Rc<dyn Any>, b: &Rc<dyn Any>) -> bool {
    if Rc::ptr_eq(a, b) { return true; }
    macro_rules! by_value { ($($t:ty),*) => { $( if let (Some(x), Some(y)) = (a.downcast_ref::<$t>(), b.downcast_ref::<$t>()) { return x == y; } )* }; }
    by_value!(String, &'static str, i32, i64, u32, u64, f32, f64, bool, char);
    if let (Some(x), Some(y)) = (a.downcast_ref::<String>(), b.downcast_ref::<&'static str>()) { return x == y; }
    if let (Some(x), Some(y)) = (a.downcast_ref::<&'static str>(), b.downcast_ref::<String>()) { return x == y; }
    false
}

fn key_of(key: &uc::Object) -> Rc<dyn Any> {
    key.clone().unwrap_or_else(|| panic!("ArgumentNullException: Key cannot be null."))
}

/// `new Hashtable()`.
pub fn ht_new() -> Gc<uc::Hashtable> {
    let h = Gc::new(uc::Hashtable::default());
    with_entries(&h, |e| e.clear());
    h
}

/// `hashtable[key] = value` (replaces or adds).
pub fn ht_set(h: &Gc<uc::Hashtable>, key: uc::Object, value: uc::Object) {
    let k = key_of(&key);
    with_entries(h, |e| match e.iter().position(|(x, _)| object_key_eq(x, &k)) {
        Some(i) => e[i].1 = value,
        None => e.push((k, value)),
    })
}

/// `hashtable[key]` (null when missing).
pub fn ht_get(h: &Gc<uc::Hashtable>, key: &uc::Object) -> uc::Object {
    let k = key_of(key);
    with_entries(h, |e| e.iter().find(|(x, _)| object_key_eq(x, &k)).and_then(|(_, v)| v.clone()))
}

/// `hashtable["key"]`.
pub fn ht_get_str(h: &Gc<uc::Hashtable>, key: &str) -> uc::Object { ht_get(h, &box_string(key)) }

/// `hashtable.ContainsKey(key)`.
pub fn ht_contains_key(h: &Gc<uc::Hashtable>, key: &uc::Object) -> bool {
    let k = key_of(key);
    with_entries(h, |e| e.iter().any(|(x, _)| object_key_eq(x, &k)))
}

/// `hashtable.Count`.
pub fn ht_count(h: &Gc<uc::Hashtable>) -> i32 { with_entries(h, |e| e.len() as i32) }

/// `hashtable.GetEnumerator()`: a snapshot of the entries (key, value).
pub fn ht_entries(h: &Gc<uc::Hashtable>) -> Vec<(uc::Object, uc::Object)> {
    with_entries(h, |e| e.iter().map(|(k, v)| (Some(k.clone()), v.clone())).collect())
}

// ================================================================ boxing (C# `object` values)
// string = Rc<String>, double = Rc<f64>, long = Rc<i64>, bool = Rc<bool>, char = Rc<char>,
// Hashtable = the table itself (`Gc::into_any`, so every holder shares one table),
// ArrayList / List<object> / object[] = Rc<Vec<uc::Object>>,
// Dictionary<string, string> = Rc<uc::Dictionary<String, String>>,
// Dictionary<string, object> = Rc<uc::Dictionary<String, uc::Object>> (MiniJSON.Json.Deserialize).

pub fn box_string(s: &str) -> uc::Object { Some(Rc::new(s.to_string())) }
pub fn box_f64(v: f64) -> uc::Object { Some(Rc::new(v)) }
pub fn box_i64(v: i64) -> uc::Object { Some(Rc::new(v)) }
pub fn box_bool(v: bool) -> uc::Object { Some(Rc::new(v)) }
pub fn box_hashtable(h: Option<Gc<uc::Hashtable>>) -> uc::Object { h.map(|h| h.into_any()) }
pub fn box_array_list(v: Option<Vec<uc::Object>>) -> uc::Object { v.map(|v| Rc::new(v) as Rc<dyn Any>) }
pub fn box_dictionary(d: Option<uc::Dictionary<String, uc::Object>>) -> uc::Object { d.map(|d| Rc::new(d) as Rc<dyn Any>) }

/// `o as Hashtable` (also accepts a table boxed as `Rc<Gc<Hashtable>>`).
pub fn as_hashtable(o: &uc::Object) -> Option<Gc<uc::Hashtable>> {
    let a = o.as_ref()?;
    Gc::<uc::Hashtable>::from_any(a).or_else(|| a.downcast_ref::<Gc<uc::Hashtable>>().cloned())
}
/// `o as ArrayList`.
pub fn as_array_list(o: &uc::Object) -> Option<Vec<uc::Object>> { o.as_ref().and_then(|x| x.downcast_ref::<Vec<uc::Object>>().cloned()) }
/// `o as string`.
pub fn as_string(o: &uc::Object) -> Option<String> { o.as_ref().and_then(|x| x.downcast_ref::<String>().cloned()) }
/// `o as Dictionary<string, object>` (a copy of the boxed dictionary).
pub fn as_dictionary(o: &uc::Object) -> Option<uc::Dictionary<String, uc::Object>> {
    o.as_ref().and_then(|x| x.downcast_ref::<uc::Dictionary<String, uc::Object>>().cloned())
}

/// `value is IList` (List<object> / ArrayList / arrays of the boxed kinds above): its items as objects.
pub fn as_ilist(o: &uc::Object) -> Option<Vec<uc::Object>> {
    let x = o.as_ref()?;
    if let Some(v) = x.downcast_ref::<Vec<uc::Object>>() { return Some(v.clone()); }
    if let Some(v) = x.downcast_ref::<Vec<String>>() { return Some(v.iter().map(|s| box_string(s)).collect()); }
    if let Some(v) = x.downcast_ref::<Vec<i32>>() { return Some(v.iter().map(|&i| Some(Rc::new(i) as Rc<dyn Any>)).collect()); }
    if let Some(v) = x.downcast_ref::<Vec<i64>>() { return Some(v.iter().map(|&i| box_i64(i)).collect()); }
    if let Some(v) = x.downcast_ref::<Vec<f32>>() { return Some(v.iter().map(|&f| Some(Rc::new(f) as Rc<dyn Any>)).collect()); }
    if let Some(v) = x.downcast_ref::<Vec<f64>>() { return Some(v.iter().map(|&f| box_f64(f)).collect()); }
    if let Some(v) = x.downcast_ref::<Vec<bool>>() { return Some(v.iter().map(|&b| box_bool(b)).collect()); }
    None
}

/// `value is IDictionary` (Dictionary<string, object>, Dictionary<string, string>, Hashtable): its entries
/// (key, value) in enumeration order.
pub fn as_idictionary(o: &uc::Object) -> Option<Vec<(uc::Object, uc::Object)>> {
    if let Some(h) = as_hashtable(o) { return Some(ht_entries(&h)); }
    let x = o.as_ref()?;
    if let Some(d) = x.downcast_ref::<uc::Dictionary<String, uc::Object>>() {
        return Some(d.iter().map(|(k, v)| (box_string(k), v.clone())).collect());
    }
    if let Some(d) = x.downcast_ref::<uc::Dictionary<String, String>>() {
        return Some(d.iter().map(|(k, v)| (box_string(k), box_string(v))).collect());
    }
    None
}

/// `o.ToString()` for the boxed types above.
pub fn obj_to_string(o: &uc::Object) -> String {
    let x = match o { Some(x) => x, None => panic!("NullReferenceException: ToString on null") };
    if let Some(s) = x.downcast_ref::<String>() { return s.clone(); }
    if let Some(v) = x.downcast_ref::<f64>() { return crate::engine::clr::f64_to_string(*v); }
    if let Some(v) = x.downcast_ref::<f32>() { return crate::engine::clr::f32_to_string(*v); }
    if let Some(v) = x.downcast_ref::<i32>() { return v.to_string(); }
    if let Some(v) = x.downcast_ref::<i64>() { return v.to_string(); }
    if let Some(v) = x.downcast_ref::<u32>() { return v.to_string(); }
    if let Some(v) = x.downcast_ref::<u64>() { return v.to_string(); }
    if let Some(v) = x.downcast_ref::<i16>() { return v.to_string(); }
    if let Some(v) = x.downcast_ref::<u16>() { return v.to_string(); }
    if let Some(v) = x.downcast_ref::<i8>() { return v.to_string(); }
    if let Some(v) = x.downcast_ref::<u8>() { return v.to_string(); }
    if let Some(v) = x.downcast_ref::<bool>() { return if *v { "True".into() } else { "False".into() }; }
    if let Some(v) = x.downcast_ref::<char>() { return v.to_string(); }
    if let Some(v) = x.downcast_ref::<uc::DateTime>() { return crate::btb3::compat_q17::dt_to_string(*v); }
    if let Some(v) = x.downcast_ref::<uc::TimeSpan>() { return crate::btb3::compat_q17::ts_to_string(*v); }
    if as_hashtable(o).is_some() { return "System.Collections.Hashtable".into(); }
    if x.downcast_ref::<Vec<uc::Object>>().is_some() { return "System.Collections.ArrayList".into(); }
    if x.downcast_ref::<uc::Dictionary<String, uc::Object>>().is_some() {
        return "System.Collections.Generic.Dictionary`2[System.String,System.Object]".into();
    }
    if x.downcast_ref::<uc::Dictionary<String, String>>().is_some() {
        return "System.Collections.Generic.Dictionary`2[System.String,System.String]".into();
    }
    "System.Object".into()
}

/// `value.GetType().IsPrimitive ? Convert.ToDouble(value) : (not primitive)` for a boxed number.
pub fn primitive_to_f64(o: &uc::Object) -> Option<f64> {
    let x = o.as_ref()?;
    if let Some(v) = x.downcast_ref::<f64>() { return Some(*v); }
    if let Some(v) = x.downcast_ref::<f32>() { return Some(*v as f64); }
    if let Some(v) = x.downcast_ref::<i32>() { return Some(*v as f64); }
    if let Some(v) = x.downcast_ref::<i64>() { return Some(*v as f64); }
    if let Some(v) = x.downcast_ref::<u32>() { return Some(*v as f64); }
    if let Some(v) = x.downcast_ref::<u64>() { return Some(*v as f64); }
    if let Some(v) = x.downcast_ref::<i16>() { return Some(*v as f64); }
    if let Some(v) = x.downcast_ref::<u16>() { return Some(*v as f64); }
    if let Some(v) = x.downcast_ref::<i8>() { return Some(*v as f64); }
    if let Some(v) = x.downcast_ref::<u8>() { return Some(*v as f64); }
    // bool and char are primitive too, but MiniJSONOld.serializeValue handles them before this point.
    None
}

/// MiniJSON.Json.Serializer.SerializeOther's `value is float || int || uint || long || double || sbyte || byte ||
/// short || ushort || ulong || decimal` -> `value.ToString()`; None for other objects.
pub fn number_to_string(o: &uc::Object) -> Option<String> {
    let x = o.as_ref()?;
    if let Some(v) = x.downcast_ref::<f32>() { return Some(crate::engine::clr::f32_to_string(*v)); }
    if let Some(v) = x.downcast_ref::<f64>() { return Some(crate::engine::clr::f64_to_string(*v)); }
    if let Some(v) = x.downcast_ref::<i32>() { return Some(v.to_string()); }
    if let Some(v) = x.downcast_ref::<u32>() { return Some(v.to_string()); }
    if let Some(v) = x.downcast_ref::<i64>() { return Some(v.to_string()); }
    if let Some(v) = x.downcast_ref::<u64>() { return Some(v.to_string()); }
    if let Some(v) = x.downcast_ref::<i8>() { return Some(v.to_string()); }
    if let Some(v) = x.downcast_ref::<u8>() { return Some(v.to_string()); }
    if let Some(v) = x.downcast_ref::<i16>() { return Some(v.to_string()); }
    if let Some(v) = x.downcast_ref::<u16>() { return Some(v.to_string()); }
    None
}

// ================================================================ System.IO.StringReader

/// .NET `StringReader` over a string's UTF-16 code units (`Peek()` / `Read()` return -1 at the end).
/// PORT: btb2's `uc::StringReader` is an opaque stub, so MiniJSON.Json.Parser holds this one.
#[derive(Clone, Debug, Default)]
pub struct StringReader {
    pub s: Vec<u16>,
    pub pos: usize,
    pub disposed: bool,
}

impl StringReader {
    /// `new StringReader(s)`.
    pub fn new(s: &str) -> Self { StringReader { s: s.encode_utf16().collect(), pos: 0, disposed: false } }
    /// `Peek()`.
    pub fn peek(&self) -> i32 {
        if self.disposed { panic!("ObjectDisposedException: The reader is closed."); }
        if self.pos >= self.s.len() { -1 } else { self.s[self.pos] as i32 }
    }
    /// `Read()`.
    pub fn read(&mut self) -> i32 {
        if self.disposed { panic!("ObjectDisposedException: The reader is closed."); }
        if self.pos >= self.s.len() { return -1; }
        let c = self.s[self.pos] as i32;
        self.pos += 1;
        c
    }
    /// `Dispose()`.
    pub fn dispose(&mut self) { self.disposed = true; }
}

/// `Convert.ToChar(int)`: OverflowException outside 0..=0xFFFF (e.g. the -1 of Peek/Read at the end).
pub fn convert_to_char(v: i32) -> u16 {
    if v < 0 || v > 0xFFFF { panic!("OverflowException: Value was either too large or too small for a character."); }
    v as u16
}

/// `"...".IndexOf(c) != -1` for a UTF-16 unit.
pub fn str_contains_unit(s: &str, c: u16) -> bool { s.encode_utf16().any(|x| x == c) }

/// `Convert.ToInt32(s, 16)`: optional "0x"/"0X" prefix, hex digits only, 8 digits at most (two's complement).
pub fn convert_to_int32_hex(s: &str) -> i32 {
    let t = if s.starts_with("0x") || s.starts_with("0X") { &s[2..] } else { s };
    if t.is_empty() || t.len() > 8 || !t.chars().all(|c| c.is_ascii_hexdigit()) {
        panic!("FormatException: Could not find any recognizable digits.");
    }
    u32::from_str_radix(t, 16).expect("FormatException") as i32
}

/// `long.TryParse(s, out v)` (NumberStyles.Integer: surrounding white space, a leading sign); 0 on failure.
pub fn long_try_parse(s: &str) -> i64 {
    let t = s.trim_matches(|c: char| c == ' ' || ('\u{9}'..='\u{d}').contains(&c));
    let (neg, digits) = if let Some(r) = t.strip_prefix('-') { (true, r) } else if let Some(r) = t.strip_prefix('+') { (false, r) } else { (false, t) };
    if digits.is_empty() || !digits.chars().all(|c| c.is_ascii_digit()) { return 0; }
    let mut v: i128 = 0;
    for c in digits.chars() {
        v = v * 10 + (c as i128 - '0' as i128);
        if v > i64::MAX as i128 + 1 { return 0; }
    }
    let v = if neg { -v } else { v };
    if v < i64::MIN as i128 || v > i64::MAX as i128 { 0 } else { v as i64 }
}

// ================================================================ Transform

/// `transform.Translate(v)` (Space.Self): position += rotation * v.
pub fn translate_self(t: &Gc<Transform>, d: Vec3) {
    let p = t.position() + t.rotation() * d;
    t.m().set_position(p);
}

/// `transform.Translate(v, Space.World)`.
pub fn translate_world(t: &Gc<Transform>, d: Vec3) {
    let p = t.position() + d;
    t.m().set_position(p);
}

/// `transform.Rotate(eulers)` (Space.Self): localRotation = localRotation * Euler(eulers).
pub fn rotate_self(t: &Gc<Transform>, e: Vec3) { t.m().rotate_euler(e); }

/// `transform.Rotate(eulers, Space.World)`: rotation = Euler(eulers) * rotation.
pub fn rotate_world(t: &Gc<Transform>, e: Vec3) {
    let q = umath3::euler(e) * t.rotation();
    t.m().set_rotation(q);
}

/// `transform.eulerAngles` (get).
pub fn euler_angles(t: &Gc<Transform>) -> Vec3 { umath3::euler_angles(t.rotation()) }

/// `(bool)transform` / `transform != null` (Unity: false for null and for a destroyed object).
pub fn transform_alive(t: &Option<Gc<Transform>>) -> bool {
    match t {
        Some(t) => t.game_object.upgrade().map_or(false, |g| !g.destroyed),
        None => false,
    }
}

/// `transform.parent = parent` (Unity keeps the world position).
pub fn set_parent(t: &Gc<Transform>, parent: Option<&Gc<Transform>>) { scene::set_parent(t, parent, true); }

// ================================================================ objects

/// `(GameObject)Object.Instantiate(go, pos, rot)` (a prefab asset -> fresh copy from the pack, a live scene
/// object -> a clone of it).
pub fn instantiate_at(go: &Option<Gc<GameObject>>, pos: Vec3, rot: Quat) -> Option<Gc<GameObject>> {
    let go = go.as_ref().expect("ArgumentException: The thing you want to instantiate is null.");
    if uc::prefab_of(go.addr()).is_some() { return uc::instantiate_at(go, pos, rot, None); }
    Some(scene::instantiate_live(go, None, Some((pos, rot)), false).0)
}

/// Unity 4 `gameObject.SetActiveRecursively(v)`: the object and every child.
pub fn set_active_recursively(go: &Gc<GameObject>, v: bool) {
    let kids: Vec<Gc<Transform>> = go.transform.children.iter().cloned().collect();
    for k in kids { set_active_recursively(&k.game_object(), v); }
    scene::set_active(go, v);
}

/// `GameObject.Find(name)`.
pub fn find_go(name: &str) -> Option<Gc<GameObject>> { scene::find(name) }

/// `GameModel.instance` (non-null), `Debug.LogWarning`, `enum.ToString()` (same as btb2 compat_q16).
pub fn gm() -> Gc<crate::btb3::assembly_c_sharp::game_model::GameModel> {
    crate::btb3::assembly_c_sharp::game_model::GameModel::instance().expect("NullReferenceException: GameModel.instance")
}
pub fn log_warning(msg: &str) { crate::warn!("{msg}"); }
pub fn enum_name<E: core::fmt::Debug>(e: &E) -> String { format!("{:?}", e) }

/// `Resources.Load(path) as GameObject` (same as btb2 compat_q13).
pub fn resources_load_go(path: &str) -> Option<Gc<GameObject>> {
    for e in crate::engine::assets::resources_find(path) {
        if let Some(a) = uc::prefab_asset(e) {
            if let Some(r) = a.loaded.roots.first() {
                return Some(r.clone());
            }
        }
    }
    None
}

// ================================================================ components

/// `component.particleEmitter` (the Unity 4 legacy emitter, engine/legacy_particles.rs).
/// ENGINE-GAP: btb2's `uc::ParticleEmitter` is an opaque stub; the scene's emitters are the engine's
/// `legacy_particles::ParticleEmitter` (BTB1's unity_compat re-exports it as `uc::ParticleEmitter`).
pub fn particle_emitter(go: &Gc<GameObject>) -> Gc<crate::engine::legacy_particles::ParticleEmitter> {
    go.get_component::<crate::engine::legacy_particles::ParticleEmitter>().expect("NullReferenceException: particleEmitter")
}

/// `component.renderer.material` (the renderer's own copy, made on first access and kept).
pub fn renderer_material(go: &Gc<GameObject>) -> Gc<Material> {
    RendererRef::of(go).expect("NullReferenceException: renderer").material().expect("NullReferenceException: renderer.material")
}

/// `component.renderer.materials` (the renderer's own copies).
pub fn renderer_materials(go: &Gc<GameObject>) -> Vec<Gc<Material>> {
    RendererRef::of(go).expect("NullReferenceException: renderer").materials()
}

/// `component.animation` (legacy Animation).
pub fn animation(go: &Gc<GameObject>) -> Gc<crate::engine::animation::Animation> {
    go.get_component::<crate::engine::animation::Animation>().expect("NullReferenceException: animation")
}

/// `animation[name].speed = v` (`animation[name]` is null for a clip the component does not have).
pub fn set_animation_state_speed(a: &Gc<crate::engine::animation::Animation>, name: &str, v: f32) {
    a.m().get_state(name).expect("NullReferenceException: animation[name]").speed = v;
}

// PORT: btb2's trail_material / gui_text_set_text are left out (BTB3's unity_compat has no TrailRenderer / GUIText).

/// `Physics.Raycast(Camera.main.ScreenPointToRay(Input.mousePosition), out hit)` (infinite distance,
/// DefaultRaycastLayers, triggers per the global setting).
pub fn raycast_from_mouse() -> Option<crate::engine::physics::RaycastHit> {
    let cam = crate::engine::render::Camera::main().expect("NullReferenceException: Camera.main");
    let mp = crate::engine::input::mouse_position();
    let (o, d) = cam.screen_point_to_ray(Vec3::new(mp.x, mp.y, 0.0));
    crate::engine::physics::raycast(o, d, f32::INFINITY, -5, crate::engine::physics::QueryTriggerInteraction::UseGlobal)
}

/// `Mathf.Clamp(v, min, max)`.
pub fn clamp(v: f32, min: f32, max: f32) -> f32 {
    if v < min { min } else if v > max { max } else { v }
}

/// `Mathf.Lerp(a, b, t)` (t clamped to 0..1).
pub fn lerp(a: f32, b: f32, t: f32) -> f32 {
    let t = if t < 0.0 { 0.0 } else if t > 1.0 { 1.0 } else { t };
    a + (b - a) * t
}
