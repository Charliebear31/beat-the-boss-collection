//! q10 (BTB2 EZ GUI: UIPanelBase, UIPanelManager, UIPanelTab, UIProgressBar, UIRadioBtn, UIRadioBtn3D) helpers.
//! Started from BTB1's compat_p7.rs (top level, `c6`, `p7base`) and compat_p8.rs (`p8`), with every body
//! checked against BTB2's C# (SpriteBase/AutoSpriteBase lost `currentlyAnimating`, AutoSpriteControlBase.Copy
//! lost its collider copy).
//! p7 (EZ GUI: UIManager, UIPanel*, UIListItem*) helpers that neither the engine nor unity_compat
//! provides.

#![allow(dead_code)]

use std::any::Any;
use std::cell::{Cell, RefCell};
use std::collections::HashMap;
use std::rc::{Rc, Weak};

use crate::btb2::assembly_c_sharp as cs;
use crate::btb2::unity_compat as uc;
use crate::engine::Gc;
use crate::engine::Vec3;
use crate::engine::scene::{self, CompSlot, GameObject};
use cs::i_key_focusable::IKeyFocusable;
use cs::iui_container::IUIContainer;
use cs::iui_list_object::IUIListObject;
use cs::iui_object::IUIObject;
use cs::ui_panel_base::UIPanelBaseVirtual;

// ---------------------------------------------------------------- C# interfaces on components

macro_rules! each_iui_object {
    ($m:ident) => {
        $m!(
            cs::ui_action_btn::UIActionBtn,
            cs::ui_bistate_interactive_panel::UIBistateInteractivePanel,
            cs::ui_btn_change_panel::UIBtnChangePanel,
            cs::ui_btn_load_scene::UIBtnLoadScene,
            cs::ui_btn_www::UIBtnWWW,
            cs::ui_button::UIButton,
            cs::ui_button3d::UIButton3D,
            cs::ui_interactive_panel::UIInteractivePanel,
            cs::ui_list_button::UIListButton,
            cs::ui_list_item::UIListItem,
            cs::ui_list_item_container::UIListItemContainer,
            cs::ui_panel::UIPanel,
            cs::ui_panel_manager::UIPanelManager,
            cs::ui_panel_tab::UIPanelTab,
            cs::ui_progress_bar::UIProgressBar,
            cs::ui_radio_btn::UIRadioBtn,
            cs::ui_radio_btn3d::UIRadioBtn3D,
            cs::ui_scroll_knob::UIScrollKnob,
            cs::ui_scroll_list::UIScrollList,
            cs::ui_slider::UISlider,
            cs::ui_state_toggle_btn::UIStateToggleBtn,
            cs::ui_state_toggle_btn3d::UIStateToggleBtn3D,
            cs::ui_text_field::UITextField,
            cs::ui_virtual_screen::UIVirtualScreen
        )
    };
}
macro_rules! each_iui_container {
    ($m:ident) => {
        $m!(
            cs::ui_bistate_interactive_panel::UIBistateInteractivePanel,
            cs::ui_interactive_panel::UIInteractivePanel,
            cs::ui_list_item_container::UIListItemContainer,
            cs::ui_panel::UIPanel,
            cs::ui_panel_manager::UIPanelManager
        )
    };
}
macro_rules! each_iui_list_object {
    ($m:ident) => {
        $m!(
            cs::ui_list_button::UIListButton,
            cs::ui_list_item::UIListItem,
            cs::ui_list_item_container::UIListItemContainer
        )
    };
}

thread_local! {
    static IFACES_DONE: Cell<bool> = Cell::new(false);
}

/// Registers the EZ GUI component types as implementors of `IUIObject` / `IUIContainer` /
/// `IUIListObject` / `IKeyFocusable` with the engine's interface lookup (done once, lazily).
/// PORT: belongs in btb1/registry.rs (not p7's file); see the report.
pub fn ensure_ifaces() {
    if IFACES_DONE.with(|d| d.replace(true)) { return; }
    macro_rules! reg_obj { ($($t:ty),*) => { $( scene::register_interface::<dyn IUIObject, $t>(); )* } }
    macro_rules! reg_cont { ($($t:ty),*) => { $( scene::register_interface::<dyn IUIContainer, $t>(); )* } }
    macro_rules! reg_list { ($($t:ty),*) => { $( scene::register_interface::<dyn IUIListObject, $t>(); )* } }
    each_iui_object!(reg_obj);
    each_iui_container!(reg_cont);
    each_iui_list_object!(reg_list);
    scene::register_interface::<dyn IKeyFocusable, cs::ui_text_field::UITextField>();
}

/// `(IUIObject)go.GetComponent("IUIObject")`.
pub fn get_iui_object(go: &Gc<GameObject>) -> Option<Gc<dyn IUIObject>> {
    ensure_ifaces();
    go.get_component_iface::<dyn IUIObject>()
}
/// `go.GetComponent("IUIContainer")`.
pub fn get_iui_container(go: &Gc<GameObject>) -> Option<Gc<dyn IUIContainer>> {
    ensure_ifaces();
    go.get_component_iface::<dyn IUIContainer>()
}
/// `transform.GetComponentsInChildren(typeof(IUIObject), includeInactive)`.
pub fn iui_objects_in_children(go: &Gc<GameObject>, include_inactive: bool) -> Vec<Gc<dyn IUIObject>> {
    ensure_ifaces();
    go.get_components_in_children_iface::<dyn IUIObject>(include_inactive)
}

/// The object behind `a` as `IUIObject` (C# implicit interface conversion of `this`).
pub fn iui_object_of_any(a: &Rc<dyn Any>) -> Option<Gc<dyn IUIObject>> {
    macro_rules! t { ($($ty:ty),*) => { $( if let Some(g) = Gc::<$ty>::from_any(a) { return Some(g); } )* } }
    each_iui_object!(t);
    None
}
/// The object behind `a` as `IUIContainer`.
pub fn iui_container_of_any(a: &Rc<dyn Any>) -> Option<Gc<dyn IUIContainer>> {
    macro_rules! t { ($($ty:ty),*) => { $( if let Some(g) = Gc::<$ty>::from_any(a) { return Some(g); } )* } }
    each_iui_container!(t);
    None
}
/// The object behind `a` as `IUIListObject`.
pub fn iui_list_object_of_any(a: &Rc<dyn Any>) -> Option<Gc<dyn IUIListObject>> {
    macro_rules! t { ($($ty:ty),*) => { $( if let Some(g) = Gc::<$ty>::from_any(a) { return Some(g); } )* } }
    each_iui_list_object!(t);
    None
}
/// The object behind `a` as `UIPanelBase`.
pub fn ui_panel_base_of_any(a: &Rc<dyn Any>) -> Option<Gc<dyn UIPanelBaseVirtual>> {
    macro_rules! t { ($($ty:ty),*) => { $( if let Some(g) = Gc::<$ty>::from_any(a) { return Some(g); } )* } }
    t!(cs::ui_bistate_interactive_panel::UIBistateInteractivePanel, cs::ui_interactive_panel::UIInteractivePanel, cs::ui_panel::UIPanel);
    None
}
/// `obj is IKeyFocusable` / `(IKeyFocusable)obj`.
pub fn as_key_focusable(o: &Gc<dyn IUIObject>) -> Option<Gc<dyn IKeyFocusable>> {
    let a = gc_any(o);
    Gc::<cs::ui_text_field::UITextField>::from_any(&a).map(|g| { let d: Gc<dyn IKeyFocusable> = g; d })
}
/// `(IUIObject)container` (C# reference conversion between the two interfaces of one object).
pub fn container_as_object(c: &Gc<dyn IUIContainer>) -> Gc<dyn IUIObject> {
    iui_object_of_any(&gc_any(c)).expect("IUIContainer is an IUIObject")
}
/// `(IUIContainer)obj`, null when it is not one.
pub fn object_as_container(o: &Gc<dyn IUIObject>) -> Option<Gc<dyn IUIContainer>> {
    iui_container_of_any(&gc_any(o))
}
/// `(IUIListObject)obj`, null when it is not one.
pub fn object_as_list_object(o: &Gc<dyn IUIObject>) -> Option<Gc<dyn IUIListObject>> {
    iui_list_object_of_any(&gc_any(o))
}

/// The `Rc<dyn Any>` behind a `Gc<dyn Interface>` whose concrete type has TypeId `tid` (one of the EZ GUI
/// IUIObject implementors), so `Gc::<T>::from_any` finds the concrete type again.
fn concrete_any<D: ?Sized>(g: &Gc<D>, tid: std::any::TypeId) -> Option<Rc<dyn Any>> {
    macro_rules! t { ($($ty:ty),*) => { $(
        if tid == std::any::TypeId::of::<$ty>() {
            let raw = Rc::into_raw(g.0.clone()) as *const core::cell::UnsafeCell<$ty>;
            // SAFETY: the object's dynamic type is $ty (checked by TypeId); same allocation.
            return Some(Gc::<$ty>(unsafe { Rc::from_raw(raw) }).into_any());
        }
    )* } }
    each_iui_object!(t);
    None
}

/// Trait objects of the EZ GUI interfaces as `Rc<dyn Any>`.
pub trait GcAny { fn gc_any_rc(&self) -> Rc<dyn Any>; }
macro_rules! gc_any_impl { ($($tr:path),*) => { $(
    impl GcAny for Gc<dyn $tr> {
        fn gc_any_rc(&self) -> Rc<dyn Any> {
            let a: &dyn Any = &**self;
            concrete_any(self, a.type_id()).expect("EZ GUI object of an unknown type")
        }
    }
)* } }
gc_any_impl!(IUIObject, IUIContainer, IUIListObject, UIPanelBaseVirtual);

pub fn gc_any<G: GcAny>(g: &G) -> Rc<dyn Any> { g.gc_any_rc() }

/// `((Component)obj).gameObject` for an EZ GUI interface reference.
pub fn obj_go<G: GcAny>(g: &G) -> Gc<GameObject> {
    let a = g.gc_any_rc();
    macro_rules! t { ($($ty:ty),*) => { $( if let Some(c) = Gc::<$ty>::from_any(&a) { return scene::Component::base(&*c).game_object(); } )* } }
    each_iui_object!(t);
    panic!("obj_go: EZ GUI object of an unknown type")
}
/// `((Component)obj).transform`.
pub fn obj_transform<G: GcAny>(g: &G) -> Gc<crate::engine::scene::Transform> { obj_go(g).transform.clone() }

/// `go.GetComponent(typeof(T))` for a class with subclasses (`T::dyn_from_slot`).
pub fn get_dyn<D: ?Sized>(go: &Gc<GameObject>, conv: fn(&CompSlot) -> Option<Gc<D>>) -> Option<Gc<D>> {
    go.comps.iter().filter(|s| !s.c.base().is_destroyed()).find_map(|s| conv(s))
}

/// `GetComponentsInChildren(type, includeInactive)` with each component's GameObject (depth first,
/// this object first).
pub fn in_children_with_go<D: ?Sized>(go: &Gc<GameObject>, include_inactive: bool, conv: &dyn Fn(&CompSlot) -> Option<Gc<D>>) -> Vec<(Gc<GameObject>, Gc<D>)> {
    fn walk<D: ?Sized>(g: &Gc<GameObject>, inc: bool, conv: &dyn Fn(&CompSlot) -> Option<Gc<D>>, out: &mut Vec<(Gc<GameObject>, Gc<D>)>) {
        if !inc && !g.active_in_hierarchy() { return; }
        for s in g.comps.iter() {
            if s.c.base().is_destroyed() { continue; }
            if let Some(d) = conv(s) { out.push((g.clone(), d)); }
        }
        let children: Vec<_> = g.transform.children.iter().map(|c| c.game_object()).collect();
        for ch in children.iter() { walk(ch, inc, conv, out); }
    }
    let mut out = Vec::new();
    walk(go, include_inactive, conv, &mut out);
    out
}
/// IUIObject components in children, with their GameObjects.
pub fn iui_objects_in_children_with_go(go: &Gc<GameObject>, include_inactive: bool) -> Vec<(Gc<GameObject>, Gc<dyn IUIObject>)> {
    ensure_ifaces();
    in_children_with_go(go, include_inactive, &|s: &CompSlot| scene::as_interface::<dyn IUIObject>(s))
}
/// Every live component slot in children (depth first, this object first) with its GameObject.
pub fn slots_in_children(go: &Gc<GameObject>, include_inactive: bool) -> Vec<(Gc<GameObject>, CompSlot)> {
    fn walk(g: &Gc<GameObject>, inc: bool, out: &mut Vec<(Gc<GameObject>, CompSlot)>) {
        if !inc && !g.active_in_hierarchy() { return; }
        for s in g.comps.iter() {
            if s.c.base().is_destroyed() { continue; }
            out.push((g.clone(), s.clone()));
        }
        let children: Vec<_> = g.transform.children.iter().map(|c| c.game_object()).collect();
        for ch in children.iter() { walk(ch, inc, out); }
    }
    let mut out = Vec::new();
    walk(go, include_inactive, &mut out);
    out
}

/// The component slot of `g` on `go` (by address).
pub fn slot_of<T: ?Sized>(go: &Gc<GameObject>, g: &Gc<T>) -> Option<CompSlot> {
    go.comps.iter().find(|s| (Rc::as_ptr(&s.any) as *const u8 as usize) == g.addr()).cloned()
}

/// `spriteRoot is AutoSpriteControlBase` / the cast.
pub fn as_auto_sprite_control_base(sr: &Gc<dyn cs::sprite_root::SpriteRootVirtual>) -> Option<Gc<dyn cs::auto_sprite_control_base::AutoSpriteControlBaseVirtual>> {
    let go = sr.sprite_root().base.game_object();
    slot_of(&go, sr).and_then(|s| cs::auto_sprite_control_base::AutoSpriteControlBase::dyn_from_slot(&s))
}

/// The object behind `a` as `IControl` (C# implicit interface conversion of `this`).
pub fn icontrol_of_any(a: &Rc<dyn Any>) -> Option<Gc<dyn cs::i_control::IControl>> {
    macro_rules! t { ($($ty:ty),*) => { $( if let Some(g) = Gc::<$ty>::from_any(a) { return Some(g); } )* } }
    t!(cs::ui_action_btn::UIActionBtn, cs::ui_btn_change_panel::UIBtnChangePanel, cs::ui_btn_load_scene::UIBtnLoadScene,
       cs::ui_btn_www::UIBtnWWW, cs::ui_button::UIButton, cs::ui_button3d::UIButton3D, cs::ui_list_button::UIListButton,
       cs::ui_list_item::UIListItem, cs::ui_list_item_container::UIListItemContainer, cs::ui_panel_tab::UIPanelTab,
       cs::ui_progress_bar::UIProgressBar, cs::ui_radio_btn::UIRadioBtn, cs::ui_radio_btn3d::UIRadioBtn3D,
       cs::ui_scroll_knob::UIScrollKnob, cs::ui_slider::UISlider, cs::ui_state_toggle_btn::UIStateToggleBtn,
       cs::ui_state_toggle_btn3d::UIStateToggleBtn3D, cs::ui_text_field::UITextField);
    None
}

/// GameObjects of `GetComponentsInChildren(typeof(Renderer), includeInactive)` (one entry per renderer).
pub fn renderer_gos_in_children(go: &Gc<GameObject>, include_inactive: bool) -> Vec<Gc<GameObject>> {
    fn conv(s: &CompSlot) -> Option<Gc<dyn scene::Component>> {
        let a = &s.any;
        if a.clone().downcast::<core::cell::UnsafeCell<crate::engine::render::MeshRenderer>>().is_ok()
            || a.clone().downcast::<core::cell::UnsafeCell<crate::engine::skinning::SkinnedMeshRenderer>>().is_ok()
            || a.clone().downcast::<core::cell::UnsafeCell<crate::engine::lines::LineRenderer>>().is_ok()
            || a.clone().downcast::<core::cell::UnsafeCell<crate::engine::particles::ParticleSystemRenderer>>().is_ok()
        { Some(s.c.clone()) } else { None }
    }
    in_children_with_go(go, include_inactive, &conv).into_iter().map(|(g, _)| g).collect()
}
/// Components of concrete type T in children, with their GameObjects.
pub fn comps_in_children_with_go<T: scene::Component>(go: &Gc<GameObject>, include_inactive: bool) -> Vec<(Gc<GameObject>, Gc<T>)> {
    in_children_with_go(go, include_inactive, &|s: &CompSlot| Gc::<T>::from_any(&s.any))
}

/// C# reference equality of two (possibly different) interface/class references to objects.
pub fn same<A: ?Sized, B: ?Sized>(a: &Option<Gc<A>>, b: &Option<Gc<B>>) -> bool {
    match (a, b) {
        (None, None) => true,
        (Some(a), Some(b)) => a.addr() == b.addr(),
        _ => false,
    }
}

/// `Object.ToString()` of a component: "name (Type)".
pub fn component_to_string(go: &Gc<GameObject>, type_name: &str) -> String {
    format!("{} ({})", go.name, type_name)
}

/// `UnityEngine.Object == null` for a component reference: null or destroyed.
pub fn comp_null<T: ?Sized + scene::Component>(c: &Option<Gc<T>>) -> bool {
    match c { None => true, Some(c) => c.base().is_destroyed() }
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

pub fn make0(v: Vec<Rc<dyn Fn()>>) -> Rc<dyn Fn()> {
    Rc::new(move || { for f in v.iter() { f(); } })
}
pub fn make1<A: Clone + 'static>(v: Vec<Rc<dyn Fn(A)>>) -> Rc<dyn Fn(A)> {
    Rc::new(move |a: A| { for f in v.iter() { f(a.clone()); } })
}
pub fn make2<A: Clone + 'static, B: Clone + 'static>(v: Vec<Rc<dyn Fn(A, B)>>) -> Rc<dyn Fn(A, B)> {
    Rc::new(move |a: A, b: B| { for f in v.iter() { f(a.clone(), b.clone()); } })
}
/// For `delegate void D(ref POINTER_INFO ptr)` (EZInputDelegate): each call sees the previous one's changes.
pub fn make_ref1<A: 'static>(v: Vec<Rc<dyn Fn(&mut A)>>) -> Rc<dyn Fn(&mut A)> {
    Rc::new(move |a: &mut A| { for f in v.iter() { f(a); } })
}

// ---------------------------------------------------------------- input

/// Unity `TouchPhase`.
#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub enum TouchPhase { Began, Moved, Stationary, Ended, Canceled }

/// Unity `Touch` (the fields UIManager reads).
#[derive(Clone, Copy, Debug)]
pub struct TouchInfo {
    pub finger_id: i32,
    pub phase: TouchPhase,
    pub position: Vec3,
    pub delta_position: Vec3,
}

/// `Input.touchCount` (engine/input.rs: the GamePad touchscreen / PC mouse is finger 0).
pub fn touch_count() -> i32 { crate::engine::input::touch_count() }

/// `Input.GetTouch(i)` (engine/input.rs); positions in screen pixels (y up).
pub fn get_touch(i: i32) -> TouchInfo {
    use crate::engine::input::TouchPhase as P;
    let t = crate::engine::input::get_touch(i);
    TouchInfo {
        finger_id: t.finger_id,
        phase: match t.phase { P::Began => TouchPhase::Began, P::Moved => TouchPhase::Moved, P::Stationary => TouchPhase::Stationary, P::Ended => TouchPhase::Ended, P::Canceled => TouchPhase::Canceled },
        position: Vec3::new(t.position.x, t.position.y, 0.0),
        delta_position: Vec3::new(t.delta_position.x, t.delta_position.y, 0.0),
    }
}

/// `Input.mousePosition`.
pub fn mouse_position() -> Vec3 {
    let p = crate::engine::input::mouse_position();
    Vec3::new(p.x, p.y, 0.0)
}

/// `Input.GetAxis("Mouse ScrollWheel")` (engine/input.rs: the host's wheel x the Input Manager's 0.1).
pub fn mouse_scroll_wheel() -> f32 { crate::engine::input::get_axis("Mouse ScrollWheel") }

/// `Input.GetButton(name)` (engine/input.rs: BTB1's Input Manager buttons; "Fire1" = left ctrl / mouse 0).
pub fn get_button(axis: &str) -> bool { crate::engine::input::get_button(axis) }

/// `Input.inputString` (engine/input.rs: the host keyboard's typed characters this frame).
pub fn input_string() -> String { crate::engine::input::input_string() }

/// `Input.GetKeyDown(KeyCode.Delete)`.
pub fn get_key_down_delete() -> bool { crate::engine::input::get_key_down(crate::engine::input::key_code::DELETE) }

/// `SystemInfo.deviceModel` (engine/application.rs SystemInfo; never "iPad").
pub fn device_model() -> String { crate::engine::application::SystemInfo::device_model() }


// ---------------------------------------------------------------- misc

/// Unity `Vector3 == Vector3` (approximate: squared distance below 1e-10).
pub fn v3_eq(a: Vec3, b: Vec3) -> bool { (a - b).length_squared() < 9.99999944E-11 }

/// `Mathf.Clamp(int)`.
pub fn clamp_i(v: i32, min: i32, max: i32) -> i32 { if v < min { min } else if v > max { max } else { v } }

/// `Physics.Raycast(ray, out hit, depth, mask)`.
pub fn raycast(ray: &uc::Ray, depth: f32, mask: i32) -> Option<crate::engine::physics::RaycastHit> {
    crate::engine::physics::raycast(ray.origin, ray.direction, depth, mask, crate::engine::physics::QueryTriggerInteraction::UseGlobal)
}
/// `Physics.RaycastAll(ray, depth, mask)`.
pub fn raycast_all(ray: &uc::Ray, depth: f32, mask: i32) -> Vec<crate::engine::physics::RaycastHit> {
    crate::engine::physics::raycast_all(ray.origin, ray.direction, depth, mask, crate::engine::physics::QueryTriggerInteraction::UseGlobal)
}
/// `camera.ScreenPointToRay(p)`.
pub fn screen_point_to_ray(c: &Gc<crate::engine::render::Camera>, p: Vec3) -> uc::Ray {
    let (o, d) = c.screen_point_to_ray(p);
    uc::Ray::new(o, d)
}

/// `string.Equals(a, b, StringComparison.CurrentCultureIgnoreCase)`.
pub fn eq_ignore_case(a: &str, b: &str) -> bool { a.to_lowercase() == b.to_lowercase() }

/// `GameObject.GetHashCode()` (the instance id in Unity).
pub fn go_hash(go: &Gc<GameObject>) -> i32 { go.get_instance_id() }

/// `Transform.parent = p` (keeps the world position, like Unity).
pub fn set_parent(t: &Gc<crate::engine::scene::Transform>, p: Option<&Gc<crate::engine::scene::Transform>>) {
    scene::set_parent(t, p, true);
}

// ---------------------------------------------------------------- base-class bodies
// C# `base.X()` calls whose base body lives in another porter's file as a trait default method (not
// callable once the subclass overrides it). Each is the line-by-line port of that base body.
// PORT: the owners (ControlBase/AutoSpriteControlBase: p4, SpriteRoot/SpriteBase/AutoSpriteBase: p5,
// UIButton: p6, UIRadioBtn: p8) should expose these as generic `<Class>::<method>_base` functions; the
// merge can then point these wrappers at them.

pub mod base {
    use super::*;
    use cs::control_base::ControlBaseVirtual;
    use cs::sprite_text::SpriteText;
    use cs::ui_manager::UIManager;

    /// `ControlBase.Text { set; }`.
    pub fn control_base_set_text<T: ControlBaseVirtual + ?Sized>(this: &Gc<T>, value: String) {
        let s = this.m().control_base_mut();
        s.text = value;
        if comp_null(&s.sprite_text) {
            if s.text == "" {
                return;
            }
            if UIManager::instance().is_none() {
                crate::warn!("{}", "Warning: No UIManager exists in the scene. A UIManager with a default font is required to automatically add text to a control.");
                return;
            }
            if UIManager::instance().unwrap().default_font.is_none() {
                crate::warn!("{}", "Warning: No default font defined.  A UIManager object with a default font is required to automatically add text to a control.");
                return;
            }
            let game_object = GameObject::new("New Game Object");
            game_object.m().layer = s.base.game_object().layer;
            set_parent(&game_object.transform, Some(&s.base.transform()));
            game_object.transform.m().local_position = Vec3::ZERO;
            game_object.transform.m().local_rotation = crate::engine::Quat::IDENTITY;
            game_object.m().name = "control_text".to_string();
            let mesh_renderer = scene::add_component(&game_object, crate::engine::render::MeshRenderer::empty());
            mesh_renderer.m().materials = UIManager::instance().unwrap().default_font_material.clone().into_iter().collect();
            let sprite_text = scene::add_component(&game_object, SpriteText::default());
            sprite_text.m().font = UIManager::instance().unwrap().default_font.clone();
            sprite_text.m().offset_z = s.text_offset_z;
            sprite_text.set_parent(icontrol_of_any(&this.clone().into_any_rc()));
            sprite_text.m().anchor = s.default_text_anchor;
            sprite_text.m().alignment = s.default_text_alignment;
            sprite_text.m().pixel_perfect = true;
            sprite_text.start();
            s.sprite_text = Some(sprite_text);
        }
        let st = s.sprite_text.clone().unwrap();
        st.set_text(s.text.clone());
        s.text = st.text();
        if s.include_text_in_auto_collider {
            this.clone().update_collider();
        }
    }
}

// ---------------------------------------------------------------- snapshot of p6 base-body helpers
// PORT: verbatim snapshot of p6's compat_p6.rs (taken 2026-12-10 01:39) so UIListItem/UIPanelTab can forward
// their inherited UIButton/AutoSpriteControlBase/AutoSpriteBase/SpriteBase/SpriteRoot bodies the same way p6's
// buttons do. At merge: delete this module and use crate::btb2::compat_p6 instead.
#[allow(dead_code, unused_imports, unused_variables, unused_mut)]
pub mod c6 {
    // p6 (EZGUI buttons and panels) helpers.
    //
    // Rust trait methods cannot call the trait default they override, so a C# `base.X()` from an override
    // (UIButton.Start -> AutoSpriteControlBase.Start -> SpriteBase.Start -> SpriteRoot.Start, ...) cannot reach
    // the default bodies in sprite_root.rs / sprite_base.rs / auto_sprite_base.rs / auto_sprite_control_base.rs /
    // control_base.rs / ui_panel_base.rs. The functions below are line-by-line copies of those base bodies,
    // generic over the concrete (sized) class so they can coerce `this` to `Gc<dyn ...>`.
    // Every copy is marked `// PORT: copy of <Class>.<Method>`; at merge they should be replaced with shared
    // functions exported by the owners (p4: AutoSpriteBase/AutoSpriteControlBase/ControlBase, p5: SpriteRoot/
    // SpriteBase, p7: UIPanelBase/UIListItem).
    //
    // The UIButton-level bodies (shared by UIButton, UIActionBtn, UIBtnChangePanel, UIBtnLoadScene, UIBtnWWW,
    // UIListButton and p7's UIListItem) are here too (`btn_*`), so each class forwards to one copy.

    use std::rc::Rc;

