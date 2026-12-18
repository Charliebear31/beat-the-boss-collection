//! Helpers for the p8 (EZ GUI controls) port: UIProgressBar, UIRadioBtn, UIRadioBtn3D, UIScrollKnob, UIScrollList.
//!
//! C# `base.X()` calls: Rust trait default methods cannot be called once a class overrides them, so the
//! bodies of the base-class virtuals these controls reach through `base.` are ported here once, as generic
//! fns named after the class that declares them (sr_ = SpriteRoot, sb_ = SpriteBase, asb_ = AutoSpriteBase,
//! ascb_ = AutoSpriteControlBase, btn_ = UIButton, cb_ = ControlBase). Each is a line-by-line port of that
//! C# body; virtual calls inside go back through the trait (so they dispatch to the most derived class).
//! PORT: these duplicate the base owners' trait-default bodies; once the base files expose `base_*` fns,
//! these can forward to them.

use crate::btb1::unity_compat as uc;
use crate::btb1::assembly_c_sharp::auto_sprite::AutoSprite;
use crate::btb1::assembly_c_sharp::auto_sprite_base::{AutoSpriteBase, AutoSpriteBaseVirtual};
use crate::btb1::assembly_c_sharp::auto_sprite_control_base::{AutoSpriteControlBase, AutoSpriteControlBaseVirtual};
use crate::btb1::assembly_c_sharp::control_base::{ControlBase, ControlBaseVirtual};
use crate::btb1::assembly_c_sharp::control_copy_flags::ControlCopyFlags;
use crate::btb1::assembly_c_sharp::ez_animation::EZAnimation_EASING_TYPE;
use crate::btb1::assembly_c_sharp::ez_animator::EZAnimator;
use crate::btb1::assembly_c_sharp::ez_drag_drop_helper::EZDragDropHelper;
use crate::btb1::assembly_c_sharp::ez_transition_list::EZTransitionList;
use crate::btb1::assembly_c_sharp::i_sprite_animatable::ISpriteAnimatable;
use crate::btb1::assembly_c_sharp::i_sprite_mesh::ISpriteMesh;
use crate::btb1::assembly_c_sharp::iui_container::IUIContainer;
use crate::btb1::assembly_c_sharp::iui_object::IUIObject;
use crate::btb1::assembly_c_sharp::pointer_info::POINTER_INFO;
use crate::btb1::assembly_c_sharp::rect3d::Rect3D;
use crate::btb1::assembly_c_sharp::sprite_animation_pump::SpriteAnimationPump;
use crate::btb1::assembly_c_sharp::sprite_base::{SpriteBase, SpriteBaseVirtual};
use crate::btb1::assembly_c_sharp::sprite_mesh::SpriteMesh;
use crate::btb1::assembly_c_sharp::sprite_mesh_managed::SpriteMesh_Managed;
use crate::btb1::assembly_c_sharp::sprite_root::{SpriteRoot, SpriteRootVirtual, SpriteRoot_ANCHOR_METHOD, SpriteRoot_SPRITE_PLANE};
use crate::btb1::assembly_c_sharp::sprite_text::SpriteText;
use crate::btb1::assembly_c_sharp::texture_anim::TextureAnim;
use crate::btb1::assembly_c_sharp::ui_action_btn::UIActionBtn;
use crate::btb1::assembly_c_sharp::ui_btn_change_panel::UIBtnChangePanel;
use crate::btb1::assembly_c_sharp::ui_btn_load_scene::UIBtnLoadScene;
use crate::btb1::assembly_c_sharp::ui_btn_www::UIBtnWWW;
use crate::btb1::assembly_c_sharp::ui_button::{UIButton, UIButtonVirtual};
use crate::btb1::assembly_c_sharp::ui_list_button::UIListButton;
use crate::btb1::assembly_c_sharp::ui_list_item::UIListItem;
use crate::btb1::assembly_c_sharp::ui_manager::UIManager;
use crate::btb1::assembly_c_sharp::ui_panel_tab::UIPanelTab;
use crate::btb1::assembly_c_sharp::ui_progress_bar::UIProgressBar;
use crate::btb1::assembly_c_sharp::ui_radio_btn::UIRadioBtn;
use crate::btb1::assembly_c_sharp::ui_scroll_knob::UIScrollKnob;
use crate::btb1::assembly_c_sharp::ui_slider::UISlider;
use crate::btb1::assembly_c_sharp::ui_state_toggle_btn::UIStateToggleBtn;
use crate::btb1::assembly_c_sharp::ui_text_field::UITextField;
use crate::btb1::assembly_c_sharp::uv_animation::{UVAnimation, UVAnimationVirtual, UVAnimation_ANIM_END_ACTION};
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
    sr(t).screen_placer = sr_go(t).get_component::<crate::btb1::assembly_c_sharp::ez_screen_placement::EZScreenPlacement>();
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
    if sb(t).currently_animating {
        t.clone().remove_from_animated_list();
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
        sb(t).currently_animating = true;
        SpriteAnimationPump::add(Some(t.clone() as Gc<dyn ISpriteAnimatable>));
    }
}

