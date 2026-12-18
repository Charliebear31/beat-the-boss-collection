//! Helpers for job q1 (BTB2 weapons): small Unity-API shims the weapon ports share, C# multicast delegates,
//! and line-by-line copies of the virtual base-class bodies of WeaponScript, WeaponManager, GunWeaponManager,
//! FPSWeaponManager, SlashWeaponManager, MeleeWeaponScript, SwordActionMeleeWeaponScript,
//! PointTowardsBossActionMeleeWeapon, FPSWeaponScript, GunWeaponScript, ShurikenWeaponScript,
//! GrenadeWeaponScript, ShardMakerWeaponScript, FoodWeaponScript and SlashWeaponScript (files owned by other
//! jobs) so the subclasses here can call `base.X()` and carry the inherited overrides (Rust trait default
//! bodies cannot be called once overridden). Each `ws_*` / `wm_*` / `gwm_*` / ... function is the C# body of
//! that virtual method; the owning files' trait defaults can call these same functions after the merge.

use crate::btb2::unity_compat as uc;
use crate::btb2::assembly_c_sharp::body_part::{BodyPart, BodyPartVirtual};
use crate::btb2::assembly_c_sharp::body_part_type::BodyPartType;
use crate::btb2::assembly_c_sharp::boss_expression::BossExpression;
use crate::btb2::assembly_c_sharp::boss_id::BossID;
use crate::btb2::assembly_c_sharp::boss_script::{BossScript, BossScriptVirtual};
use crate::btb2::assembly_c_sharp::boss_sound::BossSound;
use crate::btb2::assembly_c_sharp::detonatable_object_script::{DetonatableObjectScript, DetonatableObjectScriptVirtual};
use crate::btb2::assembly_c_sharp::draggable_object::DraggableObject;
use crate::btb2::assembly_c_sharp::food_weapon_script::FoodWeaponScriptVirtual;
use crate::btb2::assembly_c_sharp::fps_weapon_manager::{FPSWeaponManager, FPSWeaponManagerVirtual};
use crate::btb2::assembly_c_sharp::fps_weapon_movement_type::FPSWeaponMovementType;
use crate::btb2::assembly_c_sharp::fps_weapon_script::{FPSWeaponScript, FPSWeaponScriptVirtual};
use crate::btb2::assembly_c_sharp::game_model::GameModel;
use crate::btb2::assembly_c_sharp::gh_const::GHConst;
use crate::btb2::assembly_c_sharp::gh_tool::GHTool;
use crate::btb2::assembly_c_sharp::grenade_weapon_script::{GrenadeWeaponScript, GrenadeWeaponScriptVirtual};
use crate::btb2::assembly_c_sharp::gun_weapon_manager::{GunWeaponManager, GunWeaponManagerVirtual};
use crate::btb2::assembly_c_sharp::gun_weapon_script::GunWeaponScriptVirtual;
use crate::btb2::assembly_c_sharp::melee_weapon_script::{MeleeWeaponScript, MeleeWeaponScriptVirtual};
use crate::btb2::assembly_c_sharp::play_scene::PlayScene;
use crate::btb2::assembly_c_sharp::point_towards_boss_action_melee_weapon::{PointTowardsBossActionMeleeWeapon, PointTowardsBossActionMeleeWeaponVirtual};
use crate::btb2::assembly_c_sharp::shard_maker_weapon_script::ShardMakerWeaponScriptVirtual;
use crate::btb2::assembly_c_sharp::shards_weapon_script::ShardsWeaponScript;
use crate::btb2::assembly_c_sharp::shuriken_weapon_script::ShurikenWeaponScriptVirtual;
use crate::btb2::assembly_c_sharp::slash_weapon_manager::SlashWeaponManagerVirtual;
use crate::btb2::assembly_c_sharp::slash_weapon_script::{SlashWeaponScript, SlashWeaponScriptVirtual};
use crate::btb2::assembly_c_sharp::stage_id::StageID;
use crate::btb2::assembly_c_sharp::stage_object_script::{StageObjectScript, StageObjectScriptVirtual};
use crate::btb2::assembly_c_sharp::sword_action_melee_weapon_script::SwordActionMeleeWeaponScriptVirtual;
use crate::btb2::assembly_c_sharp::tk2d_base_sprite::tk2dBaseSprite;
use crate::btb2::assembly_c_sharp::tk2d_sprite::{tk2dSprite, tk2dSpriteVirtual};
use crate::btb2::assembly_c_sharp::touch_type::TouchType;
use crate::btb2::assembly_c_sharp::weapon_id::WeaponID;
use crate::btb2::assembly_c_sharp::weapon_level::WeaponLevel;
use crate::btb2::assembly_c_sharp::weapon_manager::{WeaponManager, WeaponManagerVirtual, WeaponManager_Sever};
use crate::btb2::assembly_c_sharp::weapon_manager_handler::WeaponManagerHandler;
use crate::btb2::assembly_c_sharp::weapon_script::{WeaponScript, WeaponScriptVirtual};
use crate::btb2::assembly_c_sharp::wound_id::WoundID;
use crate::engine::audio::AudioClip;
use crate::engine::coroutine;
use crate::engine::physics::{self, Collider, Collision, ForceMode, Rigidbody};
use crate::engine::random;
use crate::engine::scene::{self, CompSlot, Component, GameObject, Transform};
use crate::engine::time;
use crate::engine::umath3;
use crate::engine::{Gc, Quat, Vec3, Vec4};
use std::any::Any;
use std::rc::Rc;

/// What every q1 file imports with `use crate::btb2::compat_q1::prelude::*;` (a glob: the files' own explicit
/// imports of the same names take precedence without conflicts).
pub mod prelude {
    pub use crate::btb2::compat_q1 as cq;
    pub use crate::btb2::assembly_c_sharp::body_part::{BodyPart, BodyPartVirtual};
    pub use crate::btb2::assembly_c_sharp::body_part_type::BodyPartType;
    pub use crate::btb2::assembly_c_sharp::boss_expression::BossExpression;
    pub use crate::btb2::assembly_c_sharp::boss_script::{BossScript, BossScriptVirtual};
    pub use crate::btb2::assembly_c_sharp::boss_sound::BossSound;
    pub use crate::btb2::assembly_c_sharp::draggable_object::DraggableObject;
    pub use crate::btb2::assembly_c_sharp::game_model::GameModel;
    pub use crate::btb2::assembly_c_sharp::gh_const::GHConst;
    pub use crate::btb2::assembly_c_sharp::gh_tool::GHTool;
    pub use crate::btb2::assembly_c_sharp::play_scene::PlayScene;
    pub use crate::btb2::assembly_c_sharp::stage_id::StageID;
    pub use crate::btb2::assembly_c_sharp::tk2d_base_sprite::{tk2dBaseSprite, tk2dBaseSpriteVirtual};
    pub use crate::btb2::assembly_c_sharp::tk2d_sprite::{tk2dSprite, tk2dSpriteVirtual};
    pub use crate::btb2::assembly_c_sharp::touch_type::TouchType;
    pub use crate::btb2::assembly_c_sharp::weapon_id::WeaponID;
    pub use crate::btb2::assembly_c_sharp::weapon_level::WeaponLevel;
    pub use crate::btb2::assembly_c_sharp::weapon_manager::{WeaponManager, WeaponManagerVirtual};
    pub use crate::btb2::assembly_c_sharp::weapon_manager_handler::WeaponManagerHandler;
    pub use crate::btb2::assembly_c_sharp::weapon_script::{WeaponScript, WeaponScriptVirtual};
    pub use crate::btb2::assembly_c_sharp::wound_id::WoundID;
    pub use crate::engine::particles::ParticleSystem;
    pub use crate::engine::physics::{Collider, Collision, ForceMode, Rigidbody};
    pub use crate::engine::physics::joints::{CharacterJoint, ConfigurableJoint, FixedJoint, HingeJoint, SpringJoint};
    pub use crate::engine::scene::{CompSlot, Component, GameObject, Transform};
    pub use crate::engine::{coroutine, random, scene, time, umath3};
    pub use crate::engine::{Gc, Quat, Vec2, Vec3, Vec4};
}

// ================================================================ game singletons

/// `PlayScene.instance` where the C# dereferences it.
pub fn ps() -> Gc<PlayScene> { PlayScene::instance().expect("NullReferenceException: PlayScene.instance") }
/// `GameModel.instance` where the C# dereferences it.
pub fn gm() -> Gc<GameModel> { GameModel::instance().expect("NullReferenceException: GameModel.instance") }
/// `GameModel.instance.serverVars.isInReview`.
pub fn is_in_review() -> bool { gm().server_vars().expect("NullReferenceException: serverVars").is_in_review }
/// `GameModel.instance.BelowLevelToHaveBlood()`.
pub fn below_level_to_have_blood() -> bool { gm().below_level_to_have_blood() }
/// `GameModel.instance.serverVars.isInReview || GameModel.instance.BelowLevelToHaveBlood()` (C# `||`: the second
/// call only runs when the first is false).
pub fn no_blood() -> bool { is_in_review() || below_level_to_have_blood() }
/// `PlayScene.instance.GetBoss()` where the C# dereferences the result.
pub fn boss() -> Gc<dyn BossScriptVirtual> { ps().get_boss().expect("NullReferenceException: GetBoss()") }
/// `PlayScene.instance.GetCurrentBoss()` where the C# dereferences the result.
pub fn current_boss() -> Gc<dyn BossScriptVirtual> { ps().get_current_boss().expect("NullReferenceException: GetCurrentBoss()") }
/// `PlayScene.instance.mainCamera` where the C# dereferences it.
pub fn main_camera() -> Gc<crate::engine::render::Camera> { ps().main_camera.clone().expect("NullReferenceException: mainCamera") }
/// `PlayScene.instance.whiteLightController` where the C# dereferences it.
pub fn white_light() -> Gc<crate::btb2::assembly_c_sharp::white_light_script::WhiteLightScript> {
    ps().white_light_controller().expect("NullReferenceException: whiteLightController")
}
/// `PlayScene.instance.mainCameraScript` where the C# dereferences it.
pub fn cam_script() -> Gc<crate::btb2::assembly_c_sharp::camera_script::CameraScript> {
    ps().main_camera_script.clone().expect("NullReferenceException: mainCameraScript")
}
/// `boss.head.transform.position` / `boss.head.gameObject`.
pub fn boss_head_go(b: &Gc<dyn BossScriptVirtual>) -> Gc<GameObject> {
    b.boss_script().head.as_ref().expect("NullReferenceException: head").body_part().base.game_object()
}
/// `boss.body.gameObject`.
pub fn boss_body_go(b: &Gc<dyn BossScriptVirtual>) -> Gc<GameObject> {
    b.boss_script().body.as_ref().expect("NullReferenceException: body").body_part().base.game_object()
}
/// `GameModel.IsRatedR()`.
pub fn is_rated_r() -> bool { GameModel::is_rated_r() }
/// `GHConst.TAG_BODY_PART` / `GHConst.TAG_WALL`.
pub fn tag_body_part() -> String { GHConst::tag_body_part() }
pub fn tag_wall() -> String { GHConst::tag_wall() }
/// `GHConst.POS_OFF_SCREEN`.
pub fn pos_off_screen() -> Vec3 { GHConst::pos_off_screen() }

// ================================================================ Unity API shims

/// Unity `go != null` (a destroyed GameObject compares equal to null).
pub fn alive(g: &Option<Gc<GameObject>>) -> bool {
    match g { Some(g) => !g.destroyed, None => false }
}
/// Unity `component != null` for a concrete component type.
pub fn alive_c<T: Component>(c: &Option<Gc<T>>) -> bool {
    match c { Some(c) => !c.base().is_destroyed(), None => false }
}
/// Unity `boss != null` for a BossScript reference (any subclass).
pub fn alive_boss(c: &Option<Gc<dyn BossScriptVirtual>>) -> bool {
    match c { Some(c) => !c.boss_script().base.is_destroyed(), None => false }
}
/// Unity `bodyPart != null` for a BodyPart reference (any subclass).
pub fn alive_bp(c: &Option<Gc<dyn BodyPartVirtual>>) -> bool {
    match c { Some(c) => !c.body_part().base.is_destroyed(), None => false }
}
/// Unity `sprite != null` for a tk2dSprite reference (any subclass).
pub fn alive_dyn_sprite(c: &Option<Gc<dyn tk2dSpriteVirtual>>) -> bool {
    match c { Some(c) => !c.tk2d_base_sprite().base.is_destroyed(), None => false }
}
/// Unity `weaponScript != null` for a WeaponScript reference (any subclass).
pub fn alive_ws(c: &Option<Gc<dyn WeaponScriptVirtual>>) -> bool {
    match c { Some(c) => !c.weapon_script().base.is_destroyed(), None => false }
}

/// `slashWeaponScript != null` (Unity null: missing or destroyed).
pub fn alive_sws(c: &Option<Gc<dyn SlashWeaponScriptVirtual>>) -> bool {
    match c { Some(c) => !c.weapon_script().base.is_destroyed(), None => false }
}

/// `go.rigidbody` (None = null).
pub fn rb(go: &Gc<GameObject>) -> Option<Gc<Rigidbody>> { go.get_component::<Rigidbody>() }
/// `go.rigidbody` where the C# dereferences it.
pub fn rbx(go: &Gc<GameObject>) -> Gc<Rigidbody> { go.get_component::<Rigidbody>().expect("NullReferenceException: rigidbody") }
/// `go.collider` (None = null).
pub fn col(go: &Gc<GameObject>) -> Option<Gc<Collider>> { go.get_component::<Collider>() }
/// `go.collider` where the C# dereferences it.
pub fn colx(go: &Gc<GameObject>) -> Gc<Collider> { go.get_component::<Collider>().expect("NullReferenceException: collider") }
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
/// `GetComponent<BodyPart>()` (BodyPart or a subclass).
pub fn body_part(go: &Gc<GameObject>) -> Option<Gc<dyn BodyPartVirtual>> { get_dyn(go, BodyPart::dyn_from_slot) }
/// `GetComponent<WeaponScript>()` (WeaponScript or a subclass).
pub fn weapon_script(go: &Gc<GameObject>) -> Option<Gc<dyn WeaponScriptVirtual>> { get_dyn(go, WeaponScript::dyn_from_slot) }
/// `GetComponent<WeaponScript>()` where the C# dereferences the result.
pub fn weapon_script_x(go: &Gc<GameObject>) -> Gc<dyn WeaponScriptVirtual> { weapon_script(go).expect("NullReferenceException: WeaponScript") }
/// `GetComponent<DraggableObject>()`.
pub fn draggable(go: &Gc<GameObject>) -> Option<Gc<DraggableObject>> { go.get_component::<DraggableObject>() }
/// A WeaponScript reference as the `Gc<dyn WeaponScriptVirtual>` the delegates take: the WeaponScript component of
/// `this`'s GameObject with the same address.
pub fn ws_dyn<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>) -> Option<Gc<dyn WeaponScriptVirtual>> {
    let addr = this.addr();
    let go = this.weapon_script().base.game_object();
    go.comps.iter().find(|s| s.c.addr() == addr).and_then(|s| WeaponScript::dyn_from_slot(s))
}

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
/// `Quaternion.LookRotation(f, up)`.
pub fn look_rotation(f: Vec3, up: Vec3) -> Quat { umath3::look_rotation(f, up) }
/// `rotation.x = 0f; rotation.y = 0f;` on a quaternion. PORT: Unity normalizes a quaternion assigned to
/// `transform.rotation`; the result is normalized here for the same effect.
pub fn zero_xy(q: Quat) -> Quat { Quat::from_xyzw(0.0, 0.0, q.z, q.w).normalize() }
/// `rotation.x = 0f; rotation.y = 0f;` kept unnormalized (the value is only read, e.g. `.eulerAngles`).
pub fn zero_xy_raw(q: Quat) -> Quat { Quat::from_xyzw(0.0, 0.0, q.z, q.w) }
/// `Quaternion.Euler(x, y, z)`.
pub fn euler(x: f32, y: f32, z: f32) -> Quat { umath3::euler(Vec3::new(x, y, z)) }
/// `quaternion.eulerAngles`.
pub fn euler_angles(q: Quat) -> Vec3 { umath3::euler_angles(q) }