    use crate::btb2::unity_compat as uc;
    use crate::btb2::assembly_c_sharp::auto_sprite_base::{AutoSpriteBase, AutoSpriteBaseVirtual};
    use crate::btb2::assembly_c_sharp::auto_sprite_control_base::{AutoSpriteControlBase, AutoSpriteControlBaseVirtual};
    use crate::btb2::assembly_c_sharp::asset_loader_delegate::AssetLoaderDelegate;
    use crate::btb2::assembly_c_sharp::control_base::{ControlBase, ControlBaseVirtual};
    use crate::btb2::assembly_c_sharp::control_copy_flags::ControlCopyFlags;
    use crate::btb2::assembly_c_sharp::ez_animation::EZAnimation_EASING_TYPE;
    use crate::btb2::assembly_c_sharp::ez_animator::EZAnimator;
    use crate::btb2::assembly_c_sharp::ez_drag_drop_helper::EZDragDropHelper;
    use crate::btb2::assembly_c_sharp::ez_screen_placement::EZScreenPlacement;
    use crate::btb2::assembly_c_sharp::ez_transition::EZTransition;
    use crate::btb2::assembly_c_sharp::ez_transition_list::EZTransitionList;
    use crate::btb2::assembly_c_sharp::i_control::IControl;
    use crate::btb2::assembly_c_sharp::i_sprite_mesh::ISpriteMesh;
    use crate::btb2::assembly_c_sharp::iui_container::IUIContainer;
    use crate::btb2::assembly_c_sharp::iui_object::IUIObject;
    use crate::btb2::assembly_c_sharp::path_from_guid_delegate::PathFromGUIDDelegate;
    use crate::btb2::assembly_c_sharp::pointer_info::{POINTER_INFO, POINTER_INFO_INPUT_EVENT, POINTER_INFO_POINTER_TYPE};
    use crate::btb2::assembly_c_sharp::rect3d::Rect3D;
    use crate::btb2::assembly_c_sharp::sprite_animation_pump::SpriteAnimationPump;
    use crate::btb2::assembly_c_sharp::sprite_base::{SpriteBase, SpriteBaseVirtual};
    use crate::btb2::assembly_c_sharp::sprite_mesh::SpriteMesh;
    use crate::btb2::assembly_c_sharp::sprite_mesh_managed::SpriteMesh_Managed;
    use crate::btb2::assembly_c_sharp::sprite_root::{SpriteRoot, SpriteRootVirtual, SpriteRoot_ANCHOR_METHOD};
    use crate::btb2::assembly_c_sharp::sprite_text::SpriteText;
    use crate::btb2::assembly_c_sharp::ui_button::{UIButton, UIButtonVirtual, UIButton_CONTROL_STATE};
    use crate::btb2::assembly_c_sharp::ui_manager::UIManager;
    use crate::btb2::assembly_c_sharp::ui_panel_base::{UIPanelBase, UIPanelBaseVirtual};
    use crate::btb2::assembly_c_sharp::ui_panel_manager::UIPanelManager_SHOW_MODE;
    use crate::btb2::assembly_c_sharp::ui_state_toggle_btn::UIStateToggleBtn;
    use crate::btb2::assembly_c_sharp::ui_state_toggle_btn3d::UIStateToggleBtn3D;
    use crate::btb2::assembly_c_sharp::uv_animation::{UVAnimation, UVAnimationVirtual, UVAnimation_ANIM_END_ACTION};
    use crate::btb2::assembly_c_sharp::hud::HUD;
    use crate::engine::application;
    use crate::engine::assets;
    use crate::engine::builtin::MeshFilter;
    use crate::engine::coroutine;
    use crate::engine::physics::{Collider, ColliderShape};
    use crate::engine::render::{Camera, MeshRenderer, Texture};
    use crate::engine::scene::{self, Base, CompSlot, Component, GameObject};
    use crate::engine::{Gc, Quat, Vec2, Vec3, Vec4};

    // ------------------------------------------------------------------ small Unity helpers

    /// `Mathf.Clamp01`.
    pub fn clamp01(v: f32) -> f32 { if v < 0.0 { 0.0 } else if v > 1.0 { 1.0 } else { v } }

    /// `ControlCopyFlags` test `(flags & f) == f`.
    pub fn has_flag(flags: ControlCopyFlags, f: ControlCopyFlags) -> bool { (flags as i32 & f as i32) == f as i32 }

    /// `component.collider` (GetComponent<Collider>()).
    pub fn collider_of(base: &Base) -> Option<Gc<Collider>> { base.game_object().get_component::<Collider>() }

    /// `new Plane(inNormal, inPoint)`.
    pub fn plane_new(in_normal: Vec3, in_point: Vec3) -> uc::Plane {
        let n = in_normal.normalize_or_zero();
        uc::Plane { normal: n, distance: -n.dot(in_point) }
    }

    /// `plane.GetDistanceToPoint(p)`.
    pub fn plane_distance_to_point(p: &uc::Plane, pt: Vec3) -> f32 { p.normal.dot(pt) + p.distance }

    /// `plane.Raycast(ray, out enter)`.
    pub fn plane_raycast(p: &uc::Plane, ray: &uc::Ray, enter: &mut f32) -> bool {
        let vdot = ray.direction.dot(p.normal);
        let ndot = -ray.origin.dot(p.normal) - p.distance;
        if vdot.abs() < 1e-6 {
            *enter = 0.0;
            return false;
        }
        *enter = ndot / vdot;
        *enter > 0.0
    }

    /// `collider.Raycast(ray, out hit, maxDistance)` (hit discarded).
    pub fn collider_raycast(c: &Gc<Collider>, ray: &uc::Ray, max_distance: f32) -> bool {
        c.raycast(ray.origin, ray.direction, max_distance).is_some()
    }

    /// The component slot of the object at `addr` on `go` (to re-type a `Gc<dyn X>` with `<Class>::dyn_from_slot`).
    pub fn slot_of(go: &Gc<GameObject>, addr: usize) -> Option<CompSlot> {
        go.comps.iter().find(|s| s.c.addr() == addr).cloned()
    }

    /// `s is SpriteBase` -> the same object as `Gc<dyn SpriteBaseVirtual>`.
    pub fn as_sprite_base(s: &Gc<dyn SpriteRootVirtual>) -> Option<Gc<dyn SpriteBaseVirtual>> {
        let go = s.sprite_root().base.game_object.upgrade()?;
        slot_of(&go, s.addr()).and_then(|sl| SpriteBase::dyn_from_slot(&sl))
    }
    /// `s is AutoSpriteBase`.
    pub fn as_auto_sprite_base(s: &Gc<dyn SpriteRootVirtual>) -> Option<Gc<dyn AutoSpriteBaseVirtual>> {
        let go = s.sprite_root().base.game_object.upgrade()?;
        slot_of(&go, s.addr()).and_then(|sl| AutoSpriteBase::dyn_from_slot(&sl))
    }
    /// `s is AutoSpriteControlBase`.
    pub fn as_ascb(s: &Gc<dyn SpriteRootVirtual>) -> Option<Gc<dyn AutoSpriteControlBaseVirtual>> {
        let go = s.sprite_root().base.game_object.upgrade()?;
        slot_of(&go, s.addr()).and_then(|sl| AutoSpriteControlBase::dyn_from_slot(&sl))
    }
    /// `s is UIButton`.
    pub fn as_ui_button(s: &Gc<dyn SpriteRootVirtual>) -> Option<Gc<dyn UIButtonVirtual>> {
        let go = s.sprite_root().base.game_object.upgrade()?;
        slot_of(&go, s.addr()).and_then(|sl| UIButton::dyn_from_slot(&sl))
    }
    /// `(T)c` for an IControl reference: the same allocation viewed as the concrete class, if it is one.
    pub fn icontrol_downcast<T: std::any::Any>(c: &Gc<dyn IControl>) -> Option<Gc<T>> {
        let r: &dyn IControl = &**c;
        let a: &dyn std::any::Any = r;
        if a.is::<T>() {
            unsafe {
                let p = Rc::as_ptr(&c.0) as *const core::cell::UnsafeCell<T>;
                Rc::increment_strong_count(p);
                Some(Gc(Rc::from_raw(p)))
            }
        } else {
            None
        }
    }

    /// `(T)container` for an IUIContainer reference (e.g. `(UIPanelManager)loadingPanel.Container`).
    pub fn container_downcast<T: std::any::Any>(c: &Gc<dyn IUIContainer>) -> Option<Gc<T>> {
        let r: &dyn IUIContainer = &**c;
        let a: &dyn std::any::Any = r;
        if a.is::<T>() {
            unsafe {
                let p = Rc::as_ptr(&c.0) as *const core::cell::UnsafeCell<T>;
                Rc::increment_strong_count(p);
                Some(Gc(Rc::from_raw(p)))
            }
        } else {
            None
        }
    }

    /// `(SpriteMesh)m_spriteMesh` when the sprite mesh is the unmanaged SpriteMesh.
    pub fn as_sprite_mesh(m: &Option<Gc<dyn ISpriteMesh>>) -> Option<Gc<SpriteMesh>> {
        let m = m.as_ref()?;
        let r: &dyn ISpriteMesh = &**m;
        let a: &dyn std::any::Any = r;
        if a.is::<SpriteMesh>() {
            // Same allocation, viewed as the concrete type (the Rc holds an UnsafeCell<SpriteMesh>).
            unsafe {
                let p = Rc::as_ptr(&m.0) as *const core::cell::UnsafeCell<SpriteMesh>;
                Rc::increment_strong_count(p);
                Some(Gc(Rc::from_raw(p)))
            }
        } else {
            None
        }
    }

    /// `Vector2[] uvs = m_spriteMesh.uvs2; uvs[i] = ...` : C# mutates the mesh's own array in place; the
    /// ISpriteMesh getters return copies here, so write through the concrete mesh.
    pub fn sprite_mesh_uvs2_mut(m: &Option<Gc<dyn ISpriteMesh>>, f: impl FnOnce(&mut Vec<Vec2>)) {
        let Some(m) = m.as_ref() else { return };
        let r: &mut dyn ISpriteMesh = m.m();
        let a: &mut dyn std::any::Any = r;
        if let Some(sm) = a.downcast_mut::<SpriteMesh>() {
            f(&mut sm.m_uvs2);
            return;
        }
        let r: &mut dyn ISpriteMesh = m.m();
        let a: &mut dyn std::any::Any = r;
        if let Some(sm) = a.downcast_mut::<SpriteMesh_Managed>() {
            f(&mut sm.m_uvs2);
        }
    }

    /// Adds a collider of the same kind as `like` with Unity's AddComponent defaults.
    fn add_collider_like(go: &Gc<GameObject>, like: &Gc<Collider>) -> Gc<Collider> {
        let c = match like.shape {
            ColliderShape::Box { .. } => Collider::new_box(Vec3::ZERO, Vec3::ONE),
            ColliderShape::Sphere { .. } => Collider::new_sphere(Vec3::ZERO, 0.5),
            ColliderShape::Capsule { .. } => Collider::new_capsule(Vec3::ZERO, 0.5, 2.0, 1),
            ColliderShape::Mesh => {
                let mut c = Collider::new_box(Vec3::ZERO, Vec3::ONE);
                c.shape = ColliderShape::Mesh;
                c.mesh = go.get_component::<MeshFilter>().and_then(|f| f.mesh.clone());
                c
            }
        };
        scene::add_component(go, c)
    }

    fn same_collider_type(a: &Gc<Collider>, b: &Gc<Collider>) -> bool {
        core::mem::discriminant(&a.shape) == core::mem::discriminant(&b.shape)
    }

    // ------------------------------------------------------------------ MonoBehaviour.Invoke

    /// `MonoBehaviour.Invoke(methodName, delay)` on a scene-assigned script: the same engine call as
    /// compat_p6::invoke (methods registered in btb1/messages.rs).
    pub fn invoke(slot: &CompSlot, method: &str, delay: f32) { crate::engine::messages::invoke(slot.c.base(), method, delay); }

    /// `Invoke("Name", delay)` with the named method passed as `f` (compat_p6::invoke_after).
    pub fn invoke_after(base: &Base, delay: f32, f: impl FnOnce() + 'static) { crate::engine::messages::invoke_fn_once(base, "", delay, f); }

    // ------------------------------------------------------------------ SpriteRoot base bodies

    fn sr<T: SpriteRootVirtual + ?Sized>(t: &Gc<T>) -> &'static mut SpriteRoot {
        // The Gc keeps the object alive while the caller uses the reference (same contract as Gc::m).
        unsafe { &mut *(t.m().sprite_root_mut() as *mut SpriteRoot) }
    }

    // PORT: copy of SpriteRoot.RenderCamera.set; Rust cannot call a trait default from an override; replace with p5's shared fn at merge
    pub fn sr_set_render_camera<T: SpriteRootVirtual>(this: &Gc<T>, value: Option<Gc<Camera>>) {
        sr(this).render_camera = value.clone();
        SpriteRootVirtual::set_camera_1(this.clone(), value);
    }

    // PORT: copy of SpriteRoot.ClippingRect.set (see sr_set_render_camera)
    pub fn sr_set_clipping_rect<T: SpriteRootVirtual>(this: &Gc<T>, value: Rect3D) {
        let s = sr(this);
        if !s.ignore_clipping {
            s.clipping_rect = value;
            s.local_clip_rect = Rect3D::mult_fast_1(s.clipping_rect.clone(), s.base.transform().world_to_local()).get_rect();
            s.clipped = true;
            SpriteRoot::calc_size(this);
            SpriteRootVirtual::update_u_vs(this.clone());
        }
    }

    // PORT: copy of SpriteRoot.Clipped.set (see sr_set_render_camera)
    pub fn sr_set_clipped<T: SpriteRootVirtual>(this: &Gc<T>, value: bool) {
        let s = sr(this);
        if !s.ignore_clipping {
            if value && !s.clipped {
                s.clipped = true;
                SpriteRoot::calc_size(this);
            } else if s.clipped {
                SpriteRootVirtual::unclip(this.clone());
            }
        }
    }

    // PORT: copy of SpriteRoot.Awake (see sr_set_render_camera)
    pub fn sr_awake<T: SpriteRootVirtual>(this: &Gc<T>) {
        let s = sr(this);
        s.screen_size.x = 0.0;
        s.screen_size.y = 0.0;
        let go = s.base.game_object();
        if go.name.ends_with("(Clone)") {
            s.is_clone = true;
        }
        if !s.managed {
            let mesh_filter = go.get_component::<MeshFilter>();
            if let Some(mesh_filter) = mesh_filter {
                s.old_mesh = mesh_filter.mesh.clone();
                mesh_filter.m().mesh = None;
            }
            SpriteRoot::add_mesh(this);
        } else if let Some(manager) = s.manager.clone() {
            manager.add_sprite_1(Some(this.clone() as Gc<dyn SpriteRootVirtual>));
        } else {
            crate::error!("Managed sprite \"{}\" has not been assigned to a SpriteManager!", go.name);
        }
    }

    // PORT: copy of SpriteRoot.Start (see sr_set_render_camera)
    pub fn sr_start<T: SpriteRootVirtual>(this: &Gc<T>) {
        let s = sr(this);
        s.m_started = true;
        if !s.managed {
            if application::is_playing() {
                if !s.is_clone {
                    // PORT: UnityEngine.Object.Destroy(oldMesh): meshes are reference counted; dropping the last reference frees it
                }
                s.old_mesh = None;
            }
        } else if s.m_sprite_mesh.is_some() {
            SpriteRootVirtual::init(this.clone());
        }
        if s.persistent {
            assets::dont_destroy_on_load(&s.base.game_object());
            if let Some(sm) = as_sprite_mesh(&s.m_sprite_mesh) {
                sm.set_persistent();
            }
        }
        if s.m_sprite_mesh.is_none() && !s.managed {
            SpriteRoot::add_mesh(this);
        }
        SpriteRoot::calc_size_units_per_uv(this);
        if let Some(m) = s.m_sprite_mesh.clone() {
            if let Some(tex) = m.texture() {
                SpriteRoot::set_pixel_to_uv_1(this, Some(tex));
            }
        }
        if s.render_camera.is_none() {
            s.render_camera = Camera::main();
        }
        SpriteRootVirtual::set_camera_1(this.clone(), s.render_camera.clone());
        if s.clipped {
            SpriteRootVirtual::update_u_vs(this.clone());
        }
        if s.hide_at_start {
            SpriteRootVirtual::hide(this.clone(), true);
        }
    }

    // PORT: copy of SpriteRoot.Init (see sr_set_render_camera)
    pub fn sr_init<T: SpriteRootVirtual>(this: &Gc<T>) {
        let s = sr(this);
        s.screen_placer = s.base.game_object().get_component::<EZScreenPlacement>();
        if let Some(sp) = s.screen_placer.clone() {
            sp.set_camera_1(s.render_camera.clone());
        }
        if let Some(m) = s.m_sprite_mesh.clone() {
            if s.persistent && !s.managed {
                // PORT: DontDestroyOnLoad(((SpriteMesh)m_spriteMesh).mesh): meshes are not scene objects here
            }
            if let Some(tex) = m.clone().texture() {
                SpriteRoot::set_pixel_to_uv_1(this, Some(tex));
            }
            m.init();
        }
        if !application::is_playing() {
            SpriteRoot::calc_size_units_per_uv(this);
        }
    }

    // PORT: copy of SpriteRoot.Clear (see sr_set_render_camera)
    pub fn sr_clear<T: SpriteRootVirtual>(this: &Gc<T>) {
        sr(this).billboarded = false;
        SpriteRootVirtual::set_color(this.clone(), Vec4::ONE);
        sr(this).offset = Vec3::ZERO;
    }

    // PORT: copy of SpriteRoot.Copy (see sr_set_render_camera)
    pub fn sr_copy<T: SpriteRootVirtual>(this: &Gc<T>, s: Option<Gc<dyn SpriteRootVirtual>>) {
        let Some(s) = s else { return };
        let me = sr(this);
        let o = s.sprite_root();
        if !me.managed {
            let s_mesh = SpriteRoot::sprite_mesh(&s);
            if let (Some(sm), Some(s_mesh)) = (as_sprite_mesh(&me.m_sprite_mesh), s_mesh) {
                sm.set_material(s_mesh.material());
            } else if !o.managed {
                let mr = me.base.game_object().get_component::<MeshRenderer>();
                let smr = o.base.game_object().get_component::<MeshRenderer>();
                if let (Some(mr), Some(smr)) = (mr, smr) {
                    mr.m().set_shared_material(smr.shared_material());
                }
            }
        }
        me.draw_layer = o.draw_layer;
        if o.render_camera.is_some() {
            SpriteRootVirtual::set_camera_1(this.clone(), o.render_camera.clone());
        }
        if me.render_camera.is_none() {
            me.render_camera = Camera::main();
        }
        if let Some(m) = me.m_sprite_mesh.clone() {
            if let Some(tex) = m.clone().texture() {
                SpriteRoot::set_pixel_to_uv_1(this, Some(tex));
            } else if !me.managed {
                if let Some(sm) = as_sprite_mesh(&me.m_sprite_mesh) {
                    let mat = me.base.game_object().get_component::<MeshRenderer>().and_then(|r| r.shared_material());
                    sm.set_material(mat);
                }
                SpriteRoot::set_pixel_to_uv_1(this, m.texture());
            }
        }
        me.plane = o.plane;
        me.winding = o.winding;
        me.offset = o.offset;
        me.anchor = o.anchor;
        me.bleed_compensation = o.bleed_compensation;
        me.auto_resize = o.auto_resize;
        me.pixel_perfect = o.pixel_perfect;
        me.ignore_clipping = o.ignore_clipping;
        me.uv_rect = o.uv_rect;
        me.scale_factor = o.scale_factor;
        me.top_left_offset = o.top_left_offset;
        me.bottom_right_offset = o.bottom_right_offset;
        me.width = o.width;
        me.height = o.height;
        SpriteRootVirtual::set_color(this.clone(), o.color);
    }

    // PORT: copy of SpriteRoot.InitUVs (see sr_set_render_camera)
    pub fn sr_init_u_vs<T: SpriteRootVirtual>(this: &Gc<T>) {
        let s = sr(this);
        s.uv_rect = s.frame_info.uvs;
    }

    // PORT: copy of SpriteRoot.Delete (see sr_set_render_camera)
    pub fn sr_delete<T: SpriteRootVirtual>(this: &Gc<T>) {
        let s = sr(this);
        s.deleted = true;
        if !s.managed && application::is_playing() {
            if let Some(sm) = as_sprite_mesh(&SpriteRoot::sprite_mesh(this)) {
                // UnityEngine.Object.Destroy(mesh): dropping the reference frees it
                sm.set_mesh(None);
            }
        }
    }

    // PORT: copy of SpriteRoot.OnEnable (see sr_set_render_camera)
    pub fn sr_on_enable<T: SpriteRootVirtual>(this: &Gc<T>) {
        let s = sr(this);
        if s.managed && s.manager.is_some() && s.m_started {
            let sprite_frame = s.frame_info.clone();
            s.manager.clone().unwrap().add_sprite_1(Some(this.clone() as Gc<dyn SpriteRootVirtual>));
            s.frame_info = sprite_frame;
            s.uv_rect = s.frame_info.uvs;
            SpriteRoot::set_bleed_compensation(this);
        } else if let Some(m) = s.saved_manager.clone() {
            m.add_sprite_1(Some(this.clone() as Gc<dyn SpriteRootVirtual>));
        }
    }

    // PORT: copy of SpriteRoot.OnDisable (see sr_set_render_camera)
    pub fn sr_on_disable<T: SpriteRootVirtual>(this: &Gc<T>) {
        let s = sr(this);
        if s.managed {
            if let Some(manager) = s.manager.clone() {
                s.saved_manager = Some(manager.clone());
                manager.remove_sprite(Some(this.clone() as Gc<dyn SpriteRootVirtual>));
            }
        }
    }

    // PORT: copy of SpriteRoot.TruncateRight (see sr_set_render_camera)
    pub fn sr_truncate_right<T: SpriteRootVirtual>(this: &Gc<T>, pct: f32) {
        let s = sr(this);
        s.tl_truncate.x = 1.0;
        s.br_truncate.x = clamp01(pct);
        if s.br_truncate.x < 1.0 || s.tl_truncate.y < 1.0 || s.br_truncate.y < 1.0 {
            s.truncated = true;
            SpriteRootVirtual::update_u_vs(this.clone());
            SpriteRoot::calc_size(this);
        } else {
            SpriteRootVirtual::untruncate(this.clone());
        }
    }

    // PORT: copy of SpriteRoot.TruncateLeft (see sr_set_render_camera)
    pub fn sr_truncate_left<T: SpriteRootVirtual>(this: &Gc<T>, pct: f32) {
        let s = sr(this);
        s.tl_truncate.x = clamp01(pct);
        s.br_truncate.x = 1.0;
        if s.tl_truncate.x < 1.0 || s.tl_truncate.y < 1.0 || s.br_truncate.y < 1.0 {
            s.truncated = true;
            SpriteRootVirtual::update_u_vs(this.clone());
            SpriteRoot::calc_size(this);
        } else {
            SpriteRootVirtual::untruncate(this.clone());
        }
    }

    // PORT: copy of SpriteRoot.TruncateTop (see sr_set_render_camera)
    pub fn sr_truncate_top<T: SpriteRootVirtual>(this: &Gc<T>, pct: f32) {
        let s = sr(this);
        s.tl_truncate.y = clamp01(pct);
        s.br_truncate.y = 1.0;
        if s.tl_truncate.y < 1.0 || s.tl_truncate.x < 1.0 || s.br_truncate.x < 1.0 {
            s.truncated = true;
            SpriteRootVirtual::update_u_vs(this.clone());
            SpriteRoot::calc_size(this);
        } else {
            SpriteRootVirtual::untruncate(this.clone());
        }
    }

    // PORT: copy of SpriteRoot.TruncateBottom (see sr_set_render_camera)
    pub fn sr_truncate_bottom<T: SpriteRootVirtual>(this: &Gc<T>, pct: f32) {
        let s = sr(this);
        s.tl_truncate.y = 1.0;
        s.br_truncate.y = clamp01(pct);
        if s.br_truncate.y < 1.0 || s.tl_truncate.x < 1.0 || s.br_truncate.x < 1.0 {
            s.truncated = true;
            SpriteRootVirtual::update_u_vs(this.clone());
            SpriteRoot::calc_size(this);
        } else {
            SpriteRootVirtual::untruncate(this.clone());
        }
    }

    // PORT: copy of SpriteRoot.Untruncate (see sr_set_render_camera)
    pub fn sr_untruncate<T: SpriteRootVirtual>(this: &Gc<T>) {
        let s = sr(this);
        s.tl_truncate.x = 1.0;
        s.tl_truncate.y = 1.0;
        s.br_truncate.x = 1.0;
        s.br_truncate.y = 1.0;
        s.truncated = false;
        s.uv_rect = s.frame_info.uvs;
        SpriteRoot::set_bleed_compensation(this);
        SpriteRoot::calc_size(this);
    }

    // PORT: copy of SpriteRoot.Unclip (see sr_set_render_camera)
    pub fn sr_unclip<T: SpriteRootVirtual>(this: &Gc<T>) {
        let s = sr(this);
        if !s.ignore_clipping {
            s.left_clip_pct = 1.0;
            s.right_clip_pct = 1.0;
            s.top_clip_pct = 1.0;
            s.bottom_clip_pct = 1.0;
            s.clipped = false;
            s.uv_rect = s.frame_info.uvs;
            SpriteRoot::set_bleed_compensation(this);
            SpriteRoot::calc_size(this);
        }
    }

    // PORT: copy of SpriteRoot.SetCamera(Camera) (see sr_set_render_camera)
    pub fn sr_set_camera_1<T: SpriteRootVirtual>(this: &Gc<T>, c: Option<Gc<Camera>>) {
        let s = sr(this);
        let Some(c) = c else { return };
        if !s.m_started {
            return;
        }
        let ct = c.base.transform();
        let plane = plane_new(ct.forward(), ct.position());
        if !application::is_playing() {
            s.screen_size.x = c.pixel_width() as f32;
            s.screen_size.y = c.pixel_height() as f32;
            if s.screen_size.x != 0.0 {
                s.render_camera = Some(c.clone());
                if let Some(sp) = s.screen_placer.clone() {
                    sp.set_camera_1(s.render_camera.clone());
                }
                let distance_to_point = plane_distance_to_point(&plane, s.base.transform().position());
                s.world_units_per_screen_pixel = c.screen_to_world_point(Vec3::new(0.0, 1.0, distance_to_point)).distance(c.screen_to_world_point(Vec3::new(0.0, 0.0, distance_to_point)));
                if !s.hide_at_start {
                    SpriteRoot::calc_size(this);
                }
            }
        } else {
            s.render_camera = Some(c.clone());
            s.screen_size.x = c.pixel_width() as f32;
            s.screen_size.y = c.pixel_height() as f32;
            if let Some(sp) = s.screen_placer.clone() {
                sp.set_camera_1(s.render_camera.clone());
            }
            let distance_to_point = plane_distance_to_point(&plane, s.base.transform().position());
            s.world_units_per_screen_pixel = c.screen_to_world_point(Vec3::new(0.0, 1.0, distance_to_point)).distance(c.screen_to_world_point(Vec3::new(0.0, 0.0, distance_to_point)));
            SpriteRoot::calc_size(this);
        }
    }

    // PORT: copy of SpriteRoot.Hide (see sr_set_render_camera)
    pub fn sr_hide<T: SpriteRootVirtual>(this: &Gc<T>, tf: bool) {
        let s = sr(this);
        if let Some(m) = s.m_sprite_mesh.clone() {
            m.hide(tf);
        }
        s.m_hidden = tf;
    }

    // ------------------------------------------------------------------ SpriteBase base bodies