pub fn asb_remove_from_animated_list<T: AutoSpriteBaseVirtual + ISpriteAnimatable>(t: &Gc<T>) {
    SpriteAnimationPump::remove(Some(t.clone() as Gc<dyn ISpriteAnimatable>));
    sb(t).animating = false;
    sb(t).currently_animating = false;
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

pub fn ascb_set_text<T: AutoSpriteControlBaseVirtual + crate::btb1::assembly_c_sharp::i_control::IControl>(t: &Gc<T>, value: String) {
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
        st.set_parent(Some(t.clone() as Gc<dyn crate::btb1::assembly_c_sharp::i_control::IControl>));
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

pub fn ascb_start<T: AutoSpriteControlBaseVirtual + crate::btb1::assembly_c_sharp::i_control::IControl>(t: &Gc<T>) {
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
        st.set_parent(Some(t.clone() as Gc<dyn crate::btb1::assembly_c_sharp::i_control::IControl>));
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
            if collider_of(&go).is_none() {
                // AddComponent(collider.GetType()): same collider kind.
                let c = add_box_collider(&go);
                c.m().shape = ocol.shape.clone();
                ascb(t).custom_collider = o.custom_collider;
            }
            let col = collider_of(&go).unwrap();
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
                }
                c.m().set_center(SpriteRoot::get_center_point(&other));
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
pub fn icontrol_as<M: Any>(c: &Gc<dyn crate::btb1::assembly_c_sharp::i_control::IControl>) -> Option<Gc<M>> {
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

pub fn cb_set_text<T: ControlBaseVirtual + crate::btb1::assembly_c_sharp::i_control::IControl>(t: &Gc<T>, value: String) {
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
        st.set_parent(Some(t.clone() as Gc<dyn crate::btb1::assembly_c_sharp::i_control::IControl>));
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

pub fn cb_start<T: ControlBaseVirtual + crate::btb1::assembly_c_sharp::i_control::IControl>(t: &Gc<T>) {
    if let Some(st) = cb(t).sprite_text.clone() {
        st.set_parent(Some(t.clone() as Gc<dyn crate::btb1::assembly_c_sharp::i_control::IControl>));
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
pub fn cb_copy<T: ControlBaseVirtual>(t: &Gc<T>, ctl: Option<Gc<dyn crate::btb1::assembly_c_sharp::i_control::IControl>>) {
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
    use crate::btb1::assembly_c_sharp::pointer_info::{POINTER_INFO_INPUT_EVENT as E, POINTER_INFO_POINTER_TYPE};
    use crate::btb1::assembly_c_sharp::ui_button::UIButton_CONTROL_STATE as S;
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
impl Multicast for dyn Fn(crate::btb1::assembly_c_sharp::ez_drag_drop_params::EZDragDropParams) {
    fn build(parts: Vec<Rc<Self>>) -> Rc<Self> {
        Rc::new(move |o: crate::btb1::assembly_c_sharp::ez_drag_drop_params::EZDragDropParams| for f in &parts { f(o.clone()) })
    }
}
impl Multicast for dyn Fn(Option<Gc<dyn crate::btb1::assembly_c_sharp::iui_list_object::IUIListObject>>) {
    fn build(parts: Vec<Rc<Self>>) -> Rc<Self> {
        Rc::new(move |o: Option<Gc<dyn crate::btb1::assembly_c_sharp::iui_list_object::IUIListObject>>| for f in &parts { f(o.clone()) })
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