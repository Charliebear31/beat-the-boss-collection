//! q12 (BTB2 EZ GUI: UITextField, UIVirtualScreen, UVAnimation*) helpers that the ported files need but that
//! do not exist in the skeleton. Started from BTB1's compat_p9; base bodies re-checked against BTB2's C#:
//! SpriteBase/AutoSpriteBase have no `currentlyAnimating` (Delete tests `animating`), and
//! AutoSpriteControlBase.Copy no longer adds a missing collider before `base.collider.GetType()`.
//!
//! 1. Base-class bodies. C# `base.X()` on a virtual whose base body is a Rust trait default method cannot
//!    be called once the leaf overrides it, so these are line-by-line ports of the base C# bodies
//!    (SpriteRoot, SpriteBase, AutoSpriteBase, AutoSpriteControlBase, ControlBase, the mirrors).
//!    PORT: they duplicate the trait-default bodies owned by other porters; at merge, skelgen should expose
//!    `Class::<method>_base` functions and these helpers should be replaced by calls to those.
//! 2. Delegate.Combine / Delegate.Remove for the Option<Rc<dyn Fn>> delegate types.
//! 3. Casts the skeleton has no helper for (`(SpriteMesh)m_spriteMesh`, `s is AutoSpriteBase`).

#![allow(non_snake_case)]

use std::any::Any;
use std::cell::RefCell;
use std::collections::HashMap;
use std::rc::{Rc, Weak};

use crate::btb2::assembly_c_sharp::auto_sprite_base::{AutoSpriteBase, AutoSpriteBaseVirtual};
use crate::btb2::assembly_c_sharp::auto_sprite_control_base::{AutoSpriteControlBase, AutoSpriteControlBaseVirtual};
use crate::btb2::assembly_c_sharp::auto_sprite_control_base_mirror::AutoSpriteControlBaseMirror;
use crate::btb2::assembly_c_sharp::control_base::{ControlBase, ControlBaseVirtual};
use crate::btb2::assembly_c_sharp::control_copy_flags::ControlCopyFlags;
use crate::btb2::assembly_c_sharp::ez_animation::EZAnimation_EASING_TYPE;
use crate::btb2::assembly_c_sharp::ez_animator::EZAnimator;
use crate::btb2::assembly_c_sharp::ez_drag_drop_helper::EZDragDropHelper;
use crate::btb2::assembly_c_sharp::ez_input_delegate::EZInputDelegate;
use crate::btb2::assembly_c_sharp::ez_screen_placement::EZScreenPlacement;
use crate::btb2::assembly_c_sharp::ez_transition_list::EZTransitionList;
use crate::btb2::assembly_c_sharp::ez_value_changed_delegate::EZValueChangedDelegate;
use crate::btb2::assembly_c_sharp::i_control::IControl;
use crate::btb2::assembly_c_sharp::i_sprite_animatable::ISpriteAnimatable;
use crate::btb2::assembly_c_sharp::i_sprite_mesh::ISpriteMesh;
use crate::btb2::assembly_c_sharp::iui_object::IUIObject;
use crate::btb2::assembly_c_sharp::pointer_info::POINTER_INFO;
use crate::btb2::assembly_c_sharp::rect3d::Rect3D;
use crate::btb2::assembly_c_sharp::sprite_animation_pump::SpriteAnimationPump;
use crate::btb2::assembly_c_sharp::sprite_base::{SpriteBase, SpriteBaseVirtual};
use crate::btb2::assembly_c_sharp::sprite_mesh::SpriteMesh;
use crate::btb2::assembly_c_sharp::sprite_mesh_managed::SpriteMesh_Managed;
use crate::btb2::assembly_c_sharp::sprite_root::{SpriteRoot, SpriteRootVirtual, SpriteRoot_ANCHOR_METHOD, SpriteRoot_SPRITE_PLANE};
use crate::btb2::assembly_c_sharp::sprite_root_mirror::{SpriteRootMirror, SpriteRootMirrorVirtual};
use crate::btb2::assembly_c_sharp::sprite_text::SpriteText;
use crate::btb2::assembly_c_sharp::ui_manager::UIManager;
use crate::btb2::assembly_c_sharp::ui_state_toggle_btn::UIStateToggleBtn;
use crate::btb2::assembly_c_sharp::ui_state_toggle_btn3d::UIStateToggleBtn3D;
use crate::btb2::assembly_c_sharp::uv_animation::{UVAnimation, UVAnimationVirtual, UVAnimation_ANIM_END_ACTION};
use crate::btb2::unity_compat as uc;
use crate::engine::application;
use crate::engine::physics::{Collider, ColliderShape};
use crate::engine::builtin::MeshFilter;
use crate::engine::render::{Camera, MeshRenderer};
use crate::engine::scene::{self, CompSlot, Component, GameObject};
use crate::engine::umath3::mathf;
use crate::engine::{Gc, Vec2, Vec3, Vec4};

fn log_error(s: &str) { crate::engine::host::log(0, s); }
fn log_warning(s: &str) { crate::engine::host::log(1, s); }

// ==================================================================== casts

/// `(T)obj` / `obj as T` for a Gc of a trait object whose trait has `Any` as a supertrait.
pub fn gc_cast<D: ?Sized + core::marker::Unsize<dyn Any>, T: Any>(g: &Gc<D>) -> Option<Gc<T>> {
    let a: &dyn Any = g.get();
    if !a.is::<T>() {
        return None;
    }
    let raw = Rc::into_raw(g.0.clone()) as *const core::cell::UnsafeCell<T>;
    Some(Gc(unsafe { Rc::from_raw(raw) }))
}

/// The component slot of a sprite (to reach the skeleton's `dyn_from_slot` casts).
pub fn slot_of_sprite(s: &Gc<dyn SpriteRootVirtual>) -> Option<CompSlot> {
    let a = s.clone().into_any_rc();
    let addr = Rc::as_ptr(&a) as *const u8 as usize;
    let b = &s.sprite_root().base;
    if b.is_destroyed() {
        return None;
    }
    let go = b.game_object();
    let r = go.comps.iter().find(|c| Rc::as_ptr(&c.any) as *const u8 as usize == addr).cloned();
    r
}

/// `s is SpriteBase` + cast.
pub fn as_sprite_base(s: &Gc<dyn SpriteRootVirtual>) -> Option<Gc<dyn SpriteBaseVirtual>> {
    slot_of_sprite(s).and_then(|sl| SpriteBase::dyn_from_slot(&sl))
}
/// `s is AutoSpriteBase` + cast.
pub fn as_auto_sprite_base(s: &Gc<dyn SpriteRootVirtual>) -> Option<Gc<dyn AutoSpriteBaseVirtual>> {
    slot_of_sprite(s).and_then(|sl| AutoSpriteBase::dyn_from_slot(&sl))
}
/// `s is AutoSpriteControlBase` + cast.
pub fn as_auto_sprite_control_base(s: &Gc<dyn SpriteRootVirtual>) -> Option<Gc<dyn AutoSpriteControlBaseVirtual>> {
    slot_of_sprite(s).and_then(|sl| AutoSpriteControlBase::dyn_from_slot(&sl))
}

/// `((SpriteMesh)m_spriteMesh)`.
pub fn as_sprite_mesh(m: &Option<Gc<dyn ISpriteMesh>>) -> Option<Gc<SpriteMesh>> {
    m.as_ref().and_then(|m| gc_cast::<dyn ISpriteMesh, SpriteMesh>(m))
}

/// `m_spriteMesh.uvs2` / `.uvs` as the live array (C# returns the array reference; the ISpriteMesh
/// trait returns a copy, so this reaches the field of the concrete mesh type).
pub fn sprite_mesh_uvs_mut(m: &Gc<dyn ISpriteMesh>, second: bool) -> Option<&'static mut Vec<Vec2>> {
    if let Some(sm) = gc_cast::<dyn ISpriteMesh, SpriteMesh>(m) {
        let p: *mut SpriteMesh = sm.m();
        let s = unsafe { &mut *p };
        return Some(if second { &mut s.m_uvs2 } else { &mut s.m_uvs });
    }
    if let Some(sm) = gc_cast::<dyn ISpriteMesh, SpriteMesh_Managed>(m) {
        let p: *mut SpriteMesh_Managed = sm.m();
        let s = unsafe { &mut *p };
        return Some(if second { &mut s.m_uvs2 } else { &mut s.m_uvs });
    }
    None
}

/// `base.collider` (Unity's cached Collider of the component's GameObject).
pub fn collider_of(b: &scene::Base) -> Option<Gc<Collider>> {
    if b.is_destroyed() {
        return None;
    }
    b.game_object().get_component::<Collider>()
}

fn same_collider_type(a: &ColliderShape, b: &ColliderShape) -> bool {
    std::mem::discriminant(a) == std::mem::discriminant(b)
}

/// `gameObject.AddComponent(collider.GetType())` with Unity's defaults for that collider type.
fn add_collider_of_type(go: &Gc<GameObject>, shape: &ColliderShape) -> Gc<Collider> {
    match shape {
        ColliderShape::Box { .. } => scene::add_component(go, Collider::new_box(Vec3::ZERO, Vec3::ONE)),
        ColliderShape::Sphere { .. } => scene::add_component(go, Collider::new_sphere(Vec3::ZERO, 0.5)),
        ColliderShape::Capsule { .. } => scene::add_component(go, Collider::new_capsule(Vec3::ZERO, 0.5, 2.0, 1)),
        ColliderShape::Mesh => {
            let mut c = Collider::new_box(Vec3::ZERO, Vec3::ONE);
            c.shape = ColliderShape::Mesh;
            scene::add_component(go, c)
        }
    }
}

/// Copies collider settings like the C# `if (collider is BoxCollider) ... else if (SphereCollider) ...` chains.
fn copy_collider_settings(dst: &Gc<Collider>, src: &Gc<Collider>) {
    let d = dst.m();
    match (d.shape, src.shape) {
        (ColliderShape::Box { .. }, ColliderShape::Box { center, size }) => {
            d.shape = ColliderShape::Box { center, size };
        }
        (ColliderShape::Sphere { .. }, ColliderShape::Sphere { center, radius }) => {
            d.shape = ColliderShape::Sphere { center, radius };
        }
        (ColliderShape::Mesh, ColliderShape::Mesh) => {
            d.smooth_sphere_collisions = src.smooth_sphere_collisions;
            d.convex = src.convex;
            d.mesh = src.mesh.clone();
        }
        (ColliderShape::Capsule { .. }, ColliderShape::Capsule { center, radius, height, direction }) => {
            d.shape = ColliderShape::Capsule { center, radius, height, direction };
        }
        _ => {}
    }
}

