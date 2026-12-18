//! Helpers for job p16 (Assembly-CSharp-firstpass: FingerGestures and its recognizers, MiniJSON, SpriteSheet,
//! AnimatedUVs): Unity API shims the engine does not have, upcasts from a generic `Gc<T: ?Sized>` (a trait
//! default body's `this`) to the `Gc<dyn ...>` the C# passes as `this`, event `-=` identity, and storage for
//! the opaque `uc::Hashtable`.

use crate::btb1::unity_compat as uc;
use crate::btb1::assembly_c_sharp_firstpass::drag_gesture_recognizer::DragGestureRecognizer;
use crate::btb1::assembly_c_sharp_firstpass::finger_gestures::{FingerGestures, FingerGesturesVirtual, FingerGestures_FingersUpdatedEventDelegate_Fn, FingerGestures_IFingerList};
use crate::btb1::assembly_c_sharp_firstpass::gesture_recognizer::GestureRecognizerVirtual;
use crate::btb1::assembly_c_sharp_firstpass::long_press_gesture_recognizer::LongPressGestureRecognizer;
use crate::btb1::assembly_c_sharp_firstpass::mouse_gestures::MouseGestures;
use crate::btb1::assembly_c_sharp_firstpass::mouse_pinch_gesture_recognizer::MousePinchGestureRecognizer;
use crate::btb1::assembly_c_sharp_firstpass::pinch_gesture_recognizer::{PinchGestureRecognizer, PinchGestureRecognizerVirtual};
use crate::btb1::assembly_c_sharp_firstpass::rotation_gesture_recognizer::RotationGestureRecognizer;
use crate::btb1::assembly_c_sharp_firstpass::swipe_gesture_recognizer::SwipeGestureRecognizer;
use crate::btb1::assembly_c_sharp_firstpass::tap_gesture_recognizer::TapGestureRecognizer;
use crate::btb1::assembly_c_sharp_firstpass::touch_screen_gestures::TouchScreenGestures;
use crate::engine::generic::RendererRef;
use crate::engine::render::Material;
use crate::engine::scene::{self, CompSlot, Component, GameObject, Transform};
use crate::engine::{input, time, Gc, Vec2};
use std::any::Any;
use std::cell::RefCell;
use std::collections::HashMap;
use std::rc::Rc;

// ================================================================ null checks

/// A C# dereference of a reference that may be null: Unity throws NullReferenceException there.
pub fn nn<T: ?Sized>(x: &Option<Gc<T>>) -> Gc<T> {
    x.clone().expect("NullReferenceException")
}

/// `(bool)transform` / `transform != null` (a destroyed object compares equal to null).
pub fn transform_alive(t: &Option<Gc<Transform>>) -> bool {
    match t {
        Some(t) => match t.game_object.upgrade() { Some(g) => !g.destroyed, None => false },
        None => false,
    }
}

/// `(bool)FingerGestures.Instance`.
pub fn fg_alive(f: &Option<Gc<dyn FingerGesturesVirtual>>) -> bool {
    match f {
        Some(f) => !f.finger_gestures().base.is_destroyed(),
        None => false,
    }
}

// ================================================================ upcasts (the C# `this` as its base class)

/// `this` as `FingerGestures` (MouseGestures or TouchScreenGestures).
pub fn fg_dyn(any: Rc<dyn Any>) -> Option<Gc<dyn FingerGesturesVirtual>> {
    if let Some(g) = Gc::<MouseGestures>::from_any(&any) { return Some(g); }
    if let Some(g) = Gc::<TouchScreenGestures>::from_any(&any) { return Some(g); }
    None
}

/// `this` as `GestureRecognizer` (any recognizer).
pub fn gr_dyn(any: Rc<dyn Any>) -> Option<Gc<dyn GestureRecognizerVirtual>> {
    if let Some(g) = Gc::<DragGestureRecognizer>::from_any(&any) { return Some(g); }
    if let Some(g) = Gc::<LongPressGestureRecognizer>::from_any(&any) { return Some(g); }
    if let Some(g) = Gc::<SwipeGestureRecognizer>::from_any(&any) { return Some(g); }
    if let Some(g) = Gc::<TapGestureRecognizer>::from_any(&any) { return Some(g); }
    if let Some(g) = Gc::<PinchGestureRecognizer>::from_any(&any) { return Some(g); }
    if let Some(g) = Gc::<MousePinchGestureRecognizer>::from_any(&any) { return Some(g); }
    if let Some(g) = Gc::<RotationGestureRecognizer>::from_any(&any) { return Some(g); }
    None
}

