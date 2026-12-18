//! Helpers for the BTB2 ports of job q15 (iTween, iTweenEvent, iTweenPath, the map / option / level-up
//! panels and the small scripts of that batch) that exist nowhere else in btb2:
//! - `System.Collections.Hashtable` with real contents (btb2 unity_compat's `Hashtable` is an opaque stub);
//! - boxing / unboxing C# `object` values (`uc::Object`) the way iTween's argument tables use them;
//! - Transform euler angles, `Translate`/`Rotate` with a `Space`, Unity's `Vector3 ==`;
//! - Mathf through double precision like Unity (`(float)Math.Sin((double)f)`), SmoothDamp(Angle);
//! - colour access for the targets iTween tweens (renderer material, Light, GUIText, GUITexture);
//! - the base-class bodies of virtual methods that subclasses call as `base.X()`.

use std::any::Any;
use std::cell::{Cell, RefCell};
use std::collections::HashMap;
use std::rc::Rc;

use crate::btb2::unity_compat as uc;
use crate::engine::gc::WeakGc;
use crate::engine::{Gc, GameObject, Quat, Transform, Vec2, Vec3, Vec4};

// ------------------------------------------------------------------ logging

/// `Debug.Log`.
pub fn debug_log(msg: &str) { crate::info!("{msg}"); }
/// `Debug.LogWarning`.
pub fn log_warning(msg: &str) { crate::warn!("{msg}"); }
/// `Debug.LogError`.
pub fn log_error(msg: &str) { crate::error!("{msg}"); }

// ------------------------------------------------------------------ Hashtable

/// Contents of one `uc::Hashtable`.
/// PORT: iteration is in insertion order; .NET's Hashtable enumerates in bucket order.
#[derive(Default)]
pub struct HtData {
    pub entries: Vec<(Rc<dyn Any>, uc::Object)>,
}

thread_local! {
    // ENGINE-GAP: btb2 unity_compat's Hashtable is an opaque stub; the contents of each table live here,
    // keyed by the table's address (the weak handle checks the address still names that table).
    static HT: RefCell<HashMap<usize, (WeakGc<uc::Hashtable>, Rc<RefCell<HtData>>)>> = RefCell::new(HashMap::new());
    static HT_NEW: Cell<u32> = const { Cell::new(0) };
}

fn ht_data(h: &Gc<uc::Hashtable>) -> Rc<RefCell<HtData>> {
    HT.with(|m| {
        let mut m = m.borrow_mut();
        let a = h.addr();
        if let Some((w, d)) = m.get(&a) {
            if w.upgrade().map_or(false, |x| Gc::ptr_eq(&x, h)) { return d.clone(); }
        }
        let d = Rc::new(RefCell::new(HtData::default()));
        m.insert(a, (h.downgrade(), d.clone()));
        d
    })
}

/// `new Hashtable()`.
pub fn ht_new() -> Gc<uc::Hashtable> {
    let n = HT_NEW.with(|c| { let n = c.get().wrapping_add(1); c.set(n); n });
    if n % 512 == 0 {
        HT.with(|m| m.borrow_mut().retain(|_, (w, _)| w.upgrade().is_some()));
    }
    let h = Gc::new(uc::Hashtable::default());
    let _ = ht_data(&h);
    h
}

