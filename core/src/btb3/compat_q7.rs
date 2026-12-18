// BTB3 copy of btb2/compat_q7.rs, retyped to BTB3's classes.
//! Helpers for job q7 (BTB2 EZ GUI / SpriteManager 2: EZTransition, EZScreenPlacement, EZDragDropHelper,
//! EZLinkedList, SpriteBase/SpriteMesh/SpriteManager/SpriteFont, the Fade*/Punch*/Shake* animations).
//! The same helpers BTB1's ports of these (byte-identical or near-identical) C# files use (btb1 compat_p4,
//! compat_p5, compat_p10, compat_p11), copied here for BTB2: small .NET / UnityEngine pieces the engine has no
//! direct call for (Unity 4 behaviour), casts between the skeleton's trait objects, C# multicast delegates.

use crate::btb3::assembly_c_sharp as cs;
use crate::btb3::assembly_c_sharp::anim_params::AnimParams;
use crate::btb3::assembly_c_sharp::ez_animation::{EZAnimationVirtual, EZAnimation_ANIM_TYPE, EZAnimation_CompletionDelegate};
use crate::btb3::assembly_c_sharp::ez_animator::EZAnimator;
use crate::btb3::assembly_c_sharp::ez_drag_drop_params::EZDragDropParams;
use crate::btb3::assembly_c_sharp::i_sprite_mesh::ISpriteMesh;
use crate::btb3::assembly_c_sharp::pointer_info::POINTER_INFO;
use crate::btb3::assembly_c_sharp::sprite_root::SpriteRootVirtual;
use crate::btb3::unity_compat as uc;
use crate::engine::scene::{CompSlot, Component, GameObject, Transform};
use crate::engine::ui::Rect;
use crate::engine::{umath3, Gc, Quat, Vec2, Vec3};
use std::any::Any;
use std::cell::{RefCell, UnsafeCell};
use std::collections::HashMap;
use std::rc::{Rc, Weak};

// ---------------------------------------------------------------- UnityEngine.Rect setters (Unity 4)

/// `r.xMax = v` (Rect keeps xMin, width = v - xMin).
pub fn rect_set_x_max(r: &mut Rect, v: f32) { r.width = v - r.x; }
/// `r.yMax = v`.
pub fn rect_set_y_max(r: &mut Rect, v: f32) { r.height = v - r.y; }

// ---------------------------------------------------------------- Mathf (Unity 4)

pub fn clamp_i(v: i32, min: i32, max: i32) -> i32 {
    if v < min { min } else if v > max { max } else { v }
}
pub fn max(a: f32, b: f32) -> f32 { if a > b { a } else { b } }
/// `Mathf.Sin(f)` (Unity: `(float)Math.Sin(f)`).
pub fn sin(f: f32) -> f32 { libm::sin(f as f64) as f32 }

/// `Vector3.Normalize(v)` (zero below magnitude 1e-5).
pub fn v3_normalize(v: Vec3) -> Vec3 {
    let m = v.length();
    if m > 1e-5 { v / m } else { Vec3::ZERO }
}
/// Unity 4 `Vector2 == Vector2` (squared distance below 1e-10).
pub fn v2_eq(a: Vec2, b: Vec2) -> bool { (a - b).length_squared() < 9.99999944E-11 }
/// Unity 4 `Vector3 == Vector3`.
pub fn v3_eq(a: Vec3, b: Vec3) -> bool { (a - b).length_squared() < 9.99999944E-11 }

/// `Quaternion.Euler(v)`.
pub fn euler(v: Vec3) -> Quat { umath3::euler(v) }
/// `transform.localEulerAngles` (get).
pub fn local_euler_angles(t: &Gc<Transform>) -> Vec3 { umath3::euler_angles(t.local_rotation) }
/// `transform.localEulerAngles = v`.
pub fn set_local_euler_angles(t: &Gc<Transform>, v: Vec3) { t.m().local_rotation = umath3::euler(v); }

// ---------------------------------------------------------------- UnityEngine.Plane / Ray

