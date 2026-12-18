//! Helpers for job p2 (weapons). Two kinds:
//! 1. Small Unity-API helpers (GetComponent<Base>() through dyn_from_slot, OverlapSphere defaults, renderer.enabled,
//!    legacy ParticleEmitter.Emit()).
//! 2. Base-class bodies for `base.X()` calls: Rust traits cannot call an overridden default, so the C# body of the
//!    base class's version is ported here once (line by line, same C#) and called from the overrides in p2's files.
//!    These belong to files owned by other jobs (WeaponScript = p3, FruitWeaponScript / GrenadeWeaponScript /
//!    ArrowWeaponScript / GunWeaponScript / ButcherKnifeWeaponScript = their owners). PORT: at merge, these can move
//!    into those files as `base_*` functions that the trait defaults call.

use crate::btb1::assembly_c_sharp::body_part::{BodyPart, BodyPartVirtual};
use crate::btb1::assembly_c_sharp::detonatable_script::DetonatableScript;
use crate::btb1::assembly_c_sharp::fruit_weapon_script::FruitWeaponScriptVirtual;
use crate::btb1::assembly_c_sharp::grenade_weapon_script::GrenadeWeaponScriptVirtual;
use crate::btb1::assembly_c_sharp::body_part_type::BodyPartType;
use crate::btb1::assembly_c_sharp::arrow_weapon_script::ArrowWeaponScriptVirtual;
use crate::btb1::assembly_c_sharp::gun_weapon_script::{GunWeaponScript, GunWeaponScriptVirtual};
use crate::btb1::assembly_c_sharp::game_controller::GameController;
use crate::btb1::assembly_c_sharp::gh_draggable_object::{GHDraggableObject, GHDraggableObjectVirtual};
use crate::btb1::assembly_c_sharp::gh_utility::GHUtility;
use crate::btb1::assembly_c_sharp::message_attack_boss::MessageAttackBoss;
use crate::btb1::assembly_c_sharp::weapon_script::{WeaponScript, WeaponScriptVirtual};
use crate::btb1::assembly_c_sharp::tk2d_sprite::tk2dSprite;
use crate::btb1::assembly_c_sharp::tk2d_base_sprite::tk2dBaseSprite;
use crate::btb1::unity_compat as uc;
use crate::engine::coroutine;
use crate::engine::physics::{self, Collider, Collision, Rigidbody, ForceMode, QueryTriggerInteraction};
use crate::engine::scene::{self, CompSlot, GameObject, Transform};
use crate::engine::umath3;
use crate::engine::{random, time, Gc, Quat, Vec3};

// ------------------------------------------------------------------ Unity API helpers

/// `go.GetComponent<Base>()` for a class with subclasses (the first slot that is Base or a subclass).
pub fn get_dyn<D: ?Sized>(go: &Gc<GameObject>, conv: fn(&CompSlot) -> Option<Gc<D>>) -> Option<Gc<D>> {
    for s in go.comps.iter() {
        if let Some(c) = conv(s) { return Some(c); }
    }
    None
}

/// `go.GetComponentsInChildren<Base>()` for a class with subclasses (active objects only, Unity default).
pub fn get_dyn_in_children<D: ?Sized>(go: &Gc<GameObject>, conv: fn(&CompSlot) -> Option<Gc<D>>, include_inactive: bool) -> Vec<Gc<D>> {
    let mut out = Vec::new();
    fn walk<D: ?Sized>(t: &Gc<Transform>, conv: fn(&CompSlot) -> Option<Gc<D>>, inc: bool, out: &mut Vec<Gc<D>>) {
        let go = t.game_object();
        if !inc && !go.active_in_hierarchy() { return; }
        for s in go.comps.iter() { if let Some(c) = conv(s) { out.push(c); } }
        for c in t.children.clone().iter() { walk(c, conv, inc, out); }
    }
    walk(&go.transform, conv, include_inactive, &mut out);
    out
}

/// `go.rigidbody`.
pub fn rb(go: &Gc<GameObject>) -> Option<Gc<Rigidbody>> { go.get_component::<Rigidbody>() }

/// `go.collider`.
pub fn col(go: &Gc<GameObject>) -> Option<Gc<Collider>> { go.get_component::<Collider>() }

/// `collider.rigidbody`: Unity 4 Component.rigidbody = GetComponent<Rigidbody>() on the collider's own object
/// only (not attachedRigidbody, which also finds a parent's body).
pub fn col_rb(c: &Gc<Collider>) -> Option<Gc<Rigidbody>> { c.game_object().get_component::<Rigidbody>().filter(|r| !r.base.is_destroyed()) }

/// `Physics.OverlapSphere(pos, r)` (layerMask = AllLayers, Unity 4 default).
pub fn overlap_sphere(pos: Vec3, r: f32) -> Vec<Gc<Collider>> {
    physics::overlap_sphere(pos, r, physics::ALL_LAYERS, QueryTriggerInteraction::UseGlobal)
}

/// `GameObject.Find(name)`: a plain name is any active object with that name; a name with '/' is a hierarchy path
/// (a leading '/' anchors it at a root), like Unity.
pub fn find(name: &str) -> Option<Gc<GameObject>> {
    if !name.contains('/') { return scene::find(name); }
    let path = name.trim_start_matches('/');
    let mut parts = path.splitn(2, '/');
    let first = parts.next().unwrap_or("");
    let rest = parts.next().unwrap_or("");
    let roots: Vec<Gc<GameObject>> = scene::world().objects.iter()
        .filter(|g| !g.destroyed && g.transform.parent().is_none() && g.name == first && g.active_in_hierarchy()).cloned().collect();
    for r in roots {
        if rest.is_empty() { return Some(r); }
        if let Some(t) = r.transform.find(rest) {
            let g = t.game_object();
            if g.active_in_hierarchy() { return Some(g); }
        }
    }
    None
}

/// `rigidbody.AddForce(f)` (ForceMode.Force).
pub fn add_force(r: &Gc<Rigidbody>, f: Vec3) { r.add_force(f, ForceMode::Force) }

/// `rigidbody.AddTorque(t)` (ForceMode.Force).
pub fn add_torque(r: &Gc<Rigidbody>, t: Vec3) { r.add_torque(t, ForceMode::Force) }

/// `rigidbody.AddExplosionForce(force, pos, radius, upwards)` (ForceMode.Force).
pub fn add_explosion_force(r: &Gc<Rigidbody>, force: f32, pos: Vec3, radius: f32, upwards: f32) {
    r.add_explosion_force(force, pos, radius, upwards, ForceMode::Force)
}

/// `rigidbody.AddRelativeForce(f)` (ForceMode.Force).
pub fn add_relative_force(r: &Gc<Rigidbody>, f: Vec3) { r.add_relative_force(f, ForceMode::Force) }

/// `Object.Instantiate(prefab, pos, rot) as GameObject`.
pub fn instantiate(prefab: &Option<Gc<GameObject>>, pos: Vec3, rot: Quat) -> Option<Gc<GameObject>> {
    match prefab { Some(p) => uc::instantiate_at(p, pos, rot, None), None => None }
}