/// `transform.position = p`.
pub fn set_pos(t: &Gc<Transform>, p: Vec3) { t.m().set_position(p); }
/// `transform.rotation = q`.
pub fn set_rot(t: &Gc<Transform>, q: Quat) { t.m().set_rotation(q); }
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
/// `transform.parent = p` (Unity keeps the world pose).
pub fn set_parent(t: &Gc<Transform>, p: Option<&Gc<Transform>>) { scene::set_parent(t, p, true); }
/// `transform.Find(name)`.
pub fn find_child(t: &Gc<Transform>, name: &str) -> Option<Gc<Transform>> { t.find(name) }

/// `Object.Destroy(component)`.
pub fn destroy_comp<T: Component>(c: &Gc<T>) { scene::destroy_component(&CompSlot::of(c)); }
/// `Object.Destroy(go.collider)` / `Object.Destroy(go.rigidbody)` on a possibly missing component (Unity logs and
/// ignores a null argument).
pub fn destroy_opt<T: Component>(c: Option<Gc<T>>) { if let Some(c) = c { destroy_comp(&c); } }
/// `Object.Destroy(go)` on a possibly null GameObject.
pub fn destroy_go(g: &Option<Gc<GameObject>>) { if let Some(g) = g { scene::destroy(g); } }

/// `Debug.Log` / `MonoBehaviour.print`.
pub fn print(msg: &str) { crate::info!("{msg}"); }
/// `Debug.LogError`.
pub fn log_error(msg: &str) { crate::error!("{msg}"); }

/// `Physics.OverlapSphere(p, r)` (Unity 4 default mask: all layers).
pub fn overlap_sphere(p: Vec3, r: f32) -> Vec<Gc<Collider>> {
    physics::overlap_sphere(p, r, physics::ALL_LAYERS, physics::QueryTriggerInteraction::UseGlobal)
}
/// `rigidbody.AddTorque(t)` (ForceMode.Force).
pub fn add_torque(r: &Gc<Rigidbody>, t: Vec3) { r.add_torque(t, ForceMode::Force); }
/// `rigidbody.AddForce(f)` (ForceMode.Force).
pub fn add_force(r: &Gc<Rigidbody>, f: Vec3) { r.add_force(f, ForceMode::Force); }
/// `rigidbody.AddExplosionForce(force, pos, radius, upwards)` (ForceMode.Force).
pub fn add_explosion_force(r: &Gc<Rigidbody>, force: f32, p: Vec3, radius: f32, up: f32) {
    r.add_explosion_force(force, p, radius, up, ForceMode::Force);
}

/// `GHTool.PlaySound(AudioClip[] array, pos)` (the C# passes the array by reference; it is not changed).
pub fn play_sounds(arr: &Vec<Option<Gc<AudioClip>>>, p: Vec3) { GHTool::play_sound_1(&mut arr.clone(), p); }
/// `GHTool.PlaySound(AudioClip[] array, pos, volume)`.
pub fn play_sounds_vol(arr: &Vec<Option<Gc<AudioClip>>>, p: Vec3, v: f32) { GHTool::play_sound(&mut arr.clone(), p, v); }

/// `go.renderer.enabled = v`: Unity's `renderer` is the first Renderer of any kind; NullReferenceException when
/// there is none.
pub fn renderer_set_enabled(go: &Gc<GameObject>, v: bool) {
    match crate::engine::generic::RendererRef::of(go) {
        Some(r) => r.set_enabled(v),
        None => panic!("NullReferenceException: {} has no renderer", go.name),
    }
}

// ---------------------------------------------------------------- Shuriken (ParticleSystem)

/// `particleSystem.enableEmission = v`.
pub fn ps_set_enable_emission(p: &Gc<crate::engine::particles::ParticleSystem>, v: bool) { p.m().emission.enabled = v; }
/// `particleSystem.emissionRate` (the rate curve's constant).
pub fn ps_emission_rate(p: &Gc<crate::engine::particles::ParticleSystem>) -> f32 { p.emission.rate_over_time.scalar }
/// `particleSystem.emissionRate = v` (Unity 4/5: a constant rate).
pub fn ps_set_emission_rate(p: &Gc<crate::engine::particles::ParticleSystem>, v: f32) {
    p.m().emission.rate_over_time = crate::engine::curves::MinMaxCurve::constant(v);
}

// ---------------------------------------------------------------- legacy particles (ParticleEmitter)

/// The engine's Unity 4 legacy emitter on the same GameObject as `c` (the btb2 `uc::ParticleEmitter` is still an
/// opaque stub in this copy; the engine job re-exports the engine type there, as BTB1 does).
/// ENGINE-GAP: `particleEmitter.emit = v` / `particleEmitter.Emit()` on a `uc::ParticleEmitter` reference; this
/// reaches the engine's legacy emitter (engine/legacy_particles.rs) on that GameObject.
pub fn legacy_emitter_of<T: Component>(c: &Gc<T>) -> Option<Gc<crate::engine::legacy_particles::ParticleEmitter>> {
    c.base().game_object().get_component::<crate::engine::legacy_particles::ParticleEmitter>()
}
/// `go.particleEmitter` (None = null).
pub fn legacy_emitter(go: &Gc<GameObject>) -> Option<Gc<crate::engine::legacy_particles::ParticleEmitter>> {
    go.get_component::<crate::engine::legacy_particles::ParticleEmitter>()
}
/// `particleEmitter.emit = v` (ENGINE-GAP, see `legacy_emitter_of`).
pub fn emitter_set_emit<T: Component>(c: &Gc<T>, v: bool) {
    match legacy_emitter_of(c) {
        Some(e) => e.m().emit = v,
        None => panic!("NullReferenceException: no ParticleEmitter"),
    }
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

impl Multicast for dyn Fn(Option<Gc<dyn WeaponScriptVirtual>>) {
    fn build(parts: Vec<Rc<Self>>) -> Rc<Self> { Rc::new(move |w: Option<Gc<dyn WeaponScriptVirtual>>| for f in &parts { f(w.clone()) }) }
}
impl Multicast for dyn Fn(bool, BossID, WeaponID, Option<Gc<dyn BodyPartVirtual>>) {
    fn build(parts: Vec<Rc<Self>>) -> Rc<Self> {
        Rc::new(move |a: bool, b: BossID, c: WeaponID, d: Option<Gc<dyn BodyPartVirtual>>| for f in &parts { f(a, b, c, d.clone()) })
    }
}
impl Multicast for dyn Fn(WeaponLevel) {
    fn build(parts: Vec<Rc<Self>>) -> Rc<Self> { Rc::new(move |l: WeaponLevel| for f in &parts { f(l) }) }
}
/// A multicast `bool RegisterHit()`: C# invokes every part and returns the last part's result.
impl Multicast for dyn Fn() -> bool {
    fn build(parts: Vec<Rc<Self>>) -> Rc<Self> {
        Rc::new(move || { let mut r = false; for f in &parts { r = f(); } r })
    }
}
impl Multicast for dyn Fn() {
    fn build(parts: Vec<Rc<Self>>) -> Rc<Self> { Rc::new(move || for f in &parts { f() }) }
}
impl Multicast for dyn Fn(bool) {
    fn build(parts: Vec<Rc<Self>>) -> Rc<Self> { Rc::new(move |b: bool| for f in &parts { f(b) }) }
}

/// `InvokeRepeating("name", delay, rate)`: an engine delayed call (engine/messages.rs) running `f` (the named
/// method) after `delay`, then every `rate` scaled seconds.
pub fn invoke_repeating(owner: &scene::Base, name: &'static str, delay: f32, rate: f32, f: Rc<dyn Fn()>) {
    crate::engine::messages::invoke_repeating_fn(owner, name, delay, rate, f);
}
/// `CancelInvoke("name")`.
pub fn cancel_invoke(owner: &scene::Base, name: &'static str) {
    crate::engine::messages::cancel_invoke(owner, Some(name));
}
/// `audio.volume = v` (Unity clamps the volume to 0..1).
pub fn set_volume(a: &Gc<crate::engine::audio::AudioSource>, v: f32) { a.m().volume = v.clamp(0.0, 1.0); }
/// `Color.gray`.
pub const COLOR_GRAY: Vec4 = Vec4::new(0.5, 0.5, 0.5, 1.0);

/// C# boxing into `object` (iTween.Hash arguments): strings are boxed as `String`, floats as `f32`, ints as `i32`,
/// `Vector3[]` as `Vec<Vec3>`, Vector3 as `Vec3`, enums as their Rust enum.
pub fn obj<V: 'static>(v: V) -> uc::Object { Some(Rc::new(v) as Rc<dyn Any>) }
/// A boxed string key/value for iTween.Hash.
pub fn obj_s(s: &str) -> uc::Object { obj(s.to_string()) }

/// `new WeaponScript.DestroyWeaponDelegate(DestroyWeaponHandler)` of a weapon manager.
pub fn destroy_weapon_handler_delegate<T: WeaponManagerVirtual + ?Sized>(this: &Gc<T>) -> Rc<dyn Fn(Option<Gc<dyn WeaponScriptVirtual>>)> {
    let me = this.clone();
    method_delegate(this.addr(), "DestroyWeaponHandler", move || {
        let f: Rc<dyn Fn(Option<Gc<dyn WeaponScriptVirtual>>)> = Rc::new(move |w: Option<Gc<dyn WeaponScriptVirtual>>| T::destroy_weapon_handler(me.clone(), w));
        f
    })
}
/// `new BossScript.BossDeathDelegate(bossDeathHandler)` of a weapon manager.
pub fn boss_death_handler_delegate<T: WeaponManagerVirtual + ?Sized>(this: &Gc<T>) -> Rc<dyn Fn(bool, BossID, WeaponID, Option<Gc<dyn BodyPartVirtual>>)> {
    let me = this.clone();
    method_delegate(this.addr(), "bossDeathHandler", move || {
        let f: Rc<dyn Fn(bool, BossID, WeaponID, Option<Gc<dyn BodyPartVirtual>>)> =
            Rc::new(move |a: bool, b: BossID, c: WeaponID, d: Option<Gc<dyn BodyPartVirtual>>| T::boss_death_handler(me.clone(), a, b, c, d));
        f
    })
}
/// `new WeaponInfo.UpdatedWeaponLevelDelegate(UpdatedWeaponLevelHandler)` of a weapon manager.
pub fn updated_weapon_level_handler_delegate<T: WeaponManagerVirtual + ?Sized>(this: &Gc<T>) -> Rc<dyn Fn(WeaponLevel)> {
    let me = this.clone();
    method_delegate(this.addr(), "UpdatedWeaponLevelHandler", move || {
        let f: Rc<dyn Fn(WeaponLevel)> = Rc::new(move |l: WeaponLevel| WeaponManager::updated_weapon_level_handler(&me, l));
        f
    })
}

// ================================================================ WeaponScript base bodies

fn ws_go<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>) -> Gc<GameObject> { this.weapon_script().base.game_object() }
/// `theTransform` where the C# dereferences it.
pub fn the_transform<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>) -> Gc<Transform> {
    this.weapon_script().the_transform.clone().expect("NullReferenceException: theTransform")
}
/// `weaponLevelInInt` (auto-property) as an array index.
pub fn lvl<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>) -> usize { this.weapon_script().bk_weapon_level_in_int as usize }

// protected virtual void Awake()
pub fn ws_awake<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    let t = this.weapon_script().base.transform();
    this.m().weapon_script_mut().the_transform = Some(t);
}

// protected virtual void Start()
pub fn ws_start<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    let w = this.weapon_script().wound_id;
    if no_blood() && (w == WoundID::Cut || w == WoundID::Bruise || w == WoundID::Swollen || w == WoundID::Burn) {
        this.m().weapon_script_mut().wound_id = WoundID::None;
    }
    coroutine::start_coroutine_named(&this.weapon_script().base, "AutoDestoryGameObject", WeaponScript::auto_destory_game_object(this.clone()));
    play_sounds(&this.weapon_script().creation_sounds, this.weapon_script().base.transform().position());
    if ps().get_current_stage_id() == StageID::Spaceship {
        this.m().weapon_script_mut().explosion_upward_mult = 0.0;
    }
}

// public virtual void InitWeaponScript(GameObject iTouchedGO, Vector3 iWeaponPosition, WeaponLevel iWeaponLevel)
pub fn ws_init_weapon_script<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>, _i_touched_go: Option<Gc<GameObject>>, i_weapon_position: Vec3, i_weapon_level: WeaponLevel) {
    T::init_weapon_script_1(this.clone(), i_weapon_position, i_weapon_level as i32);
}

// public virtual void InitWeaponScript(Vector3 iWeaponPosition, int iWeaponLevel)
pub fn ws_init_weapon_script_1<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_weapon_position: Vec3, i_weapon_level: i32) {
    let mut position = i_weapon_position;
    if this.weapon_script().weapon_in_front_of_boss {
        position.z = -0.54;
    } else {
        position.z = -0.48;
    }
    set_pos(&the_transform(this), position);
    this.m().weapon_script_mut().bk_weapon_level_in_int = 0;
    if i_weapon_level == 1 {
        this.m().weapon_script_mut().bk_weapon_level_in_int = 1;
    }
    T::set_alternate_image(this.clone());
}

// protected virtual void OnCollisionEnter(Collision iCollision)
pub fn ws_on_collision_enter<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_collision: &Collision) {
    if !this.weapon_script().has_collided {
        let mut game_object: Option<Gc<GameObject>> = None;
        if i_collision.game_object.tag == tag_body_part() {
            game_object = WeaponScript::get_explosion_prefab_on_boss(this);
            play_sounds(&this.weapon_script().collide_boss_sounds, i_collision.transform().position());
            if this.weapon_script().weapon_id == WeaponID::BB && random::value() > 0.8 {
                WeaponScript::send_boss_damage_1(this, i_collision, false);
                if !BossScript::is_boss_dead(&boss()) {
                    BossScript::set_boss_expression_with_sound_2(&boss(), BossExpression::Laugh, BossSound::ShortLaugh1);
                }
            } else {
                WeaponScript::send_boss_damage(this, i_collision);
            }
        } else if i_collision.game_object.tag == tag_wall() || this.weapon_script().do_wall_explosion_on_others {
            game_object = WeaponScript::get_explosion_prefab_on_wall(this);
            play_sounds_vol(&this.weapon_script().collide_wall_sounds, i_collision.transform().position(), this.weapon_script().sound_volume);
        } else {
            game_object = WeaponScript::get_explosion_prefab_on_wall(this);
            play_sounds_vol(&this.weapon_script().collide_wall_sounds, i_collision.transform().position(), this.weapon_script().sound_volume);
        }
        let ws = this.weapon_script();
        let (f, t, r, u) = (ws.explosion_force, ws.explosion_torque, ws.explosion_radius, ws.explosion_upward_mult);
        let p = the_transform(this).position();
        T::do_explosion_1(this.clone(), game_object, f, t, r, u, p);
        if this.weapon_script().remain_prefabs.len() > 0 {
            let rp = this.weapon_script().remain_prefabs[0].clone();
            T::create_remains(this.clone(), Some(i_collision.game_object.clone()), i_collision.transform().position(), rp);
        }
    }
    this.m().weapon_script_mut().has_collided = true;
}