/// `plane.SetNormalAndPosition(inNormal, inPoint)`.
pub fn plane_set_normal_and_position(p: &mut uc::Plane, in_normal: Vec3, in_point: Vec3) {
    p.normal = v3_normalize(in_normal);
    p.distance = -p.normal.dot(in_point);
}
/// `plane.Raycast(ray, out enter)`.
pub fn plane_raycast(p: &uc::Plane, ray: &uc::Ray, enter: &mut f32) -> bool {
    let a = ray.direction.dot(p.normal);
    let num = -ray.origin.dot(p.normal) - p.distance;
    if crate::engine::umath3::mathf::approximately(a, 0.0) {
        *enter = 0.0;
        return false;
    }
    *enter = num / a;
    *enter > 0.0
}
/// `plane.GetDistanceToPoint(p)`.
pub fn plane_get_distance_to_point(p: &uc::Plane, point: Vec3) -> f32 {
    p.normal.dot(point) + p.distance
}
/// `camera.ScreenPointToRay(p)`.
pub fn screen_point_to_ray(cam: &Gc<crate::engine::render::Camera>, p: Vec3) -> uc::Ray {
    let (o, d) = cam.screen_point_to_ray(p);
    uc::Ray { origin: o, direction: d }
}

// ---------------------------------------------------------------- SendMessage / BroadcastMessage

/// `go.SendMessage(name, arg, SendMessageOptions.DontRequireReceiver)` (engine/messages.rs). The q7 call
/// sites send "OnReposition" (EZScreenPlacement) and "OnEZDragDrop" (EZDragDropHelper); no BTB2 script
/// defines either method, so no receiver is registered and the argument is never read (passed as null).
pub fn send_message_no_receiver(go: &Gc<GameObject>, name: &str) {
    use crate::engine::messages::{send_message, SendMessageOptions};
    send_message(go, name, None, SendMessageOptions::DontRequireReceiver);
}

/// `transform.BroadcastMessage(name, SendMessageOptions.DontRequireReceiver)` (no argument; engine/messages.rs,
/// receivers registered by the btb2 message registry).
pub fn broadcast_message(t: &Gc<Transform>, name: &str) {
    use crate::engine::messages::{broadcast_message, SendMessageOptions};
    broadcast_message(&t.game_object(), name, None, SendMessageOptions::DontRequireReceiver);
}

// ---------------------------------------------------------------- .NET strings

/// C# `int.Parse(s)` (NumberStyles.Integer, invariant): leading/trailing white space and a sign allowed.
/// A bad string throws FormatException (here: a panic, caught per message by engine/guard.rs like Unity).
pub fn int_parse(s: &str) -> i32 {
    match s.trim().parse::<i32>() {
        Ok(v) => v,
        Err(_) => panic!("FormatException: Input string was not in the correct format (int.Parse \"{s}\")"),
    }
}
/// C# `float.Parse(s)` on the game's Mono (invariant).
pub fn float_parse(s: &str) -> f32 {
    // NumberStyles.Float allows leading/trailing white space (the font files end lines with "\r").
    match crate::engine::clr::try_parse_f32(s.trim()) {
        Some(v) => v,
        None => panic!("FormatException: Input string was not in the correct format (float.Parse \"{s}\")"),
    }
}
/// C# `s.Split(params char[] separators)`: every piece, empty ones included.
pub fn split_chars(s: &str, seps: &[char]) -> Vec<String> { s.split(|c: char| seps.contains(&c)).map(|x| x.to_string()).collect() }
/// C# `s.Trim()` (Unicode white space).
pub fn trim(s: &str) -> String { s.trim().to_string() }
/// C# `s.Trim(c)`.
pub fn trim_char(s: &str, c: char) -> String { s.trim_matches(c).to_string() }
/// C# `Convert.ToChar(int)` (OverflowException outside 0..65535).
pub fn to_char(v: i32) -> char {
    if v < 0 || v > 0xFFFF { panic!("OverflowException: Value was either too large or too small for a character ({v})"); }
    char::from_u32(v as u32).unwrap_or('\u{FFFD}')
}
/// The characters of a StringBuilder (uc::StringBuilder holds a String; indices are chars).
pub fn sb_chars(sb: &Gc<uc::StringBuilder>) -> Vec<char> { sb.s.chars().collect() }

// ---------------------------------------------------------------- casts between trait objects

/// `(T)x` / `x as T` on a `Gc<dyn Trait>` whose trait has `Any` as supertrait: the same object as `Gc<T>`
/// when its concrete type is T.
macro_rules! gc_downcast {
    ($fname:ident, $tr:path) => {
        pub fn $fname<T: Any>(g: &Gc<dyn $tr>) -> Option<Gc<T>> {
            let a: &dyn Any = &**g;
            if !a.is::<T>() { return None; }
            let rc: Rc<UnsafeCell<dyn $tr>> = g.0.clone();
            let raw = Rc::into_raw(rc) as *const UnsafeCell<T>;
            // SAFETY: the concrete type behind the trait object is T (checked above); the cast only drops
            // the vtable, the allocation and its refcount stay the same.
            Some(Gc(unsafe { Rc::from_raw(raw) }))
        }
    };
}
gc_downcast!(mesh_as, ISpriteMesh);
gc_downcast!(root_as, SpriteRootVirtual);