    fn sb<T: SpriteBaseVirtual + ?Sized>(t: &Gc<T>) -> &'static mut SpriteBase {
        unsafe { &mut *(t.m().sprite_base_mut() as *mut SpriteBase) }
    }

    // PORT: copy of SpriteBase.Awake (base.Awake() only) (see sr_set_render_camera)
    pub fn sb_awake<T: SpriteBaseVirtual>(this: &Gc<T>) {
        sr_awake(this);
    }

    // PORT: copy of SpriteBase.Start (see sr_set_render_camera)
    pub fn sb_start<T: SpriteBaseVirtual>(this: &Gc<T>) {
        sr_start(this);
        if let Some(m) = sr(this).m_sprite_mesh.clone() {
            m.set_use_uv2(sb(this).crossfade_frames);
        }
    }

    // PORT: copy of SpriteBase.Clear (see sr_set_render_camera)
    pub fn sb_clear<T: SpriteBaseVirtual>(this: &Gc<T>) {
        sr_clear(this);
        sb(this).anim_complete_delegate = None;
    }

    // PORT: copy of SpriteBase.Delete (see sr_set_render_camera)
    pub fn sb_delete<T: SpriteBaseVirtual>(this: &Gc<T>) {
        // BTB2 SpriteBase.Delete: if (animating) { RemoveFromAnimatedList(); animating = true; } base.Delete();
        if sb(this).animating {
            SpriteBaseVirtual::remove_from_animated_list(this.clone());
            sb(this).animating = true;
        }
        sr_delete(this);
    }

    // PORT: copy of SpriteBase.OnDisable (see sr_set_render_camera)
    pub fn sb_on_disable<T: SpriteBaseVirtual>(this: &Gc<T>) {
        sr_on_disable(this);
        if sb(this).animating {
            SpriteBaseVirtual::remove_from_animated_list(this.clone());
            sb(this).animating = true;
        }
    }

    // PORT: copy of SpriteBase.OnEnable (see sr_set_render_camera)
    pub fn sb_on_enable<T: SpriteBaseVirtual>(this: &Gc<T>) {
        sr_on_enable(this);
        if application::is_playing() && sb(this).animating {
            sb(this).animating = false;
            SpriteBaseVirtual::add_to_animated_list(this.clone());
        }
    }

    // PORT: copy of SpriteBase.Copy (see sr_set_render_camera)
    pub fn sb_copy<T: SpriteBaseVirtual>(this: &Gc<T>, s: Option<Gc<dyn SpriteRootVirtual>>) {
        sr_copy(this, s.clone());
        if let Some(sprite_base) = s.as_ref().and_then(as_sprite_base) {
            sb(this).default_anim = sprite_base.sprite_base().default_anim;
            sb(this).play_anim_on_start = sprite_base.sprite_base().play_anim_on_start;
        }
    }

    // PORT: copy of SpriteBase.Hide (see sr_set_render_camera)
    pub fn sb_hide<T: SpriteBaseVirtual>(this: &Gc<T>, tf: bool) {
        sr_hide(this, tf);
        if tf {
            SpriteBase::pause_anim(this);
        }
    }

    // ------------------------------------------------------------------ AutoSpriteBase base bodies

    fn asb<T: AutoSpriteBaseVirtual + ?Sized>(t: &Gc<T>) -> &'static mut AutoSpriteBase {
        unsafe { &mut *(t.m().auto_sprite_base_mut() as *mut AutoSpriteBase) }
    }

    // PORT: copy of AutoSpriteBase.Awake (see sr_set_render_camera)
    pub fn asb_awake<T: AutoSpriteBaseVirtual>(this: &Gc<T>) {
        sb_awake(this);
        let states = AutoSpriteBaseVirtual::states(this.clone());
        asb(this).animations = Vec::with_capacity(states.len());
        for i in 0..states.len() {
            let a: Gc<dyn UVAnimationVirtual> = UVAnimation::new_1();
            asb(this).animations.push(Some(a.clone()));
            UVAnimation::set_anim_1(&a, states[i].clone(), i as i32);
        }
    }

    // PORT: copy of AutoSpriteBase.Clear (see sr_set_render_camera)
    pub fn asb_clear<T: AutoSpriteBaseVirtual>(this: &Gc<T>) {
        sb_clear(this);
        if asb(this).cur_anim.is_some() {
            SpriteBase::pause_anim(this);
            asb(this).cur_anim = None;
        }
    }

    // PORT: copy of AutoSpriteBase.Copy (see sr_set_render_camera)
    pub fn asb_copy<T: AutoSpriteBaseVirtual>(this: &Gc<T>, s: Option<Gc<dyn SpriteRootVirtual>>) {
        sb_copy(this, s.clone());
        let Some(auto_sprite_base) = s.as_ref().and_then(as_auto_sprite_base) else { return };
        if SpriteRoot::sprite_mesh(&auto_sprite_base).is_some() {
            let src = auto_sprite_base.auto_sprite_base().animations.clone();
            if src.len() > 0 {
                asb(this).animations = vec![None; src.len()];
                for i in 0..src.len() {
                    asb(this).animations[i] = src[i].as_ref().and_then(|a| UVAnimation::clone_1(a));
                }
            }
        } else {
            // States != null (always true for a Vec)
            let s_states = AutoSpriteBaseVirtual::states(auto_sprite_base.clone());
            asb(this).animations = vec![None; s_states.len()];
            for j in 0..s_states.len() {
                let a: Gc<dyn UVAnimationVirtual> = UVAnimation::new_1();
                asb(this).animations[j] = Some(a.clone());
                UVAnimation::set_anim_1(&a, s_states[j].clone(), j as i32);
            }
        }
    }

    // PORT: copy of AutoSpriteBase.StepAnim (inherited override; Rust traits have no inherited overrides)
    pub fn asb_step_anim<T: AutoSpriteBaseVirtual>(this: &Gc<T>, time: f32) -> bool {
        let Some(cur_anim) = asb(this).cur_anim.clone() else { return false };
        let b = sb(this);
        b.time_since_last_frame += 0f32.max(time);
        b.frames_to_advance = b.time_since_last_frame / b.time_between_anim_frames;
        if b.frames_to_advance < 1.0 {
            if b.crossfade_frames {
                SpriteRootVirtual::set_color(this.clone(), Vec4::new(1.0, 1.0, 1.0, 1.0 - b.frames_to_advance));
            }
            return true;
        }
        while b.frames_to_advance >= 1.0 {
            let cur_anim = asb(this).cur_anim.clone().unwrap_or(cur_anim.clone());
            if UVAnimation::get_next_frame(&cur_anim, &mut sr(this).frame_info) {
                b.frames_to_advance -= 1.0;
                b.time_since_last_frame -= b.time_between_anim_frames;
                continue;
            }
            if b.crossfade_frames {
                SpriteRootVirtual::set_color(this.clone(), Vec4::ONE);
            }
            match cur_anim.uv_animation().on_anim_end {
                UVAnimation_ANIM_END_ACTION::Do_Nothing => {
                    SpriteBase::pause_anim(this);
                    sr(this).uv_rect = sr(this).frame_info.uvs;
                    SpriteRoot::set_bleed_compensation(this);
                    if sr(this).auto_resize || sr(this).pixel_perfect {
                        SpriteRoot::calc_size(this);
                    }
                }
                UVAnimation_ANIM_END_ACTION::Revert_To_Static => {
                    SpriteBase::revert_to_static(this);
                }
                UVAnimation_ANIM_END_ACTION::Play_Default_Anim => {
                    if let Some(d) = b.anim_complete_delegate.clone() {
                        d(Some(this.clone() as Gc<dyn SpriteBaseVirtual>));
                    }
                    SpriteBaseVirtual::play_anim(this.clone(), b.default_anim);
                    return false;
                }
                UVAnimation_ANIM_END_ACTION::Hide => {
                    SpriteRootVirtual::hide(this.clone(), true);
                }
                UVAnimation_ANIM_END_ACTION::Deactivate => {
                    scene::set_active(&sr(this).base.game_object(), false);
                }
                UVAnimation_ANIM_END_ACTION::Destroy => {
                    if let Some(d) = b.anim_complete_delegate.clone() {
                        d(Some(this.clone() as Gc<dyn SpriteBaseVirtual>));
                    }
                    SpriteRootVirtual::delete(this.clone());
                    scene::destroy(&sr(this).base.game_object());
                }
            }
            if let Some(d) = b.anim_complete_delegate.clone() {
                d(Some(this.clone() as Gc<dyn SpriteBaseVirtual>));
            }
            if !b.animating {
                asb(this).cur_anim = None;
            }
            return false;
        }
        if b.crossfade_frames {
            let cur_anim = asb(this).cur_anim.clone().unwrap_or(cur_anim.clone());
            let cur_position = UVAnimation::get_cur_position(&cur_anim);
            let step_direction = UVAnimation::step_direction(&cur_anim);
            UVAnimation::get_next_frame(&cur_anim, &mut b.next_frame_info);
            let uvs2 = b.next_frame_info.uvs;
            sprite_mesh_uvs2_mut(&sr(this).m_sprite_mesh, |uvs| {
                if uvs.len() >= 4 {
                    uvs[0].x = uvs2.x_min();
                    uvs[0].y = uvs2.y_max();
                    uvs[1].x = uvs2.x_min();
                    uvs[1].y = uvs2.y_min();
                    uvs[2].x = uvs2.x_max();
                    uvs[2].y = uvs2.y_min();
                    uvs[3].x = uvs2.x_max();
                    uvs[3].y = uvs2.y_max();
                }
            });
            UVAnimation::set_current_frame(&cur_anim, cur_position);
            UVAnimation::set_step_direction(&cur_anim, step_direction);
            SpriteRootVirtual::set_color(this.clone(), Vec4::new(1.0, 1.0, 1.0, 1.0 - b.frames_to_advance));
        }
        sr(this).uv_rect = sr(this).frame_info.uvs;
        SpriteRoot::set_bleed_compensation(this);
        if sr(this).auto_resize || sr(this).pixel_perfect {
            SpriteRoot::calc_size(this);
        } else if sr(this).anchor == SpriteRoot_ANCHOR_METHOD::TEXTURE_OFFSET {
            SpriteRootVirtual::set_size(this.clone(), sr(this).width, sr(this).height);
        }
        true
    }

    // PORT: copy of AutoSpriteBase.PlayAnim(int) (inherited override)
    pub fn asb_play_anim<T: AutoSpriteBaseVirtual>(this: &Gc<T>, index: i32) {
        if index as usize >= asb(this).animations.len() || index < 0 {
            crate::error!("ERROR: Animation index {} is out of bounds!", index);
        } else {
            AutoSpriteBase::play_anim_2(this, asb(this).animations[index as usize].clone(), 0);
        }
    }

    // PORT: copy of AutoSpriteBase.PlayAnim(string) (inherited override)
    pub fn asb_play_anim_1<T: AutoSpriteBaseVirtual>(this: &Gc<T>, name: &str) {
        AutoSpriteBase::play_anim_5(this, name, 0);
    }

    // PORT: copy of AutoSpriteBase.PlayAnimInReverse(int) (inherited override)
    pub fn asb_play_anim_in_reverse<T: AutoSpriteBaseVirtual>(this: &Gc<T>, index: i32) {
        if index as usize >= asb(this).animations.len() || index < 0 {
            crate::error!("ERROR: Animation index {} is out of bounds!", index);
        } else {
            AutoSpriteBase::play_anim_in_reverse_2(this, asb(this).animations[index as usize].clone());
        }
    }

    // PORT: copy of AutoSpriteBase.PlayAnimInReverse(string) (inherited override)
    pub fn asb_play_anim_in_reverse_1<T: AutoSpriteBaseVirtual>(this: &Gc<T>, name: &str) {
        let anims = asb(this).animations.clone();
        for i in 0..anims.len() {
            if let Some(a) = &anims[i] {
                if a.uv_animation().name == name {
                    UVAnimation::play_in_reverse(a);
                    AutoSpriteBase::play_anim_in_reverse_2(this, Some(a.clone()));
                    return;
                }
            }
        }
        crate::error!("ERROR: Animation \"{}\" not found!", name);
    }

    // PORT: copy of AutoSpriteBase.StopAnim (inherited override)
    pub fn asb_stop_anim<T: AutoSpriteBaseVirtual>(this: &Gc<T>) {
        SpriteBaseVirtual::remove_from_animated_list(this.clone());
        if let Some(c) = asb(this).cur_anim.clone() {
            UVAnimation::reset(&c);
        }
        SpriteBase::revert_to_static(this);
    }

    // PORT: copy of AutoSpriteBase.AddToAnimatedList (inherited override)
    pub fn asb_add_to_animated_list<T: AutoSpriteBaseVirtual + crate::btb2::assembly_c_sharp::i_sprite_animatable::ISpriteAnimatable>(this: &Gc<T>) {
        if !sb(this).animating && application::is_playing() && sr(this).base.game_object().active_in_hierarchy() {
            sb(this).animating = true;
            SpriteAnimationPump::add(Some(this.clone() as Gc<dyn crate::btb2::assembly_c_sharp::i_sprite_animatable::ISpriteAnimatable>));
        }
    }

    // PORT: copy of AutoSpriteBase.RemoveFromAnimatedList (inherited override)
    pub fn asb_remove_from_animated_list<T: AutoSpriteBaseVirtual + crate::btb2::assembly_c_sharp::i_sprite_animatable::ISpriteAnimatable>(this: &Gc<T>) {
        SpriteAnimationPump::remove(Some(this.clone() as Gc<dyn crate::btb2::assembly_c_sharp::i_sprite_animatable::ISpriteAnimatable>));
        sb(this).animating = false;
    }

    // PORT: copy of AutoSpriteBase.GetDefaultPixelSize (inherited override)
    pub fn asb_get_default_pixel_size<T: AutoSpriteBaseVirtual>(this: &Gc<T>, guid2_path: PathFromGUIDDelegate, loader: AssetLoaderDelegate) -> Vec2 {
        let default_state = AutoSpriteBaseVirtual::default_state(this.clone());
        let default_frame = AutoSpriteBaseVirtual::default_frame(this.clone());
        let Some(default_state) = default_state else { return Vec2::ZERO };
        if default_state.frame_gui_ds.len() == 0 {
            return Vec2::ZERO;
        }
        let Some(default_frame) = default_frame else {
            crate::warn!("Sprite \"{}\" does not seem to have been built to an atlas yet.", sr(this).base.game_object().name);
            return Vec2::ZERO;
        };
        let mut result = Vec2::ZERO;
        // PORT: (Texture2D)loader(guid2Path(frameGUIDs[0]), typeof(Texture2D)): the loader returns the opaque
        // UnityEngine_Object, which cannot be a Texture here, so the cast yields null like a failed load.
        let path = guid2_path.as_ref().map(|g| g(default_state.frame_gui_ds[0].clone())).unwrap_or_default();
        let _ = loader.as_ref().map(|l| l(path, uc::Type::default()));
        let texture2_d: Option<Gc<Texture>> = None;
        match texture2_d {
            None => {
                if let Some(m) = SpriteRoot::sprite_mesh(this) {
                    if let Some(t) = m.material().and_then(|mat| mat.get_texture("_MainTex")) {
                        result = Vec2::new(default_frame.uvs.width * t.width as f32, default_frame.uvs.height * t.height as f32);
                    }
                }
            }
            Some(t) => {
                result = Vec2::new(t.width as f32 * (1.0 / (default_frame.scale_factor.x * 2.0)), t.height as f32 * (1.0 / (default_frame.scale_factor.y * 2.0)));
            }
        }
        result
    }

    // PORT: copy of AutoSpriteBase.GetStateIndex (inherited override)
    pub fn asb_get_state_index<T: AutoSpriteBaseVirtual>(this: &Gc<T>, state_name: &str) -> i32 {
        let anims = &asb(this).animations;
        for i in 0..anims.len() {
            if let Some(a) = &anims[i] {
                if a.uv_animation().name.to_lowercase() == state_name.to_lowercase() {
                    return i as i32;
                }
            }
        }
        -1
    }

    // PORT: copy of AutoSpriteBase.SetState (inherited override)
    pub fn asb_set_state<T: AutoSpriteBaseVirtual>(this: &Gc<T>, index: i32) {
        SpriteBaseVirtual::play_anim(this.clone(), index);
    }

    // ------------------------------------------------------------------ AutoSpriteControlBase base bodies

    /// The interfaces every concrete AutoSpriteControlBase subclass implements (for the casts the bodies need).
    pub trait AscbObj: AutoSpriteControlBaseVirtual + crate::btb2::assembly_c_sharp::i_sprite_animatable::ISpriteAnimatable + IUIObject + IControl + 'static {}
    impl<T: AutoSpriteControlBaseVirtual + crate::btb2::assembly_c_sharp::i_sprite_animatable::ISpriteAnimatable + IUIObject + IControl + 'static> AscbObj for T {}

    fn ascb<T: AutoSpriteControlBaseVirtual + ?Sized>(t: &Gc<T>) -> &'static mut AutoSpriteControlBase {
        unsafe { &mut *(t.m().auto_sprite_control_base_mut() as *mut AutoSpriteControlBase) }
    }

    /// Runs `f` on every sprite of `aggregateLayers` (the nested null-checked loops of the ASCB overrides).
    fn each_aggregate_layer<T: AutoSpriteControlBaseVirtual + ?Sized>(this: &Gc<T>, mut f: impl FnMut(Gc<dyn SpriteRootVirtual>)) {
        let layers = ascb(this).aggregate_layers.clone();
        for i in 0..layers.len() {
            for j in 0..layers[i].len() {
                if let Some(l) = layers[i][j].clone() {
                    f(l);
                }
            }
        }
    }

    // PORT: copy of AutoSpriteControlBase.Text.get (see sr_set_render_camera)
    pub fn ascb_text<T: AscbObj>(this: &Gc<T>) -> String {
        ascb(this).text.clone().unwrap_or_default()
    }

    // PORT: copy of AutoSpriteControlBase.Text.set (see sr_set_render_camera)
    pub fn ascb_set_text<T: AscbObj>(this: &Gc<T>, value: String) {
        let a = ascb(this);
        a.text = Some(value);
        if a.sprite_text.is_none() {
            if a.text.as_deref() == Some("") {
                return;
            }
            let Some(ui) = UIManager::instance() else {
                crate::warn!("Warning: No UIManager exists in the scene. A UIManager with a default font is required to automatically add text to a control.");
                return;
            };
            if ui.default_font.is_none() {
                crate::warn!("Warning: No default font defined.  A UIManager object with a default font is required to automatically add text to a control.");
                return;
            }
            let my_go = sr(this).base.game_object();
            let game_object = GameObject::new("New Game Object");
            game_object.m().layer = my_go.layer;
            scene::set_parent(&game_object.transform, Some(&my_go.transform), true);
            game_object.transform.m().local_position = Vec3::ZERO;
            game_object.transform.m().local_rotation = Quat::IDENTITY;
            game_object.m().name = "control_text".to_string();
            let mesh_renderer = scene::add_component(&game_object, MeshRenderer::empty());
            mesh_renderer.m().set_shared_material(ui.default_font_material.clone());
            let st = scene::add_component(&game_object, SpriteText::default());
            a.sprite_text = Some(st.clone());
            st.m().font = ui.default_font.clone();
            st.m().offset_z = a.text_offset_z;
            st.set_persistent(sr(this).persistent);
            st.set_parent(Some(this.clone() as Gc<dyn IControl>));
            st.m().anchor = a.default_text_anchor;
            st.m().alignment = a.default_text_alignment;
            st.m().pixel_perfect = true;
            st.set_camera_1(sr(this).render_camera.clone());
            if application::is_playing() {
                st.set_persistent(sr(this).persistent);
            }
            st.start();
        }
        let st = a.sprite_text.clone().unwrap();
        st.set_text(a.text.clone().unwrap_or_default());
        a.text = Some(st.text());
        if a.include_text_in_auto_collider {
            AutoSpriteControlBaseVirtual::update_collider(this.clone());
        }
    }

    // PORT: copy of AutoSpriteControlBase.Start (see sr_set_render_camera)
    pub fn ascb_start<T: AscbObj>(this: &Gc<T>) {
        sb_start(this);
        let a = ascb(this);
        if UIManager::exists() {
            let ui = UIManager::instance().unwrap();
            if a.null_camera && ui.ui_cameras.len() > 0 {
                SpriteRootVirtual::set_camera_1(this.clone(), ui.ui_cameras[0].as_ref().and_then(|c| c.camera.clone()));
            }
            if application::is_playing() {
                if a.cancel_drag_easing == EZAnimation_EASING_TYPE::Default {
                    a.cancel_drag_easing = ui.cancel_drag_easing;
                }
                if a.cancel_drag_duration == -1.0 {
                    a.cancel_drag_duration = ui.cancel_drag_duration;
                }
                if a.drag_offset.is_nan() {
                    a.drag_offset = ui.default_drag_offset;
                }
            }
        }
        if let Some(st) = a.sprite_text.clone() {
            st.set_persistent(sr(this).persistent);
            st.set_parent(Some(this.clone() as Gc<dyn IControl>));
        }
    }

    // PORT: copy of AutoSpriteControlBase.OnEnable (see sr_set_render_camera)
    pub fn ascb_on_enable<T: AscbObj>(this: &Gc<T>) {
        sb_on_enable(this);
        let s = sr(this);
        if s.managed && s.m_sprite_mesh.is_some() && s.m_hidden {
            s.m_sprite_mesh.clone().unwrap().hide(true);
        }
    }

    // PORT: copy of AutoSpriteControlBase.OnDisable (see sr_set_render_camera)
    pub fn ascb_on_disable<T: AscbObj>(this: &Gc<T>) {
        sb_on_disable(this);
        if application::is_playing() {
            if EZAnimator::exists() {
                let an = EZAnimator::instance().unwrap();
                an.stop(Some(sr(this).base.game_object().into_any()));
                an.stop(Some(this.clone().into_any()));
            }
            if ascb(this).detarget_on_disable && UIManager::exists() {
                UIManager::instance().unwrap().detarget(Some(this.clone() as Gc<dyn IUIObject>));
            }
        }
    }

    // PORT: copy of AutoSpriteControlBase.OnInput(ref POINTER_INFO) (see sr_set_render_camera)
    pub fn ascb_on_input_1<T: AscbObj>(this: &Gc<T>, ptr: &mut POINTER_INFO) {
        if let Some(c) = AutoSpriteControlBaseVirtual::container(this.clone()) {
            ptr.caller_is_control = true;
            IUIObject::on_input(c, ptr.clone());
        }
    }

    // PORT: copy of AutoSpriteControlBase.Copy(SpriteRoot, ControlCopyFlags) (see sr_set_render_camera)
    pub fn ascb_copy_3<T: AscbObj>(this: &Gc<T>, s: Option<Gc<dyn SpriteRootVirtual>>, flags: ControlCopyFlags) {
        let Some(s) = s else { return };
        if has_flag(flags, ControlCopyFlags::Appearance) {
            if application::is_playing() && SpriteRoot::started(&s) {
                asb_copy(this, Some(s.clone()));
            } else {
                AutoSpriteBaseVirtual::copy_all(this.clone(), Some(s.clone()));
            }
            if as_ascb(&s).is_none() {
                if sr(this).auto_resize || sr(this).pixel_perfect {
                    SpriteRoot::calc_size(this);
                } else {
                    SpriteRootVirtual::set_size(this.clone(), s.sprite_root().width, s.sprite_root().height);
                }
                SpriteRoot::set_bleed_compensation(this);
                return;
            }
        }
        // PORT: (AutoSpriteControlBase)s throws InvalidCastException in C# when s is not a control; stop here instead
        let Some(auto_sprite_control_base) = as_ascb(&s) else { return };
        let o = auto_sprite_control_base.auto_sprite_control_base();
        let me = ascb(this);
        if has_flag(flags, ControlCopyFlags::Transitions) {
            let is_toggle = Gc::<UIStateToggleBtn>::from_any(&AutoSpriteControlBaseVirtual::into_any_rc(auto_sprite_control_base.clone())).is_some();
            let src = AutoSpriteControlBaseVirtual::transitions(auto_sprite_control_base.clone());
            if is_toggle || !application::is_playing() {
                // autoSpriteControlBase.Transitions != null (always true for a Vec)
                let mut list: Vec<Option<Gc<EZTransitionList>>> = Vec::with_capacity(src.len());
                for _ in 0..src.len() {
                    list.push(Some(EZTransitionList::new_1()));
                }
                AutoSpriteControlBaseVirtual::set_transitions(this.clone(), list.clone());
                for i in 0..list.len() {
                    if let Some(t) = &src[i] {
                        t.copy_to_new_1(list[i].clone(), true);
                    }
                }
            } else {
                let dst = AutoSpriteControlBaseVirtual::transitions(this.clone());
                let mut j = 0;
                while j < dst.len() && j < src.len() {
                    if let Some(t) = &src[j] {
                        t.copy_to_1(dst[j].clone(), true);
                    }
                    j += 1;
                }
            }
        }
        if has_flag(flags, ControlCopyFlags::Text) {
            if me.sprite_text.is_none() {
                if let Some(ost) = o.sprite_text.clone() {
                    let src_go = ost.base.game_object();
                    let (game_object, _) = scene::instantiate_live(&src_go, None, None, false);
                    scene::set_parent(&game_object.transform, Some(&sr(this).base.transform()), true);
                    let ot = ost.base.transform();
                    game_object.transform.m().local_position = ot.local_position;
                    game_object.transform.m().local_scale = ot.local_scale;
                    game_object.transform.m().local_rotation = ot.local_rotation;
                }
            }
            if let Some(st) = me.sprite_text.clone() {
                st.copy(o.sprite_text.clone());
            }
            me.text = o.text.clone();
            me.text_offset_z = o.text_offset_z;
            me.include_text_in_auto_collider = o.include_text_in_auto_collider;
        }
        if has_flag(flags, ControlCopyFlags::Data) {
            me.data = o.data.clone();
        }
        if has_flag(flags, ControlCopyFlags::Appearance) {
            let my_go = sr(this).base.game_object();
            if let Some(oc) = collider_of(&auto_sprite_control_base.sprite_root().base) {
                // BTB2 dropped BTB1's `if (base.collider == null) { AddComponent(...); customCollider = ...; }` here.
                let c = match collider_of(&sr(this).base) {
                    Some(c) => c,
                    // PORT: base.collider.GetType() on a null collider throws NullReferenceException in C#,
                    // which ends Copy here; the port returns instead of crashing.
                    None => return,
                };
                if same_collider_type(&c, &oc) {
                    match oc.shape {
                        ColliderShape::Box { center, size } => {
                            c.m().shape = ColliderShape::Box { center, size };
                        }
                        ColliderShape::Sphere { center, radius } => {
                            c.m().shape = ColliderShape::Sphere { center, radius };
                        }
                        ColliderShape::Mesh => {
                            // PORT: meshCollider.smoothSphereCollisions has no engine equivalent
                            c.m().convex = oc.convex;
                            c.set_shared_mesh(oc.mesh.clone());
                        }
                        ColliderShape::Capsule { center, radius, height, direction } => {
                            c.m().shape = ColliderShape::Capsule { center, radius, height, direction };
                        }
                    }
                    c.m().is_trigger = oc.is_trigger;
                }
            } else if application::is_playing() {
                let s_ = sr(this);
                let ow = auto_sprite_control_base.sprite_root().width;
                let oh = auto_sprite_control_base.sprite_root().height;
                let my_col = collider_of(&s_.base);
                if my_col.is_none() && s_.width != 0.0 && s_.height != 0.0 && !s_.width.is_nan() && !s_.height.is_nan() {
                    let mut bc = Collider::new_box(Vec3::ZERO, Vec3::new(ow, oh, 0.001));
                    bc.set_center(SpriteRoot::get_center_point(&auto_sprite_control_base));
                    bc.is_trigger = true;
                    scene::add_component(&my_go, bc);
                } else if let Some(c) = my_col {
                    match c.shape {
                        ColliderShape::Box { .. } => {
                            c.m().shape = ColliderShape::Box { center: SpriteRoot::get_center_point(&auto_sprite_control_base), size: Vec3::new(ow, oh, 0.001) };
                        }
                        ColliderShape::Sphere { .. } => {
                            c.m().shape = ColliderShape::Sphere { center: SpriteRoot::get_center_point(&auto_sprite_control_base), radius: ow.max(oh) };
                        }
                        _ => {}
                    }
                }
            }
        }
        if has_flag(flags, ControlCopyFlags::DragDrop) {
            me.is_draggable = o.is_draggable;
            me.drag_offset = o.drag_offset;
            me.cancel_drag_easing = o.cancel_drag_easing;
            me.cancel_drag_duration = o.cancel_drag_duration;
        }
        if has_flag(flags, ControlCopyFlags::Settings) {
            me.detarget_on_disable = o.detarget_on_disable;
        }
        if has_flag(flags, ControlCopyFlags::Invocation) {
            me.change_delegate = o.change_delegate.clone();
            me.input_delegate = o.input_delegate.clone();
        }
        if !has_flag(flags, ControlCopyFlags::State) && !has_flag(flags, ControlCopyFlags::Appearance) {
            return;
        }
        AutoSpriteControlBaseVirtual::set_container(this.clone(), AutoSpriteControlBaseVirtual::container(auto_sprite_control_base.clone()));
        if application::is_playing() {
            AutoSpriteControlBaseVirtual::set_control_is_enabled(this.clone(), AutoSpriteControlBaseVirtual::control_is_enabled(auto_sprite_control_base.clone()));
            SpriteRootVirtual::hide(this.clone(), SpriteRoot::is_hidden(&auto_sprite_control_base));
        }
        if let Some(cur_anim) = asb(this).cur_anim.clone() {
            if cur_anim.uv_animation().index == -1 {
                if let Some(oc) = auto_sprite_control_base.auto_sprite_base().cur_anim.clone() {
                    asb(this).cur_anim = UVAnimation::clone_1(&oc);
                }
                AutoSpriteBase::play_anim_3(this, asb(this).cur_anim.clone());
            } else {
                SpriteRootVirtual::set_state(this.clone(), cur_anim.uv_animation().index);
            }
        } else {
            SpriteRootVirtual::set_state(this.clone(), 0);
        }
    }

    // PORT: copy of AutoSpriteControlBase.Clipped.set (inherited override)
    pub fn ascb_set_clipped<T: AscbObj>(this: &Gc<T>, value: bool) {
        if sr(this).ignore_clipping {
            return;
        }
        sr_set_clipped(this, value);
        if let Some(st) = ascb(this).sprite_text.clone() {
            st.set_clipped(value);
        }
        each_aggregate_layer(this, |l| SpriteRootVirtual::set_clipped(l, value));
        AutoSpriteControlBaseVirtual::update_collider(this.clone());
    }

    // PORT: copy of AutoSpriteControlBase.ClippingRect.set (inherited override)
    pub fn ascb_set_clipping_rect<T: AscbObj>(this: &Gc<T>, value: Rect3D) {
        if sr(this).ignore_clipping {
            return;
        }
        sr_set_clipping_rect(this, value.clone());
        if let Some(st) = ascb(this).sprite_text.clone() {
            st.set_clipping_rect(value.clone());
        }
        each_aggregate_layer(this, |l| SpriteRootVirtual::set_clipping_rect(l, value.clone()));
        AutoSpriteControlBaseVirtual::update_collider(this.clone());
    }

    // PORT: copy of AutoSpriteControlBase.RenderCamera.set (inherited override)
    pub fn ascb_set_render_camera<T: AscbObj>(this: &Gc<T>, value: Option<Gc<Camera>>) {
        sr_set_render_camera(this, value.clone());
        if let Some(st) = ascb(this).sprite_text.clone() {
            st.set_render_camera(value);
        }
    }

    // PORT: copy of AutoSpriteControlBase.Init (inherited override)
    pub fn ascb_init<T: AscbObj>(this: &Gc<T>) {
        ascb(this).null_camera = sr(this).render_camera.is_none();
        sr_init(this);
    }

    // PORT: copy of AutoSpriteControlBase.TruncateTop (inherited override)
    pub fn ascb_truncate_top<T: AscbObj>(this: &Gc<T>, pct: f32) {
        sr_truncate_top(this, pct);
        each_aggregate_layer(this, |l| SpriteRootVirtual::truncate_top(l, pct));
    }
    // PORT: copy of AutoSpriteControlBase.TruncateBottom (inherited override)
    pub fn ascb_truncate_bottom<T: AscbObj>(this: &Gc<T>, pct: f32) {
        sr_truncate_bottom(this, pct);
        each_aggregate_layer(this, |l| SpriteRootVirtual::truncate_bottom(l, pct));
    }
    // PORT: copy of AutoSpriteControlBase.TruncateLeft (inherited override)
    pub fn ascb_truncate_left<T: AscbObj>(this: &Gc<T>, pct: f32) {
        sr_truncate_left(this, pct);
        each_aggregate_layer(this, |l| SpriteRootVirtual::truncate_left(l, pct));
    }
    // PORT: copy of AutoSpriteControlBase.TruncateRight (inherited override)
    pub fn ascb_truncate_right<T: AscbObj>(this: &Gc<T>, pct: f32) {
        sr_truncate_right(this, pct);
        each_aggregate_layer(this, |l| SpriteRootVirtual::truncate_right(l, pct));
    }
    // PORT: copy of AutoSpriteControlBase.Untruncate (inherited override)
    pub fn ascb_untruncate<T: AscbObj>(this: &Gc<T>) {
        sr_untruncate(this);
        each_aggregate_layer(this, |l| SpriteRootVirtual::untruncate(l));
    }

    // PORT: copy of AutoSpriteControlBase.Unclip (inherited override)
    pub fn ascb_unclip<T: AscbObj>(this: &Gc<T>) {
        if sr(this).ignore_clipping {
            return;
        }
        sr_unclip(this);
        if let Some(st) = ascb(this).sprite_text.clone() {
            st.unclip();
        }
        each_aggregate_layer(this, |l| SpriteRootVirtual::unclip(l));
        AutoSpriteControlBaseVirtual::update_collider(this.clone());
    }

    // PORT: copy of AutoSpriteControlBase.SetCamera(Camera) (inherited override)
    pub fn ascb_set_camera_1<T: AscbObj>(this: &Gc<T>, c: Option<Gc<Camera>>) {
        sr_set_camera_1(this, c.clone());
        if let Some(st) = ascb(this).sprite_text.clone() {
            st.set_camera_1(c);
        }
        if sr(this).pixel_perfect {
            AutoSpriteControlBaseVirtual::update_collider(this.clone());
        }
    }

    // PORT: copy of AutoSpriteControlBase.Hide (inherited override)
    pub fn ascb_hide<T: AscbObj>(this: &Gc<T>, tf: bool) {
        if !sr(this).m_started {
            SpriteRootVirtual::start(this.clone());
        }
        let col = collider_of(&sr(this).base);
        if !SpriteRoot::is_hidden(this) && tf {
            if let Some(c) = &col {
                if let ColliderShape::Box { center, size } = c.shape {
                    if application::is_playing() {
                        ascb(this).saved_collider_size = size;
                        c.m().shape = ColliderShape::Box { center, size: Vec3::ZERO };
                    }
                }
            }
        } else if SpriteRoot::is_hidden(this) && !tf {
            if let Some(c) = &col {
                if let ColliderShape::Box { center, .. } = c.shape {
                    c.m().shape = ColliderShape::Box { center, size: ascb(this).saved_collider_size };
                }
            }
        }
        sb_hide(this, tf);
        each_aggregate_layer(this, |l| SpriteRootVirtual::hide(l, tf));
        if let Some(st) = ascb(this).sprite_text.clone() {
            st.hide(tf);
        }
        if !tf {
            AutoSpriteControlBaseVirtual::update_collider(this.clone());
        }
    }

    // PORT: copy of AutoSpriteControlBase.Awake (inherited override)
    pub fn ascb_awake<T: AscbObj>(this: &Gc<T>) {
        asb_awake(this);
        match ascb(this).drag_drop_helper.clone() {
            None => ascb(this).drag_drop_helper = Some(EZDragDropHelper::new(Some(this.clone() as Gc<dyn IUIObject>))),
            Some(h) => h.m().host = Some(this.clone() as Gc<dyn IUIObject>),
        }
        if collider_of(&sr(this).base).is_some() {
            ascb(this).custom_collider = true;
        }
        SpriteRootVirtual::init(this.clone());
        let w = this.downgrade();
        SpriteBase::add_sprite_resized_delegate(this, Some(Rc::new(move |nw: f32, nh: f32, sprite: Option<Gc<dyn SpriteRootVirtual>>| {
            if let Some(t) = w.upgrade() {
                AutoSpriteControlBase::on_resize(&t, nw, nh, sprite);
            }
        })));
    }

    // PORT: copy of AutoSpriteControlBase.DoMirror (inherited override). The body only runs in the Unity editor
    // (!Application.isPlaying); the editor mirror is not ported and is_playing() is always true.
    pub fn ascb_do_mirror<T: AscbObj>(this: &Gc<T>) {
        if !application::is_playing() {
            if sr(this).screen_size.x == 0.0 || sr(this).screen_size.y == 0.0 {
                SpriteRootVirtual::start(this.clone());
            }
            SpriteRootVirtual::init(this.clone());
        }
    }

    // ------------------------------------------------------------------ UIButton bodies (shared by its subclasses)

    /// UIButton and its subclasses (plus the interfaces the bodies cast `this` to).
    pub trait BtnObj: UIButtonVirtual + AscbObj {}
    impl<T: UIButtonVirtual + AscbObj> BtnObj for T {}

    fn btn<T: UIButtonVirtual + ?Sized>(t: &Gc<T>) -> &'static mut UIButton {
        unsafe { &mut *(t.m().ui_button_mut() as *mut UIButton) }
    }

    /// `new EZTransitionList[4] {...}` field initializer of UIButton (also UIButton3D).
    pub fn button_default_transitions() -> Vec<Option<Gc<EZTransitionList>>> {
        let l = |names: &[&str]| -> Option<Gc<EZTransitionList>> {
            let mut v: Vec<Option<Gc<EZTransition>>> = names.iter().map(|n| Some(EZTransition::new(n))).collect();
            Some(EZTransitionList::new(&mut v))
        };
        vec![
            l(&["From Over", "From Active", "From Disabled"]),
            l(&["From Normal", "From Active"]),
            l(&["From Normal", "From Over"]),
            l(&["From Normal", "From Over", "From Active"]),
        ]
    }

    /// `new TextureAnim[4] { "Normal", "Over", "Active", "Disabled" }` field initializer of UIButton.
    pub fn button_default_states() -> Vec<Option<Gc<crate::btb2::assembly_c_sharp::texture_anim::TextureAnim>>> {
        use crate::btb2::assembly_c_sharp::texture_anim::TextureAnim;
        vec![Some(TextureAnim::new_1("Normal")), Some(TextureAnim::new_1("Over")), Some(TextureAnim::new_1("Active")), Some(TextureAnim::new_1("Disabled"))]
    }

    /// `RunFollowupTrans` as a delegate: one Rc per button (C# compares delegates by target+method, so
    /// Add/RemoveTransitionEndDelegate must see the same Rc).
    fn btn_run_followup_del<T: UIButtonVirtual + ?Sized>(this: &Gc<T>) -> crate::btb2::assembly_c_sharp::ez_transition::EZTransition_OnTransitionEndDelegate {
        let key = this.addr();
        FOLLOWUP_DELS.with(|m| {
            let mut m = m.borrow_mut();
            if let Some(d) = m.get(&key) {
                return Some(d.clone());
            }
            let w = this.downgrade();
            let d: Rc<dyn Fn(Option<Gc<EZTransition>>)> = Rc::new(move |trans| {
                if let Some(t) = w.upgrade() {
                    btn_run_followup_trans(&t, trans);
                }
            });
            m.insert(key, d.clone());
            Some(d)
        })
    }
    thread_local! {
        static FOLLOWUP_DELS: std::cell::RefCell<std::collections::HashMap<usize, Rc<dyn Fn(Option<Gc<EZTransition>>)>>> = std::cell::RefCell::new(std::collections::HashMap::new());
    }

    /// UIButton.DetermineNextTransition.
    pub fn btn_determine_next_transition(new_state: i32, prev_state: i32) -> i32 {
        let mut result = 0;
        match new_state {
            0 => match prev_state {
                1 => result = 0,
                2 => result = 1,
                3 => result = 2,
                _ => {}
            },
            1 => match prev_state {
                0 => result = 0,
                2 => result = 1,
                _ => {}
            },
            2 => match prev_state {
                0 => result = 0,
                1 => result = 1,
                _ => {}
            },
            3 => match prev_state {
                0 => result = 0,
                1 => result = 1,
                2 => result = 2,
                _ => {}
            },
            _ => {}
        }
        result
    }

    fn tl_get(l: &Vec<Option<Gc<EZTransitionList>>>, i: i32, j: i32) -> Option<Gc<EZTransition>> {
        l.get(i as usize).cloned().flatten().and_then(|t| t.list.get(j as usize).cloned().flatten())
    }

    /// UIButton.StartTransition.
    pub fn btn_start_transition<T: UIButtonVirtual + ?Sized>(this: &Gc<T>, new_state: i32, prev_state: i32, suppress_transition: bool) {
        let num = btn_determine_next_transition(new_state, prev_state);
        let b = btn(this);
        b.prev_transition = tl_get(&b.transitions, new_state, num);
        let Some(pt) = b.prev_transition.clone() else { return };
        if pt.animation_types.len() < 1 {
            b.prev_transition = None;
            return;
        }
        pt.start();
        if suppress_transition {
            pt.end();
        }
    }

    /// UIButton.QueueTransition.
    pub fn btn_queue_transition<T: UIButtonVirtual + ?Sized>(this: &Gc<T>, new_state: i32, prev_state: i32, suppress_transition: bool) {
        if sr(this).deleted {
            return;
        }
        let b = btn(this);
        b.next_transition = tl_get(&b.transitions, new_state, btn_determine_next_transition(new_state, prev_state));
        b.next_state = UIButton_CONTROL_STATE::from_i32(new_state);
        if suppress_transition {
            if let Some(p) = b.prev_transition.clone() { p.end(); }
            b.prev_transition = b.next_transition.clone();
            if let Some(p) = b.prev_transition.clone() {
                p.start();
                p.end();
            }
        } else {
            if !b.transition_queued {
                if let Some(p) = b.prev_transition.clone() { p.add_transition_end_delegate(btn_run_followup_del(this)); }
            }
            b.transition_queued = true;
        }
    }

    /// UIButton.RunFollowupTrans.
    pub fn btn_run_followup_trans<T: UIButtonVirtual + ?Sized>(this: &Gc<T>, trans: Option<Gc<EZTransition>>) {
        if sr(this).deleted {
            if let Some(t) = &trans { t.remove_transition_end_delegate(btn_run_followup_del(this)); }
            return;
        }
        let b = btn(this);
        b.prev_transition = None;
        b.next_transition = None;
        if let Some(t) = &trans { t.remove_transition_end_delegate(btn_run_followup_del(this)); }
        b.transition_queued = false;
        UIButtonVirtual::set_control_state(this.clone(), b.next_state);
    }

    /// UIButton.SetControlState(CONTROL_STATE).
    pub fn btn_set_control_state<T: BtnObj>(this: &Gc<T>, s: UIButton_CONTROL_STATE) {
        UIButtonVirtual::set_control_state_1(this.clone(), s, false);
    }

    /// UIButton.SetControlState(CONTROL_STATE, bool).
    pub fn btn_set_control_state_1<T: UIButtonVirtual + ?Sized>(this: &Gc<T>, s: UIButton_CONTROL_STATE, suppress_transitions: bool) {
        let b = btn(this);
        if b.m_ctrl_state == s {
            return;
        }
        let pt = b.prev_transition.clone();
        let is_active_trans = match &pt {
            Some(p) => tl_get(&b.transitions, 2, 0).map_or(false, |t| Gc::ptr_eq(&t, p)) || tl_get(&b.transitions, 2, 1).map_or(false, |t| Gc::ptr_eq(&t, p)),
            None => tl_get(&b.transitions, 2, 0).is_none() || tl_get(&b.transitions, 2, 1).is_none(),
        };
        // prevTransition.IsRunning() on a null prevTransition throws in C#; only reached when a [2] slot is null too
        if !b.always_finish_active_transition || !is_active_trans || !pt.as_ref().map_or(false, |p| p.is_running()) {
            let ctrl_state = b.m_ctrl_state as i32;
            b.m_ctrl_state = s;
            let si = s as i32;
            let frames = asb(this).animations.get(si as usize).cloned().flatten().map_or(0, |a| UVAnimation::get_frame_count(&a));
            if frames > 0 {
                SpriteRootVirtual::set_state(this.clone(), si);
            }
            AutoSpriteControlBase::use_state_label(this, si);
            if s == UIButton_CONTROL_STATE::DISABLED {
                ascb(this).m_control_is_enabled = false;
            } else {
                ascb(this).m_control_is_enabled = true;
            }
            AutoSpriteControlBaseVirtual::update_collider(this.clone());
            let layers = b.layers.clone();
            for i in 0..layers.len() {
                let Some(l) = layers[i].clone() else { continue };
                let idx = b.state_indices.get(i * 4 + si as usize).copied().unwrap_or(-1);
                if idx != -1 {
                    SpriteRootVirtual::hide(l.clone(), SpriteRoot::is_hidden(this));
                    SpriteRootVirtual::set_state(l, idx);
                } else {
                    SpriteRootVirtual::hide(l, true);
                }
            }
            if let Some(p) = b.prev_transition.clone() {
                p.stop_safe();
            }
            btn_start_transition(this, si, ctrl_state, suppress_transitions);
        } else {
            btn_queue_transition(this, s as i32, 2, suppress_transitions);
        }
    }

    /// UIButton.controlIsEnabled.set.
    pub fn btn_set_control_is_enabled<T: BtnObj>(this: &Gc<T>, value: bool) {
        let flag = ascb(this).m_control_is_enabled;
        ascb(this).m_control_is_enabled = value;
        if !value {
            UIButtonVirtual::set_control_state(this.clone(), UIButton_CONTROL_STATE::DISABLED);
        } else if !flag {
            UIButtonVirtual::set_control_state(this.clone(), UIButton_CONTROL_STATE::NORMAL);
        }
    }

    /// UIButton.Text.set.
    pub fn btn_set_text<T: BtnObj>(this: &Gc<T>, value: String) {
        let flag = ascb(this).sprite_text.is_none();
        ascb_set_text(this, value);
        if !flag || ascb(this).sprite_text.is_none() || !application::is_playing() {
            return;
        }
        let st_go = ascb(this).sprite_text.as_ref().map(|s| s.base.game_object());
        let tr = btn(this).transitions.clone();
        for i in 0..tr.len() {
            if let Some(t) = &tr[i] {
                for j in 0..t.list.len() {
                    if let Some(e) = &t.list[j] {
                        e.add_sub_subject(st_go.clone());
                    }
                }
            }
        }
    }

    /// UIButton.GetTransitions.
    pub fn btn_get_transitions<T: BtnObj>(this: &Gc<T>, index: i32) -> Option<Gc<EZTransitionList>> {
        let tr = &btn(this).transitions;
        if index as usize >= tr.len() {
            return None;
        }
        tr[index as usize].clone()
    }

    /// UIButton.GetStateLabel.
    pub fn btn_get_state_label<T: BtnObj>(this: &Gc<T>, index: i32) -> String {
        btn(this).state_labels[index as usize].clone()
    }

    /// UIButton.SetStateLabel.
    pub fn btn_set_state_label<T: BtnObj>(this: &Gc<T>, index: i32, label: &str) {
        btn(this).state_labels[index as usize] = label.to_string();
        if index == btn(this).m_ctrl_state as i32 {
            AutoSpriteControlBase::use_state_label(this, index);
        }
    }

    /// `ptr.hitInfo.collider == base.collider`.
    fn hit_is_own_collider<T: BtnObj>(this: &Gc<T>, ptr: &POINTER_INFO) -> bool {
        let own = collider_of(&sr(this).base);
        match (&ptr.hit_info, &own) {
            (Some(h), Some(c)) => Gc::ptr_eq(&h.collider, c),
            (None, None) => true,
            _ => false,
        }
    }

    /// UIButton.OnInput(ref POINTER_INFO). `base_on_input` is the C# `base.OnInput(ref ptr)` of the class
    /// that owns the body (AutoSpriteControlBase for UIButton).
    pub fn btn_on_input_1<T: BtnObj>(this: &Gc<T>, ptr: &mut POINTER_INFO) {
        if sr(this).deleted {
            return;
        }
        if !ascb(this).m_control_is_enabled || SpriteRoot::is_hidden(this) {
            ascb_on_input_1(this, ptr);
            return;
        }
        if let Some(d) = ascb(this).input_delegate.clone() {
            d(ptr);
        }
        if !ascb(this).m_control_is_enabled || SpriteRoot::is_hidden(this) {
            ascb_on_input_1(this, ptr);
            return;
        }
        let b = btn(this);
        match ptr.evt {
            POINTER_INFO_INPUT_EVENT::MOVE => {
                if b.m_ctrl_state != UIButton_CONTROL_STATE::OVER {
                    UIButtonVirtual::set_control_state(this.clone(), UIButton_CONTROL_STATE::OVER);
                    if let Some(a) = b.sound_on_over.clone() {
                        if let Some(clip) = a.clip() { a.play_one_shot(&clip, 1.0); }
                    }
                }
            }
            POINTER_INFO_INPUT_EVENT::PRESS | POINTER_INFO_INPUT_EVENT::DRAG => {
                UIButtonVirtual::set_control_state(this.clone(), UIButton_CONTROL_STATE::ACTIVE);
            }
            POINTER_INFO_INPUT_EVENT::RELEASE | POINTER_INFO_INPUT_EVENT::TAP => {
                if ptr.type_ != POINTER_INFO_POINTER_TYPE::TOUCHPAD && hit_is_own_collider(this, ptr) {
                    UIButtonVirtual::set_control_state(this.clone(), UIButton_CONTROL_STATE::OVER);
                } else {
                    UIButtonVirtual::set_control_state(this.clone(), UIButton_CONTROL_STATE::NORMAL);
                }
            }
            POINTER_INFO_INPUT_EVENT::MOVE_OFF | POINTER_INFO_INPUT_EVENT::RELEASE_OFF => {
                UIButtonVirtual::set_control_state(this.clone(), UIButton_CONTROL_STATE::NORMAL);
            }
            _ => {}
        }
        ascb_on_input_1(this, ptr);
        if b.repeat {
            if b.m_ctrl_state != UIButton_CONTROL_STATE::ACTIVE {
                return;
            }
        } else if ptr.evt != b.when_to_invoke {
            return;
        }
        if ptr.evt == b.when_to_invoke {
            if let Some(a) = b.sound_on_click.clone() {
                if let Some(clip) = a.clip() { a.play_one_shot(&clip, 1.0); }
            }
        }
        // Unity `scriptWithMethodToInvoke != null` (a destroyed script compares equal to null).
        if let Some(slot) = b.script_with_method_to_invoke.clone().filter(|s| !s.c.base().is_destroyed()) {
            invoke(&slot, &b.method_to_invoke, b.delay);
        }
        if let Some(d) = ascb(this).change_delegate.clone() {
            d(Some(this.clone() as Gc<dyn IUIObject>));
        }
    }

    /// UIButton.Copy(SpriteRoot, ControlCopyFlags).
    pub fn btn_copy_3<T: BtnObj>(this: &Gc<T>, s: Option<Gc<dyn SpriteRootVirtual>>, flags: ControlCopyFlags) {
        ascb_copy_3(this, s.clone(), flags);
        let Some(ui_button) = s.as_ref().and_then(as_ui_button) else { return };
        let o = ui_button.ui_button();
        let b = btn(this);
        if has_flag(flags, ControlCopyFlags::State) {
            b.prev_transition = o.prev_transition.clone();
            if application::is_playing() {
                UIButtonVirtual::set_control_state(this.clone(), UIButton::control_state(&ui_button));
            }
        }
        if has_flag(flags, ControlCopyFlags::Invocation) {
            b.script_with_method_to_invoke = o.script_with_method_to_invoke.clone();
            b.method_to_invoke = o.method_to_invoke.clone();
            b.when_to_invoke = o.when_to_invoke;
            b.delay = o.delay;
        }
        if has_flag(flags, ControlCopyFlags::Sound) {
            b.sound_on_over = o.sound_on_over.clone();
            b.sound_on_click = o.sound_on_click.clone();
        }
        if has_flag(flags, ControlCopyFlags::Settings) {
            b.repeat = o.repeat;
        }
    }

    /// UIButton.DrawPreTransitionUI (editor GUI).
    pub fn btn_draw_pre_transition_ui<T: BtnObj>(this: &Gc<T>, sel_state: i32, gui: Option<Gc<dyn crate::btb2::assembly_c_sharp::igui_script_selector::IGUIScriptSelector>>) {
        let b = btn(this);
        if let Some(gui) = gui {
            b.script_with_method_to_invoke = gui.draw_script_selection(b.script_with_method_to_invoke.clone(), &mut b.method_to_invoke);
        }
    }

    /// UIButton.Start.
    pub fn btn_start<T: BtnObj>(this: &Gc<T>) {
        if sr(this).m_started {
            return;
        }
        ascb_start(this);
        let b = btn(this);
        if application::is_playing() {
            ascb(this).aggregate_layers = vec![b.layers.clone()];
            let go = sr(this).base.game_object();
            let st_go = ascb(this).sprite_text.as_ref().map(|s| s.base.game_object());
            for i in 0..b.transitions.len() {
                if let Some(t) = b.transitions[i].clone() {
                    for j in 0..t.list.len() {
                        if let Some(e) = t.list[j].clone() {
                            e.set_main_subject(Some(go.clone()));
                            if st_go.is_some() {
                                e.add_sub_subject(st_go.clone());
                            }
                        }
                    }
                }
            }
            b.state_indices = vec![0; b.layers.len() * 4];
            for k in 0..b.layers.len() {
                let Some(layer) = b.layers[k].clone() else {
                    crate::error!("A null layer sprite was encountered on control \"{}\". Please fill in the layer reference, or remove the empty element.", go.name);
                    continue;
                };
                b.state_indices[k * 4] = SpriteRootVirtual::get_state_index(layer.clone(), "normal");
                b.state_indices[k * 4 + 1] = SpriteRootVirtual::get_state_index(layer.clone(), "over");
                b.state_indices[k * 4 + 2] = SpriteRootVirtual::get_state_index(layer.clone(), "active");
                b.state_indices[k * 4 + 3] = SpriteRootVirtual::get_state_index(layer.clone(), "disabled");
                let lgo = Some(layer.sprite_root().base.game_object());
                let add = |i: i32, j: i32| { if let Some(e) = tl_get(&b.transitions, i, j) { e.add_sub_subject(lgo.clone()); } };
                if b.state_indices[k * 4] != -1 {
                    add(0, 0);
                    add(0, 1);
                    add(0, 2);
                }
                if b.state_indices[k * 4 + 1] != -1 {
                    add(1, 0);
                    add(1, 1);
                }
                if b.state_indices[k * 4 + 2] != -1 {
                    add(2, 0);
                    add(2, 1);
                }
                if b.state_indices[k * 4 + 3] != -1 {
                    add(3, 0);
                    add(3, 1);
                    add(3, 2);
                }
                let idx = b.state_indices.get(k * 4 + b.m_ctrl_state as usize).copied().unwrap_or(-1);
                if idx != -1 {
                    SpriteRootVirtual::set_state(layer, idx);
                } else {
                    SpriteRootVirtual::hide(layer, true);
                }
            }
            if collider_of(&sr(this).base).is_none() {
                AutoSpriteControlBaseVirtual::add_collider(this.clone());
            }
            SpriteRootVirtual::set_state(this.clone(), b.m_ctrl_state as i32);
        }
        if sr(this).managed && sr(this).m_hidden {
            SpriteRootVirtual::hide(this.clone(), true);
        }
    }

    /// UIButton.OnEnable.
    pub fn btn_on_enable<T: BtnObj>(this: &Gc<T>) {
        ascb_on_enable(this);
        if application::is_playing() && sr(this).m_started {
            // (CONTROL_STATE)(-1)
            btn(this).m_ctrl_state = UIButton_CONTROL_STATE::from_i32(-1); // PORT(snapshot): p6 adds the UNSET = -1 variant to ui_button.rs; from_i32(-1) maps to it there
            if AutoSpriteControlBaseVirtual::control_is_enabled(this.clone()) {
                UIButtonVirtual::set_control_state_1(this.clone(), UIButton_CONTROL_STATE::NORMAL, true);
            } else {
                UIButtonVirtual::set_control_state_1(this.clone(), UIButton_CONTROL_STATE::DISABLED, true);
            }
        }
    }

    /// UIButton.OnDisable.
    pub fn btn_on_disable<T: BtnObj>(this: &Gc<T>) {
        ascb_on_disable(this);
        let b = btn(this);
        if b.transition_queued {
            if let Some(n) = b.next_transition.clone() { n.remove_transition_end_delegate(btn_run_followup_del(this)); }
            b.transition_queued = false;
        }
        if EZAnimator::exists() && !sr(this).deleted {
            let flag = b.always_finish_active_transition;
            b.always_finish_active_transition = false;
            if let Some(p) = b.prev_transition.clone() {
                if p.is_running() {
                    p.end();
                }
            }
            b.always_finish_active_transition = flag;
        }
        b.prev_transition = None;
    }

    /// UIButton.InitUVs.
    pub fn btn_init_u_vs<T: BtnObj>(this: &Gc<T>) {
        let st0 = btn(this).states.get(0).cloned().flatten();
        if let Some(st0) = st0 {
            if st0.sprite_frames.len() != 0 {
                sr(this).frame_info.copy(st0.sprite_frames[0].clone());
            }
        }
        sr_init_u_vs(this);
    }

    // ------------------------------------------------------------------ ControlBase base bodies (UIButton3D)

    /// ControlBase subclasses (UIButton3D).
    pub trait CbObj: ControlBaseVirtual + IUIObject + IControl + 'static {}
    impl<T: ControlBaseVirtual + IUIObject + IControl + 'static> CbObj for T {}

    fn cb<T: ControlBaseVirtual + ?Sized>(t: &Gc<T>) -> &'static mut ControlBase {
        unsafe { &mut *(t.m().control_base_mut() as *mut ControlBase) }
    }

    // PORT: copy of ControlBase.Text.get (see sr_set_render_camera)
    pub fn cb_text<T: CbObj>(this: &Gc<T>) -> String {
        cb(this).text.clone()
    }

    // PORT: copy of ControlBase.Text.set (see sr_set_render_camera)
    pub fn cb_set_text<T: CbObj>(this: &Gc<T>, value: String) {
        let c = cb(this);
        c.text = value;
        if c.sprite_text.is_none() {
            if c.text == "" {
                return;
            }
            let Some(ui) = UIManager::instance() else {
                crate::warn!("Warning: No UIManager exists in the scene. A UIManager with a default font is required to automatically add text to a control.");
                return;
            };
            if ui.default_font.is_none() {
                crate::warn!("Warning: No default font defined.  A UIManager object with a default font is required to automatically add text to a control.");
                return;
            }
            let my_go = c.base.game_object();
            let game_object = GameObject::new("New Game Object");
            game_object.m().layer = my_go.layer;
            scene::set_parent(&game_object.transform, Some(&my_go.transform), true);
            game_object.transform.m().local_position = Vec3::ZERO;
            game_object.transform.m().local_rotation = Quat::IDENTITY;
            game_object.m().name = "control_text".to_string();
            let mesh_renderer = scene::add_component(&game_object, MeshRenderer::empty());
            mesh_renderer.m().set_shared_material(ui.default_font_material.clone());
            let st = scene::add_component(&game_object, SpriteText::default());
            c.sprite_text = Some(st.clone());
            st.m().font = ui.default_font.clone();
            st.m().offset_z = c.text_offset_z;
            st.set_parent(Some(this.clone() as Gc<dyn IControl>));
            st.m().anchor = c.default_text_anchor;
            st.m().alignment = c.default_text_alignment;
            st.m().pixel_perfect = false;
            st.start();
        }
        let st = c.sprite_text.clone().unwrap();
        st.set_text(c.text.clone());
        if c.include_text_in_auto_collider {
            ControlBaseVirtual::update_collider(this.clone());
        }
    }

    // PORT: copy of ControlBase.Awake (see sr_set_render_camera)
    pub fn cb_awake<T: CbObj>(this: &Gc<T>) {
        if collider_of(&cb(this).base).is_some() {
            cb(this).custom_collider = true;
        }
        match cb(this).drag_drop_helper.clone() {
            None => cb(this).drag_drop_helper = Some(EZDragDropHelper::new(Some(this.clone() as Gc<dyn IUIObject>))),
            Some(h) => h.m().host = Some(this.clone() as Gc<dyn IUIObject>),
        }
    }

    // PORT: copy of ControlBase.Start (see sr_set_render_camera)
    pub fn cb_start<T: CbObj>(this: &Gc<T>) {
        let c = cb(this);
        if let Some(st) = c.sprite_text.clone() {
            st.set_parent(Some(this.clone() as Gc<dyn IControl>));
        }
        if UIManager::exists() && application::is_playing() {
            let ui = UIManager::instance().unwrap();
            if c.cancel_drag_easing == EZAnimation_EASING_TYPE::Default {
                c.cancel_drag_easing = ui.cancel_drag_easing;
            }
            if c.cancel_drag_duration == -1.0 {
                c.cancel_drag_duration = ui.cancel_drag_duration;
            }
            if c.drag_offset.is_nan() {
                c.drag_offset = ui.default_drag_offset;
            }
        }
    }

    // PORT: copy of ControlBase.OnInput(ref POINTER_INFO) (see sr_set_render_camera)
    pub fn cb_on_input_1<T: CbObj>(this: &Gc<T>, ptr: &mut POINTER_INFO) {
        if let Some(c) = ControlBaseVirtual::container(this.clone()) {
            ptr.caller_is_control = true;
            IUIObject::on_input(c, ptr.clone());
        }
    }

    // PORT: copy of ControlBase.OnEnable (empty body) (see sr_set_render_camera)
    pub fn cb_on_enable<T: CbObj>(_this: &Gc<T>) {}

    // PORT: copy of ControlBase.OnDisable (see sr_set_render_camera)
    pub fn cb_on_disable<T: CbObj>(this: &Gc<T>) {
        if application::is_playing() {
            if EZAnimator::exists() {
                let an = EZAnimator::instance().unwrap();
                an.stop(Some(cb(this).base.game_object().into_any()));
                an.stop(Some(this.clone().into_any()));
            }
            if cb(this).detarget_on_disable && UIManager::exists() {
                UIManager::instance().unwrap().detarget(Some(this.clone() as Gc<dyn IUIObject>));
            }
        }
    }

    /// `c is ControlBase` for a copy source given as IControl: the same object re-typed through its slot.
    pub fn icontrol_to_control_base(c: &Gc<dyn IControl>) -> Option<Gc<dyn ControlBaseVirtual>> {
        use crate::btb2::assembly_c_sharp::ui_button3d::UIButton3D;
        use crate::btb2::assembly_c_sharp::ui_list_item_container::UIListItemContainer;
        use crate::btb2::assembly_c_sharp::ui_radio_btn3d::UIRadioBtn3D;
        if let Some(g) = icontrol_downcast::<UIButton3D>(c) { return Some(g); }
        if let Some(g) = icontrol_downcast::<UIListItemContainer>(c) { return Some(g); }
        if let Some(g) = icontrol_downcast::<UIRadioBtn3D>(c) { return Some(g); }
        if let Some(g) = icontrol_downcast::<UIStateToggleBtn3D>(c) { return Some(g); }
        None
    }

    // PORT: copy of ControlBase.Copy(IControl, ControlCopyFlags) (see sr_set_render_camera)
    pub fn cb_copy_1<T: CbObj>(this: &Gc<T>, ctl: Option<Gc<dyn IControl>>, flags: ControlCopyFlags) {
        let Some(ctl) = ctl else { return };
        let Some(control_base) = icontrol_to_control_base(&ctl) else { return };
        let o = control_base.control_base();
        let me = cb(this);
        if has_flag(flags, ControlCopyFlags::Transitions) {
            let is_toggle = Gc::<UIStateToggleBtn3D>::from_any(&ControlBaseVirtual::into_any_rc(control_base.clone())).is_some();
            let src = ControlBaseVirtual::transitions(control_base.clone());
            if is_toggle || !application::is_playing() {
                let mut list: Vec<Option<Gc<EZTransitionList>>> = Vec::with_capacity(src.len());
                for _ in 0..src.len() {
                    list.push(Some(EZTransitionList::new_1()));
                }
                ControlBaseVirtual::set_transitions(this.clone(), list.clone());
                for i in 0..list.len() {
                    if let Some(t) = &src[i] {
                        t.copy_to_new_1(list[i].clone(), true);
                    }
                }
            } else {
                let dst = ControlBaseVirtual::transitions(this.clone());
                let mut j = 0;
                while j < dst.len() && j < src.len() {
                    if let Some(t) = &src[j] {
                        t.copy_to_1(dst[j].clone(), true);
                    }
                    j += 1;
                }
            }
        }
        if has_flag(flags, ControlCopyFlags::Text) {
            if me.sprite_text.is_none() {
                if let Some(ost) = o.sprite_text.clone() {
                    let (game_object, _) = scene::instantiate_live(&ost.base.game_object(), None, None, false);
                    scene::set_parent(&game_object.transform, Some(&me.base.transform()), true);
                    let ot = ost.base.transform();
                    game_object.transform.m().local_position = ot.local_position;
                    game_object.transform.m().local_scale = ot.local_scale;
                    game_object.transform.m().local_rotation = ot.local_rotation;
                }
            }
            ControlBaseVirtual::set_text(this.clone(), ControlBaseVirtual::text(control_base.clone()));
        }
        if has_flag(flags, ControlCopyFlags::Appearance) {
            if let (Some(c), Some(oc)) = (collider_of(&me.base), collider_of(&o.base)) {
                if same_collider_type(&c, &oc) {
                    match oc.shape {
                        ColliderShape::Box { center, size } => c.m().shape = ColliderShape::Box { center, size },
                        ColliderShape::Sphere { center, radius } => c.m().shape = ColliderShape::Sphere { center, radius },
                        ColliderShape::Mesh => {
                            // PORT: meshCollider.smoothSphereCollisions has no engine equivalent
                            c.m().convex = oc.convex;
                            c.set_shared_mesh(oc.mesh.clone());
                        }
                        ColliderShape::Capsule { center, radius, height, direction } => c.m().shape = ColliderShape::Capsule { center, radius, height, direction },
                    }
                    c.m().is_trigger = oc.is_trigger;
                }
            }
        }
        if has_flag(flags, ControlCopyFlags::Invocation) {
            me.change_delegate = o.change_delegate.clone();
            me.input_delegate = o.input_delegate.clone();
        }
        if has_flag(flags, ControlCopyFlags::State) || has_flag(flags, ControlCopyFlags::Appearance) {
            ControlBaseVirtual::set_container(this.clone(), ControlBaseVirtual::container(control_base.clone()));
            if application::is_playing() {
                ControlBaseVirtual::set_control_is_enabled(this.clone(), ControlBaseVirtual::control_is_enabled(control_base.clone()));
            }
        }
    }

    // ------------------------------------------------------------------ UIPanelBase base bodies

    fn pb<T: UIPanelBaseVirtual + ?Sized>(t: &Gc<T>) -> &'static mut UIPanelBase {
        unsafe { &mut *(t.m().ui_panel_base_mut() as *mut UIPanelBase) }
    }

    // PORT: copy of UIPanelBase.OnInput(POINTER_INFO) (see sr_set_render_camera)
    pub fn pb_on_input<T: UIPanelBaseVirtual + ?Sized>(this: &Gc<T>, ptr: POINTER_INFO) {
        let mut ptr = ptr;
        if let Some(c) = pb(this).container.clone() {
            ptr.caller_is_control = true;
            IUIObject::on_input(c, ptr);
        }
    }

    // PORT: copy of UIPanelBase.StartTransition(SHOW_MODE) (see sr_set_render_camera)
    pub fn pb_start_transition<T: UIPanelBaseVirtual + ?Sized>(this: &Gc<T>, mode: UIPanelManager_SHOW_MODE) {
        if !pb(this).m_started {
            UIPanelBaseVirtual::start(this.clone());
        }
        if let Some(p) = pb(this).prev_transition.clone() {
            p.stop_safe();
        }
        pb(this).prev_trans_index = mode as i32;
        if pb(this).block_input.get(mode as usize).copied().unwrap_or(false) {
            if let Some(ui) = UIManager::instance() { ui.lock_input(); }
        }
        let tl = UIPanelBaseVirtual::transitions(this.clone());
        pb(this).prev_transition = tl.and_then(|l| l.list.get(pb(this).prev_trans_index as usize).cloned().flatten());
        if pb(this).deactivate_all_on_dismiss && (mode == UIPanelManager_SHOW_MODE::BringInBack || mode == UIPanelManager_SHOW_MODE::BringInForward) {
            scene::set_active(&pb(this).base.game_object(), true);
            UIPanelBaseVirtual::start(this.clone());
        }
        if let Some(p) = pb(this).prev_transition.clone() {
            p.start();
        }
    }

    /// Field initializer `new EZTransitionList(new EZTransition[n] { new EZTransition(name), ... })`.
    pub fn transition_list(names: &[&str]) -> Option<Gc<EZTransitionList>> {
        let mut v: Vec<Option<Gc<EZTransition>>> = names.iter().map(|n| Some(EZTransition::new(n))).collect();
        Some(EZTransitionList::new(&mut v))
    }

    // ------------------------------------------------------------------ delegates

    /// `Delegate.Combine(a, b)` for single-argument delegates stored as one Rc: the combined delegate calls
    /// both in order. PORT: Rust closures have no invocation list, so `combine_parts` keeps the parts
    /// for `Delegate.Remove`.
    pub struct Multicast<A: Clone + 'static> {
        pub parts: Vec<Rc<dyn Fn(A)>>,
    }

    thread_local! {
        static MULTICAST: std::cell::RefCell<std::collections::HashMap<usize, Vec<Rc<dyn std::any::Any>>>> = std::cell::RefCell::new(std::collections::HashMap::new());
    }

    fn rc_addr<A>(r: &Rc<dyn Fn(A)>) -> usize { Rc::as_ptr(r) as *const u8 as usize }

    /// `Delegate.Combine(a, b)`.
    pub fn delegate_combine<A: Clone + 'static>(a: Option<Rc<dyn Fn(A)>>, b: Option<Rc<dyn Fn(A)>>) -> Option<Rc<dyn Fn(A)>> {
        let mut parts = delegate_parts(&a);
        parts.extend(delegate_parts(&b));
        delegate_from_parts(parts)
    }

    /// `Delegate.Remove(a, b)`: removes the last occurrence of b's invocation list from a's.
    pub fn delegate_remove<A: Clone + 'static>(a: Option<Rc<dyn Fn(A)>>, b: Option<Rc<dyn Fn(A)>>) -> Option<Rc<dyn Fn(A)>> {
        let mut parts = delegate_parts(&a);
        let rem = delegate_parts(&b);
        if rem.is_empty() {
            return a;
        }
        let n = rem.len();
        if parts.len() >= n {
            let mut i = parts.len() - n + 1;
            while i > 0 {
                i -= 1;
                if (0..n).all(|k| rc_addr(&parts[i + k]) == rc_addr(&rem[k])) {
                    parts.drain(i..i + n);
                    return delegate_from_parts(parts);
                }
            }
        }
        a
    }

    fn delegate_parts<A: Clone + 'static>(d: &Option<Rc<dyn Fn(A)>>) -> Vec<Rc<dyn Fn(A)>> {
        let Some(d) = d else { return Vec::new() };
        let key = rc_addr(d);
        let stored = MULTICAST.with(|m| m.borrow().get(&key).cloned());
        match stored {
            Some(v) => v.into_iter().filter_map(|p| p.downcast::<Rc<dyn Fn(A)>>().ok().map(|x| (*x).clone())).collect(),
            None => vec![d.clone()],
        }
    }

    fn delegate_from_parts<A: Clone + 'static>(parts: Vec<Rc<dyn Fn(A)>>) -> Option<Rc<dyn Fn(A)>> {
        match parts.len() {
            0 => None,
            1 => Some(parts[0].clone()),
            _ => {
                let call = parts.clone();
                let d: Rc<dyn Fn(A)> = Rc::new(move |a: A| {
                    for p in &call {
                        p(a.clone());
                    }
                });
                let stored: Vec<Rc<dyn std::any::Any>> = parts.into_iter().map(|p| Rc::new(p) as Rc<dyn std::any::Any>).collect();
                MULTICAST.with(|m| m.borrow_mut().insert(rc_addr(&d), stored));
                Some(d)
            }
        }
    }

}

