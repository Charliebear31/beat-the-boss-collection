//! BTB3 copy of the c7 module of btb2/compat_q9.rs (UIManager/UIPanel/UIListItem helpers), retyped to BTB3's classes.
pub mod c7 {
// p7 (EZ GUI: UIManager, UIPanel*, UIListItem*) helpers that neither the engine nor unity_compat
// provides.


use std::any::Any;
use std::cell::{Cell, RefCell};
use std::collections::HashMap;
use std::rc::{Rc, Weak};

use crate::btb3::assembly_c_sharp as cs;
use crate::btb3::unity_compat as uc;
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
/// PORT: belongs in btb2/registry.rs (not q9's file); see the report.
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

// TouchScreenKeyboard (engine/touch_keyboard.rs).

/// `TouchScreenKeyboard.Open(...)`: asks the host's software keyboard for text.
pub fn touch_screen_keyboard_open(text: &str, kb: uc::TouchScreenKeyboardType, auto_correct: bool, multiline: bool, secure: bool, alert: bool, placeholder: &str) -> Option<Gc<crate::engine::touch_keyboard::TouchScreenKeyboard>> {
    Some(crate::engine::touch_keyboard::TouchScreenKeyboard::open(text, kb as i32, auto_correct, multiline, secure, alert, placeholder))
}
/// `iKeyboard.done`.
pub fn tsk_done(k: &Gc<crate::engine::touch_keyboard::TouchScreenKeyboard>) -> bool { k.done }
/// `iKeyboard.active`.
pub fn tsk_active(k: &Gc<crate::engine::touch_keyboard::TouchScreenKeyboard>) -> bool { k.active }
/// `iKeyboard.active = v`.
pub fn tsk_set_active(k: &Gc<crate::engine::touch_keyboard::TouchScreenKeyboard>, v: bool) { k.set_active(v) }
/// `iKeyboard.text`.
pub fn tsk_text(k: &Gc<crate::engine::touch_keyboard::TouchScreenKeyboard>) -> String { k.text.clone() }
/// `iKeyboard.text = v`.
pub fn tsk_set_text(k: &Gc<crate::engine::touch_keyboard::TouchScreenKeyboard>, v: &str) { k.set_text(v) }
/// `TouchScreenKeyboard.hideInput = v` / `autorotateTo* = v`.
pub fn tsk_set_static_flag(name: &str, v: bool) {
    use crate::engine::touch_keyboard as tk;
    match name {
        "hideInput" => tk::set_hide_input(v),
        "autorotateToPortrait" => tk::set_autorotate(0, v),
        "autorotateToPortraitUpsideDown" => tk::set_autorotate(1, v),
        "autorotateToLandscapeLeft" => tk::set_autorotate(2, v),
        "autorotateToLandscapeRight" => tk::set_autorotate(3, v),
        _ => panic!("TouchScreenKeyboard has no static flag {name}"),
    }
}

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

    // PORT: the `base` and `p7base` submodules (button/list-item/radio bodies) are left out of the BTB3 copy;
    // port them from BTB3's own C# together with those classes.
}
