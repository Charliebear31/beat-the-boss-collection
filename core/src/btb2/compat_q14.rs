//! Helpers for job q14 (BTB2 misc: fish market, garage, hallway, high school stages, a few weapons, panels):
//! small Unity-API shims the q14 ports share (the shim half started as a copy of compat_q13's), plus
//! line-by-line copies of the virtual base-class bodies of StageObjectScript, StageScript, WeaponScript,
//! PassThroughWeaponScript and SlashWeaponScript (files owned by other jobs) so the subclasses here can call
//! `base.X()` (Rust trait default bodies cannot be called once overridden). Each `sos_*` / `ss_*` / `ws_*` /
//! `ptws_*` / `slash_*` function is the C# body of that virtual method.

use crate::btb2::unity_compat as uc;
use crate::btb2::assembly_c_sharp::boss_script::BossScriptVirtual;
use crate::btb2::assembly_c_sharp::body_part::{BodyPart, BodyPartVirtual};
use crate::btb2::assembly_c_sharp::boss_id::BossID;
use crate::btb2::assembly_c_sharp::language::Language;
use crate::btb2::assembly_c_sharp::stage_id::StageID;
use crate::btb2::assembly_c_sharp::weapon_id::WeaponID;
use crate::btb2::assembly_c_sharp::game_model::GameModel;
use crate::btb2::assembly_c_sharp::gh_tool::GHTool;
use crate::btb2::assembly_c_sharp::insert_coin_script::InsertCoinScriptVirtual;
use crate::btb2::assembly_c_sharp::boss_script::BossScript;
use crate::btb2::assembly_c_sharp::boss_expression::BossExpression;
use crate::btb2::assembly_c_sharp::boss_sound::BossSound;
use crate::btb2::assembly_c_sharp::gh_const::GHConst;
use crate::btb2::assembly_c_sharp::screen_ratio::ScreenRatio;
use crate::btb2::assembly_c_sharp::stage_saved_var::StageSavedVar;
use crate::btb2::assembly_c_sharp::wound_id::WoundID;
use crate::btb2::assembly_c_sharp::weapon_script::{WeaponScript, WeaponScriptVirtual};
use crate::btb2::assembly_c_sharp::pass_through_weapon_script::{PassThroughWeaponScript, PassThroughWeaponScriptVirtual};
use crate::btb2::assembly_c_sharp::slash_weapon_script::{SlashWeaponScript, SlashWeaponScriptVirtual};
use crate::btb2::assembly_c_sharp::fast_food_ice_cube_weapon_script::{FastFoodIceCubeWeaponScript, FastFoodIceCubeWeaponScriptVirtual};
use crate::engine::particles::ParticleSystem;
use crate::engine::physics::Collision;
use crate::btb2::assembly_c_sharp::objective_id::ObjectiveID;
use crate::btb2::assembly_c_sharp::objective_state::ObjectiveState;
use crate::btb2::assembly_c_sharp::play_scene::PlayScene;
use crate::btb2::assembly_c_sharp::sound::Sound;
use crate::btb2::assembly_c_sharp::stage_object_script::{StageObjectScript, StageObjectScriptVirtual};
use crate::btb2::assembly_c_sharp::stage_script::{self as stage_script_mod, StageScriptVirtual};
use crate::btb2::assembly_c_sharp::touch_type::TouchType;
use crate::btb2::assembly_c_sharp::tk2d_base_sprite::{tk2dBaseSprite, tk2dBaseSpriteVirtual};
use crate::btb2::assembly_c_sharp::tk2d_sprite::{tk2dSprite, tk2dSpriteVirtual};
use crate::engine::audio::AudioClip;
use crate::engine::coroutine;
use crate::engine::physics::{self, Collider, ForceMode, Rigidbody};
use crate::engine::scene::{self, CompSlot, Component, GameObject, Transform};
use crate::engine::time;
use crate::engine::umath3;
use crate::engine::{Gc, Quat, Vec2, Vec3, Vec4};
use std::any::Any;
use std::rc::Rc;

/// Names the q14 files use (glob-imported; a file's own explicit imports win over these).
pub mod prelude {
    pub use crate::btb2::compat_q14 as cq;
    pub use crate::btb2::assembly_c_sharp::boss_script::{BossScript, BossScriptVirtual};
    pub use crate::btb2::assembly_c_sharp::game_model::GameModel;
    pub use crate::btb2::assembly_c_sharp::gh_tool::GHTool;
    pub use crate::btb2::assembly_c_sharp::objective_id::ObjectiveID;
    pub use crate::btb2::assembly_c_sharp::objective_state::ObjectiveState;
    pub use crate::btb2::assembly_c_sharp::play_scene::PlayScene;
    pub use crate::btb2::assembly_c_sharp::stage_id::StageID;
    pub use crate::btb2::assembly_c_sharp::stage_saved_var::StageSavedVar;
    pub use crate::btb2::assembly_c_sharp::tk2d_base_sprite::tk2dBaseSprite;
    pub use crate::btb2::assembly_c_sharp::weapon_script::WeaponScript;
    pub use crate::engine::coroutine;
    pub use crate::engine::physics::{Collider, ForceMode, Rigidbody};
    pub use crate::engine::scene::{self, GameObject, Transform};
    pub use crate::engine::time;
    pub use crate::engine::{Gc, Quat, Vec2, Vec3, Vec4};
}

// ================================================================ game singletons

/// `PlayScene.instance` where the C# dereferences it.
pub fn ps() -> Gc<PlayScene> { PlayScene::instance().expect("NullReferenceException: PlayScene.instance") }
/// `GameModel.instance` where the C# dereferences it.
pub fn gm() -> Gc<GameModel> { GameModel::instance().expect("NullReferenceException: GameModel.instance") }
/// `GameModel.instance.GetObjectiveInfo(id).objectiveState == ObjectiveState.Showing`.
pub fn objective_showing(id: ObjectiveID) -> bool {
    gm().get_objective_info(id).expect("NullReferenceException: GetObjectiveInfo").objective_state() == ObjectiveState::Showing
}
/// `GameModel.instance.GetObjectiveInfo(id).objectiveState`.
pub fn objective_state(id: ObjectiveID) -> ObjectiveState {
    gm().get_objective_info(id).expect("NullReferenceException: GetObjectiveInfo").objective_state()
}
/// `PlayScene.instance.GetBoss()` where the C# dereferences the result.
pub fn boss() -> Gc<dyn BossScriptVirtual> { ps().get_boss().expect("NullReferenceException: GetBoss()") }
/// `PlayScene.instance.GetCurrentBoss()` where the C# dereferences the result.
pub fn current_boss() -> Gc<dyn BossScriptVirtual> { ps().get_current_boss().expect("NullReferenceException: GetCurrentBoss()") }
/// `PlayScene.instance.GetCurrentStage()` where the C# dereferences the result.
pub fn current_stage() -> Gc<dyn StageScriptVirtual> { ps().get_current_stage().expect("NullReferenceException: GetCurrentStage()") }
/// `PlayScene.instance.GetCurrentStage().gameObject`.
pub fn current_stage_go() -> Gc<GameObject> { current_stage().stage_script().base.game_object() }
/// `PlayScene.instance.GetBossHeadTransform()` where the C# dereferences it.
pub fn boss_head_t() -> Gc<Transform> { ps().get_boss_head_transform().expect("NullReferenceException: GetBossHeadTransform()") }
/// `PlayScene.instance.GetBossBodyTransform()` where the C# dereferences it.
pub fn boss_body_t() -> Gc<Transform> { ps().get_boss_body_transform().expect("NullReferenceException: GetBossBodyTransform()") }
/// `PlayScene.instance.InstantiateManagedGO(prefab, pos, rot)`.
pub fn instantiate_managed(prefab: &Option<Gc<GameObject>>, pos: Vec3, rot: Quat) -> Option<Gc<GameObject>> {
    ps().instantiate_managed_go(prefab.clone(), pos, rot)
}