// ---------------------------------------------------------------- base bodies the c6 snapshot lacks
// PORT: line-by-line copies of base-class bodies that UIListItem / UIPanelTab reach through C# `base.X` or
// inherit as overrides (AutoSpriteControlBase.FindOuterEdges: p4; UIRadioBtn bodies: p8). Rust trait methods
// cannot call the default they override, so these are generic over the concrete class. At merge: point them
// at the owners' shared functions.
#[allow(dead_code)]
pub mod p7base {
    use std::rc::Rc;

    use super::c6::{self, AscbObj};
    use crate::btb2::assembly_c_sharp::auto_sprite_control_base::{AutoSpriteControlBase, AutoSpriteControlBaseVirtual};
    use crate::btb2::assembly_c_sharp::c_sprite_frame::CSpriteFrame;
    use crate::btb2::assembly_c_sharp::control_copy_flags::ControlCopyFlags;
    use crate::btb2::assembly_c_sharp::ez_transition_list::EZTransitionList;
    use crate::btb2::assembly_c_sharp::igui_script_selector::IGUIScriptSelector;
    use crate::btb2::assembly_c_sharp::iui_object::IUIObject;
    use crate::btb2::assembly_c_sharp::pointer_info::{POINTER_INFO, POINTER_INFO_INPUT_EVENT, POINTER_INFO_POINTER_TYPE};
    use crate::btb2::assembly_c_sharp::sprite_root::{SpriteRoot, SpriteRootVirtual};
    use crate::btb2::assembly_c_sharp::texture_anim::TextureAnim;
    use crate::btb2::assembly_c_sharp::ui_panel_tab::UIPanelTab;
    use crate::btb2::assembly_c_sharp::ui_radio_btn::{UIRadioBtn, UIRadioBtnVirtual, UIRadioBtn_CONTROL_STATE};
    use crate::engine::application;
    use crate::engine::{Gc, Vec2};

