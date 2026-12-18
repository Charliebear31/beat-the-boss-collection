//! BTB3 copies of BTB2/BTB1 helpers used by the reused BTB2 bodies (paths switched to btb3).
#![allow(unused_imports, dead_code, non_snake_case)]
use crate::engine::{scene, Vec2, Vec4};
use crate::engine::scene::CompSlot;
use crate::btb3::assembly_c_sharp as cs;
use crate::btb3::assembly_c_sharp::anim_params::AnimParams;
use crate::btb3::assembly_c_sharp::arrow_weapon_script::{ArrowWeaponScript, ArrowWeaponScriptVirtual};
use crate::btb3::assembly_c_sharp::asset_loader_delegate::AssetLoaderDelegate;
use crate::btb3::assembly_c_sharp::auto_rotate_script::AutoRotateScript;
use crate::btb3::assembly_c_sharp::auto_sprite::AutoSprite;
use crate::btb3::assembly_c_sharp::auto_sprite_base::{AutoSpriteBase, AutoSpriteBaseVirtual};
use crate::btb3::assembly_c_sharp::auto_sprite_control_base::{AutoSpriteControlBase, AutoSpriteControlBaseVirtual};
use crate::btb3::assembly_c_sharp::auto_sprite_control_base_mirror::AutoSpriteControlBaseMirror;
use crate::btb3::assembly_c_sharp::body_part::{BodyPart, BodyPartVirtual};
use crate::btb3::assembly_c_sharp::body_part_head::BodyPartHead;
use crate::btb3::assembly_c_sharp::body_part_type::BodyPartType;
use crate::btb3::assembly_c_sharp::boss_expression::BossExpression;
use crate::btb3::assembly_c_sharp::boss_sound::BossSound;
use crate::btb3::assembly_c_sharp::control_base::{ControlBase, ControlBaseVirtual};
use crate::btb3::assembly_c_sharp::control_copy_flags::ControlCopyFlags;
use crate::btb3::assembly_c_sharp::crowbar_melee_weapon_script::CrowbarMeleeWeaponScriptVirtual;
use crate::btb3::assembly_c_sharp::draggable_object::DraggableObject;
use crate::btb3::assembly_c_sharp::ez_animation::{EZAnimationVirtual, EZAnimation_ANIM_TYPE, EZAnimation_CompletionDelegate};
use crate::btb3::assembly_c_sharp::ez_animation::EZAnimation_EASING_TYPE;
use crate::btb3::assembly_c_sharp::ez_animator::EZAnimator;
use crate::btb3::assembly_c_sharp::ez_drag_drop_helper::EZDragDropHelper;
use crate::btb3::assembly_c_sharp::ez_input_delegate::EZInputDelegate;
use crate::btb3::assembly_c_sharp::ez_screen_placement::EZScreenPlacement;
use crate::btb3::assembly_c_sharp::ez_transition::EZTransition;
use crate::btb3::assembly_c_sharp::ez_transition_list::EZTransitionList;
use crate::btb3::assembly_c_sharp::ez_value_changed_delegate::EZValueChangedDelegate;
use crate::btb3::assembly_c_sharp::food_weapon_script::FoodWeaponScriptVirtual;
use crate::btb3::assembly_c_sharp::fps_weapon_manager::{FPSWeaponManager, FPSWeaponManagerVirtual};
use crate::btb3::assembly_c_sharp::fps_weapon_movement_type::FPSWeaponMovementType;
use crate::btb3::assembly_c_sharp::fps_weapon_script::{FPSWeaponScript, FPSWeaponScriptVirtual};
use crate::btb3::assembly_c_sharp::game_model::GameModel;
use crate::btb3::assembly_c_sharp::gh_const::GHConst;
use crate::btb3::assembly_c_sharp::gh_tool::GHTool;
use crate::btb3::assembly_c_sharp::grenade_weapon_script::{GrenadeWeaponScript, GrenadeWeaponScriptVirtual};
use crate::btb3::assembly_c_sharp::gun_weapon_manager::{GunWeaponManager, GunWeaponManagerVirtual};
use crate::btb3::assembly_c_sharp::gun_weapon_script::GunWeaponScriptVirtual;
use crate::btb3::assembly_c_sharp::i_control::IControl;
use crate::btb3::assembly_c_sharp::i_radio_button::IRadioButton;
use crate::btb3::assembly_c_sharp::i_sprite_animatable::ISpriteAnimatable;
use crate::btb3::assembly_c_sharp::i_sprite_mesh::ISpriteMesh;
use crate::btb3::assembly_c_sharp::iui_container::IUIContainer;
use crate::btb3::assembly_c_sharp::iui_object::IUIObject;
use crate::btb3::assembly_c_sharp::language::Language;
use crate::btb3::assembly_c_sharp::melee_weapon_script::{MeleeWeaponScript, MeleeWeaponScriptVirtual};
use crate::btb3::assembly_c_sharp::objective_id::ObjectiveID;
use crate::btb3::assembly_c_sharp::objective_state::ObjectiveState;
use crate::btb3::assembly_c_sharp::path_from_guid_delegate::PathFromGUIDDelegate;
use crate::btb3::assembly_c_sharp::play_scene::PlayScene;
use crate::btb3::assembly_c_sharp::pointer_info::{POINTER_INFO, POINTER_INFO_INPUT_EVENT, POINTER_INFO_POINTER_TYPE};
use crate::btb3::assembly_c_sharp::rect3d::Rect3D;
use crate::btb3::assembly_c_sharp::save_file::SaveFile;
use crate::btb3::assembly_c_sharp::screen_ratio::ScreenRatio;
use crate::btb3::assembly_c_sharp::screen_ratio_hud::ScreenRatioHUD;
use crate::btb3::assembly_c_sharp::shard_maker_weapon_script::ShardMakerWeaponScriptVirtual;
use crate::btb3::assembly_c_sharp::shards_weapon_script::ShardsWeaponScript;
use crate::btb3::assembly_c_sharp::slash_weapon_manager::SlashWeaponManagerVirtual;
use crate::btb3::assembly_c_sharp::slash_weapon_script::{SlashWeaponScript, SlashWeaponScriptVirtual};
use crate::btb3::assembly_c_sharp::sprite_animation_pump::SpriteAnimationPump;
use crate::btb3::assembly_c_sharp::sprite_base::{SpriteBase, SpriteBaseVirtual};
use crate::btb3::assembly_c_sharp::sprite_mesh::SpriteMesh;
use crate::btb3::assembly_c_sharp::sprite_mesh_managed::SpriteMesh_Managed;
use crate::btb3::assembly_c_sharp::sprite_root::{SpriteRoot, SpriteRootVirtual, SpriteRoot_ANCHOR_METHOD, SpriteRoot_SPRITE_PLANE};
use crate::btb3::assembly_c_sharp::sprite_root_mirror::{SpriteRootMirror, SpriteRootMirrorVirtual};
use crate::btb3::assembly_c_sharp::sprite_text::SpriteText;
use crate::btb3::assembly_c_sharp::stage_id::StageID;
use crate::btb3::assembly_c_sharp::stage_object_script::{StageObjectScript, StageObjectScriptVirtual};
use crate::btb3::assembly_c_sharp::stage_script::{self as stage_script_mod, StageScriptVirtual};
use crate::btb3::assembly_c_sharp::sword_action_melee_weapon_script::SwordActionMeleeWeaponScriptVirtual;
use crate::btb3::assembly_c_sharp::texture_anim::TextureAnim;
use crate::btb3::assembly_c_sharp::tk2d_base_sprite::{tk2dBaseSprite, tk2dBaseSpriteVirtual};
use crate::btb3::assembly_c_sharp::tk2d_sprite::{tk2dSprite, tk2dSpriteVirtual};
use crate::btb3::assembly_c_sharp::touch_type::TouchType;
use crate::btb3::assembly_c_sharp::ui_action_btn::UIActionBtn;
use crate::btb3::assembly_c_sharp::ui_btn_change_panel::UIBtnChangePanel;
use crate::btb3::assembly_c_sharp::ui_btn_load_scene::UIBtnLoadScene;
use crate::btb3::assembly_c_sharp::ui_btn_www::UIBtnWWW;
use crate::btb3::assembly_c_sharp::ui_button::{UIButton, UIButtonVirtual, UIButton_CONTROL_STATE};
use crate::btb3::assembly_c_sharp::ui_list_button::UIListButton;
use crate::btb3::assembly_c_sharp::ui_list_item::{UIListItem, UIListItemVirtual};
use crate::btb3::assembly_c_sharp::ui_manager::UIManager;
use crate::btb3::assembly_c_sharp::ui_panel_base::{UIPanelBase, UIPanelBaseVirtual};
use crate::btb3::assembly_c_sharp::ui_panel_manager::UIPanelManager_SHOW_MODE;
use crate::btb3::assembly_c_sharp::ui_panel_tab::UIPanelTab;
use crate::btb3::assembly_c_sharp::ui_progress_bar::UIProgressBar;
use crate::btb3::assembly_c_sharp::ui_radio_btn::UIRadioBtn;
use crate::btb3::assembly_c_sharp::ui_scroll_knob::UIScrollKnob;
use crate::btb3::assembly_c_sharp::ui_slider::UISlider;
use crate::btb3::assembly_c_sharp::ui_state_toggle_btn::UIStateToggleBtn;
use crate::btb3::assembly_c_sharp::ui_state_toggle_btn3d::UIStateToggleBtn3D;
use crate::btb3::assembly_c_sharp::ui_text_field::UITextField;
use crate::btb3::assembly_c_sharp::uv_animation::{UVAnimation, UVAnimationVirtual, UVAnimation_ANIM_END_ACTION};
use crate::btb3::assembly_c_sharp::weapon_id::WeaponID;
use crate::btb3::assembly_c_sharp::weapon_level::WeaponLevel;
use crate::btb3::assembly_c_sharp::weapon_manager::{WeaponManager, WeaponManagerVirtual, WeaponManager_Sever};
use crate::btb3::assembly_c_sharp::weapon_manager_handler::WeaponManagerHandler;
use crate::btb3::assembly_c_sharp::weapon_script::{WeaponScript, WeaponScriptVirtual};
use crate::btb3::assembly_c_sharp::wound_id::WoundID;
use crate::btb3::unity_compat as uc;
use crate::engine::{coroutine, Gc, Quat, Vec3};
use crate::engine::application;
use crate::engine::assets;
use crate::engine::audio::AudioClip;
use crate::engine::builtin::MeshFilter;
use crate::engine::gc::WeakGc;
use crate::engine::particles::ParticleSystem;
use crate::engine::physics::{Collider, ColliderShape};
use crate::engine::render::{Camera, MeshRenderer, Texture};
use crate::engine::ui::Rect;
use crate::engine::umath3::mathf;
use crate::engine::umath3;
use cs::i_key_focusable::IKeyFocusable;
use cs::iui_list_object::IUIListObject;
use std::any::Any;
use std::cell::{Cell, RefCell};
use std::cell::UnsafeCell;
use std::collections::HashMap;
use std::future::Future;
use std::rc::{Rc, Weak};
use crate::engine::random;
use crate::engine::scene::{Component, GameObject, Transform};
use crate::engine::time;
use crate::btb3::assembly_c_sharp::boss_script::BossScript;