// ================================================================ Unity API shims

/// Unity `go != null` (a destroyed GameObject compares equal to null).
pub fn alive(g: &Option<Gc<GameObject>>) -> bool {
    match g { Some(g) => !g.destroyed, None => false }
}
/// Unity `component != null` for a concrete component type.
pub fn alive_c<T: Component>(c: &Option<Gc<T>>) -> bool {
    match c { Some(c) => !c.base().is_destroyed(), None => false }
}
/// Unity `transform != null`.
pub fn alive_t(t: &Option<Gc<Transform>>) -> bool {
    match t { Some(t) => !t.game_object().destroyed, None => false }
}
/// Unity `collider != null`.
pub fn alive_col(c: &Option<Gc<Collider>>) -> bool {
    match c { Some(c) => !c.base.is_destroyed(), None => false }
}
/// Unity `boss != null` for a BossScript reference (any subclass).
pub fn alive_boss(c: &Option<Gc<dyn BossScriptVirtual>>) -> bool {
    match c { Some(c) => !c.boss_script().base.is_destroyed(), None => false }
}
/// `x.Value` where the C# dereferences a reference (NullReferenceException otherwise).
pub fn nn<T: ?Sized>(x: &Option<Gc<T>>, what: &str) -> Gc<T> {
    match x { Some(v) => v.clone(), None => panic!("NullReferenceException: {what}") }
}

/// `go.rigidbody` (None = null).
pub fn rb(go: &Gc<GameObject>) -> Option<Gc<Rigidbody>> { go.get_component::<Rigidbody>() }
/// `go.rigidbody` where the C# dereferences it.
pub fn rbx(go: &Gc<GameObject>) -> Gc<Rigidbody> { go.get_component::<Rigidbody>().expect("NullReferenceException: rigidbody") }
/// `go.collider` (None = null).
pub fn col(go: &Gc<GameObject>) -> Option<Gc<Collider>> { go.get_component::<Collider>() }
/// `go.collider` where the C# dereferences it.
pub fn colx(go: &Gc<GameObject>) -> Gc<Collider> { go.get_component::<Collider>().expect("NullReferenceException: collider") }
/// `go.collider.enabled = v`.
pub fn set_collider_enabled(go: &Gc<GameObject>, v: bool) { colx(go).set_enabled(v); }
/// `behaviour.enabled = v` for a concrete component.
pub fn set_enabled<T: Component>(c: &Gc<T>, v: bool) {
    let d: Gc<dyn Component> = c.clone();
    scene::set_enabled(&d, v);
}
/// `behaviour.enabled = v` for a component known through one of its base traits: the component slot on its
/// GameObject with the same address.
pub fn set_enabled_base(base: &scene::Base, addr: usize, v: bool) {
    let go = base.game_object();
    if let Some(s) = go.comps.iter().find(|s| s.c.addr() == addr) {
        scene::set_enabled(&s.c, v);
    }
}
/// `GetComponent<Base>()` for a class with subclasses (`Base::dyn_from_slot`).
pub fn get_dyn<D: ?Sized>(go: &Gc<GameObject>, f: fn(&CompSlot) -> Option<Gc<D>>) -> Option<Gc<D>> {
    go.comps.iter().filter(|s| !s.c.base().is_destroyed()).find_map(|s| f(s))
}

/// `GetComponent<tk2dSprite>()` (tk2dSprite or a subclass).
pub fn sprite(go: &Gc<GameObject>) -> Option<Gc<dyn tk2dSpriteVirtual>> { get_dyn(go, tk2dSprite::dyn_from_slot) }
/// `GetComponent<tk2dBaseSprite>()` (any tk2d sprite).
pub fn base_sprite(go: &Gc<GameObject>) -> Option<Gc<dyn tk2dBaseSpriteVirtual>> { get_dyn(go, tk2dBaseSprite::dyn_from_slot) }
/// `sprite.color = c`.
pub fn sprite_set_color(s: &Gc<dyn tk2dSpriteVirtual>, c: Vec4) { tk2dBaseSprite::set_color(s, c); }
/// `GetComponent<StageObjectScript>()` (StageObjectScript or a subclass).
pub fn stage_object(go: &Gc<GameObject>) -> Option<Gc<dyn StageObjectScriptVirtual>> { get_dyn(go, StageObjectScript::dyn_from_slot) }

/// `Object.Instantiate(prefab, pos, rot) as GameObject`. PORT: a null prefab throws in Unity; here it logs and
/// returns None (the next dereference then fails the same way).
pub fn instantiate(prefab: &Option<Gc<GameObject>>, pos: Vec3, rot: Quat) -> Option<Gc<GameObject>> {
    match prefab {
        Some(p) => uc::instantiate_at(p, pos, rot, None),
        None => { crate::warn!("Instantiate: the prefab is null"); None }
    }
}
/// `Object.Instantiate(prefab) as GameObject`.
pub fn instantiate_plain(prefab: &Option<Gc<GameObject>>) -> Option<Gc<GameObject>> {
    match prefab {
        Some(p) => uc::instantiate(p),
        None => { crate::warn!("Instantiate: the prefab is null"); None }
    }
}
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

/// Unity `Vector3 == Vector3` (approximate: squared distance below 9.99999944e-11).
pub fn v3_eq(a: Vec3, b: Vec3) -> bool { (a - b).length_squared() < 9.99999944e-11 }
/// `Vector3.normalized` (Unity: zero below magnitude 1e-5).
pub fn normalized(v: Vec3) -> Vec3 {
    let m = v.length();
    if m > 1e-5 { v / m } else { Vec3::ZERO }
}
/// `Vector2.normalized` (Unity: zero below magnitude 1e-5).
pub fn normalized2(v: Vec2) -> Vec2 {
    let m = v.length();
    if m > 1e-5 { v / m } else { Vec2::ZERO }
}
/// Implicit `Vector3` -> `Vector2`.
pub fn v2(v: Vec3) -> Vec2 { Vec2::new(v.x, v.y) }
/// Implicit `Vector2` -> `Vector3` (z = 0).
pub fn v3(v: Vec2) -> Vec3 { Vec3::new(v.x, v.y, 0.0) }
/// `Quaternion.Euler(x, y, z)`.
pub fn euler(x: f32, y: f32, z: f32) -> Quat { umath3::euler(Vec3::new(x, y, z)) }
/// `quaternion.eulerAngles`.
pub fn euler_angles(q: Quat) -> Vec3 { umath3::euler_angles(q) }
/// `Quaternion.LookRotation(f, up)`.
pub fn look_rotation(f: Vec3, up: Vec3) -> Quat { umath3::look_rotation(f, up) }
/// `Quaternion.AngleAxis(angle, axis)`.
pub fn angle_axis(angle: f32, axis: Vec3) -> Quat { umath3::angle_axis(angle, axis) }