    /// `Mathf.Min(a, b)`.
    fn mathf_min(a: f32, b: f32) -> f32 { if a < b { a } else { b } }
    /// `Mathf.Max(a, b)`.
    fn mathf_max(a: f32, b: f32) -> f32 { if a > b { a } else { b } }

    // PORT: copy of AutoSpriteControlBase.FindOuterEdges (base.FindOuterEdges() from UIListItem)
    pub fn ascb_find_outer_edges<T: AutoSpriteControlBaseVirtual + ?Sized>(this: &Gc<T>) {
        if this.sprite_root().deleted {
            return;
        }
        if !this.sprite_root().m_started {
            SpriteRootVirtual::start(this.clone());
        }
        let utl = this.sprite_root().unclipped_top_left;
        let ubr = this.sprite_root().unclipped_bottom_right;
        {
            let a = this.m().auto_sprite_control_base_mut();
            a.top_left_edge = Vec2::new(utl.x, utl.y);
            a.bottom_right_edge = Vec2::new(ubr.x, ubr.y);
        }
        let world_to_local_matrix = this.sprite_root().base.transform().world_to_local();
        if let Some(st) = this.auto_sprite_control_base().sprite_text.clone().filter(|t| !t.base.is_destroyed()) {
            let local_to_world_matrix = st.base.transform().local_to_world();
            let vector = world_to_local_matrix.transform_point3(local_to_world_matrix.transform_point3(st.unclipped_top_left()));
            let vector2 = world_to_local_matrix.transform_point3(local_to_world_matrix.transform_point3(st.unclipped_bottom_right()));
            let a = this.m().auto_sprite_control_base_mut();
            a.top_left_edge.x = mathf_min(a.top_left_edge.x, vector.x);
            a.top_left_edge.y = mathf_max(a.top_left_edge.y, vector.y);
            a.bottom_right_edge.x = mathf_max(a.bottom_right_edge.x, vector2.x);
            a.bottom_right_edge.y = mathf_min(a.bottom_right_edge.y, vector2.y);
        }
        // aggregateLayers == null: the Vec is never null (an unset C# array is the empty Vec)
        let layers = this.auto_sprite_control_base().aggregate_layers.clone();
        for i in 0..layers.len() {
            for j in 0..layers[i].len() {
                // PORT: a null layer throws NullReferenceException in C#; skipped here
                let Some(l) = layers[i][j].clone() else { continue };
                if !SpriteRoot::is_hidden(&l) && l.sprite_root().base.game_object().active_in_hierarchy() {
                    let local_to_world_matrix = l.sprite_root().base.transform().local_to_world();
                    let vector = world_to_local_matrix.transform_point3(local_to_world_matrix.transform_point3(SpriteRoot::unclipped_top_left(&l)));
                    let vector2 = world_to_local_matrix.transform_point3(local_to_world_matrix.transform_point3(SpriteRoot::unclipped_bottom_right(&l)));
                    let a = this.m().auto_sprite_control_base_mut();
                    a.top_left_edge.x = mathf_min(a.top_left_edge.x, vector.x);
                    a.top_left_edge.y = mathf_max(a.top_left_edge.y, vector.y);
                    a.bottom_right_edge.x = mathf_max(a.bottom_right_edge.x, vector2.x);
                    a.bottom_right_edge.y = mathf_min(a.bottom_right_edge.y, vector2.y);
                }
            }
        }
    }

    // ------------------------------------------------------------------ UIRadioBtn bodies (for UIPanelTab)

    /// UIRadioBtn and its subclasses (plus the interfaces the bodies cast `this` to).
    pub trait RbObj: UIRadioBtnVirtual + AscbObj {}
    impl<T: UIRadioBtnVirtual + AscbObj> RbObj for T {}

    fn rb<T: UIRadioBtnVirtual + ?Sized>(t: &Gc<T>) -> &'static mut UIRadioBtn {
        // The Gc keeps the object alive while the caller uses the reference (same contract as Gc::m).
        unsafe { &mut *(t.m().ui_radio_btn_mut() as *mut UIRadioBtn) }
    }

    fn ascb<T: AutoSpriteControlBaseVirtual + ?Sized>(t: &Gc<T>) -> &'static mut AutoSpriteControlBase {
        unsafe { &mut *(t.m().auto_sprite_control_base_mut() as *mut AutoSpriteControlBase) }
    }

    fn sr<T: SpriteRootVirtual + ?Sized>(t: &Gc<T>) -> &'static mut SpriteRoot {
        unsafe { &mut *(t.m().sprite_root_mut() as *mut SpriteRoot) }
    }

    /// `s is UIRadioBtn` / `(UIRadioBtn)s` for a SpriteRoot reference.
    pub fn as_radio_btn(s: &Gc<dyn SpriteRootVirtual>) -> Option<Gc<dyn UIRadioBtnVirtual>> {
        let a = SpriteRootVirtual::into_any_rc(s.clone());
        if let Some(g) = Gc::<UIRadioBtn>::from_any(&a) { return Some(g); }
        if let Some(g) = Gc::<UIPanelTab>::from_any(&a) { return Some(g); }
        None
    }

    /// `ptr.hitInfo.collider == base.collider`.
    fn hit_is_own_collider<T: SpriteRootVirtual + ?Sized>(this: &Gc<T>, ptr: &POINTER_INFO) -> bool {
        let own = c6::collider_of(&sr(this).base);
        match (&ptr.hit_info, &own) {
            (Some(h), Some(c)) => Gc::ptr_eq(&h.collider, c),
            (None, None) => true,
            _ => false,
        }
    }

    /// UIRadioBtn.controlIsEnabled.set.
    pub fn rb_set_control_is_enabled<T: RbObj>(this: &Gc<T>, value: bool) {
        ascb(this).m_control_is_enabled = value;
        if !value {
            UIRadioBtn::disable_me(this);
        } else {
            UIRadioBtnVirtual::set_button_state(this.clone());
        }
    }

    /// UIRadioBtn.Text.set.
    pub fn rb_set_text<T: RbObj>(this: &Gc<T>, value: String) {
        let flag = ascb(this).sprite_text.is_none();
        c6::ascb_set_text(this, value);
        if !flag || ascb(this).sprite_text.is_none() || !application::is_playing() {
            return;
        }
        let st_go = ascb(this).sprite_text.as_ref().map(|s| s.base.game_object());
        let tr = rb(this).transitions.clone();
        for i in 0..tr.len() {
            // PORT: a null transitions[i] / list[j] throws in C#; skipped here
            if let Some(t) = &tr[i] {
                for j in 0..t.list.len() {
                    if let Some(e) = &t.list[j] {
                        e.add_sub_subject(st_go.clone());
                    }
                }
            }
        }
    }

    /// UIRadioBtn.GetStateLabel.
    pub fn rb_get_state_label<T: RbObj>(this: &Gc<T>, index: i32) -> String {
        rb(this).state_labels[index as usize].clone()
    }

    /// UIRadioBtn.SetStateLabel.
    pub fn rb_set_state_label<T: RbObj>(this: &Gc<T>, index: i32, label: &str) {
        rb(this).state_labels[index as usize] = label.to_string();
        if index == rb(this).state as i32 {
            AutoSpriteControlBase::use_state_label(this, index);
        }
    }

    /// UIRadioBtn.GetTransitions.
    pub fn rb_get_transitions<T: RbObj>(this: &Gc<T>, index: i32) -> Option<Gc<EZTransitionList>> {
        if index >= rb(this).transitions.len() as i32 {
            return None;
        }
        rb(this).transitions[index as usize].clone()
    }

    /// UIRadioBtn.DrawPreTransitionUI (editor GUI).
    pub fn rb_draw_pre_transition_ui<T: RbObj>(this: &Gc<T>, _sel_state: i32, gui: Option<Gc<dyn IGUIScriptSelector>>) {
        let r = rb(this);
        if let Some(gui) = gui {
            r.script_with_method_to_invoke = gui.draw_script_selection(r.script_with_method_to_invoke.clone(), &mut r.method_to_invoke);
        }
    }

    /// UIRadioBtn.OnInput(ref POINTER_INFO).
    pub fn rb_on_input_1<T: RbObj>(this: &Gc<T>, ptr: &mut POINTER_INFO) {
        if sr(this).deleted {
            return;
        }
        if !ascb(this).m_control_is_enabled || SpriteRoot::is_hidden(this) {
            c6::ascb_on_input_1(this, ptr);
            return;
        }
        if let Some(d) = ascb(this).input_delegate.clone() {
            d(ptr);
        }
        if !ascb(this).m_control_is_enabled || SpriteRoot::is_hidden(this) {
            c6::ascb_on_input_1(this, ptr);
            return;
        }
        if !ascb(this).m_control_is_enabled || SpriteRoot::is_hidden(this) {
            c6::ascb_on_input_1(this, ptr);
            return;
        }
        if ptr.evt == rb(this).when_to_invoke {
            UIRadioBtnVirtual::set_value_2(this.clone(), true);
            if let Some(a) = rb(this).sound_to_play.clone() {
                if let Some(clip) = a.clip() { a.play_one_shot(&clip, 1.0); }
            }
            // Unity `scriptWithMethodToInvoke != null` (a destroyed script compares equal to null).
            if let Some(slot) = rb(this).script_with_method_to_invoke.clone().filter(|s| !s.c.base().is_destroyed()) {
                c6::invoke(&slot, &rb(this).method_to_invoke.clone(), rb(this).delay);
            }
        }
        match ptr.evt {
            POINTER_INFO_INPUT_EVENT::MOVE => {
                if !rb(this).disable_hover_effect {
                    UIRadioBtn::set_layer_state(this, UIRadioBtn_CONTROL_STATE::Over);
                }
            }
            POINTER_INFO_INPUT_EVENT::PRESS | POINTER_INFO_INPUT_EVENT::DRAG => {
                if !rb(this).disable_hover_effect {
                    UIRadioBtn::set_layer_state(this, UIRadioBtn_CONTROL_STATE::Active);
                }
            }
            POINTER_INFO_INPUT_EVENT::RELEASE | POINTER_INFO_INPUT_EVENT::TAP => {
                if ptr.type_ != POINTER_INFO_POINTER_TYPE::TOUCHPAD && hit_is_own_collider(this, ptr) && !rb(this).disable_hover_effect {
                    UIRadioBtn::set_layer_state(this, UIRadioBtn_CONTROL_STATE::Over);
                } else {
                    UIRadioBtn::set_layer_state(this, rb(this).state);
                }
            }
            POINTER_INFO_INPUT_EVENT::MOVE_OFF | POINTER_INFO_INPUT_EVENT::RELEASE_OFF => {
                UIRadioBtn::set_layer_state(this, rb(this).state);
            }
            _ => {}
        }
        c6::ascb_on_input_1(this, ptr);
    }

    /// UIRadioBtn.Copy(SpriteRoot, ControlCopyFlags).
    pub fn rb_copy_3<T: RbObj>(this: &Gc<T>, s: Option<Gc<dyn SpriteRootVirtual>>, flags: ControlCopyFlags) {
        c6::ascb_copy_3(this, s.clone(), flags);
        let Some(u_i_radio_btn) = s.as_ref().and_then(as_radio_btn) else { return };
        let o = u_i_radio_btn.ui_radio_btn();
        if c6::has_flag(flags, ControlCopyFlags::State) {
            rb(this).state = o.state;
            rb(this).prev_transition = o.prev_transition.clone();
            if application::is_playing() {
                UIRadioBtnVirtual::set_value_2(this.clone(), UIRadioBtnVirtual::value(u_i_radio_btn.clone()));
            }
        }
        let o = u_i_radio_btn.ui_radio_btn();
        if c6::has_flag(flags, ControlCopyFlags::Settings) {
            rb(this).group = o.group.clone();
            rb(this).default_value = o.default_value;
        }
        if c6::has_flag(flags, ControlCopyFlags::Invocation) {
            rb(this).script_with_method_to_invoke = o.script_with_method_to_invoke.clone();
            rb(this).method_to_invoke = o.method_to_invoke.clone();
            rb(this).when_to_invoke = o.when_to_invoke;
            rb(this).delay = o.delay;
        }
        if c6::has_flag(flags, ControlCopyFlags::Sound) {
            rb(this).sound_to_play = o.sound_to_play.clone();
        }
    }

    /// UIRadioBtn.DefaultFrame.get.
    pub fn rb_default_frame<T: RbObj>(this: &Gc<T>) -> Option<Gc<CSpriteFrame>> {
        let num = if !rb(this).btn_value { 1 } else { 0 };
        let st = crate::btb2::assembly_c_sharp::auto_sprite_base::AutoSpriteBaseVirtual::states(this.clone()).get(num).cloned().flatten()?;
        if st.sprite_frames.len() != 0 {
            return st.sprite_frames[0].clone();
        }
        None
    }

    /// UIRadioBtn.DefaultState.get.
    pub fn rb_default_state<T: RbObj>(this: &Gc<T>) -> Option<Gc<TextureAnim>> {
        let num = if !rb(this).btn_value { 1 } else { 0 };
        crate::btb2::assembly_c_sharp::auto_sprite_base::AutoSpriteBaseVirtual::states(this.clone()).get(num).cloned().flatten()
    }

    /// UIRadioBtn.OnDestroy (base.OnDestroy() = SpriteRoot.OnDestroy = Delete()).
    pub fn rb_on_destroy<T: RbObj>(this: &Gc<T>) {
        SpriteRootVirtual::delete(this.clone());
        if let Some(g) = rb(this).group.clone() {
            let me = this.addr();
            if let Some(p) = g.buttons.iter().position(|b| b.as_ref().map_or(false, |b| Rc::as_ptr(b) as *const u8 as usize == me)) {
                g.m().buttons.remove(p);
            }
            rb(this).group = None;
        }
    }

    /// UIRadioBtn.Awake.
    pub fn rb_awake<T: RbObj>(this: &Gc<T>) {
        c6::ascb_awake(this);
        rb(this).btn_value = rb(this).default_value;
    }

    /// UIRadioBtn.Start.
    pub fn rb_start<T: RbObj>(this: &Gc<T>) {
        if sr(this).m_started {
            return;
        }
        c6::ascb_start(this);
        let r = rb(this);
        ascb(this).aggregate_layers = vec![r.layers.clone()];
        r.state = if !AutoSpriteControlBaseVirtual::control_is_enabled(this.clone()) {
            UIRadioBtn_CONTROL_STATE::Disabled
        } else if !r.btn_value {
            UIRadioBtn_CONTROL_STATE::False
        } else {
            UIRadioBtn_CONTROL_STATE::True
        };
        if application::is_playing() {
            let go = sr(this).base.game_object();
            for i in 0..r.transitions.len() {
                if let Some(t) = r.transitions[i].clone() {
                    for j in 0..t.list.len() {
                        if let Some(e) = t.list[j].clone() {
                            e.set_main_subject(Some(go.clone()));
                            if let Some(st) = ascb(this).sprite_text.clone() {
                                e.add_sub_subject(Some(st.base.game_object()));
                            }
                        }
                    }
                }
            }
            r.state_indices = vec![0; r.layers.len() * 5];
            let mut num: usize = if !r.btn_value { 1 } else { 0 };
            num = if !ascb(this).m_control_is_enabled { 2 } else { num };
            let trs = r.transitions.clone();
            let tl_get = |i: usize, j: usize| trs.get(i).cloned().flatten().and_then(|t| t.list.get(j).cloned().flatten());
            for k in 0..r.layers.len() {
                let Some(layer) = r.layers[k].clone() else {
                    crate::error!("A null layer sprite was encountered on control \"{}\". Please fill in the layer reference, or remove the empty element.", go.name);
                    continue;
                };
                r.state_indices[k * 5] = SpriteRootVirtual::get_state_index(layer.clone(), "true");
                r.state_indices[k * 5 + 1] = SpriteRootVirtual::get_state_index(layer.clone(), "false");
                r.state_indices[k * 5 + 2] = SpriteRootVirtual::get_state_index(layer.clone(), "disabled");
                r.state_indices[k * 5 + 3] = SpriteRootVirtual::get_state_index(layer.clone(), "over");
                r.state_indices[k * 5 + 4] = SpriteRootVirtual::get_state_index(layer.clone(), "active");
                let lgo = Some(layer.sprite_root().base.game_object());
                let add = |i: usize, j: usize| { if let Some(e) = tl_get(i, j) { e.add_sub_subject(lgo.clone()); } };
                if r.state_indices[k * 5] != -1 {
                    add(0, 0);
                    add(0, 1);
                }
                if r.state_indices[k * 5 + 1] != -1 {
                    add(1, 0);
                    add(1, 1);
                }
                if r.state_indices[k * 5 + 2] != -1 {
                    add(2, 0);
                    add(2, 1);
                }
                if r.state_indices[k * 5 + num] != -1 {
                    SpriteRootVirtual::set_state(layer, r.state_indices[k * 5 + num]);
                } else {
                    SpriteRootVirtual::hide(layer, true);
                }
            }
            if c6::collider_of(&sr(this).base).is_none() {
                AutoSpriteControlBaseVirtual::add_collider(this.clone());
            }
            UIRadioBtnVirtual::set_value_1(this.clone(), r.btn_value, true);
            let parent = sr(this).base.transform().parent();
            if r.use_parent_for_grouping && parent.is_some() {
                // PORT: Transform.GetHashCode() is the transform's instance id (the same key UIRadioBtn.Start,
                // SetGroup(GameObject) and SetGroup(Transform) use, so tabs and buttons under one parent share a group).
                UIRadioBtn::set_group_2(this, parent.unwrap().get_instance_id());
            } else {
                UIRadioBtn::set_group_2(this, r.radio_group);
            }
        }
        if sr(this).managed && sr(this).m_hidden {
            SpriteRootVirtual::hide(this.clone(), true);
        }
    }

    /// UIRadioBtn.OnEnable.
    pub fn rb_on_enable<T: RbObj>(this: &Gc<T>) {
        c6::ascb_on_enable(this);
        if rb(this).state_change_while_deactivated {
            UIRadioBtnVirtual::set_button_state(this.clone());
            rb(this).state_change_while_deactivated = false;
        }
    }

    /// UIRadioBtn.InitUVs.
    pub fn rb_init_u_vs<T: RbObj>(this: &Gc<T>) {
        let r = rb(this);
        let num: i32 = if ascb(this).m_control_is_enabled { if !r.default_value { 1 } else { 0 } } else { r.states.len() as i32 - 1 };
        // PORT: states[num] out of range / null throws in C#; skipped here
        if let Some(st) = r.states.get(num as usize).cloned().flatten() {
            if st.sprite_frames.len() != 0 {
                sr(this).frame_info.copy(st.sprite_frames[0].clone());
            }
        }
        c6::sr_init_u_vs(this);
    }

    /// `(IUIObject)this` for a radio button.
    pub fn rb_as_iui_object<T: RbObj>(this: &Gc<T>) -> Gc<dyn IUIObject> {
        this.clone() as Gc<dyn IUIObject>
    }
}