/// `this` as `PinchGestureRecognizer` (PinchGestureRecognizer or MousePinchGestureRecognizer).
pub fn pinch_dyn(any: Rc<dyn Any>) -> Option<Gc<dyn PinchGestureRecognizerVirtual>> {
    if let Some(g) = Gc::<PinchGestureRecognizer>::from_any(&any) { return Some(g); }
    if let Some(g) = Gc::<MousePinchGestureRecognizer>::from_any(&any) { return Some(g); }
    None
}

// ================================================================ FingerGestures.OnFingersUpdated += / -=

thread_local! {
    /// FGComponent address -> the delegates it added to `FingerGestures.OnFingersUpdated` (still in the list).
    static FG_SUBS: RefCell<HashMap<usize, Vec<FingerGestures_FingersUpdatedEventDelegate_Fn>>> = RefCell::new(HashMap::new());
}

fn fn_ptr(f: &FingerGestures_FingersUpdatedEventDelegate_Fn) -> *const () { Rc::as_ptr(f) as *const () }

/// `FingerGestures.OnFingersUpdated += FingerGestures_OnFingersUpdated` (owner = the FGComponent's address).
pub fn fingers_updated_add(owner: usize, f: FingerGestures_FingersUpdatedEventDelegate_Fn) {
    FingerGestures::statics().m().on_fingers_updated.push(f.clone());
    FG_SUBS.with(|s| s.borrow_mut().entry(owner).or_default().push(f));
}

/// `FingerGestures.OnFingersUpdated -= FingerGestures_OnFingersUpdated`: .NET removes the last entry of the
/// invocation list equal to the delegate (same target and method), i.e. the last one this owner added.
pub fn fingers_updated_remove(owner: usize) {
    let mine: Vec<*const ()> = FG_SUBS.with(|s| s.borrow().get(&owner).map(|v| v.iter().map(fn_ptr).collect()).unwrap_or_default());
    if mine.is_empty() { return; }
    let st = FingerGestures::statics();
    let list = &mut st.m().on_fingers_updated;
    if let Some(i) = list.iter().rposition(|f| mine.contains(&fn_ptr(f))) {
        let removed = list.remove(i);
        let p = fn_ptr(&removed);
        FG_SUBS.with(|s| {
            let mut s = s.borrow_mut();
            if let Some(v) = s.get_mut(&owner) {
                if let Some(j) = v.iter().position(|f| fn_ptr(f) == p) { v.remove(j); }
                if v.is_empty() { s.remove(&owner); }
            }
        });
    }
}

// ================================================================ IFingerList helpers

/// `Vector2.normalized` (Unity: zero below a magnitude of 1e-5).
pub fn v2_normalized(v: Vec2) -> Vec2 {
    let m = v.length();
    if m > 1e-5 { v / m } else { Vec2::ZERO }
}

/// `Mathf.Sign(f)`: 1 for f >= 0 (also -0), else -1.
pub fn sign(f: f32) -> f32 { if f >= 0.0 { 1.0 } else { -1.0 } }

/// `touches.Count`.
pub fn tcount(touches: &Option<Gc<dyn FingerGestures_IFingerList>>) -> i32 { nn(touches).count() }

// ================================================================ Unity objects

/// `new GameObject(name)`.
pub fn new_game_object(name: &str) -> Gc<GameObject> { GameObject::new(name) }

/// `transform.parent = parent` (Unity keeps the world position).
pub fn set_parent(t: &Gc<Transform>, parent: Option<&Gc<Transform>>) { scene::set_parent(t, parent, true); }

/// `Object.Destroy(go)`.
pub fn destroy(go: &Gc<GameObject>) { scene::destroy(go); }

/// `Object.DontDestroyOnLoad(go)`.
pub fn dont_destroy_on_load(go: &Gc<GameObject>) { crate::engine::assets::dont_destroy_on_load(go); }

/// `Object.Instantiate(component) as T`: a prefab asset's component -> fresh copy from the pack, a live
/// scene component -> a clone of its object (scene::instantiate_live_comp).
pub fn instantiate_comp<T: Component>(c: &Gc<T>) -> Option<Gc<T>> {
    if uc::prefab_of(c.addr()).is_some() { uc::instantiate_comp(c) } else { scene::instantiate_live_comp(c, None, None) }
}

/// `Object.Instantiate(pinchPrefab) as PinchGestureRecognizer` for a `PinchGestureRecognizer` reference (the
/// object may be a MousePinchGestureRecognizer).
pub fn instantiate_pinch(c: &Gc<dyn PinchGestureRecognizerVirtual>) -> Option<Gc<dyn PinchGestureRecognizerVirtual>> {
    let any = <dyn PinchGestureRecognizerVirtual as PinchGestureRecognizerVirtual>::into_any_rc(c.clone());
    if let Some(g) = Gc::<PinchGestureRecognizer>::from_any(&any) { return instantiate_comp(&g).map(|x| x as Gc<dyn PinchGestureRecognizerVirtual>); }
    if let Some(g) = Gc::<MousePinchGestureRecognizer>::from_any(&any) { return instantiate_comp(&g).map(|x| x as Gc<dyn PinchGestureRecognizerVirtual>); }
    None
}