/// `transform.position = p`.
pub fn set_pos(t: &Gc<Transform>, p: Vec3) { t.m().set_position(p); }
/// `transform.localPosition = p`.
pub fn set_local_pos(t: &Gc<Transform>, p: Vec3) { t.m().local_position = p; }
/// `transform.rotation = q`.
pub fn set_rot(t: &Gc<Transform>, q: Quat) { t.m().set_rotation(q); }
/// `transform.localScale = s`.
pub fn set_local_scale(t: &Gc<Transform>, s: Vec3) { t.m().local_scale = s; }
/// `transform.Rotate(x, y, z)` (Space.Self).
pub fn rotate(t: &Gc<Transform>, e: Vec3) { t.m().rotate_euler(e); }
/// `transform.Rotate(axis, angle)` (Space.Self).
pub fn rotate_axis(t: &Gc<Transform>, axis: Vec3, angle: f32) {
    let lr = t.local_rotation;
    t.m().local_rotation = lr * umath3::angle_axis(angle, axis);
}
/// `transform.eulerAngles`.
pub fn euler_of(t: &Gc<Transform>) -> Vec3 { umath3::euler_angles(t.rotation()) }
/// `transform.eulerAngles = e`.
pub fn set_euler(t: &Gc<Transform>, e: Vec3) { t.m().set_rotation(umath3::euler(e)); }
/// `transform.localEulerAngles`.
pub fn local_euler_of(t: &Gc<Transform>) -> Vec3 { umath3::euler_angles(t.local_rotation) }
/// `transform.localEulerAngles = e`.
pub fn set_local_euler(t: &Gc<Transform>, e: Vec3) { t.m().local_rotation = umath3::euler(e); }
/// `transform.parent = p` (Unity keeps the world pose).
pub fn set_parent(t: &Gc<Transform>, p: Option<&Gc<Transform>>) { scene::set_parent(t, p, true); }
/// `transform.Translate(d)` (Space.Self: the offset is in local axes, scaled by nothing).
pub fn translate_self(t: &Gc<Transform>, d: Vec3) {
    let w = t.rotation() * d;
    let p = t.position();
    t.m().set_position(p + w);
}
/// `transform.Translate(d, Space.World)`.
pub fn translate_world(t: &Gc<Transform>, d: Vec3) {
    let p = t.position();
    t.m().set_position(p + d);
}

/// `Object.Destroy(go)`.
pub fn destroy(g: &Gc<GameObject>) { scene::destroy(g); }
/// `Object.Destroy(go)` on a possibly null GameObject.
pub fn destroy_go(g: &Option<Gc<GameObject>>) { if let Some(g) = g { scene::destroy(g); } }
/// `Object.Destroy(go, t)`.
pub fn destroy_go_after(g: &Option<Gc<GameObject>>, t: f32) { if let Some(g) = g { scene::destroy_after(g, t); } }
/// `Object.Destroy(component)`.
pub fn destroy_comp<T: Component>(c: &Gc<T>) { scene::destroy_component(&CompSlot::of(c)); }
/// `Object.Destroy(go.collider)` / `Object.Destroy(go.rigidbody)` on a possibly missing component.
pub fn destroy_opt<T: Component>(c: Option<Gc<T>>) { if let Some(c) = c { destroy_comp(&c); } }

/// `Debug.Log` / `MonoBehaviour.print`.
pub fn print(msg: &str) { crate::info!("{msg}"); }
/// `Debug.LogWarning`.
pub fn log_warning(msg: &str) { crate::warn!("{msg}"); }
/// `Debug.LogError`.
pub fn log_error(msg: &str) { crate::error!("{msg}"); }

/// `Physics.OverlapSphere(p, r)` (Unity 4 default mask: all layers).
pub fn overlap_sphere(p: Vec3, r: f32) -> Vec<Gc<Collider>> {
    physics::overlap_sphere(p, r, physics::ALL_LAYERS, physics::QueryTriggerInteraction::UseGlobal)
}
/// `rigidbody.AddForce(f)` (ForceMode.Force).
pub fn add_force(r: &Gc<Rigidbody>, f: Vec3) { r.add_force(f, ForceMode::Force); }
/// `rigidbody.AddTorque(t)` (ForceMode.Force).
pub fn add_torque(r: &Gc<Rigidbody>, t: Vec3) { r.add_torque(t, ForceMode::Force); }
/// `rigidbody.AddExplosionForce(force, pos, radius, upwards)` (ForceMode.Force).
pub fn add_explosion_force(r: &Gc<Rigidbody>, force: f32, p: Vec3, radius: f32, up: f32) {
    r.add_explosion_force(force, p, radius, up, ForceMode::Force);
}

/// `GHTool.PlaySound(AudioClip[] array, pos)` (the C# passes the array by reference; it is not changed).
pub fn play_sounds(arr: &Vec<Option<Gc<AudioClip>>>, p: Vec3) { GHTool::play_sound_1(&mut arr.clone(), p); }
/// `GHTool.PlaySound(AudioClip[] array, pos, volume)`.
pub fn play_sounds_vol(arr: &Vec<Option<Gc<AudioClip>>>, p: Vec3, v: f32) { GHTool::play_sound(&mut arr.clone(), p, v); }

/// C# `string.Contains`.
pub fn contains(s: &str, sub: &str) -> bool { s.contains(sub) }

// ================================================================ StageObjectScript base bodies

/// `theTransform` where the C# dereferences it.
pub fn sos_the_transform<T: StageObjectScriptVirtual + ?Sized>(this: &Gc<T>) -> Gc<Transform> {
    this.stage_object_script().the_transform.clone().expect("NullReferenceException: theTransform")
}
/// `base.transform` of a StageObjectScript.
pub fn sos_transform<T: StageObjectScriptVirtual + ?Sized>(this: &Gc<T>) -> Gc<Transform> { this.stage_object_script().base.transform() }
/// `base.gameObject` of a StageObjectScript.
pub fn sos_go<T: StageObjectScriptVirtual + ?Sized>(this: &Gc<T>) -> Gc<GameObject> { this.stage_object_script().base.game_object() }

// protected virtual void Awake()
// {
//     theTransform = base.transform;
// }
pub fn sos_awake<T: StageObjectScriptVirtual + ?Sized>(this: &Gc<T>) {
    let t = this.stage_object_script().base.transform();
    this.m().stage_object_script_mut().the_transform = Some(t);
}

// protected virtual void Start()
// {
// }
pub fn sos_start<T: StageObjectScriptVirtual + ?Sized>(_this: &Gc<T>) {}

// protected virtual void Update()
// {
//     if (canSwipe && swipeTimer >= 0f)
//     {
//         swipeTimer -= Time.deltaTime;
//     }
// }
pub fn sos_update<T: StageObjectScriptVirtual + ?Sized>(this: &Gc<T>) {
    let s = this.m().stage_object_script_mut();
    if s.can_swipe && s.swipe_timer >= 0.0 {
        s.swipe_timer -= time::delta_time();
    }
}