/// Two references to the same object (C# reference `==`), across trait object types.
pub fn same<A: ?Sized, B: ?Sized>(a: &Option<Gc<A>>, b: &Option<Gc<B>>) -> bool {
    match (a, b) {
        (None, None) => true,
        (Some(a), Some(b)) => a.addr() == b.addr(),
        _ => false,
    }
}

/// The SpriteRoot fields of any SpriteRoot class (C# `this.field` inside SpriteRoot code).
pub fn sr<T: SpriteRootVirtual + ?Sized>(g: &Gc<T>) -> &mut cs::sprite_root::SpriteRoot { g.m().sprite_root_mut() }

/// C# `list.IndexOf(x)` on a list of references (reference equality).
pub fn index_of_gc<T: ?Sized>(v: &[Option<Gc<T>>], x: &Gc<T>) -> i32 {
    v.iter().position(|e| e.as_ref().map(|e| e.addr() == x.addr()).unwrap_or(false)).map(|i| i as i32).unwrap_or(-1)
}

/// A Unity object reference as C# `object`.
pub fn as_object<T: 'static>(g: &Option<Gc<T>>) -> uc::Object { g.clone().map(|g| g.into_any()) }

// ---------------------------------------------------------------- null checks on Unity objects

/// Extension: GameObject destroyed check (the field is crate-private in scene.rs, readable here).
pub trait GoDestroyed {
    fn destroyed_flag(&self) -> bool;
}
impl GoDestroyed for GameObject {
    fn destroyed_flag(&self) -> bool { self.destroyed }
}

/// C# `obj == null` for a GameObject reference (destroyed objects compare equal to null).
pub fn go_null(g: &Option<Gc<GameObject>>) -> bool {
    match g { None => true, Some(g) => g.destroyed_flag() }
}
/// C# `comp == null` for a component reference (destroyed components compare equal to null).
pub fn comp_null<T: Component>(c: &Option<Gc<T>>) -> bool {
    match c { None => true, Some(c) => c.base().is_destroyed() }
}
/// The component reference when C# `comp != null` holds (not destroyed), else None.
pub fn live_comp<T: Component>(c: &Option<Gc<T>>) -> Option<Gc<T>> {
    if comp_null(c) { None } else { c.clone() }
}
/// C# `trans == null` for a Transform reference (Unity: true once its GameObject is destroyed).
pub fn trans_null(t: &Option<Gc<Transform>>) -> bool {
    match t { None => true, Some(t) => match t.game_object.upgrade() { None => true, Some(g) => g.destroyed_flag() } }
}
/// The Transform reference when C# `trans != null` holds (not destroyed), else None.
pub fn live_trans(t: &Option<Gc<Transform>>) -> Option<Gc<Transform>> {
    if trans_null(t) { None } else { t.clone() }
}
/// C# `sprite == null` for a SpriteRoot reference.
pub fn sprite_null(c: &Option<Gc<dyn SpriteRootVirtual>>) -> bool {
    match c { None => true, Some(c) => c.sprite_root().base.is_destroyed() }
}

// ---------------------------------------------------------------- components