// protected virtual GameObject CreateRemains(GameObject iCollidedGO, Vector3 iCollidedPos, GameObject iRemainPrefab)
pub fn ws_create_remains<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_collided_go: Option<Gc<GameObject>>, i_collided_pos: Vec3, i_remain_prefab: Option<Gc<GameObject>>) -> Option<Gc<GameObject>> {
    let mut game_object: Option<Gc<GameObject>> = None;
    let mut game_object2: Option<Gc<GameObject>> = None;
    let mut vector = i_collided_pos;
    let mut flag = false;
    if !alive(&i_remain_prefab) {
        return None;
    }
    if alive(&i_collided_go) {
        let cg = i_collided_go.clone().unwrap();
        let component = weapon_script(&cg);
        let component2 = body_part(&cg);
        let component3 = get_dyn(&cg, StageObjectScript::dyn_from_slot);
        if component2.is_some() {
            vector.z = -0.512;
            flag = true;
        } else if component3.is_some() && component3.as_ref().unwrap().stage_object_script().can_have_remains {
            flag = true;
        } else if component.is_some() && component.as_ref().unwrap().weapon_script().can_have_remains {
            flag = true;
        }
        if flag && !alive(&game_object2) {
            game_object = ps().instantiate_managed_go(i_remain_prefab.clone(), vector, Quat::IDENTITY);
            game_object2 = i_collided_go.clone();
        }
    } else {
        vector.z = 1.0;
        let array = overlap_sphere(vector, 0.01);
        for c in array.iter() {
            let game_object3 = c.game_object();
            if game_object3.layer == 16 {
                game_object2 = Some(game_object3);
                game_object = ps().instantiate_managed_go(i_remain_prefab.clone(), vector, Quat::IDENTITY);
                break;
            }
        }
    }
    if alive(&game_object) && alive(&game_object2) {
        set_parent(&game_object.as_ref().unwrap().transform, Some(&game_object2.as_ref().unwrap().transform));
    }
    game_object
}

// public virtual void DoExplosion(Vector3 iPosition)
pub fn ws_do_explosion<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_position: Vec3) {
    let mut game_object = WeaponScript::get_explosion_prefab_on_wall(this);
    if !alive(&game_object) {
        game_object = this.weapon_script().destroy_ps_prefab.clone();
    }
    if !alive(&game_object) {
        game_object = WeaponScript::get_explosion_prefab_on_boss(this);
    }
    let ws = this.weapon_script();
    let (f, t, r, u) = (ws.explosion_force, ws.explosion_torque, ws.explosion_radius, ws.explosion_upward_mult);
    T::do_explosion_1(this.clone(), game_object, f, t, r, u, i_position);
}

// protected virtual void DoExplosion(GameObject iExplosionPrefab, float iForce, float iTorque, float iRadius, float iUpwardMult, Vector3 iPosition)
pub fn ws_do_explosion_1<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_explosion_prefab: Option<Gc<GameObject>>, i_force: f32, i_torque: f32, i_radius: f32, i_upward_mult: f32, i_position: Vec3) {
    let mut i_explosion_prefab = i_explosion_prefab;
    if no_blood() && alive(&i_explosion_prefab) {
        let text = i_explosion_prefab.as_ref().unwrap().name.clone();
        if text.to_lowercase().contains("blood") {
            let w = &this.weapon_script().explosion_ps_on_wall_prefab;
            i_explosion_prefab = if w.len() <= 0 { None } else { w[0].clone() };
        }
    }
    let mut i_position2 = i_position;
    if this.weapon_script().explosion_ps_in_front_of_boss {
        i_position2.z = -0.7;
    }
    if alive(&i_explosion_prefab) {
        ps().instantiate_managed_go(i_explosion_prefab, i_position2, Quat::IDENTITY);
    }
    play_sounds_vol(&this.weapon_script().explosion_sounds, i_position, this.weapon_script().sound_volume);
    WeaponScript::add_force_and_torque(this, i_force, i_torque, i_radius, i_upward_mult, i_position);
}

// protected virtual void SendBossDamage(BodyPart iBodyPart)
pub fn ws_send_boss_damage_4<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_body_part: Option<Gc<dyn BodyPartVirtual>>) {
    T::send_boss_damage_5(this.clone(), i_body_part, true);
}

// public virtual void DestroyWeapon()
pub fn ws_destroy_weapon<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    if !this.weapon_script().is_destroied {
        this.m().weapon_script_mut().is_destroied = true;
        let go = ws_go(this);
        scene::destroy(&go);
        if alive(&this.weapon_script().destroy_ps_prefab) {
            ps().instantiate_managed_go(this.weapon_script().destroy_ps_prefab.clone(), go.transform.position(), Quat::IDENTITY);
        }
    }
}

// ================================================================ WeaponManager base bodies

pub fn wm_t<T: WeaponManagerVirtual + ?Sized>(this: &Gc<T>) -> Gc<Transform> {
    this.weapon_manager().the_transform.clone().expect("NullReferenceException: theTransform")
}
/// `theTransform` of a weapon manager where the C# dereferences it.
pub fn wm_transform<T: WeaponManagerVirtual + ?Sized>(this: &Gc<T>) -> Gc<Transform> { wm_t(this) }
/// `GetWeaponLevel()` as an array index.
pub fn wl<T: WeaponManagerVirtual + ?Sized>(this: &Gc<T>) -> usize { WeaponManager::get_weapon_level(this) as usize }

// protected virtual void Awake()
pub fn wm_awake<T: WeaponManagerVirtual + ?Sized>(this: &Gc<T>) {
    let t = this.weapon_manager().base.transform();
    this.m().weapon_manager_mut().the_transform = Some(t);
    if !this.weapon_manager().can_auto_fire {
        this.m().weapon_manager_mut().cool_down_initial_auto_fire = 9999.0;
    }
}

// protected virtual void Start()
pub fn wm_start<T: WeaponManagerVirtual + ?Sized>(this: &Gc<T>) {
    let d = boss_death_handler_delegate(this);
    BossScript::set_boss_death_delegate(del_combine(BossScript::boss_death_delegate(), Some(d)));
}

// protected virtual void Update()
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

// public virtual void InitWeaponManager(WeaponID iWeaponID)
pub fn wm_init_weapon_manager<T: WeaponManagerVirtual + ?Sized>(this: &Gc<T>, i_weapon_id: WeaponID) {
    this.m().weapon_manager_mut().weapon_id = i_weapon_id;
    let weapon_info = gm().get_weapon_info(i_weapon_id);
    if weapon_info.is_none() {
        match i_weapon_id {
            WeaponID::FruitNinja => return,
            WeaponID::None | WeaponID::StageWeapon => {}
            _ => {
                log_error("Can't find Weapon info for weapon Manager");
                return;
            }
        }
    }
    if let Some(wi) = &weapon_info {
        let d = updated_weapon_level_handler_delegate(this);
        let cur = wi.updated_weapon_level_delegate.clone();
        wi.m().updated_weapon_level_delegate = del_combine(cur, Some(d));
    }
    // PORT: `weaponInfo.weaponLevel` throws NullReferenceException when weaponInfo is null (WeaponID.None /
    // StageWeapon), as in the C#.
    let level = weapon_info.as_ref().expect("NullReferenceException: weaponInfo").weapon_level();
    this.m().weapon_manager_mut().weapon_level = level;
    if this.weapon_manager().weapon_level == WeaponLevel::Locked {
        this.m().weapon_manager_mut().weapon_level = WeaponLevel::Unlocked;
    }
    set_pos(&wm_t(this), pos_off_screen());
}

// public virtual void WeaponManagerAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
pub fn wm_weapon_manager_action<T: WeaponManagerVirtual + ?Sized>(this: &Gc<T>, i_touched_go: Option<Gc<GameObject>>, i_began_pos: Vec3, i_ended_pos: Vec3, i_touch_type: TouchType) {
    let sqr_magnitude = (i_ended_pos - i_began_pos).length_squared();
    if i_touch_type == TouchType::OnBegan {
        let s = this.m().weapon_manager_mut();
        s.initial_auto_fire_timer = s.cool_down_initial_auto_fire;
        s.is_auto_firing = false;
        s.swipe_timer = 1.0;
    } else {
        if this.weapon_manager().cool_down_timer > 0.0 {
            return;
        }
        let mut flag = false;
        match i_touch_type {
            TouchType::OnMoved => {
                if this.weapon_manager().initial_auto_fire_timer < 0.0 && this.weapon_manager().can_auto_fire {
                    flag = true;
                    let v = this.weapon_manager().cool_down_auto_fire[wl(this)];
                    let s = this.m().weapon_manager_mut();
                    s.is_auto_firing = true;
                    s.cool_down_timer = v;
                }
            }
            TouchType::OnEnded => {
                if this.weapon_manager().swipe_timer > 0.0 {
                    if sqr_magnitude > 400.0 {
                        flag = true;
                        let v = this.weapon_manager().cool_down_click[wl(this)];
                        this.m().weapon_manager_mut().cool_down_timer = v;
                    } else if this.weapon_manager().cool_down_timer <= 0.0 && !this.weapon_manager().is_auto_firing {
                        flag = true;
                        let v = this.weapon_manager().cool_down_click[wl(this)];
                        this.m().weapon_manager_mut().cool_down_timer = v;
                    }
                }
            }
            _ => {}
        }
        if flag {
            let mut num = sqr_magnitude / (1.0 - this.weapon_manager().swipe_timer).powf(2.0);
            num /= 30.0;
            let launch_force = this.weapon_manager().launch_force;
            let mut i_launch_force = launch_force;
            if this.weapon_manager().tap_to_auto_aim {
                i_launch_force = launch_force;
            } else if num < 0.1 {
                i_launch_force = launch_force * 0.1;
            } else if num < 1.0 {
                i_launch_force = launch_force * num;
            }
            T::create_weapon(this.clone(), i_touched_go, i_began_pos, i_ended_pos, i_launch_force, i_touch_type);
        }
    }
}

// protected virtual WeaponScript CreateWeapon(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float iLaunchForce, TouchType iTouchType)
pub fn wm_create_weapon<T: WeaponManagerVirtual + ?Sized>(this: &Gc<T>, i_touched_go: Option<Gc<GameObject>>, i_began_pos: Vec3, i_ended_pos: Vec3, i_launch_force: f32, _i_touch_type: TouchType) -> Option<Gc<dyn WeaponScriptVirtual>> {
    let mut weapon_script: Option<Gc<dyn WeaponScriptVirtual>> = None;
    let num = wl(this);
    let mut flag = false;
    let wm = this.weapon_manager();
    if wm.current_weapon_count < wm.maximum_count[num] || wm.maximum_count[num] < 0 || !wm.max_count_prevents_creation {
        flag = true;
    }
    let prefab = wm.weapon_prefab.clone();
    if flag && wm.maximum_count[num] > 0 && wm.current_weapon_count >= wm.maximum_count[num] && !wm.max_count_prevents_creation
        && self::weapon_script(prefab.as_ref().expect("NullReferenceException: weaponPrefab")).is_some()
    {
        let dt = weapon_script_x(prefab.as_ref().unwrap()).weapon_script().destroy_time;
        WeaponManagerHandler::remove_weapon_go(this.weapon_manager().weapon_id, dt);
    }
    if flag {
        let game_object = if !this.weapon_manager().register_weapon {
            instantiate_plain(&prefab)
        } else {
            WeaponManagerHandler::instantiate_weapon_1(prefab.clone())
        };
        if alive(&game_object) {
            weapon_script = self::weapon_script(game_object.as_ref().unwrap());
            let ws2 = weapon_script.clone().expect("NullReferenceException: WeaponScript");
            let d = destroy_weapon_handler_delegate(this);
            let cur = ws2.weapon_script().destroy_weapon_delegate.clone();
            ws2.m().weapon_script_mut().destroy_weapon_delegate = del_combine(cur, Some(d));
            this.m().weapon_manager_mut().current_weapon_count += 1;
            let level = this.weapon_manager().weapon_level;
            ws2.clone().init_weapon_script(i_touched_go, i_ended_pos, level);
            let tap = this.weapon_manager().tap_to_auto_aim;
            T::launch_weapon(this.clone(), weapon_script.clone(), i_ended_pos - i_began_pos, i_launch_force, tap);
        }
    }
    weapon_script
}

// protected virtual void LaunchWeapon(WeaponScript iWeaponScript, Vector3 iLaunchVector, float iLaunchForce, bool iTapToAutoAim)
pub fn wm_launch_weapon<T: WeaponManagerVirtual + ?Sized>(this: &Gc<T>, i_weapon_script: Option<Gc<dyn WeaponScriptVirtual>>, i_launch_vector: Vec3, i_launch_force: f32, i_tap_to_auto_aim: bool) {
    let ws = i_weapon_script.expect("NullReferenceException: iWeaponScript");
    let ws_go = ws.weapon_script().base.game_object();
    let mut forward = Vec3::ZERO;
    if i_launch_vector.length_squared() > 0.001 {
        forward = i_launch_vector;
    } else if i_tap_to_auto_aim {
        let b = ps().get_boss();
        if !alive_boss(&b) {
            return;
        }
        let b = b.unwrap();
        let body = boss_body_go(&b).transform.position();
        let vector = (boss_head_go(&b).transform.position() - body) * random::value() + body;
        let position = ws_go.transform.position();
        forward = vector - position;
    } else if i_launch_vector.length_squared() < 0.001 {
        let num = -0.3f32;
        let num2 = 0.3f32;
        let x = (num - num2) * random::value() + num2;
        forward = Vec3::new(x, 1.0, 0.0);
        let component = draggable(&ws_go);
        if let Some(c) = component {
            c.m().is_draggable = false;
            coroutine::start_coroutine(&this.weapon_manager().base, WeaponManager::wait_and_enable_dragger(this.clone(), Some(c)));
        }
    }
    rbx(&ws_go).add_force(normalized(forward) * i_launch_force, ForceMode::Acceleration);
    let rotation = zero_xy(look_rotation(forward, Vec3::new(0.0, 0.0, -1.0)));
    set_rot(&ws_go.transform, rotation);
}

// public virtual void DeselectWeaponManager()
pub fn wm_deselect_weapon_manager<T: WeaponManagerVirtual + ?Sized>(this: &Gc<T>) {
    coroutine::stop_coroutine_named(&this.weapon_manager().base, "DestroyManagerSoon");
    start_destroy_manager_soon(this);
}
/// `StartCoroutine("DestroyManagerSoon")`: the virtual IEnumerator of the most derived class, by name.
pub fn start_destroy_manager_soon<T: WeaponManagerVirtual + ?Sized>(this: &Gc<T>) {
    let ie = T::destroy_manager_soon(this.clone());
    if let Some(f) = ie.take() {
        coroutine::start_coroutine_named_boxed(&this.weapon_manager().base, "DestroyManagerSoon", f);
    }
}