fn box_size(c: &Gc<Collider>) -> Option<Vec3> {
    match c.shape { ColliderShape::Box { size, .. } => Some(size), _ => None }
}
fn set_box_size(c: &Gc<Collider>, v: Vec3) {
    if let ColliderShape::Box { center, .. } = c.shape { c.m().shape = ColliderShape::Box { center, size: v }; }
}
fn set_box_center(c: &Gc<Collider>, v: Vec3) {
    if let ColliderShape::Box { size, .. } = c.shape { c.m().shape = ColliderShape::Box { center: v, size }; }
}

fn has_flag(flags: ControlCopyFlags, f: ControlCopyFlags) -> bool {
    (flags as i32 & f as i32) == f as i32
}

/// `UnityEngine.Object` reference for EZAnimator.Stop(object).
pub fn as_object<T: Any>(g: &Gc<T>) -> uc::Object {
    Some(g.clone().into_any())
}

// ==================================================================== MonoBehaviour.Invoke(name, time)

/// Registers `ClassName.MethodName` for MonoBehaviour.Invoke / SendMessage by name (engine/messages.rs; the
/// BTB1 methods are registered in btb1/messages.rs; BTB2 needs the same table for its own scripts).
pub fn register_invokable(class: &str, method: &str, f: fn(&CompSlot)) {
    crate::engine::messages::register_method_by_class(class, method, Rc::new(move |s, _| f(s)));
}

/// `script.Invoke(methodName, time)`: an engine delayed call by name; an unknown method logs Unity's
/// "Trying to Invoke method: X.Y couldn't be called.". The C# callers dereference `script` (null throws).
pub fn invoke(script: &Option<CompSlot>, method: &str, time: f32) {
    let slot = script.as_ref().expect("NullReferenceException: scriptWithMethodToInvoke");
    crate::engine::messages::invoke(slot.c.base(), method, time);
}

// ==================================================================== delegates

thread_local! {
    static INVOCATION_LISTS: RefCell<HashMap<usize, (Weak<dyn Any>, Rc<dyn Any>)>> = RefCell::new(HashMap::new());
}

fn rc_addr<F: ?Sized>(r: &Rc<F>) -> usize { Rc::as_ptr(r) as *const u8 as usize }

/// The invocation list of a (possibly combined) delegate.
pub fn invocation_list<F: ?Sized + 'static>(d: &Option<Rc<F>>) -> Vec<Rc<F>> {
    let Some(r) = d else { return Vec::new(); };
    let found = INVOCATION_LISTS.with(|m| {
        let m = m.borrow();
        m.get(&rc_addr(r)).and_then(|(w, l)| {
            if w.upgrade().is_some() { l.clone().downcast::<Vec<Rc<F>>>().ok().map(|v| (*v).clone()) } else { None }
        })
    });
    found.unwrap_or_else(|| vec![r.clone()])
}

fn from_list<F: ?Sized + 'static>(list: Vec<Rc<F>>, make: &dyn Fn(Vec<Rc<F>>) -> Rc<F>, keep: Rc<dyn Any>) -> Option<Rc<F>> {
    match list.len() {
        0 => None,
        1 => Some(list[0].clone()),
        _ => {
            let d = make(list.clone());
            let w: Weak<dyn Any> = Rc::downgrade(&keep);
            INVOCATION_LISTS.with(|m| { m.borrow_mut().insert(rc_addr(&d), (w, Rc::new(list) as Rc<dyn Any>)); });
            // `keep` is the Rc the combined delegate captured; its lifetime tracks the delegate's.
            Some(d)
        }
    }
}

/// `Delegate.Combine(a, b)`.
pub fn delegate_combine<F: ?Sized + 'static>(a: &Option<Rc<F>>, b: &Option<Rc<F>>, make: &dyn Fn(Vec<Rc<F>>, Rc<dyn Any>) -> Rc<F>) -> Option<Rc<F>> {
    let mut list = invocation_list(a);
    list.extend(invocation_list(b));
    let keep: Rc<dyn Any> = Rc::new(());
    let k2 = keep.clone();
    from_list(list, &|l| make(l, k2.clone()), keep)
}

/// `Delegate.Remove(a, b)`: removes the last occurrence of b's invocation list from a's.
pub fn delegate_remove<F: ?Sized + 'static>(a: &Option<Rc<F>>, b: &Option<Rc<F>>, make: &dyn Fn(Vec<Rc<F>>, Rc<dyn Any>) -> Rc<F>) -> Option<Rc<F>> {
    let list = invocation_list(a);
    let rem = invocation_list(b);
    if rem.is_empty() {
        return a.clone();
    }
    let n = rem.len();
    let mut out = list.clone();
    if list.len() >= n {
        let mut i = list.len() - n + 1;
        while i > 0 {
            i -= 1;
            if (0..n).all(|k| rc_addr(&list[i + k]) == rc_addr(&rem[k])) {
                out = list[..i].iter().chain(list[i + n..].iter()).cloned().collect();
                break;
            }
        }
    }
    if out.len() == list.len() {
        return a.clone();
    }
    let keep: Rc<dyn Any> = Rc::new(());
    let k2 = keep.clone();
    from_list(out, &|l| make(l, k2.clone()), keep)
}

pub fn make_input_delegate(l: Vec<Rc<dyn Fn(&mut POINTER_INFO)>>, keep: Rc<dyn Any>) -> Rc<dyn Fn(&mut POINTER_INFO)> {
    Rc::new(move |p: &mut POINTER_INFO| { let _ = &keep; for f in &l { f(p); } })
}
pub fn make_value_changed_delegate(l: Vec<Rc<dyn Fn(Option<Gc<dyn IUIObject>>)>>, keep: Rc<dyn Any>) -> Rc<dyn Fn(Option<Gc<dyn IUIObject>>)> {
    Rc::new(move |o: Option<Gc<dyn IUIObject>>| { let _ = &keep; for f in &l { f(o.clone()); } })
}
pub fn combine_input(a: &EZInputDelegate, b: &EZInputDelegate) -> EZInputDelegate { delegate_combine(a, b, &make_input_delegate) }
pub fn remove_input(a: &EZInputDelegate, b: &EZInputDelegate) -> EZInputDelegate { delegate_remove(a, b, &make_input_delegate) }
pub fn combine_value_changed(a: &EZValueChangedDelegate, b: &EZValueChangedDelegate) -> EZValueChangedDelegate { delegate_combine(a, b, &make_value_changed_delegate) }
pub fn remove_value_changed(a: &EZValueChangedDelegate, b: &EZValueChangedDelegate) -> EZValueChangedDelegate { delegate_remove(a, b, &make_value_changed_delegate) }

type KeyboardCommitFn = dyn Fn(Option<Gc<dyn crate::btb2::assembly_c_sharp::i_key_focusable::IKeyFocusable>>);
pub fn make_keyboard_commit_delegate(l: Vec<Rc<KeyboardCommitFn>>, keep: Rc<dyn Any>) -> Rc<KeyboardCommitFn> {
    Rc::new(move |o| { let _ = &keep; for f in &l { f(o.clone()); } })
}
pub fn combine_keyboard_commit(a: &Option<Rc<KeyboardCommitFn>>, b: &Option<Rc<KeyboardCommitFn>>) -> Option<Rc<KeyboardCommitFn>> { delegate_combine(a, b, &make_keyboard_commit_delegate) }
pub fn remove_keyboard_commit(a: &Option<Rc<KeyboardCommitFn>>, b: &Option<Rc<KeyboardCommitFn>>) -> Option<Rc<KeyboardCommitFn>> { delegate_remove(a, b, &make_keyboard_commit_delegate) }

type TextFieldFocusFn = dyn Fn(Option<Gc<crate::btb2::assembly_c_sharp::ui_text_field::UITextField>>);
pub fn make_text_field_focus_delegate(l: Vec<Rc<TextFieldFocusFn>>, keep: Rc<dyn Any>) -> Rc<TextFieldFocusFn> {
    Rc::new(move |o| { let _ = &keep; for f in &l { f(o.clone()); } })
}
pub fn combine_text_field_focus(a: &Option<Rc<TextFieldFocusFn>>, b: &Option<Rc<TextFieldFocusFn>>) -> Option<Rc<TextFieldFocusFn>> { delegate_combine(a, b, &make_text_field_focus_delegate) }
pub fn remove_text_field_focus(a: &Option<Rc<TextFieldFocusFn>>, b: &Option<Rc<TextFieldFocusFn>>) -> Option<Rc<TextFieldFocusFn>> { delegate_remove(a, b, &make_text_field_focus_delegate) }

type TextFieldValidationFn = dyn Fn(Option<Gc<crate::btb2::assembly_c_sharp::ui_text_field::UITextField>>, String, &mut i32) -> String;
/// A multicast delegate with a return value: every target runs with the same arguments (the
/// `ref int` is shared) and the last target's result is returned, as in the CLR.
pub fn make_text_field_validation_delegate(l: Vec<Rc<TextFieldValidationFn>>, keep: Rc<dyn Any>) -> Rc<TextFieldValidationFn> {
    Rc::new(move |o, s: String, p: &mut i32| {
        let _ = &keep;
        let mut r = String::new();
        for f in &l { r = f(o.clone(), s.clone(), p); }
        r
    })
}
pub fn combine_text_field_validation(a: &Option<Rc<TextFieldValidationFn>>, b: &Option<Rc<TextFieldValidationFn>>) -> Option<Rc<TextFieldValidationFn>> { delegate_combine(a, b, &make_text_field_validation_delegate) }
pub fn remove_text_field_validation(a: &Option<Rc<TextFieldValidationFn>>, b: &Option<Rc<TextFieldValidationFn>>) -> Option<Rc<TextFieldValidationFn>> { delegate_remove(a, b, &make_text_field_validation_delegate) }

// ==================================================================== SpriteRoot base bodies