// ================================================================ p8 (BTB1 compat_p8.rs)
#[allow(dead_code, unused_imports, unused_variables, unused_mut)]
pub mod p8 {
//! Helpers for the p8 (EZ GUI controls) port: UIProgressBar, UIRadioBtn, UIRadioBtn3D, UIScrollKnob, UIScrollList.
//!
//! C# `base.X()` calls: Rust trait default methods cannot be called once a class overrides them, so the
//! bodies of the base-class virtuals these controls reach through `base.` are ported here once, as generic
//! fns named after the class that declares them (sr_ = SpriteRoot, sb_ = SpriteBase, asb_ = AutoSpriteBase,
//! ascb_ = AutoSpriteControlBase, btn_ = UIButton, cb_ = ControlBase). Each is a line-by-line port of that
//! C# body; virtual calls inside go back through the trait (so they dispatch to the most derived class).
//! PORT: these duplicate the base owners' trait-default bodies; once the base files expose `base_*` fns,
//! these can forward to them.

use crate::btb2::unity_compat as uc;
use crate::btb2::assembly_c_sharp::auto_sprite::AutoSprite;
use crate::btb2::assembly_c_sharp::auto_sprite_base::{AutoSpriteBase, AutoSpriteBaseVirtual};
use crate::btb2::assembly_c_sharp::auto_sprite_control_base::{AutoSpriteControlBase, AutoSpriteControlBaseVirtual};
use crate::btb2::assembly_c_sharp::control_base::{ControlBase, ControlBaseVirtual};
use crate::btb2::assembly_c_sharp::control_copy_flags::ControlCopyFlags;
use crate::btb2::assembly_c_sharp::ez_animation::EZAnimation_EASING_TYPE;
use crate::btb2::assembly_c_sharp::ez_animator::EZAnimator;
use crate::btb2::assembly_c_sharp::ez_drag_drop_helper::EZDragDropHelper;
use crate::btb2::assembly_c_sharp::ez_transition_list::EZTransitionList;
use crate::btb2::assembly_c_sharp::i_sprite_animatable::ISpriteAnimatable;
use crate::btb2::assembly_c_sharp::i_sprite_mesh::ISpriteMesh;
use crate::btb2::assembly_c_sharp::iui_container::IUIContainer;
use crate::btb2::assembly_c_sharp::iui_object::IUIObject;
use crate::btb2::assembly_c_sharp::pointer_info::POINTER_INFO;
use crate::btb2::assembly_c_sharp::rect3d::Rect3D;
use crate::btb2::assembly_c_sharp::sprite_animation_pump::SpriteAnimationPump;
use crate::btb2::assembly_c_sharp::sprite_base::{SpriteBase, SpriteBaseVirtual};
use crate::btb2::assembly_c_sharp::sprite_mesh::SpriteMesh;
use crate::btb2::assembly_c_sharp::sprite_mesh_managed::SpriteMesh_Managed;
use crate::btb2::assembly_c_sharp::sprite_root::{SpriteRoot, SpriteRootVirtual, SpriteRoot_ANCHOR_METHOD, SpriteRoot_SPRITE_PLANE};
use crate::btb2::assembly_c_sharp::sprite_text::SpriteText;
use crate::btb2::assembly_c_sharp::texture_anim::TextureAnim;
use crate::btb2::assembly_c_sharp::ui_action_btn::UIActionBtn;
use crate::btb2::assembly_c_sharp::ui_btn_change_panel::UIBtnChangePanel;
use crate::btb2::assembly_c_sharp::ui_btn_load_scene::UIBtnLoadScene;
use crate::btb2::assembly_c_sharp::ui_btn_www::UIBtnWWW;
use crate::btb2::assembly_c_sharp::ui_button::{UIButton, UIButtonVirtual};
use crate::btb2::assembly_c_sharp::ui_list_button::UIListButton;
use crate::btb2::assembly_c_sharp::ui_list_item::UIListItem;
use crate::btb2::assembly_c_sharp::ui_manager::UIManager;
use crate::btb2::assembly_c_sharp::ui_panel_tab::UIPanelTab;
use crate::btb2::assembly_c_sharp::ui_progress_bar::UIProgressBar;
use crate::btb2::assembly_c_sharp::ui_radio_btn::UIRadioBtn;
use crate::btb2::assembly_c_sharp::ui_scroll_knob::UIScrollKnob;
use crate::btb2::assembly_c_sharp::ui_slider::UISlider;
use crate::btb2::assembly_c_sharp::ui_state_toggle_btn::UIStateToggleBtn;
use crate::btb2::assembly_c_sharp::ui_text_field::UITextField;
use crate::btb2::assembly_c_sharp::uv_animation::{UVAnimation, UVAnimationVirtual, UVAnimation_ANIM_END_ACTION};
use crate::engine::physics::{Collider, ColliderShape};
use crate::engine::render::{Camera, MeshRenderer};
use crate::engine::scene::{self, GameObject, Transform};
use crate::engine::{Gc, Quat, Vec2, Vec3, Vec4};
use crate::engine::builtin::MeshFilter;
use std::any::Any;
use std::rc::Rc;

// ------------------------------------------------------------------ field access

#[inline] pub fn sr<T: SpriteRootVirtual + ?Sized>(t: &Gc<T>) -> &mut SpriteRoot { t.m().sprite_root_mut() }
#[inline] pub fn sb<T: SpriteBaseVirtual + ?Sized>(t: &Gc<T>) -> &mut SpriteBase { t.m().sprite_base_mut() }
#[inline] pub fn asb<T: AutoSpriteBaseVirtual + ?Sized>(t: &Gc<T>) -> &mut AutoSpriteBase { t.m().auto_sprite_base_mut() }
#[inline] pub fn ascb<T: AutoSpriteControlBaseVirtual + ?Sized>(t: &Gc<T>) -> &mut AutoSpriteControlBase { t.m().auto_sprite_control_base_mut() }
#[inline] pub fn btn<T: UIButtonVirtual + ?Sized>(t: &Gc<T>) -> &mut UIButton { t.m().ui_button_mut() }
#[inline] pub fn cb<T: ControlBaseVirtual + ?Sized>(t: &Gc<T>) -> &mut ControlBase { t.m().control_base_mut() }

/// `base.gameObject` of a sprite.
pub fn sr_go<T: SpriteRootVirtual + ?Sized>(t: &Gc<T>) -> Gc<GameObject> { sr(t).base.game_object() }
/// `base.transform` of a sprite.
pub fn sr_tr<T: SpriteRootVirtual + ?Sized>(t: &Gc<T>) -> Gc<Transform> { sr(t).base.transform() }
/// `base.name` of a sprite.
pub fn sr_name<T: SpriteRootVirtual + ?Sized>(t: &Gc<T>) -> String { sr_go(t).name.clone() }

// ------------------------------------------------------------------ small Unity helpers

/// Mathf.Clamp01
pub fn clamp01(v: f32) -> f32 { if v < 0.0 { 0.0 } else if v > 1.0 { 1.0 } else { v } }
/// Mathf.Clamp
pub fn clampf(v: f32, lo: f32, hi: f32) -> f32 { if v < lo { lo } else if v > hi { hi } else { v } }
/// Mathf.Approximately (Unity 4): `Abs(b - a) < Max(1E-06f * Max(Abs(a), Abs(b)), Mathf.Epsilon * 8f)`, where
/// Mathf.Epsilon is float.Epsilon (the smallest denormal, 1.401298E-45f), so the floor is 1.121039E-44f, not
/// 8 * f32::EPSILON (machine epsilon).
pub fn approximately(a: f32, b: f32) -> bool { (b - a).abs() < (1e-6f32 * a.abs().max(b.abs())).max(f32::from_bits(1) * 8.0) }
/// `(flags & f) == f`
pub fn has_flag(flags: ControlCopyFlags, f: ControlCopyFlags) -> bool { (flags as i32) & (f as i32) == (f as i32) }

/// UnityEngine.Plane methods (uc::Plane is the plain struct): `new Plane(inNormal, inPoint)`.
pub fn plane_new(normal: Vec3, point: Vec3) -> uc::Plane {
    let n = normal.normalize_or_zero();
    uc::Plane { normal: n, distance: -n.dot(point) }
}
/// Plane.SetNormalAndPosition
pub fn plane_set_normal_and_position(p: &mut uc::Plane, normal: Vec3, point: Vec3) {
    p.normal = normal.normalize_or_zero();
    p.distance = -p.normal.dot(point);
}
/// Plane.GetDistanceToPoint
pub fn plane_get_distance_to_point(p: &uc::Plane, point: Vec3) -> f32 { p.normal.dot(point) + p.distance }
/// Plane.Raycast (Unity 4 formula).
pub fn plane_raycast(p: &uc::Plane, ray: &uc::Ray, enter: &mut f32) -> bool {
    let a = ray.direction.dot(p.normal);
    let num = -ray.origin.dot(p.normal) - p.distance;
    if approximately(a, 0.0) {
        *enter = 0.0;
        return false;
    }
    *enter = num / a;
    *enter > 0.0
}
/// Ray.GetPoint
pub fn ray_get_point(ray: &uc::Ray, d: f32) -> Vec3 { ray.origin + ray.direction * d }

/// `(SpriteMesh)m_spriteMesh` / `m_spriteMesh is SpriteMesh`: ISpriteMesh has no into_any_rc, so the concrete
/// type is checked through `dyn Any` upcasting and the Rc is re-typed.
pub fn mesh_as<M: Any>(m: &Gc<dyn ISpriteMesh>) -> Option<Gc<M>> {
    let any: &dyn Any = &**m;
    if !any.is::<M>() {
        return None;
    }
    let raw = Rc::into_raw(m.0.clone()) as *const core::cell::UnsafeCell<M>;
    // SAFETY: the value behind the Rc is an UnsafeCell<M> (checked above); the Rc keeps its count.
    Some(Gc(unsafe { Rc::from_raw(raw) }))
}

/// Writes the four uv2 entries of a sprite mesh in place (C# `Vector2[] uvs = m_spriteMesh.uvs2; uvs[i] = ..`).
/// PORT: ISpriteMesh.uvs2 returns a copy in Rust, so the array is written on the concrete mesh.
pub fn mesh_set_uvs2(m: &Gc<dyn ISpriteMesh>, v: [Vec2; 4]) {
    if let Some(sm) = mesh_as::<SpriteMesh>(m) {
        let s = sm.m();
        if s.m_uvs2.len() < 4 { s.m_uvs2.resize(4, Vec2::ZERO); }
        s.m_uvs2[..4].copy_from_slice(&v);
    } else if let Some(sm) = mesh_as::<SpriteMesh_Managed>(m) {
        let s = sm.m();
        if s.m_uvs2.len() < 4 { s.m_uvs2.resize(4, Vec2::ZERO); }
        s.m_uvs2[..4].copy_from_slice(&v);
    }
}

/// `base.collider` (Unity's first Collider component on the GameObject).
pub fn collider_of(go: &Gc<GameObject>) -> Option<Gc<Collider>> { go.get_component::<Collider>() }
/// `collider is BoxCollider`
pub fn is_box(c: &Option<Gc<Collider>>) -> bool { c.as_ref().map(|c| c.is_box()).unwrap_or(false) }
/// `((BoxCollider)collider).size`
pub fn box_size(c: &Gc<Collider>) -> Vec3 { if let ColliderShape::Box { size, .. } = c.shape { size } else { Vec3::ZERO } }
/// `((BoxCollider)collider).size = v`
pub fn set_box_size(c: &Gc<Collider>, v: Vec3) { if let ColliderShape::Box { size, .. } = &mut c.m().shape { *size = v; } }
/// `(BoxCollider)gameObject.AddComponent(typeof(BoxCollider))` (Unity's default box: center 0, size 1).
pub fn add_box_collider(go: &Gc<GameObject>) -> Gc<Collider> { scene::add_component(go, Collider::new_box(Vec3::ZERO, Vec3::ONE)) }

/// `obj as AutoSpriteBase` for a sprite reference (subclass list as in AutoSpriteBase::dyn_from_slot).
pub fn any_as_asb(a: &Rc<dyn Any>) -> Option<Gc<dyn AutoSpriteBaseVirtual>> {
    if let Some(g) = Gc::<AutoSprite>::from_any(a) { return Some(g); }
    any_as_ascb(a).map(|g| g as Gc<dyn AutoSpriteBaseVirtual>)
}
/// `obj as SpriteBase`
pub fn any_as_sb(a: &Rc<dyn Any>) -> Option<Gc<dyn SpriteBaseVirtual>> { any_as_asb(a).map(|g| g as Gc<dyn SpriteBaseVirtual>) }
/// `obj as AutoSpriteControlBase`
pub fn any_as_ascb(a: &Rc<dyn Any>) -> Option<Gc<dyn AutoSpriteControlBaseVirtual>> {
    if let Some(g) = Gc::<UIButton>::from_any(a) { return Some(g); }
    if let Some(g) = Gc::<UIActionBtn>::from_any(a) { return Some(g); }
    if let Some(g) = Gc::<UIBtnChangePanel>::from_any(a) { return Some(g); }
    if let Some(g) = Gc::<UIBtnLoadScene>::from_any(a) { return Some(g); }
    if let Some(g) = Gc::<UIBtnWWW>::from_any(a) { return Some(g); }
    if let Some(g) = Gc::<UIListItem>::from_any(a) { return Some(g); }
    if let Some(g) = Gc::<UIListButton>::from_any(a) { return Some(g); }
    if let Some(g) = Gc::<UIScrollKnob>::from_any(a) { return Some(g); }
    if let Some(g) = Gc::<UIProgressBar>::from_any(a) { return Some(g); }
    if let Some(g) = Gc::<UIRadioBtn>::from_any(a) { return Some(g); }
    if let Some(g) = Gc::<UIPanelTab>::from_any(a) { return Some(g); }
    if let Some(g) = Gc::<UISlider>::from_any(a) { return Some(g); }
    if let Some(g) = Gc::<UIStateToggleBtn>::from_any(a) { return Some(g); }
    if let Some(g) = Gc::<UITextField>::from_any(a) { return Some(g); }
    None
}

/// Registers a method EZ GUI controls name in `methodToInvoke` (engine/messages.rs method table; the BTB1
/// methods are registered in btb1/messages.rs):
/// `register_invoke(crate::engine::gc::any_type_id::<MyScript>(), "OnClick", |s| ...)`.
pub fn register_invoke(type_id: std::any::TypeId, method: &str, f: fn(&crate::engine::scene::CompSlot)) {
    crate::engine::messages::register_method_id(type_id, "MonoBehaviour", method, std::rc::Rc::new(move |s, _| f(s)));
}
/// `scriptWithMethodToInvoke.Invoke(methodToInvoke, delay)`: an engine delayed call by name (unknown methods
/// log Unity's "Trying to Invoke method" error).
pub fn mono_invoke(script: &crate::engine::scene::CompSlot, method: &str, delay: f32) {
    crate::engine::messages::invoke(script.c.base(), method, delay);
}

/// `audio.PlayOneShot(audio.clip)`
pub fn play_one_shot_own_clip(a: &Gc<crate::engine::audio::AudioSource>) {
    if let Some(clip) = a.clip() { a.play_one_shot(&clip, 1.0); }
}

/// `EZAnimator.instance.Stop(obj)` guarded by `EZAnimator.Exists()` (callers check Exists).
pub fn ez_animator_stop(obj: uc::Object) {
    if let Some(a) = EZAnimator::instance() { a.stop(obj); }
}

// ================================================================== SpriteRoot

pub fn sr_render_camera<T: SpriteRootVirtual>(t: &Gc<T>) -> Option<Gc<Camera>> { sr(t).render_camera.clone() }

pub fn sr_set_render_camera<T: SpriteRootVirtual>(t: &Gc<T>, value: Option<Gc<Camera>>) {
    sr(t).render_camera = value.clone();
    t.clone().set_camera_1(value);
}

pub fn sr_clipping_rect<T: SpriteRootVirtual>(t: &Gc<T>) -> Rect3D { sr(t).clipping_rect.clone() }

pub fn sr_set_clipping_rect<T: SpriteRootVirtual>(t: &Gc<T>, value: Rect3D) {
    if !sr(t).ignore_clipping {
        sr(t).clipping_rect = value;
        let w2l = sr_tr(t).world_to_local();
        sr(t).local_clip_rect = Rect3D::mult_fast_1(sr(t).clipping_rect.clone(), w2l).get_rect();
        sr(t).clipped = true;
        SpriteRoot::calc_size(t);
        t.clone().update_u_vs();
    }
}

pub fn sr_clipped<T: SpriteRootVirtual>(t: &Gc<T>) -> bool { sr(t).clipped }

pub fn sr_set_clipped<T: SpriteRootVirtual>(t: &Gc<T>, value: bool) {
    if !sr(t).ignore_clipping {
        if value && !sr(t).clipped {
            sr(t).clipped = true;
            SpriteRoot::calc_size(t);
        } else if sr(t).clipped {
            t.clone().unclip();
        }
    }
}

pub fn sr_awake<T: SpriteRootVirtual>(t: &Gc<T>) {
    sr(t).screen_size.x = 0.0;
    sr(t).screen_size.y = 0.0;
    if sr_name(t).ends_with("(Clone)") {
        sr(t).is_clone = true;
    }
    if !sr(t).managed {
        let mesh_filter = sr_go(t).get_component::<MeshFilter>();
        if let Some(mesh_filter) = mesh_filter {
            sr(t).old_mesh = mesh_filter.shared_mesh();
            mesh_filter.set_shared_mesh(None);
        }
        SpriteRoot::add_mesh(t);
    } else if let Some(manager) = sr(t).manager.clone() {
        manager.add_sprite_1(Some(t.clone() as Gc<dyn SpriteRootVirtual>));
    } else {
        crate::error!("Managed sprite \"{}\" has not been assigned to a SpriteManager!", sr_name(t));
    }
}

pub fn sr_start<T: SpriteRootVirtual>(t: &Gc<T>) {
    sr(t).m_started = true;
    if !sr(t).managed {
        if crate::engine::application::is_playing() {
            if !sr(t).is_clone {
                // PORT: UnityEngine.Object.Destroy(oldMesh): meshes are reference counted; dropping the
                // last reference below frees it.
            }
            sr(t).old_mesh = None;
        }
    } else if sr(t).m_sprite_mesh.is_some() {
        t.clone().init();
    }
    if sr(t).persistent {
        crate::engine::assets::dont_destroy_on_load(&sr_go(t));
        if let Some(m) = sr(t).m_sprite_mesh.clone() {
            if let Some(sm) = mesh_as::<SpriteMesh>(&m) {
                sm.set_persistent();
            }
        }
    }
    if sr(t).m_sprite_mesh.is_none() && !sr(t).managed {
        SpriteRoot::add_mesh(t);
    }
    SpriteRoot::calc_size_units_per_uv(t);
    if let Some(m) = sr(t).m_sprite_mesh.clone() {
        if let Some(tex) = m.texture() {
            SpriteRoot::set_pixel_to_uv_1(t, Some(tex));
        }
    }
    if sr(t).render_camera.is_none() {
        sr(t).render_camera = Camera::main();
    }
    let rc = sr(t).render_camera.clone();
    t.clone().set_camera_1(rc);
    if sr(t).clipped {
        t.clone().update_u_vs();
    }
    if sr(t).hide_at_start {
        t.clone().hide(true);
    }
}

pub fn sr_init<T: SpriteRootVirtual>(t: &Gc<T>) {
    sr(t).screen_placer = sr_go(t).get_component::<crate::btb2::assembly_c_sharp::ez_screen_placement::EZScreenPlacement>();
    if let Some(sp) = sr(t).screen_placer.clone() {
        sp.set_camera_1(sr(t).render_camera.clone());
    }
    if let Some(m) = sr(t).m_sprite_mesh.clone() {
        if sr(t).persistent && !sr(t).managed {
            // PORT: DontDestroyOnLoad(((SpriteMesh)m_spriteMesh).mesh): meshes are assets, not scene objects.
        }
        if let Some(tex) = m.clone().texture() {
            SpriteRoot::set_pixel_to_uv_1(t, Some(tex));
        }
        m.init();
    }
    if !crate::engine::application::is_playing() {
        SpriteRoot::calc_size_units_per_uv(t);
    }
}

pub fn sr_clear<T: SpriteRootVirtual>(t: &Gc<T>) {
    sr(t).billboarded = false;
    t.clone().set_color(Vec4::ONE);
    sr(t).offset = Vec3::ZERO;
}

pub fn sr_copy<T: SpriteRootVirtual>(t: &Gc<T>, s: Option<Gc<dyn SpriteRootVirtual>>) {
    let s = match s { Some(s) => s, None => return };
    if !sr(t).managed {
        let smesh = SpriteRoot::sprite_mesh(&s);
        if sr(t).m_sprite_mesh.is_some() && smesh.is_some() {
            if let Some(sm) = mesh_as::<SpriteMesh>(sr(t).m_sprite_mesh.as_ref().unwrap()) {
                sm.set_material(smesh.unwrap().material());
            }
        } else if !s.sprite_root().managed {
            let src = s.sprite_root().base.game_object().get_component::<MeshRenderer>();
            let dst = sr_go(t).get_component::<MeshRenderer>();
            if let (Some(src), Some(dst)) = (src, dst) {
                dst.m().set_shared_material(src.shared_material());
            }
        }
    }
    sr(t).draw_layer = s.sprite_root().draw_layer;
    if s.sprite_root().render_camera.is_some() {
        t.clone().set_camera_1(s.sprite_root().render_camera.clone());
    }
    if sr(t).render_camera.is_none() {
        sr(t).render_camera = Camera::main();
    }
    if let Some(m) = sr(t).m_sprite_mesh.clone() {
        if let Some(tex) = m.clone().texture() {
            SpriteRoot::set_pixel_to_uv_1(t, Some(tex));
        } else if !sr(t).managed {
            if let Some(sm) = mesh_as::<SpriteMesh>(&m) {
                let mat = sr_go(t).get_component::<MeshRenderer>().and_then(|r| r.shared_material());
                sm.set_material(mat);
            }
            SpriteRoot::set_pixel_to_uv_1(t, m.texture());
        }
    }
    let o = s.sprite_root().clone();
    let r = sr(t);
    r.plane = o.plane;
    r.winding = o.winding;
    r.offset = o.offset;
    r.anchor = o.anchor;
    r.bleed_compensation = o.bleed_compensation;
    r.auto_resize = o.auto_resize;
    r.pixel_perfect = o.pixel_perfect;
    r.ignore_clipping = o.ignore_clipping;
    r.uv_rect = o.uv_rect;
    r.scale_factor = o.scale_factor;
    r.top_left_offset = o.top_left_offset;
    r.bottom_right_offset = o.bottom_right_offset;
    r.width = o.width;
    r.height = o.height;
    t.clone().set_color(o.color);
}

pub fn sr_init_uvs<T: SpriteRootVirtual>(t: &Gc<T>) {
    sr(t).uv_rect = sr(t).frame_info.uvs;
}

pub fn sr_delete<T: SpriteRootVirtual>(t: &Gc<T>) {
    sr(t).deleted = true;
    if !sr(t).managed && crate::engine::application::is_playing() {
        if let Some(m) = SpriteRoot::sprite_mesh(t) {
            if let Some(sm) = mesh_as::<SpriteMesh>(&m) {
                // PORT: Object.Destroy(mesh): dropping the reference frees it.
                sm.set_mesh(None);
            }
        }
    }
}

pub fn sr_on_enable<T: SpriteRootVirtual>(t: &Gc<T>) {
    if sr(t).managed && sr(t).manager.is_some() && sr(t).m_started {
        let s_prite_frame = sr(t).frame_info.clone();
        sr(t).manager.clone().unwrap().add_sprite_1(Some(t.clone() as Gc<dyn SpriteRootVirtual>));
        sr(t).frame_info = s_prite_frame;
        sr(t).uv_rect = sr(t).frame_info.uvs;
        SpriteRoot::set_bleed_compensation(t);
    } else if let Some(saved) = sr(t).saved_manager.clone() {
        saved.add_sprite_1(Some(t.clone() as Gc<dyn SpriteRootVirtual>));
    }
}

pub fn sr_on_disable<T: SpriteRootVirtual>(t: &Gc<T>) {
    if sr(t).managed && sr(t).manager.is_some() {
        sr(t).saved_manager = sr(t).manager.clone();
        sr(t).manager.clone().unwrap().remove_sprite(Some(t.clone() as Gc<dyn SpriteRootVirtual>));
    }
}

pub fn sr_on_destroy<T: SpriteRootVirtual>(t: &Gc<T>) { t.clone().delete(); }

pub fn sr_set_size<T: SpriteRootVirtual>(t: &Gc<T>, w: f32, h: f32) {
    if sr(t).m_sprite_mesh.is_some() {
        sr(t).width = w;
        sr(t).height = h;
        SpriteRoot::calc_size_units_per_uv(t);
        let (width, height) = (sr(t).width, sr(t).height);
        match sr(t).plane {
            SpriteRoot_SPRITE_PLANE::XY => SpriteRoot::set_size_xy(t, width, height),
            SpriteRoot_SPRITE_PLANE::XZ => SpriteRoot::set_size_xz(t, width, height),
            SpriteRoot_SPRITE_PLANE::YZ => SpriteRoot::set_size_yz(t, width, height),
        }
        if let Some(d) = sr(t).resized_delegate.clone() {
            d(sr(t).width, sr(t).height, Some(t.clone() as Gc<dyn SpriteRootVirtual>));
        }
    }
}

pub fn sr_truncate_right<T: SpriteRootVirtual>(t: &Gc<T>, pct: f32) {
    sr(t).tl_truncate.x = 1.0;
    sr(t).br_truncate.x = clamp01(pct);
    if sr(t).br_truncate.x < 1.0 || sr(t).tl_truncate.y < 1.0 || sr(t).br_truncate.y < 1.0 {
        sr(t).truncated = true;
        t.clone().update_u_vs();
        SpriteRoot::calc_size(t);
    } else {
        t.clone().untruncate();
    }
}

pub fn sr_truncate_left<T: SpriteRootVirtual>(t: &Gc<T>, pct: f32) {
    sr(t).tl_truncate.x = clamp01(pct);
    sr(t).br_truncate.x = 1.0;
    if sr(t).tl_truncate.x < 1.0 || sr(t).tl_truncate.y < 1.0 || sr(t).br_truncate.y < 1.0 {
        sr(t).truncated = true;
        t.clone().update_u_vs();
        SpriteRoot::calc_size(t);
    } else {
        t.clone().untruncate();
    }
}

pub fn sr_truncate_top<T: SpriteRootVirtual>(t: &Gc<T>, pct: f32) {
    sr(t).tl_truncate.y = clamp01(pct);
    sr(t).br_truncate.y = 1.0;
    if sr(t).tl_truncate.y < 1.0 || sr(t).tl_truncate.x < 1.0 || sr(t).br_truncate.x < 1.0 {
        sr(t).truncated = true;
        t.clone().update_u_vs();
        SpriteRoot::calc_size(t);
    } else {
        t.clone().untruncate();
    }
}

pub fn sr_truncate_bottom<T: SpriteRootVirtual>(t: &Gc<T>, pct: f32) {
    sr(t).tl_truncate.y = 1.0;
    sr(t).br_truncate.y = clamp01(pct);
    if sr(t).br_truncate.y < 1.0 || sr(t).tl_truncate.x < 1.0 || sr(t).br_truncate.x < 1.0 {
        sr(t).truncated = true;
        t.clone().update_u_vs();
        SpriteRoot::calc_size(t);
    } else {
        t.clone().untruncate();
    }
}

pub fn sr_untruncate<T: SpriteRootVirtual>(t: &Gc<T>) {
    sr(t).tl_truncate.x = 1.0;
    sr(t).tl_truncate.y = 1.0;
    sr(t).br_truncate.x = 1.0;
    sr(t).br_truncate.y = 1.0;
    sr(t).truncated = false;
    sr(t).uv_rect = sr(t).frame_info.uvs;
    SpriteRoot::set_bleed_compensation(t);
    SpriteRoot::calc_size(t);
}

pub fn sr_unclip<T: SpriteRootVirtual>(t: &Gc<T>) {
    if !sr(t).ignore_clipping {
        sr(t).left_clip_pct = 1.0;
        sr(t).right_clip_pct = 1.0;
        sr(t).top_clip_pct = 1.0;
        sr(t).bottom_clip_pct = 1.0;
        sr(t).clipped = false;
        sr(t).uv_rect = sr(t).frame_info.uvs;
        SpriteRoot::set_bleed_compensation(t);
        SpriteRoot::calc_size(t);
    }
}

pub fn sr_set_color<T: SpriteRootVirtual>(t: &Gc<T>, c: Vec4) {
    sr(t).color = c;
    if let Some(m) = sr(t).m_sprite_mesh.clone() {
        m.update_colors(sr(t).color);
    }
}

pub fn sr_set_camera<T: SpriteRootVirtual>(t: &Gc<T>, c: Option<Gc<Camera>>) {
    let c = match c { Some(c) if sr(t).m_started => c, _ => return };
    let ct = c.base.transform();
    let plane = plane_new(ct.forward(), ct.position());
    if !crate::engine::application::is_playing() {
        sr(t).screen_size.x = c.pixel_width() as f32;
        sr(t).screen_size.y = c.pixel_height() as f32;
        if sr(t).screen_size.x != 0.0 {
            sr(t).render_camera = Some(c.clone());
            if let Some(sp) = sr(t).screen_placer.clone() {
                sp.set_camera_1(sr(t).render_camera.clone());
            }
            let distance_to_point = plane_get_distance_to_point(&plane, sr_tr(t).position());
            sr(t).world_units_per_screen_pixel = c.screen_to_world_point(Vec3::new(0.0, 1.0, distance_to_point)).distance(c.screen_to_world_point(Vec3::new(0.0, 0.0, distance_to_point)));
            if !sr(t).hide_at_start {
                SpriteRoot::calc_size(t);
            }
        }
    } else {
        sr(t).render_camera = Some(c.clone());
        sr(t).screen_size.x = c.pixel_width() as f32;
        sr(t).screen_size.y = c.pixel_height() as f32;
        if let Some(sp) = sr(t).screen_placer.clone() {
            sp.set_camera_1(sr(t).render_camera.clone());
        }
        let distance_to_point = plane_get_distance_to_point(&plane, sr_tr(t).position());
        sr(t).world_units_per_screen_pixel = c.screen_to_world_point(Vec3::new(0.0, 1.0, distance_to_point)).distance(c.screen_to_world_point(Vec3::new(0.0, 0.0, distance_to_point)));
        SpriteRoot::calc_size(t);
    }
}

pub fn sr_hide<T: SpriteRootVirtual>(t: &Gc<T>, tf: bool) {
    if let Some(m) = sr(t).m_sprite_mesh.clone() {
        m.hide(tf);
    }
    sr(t).m_hidden = tf;
}

// ================================================================== SpriteBase

pub fn sb_awake<T: SpriteBaseVirtual>(t: &Gc<T>) { sr_awake(t); }

pub fn sb_start<T: SpriteBaseVirtual>(t: &Gc<T>) {
    sr_start(t);
    if let Some(m) = sr(t).m_sprite_mesh.clone() {
        m.set_use_uv2(sb(t).crossfade_frames);
    }
}

pub fn sb_clear<T: SpriteBaseVirtual>(t: &Gc<T>) {
    sr_clear(t);
    sb(t).anim_complete_delegate = None;
}

pub fn sb_delete<T: SpriteBaseVirtual>(t: &Gc<T>) {
    // BTB2 SpriteBase.Delete: if (animating) { RemoveFromAnimatedList(); animating = true; } base.Delete();
    if sb(t).animating {
        t.clone().remove_from_animated_list();
        sb(t).animating = true;
    }
    sr_delete(t);
}

pub fn sb_on_disable<T: SpriteBaseVirtual>(t: &Gc<T>) {
    sr_on_disable(t);
    if sb(t).animating {
        t.clone().remove_from_animated_list();
        sb(t).animating = true;
    }
}

pub fn sb_on_enable<T: SpriteBaseVirtual>(t: &Gc<T>) {
    sr_on_enable(t);
    if crate::engine::application::is_playing() && sb(t).animating {
        sb(t).animating = false;
        t.clone().add_to_animated_list();
    }
}

pub fn sb_copy<T: SpriteBaseVirtual>(t: &Gc<T>, s: Option<Gc<dyn SpriteRootVirtual>>) {
    sr_copy(t, s.clone());
    if let Some(s) = s {
        if let Some(sprite_base) = any_as_sb(&s.into_any_rc()) {
            sb(t).default_anim = sprite_base.sprite_base().default_anim;
            sb(t).play_anim_on_start = sprite_base.sprite_base().play_anim_on_start;
        }
    }
}

pub fn sb_hide<T: SpriteBaseVirtual>(t: &Gc<T>, tf: bool) {
    sr_hide(t, tf);
    if tf {
        SpriteBase::pause_anim(t);
    }
}

// ================================================================== AutoSpriteBase

pub fn asb_awake<T: AutoSpriteBaseVirtual>(t: &Gc<T>) {
    sb_awake(t);
    let states = t.clone().states();
    asb(t).animations = Vec::with_capacity(states.len());
    for i in 0..states.len() {
        let a = UVAnimation::new_1();
        UVAnimation::set_anim_1(&a, states[i].clone(), i as i32);
        asb(t).animations.push(Some(a as Gc<dyn UVAnimationVirtual>));
    }
}

pub fn asb_clear<T: AutoSpriteBaseVirtual>(t: &Gc<T>) {
    sb_clear(t);
    if asb(t).cur_anim.is_some() {
        SpriteBase::pause_anim(t);
        asb(t).cur_anim = None;
    }
}

pub fn asb_copy<T: AutoSpriteBaseVirtual>(t: &Gc<T>, s: Option<Gc<dyn SpriteRootVirtual>>) {
    sb_copy(t, s.clone());
    let s = match s { Some(s) => s, None => return };
    let auto_sprite_base = match any_as_asb(&s.into_any_rc()) { Some(a) => a, None => return };
    if SpriteRoot::sprite_mesh(&auto_sprite_base).is_some() {
        let src = auto_sprite_base.auto_sprite_base().animations.clone();
        if src.len() > 0 {
            asb(t).animations = src.iter().map(|a| a.as_ref().and_then(|a| UVAnimation::clone_1(a))).collect();
        }
    } else {
        // C#: `else if (States != null)` (this object's States; never null for the EZ GUI classes)
        let st = auto_sprite_base.clone().states();
        asb(t).animations = Vec::with_capacity(st.len());
        for j in 0..st.len() {
            let a = UVAnimation::new_1();
            UVAnimation::set_anim_1(&a, st[j].clone(), j as i32);
            asb(t).animations.push(Some(a as Gc<dyn UVAnimationVirtual>));
        }
    }
}

pub fn asb_step_anim<T: AutoSpriteBaseVirtual>(t: &Gc<T>, time: f32) -> bool {
    let cur_anim = match asb(t).cur_anim.clone() { Some(a) => a, None => return false };
    sb(t).time_since_last_frame += time.max(0.0);
    sb(t).frames_to_advance = sb(t).time_since_last_frame / sb(t).time_between_anim_frames;
    if sb(t).frames_to_advance < 1.0 {
        if sb(t).crossfade_frames {
            t.clone().set_color(Vec4::new(1.0, 1.0, 1.0, 1.0 - sb(t).frames_to_advance));
        }
        return true;
    }
    while sb(t).frames_to_advance >= 1.0 {
        let cur_anim = asb(t).cur_anim.clone().unwrap_or(cur_anim.clone());
        let mut fi = sr(t).frame_info.clone();
        let got = UVAnimation::get_next_frame(&cur_anim, &mut fi);
        sr(t).frame_info = fi;
        if got {
            sb(t).frames_to_advance -= 1.0;
            sb(t).time_since_last_frame -= sb(t).time_between_anim_frames;
            continue;
        }
        if sb(t).crossfade_frames {
            t.clone().set_color(Vec4::ONE);
        }
        match cur_anim.uv_animation().on_anim_end {
            UVAnimation_ANIM_END_ACTION::Do_Nothing => {
                SpriteBase::pause_anim(t);
                sr(t).uv_rect = sr(t).frame_info.uvs;
                SpriteRoot::set_bleed_compensation(t);
                if sr(t).auto_resize || sr(t).pixel_perfect {
                    SpriteRoot::calc_size(t);
                }
            }
            UVAnimation_ANIM_END_ACTION::Revert_To_Static => {
                SpriteBase::revert_to_static(t);
            }
            UVAnimation_ANIM_END_ACTION::Play_Default_Anim => {
                if let Some(d) = sb(t).anim_complete_delegate.clone() {
                    d(Some(t.clone() as Gc<dyn SpriteBaseVirtual>));
                }
                let da = sb(t).default_anim;
                t.clone().play_anim(da);
                return false;
            }
            UVAnimation_ANIM_END_ACTION::Hide => {
                t.clone().hide(true);
            }
            UVAnimation_ANIM_END_ACTION::Deactivate => {
                scene::set_active(&sr_go(t), false);
            }
            UVAnimation_ANIM_END_ACTION::Destroy => {
                if let Some(d) = sb(t).anim_complete_delegate.clone() {
                    d(Some(t.clone() as Gc<dyn SpriteBaseVirtual>));
                }
                t.clone().delete();
                scene::destroy(&sr_go(t));
            }
        }
        if let Some(d) = sb(t).anim_complete_delegate.clone() {
            d(Some(t.clone() as Gc<dyn SpriteBaseVirtual>));
        }
        if !sb(t).animating {
            asb(t).cur_anim = None;
        }
        return false;
    }
    if sb(t).crossfade_frames {
        let cur_anim = asb(t).cur_anim.clone().unwrap_or(cur_anim.clone());
        let cur_position = UVAnimation::get_cur_position(&cur_anim);
        let step_direction = UVAnimation::step_direction(&cur_anim);
        let mut nfi = sb(t).next_frame_info.clone();
        UVAnimation::get_next_frame(&cur_anim, &mut nfi);
        sb(t).next_frame_info = nfi;
        if let Some(m) = sr(t).m_sprite_mesh.clone() {
            let uvs2 = sb(t).next_frame_info.uvs;
            mesh_set_uvs2(&m, [
                Vec2::new(uvs2.x_min(), uvs2.y_max()),
                Vec2::new(uvs2.x_min(), uvs2.y_min()),
                Vec2::new(uvs2.x_max(), uvs2.y_min()),
                Vec2::new(uvs2.x_max(), uvs2.y_max()),
            ]);
        }
        UVAnimation::set_current_frame(&cur_anim, cur_position);
        UVAnimation::set_step_direction(&cur_anim, step_direction);
        t.clone().set_color(Vec4::new(1.0, 1.0, 1.0, 1.0 - sb(t).frames_to_advance));
    }
    sr(t).uv_rect = sr(t).frame_info.uvs;
    SpriteRoot::set_bleed_compensation(t);
    if sr(t).auto_resize || sr(t).pixel_perfect {
        SpriteRoot::calc_size(t);
    } else if sr(t).anchor == SpriteRoot_ANCHOR_METHOD::TEXTURE_OFFSET {
        let (w, h) = (sr(t).width, sr(t).height);
        t.clone().set_size(w, h);
    }
    true
}

pub fn asb_play_anim<T: AutoSpriteBaseVirtual>(t: &Gc<T>, index: i32) {
    if index >= asb(t).animations.len() as i32 {
        crate::error!("ERROR: Animation index {} is out of bounds!", index);
    } else {
        let a = asb(t).animations[index as usize].clone();
        AutoSpriteBase::play_anim_2(t, a, 0);
    }
}

pub fn asb_play_anim_1<T: AutoSpriteBaseVirtual>(t: &Gc<T>, name: &str) { AutoSpriteBase::play_anim_5(t, name, 0); }

pub fn asb_play_anim_in_reverse<T: AutoSpriteBaseVirtual>(t: &Gc<T>, index: i32) {
    if index >= asb(t).animations.len() as i32 {
        crate::error!("ERROR: Animation index {} is out of bounds!", index);
    } else {
        let a = asb(t).animations[index as usize].clone();
        AutoSpriteBase::play_anim_in_reverse_2(t, a);
    }
}

pub fn asb_play_anim_in_reverse_1<T: AutoSpriteBaseVirtual>(t: &Gc<T>, name: &str) {
    for i in 0..asb(t).animations.len() {
        let a = asb(t).animations[i].clone();
        if let Some(a) = a {
            if a.uv_animation().name == name {
                UVAnimation::play_in_reverse(&a);
                AutoSpriteBase::play_anim_in_reverse_2(t, Some(a));
                return;
            }
        }
    }
    crate::error!("ERROR: Animation \"{}\" not found!", name);
}

pub fn asb_stop_anim<T: AutoSpriteBaseVirtual>(t: &Gc<T>) {
    t.clone().remove_from_animated_list();
    if let Some(a) = asb(t).cur_anim.clone() {
        UVAnimation::reset(&a);
    }
    SpriteBase::revert_to_static(t);
}

pub fn asb_add_to_animated_list<T: AutoSpriteBaseVirtual + ISpriteAnimatable>(t: &Gc<T>) {
    if !sb(t).animating && crate::engine::application::is_playing() && sr_go(t).active_in_hierarchy() {
        sb(t).animating = true;
        SpriteAnimationPump::add(Some(t.clone() as Gc<dyn ISpriteAnimatable>));
    }
}

pub fn asb_remove_from_animated_list<T: AutoSpriteBaseVirtual + ISpriteAnimatable>(t: &Gc<T>) {
    SpriteAnimationPump::remove(Some(t.clone() as Gc<dyn ISpriteAnimatable>));
    sb(t).animating = false;
}

/// AutoSpriteBase.GetDefaultPixelSize: editor-only (called by the sprite builder with asset-database
/// delegates). PORT: the checks are ported; the Texture2D load goes through `loader`, which returns a
/// UnityEngine_Object stub here, so the size falls back to the material path that has no texture size
/// accessor either: returns zero (never called at runtime).
pub fn asb_get_default_pixel_size<T: AutoSpriteBaseVirtual>(t: &Gc<T>) -> Vec2 {
    let default_state = t.clone().default_state();
    let default_frame = t.clone().default_frame();
    let default_state = match default_state { Some(d) => d, None => return Vec2::ZERO };
    if default_state.frame_gui_ds.len() == 0 {
        return Vec2::ZERO;
    }
    if default_frame.is_none() {
        crate::warn!("Sprite \"{}\" does not seem to have been built to an atlas yet.", sr_name(t));
        return Vec2::ZERO;
    }
    Vec2::ZERO
}

pub fn asb_get_state_index<T: AutoSpriteBaseVirtual>(t: &Gc<T>, state_name: &str) -> i32 {
    let anims = asb(t).animations.clone();
    for i in 0..anims.len() {
        if let Some(a) = &anims[i] {
            if a.uv_animation().name.to_lowercase() == state_name.to_lowercase() {
                return i as i32;
            }
        }
    }
    -1
}

pub fn asb_set_state<T: AutoSpriteBaseVirtual>(t: &Gc<T>, index: i32) { t.clone().play_anim(index); }

// ================================================================== AutoSpriteControlBase

/// Iterates `aggregateLayers[i][j]` (null rows skipped like C#).
fn ascb_layers<T: AutoSpriteControlBaseVirtual>(t: &Gc<T>) -> Vec<Option<Gc<dyn SpriteRootVirtual>>> {
    ascb(t).aggregate_layers.iter().flat_map(|row| row.iter().cloned()).collect()
}

pub fn ascb_text<T: AutoSpriteControlBaseVirtual>(t: &Gc<T>) -> String { ascb(t).text.clone().unwrap_or_default() }

pub fn ascb_set_text<T: AutoSpriteControlBaseVirtual + crate::btb2::assembly_c_sharp::i_control::IControl>(t: &Gc<T>, value: String) {
    ascb(t).text = Some(value);
    if ascb(t).sprite_text.is_none() {
        if ascb(t).text.as_deref() == Some("") {
            return;
        }
        let uim = match UIManager::instance() {
            Some(u) => u,
            None => {
                crate::warn!("Warning: No UIManager exists in the scene. A UIManager with a default font is required to automatically add text to a control.");
                return;
            }
        };
        if uim.default_font.is_none() {
            crate::warn!("Warning: No default font defined.  A UIManager object with a default font is required to automatically add text to a control.");
            return;
        }
        let game_object = GameObject::new("");
        game_object.m().layer = sr_go(t).layer;
        scene::set_parent(&game_object.transform, Some(&sr_tr(t)), true);
        game_object.transform.m().local_position = Vec3::ZERO;
        game_object.transform.m().local_rotation = Quat::IDENTITY;
        game_object.m().name = "control_text".to_string();
        let mesh_renderer = scene::add_component(&game_object, MeshRenderer::empty());
        mesh_renderer.m().set_shared_material(uim.default_font_material.clone());
        let st = scene::add_component(&game_object, SpriteText::default());
        ascb(t).sprite_text = Some(st.clone());
        st.m().font = uim.default_font.clone();
        st.m().offset_z = ascb(t).text_offset_z;
        st.set_persistent(sr(t).persistent);
        st.set_parent(Some(t.clone() as Gc<dyn crate::btb2::assembly_c_sharp::i_control::IControl>));
        st.m().anchor = ascb(t).default_text_anchor;
        st.m().alignment = ascb(t).default_text_alignment;
        st.m().pixel_perfect = true;
        st.set_camera_1(sr(t).render_camera.clone());
        if crate::engine::application::is_playing() {
            st.set_persistent(sr(t).persistent);
        }
        st.start();
    }
    let st = ascb(t).sprite_text.clone().unwrap();
    st.set_text(ascb(t).text.clone().unwrap_or_default());
    ascb(t).text = Some(st.text());
    if ascb(t).include_text_in_auto_collider {
        <T as AutoSpriteControlBaseVirtual>::update_collider(t.clone());
    }
}

pub fn ascb_set_clipped<T: AutoSpriteControlBaseVirtual>(t: &Gc<T>, value: bool) {
    if sr(t).ignore_clipping {
        return;
    }
    sr_set_clipped(t, value);
    if let Some(st) = ascb(t).sprite_text.clone() {
        st.set_clipped(value);
    }
    for l in ascb_layers(t) {
        if let Some(l) = l { l.set_clipped(value); }
    }
    t.clone().update_collider();
}

pub fn ascb_set_clipping_rect<T: AutoSpriteControlBaseVirtual>(t: &Gc<T>, value: Rect3D) {
    if sr(t).ignore_clipping {
        return;
    }
    sr_set_clipping_rect(t, value.clone());
    if let Some(st) = ascb(t).sprite_text.clone() {
        st.set_clipping_rect(value.clone());
    }
    for l in ascb_layers(t) {
        if let Some(l) = l { l.set_clipping_rect(value.clone()); }
    }
    t.clone().update_collider();
}

pub fn ascb_render_camera<T: AutoSpriteControlBaseVirtual>(t: &Gc<T>) -> Option<Gc<Camera>> { sr_render_camera(t) }

pub fn ascb_set_render_camera<T: AutoSpriteControlBaseVirtual>(t: &Gc<T>, value: Option<Gc<Camera>>) {
    sr_set_render_camera(t, value.clone());
    if let Some(st) = ascb(t).sprite_text.clone() {
        st.set_render_camera(value);
    }
}

pub fn ascb_container<T: AutoSpriteControlBaseVirtual>(t: &Gc<T>) -> Option<Gc<dyn IUIContainer>> { ascb(t).container.clone() }

pub fn ascb_set_container<T: AutoSpriteControlBaseVirtual>(t: &Gc<T>, value: Option<Gc<dyn IUIContainer>>) {
    if let Some(container) = ascb(t).container.clone() {
        for l in ascb_layers(t) {
            if let Some(l) = l { container.clone().remove_child(Some(l.sprite_root().base.game_object())); }
        }
        if let Some(st) = ascb(t).sprite_text.clone() {
            container.remove_child(Some(st.base.game_object()));
        }
    }
    if let Some(value) = value.clone() {
        for l in ascb_layers(t) {
            if let Some(l) = l { value.clone().add_child(Some(l.sprite_root().base.game_object())); }
        }
        if let Some(st) = ascb(t).sprite_text.clone() {
            value.add_child(Some(st.base.game_object()));
        }
    }
    ascb(t).container = value;
}

pub fn ascb_init<T: AutoSpriteControlBaseVirtual>(t: &Gc<T>) {
    ascb(t).null_camera = sr(t).render_camera.is_none();
    sr_init(t);
}

pub fn ascb_start<T: AutoSpriteControlBaseVirtual + crate::btb2::assembly_c_sharp::i_control::IControl>(t: &Gc<T>) {
    sb_start(t);
    if UIManager::exists() {
        let uim = UIManager::instance().unwrap();
        if ascb(t).null_camera && uim.ui_cameras.len() > 0 {
            let cam = uim.ui_cameras[0].as_ref().and_then(|c| c.camera.clone());
            t.clone().set_camera_1(cam);
        }
        if crate::engine::application::is_playing() {
            if ascb(t).cancel_drag_easing == EZAnimation_EASING_TYPE::Default {
                ascb(t).cancel_drag_easing = uim.cancel_drag_easing;
            }
            if ascb(t).cancel_drag_duration == -1.0 {
                ascb(t).cancel_drag_duration = uim.cancel_drag_duration;
            }
            if ascb(t).drag_offset.is_nan() {
                ascb(t).drag_offset = uim.default_drag_offset;
            }
        }
    }
    if let Some(st) = ascb(t).sprite_text.clone() {
        st.set_persistent(sr(t).persistent);
        st.set_parent(Some(t.clone() as Gc<dyn crate::btb2::assembly_c_sharp::i_control::IControl>));
    }
}

pub fn ascb_truncate_top<T: AutoSpriteControlBaseVirtual>(t: &Gc<T>, pct: f32) {
    sr_truncate_top(t, pct);
    for l in ascb_layers(t) { if let Some(l) = l { l.truncate_top(pct); } }
}
pub fn ascb_truncate_bottom<T: AutoSpriteControlBaseVirtual>(t: &Gc<T>, pct: f32) {
    sr_truncate_bottom(t, pct);
    for l in ascb_layers(t) { if let Some(l) = l { l.truncate_bottom(pct); } }
}
pub fn ascb_truncate_left<T: AutoSpriteControlBaseVirtual>(t: &Gc<T>, pct: f32) {
    sr_truncate_left(t, pct);
    for l in ascb_layers(t) { if let Some(l) = l { l.truncate_left(pct); } }
}
pub fn ascb_truncate_right<T: AutoSpriteControlBaseVirtual>(t: &Gc<T>, pct: f32) {
    sr_truncate_right(t, pct);
    for l in ascb_layers(t) { if let Some(l) = l { l.truncate_right(pct); } }
}
pub fn ascb_untruncate<T: AutoSpriteControlBaseVirtual>(t: &Gc<T>) {
    sr_untruncate(t);
    for l in ascb_layers(t) { if let Some(l) = l { l.untruncate(); } }
}

pub fn ascb_unclip<T: AutoSpriteControlBaseVirtual>(t: &Gc<T>) {
    if sr(t).ignore_clipping {
        return;
    }
    sr_unclip(t);
    if let Some(st) = ascb(t).sprite_text.clone() {
        st.unclip();
    }
    for l in ascb_layers(t) { if let Some(l) = l { l.unclip(); } }
    t.clone().update_collider();
}

pub fn ascb_set_camera<T: AutoSpriteControlBaseVirtual>(t: &Gc<T>, c: Option<Gc<Camera>>) {
    sr_set_camera(t, c.clone());
    if let Some(st) = ascb(t).sprite_text.clone() {
        st.set_camera_1(c);
    }
    if sr(t).pixel_perfect {
        t.clone().update_collider();
    }
}

pub fn ascb_hide<T: AutoSpriteControlBaseVirtual>(t: &Gc<T>, tf: bool) {
    if !sr(t).m_started {
        t.clone().start();
    }
    let col = collider_of(&sr_go(t));
    if !SpriteRoot::is_hidden(t) && tf {
        if is_box(&col) && crate::engine::application::is_playing() {
            let c = col.clone().unwrap();
            ascb(t).saved_collider_size = box_size(&c);
            set_box_size(&c, Vec3::ZERO);
        }
    } else if SpriteRoot::is_hidden(t) && !tf && is_box(&col) {
        set_box_size(col.as_ref().unwrap(), ascb(t).saved_collider_size);
    }
    sb_hide(t, tf);
    for l in ascb_layers(t) { if let Some(l) = l { l.hide(tf); } }
    if let Some(st) = ascb(t).sprite_text.clone() {
        st.hide(tf);
    }
    if !tf {
        t.clone().update_collider();
    }
}

/// AutoSpriteControlBase.Copy(SpriteRoot s): `Copy(s, ControlCopyFlags.All)` (virtual).
pub fn ascb_copy<T: AutoSpriteControlBaseVirtual>(t: &Gc<T>, s: Option<Gc<dyn SpriteRootVirtual>>) {
    t.clone().copy_3(s, ControlCopyFlags::All);
}

pub fn ascb_copy_3<T: AutoSpriteControlBaseVirtual>(t: &Gc<T>, s: Option<Gc<dyn SpriteRootVirtual>>, flags: ControlCopyFlags) {
    let s = match s { Some(s) => s, None => return };
    let playing = crate::engine::application::is_playing();
    if has_flag(flags, ControlCopyFlags::Appearance) {
        if playing && SpriteRoot::started(&s) {
            asb_copy(t, Some(s.clone()));
        } else {
            t.clone().copy_all(Some(s.clone()));
        }
        if any_as_ascb(&s.clone().into_any_rc()).is_none() {
            if sr(t).auto_resize || sr(t).pixel_perfect {
                SpriteRoot::calc_size(t);
            } else {
                t.clone().set_size(s.sprite_root().width, s.sprite_root().height);
            }
            SpriteRoot::set_bleed_compensation(t);
            return;
        }
    }
    let any = s.clone().into_any_rc();
    let other = match any_as_ascb(&any) { Some(o) => o, None => return };
    if has_flag(flags, ControlCopyFlags::Transitions) {
        if Gc::<UIStateToggleBtn>::from_any(&any).is_some() || !playing {
            let src = other.clone().transitions();
            // C# `if (Transitions != null)`: a null array is an empty Vec here.
            let mut v: Vec<Option<Gc<EZTransitionList>>> = Vec::with_capacity(src.len());
            for i in 0..src.len() {
                let tl = EZTransitionList::new_1();
                if let Some(st) = &src[i] { st.copy_to_new_1(Some(tl.clone()), true); }
                v.push(Some(tl));
            }
            t.clone().set_transitions(v);
        } else {
            let mine = t.clone().transitions();
            let src = other.clone().transitions();
            let mut j = 0;
            while j < mine.len() && j < src.len() {
                if let Some(st) = &src[j] { st.copy_to_1(mine[j].clone(), true); }
                j += 1;
            }
        }
    }
    let o = other.auto_sprite_control_base().clone();
    if has_flag(flags, ControlCopyFlags::Text) {
        if ascb(t).sprite_text.is_none() && o.sprite_text.is_some() {
            let ost = o.sprite_text.clone().unwrap();
            if let Some(game_object) = uc::instantiate(&ost.base.game_object()) {
                scene::set_parent(&game_object.transform, Some(&sr_tr(t)), true);
                let otr = ost.base.transform();
                game_object.transform.m().local_position = otr.local_position;
                game_object.transform.m().local_scale = otr.local_scale;
                game_object.transform.m().local_rotation = otr.local_rotation;
            }
        }
        if let Some(st) = ascb(t).sprite_text.clone() {
            st.copy(o.sprite_text.clone());
        }
        ascb(t).text = o.text.clone();
        ascb(t).text_offset_z = o.text_offset_z;
        ascb(t).include_text_in_auto_collider = o.include_text_in_auto_collider;
    }
    if has_flag(flags, ControlCopyFlags::Data) {
        ascb(t).data = o.data.clone();
    }
    if has_flag(flags, ControlCopyFlags::Appearance) {
        let ocol = collider_of(&other.sprite_root().base.game_object());
        if let Some(ocol) = ocol {
            let go = sr_go(t);
            // BTB2 dropped BTB1's `if (base.collider == null) { AddComponent(...); customCollider = ...; }` here.
            let col = match collider_of(&go) {
                Some(c) => c,
                // PORT: base.collider.GetType() on a null collider throws NullReferenceException in C#, which
                // ends Copy here; the port returns instead of crashing.
                None => return,
            };
            if std::mem::discriminant(&col.shape) == std::mem::discriminant(&ocol.shape) {
                match ocol.shape.clone() {
                    ColliderShape::Box { center, size } => { col.m().shape = ColliderShape::Box { center, size }; }
                    ColliderShape::Sphere { center, radius } => { col.m().shape = ColliderShape::Sphere { center, radius }; }
                    ColliderShape::Capsule { center, radius, height, direction } => {
                        col.m().shape = ColliderShape::Capsule { center, radius, height, direction };
                    }
                    _ => {
                        // MeshCollider: smoothSphereCollisions has no equivalent here.
                        col.m().convex = ocol.convex;
                        col.m().mesh = ocol.mesh.clone();
                    }
                }
                col.m().is_trigger = ocol.is_trigger;
            }
        } else if playing {
            let go = sr_go(t);
            let col = collider_of(&go);
            let (w, h) = (sr(t).width, sr(t).height);
            if col.is_none() && w != 0.0 && h != 0.0 && !w.is_nan() && !h.is_nan() {
                let box_collider3 = add_box_collider(&go);
                set_box_size(&box_collider3, Vec3::new(other.sprite_root().width, other.sprite_root().height, 0.001));
                box_collider3.m().set_center(SpriteRoot::get_center_point(&other));
                box_collider3.m().is_trigger = true;
            } else if is_box(&col) {
                let box_collider4 = col.unwrap();
                set_box_size(&box_collider4, Vec3::new(other.sprite_root().width, other.sprite_root().height, 0.001));
                box_collider4.m().set_center(SpriteRoot::get_center_point(&other));
            } else if let Some(c) = col {
                if let ColliderShape::Sphere { radius, .. } = &mut c.m().shape {
                    *radius = other.sprite_root().width.max(other.sprite_root().height);
                    c.m().set_center(SpriteRoot::get_center_point(&other));
                }
            }
        }
    }
    if has_flag(flags, ControlCopyFlags::DragDrop) {
        ascb(t).is_draggable = o.is_draggable;
        ascb(t).drag_offset = o.drag_offset;
        ascb(t).cancel_drag_easing = o.cancel_drag_easing;
        ascb(t).cancel_drag_duration = o.cancel_drag_duration;
    }
    if has_flag(flags, ControlCopyFlags::Settings) {
        ascb(t).detarget_on_disable = o.detarget_on_disable;
    }
    if has_flag(flags, ControlCopyFlags::Invocation) {
        ascb(t).change_delegate = o.change_delegate.clone();
        ascb(t).input_delegate = o.input_delegate.clone();
    }
    if !has_flag(flags, ControlCopyFlags::State) && !has_flag(flags, ControlCopyFlags::Appearance) {
        return;
    }
    <T as AutoSpriteControlBaseVirtual>::set_container(t.clone(), other.clone().container());
    if playing {
        <T as AutoSpriteControlBaseVirtual>::set_control_is_enabled(t.clone(), other.clone().control_is_enabled());
        t.clone().hide(SpriteRoot::is_hidden(&other));
    }
    if let Some(cur) = asb(t).cur_anim.clone() {
        if cur.uv_animation().index == -1 {
            if let Some(oc) = other.auto_sprite_base().cur_anim.clone() {
                asb(t).cur_anim = UVAnimation::clone_1(&oc);
            }
            let c = asb(t).cur_anim.clone();
            AutoSpriteBase::play_anim_3(t, c);
        } else {
            t.clone().set_state(cur.uv_animation().index);
        }
    } else {
        t.clone().set_state(0);
    }
}

pub fn ascb_awake<T: AutoSpriteControlBaseVirtual + IUIObject>(t: &Gc<T>) {
    asb_awake(t);
    if ascb(t).drag_drop_helper.is_none() {
        ascb(t).drag_drop_helper = Some(EZDragDropHelper::new(Some(t.clone() as Gc<dyn IUIObject>)));
    } else {
        ascb(t).drag_drop_helper.clone().unwrap().m().host = Some(t.clone() as Gc<dyn IUIObject>);
    }
    if collider_of(&sr_go(t)).is_some() {
        ascb(t).custom_collider = true;
    }
    t.clone().init();
    let w = t.downgrade();
    SpriteBase::add_sprite_resized_delegate(t, Some(Rc::new(move |nw: f32, nh: f32, s: Option<Gc<dyn SpriteRootVirtual>>| {
        if let Some(t) = w.upgrade() { AutoSpriteControlBase::on_resize(&t, nw, nh, s); }
    })));
}

pub fn ascb_on_enable<T: AutoSpriteControlBaseVirtual>(t: &Gc<T>) {
    sb_on_enable(t);
    if sr(t).managed && sr(t).m_sprite_mesh.is_some() && sr(t).m_hidden {
        sr(t).m_sprite_mesh.clone().unwrap().hide(true);
    }
}

pub fn ascb_on_disable<T: AutoSpriteControlBaseVirtual + IUIObject>(t: &Gc<T>) {
    sb_on_disable(t);
    if crate::engine::application::is_playing() {
        if EZAnimator::exists() {
            ez_animator_stop(Some(sr_go(t).into_any()));
            ez_animator_stop(Some(t.clone().into_any()));
        }
        if ascb(t).detarget_on_disable && UIManager::exists() {
            UIManager::instance().unwrap().detarget(Some(t.clone() as Gc<dyn IUIObject>));
        }
    }
}

pub fn ascb_on_input_1<T: AutoSpriteControlBaseVirtual>(t: &Gc<T>, ptr: &mut POINTER_INFO) {
    if let Some(c) = <T as AutoSpriteControlBaseVirtual>::container(t.clone()) {
        ptr.caller_is_control = true;
        c.on_input(ptr.clone());
    }
}

pub fn ascb_add_collider<T: AutoSpriteControlBaseVirtual>(t: &Gc<T>) {
    if !ascb(t).custom_collider && crate::engine::application::is_playing() && sr(t).m_started {
        let box_collider = add_box_collider(&sr_go(t));
        box_collider.m().is_trigger = true;
        if SpriteRoot::is_hidden(t) {
            set_box_size(&box_collider, Vec3::ZERO);
        } else {
            t.clone().update_collider();
        }
    }
}

pub fn ascb_update_collider<T: AutoSpriteControlBaseVirtual>(t: &Gc<T>) {
    let col = collider_of(&sr_go(t));
    if sr(t).deleted || sr(t).m_sprite_mesh.is_none() || !is_box(&col) || SpriteRoot::is_hidden(t) || ascb(t).custom_collider {
        return;
    }
    let vertices = sr(t).m_sprite_mesh.clone().unwrap().vertices();
    let mut vector = vertices[1];
    let mut vector2 = vertices[3];
    if ascb(t).include_text_in_auto_collider && ascb(t).sprite_text.is_some() {
        let st = ascb(t).sprite_text.clone().unwrap();
        let local_to_world_matrix = st.base.transform().local_to_world();
        let world_to_local_matrix = sr_tr(t).world_to_local();
        let vector3 = world_to_local_matrix.transform_point3(local_to_world_matrix.transform_point3(st.top_left()));
        let vector4 = world_to_local_matrix.transform_point3(local_to_world_matrix.transform_point3(st.bottom_right()));
        if vector4.x - vector3.x > 0.0 && vector3.y - vector4.y > 0.0 {
            vector.x = vector.x.min(vector3.x);
            vector.y = vector.y.min(vector4.y);
            vector2.x = vector2.x.max(vector4.x);
            vector2.y = vector2.y.max(vector3.y);
        }
    }
    let box_collider = col.unwrap();
    set_box_size(&box_collider, vector2 - vector);
    let size = box_size(&box_collider);
    box_collider.m().set_center(vector + size * 0.5);
    box_collider.m().is_trigger = true;
}

/// `(M)c` / `c is M` for an IControl reference (same re-typing as `mesh_as`).
pub fn icontrol_as<M: Any>(c: &Gc<dyn crate::btb2::assembly_c_sharp::i_control::IControl>) -> Option<Gc<M>> {
    let any: &dyn Any = &**c;
    if !any.is::<M>() {
        return None;
    }
    let raw = Rc::into_raw(c.0.clone()) as *const core::cell::UnsafeCell<M>;
    // SAFETY: the value behind the Rc is an UnsafeCell<M> (checked above); the Rc keeps its count.
    Some(Gc(unsafe { Rc::from_raw(raw) }))
}

// ================================================================== ControlBase

pub fn cb_go<T: ControlBaseVirtual + ?Sized>(t: &Gc<T>) -> Gc<GameObject> { cb(t).base.game_object() }
pub fn cb_tr<T: ControlBaseVirtual + ?Sized>(t: &Gc<T>) -> Gc<Transform> { cb(t).base.transform() }

pub fn cb_text<T: ControlBaseVirtual>(t: &Gc<T>) -> String { cb(t).text.clone() }

pub fn cb_set_text<T: ControlBaseVirtual + crate::btb2::assembly_c_sharp::i_control::IControl>(t: &Gc<T>, value: String) {
    cb(t).text = value;
    if cb(t).sprite_text.is_none() {
        if cb(t).text == "" {
            return;
        }
        let uim = match UIManager::instance() {
            Some(u) => u,
            None => {
                crate::warn!("Warning: No UIManager exists in the scene. A UIManager with a default font is required to automatically add text to a control.");
                return;
            }
        };
        if uim.default_font.is_none() {
            crate::warn!("Warning: No default font defined.  A UIManager object with a default font is required to automatically add text to a control.");
            return;
        }
        let game_object = GameObject::new("");
        game_object.m().layer = cb_go(t).layer;
        scene::set_parent(&game_object.transform, Some(&cb_tr(t)), true);
        game_object.transform.m().local_position = Vec3::ZERO;
        game_object.transform.m().local_rotation = Quat::IDENTITY;
        game_object.m().name = "control_text".to_string();
        let mesh_renderer = scene::add_component(&game_object, MeshRenderer::empty());
        mesh_renderer.m().set_shared_material(uim.default_font_material.clone());
        let st = scene::add_component(&game_object, SpriteText::default());
        cb(t).sprite_text = Some(st.clone());
        st.m().font = uim.default_font.clone();
        st.m().offset_z = cb(t).text_offset_z;
        st.set_parent(Some(t.clone() as Gc<dyn crate::btb2::assembly_c_sharp::i_control::IControl>));
        st.m().anchor = cb(t).default_text_anchor;
        st.m().alignment = cb(t).default_text_alignment;
        st.m().pixel_perfect = true;
        st.start();
    }
    let st = cb(t).sprite_text.clone().unwrap();
    st.set_text(cb(t).text.clone());
    cb(t).text = st.text();
    if cb(t).include_text_in_auto_collider {
        <T as ControlBaseVirtual>::update_collider(t.clone());
    }
}

pub fn cb_awake<T: ControlBaseVirtual + IUIObject>(t: &Gc<T>) {
    if collider_of(&cb_go(t)).is_some() {
        cb(t).custom_collider = true;
    }
    if cb(t).drag_drop_helper.is_none() {
        cb(t).drag_drop_helper = Some(EZDragDropHelper::new(Some(t.clone() as Gc<dyn IUIObject>)));
    } else {
        cb(t).drag_drop_helper.clone().unwrap().m().host = Some(t.clone() as Gc<dyn IUIObject>);
    }
}

pub fn cb_start<T: ControlBaseVirtual + crate::btb2::assembly_c_sharp::i_control::IControl>(t: &Gc<T>) {
    if let Some(st) = cb(t).sprite_text.clone() {
        st.set_parent(Some(t.clone() as Gc<dyn crate::btb2::assembly_c_sharp::i_control::IControl>));
    }
    if UIManager::exists() && crate::engine::application::is_playing() {
        let uim = UIManager::instance().unwrap();
        if cb(t).cancel_drag_easing == EZAnimation_EASING_TYPE::Default {
            cb(t).cancel_drag_easing = uim.cancel_drag_easing;
        }
        if cb(t).cancel_drag_duration == -1.0 {
            cb(t).cancel_drag_duration = uim.cancel_drag_duration;
        }
        if cb(t).drag_offset.is_nan() {
            cb(t).drag_offset = uim.default_drag_offset;
        }
    }
}

pub fn cb_on_input_1<T: ControlBaseVirtual>(t: &Gc<T>, ptr: &mut POINTER_INFO) {
    if let Some(c) = <T as ControlBaseVirtual>::container(t.clone()) {
        ptr.caller_is_control = true;
        c.on_input(ptr.clone());
    }
}

pub fn cb_on_enable<T: ControlBaseVirtual>(_t: &Gc<T>) {}

pub fn cb_on_destroy<T: ControlBaseVirtual>(t: &Gc<T>) { cb(t).deleted = true; }

/// ControlBase.Copy(IControl): `Copy(ctl, ControlCopyFlags.All)` (virtual).
pub fn cb_copy<T: ControlBaseVirtual>(t: &Gc<T>, ctl: Option<Gc<dyn crate::btb2::assembly_c_sharp::i_control::IControl>>) {
    <T as ControlBaseVirtual>::copy_1(t.clone(), ctl, ControlCopyFlags::All);
}
// ================================================================== UIButton

pub fn any_as_btn(a: &Rc<dyn Any>) -> Option<Gc<dyn UIButtonVirtual>> {
    if let Some(g) = Gc::<UIButton>::from_any(a) { return Some(g); }
    if let Some(g) = Gc::<UIActionBtn>::from_any(a) { return Some(g); }
    if let Some(g) = Gc::<UIBtnChangePanel>::from_any(a) { return Some(g); }
    if let Some(g) = Gc::<UIBtnLoadScene>::from_any(a) { return Some(g); }
    if let Some(g) = Gc::<UIBtnWWW>::from_any(a) { return Some(g); }
    if let Some(g) = Gc::<UIListItem>::from_any(a) { return Some(g); }
    if let Some(g) = Gc::<UIListButton>::from_any(a) { return Some(g); }
    if let Some(g) = Gc::<UIScrollKnob>::from_any(a) { return Some(g); }
    None
}

/// UIButton.OnInput(ref POINTER_INFO) for classes deriving from UIButton.
pub fn uibutton_on_input<T: UIButtonVirtual + IUIObject>(t: &Gc<T>, ptr: &mut POINTER_INFO) {
    use crate::btb2::assembly_c_sharp::pointer_info::{POINTER_INFO_INPUT_EVENT as E, POINTER_INFO_POINTER_TYPE};
    use crate::btb2::assembly_c_sharp::ui_button::UIButton_CONTROL_STATE as S;
    if sr(t).deleted {
        return;
    }
    if !ascb(t).m_control_is_enabled || SpriteRoot::is_hidden(t) {
        ascb_on_input_1(t, ptr);
        return;
    }
    if let Some(d) = ascb(t).input_delegate.clone() {
        d(ptr);
    }
    if !ascb(t).m_control_is_enabled || SpriteRoot::is_hidden(t) {
        ascb_on_input_1(t, ptr);
        return;
    }
    match ptr.evt {
        E::MOVE => {
            if btn(t).m_ctrl_state != S::OVER {
                <T as UIButtonVirtual>::set_control_state(t.clone(), S::OVER);
                if let Some(a) = btn(t).sound_on_over.clone() {
                    play_one_shot_own_clip(&a);
                }
            }
        }
        E::PRESS | E::DRAG => {
            <T as UIButtonVirtual>::set_control_state(t.clone(), S::ACTIVE);
        }
        E::RELEASE | E::TAP => {
            let own = collider_of(&sr_go(t));
            let hit = ptr.hit_info.as_ref().map(|h| h.collider.clone());
            let same = match (&hit, &own) { (Some(a), Some(b)) => Gc::ptr_eq(a, b), (None, None) => true, _ => false };
            if ptr.type_ != POINTER_INFO_POINTER_TYPE::TOUCHPAD && same {
                <T as UIButtonVirtual>::set_control_state(t.clone(), S::OVER);
            } else {
                <T as UIButtonVirtual>::set_control_state(t.clone(), S::NORMAL);
            }
        }
        E::MOVE_OFF | E::RELEASE_OFF => {
            <T as UIButtonVirtual>::set_control_state(t.clone(), S::NORMAL);
        }
        _ => {}
    }
    ascb_on_input_1(t, ptr);
    if btn(t).repeat {
        if btn(t).m_ctrl_state != S::ACTIVE {
            return;
        }
    } else if ptr.evt != btn(t).when_to_invoke {
        return;
    }
    if ptr.evt == btn(t).when_to_invoke {
        if let Some(a) = btn(t).sound_on_click.clone() {
            play_one_shot_own_clip(&a);
        }
    }
    // Unity `scriptWithMethodToInvoke != null` (a destroyed script compares equal to null).
    if let Some(s) = btn(t).script_with_method_to_invoke.clone().filter(|s| !s.c.base().is_destroyed()) {
        let (m, d) = (btn(t).method_to_invoke.clone(), btn(t).delay);
        mono_invoke(&s, &m, d);
    }
    if let Some(d) = ascb(t).change_delegate.clone() {
        d(Some(t.clone() as Gc<dyn IUIObject>));
    }
}

/// UIButton.Copy(SpriteRoot s, ControlCopyFlags flags) for classes deriving from UIButton.
pub fn uibutton_copy_3<T: UIButtonVirtual>(t: &Gc<T>, s: Option<Gc<dyn SpriteRootVirtual>>, flags: ControlCopyFlags) {
    ascb_copy_3(t, s.clone(), flags);
    let s = match s { Some(s) => s, None => return };
    let u_i_button = match any_as_btn(&s.into_any_rc()) { Some(b) => b, None => return };
    if has_flag(flags, ControlCopyFlags::State) {
        btn(t).prev_transition = btn(&u_i_button).prev_transition.clone();
        if crate::engine::application::is_playing() {
            let cs = btn(&u_i_button).m_ctrl_state;
            <T as UIButtonVirtual>::set_control_state(t.clone(), cs);
        }
    }
    if has_flag(flags, ControlCopyFlags::Invocation) {
        btn(t).script_with_method_to_invoke = btn(&u_i_button).script_with_method_to_invoke.clone();
        btn(t).method_to_invoke = btn(&u_i_button).method_to_invoke.clone();
        btn(t).when_to_invoke = btn(&u_i_button).when_to_invoke;
        btn(t).delay = btn(&u_i_button).delay;
    }
    if has_flag(flags, ControlCopyFlags::Sound) {
        btn(t).sound_on_over = btn(&u_i_button).sound_on_over.clone();
        btn(t).sound_on_click = btn(&u_i_button).sound_on_click.clone();
    }
    if has_flag(flags, ControlCopyFlags::Settings) {
        btn(t).repeat = btn(&u_i_button).repeat;
    }
}
// ================================================================== C# multicast delegates

/// C# `Delegate.Combine` / `Delegate.Remove` for the port's single-Rc delegate fields.
/// A combined delegate is a new Rc that calls its parts in order; the parts are kept in a side
/// table (keyed by the combined Rc's address, validated with a Weak) so Remove can take one out.
pub trait Multicast: 'static {
    fn build(parts: Vec<Rc<Self>>) -> Rc<Self>;
}