/// .NET `object.Equals` for boxed keys.
pub fn object_key_eq(a: &Rc<dyn Any>, b: &Rc<dyn Any>) -> bool {
    if Rc::ptr_eq(a, b) { return true; }
    macro_rules! by_value { ($($t:ty),*) => { $( if let (Some(x), Some(y)) = (a.downcast_ref::<$t>(), b.downcast_ref::<$t>()) { return x == y; } )* }; }
    by_value!(String, &'static str, i32, i64, u32, u64, f32, f64, bool, char);
    if let (Some(x), Some(y)) = (a.downcast_ref::<String>(), b.downcast_ref::<&'static str>()) { return x == y; }
    if let (Some(x), Some(y)) = (a.downcast_ref::<&'static str>(), b.downcast_ref::<String>()) { return x == y; }
    false
}

fn str_key(k: &str) -> Rc<dyn Any> { Rc::new(k.to_string()) }

/// The Hashtable operations, on a `Gc<uc::Hashtable>`.
pub trait HtExt {
    fn ht_count(&self) -> i32;
    fn ht_contains_obj(&self, k: &Rc<dyn Any>) -> bool;
    /// `ht.Contains("key")` / `ContainsKey`.
    fn ht_contains(&self, k: &str) -> bool { self.ht_contains_obj(&str_key(k)) }
    fn ht_get_obj(&self, k: &Rc<dyn Any>) -> uc::Object;
    /// `ht["key"]` (null when missing).
    fn ht_get(&self, k: &str) -> uc::Object { self.ht_get_obj(&str_key(k)) }
    fn ht_set_obj(&self, k: Rc<dyn Any>, v: uc::Object);
    /// `ht["key"] = value`.
    fn ht_set(&self, k: &str, v: uc::Object) { self.ht_set_obj(str_key(k), v) }
    /// `ht.Add(key, value)` (ArgumentException on a duplicate key).
    fn ht_add_obj(&self, k: Rc<dyn Any>, v: uc::Object);
    fn ht_add(&self, k: &str, v: uc::Object) { self.ht_add_obj(str_key(k), v) }
    fn ht_remove_obj(&self, k: &Rc<dyn Any>);
    /// `ht.Remove("key")`.
    fn ht_remove(&self, k: &str) { self.ht_remove_obj(&str_key(k)) }
    fn ht_clear(&self);
    /// `(Hashtable)ht.Clone()` (shallow).
    fn ht_clone(&self) -> Gc<uc::Hashtable>;
    /// `foreach (DictionaryEntry e in ht)` (a snapshot).
    fn ht_entries(&self) -> Vec<(Rc<dyn Any>, uc::Object)>;
}

impl HtExt for Gc<uc::Hashtable> {
    fn ht_count(&self) -> i32 { ht_data(self).borrow().entries.len() as i32 }
    fn ht_contains_obj(&self, k: &Rc<dyn Any>) -> bool { ht_data(self).borrow().entries.iter().any(|(x, _)| object_key_eq(x, k)) }
    fn ht_get_obj(&self, k: &Rc<dyn Any>) -> uc::Object {
        let d = ht_data(self);
        let d = d.borrow();
        d.entries.iter().find(|(x, _)| object_key_eq(x, k)).and_then(|(_, v)| v.clone())
    }
    fn ht_set_obj(&self, k: Rc<dyn Any>, v: uc::Object) {
        let d = ht_data(self);
        let mut d = d.borrow_mut();
        match d.entries.iter().position(|(x, _)| object_key_eq(x, &k)) {
            Some(i) => d.entries[i].1 = v,
            None => d.entries.push((k, v)),
        }
    }
    fn ht_add_obj(&self, k: Rc<dyn Any>, v: uc::Object) {
        let d = ht_data(self);
        let mut d = d.borrow_mut();
        if d.entries.iter().any(|(x, _)| object_key_eq(x, &k)) {
            drop(d);
            panic!("ArgumentException: Item has already been added. Key in dictionary");
        }
        d.entries.push((k, v));
    }
    fn ht_remove_obj(&self, k: &Rc<dyn Any>) {
        let d = ht_data(self);
        let mut d = d.borrow_mut();
        if let Some(i) = d.entries.iter().position(|(x, _)| object_key_eq(x, k)) { d.entries.remove(i); }
    }
    fn ht_clear(&self) { ht_data(self).borrow_mut().entries.clear(); }
    fn ht_clone(&self) -> Gc<uc::Hashtable> {
        let n = ht_new();
        let e = self.ht_entries();
        ht_data(&n).borrow_mut().entries = e;
        n
    }
    fn ht_entries(&self) -> Vec<(Rc<dyn Any>, uc::Object)> { ht_data(self).borrow().entries.clone() }
}

/// `key.ToString()` for a Hashtable key (the keys the game uses are strings and numbers).
pub fn key_to_string(k: &Rc<dyn Any>) -> String {
    if let Some(s) = k.downcast_ref::<String>() { return s.clone(); }
    if let Some(s) = k.downcast_ref::<&'static str>() { return s.to_string(); }
    if let Some(v) = k.downcast_ref::<i32>() { return v.to_string(); }
    if let Some(v) = k.downcast_ref::<i64>() { return v.to_string(); }
    if let Some(v) = k.downcast_ref::<f32>() { return crate::engine::clr::f32_to_string(*v); }
    if let Some(v) = k.downcast_ref::<f64>() { return crate::engine::clr::f64_to_string(*v); }
    if let Some(v) = k.downcast_ref::<bool>() { return if *v { "True".to_string() } else { "False".to_string() }; }
    if let Some(v) = k.downcast_ref::<char>() { return v.to_string(); }
    String::new()
}

// ------------------------------------------------------------------ boxing (C# object)

/// Boxes a value type / string as C# `object`.
pub fn bx<T: Any>(v: T) -> uc::Object { Some(Rc::new(v)) }
/// Boxes a string.
pub fn bx_str(s: &str) -> uc::Object { Some(Rc::new(s.to_string())) }
/// A reference (`Gc<T>`) as C# `object`: the object itself, so every holder shares it.
pub fn bx_gc<T: Any>(g: Option<Gc<T>>) -> uc::Object { g.map(|g| g.into_any()) }
/// A Hashtable as C# `object`.
pub fn bx_ht(h: Option<Gc<uc::Hashtable>>) -> uc::Object { h.map(|h| h.into_any()) }
/// `o as Hashtable`.
pub fn as_ht(o: &uc::Object) -> Option<Gc<uc::Hashtable>> {
    let a = o.as_ref()?;
    Gc::<uc::Hashtable>::from_any(a).or_else(|| a.downcast_ref::<Gc<uc::Hashtable>>().cloned())
}
/// `(Hashtable)o`.
pub fn ub_ht(o: &uc::Object) -> Option<Gc<uc::Hashtable>> {
    if o.is_none() { return None; }
    Some(as_ht(o).expect("InvalidCastException: (Hashtable)"))
}

/// `o.GetType() == typeof(T)` for a value type / string held by value (NullReferenceException on null).
pub fn is_ty<T: Any>(o: &uc::Object) -> bool {
    let a = o.as_ref().expect("NullReferenceException: o.GetType()");
    a.is::<T>()
}
/// `o.GetType() == typeof(string)` (a `String` or a `&'static str`).
pub fn is_string(o: &uc::Object) -> bool {
    let a = o.as_ref().expect("NullReferenceException: o.GetType()");
    a.is::<String>() || a.is::<&'static str>()
}
/// `o.GetType() == typeof(T)` for a reference type held as `Gc<T>` (NullReferenceException on null).
pub fn is_gc<T: Any>(o: &uc::Object) -> bool {
    let a = o.as_ref().expect("NullReferenceException: o.GetType()");
    Gc::<T>::from_any(a).is_some() || a.is::<Gc<T>>() || a.is::<Option<Gc<T>>>()
}
/// `(T)o` for a value type (unboxing: NullReferenceException on null, InvalidCastException on another type).
pub fn ub<T: Any + Clone>(o: &uc::Object) -> T {
    let a = o.as_ref().expect("NullReferenceException: unboxing null");
    match a.downcast_ref::<T>() {
        Some(v) => v.clone(),
        None => panic!("InvalidCastException: Specified cast is not valid ({})", std::any::type_name::<T>()),
    }
}
/// `(float)o`.
pub fn ub_f32(o: &uc::Object) -> f32 { ub::<f32>(o) }
/// `(bool)o`.
pub fn ub_bool(o: &uc::Object) -> bool { ub::<bool>(o) }
/// `(int)o`.
pub fn ub_i32(o: &uc::Object) -> i32 { ub::<i32>(o) }
/// `(Vector3)o`.
pub fn ub_v3(o: &uc::Object) -> Vec3 { ub::<Vec3>(o) }
/// `(Vector2)o`.
pub fn ub_v2(o: &uc::Object) -> Vec2 { ub::<Vec2>(o) }
/// `(Color)o`.
pub fn ub_color(o: &uc::Object) -> Vec4 { ub::<Vec4>(o) }
/// `(Vector3?)o`: null stays null.
pub fn ub_opt_v3(o: &uc::Object) -> Option<Vec3> {
    let a = o.as_ref()?;
    if let Some(v) = a.downcast_ref::<Vec3>() { return Some(*v); }
    if let Some(v) = a.downcast_ref::<Option<Vec3>>() { return *v; }
    panic!("InvalidCastException: (Vector3?)")
}
/// `(string)o`: null stays null.
pub fn ub_str_opt(o: &uc::Object) -> Option<String> {
    let a = o.as_ref()?;
    if let Some(s) = a.downcast_ref::<String>() { return Some(s.clone()); }
    if let Some(s) = a.downcast_ref::<&'static str>() { return Some(s.to_string()); }
    panic!("InvalidCastException: (string)")
}
/// `(string)o` where null is read as the empty string.
/// PORT: Rust strings have no null; a null string field becomes "".
pub fn ub_string(o: &uc::Object) -> String { ub_str_opt(o).unwrap_or_default() }
/// `(T)o` for a reference type: null stays null.
pub fn ub_gc<T: Any>(o: &uc::Object) -> Option<Gc<T>> {
    let a = o.as_ref()?;
    if let Some(g) = Gc::<T>::from_any(a) { return Some(g); }
    if let Some(g) = a.downcast_ref::<Gc<T>>() { return Some(g.clone()); }
    if let Some(g) = a.downcast_ref::<Option<Gc<T>>>() { return g.clone(); }
    panic!("InvalidCastException: ({})", std::any::type_name::<T>())
}
/// `(Vector3[])o`.
pub fn ub_v3_array(o: &uc::Object) -> Vec<Vec3> {
    let a = o.as_ref().expect("NullReferenceException: (Vector3[])null");
    if let Some(v) = a.downcast_ref::<Vec<Vec3>>() { return v.clone(); }
    if let Some(g) = Gc::<Vec<Vec3>>::from_any(a) { return (*g).clone(); }
    panic!("InvalidCastException: (Vector3[])")
}
/// `o.GetType() == typeof(Vector3[])`.
pub fn is_v3_array(o: &uc::Object) -> bool {
    let a = o.as_ref().expect("NullReferenceException: o.GetType()");
    a.is::<Vec<Vec3>>() || Gc::<Vec<Vec3>>::from_any(a).is_some()
}
/// `(Transform[])o`.
pub fn ub_transform_array(o: &uc::Object) -> Vec<Option<Gc<Transform>>> {
    let a = o.as_ref().expect("NullReferenceException: (Transform[])null");
    if let Some(v) = a.downcast_ref::<Vec<Option<Gc<Transform>>>>() { return v.clone(); }
    if let Some(v) = a.downcast_ref::<Vec<Gc<Transform>>>() { return v.iter().cloned().map(Some).collect(); }
    panic!("InvalidCastException: (Transform[])")
}

/// `a.Equals(b)` on two boxed objects: value types and strings by value, references by identity.
pub fn object_equals(a: &uc::Object, b: &uc::Object) -> bool {
    let x = a.as_ref().expect("NullReferenceException: o.Equals");
    let y = match b.as_ref() { Some(y) => y, None => return false };
    if Rc::ptr_eq(x, y) { return true; }
    if object_key_eq(x, y) { return true; }
    macro_rules! by_value { ($($t:ty),*) => { $( if let (Some(p), Some(q)) = (x.downcast_ref::<$t>(), y.downcast_ref::<$t>()) { return p == q; } )* }; }
    // Unity's Vector3/Vector2/Color/Rect.Equals compare the components exactly.
    by_value!(Vec2, Vec3, Vec4, crate::engine::ui::Rect, uc::Space);
    if let (Some(p), Some(q)) = (x.downcast_ref::<Option<Vec3>>(), y.downcast_ref::<Option<Vec3>>()) { return p == q; }
    false
}

/// `o.GetType() == typeof(Transform[])`.
pub fn is_transform_array(o: &uc::Object) -> bool {
    let a = o.as_ref().expect("NullReferenceException: o.GetType()");
    a.is::<Vec<Option<Gc<Transform>>>>() || a.is::<Vec<Gc<Transform>>>()
}

/// The generic cast `(T)value` of iTweenEvent.AddToList<T> for the element types it is used with.
pub trait FromObject: Sized {
    fn from_object(o: &uc::Object) -> Self;
}
macro_rules! from_object_value {
    ($($t:ty),*) => { $( impl FromObject for $t { fn from_object(o: &uc::Object) -> Self { ub::<$t>(o) } } )* };
}
from_object_value!(i32, f32, bool, Vec3, Vec4, uc::Space);
impl FromObject for String {
    fn from_object(o: &uc::Object) -> Self { ub_string(o) }
}
macro_rules! from_object_ref {
    ($($t:ty),*) => { $( impl FromObject for Option<Gc<$t>> { fn from_object(o: &uc::Object) -> Self { ub_gc::<$t>(o) } } )* };
}
from_object_ref!(GameObject, Transform, crate::engine::audio::AudioClip, crate::engine::audio::AudioSource,
    crate::btb2::assembly_c_sharp::array_indexes::ArrayIndexes);
impl FromObject for crate::btb2::assembly_c_sharp::i_tween::iTween_EaseType {
    fn from_object(o: &uc::Object) -> Self { ub::<Self>(o) }
}
impl FromObject for crate::btb2::assembly_c_sharp::i_tween::iTween_LoopType {
    fn from_object(o: &uc::Object) -> Self { ub::<Self>(o) }
}

/// `typeof(X) == type` for a `System.Type` built by another port (EventParamMappings): true when its TypeId is
/// one of `ids` (the type as a value, `Gc<T>` or `Option<Gc<T>>`) or its C# name is one of `names`.
pub fn type_is(t: &uc::Type, ids: &[std::any::TypeId], names: &[&str]) -> bool {
    if let Some(id) = t.id { if ids.contains(&id) { return true; } }
    names.iter().any(|n| *n == t.name)
}
/// The TypeIds a `typeof(T)` for a reference type may be written as.
pub fn ref_type_ids<T: Any>() -> [std::any::TypeId; 4] {
    use std::any::TypeId;
    [TypeId::of::<T>(), TypeId::of::<Gc<T>>(), TypeId::of::<Option<Gc<T>>>(), crate::engine::gc::any_type_id::<T>()]
}

/// `typeof(<cs>) == t` for the types iTweenEvent's EventParamMappings uses (`cs` = the C# name as written there).
pub fn typeof_is(t: &uc::Type, cs: &str) -> bool {
    use std::any::TypeId;
    use crate::btb2::assembly_c_sharp as a;
    match cs {
        "int" => type_is(t, &[TypeId::of::<i32>()], &["int", "Int32", "System.Int32"]),
        "float" => type_is(t, &[TypeId::of::<f32>()], &["float", "Single", "System.Single"]),
        "bool" => type_is(t, &[TypeId::of::<bool>()], &["bool", "Boolean", "System.Boolean"]),
        "string" => type_is(t, &[TypeId::of::<String>(), TypeId::of::<&'static str>()], &["string", "String", "System.String"]),
        "Vector3" => type_is(t, &[TypeId::of::<Vec3>()], &["Vector3", "UnityEngine.Vector3"]),
        "Color" => type_is(t, &[TypeId::of::<Vec4>()], &["Color", "UnityEngine.Color"]),
        "Space" => type_is(t, &[TypeId::of::<uc::Space>()], &["Space", "UnityEngine.Space"]),
        "iTween.EaseType" => type_is(t, &[TypeId::of::<a::i_tween::iTween_EaseType>()], &["iTween.EaseType", "EaseType", "iTween_EaseType"]),
        "iTween.LoopType" => type_is(t, &[TypeId::of::<a::i_tween::iTween_LoopType>()], &["iTween.LoopType", "LoopType", "iTween_LoopType"]),
        "GameObject" => type_is(t, &ref_type_ids::<GameObject>(), &["GameObject", "UnityEngine.GameObject"]),
        "Transform" => type_is(t, &ref_type_ids::<Transform>(), &["Transform", "UnityEngine.Transform"]),
        "AudioClip" => type_is(t, &ref_type_ids::<crate::engine::audio::AudioClip>(), &["AudioClip", "UnityEngine.AudioClip"]),
        "AudioSource" => type_is(t, &ref_type_ids::<crate::engine::audio::AudioSource>(), &["AudioSource", "UnityEngine.AudioSource"]),
        "Vector3OrTransform" => type_is(t, &ref_type_ids::<a::vector3_or_transform::Vector3OrTransform>(), &["Vector3OrTransform"]),
        "Vector3OrTransformArray" => type_is(t, &ref_type_ids::<a::vector3_or_transform_array::Vector3OrTransformArray>(), &["Vector3OrTransformArray"]),
        _ => false,
    }
}

/// `(string)o` inside a `try`: Some only when `o` holds a string (a null or another type throws in C#).
pub fn try_str(o: &uc::Object) -> Option<String> {
    let a = o.as_ref()?;
    if let Some(s) = a.downcast_ref::<String>() { return Some(s.clone()); }
    if let Some(s) = a.downcast_ref::<&'static str>() { return Some(s.to_string()); }
    None
}

/// `Enum.Parse(typeof(E), text, ignoreCase: true)` inside a `try` (None = it threw): a member name (case
/// ignored; skelgen's Rust names drop a trailing `_` added for keywords) or an integer.
/// PORT: comma-separated flag lists are not parsed (no flags enum goes through here).
pub fn enum_parse<E: Copy + std::fmt::Debug>(text: &str, values: impl Iterator<Item = E>, from_i32: fn(i32) -> E) -> Option<E> {
    let t = text.trim();
    if t.is_empty() { return None; }
    if let Ok(n) = t.parse::<i32>() { return Some(from_i32(n)); }
    for v in values {
        let name = format!("{v:?}");
        let name = name.trim_end_matches('_');
        if name.eq_ignore_ascii_case(t) { return Some(v); }
    }
    None
}

/// `s.Substring(start, length)` (ArgumentOutOfRangeException past the end).
pub fn substring(s: &str, start: usize, length: usize) -> String {
    let chars: Vec<char> = s.chars().collect();
    if start + length > chars.len() {
        panic!("ArgumentOutOfRangeException: Index and length must refer to a location within the string.");
    }
    chars[start..start + length].iter().collect()
}

// ------------------------------------------------------------------ null checks

/// Unity's `(bool)go` / `go != null` (false once destroyed).
pub fn go_alive(g: &Option<Gc<GameObject>>) -> bool { g.as_ref().map_or(false, |g| !g.destroyed) }
/// Unity's `(bool)transform` / `t != null`.
pub fn tr_alive(t: &Option<Gc<Transform>>) -> bool {
    t.as_ref().map_or(false, |t| t.game_object.upgrade().map_or(false, |g| !g.destroyed))
}
/// Unity's `(bool)component` for a component type.
pub fn comp_alive<T: crate::engine::scene::Component>(c: &Option<Gc<T>>) -> bool {
    c.as_ref().map_or(false, |c| !c.base().destroyed)
}

// ------------------------------------------------------------------ Transform

/// `transform.eulerAngles`.
pub fn euler_angles(t: &Gc<Transform>) -> Vec3 { crate::engine::umath3::euler_angles(t.rotation()) }
/// `transform.eulerAngles = v`.
pub fn set_euler_angles(t: &Gc<Transform>, v: Vec3) { t.m().set_rotation(crate::engine::umath3::euler(v)); }
/// `transform.localEulerAngles`.
pub fn local_euler_angles(t: &Gc<Transform>) -> Vec3 { crate::engine::umath3::euler_angles(t.local_rotation) }
/// `transform.localEulerAngles = v`.
pub fn set_local_euler_angles(t: &Gc<Transform>, v: Vec3) { t.m().local_rotation = crate::engine::umath3::euler(v); }
/// `Quaternion.Euler(v)`.
pub fn quat_euler(v: Vec3) -> Quat { crate::engine::umath3::euler(v) }

/// `transform.Translate(v, relativeTo)`.
pub fn translate_space(t: &Gc<Transform>, v: Vec3, space: uc::Space) {
    if space == uc::Space::World {
        let p = t.position() + v;
        t.m().set_position(p);
    } else {
        let p = t.position() + t.transform_direction(v);
        t.m().set_position(p);
    }
}
/// `transform.Rotate(eulers, relativeTo)`.
pub fn rotate_space(t: &Gc<Transform>, eulers: Vec3, space: uc::Space) {
    let e = crate::engine::umath3::euler(eulers);
    if space == uc::Space::Self_ {
        let r = t.local_rotation * e;
        t.m().local_rotation = r;
    } else {
        let rot = t.rotation();
        let r = rot * (rot.inverse() * e * rot);
        t.m().set_rotation(r);
    }
}
/// `transform.Rotate(axis, angle)` (Space.Self).
pub fn rotate_axis(t: &Gc<Transform>, axis: Vec3, angle: f32) {
    let r = t.local_rotation * crate::engine::umath3::angle_axis(angle, axis);
    t.m().local_rotation = r;
}
/// `transform.LookAt(worldPosition, up)`.
pub fn look_at(t: &Gc<Transform>, target: Vec3, up: Vec3) { t.m().look_at(target, up); }

/// Unity's `Vector3 == Vector3` (approximate: squared distance below 1e-10).
pub fn v3_eq(a: Vec3, b: Vec3) -> bool { let d = a - b; d.x * d.x + d.y * d.y + d.z * d.z < 9.99999944e-11 }
/// `Vector3.Distance`.
pub fn v3_distance(a: Vec3, b: Vec3) -> f32 {
    let d = a - b;
    mathf_sqrt(d.x * d.x + d.y * d.y + d.z * d.z)
}

/// The children of a transform, as `foreach (Transform t in transform)` sees them (a snapshot).
pub fn children(t: &Gc<Transform>) -> Vec<Gc<Transform>> { t.children.clone() }

// ------------------------------------------------------------------ Mathf

pub const PI_F: f32 = std::f32::consts::PI;
pub fn mathf_sin(f: f32) -> f32 { libm::sin(f as f64) as f32 }
pub fn mathf_cos(f: f32) -> f32 { libm::cos(f as f64) as f32 }
pub fn mathf_asin(f: f32) -> f32 { libm::asin(f as f64) as f32 }
pub fn mathf_pow(f: f32, p: f32) -> f32 { libm::pow(f as f64, p as f64) as f32 }
pub fn mathf_sqrt(f: f32) -> f32 { libm::sqrt(f as f64) as f32 }
pub fn mathf_floor(f: f32) -> f32 { libm::floor(f as f64) as f32 }
pub fn mathf_abs(f: f32) -> f32 { f.abs() }
pub fn clamp(v: f32, min: f32, max: f32) -> f32 { if v < min { min } else if v > max { max } else { v } }
pub fn clamp01(v: f32) -> f32 { if v < 0.0 { 0.0 } else if v > 1.0 { 1.0 } else { v } }
/// `Mathf.Lerp`.
pub fn lerp(a: f32, b: f32, t: f32) -> f32 { a + (b - a) * clamp01(t) }
pub fn min_f(a: f32, b: f32) -> f32 { if a < b { a } else { b } }
pub fn max_f(a: f32, b: f32) -> f32 { if a > b { a } else { b } }
pub fn min_i(a: i32, b: i32) -> i32 { if a < b { a } else { b } }

/// `Mathf.SmoothDamp(current, target, ref currentVelocity, smoothTime)` (maxSpeed = Infinity,
/// deltaTime = Time.deltaTime), Unity's code.
pub fn smooth_damp(current: f32, target: f32, current_velocity: &mut f32, smooth_time: f32) -> f32 {
    let max_speed = f32::INFINITY;
    let delta_time = crate::engine::time::delta_time();
    let smooth_time = max_f(0.0001, smooth_time);
    let num = 2.0 / smooth_time;
    let num2 = num * delta_time;
    let num3 = 1.0 / (1.0 + num2 + 0.48 * num2 * num2 + 0.235 * num2 * num2 * num2);
    let mut num4 = current - target;
    let num5 = target;
    let num6 = max_speed * smooth_time;
    num4 = clamp(num4, -num6, num6);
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
/// `Mathf.SmoothDampAngle(current, target, ref currentVelocity, smoothTime)`.
pub fn smooth_damp_angle(current: f32, target: f32, current_velocity: &mut f32, smooth_time: f32) -> f32 {
    let target = current + crate::engine::umath3::mathf::delta_angle(current, target);
    smooth_damp(current, target, current_velocity, smooth_time)
}

// ------------------------------------------------------------------ colour targets

/// `target.light`.
pub fn light_of(go: &Gc<GameObject>) -> Option<Gc<crate::engine::builtin::Light>> { go.get_component::<crate::engine::builtin::Light>() }
/// `target.renderer`.
pub fn renderer_of(go: &Gc<GameObject>) -> Option<crate::engine::generic::RendererRef> { crate::engine::generic::RendererRef::of(go) }
/// `(bool)target.GetComponent(typeof(GUITexture))`.
/// ENGINE-GAP: there is no GUITexture component in the engine or btb2 unity_compat; no object has one.
pub fn has_gui_texture(_go: &Gc<GameObject>) -> bool { false }
/// `target.guiTexture.color` (see has_gui_texture).
pub fn gui_texture_color(_go: &Gc<GameObject>) -> Vec4 { Vec4::ZERO }
pub fn set_gui_texture_color(_go: &Gc<GameObject>, _c: Vec4) {}
/// `(bool)target.GetComponent(typeof(GUIText))`.
pub fn has_gui_text(go: &Gc<GameObject>) -> bool { go.get_component::<uc::GUIText>().is_some() }
thread_local! {
    static GUI_TEXT_COLOR: RefCell<HashMap<usize, Vec4>> = RefCell::new(HashMap::new());
}
/// `target.guiText.material.color`.
/// ENGINE-GAP: uc::GUIText is a stub without a material; the colour is kept per GUIText here (white
/// until set, Unity's default font material colour) and not drawn.
pub fn gui_text_color(go: &Gc<GameObject>) -> Vec4 {
    let g = go.get_component::<uc::GUIText>().expect("NullReferenceException: guiText");
    GUI_TEXT_COLOR.with(|m| m.borrow().get(&g.addr()).copied().unwrap_or(Vec4::ONE))
}
pub fn set_gui_text_color(go: &Gc<GameObject>, c: Vec4) {
    let g = go.get_component::<uc::GUIText>().expect("NullReferenceException: guiText");
    GUI_TEXT_COLOR.with(|m| { m.borrow_mut().insert(g.addr(), c); });
}
/// `renderer.material.color`.
pub fn renderer_material_color(go: &Gc<GameObject>) -> Vec4 {
    let r = renderer_of(go).expect("NullReferenceException: renderer");
    r.material().expect("NullReferenceException: material").color()
}
/// `renderer.material.color = c`.
pub fn set_renderer_material_color(go: &Gc<GameObject>, c: Vec4) {
    let r = renderer_of(go).expect("NullReferenceException: renderer");
    r.material().expect("NullReferenceException: material").m().set_main_color(c);
}

// ------------------------------------------------------------------ components (map / panel scripts)

use crate::engine::scene::{CompSlot, Component};

/// `GetComponent<T>()` for a type with subclasses (`conv` is the type's `dyn_from_slot`).
pub fn get_comp_dyn<D: ?Sized>(go: &Gc<GameObject>, conv: fn(&CompSlot) -> Option<Gc<D>>) -> Option<Gc<D>> {
    go.comps.iter().filter(|s| !s.c.base().is_destroyed()).find_map(|s| conv(s))
}
/// `GetComponentInChildren<T>()` (Unity 4: active objects only, self first, then children depth-first).
pub fn get_comp_dyn_in_children<D: ?Sized>(go: &Gc<GameObject>, conv: fn(&CompSlot) -> Option<Gc<D>>) -> Option<Gc<D>> {
    if go.active_in_hierarchy() {
        if let Some(c) = get_comp_dyn(go, conv) { return Some(c); }
    }
    for ch in go.transform.children.clone() {
        if let Some(c) = get_comp_dyn_in_children(&ch.game_object(), conv) { return Some(c); }
    }
    None
}
/// Unity's `sprite != null` on a tk2d sprite reference: present and not destroyed.
pub fn sprite_alive<S: crate::btb2::assembly_c_sharp::tk2d_base_sprite::tk2dBaseSpriteVirtual + ?Sized>(s: &Option<Gc<S>>) -> bool {
    s.as_ref().map_or(false, |s| !s.tk2d_base_sprite().base.is_destroyed())
}
/// `component.enabled = v` (Behaviour / Collider / Camera).
pub fn set_comp_enabled<T: Component>(c: &Gc<T>, v: bool) { crate::engine::scene::set_enabled(&CompSlot::of(c).c, v); }
/// `component.enabled`.
pub fn comp_enabled<T: Component>(c: &Gc<T>) -> bool { c.base().enabled }
/// `base.collider` (any Collider).
pub fn collider_of(go: &Gc<GameObject>) -> Option<Gc<crate::engine::physics::Collider>> { go.get_component::<crate::engine::physics::Collider>() }
/// `base.collider.enabled = v` (NullReferenceException without a collider, like Unity).
pub fn set_collider_enabled(go: &Gc<GameObject>, v: bool) {
    let c = collider_of(go).expect("NullReferenceException: collider");
    set_comp_enabled(&c, v);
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
/// `boxCollider.size`.
pub fn box_size(c: &Gc<crate::engine::physics::Collider>) -> Vec3 {
    if let crate::engine::physics::ColliderShape::Box { size, .. } = &c.shape { *size } else { Vec3::ZERO }
}
/// `boxCollider.size = s`.
pub fn box_set_size(c: &Gc<crate::engine::physics::Collider>, s: Vec3) {
    if let crate::engine::physics::ColliderShape::Box { size, .. } = &mut c.m().shape { *size = s; }
}
/// `Object.Instantiate(go) as GameObject`: prefab assets load a fresh copy, live objects are cloned.
pub fn instantiate(go: &Option<Gc<GameObject>>) -> Option<Gc<GameObject>> {
    let go = go.as_ref().expect("ArgumentException: The thing you want to instantiate is null.");
    if uc::prefab_of(go.addr()).is_some() { return uc::instantiate(go); }
    Some(crate::engine::scene::instantiate_live(go, None, None, false).0)
}
/// `Object.Instantiate(go, pos, rot) as GameObject`.
pub fn instantiate_at(go: &Option<Gc<GameObject>>, pos: Vec3, rot: Quat) -> Option<Gc<GameObject>> {
    let go = go.as_ref().expect("ArgumentException: The thing you want to instantiate is null.");
    if uc::prefab_of(go.addr()).is_some() { return uc::instantiate_at(go, pos, rot, None); }
    Some(crate::engine::scene::instantiate_live(go, None, Some((pos, rot)), false).0)
}
/// `transform.parent = p` (Unity keeps the world position).
pub fn set_parent(t: &Gc<Transform>, p: Option<&Gc<Transform>>) { crate::engine::scene::set_parent(t, p, true); }
/// `Object.Destroy(gameObject)` on an optional reference (Unity ignores null).
pub fn destroy_go(go: &Option<Gc<GameObject>>) {
    if let Some(g) = go { crate::engine::scene::destroy(g); }
}
/// `Object.Destroy(component)`.
pub fn destroy_comp<T: Component>(c: &Gc<T>) { crate::engine::scene::destroy_component(&CompSlot::of(c)); }
/// `(TextAsset)Resources.Load(path, typeof(TextAsset))`.
pub fn resources_load_text(path: &str) -> Option<Gc<uc::TextAsset>> {
    use crate::engine::assets;
    for e in assets::resources_find(path) {
        if let Some(bytes) = assets::raw_bytes(e) {
            let name = path.rsplit('/').next().unwrap_or(path).to_string();
            return Some(Gc::new(uc::TextAsset { name, bytes }));
        }
    }
    None
}
/// `int.TryParse(s, out r)`: invariant integer with optional sign and surrounding white space; 0 on failure.
pub fn int_try_parse(s: &str) -> i32 {
    s.trim_matches(|c: char| c.is_whitespace()).parse::<i32>().unwrap_or(0)
}
/// `Mathf.FloorToInt`.
pub fn floor_to_int(f: f32) -> i32 { crate::engine::clr::f64_to_i32(libm::floor(f as f64)) }
/// `Mathf.CeilToInt`.
pub fn ceil_to_int(f: f32) -> i32 { crate::engine::clr::f64_to_i32(libm::ceil(f as f64)) }
/// `Vector3.Normalize()` / `.normalized` (Unity: zero below magnitude 1e-5).
pub fn v3_normalized(v: Vec3) -> Vec3 {
    let m = mathf_sqrt(v.x * v.x + v.y * v.y + v.z * v.z);
    if m > 1e-5 { v / m } else { Vec3::ZERO }
}
/// `Vector3.magnitude`.
pub fn v3_magnitude(v: Vec3) -> f32 { mathf_sqrt(v.x * v.x + v.y * v.y + v.z * v.z) }

// ------------------------------------------------------------------ DateTime / TimeSpan

/// `DateTime - DateTime`.
pub fn dt_sub(a: uc::DateTime, b: uc::DateTime) -> uc::TimeSpan { uc::TimeSpan { ticks: a.ticks - b.ticks } }
/// `TimeSpan - TimeSpan`.
pub fn ts_sub(a: uc::TimeSpan, b: uc::TimeSpan) -> uc::TimeSpan { uc::TimeSpan { ticks: a.ticks - b.ticks } }
/// `TimeSpan.TotalSeconds`.
pub fn ts_total_seconds(t: uc::TimeSpan) -> f64 { t.ticks as f64 / 10_000_000.0 }
/// `TimeSpan.TotalMinutes`.
pub fn ts_total_minutes(t: uc::TimeSpan) -> f64 { t.ticks as f64 / 600_000_000.0 }

// ------------------------------------------------------------------ multicast delegates

thread_local! {
    /// Combined delegate (by address) -> (weak handle to check the address is still that delegate, its
    /// invocation list as `Box<(Weak<D>, Vec<Rc<D>>)>`).
    static MULTICAST: RefCell<HashMap<usize, Box<dyn Any>>> = RefCell::new(HashMap::new());
    /// (owner address, method name) -> `Box<(WeakGc<O>, Rc<D>)>`: the delegate `new D(owner.Method)`.
    static BOUND: RefCell<HashMap<(usize, &'static str), Box<dyn Any>>> = RefCell::new(HashMap::new());
}

fn rc_addr<D: ?Sized>(d: &Rc<D>) -> usize { Rc::as_ptr(d) as *const u8 as usize }

/// The invocation list of a delegate: the parts of a combined one, else itself.
pub fn delegate_parts<D: ?Sized + 'static>(d: &Rc<D>) -> Vec<Rc<D>> {
    let a = rc_addr(d);
    let found = MULTICAST.with(|m| {
        let mut m = m.borrow_mut();
        let mut stale = false;
        let r = match m.get(&a).and_then(|b| b.downcast_ref::<(std::rc::Weak<D>, Vec<Rc<D>>)>()) {
            Some((w, v)) => match w.upgrade() {
                Some(live) if Rc::ptr_eq(&live, d) => Some(v.clone()),
                _ => { stale = true; None }
            },
            None => None,
        };
        if stale { m.remove(&a); }
        r
    });
    found.unwrap_or_else(|| vec![d.clone()])
}

fn delegate_from_parts<D: ?Sized + 'static>(v: Vec<Rc<D>>, make: fn(Vec<Rc<D>>) -> Rc<D>) -> Option<Rc<D>> {
    match v.len() {
        0 => None,
        1 => v.into_iter().next(),
        _ => {
            let c = make(v.clone());
            let w = Rc::downgrade(&c);
            MULTICAST.with(|m| m.borrow_mut().insert(rc_addr(&c), Box::new((w, v)) as Box<dyn Any>));
            Some(c)
        }
    }
}

/// `Delegate.Combine(a, b)`: `make` builds the delegate that calls a list in order.
pub fn delegate_combine<D: ?Sized + 'static>(a: Option<Rc<D>>, b: Option<Rc<D>>, make: fn(Vec<Rc<D>>) -> Rc<D>) -> Option<Rc<D>> {
    match (a, b) {
        (None, b) => b,
        (a, None) => a,
        (Some(a), Some(b)) => {
            let mut v = delegate_parts(&a);
            v.extend(delegate_parts(&b));
            delegate_from_parts(v, make)
        }
    }
}

/// `Delegate.Remove(source, value)`: removes the last occurrence of value's invocation list from source's.
/// PORT: C# compares entries by target object + method; here entries match when they are the same `Rc`,
/// which `bound` guarantees for `new D(this.Method)` made twice for the same object and method.
pub fn delegate_remove<D: ?Sized + 'static>(source: Option<Rc<D>>, value: Option<Rc<D>>, make: fn(Vec<Rc<D>>) -> Rc<D>) -> Option<Rc<D>> {
    let (s, v) = match (source, value) {
        (None, _) => return None,
        (s, None) => return s,
        (Some(s), Some(v)) => (s, v),
    };
    let sl = delegate_parts(&s);
    let vl = delegate_parts(&v);
    if vl.len() > sl.len() { return Some(s); }
    let mut i = sl.len() - vl.len() + 1;
    while i > 0 {
        i -= 1;
        if (0..vl.len()).all(|k| Rc::ptr_eq(&sl[i + k], &vl[k])) {
            let mut out: Vec<Rc<D>> = sl[..i].to_vec();
            out.extend_from_slice(&sl[i + vl.len()..]);
            return delegate_from_parts(out, make);
        }
    }
    Some(s)
}

/// `new D(owner.Method)`: the same `Rc` every time for one (owner, method), so `Delegate.Remove` finds it.
/// `make` gets a weak handle to the owner.
/// PORT: a C# delegate keeps its target alive; this one holds the owner weakly (a Gc cycle would never be
/// freed), so a call after the owner was freed does nothing.
pub fn bound<O: 'static, D: ?Sized + 'static>(owner: &Gc<O>, method: &'static str, make: impl FnOnce(WeakGc<O>) -> Rc<D>) -> Rc<D> {
    let key = (owner.addr(), method);
    let hit = BOUND.with(|b| {
        b.borrow().get(&key).and_then(|x| x.downcast_ref::<(WeakGc<O>, Rc<D>)>()).and_then(|(w, d)| {
            match w.upgrade() { Some(o) if Gc::ptr_eq(&o, owner) => Some(d.clone()), _ => None }
        })
    });
    if let Some(d) = hit { return d; }
    let d = make(owner.downgrade());
    BOUND.with(|b| b.borrow_mut().insert(key, Box::new((owner.downgrade(), d.clone())) as Box<dyn Any>));
    d
}

use crate::btb2::assembly_c_sharp::body_part::BodyPartVirtual;
use crate::btb2::assembly_c_sharp::boss_id::BossID;
use crate::btb2::assembly_c_sharp::language::Language;
use crate::btb2::assembly_c_sharp::weapon_id::WeaponID;

/// Invocation list builder for `BossScript.BossDeathDelegate`.
pub fn mc_boss_death(v: Vec<Rc<dyn Fn(bool, BossID, WeaponID, Option<Gc<dyn BodyPartVirtual>>)>>) -> Rc<dyn Fn(bool, BossID, WeaponID, Option<Gc<dyn BodyPartVirtual>>)> {
    Rc::new(move |a, b, c, d| { for f in &v { f(a, b, c, d.clone()); } })
}
/// Invocation list builder for parameterless delegates (`ChestGame.CloseChestGameDelegate`).
pub fn mc_void(v: Vec<Rc<dyn Fn()>>) -> Rc<dyn Fn()> {
    Rc::new(move || { for f in &v { f(); } })
}
/// Invocation list builder for `PlayerInfo.UpdateMultiplierDelegate`.
pub fn mc_f64_i32(v: Vec<Rc<dyn Fn(f64, i32)>>) -> Rc<dyn Fn(f64, i32)> {
    Rc::new(move |a, b| { for f in &v { f(a, b); } })
}
/// Invocation list builder for `GameModel.ChangedLanguageDelegate`.
pub fn mc_language(v: Vec<Rc<dyn Fn(Language)>>) -> Rc<dyn Fn(Language)> {
    Rc::new(move |a| { for f in &v { f(a); } })
}