/// `(SpriteRoot)go.GetComponent(typeof(SpriteRoot))`: any SpriteRoot subclass (the btb2 registry registers
/// every SpriteRoot subclass with `register_interface::<dyn SpriteRootVirtual, T>()`).
pub fn get_sprite_root(go: &Gc<GameObject>) -> Option<Gc<dyn SpriteRootVirtual>> {
    go.get_component_iface::<dyn SpriteRootVirtual>()
}
/// `go.GetComponent<Base>()` for a class with subclasses: `conv` is the class's `dyn_from_slot`.
pub fn get_dyn<D: ?Sized>(go: &Gc<GameObject>, conv: fn(&CompSlot) -> Option<Gc<D>>) -> Option<Gc<D>> {
    for s in go.comps.iter() {
        if s.c.base().is_destroyed() { continue; }
        if let Some(d) = conv(s) { return Some(d); }
    }
    None
}
/// `go.renderer != null` (MeshRenderer or SkinnedMeshRenderer).
pub fn has_renderer(go: &Gc<GameObject>) -> bool {
    go.get_component::<crate::engine::render::MeshRenderer>().is_some() || go.get_component::<crate::engine::skinning::SkinnedMeshRenderer>().is_some()
}
/// `go.renderer.material`: the renderer's own copy of its material, made on first access and kept (engine
/// RendererRef::material / Material::instance_for). None when the object has no renderer.
pub fn renderer_material(go: &Gc<GameObject>) -> Option<Gc<crate::engine::render::Material>> {
    crate::engine::generic::RendererRef::of(go).and_then(|r| r.material())
}
/// `audio.volume = v` (Unity clamps the volume to 0..1).
pub fn set_volume(a: &Gc<crate::engine::audio::AudioSource>, v: f32) { a.m().volume = v.clamp(0.0, 1.0); }

/// `Object.DontDestroyOnLoad(mesh)`: engine meshes are never unloaded by a scene load while something holds
/// them (the same as a DontDestroyOnLoad mesh), so there is nothing to mark.
pub fn dont_destroy_mesh_asset(_m: &Option<Gc<crate::engine::render::Mesh>>) {}
/// `behaviour.enabled = v` / `renderer.enabled = v`.
pub fn set_comp_enabled<T: Component>(c: &Gc<T>, v: bool) {
    let d: Gc<dyn Component> = c.clone();
    crate::engine::scene::set_enabled(&d, v);
}

// ---------------------------------------------------------------- MonoBehaviour.InvokeRepeating / CancelInvoke

/// `InvokeRepeating(name, time, repeatRate)`: an engine delayed call (engine/messages.rs) that runs `f` (the
/// named method) after `time`, then every `repeat_rate` scaled seconds.
pub fn invoke_repeating(owner: &crate::engine::scene::Base, name: &'static str, time: f32, repeat_rate: f32, f: Rc<dyn Fn()>) {
    crate::engine::messages::invoke_repeating_fn(owner, name, time, repeat_rate, f);
}
/// `CancelInvoke(name)`.
pub fn cancel_invoke(owner: &crate::engine::scene::Base, name: &'static str) {
    crate::engine::messages::cancel_invoke(owner, Some(name));
}

// ---------------------------------------------------------------- EZ GUI animation helpers

/// `(T)EZAnimator.instance.GetAnimation(type)`.
pub fn get_anim<T: 'static>(ty: EZAnimation_ANIM_TYPE) -> Option<Gc<T>> {
    let a = EZAnimator::instance().expect("EZAnimator.instance").get_animation(ty)?;
    Gc::<T>::from_any(&a.into_any_rc())
}
/// `EZAnimator.instance.AddAnimation(this)`.
pub fn add_anim<T: EZAnimationVirtual>(this: &Gc<T>) {
    let d: Gc<dyn EZAnimationVirtual> = this.clone();
    EZAnimator::instance().expect("EZAnimator.instance").add_animation(Some(d));
}
/// `EZAnimator.instance.Stop(subject, type, end)`.
pub fn ez_stop(subject: uc::Object, ty: EZAnimation_ANIM_TYPE, end: bool) {
    EZAnimator::instance().expect("EZAnimator.instance").stop_2(subject, ty, end);
}
/// `parms.transition.OnAnimEnd` as a CompletionDelegate.
pub fn on_anim_end_del(parms: &Gc<AnimParams>) -> EZAnimation_CompletionDelegate {
    let t = parms.transition().expect("NullReferenceException: AnimParams.transition");
    Some(Rc::new(move |a: Option<Gc<dyn EZAnimationVirtual>>| t.on_anim_end(a)))
}
/// Calls an EZ Interpolator delegate (C# throws on a null delegate).
pub fn interp(f: &cs::ez_animation::EZAnimation_Interpolator, t: f32, s: f32, d: f32, dur: f32) -> f32 {
    (f.as_ref().expect("Interpolator"))(t, s, d, dur)
}

// ---------------------------------------------------------------- SpriteRootMirror base bodies

use crate::btb3::assembly_c_sharp::sprite_root_mirror::SpriteRootMirrorVirtual;