thread_local! {
    static MC_TABLE: std::cell::RefCell<std::collections::HashMap<usize, Box<dyn Any>>> = Default::default();
}

fn mc_addr<F: ?Sized>(r: &Rc<F>) -> usize { Rc::as_ptr(r) as *const u8 as usize }

fn mc_parts<F: ?Sized + Multicast>(d: &Option<Rc<F>>) -> Vec<Rc<F>> {
    let d = match d { Some(d) => d, None => return Vec::new() };
    let key = mc_addr(d);
    let found = MC_TABLE.with(|t| {
        t.borrow().get(&key).and_then(|b| b.downcast_ref::<(std::rc::Weak<F>, Vec<Rc<F>>)>()).and_then(|(w, v)| {
            match w.upgrade() { Some(live) if mc_addr(&live) == key => Some(v.clone()), _ => None }
        })
    });
    found.unwrap_or_else(|| vec![d.clone()])
}

fn mc_make<F: ?Sized + Multicast>(parts: Vec<Rc<F>>) -> Option<Rc<F>> {
    match parts.len() {
        0 => None,
        1 => Some(parts[0].clone()),
        _ => {
            let r = F::build(parts.clone());
            let key = mc_addr(&r);
            MC_TABLE.with(|t| { t.borrow_mut().insert(key, Box::new((Rc::downgrade(&r), parts))); });
            Some(r)
        }
    }
}