/// `Object.Instantiate(prefab) as GameObject`.
pub fn instantiate0(prefab: &Option<Gc<GameObject>>) -> Option<Gc<GameObject>> {
    match prefab { Some(p) => uc::instantiate(p), None => None }
}

/// `Object.Destroy(go)` (null-safe like Unity).
pub fn destroy(go: &Option<Gc<GameObject>>) { if let Some(g) = go { scene::destroy(g); } }

/// `Object.Destroy(go, t)`.
pub fn destroy_after(go: &Option<Gc<GameObject>>, t: f32) { if let Some(g) = go { scene::destroy_after(g, t); } }

/// Unity `obj != null` on a GameObject (false once destroyed).
pub fn alive(go: &Option<Gc<GameObject>>) -> bool { go.as_ref().map(|g| !go_destroyed(g)).unwrap_or(false) }

/// Destroyed-object check for a GameObject: a destroyed object has no world entry left.
pub fn go_destroyed(go: &Gc<GameObject>) -> bool { go.destroyed }

/// Unity `component != null` (false once destroyed).
pub fn comp_alive<T: ?Sized + scene::Component>(c: &Option<Gc<T>>) -> bool { c.as_ref().map(|c| !c.base().is_destroyed()).unwrap_or(false) }

/// `transform.parent = p` (Unity 4 property = SetParent(p, true)).
pub fn set_parent(t: &Gc<Transform>, p: Option<&Gc<Transform>>) { scene::set_parent(t, p, true) }

/// `go.renderer.enabled = v`: the object's renderer component (MeshRenderer, or a legacy ParticleRenderer / LineRenderer
/// once the engine has them: any component whose type name ends with "Renderer").
pub fn set_renderer_enabled(go: &Gc<GameObject>, v: bool) {
    for s in go.comps.iter() {
        if s.c.type_name().ends_with("Renderer") {
            let mut c = s.c.clone();
            c.base_mut().enabled = v;
            return;
        }
    }
}

/// `go.renderer.enabled`.
pub fn renderer_enabled(go: &Gc<GameObject>) -> bool {
    for s in go.comps.iter() {
        if s.c.type_name().ends_with("Renderer") { return s.c.base().enabled; }
    }
    false
}

/// `particleEmitter.Emit()` (Unity 4 legacy particles: emits one burst of a random count between minEmission and
/// maxEmission; engine/legacy_particles.rs).
pub fn particle_emitter_emit(pe: &Gc<uc::ParticleEmitter>) { pe.emit(); }

/// `particleEmitter.Emit(count)`.
pub fn particle_emitter_emit_count(pe: &Gc<uc::ParticleEmitter>, count: i32) { pe.emit_count(count); }

/// `particleEmitter.ClearParticles()`.
pub fn particle_emitter_clear(pe: &Gc<uc::ParticleEmitter>) { pe.m().clear_particles(); }

/// `Vector3 == Vector3` (Unity: squared distance below 1e-10... exactly `sqrMagnitude < 9.99999944E-11f`).
pub fn v3_eq(a: Vec3, b: Vec3) -> bool { (a - b).length_squared() < 9.99999944E-11 }

/// `Vector3.Lerp(a, b, t)` (t clamped to 0..1 like Unity).
pub fn v3_lerp(a: Vec3, b: Vec3, t: f32) -> Vec3 { a.lerp(b, t.clamp(0.0, 1.0)) }

/// `Vector3.normalized` (zero below 1e-5 like Unity).
pub fn normalized(v: Vec3) -> Vec3 { let m = v.length(); if m > 1e-5 { v / m } else { Vec3::ZERO } }

/// `(int)f` (C# truncation, CLR rules for NaN / out of range).
pub fn f2i(f: f32) -> i32 { crate::engine::clr::f32_to_i32(f) }

/// C# `enum.ToString()` for the game's enums (variant names are the C# names).
pub fn enum_name<E: core::fmt::Debug>(e: &E) -> String { format!("{:?}", e) }

/// `go.tag == t` (null-safe).
pub fn tag_is(go: &Option<Gc<GameObject>>, t: &str) -> bool { go.as_ref().map(|g| g.tag == t).unwrap_or(false) }

/// `GameController.instance.currentBossRef`.
pub fn boss() -> Option<Gc<crate::btb1::assembly_c_sharp::boss_controller::BossController>> {
    GameController::instance().and_then(|g| g.current_boss_ref.clone())
}

/// `GameController.instance` (unwrapped: the game always has one while weapons exist).
pub fn gc() -> Gc<GameController> { GameController::instance().expect("GameController.instance") }

/// `x.GetComponent<BodyPart>()`.
pub fn body_part_of(go: &Gc<GameObject>) -> Option<Gc<dyn BodyPartVirtual>> { get_dyn(go, BodyPart::dyn_from_slot) }

// ------------------------------------------------------------------ WeaponScript base bodies (p3's file)

/// `WeaponScript.Awake()` body.
// protected virtual void Awake()
// {
//     if (GameController.instance != null && GameController.instance.currentBossRef != null)
//     {
//         bossHead = GameController.instance.currentBossRef.head;
//         bossBody = GameController.instance.currentBossRef.body;
//     }
// }
pub fn ws_awake<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    if let Some(g) = GameController::instance() {
        if let Some(b) = g.current_boss_ref.clone() {
            let s = this.m().weapon_script_mut();
            s.boss_head = b.head.clone().map(|h| h as Gc<dyn BodyPartVirtual>);
            s.boss_body = b.body.clone();
        }
    }
}

/// `WeaponScript.Start()` body.
// protected virtual void Start()
// {
//     if (!lastForever)
//     {
//         StartCoroutine(AutoDestroyWeapon(timeToDestroy));
//     }
//     base.gameObject.name = weaponType.ToString();
//     SetRandomImage();
//     prefabExplosion = GetCurrentExplosionPrefab();
//     if (GameController.instance != null && GameController.instance.currentBossRef != null)
//     {
//         bossHead = GameController.instance.currentBossRef.head;
//         bossBody = GameController.instance.currentBossRef.body;
//     }
// }
pub fn ws_start<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    let s = this.m().weapon_script_mut();
    if !s.last_forever {
        let t = s.time_to_destroy;
        let id = coroutine::start_coroutine(&this.weapon_script().base, WeaponScript::auto_destroy_weapon(this.clone(), t));
        named_coroutine_add(&this.weapon_script().base, "AutoDestroyWeapon", id);
    }
    let name = enum_name(&this.weapon_script().weapon_type);
    this.weapon_script().base.game_object().m().name = name;
    this.clone().set_random_image();
    let p = this.clone().get_current_explosion_prefab();
    this.m().weapon_script_mut().prefab_explosion = p;
    ws_awake(this);
}