// protected virtual IEnumerator DestroyManagerSoon()
pub fn wm_destroy_manager_soon<T: WeaponManagerVirtual + ?Sized>(this: &Gc<T>) -> uc::IEnumerator {
    let this = this.clone();
    uc::IEnumerator::new(async move { wm_destroy_manager_soon_body(&this).await })
}
/// The body of WeaponManager.DestroyManagerSoon (also run by `yield return base.DestroyManagerSoon()`).
pub async fn wm_destroy_manager_soon_body<T: WeaponManagerVirtual + ?Sized>(this: &Gc<T>) {
    coroutine::wait_seconds(this.weapon_manager().default_weapon_manager_destroy_time).await;
    if !this.weapon_manager().base.game_object().destroyed {
        T::check_and_destroy_weapon_manager(this.clone());
    }
}

// protected virtual void CheckAndDestroyWeaponManager()
pub fn wm_check_and_destroy_weapon_manager<T: WeaponManagerVirtual + ?Sized>(this: &Gc<T>) {
    if this.weapon_manager().current_weapon_count > 0 || ps().get_current_weapon_id() == this.weapon_manager().weapon_id {
        return;
    }
    // try { ... } catch { Debug.LogWarning("Caught strange weapon manager error"); }
    if !this.weapon_manager().base.is_destroyed() && !this.weapon_manager().base.game_object().destroyed {
        scene::destroy(&this.weapon_manager().base.game_object());
    }
}

// public virtual void ReselectWeaponManager()
pub fn wm_reselect_weapon_manager<T: WeaponManagerVirtual + ?Sized>(this: &Gc<T>) {
    print(&format!("Reselected : {:?}", this.weapon_manager().weapon_id));
}

// protected virtual void DestroyWeaponHandler(WeaponScript iWeaponScript)
pub fn wm_destroy_weapon_handler<T: WeaponManagerVirtual + ?Sized>(this: &Gc<T>, i_weapon_script: Option<Gc<dyn WeaponScriptVirtual>>) {
    let ws = i_weapon_script.expect("NullReferenceException: iWeaponScript");
    let d = destroy_weapon_handler_delegate(this);
    let cur = ws.weapon_script().destroy_weapon_delegate.clone();
    ws.m().weapon_script_mut().destroy_weapon_delegate = del_remove(cur, Some(d));
    this.m().weapon_manager_mut().current_weapon_count -= 1;
    T::check_and_destroy_weapon_manager(this.clone());
}

// ================================================================ GunWeaponManager base bodies

fn gwm<T: GunWeaponManagerVirtual + ?Sized>(this: &Gc<T>) -> &mut GunWeaponManager { this.m().gun_weapon_manager_mut() }

// protected override void Awake()
pub fn gwm_awake<T: GunWeaponManagerVirtual + ?Sized>(this: &Gc<T>) {
    wm_awake(this);
    if alive(&this.gun_weapon_manager().pump) {
        let p = this.gun_weapon_manager().pump.clone().unwrap();
        gwm(this).pump_t = Some(p.transform.clone());
        gwm(this).pump_pos = p.transform.local_position;
    }
    gwm(this).weapon_active = false;
}

// protected override void Update()
pub fn gwm_update<T: GunWeaponManagerVirtual + ?Sized>(this: &Gc<T>) {
    T::wait_and_pump(this.clone());
    T::execute_kick(this.clone());
    wm_update(this);
    if this.gun_weapon_manager().follow_camera {
        let cam = main_camera().base.transform().position();
        let vector = cam - this.gun_weapon_manager().last_camera_pos;
        gwm(this).last_camera_pos = cam;
        let t = this.weapon_manager().base.transform();
        let p = t.position();
        set_pos(&t, p + vector);
    }
}

// public override void InitWeaponManager(WeaponID iWeaponID)
pub fn gwm_init_weapon_manager<T: GunWeaponManagerVirtual + ?Sized>(this: &Gc<T>, i_weapon_id: WeaponID) {
    wm_init_weapon_manager(this, i_weapon_id);
    let a = this.gun_weapon_manager().ammo_count[wl(this)];
    gwm(this).ammo_remain = a;
}

// protected virtual void ReloadGun() of GunWeaponManager
pub fn gwm_reload_gun<T: GunWeaponManagerVirtual + ?Sized>(this: &Gc<T>) {
    gwm(this).just_reloaded = true;
    let a = this.gun_weapon_manager().ammo_count[wl(this)];
    gwm(this).ammo_remain = a;
    let r = this.gun_weapon_manager().reload_time[wl(this)];
    this.m().weapon_manager_mut().cool_down_timer = r;
    if alive(&this.gun_weapon_manager().clip) {
        let r = this.gun_weapon_manager().reload_time[wl(this)];
        coroutine::start_coroutine(&this.weapon_manager().base, GunWeaponManager::execute_reload_animation(this.clone(), r));
    } else {
        let r = this.gun_weapon_manager().reload_time[wl(this)];
        coroutine::start_coroutine(&this.weapon_manager().base, GunWeaponManager::wait_and_play_reload_sound(this.clone(), r / 2.0));
    }
}

// protected virtual void DoPump(float ipumpDelay) of GunWeaponManager
pub fn gwm_do_pump<T: GunWeaponManagerVirtual + ?Sized>(this: &Gc<T>, ipump_delay: f32) {
    if alive(&this.gun_weapon_manager().pump) {
        let pump_t = this.gun_weapon_manager().pump_t.clone().expect("NullReferenceException: pumpT");
        if this.gun_weapon_manager().pump_start > 0.0 {
            pump_t.m().local_position = this.gun_weapon_manager().pump_origin;
        }
        let g = gwm(this);
        g.pump_start = time::time();
        g.pump_dir = Vec3::new(0.0, 1.0, 0.0) * (0.0 - g.pump_dist);
        g.pump_origin = pump_t.local_position;
        g.this_pump_delay = ipump_delay;
    }
}

/// `WeaponTrigger.transform.Rotate(0f, 0f, z)`.
fn rotate_trigger<T: GunWeaponManagerVirtual + ?Sized>(this: &Gc<T>, z: f32) {
    let t = this.gun_weapon_manager().weapon_trigger.clone().unwrap().transform.clone();
    rotate(&t, Vec3::new(0.0, 0.0, z));
}

// public override void WeaponManagerAction(...) of GunWeaponManager. `bullets_per_shot`: Some(n) = AA12's
// version (CreateWeapon n times, return on the first null), None = GunWeaponManager's (once).
pub fn gwm_weapon_manager_action_n<T: GunWeaponManagerVirtual + ?Sized>(this: &Gc<T>, i_touched_go: Option<Gc<GameObject>>, i_began_pos: Vec3, i_ended_pos: Vec3, i_touch_type: TouchType, bullets_per_shot: Option<i32>) {
    let num = this.weapon_manager().cool_down_click[wl(this)];
    let num2 = this.weapon_manager().cool_down_auto_fire[wl(this)];
    let mut flag = false;
    gwm(this).just_reloaded = false;
    if !alive_boss(&this.gun_weapon_manager().boss) {
        gwm(this).boss = ps().get_boss();
    }
    let tt = wm_t(this);
    match i_touch_type {
        TouchType::OnBegan => {
            gwm(this).weapon_active = true;
            let mut vector = Vec3::ZERO;
            let b = this.gun_weapon_manager().boss.clone();
            if alive_boss(&b) {
                vector = normalized(boss_head_go(b.as_ref().unwrap()).transform.position() - i_began_pos);
            }
            let mut position = i_began_pos + vector * 0.3;
            if this.gun_weapon_manager().is_gun_in_front_of_boss {
                position.z = -0.54;
            } else {
                position.z = -0.48;
            }
            set_pos(&tt, position);
            if alive_boss(&b) {
                let head = boss_head_go(b.as_ref().unwrap()).transform.position();
                T::rotate_launcher(this.clone(), tt.local_position - head);
                gwm(this).flip_scale = 1.0;
                if head.x < tt.position().x {
                    gwm(this).flip_scale = -1.0;
                }
                let local_scale = tt.local_scale;
                tt.m().local_scale = Vec3::new(this.gun_weapon_manager().flip_scale * local_scale.x.abs(), local_scale.y, local_scale.z);
            }
            let v = this.weapon_manager().cool_down_initial_auto_fire;
            this.m().weapon_manager_mut().initial_auto_fire_timer = v;
        }
        TouchType::OnMoved => {
            let aim_position = i_ended_pos - tt.position();
            T::rotate_launcher(this.clone(), aim_position);
            if this.weapon_manager().initial_auto_fire_timer <= 0.0 && this.weapon_manager().cool_down_timer <= 0.0 {
                flag = true;
                this.m().weapon_manager_mut().cool_down_timer = num2;
            }
        }
        TouchType::OnEnded => {
            if this.gun_weapon_manager().allow_manual_firing && this.weapon_manager().cool_down_timer <= 0.0 {
                flag = true;
                this.m().weapon_manager_mut().cool_down_timer = num;
            }
        }
    }
    if this.gun_weapon_manager().ammo_remain <= 0 {
        T::reload_gun(this.clone());
        flag = false;
        if alive(&this.gun_weapon_manager().weapon_trigger) && this.gun_weapon_manager().trigger_rotated {
            let z = this.gun_weapon_manager().flip_scale * this.gun_weapon_manager().trigger_rotation.abs();
            rotate_trigger(this, z);
            gwm(this).trigger_rotated = false;
        }
    }
    if flag {
        gwm(this).ammo_remain -= 1;
        if alive(&this.gun_weapon_manager().weapon_trigger) && !this.gun_weapon_manager().trigger_rotated {
            let z = (0.0 - this.gun_weapon_manager().flip_scale) * this.gun_weapon_manager().trigger_rotation.abs();
            rotate_trigger(this, z);
            gwm(this).trigger_rotated = true;
        }
        let lf = this.weapon_manager().launch_force;
        match bullets_per_shot {
            None => {
                let weapon_script = T::create_weapon(this.clone(), i_touched_go.clone(), tt.position(), i_ended_pos, lf, i_touch_type);
                if !alive_ws(&weapon_script) {
                    return;
                }
            }
            Some(num3) => {
                for _i in 0..num3 {
                    let weapon_script = T::create_weapon(this.clone(), i_touched_go.clone(), tt.position(), i_ended_pos, lf, i_touch_type);
                    if !alive_ws(&weapon_script) {
                        return;
                    }
                }
            }
        }
        if this.gun_weapon_manager().pump_delay.len() > 0 {
            let d = this.gun_weapon_manager().pump_delay[wl(this)];
            T::do_pump(this.clone(), d);
        }
        if this.gun_weapon_manager().kick_dist.len() > 0 && this.gun_weapon_manager().kick_time.len() > 0 {
            T::do_kick(this.clone(), i_ended_pos - tt.position());
        }
        if alive(&this.gun_weapon_manager().bullet_shell_prefab) && alive_t(&this.gun_weapon_manager().bullet_shell_pop_transform) {
            let p = this.gun_weapon_manager().bullet_shell_pop_transform.clone().unwrap().position();
            GunWeaponManager::pop_bullet_shell(this, p);
        }
    }
    if i_touch_type == TouchType::OnEnded {
        set_pos(&tt, pos_off_screen());
        if alive(&this.gun_weapon_manager().weapon_trigger) && this.gun_weapon_manager().trigger_rotated {
            let z = this.gun_weapon_manager().flip_scale * this.gun_weapon_manager().trigger_rotation.abs();
            rotate_trigger(this, z);
            gwm(this).trigger_rotated = false;
        }
        gwm(this).weapon_active = false;
    }
}
// public override void WeaponManagerAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
pub fn gwm_weapon_manager_action<T: GunWeaponManagerVirtual + ?Sized>(this: &Gc<T>, i_touched_go: Option<Gc<GameObject>>, i_began_pos: Vec3, i_ended_pos: Vec3, i_touch_type: TouchType) {
    gwm_weapon_manager_action_n(this, i_touched_go, i_began_pos, i_ended_pos, i_touch_type, None);
}

// protected override WeaponScript CreateWeapon(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float iLaunchForce, TouchType iTouchType)
pub fn gwm_create_weapon<T: GunWeaponManagerVirtual + ?Sized>(this: &Gc<T>, i_touched_go: Option<Gc<GameObject>>, i_began_pos: Vec3, i_ended_pos: Vec3, i_launch_force: f32, _i_touch_type: TouchType) -> Option<Gc<dyn WeaponScriptVirtual>> {
    let mut weapon_script: Option<Gc<dyn WeaponScriptVirtual>> = None;
    let num = wl(this);
    let game_object = WeaponManagerHandler::instantiate_weapon_1(this.weapon_manager().weapon_prefab.clone());
    if alive(&game_object) {
        weapon_script = self::weapon_script(game_object.as_ref().unwrap());
        let ws = weapon_script.clone().expect("NullReferenceException: WeaponScript");
        let muzzle = this.gun_weapon_manager().muzzle_transform.clone().expect("NullReferenceException: muzzleTransform");
        ws.clone().init_weapon_script(i_touched_go, muzzle.position(), WeaponLevel::from_i32(WeaponManager::get_weapon_level(this)));
        let mut vector = i_began_pos - i_ended_pos;
        vector.z = 0.0;
        let tap = this.weapon_manager().tap_to_auto_aim;
        let acc = this.gun_weapon_manager().accuracy_angle[num];
        if acc == 0.0 {
            T::launch_weapon(this.clone(), weapon_script.clone(), vector, i_launch_force, tap);
        } else {
            let z = random::range_f32((0.0 - acc) * 0.5, acc * 0.5);
            vector = euler(0.0, 0.0, z) * vector;
            T::launch_weapon(this.clone(), weapon_script.clone(), vector, i_launch_force, tap);
        }
        let game_object2 = this.gun_weapon_manager().shot_ps_on_bullet_creation_prefab[num].clone();
        if alive(&game_object2) {
            let mut position = muzzle.position();
            position.z = -0.7;
            let i_rotation = zero_xy(look_rotation(vector, Vec3::new(0.0, 0.0, 1.0)));
            ps().instantiate_managed_go(game_object2, position, i_rotation);
        }
    }
    weapon_script
}

// protected override void LaunchWeapon(WeaponScript iWeaponScript, Vector3 iLaunchVector, float iLaunchForce, bool iTapToAutoAim)
pub fn gwm_launch_weapon<T: GunWeaponManagerVirtual + ?Sized>(_this: &Gc<T>, i_weapon_script: Option<Gc<dyn WeaponScriptVirtual>>, i_launch_vector: Vec3, i_launch_force: f32, _i_tap_to_auto_aim: bool) {
    let ws = i_weapon_script.expect("NullReferenceException: iWeaponScript");
    let go = ws.weapon_script().base.game_object();
    let zero = i_launch_vector;
    rbx(&go).add_force(normalized(zero) * i_launch_force, ForceMode::Acceleration);
    let rotation = zero_xy(look_rotation(zero, Vec3::new(0.0, 0.0, -1.0)));
    set_rot(&go.transform, rotation);
}

// ================================================================ FPSWeaponManager base bodies

fn fwm<T: FPSWeaponManagerVirtual + ?Sized>(this: &Gc<T>) -> &mut FPSWeaponManager { this.m().fps_weapon_manager_mut() }

// protected override void Start()
pub fn fwm_start<T: FPSWeaponManagerVirtual + ?Sized>(this: &Gc<T>) {
    wm_start(this);
    let p = FPSWeaponManager::get_initial_position(this);
    set_pos(&this.weapon_manager().base.transform(), p);
    fwm(this).fpscamera = ps().fps_camera.clone();
    let cam = this.fps_weapon_manager().fpscamera.clone().expect("NullReferenceException: FPSCamera");
    set_enabled(&cam, true);
    fwm(this).maincamera = ps().main_camera.clone();
}