fn sr<T: SpriteRootVirtual + ?Sized>(t: &Gc<T>) -> &'static mut SpriteRoot {
    let p: *mut SpriteRoot = t.m().sprite_root_mut();
    unsafe { &mut *p }
}

/// SpriteRoot.RenderCamera.set
pub fn sr_set_render_camera<T: SpriteRootVirtual>(this: &Gc<T>, value: Option<Gc<Camera>>) {
    sr(this).render_camera = value.clone();
    <T as SpriteRootVirtual>::set_camera_1(this.clone(), value);
}

/// SpriteRoot.ClippingRect.set
pub fn sr_set_clipping_rect<T: SpriteRootVirtual>(this: &Gc<T>, value: Rect3D) {
    let s = sr(this);
    if !s.ignore_clipping {
        s.clipping_rect = value;
        s.local_clip_rect = Rect3D::mult_fast_1(s.clipping_rect, s.base.transform().world_to_local()).get_rect();
        s.clipped = true;
        SpriteRoot::calc_size(this);
        <T as SpriteRootVirtual>::update_u_vs(this.clone());
    }
}

/// SpriteRoot.Clipped.set
pub fn sr_set_clipped<T: SpriteRootVirtual>(this: &Gc<T>, value: bool) {
    let s = sr(this);
    if !s.ignore_clipping {
        if value && !s.clipped {
            s.clipped = true;
            SpriteRoot::calc_size(this);
        } else if s.clipped {
            <T as SpriteRootVirtual>::unclip(this.clone());
        }
    }
}

/// SpriteRoot.Awake
pub fn sr_awake<T: SpriteRootVirtual>(this: &Gc<T>) {
    let s = sr(this);
    s.screen_size.x = 0.0;
    s.screen_size.y = 0.0;
    if s.base.game_object().name.ends_with("(Clone)") {
        s.is_clone = true;
    }
    if !s.managed {
        let mesh_filter = s.base.game_object().get_component::<MeshFilter>();
        if let Some(mesh_filter) = mesh_filter {
            s.old_mesh = mesh_filter.mesh.clone();
            mesh_filter.m().mesh = None;
        }
        SpriteRoot::add_mesh(this);
    } else if let Some(manager) = s.manager.clone() {
        manager.add_sprite_1(Some(this.clone()));
    } else {
        log_error(&format!("Managed sprite \"{}\" has not been assigned to a SpriteManager!", s.base.game_object().name));
    }
}

/// SpriteRoot.Start
pub fn sr_start<T: SpriteRootVirtual>(this: &Gc<T>) {
    let s = sr(this);
    s.m_started = true;
    if !s.managed {
        if application::is_playing() {
            if !s.is_clone {
                // UnityEngine.Object.Destroy(oldMesh): PORT: meshes are refcounted, dropping the reference frees it.
            }
            s.old_mesh = None;
        }
    } else if s.m_sprite_mesh.is_some() {
        <T as SpriteRootVirtual>::init(this.clone());
    }
    if s.persistent {
        crate::engine::assets::dont_destroy_on_load(&s.base.game_object());
        if let Some(sm) = as_sprite_mesh(&s.m_sprite_mesh) {
            sm.set_persistent();
        }
    }
    if s.m_sprite_mesh.is_none() && !s.managed {
        SpriteRoot::add_mesh(this);
    }
    SpriteRoot::calc_size_units_per_uv(this);
    if let Some(m) = s.m_sprite_mesh.clone() {
        if let Some(t) = m.texture() {
            SpriteRoot::set_pixel_to_uv_1(this, Some(t));
        }
    }
    if s.render_camera.is_none() {
        s.render_camera = Camera::main();
    }
    <T as SpriteRootVirtual>::set_camera_1(this.clone(), s.render_camera.clone());
    if s.clipped {
        <T as SpriteRootVirtual>::update_u_vs(this.clone());
    }
    if s.hide_at_start {
        <T as SpriteRootVirtual>::hide(this.clone(), true);
    }
}

/// SpriteRoot.Init
pub fn sr_init<T: SpriteRootVirtual>(this: &Gc<T>) {
    let s = sr(this);
    s.screen_placer = s.base.game_object().get_component::<EZScreenPlacement>();
    if let Some(sp) = s.screen_placer.clone() {
        sp.set_camera_1(s.render_camera.clone());
    }
    if let Some(m) = s.m_sprite_mesh.clone() {
        if s.persistent && !s.managed {
            // UnityEngine.Object.DontDestroyOnLoad(((SpriteMesh)m_spriteMesh).mesh):
            // PORT: meshes are not scene objects here, a level load never destroys them.
        }
        if let Some(t) = m.clone().texture() {
            SpriteRoot::set_pixel_to_uv_1(this, Some(t));
        }
        m.init();
    }
    if !application::is_playing() {
        SpriteRoot::calc_size_units_per_uv(this);
    }
}

/// SpriteRoot.Clear
pub fn sr_clear<T: SpriteRootVirtual>(this: &Gc<T>) {
    sr(this).billboarded = false;
    <T as SpriteRootVirtual>::set_color(this.clone(), Vec4::new(1.0, 1.0, 1.0, 1.0));
    sr(this).offset = Vec3::ZERO;
}