/// `EZAnimator.instance.AddAnimation(this)`.
pub fn add_anim<T: EZAnimationVirtual>(this: &Gc<T>) {
    let d: Gc<dyn EZAnimationVirtual> = this.clone();
    EZAnimator::instance().expect("EZAnimator.instance").add_animation(Some(d));
}

/// Unity `go != null` (a destroyed GameObject compares equal to null).
pub fn alive(g: &Option<Gc<GameObject>>) -> bool {
    match g { Some(g) => !g.destroyed, None => false }
}

/// Mathf.Approximately (Unity 4): `Abs(b - a) < Max(1E-06f * Max(Abs(a), Abs(b)), Mathf.Epsilon * 8f)`, where
/// Mathf.Epsilon is float.Epsilon (the smallest denormal, 1.401298E-45f), so the floor is 1.121039E-44f, not
/// 8 * f32::EPSILON (machine epsilon).
pub fn approximately(a: f32, b: f32) -> bool { (b - a).abs() < (1e-6f32 * a.abs().max(b.abs())).max(f32::from_bits(1) * 8.0) }

/// `UnityEngine.Object` reference for EZAnimator.Stop(object).
pub fn as_object<T: Any>(g: &Gc<T>) -> uc::Object {
    Some(g.clone().into_any())
}