/// `transform.rotation.eulerAngles.z` folded to 0..180 as the C# does it.
fn fold_z(t: &Gc<Transform>) -> f32 {
    let z = euler_of(t).z;
    if !(z <= 180.0) { 360.0 - z } else { z }
}

// public override void WeaponManagerAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
pub fn fwm_weapon_manager_action<T: FPSWeaponManagerVirtual + ?Sized>(this: &Gc<T>, i_touched_go: Option<Gc<GameObject>>, i_began_pos: Vec3, i_ended_pos: Vec3, i_touch_type: TouchType) {
    wm_weapon_manager_action(this, i_touched_go, i_began_pos, i_ended_pos, i_touch_type);
    let mut i_ended_pos = i_ended_pos;
    let mc = this.fps_weapon_manager().maincamera.clone().expect("NullReferenceException: maincamera");
    i_ended_pos -= mc.base.transform().position();
    let t = this.weapon_manager().base.transform();
    let go = this.weapon_manager().base.game_object();
    let movement = this.fps_weapon_manager().movement;
    let rts = this.fps_weapon_manager().rotate_to_speed;
    let mts = this.fps_weapon_manager().move_to_speed;
    if movement == FPSWeaponMovementType::rotateFromCenter {
        let forward = i_ended_pos - t.position();
        let quaternion = zero_xy_raw(look_rotation(forward, Vec3::new(0.0, 0.0, -1.0)));
        GHTool::rotate_to(Some(go.clone()), euler_angles(quaternion), rts);
    } else if movement == FPSWeaponMovementType::slideAcrossScreen {
        let num = i_ended_pos.x * -1.0;
        let mut position = t.position();
        position.x = num;
        let y = FPSWeaponManager::get_initial_position(this).y + num * num * 0.002 * fold_z(&t);
        position.y = y;
        GHTool::move_to(Some(go.clone()), position, mts);
        let forward2 = i_ended_pos - t.position();
        let quaternion2 = zero_xy_raw(look_rotation(forward2, Vec3::new(0.0, 0.0, -1.0)));
        GHTool::rotate_to(Some(go.clone()), euler_angles(quaternion2), rts);
    } else if movement == FPSWeaponMovementType::slideAcrossScreenInverted {
        let num2 = i_ended_pos.x * 0.6;
        let mut position2 = t.position();
        position2.x = num2;
        let y2 = FPSWeaponManager::get_initial_position(this).y + num2 * num2 * 0.002 * fold_z(&t);
        position2.y = y2;
        GHTool::move_to(Some(go.clone()), position2, mts);
        let forward3 = i_ended_pos - t.position();
        let quaternion3 = zero_xy_raw(look_rotation(forward3, Vec3::new(0.0, 0.0, -1.0)));
        GHTool::rotate_to(Some(go.clone()), euler_angles(quaternion3), rts);
    }
}

// protected override WeaponScript CreateWeapon(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float iLaunchForce, TouchType iTouchType)
pub fn fwm_create_weapon<T: FPSWeaponManagerVirtual + ?Sized>(this: &Gc<T>, i_touched_go: Option<Gc<GameObject>>, _i_began_pos: Vec3, i_ended_pos: Vec3, i_launch_force: f32, i_touch_type: TouchType) -> Option<Gc<dyn WeaponScriptVirtual>> {
    let mut weapon_script: Option<Gc<dyn WeaponScriptVirtual>> = None;
    let num = wl(this);
    let mut flag = false;
    let wm = this.weapon_manager();
    if wm.current_weapon_count < wm.maximum_count[num] || !wm.max_count_prevents_creation {
        flag = true;
    }
    if flag && alive(&i_touched_go) && i_touch_type == TouchType::OnMoved {
        flag = false;
    }
    let prefab = this.weapon_manager().weapon_prefab.clone();
    let wm = this.weapon_manager();
    if flag && wm.current_weapon_count >= wm.maximum_count[num] && !wm.max_count_prevents_creation
        && self::weapon_script(prefab.as_ref().expect("NullReferenceException: weaponPrefab")).is_some()
    {
        let dt = weapon_script_x(prefab.as_ref().unwrap()).weapon_script().destroy_time;
        WeaponManagerHandler::remove_weapon_go(wm.weapon_id, dt);
        this.m().weapon_manager_mut().current_weapon_count -= 1;
    }
    if flag {
        let game_object = WeaponManagerHandler::instantiate_weapon_1(prefab.clone());
        if alive(&game_object) {
            weapon_script = self::weapon_script(game_object.as_ref().unwrap());
            let ws2 = weapon_script.clone().expect("NullReferenceException: WeaponScript");
            let d = destroy_weapon_handler_delegate(this);
            let cur = ws2.weapon_script().destroy_weapon_delegate.clone();
            ws2.m().weapon_script_mut().destroy_weapon_delegate = del_combine(cur, Some(d));
            this.m().weapon_manager_mut().current_weapon_count += 1;
            ws2.clone().init_weapon_script(i_touched_go, i_ended_pos, WeaponLevel::from_i32(WeaponManager::get_weapon_level(this)));
            let tap = this.weapon_manager().tap_to_auto_aim;
            T::launch_weapon(this.clone(), weapon_script.clone(), i_ended_pos, i_launch_force, tap);
        }
        let game_object2 = this.fps_weapon_manager().shot_ps_on_bullet_creation_prefab[wl(this)].clone();
        if alive(&game_object2) {
            let muzzle = this.fps_weapon_manager().muzzle_transform.clone().expect("NullReferenceException: muzzleTransform");
            let mut position = muzzle.position();
            position.z = -0.7;
            let i_rotation = if this.fps_weapon_manager().movement != FPSWeaponMovementType::slideAcrossScreenInverted {
                look_rotation(muzzle.position(), Vec3::new(0.0, 0.0, 1.0))
            } else {
                muzzle.rotation()
            };
            let i_rotation = zero_xy(i_rotation);
            ps().instantiate_managed_go(game_object2, position, i_rotation);
        }
    }
    weapon_script
}

// protected override void LaunchWeapon(WeaponScript iWeaponScript, Vector3 iLaunchVector, float iLaunchForce, bool iTapToAutoAim)
pub fn fwm_launch_weapon<T: FPSWeaponManagerVirtual + ?Sized>(this: &Gc<T>, i_weapon_script: Option<Gc<dyn WeaponScriptVirtual>>, i_launch_vector: Vec3, _i_launch_force: f32, _i_tap_to_auto_aim: bool) {
    let p = ps();
    let mc = main_camera();
    let sp = mc.world_to_screen_point(i_launch_vector);
    let game_object = p.pick_game_object(crate::engine::Vec2::new(sp.x, sp.y));
    if alive(&game_object) {
        print(&format!("FPS Attack: {}", game_object.as_ref().unwrap().name));
    }
    let ws = i_weapon_script.expect("NullReferenceException: iWeaponScript");
    let ws_go = ws.weapon_script().base.game_object();
    if let Some(f) = get_dyn(&ws_go, FPSWeaponScript::dyn_from_slot) {
        let f2 = get_dyn(&ws_go, FPSWeaponScript::dyn_from_slot).unwrap();
        let _ = f;
        f2.attack_on_object(game_object);
    }
    let muzzle = this.fps_weapon_manager().muzzle_transform.clone();
    let fpscam = this.fps_weapon_manager().fpscamera.clone();
    if muzzle.is_some() && alive_c(&fpscam) {
        let sp2 = fpscam.unwrap().world_to_screen_point(muzzle.unwrap().position());
        set_pos(&ws_go.transform, main_camera().screen_to_world_point(sp2));
    }
}

// public override void ReselectWeaponManager()
pub fn fwm_reselect_weapon_manager<T: FPSWeaponManagerVirtual + ?Sized>(this: &Gc<T>) {
    wm_reselect_weapon_manager(this);
    let cam = this.fps_weapon_manager().fpscamera.clone().expect("NullReferenceException: fpscamera");
    set_enabled(&cam, true);
    let p = FPSWeaponManager::get_initial_position(this);
    set_pos(&wm_t(this), p);
}

// protected override IEnumerator DestroyManagerSoon()
pub fn fwm_destroy_manager_soon<T: FPSWeaponManagerVirtual + ?Sized>(this: &Gc<T>) -> uc::IEnumerator {
    let this = this.clone();
    uc::IEnumerator::new(async move {
        wm_destroy_manager_soon_body(&this).await;
        if ps().get_current_weapon_id() != this.weapon_manager().weapon_id {
            set_pos(&wm_t(&this), pos_off_screen());
        }
    })
}

// protected override void DestroyWeaponHandler(WeaponScript iWeaponScript)
pub fn fwm_destroy_weapon_handler<T: FPSWeaponManagerVirtual + ?Sized>(this: &Gc<T>, i_weapon_script: Option<Gc<dyn WeaponScriptVirtual>>) {
    let ws = i_weapon_script.clone().expect("NullReferenceException: iWeaponScript");
    let d = destroy_weapon_handler_delegate(this);
    let cur = ws.weapon_script().destroy_weapon_delegate.clone();
    ws.m().weapon_script_mut().destroy_weapon_delegate = del_remove(cur, Some(d));
    wm_destroy_weapon_handler(this, i_weapon_script);
}

// ================================================================ SlashWeaponManager base bodies

// protected override void Start() { base.Start(); }
pub fn swm_start<T: SlashWeaponManagerVirtual + ?Sized>(this: &Gc<T>) { wm_start(this); }
// protected override void Update() { base.Update(); }
pub fn swm_update<T: SlashWeaponManagerVirtual + ?Sized>(this: &Gc<T>) { wm_update(this); }

// protected override WeaponScript CreateWeapon(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float iLaunchForce, TouchType iTouchType)
pub fn swm_create_weapon<T: SlashWeaponManagerVirtual + ?Sized>(this: &Gc<T>) -> Option<Gc<dyn WeaponScriptVirtual>> {
    let mut weapon_script: Option<Gc<dyn WeaponScriptVirtual>> = None;
    let i_weapon_level = WeaponManager::get_weapon_level(this);
    let game_object = WeaponManagerHandler::instantiate_weapon_1(this.weapon_manager().weapon_prefab.clone());
    if alive(&game_object) {
        weapon_script = self::weapon_script(game_object.as_ref().unwrap());
    }
    if alive_ws(&weapon_script) {
        weapon_script.clone().unwrap().init_weapon_script_1(pos_off_screen(), i_weapon_level);
    }
    weapon_script
}

// ================================================================ MeleeWeaponScript base bodies

fn mws<T: MeleeWeaponScriptVirtual + ?Sized>(this: &Gc<T>) -> &mut MeleeWeaponScript { this.m().melee_weapon_script_mut() }

// protected override void Start()
pub fn melee_start<T: MeleeWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    ws_start(this);
    if alive(&this.melee_weapon_script().dragger) {
        let d = this.melee_weapon_script().dragger.clone().unwrap();
        mws(this).drag_script = d.get_component::<DraggableObject>();
    } else {
        log_error(&format!("{:?} HAS NO DRAGGER!", this.weapon_script().weapon_id));
    }
    mws(this).minimum_ypos = ps().get_stage_floor_y() - 2.0;
}

// protected override void Update()
pub fn melee_update<T: MeleeWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    // base.Update() (WeaponScript.Update is empty)
    let wc = this.melee_weapon_script().wall_collider.clone();
    let ds = this.melee_weapon_script().drag_script.clone();
    if alive_c(&wc) && alive_c(&ds) {
        wc.unwrap().set_enabled(!ds.unwrap().is_being_dragged);
    }
    let tt = the_transform(this);
    if tt.position().y < this.melee_weapon_script().minimum_ypos && this.weapon_script().weapon_id != WeaponID::ThorsHammer {
        let stage = ps().get_current_stage().expect("NullReferenceException: GetCurrentStage()");
        let mut position = stage.stage_script().base.transform().position();
        position.z = tt.position().z;
        set_pos(&tt, position);
    }
}

// protected override void OnCollisionEnter(Collision iCollision)
pub fn melee_on_collision_enter<T: MeleeWeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_collision: &Collision) {
    let go = ws_go(this);
    let sqr_magnitude = rbx(&go).velocity.length_squared();
    let mut game_object: Option<Gc<GameObject>> = None;
    let lv = lvl(this);
    if !this.melee_weapon_script().has_collided_boss && i_collision.game_object.tag == tag_body_part() && sqr_magnitude >= this.melee_weapon_script().hit_boss_velocity_square {
        game_object = if !is_rated_r() { this.weapon_script().explosion_ps_on_boss_prefab[lv].clone() } else { this.weapon_script().explosion_psrr_on_boss_prefab[lv].clone() };
        let mut _flag = true;
        let ds = this.melee_weapon_script().drag_script.clone();
        if alive_c(&ds) && !ds.as_ref().unwrap().is_being_dragged {
            _flag = false;
        }
        let dragged = ds.as_ref().expect("NullReferenceException: dragScript").is_being_dragged;
        WeaponScript::send_boss_melee_damage(this, i_collision, dragged);
        mws(this).has_collided_boss = true;
        coroutine::start_coroutine_named(&this.weapon_script().base, "RunHitCoolDownTimer", MeleeWeaponScript::run_hit_cool_down_timer(this.clone()));
        let ws = this.weapon_script();
        let (f, t, r, u) = (ws.explosion_force, ws.explosion_torque, ws.explosion_radius, ws.explosion_upward_mult);
        T::do_explosion_1(this.clone(), game_object, f, t, r, u, the_transform(this).position());
        play_sounds(&this.weapon_script().collide_boss_sounds, go.transform.position());
    } else if sqr_magnitude >= this.melee_weapon_script().hit_wall_velocity_square && i_collision.game_object.tag == tag_wall() {
        game_object = this.weapon_script().explosion_ps_on_wall_prefab[lv].clone();
        let ws = this.weapon_script();
        let (f, t, r, u) = (ws.explosion_force, ws.explosion_torque, ws.explosion_radius, ws.explosion_upward_mult);
        T::do_explosion_1(this.clone(), game_object, f, t, r, u, the_transform(this).position());
    }
    if i_collision.game_object.tag == tag_wall() {
        play_sounds(&this.weapon_script().collide_wall_sounds, go.transform.position());
    }
}

// public override void WeaponAction(...) { base.WeaponAction(...); } (WeaponScript.WeaponAction is empty)
pub fn melee_weapon_action<T: MeleeWeaponScriptVirtual + ?Sized>(_this: &Gc<T>) {}

// ================================================================ SwordActionMeleeWeaponScript base bodies

// protected virtual void OnDragBegin()
pub fn sword_on_drag_begin<T: SwordActionMeleeWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    this.m().sword_action_melee_weapon_script_mut().is_being_dragged = true;
    let go = ws_go(this);
    rbx(&go).m().constraints = 120;
    GHTool::rotate_to(Some(go), Vec3::ZERO, 0.5);
}