/// SpriteRoot.Copy(SpriteRoot s)
pub fn sr_copy<T: SpriteRootVirtual>(this: &Gc<T>, s: Option<Gc<dyn SpriteRootVirtual>>) {
    let src = s.unwrap();
    let o = sr(&src);
    let me = sr(this);
    if !me.managed {
        let src_mesh = SpriteRoot::sprite_mesh(&src);
        if me.m_sprite_mesh.is_some() && src_mesh.is_some() {
            if let Some(sm) = as_sprite_mesh(&me.m_sprite_mesh) {
                sm.set_material(src_mesh.unwrap().material());
            }
        } else if !o.managed {
            let mine = me.base.game_object().get_component::<MeshRenderer>();
            let theirs = o.base.game_object().get_component::<MeshRenderer>();
            mine.unwrap().m().set_shared_material(theirs.unwrap().shared_material());
        }
    }
    me.draw_layer = o.draw_layer;
    if o.render_camera.is_some() {
        <T as SpriteRootVirtual>::set_camera_1(this.clone(), o.render_camera.clone());
    }
    if me.render_camera.is_none() {
        me.render_camera = Camera::main();
    }
    if let Some(m) = me.m_sprite_mesh.clone() {
        if m.clone().texture().is_some() {
            SpriteRoot::set_pixel_to_uv_1(this, m.texture());
        } else if !me.managed {
            let r = me.base.game_object().get_component::<MeshRenderer>();
            if let Some(sm) = as_sprite_mesh(&me.m_sprite_mesh) {
                sm.set_material(r.unwrap().shared_material());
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
    <T as SpriteRootVirtual>::set_color(this.clone(), o.color);
}

/// SpriteRoot.InitUVs
pub fn sr_init_uvs<T: SpriteRootVirtual>(this: &Gc<T>) {
    let s = sr(this);
    s.uv_rect = s.frame_info.uvs;
}

/// SpriteRoot.Delete
pub fn sr_delete<T: SpriteRootVirtual>(this: &Gc<T>) {
    let s = sr(this);
    s.deleted = true;
    if !s.managed && application::is_playing() {
        if let Some(sm) = as_sprite_mesh(&SpriteRoot::sprite_mesh(this)) {
            // UnityEngine.Object.Destroy(mesh): PORT: dropping the reference frees the mesh.
            sm.set_mesh(None);
        }
    }
}

/// SpriteRoot.OnEnable
pub fn sr_on_enable<T: SpriteRootVirtual>(this: &Gc<T>) {
    let s = sr(this);
    if s.managed && s.manager.is_some() && s.m_started {
        let sprite_frame = s.frame_info;
        s.manager.clone().unwrap().add_sprite_1(Some(this.clone()));
        s.frame_info = sprite_frame;
        s.uv_rect = s.frame_info.uvs;
        SpriteRoot::set_bleed_compensation(this);
    } else if let Some(sm) = s.saved_manager.clone() {
        sm.add_sprite_1(Some(this.clone()));
    }
}

/// SpriteRoot.OnDisable
pub fn sr_on_disable<T: SpriteRootVirtual>(this: &Gc<T>) {
    let s = sr(this);
    if s.managed && s.manager.is_some() {
        s.saved_manager = s.manager.clone();
        s.manager.clone().unwrap().remove_sprite(Some(this.clone()));
    }
}

/// SpriteRoot.SetSize
pub fn sr_set_size<T: SpriteRootVirtual>(this: &Gc<T>, w: f32, h: f32) {
    let s = sr(this);
    if s.m_sprite_mesh.is_some() {
        s.width = w;
        s.height = h;
        SpriteRoot::calc_size_units_per_uv(this);
        match s.plane {
            SpriteRoot_SPRITE_PLANE::XY => SpriteRoot::set_size_xy(this, s.width, s.height),
            SpriteRoot_SPRITE_PLANE::XZ => SpriteRoot::set_size_xz(this, s.width, s.height),
            SpriteRoot_SPRITE_PLANE::YZ => SpriteRoot::set_size_yz(this, s.width, s.height),
        }
        if let Some(d) = s.resized_delegate.clone() {
            d(s.width, s.height, Some(this.clone()));
        }
    }
}

/// SpriteRoot.TruncateRight
pub fn sr_truncate_right<T: SpriteRootVirtual>(this: &Gc<T>, pct: f32) {
    let s = sr(this);
    s.tl_truncate.x = 1.0;
    s.br_truncate.x = mathf::clamp01(pct);
    if s.br_truncate.x < 1.0 || s.tl_truncate.y < 1.0 || s.br_truncate.y < 1.0 {
        s.truncated = true;
        <T as SpriteRootVirtual>::update_u_vs(this.clone());
        SpriteRoot::calc_size(this);
    } else {
        <T as SpriteRootVirtual>::untruncate(this.clone());
    }
}

/// SpriteRoot.TruncateLeft
pub fn sr_truncate_left<T: SpriteRootVirtual>(this: &Gc<T>, pct: f32) {
    let s = sr(this);
    s.tl_truncate.x = mathf::clamp01(pct);
    s.br_truncate.x = 1.0;
    if s.tl_truncate.x < 1.0 || s.tl_truncate.y < 1.0 || s.br_truncate.y < 1.0 {
        s.truncated = true;
        <T as SpriteRootVirtual>::update_u_vs(this.clone());
        SpriteRoot::calc_size(this);
    } else {
        <T as SpriteRootVirtual>::untruncate(this.clone());
    }
}

/// SpriteRoot.TruncateTop
pub fn sr_truncate_top<T: SpriteRootVirtual>(this: &Gc<T>, pct: f32) {
    let s = sr(this);
    s.tl_truncate.y = mathf::clamp01(pct);
    s.br_truncate.y = 1.0;
    if s.tl_truncate.y < 1.0 || s.tl_truncate.x < 1.0 || s.br_truncate.x < 1.0 {
        s.truncated = true;
        <T as SpriteRootVirtual>::update_u_vs(this.clone());
        SpriteRoot::calc_size(this);
    } else {
        <T as SpriteRootVirtual>::untruncate(this.clone());
    }
}

/// SpriteRoot.TruncateBottom
pub fn sr_truncate_bottom<T: SpriteRootVirtual>(this: &Gc<T>, pct: f32) {
    let s = sr(this);
    s.tl_truncate.y = 1.0;
    s.br_truncate.y = mathf::clamp01(pct);
    if s.br_truncate.y < 1.0 || s.tl_truncate.x < 1.0 || s.br_truncate.x < 1.0 {
        s.truncated = true;
        <T as SpriteRootVirtual>::update_u_vs(this.clone());
        SpriteRoot::calc_size(this);
    } else {
        <T as SpriteRootVirtual>::untruncate(this.clone());
    }
}

/// SpriteRoot.Untruncate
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

/// SpriteRoot.Unclip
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

/// SpriteRoot.SetColor
pub fn sr_set_color<T: SpriteRootVirtual>(this: &Gc<T>, c: Vec4) {
    let s = sr(this);
    s.color = c;
    if let Some(m) = s.m_sprite_mesh.clone() {
        m.update_colors(s.color);
    }
}

/// SpriteRoot.SetCamera(Camera c)
pub fn sr_set_camera_1<T: SpriteRootVirtual>(this: &Gc<T>, c: Option<Gc<Camera>>) {
    let s = sr(this);
    let Some(c) = c else { return; };
    if !s.m_started {
        return;
    }
    let ct = c.base.transform();
    // new Plane(c.transform.forward, c.transform.position)
    let normal = ct.forward().normalize_or_zero();
    let dist = -normal.dot(ct.position());
    if !application::is_playing() {
        s.screen_size.x = c.pixel_width() as f32;
        s.screen_size.y = c.pixel_height() as f32;
        if s.screen_size.x != 0.0 {
            s.render_camera = Some(c.clone());
            if let Some(sp) = s.screen_placer.clone() {
                sp.set_camera_1(s.render_camera.clone());
            }
            let distance_to_point = normal.dot(s.base.transform().position()) + dist;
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
        let distance_to_point = normal.dot(s.base.transform().position()) + dist;
        s.world_units_per_screen_pixel = c.screen_to_world_point(Vec3::new(0.0, 1.0, distance_to_point)).distance(c.screen_to_world_point(Vec3::new(0.0, 0.0, distance_to_point)));
        SpriteRoot::calc_size(this);
    }
}

/// SpriteRoot.Hide
pub fn sr_hide<T: SpriteRootVirtual>(this: &Gc<T>, tf: bool) {
    let s = sr(this);
    if let Some(m) = s.m_sprite_mesh.clone() {
        m.hide(tf);
    }
    s.m_hidden = tf;
}

// ==================================================================== SpriteBase base bodies

fn sb<T: SpriteBaseVirtual + ?Sized>(t: &Gc<T>) -> &'static mut SpriteBase {
    let p: *mut SpriteBase = t.m().sprite_base_mut();
    unsafe { &mut *p }
}

/// SpriteBase.Awake (= base.Awake())
pub fn sb_awake<T: SpriteBaseVirtual>(this: &Gc<T>) {
    sr_awake(this);
}

/// SpriteBase.Start
pub fn sb_start<T: SpriteBaseVirtual>(this: &Gc<T>) {
    sr_start(this);
    if let Some(m) = sr(this).m_sprite_mesh.clone() {
        m.set_use_uv2(sb(this).crossfade_frames);
    }
}

/// SpriteBase.Clear
pub fn sb_clear<T: SpriteBaseVirtual>(this: &Gc<T>) {
    sr_clear(this);
    sb(this).anim_complete_delegate = None;
}

/// SpriteBase.Delete (BTB2: tests `animating` and sets it back to true, unlike BTB1's `currentlyAnimating`)
pub fn sb_delete<T: SpriteBaseVirtual>(this: &Gc<T>) {
    if sb(this).animating {
        <T as SpriteBaseVirtual>::remove_from_animated_list(this.clone());
        sb(this).animating = true;
    }
    sr_delete(this);
}

/// SpriteBase.OnDisable
pub fn sb_on_disable<T: SpriteBaseVirtual>(this: &Gc<T>) {
    sr_on_disable(this);
    if sb(this).animating {
        <T as SpriteBaseVirtual>::remove_from_animated_list(this.clone());
        sb(this).animating = true;
    }
}

/// SpriteBase.OnEnable
pub fn sb_on_enable<T: SpriteBaseVirtual>(this: &Gc<T>) {
    sr_on_enable(this);
    if application::is_playing() && sb(this).animating {
        sb(this).animating = false;
        <T as SpriteBaseVirtual>::add_to_animated_list(this.clone());
    }
}

/// SpriteBase.Copy
pub fn sb_copy<T: SpriteBaseVirtual>(this: &Gc<T>, s: Option<Gc<dyn SpriteRootVirtual>>) {
    sr_copy(this, s.clone());
    if let Some(sprite_base) = s.as_ref().and_then(as_sprite_base) {
        let o = sb(&sprite_base);
        sb(this).default_anim = o.default_anim;
        sb(this).play_anim_on_start = o.play_anim_on_start;
    }
}

/// SpriteBase.Hide
pub fn sb_hide<T: SpriteBaseVirtual>(this: &Gc<T>, tf: bool) {
    sr_hide(this, tf);
    if tf {
        SpriteBase::pause_anim(this);
    }
}

// ==================================================================== AutoSpriteBase base bodies

fn asb<T: AutoSpriteBaseVirtual + ?Sized>(t: &Gc<T>) -> &'static mut AutoSpriteBase {
    let p: *mut AutoSpriteBase = t.m().auto_sprite_base_mut();
    unsafe { &mut *p }
}

/// AutoSpriteBase.Awake
pub fn asb_awake<T: AutoSpriteBaseVirtual>(this: &Gc<T>) {
    sb_awake(this);
    let states = <T as AutoSpriteBaseVirtual>::states(this.clone());
    asb(this).animations = vec![None; states.len()];
    for i in 0..<T as AutoSpriteBaseVirtual>::states(this.clone()).len() {
        let a = UVAnimation::new_1();
        asb(this).animations[i] = Some(a.clone());
        UVAnimation::set_anim_1(&a, <T as AutoSpriteBaseVirtual>::states(this.clone())[i].clone(), i as i32);
    }
}

/// AutoSpriteBase.Clear
pub fn asb_clear<T: AutoSpriteBaseVirtual>(this: &Gc<T>) {
    sb_clear(this);
    if asb(this).cur_anim.is_some() {
        SpriteBase::pause_anim(this);
        asb(this).cur_anim = None;
    }
}

/// AutoSpriteBase.Copy
pub fn asb_copy<T: AutoSpriteBaseVirtual>(this: &Gc<T>, s: Option<Gc<dyn SpriteRootVirtual>>) {
    sb_copy(this, s.clone());
    let Some(auto_sprite_base) = s.as_ref().and_then(as_auto_sprite_base) else { return; };
    let o = asb(&auto_sprite_base);
    if SpriteRoot::sprite_mesh(&auto_sprite_base).is_some() {
        if !o.animations.is_empty() {
            asb(this).animations = vec![None; o.animations.len()];
            for i in 0..asb(this).animations.len() {
                asb(this).animations[i] = UVAnimation::clone_1(o.animations[i].as_ref().unwrap());
            }
        }
    } else {
        // `else if (States != null)`: PORT: States is a non-nullable Vec, so this branch always runs.
        let st = auto_sprite_base.clone().states();
        asb(this).animations = vec![None; st.len()];
        for j in 0..st.len() {
            let a = UVAnimation::new_1();
            asb(this).animations[j] = Some(a.clone());
            UVAnimation::set_anim_1(&a, auto_sprite_base.clone().states()[j].clone(), j as i32);
        }
    }
}

/// AutoSpriteBase.CopyAll
pub fn asb_copy_all<T: AutoSpriteBaseVirtual>(this: &Gc<T>, s: Option<Gc<dyn SpriteRootVirtual>>) {
    sb_copy(this, s.clone());
    if let Some(auto_sprite_base) = s.as_ref().and_then(as_auto_sprite_base) {
        let n = auto_sprite_base.clone().states().len();
        <T as AutoSpriteBaseVirtual>::set_states(this.clone(), vec![None; n]);
        for i in 0..<T as AutoSpriteBaseVirtual>::states(this.clone()).len() {
            let mut st = <T as AutoSpriteBaseVirtual>::states(this.clone());
            let ta = crate::btb2::assembly_c_sharp::texture_anim::TextureAnim::new();
            st[i] = Some(ta.clone());
            <T as AutoSpriteBaseVirtual>::set_states(this.clone(), st);
            ta.copy(auto_sprite_base.clone().states()[i].clone());
        }
        let n = <T as AutoSpriteBaseVirtual>::states(this.clone()).len();
        asb(this).animations = vec![None; n];
        for j in 0..n {
            let a = UVAnimation::new_1();
            asb(this).animations[j] = Some(a.clone());
            UVAnimation::set_anim_1(&a, <T as AutoSpriteBaseVirtual>::states(this.clone())[j].clone(), j as i32);
        }
        asb(this).do_not_trim_images = asb(&auto_sprite_base).do_not_trim_images;
    }
}

/// AutoSpriteBase.StepAnim
pub fn asb_step_anim<T: AutoSpriteBaseVirtual + ISpriteAnimatable>(this: &Gc<T>, time: f32) -> bool {
    let Some(cur_anim) = asb(this).cur_anim.clone() else { return false; };
    let b = sb(this);
    b.time_since_last_frame += mathf::max(0.0, time);
    b.frames_to_advance = b.time_since_last_frame / b.time_between_anim_frames;
    if b.frames_to_advance < 1.0 {
        if b.crossfade_frames {
            <T as SpriteRootVirtual>::set_color(this.clone(), Vec4::new(1.0, 1.0, 1.0, 1.0 - b.frames_to_advance));
        }
        return true;
    }
    while sb(this).frames_to_advance >= 1.0 {
        let cur_anim = asb(this).cur_anim.clone().unwrap();
        if UVAnimation::get_next_frame(&cur_anim, &mut sr(this).frame_info) {
            sb(this).frames_to_advance -= 1.0;
            sb(this).time_since_last_frame -= sb(this).time_between_anim_frames;
            continue;
        }
        if sb(this).crossfade_frames {
            <T as SpriteRootVirtual>::set_color(this.clone(), Vec4::new(1.0, 1.0, 1.0, 1.0));
        }
        let me: Gc<dyn SpriteBaseVirtual> = this.clone();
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
                if let Some(d) = sb(this).anim_complete_delegate.clone() {
                    d(Some(me.clone()));
                }
                <T as SpriteBaseVirtual>::play_anim(this.clone(), sb(this).default_anim);
                return false;
            }
            UVAnimation_ANIM_END_ACTION::Hide => {
                <T as SpriteRootVirtual>::hide(this.clone(), true);
            }
            UVAnimation_ANIM_END_ACTION::Deactivate => {
                scene::set_active(&sr(this).base.game_object(), false);
            }
            UVAnimation_ANIM_END_ACTION::Destroy => {
                if let Some(d) = sb(this).anim_complete_delegate.clone() {
                    d(Some(me.clone()));
                }
                <T as SpriteRootVirtual>::delete(this.clone());
                scene::destroy(&sr(this).base.game_object());
            }
        }
        if let Some(d) = sb(this).anim_complete_delegate.clone() {
            d(Some(me.clone()));
        }
        if !sb(this).animating {
            asb(this).cur_anim = None;
        }
        return false;
    }
    if sb(this).crossfade_frames {
        let cur_position = UVAnimation::get_cur_position(&cur_anim);
        let step_direction = UVAnimation::step_direction(&cur_anim);
        UVAnimation::get_next_frame(&cur_anim, &mut sb(this).next_frame_info);
        let uvs2 = sb(this).next_frame_info.uvs;
        if let Some(uvs) = sr(this).m_sprite_mesh.as_ref().and_then(|m| sprite_mesh_uvs_mut(m, true)) {
            uvs[0].x = uvs2.x;
            uvs[0].y = uvs2.y + uvs2.height;
            uvs[1].x = uvs2.x;
            uvs[1].y = uvs2.y;
            uvs[2].x = uvs2.x + uvs2.width;
            uvs[2].y = uvs2.y;
            uvs[3].x = uvs2.x + uvs2.width;
            uvs[3].y = uvs2.y + uvs2.height;
        }
        UVAnimation::set_current_frame(&cur_anim, cur_position);
        UVAnimation::set_step_direction(&cur_anim, step_direction);
        <T as SpriteRootVirtual>::set_color(this.clone(), Vec4::new(1.0, 1.0, 1.0, 1.0 - sb(this).frames_to_advance));
    }
    sr(this).uv_rect = sr(this).frame_info.uvs;
    SpriteRoot::set_bleed_compensation(this);
    if sr(this).auto_resize || sr(this).pixel_perfect {
        SpriteRoot::calc_size(this);
    } else if sr(this).anchor == SpriteRoot_ANCHOR_METHOD::TEXTURE_OFFSET {
        <T as SpriteRootVirtual>::set_size(this.clone(), sr(this).width, sr(this).height);
    }
    true
}