/// `WeaponScript.Update()` body.
// protected virtual void Update()
// {
//     if (bossHead == null && GameController.instance.currentBossRef != null)
//     {
//         bossHead = GameController.instance.currentBossRef.head;
//         bossBody = GameController.instance.currentBossRef.body;
//     }
// }
pub fn ws_update<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    let head_null = match &this.weapon_script().boss_head { Some(h) => h.body_part().base.is_destroyed(), None => true };
    if head_null {
        if let Some(b) = boss() {
            let s = this.m().weapon_script_mut();
            s.boss_head = b.head.clone().map(|h| h as Gc<dyn BodyPartVirtual>);
            s.boss_body = b.body.clone();
        }
    }
}

/// `WeaponScript.InitialLaunch(aimPosition, force)` body.
// public virtual void InitialLaunch(Vector3 aimPosition, float force)
// {
//     Vector3 zero = Vector3.zero;
//     if (aimPosition == Vector3.zero)
//     {
//         float num = -0.3f;
//         float num2 = 0.3f;
//         float x = (num - num2) * Random.value + num2;
//         zero = new Vector3(x, 1f, 0f);
//     }
//     else
//     {
//         zero = aimPosition - base.transform.position;
//     }
//     force *= initialForce;
//     base.gameObject.rigidbody.AddForce(zero.normalized * force * base.gameObject.rigidbody.mass);
//     Quaternion rotation = Quaternion.LookRotation(zero, new Vector3(0f, 0f, -1f));
//     rotation.x = 0f;
//     rotation.y = 0f;
//     base.gameObject.transform.rotation = rotation;
// }
pub fn ws_initial_launch<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>, aim_position: Vec3, mut force: f32) {
    let go = this.weapon_script().base.game_object();
    let mut zero;
    if v3_eq(aim_position, Vec3::ZERO) {
        let num = -0.3f32;
        let num2 = 0.3f32;
        let x = (num - num2) * random::value() + num2;
        zero = Vec3::new(x, 1.0, 0.0);
    } else {
        zero = aim_position - go.transform.position();
    }
    force *= this.weapon_script().initial_force;
    let r = rb(&go).expect("weapon rigidbody");
    add_force(&r, normalized(zero) * force * r.mass);
    let mut rotation = umath3::look_rotation(zero, Vec3::new(0.0, 0.0, -1.0));
    rotation.x = 0.0;
    rotation.y = 0.0;
    go.transform.m().set_rotation(rotation);
    let _ = &mut zero;
}

/// `WeaponScript.DestroyWeapon(autoDestoried)` body.
// public virtual void DestroyWeapon(bool autoDestoried)
// {
//     if (prefabDestroyAnimation != null)
//     {
//         Vector3 position = base.gameObject.transform.position;
//         if (destroyAnimationInFrontOfBoss)
//         {
//             position.z = -0.54f;
//         }
//         GameController.instance.InstantiatePS(prefabDestroyAnimation, position, Quaternion.identity);
//     }
//     Object.Destroy(base.gameObject);
// }
pub fn ws_destroy_weapon<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>, _auto_destoried: bool) {
    let go = this.weapon_script().base.game_object();
    let s = this.weapon_script();
    if s.prefab_destroy_animation.is_some() {
        let mut position = go.transform.position();
        if s.destroy_animation_in_front_of_boss {
            position.z = -0.54;
        }
        gc().instantiate_ps(s.prefab_destroy_animation.clone(), position, Quat::IDENTITY);
    }
    scene::destroy(&go);
}

/// `WeaponScript.DoExplosion(iPosition)` body (overload 3).
// public virtual void DoExplosion(Vector3 iPosition)
// {
//     Vector3 iPosition2 = iPosition;
//     if (destroyAnimationInFrontOfBoss)
//     {
//         iPosition2.z = -0.7f;
//     }
//     if (prefabExplosion != null)
//     {
//         GameController.instance.InstantiatePS(prefabExplosion, iPosition2, Quaternion.identity);
//     }
//     GHUtility.PlaySound(explosionSounds, iPosition);
//     AddWallRemains(iPosition);
// }
pub fn ws_do_explosion_2<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_position: Vec3) {
    let mut i_position2 = i_position;
    if this.weapon_script().destroy_animation_in_front_of_boss {
        i_position2.z = -0.7;
    }
    if this.weapon_script().prefab_explosion.is_some() {
        gc().instantiate_ps(this.weapon_script().prefab_explosion.clone(), i_position2, Quat::IDENTITY);
    }
    GHUtility::play_sound_1(&mut this.weapon_script().explosion_sounds.clone(), i_position);
    this.clone().add_wall_remains(i_position);
}

/// `WeaponScript.DoExplosion(iRadius, iPower, iUpwardMult, iPosition)` body (overload 2).
// public virtual void DoExplosion(float iRadius, float iPower, float iUpwardMult, Vector3 iPosition)
// {
//     DoExplosion(iPosition);
//     AddForceAndTorque(torqueToOthers, iRadius, iPower, iUpwardMult, iPosition);
// }
pub fn ws_do_explosion_1<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_radius: f32, i_power: f32, i_upward_mult: f32, i_position: Vec3) {
    this.clone().do_explosion_2(i_position);
    let t = this.weapon_script().torque_to_others;
    WeaponScript::add_force_and_torque(this, t, i_radius, i_power, i_upward_mult, i_position);
}

/// `WeaponScript.AddWallRemains(iPosition)` body.
// protected virtual void AddWallRemains(Vector3 iPosition)
// { ... (see weapon_script.rs) }
pub fn ws_add_wall_remains<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_position: Vec3) {
    let mut num = random::value();
    let n = this.weapon_script().explosion_on_wall_percentage.len();
    for i in 0..n {
        let p = this.weapon_script().explosion_on_wall_percentage[i];
        if num > p {
            num -= p;
        } else {
            let walls = this.weapon_script().prefab_explosion_on_wall.clone();
            if walls.is_empty() {
                continue;
            }
            let num2 = random::range_i32(0, walls.len() as i32);
            if walls[num2 as usize].is_none() {
                continue;
            }
            let g = gc();
            let wall = g.explosion_remains_wall.clone().expect("explosionRemainsWall");
            let position = wall.transform.position();
            let size = col(&wall).expect("explosionRemainsWall.collider").bounds().size();
            let num3 = position.x - size.x / 2.0;
            let num4 = position.x + size.x / 2.0;
            let num5 = position.y + size.y / 2.0;
            let num6 = position.y - size.y / 2.0;
            if i_position.x > num3 && i_position.x < num4 && i_position.y > num6 && i_position.y < num5 {
                let game_object = g.create_fruit_remains(walls[num2 as usize].clone(), Some(wall.transform.clone()), i_position, 0.8);
                if let Some(go) = game_object {
                    let lp = go.transform.local_position;
                    go.transform.m().local_position = Vec3::new(lp.x, lp.y, 0.0);
                }
            }
        }
    }
}