// protected virtual void OnDragMoved()
pub fn sword_on_drag_moved<T: SwordActionMeleeWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    if this.sword_action_melee_weapon_script().use_rotation_action {
        let t = this.weapon_script().base.transform();
        let s = this.m().sword_action_melee_weapon_script_mut();
        s.velocity = (s.last_x - t.position().x) / time::delta_time();
        let f = s.velocity;
        if s.velocity > s.max_angle {
            s.velocity = s.max_angle;
        } else if s.velocity < 0.0 - s.max_angle {
            s.velocity = 0.0 - s.max_angle;
        }
        if f.abs() > s.min_velocity_to_flip {
            s.last_x = t.position().x;
            let v = s.velocity;
            rotate_axis(&t, Vec3::new(0.0, 0.0, 1.0), v);
        }
    }
}

// protected virtual void OnDragEnd()
pub fn sword_on_drag_end<T: SwordActionMeleeWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    this.m().sword_action_melee_weapon_script_mut().is_being_dragged = false;
    let r = rbx(&ws_go(this));
    r.m().constraints = 56;
    if !this.sword_action_melee_weapon_script().use_rotation_action {
        add_torque(&r, Vec3::Z * 25.0);
    }
}

// protected override void Update()
pub fn sword_update<T: SwordActionMeleeWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    melee_update(this);
    if !alive(&this.melee_weapon_script().dragger) {
        print("The Dragger is Null");
    }
    if !alive_c(&this.melee_weapon_script().drag_script) {
        print("The DragScript is Null");
    }
    let dragged = this.melee_weapon_script().drag_script.as_ref().expect("NullReferenceException: dragScript").is_being_dragged;
    if this.sword_action_melee_weapon_script().is_being_dragged {
        if dragged {
            T::on_drag_moved(this.clone());
        } else {
            T::on_drag_end(this.clone());
        }
    } else if dragged {
        T::on_drag_begin(this.clone());
    }
}

// ================================================================ PointTowardsBossActionMeleeWeapon base bodies

// protected override void OnDragBegin()
pub fn ptb_on_drag_begin<T: PointTowardsBossActionMeleeWeaponVirtual + ?Sized>(this: &Gc<T>) {
    this.m().sword_action_melee_weapon_script_mut().is_being_dragged = true;
    rbx(&ws_go(this)).m().constraints = 120;
}

// protected override void OnDragMoved()
pub fn ptb_on_drag_moved<T: PointTowardsBossActionMeleeWeaponVirtual + ?Sized>(this: &Gc<T>) { ptb_on_drag_moved_up(this, Vec3::new(0.0, 0.0, -1.0)); }
/// The same body with the LookRotation up vector as a parameter (subclasses that copy it with another up).
pub fn ptb_on_drag_moved_up<T: PointTowardsBossActionMeleeWeaponVirtual + ?Sized>(this: &Gc<T>, up: Vec3) {
    let game_object = boss_head_go(&boss());
    let t = this.weapon_script().base.transform();
    let aim = if !this.point_towards_boss_action_melee_weapon().aim_for_body { game_object.transform.position() } else { game_object.transform.position() - Vec3::new(0.0, 0.4, 0.0) };
    let forward = aim - t.position();
    let rotation = zero_xy(look_rotation(forward, up));
    if !(forward.length_squared() > this.point_towards_boss_action_melee_weapon().min_distance_away_to_rotate) || !this.sword_action_melee_weapon_script().use_rotation_action {
        return;
    }
    set_rot(&t, rotation);
    if !this.point_towards_boss_action_melee_weapon().flip_weapon_action {
        return;
    }
    let s = this.m().point_towards_boss_action_melee_weapon_mut();
    if t.position().x > game_object.transform.position().x {
        if s.on_right && s.flip_cool_down_timer <= 0.0 {
            s.on_right = false;
            let mut local_scale = t.local_scale;
            local_scale.x *= -1.0;
            t.m().local_scale = local_scale;
            s.flip_cool_down_timer = s.flip_cool_down_time;
        }
    } else if !s.on_right && s.flip_cool_down_timer <= 0.0 {
        s.on_right = true;
        let mut local_scale2 = t.local_scale;
        local_scale2.x *= -1.0;
        t.m().local_scale = local_scale2;
        s.flip_cool_down_timer = s.flip_cool_down_time;
    }
}

// protected override void Start()
pub fn ptb_start<T: PointTowardsBossActionMeleeWeaponVirtual + ?Sized>(this: &Gc<T>) {
    melee_start(this);
    let d = this.point_towards_boss_action_melee_weapon().flip_cool_down_time;
    coroutine::start_coroutine(&this.weapon_script().base, PointTowardsBossActionMeleeWeapon::flip_cool_down_timer_enum(this.clone(), d));
}

// ================================================================ FPSWeaponScript base bodies

// public override void InitWeaponScript(GameObject iTouchedGO, Vector3 iWeaponPosition, WeaponLevel iWeaponLevel)
pub fn fps_init_weapon_script<T: FPSWeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_touched_go: Option<Gc<GameObject>>, i_weapon_position: Vec3, i_weapon_level: WeaponLevel) {
    ws_init_weapon_script(this, i_touched_go, i_weapon_position, i_weapon_level);
    let z = this.weapon_script().base.transform().position().z;
    let s = this.m().fps_weapon_script_mut();
    s.target_position = i_weapon_position;
    s.target_position.z = z;
}

// protected override void Start()
pub fn fps_start<T: FPSWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    ws_start(this);
    let ie = T::launch_and_attack(this.clone());
    uc::start_ie(&this.weapon_script().base, ie);
}

// ================================================================ GunWeaponScript base bodies

// protected override void OnCollisionEnter(Collision iCollision)
pub fn gun_on_collision_enter<T: GunWeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_collision: &Collision) {
    ws_on_collision_enter(this, i_collision);
    if !is_in_review() && !below_level_to_have_blood() && this.gun_weapon_script().blood_on_camera && is_rated_r() && i_collision.game_object.tag == tag_body_part() {
        ps().main_camera_script.clone().expect("NullReferenceException: mainCameraScript").add_screen_blood();
    }
    if is_rated_r() && i_collision.game_object.tag == tag_body_part() {
        let current_boss = ps().get_current_boss();
        if is_rated_r() && alive_boss(&current_boss) && !BossScript::is_boss_dead(current_boss.as_ref().unwrap()) && this.gun_weapon_script().bullet_holes && random::value() < this.gun_weapon_script().bullet_chance {
            BossScript::add_bullet_hole(current_boss.as_ref().unwrap(), Some(i_collision.game_object.clone()));
        }
        if !i_collision.game_object.name.contains("head") && random::value() < this.gun_weapon_script().chance_to_sever_limbs_on_hit[lvl(this)] {
            let cb = current_boss.expect("NullReferenceException: currentBoss");
            if i_collision.game_object.name.contains("body") {
                let value = random::value();
                let mut body_type = BodyPartType::LeftFoot;
                if value < 0.25 {
                    body_type = BodyPartType::LeftHand;
                } else if value < 0.5 {
                    body_type = BodyPartType::RightFoot;
                } else if value < 0.75 {
                    body_type = BodyPartType::RightHand;
                }
                BossScript::sever_boss_limb(&cb, body_type);
            } else {
                BossScript::sever_boss_limb_2(&cb, Some(i_collision.game_object.clone()));
            }
        }
    }
    if this.gun_weapon_script().destroy_on_collision {
        T::destroy_weapon(this.clone());
    }
}

// ================================================================ ShurikenWeaponScript base bodies

// protected override void Update()
pub fn shuriken_update<T: ShurikenWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    if !alive_boss(&this.shuriken_weapon_script().boss) {
        this.m().shuriken_weapon_script_mut().boss = ps().get_boss();
    }
    let go = ws_go(this);
    if alive_boss(&this.shuriken_weapon_script().boss) && this.shuriken_weapon_script().homing_enabled && alive_c(&rb(&go)) {
        let r = rbx(&go);
        let num = this.shuriken_weapon_script().homing_force * time::delta_time() * r.mass;
        let b = this.shuriken_weapon_script().boss.clone().unwrap();
        let vector = boss_body_go(&b).transform.position() - go.transform.position();
        r.add_force(vector * vector.length_squared() * num, ForceMode::Force);
        if r.velocity.length() > this.shuriken_weapon_script().homing_maximum_speed {
            r.m().velocity = normalized(r.velocity) * this.shuriken_weapon_script().homing_maximum_speed;
        }
        let mut angular_velocity = Vec3::ZERO;
        angular_velocity.z = this.shuriken_weapon_script().spin_speed;
        r.m().angular_velocity = angular_velocity;
    }
}

// ================================================================ GrenadeWeaponScript base bodies

// public virtual void DoExplosionWithDamage(float iRadius, float iPower, float iUpwardMult, Vector3 iPosition)
pub fn grenade_do_explosion_with_damage<T: GrenadeWeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_radius: f32, i_power: f32, i_upward_mult: f32, i_position: Vec3) {
    let mut position = i_position;
    if this.weapon_script().explosion_ps_in_front_of_boss {
        position.z = -0.54;
    }
    let lv = lvl(this);
    let ep = this.grenade_weapon_script().explosion_prefab[lv].clone();
    if alive(&ep) {
        instantiate(&ep, position, Quat::IDENTITY);
    }
    if this.weapon_script().explosion_sounds.len() > 0 {
        play_sounds(&this.weapon_script().explosion_sounds, this.weapon_script().base.transform().position());
    }
    if this.weapon_script().explosion_force > 1.0 {
        let array = overlap_sphere(i_position, i_radius);
        for collider in array.iter() {
            if collider.base.is_destroyed() {
                continue;
            }
            let cgo = collider.game_object();
            let component = body_part(&cgo);
            if let Some(c) = &component {
                if c.body_part().body_part_type == BodyPartType::Head {
                    T::send_boss_damage_4(this.clone(), component.clone());
                } else if is_rated_r() && random::value() < this.grenade_weapon_script().chance_to_sever_limbs_on_hit[lv] {
                    BossScript::sever_boss_limb_2(&boss(), Some(c.body_part().base.game_object()));
                }
            }
            if let Some(r) = collider.attached_rigidbody() {
                add_explosion_force(&r, i_power, i_position, i_radius, i_upward_mult);
            }
            if this.weapon_script().can_detonate_other_object {
                WeaponScript::detonate_object(this, Some(cgo.clone()));
            }
        }
    }
    T::destroy_weapon(this.clone());
}

// protected override void Start()
pub fn grenade_start<T: GrenadeWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    ws_start(this);
    let component = draggable(&ws_go(this));
    if let Some(c) = component {
        c.m().is_draggable = false;
        let t = this.grenade_weapon_script().drag_wait_time;
        coroutine::start_coroutine(&this.weapon_script().base, GrenadeWeaponScript::wait_and_enable_dragging(this.clone(), t, Some(c)));
    }
    if this.grenade_weapon_script().explosion_time > 0.0 {
        let t = this.grenade_weapon_script().explosion_time;
        let ie = T::wait_and_explode(this.clone(), t);
        uc::start_ie(&this.weapon_script().base, ie);
    }
}

// public override void DoExplosion(Vector3 iPosition)
pub fn grenade_do_explosion<T: GrenadeWeaponScriptVirtual + ?Sized>(this: &Gc<T>, _i_position: Vec3) {
    let ws = this.weapon_script();
    let (r, f, u) = (ws.explosion_radius, ws.explosion_force, ws.explosion_upward_mult);
    let p = ws_go(this).transform.position();
    T::do_explosion_with_damage(this.clone(), r, f, u, p);
}

// protected override void OnCollisionEnter(Collision iCollision)
pub fn grenade_on_collision_enter<T: GrenadeWeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_collision: &Collision) {
    if i_collision.game_object.tag == tag_body_part() {
        play_sounds(&this.weapon_script().collide_boss_sounds, i_collision.transform().position());
    } else if i_collision.game_object.tag == tag_wall() {
        play_sounds(&this.weapon_script().collide_wall_sounds, i_collision.transform().position());
    }
}

// ================================================================ ShardMakerWeaponScript base bodies

// protected override void Start()
pub fn shard_start<T: ShardMakerWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    ws_start(this);
    let n = this.shard_maker_weapon_script().num_of_shards;
    this.m().shard_maker_weapon_script_mut().all_shards = vec![None; n.max(0) as usize];
    for i in 0..n {
        let game_object = if this.weapon_script().weapon_id != WeaponID::Molotov {
            resources_load_go(&format!("Weapons/Shard{}Prefab", random::range_i32(1, 5)))
        } else {
            resources_load_go(&format!("Weapons/MolotovShard{}Prefab", random::range_i32(1, 5)))
        };
        if alive(&game_object) {
            let game_object2 = instantiate(&game_object, Vec3::new(1000.0, 1000.0, 100000.0), Quat::IDENTITY);
            if alive(&game_object2) {
                let st = ps().get_current_stage().expect("NullReferenceException: GetCurrentStage()");
                set_parent(&game_object2.as_ref().unwrap().transform, Some(&st.stage_script().base.transform()));
            }
            let g2 = game_object2.clone().expect("NullReferenceException: shard");
            scene::set_active(&g2, false);
            this.m().shard_maker_weapon_script_mut().all_shards[i as usize] = Some(g2.clone());
            let num = 180.0f32;
            let mut zero = Vec3::ZERO;
            zero.z = random::range_f32(0.0 - num, num);
            set_euler(&g2.transform, zero);
            let sc = this.shard_maker_weapon_script().shard_color;
            ShardsWeaponScript::set_color(&g2.get_component::<ShardsWeaponScript>().expect("NullReferenceException: ShardsWeaponScript"), sc);
        }
    }
}

// protected override void DoExplosion(GameObject iExplosionPrefab, float iForce, float iTorque, float iRadius, float iUpwardMult, Vector3 iPosition)
pub fn shard_do_explosion_1<T: ShardMakerWeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_explosion_prefab: Option<Gc<GameObject>>, i_force: f32, _i_torque: f32, i_radius: f32, i_upward_mult: f32, i_position: Vec3) {
    let mut position = i_position;
    if this.weapon_script().explosion_ps_in_front_of_boss {
        position.z = -0.7;
    }
    if alive(&i_explosion_prefab) {
        instantiate(&i_explosion_prefab, position, Quat::IDENTITY);
    }
    play_sounds(&this.weapon_script().explosion_sounds, i_position);
    if this.weapon_script().explosion_force > 1.0 {
        let array = overlap_sphere(i_position, i_radius);
        for collider in array.iter() {
            if !collider.base.is_destroyed() {
                if let Some(r) = collider.attached_rigidbody() {
                    add_explosion_force(&r, i_force, i_position, i_radius, i_upward_mult);
                }
            }
        }
    }
    if no_blood() {
        return;
    }
    let array3 = this.shard_maker_weapon_script().all_shards.clone();
    for game_object in array3.iter() {
        if alive(game_object) {
            let g = game_object.clone().unwrap();
            ShardsWeaponScript::add_to_shard_count(&g.get_component::<ShardsWeaponScript>().expect("NullReferenceException: ShardsWeaponScript"));
            scene::set_active(&g, true);
            let mut position2 = i_position;
            let num = 0.6f32;
            position2.x += (random::value() - 0.5) * num;
            position2.y += random::value() * num;
            position2.z = -0.54;
            set_pos(&g.transform, position2);
            let f = 100.0 * (random::value() * 0.5 + 0.5);
            rbx(&g).add_explosion_force(f, i_position, 2.5, 0.0, ForceMode::Force);
        }
    }
}