/// AutoSpriteBase.PlayAnim(int index)
pub fn asb_play_anim<T: AutoSpriteBaseVirtual>(this: &Gc<T>, index: i32) {
    if index as i64 >= asb(this).animations.len() as i64 {
        log_error(&format!("ERROR: Animation index {} is out of bounds!", index));
    } else {
        AutoSpriteBase::play_anim_2(this, asb(this).animations[index as usize].clone(), 0);
    }
}

/// AutoSpriteBase.PlayAnim(string name)
pub fn asb_play_anim_1<T: AutoSpriteBaseVirtual>(this: &Gc<T>, name: &str) {
    AutoSpriteBase::play_anim_5(this, name, 0);
}

/// AutoSpriteBase.PlayAnimInReverse(int index)
pub fn asb_play_anim_in_reverse<T: AutoSpriteBaseVirtual>(this: &Gc<T>, index: i32) {
    if index as i64 >= asb(this).animations.len() as i64 {
        log_error(&format!("ERROR: Animation index {} is out of bounds!", index));
    } else {
        AutoSpriteBase::play_anim_in_reverse_2(this, asb(this).animations[index as usize].clone());
    }
}

/// AutoSpriteBase.PlayAnimInReverse(string name)
pub fn asb_play_anim_in_reverse_1<T: AutoSpriteBaseVirtual>(this: &Gc<T>, name: &str) {
    for i in 0..asb(this).animations.len() {
        let a = asb(this).animations[i].clone().unwrap();
        if a.uv_animation().name == name {
            UVAnimation::play_in_reverse(&a);
            AutoSpriteBase::play_anim_in_reverse_2(this, Some(a));
            return;
        }
    }
    log_error(&format!("ERROR: Animation \"{}\" not found!", name));
}

/// AutoSpriteBase.StopAnim
pub fn asb_stop_anim<T: AutoSpriteBaseVirtual>(this: &Gc<T>) {
    <T as SpriteBaseVirtual>::remove_from_animated_list(this.clone());
    if let Some(a) = asb(this).cur_anim.clone() {
        UVAnimation::reset(&a);
    }
    SpriteBase::revert_to_static(this);
}

/// AutoSpriteBase.AddToAnimatedList
pub fn asb_add_to_animated_list<T: AutoSpriteBaseVirtual + ISpriteAnimatable>(this: &Gc<T>) {
    if !sb(this).animating && application::is_playing() && sr(this).base.game_object().active_in_hierarchy() {
        sb(this).animating = true;
        SpriteAnimationPump::add(Some(this.clone()));
    }
}

/// AutoSpriteBase.RemoveFromAnimatedList
pub fn asb_remove_from_animated_list<T: AutoSpriteBaseVirtual + ISpriteAnimatable>(this: &Gc<T>) {
    SpriteAnimationPump::remove(Some(this.clone()));
    sb(this).animating = false;
}

/// AutoSpriteBase.GetStateIndex
pub fn asb_get_state_index<T: AutoSpriteBaseVirtual>(this: &Gc<T>, state_name: &str) -> i32 {
    for i in 0..asb(this).animations.len() {
        let a = asb(this).animations[i].clone().unwrap();
        // string.Equals(.., StringComparison.CurrentCultureIgnoreCase)
        if a.uv_animation().name.to_lowercase() == state_name.to_lowercase() {
            return i as i32;
        }
    }
    -1
}

/// AutoSpriteBase.SetState
pub fn asb_set_state<T: AutoSpriteBaseVirtual>(this: &Gc<T>, index: i32) {
    <T as SpriteBaseVirtual>::play_anim(this.clone(), index);
}

/// AutoSpriteBase.GetDefaultPixelSize (editor atlas builder only)
pub fn asb_get_default_pixel_size<T: AutoSpriteBaseVirtual>(
    this: &Gc<T>,
    guid2_path: crate::btb2::assembly_c_sharp::path_from_guid_delegate::PathFromGUIDDelegate,
    loader: crate::btb2::assembly_c_sharp::asset_loader_delegate::AssetLoaderDelegate,
) -> Vec2 {
    let default_state = <T as AutoSpriteBaseVirtual>::default_state(this.clone());
    let default_frame = <T as AutoSpriteBaseVirtual>::default_frame(this.clone());
    let Some(default_state) = default_state else { return Vec2::ZERO; };
    // `frameGUIDs == null`: PORT: a non-nullable Vec.
    if default_state.frame_gui_ds.is_empty() {
        return Vec2::ZERO;
    }
    let Some(default_frame) = default_frame else {
        log_warning(&format!("Sprite \"{}\" does not seem to have been built to an atlas yet.", sr(this).base.game_object().name));
        return Vec2::ZERO;
    };
    // (Texture2D)loader(guid2Path(frameGUIDs[0]), typeof(Texture2D)): PORT: editor asset database only;
    // the runtime has no loader, so it takes the `texture2D == null` branch like a missing asset.
    let _ = (guid2_path, loader);
    let mut result = Vec2::ZERO;
    if let Some(m) = SpriteRoot::sprite_mesh(this) {
        if let Some(t) = m.material().and_then(|mat| mat.main_texture()) {
            result = Vec2::new(default_frame.uvs.width * t.width as f32, default_frame.uvs.height * t.height as f32);
        }
    }
    result
}

// ==================================================================== AutoSpriteControlBase base bodies

fn ascb<T: AutoSpriteControlBaseVirtual + ?Sized>(t: &Gc<T>) -> &'static mut AutoSpriteControlBase {
    let p: *mut AutoSpriteControlBase = t.m().auto_sprite_control_base_mut();
    unsafe { &mut *p }
}

/// Every AutoSpriteControlBase leaf: the interfaces the base bodies pass `this` as.
pub trait AscbLeaf: AutoSpriteControlBaseVirtual + IUIObject + IControl + ISpriteAnimatable + Component + Sized {}
impl<T: AutoSpriteControlBaseVirtual + IUIObject + IControl + ISpriteAnimatable + Component + Sized> AscbLeaf for T {}

/// AutoSpriteControlBase.Text.get
pub fn ascb_text<T: AutoSpriteControlBaseVirtual>(this: &Gc<T>) -> String {
    ascb(this).text.clone().unwrap_or_default()
}