/// `Object.Instantiate(fingerGestures) as FingerGestures` for a `FingerGestures` reference.
pub fn instantiate_fg(c: &Gc<dyn FingerGesturesVirtual>) -> Option<Gc<dyn FingerGesturesVirtual>> {
    let any = <dyn FingerGesturesVirtual as FingerGesturesVirtual>::into_any_rc(c.clone());
    if let Some(g) = Gc::<MouseGestures>::from_any(&any) { return instantiate_comp(&g).map(|x| x as Gc<dyn FingerGesturesVirtual>); }
    if let Some(g) = Gc::<TouchScreenGestures>::from_any(&any) { return instantiate_comp(&g).map(|x| x as Gc<dyn FingerGesturesVirtual>); }
    None
}

/// `behaviour.enabled = v`.
pub fn set_enabled<T: Component>(c: &Gc<T>, v: bool) {
    let d: Gc<dyn Component> = c.clone();
    scene::set_enabled(&d, v);
}

// ================================================================ renderer materials

/// `renderer.materials`: the renderer's own copies of its materials, made on first access and kept
/// (engine RendererRef::materials / Material::instance_for).
pub fn renderer_materials(r: &RendererRef) -> Vec<Gc<Material>> { r.materials() }

/// `renderer.material` (material 0's instance). Unity makes a default material for a renderer without one;
/// the engine's RendererRef::material does the same for a MeshRenderer.
pub fn renderer_material(r: &RendererRef) -> Option<Gc<Material>> { r.material() }

/// `component.renderer` (null = None).
pub fn renderer_of(go: &Gc<GameObject>) -> Option<RendererRef> { RendererRef::of(go) }

/// `component.renderer` kept as a `Renderer` field (a component slot; None = null).
pub fn renderer_slot(go: &Gc<GameObject>) -> Option<CompSlot> {
    go.comps.iter().filter(|s| !s.c.base().is_destroyed()).find(|s| RendererRef::of_slot(s).is_some()).cloned()
}

/// The renderer a `Renderer` field (stored as a component slot) refers to.
pub fn renderer_from_slot(s: &Option<CompSlot>) -> Option<RendererRef> {
    s.as_ref().filter(|s| !s.c.base().is_destroyed()).and_then(RendererRef::of_slot)
}

// ================================================================ Input

/// C# `UnityEngine.TouchPhase`.
#[repr(i32)]
#[derive(Clone, Copy, Debug, Default, PartialEq, Eq)]
pub enum TouchPhase {
    #[default]
    Began = 0,
    Moved = 1,
    Stationary = 2,
    Ended = 3,
    Canceled = 4,
}

/// C# `UnityEngine.Touch` (the fields FingerGestures reads; built from engine::input::Touch).
#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct Touch {
    pub finger_id: i32,
    pub phase: TouchPhase,
    pub position: Vec2,
    pub delta_position: Vec2,
}

/// `Input.touches` (engine/input.rs: the GamePad touchscreen / PC mouse is finger 0).
pub fn input_touches() -> Vec<Touch> {
    use crate::engine::input::TouchPhase as P;
    input::touches().into_iter().map(|t| Touch {
        finger_id: t.finger_id,
        phase: match t.phase { P::Began => TouchPhase::Began, P::Moved => TouchPhase::Moved, P::Stationary => TouchPhase::Stationary, P::Ended => TouchPhase::Ended, P::Canceled => TouchPhase::Canceled },
        position: t.position,
        delta_position: t.delta_position,
    }).collect()
}

/// `Input.touchCount`.
pub fn input_touch_count() -> i32 { input::touch_count() }

/// `Input.mousePosition` (as the Vector2 the C# converts it to).
pub fn mouse_position() -> Vec2 { input::mouse_position() }

/// `Input.GetAxis(axis)` (engine/input.rs: BTB1's Input Manager axes).
pub fn get_axis(axis: &str) -> f32 { input::get_axis(axis) }

/// `Time.time`.
pub fn time_now() -> f32 { time::time() }

// ================================================================ System.Collections.Hashtable

// The tables are uc::Hashtable (entries in insertion order; see its PORT note on .NET's bucket order).

/// `new Hashtable()`.
pub fn ht_new() -> Gc<uc::Hashtable> { Gc::new(uc::Hashtable::new()) }