/// `Delegate.Combine(a, b)`.
pub fn del_combine<F: ?Sized + Multicast>(a: Option<Rc<F>>, b: Option<Rc<F>>) -> Option<Rc<F>> {
    if a.is_none() { return b; }
    if b.is_none() { return a; }
    let mut parts = mc_parts(&a);
    parts.extend(mc_parts(&b));
    mc_make(parts)
}

/// `Delegate.Remove(a, b)`: removes the last occurrence of b's invocation list from a's.
pub fn del_remove<F: ?Sized + Multicast>(a: Option<Rc<F>>, b: Option<Rc<F>>) -> Option<Rc<F>> {
    if a.is_none() || b.is_none() { return a; }
    let pa = mc_parts(&a);
    let pb = mc_parts(&b);
    if pb.len() > pa.len() { return a; }
    let mut i = (pa.len() - pb.len()) as isize;
    while i >= 0 {
        let s = i as usize;
        if (0..pb.len()).all(|k| mc_addr(&pa[s + k]) == mc_addr(&pb[k])) {
            let mut out = pa[..s].to_vec();
            out.extend_from_slice(&pa[s + pb.len()..]);
            return mc_make(out);
        }
        i -= 1;
    }
    a
}

impl Multicast for dyn Fn(&mut POINTER_INFO) {
    fn build(parts: Vec<Rc<Self>>) -> Rc<Self> { Rc::new(move |p: &mut POINTER_INFO| for f in &parts { f(p) }) }
}
impl Multicast for dyn Fn(Option<Gc<dyn IUIObject>>) {
    fn build(parts: Vec<Rc<Self>>) -> Rc<Self> { Rc::new(move |o: Option<Gc<dyn IUIObject>>| for f in &parts { f(o.clone()) }) }
}
impl Multicast for dyn Fn(crate::btb2::assembly_c_sharp::ez_drag_drop_params::EZDragDropParams) {
    fn build(parts: Vec<Rc<Self>>) -> Rc<Self> {
        Rc::new(move |o: crate::btb2::assembly_c_sharp::ez_drag_drop_params::EZDragDropParams| for f in &parts { f(o.clone()) })
    }
}
impl Multicast for dyn Fn(Option<Gc<dyn crate::btb2::assembly_c_sharp::iui_list_object::IUIListObject>>) {
    fn build(parts: Vec<Rc<Self>>) -> Rc<Self> {
        Rc::new(move |o: Option<Gc<dyn crate::btb2::assembly_c_sharp::iui_list_object::IUIListObject>>| for f in &parts { f(o.clone()) })
    }
}

// ================================================================== misc

/// `(M)obj` / `obj is M` for an IUIObject reference.
pub fn iuiobject_as<M: Any>(c: &Gc<dyn IUIObject>) -> Option<Gc<M>> {
    let any: &dyn Any = &**c;
    if !any.is::<M>() {
        return None;
    }
    let raw = Rc::into_raw(c.0.clone()) as *const core::cell::UnsafeCell<M>;
    // SAFETY: the value behind the Rc is an UnsafeCell<M> (checked above); the Rc keeps its count.
    Some(Gc(unsafe { Rc::from_raw(raw) }))
}

/// Unity `Vector3 ==` (squared distance below 1e-10).
pub fn vec3_eq_unity(a: Vec3, b: Vec3) -> bool { (a - b).length_squared() < 9.99999944e-11 }

/// Unity `Quaternion ==` (dot product above 0.999999).
pub fn quat_eq_unity(a: Quat, b: Quat) -> bool { a.dot(b) > 0.999999 }

/// `Mathf.Lerp` (t clamped to 0..1).
pub fn lerpf(a: f32, b: f32, t: f32) -> f32 { a + (b - a) * clamp01(t) }
}