/// AutoSpriteControlBase.Text.set
pub fn ascb_set_text<T: AscbLeaf>(this: &Gc<T>, value: String) {
    let a = ascb(this);
    a.text = Some(value);
    if a.sprite_text.is_none() {
        if a.text.as_deref() == Some("") {
            return;
        }
        let Some(ui) = UIManager::instance() else {
            log_warning("Warning: No UIManager exists in the scene. A UIManager with a default font is required to automatically add text to a control.");
            return;
        };
        if ui.default_font.is_none() {
            log_warning("Warning: No default font defined.  A UIManager object with a default font is required to automatically add text to a control.");
            return;
        }
        let me_go = sr(this).base.game_object();
        let game_object = GameObject::new("New Game Object");
        game_object.m().layer = me_go.layer;
        scene::set_parent(&game_object.transform, Some(&sr(this).base.transform()), true);
        game_object.transform.m().local_position = Vec3::ZERO;
        game_object.transform.m().local_rotation = crate::engine::Quat::IDENTITY;
        game_object.m().name = "control_text".to_string();
        let mesh_renderer = scene::add_component(&game_object, MeshRenderer::empty());
        if let Some(mat) = ui.default_font_material.clone() {
            mesh_renderer.m().set_shared_material(Some(mat)); // PORT: renderer.material = m (instance copy not needed: the font material is never edited per control)
        }
        let st = scene::add_component(&game_object, SpriteText::default());
        a.sprite_text = Some(st.clone());
        st.m().font = ui.default_font.clone();
        st.m().offset_z = a.text_offset_z;
        st.set_persistent(sr(this).persistent);
        st.set_parent(Some(this.clone()));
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
        <T as AutoSpriteControlBaseVirtual>::update_collider(this.clone());
    }
}

fn each_layer<T: AutoSpriteControlBaseVirtual>(this: &Gc<T>, mut f: impl FnMut(Gc<dyn SpriteRootVirtual>)) {
    let layers = ascb(this).aggregate_layers.clone();
    for i in 0..layers.len() {
        for j in 0..layers[i].len() {
            f(layers[i][j].clone().unwrap());
        }
    }
}

/// AutoSpriteControlBase.Clipped.set
pub fn ascb_set_clipped<T: AutoSpriteControlBaseVirtual>(this: &Gc<T>, value: bool) {
    if sr(this).ignore_clipping {
        return;
    }
    sr_set_clipped(this, value);
    if let Some(st) = ascb(this).sprite_text.clone() {
        st.set_clipped(value);
    }
    each_layer(this, |l| l.set_clipped(value));
    <T as AutoSpriteControlBaseVirtual>::update_collider(this.clone());
}

/// AutoSpriteControlBase.ClippingRect.set
pub fn ascb_set_clipping_rect<T: AutoSpriteControlBaseVirtual>(this: &Gc<T>, value: Rect3D) {
    if sr(this).ignore_clipping {
        return;
    }
    sr_set_clipping_rect(this, value);
    if let Some(st) = ascb(this).sprite_text.clone() {
        st.set_clipping_rect(value);
    }
    each_layer(this, |l| l.set_clipping_rect(value));
    <T as AutoSpriteControlBaseVirtual>::update_collider(this.clone());
}

/// AutoSpriteControlBase.RenderCamera.set
pub fn ascb_set_render_camera<T: AutoSpriteControlBaseVirtual>(this: &Gc<T>, value: Option<Gc<Camera>>) {
    sr_set_render_camera(this, value.clone());
    if let Some(st) = ascb(this).sprite_text.clone() {
        st.set_render_camera(value);
    }
}

/// AutoSpriteControlBase.Container.set
pub fn ascb_set_container<T: AutoSpriteControlBaseVirtual>(this: &Gc<T>, value: Option<Gc<dyn crate::btb2::assembly_c_sharp::iui_container::IUIContainer>>) {
    if let Some(container) = ascb(this).container.clone() {
        each_layer(this, |l| container.clone().remove_child(Some(l.sprite_root().base.game_object())));
        if let Some(st) = ascb(this).sprite_text.clone() {
            container.clone().remove_child(Some(st.base.game_object()));
        }
    }
    if let Some(v) = value.clone() {
        each_layer(this, |l| v.clone().add_child(Some(l.sprite_root().base.game_object())));
        if let Some(st) = ascb(this).sprite_text.clone() {
            v.clone().add_child(Some(st.base.game_object()));
        }
    }
    ascb(this).container = value;
}

/// AutoSpriteControlBase.Init
pub fn ascb_init<T: AutoSpriteControlBaseVirtual>(this: &Gc<T>) {
    ascb(this).null_camera = sr(this).render_camera.is_none();
    sr_init(this);
}