/// `new MessageAttackBoss(...)` the way WeaponScript.SendBossDamage(BodyPart) does it.
pub fn ws_send_boss_damage_bp<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>, body_part: Option<Gc<dyn BodyPartVirtual>>) {
    let s = this.weapon_script();
    let lvl = s.current_level as usize;
    MessageAttackBoss::new(body_part, s.damage[lvl], s.weapon_type, s.wound_type, s.coins_per_hit[lvl], s.critical_multiplier);
}

// ------------------------------------------------------------------ FruitWeaponScript base bodies

/// `FruitWeaponScript.Start()` body.
// protected override void Start()
// {
//     base.Start();
//     GHDraggableObject component = base.gameObject.GetComponent<GHDraggableObject>();
//     if (component != null)
//     {
//         component.isDraggable = false;
//         StartCoroutine(WaitAndEnableDragging(0.8f, component));
//     }
// }
pub fn fruit_start<T: FruitWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    ws_start(this);
    let go = this.weapon_script().base.game_object();
    let component = get_dyn(&go, GHDraggableObject::dyn_from_slot);
    if let Some(c) = component {
        c.m().gh_draggable_object_mut().is_draggable = false;
        coroutine::start_coroutine(&this.weapon_script().base, fruit_wait_and_enable_dragging(0.8, c));
    }
}

/// `FruitWeaponScript.WaitAndEnableDragging(seconds, dragScript)` / GrenadeWeaponScript's (same body).
// private IEnumerator WaitAndEnableDragging(float seconds, GHDraggableObject dragScript)
// {
//     yield return new WaitForSeconds(seconds);
//     dragScript.isDraggable = true;
// }
pub async fn fruit_wait_and_enable_dragging(seconds: f32, drag_script: Gc<dyn GHDraggableObjectVirtual>) {
    coroutine::wait_seconds(seconds).await;
    drag_script.m().gh_draggable_object_mut().is_draggable = true;
}

/// `FruitWeaponScript.Update()` body.
pub fn fruit_update<T: FruitWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    ws_update(this);
    let f = this.m().fruit_weapon_script_mut();
    if f.non_explosion_collide_timer > 0.0 {
        f.non_explosion_collide_timer -= time::delta_time();
    }
}

/// `FruitWeaponScript.InitialLaunch(aimPosition, force)` body.
pub fn fruit_initial_launch<T: FruitWeaponScriptVirtual + ?Sized>(this: &Gc<T>, aim_position: Vec3, force: f32) {
    ws_initial_launch(this, aim_position, force);
    let pos = this.weapon_script().base.transform().position();
    GHUtility::play_sound_1(&mut this.weapon_script().creation_sounds.clone(), pos);
}

/// `FruitWeaponScript.OnCollisionEnter(collision)` body (see fruit_weapon_script.rs for the C#).
pub fn fruit_on_collision_enter<T: FruitWeaponScriptVirtual + ?Sized>(this: &Gc<T>, collision: &Collision) {
    let sqr_magnitude = collision.relative_velocity.length_squared();
    let me_pos = || this.weapon_script().base.transform().position();
    if sqr_magnitude >= this.fruit_weapon_script().velocity_to_explode {
        if collision.game_object.tag == "BodyPart" {
            WeaponScript::send_boss_damage_2(this, collision);
            GHUtility::play_sound_1(&mut this.weapon_script().collide_boss_sounds.clone(), me_pos());
            if this.clone().get_current_explosion_prefab().is_some() {
                let mut i_position = (me_pos() + collision.transform().position()) / 2.0;
                i_position.z = -0.7;
                let w = this.weapon_script();
                let (r, f, u) = (w.explosion_radius, w.explosion_force, w.explosion_upward_mult);
                this.clone().do_explosion_1(r, f, u, i_position);
            }
            let mut random_scale = 1.0f32;
            let mut random_pos = 0.3f32;
            if collision.game_object.name == "head" {
                if let Some(h) = this.weapon_script().boss_head.clone() {
                    let hgo = h.body_part().base.game_object();
                    let mut arr = this.fruit_weapon_script().prefab_fruit_remains_on_head.clone();
                    this.clone().show_fruit_remains(&mut arr, hgo.transform.position(), Some(hgo.clone()), random_scale, random_pos);
                }
            } else {
                random_scale = 0.5;
                random_pos = 0.2;
                if let Some(b) = this.weapon_script().boss_body.clone() {
                    let bgo = b.body_part().base.game_object();
                    let mut arr = this.fruit_weapon_script().prefab_fruit_remains_on_body.clone();
                    this.clone().show_fruit_remains(&mut arr, bgo.transform.position(), Some(bgo.clone()), random_scale, random_pos);
                }
            }
            if this.fruit_weapon_script().destory_on_hit {
                this.clone().destroy_weapon_1();
            } else if !this.fruit_weapon_script().can_explode_multiple_times {
                this.m().fruit_weapon_script_mut().velocity_to_explode = 100000.0;
            }
        } else if collision.game_object.name == "Top Wall" || collision.game_object.name == "Left Wall" || collision.game_object.name == "Right Wall" {
            if sqr_magnitude >= this.fruit_weapon_script().velocity_to_explode * 2.0 {
                GHUtility::play_sound_1(&mut this.weapon_script().collide_wall_sounds.clone(), me_pos());
                if this.clone().get_current_explosion_prefab().is_some() {
                    let mut position = me_pos();
                    position.z = -0.7;
                    let w = this.weapon_script();
                    let (r, f, u) = (w.explosion_radius, w.explosion_force, w.explosion_upward_mult);
                    this.clone().do_explosion_1(r, f, u, position);
                }
                if this.fruit_weapon_script().destory_on_hit {
                    this.clone().destroy_weapon_1();
                } else if !this.fruit_weapon_script().can_explode_multiple_times {
                    this.m().fruit_weapon_script_mut().velocity_to_explode = 100000.0;
                }
            }
        } else {
            GHUtility::play_sound_1(&mut this.weapon_script().collide_wall_sounds.clone(), me_pos());
            if this.clone().get_current_explosion_prefab().is_some() {
                let mut position2 = me_pos();
                position2.z = -0.7;
                let w = this.weapon_script();
                let (r, f, u) = (w.explosion_radius, w.explosion_force, w.explosion_upward_mult);
                this.clone().do_explosion_1(r, f, u, position2);
            }
            if this.fruit_weapon_script().destory_on_hit {
                this.clone().destroy_weapon_1();
            } else if !this.fruit_weapon_script().can_explode_multiple_times {
                this.m().fruit_weapon_script_mut().velocity_to_explode = 100000.0;
            }
        }
    } else if sqr_magnitude > 20.0 && this.fruit_weapon_script().non_explosion_collide_timer <= 0.0 {
        let p = this.weapon_script().base.game_object().transform.position();
        GHUtility::play_sound(&mut this.fruit_weapon_script().non_explosion_collide_sound.clone(), p, 0.5);
        this.m().fruit_weapon_script_mut().non_explosion_collide_timer = 0.8;
    }
}