// protected override void OnCollisionEnter(Collision collision) of ShardMakerWeaponScript
pub fn shard_on_collision_enter<T: ShardMakerWeaponScriptVirtual + ?Sized>(this: &Gc<T>, collision: &Collision) {
    if !this.shard_maker_weapon_script().exploded {
        let sqr_magnitude = collision.relative_velocity.length_squared();
        if collision.game_object.tag == "BodyPart" && sqr_magnitude >= this.shard_maker_weapon_script().velocity_to_explode / 3.0 {
            WeaponScript::send_boss_damage(this, collision);
        }
        if sqr_magnitude >= this.shard_maker_weapon_script().velocity_to_explode {
            this.m().shard_maker_weapon_script_mut().exploded = true;
            let p = this.weapon_script().base.transform().position();
            play_sounds(&this.weapon_script().collide_boss_sounds, p);
            let ep = this.shard_maker_weapon_script().explosion_ps[lvl(this)].clone();
            let ws = this.weapon_script();
            let (f, t, r, u) = (ws.explosion_force, ws.explosion_torque, ws.explosion_radius, ws.explosion_upward_mult);
            let p = this.weapon_script().base.transform().position();
            T::do_explosion_1(this.clone(), ep, f, t, r, u, p);
            T::destroy_weapon(this.clone());
        }
    }
    if collision.game_object.tag == tag_wall() {
        play_sounds(&this.weapon_script().collide_wall_sounds, this.weapon_script().base.transform().position());
    }
}

// public override void DestroyWeapon()
pub fn shard_destroy_weapon<T: ShardMakerWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    if !this.shard_maker_weapon_script().exploded {
        let array = this.shard_maker_weapon_script().all_shards.clone();
        for game_object in array.iter() {
            if alive(game_object) {
                scene::destroy(game_object.as_ref().unwrap());
            }
        }
    }
    ws_destroy_weapon(this);
}

// ================================================================ FoodWeaponScript base bodies

// protected override void OnCollisionEnter(Collision collision)
pub fn food_on_collision_enter<T: FoodWeaponScriptVirtual + ?Sized>(this: &Gc<T>, collision: &Collision) {
    let sqr_magnitude = collision.relative_velocity.length_squared();
    if !(sqr_magnitude >= this.food_weapon_script().velocity_to_explode) {
        return;
    }
    let t = this.weapon_script().base.transform();
    let lv = lvl(this);
    if collision.game_object.tag == tag_body_part() {
        if random::value() > 0.9 {
            WeaponScript::send_boss_damage_1(this, collision, false);
            if !BossScript::is_boss_dead(&boss()) {
                BossScript::set_boss_expression_with_sound_2(&boss(), BossExpression::Surprised, BossSound::Ah);
            }
        } else {
            WeaponScript::send_boss_damage(this, collision);
        }
        play_sounds(&this.weapon_script().collide_boss_sounds, t.position());
        if alive(&this.weapon_script().explosion_ps_on_boss_prefab[lv]) {
            let mut vector = (t.position() + collision.transform().position()) / 2.0;
            vector.z = -0.7;
            let ws = this.weapon_script();
            let (f, tq, r, u) = (ws.explosion_force, ws.explosion_torque, ws.explosion_radius, ws.explosion_upward_mult);
            let ep = ws.explosion_ps_on_boss_prefab[lv].clone();
            T::do_explosion_1(this.clone(), ep, f, tq, r, u, t.position());
        }
        let mut random_scale = 1.0f32;
        let mut random_pos = 0.1f32;
        if collision.game_object.name == "head" {
            let mut arr = this.food_weapon_script().prefab_remains_on_head.clone();
            T::show_fruit_remains(this.clone(), &mut arr, collision.game_object.transform.position(), Some(collision.game_object.clone()), random_scale, random_pos);
        } else {
            random_scale = 0.5;
            random_pos = 0.05;
            let mut arr = this.food_weapon_script().prefab_remains_on_body.clone();
            T::show_fruit_remains(this.clone(), &mut arr, collision.game_object.transform.position(), Some(collision.game_object.clone()), random_scale, random_pos);
        }
        if this.food_weapon_script().destory_on_hit {
            T::destroy_weapon(this.clone());
        } else if !this.food_weapon_script().can_explode_multiple_times {
            this.m().food_weapon_script_mut().velocity_to_explode = 100000.0;
        }
    } else {
        play_sounds(&this.weapon_script().collide_wall_sounds, t.position());
        if alive(&this.weapon_script().explosion_ps_on_boss_prefab[lv]) {
            let mut vector2 = (t.position() + collision.transform().position()) / 2.0;
            vector2.z = -0.7;
            let ws = this.weapon_script();
            let (f, tq, r, u) = (ws.explosion_force, ws.explosion_torque, ws.explosion_radius, ws.explosion_upward_mult);
            let ep = ws.explosion_ps_on_boss_prefab[lv].clone();
            T::do_explosion_1(this.clone(), ep, f, tq, r, u, t.position());
        }
        let other = this.food_weapon_script().prefab_remains_on_other.clone();
        if other.len() >= 1 {
            let rp = other[random::range_i32(0, other.len() as i32) as usize].clone();
            T::create_remains(this.clone(), Some(collision.game_object.clone()), t.position(), rp);
        }
    }
    if this.food_weapon_script().destory_on_hit {
        T::destroy_weapon(this.clone());
    } else if !this.food_weapon_script().can_explode_multiple_times {
        this.m().food_weapon_script_mut().velocity_to_explode = 100000.0;
    }
}

// protected override void Start() of FoodWeaponScript
pub fn food_start<T: FoodWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    ws_start(this);
    let component = draggable(&ws_go(this));
    if let Some(c) = component {
        c.m().is_draggable = false;
        coroutine::start_coroutine(&this.weapon_script().base, crate::btb2::assembly_c_sharp::food_weapon_script::FoodWeaponScript::wait_and_enable_dragging(this.clone(), 0.8, Some(c)));
    }
}

// ================================================================ SlashWeaponScript base bodies

// protected override void Awake() { base.Awake(); }
pub fn slash_awake<T: SlashWeaponScriptVirtual + ?Sized>(this: &Gc<T>) { ws_awake(this); }

// ================================================================ ArrowWeaponScript base bodies (the class is in this job;
// its subclasses repeat these bodies as inherited overrides)

use crate::btb2::assembly_c_sharp::arrow_weapon_script::{ArrowWeaponScript, ArrowWeaponScriptVirtual};

// protected override void Start()
pub fn arrow_start<T: ArrowWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    ws_start(this);
    coroutine::start_coroutine(&this.weapon_script().base, ArrowWeaponScript::start_can_collide_timer(this.clone()));
    this.m().arrow_weapon_script_mut().boss = ps().get_boss();
    let r = the_transform(this).rotation();
    this.m().arrow_weapon_script_mut().initial_rotation = r;
}

// protected override void Update()
pub fn arrow_update<T: ArrowWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    if !alive_boss(&this.arrow_weapon_script().boss) {
        let _ = ps().get_boss();
    }
    let go = this.weapon_script().base.game_object();
    if alive_boss(&this.arrow_weapon_script().boss) && this.arrow_weapon_script().homing_enabled && alive_c(&rb(&go)) {
        let r = rbx(&go);
        let num = this.arrow_weapon_script().homing_force * time::delta_time() * r.mass;
        let b = this.arrow_weapon_script().boss.clone().unwrap();
        r.add_force(normalized(boss_body_go(&b).transform.position() - go.transform.position()) * num, ForceMode::Force);
        if !v3_eq(r.velocity, Vec3::ZERO) {
            let to = zero_xy(look_rotation(r.velocity, Vec3::new(0.0, 0.0, -1.0)));
            let cur = go.transform.rotation();
            set_rot(&go.transform, umath3::quat_slerp(cur, to, time::delta_time() * this.arrow_weapon_script().homing_rotate_speed));
        }
        if r.velocity.length() > this.arrow_weapon_script().homing_maximum_speed {
            r.m().velocity = normalized(r.velocity) * this.arrow_weapon_script().homing_maximum_speed;
        }
    }
}

// protected override void OnCollisionEnter(Collision iCollision)
pub fn arrow_on_collision_enter<T: ArrowWeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_collision: &Collision) {
    let transform = i_collision.transform();
    ws_on_collision_enter(this, i_collision);
    if is_rated_r() && !BossScript::is_boss_dead(&boss()) && this.arrow_weapon_script().bullet_holes && random::value() < this.arrow_weapon_script().bullet_chance {
        BossScript::add_bullet_hole(&boss(), Some(i_collision.game_object.clone()));
    }
    let a = this.m().arrow_weapon_script_mut();
    if i_collision.game_object.tag == tag_body_part() {
        if !a.has_attached && a.will_attach_to_boss {
            a.has_attached = true;
            a.has_stabbed_boss = true;
        }
        if !ps().is_back_wall(transform.position()) {
        }
    } else if i_collision.game_object.tag == tag_wall() || this.weapon_script().do_wall_explosion_on_others {
        if !a.has_attached && a.will_attach_to_wall && a.can_collide_wall {
            a.has_attached = true;
        }
    } else if !a.has_attached && a.will_attach_to_wall && a.can_collide_wall {
        a.has_attached = true;
    }
    if this.arrow_weapon_script().has_attached {
        let go = this.weapon_script().base.game_object();
        destroy_opt(rb(&go));
        let tt = the_transform(this);
        set_parent(&tt, Some(&i_collision.transform()));
        let mut local_position = tt.local_position;
        if this.weapon_script().weapon_in_front_of_boss {
            local_position.z = -0.03;
        } else {
            local_position.z = 0.03;
        }
        tt.m().local_position = local_position;
        if !this.arrow_weapon_script().homing_enabled {
            set_rot(&tt, this.arrow_weapon_script().initial_rotation);
        }
        if this.arrow_weapon_script().destroy_collider_after_stabbed {
            colx(&go).set_enabled(false);
        }
    }
    if this.arrow_weapon_script().destroy_after_explosion {
        T::destroy_weapon(this.clone());
    }
}
// ================================================================ ArrowMultiColouredWeaponScript base bodies

use crate::btb2::assembly_c_sharp::arrow_multi_coloured_weapon_script::ArrowMultiColouredWeaponScriptVirtual;

// protected override void Start()
pub fn amc_start<T: ArrowMultiColouredWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    arrow_start(this);
    let bs = this.arrow_multi_coloured_weapon_script().base_sprite.clone();
    if alive(&bs) && sprite(bs.as_ref().unwrap()).is_some() {
        let a = this.arrow_multi_coloured_weapon_script();
        let len = a.colours.len() as i32;
        let max = if !a.colours_restrict_by_level || lvl(this) != 0 { len } else { (len as f32 * a.colour_restrict_percentage) as i32 };
        let num = random::range_i32(0, max);
        let c = a.colours[num as usize];
        this.m().arrow_multi_coloured_weapon_script_mut().my_color = c;
        tk2dBaseSprite::set_color(&sprite(bs.as_ref().unwrap()).unwrap(), c);
    }
}
// protected override void Start() of ShurikenWeaponScript
pub fn shuriken_start<T: ShurikenWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    use crate::btb2::assembly_c_sharp::shuriken_weapon_script::ShurikenWeaponScript;
    ws_start(this);
    coroutine::start_coroutine(&this.weapon_script().base, ShurikenWeaponScript::start_can_collide_timer(this.clone()));
    this.m().shuriken_weapon_script_mut().is_cooling_down = false;
    this.m().shuriken_weapon_script_mut().homing_enabled = false;
    coroutine::start_coroutine(&this.weapon_script().base, ShurikenWeaponScript::collide_cooldown(this.clone()));
    this.m().shuriken_weapon_script_mut().boss = ps().get_boss();
    if random::value() > 0.5 {
        let s = this.m().shuriken_weapon_script_mut();
        s.homing_force -= s.homing_force * (s.homing_force_randomizer_multiplier * random::value());
    } else {
        let s = this.m().shuriken_weapon_script_mut();
        s.homing_force += s.homing_force * (s.homing_force_randomizer_multiplier * random::value());
    }
    let e = WeaponScript::get_explosion_prefab_on_boss(this);
    this.m().shuriken_weapon_script_mut().explosion_on_boss = e;
    let r = the_transform(this).rotation();
    this.m().shuriken_weapon_script_mut().initial_rotation = r;
}
// protected virtual void OnDestroy() of WeaponScript
pub fn ws_on_destroy<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    if let Some(d) = this.weapon_script().destroy_weapon_delegate.clone() {
        d(ws_dyn(this));
    }
}

// protected virtual void OnDestroy() of WeaponManager
pub fn wm_on_destroy<T: WeaponManagerVirtual + ?Sized>(this: &Gc<T>) {
    let d = boss_death_handler_delegate(this);
    BossScript::set_boss_death_delegate(del_remove(BossScript::boss_death_delegate(), Some(d)));
}
// protected override void Start() of GunWeaponScript
pub fn gun_start<T: GunWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    ws_start(this);
    let r = rb(&this.weapon_script().base.game_object());
    this.m().gun_weapon_script_mut().the_physics = r;
}
/// `GetComponent<tk2dSprite>()` typed as the tk2dBaseSprite base (for APIs that take a tk2dBaseSprite).
pub fn base_sprite(go: &Gc<GameObject>) -> Option<Gc<dyn crate::btb2::assembly_c_sharp::tk2d_base_sprite::tk2dBaseSpriteVirtual>> {
    if sprite(go).is_none() { return None; }
    get_dyn(go, tk2dBaseSprite::dyn_from_slot)
}
/// `weaponScript as X` (C# `as`: null when the object is not an X).
pub fn ws_as<X: 'static>(ws: &Option<Gc<dyn WeaponScriptVirtual>>) -> Option<Gc<X>> {
    match ws {
        Some(w) => Gc::<X>::from_any(&w.clone().into_any_rc()),
        None => None,
    }
}
/// `GetComponent<SphereCollider>()`: the first collider with a sphere shape.
pub fn sphere_collider(go: &Gc<GameObject>) -> Option<Gc<Collider>> {
    go.comps.iter().filter(|s| !s.c.base().is_destroyed()).find_map(|s| Gc::<Collider>::from_any(&s.any)).filter(|c| c.is_sphere())
        .or_else(|| go.comps.iter().filter_map(|s| Gc::<Collider>::from_any(&s.any)).find(|c| c.is_sphere() && !c.base.is_destroyed()))
}
/// `GetComponent<CapsuleCollider>()`: the first collider with a capsule shape.
pub fn capsule_collider(go: &Gc<GameObject>) -> Option<Gc<Collider>> {
    go.comps.iter().filter_map(|s| Gc::<Collider>::from_any(&s.any)).find(|c| c.is_capsule() && !c.base.is_destroyed())
}
/// `SphereCollider.center` / `CapsuleCollider.center`.
pub fn collider_center(c: &Gc<Collider>) -> Vec3 {
    match c.shape {
        physics::ColliderShape::Sphere { center, .. } => center,
        physics::ColliderShape::Capsule { center, .. } => center,
        _ => Vec3::ZERO,
    }
}
/// `CapsuleCollider.center = v` (or a sphere's).
pub fn set_collider_center(c: &Gc<Collider>, v: Vec3) {
    match &mut c.m().shape {
        physics::ColliderShape::Sphere { center, .. } => *center = v,
        physics::ColliderShape::Capsule { center, .. } => *center = v,
        _ => {}
    }
}

// ================================================================ SlashWeaponScript base bodies (Start / Update)