/// AutoSpriteControlBase.Start
pub fn ascb_start<T: AscbLeaf>(this: &Gc<T>) {
    sb_start(this);
    if UIManager::exists() {
        let ui = UIManager::instance().unwrap();
        if ascb(this).null_camera && !ui.ui_cameras.is_empty() {
            <T as SpriteRootVirtual>::set_camera_1(this.clone(), ui.ui_cameras[0].as_ref().unwrap().camera.clone());
        }
        if application::is_playing() {
            let a = ascb(this);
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
    if let Some(st) = ascb(this).sprite_text.clone() {
        st.set_persistent(sr(this).persistent);
        st.set_parent(Some(this.clone()));
    }
}

/// AutoSpriteControlBase.TruncateTop
pub fn ascb_truncate_top<T: AutoSpriteControlBaseVirtual>(this: &Gc<T>, pct: f32) {
    sr_truncate_top(this, pct);
    each_layer(this, |l| l.truncate_top(pct));
}
/// AutoSpriteControlBase.TruncateBottom
pub fn ascb_truncate_bottom<T: AutoSpriteControlBaseVirtual>(this: &Gc<T>, pct: f32) {
    sr_truncate_bottom(this, pct);
    each_layer(this, |l| l.truncate_bottom(pct));
}
/// AutoSpriteControlBase.TruncateLeft
pub fn ascb_truncate_left<T: AutoSpriteControlBaseVirtual>(this: &Gc<T>, pct: f32) {
    sr_truncate_left(this, pct);
    each_layer(this, |l| l.truncate_left(pct));
}
/// AutoSpriteControlBase.TruncateRight
pub fn ascb_truncate_right<T: AutoSpriteControlBaseVirtual>(this: &Gc<T>, pct: f32) {
    sr_truncate_right(this, pct);
    each_layer(this, |l| l.truncate_right(pct));
}
/// AutoSpriteControlBase.Untruncate
pub fn ascb_untruncate<T: AutoSpriteControlBaseVirtual>(this: &Gc<T>) {
    sr_untruncate(this);
    each_layer(this, |l| l.untruncate());
}

/// AutoSpriteControlBase.Unclip
pub fn ascb_unclip<T: AutoSpriteControlBaseVirtual>(this: &Gc<T>) {
    if sr(this).ignore_clipping {
        return;
    }
    sr_unclip(this);
    if let Some(st) = ascb(this).sprite_text.clone() {
        st.unclip();
    }
    each_layer(this, |l| l.unclip());
    <T as AutoSpriteControlBaseVirtual>::update_collider(this.clone());
}

/// AutoSpriteControlBase.SetCamera(Camera c)
pub fn ascb_set_camera_1<T: AutoSpriteControlBaseVirtual>(this: &Gc<T>, c: Option<Gc<Camera>>) {
    sr_set_camera_1(this, c.clone());
    if let Some(st) = ascb(this).sprite_text.clone() {
        st.set_camera_1(c);
    }
    if sr(this).pixel_perfect {
        <T as AutoSpriteControlBaseVirtual>::update_collider(this.clone());
    }
}

/// AutoSpriteControlBase.Hide
pub fn ascb_hide<T: AutoSpriteControlBaseVirtual>(this: &Gc<T>, tf: bool) {
    if !sr(this).m_started {
        <T as SpriteRootVirtual>::start(this.clone());
    }
    let col = collider_of(&sr(this).base);
    if !SpriteRoot::is_hidden(this) && tf {
        if let Some(c) = col.as_ref().filter(|c| c.is_box()) {
            if application::is_playing() {
                ascb(this).saved_collider_size = box_size(c).unwrap();
                set_box_size(c, Vec3::ZERO);
            }
        }
    } else if SpriteRoot::is_hidden(this) && !tf {
        if let Some(c) = col.as_ref().filter(|c| c.is_box()) {
            set_box_size(c, ascb(this).saved_collider_size);
        }
    }
    sb_hide(this, tf);
    each_layer(this, |l| l.hide(tf));
    if let Some(st) = ascb(this).sprite_text.clone() {
        st.hide(tf);
    }
    if !tf {
        <T as AutoSpriteControlBaseVirtual>::update_collider(this.clone());
    }
}

/// AutoSpriteControlBase.Copy(SpriteRoot s)
pub fn ascb_copy<T: AutoSpriteControlBaseVirtual>(this: &Gc<T>, s: Option<Gc<dyn SpriteRootVirtual>>) {
    <T as AutoSpriteControlBaseVirtual>::copy_3(this.clone(), s, ControlCopyFlags::All);
}

/// AutoSpriteControlBase.Copy(SpriteRoot s, ControlCopyFlags flags)
/// Returns false when the C# would have thrown (NullReferenceException on `base.collider.GetType()`), so an
/// overriding Copy that calls `base.Copy(s, flags)` first stops there too, as the exception would end it.
pub fn ascb_copy_3<T: AscbLeaf>(this: &Gc<T>, s: Option<Gc<dyn SpriteRootVirtual>>, flags: ControlCopyFlags) -> bool {
    let src = s.clone().unwrap();
    if has_flag(flags, ControlCopyFlags::Appearance) {
        if application::is_playing() && SpriteRoot::started(&src) {
            asb_copy(this, s.clone());
        } else {
            asb_copy_all(this, s.clone());
        }
        if as_auto_sprite_control_base(&src).is_none() {
            if sr(this).auto_resize || sr(this).pixel_perfect {
                SpriteRoot::calc_size(this);
            } else {
                <T as SpriteRootVirtual>::set_size(this.clone(), sr(&src).width, sr(&src).height);
            }
            SpriteRoot::set_bleed_compensation(this);
            return true;
        }
    }
    let o_dyn = as_auto_sprite_control_base(&src).expect("InvalidCastException: SpriteRoot -> AutoSpriteControlBase");
    let o = ascb(&o_dyn);
    if has_flag(flags, ControlCopyFlags::Transitions) {
        let is_toggle = Gc::<UIStateToggleBtn>::from_any(&<dyn AutoSpriteControlBaseVirtual as AutoSpriteControlBaseVirtual>::into_any_rc(o_dyn.clone())).is_some();
        if is_toggle || !application::is_playing() {
            let src_tr = o_dyn.clone().transitions();
            // `Transitions != null`: PORT: a non-nullable Vec.
            let mut tr: Vec<Option<Gc<EZTransitionList>>> = vec![None; src_tr.len()];
            for i in 0..tr.len() {
                tr[i] = Some(EZTransitionList::new_1());
            }
            <T as AutoSpriteControlBaseVirtual>::set_transitions(this.clone(), tr.clone());
            for i in 0..tr.len() {
                src_tr[i].as_ref().unwrap().copy_to_new_1(tr[i].clone(), true);
            }
        } else {
            let tr = <T as AutoSpriteControlBaseVirtual>::transitions(this.clone());
            let src_tr = o_dyn.clone().transitions();
            let mut j = 0;
            while j < tr.len() && j < src_tr.len() {
                src_tr[j].as_ref().unwrap().copy_to_1(tr[j].clone(), true);
                j += 1;
            }
        }
    }
    if has_flag(flags, ControlCopyFlags::Text) {
        if ascb(this).sprite_text.is_none() {
            if let Some(ost) = o.sprite_text.clone() {
                let game_object = uc::instantiate(&ost.base.game_object()).unwrap();
                scene::set_parent(&game_object.transform, Some(&sr(this).base.transform()), true);
                let ot = ost.base.transform();
                game_object.transform.m().local_position = ot.local_position;
                game_object.transform.m().local_scale = ot.local_scale;
                game_object.transform.m().local_rotation = ot.local_rotation;
            }
        }
        if let Some(st) = ascb(this).sprite_text.clone() {
            st.copy(o.sprite_text.clone());
        }
        ascb(this).text = o.text.clone();
        ascb(this).text_offset_z = o.text_offset_z;
        ascb(this).include_text_in_auto_collider = o.include_text_in_auto_collider;
    }
    if has_flag(flags, ControlCopyFlags::Data) {
        ascb(this).data = o.data.clone();
    }
    if has_flag(flags, ControlCopyFlags::Appearance) {
        let my_go = sr(this).base.game_object();
        if let Some(ocol) = collider_of(&sr(&src).base) {
            // BTB2 dropped BTB1's "if (base.collider == null) AddComponent(...)": `base.collider.GetType()`
            // on a control without a collider throws NullReferenceException, which ends Copy here.
            // PORT: the exception is logged, the rest of Copy skipped and false returned so the overriding
            // caller stops as well (Unity aborts the calling message).
            let col = match collider_of(&sr(this).base) {
                Some(c) => c,
                None => {
                    log_error("NullReferenceException: AutoSpriteControlBase.Copy (base.collider is null)");
                    return false;
                }
            };
            if same_collider_type(&col.shape, &ocol.shape) {
                copy_collider_settings(&col, &ocol);
                col.m().is_trigger = ocol.is_trigger;
            }
        } else if application::is_playing() {
            let w = sr(this).width;
            let h = sr(this).height;
            let col = collider_of(&sr(this).base);
            if col.is_none() && w != 0.0 && h != 0.0 && !w.is_nan() && !h.is_nan() {
                let mut c = Collider::new_box(SpriteRoot::get_center_point(&src), Vec3::new(sr(&src).width, sr(&src).height, 0.001));
                c.is_trigger = true;
                scene::add_component(&my_go, c);
            } else if let Some(c) = col.as_ref().filter(|c| c.is_box()) {
                set_box_size(c, Vec3::new(sr(&src).width, sr(&src).height, 0.001));
                set_box_center(c, SpriteRoot::get_center_point(&src));
            } else if let Some(c) = col.as_ref().filter(|c| c.is_sphere()) {
                if let ColliderShape::Sphere { .. } = c.shape {
                    c.m().shape = ColliderShape::Sphere { center: SpriteRoot::get_center_point(&src), radius: mathf::max(sr(&src).width, sr(&src).height) };
                }
            }
        }
    }
    if has_flag(flags, ControlCopyFlags::DragDrop) {
        ascb(this).is_draggable = o.is_draggable;
        ascb(this).drag_offset = o.drag_offset;
        ascb(this).cancel_drag_easing = o.cancel_drag_easing;
        ascb(this).cancel_drag_duration = o.cancel_drag_duration;
    }
    if has_flag(flags, ControlCopyFlags::Settings) {
        ascb(this).detarget_on_disable = o.detarget_on_disable;
    }
    if has_flag(flags, ControlCopyFlags::Invocation) {
        ascb(this).change_delegate = o.change_delegate.clone();
        ascb(this).input_delegate = o.input_delegate.clone();
    }
    if !has_flag(flags, ControlCopyFlags::State) && !has_flag(flags, ControlCopyFlags::Appearance) {
        return true;
    }
    <T as AutoSpriteControlBaseVirtual>::set_container(this.clone(), o_dyn.clone().container());
    if application::is_playing() {
        <T as AutoSpriteControlBaseVirtual>::set_control_is_enabled(this.clone(), o_dyn.clone().control_is_enabled());
        <T as SpriteRootVirtual>::hide(this.clone(), SpriteRoot::is_hidden(&o_dyn));
    }
    if let Some(cur) = asb(this).cur_anim.clone() {
        if cur.uv_animation().index == -1 {
            if let Some(oc) = asb(&o_dyn).cur_anim.clone() {
                asb(this).cur_anim = UVAnimation::clone_1(&oc);
            }
            AutoSpriteBase::play_anim_3(this, asb(this).cur_anim.clone());
        } else {
            <T as SpriteRootVirtual>::set_state(this.clone(), cur.uv_animation().index);
        }
    } else {
        <T as SpriteRootVirtual>::set_state(this.clone(), 0);
    }
    true
}

/// AutoSpriteControlBase.Awake
pub fn ascb_awake<T: AscbLeaf>(this: &Gc<T>) {
    asb_awake(this);
    let me: Gc<dyn IUIObject> = this.clone();
    match ascb(this).drag_drop_helper.clone() {
        None => ascb(this).drag_drop_helper = Some(EZDragDropHelper::new(Some(me))),
        Some(h) => h.m().host = Some(me),
    }
    if collider_of(&sr(this).base).is_some() {
        ascb(this).custom_collider = true;
    }
    <T as SpriteRootVirtual>::init(this.clone());
    let t = this.clone();
    SpriteBase::add_sprite_resized_delegate(this, Some(Rc::new(move |w: f32, h: f32, s: Option<Gc<dyn SpriteRootVirtual>>| {
        AutoSpriteControlBase::on_resize(&t, w, h, s)
    })));
}

/// AutoSpriteControlBase.OnEnable
pub fn ascb_on_enable<T: AutoSpriteControlBaseVirtual>(this: &Gc<T>) {
    sb_on_enable(this);
    let s = sr(this);
    if s.managed && s.m_sprite_mesh.is_some() && s.m_hidden {
        s.m_sprite_mesh.clone().unwrap().hide(true);
    }
}

/// AutoSpriteControlBase.OnDisable
pub fn ascb_on_disable<T: AscbLeaf>(this: &Gc<T>) {
    sb_on_disable(this);
    if application::is_playing() {
        if EZAnimator::exists() {
            let an = EZAnimator::instance().unwrap();
            an.stop(as_object(&sr(this).base.game_object()));
            an.stop(as_object(this));
        }
        if ascb(this).detarget_on_disable && UIManager::exists() {
            UIManager::instance().unwrap().detarget(Some(this.clone()));
        }
    }
}

/// AutoSpriteControlBase.SetInputDelegate / Add / Remove, SetValueChangedDelegate / Add / Remove
pub fn ascb_set_input_delegate<T: AutoSpriteControlBaseVirtual>(this: &Gc<T>, del: EZInputDelegate) { ascb(this).input_delegate = del; }
pub fn ascb_add_input_delegate<T: AutoSpriteControlBaseVirtual>(this: &Gc<T>, del: EZInputDelegate) {
    ascb(this).input_delegate = combine_input(&ascb(this).input_delegate, &del);
}
pub fn ascb_remove_input_delegate<T: AutoSpriteControlBaseVirtual>(this: &Gc<T>, del: EZInputDelegate) {
    ascb(this).input_delegate = remove_input(&ascb(this).input_delegate, &del);
}

/// AutoSpriteControlBase.OnInput(ref POINTER_INFO ptr)
pub fn ascb_on_input_1<T: AutoSpriteControlBaseVirtual>(this: &Gc<T>, ptr: &mut POINTER_INFO) {
    if let Some(c) = <T as AutoSpriteControlBaseVirtual>::container(this.clone()) {
        ptr.caller_is_control = true;
        c.on_input(ptr.clone());
    }
}

/// AutoSpriteControlBase.DoMirror (editor only: `!Application.isPlaying`)
pub fn ascb_do_mirror<T: AscbLeaf>(this: &Gc<T>) {
    if !application::is_playing() {
        let s = sr(this);
        if s.screen_size.x == 0.0 || s.screen_size.y == 0.0 {
            <T as SpriteRootVirtual>::start(this.clone());
        }
        if s.mirror.is_none() {
            let m: Gc<dyn SpriteRootMirrorVirtual> = Gc::new(AutoSpriteControlBaseMirror::default());
            s.mirror = Some(m.clone());
            m.mirror(Some(this.clone()));
        }
        let m = s.mirror.clone().unwrap();
        m.clone().validate(Some(this.clone()));
        if m.clone().did_change(Some(this.clone())) {
            <T as SpriteRootVirtual>::init(this.clone());
            m.mirror(Some(this.clone()));
        }
    }
}

// ==================================================================== ControlBase base bodies

fn cb<T: ControlBaseVirtual + ?Sized>(t: &Gc<T>) -> &'static mut ControlBase {
    let p: *mut ControlBase = t.m().control_base_mut();
    unsafe { &mut *p }
}

/// ControlBase.Text.get
pub fn cb_text<T: ControlBaseVirtual>(this: &Gc<T>) -> String {
    cb(this).text.clone()
}

/// ControlBase.Text.set
pub fn cb_set_text<T: ControlBaseVirtual + IControl>(this: &Gc<T>, value: String) {
    let c = cb(this);
    c.text = value;
    if c.sprite_text.is_none() {
        if c.text.is_empty() {
            return;
        }
        let Some(ui) = UIManager::instance() else {
            log_warning("Warning: No UIManager exists in the scene. A UIManager with a default font is required to automatically add text to a control.");
            return;
        };
        if ui.default_font.is_none() {
            log_warning("Warning: No default font defined.  A UIManager object with a default font is required to automatically add text to a control.");
            return;
        }
        let game_object = GameObject::new("New Game Object");
        game_object.m().layer = c.base.game_object().layer;
        scene::set_parent(&game_object.transform, Some(&c.base.transform()), true);
        game_object.transform.m().local_position = Vec3::ZERO;
        game_object.transform.m().local_rotation = crate::engine::Quat::IDENTITY;
        game_object.m().name = "control_text".to_string();
        let mesh_renderer = scene::add_component(&game_object, MeshRenderer::empty());
        if let Some(mat) = ui.default_font_material.clone() {
            mesh_renderer.m().set_shared_material(Some(mat)); // PORT: renderer.material = m (see ascb_set_text)
        }
        let st = scene::add_component(&game_object, SpriteText::default());
        c.sprite_text = Some(st.clone());
        st.m().font = ui.default_font.clone();
        st.m().offset_z = c.text_offset_z;
        st.set_parent(Some(this.clone()));
        st.m().anchor = c.default_text_anchor;
        st.m().alignment = c.default_text_alignment;
        st.m().pixel_perfect = true;
        st.start();
    }
    let st = c.sprite_text.clone().unwrap();
    st.set_text(c.text.clone());
    c.text = st.text();
    if c.include_text_in_auto_collider {
        <T as ControlBaseVirtual>::update_collider(this.clone());
    }
}

/// ControlBase.Awake
pub fn cb_awake<T: ControlBaseVirtual + IUIObject>(this: &Gc<T>) {
    if collider_of(&cb(this).base).is_some() {
        cb(this).custom_collider = true;
    }
    let me: Gc<dyn IUIObject> = this.clone();
    match cb(this).drag_drop_helper.clone() {
        None => cb(this).drag_drop_helper = Some(EZDragDropHelper::new(Some(me))),
        Some(h) => h.m().host = Some(me),
    }
}

/// ControlBase.Start
pub fn cb_start<T: ControlBaseVirtual + IControl>(this: &Gc<T>) {
    if let Some(st) = cb(this).sprite_text.clone() {
        st.set_parent(Some(this.clone()));
    }
    if UIManager::exists() && application::is_playing() {
        let ui = UIManager::instance().unwrap();
        let c = cb(this);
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

/// ControlBase.OnInput(ref POINTER_INFO ptr)
pub fn cb_on_input_1<T: ControlBaseVirtual>(this: &Gc<T>, ptr: &mut POINTER_INFO) {
    if let Some(c) = <T as ControlBaseVirtual>::container(this.clone()) {
        ptr.caller_is_control = true;
        c.on_input(ptr.clone());
    }
}

/// ControlBase.Copy(IControl ctl, ControlCopyFlags flags)
pub fn cb_copy_1<T: ControlBaseVirtual>(this: &Gc<T>, ctl: Option<Gc<dyn IControl>>, flags: ControlCopyFlags) {
    // `ctl is ControlBase`: the only ControlBase subclass is UIStateToggleBtn3D.
    let Some(control_base) = ctl.as_ref().and_then(|c| gc_cast::<dyn IControl, UIStateToggleBtn3D>(c)) else { return; };
    let o = cb(&control_base);
    if has_flag(flags, ControlCopyFlags::Transitions) {
        // `controlBase is UIStateToggleBtn3D`: always true (see above).
        let src_tr = <UIStateToggleBtn3D as ControlBaseVirtual>::transitions(control_base.clone());
        // ((UIStateToggleBtn3D)this).transitions = new EZTransitionList[n]: `this` is a UIStateToggleBtn3D too.
        let me3d = gc_cast::<T, UIStateToggleBtn3D>(this).expect("InvalidCastException: ControlBase -> UIStateToggleBtn3D");
        me3d.m().transitions = vec![None; src_tr.len()];
        let tr = <T as ControlBaseVirtual>::transitions(this.clone());
        for i in 0..tr.len() {
            src_tr[i].as_ref().unwrap().copy_to_new_1(tr[i].clone(), true);
        }
    }
    if has_flag(flags, ControlCopyFlags::Text) {
        if cb(this).sprite_text.is_none() {
            if let Some(ost) = o.sprite_text.clone() {
                let game_object = uc::instantiate(&ost.base.game_object()).unwrap();
                scene::set_parent(&game_object.transform, Some(&cb(this).base.transform()), true);
                let ot = ost.base.transform();
                game_object.transform.m().local_position = ot.local_position;
                game_object.transform.m().local_scale = ot.local_scale;
                game_object.transform.m().local_rotation = ot.local_rotation;
            }
        }
        let t = <UIStateToggleBtn3D as ControlBaseVirtual>::text(control_base.clone());
        <T as ControlBaseVirtual>::set_text(this.clone(), t);
    }
    if has_flag(flags, ControlCopyFlags::Appearance) {
        let col = collider_of(&cb(this).base).unwrap();
        let ocol = collider_of(&o.base).unwrap();
        if same_collider_type(&col.shape, &ocol.shape) {
            copy_collider_settings(&col, &ocol);
            col.m().is_trigger = ocol.is_trigger;
        }
    }
    if has_flag(flags, ControlCopyFlags::Invocation) {
        cb(this).change_delegate = o.change_delegate.clone();
        cb(this).input_delegate = o.input_delegate.clone();
    }
    if has_flag(flags, ControlCopyFlags::State) {
        <T as ControlBaseVirtual>::set_container(this.clone(), <UIStateToggleBtn3D as ControlBaseVirtual>::container(control_base.clone()));
        if application::is_playing() {
            <T as ControlBaseVirtual>::set_control_is_enabled(this.clone(), <UIStateToggleBtn3D as ControlBaseVirtual>::control_is_enabled(control_base.clone()));
        }
    }
}

// ==================================================================== mirrors (editor only)

/// SpriteRootMirror.Mirror
pub fn srm_mirror(m: &mut SpriteRootMirror, s: &Gc<dyn SpriteRootVirtual>) {
    let o = sr(s);
    m.managed = o.managed;
    m.manager = o.manager.clone();
    m.draw_layer = o.draw_layer;
    m.plane = o.plane;
    m.winding = o.winding;
    m.width = o.width;
    m.height = o.height;
    m.bleed_compensation = o.bleed_compensation;
    m.anchor = o.anchor;
    m.offset = o.offset;
    m.color = o.color;
    m.pixel_perfect = o.pixel_perfect;
    m.auto_resize = o.auto_resize;
    m.render_camera = o.render_camera.clone();
    m.hide_at_start = o.hide_at_start;
}

/// SpriteRootMirror.Validate
pub fn srm_validate(s: &Gc<dyn SpriteRootVirtual>) -> bool {
    let o = sr(s);
    if o.pixel_perfect {
        o.auto_resize = true;
    }
    true
}

fn opt_ptr_eq<A: ?Sized>(a: &Option<Gc<A>>, b: &Option<Gc<A>>) -> bool {
    match (a, b) { (None, None) => true, (Some(a), Some(b)) => a.addr() == b.addr(), _ => false }
}

/// SpriteRootMirror.DidChange (calls the mirror's own virtual handlers)
pub fn srm_did_change<M: SpriteRootMirrorVirtual>(this: &Gc<M>, s: &Gc<dyn SpriteRootVirtual>) -> bool {
    let o = sr(s);
    let m = this.m().sprite_root_mirror_mut();
    if o.managed != m.managed {
        <M as SpriteRootMirrorVirtual>::handle_manage_state(this.clone(), Some(s.clone()));
        return true;
    }
    if !opt_ptr_eq(&o.manager, &m.manager) {
        <M as SpriteRootMirrorVirtual>::update_manager(this.clone(), Some(s.clone()));
        return true;
    }
    if o.draw_layer != m.draw_layer {
        <M as SpriteRootMirrorVirtual>::handle_draw_layer_change(this.clone(), Some(s.clone()));
        return true;
    }
    if o.plane != m.plane { return true; }
    if o.winding != m.winding { return true; }
    if o.width != m.width { return true; }
    if o.height != m.height { return true; }
    if o.bleed_compensation != m.bleed_compensation { return true; }
    if o.anchor != m.anchor { return true; }
    if o.offset != m.offset { return true; }
    if o.color.x != m.color.x || o.color.y != m.color.y || o.color.z != m.color.z || o.color.w != m.color.w { return true; }
    if o.pixel_perfect != m.pixel_perfect { return true; }
    if o.auto_resize != m.auto_resize { return true; }
    if !opt_ptr_eq(&o.render_camera, &m.render_camera) { return true; }
    if o.hide_at_start != m.hide_at_start {
        s.clone().hide(o.hide_at_start);
        return true;
    }
    false
}

// ==================================================================== Unity value equality, RaycastHit.textureCoord, WaitForEndOfFrame

/// `a != b` for Vector3 (Unity 4: equal when the squared distance is below 9.99999944E-11).
pub fn v3_ne(a: Vec3, b: Vec3) -> bool {
    !((a - b).length_squared() < 9.99999944e-11)
}

/// `a != b` for Quaternion (Unity 4: equal when Dot(a, b) > 0.999999).
pub fn quat_ne(a: crate::engine::Quat, b: crate::engine::Quat) -> bool {
    !(a.dot(b) > 0.999999)
}

/// `hit.textureCoord` (a default RaycastHit, i.e. no hit, gives (0, 0)): engine RaycastHit::texture_coord.
pub fn raycast_hit_texture_coord(hit: &Option<crate::engine::physics::RaycastHit>) -> Vec2 {
    match hit { Some(h) => h.texture_coord(), None => Vec2::ZERO }
}

/// `yield return new WaitForEndOfFrame()`: resumes after this frame's cameras and OnGUI (engine coroutine
/// phase EndOfFrame).
pub async fn wait_for_end_of_frame() {
    crate::engine::coroutine::wait_end_of_frame().await;
}