/// `FruitWeaponScript.ShowFruitRemains(...)` body.
// protected virtual void ShowFruitRemains(GameObject[] iFruitRemains, Vector3 iPos, GameObject iObjectToAttach, float randomScale, float randomPos)
// {
//     if (iFruitRemains != null && iFruitRemains.Length != 0)
//     {
//         Vector3 iPosition = new Vector3(Random.Range(iPos.x - randomPos, iPos.x + randomPos), Random.Range(iPos.y - randomPos, iPos.y + randomPos), -1.002f);
//         int num = (int)((float)iFruitRemains.Length * Random.value);
//         GameController.instance.CreateFruitRemains(iFruitRemains[num], iObjectToAttach.transform, iPosition, randomScale);
//     }
// }
pub fn fruit_show_fruit_remains(i_fruit_remains: &[Option<Gc<GameObject>>], i_pos: Vec3, i_object_to_attach: Option<Gc<GameObject>>, random_scale: f32, random_pos: f32) {
    if !i_fruit_remains.is_empty() {
        let x = random::range_f32(i_pos.x - random_pos, i_pos.x + random_pos);
        let y = random::range_f32(i_pos.y - random_pos, i_pos.y + random_pos);
        let i_position = Vec3::new(x, y, -1.002);
        let num = f2i(i_fruit_remains.len() as f32 * random::value());
        let att = i_object_to_attach.map(|g| g.transform.clone());
        gc().create_fruit_remains(i_fruit_remains[num as usize].clone(), att, i_position, random_scale);
    }
}

// ------------------------------------------------------------------ misc shared by several weapons

/// `DetonatableScript component = go.GetComponent<DetonatableScript>()`.
pub fn detonatable(go: &Gc<GameObject>) -> Option<Gc<DetonatableScript>> { go.get_component::<DetonatableScript>() }

/// `tk2dSprite` (or subclass) on an object, as the dyn base the GHTool color API takes.
pub fn tk2d_base_sprite_of(go: &Gc<GameObject>) -> Option<Gc<dyn crate::btb1::assembly_c_sharp::tk2d_base_sprite::tk2dBaseSpriteVirtual>> {
    get_dyn(go, tk2dBaseSprite::dyn_from_slot)
}

/// `go.GetComponent<tk2dSprite>()` (tk2dSprite or a subclass).
pub fn tk2d_sprite_of(go: &Gc<GameObject>) -> Option<Gc<dyn crate::btb1::assembly_c_sharp::tk2d_sprite::tk2dSpriteVirtual>> {
    get_dyn(go, tk2dSprite::dyn_from_slot)
}

// ------------------------------------------------------------------ GrenadeWeaponScript base bodies

/// `GrenadeWeaponScript.Start()` body.
// protected override void Start()
// {
//     base.Start();
//     GHDraggableObject component = base.gameObject.GetComponent<GHDraggableObject>();
//     if (component != null)
//     {
//         component.isDraggable = false;
//         StartCoroutine(WaitAndEnableDragging(DRAG_WAIT_TIME, component));
//     }
// }
pub fn grenade_start<T: GrenadeWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    ws_start(this);
    let go = this.weapon_script().base.game_object();
    let component = get_dyn(&go, GHDraggableObject::dyn_from_slot);
    if let Some(c) = component {
        c.m().gh_draggable_object_mut().is_draggable = false;
        let t = this.grenade_weapon_script().drag_wait_time;
        coroutine::start_coroutine(&this.weapon_script().base, fruit_wait_and_enable_dragging(t, c));
    }
}

/// `GrenadeWeaponScript.Update()` body.
// protected override void Update()
// {
//     base.Update();
//     explosionTimer += Time.deltaTime;
//     if (explosionTimer > explosionTime)
//     {
//         DoExplosionWithDamage(explosionRadius, explosionForce, explosionUpwardMult, base.gameObject.transform.position);
//         explosionTimer = 0f;
//     }
// }
pub fn grenade_update<T: GrenadeWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    ws_update(this);
    this.m().grenade_weapon_script_mut().explosion_timer += time::delta_time();
    if this.grenade_weapon_script().explosion_timer > this.grenade_weapon_script().explosion_time {
        let w = this.weapon_script();
        let (r, f, u) = (w.explosion_radius, w.explosion_force, w.explosion_upward_mult);
        let p = w.base.game_object().transform.position();
        this.clone().do_explosion_with_damage(r, f, u, p);
        this.m().grenade_weapon_script_mut().explosion_timer = 0.0;
    }
}

/// `GrenadeWeaponScript.InitialLaunch(aimPosition, force)` body.
pub fn grenade_initial_launch<T: GrenadeWeaponScriptVirtual + ?Sized>(this: &Gc<T>, aim_position: Vec3, force: f32) {
    ws_initial_launch(this, aim_position, force);
    let pos = this.weapon_script().base.transform().position();
    GHUtility::play_sound_1(&mut this.weapon_script().creation_sounds.clone(), pos);
}

/// The explosion part of `GrenadeWeaponScript.DoExplosionWithDamage` (everything before `DestroyWeapon()`);
/// MiniBombWeaponScript repeats the same lines in its override.
pub fn grenade_explode_with_damage<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_radius: f32, i_power: f32, i_upward_mult: f32, i_position: Vec3) {
    let mut i_position2 = i_position;
    if this.weapon_script().destroy_animation_in_front_of_boss {
        i_position2.z = -0.54;
    }
    let current_explosion_prefab = this.clone().get_current_explosion_prefab();
    if current_explosion_prefab.is_some() {
        gc().instantiate_ps(current_explosion_prefab, i_position2, Quat::IDENTITY);
        if this.weapon_script().explosion_sounds.len() > 0 {
            let p = this.weapon_script().base.transform().position();
            GHUtility::play_sound_1(&mut this.weapon_script().explosion_sounds.clone(), p);
        }
        if this.weapon_script().explosion_force > 1.0 {
            let array = overlap_sphere(i_position, i_radius);
            for collider in array.iter() {
                if !collider.base.is_destroyed() {
                    let component = body_part_of(&collider.game_object());
                    if let Some(c) = &component {
                        if c.body_part().body_part_type == BodyPartType::Body {
                            ws_send_boss_damage_bp(this, component.clone());
                        }
                    }
                    if let Some(r) = col_rb(collider) {
                        add_explosion_force(&r, i_power, i_position, i_radius, i_upward_mult);
                    }
                    WeaponScript::detonate_object(this, Some(collider.game_object()));
                }
            }
        }
    }
}