pub fn asb_clear<T: AutoSpriteBaseVirtual>(t: &Gc<T>) {
    sb_clear(t);
    if asb(t).cur_anim.is_some() {
        SpriteBase::pause_anim(t);
        asb(t).cur_anim = None;
    }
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

pub fn asb_set_state<T: AutoSpriteBaseVirtual>(t: &Gc<T>, index: i32) { t.clone().play_anim(index); }

pub fn asb_stop_anim<T: AutoSpriteBaseVirtual>(t: &Gc<T>) {
    t.clone().remove_from_animated_list();
    if let Some(a) = asb(t).cur_anim.clone() {
        UVAnimation::reset(&a);
    }
    SpriteBase::revert_to_static(t);
}

pub fn ascb<T: AutoSpriteControlBaseVirtual + ?Sized>(t: &Gc<T>) -> &'static mut AutoSpriteControlBase {
    let p: *mut AutoSpriteControlBase = t.m().auto_sprite_control_base_mut();
    unsafe { &mut *p }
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

pub fn ascb_container<T: AutoSpriteControlBaseVirtual>(t: &Gc<T>) -> Option<Gc<dyn IUIContainer>> { ascb(t).container.clone() }

/// AutoSpriteControlBase.Copy(SpriteRoot s): `Copy(s, ControlCopyFlags.All)` (virtual).
pub fn ascb_copy<T: AutoSpriteControlBaseVirtual>(t: &Gc<T>, s: Option<Gc<dyn SpriteRootVirtual>>) {
    t.clone().copy_3(s, ControlCopyFlags::All);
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

pub fn ascb_init<T: AutoSpriteControlBaseVirtual>(t: &Gc<T>) {
    ascb(t).null_camera = sr(t).render_camera.is_none();
    sr_init(t);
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

pub fn ascb_on_enable<T: AutoSpriteControlBaseVirtual>(t: &Gc<T>) {
    sb_on_enable(t);
    if sr(t).managed && sr(t).m_sprite_mesh.is_some() && sr(t).m_hidden {
        sr(t).m_sprite_mesh.clone().unwrap().hide(true);
    }
}

pub fn ascb_render_camera<T: AutoSpriteControlBaseVirtual>(t: &Gc<T>) -> Option<Gc<Camera>> { sr_render_camera(t) }

pub fn ascb_set_camera<T: AutoSpriteControlBaseVirtual>(t: &Gc<T>, c: Option<Gc<Camera>>) {
    sr_set_camera(t, c.clone());
    if let Some(st) = ascb(t).sprite_text.clone() {
        st.set_camera_1(c);
    }
    if sr(t).pixel_perfect {
        t.clone().update_collider();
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

pub fn ascb_set_render_camera<T: AutoSpriteControlBaseVirtual>(t: &Gc<T>, value: Option<Gc<Camera>>) {
    sr_set_render_camera(t, value.clone());
    if let Some(st) = ascb(t).sprite_text.clone() {
        st.set_render_camera(value);
    }
}


pub fn ascb_text<T: AutoSpriteControlBaseVirtual>(t: &Gc<T>) -> String { ascb(t).text.clone().unwrap_or_default() }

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

pub fn ascb_truncate_top<T: AutoSpriteControlBaseVirtual>(t: &Gc<T>, pct: f32) {
    sr_truncate_top(t, pct);
    for l in ascb_layers(t) { if let Some(l) = l { l.truncate_top(pct); } }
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

pub fn ascb_untruncate<T: AutoSpriteControlBaseVirtual>(t: &Gc<T>) {
    sr_untruncate(t);
    for l in ascb_layers(t) { if let Some(l) = l { l.untruncate(); } }
}

/// Unity `boss != null` (false once destroyed).
pub fn boss_alive(b: &Option<Gc<BossScript>>) -> bool { b.as_ref().map(|b| !b.base.is_destroyed()).unwrap_or(false) }

/// `bodyPart` (NullReferenceException in C# when null): the reference.
pub fn bp<B: ?Sized>(b: &Option<Gc<B>>) -> Gc<B> { b.clone().expect("BodyPart is null") }

/// Unity `bodyPart != null` (false once destroyed).
pub fn bp_alive(bp: &Option<Gc<dyn BodyPartVirtual>>) -> bool { bp.as_ref().map(|b| !b.body_part().base.is_destroyed()).unwrap_or(false) }

/// `GameObject` of a BossScript body part reference (`bossScript.leftHand.gameObject`).
pub fn bp_go(bp: &Option<Gc<dyn BodyPartVirtual>>, what: &str) -> Gc<GameObject> {
    nn(bp, what).body_part().base.game_object()
}


/// `t.BroadcastMessage(name, SendMessageOptions.DontRequireReceiver)`.
pub fn broadcast_message(t: &Gc<Transform>, name: &str) {
    use crate::engine::messages::{broadcast_message, SendMessageOptions};
    broadcast_message(&t.game_object(), name, None, SendMessageOptions::DontRequireReceiver);
}

pub fn btn<T: UIButtonVirtual + ?Sized>(t: &Gc<T>) -> &'static mut UIButton {
    unsafe { &mut *(t.m().ui_button_mut() as *mut UIButton) }
}

pub fn cb<T: ControlBaseVirtual + ?Sized>(t: &Gc<T>) -> &'static mut ControlBase {
    let p: *mut ControlBase = t.m().control_base_mut();
    unsafe { &mut *p }
}


/// ControlBase.Copy(IControl): `Copy(ctl, ControlCopyFlags.All)` (virtual).
pub fn cb_copy<T: ControlBaseVirtual>(t: &Gc<T>, ctl: Option<Gc<dyn crate::btb3::assembly_c_sharp::i_control::IControl>>) {
    <T as ControlBaseVirtual>::copy_1(t.clone(), ctl, ControlCopyFlags::All);
}

pub fn cb_go<T: ControlBaseVirtual + ?Sized>(t: &Gc<T>) -> Gc<GameObject> { cb(t).base.game_object() }

pub fn cb_on_destroy<T: ControlBaseVirtual>(t: &Gc<T>) { cb(t).deleted = true; }

pub fn cb_on_enable<T: CbObj>(_this: &Gc<T>) {}

/// ControlBase.OnInput(ref POINTER_INFO ptr)
pub fn cb_on_input_1<T: ControlBaseVirtual>(this: &Gc<T>, ptr: &mut POINTER_INFO) {
    if let Some(c) = <T as ControlBaseVirtual>::container(this.clone()) {
        ptr.caller_is_control = true;
        c.on_input(ptr.clone());
    }
}


/// ControlBase.Text.get
pub fn cb_text<T: ControlBaseVirtual>(this: &Gc<T>) -> String {
    cb(this).text.clone()
}

/// Mathf.Clamp01
pub fn clamp01(v: f32) -> f32 { if v < 0.0 { 0.0 } else if v > 1.0 { 1.0 } else { v } }

/// Mathf.Clamp
pub fn clampf(v: f32, lo: f32, hi: f32) -> f32 { if v < lo { lo } else if v > hi { hi } else { v } }

/// `go.collider` (Unity 4 shortcut property; null if none).
pub fn collider(go: &Gc<GameObject>) -> Option<Gc<Collider>> { go.get_component::<Collider>() }

/// `UnityEngine.Object == null` for a component reference: null or destroyed.
pub fn comp_null<T: ?Sized + scene::Component>(c: &Option<Gc<T>>) -> bool {
    match c { None => true, Some(c) => c.base().is_destroyed() }
}

/// ENGINE-GAP: `DateTime.Now`. The engine has no wall clock; the real time since startup (in .NET
/// ticks of 100 ns) is the closest: only differences of two `Now` values are ever used.
pub fn date_time_now() -> uc::DateTime {
    uc::DateTime { ticks: (crate::engine::time::realtime_since_startup() as f64 * 1.0e7) as i64 }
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

/// `Object.Destroy(go)`.
pub fn destroy(g: &Gc<GameObject>) { scene::destroy(g); }

/// `Enum.GetNames(typeof(E)).Length` for a 0-based contiguous enum.
pub fn enum_len<E: PartialEq + Default + Copy>(from_i32: fn(i32) -> E) -> usize {
    let mut n = 1;
    while from_i32(n as i32) != E::default() { n += 1; }
    n
}

/// `EZAnimator.instance.Stop(subject, type, end)`.
pub fn ez_stop(subject: uc::Object, ty: EZAnimation_ANIM_TYPE, end: bool) {
    EZAnimator::instance().expect("EZAnimator.instance").stop_2(subject, ty, end);
}

/// `(int)x` for a float (C# truncation toward zero; NaN -> int.MinValue like the CLR on x86).
pub fn f2i(x: f32) -> i32 { if x.is_nan() { i32::MIN } else { x as i32 } }

thread_local! { pub static FOLLOWUP_DELS: std::cell::RefCell<std::collections::HashMap<usize, Rc<dyn Fn(Option<Gc<EZTransition>>)>>> = std::cell::RefCell::new(std::collections::HashMap::new()); }
/// `(T)EZAnimator.instance.GetAnimation(type)`.
pub fn get_anim<T: 'static>(ty: EZAnimation_ANIM_TYPE) -> Option<Gc<T>> {
    let a = EZAnimator::instance().expect("EZAnimator.instance").get_animation(ty)?;
    Gc::<T>::from_any(&a.into_any_rc())
}

/// C# `obj == null` for a GameObject reference (destroyed objects compare equal to null).
pub fn go_null(g: &Option<Gc<GameObject>>) -> bool {
    match g { None => true, Some(g) => g.destroyed }
}

/// `(flags & f) == f`
pub fn has_flag(flags: ControlCopyFlags, f: ControlCopyFlags) -> bool { (flags as i32) & (f as i32) == (f as i32) }

/// `(M)c` / `c is M` for an IControl reference (same re-typing as `mesh_as`).
pub fn icontrol_as<M: Any>(c: &Gc<dyn crate::btb3::assembly_c_sharp::i_control::IControl>) -> Option<Gc<M>> {
    let any: &dyn Any = &**c;
    if !any.is::<M>() {
        return None;
    }
    let raw = Rc::into_raw(c.0.clone()) as *const core::cell::UnsafeCell<M>;
    // SAFETY: the value behind the Rc is an UnsafeCell<M> (checked above); the Rc keeps its count.
    Some(Gc(unsafe { Rc::from_raw(raw) }))
}

/// `Mathf.Lerp` (t clamped to 0..1).
pub fn lerpf(a: f32, b: f32, t: f32) -> f32 { a + (b - a) * clamp01(t) }

/// `subTrans` when it is a live Transform (C# `subTrans != null`).
pub fn live_trans(t: &Option<Gc<Transform>>) -> Option<Gc<Transform>> {
    if trans_null(t) { None } else { t.clone() }
}

pub fn log_warning(s: &str) { crate::engine::host::log(1, s); }

/// `scriptWithMethodToInvoke.Invoke(methodToInvoke, delay)`: an engine delayed call by name (unknown methods
/// log Unity's "Trying to Invoke method" error).
pub fn mono_invoke(script: &crate::engine::scene::CompSlot, method: &str, delay: f32) {
    crate::engine::messages::invoke(script.c.base(), method, delay);
}

/// `parms.transition.OnAnimEnd` as a CompletionDelegate.
pub fn on_anim_end_del(parms: &Gc<AnimParams>) -> EZAnimation_CompletionDelegate {
    let t = parms.transition().expect("NullReferenceException: AnimParams.transition");
    Some(Rc::new(move |a: Option<Gc<dyn EZAnimationVirtual>>| t.on_anim_end(a)))
}

/// Plane.GetDistanceToPoint
pub fn plane_get_distance_to_point(p: &uc::Plane, point: Vec3) -> f32 { p.normal.dot(point) + p.distance }

/// UnityEngine.Plane methods (uc::Plane is the plain struct): `new Plane(inNormal, inPoint)`.
pub fn plane_new(normal: Vec3, point: Vec3) -> uc::Plane {
    let n = normal.normalize_or_zero();
    uc::Plane { normal: n, distance: -n.dot(point) }
}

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

/// Plane.SetNormalAndPosition
pub fn plane_set_normal_and_position(p: &mut uc::Plane, normal: Vec3, point: Vec3) {
    p.normal = normal.normalize_or_zero();
    p.distance = -p.normal.dot(point);
}

/// `audio.PlayOneShot(audio.clip)`
pub fn play_one_shot_own_clip(a: &Gc<crate::engine::audio::AudioSource>) {
    if let Some(clip) = a.clip() { a.play_one_shot(&clip, 1.0); }
}

/// Unity `Quaternion ==` (dot product above 0.999999).
pub fn quat_eq_unity(a: Quat, b: Quat) -> bool { a.dot(b) > 0.999999 }

/// `GameModel.instance.serverVars`.
pub fn server_vars() -> Gc<crate::btb3::assembly_c_sharp::server_vars::ServerVars> {
    gm().server_vars().expect("GameModel.instance.serverVars is null")
}

/// `component.enabled = v` (Behaviour / Collider / Camera).
pub fn set_comp_enabled<T: Component>(c: &Gc<T>, v: bool) { crate::engine::scene::set_enabled(&CompSlot::of(c).c, v); }

/// `transform.parent = p` (Unity keeps the world pose).
pub fn set_parent(t: &Gc<Transform>, p: Option<&Gc<Transform>>) { scene::set_parent(t, p, true); }

/// `collider.isTrigger = v`.
pub fn set_trigger(c: &Gc<Collider>, v: bool) { c.m().is_trigger = v; }

/// `audio.volume = v` (Unity clamps the volume to 0..1).
pub fn set_volume(a: &Gc<crate::engine::audio::AudioSource>, v: f32) { a.m().volume = v.clamp(0.0, 1.0); }

/// `Mathf.Sin` / `Mathf.Cos` (`(float)Math.Sin(f)`).
pub fn sin(f: f32) -> f32 { libm::sin(f as f64) as f32 }

pub fn sr<T: SpriteRootVirtual + ?Sized>(t: &Gc<T>) -> &'static mut SpriteRoot {
    let p: *mut SpriteRoot = t.m().sprite_root_mut();
    unsafe { &mut *p }
}

pub fn sr_clipped<T: SpriteRootVirtual>(t: &Gc<T>) -> bool { sr(t).clipped }

pub fn sr_clipping_rect<T: SpriteRootVirtual>(t: &Gc<T>) -> Rect3D { sr(t).clipping_rect.clone() }

/// `base.gameObject` of a sprite.
pub fn sr_go<T: SpriteRootVirtual + ?Sized>(t: &Gc<T>) -> Gc<GameObject> { sr(t).base.game_object() }

pub fn sr_init_uvs<T: SpriteRootVirtual>(t: &Gc<T>) {
    sr(t).uv_rect = sr(t).frame_info.uvs;
}

/// `base.name` of a sprite.
pub fn sr_name<T: SpriteRootVirtual + ?Sized>(t: &Gc<T>) -> String { sr_go(t).name.clone() }

pub fn sr_on_destroy<T: SpriteRootVirtual>(t: &Gc<T>) { t.clone().delete(); }

pub fn sr_set_color<T: SpriteRootVirtual>(t: &Gc<T>, c: Vec4) {
    sr(t).color = c;
    if let Some(m) = sr(t).m_sprite_mesh.clone() {
        m.update_colors(sr(t).color);
    }
}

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

/// `base.transform` of a sprite.
pub fn sr_tr<T: SpriteRootVirtual + ?Sized>(t: &Gc<T>) -> Gc<Transform> { sr(t).base.transform() }

/// C# `stage == null` for a StageScript reference.
pub fn stage_null(o: &Option<Gc<dyn crate::btb3::assembly_c_sharp::stage_script::StageScriptVirtual>>) -> bool {
    dyn_null(o, |b| &b.stage_script().base)
}

/// `StartCoroutine(X())`.
pub fn start(owner: &scene::Base, fut: impl std::future::Future<Output = ()> + 'static) { coroutine::start_coroutine(owner, fut); }

/// `StartCoroutine("Name")` / `StartCoroutine(X())` registered under its name so `StopCoroutine("Name")` finds it.
pub fn start_named(owner: &scene::Base, name: &str, fut: impl std::future::Future<Output = ()> + 'static) {
    coroutine::start_coroutine_named(owner, name, fut);
}

/// `StopCoroutine("Name")`.
pub fn stop_named(owner: &scene::Base, name: &str) { coroutine::stop_coroutine_named(owner, name); }

/// `go.GetComponent<tk2dSprite>()` (tk2dSprite or a subclass).
pub fn tk2d_sprite(go: &Gc<GameObject>) -> Option<Gc<dyn crate::btb3::assembly_c_sharp::tk2d_sprite::tk2dSpriteVirtual>> {
    get_dyn(go, crate::btb3::assembly_c_sharp::tk2d_sprite::tk2dSprite::dyn_from_slot)
}


/// UIButton.OnInput(ref POINTER_INFO) for classes deriving from UIButton.
pub fn uibutton_on_input<T: UIButtonVirtual + IUIObject>(t: &Gc<T>, ptr: &mut POINTER_INFO) {
    use crate::btb3::assembly_c_sharp::pointer_info::{POINTER_INFO_INPUT_EVENT as E, POINTER_INFO_POINTER_TYPE};
    use crate::btb3::assembly_c_sharp::ui_button::UIButton_CONTROL_STATE as S;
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

/// Unity `Vector3 ==` (squared distance below 1e-10).
pub fn vec3_eq_unity(a: Vec3, b: Vec3) -> bool { (a - b).length_squared() < 9.99999944e-11 }

/// `(BoxCollider)gameObject.AddComponent(typeof(BoxCollider))` (Unity's default box: center 0, size 1).
pub fn add_box_collider(go: &Gc<GameObject>) -> Gc<Collider> { scene::add_component(go, Collider::new_box(Vec3::ZERO, Vec3::ONE)) }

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

pub fn asb<T: AutoSpriteBaseVirtual + ?Sized>(t: &Gc<T>) -> &'static mut AutoSpriteBase {
    let p: *mut AutoSpriteBase = t.m().auto_sprite_base_mut();
    unsafe { &mut *p }
}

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

/// Iterates `aggregateLayers[i][j]` (null rows skipped like C#).
pub fn ascb_layers<T: AutoSpriteControlBaseVirtual>(t: &Gc<T>) -> Vec<Option<Gc<dyn SpriteRootVirtual>>> {
    ascb(t).aggregate_layers.iter().flat_map(|row| row.iter().cloned()).collect()
}

pub fn ascb_on_input_1<T: AutoSpriteControlBaseVirtual>(t: &Gc<T>, ptr: &mut POINTER_INFO) {
    if let Some(c) = <T as AutoSpriteControlBaseVirtual>::container(t.clone()) {
        ptr.caller_is_control = true;
        c.on_input(ptr.clone());
    }
}

/// `((BoxCollider)collider).size`
pub fn box_size(c: &Gc<Collider>) -> Vec3 { if let ColliderShape::Box { size, .. } = c.shape { size } else { Vec3::ZERO } }

/// `base.collider` (Unity's first Collider component on the GameObject).
pub fn collider_of(go: &Gc<GameObject>) -> Option<Gc<Collider>> { go.get_component::<Collider>() }

/// C# `x == null` for a reference held as a trait object: `base` reaches the component's Base.
pub fn dyn_null<D: ?Sized>(o: &Option<Gc<D>>, base: impl Fn(&D) -> &crate::engine::scene::Base) -> bool {
    match o { None => true, Some(g) => base(&**g).is_destroyed() }
}

/// `EZAnimator.instance.Stop(obj)` guarded by `EZAnimator.Exists()` (callers check Exists).
pub fn ez_animator_stop(obj: uc::Object) {
    if let Some(a) = EZAnimator::instance() { a.stop(obj); }
}

/// `GetComponent<Base>()` for a class with subclasses (`Base::dyn_from_slot`).
pub fn get_dyn<D: ?Sized>(go: &Gc<GameObject>, f: fn(&CompSlot) -> Option<Gc<D>>) -> Option<Gc<D>> {
    go.comps.iter().filter(|s| !s.c.base().is_destroyed()).find_map(|s| f(s))
}

/// `GameModel.instance` where the C# dereferences it.
pub fn gm() -> Gc<GameModel> { GameModel::instance().expect("NullReferenceException: GameModel.instance") }

/// `collider is BoxCollider`
pub fn is_box(c: &Option<Gc<Collider>>) -> bool { c.as_ref().map(|c| c.is_box()).unwrap_or(false) }

pub fn mc_addr<F: ?Sized>(r: &Rc<F>) -> usize { Rc::as_ptr(r) as *const u8 as usize }

pub fn mc_make<F: ?Sized + Multicast>(parts: Vec<Rc<F>>) -> Option<Rc<F>> {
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

pub fn mc_parts<F: ?Sized + Multicast>(d: &Option<Rc<F>>) -> Vec<Rc<F>> {
    let d = match d { Some(d) => d, None => return Vec::new() };
    let key = mc_addr(d);
    let found = MC_TABLE.with(|t| {
        t.borrow().get(&key).and_then(|b| b.downcast_ref::<(std::rc::Weak<F>, Vec<Rc<F>>)>()).and_then(|(w, v)| {
            match w.upgrade() { Some(live) if mc_addr(&live) == key => Some(v.clone()), _ => None }
        })
    });
    found.unwrap_or_else(|| vec![d.clone()])
}

/// `x.Value` where the C# dereferences a reference (NullReferenceException otherwise).
pub fn nn<T: ?Sized>(x: &Option<Gc<T>>, what: &str) -> Gc<T> {
    match x { Some(v) => v.clone(), None => panic!("NullReferenceException: {what}") }
}

pub fn sb_clear<T: SpriteBaseVirtual>(t: &Gc<T>) {
    sr_clear(t);
    sb(t).anim_complete_delegate = None;
}

pub fn sb_hide<T: SpriteBaseVirtual>(t: &Gc<T>, tf: bool) {
    sr_hide(t, tf);
    if tf {
        SpriteBase::pause_anim(t);
    }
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

/// `((BoxCollider)collider).size = v`
pub fn set_box_size(c: &Gc<Collider>, v: Vec3) { if let ColliderShape::Box { size, .. } = &mut c.m().shape { *size = v; } }

pub fn sr_init<T: SpriteRootVirtual>(t: &Gc<T>) {
    sr(t).screen_placer = sr_go(t).get_component::<crate::btb3::assembly_c_sharp::ez_screen_placement::EZScreenPlacement>();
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

pub fn sr_render_camera<T: SpriteRootVirtual>(t: &Gc<T>) -> Option<Gc<Camera>> { sr(t).render_camera.clone() }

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

pub fn sr_set_render_camera<T: SpriteRootVirtual>(t: &Gc<T>, value: Option<Gc<Camera>>) {
    sr(t).render_camera = value.clone();
    t.clone().set_camera_1(value);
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

/// C# `trans == null` for a Transform reference (Unity: true once its GameObject is destroyed).
pub fn trans_null(t: &Option<Gc<Transform>>) -> bool {
    match t { None => true, Some(t) => match t.game_object.upgrade() { None => true, Some(g) => g.destroyed } }
}

/// `obj as AutoSpriteBase` for a sprite reference (subclass list as in AutoSpriteBase::dyn_from_slot).
pub fn any_as_asb(a: &Rc<dyn Any>) -> Option<Gc<dyn AutoSpriteBaseVirtual>> {
    if let Some(g) = Gc::<AutoSprite>::from_any(a) { return Some(g); }
    any_as_ascb(a).map(|g| g as Gc<dyn AutoSpriteBaseVirtual>)
}

/// ControlBase subclasses (UIButton3D).
pub trait CbObj: ControlBaseVirtual + IUIObject + IControl + 'static {}

thread_local! { pub static MC_TABLE: std::cell::RefCell<std::collections::HashMap<usize, Box<dyn Any>>> = Default::default(); }
/// C# `Delegate.Combine` / `Delegate.Remove` for the port's single-Rc delegate fields. A combined delegate is a
/// new Rc that calls its parts in order; the parts are kept in a side table (keyed by the combined Rc's address,
/// validated with a Weak) so Remove can take one out.
pub trait Multicast: 'static {
    fn build(parts: Vec<Rc<Self>>) -> Rc<Self>;
}

pub fn sb<T: SpriteBaseVirtual + ?Sized>(t: &Gc<T>) -> &'static mut SpriteBase {
    let p: *mut SpriteBase = t.m().sprite_base_mut();
    unsafe { &mut *p }
}

pub fn sb_awake<T: SpriteBaseVirtual>(t: &Gc<T>) { sr_awake(t); }

pub fn sb_copy<T: SpriteBaseVirtual>(t: &Gc<T>, s: Option<Gc<dyn SpriteRootVirtual>>) {
    sr_copy(t, s.clone());
    if let Some(s) = s {
        if let Some(sprite_base) = any_as_sb(&s.into_any_rc()) {
            sb(t).default_anim = sprite_base.sprite_base().default_anim;
            sb(t).play_anim_on_start = sprite_base.sprite_base().play_anim_on_start;
        }
    }
}

pub fn sr_clear<T: SpriteRootVirtual>(t: &Gc<T>) {
    sr(t).billboarded = false;
    t.clone().set_color(Vec4::ONE);
    sr(t).offset = Vec3::ZERO;
}

pub fn sr_hide<T: SpriteRootVirtual>(t: &Gc<T>, tf: bool) {
    if let Some(m) = sr(t).m_sprite_mesh.clone() {
        m.hide(tf);
    }
    sr(t).m_hidden = tf;
}

pub fn sr_on_disable<T: SpriteRootVirtual>(t: &Gc<T>) {
    if sr(t).managed && sr(t).manager.is_some() {
        sr(t).saved_manager = sr(t).manager.clone();
        sr(t).manager.clone().unwrap().remove_sprite(Some(t.clone() as Gc<dyn SpriteRootVirtual>));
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

/// `obj as SpriteBase`
pub fn any_as_sb(a: &Rc<dyn Any>) -> Option<Gc<dyn SpriteBaseVirtual>> { any_as_asb(a).map(|g| g as Gc<dyn SpriteBaseVirtual>) }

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

/// PORT: BTB3 stand-in for the BTB2/BTB1 compat preludes used by the reused bodies (cq = this module).
pub mod prelude {
    pub use crate::btb3::compat_b2 as cq;
    pub use crate::btb3::assembly_c_sharp::body_part::BodyPart;
    pub use crate::btb3::assembly_c_sharp::body_part::BodyPartVirtual;
    pub use crate::btb3::assembly_c_sharp::body_part_type::BodyPartType;
    pub use crate::btb3::assembly_c_sharp::boss_expression::BossExpression;
    pub use crate::btb3::assembly_c_sharp::boss_script::BossScript;
    pub use crate::btb3::assembly_c_sharp::boss_sound::BossSound;
    pub use crate::btb3::assembly_c_sharp::boss_state::BossState;
    pub use crate::btb3::assembly_c_sharp::draggable_object::DraggableObject;
    pub use crate::btb3::assembly_c_sharp::game_model::GameModel;
    pub use crate::btb3::assembly_c_sharp::gh_const::GHConst;
    pub use crate::btb3::assembly_c_sharp::gh_tool::GHTool;
    pub use crate::btb3::assembly_c_sharp::melee_weapon_script::MeleeWeaponScript;
    pub use crate::btb3::assembly_c_sharp::melee_weapon_script::MeleeWeaponScriptVirtual;
    pub use crate::btb3::assembly_c_sharp::objective_id::ObjectiveID;
    pub use crate::btb3::assembly_c_sharp::objective_state::ObjectiveState;
    pub use crate::btb3::assembly_c_sharp::play_scene::PlayScene;
    pub use crate::btb3::assembly_c_sharp::slash_weapon_script::SlashWeaponScript;
    pub use crate::btb3::assembly_c_sharp::slash_weapon_script::SlashWeaponScriptVirtual;
    pub use crate::btb3::assembly_c_sharp::stage_id::StageID;
    pub use crate::btb3::assembly_c_sharp::tk2d_base_sprite::tk2dBaseSprite;
    pub use crate::btb3::assembly_c_sharp::tk2d_base_sprite::tk2dBaseSpriteVirtual;
    pub use crate::btb3::assembly_c_sharp::tk2d_sprite::tk2dSprite;
    pub use crate::btb3::assembly_c_sharp::tk2d_sprite::tk2dSpriteVirtual;
    pub use crate::btb3::assembly_c_sharp::touch_type::TouchType;
    pub use crate::btb3::assembly_c_sharp::weapon_id::WeaponID;
    pub use crate::btb3::assembly_c_sharp::weapon_level::WeaponLevel;
    pub use crate::btb3::assembly_c_sharp::weapon_manager::WeaponManager;
    pub use crate::btb3::assembly_c_sharp::weapon_manager::WeaponManagerVirtual;
    pub use crate::btb3::assembly_c_sharp::weapon_manager_handler::WeaponManagerHandler;
    pub use crate::btb3::assembly_c_sharp::weapon_script::WeaponScript;
    pub use crate::btb3::assembly_c_sharp::weapon_script::WeaponScriptVirtual;
    pub use crate::btb3::assembly_c_sharp::wound_id::WoundID;
    pub use crate::engine::coroutine;
    pub use crate::engine::Gc;
    pub use crate::engine::particles::ParticleSystem;
    pub use crate::engine::physics::Collider;
    pub use crate::engine::physics::Collision;
    pub use crate::engine::physics::ForceMode;
    pub use crate::engine::physics::joints::CharacterJoint;
    pub use crate::engine::physics::joints::ConfigurableJoint;
    pub use crate::engine::physics::joints::FixedJoint;
    pub use crate::engine::physics::joints::HingeJoint;
    pub use crate::engine::physics::joints::SpringJoint;
    pub use crate::engine::physics::Rigidbody;
    pub use crate::engine::Quat;
    pub use crate::engine::random;
    pub use crate::engine::scene::Base;
    pub use crate::engine::scene::Component;
    pub use crate::engine::scene::CompSlot;
    pub use crate::engine::scene::GameObject;
    pub use crate::engine::scene::Transform;
    pub use crate::engine::scene;
    pub use crate::engine::time;
    pub use crate::engine::umath3;
    pub use crate::engine::Vec2;
    pub use crate::engine::Vec3;
    pub use crate::engine::Vec4;
}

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



/// Multicast `Action`-like delegate (`DetonateCall` and other `void()` delegates).
pub fn make_void(l: Vec<Rc<VoidFn>>) -> Rc<VoidFn> {
    Rc::new(move || { for f in &l { f(); } })
}

/// `PlayScene.instance` where the C# dereferences it.
pub fn ps() -> Gc<PlayScene> { PlayScene::instance().expect("NullReferenceException: PlayScene.instance") }

/// `transform.position = p`.
pub fn set_pos(t: &Gc<Transform>, p: Vec3) { t.m().set_position(p); }



/// `GetWeaponLevel()` as an array index.
pub fn wl<T: WeaponManagerVirtual + ?Sized>(this: &Gc<T>) -> usize { WeaponManager::get_weapon_level(this) as usize }

pub fn wm_awake<T: WeaponManagerVirtual + ?Sized>(this: &Gc<T>) {
    let t = this.weapon_manager().base.transform();
    this.m().weapon_manager_mut().the_transform = Some(t);
    if !this.weapon_manager().can_auto_fire {
        this.m().weapon_manager_mut().cool_down_initial_auto_fire = 9999.0;
    }
}


/// `weaponScript as X` (C# `as`: null when the object is not an X).
pub fn ws_as<X: 'static>(ws: &Option<Gc<dyn WeaponScriptVirtual>>) -> Option<Gc<X>> {
    match ws {
        Some(w) => Gc::<X>::from_any(&w.clone().into_any_rc()),
        None => None,
    }
}






/// `Quaternion.Euler(x, y, z)`.
pub fn euler(x: f32, y: f32, z: f32) -> Quat { umath3::euler(Vec3::new(x, y, z)) }

/// `go` where the C# dereferences a GameObject field.
pub fn gox(g: &Option<Gc<GameObject>>) -> Gc<GameObject> { g.clone().expect("NullReferenceException: GameObject") }




/// `Object.Instantiate(go, pos, rot) as GameObject`.
pub fn instantiate_at(go: &Option<Gc<GameObject>>, pos: Vec3, rot: Quat) -> Option<Gc<GameObject>> {
    let go = go.as_ref().expect("ArgumentException: The thing you want to instantiate is null.");
    if uc::prefab_of(go.addr()).is_some() { return uc::instantiate_at(go, pos, rot, None); }
    Some(crate::engine::scene::instantiate_live(go, None, Some((pos, rot)), false).0)
}

/// `GameModel.instance.serverVars.isInReview`.
pub fn is_in_review() -> bool { gm().server_vars().expect("NullReferenceException: serverVars").is_in_review }






/// `Resources.Load(path) as GameObject`: the prefab asset copy's root.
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

/// `transform.Rotate(axis, angle)` (Space.Self).
pub fn rotate_axis(t: &Gc<Transform>, axis: Vec3, angle: f32) {
    let lr = t.local_rotation;
    t.m().local_rotation = lr * umath3::angle_axis(angle, axis);
}

/// `go.SetActive(v)` / `go.active = v`.
pub fn set_active(go: &Gc<GameObject>, v: bool) { scene::set_active(go, v); }

/// `transform.rotation = q`.
pub fn set_rot(t: &Gc<Transform>, q: Quat) { t.m().set_rotation(q); }

pub type VoidFn = dyn Fn();




pub fn gwm<T: GunWeaponManagerVirtual + ?Sized>(this: &Gc<T>) -> &mut GunWeaponManager { this.m().gun_weapon_manager_mut() }


/// `Object.Instantiate(prefab) as GameObject`.
pub fn instantiate_plain(prefab: &Option<Gc<GameObject>>) -> Option<Gc<GameObject>> {
    match prefab {
        Some(p) => uc::instantiate(p),
        None => { crate::warn!("Instantiate: the prefab is null"); None }
    }
}

/// `PlayScene.instance.mainCamera` where the C# dereferences it.
pub fn main_camera() -> Gc<crate::engine::render::Camera> { ps().main_camera.clone().expect("NullReferenceException: mainCamera") }


/// `GetComponent<WeaponScript>()` (WeaponScript or a subclass).
pub fn weapon_script(go: &Gc<GameObject>) -> Option<Gc<dyn WeaponScriptVirtual>> { get_dyn(go, WeaponScript::dyn_from_slot) }

/// `GetComponent<WeaponScript>()` where the C# dereferences the result.
pub fn weapon_script_x(go: &Gc<GameObject>) -> Gc<dyn WeaponScriptVirtual> { weapon_script(go).expect("NullReferenceException: WeaponScript") }

pub fn wm_update<T: WeaponManagerVirtual + ?Sized>(this: &Gc<T>) {
    let delta_time = time::delta_time();
    let s = this.m().weapon_manager_mut();
    if s.cool_down_timer >= 0.0 {
        s.cool_down_timer -= delta_time;
    }
    if s.initial_auto_fire_timer >= 0.0 {
        s.initial_auto_fire_timer -= delta_time;
    }
    if s.swipe_timer >= 0.0 {
        s.swipe_timer -= delta_time;
    }
}

/// `Debug.LogError`.
pub fn log_error(msg: &str) { crate::error!("{msg}"); }

pub fn mws<T: MeleeWeaponScriptVirtual + ?Sized>(this: &Gc<T>) -> &mut MeleeWeaponScript { this.m().melee_weapon_script_mut() }