// public virtual void TouchAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iCurrentPos, TouchType iTouchType)
pub fn sos_touch_action<T: StageObjectScriptVirtual + ?Sized>(this: &Gc<T>, i_touched_go: Option<Gc<GameObject>>, i_began_pos: Vec3, i_current_pos: Vec3, i_touch_type: TouchType) {
    if this.stage_object_script().can_click {
        match i_touch_type {
            TouchType::OnBegan => {
                this.m().stage_object_script_mut().is_clicking = true;
                coroutine::stop_coroutine_named(&this.stage_object_script().base, "EndClickingSoon");
                coroutine::start_coroutine_named(&this.stage_object_script().base, "EndClickingSoon", StageObjectScript::end_clicking_soon(this.clone()));
            }
            TouchType::OnEnded => {
                if this.stage_object_script().is_clicking && (i_current_pos - i_began_pos).length_squared() < 0.005 {
                    this.m().stage_object_script_mut().is_clicking = false;
                    T::click_action(this.clone(), i_began_pos, i_current_pos);
                }
            }
            _ => {}
        }
    }
    if this.stage_object_script().can_swipe {
        match i_touch_type {
            TouchType::OnBegan => {
                this.m().stage_object_script_mut().swipe_timer = 0.3;
            }
            TouchType::OnEnded => {
                if this.stage_object_script().swipe_timer > 0.0 {
                    let sqr_magnitude = (i_current_pos - i_began_pos).length_squared();
                    let mut num = sqr_magnitude / (0.3f32 - this.stage_object_script().swipe_timer).powf(2.0);
                    num /= 40.0;
                    if num > 1.0 {
                        num = 1.0;
                    }
                    let i_swipe_normalized_direction = v2(normalized(i_current_pos - i_began_pos));
                    T::swipe_action(this.clone(), i_swipe_normalized_direction, num);
                }
            }
            _ => {}
        }
    }
    if this.stage_object_script().can_apply_stage_object {
        match i_touch_type {
            TouchType::OnBegan => {
                print(&format!("stage obj:{}", sos_go(this).name));
                ps().start_dragging_dots(v2(sos_the_transform(this).position()), false);
            }
            TouchType::OnEnded => {
                T::apply_stage_object_action(this.clone(), i_touched_go);
            }
            _ => {}
        }
    }
}

// protected virtual void ClickAction(Vector3 iBeganPos, Vector3 iCurrentPos)
// {
// }
pub fn sos_click_action<T: StageObjectScriptVirtual + ?Sized>(_this: &Gc<T>, _i_began_pos: Vec3, _i_current_pos: Vec3) {}

// protected virtual void SwipeAction(Vector2 iSwipeNormalizedDirection, float iSwipeForce)
// {
// }
pub fn sos_swipe_action<T: StageObjectScriptVirtual + ?Sized>(_this: &Gc<T>, _i_swipe_normalized_direction: Vec2, _i_swipe_force: f32) {}

// protected virtual void ApplyStageObjectAction(GameObject iTouchedStageObject)
// {
// }
pub fn sos_apply_stage_object_action<T: StageObjectScriptVirtual + ?Sized>(_this: &Gc<T>, _i_touched_stage_object: Option<Gc<GameObject>>) {}

// ================================================================ StageScript base bodies

// protected virtual void Awake()
// {
// }
pub fn ss_awake<T: StageScriptVirtual + ?Sized>(_this: &Gc<T>) {}

// protected virtual void Start()
// {
//     if (bottomWall == null)
//     {
//         Debug.LogError("Bottom Wall Reference missing!");
//     }
//     SetWallLocations();
//     CreateOutterWalls();
//     StartCoroutine(SetFloorYSoon());
//     StartCoroutine(SetRoofYSoon());
// }
pub fn ss_start<T: StageScriptVirtual + ?Sized>(this: &Gc<T>) {
    if !alive(&this.stage_script().bottom_wall) {
        log_error("Bottom Wall Reference missing!");
    }
    stage_script_mod::StageScript::set_wall_locations(this);
    T::create_outter_walls(this.clone());
    let ie = T::set_floor_y_soon(this.clone());
    uc::start_ie(&this.stage_script().base, ie);
    let ie = T::set_roof_y_soon(this.clone());
    uc::start_ie(&this.stage_script().base, ie);
}

// protected virtual void Update()
// {
// }
pub fn ss_update<T: StageScriptVirtual + ?Sized>(_this: &Gc<T>) {}

// ================================================================ InsertCoinScript base bodies

// protected virtual void Start()
// {
// }
pub fn ics_start<T: InsertCoinScriptVirtual + ?Sized>(_this: &Gc<T>) {}

// protected virtual void Update()
// {
// }
pub fn ics_update<T: InsertCoinScriptVirtual + ?Sized>(_this: &Gc<T>) {}

// public virtual void InsertCoinAction()
// {
//     GameModel.instance.SpendCoins(coinChargedAmount);
//     GHTool.PlaySound(Sound.soundPurchase);
// }
pub fn ics_insert_coin_action<T: InsertCoinScriptVirtual + ?Sized>(this: &Gc<T>) {
    let c = this.insert_coin_script().coin_charged_amount;
    gm().spend_coins(c);
    GHTool::play_sound_3(Sound::soundPurchase);
}

// ================================================================ C# multicast delegates

/// C# `Delegate.Combine` / `Delegate.Remove` for the port's single-Rc delegate fields. A combined delegate is a
/// new Rc that calls its parts in order; the parts are kept in a side table (keyed by the combined Rc's address,
/// validated with a Weak) so Remove can take one out.
pub trait Multicast: 'static {
    fn build(parts: Vec<Rc<Self>>) -> Rc<Self>;
}