/// `GrenadeWeaponScript.DoExplosionWithDamage(...)` body.
pub fn grenade_do_explosion_with_damage<T: GrenadeWeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_radius: f32, i_power: f32, i_upward_mult: f32, i_position: Vec3) {
    grenade_explode_with_damage(this, i_radius, i_power, i_upward_mult, i_position);
    this.clone().destroy_weapon_1();
}
/// `WeaponScript.DoExplosion(iRadius, iPower, iUpwardMult, iPosition, collisionGO)` body (overload 1).
// public virtual void DoExplosion(float iRadius, float iPower, float iUpwardMult, Vector3 iPosition, GameObject collisionGO)
// {
//     Vector3 iPosition2 = iPosition;
//     if (destroyAnimationInFrontOfBoss)
//     {
//         iPosition2.z = -0.7f;
//     }
//     if (prefabExplosion != null)
//     {
//         GameObject gameObject = GameController.instance.InstantiatePS(prefabExplosion, iPosition2, Quaternion.identity);
//         if (collisionGO != null && gameObject != null)
//         {
//             gameObject.transform.parent = collisionGO.transform;
//         }
//     }
//     GHUtility.PlaySound(explosionSounds, iPosition);
//     AddForceAndTorque(torqueToOthers, iRadius, iPower, iUpwardMult, iPosition);
//     AddWallRemains(iPosition);
// }
pub fn ws_do_explosion<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_radius: f32, i_power: f32, i_upward_mult: f32, i_position: Vec3, collision_go: Option<Gc<GameObject>>) {
    let mut i_position2 = i_position;
    if this.weapon_script().destroy_animation_in_front_of_boss {
        i_position2.z = -0.7;
    }
    if this.weapon_script().prefab_explosion.is_some() {
        let game_object = gc().instantiate_ps(this.weapon_script().prefab_explosion.clone(), i_position2, Quat::IDENTITY);
        if let (Some(c), Some(g)) = (collision_go.as_ref().filter(|c| !c.destroyed), game_object.as_ref()) {
            set_parent(&g.transform, Some(&c.transform));
        }
    }
    GHUtility::play_sound_1(&mut this.weapon_script().explosion_sounds.clone(), i_position);
    let t = this.weapon_script().torque_to_others;
    WeaponScript::add_force_and_torque(this, t, i_radius, i_power, i_upward_mult, i_position);
    this.clone().add_wall_remains(i_position);
}

// ------------------------------------------------------------------ ArrowWeaponScript base bodies

/// `ArrowWeaponScript.Reset()` body.
pub fn arrow_reset<T: ArrowWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    // base.Reset(): WeaponScript.Reset is empty.
    this.m().weapon_script_mut().last_forever = false;
}

/// `ArrowWeaponScript.DisableFirstWallGrabbingSoon()` coroutine.
pub async fn arrow_disable_first_wall_grabbing_soon<T: ArrowWeaponScriptVirtual + ?Sized>(this: Gc<T>) {
    coroutine::wait_seconds(0.01).await;
    this.m().arrow_weapon_script_mut().first_wall_grabbed = true;
}

/// `ArrowWeaponScript.MakeWeaponLight()` coroutine.
// protected IEnumerator MakeWeaponLight()
// {
//     yield return new WaitForSeconds(0.1f);
//     Object.Destroy(base.gameObject.collider);
// }
pub async fn arrow_make_weapon_light<T: WeaponScriptVirtual + ?Sized>(this: Gc<T>) {
    coroutine::wait_seconds(0.1).await;
    let go = this.weapon_script().base.game_object();
    if let Some(c) = col(&go) {
        scene::destroy_component(&CompSlot::of(&c));
    }
}

/// `ArrowWeaponScript.Start()` body.
pub fn arrow_start<T: ArrowWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    ws_start(this);
    coroutine::start_coroutine(&this.weapon_script().base, arrow_disable_first_wall_grabbing_soon(this.clone()));
}

/// `ArrowWeaponScript.Update()` body.
pub fn arrow_update<T: ArrowWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    ws_update(this);
    this.m().arrow_weapon_script_mut().weapon_timer += time::delta_time();
    if this.arrow_weapon_script().homing_enabled {
        let go = this.weapon_script().base.game_object();
        let r = rb(&go).expect("rigidbody");
        let num = this.arrow_weapon_script().homing_force * time::delta_time() * r.mass;
        let body_pos = this.weapon_script().boss_body.clone().expect("bossBody").body_part().base.transform().position();
        r.add_force(normalized(body_pos - go.transform.position()) * num, ForceMode::Force);
        if !v3_eq(r.velocity, Vec3::ZERO) {
            let mut to = umath3::look_rotation(r.velocity, Vec3::new(0.0, 0.0, -1.0));
            to.x = 0.0;
            to.y = 0.0;
            let from = go.transform.rotation();
            go.transform.m().set_rotation(umath3::slerp_unclamped(from, to, (time::delta_time() * this.arrow_weapon_script().homing_rotate_speed).clamp(0.0, 1.0)));
        }
        if r.velocity.length_squared() > this.arrow_weapon_script().homing_maximum_speed {
            let v = normalized(r.velocity) * this.arrow_weapon_script().homing_maximum_speed;
            r.m().velocity = v;
        }
    }
}

/// `ArrowWeaponScript.InitialLaunch(aimPosition, force)` body.
pub fn arrow_initial_launch<T: ArrowWeaponScriptVirtual + ?Sized>(this: &Gc<T>, aim_position: Vec3, force: f32) {
    let _ = force;
    let mut zero;
    let game_object = this.weapon_script().base.game_object();
    if this.arrow_weapon_script().auto_aim || v3_eq(aim_position, Vec3::ZERO) {
        game_object.m().layer = 11;
        let head_pos = this.weapon_script().boss_head.clone().expect("bossHead").body_part().base.transform().position();
        let body_pos = this.weapon_script().boss_body.clone().expect("bossBody").body_part().base.transform().position();
        let vector = (head_pos - body_pos) * random::value() + body_pos;
        zero = vector - game_object.transform.position();
    } else {
        zero = aim_position - game_object.transform.position();
    }
    let r = rb(&game_object).expect("rigidbody");
    add_force(&r, normalized(zero) * this.weapon_script().initial_force * r.mass);
    let mut rotation = umath3::look_rotation(zero, Vec3::new(0.0, 0.0, -1.0));
    rotation.x = 0.0;
    rotation.y = 0.0;
    game_object.transform.m().set_rotation(rotation);
    GHUtility::play_sound_1(&mut this.weapon_script().creation_sounds.clone(), game_object.transform.position());
    let _ = &mut zero;
}

