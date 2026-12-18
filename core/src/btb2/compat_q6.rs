//! Helpers for the EZGUI / SpriteManager 2 ports of job p4 (EZAnimation, EZAnimator, EZLinkedList,
//! AutoSprite*, ControlBase*, EZScreenPlacement, EZDragDropHelper) that exist nowhere else:
//! - multicast delegates (Delegate.Combine / Delegate.Remove) over the `Option<Rc<dyn Fn..>>` delegate types;
//! - Mathf through double precision like Unity's Mathf (`(float)Math.Sin((double)f)`);
//! - converting a generic `&Gc<T: XVirtual + ?Sized>` (a base-class method's `this`) to `Gc<dyn XVirtual>`;
//! - the base-class bodies of virtual methods that the subclasses call as `base.X()`.
//! (The engine features these used to miss are in the engine now: engine/messages.rs.)

use std::any::Any;
use std::cell::RefCell;
use std::collections::HashMap;
use std::rc::{Rc, Weak};

use crate::engine::Gc;
use crate::btb2::assembly_c_sharp::ez_animation::EZAnimationVirtual;

// ------------------------------------------------------------------ multicast delegates

thread_local! {
    /// Combined delegate (by address) -> (weak handle to check the address is still that delegate, its
    /// invocation list as `Box<(Weak<D>, Vec<Rc<D>>)>`).
    static MULTICAST: RefCell<HashMap<usize, Box<dyn Any>>> = RefCell::new(HashMap::new());
}

fn rc_addr<D: ?Sized>(d: &Rc<D>) -> usize { Rc::as_ptr(d) as *const u8 as usize }