thread_local! {
    static MC_TABLE: std::cell::RefCell<std::collections::HashMap<usize, Box<dyn Any>>> = Default::default();
    static HANDLERS: std::cell::RefCell<std::collections::HashMap<(usize, &'static str), Box<dyn Any>>> = Default::default();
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

/// `new XDelegate(this.Method)`: C# delegates to the same method of the same object compare equal, so the port
/// makes one Rc per (object, method) and hands out that same Rc every time (Remove then finds it).
pub fn method_delegate<F: ?Sized + 'static>(owner: usize, method: &'static str, make: impl FnOnce() -> Rc<F>) -> Rc<F> {
    let found = HANDLERS.with(|h| h.borrow().get(&(owner, method)).and_then(|b| b.downcast_ref::<Rc<F>>()).cloned());
    if let Some(f) = found { return f; }
    let f = make();
    HANDLERS.with(|h| { h.borrow_mut().insert((owner, method), Box::new(f.clone())); });
    f
}

impl Multicast for dyn Fn() {
    fn build(parts: Vec<Rc<Self>>) -> Rc<Self> { Rc::new(move || for f in &parts { f() }) }
}
impl Multicast for dyn Fn(bool) {
    fn build(parts: Vec<Rc<Self>>) -> Rc<Self> { Rc::new(move |a: bool| for f in &parts { f(a) }) }
}
impl Multicast for dyn Fn(f32) {
    fn build(parts: Vec<Rc<Self>>) -> Rc<Self> { Rc::new(move |a: f32| for f in &parts { f(a) }) }
}
impl Multicast for dyn Fn(i32) {
    fn build(parts: Vec<Rc<Self>>) -> Rc<Self> { Rc::new(move |a: i32| for f in &parts { f(a) }) }
}
impl Multicast for dyn Fn(BossID) {
    fn build(parts: Vec<Rc<Self>>) -> Rc<Self> { Rc::new(move |a: BossID| for f in &parts { f(a) }) }
}
impl Multicast for dyn Fn(bool, BossID, WeaponID, Option<Gc<dyn BodyPartVirtual>>) {
    fn build(parts: Vec<Rc<Self>>) -> Rc<Self> {
        Rc::new(move |a: bool, b: BossID, c: WeaponID, d: Option<Gc<dyn BodyPartVirtual>>| for f in &parts { f(a, b, c, d.clone()) })
    }
}
impl Multicast for dyn Fn(Language) {
    fn build(parts: Vec<Rc<Self>>) -> Rc<Self> { Rc::new(move |a: Language| for f in &parts { f(a) }) }
}
impl Multicast for dyn Fn(StageID) {
    fn build(parts: Vec<Rc<Self>>) -> Rc<Self> { Rc::new(move |a: StageID| for f in &parts { f(a) }) }
}
impl Multicast for dyn Fn(Option<Gc<dyn BodyPartVirtual>>) {
    fn build(parts: Vec<Rc<Self>>) -> Rc<Self> {
        Rc::new(move |a: Option<Gc<dyn BodyPartVirtual>>| for f in &parts { f(a.clone()) })
    }
}

// ================================================================ more shims (q14)

/// `GHConst.TAG_BODY_PART`.
pub fn tag_body_part() -> String { GHConst::tag_body_part() }
/// `GHConst.TAG_WALL`.
pub fn tag_wall() -> String { GHConst::tag_wall() }
/// `GHConst.POS_OFF_SCREEN`.
pub fn pos_off_screen() -> Vec3 { GHConst::pos_off_screen() }
/// `GameModel.instance.serverVars.isInReview || GameModel.instance.BelowLevelToHaveBlood()`.
pub fn no_blood() -> bool {
    let g = gm();
    g.server_vars().expect("NullReferenceException: serverVars").is_in_review || g.below_level_to_have_blood()
}
/// `StartCoroutine("Name")` / `StartCoroutine(X())` registered under its name so `StopCoroutine("Name")` finds it.
pub fn start_named(owner: &scene::Base, name: &str, fut: impl std::future::Future<Output = ()> + 'static) {
    coroutine::start_coroutine_named(owner, name, fut);
}
/// `StopCoroutine("Name")`.
pub fn stop_named(owner: &scene::Base, name: &str) { coroutine::stop_coroutine_named(owner, name); }
/// `StartCoroutine(X())`.
pub fn start(owner: &scene::Base, fut: impl std::future::Future<Output = ()> + 'static) { coroutine::start_coroutine(owner, fut); }
/// The component slot whose object has address `addr`.
pub fn slot_of_addr(go: &Gc<GameObject>, addr: usize) -> Option<CompSlot> {
    go.comps.iter().find(|s| Rc::as_ptr(&s.any) as *const u8 as usize == addr).cloned()
}
/// `this` (a generic WeaponScript subclass reference) as the `WeaponScript` reference C# passes around.
pub fn ws_dyn<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>) -> Option<Gc<dyn WeaponScriptVirtual>> {
    let go = this.weapon_script().base.game_object();
    let addr = this.addr();
    slot_of_addr(&go, addr).and_then(|s| WeaponScript::dyn_from_slot(&s))
}
/// `go.GetComponent<tk2dSprite>()` where the C# dereferences it.
pub fn spritex(go: &Gc<GameObject>) -> Gc<dyn tk2dSpriteVirtual> { sprite(go).expect("NullReferenceException: GetComponent<tk2dSprite>()") }
/// `go.GetComponent<tk2dSprite>().color = c`.
pub fn set_go_sprite_color(go: &Gc<GameObject>, c: Vec4) { tk2dBaseSprite::set_color(&spritex(go), c); }
/// `go.GetComponent<tk2dSprite>().color`.
pub fn go_sprite_color(go: &Gc<GameObject>) -> Vec4 { tk2dBaseSprite::color(&spritex(go)) }
/// `s.spriteId = s.GetSpriteIdByName(name)` on `go.GetComponent<tk2dSprite>()`.
pub fn set_go_sprite_by_name(go: &Gc<GameObject>, name: &str) {
    let s = spritex(go);
    let id = tk2dBaseSprite::get_sprite_id_by_name(&s, name);
    tk2dBaseSprite::set_sprite_id(&s, id);
}
/// `go.AddComponent<destroyThisTimed>().destroyTime = t`.
pub fn add_destroy_this_timed(go: &Gc<GameObject>, t: f32) {
    let c = crate::btb2::assembly_unity_script_firstpass::destroy_this_timed::destroyThisTimed::default();
    let c = scene::add_component(go, c);
    c.m().destroy_time = t;
}
/// `Random.value`.
pub fn rand_value() -> f32 { crate::engine::random::value() }
/// `Random.Range(a, b)` (float).
pub fn rand_f(a: f32, b: f32) -> f32 { crate::engine::random::range_f32(a, b) }
/// `Random.Range(a, b)` (int, max exclusive).
pub fn rand_i(a: i32, b: i32) -> i32 { crate::engine::random::range_i32(a, b) }
/// `rigidbody.AddForce(x, y, z, mode)`.
pub fn add_force_mode(r: &Gc<Rigidbody>, f: Vec3, mode: ForceMode) { r.add_force(f, mode); }
/// `rigidbody.AddTorque(x, y, z, mode)`.
pub fn add_torque_mode(r: &Gc<Rigidbody>, t: Vec3, mode: ForceMode) { r.add_torque(t, mode); }
/// `GHTool.PlaySound(AudioClip clip)` on a possibly null clip (GHTool checks nothing; the C# callers do).
pub fn play_clip(c: &Option<Gc<AudioClip>>) { GHTool::play_sound_8(c.clone()); }
/// `GHTool.PlaySound(AudioClip clip, Vector3 pos)`.
pub fn play_clip_at(c: &Option<Gc<AudioClip>>, p: Vec3) { GHTool::play_sound_6(c.clone(), p); }
/// `GHTool.PlaySound(AudioClip clip, Vector3 pos, float volume)`.
pub fn play_clip_at_vol(c: &Option<Gc<AudioClip>>, p: Vec3, v: f32) { GHTool::play_sound_2(c.clone(), p, v); }
/// `GetComponent<CapsuleCollider>()` (the first capsule collider).
pub fn capsule_collider(go: &Gc<GameObject>) -> Option<Gc<Collider>> {
    go.get_components::<Collider>().into_iter().find(|c| matches!(c.shape, physics::ColliderShape::Capsule { .. }))
}
/// `capsuleCollider.center`.
pub fn capsule_center(c: &Gc<Collider>) -> Vec3 {
    match c.shape { physics::ColliderShape::Capsule { center, .. } => center, _ => Vec3::ZERO }
}
/// `capsuleCollider.center = v`.
pub fn set_capsule_center(c: &Gc<Collider>, v: Vec3) {
    if let physics::ColliderShape::Capsule { radius, height, direction, .. } = c.shape {
        c.m().shape = physics::ColliderShape::Capsule { center: v, radius, height, direction };
    }
}
/// `collider.isTrigger = v`.
pub fn set_is_trigger(c: &Gc<Collider>, v: bool) { c.m().is_trigger = v; }
/// `GameObject` of a BossScript body part reference (`bossScript.leftHand.gameObject`).
pub fn bp_go(bp: &Option<Gc<dyn BodyPartVirtual>>, what: &str) -> Gc<GameObject> {
    nn(bp, what).body_part().base.game_object()
}
/// `particleSystem.particleCount`.
pub fn particle_count(p: &Gc<ParticleSystem>) -> i32 { p.particle_count() as i32 }
/// `particleSystem.gravityModifier = v`.
pub fn set_gravity_modifier(p: &Gc<ParticleSystem>, v: f32) { p.m().main.set_gravity_modifier_multiplier(v); }
/// `GetParticles(array); for i in 0..n: array[i].lifetime = v; SetParticles(array, count)` (Unity 4
/// `Particle.lifetime` is the remaining lifetime).
pub fn set_first_particles_lifetime(p: &Gc<ParticleSystem>, n: i32, v: f32) {
    let mut array = p.get_particles_vec();
    for i in 0..(n.max(0) as usize).min(array.len()) {
        array[i].remaining_lifetime = v;
    }
    p.m().set_particles(&array);
}
/// `GameObject.Find(name)`.
pub fn find_go(name: &str) -> Option<Gc<GameObject>> { scene::find(name) }
/// Unity `GameObject == GameObject` (a destroyed object equals null).
pub fn go_eq(a: &Option<Gc<GameObject>>, b: &Option<Gc<GameObject>>) -> bool {
    match (alive(a), alive(b)) {
        (false, false) => true,
        (true, true) => Gc::ptr_eq(a.as_ref().unwrap(), b.as_ref().unwrap()),
        _ => false,
    }
}
/// `particleSystem.enableEmission = v`.
pub fn set_enable_emission(p: &Gc<ParticleSystem>, v: bool) { p.m().emission.enabled = v; }
/// An object reference stored in an `ArrayList` (`uc::Object`).
pub fn obj_of<T: 'static>(g: &Gc<T>) -> uc::Object { Some(g.clone().into_any()) }
/// `(T)arrayList[i]` (None for null or another type).
pub fn obj_as<T: 'static>(o: &uc::Object) -> Option<Gc<T>> { o.as_ref().and_then(|r| Gc::<T>::from_any(r)) }
/// `array[Random.Range(0, array.Length)]` (IndexOutOfRange on an empty array, like the C#).
pub fn pick<T: Clone>(arr: &Vec<T>) -> T {
    let i = rand_i(0, arr.len() as i32) as usize;
    arr[i].clone()
}
/// `GameModel.instance.GetStageSavedVar(stage, var)`.
pub fn saved_var(stage: StageID, v: StageSavedVar) -> i32 { gm().get_stage_saved_var(stage, v) }
/// `GameModel.instance.SetStageSavedVar(stage, var, value)`.
pub fn set_saved_var(stage: StageID, v: StageSavedVar, value: i32) { gm().set_stage_saved_var(stage, v, value) }
/// `if (objective is Showing) GameModel.instance.CompleteObjective(id)`.
pub fn complete_if_showing(id: ObjectiveID) {
    if objective_showing(id) {
        gm().complete_objective(id);
    }
}
/// `PlayScene.instance.mainCamera.aspect`.
pub fn main_camera_aspect() -> f32 { ps().main_camera.clone().expect("NullReferenceException: mainCamera").aspect() }
/// `GetComponentsInChildren<Transform>()` (active objects, depth first, this one first).
pub fn transforms_in_children(go: &Gc<GameObject>) -> Vec<Gc<Transform>> {
    let mut out = Vec::new();
    fn walk(g: &Gc<GameObject>, out: &mut Vec<Gc<Transform>>) {
        if !g.active_in_hierarchy() { return; }
        out.push(g.transform.clone());
        for ch in g.transform.children.clone() { walk(&ch.game_object(), out); }
    }
    walk(go, &mut out);
    out
}
/// Unity 4 `gameObject.active` (get): true when active in the hierarchy.
pub fn go_active(go: &Gc<GameObject>) -> bool { go.active_in_hierarchy() }
/// Unity 4 `gameObject.active = v`: sets the object only (activeSelf).
pub fn set_go_active(go: &Gc<GameObject>, v: bool) { scene::set_active(go, v); }
/// `GameModel.screenRatio == ScreenRatio.iPad`.
pub fn is_ipad() -> bool { GameModel::screen_ratio() == ScreenRatio::iPad }

// ================================================================ WeaponScript base bodies

// protected virtual void Awake()
// {
//     theTransform = base.transform;
// }
pub fn ws_awake<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    let t = this.weapon_script().base.transform();
    this.m().weapon_script_mut().the_transform = Some(t);
}