/// `ArrowWeaponScript.OnCollisionEnter(iCollision)` body (see arrow_weapon_script.rs for the C#).
pub fn arrow_on_collision_enter<T: ArrowWeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_collision: &Collision) {
    if i_collision.game_object.tag == "Launcher" {
        return;
    }
    let mut flag = false;
    let tr = this.weapon_script().base.game_object().transform.clone();
    if !this.arrow_weapon_script().has_attached {
        let mut flag2 = false;
        let mut position = tr.position();
        if i_collision.game_object.tag == "BodyPart" {
            position = (tr.position() + i_collision.transform().position()) / 2.0;
            this.m().arrow_weapon_script_mut().has_stabbed_boss = true;
            WeaponScript::send_boss_damage_2(this, i_collision);
            if this.arrow_weapon_script().will_attach_to_boss {
                flag2 = true;
                set_parent(&tr, Some(&i_collision.transform()));
            }
            GHUtility::play_sound_1(&mut this.weapon_script().collide_boss_sounds.clone(), tr.position());
            let w = this.weapon_script();
            let (r, f, u) = (w.explosion_radius, w.explosion_force, w.explosion_upward_mult);
            this.clone().do_explosion(r, f, u, position, Some(i_collision.game_object.clone()));
        } else if i_collision.game_object.tag == "Wall" {
            if !this.arrow_weapon_script().first_wall_grabbed {
                let a = this.m().arrow_weapon_script_mut();
                a.first_wall_go = Some(i_collision.game_object.clone());
                a.first_wall_grabbed = true;
                flag = true;
            }
            if this.arrow_weapon_script().first_wall_grabbed && this.arrow_weapon_script().first_wall_go.as_ref().map(|g| Gc::ptr_eq(g, &i_collision.game_object)).unwrap_or(false) {
                flag = true;
            }
            if !flag {
                if this.arrow_weapon_script().will_attach_to_wall {
                    flag2 = true;
                    set_parent(&tr, Some(&i_collision.transform()));
                    let w = this.arrow_weapon_script().prefab_ps_wall.clone();
                    this.m().weapon_script_mut().prefab_explosion = w;
                }
                GHUtility::play_sound_1(&mut this.weapon_script().collide_wall_sounds.clone(), tr.position());
                let w = this.weapon_script();
                let (r, f, u) = (w.explosion_radius, w.explosion_force, w.explosion_upward_mult);
                this.clone().do_explosion_1(r, f, u, position);
            }
        } else {
            if this.arrow_weapon_script().will_attach_to_wall {
                flag2 = true;
                set_parent(&tr, Some(&i_collision.transform()));
                let w = this.arrow_weapon_script().prefab_ps_wall.clone();
                this.m().weapon_script_mut().prefab_explosion = w;
            }
            GHUtility::play_sound_1(&mut this.weapon_script().collide_wall_sounds.clone(), tr.position());
            let w = this.weapon_script();
            let (r, f, u) = (w.explosion_radius, w.explosion_force, w.explosion_upward_mult);
            this.clone().do_explosion_1(r, f, u, position);
            crate::info!("explode at other object:{}", i_collision.game_object.name);
        }
        if !flag && flag2 {
            if let Some(r) = rb(&this.weapon_script().base.game_object()) {
                scene::destroy_component(&CompSlot::of(&r));
            }
        }
    }
    if !flag {
        this.m().arrow_weapon_script_mut().has_attached = true;
        if this.arrow_weapon_script().destroy_collider_after_stabbed {
            coroutine::start_coroutine(&this.weapon_script().base, arrow_make_weapon_light(this.clone()));
        }
        if this.weapon_script().will_detonate_other_objects {
            WeaponScript::detonate_object(this, Some(i_collision.game_object.clone()));
        }
        if this.arrow_weapon_script().destroy_after_explosion {
            this.clone().destroy_weapon_1();
        }
    }
}

/// `ArrowWeaponScript.AddWallRemains(iPosition)` body.
pub fn arrow_add_wall_remains<T: ArrowWeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_position: Vec3) {
    if this.arrow_weapon_script().need_to_attack_boss_to_create_remain && this.arrow_weapon_script().has_stabbed_boss {
        ws_add_wall_remains(this, i_position);
    }
}
// ------------------------------------------------------------------ GunWeaponScript base bodies

/// `GunWeaponScript.FireBullet()` body (for `base.FireBullet()` from overrides).
// public virtual void FireBullet()
// {
//     Transform transform = base.gameObject.transform;
//     transform.localRotation = Quaternion.identity;
//     transform.localPosition = new Vector3(MuzzlePosition.y, 0f - MuzzlePosition.x, MuzzlePosition.z);
//     base.gameObject.rigidbody.AddRelativeForce(0f, (0f - initialForce) * base.gameObject.rigidbody.mass, 0f);
//     GHUtility.PlaySound(creationSounds, base.transform.position);
//     StartCoroutine(WaitAndReleaseParent());
// }
pub fn gun_fire_bullet<T: GunWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    let go = this.weapon_script().base.game_object();
    let transform = go.transform.clone();
    transform.m().local_rotation = Quat::IDENTITY;
    let mp = this.gun_weapon_script().muzzle_position;
    transform.m().local_position = Vec3::new(mp.y, 0.0 - mp.x, mp.z);
    let r = rb(&go).expect("rigidbody");
    add_relative_force(&r, Vec3::new(0.0, (0.0 - this.weapon_script().initial_force) * r.mass, 0.0));
    GHUtility::play_sound_1(&mut this.weapon_script().creation_sounds.clone(), go.transform.position());
    coroutine::start_coroutine(&this.weapon_script().base, GunWeaponScript::wait_and_release_parent(this.clone()));
}

/// `GunWeaponScript.OnCollisionEnter(iCollision)` body (see gun_weapon_script.rs for the C#).
pub fn gun_on_collision_enter<T: GunWeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_collision: &Collision) {
    if i_collision.game_object.tag == "Launcher" {
        return;
    }
    let mut flag = false;
    let tr = this.weapon_script().base.game_object().transform.clone();
    if !this.arrow_weapon_script().has_attached {
        let mut flag2 = false;
        let mut position = tr.position();
        if i_collision.game_object.tag == "BodyPart" {
            position = (tr.position() + i_collision.transform().position()) / 2.0;
            this.m().arrow_weapon_script_mut().has_stabbed_boss = true;
            WeaponScript::send_boss_damage_2(this, i_collision);
            if this.arrow_weapon_script().will_attach_to_boss {
                flag2 = true;
                set_parent(&tr, Some(&i_collision.transform()));
            }
            GHUtility::play_sound_1(&mut this.weapon_script().collide_boss_sounds.clone(), tr.position());
            let w = this.weapon_script();
            let (r, f, u) = (w.explosion_radius, w.explosion_force, w.explosion_upward_mult);
            <T as GunWeaponScriptVirtual>::do_explosion(this.clone(), r, f, u, position, false);
        } else if i_collision.game_object.tag == "Wall" {
            if !this.arrow_weapon_script().first_wall_grabbed {
                let a = this.m().arrow_weapon_script_mut();
                a.first_wall_go = Some(i_collision.game_object.clone());
                a.first_wall_grabbed = true;
                flag = true;
            }
            if this.arrow_weapon_script().first_wall_grabbed && this.arrow_weapon_script().first_wall_go.as_ref().map(|g| Gc::ptr_eq(g, &i_collision.game_object)).unwrap_or(false) {
                flag = true;
            }
            if !flag {
                if this.arrow_weapon_script().will_attach_to_wall {
                    flag2 = true;
                    set_parent(&tr, Some(&i_collision.transform()));
                    let w = this.arrow_weapon_script().prefab_ps_wall.clone();
                    this.m().weapon_script_mut().prefab_explosion = w;
                }
                GHUtility::play_sound_1(&mut this.weapon_script().collide_wall_sounds.clone(), tr.position());
                let w = this.weapon_script();
                let (r, f, u) = (w.explosion_radius, w.explosion_force, w.explosion_upward_mult);
                <T as GunWeaponScriptVirtual>::do_explosion(this.clone(), r, f, u, position, true);
            }
        } else {
            if this.arrow_weapon_script().will_attach_to_wall {
                flag2 = true;
                set_parent(&tr, Some(&i_collision.transform()));
                let w = this.arrow_weapon_script().prefab_ps_wall.clone();
                this.m().weapon_script_mut().prefab_explosion = w;
            }
            GHUtility::play_sound_1(&mut this.weapon_script().collide_wall_sounds.clone(), tr.position());
            let w = this.weapon_script();
            let (r, f, u) = (w.explosion_radius, w.explosion_force, w.explosion_upward_mult);
            <T as GunWeaponScriptVirtual>::do_explosion(this.clone(), r, f, u, position, true);
            crate::info!("explode at other object:{}", i_collision.game_object.name);
        }
        if !flag && flag2 {
            if let Some(r) = rb(&this.weapon_script().base.game_object()) {
                scene::destroy_component(&CompSlot::of(&r));
            }
        }
    }
    if !flag {
        this.m().arrow_weapon_script_mut().has_attached = true;
        if this.arrow_weapon_script().destroy_collider_after_stabbed {
            coroutine::start_coroutine(&this.weapon_script().base, arrow_make_weapon_light(this.clone()));
        }
        if this.weapon_script().will_detonate_other_objects {
            WeaponScript::detonate_object(this, Some(i_collision.game_object.clone()));
        }
        if this.arrow_weapon_script().destroy_after_explosion {
            this.clone().destroy_weapon_1();
        }
    }
}