/// `base.Mirror(s)` from a SpriteRootMirror subclass (SimpleSpriteMirror). PORT: sprite_root_mirror.rs is another
/// job's file; BTB1 gives it `SpriteRootMirror::base_mirror`, which an override calls. Until that exists in
/// btb2 this is the same line-by-line port of SpriteRootMirror.Mirror:
/// managed = s.managed; manager = s.manager; drawLayer = s.drawLayer; plane = s.plane; winding = s.winding;
/// width = s.width; height = s.height; bleedCompensation = s.bleedCompensation; anchor = s.anchor;
/// offset = s.offset; color = s.color; pixelPerfect = s.pixelPerfect; autoResize = s.autoResize;
/// renderCamera = s.renderCamera; hideAtStart = s.hideAtStart;
pub fn srm_base_mirror<T: SpriteRootMirrorVirtual + ?Sized>(this: &Gc<T>, s: Option<Gc<dyn SpriteRootVirtual>>) {
    let m = this.m().sprite_root_mirror_mut();
    let sg = s.expect("NullReferenceException: SpriteRootMirror.Mirror(null)");
    let s = sg.sprite_root();
    m.managed = s.managed;
    m.manager = s.manager.clone();
    m.draw_layer = s.draw_layer;
    m.plane = s.plane;
    m.winding = s.winding;
    m.width = s.width;
    m.height = s.height;
    m.bleed_compensation = s.bleed_compensation;
    m.anchor = s.anchor;
    m.offset = s.offset;
    m.color = s.color;
    m.pixel_perfect = s.pixel_perfect;
    m.auto_resize = s.auto_resize;
    m.render_camera = s.render_camera.clone();
    m.hide_at_start = s.hide_at_start;
}

/// `base.DidChange(s)` from a SpriteRootMirror subclass: line-by-line port of SpriteRootMirror.DidChange (see
/// `srm_base_mirror` for why it is here). The virtual calls (HandleManageState, UpdateManager,
/// HandleDrawLayerChange) dispatch through the subclass as in C#.
pub fn srm_base_did_change<T: SpriteRootMirrorVirtual + ?Sized>(this: &Gc<T>, s: Option<Gc<dyn SpriteRootVirtual>>) -> bool {
    let m = this.m().sprite_root_mirror_mut();
    let sg = s.clone().expect("NullReferenceException: SpriteRootMirror.DidChange(null)");
    let sr = sg.sprite_root();
    if sr.managed != m.managed {
        this.clone().handle_manage_state(s);
        return true;
    }
    if !same(&sr.manager, &m.manager) {
        this.clone().update_manager(s);
        return true;
    }
    if sr.draw_layer != m.draw_layer {
        this.clone().handle_draw_layer_change(s);
        return true;
    }
    if sr.plane != m.plane {
        return true;
    }
    if sr.winding != m.winding {
        return true;
    }
    if sr.width != m.width {
        return true;
    }
    if sr.height != m.height {
        return true;
    }
    if !v2_eq(sr.bleed_compensation, m.bleed_compensation) {
        return true;
    }
    if sr.anchor != m.anchor {
        return true;
    }
    if !v3_eq(sr.offset, m.offset) {
        return true;
    }
    if sr.color.x != m.color.x || sr.color.y != m.color.y || sr.color.z != m.color.z || sr.color.w != m.color.w {
        return true;
    }
    if sr.pixel_perfect != m.pixel_perfect {
        return true;
    }
    if sr.auto_resize != m.auto_resize {
        return true;
    }
    if !same(&sr.render_camera, &m.render_camera) {
        return true;
    }
    if sr.hide_at_start != m.hide_at_start {
        let h = sr.hide_at_start;
        sg.hide(h);
        return true;
    }
    false
}

// ---------------------------------------------------------------- multicast delegates

thread_local! {
    /// Combined delegate (by address) -> (weak self, its invocation list).
    static MULTI: RefCell<HashMap<usize, Box<dyn Any>>> = RefCell::new(HashMap::new());
}

fn rc_addr<F: ?Sized>(r: &Rc<F>) -> usize { Rc::as_ptr(r) as *const u8 as usize }

/// `d.GetInvocationList()`.
pub fn invocation_list<F: ?Sized + 'static>(d: &Option<Rc<F>>) -> Vec<Rc<F>> {
    let r = match d { None => return Vec::new(), Some(r) => r };
    let k = rc_addr(r);
    let found = MULTI.with(|m| {
        let m = m.borrow();
        let e = m.get(&k)?;
        let (w, list) = e.downcast_ref::<(Weak<F>, Vec<Rc<F>>)>()?;
        let alive = w.upgrade()?;
        if rc_addr(&alive) != k { return None; }
        Some(list.clone())
    });
    found.unwrap_or_else(|| vec![r.clone()])
}