// protected virtual void Start()
// {
//     if ((GameModel.instance.serverVars.isInReview || GameModel.instance.BelowLevelToHaveBlood()) && (woundID == WoundID.Cut || woundID == WoundID.Bruise || woundID == WoundID.Swollen || woundID == WoundID.Burn))
//     {
//         woundID = WoundID.None;
//     }
//     StartCoroutine("AutoDestoryGameObject");
//     GHTool.PlaySound(creationSounds, base.transform.position);
//     if (PlayScene.instance.GetCurrentStageID() == StageID.Spaceship)
//     {
//         explosionUpwardMult = 0f;
//     }
// }
pub fn ws_start<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    let w = this.weapon_script().wound_id;
    if no_blood() && (w == WoundID::Cut || w == WoundID::Bruise || w == WoundID::Swollen || w == WoundID::Burn) {
        this.m().weapon_script_mut().wound_id = WoundID::None;
    }
    start_named(&this.weapon_script().base, "AutoDestoryGameObject", WeaponScript::auto_destory_game_object(this.clone()));
    let pos = this.weapon_script().base.transform().position();
    play_sounds(&this.weapon_script().creation_sounds, pos);
    if ps().get_current_stage_id() == StageID::Spaceship {
        this.m().weapon_script_mut().explosion_upward_mult = 0.0;
    }
}

// protected virtual void Update()
// {
// }
pub fn ws_update<T: WeaponScriptVirtual + ?Sized>(_this: &Gc<T>) {}

// protected virtual void OnCollisionEnter(Collision iCollision)  (C# in weapon_script.rs)
pub fn ws_on_collision_enter<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_collision: &Collision) {
    if !this.weapon_script().has_collided {
        let game_object: Option<Gc<GameObject>>;
        if i_collision.game_object.tag == tag_body_part() {
            game_object = WeaponScript::get_explosion_prefab_on_boss(this);
            play_sounds(&this.weapon_script().collide_boss_sounds, i_collision.transform().position());
            if this.weapon_script().weapon_id == WeaponID::BB && rand_value() > 0.8 {
                WeaponScript::send_boss_damage_1(this, i_collision, false);
                let b = boss();
                if !BossScript::is_boss_dead(&b) {
                    BossScript::set_boss_expression_with_sound_2(&b, BossExpression::Laugh, BossSound::ShortLaugh1);
                }
            } else {
                WeaponScript::send_boss_damage(this, i_collision);
            }
        } else if i_collision.game_object.tag == tag_wall() || this.weapon_script().do_wall_explosion_on_others {
            game_object = WeaponScript::get_explosion_prefab_on_wall(this);
            let v = this.weapon_script().sound_volume;
            play_sounds_vol(&this.weapon_script().collide_wall_sounds, i_collision.transform().position(), v);
        } else {
            game_object = WeaponScript::get_explosion_prefab_on_wall(this);
            let v = this.weapon_script().sound_volume;
            play_sounds_vol(&this.weapon_script().collide_wall_sounds, i_collision.transform().position(), v);
        }
        let w = this.weapon_script();
        let (f, tq, r, u) = (w.explosion_force, w.explosion_torque, w.explosion_radius, w.explosion_upward_mult);
        let p = w.the_transform.clone().expect("NullReferenceException: theTransform").position();
        this.clone().do_explosion_1(game_object, f, tq, r, u, p);
        if this.weapon_script().remain_prefabs.len() > 0 {
            let rp = this.weapon_script().remain_prefabs[0].clone();
            this.clone().create_remains(Some(i_collision.game_object.clone()), i_collision.transform().position(), rp);
        }
    }
    this.m().weapon_script_mut().has_collided = true;
}