// protected override void Start()
pub fn slash_start<T: SlashWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    ws_start(this);
    this.m().slash_weapon_script_mut().bs = ps().get_boss();
    if alive(&this.slash_weapon_script().slashing_effect) {
        let e = instantiate_plain(&this.slash_weapon_script().slashing_effect);
        this.m().slash_weapon_script_mut().slashing_effect_go = e;
        if alive(&this.slash_weapon_script().slashing_effect_go) {
            let sg = this.slash_weapon_script().slashing_effect_go.clone().unwrap();
            let go = this.weapon_script().base.game_object();
            let sc = sphere_collider(&go);
            let off = if sc.is_some() { collider_center(sc.as_ref().unwrap()) } else { Vec3::ZERO };
            set_pos(&sg.transform, go.transform.position() + off);
            set_parent(&sg.transform, Some(&go.transform));
            this.m().slash_weapon_script_mut().slashing_ps = sg.get_component::<crate::engine::particles::ParticleSystem>();
        }
    }
    coroutine::start_coroutine(&this.weapon_script().base, SlashWeaponScript::check_slashing_velocity(this.clone()));
}

// protected override void Update()
pub fn slash_update<T: SlashWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    if this.slash_weapon_script().explosion_cool_down_timer >= 0.0 {
        this.m().slash_weapon_script_mut().explosion_cool_down_timer -= time::delta_time();
    }
}
/// `GetComponentsInChildren<Transform>()`: this transform and its descendants, depth first, active ones only.
pub fn transforms_in_children(t: &Gc<Transform>) -> Vec<Gc<Transform>> {
    let mut out = Vec::new();
    fn walk(t: &Gc<Transform>, out: &mut Vec<Gc<Transform>>) {
        if !t.game_object().active_in_hierarchy() { return; }
        out.push(t.clone());
        for c in t.children.iter() { walk(c, out); }
    }
    walk(t, &mut out);
    out
}
/// `transform.RotateAround(point, axis, angle)` (degrees, world space).
pub fn rotate_around(t: &Gc<Transform>, point: Vec3, axis: Vec3, angle: f32) {
    let q = umath3::angle_axis(angle, axis);
    let pos = t.position();
    let rot = t.rotation();
    t.m().set_position(point + q * (pos - point));
    t.m().set_rotation(q * rot);
}
/// `GetComponentsInChildren<T>()` (active objects, depth first, this one first; every T on each object).
pub fn components_in_children<C: Component>(t: &Gc<Transform>) -> Vec<Gc<C>> {
    let mut out = Vec::new();
    for tr in transforms_in_children(t) {
        let go = tr.game_object();
        for s in go.comps.iter() {
            if s.c.base().is_destroyed() { continue; }
            if let Some(c) = Gc::<C>::from_any(&s.any) { out.push(c); }
        }
    }
    out
}
/// `GetComponentInChildren<ParticleEmitter>()` (the engine's legacy emitter; see `legacy_emitter_of`).
pub fn legacy_emitter_in_children(t: &Gc<Transform>) -> Option<Gc<crate::engine::legacy_particles::ParticleEmitter>> {
    components_in_children::<crate::engine::legacy_particles::ParticleEmitter>(t).into_iter().next()
}
/// `GetComponentInChildren<tk2dSprite>()` (tk2dSprite or a subclass, active children only).
pub fn sprite_in_children(t: &Gc<Transform>) -> Option<Gc<dyn tk2dSpriteVirtual>> {
    for tr in transforms_in_children(t) {
        let go = tr.game_object();
        for s in go.comps.iter() {
            if s.c.base().is_destroyed() { continue; }
            if let Some(c) = tk2dSprite::dyn_from_slot(s) { return Some(c); }
        }
    }
    None
}
/// `GetComponentInChildren<tk2dSprite>()` typed as its tk2dBaseSprite base (for GHTool.ChangeSprite).
pub fn base_sprite_in_children(t: &Gc<Transform>) -> Option<Gc<dyn crate::btb2::assembly_c_sharp::tk2d_base_sprite::tk2dBaseSpriteVirtual>> {
    for tr in transforms_in_children(t) {
        let go = tr.game_object();
        for s in go.comps.iter() {
            if s.c.base().is_destroyed() { continue; }
            if tk2dSprite::dyn_from_slot(s).is_some() { return tk2dBaseSprite::dyn_from_slot(s); }
        }
    }
    None
}
/// C# `int.Parse` (throws FormatException on bad input).
pub fn int_parse(s: &str) -> i32 { s.trim().parse::<i32>().unwrap_or_else(|_| panic!("FormatException: {s}")) }
/// Unity `transform != null` (a destroyed GameObject's transform compares equal to null).
pub fn alive_t(t: &Option<Gc<Transform>>) -> bool {
    match t { Some(t) => !t.game_object().destroyed, None => false }
}
// ================================================================ CannonWeaponScript base bodies (the class is in this job;
// its subclass MortarWeaponScript inherits these overrides)

use crate::btb2::assembly_c_sharp::cannon_weapon_script::{CannonWeaponScript, CannonWeaponScriptVirtual};
use crate::btb2::assembly_c_sharp::screen_ratio::ScreenRatio;
use crate::btb2::assembly_c_sharp::screen_ratio_hud::ScreenRatioHUD;

// protected override void Start()
pub fn cannon_start<T: CannonWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    ws_start(this);
    if GameModel::screen_ratio_hud() == ScreenRatioHUD::iPad {
        let _bottom_wall = ps().get_current_stage().expect("NullReferenceException: GetCurrentStage()").stage_script().bottom_wall.clone();
        let y = this.cannon_weapon_script().drive_to_positiion_ipad.y;
        this.m().cannon_weapon_script_mut().initial_position.y = y;
        let t = this.weapon_script().base.transform();
        let mut position = t.position();
        position.y = y;
        set_pos(&t, position);
    }
}

// public override void InitWeaponScript(Vector3 iWeaponPosition, int iWeaponLevel)
pub fn cannon_init_weapon_script_1<T: CannonWeaponScriptVirtual + ?Sized>(this: &Gc<T>, _i_weapon_position: Vec3, i_weapon_level: i32) {
    let sr = GameModel::screen_ratio();
    let c = this.m().cannon_weapon_script_mut();
    if sr == ScreenRatio::iPad {
        c.drive_to_position = c.drive_to_positiion_ipad;
    } else if sr == ScreenRatio::iPhoneNarrow {
        c.drive_to_position = c.drive_to_positiion_iphone;
    } else if sr == ScreenRatio::iPhoneWide {
        c.drive_to_position = c.drive_to_positiion_iphone5;
    } else {
        c.drive_to_position = c.drive_to_positiion_android;
    }
    let mut position = main_camera().base.transform().position();
    if GameModel::screen_ratio_hud() == ScreenRatioHUD::iPad {
        position.y = this.cannon_weapon_script().yi_pad_offset;
    }
    let go = ws_go(this);
    set_pos(&go.transform, position + this.cannon_weapon_script().initial_position);
    this.m().weapon_script_mut().bk_weapon_level_in_int = i_weapon_level;
    CannonWeaponScript::set_is_in_position(this, false);
    let a = this.cannon_weapon_script().ammo_by_level[i_weapon_level as usize];
    this.m().cannon_weapon_script_mut().current_ammo = a;
    let mut transform = find_child(&go.transform, "RotationPoint");
    if alive_t(&transform) {
        let trp = transform.clone().unwrap().game_object();
        this.m().cannon_weapon_script_mut().turret_rotation_point = Some(trp.clone());
        transform = find_child(&trp.transform, "GunBase");
        if alive_t(&transform) {
            let gun = transform.clone().unwrap().game_object();
            this.m().cannon_weapon_script_mut().tank_gun = Some(gun.clone());
            transform = find_child(&gun.transform, "Barrel");
            if alive_t(&transform) {
                let barrel = transform.clone().unwrap().game_object();
                this.m().cannon_weapon_script_mut().barrel = Some(barrel.clone());
                transform = find_child(&barrel.transform, "Fuse");
                if alive_t(&transform) {
                    let fuse = transform.clone().unwrap().game_object();
                    this.m().cannon_weapon_script_mut().fuse = Some(fuse.clone());
                    this.m().cannon_weapon_script_mut().fuse_local_pos = fuse.transform.local_position;
                    fuse.transform.m().local_position = pos_off_screen();
                }
            }
        }
    }
    transform = find_child(&go.transform, "TankBody");
    if alive_t(&transform) {
        this.m().cannon_weapon_script_mut().tank_body = Some(transform.unwrap().game_object());
    }
    this.clone().switch_direction();
    if random::value() > 0.5 {
        this.clone().switch_direction();
        CannonWeaponScript::start_treads_clockwise(this);
    }
}

// public override void WeaponAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
pub fn cannon_weapon_action<T: CannonWeaponScriptVirtual + ?Sized>(this: &Gc<T>, _i_touched_go: Option<Gc<GameObject>>, _i_began_pos: Vec3, i_ended_pos: Vec3, _i_touch_type: TouchType) {
    let trp = this.cannon_weapon_script().turret_rotation_point.clone();
    let gun = this.cannon_weapon_script().tank_gun.clone();
    if alive(&trp) && alive(&gun) {
        let trp = trp.unwrap();
        let gun = gun.unwrap();
        let aim = trp.transform.position() - i_ended_pos;
        this.m().cannon_weapon_script_mut().aim_position = aim;
        let mut num = 57.29578f32 * aim.y.atan2(aim.x);
        let c = this.cannon_weapon_script();
        let num2 = if !c.direction_flag { c.rotate_right_maximum } else { c.rotate_left_maximum };
        if num < 360.0 && num >= num2 {
            if num <= c.rotate_right_maximum {
                num = c.rotate_right_maximum;
            }
        } else if num >= 0.0 && num < num2 && num > c.rotate_left_maximum {
            num = c.rotate_left_maximum;
        }
        let z = euler_angles(gun.transform.rotation()).z;
        rotate_around(&gun.transform, trp.transform.position(), Vec3::Z, num - z);
    }
    if !CannonWeaponScript::is_in_position(this) && this.cannon_weapon_script().current_ammo > 0 && !this.cannon_weapon_script().driving {
        CannonWeaponScript::move_into_position(this);
    }
    if !CannonWeaponScript::is_in_position(this) {
        return;
    }
    if this.cannon_weapon_script().current_ammo <= 0 {
        if !this.cannon_weapon_script().driving && !this.cannon_weapon_script().is_shooting {
            CannonWeaponScript::move_out_of_position(this);
        }
    } else {
        CannonWeaponScript::do_shot(this);
    }
}

// protected override void Update()
pub fn cannon_update<T: CannonWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    // base.Update() (WeaponScript.Update is empty)
    let dt = time::delta_time();
    this.m().cannon_weapon_script_mut().explosion_cool_down_timer -= dt;
    this.m().cannon_weapon_script_mut().between_shots_timer -= dt;
    let cam = main_camera().base.transform().position();
    let mut vector = cam - this.cannon_weapon_script().last_camera_pos;
    vector.y = 0.0;
    this.m().cannon_weapon_script_mut().last_camera_pos = cam;
    this.m().cannon_weapon_script_mut().last_camera_pos.y = 0.0;
    if vector.length_squared() > 0.0 && !this.cannon_weapon_script().driving {
        if vector.x > 0.0 {
            CannonWeaponScript::start_treads_clockwise(this);
        } else {
            CannonWeaponScript::start_treads_counter_clockwise(this);
        }
    } else if vector.length_squared() == 0.0 && !this.cannon_weapon_script().driving {
        CannonWeaponScript::stop_treads(this);
    }
    let t = this.weapon_script().base.transform();
    let p = t.position();
    set_pos(&t, p + vector);
}

// protected override void OnCollisionEnter(Collision collision)
pub fn cannon_on_collision_enter<T: CannonWeaponScriptVirtual + ?Sized>(this: &Gc<T>, collision: &Collision) {
    if this.cannon_weapon_script().explosion_cool_down_timer <= 0.0 {
        let t = this.cannon_weapon_script().explosion_cool_down_time;
        this.m().cannon_weapon_script_mut().explosion_cool_down_timer = t;
        let ep = this.weapon_script().explosion_ps_on_boss_prefab[lvl(this)].clone();
        let ws = this.weapon_script();
        let (f, tq, r, u) = (ws.explosion_force, ws.explosion_torque, ws.explosion_radius, ws.explosion_upward_mult);
        T::do_explosion_1(this.clone(), ep, f, tq, r, u, collision.transform().position());
        play_sounds(&this.weapon_script().collide_boss_sounds, collision.transform().position());
        if collision.collider.game_object().tag == "BodyPart" {
            WeaponScript::send_boss_damage(this, collision);
        }
    }
}
// ================================================================ CrowbarMeleeWeaponScript base bodies (the class is in this job;
// its subclasses HandAxeWeaponScript and MenorahWeaponScript inherit these overrides)
use crate::btb2::assembly_c_sharp::crowbar_melee_weapon_script::CrowbarMeleeWeaponScriptVirtual;

// protected override void OnDragBegin()
pub fn crowbar_on_drag_begin<T: CrowbarMeleeWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    this.m().sword_action_melee_weapon_script_mut().is_being_dragged = true;
    let go = this.weapon_script().base.game_object();
    rbx(&go).m().constraints = 120;
    GHTool::rotate_to(Some(go), Vec3::new(0.0, 0.0, 90.0), 0.5);
}

// protected override void Start()
pub fn crowbar_start<T: CrowbarMeleeWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    melee_start(this);
}

// protected override void Update()
pub fn crowbar_update<T: CrowbarMeleeWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    sword_update(this);
    if this.crowbar_melee_weapon_script().vibrate_delay > 0.0 {
        this.m().crowbar_melee_weapon_script_mut().vibrate_delay -= time::delta_time();
    }
    let c = this.crowbar_melee_weapon_script();
    if alive_boss(&c.boss) && c.vibrate_num > 0.0 && c.vibrate_delay <= 0.0 {
        let b = c.boss.clone().unwrap();
        let f = c.vibrate_force[lvl(this)] * (c.vibrate_num / c.times_to_vibrate) * c.turn as f32;
        rbx(&boss_head_go(&b)).add_relative_force(Vec3::new(f, 0.0, 0.0), ForceMode::Force);
        let c = this.crowbar_melee_weapon_script();
        let f = c.vibrate_force[lvl(this)] * (c.vibrate_num / c.times_to_vibrate) * c.turn as f32;
        rbx(&boss_body_go(&b)).add_relative_force(Vec3::new(f, 0.0, 0.0), ForceMode::Force);
        let cm = this.m().crowbar_melee_weapon_script_mut();
        cm.vibrate_num -= 1.0;
        cm.vibrate_delay = cm.time_between_vibration;
        cm.turn *= -1;
    }
}

// protected override void OnCollisionEnter(Collision iCollision)
pub fn crowbar_on_collision_enter<T: CrowbarMeleeWeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_collision: &Collision) {
    melee_on_collision_enter(this, i_collision);
    this.m().crowbar_melee_weapon_script_mut().boss = ps().get_boss();
    let sqr_magnitude = rbx(&this.weapon_script().base.game_object()).velocity.length_squared();
    if sqr_magnitude >= this.crowbar_melee_weapon_script().min_velocity_to_vibrate && alive_boss(&this.crowbar_melee_weapon_script().boss) && i_collision.game_object.tag == tag_body_part() {
        let v = this.crowbar_melee_weapon_script().times_to_vibrate;
        this.m().crowbar_melee_weapon_script_mut().vibrate_num = v;
        if random::value() > 0.7 {
            let boss_script = ps().get_boss().expect("NullReferenceException: GetBoss()");
            BossScript::play_hypnotised_action(&boss_script, 1.0);
        }
    }
}