/// The invocation list of a delegate: the parts of a combined one, else itself.
pub fn delegate_parts<D: ?Sized + 'static>(d: &Rc<D>) -> Vec<Rc<D>> {
    let a = rc_addr(d);
    let found = MULTICAST.with(|m| {
        let mut m = m.borrow_mut();
        let mut stale = false;
        let r = match m.get(&a).and_then(|b| b.downcast_ref::<(Weak<D>, Vec<Rc<D>>)>()) {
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
/// PORT: C# compares each entry by target object + method; a Rust closure has neither, so entries match
/// when they are the same `Rc` (the same delegate value that was added).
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

// ------------------------------------------------------------------ Mathf (double precision like Unity)

pub fn m_sin(f: f32) -> f32 { (f as f64).sin() as f32 }
pub fn m_cos(f: f32) -> f32 { (f as f64).cos() as f32 }
pub fn m_asin(f: f32) -> f32 { (f as f64).asin() as f32 }
pub fn m_sqrt(f: f32) -> f32 { (f as f64).sqrt() as f32 }
pub fn m_pow(f: f32, p: f32) -> f32 { (f as f64).powf(p as f64) as f32 }
/// `(float)Math.PI`.
pub const PI_F: f32 = std::f64::consts::PI as f32;

// ------------------------------------------------------------------ invocation-list builders per delegate type

use crate::btb2::assembly_c_sharp::pointer_info::POINTER_INFO;
use crate::btb2::assembly_c_sharp::ez_drag_drop_params::EZDragDropParams;

/// `delegate void X(ref POINTER_INFO ptr)` (EZInputDelegate, DragDrop_InternalDelegate).
pub fn mc_ptr(v: Vec<Rc<dyn Fn(&mut POINTER_INFO)>>) -> Rc<dyn Fn(&mut POINTER_INFO)> {
    Rc::new(move |p: &mut POINTER_INFO| for d in &v { d(p) })
}
/// `delegate void EZDragDropDelegate(EZDragDropParams parms)`.
pub fn mc_drag_drop(v: Vec<Rc<dyn Fn(EZDragDropParams)>>) -> Rc<dyn Fn(EZDragDropParams)> {
    Rc::new(move |p: EZDragDropParams| for d in &v { d(p.clone()) })
}
/// `delegate void EZValueChangedDelegate(IUIObject obj)`.
pub fn mc_value_changed(v: Vec<Rc<dyn Fn(Option<Gc<dyn crate::btb2::assembly_c_sharp::iui_object::IUIObject>>)>>)
    -> Rc<dyn Fn(Option<Gc<dyn crate::btb2::assembly_c_sharp::iui_object::IUIObject>>)> {
    Rc::new(move |p| for d in &v { d(p.clone()) })
}

// ------------------------------------------------------------------ UnityEngine.Plane

use crate::engine::Vec3;

/// `Vector3.Normalize(v)`.
pub fn v3_normalize(v: Vec3) -> Vec3 {
    let m = v.length();
    if m > 1e-5 { v / m } else { Vec3::ZERO }
}
/// `plane.SetNormalAndPosition(inNormal, inPoint)`.
pub fn plane_set_normal_and_position(p: &mut crate::btb2::unity_compat::Plane, in_normal: Vec3, in_point: Vec3) {
    p.normal = v3_normalize(in_normal);
    p.distance = -p.normal.dot(in_point);
}
/// `plane.Raycast(ray, out enter)`.
pub fn plane_raycast(p: &crate::btb2::unity_compat::Plane, ray: &crate::btb2::unity_compat::Ray, enter: &mut f32) -> bool {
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
pub fn plane_get_distance_to_point(p: &crate::btb2::unity_compat::Plane, point: Vec3) -> f32 {
    p.normal.dot(point) + p.distance
}
/// Unity's `Vector3 == Vector3` (approximate: squared distance below 1e-10).
pub fn v3_eq(a: Vec3, b: Vec3) -> bool { (a - b).length_squared() < 9.99999944e-11 }
/// `camera.ScreenPointToRay(p)`.
pub fn screen_point_to_ray(cam: &Gc<crate::engine::render::Camera>, p: Vec3) -> crate::btb2::unity_compat::Ray {
    let (o, d) = cam.screen_point_to_ray(p);
    crate::btb2::unity_compat::Ray { origin: o, direction: d }
}

// ------------------------------------------------------------------ SendMessage

/// `go.SendMessage(name, arg, SendMessageOptions.DontRequireReceiver)` (engine/messages.rs). The p4 call
/// sites send "OnReposition" (EZScreenPlacement) and "OnEZDragDrop" (EZDragDropHelper); no BTB1 script
/// defines either method, so no receiver is registered and the argument is never read (passed as null).
pub fn send_message_no_receiver(go: &Gc<crate::engine::scene::GameObject>, name: &str) {
    use crate::engine::messages::{send_message, SendMessageOptions};
    send_message(go, name, None, SendMessageOptions::DontRequireReceiver);
}

// ------------------------------------------------------------------ object identity

/// `(object)a == (object)b`: reference equality of two boxed objects.
pub fn obj_eq(a: &crate::btb2::unity_compat::Object, b: &crate::btb2::unity_compat::Object) -> bool {
    match (a, b) {
        (None, None) => true,
        (Some(x), Some(y)) => Rc::as_ptr(x) as *const u8 == Rc::as_ptr(y) as *const u8,
        _ => false,
    }
}

// ------------------------------------------------------------------ casts between base classes / interfaces

/// Something that can be asked "are you a `Gc<T>`?" (C# `obj is T` / `(T)obj`).
pub trait Probe {
    fn get<T: Any>(&self) -> Option<Gc<T>>;
}
/// A `Gc<X>` as `into_any()` / `into_any_rc()` / `CompSlot::any` give it.
impl Probe for Rc<dyn Any> {
    fn get<T: Any>(&self) -> Option<Gc<T>> { Gc::<T>::from_any(self) }
}
/// An interface reference upcast with `iface_probe`.
pub struct IfaceProbe(Rc<std::cell::UnsafeCell<dyn Any>>);
impl Probe for IfaceProbe {
    fn get<T: Any>(&self) -> Option<Gc<T>> {
        let inner: &dyn Any = unsafe { &*self.0.get() };
        if inner.is::<T>() {
            let raw = Rc::into_raw(self.0.clone()) as *const std::cell::UnsafeCell<T>;
            Some(Gc(unsafe { Rc::from_raw(raw) }))
        } else {
            None
        }
    }
}
/// `Gc<dyn ISomething>` (an interface whose trait has `Any` as supertrait) -> a probe for the concrete type.
pub fn iface_probe<U: ?Sized + std::marker::Unsize<dyn Any>>(g: &Gc<U>) -> IfaceProbe {
    let rc: Rc<std::cell::UnsafeCell<dyn Any>> = g.0.clone();
    IfaceProbe(rc)
}
/// The object behind a base-class method's generic `this` (any `XVirtual` has `into_any_rc`).
pub fn obj_of(rc: Rc<dyn Any>) -> crate::btb2::unity_compat::Object { Some(rc) }

macro_rules! cast_list {
    ($name:ident, $tr:path; $($m:ident :: $t:ident),* $(,)?) => {
        pub fn $name(p: &impl Probe) -> Option<Gc<dyn $tr>> {
            use crate::btb2::assembly_c_sharp as a;
            $( if let Some(g) = p.get::<a::$m::$t>() { let r: Gc<dyn $tr> = g; return Some(r); } )*
            None
        }
    };
}
cast_list!(as_uiobject, crate::btb2::assembly_c_sharp::iui_object::IUIObject;
    ui_action_btn::UIActionBtn, ui_bistate_interactive_panel::UIBistateInteractivePanel, ui_btn_change_panel::UIBtnChangePanel,
    ui_btn_load_scene::UIBtnLoadScene, ui_btn_www::UIBtnWWW, ui_button::UIButton, ui_button3d::UIButton3D,
    ui_interactive_panel::UIInteractivePanel, ui_list_button::UIListButton, ui_list_item::UIListItem,
    ui_list_item_container::UIListItemContainer, ui_panel::UIPanel, ui_panel_manager::UIPanelManager, ui_panel_tab::UIPanelTab,
    ui_progress_bar::UIProgressBar, ui_radio_btn::UIRadioBtn, ui_radio_btn3d::UIRadioBtn3D, ui_scroll_knob::UIScrollKnob,
    ui_scroll_list::UIScrollList, ui_slider::UISlider, ui_state_toggle_btn::UIStateToggleBtn,
    ui_state_toggle_btn3d::UIStateToggleBtn3D, ui_text_field::UITextField, ui_virtual_screen::UIVirtualScreen);
cast_list!(as_icontrol, crate::btb2::assembly_c_sharp::i_control::IControl;
    ui_action_btn::UIActionBtn, ui_btn_change_panel::UIBtnChangePanel, ui_btn_load_scene::UIBtnLoadScene, ui_btn_www::UIBtnWWW,
    ui_button::UIButton, ui_button3d::UIButton3D, ui_list_button::UIListButton, ui_list_item::UIListItem,
    ui_list_item_container::UIListItemContainer, ui_panel_tab::UIPanelTab, ui_progress_bar::UIProgressBar,
    ui_radio_btn::UIRadioBtn, ui_radio_btn3d::UIRadioBtn3D, ui_scroll_knob::UIScrollKnob, ui_slider::UISlider,
    ui_state_toggle_btn::UIStateToggleBtn, ui_state_toggle_btn3d::UIStateToggleBtn3D, ui_text_field::UITextField);
cast_list!(as_control_base, crate::btb2::assembly_c_sharp::control_base::ControlBaseVirtual;
    ui_button3d::UIButton3D, ui_list_item_container::UIListItemContainer, ui_radio_btn3d::UIRadioBtn3D,
    ui_state_toggle_btn3d::UIStateToggleBtn3D);
cast_list!(as_auto_sprite_control_base, crate::btb2::assembly_c_sharp::auto_sprite_control_base::AutoSpriteControlBaseVirtual;
    ui_action_btn::UIActionBtn, ui_btn_change_panel::UIBtnChangePanel, ui_btn_load_scene::UIBtnLoadScene, ui_btn_www::UIBtnWWW,
    ui_button::UIButton, ui_list_button::UIListButton, ui_list_item::UIListItem, ui_panel_tab::UIPanelTab,
    ui_progress_bar::UIProgressBar, ui_radio_btn::UIRadioBtn, ui_scroll_knob::UIScrollKnob, ui_slider::UISlider,
    ui_state_toggle_btn::UIStateToggleBtn, ui_text_field::UITextField);

cast_list!(as_sprite_root, crate::btb2::assembly_c_sharp::sprite_root::SpriteRootVirtual;
    simple_sprite::SimpleSprite, auto_sprite::AutoSprite,
    ui_action_btn::UIActionBtn, ui_btn_change_panel::UIBtnChangePanel, ui_btn_load_scene::UIBtnLoadScene, ui_btn_www::UIBtnWWW,
    ui_button::UIButton, ui_list_button::UIListButton, ui_list_item::UIListItem, ui_panel_tab::UIPanelTab,
    ui_progress_bar::UIProgressBar, ui_radio_btn::UIRadioBtn, ui_scroll_knob::UIScrollKnob, ui_slider::UISlider,
    ui_state_toggle_btn::UIStateToggleBtn, ui_text_field::UITextField);
cast_list!(as_sprite_base, crate::btb2::assembly_c_sharp::sprite_base::SpriteBaseVirtual;
    auto_sprite::AutoSprite,
    ui_action_btn::UIActionBtn, ui_btn_change_panel::UIBtnChangePanel, ui_btn_load_scene::UIBtnLoadScene, ui_btn_www::UIBtnWWW,
    ui_button::UIButton, ui_list_button::UIListButton, ui_list_item::UIListItem, ui_panel_tab::UIPanelTab,
    ui_progress_bar::UIProgressBar, ui_radio_btn::UIRadioBtn, ui_scroll_knob::UIScrollKnob, ui_slider::UISlider,
    ui_state_toggle_btn::UIStateToggleBtn, ui_text_field::UITextField);
cast_list!(as_auto_sprite_base, crate::btb2::assembly_c_sharp::auto_sprite_base::AutoSpriteBaseVirtual;
    auto_sprite::AutoSprite,
    ui_action_btn::UIActionBtn, ui_btn_change_panel::UIBtnChangePanel, ui_btn_load_scene::UIBtnLoadScene, ui_btn_www::UIBtnWWW,
    ui_button::UIButton, ui_list_button::UIListButton, ui_list_item::UIListItem, ui_panel_tab::UIPanelTab,
    ui_progress_bar::UIProgressBar, ui_radio_btn::UIRadioBtn, ui_scroll_knob::UIScrollKnob, ui_slider::UISlider,
    ui_state_toggle_btn::UIStateToggleBtn, ui_text_field::UITextField);
cast_list!(as_sprite_animatable, crate::btb2::assembly_c_sharp::i_sprite_animatable::ISpriteAnimatable;
    auto_sprite::AutoSprite,
    ui_action_btn::UIActionBtn, ui_btn_change_panel::UIBtnChangePanel, ui_btn_load_scene::UIBtnLoadScene, ui_btn_www::UIBtnWWW,
    ui_button::UIButton, ui_list_button::UIListButton, ui_list_item::UIListItem, ui_panel_tab::UIPanelTab,
    ui_progress_bar::UIProgressBar, ui_radio_btn::UIRadioBtn, ui_scroll_knob::UIScrollKnob, ui_slider::UISlider,
    ui_state_toggle_btn::UIStateToggleBtn, ui_text_field::UITextField);

// ------------------------------------------------------------------ SpriteRoot / SpriteBase base bodies
// `base.X()` from an override: Rust cannot call a trait's default body from an override, so these are the
// C# bodies of SpriteRoot's and SpriteBase's virtual methods as generic functions (ported from the C# that
// sprite_root.rs / SpriteBase.cs carry; keep them in step with those ports).

use crate::btb2::assembly_c_sharp::sprite_root::{SpriteRoot, SpriteRootVirtual};
use crate::btb2::assembly_c_sharp::sprite_base::{SpriteBase, SpriteBaseVirtual};
use crate::btb2::assembly_c_sharp::sprite_mesh::SpriteMesh;

/// `this` (a SpriteRoot) as the `SpriteRoot` reference C# passes around.
pub fn sr_dyn<T: SpriteRootVirtual + ?Sized>(this: &Gc<T>) -> Gc<dyn SpriteRootVirtual> {
    as_sprite_root(&SpriteRootVirtual::into_any_rc(this.clone())).expect("SpriteRoot subclass missing from as_sprite_root")
}

/// SpriteRoot.Awake.
pub fn sr_awake<T: SpriteRootVirtual + ?Sized>(this: &Gc<T>) {
    let s = this.m().sprite_root_mut();
    s.screen_size.x = 0.0;
    s.screen_size.y = 0.0;
    if s.base.game_object().name.ends_with("(Clone)") {
        s.is_clone = true;
    }
    if !s.managed {
        let mesh_filter = s.base.game_object().get_component::<crate::engine::builtin::MeshFilter>();
        if let Some(mesh_filter) = mesh_filter {
            s.old_mesh = mesh_filter.shared_mesh();
            mesh_filter.set_shared_mesh(None);
        }
        SpriteRoot::add_mesh(this);
    } else if let Some(manager) = s.manager.clone() {
        manager.add_sprite_1(Some(sr_dyn(this)));
    } else {
        crate::error!("Managed sprite \"{}\" has not been assigned to a SpriteManager!", s.base.game_object().name);
    }
}

/// SpriteRoot.Start.
pub fn sr_start<T: SpriteRootVirtual + ?Sized>(this: &Gc<T>) {
    let s = this.m().sprite_root_mut();
    s.m_started = true;
    if !s.managed {
        if crate::engine::application::is_playing() {
            if !s.is_clone {
                // PORT: Object.Destroy(oldMesh): the mesh is freed when its last reference goes.
            }
            s.old_mesh = None;
        }
    } else if s.m_sprite_mesh.is_some() {
        this.clone().init();
    }
    let s = this.m().sprite_root_mut();
    if s.persistent {
        crate::engine::assets::dont_destroy_on_load(&s.base.game_object());
        if let Some(m) = s.m_sprite_mesh.clone() {
            if let Some(sm) = iface_probe(&m).get::<SpriteMesh>() {
                sm.set_persistent();
            }
        }
    }
    if s.m_sprite_mesh.is_none() && !s.managed {
        SpriteRoot::add_mesh(this);
    }
    SpriteRoot::calc_size_units_per_uv(this);
    let s = this.m().sprite_root_mut();
    if let Some(m) = s.m_sprite_mesh.clone() {
        if let Some(tex) = m.clone().texture() {
            SpriteRoot::set_pixel_to_uv_1(this, Some(tex));
        }
    }
    let s = this.m().sprite_root_mut();
    if s.render_camera.is_none() {
        s.render_camera = crate::engine::render::Camera::main();
    }
    this.clone().set_camera_1(s.render_camera.clone());
    let s = this.m().sprite_root_mut();
    if s.clipped {
        this.clone().update_u_vs();
    }
    if this.m().sprite_root().hide_at_start {
        this.clone().hide(true);
    }
}

/// SpriteRoot.Init.
pub fn sr_init<T: SpriteRootVirtual + ?Sized>(this: &Gc<T>) {
    let s = this.m().sprite_root_mut();
    s.screen_placer = s.base.game_object().get_component::<crate::btb2::assembly_c_sharp::ez_screen_placement::EZScreenPlacement>();
    if let Some(sp) = s.screen_placer.clone() {
        sp.set_camera_1(s.render_camera.clone());
    }
    let s = this.m().sprite_root_mut();
    if let Some(m) = s.m_sprite_mesh.clone() {
        if s.persistent && !s.managed {
            // PORT: DontDestroyOnLoad(mesh): a Mesh is not a scene object here, nothing unloads it.
        }
        if let Some(tex) = m.clone().texture() {
            SpriteRoot::set_pixel_to_uv_1(this, Some(tex));
        }
        m.init();
    }
    if !crate::engine::application::is_playing() {
        SpriteRoot::calc_size_units_per_uv(this);
    }
}

/// SpriteRoot.Clear.
pub fn sr_clear<T: SpriteRootVirtual + ?Sized>(this: &Gc<T>) {
    this.m().sprite_root_mut().billboarded = false;
    this.clone().set_color(crate::engine::Vec4::ONE);
    this.m().sprite_root_mut().offset = Vec3::ZERO;
}

/// SpriteRoot.Copy.
pub fn sr_copy<T: SpriteRootVirtual + ?Sized>(this: &Gc<T>, s: Option<Gc<dyn SpriteRootVirtual>>) {
    let src = s.clone().expect("NullReferenceException");
    let me = this.m().sprite_root_mut();
    if !me.managed {
        let src_mesh = SpriteRoot::sprite_mesh(&src);
        if me.m_sprite_mesh.is_some() && src_mesh.is_some() {
            let sm = iface_probe(&me.m_sprite_mesh.clone().unwrap()).get::<SpriteMesh>().expect("InvalidCastException");
            sm.set_material(src_mesh.unwrap().material());
        } else if !src.sprite_root().managed {
            let my_r = me.base.game_object().get_component::<crate::engine::render::MeshRenderer>().expect("MissingComponentException");
            let their_r = src.sprite_root().base.game_object().get_component::<crate::engine::render::MeshRenderer>().expect("MissingComponentException");
            my_r.m().set_shared_material(their_r.shared_material());
        }
    }
    let me = this.m().sprite_root_mut();
    me.draw_layer = src.sprite_root().draw_layer;
    if src.sprite_root().render_camera.is_some() {
        this.clone().set_camera_1(src.sprite_root().render_camera.clone());
    }
    let me = this.m().sprite_root_mut();
    if me.render_camera.is_none() {
        me.render_camera = crate::engine::render::Camera::main();
    }
    if let Some(m) = me.m_sprite_mesh.clone() {
        if let Some(tex) = m.clone().texture() {
            SpriteRoot::set_pixel_to_uv_1(this, Some(tex));
        } else if !me.managed {
            let sm = iface_probe(&m).get::<SpriteMesh>().expect("InvalidCastException");
            let my_r = me.base.game_object().get_component::<crate::engine::render::MeshRenderer>().expect("MissingComponentException");
            sm.set_material(my_r.shared_material());
            SpriteRoot::set_pixel_to_uv_1(this, m.clone().texture());
        }
    }
    let me = this.m().sprite_root_mut();
    let o = src.sprite_root();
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
    this.clone().set_color(o.color);
}

/// SpriteRoot.Delete.
pub fn sr_delete<T: SpriteRootVirtual + ?Sized>(this: &Gc<T>) {
    let s = this.m().sprite_root_mut();
    s.deleted = true;
    if !s.managed && crate::engine::application::is_playing() {
        let m = SpriteRoot::sprite_mesh(this).expect("NullReferenceException");
        let sm = iface_probe(&m).get::<SpriteMesh>().expect("InvalidCastException");
        // PORT: Object.Destroy(mesh): the mesh is freed when its last reference goes.
        sm.set_mesh(None);
    }
}

/// SpriteRoot.OnEnable.
pub fn sr_on_enable<T: SpriteRootVirtual + ?Sized>(this: &Gc<T>) {
    let s = this.m().sprite_root_mut();
    if s.managed && s.manager.is_some() && s.m_started {
        let s_p_r_i_t_e_f_r_a_m_e = s.frame_info.clone();
        s.manager.clone().unwrap().add_sprite_1(Some(sr_dyn(this)));
        let s = this.m().sprite_root_mut();
        s.frame_info = s_p_r_i_t_e_f_r_a_m_e;
        s.uv_rect = s.frame_info.uvs;
        SpriteRoot::set_bleed_compensation(this);
    } else if let Some(saved) = s.saved_manager.clone() {
        saved.add_sprite_1(Some(sr_dyn(this)));
    }
}

/// SpriteRoot.OnDisable.
pub fn sr_on_disable<T: SpriteRootVirtual + ?Sized>(this: &Gc<T>) {
    let s = this.m().sprite_root_mut();
    if s.managed && s.manager.is_some() {
        s.saved_manager = s.manager.clone();
        s.manager.clone().unwrap().remove_sprite(Some(sr_dyn(this)));
    }
}

/// SpriteRoot.Hide.
pub fn sr_hide<T: SpriteRootVirtual + ?Sized>(this: &Gc<T>, tf: bool) {
    let s = this.m().sprite_root_mut();
    if let Some(m) = s.m_sprite_mesh.clone() {
        m.hide(tf);
    }
    this.m().sprite_root_mut().m_hidden = tf;
}

/// SpriteBase.Awake (= base.Awake()).
pub fn sb_awake<T: SpriteBaseVirtual + ?Sized>(this: &Gc<T>) {
    sr_awake(this);
}

/// SpriteBase.Start.
pub fn sb_start<T: SpriteBaseVirtual + ?Sized>(this: &Gc<T>) {
    sr_start(this);
    if let Some(m) = this.m().sprite_root().m_sprite_mesh.clone() {
        m.set_use_uv2(this.m().sprite_base().crossfade_frames);
    }
}

/// SpriteBase.Clear.
pub fn sb_clear<T: SpriteBaseVirtual + ?Sized>(this: &Gc<T>) {
    sr_clear(this);
    this.m().sprite_base_mut().anim_complete_delegate = None;
}

/// SpriteBase.Delete.
pub fn sb_delete<T: SpriteBaseVirtual + ?Sized>(this: &Gc<T>) {
    if this.m().sprite_base().animating {
        this.clone().remove_from_animated_list();
        this.m().sprite_base_mut().animating = true;
    }
    sr_delete(this);
}

/// SpriteBase.OnDisable.
pub fn sb_on_disable<T: SpriteBaseVirtual + ?Sized>(this: &Gc<T>) {
    sr_on_disable(this);
    if this.m().sprite_base().animating {
        this.clone().remove_from_animated_list();
        this.m().sprite_base_mut().animating = true;
    }
}

/// SpriteBase.OnEnable.
pub fn sb_on_enable<T: SpriteBaseVirtual + ?Sized>(this: &Gc<T>) {
    sr_on_enable(this);
    if crate::engine::application::is_playing() && this.m().sprite_base().animating {
        this.m().sprite_base_mut().animating = false;
        this.clone().add_to_animated_list();
    }
}

/// SpriteBase.Copy.
pub fn sb_copy<T: SpriteBaseVirtual + ?Sized>(this: &Gc<T>, s: Option<Gc<dyn SpriteRootVirtual>>) {
    sr_copy(this, s.clone());
    if let Some(sprite_base) = s.and_then(|s| as_sprite_base(&s.into_any_rc())) {
        let me = this.m().sprite_base_mut();
        me.default_anim = sprite_base.sprite_base().default_anim;
        me.play_anim_on_start = sprite_base.sprite_base().play_anim_on_start;
    }
}

/// SpriteBase.Hide.
pub fn sb_hide<T: SpriteBaseVirtual + ?Sized>(this: &Gc<T>, tf: bool) {
    sr_hide(this, tf);
    if tf {
        SpriteBase::pause_anim(this);
    }
}

// ------------------------------------------------------------------ SpriteRootMirror base bodies

use crate::btb2::assembly_c_sharp::sprite_root_mirror::SpriteRootMirrorVirtual;

/// SpriteRootMirror.Mirror (= base.Mirror(s) from AutoSpriteControlBaseMirror).
pub fn srm_mirror<T: SpriteRootMirrorVirtual + ?Sized>(this: &Gc<T>, s: Option<Gc<dyn SpriteRootVirtual>>) {
    let src = s.expect("NullReferenceException");
    let o = src.sprite_root();
    let m = this.m().sprite_root_mirror_mut();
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

/// SpriteRootMirror.DidChange (= base.DidChange(s) from AutoSpriteControlBaseMirror).
pub fn srm_did_change<T: SpriteRootMirrorVirtual + ?Sized>(this: &Gc<T>, s: Option<Gc<dyn SpriteRootVirtual>>) -> bool {
    let src = s.clone().expect("NullReferenceException");
    let m = this.m().sprite_root_mirror().clone();
    let o = src.sprite_root();
    if o.managed != m.managed {
        this.clone().handle_manage_state(s);
        return true;
    }
    if o.manager != m.manager {
        this.clone().update_manager(s);
        return true;
    }
    if o.draw_layer != m.draw_layer {
        this.clone().handle_draw_layer_change(s);
        return true;
    }
    if o.plane != m.plane {
        return true;
    }
    if o.winding != m.winding {
        return true;
    }
    if o.width != m.width {
        return true;
    }
    if o.height != m.height {
        return true;
    }
    // Unity's Vector2 != (squared distance at least 1e-10).
    if !((o.bleed_compensation - m.bleed_compensation).length_squared() < 9.99999944e-11) {
        return true;
    }
    if o.anchor != m.anchor {
        return true;
    }
    if !v3_eq(o.offset, m.offset) {
        return true;
    }
    if o.color.x != m.color.x || o.color.y != m.color.y || o.color.z != m.color.z || o.color.w != m.color.w {
        return true;
    }
    if o.pixel_perfect != m.pixel_perfect {
        return true;
    }
    if o.auto_resize != m.auto_resize {
        return true;
    }
    if o.render_camera != m.render_camera {
        return true;
    }
    if o.hide_at_start != m.hide_at_start {
        let h = o.hide_at_start;
        src.hide(h);
        return true;
    }
    false
}

// ------------------------------------------------------------------ colliders

use crate::engine::physics::{Collider, ColliderShape};

/// `base.collider`: the first collider on the object.
pub fn collider_of(go: &Gc<crate::engine::scene::GameObject>) -> Option<Gc<Collider>> {
    go.get_component::<Collider>()
}
/// `gameObject.AddComponent(typeof(BoxCollider))`: Unity fits a new BoxCollider to the bounds of the
/// object's MeshFilter mesh (unit box at the origin without one).
pub fn add_box_collider(go: &Gc<crate::engine::scene::GameObject>) -> Gc<Collider> {
    let mut center = Vec3::ZERO;
    let mut size = Vec3::ONE;
    if let Some(f) = go.get_component::<crate::engine::builtin::MeshFilter>() {
        if let Some(m) = f.mesh.clone() {
            if !m.vertices.is_empty() {
                center = (m.bounds_min + m.bounds_max) * 0.5;
                size = m.bounds_max - m.bounds_min;
            }
        }
    }
    crate::engine::scene::add_component(go, Collider::new_box(center, size))
}
/// `gameObject.AddComponent(other.GetType())` for a collider: a new collider of the same kind (Box, Sphere,
/// Capsule or Mesh). PORT: Unity fits the new collider to the object's mesh; the only caller
/// (AutoSpriteControlBase.Copy) overwrites center/size/radius/height/direction/sharedMesh right after, so only
/// the kind matters; a box is still fitted like `add_box_collider`.
pub fn add_collider_like(go: &Gc<crate::engine::scene::GameObject>, other: &Gc<Collider>) -> Gc<Collider> {
    match other.shape {
        ColliderShape::Box { .. } => add_box_collider(go),
        ColliderShape::Sphere { .. } => crate::engine::scene::add_component(go, Collider::new_sphere(Vec3::ZERO, 0.5)),
        ColliderShape::Capsule { .. } => crate::engine::scene::add_component(go, Collider::new_capsule(Vec3::ZERO, 0.5, 2.0, 1)),
        ColliderShape::Mesh => {
            let c = crate::engine::scene::add_component(go, Collider::new_box(Vec3::ZERO, Vec3::ONE));
            c.m().shape = ColliderShape::Mesh;
            if let Some(f) = go.get_component::<crate::engine::builtin::MeshFilter>() {
                c.set_shared_mesh(f.mesh.clone());
            }
            c
        }
    }
}
pub fn box_size(c: &Gc<Collider>) -> Vec3 {
    match c.shape { ColliderShape::Box { size, .. } => size, _ => Vec3::ZERO }
}
pub fn box_set_size(c: &Gc<Collider>, v: Vec3) {
    if let ColliderShape::Box { size, .. } = &mut c.m().shape { *size = v; }
}
pub fn sphere_radius(c: &Gc<Collider>) -> f32 {
    match c.shape { ColliderShape::Sphere { radius, .. } | ColliderShape::Capsule { radius, .. } => radius, _ => 0.0 }
}

// ------------------------------------------------------------------ EZAnimation

/// `this` of an EZAnimation base method as the `EZAnimation` reference C# passes to delegates and lists.
pub fn anim_dyn<T: EZAnimationVirtual + ?Sized>(this: &Gc<T>) -> Gc<dyn EZAnimationVirtual> {
    let any: &dyn Any = this;
    if let Some(g) = any.downcast_ref::<Gc<dyn EZAnimationVirtual>>() { return g.clone(); }
    let rc = this.clone().into_any_rc();
    use crate::btb2::assembly_c_sharp as a;
    macro_rules! try_types { ($($m:ident :: $t:ident),*) => { $( if let Some(g) = Gc::<a::$m::$t>::from_any(&rc) { return g; } )* } }
    try_types!(animate_position::AnimatePosition, animate_rotation::AnimateRotation, animate_rotation_euler::AnimateRotationEuler,
        animate_scale::AnimateScale, animate_screen_position::AnimateScreenPosition, crash::Crash, crash_rotation::CrashRotation,
        fade_audio::FadeAudio, fade_material::FadeMaterial, fade_sprite::FadeSprite, fade_sprite_alpha::FadeSpriteAlpha,
        fade_text::FadeText, fade_text_alpha::FadeTextAlpha, punch_position::PunchPosition, punch_rotation::PunchRotation,
        punch_scale::PunchScale, run_anim_clip::RunAnimClip, shake::Shake, shake_rotation::ShakeRotation,
        smooth_crash::SmoothCrash, tune_audio::TuneAudio);
    panic!("anim_dyn: unknown EZAnimation subclass")
}

/// Helpers from BTB1's job p10 that the EZ GUI animation classes (Animate*, Crash*) use.
pub mod p10 {
    use crate::btb2::assembly_c_sharp::anim_params::AnimParams;
    use crate::btb2::assembly_c_sharp::ez_animation::{EZAnimationVirtual, EZAnimation_ANIM_TYPE, EZAnimation_CompletionDelegate};
    use crate::btb2::assembly_c_sharp::ez_animator::EZAnimator;
    use crate::btb2::unity_compat as uc;
    use crate::engine::scene::{GameObject, Transform};
    use crate::engine::{Gc, Vec3};
    use std::rc::Rc;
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
        let t = parms.transition().expect("AnimParams.transition");
        Some(Rc::new(move |a: Option<Gc<dyn EZAnimationVirtual>>| t.on_anim_end(a)))
    }
    
    /// A Unity object reference as C# `object`.
    pub fn as_object<T: 'static>(g: &Option<Gc<T>>) -> uc::Object { g.clone().map(|g| g.into_any()) }
    
    /// Calls an EZ Interpolator delegate (C# throws on a null delegate).
    pub fn interp(f: &crate::btb2::assembly_c_sharp::ez_animation::EZAnimation_Interpolator, t: f32, s: f32, d: f32, dur: f32) -> f32 {
        (f.as_ref().expect("Interpolator"))(t, s, d, dur)
    }
    
    /// `transform.localEulerAngles` (get).
    pub fn local_euler_angles(t: &Gc<Transform>) -> Vec3 { crate::engine::umath3::euler_angles(t.local_rotation) }
    /// `transform.localEulerAngles = v`.
    pub fn set_local_euler_angles(t: &Gc<Transform>, v: Vec3) { t.m().local_rotation = crate::engine::umath3::euler(v); }
    /// `transform.eulerAngles` (get).
    pub fn euler_angles(t: &Gc<Transform>) -> Vec3 { crate::engine::umath3::euler_angles(t.rotation()) }
    /// `transform.eulerAngles = v`.
    pub fn set_euler_angles(t: &Gc<Transform>, v: Vec3) { t.m().set_rotation(crate::engine::umath3::euler(v)); }
    
    /// `transform.BroadcastMessage(name, SendMessageOptions.DontRequireReceiver)` (no argument; engine/messages.rs,
    /// receivers registered in btb1/messages.rs).
    pub fn broadcast_message(t: &Gc<Transform>, name: &str) {
        use crate::engine::messages::{broadcast_message, SendMessageOptions};
        broadcast_message(&t.game_object(), name, None, SendMessageOptions::DontRequireReceiver);
    }
    
    /// C# `obj == null` for a Unity object reference (destroyed objects compare equal to null).
    pub fn go_null(g: &Option<Gc<GameObject>>) -> bool {
        match g { None => true, Some(g) => g.destroyed_flag() }
    }
    
    /// C# `comp == null` for a component reference (destroyed components compare equal to null).
    pub fn comp_null<T: crate::engine::scene::Component>(c: &Option<Gc<T>>) -> bool {
        match c { None => true, Some(c) => c.base().is_destroyed() }
    }
    
    /// C# `trans == null` for a Transform reference (Unity: true once its GameObject is destroyed).
    pub fn trans_null(t: &Option<Gc<Transform>>) -> bool {
        match t { None => true, Some(t) => match t.game_object.upgrade() { None => true, Some(g) => g.destroyed_flag() } }
    }
    
    /// The Transform reference when C# `trans != null` holds (not destroyed), else None.
    pub fn live_trans(t: &Option<Gc<Transform>>) -> Option<Gc<Transform>> {
        if trans_null(t) { None } else { t.clone() }
    }
    
    /// The component reference when C# `comp != null` holds (not destroyed), else None.
    pub fn live_comp<T: crate::engine::scene::Component>(c: &Option<Gc<T>>) -> Option<Gc<T>> {
        if comp_null(c) { None } else { c.clone() }
    }

    /// Extension: GameObject destroyed check (the field is crate-private in scene.rs, readable here).
    pub trait GoDestroyed {
        fn destroyed_flag(&self) -> bool;
    }
    impl GoDestroyed for GameObject {
        fn destroyed_flag(&self) -> bool { self.destroyed }
    }
}