// protected virtual void OnDestroy()
// {
//     if (destroyWeaponDelegate != null)
//     {
//         destroyWeaponDelegate(this);
//     }
// }
pub fn ws_on_destroy<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    if let Some(d) = this.weapon_script().destroy_weapon_delegate.clone() {
        d(ws_dyn(this));
    }
}

// public virtual void DestroyWeapon()
// {
//     if (!isDestroied)
//     {
//         isDestroied = true;
//         Object.Destroy(base.gameObject);
//         if (destroyPSPrefab != null)
//         {
//             PlayScene.instance.InstantiateManagedGO(destroyPSPrefab, base.gameObject.transform.position, Quaternion.identity);
//         }
//     }
// }
pub fn ws_destroy_weapon<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    if !this.weapon_script().is_destroied {
        this.m().weapon_script_mut().is_destroied = true;
        let go = this.weapon_script().base.game_object();
        destroy(&go);
        if alive(&this.weapon_script().destroy_ps_prefab) {
            instantiate_managed(&this.weapon_script().destroy_ps_prefab, go.transform.position(), Quat::IDENTITY);
        }
    }
}

/// `explosionPSOnBossPrefab[base.weaponLevelInInt]` (IndexOutOfRange panics like the C# throws).
pub fn ws_explosion_on_boss_at_level<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>) -> Option<Gc<GameObject>> {
    let lv = WeaponScript::weapon_level_in_int(this) as usize;
    this.weapon_script().explosion_ps_on_boss_prefab[lv].clone()
}
/// `DoExplosion(prefab, explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, pos)`.
pub fn ws_do_explosion_fields<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>, prefab: Option<Gc<GameObject>>, pos: Vec3) {
    let w = this.weapon_script();
    let (f, tq, r, u) = (w.explosion_force, w.explosion_torque, w.explosion_radius, w.explosion_upward_mult);
    this.clone().do_explosion_1(prefab, f, tq, r, u, pos);
}

// ================================================================ FastFoodIceCubeWeaponScript base bodies

// public override void DestroyWeapon()
// {
//     StartCoroutine(destroyAnim(0.5f));
// }
pub fn ffic_destroy_weapon<T: FastFoodIceCubeWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    let base = this.weapon_script().base.clone();
    start(&base, FastFoodIceCubeWeaponScript::destroy_anim(this.clone(), 0.5));
}

// protected override void OnCollisionEnter(Collision iCollision)  (C# in fast_food_ice_cube_weapon_script.rs)
pub fn ffic_on_collision_enter<T: FastFoodIceCubeWeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_collision: &Collision) {
    let base = this.weapon_script().base.clone();
    if i_collision.game_object.tag == tag_wall() {
        play_sounds(&this.weapon_script().collide_wall_sounds, base.transform().position());
    }
    if !this.fast_food_ice_cube_weapon_script().has_hit_floor {
        if !(i_collision.game_object.tag == tag_body_part()) {
            this.m().fast_food_ice_cube_weapon_script_mut().has_hit_floor = true;
        } else if !this.weapon_script().has_collided {
            WeaponScript::send_boss_damage(this, i_collision);
            this.m().weapon_script_mut().has_collided = true;
            start(&base, FastFoodIceCubeWeaponScript::hit_cool_down_timer(this.clone()));
        }
    } else if i_collision.game_object.tag == tag_body_part() && !this.weapon_script().has_collided {
        this.m().weapon_script_mut().has_collided = true;
        WeaponScript::send_boss_damage(this, i_collision);
        let mut num = 1.0f32;
        let body_rb = rbx(&bp_go(&boss().boss_script().body, "GetBoss().body"));
        if body_rb.angular_velocity.z < 0.0 {
            num = -1.0;
        }
        let w = this.weapon_script();
        let (tq, f) = (w.explosion_torque, w.explosion_force);
        add_torque(&body_rb, num * Vec3::new(0.0, 0.0, 1.0) * tq);
        add_force_mode(&body_rb, Vec3::new(0.0, 1.0, 0.0) * f, ForceMode::Acceleration);
        complete_if_showing(ObjectiveID::Objective15);
        if rand_value() > 0.5 {
            start(&base, FastFoodIceCubeWeaponScript::add_down_force(this.clone()));
        }
        this.clone().destroy_weapon();
    }
}

// ================================================================ PassThroughWeaponScript base bodies

// public virtual void OnTriggerEnter(Collider iCollider)
// {
//     if (iCollider.gameObject.tag == GHConst.TAG_BODY_PART && !hasCollidedBoss)
//     {
//         SendBossDamage(iCollider);
//         StopCoroutine("RunHitCoolDownTimer");
//         StartCoroutine(RunHitCoolDownTimer());
//         DoExplosion(explosionPSOnBossPrefab[base.weaponLevelInInt], explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, iCollider.gameObject.transform.position);
//         GHTool.PlaySound(collideBossSounds, base.transform.position);
//     }
// }
pub fn ptws_on_trigger_enter<T: PassThroughWeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_collider: Option<Gc<Collider>>) {
    let c = nn(&i_collider, "iCollider");
    if c.game_object().tag == tag_body_part() && !this.pass_through_weapon_script().has_collided_boss {
        WeaponScript::send_boss_damage_2(this, Some(c.clone()));
        let base = this.weapon_script().base.clone();
        stop_named(&base, "RunHitCoolDownTimer");
        start(&base, PassThroughWeaponScript::run_hit_cool_down_timer(this.clone()));
        let prefab = ws_explosion_on_boss_at_level(this);
        ws_do_explosion_fields(this, prefab, c.game_object().transform.position());
        play_sounds(&this.weapon_script().collide_boss_sounds, base.transform().position());
    }
}