/// `Resources.Load(path) as GameObject`: the prefab asset copy's root (instantiate it with `instantiate0`).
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
/// `transform.RotateAroundLocal(axis, angle)` (Unity 4, obsolete): local rotation times an axis rotation by
/// `angle` in RADIANS (the old Quaternion.AxisAngle convention), not degrees.
pub fn rotate_around_local(t: &Gc<Transform>, axis: Vec3, angle: f32) {
    let q = Quat::from_axis_angle(axis.normalize_or_zero(), angle);
    let lr = t.local_rotation;
    t.m().local_rotation = lr * q;
}
/// `transform.Translate(x, y, z)` (Space.Self): position += TransformDirection(d) (world rotation, no scale).
pub fn translate_self(t: &Gc<Transform>, d: Vec3) {
    let p = t.position() + t.rotation() * d;
    t.m().set_position(p);
}

/// `transform.Rotate(axis, angle)` (Space.Self, degrees): localRotation * AngleAxis(angle, axis).
pub fn rotate_axis(t: &Gc<Transform>, axis: Vec3, angle_deg: f32) {
    let q = Quat::from_axis_angle(normalized(axis), angle_deg.to_radians());
    let lr = t.local_rotation;
    t.m().local_rotation = lr * q;
}
/// `(SphereCollider)GetComponent("SphereCollider")`: the first Collider of sphere shape.
pub fn sphere_collider(go: &Gc<GameObject>) -> Option<Gc<Collider>> {
    go.get_components::<Collider>().into_iter().find(|c| c.is_sphere())
}

/// `transform.rotation * sphereCollider.center + sphereCollider.transform.position` (the pitchfork/shaver tip).
pub fn sphere_tip(go: &Gc<GameObject>) -> Vec3 {
    let sc = sphere_collider(go).expect("SphereCollider");
    go.transform.rotation() * sc.center() + sc.game_object().transform.position()
}

/// `GetComponent<BoxCollider>()`: the first Collider of box shape.
pub fn box_collider(go: &Gc<GameObject>) -> Option<Gc<Collider>> {
    go.get_components::<Collider>().into_iter().find(|c| c.is_box())
}

/// `boxCollider.size`.
pub fn box_size(c: &Gc<Collider>) -> Vec3 {
    match c.shape { physics::ColliderShape::Box { size, .. } => size, _ => Vec3::ZERO }
}

/// `boxCollider.size = v`.
pub fn set_box_size(c: &Gc<Collider>, v: Vec3) {
    if let physics::ColliderShape::Box { size, .. } = &mut c.m().shape { *size = v; }
}

/// `x.GetComponent<GHDraggableObject>()` (GHDraggableObject or a subclass).
pub fn dragger_of(go: &Gc<GameObject>) -> Option<Gc<dyn GHDraggableObjectVirtual>> { get_dyn(go, GHDraggableObject::dyn_from_slot) }

/// `bodyPart.gameObject` for a boss body part reference.
pub fn bp_go(bp: &Option<Gc<dyn BodyPartVirtual>>) -> Gc<GameObject> {
    bp.as_ref().expect("body part").body_part().base.game_object()
}

/// Unity `bodyPart != null` (false once destroyed).
pub fn bp_alive(bp: &Option<Gc<dyn BodyPartVirtual>>) -> bool {
    bp.as_ref().map(|b| !b.body_part().base.is_destroyed()).unwrap_or(false)
}

/// `Input.acceleration` (device accelerometer, in g): what the host reports (engine/input.rs ExtInput); zero
/// on a host without an accelerometer, as Unity on a desktop.
pub fn input_acceleration() -> Vec3 { crate::engine::input::acceleration() }

/// `Input.GetKey(name)` (debug keys in isTestMode): the host keyboard (PC; never on the Wii U).
pub fn get_key(key: &str) -> bool { crate::engine::input::get_key_named(key) }

/// Unity 4 `Vector3.ToString()`: `"({0:F1}, {1:F1}, {2:F1})"`.
pub fn v3_to_string(v: Vec3) -> String {
    use crate::engine::clr::f32_fixed;
    format!("({}, {}, {})", f32_fixed(v.x, 1), f32_fixed(v.y, 1), f32_fixed(v.z, 1))
}

/// `Camera.main.WorldToScreenPoint(p)`.
pub fn world_to_screen_point(p: Vec3) -> Vec3 {
    crate::engine::render::Camera::main().expect("Camera.main").world_to_screen_point(p)
}
// `StartCoroutine("Name", arg)` / `StopCoroutine("Name")` (string-named coroutines): engine/coroutine.rs keeps
// the name on the coroutine.

/// `StartCoroutine("Name", arg)` started as `id` on `owner`: gives it the name (for a later `StopCoroutine(name)`).
pub fn named_coroutine_add(owner: &scene::Base, name: &'static str, id: coroutine::CoroutineId) {
    let _ = owner;
    coroutine::set_coroutine_name(id, name);
}

/// `StopCoroutine("name")` on `owner`: stops every coroutine started on it under that name.
pub fn stop_named_coroutine(owner: &scene::Base, name: &str) { coroutine::stop_coroutine_named(owner, name); }