/// Key equality as `object.Equals` for the key types the game uses (strings and boxed numbers compare by
/// value, other objects by reference).
pub fn obj_equals(a: &uc::Object, b: &uc::Object) -> bool {
    match (a, b) {
        (None, None) => true,
        (Some(x), Some(y)) => uc::object_key_eq(x, y),
        _ => false,
    }
}

fn key_of(key: &uc::Object) -> Rc<dyn Any> {
    key.clone().unwrap_or_else(|| panic!("ArgumentNullException: Key cannot be null."))
}

/// `hashtable[key] = value`.
pub fn ht_set(h: &Gc<uc::Hashtable>, key: uc::Object, value: uc::Object) { h.m().set_obj(key_of(&key), value); }

/// `hashtable[key]` (null when missing).
pub fn ht_get(h: &Gc<uc::Hashtable>, key: &uc::Object) -> uc::Object { h.get_obj(&key_of(key)) }

/// `hashtable["key"]`.
pub fn ht_get_str(h: &Gc<uc::Hashtable>, key: &str) -> uc::Object { ht_get(h, &box_string(key)) }

/// `hashtable.ContainsKey(key)`.
pub fn ht_contains_key(h: &Gc<uc::Hashtable>, key: &uc::Object) -> bool { h.contains_key_obj(&key_of(key)) }

/// `hashtable.Count`.
pub fn ht_count(h: &Gc<uc::Hashtable>) -> i32 { h.count() }

/// `hashtable.GetEnumerator()`: a snapshot of the entries (key, value).
pub fn ht_entries(h: &Gc<uc::Hashtable>) -> Vec<(uc::Object, uc::Object)> {
    h.iter().map(|(k, v)| (Some(k.clone()), v.clone())).collect()
}
// ---------------------------------------------------------------- boxing (C# `object` values)
// Boxed types the p16 code uses: string = Rc<String>, double = Rc<f64>, bool = Rc<bool>, char = Rc<char>,
// Hashtable = the table itself (uc::box_hashtable), ArrayList / object[] = Rc<Vec<uc::Object>>,
// Dictionary<string, string> = Rc<uc::Dictionary<String, String>>.

pub fn box_string(s: &str) -> uc::Object { Some(Rc::new(s.to_string())) }
pub fn box_f64(v: f64) -> uc::Object { Some(Rc::new(v)) }
pub fn box_bool(v: bool) -> uc::Object { Some(Rc::new(v)) }
pub fn box_hashtable(h: Option<Gc<uc::Hashtable>>) -> uc::Object { uc::box_hashtable(h) }
pub fn box_array_list(v: Option<Vec<uc::Object>>) -> uc::Object { v.map(|v| Rc::new(v) as Rc<dyn Any>) }

/// `o.ToString()` for the boxed types above (Hashtable keys).
pub fn obj_to_string(o: &uc::Object) -> String {
    let x = match o { Some(x) => x, None => panic!("NullReferenceException: ToString on null") };
    if let Some(s) = x.downcast_ref::<String>() { return s.clone(); }
    if let Some(v) = x.downcast_ref::<f64>() { return crate::engine::clr::f64_to_string(*v); }
    if let Some(v) = x.downcast_ref::<f32>() { return crate::engine::clr::f32_to_string(*v); }
    if let Some(v) = x.downcast_ref::<i32>() { return v.to_string(); }
    if let Some(v) = x.downcast_ref::<i64>() { return v.to_string(); }
    if let Some(v) = x.downcast_ref::<bool>() { return if *v { "True".into() } else { "False".into() }; }
    if let Some(v) = x.downcast_ref::<char>() { return v.to_string(); }
    if uc::as_hashtable(o).is_some() { return "System.Collections.Hashtable".into(); }
    if x.downcast_ref::<Vec<uc::Object>>().is_some() { return "System.Collections.ArrayList".into(); }
    "System.Object".into()
}

/// `value.GetType().IsPrimitive ? Convert.ToDouble(value) : (not primitive)` for a boxed value.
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
    // bool and char are primitive too, but serializeValue handles them before this point.
    None
}

/// `o as Hashtable`.
pub fn as_hashtable(o: &uc::Object) -> Option<Gc<uc::Hashtable>> { uc::as_hashtable(o) }
/// `o as ArrayList`.
pub fn as_array_list(o: &uc::Object) -> Option<Vec<uc::Object>> { o.as_ref().and_then(|x| x.downcast_ref::<Vec<uc::Object>>().cloned()) }
/// `o as string`.
pub fn as_string(o: &uc::Object) -> Option<String> { o.as_ref().and_then(|x| x.downcast_ref::<String>().cloned()) }