// public virtual void OnTriggerStay(Collider iCollider)
// {
//     if (activateTriggerStay && iCollider.gameObject.tag == GHConst.TAG_BODY_PART && !hasCollidedBoss)
//     {
//         hasCollidedBoss = true;
//         SendBossDamage(iCollider);
//         StopCoroutine("RunHitCoolDownTimer");
//         StartCoroutine(RunHitCoolDownTimer());
//         DoExplosion(explosionPSOnBossPrefab[base.weaponLevelInInt], explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, iCollider.gameObject.transform.position);
//         GHTool.PlaySound(collideBossSounds, base.transform.position);
//     }
// }
pub fn ptws_on_trigger_stay<T: PassThroughWeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_collider: Option<Gc<Collider>>) {
    let c = nn(&i_collider, "iCollider");
    if this.pass_through_weapon_script().activate_trigger_stay && c.game_object().tag == tag_body_part() && !this.pass_through_weapon_script().has_collided_boss {
        this.m().pass_through_weapon_script_mut().has_collided_boss = true;
        WeaponScript::send_boss_damage_2(this, Some(c.clone()));
        let base = this.weapon_script().base.clone();
        stop_named(&base, "RunHitCoolDownTimer");
        start(&base, PassThroughWeaponScript::run_hit_cool_down_timer(this.clone()));
        let prefab = ws_explosion_on_boss_at_level(this);
        ws_do_explosion_fields(this, prefab, c.game_object().transform.position());
        play_sounds(&this.weapon_script().collide_boss_sounds, base.transform().position());
    }
}

// ================================================================ SlashWeaponScript base bodies

// protected override void Awake()
// {
//     base.Awake();
// }
pub fn slash_awake<T: SlashWeaponScriptVirtual + ?Sized>(this: &Gc<T>) { ws_awake(this); }

// protected override void Start()
// {
//     base.Start();
//     BS = PlayScene.instance.GetBoss();
//     if (slashingEffect != null)
//     {
//         slashingEffectGO = Object.Instantiate(slashingEffect) as GameObject;
//         if (slashingEffectGO != null)
//         {
//             slashingEffectGO.transform.position = base.gameObject.transform.position + ((!(base.gameObject.GetComponent<SphereCollider>() == null)) ? base.gameObject.GetComponent<SphereCollider>().center : Vector3.zero);
//             slashingEffectGO.transform.parent = base.gameObject.transform;
//             slashingPS = slashingEffectGO.GetComponent<ParticleSystem>();
//         }
//     }
//     StartCoroutine(CheckSlashingVelocity());
// }
pub fn slash_start<T: SlashWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    ws_start(this);
    this.m().slash_weapon_script_mut().bs = ps().get_boss();
    if alive(&this.slash_weapon_script().slashing_effect) {
        let fx = instantiate_plain(&this.slash_weapon_script().slashing_effect);
        this.m().slash_weapon_script_mut().slashing_effect_go = fx.clone();
        if let Some(fx) = fx {
            let go = this.weapon_script().base.game_object();
            let center = sphere_center(&go).unwrap_or(Vec3::ZERO);
            set_pos(&fx.transform, go.transform.position() + center);
            set_parent(&fx.transform, Some(&go.transform));
            this.m().slash_weapon_script_mut().slashing_ps = fx.get_component::<ParticleSystem>();
        }
    }
    start(&this.weapon_script().base.clone(), SlashWeaponScript::check_slashing_velocity(this.clone()));
}

// protected override void Update()
// {
//     if (explosionCoolDownTimer >= 0f)
//     {
//         explosionCoolDownTimer -= Time.deltaTime;
//     }
// }
pub fn slash_update<T: SlashWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    let s = this.m().slash_weapon_script_mut();
    if s.explosion_cool_down_timer >= 0.0 {
        s.explosion_cool_down_timer -= time::delta_time();
    }
}

/// `GetComponent<SphereCollider>().center` (None when the object has no sphere collider).
pub fn sphere_center(go: &Gc<GameObject>) -> Option<Vec3> {
    for c in go.get_components::<Collider>() {
        if let physics::ColliderShape::Sphere { center, .. } = c.shape {
            return Some(center);
        }
    }
    None
}
/// `GetComponent<SphereCollider>()` (the first sphere collider).
pub fn sphere_collider(go: &Gc<GameObject>) -> Option<Gc<Collider>> {
    go.get_components::<Collider>().into_iter().find(|c| matches!(c.shape, physics::ColliderShape::Sphere { .. }))
}
/// `sphereCollider.center = v`.
pub fn set_sphere_center(c: &Gc<Collider>, v: Vec3) {
    if let physics::ColliderShape::Sphere { radius, .. } = c.shape {
        c.m().shape = physics::ColliderShape::Sphere { center: v, radius };
    }
}
/// `gameObject.layer = v`.
pub fn set_layer(go: &Gc<GameObject>, v: i32) { go.m().layer = v; }
/// `go.GetComponent<tk2dSprite>()` typed as the `tk2dBaseSprite` parameter C# passes it as (None = null).
pub fn sprite_as_base(go: &Gc<GameObject>) -> Option<Gc<dyn tk2dBaseSpriteVirtual>> {
    go.comps.iter()
        .filter(|s| !s.c.base().is_destroyed())
        .find(|s| tk2dSprite::dyn_from_slot(s).is_some())
        .and_then(|s| tk2dBaseSprite::dyn_from_slot(s))
}
/// `lineRenderer.SetColors(start, end)` (Unity 4).
/// ENGINE-GAP: LineRenderer has no SetColors; Unity 4's start/end colours are a two-key gradient, which is what
/// this writes.
pub fn lr_set_colors(lr: &Gc<crate::engine::lines::LineRenderer>, start: Vec4, end: Vec4) {
    lr.m().color_gradient = crate::engine::curves::Gradient::new(
        vec![(0.0, [start.x, start.y, start.z]), (1.0, [end.x, end.y, end.z])],
        vec![(0.0, start.w), (1.0, end.w)],
    );
}
/// `lineRenderer.SetVertexCount(n)` (Unity 4 name of positionCount).
pub fn lr_set_vertex_count(lr: &Gc<crate::engine::lines::LineRenderer>, n: i32) { lr.m().set_position_count(n.max(0) as usize); }
/// `lineRenderer.SetPosition(i, p)` (IndexOutOfRange like Unity's error when i is past the count).
pub fn lr_set_position(lr: &Gc<crate::engine::lines::LineRenderer>, i: i32, p: Vec3) { lr.m().set_position(i as usize, p); }
/// Unity `button != null` for an EZ GUI UIButton reference (any subclass): the button when it is alive.
pub fn alive_ui(b: &Option<Gc<dyn crate::btb2::assembly_c_sharp::ui_button::UIButtonVirtual>>) -> Option<Gc<dyn crate::btb2::assembly_c_sharp::ui_button::UIButtonVirtual>> {
    use crate::btb2::assembly_c_sharp::sprite_root::SpriteRootVirtual;
    match b { Some(b) if !b.sprite_root().base.is_destroyed() => Some(b.clone()), _ => None }
}
/// `GetComponent<BoxCollider>()` (the first box collider).
pub fn box_collider(go: &Gc<GameObject>) -> Option<Gc<Collider>> {
    go.get_components::<Collider>().into_iter().find(|c| matches!(c.shape, physics::ColliderShape::Box { .. }))
}
/// `boxCollider.center`.
pub fn box_center(c: &Gc<Collider>) -> Vec3 {
    match c.shape { physics::ColliderShape::Box { center, .. } => center, _ => Vec3::ZERO }
}
/// `boxCollider.size`.
pub fn box_size(c: &Gc<Collider>) -> Vec3 {
    match c.shape { physics::ColliderShape::Box { size, .. } => size, _ => Vec3::ZERO }
}
/// `boxCollider.center = v`.
pub fn set_box_center(c: &Gc<Collider>, v: Vec3) {
    if let physics::ColliderShape::Box { size, .. } = c.shape {
        c.m().shape = physics::ColliderShape::Box { center: v, size };
    }
}