fn from_list<F: ?Sized + 'static>(list: Vec<Rc<F>>, make: fn(Vec<Rc<F>>) -> Rc<F>) -> Option<Rc<F>> {
    match list.len() {
        0 => None,
        1 => Some(list[0].clone()),
        _ => {
            let r = make(list.clone());
            let k = rc_addr(&r);
            MULTI.with(|m| {
                let mut m = m.borrow_mut();
                m.retain(|_, e| !e.downcast_ref::<(Weak<F>, Vec<Rc<F>>)>().map(|(w, _)| w.strong_count() == 0).unwrap_or(false));
                m.insert(k, Box::new((Rc::downgrade(&r), list)));
            });
            Some(r)
        }
    }
}

/// `Delegate.Combine(a, b)`.
pub fn combine<F: ?Sized + 'static>(a: &Option<Rc<F>>, b: &Option<Rc<F>>, make: fn(Vec<Rc<F>>) -> Rc<F>) -> Option<Rc<F>> {
    if a.is_none() { return b.clone(); }
    if b.is_none() { return a.clone(); }
    let mut l = invocation_list(a);
    l.extend(invocation_list(b));
    from_list(l, make)
}

/// `Delegate.Remove(a, b)`: removes the last occurrence of b's invocation list (same closures, by
/// reference) from a's. PORT: C# compares target + method; here a closure is equal only to itself, so
/// a removal needs the same Rc that was added.
pub fn remove<F: ?Sized + 'static>(a: &Option<Rc<F>>, b: &Option<Rc<F>>, make: fn(Vec<Rc<F>>) -> Rc<F>) -> Option<Rc<F>> {
    if a.is_none() || b.is_none() { return a.clone(); }
    let la = invocation_list(a);
    let lb = invocation_list(b);
    if lb.len() > la.len() { return a.clone(); }
    let mut i = (la.len() - lb.len()) as isize;
    while i >= 0 {
        let s = i as usize;
        if (0..lb.len()).all(|j| rc_addr(&la[s + j]) == rc_addr(&lb[j])) {
            let mut l = la.clone();
            l.drain(s..s + lb.len());
            return from_list(l, make);
        }
        i -= 1;
    }
    a.clone()
}

/// `Delegate.Combine(a, b)` with owned arguments (same store as `combine`).
pub fn delegate_combine<D: ?Sized + 'static>(a: Option<Rc<D>>, b: Option<Rc<D>>, make: fn(Vec<Rc<D>>) -> Rc<D>) -> Option<Rc<D>> {
    combine(&a, &b, make)
}
/// `Delegate.Remove(source, value)` with owned arguments (same store as `remove`).
pub fn delegate_remove<D: ?Sized + 'static>(source: Option<Rc<D>>, value: Option<Rc<D>>, make: fn(Vec<Rc<D>>) -> Rc<D>) -> Option<Rc<D>> {
    remove(&source, &value, make)
}

/// Invoker for one-argument delegates.
pub fn make1<A: Clone + 'static>(v: Vec<Rc<dyn Fn(A)>>) -> Rc<dyn Fn(A)> {
    Rc::new(move |a: A| { for f in &v { f(a.clone()); } })
}
/// Invoker for three-argument delegates.
pub fn make3<A: Clone + 'static, B: Clone + 'static, C: Clone + 'static>(v: Vec<Rc<dyn Fn(A, B, C)>>) -> Rc<dyn Fn(A, B, C)> {
    Rc::new(move |a: A, b: B, c: C| { for f in &v { f(a.clone(), b.clone(), c.clone()); } })
}
/// `delegate void X(ref POINTER_INFO ptr)` (EZInputDelegate, DragDrop_InternalDelegate).
pub fn mc_ptr(v: Vec<Rc<dyn Fn(&mut POINTER_INFO)>>) -> Rc<dyn Fn(&mut POINTER_INFO)> {
    Rc::new(move |p: &mut POINTER_INFO| for d in &v { d(p) })
}
/// `delegate void EZDragDropDelegate(EZDragDropParams parms)`.
pub fn mc_drag_drop(v: Vec<Rc<dyn Fn(EZDragDropParams)>>) -> Rc<dyn Fn(EZDragDropParams)> {
    Rc::new(move |p: EZDragDropParams| for d in &v { d(p.clone()) })
}
