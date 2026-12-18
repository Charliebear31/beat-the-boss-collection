//! Helpers for job q4 (BTB2 weapons: WeaponScript / WeaponManager families) that exist nowhere else in btb2:
//! - Unity object helpers (destroyed checks, GetComponent of a class with subclasses, Instantiate, Unity 4
//!   `go.rigidbody` / `particleEmitter` shortcuts);
//! - C# multicast delegates (Delegate.Combine / Delegate.Remove) over the `Option<Rc<dyn Fn..>>` delegate types,
//!   with C# equality (same target object + same method) through `bound`;
//! - base-class bodies of virtual methods of classes owned by other jobs that q4's subclasses call as
//!   `base.X()` or inherit (Rust traits cannot call an overridden default): see the `---- base bodies` part.

use std::any::Any;
use std::cell::RefCell;
use std::collections::HashMap;
use std::rc::{Rc, Weak};

use crate::btb2::unity_compat as uc;
use crate::btb2::assembly_c_sharp::body_part::{BodyPart, BodyPartVirtual};
use crate::btb2::assembly_c_sharp::boss_script::BossScriptVirtual;
use crate::btb2::assembly_c_sharp::game_model::GameModel;
use crate::btb2::assembly_c_sharp::play_scene::PlayScene;
use crate::btb2::assembly_c_sharp::tk2d_sprite::{tk2dSprite, tk2dSpriteVirtual};
use crate::btb2::assembly_c_sharp::weapon_manager::{WeaponManager, WeaponManagerVirtual};
use crate::btb2::assembly_c_sharp::weapon_script::{WeaponScript, WeaponScriptVirtual};
use crate::engine::physics::{self, Collider, ForceMode, Rigidbody};
use crate::engine::scene::{self, Base, CompSlot, GameObject, Transform};
use crate::engine::{coroutine, Gc, Quat, Vec3};

// ------------------------------------------------------------------ singletons

/// `PlayScene.instance`.
pub fn ps() -> Gc<PlayScene> { PlayScene::instance().expect("PlayScene.instance") }
/// `GameModel.instance`.
pub fn gm() -> Gc<GameModel> { GameModel::instance().expect("GameModel.instance") }
/// `PlayScene.instance.GetBoss()`.
pub fn boss() -> Option<Gc<dyn BossScriptVirtual>> { ps().get_boss() }
/// `GameModel.instance.serverVars.isInReview`.
pub fn is_in_review() -> bool { gm().server_vars().map(|v| v.is_in_review).unwrap_or(false) }

// ------------------------------------------------------------------ Unity object helpers

/// C# `go != null` for a GameObject reference (false once destroyed).
pub fn alive(go: &Option<Gc<GameObject>>) -> bool { go.as_ref().map(|g| !g.destroyed).unwrap_or(false) }
pub fn go_alive(go: &Gc<GameObject>) -> bool { !go.destroyed }
/// C# `component != null`.
pub fn comp_alive<T: ?Sized + scene::Component>(c: &Option<Gc<T>>) -> bool { c.as_ref().map(|c| !c.base().is_destroyed()).unwrap_or(false) }
/// C# `bodyPart != null` for a `Gc<dyn BodyPartVirtual>`.
pub fn bp_alive(b: &Option<Gc<dyn BodyPartVirtual>>) -> bool { b.as_ref().map(|b| !b.body_part().base.is_destroyed()).unwrap_or(false) }
pub fn ws_alive(w: &Option<Gc<dyn WeaponScriptVirtual>>) -> bool { w.as_ref().map(|w| !w.weapon_script().base.is_destroyed()).unwrap_or(false) }
pub fn boss_alive(b: &Option<Gc<dyn BossScriptVirtual>>) -> bool { b.as_ref().map(|b| !b.boss_script().base.is_destroyed()).unwrap_or(false) }

/// `GetComponent<X>()` where X has subclasses (`X::dyn_from_slot`).
pub fn get_dyn<D: ?Sized>(go: &Gc<GameObject>, conv: fn(&CompSlot) -> Option<Gc<D>>) -> Option<Gc<D>> {
    for s in go.comps.iter() {
        if s.c.base().is_destroyed() { continue; }
        if let Some(g) = conv(s) { return Some(g); }
    }
    None
}
/// `GetComponentsInChildren<X>(includeInactive)` where X has subclasses.
pub fn get_dyn_in_children<D: ?Sized>(go: &Gc<GameObject>, include_inactive: bool, conv: fn(&CompSlot) -> Option<Gc<D>>) -> Vec<Gc<D>> {
    let mut out = Vec::new();
    fn walk<D: ?Sized>(t: &Gc<Transform>, include_inactive: bool, conv: fn(&CompSlot) -> Option<Gc<D>>, out: &mut Vec<Gc<D>>) {
        let go = t.game_object();
        if !include_inactive && !go.active_in_hierarchy() { return; }
        for s in go.comps.iter() {
            if s.c.base().is_destroyed() { continue; }
            if let Some(g) = conv(s) { out.push(g); }
        }
        for c in t.children.clone().iter() { walk(c, include_inactive, conv, out); }
    }
    walk(&go.transform, include_inactive, conv, &mut out);
    out
}
pub fn get_dyn_in_children_first<D: ?Sized>(go: &Gc<GameObject>, include_inactive: bool, conv: fn(&CompSlot) -> Option<Gc<D>>) -> Option<Gc<D>> {
    get_dyn_in_children(go, include_inactive, conv).into_iter().next()
}
pub fn body_part_of(go: &Gc<GameObject>) -> Option<Gc<dyn BodyPartVirtual>> { get_dyn(go, BodyPart::dyn_from_slot) }
pub fn weapon_script_of(go: &Gc<GameObject>) -> Option<Gc<dyn WeaponScriptVirtual>> { get_dyn(go, WeaponScript::dyn_from_slot) }
pub fn weapon_manager_of(go: &Gc<GameObject>) -> Option<Gc<dyn WeaponManagerVirtual>> { get_dyn(go, WeaponManager::dyn_from_slot) }
pub fn tk2d_sprite(go: &Gc<GameObject>) -> Option<Gc<dyn tk2dSpriteVirtual>> { get_dyn(go, tk2dSprite::dyn_from_slot) }

/// The slot of the component `rc` (from `into_any_rc`) on `go`.
pub fn slot_of_rc(go: &Gc<GameObject>, rc: &Rc<dyn Any>) -> Option<CompSlot> {
    let a = Rc::as_ptr(rc) as *const u8 as usize;
    go.comps.iter().find(|s| Rc::as_ptr(&s.any) as *const u8 as usize == a).cloned()
}
/// `this` of a WeaponScript base method as the `WeaponScript` reference C# passes around.
pub fn ws_dyn<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>) -> Gc<dyn WeaponScriptVirtual> {
    let any: &dyn Any = this;
    if let Some(g) = any.downcast_ref::<Gc<dyn WeaponScriptVirtual>>() { return g.clone(); }
    let rc = this.clone().into_any_rc();
    let go = this.weapon_script().base.game_object();
    slot_of_rc(&go, &rc).and_then(|s| WeaponScript::dyn_from_slot(&s)).expect("WeaponScript on its GameObject")
}
/// `this` of a WeaponManager base method as a `WeaponManager` reference.
pub fn wm_dyn<T: WeaponManagerVirtual + ?Sized>(this: &Gc<T>) -> Gc<dyn WeaponManagerVirtual> {
    let any: &dyn Any = this;
    if let Some(g) = any.downcast_ref::<Gc<dyn WeaponManagerVirtual>>() { return g.clone(); }
    let rc = this.clone().into_any_rc();
    let go = this.weapon_manager().base.game_object();
    slot_of_rc(&go, &rc).and_then(|s| WeaponManager::dyn_from_slot(&s)).expect("WeaponManager on its GameObject")
}

/// Unity 4 `go.rigidbody` (GetComponent<Rigidbody>() on the object itself).
pub fn rb(go: &Gc<GameObject>) -> Option<Gc<Rigidbody>> { go.get_component::<Rigidbody>().filter(|r| !r.base.is_destroyed()) }
/// `go.rigidbody` where the C# dereferences it without a check.
pub fn rbx(go: &Gc<GameObject>) -> Gc<Rigidbody> { rb(go).expect("rigidbody") }
/// Unity 4 `go.collider`.
pub fn col(go: &Gc<GameObject>) -> Option<Gc<Collider>> { go.get_component::<Collider>().filter(|c| !c.base.is_destroyed()) }
/// Unity 4 `collider.rigidbody` (the collider's own GameObject's Rigidbody).
/// Unity 4 Component.rigidbody = GetComponent<Rigidbody>() on that object only (not attachedRigidbody, which
/// also finds a parent's body: that pushed compound bodies once per child collider).
pub fn col_rb(c: &Gc<Collider>) -> Option<Gc<Rigidbody>> { rb(&c.game_object()) }

pub fn add_force(r: &Gc<Rigidbody>, f: Vec3) { r.add_force(f, ForceMode::Force) }
pub fn add_force_mode(r: &Gc<Rigidbody>, f: Vec3, m: ForceMode) { r.add_force(f, m) }
pub fn add_torque(r: &Gc<Rigidbody>, t: Vec3) { r.add_torque(t, ForceMode::Force) }
pub fn add_relative_force(r: &Gc<Rigidbody>, f: Vec3) { r.add_relative_force(f, ForceMode::Force) }
pub fn add_relative_torque(r: &Gc<Rigidbody>, t: Vec3) { r.add_relative_torque(t, ForceMode::Force) }
pub fn add_explosion_force(r: &Gc<Rigidbody>, force: f32, pos: Vec3, radius: f32, upwards: f32) { r.add_explosion_force(force, pos, radius, upwards, ForceMode::Force) }

/// `Physics.OverlapSphere(p, r)` (all layers).
pub fn overlap_sphere(p: Vec3, r: f32) -> Vec<Gc<Collider>> {
    physics::overlap_sphere(p, r, physics::ALL_LAYERS, physics::QueryTriggerInteraction::UseGlobal)
}

/// `Object.Instantiate(go)`.
pub fn instantiate(prefab: &Option<Gc<GameObject>>) -> Option<Gc<GameObject>> {
    let p = prefab.as_ref()?;
    if uc::prefab_of(p.addr()).is_some() { return uc::instantiate(p); }
    Some(scene::instantiate_live(p, None, None, true).0)
}
/// `Object.Instantiate(go, pos, rot)`.
pub fn instantiate_at(prefab: &Option<Gc<GameObject>>, pos: Vec3, rot: Quat) -> Option<Gc<GameObject>> {
    let p = prefab.as_ref()?;
    if uc::prefab_of(p.addr()).is_some() { return uc::instantiate_at(p, pos, rot, None); }
    Some(scene::instantiate_live(p, None, Some((pos, rot)), true).0)
}
/// `Object.Destroy(go)`.
pub fn destroy(go: &Option<Gc<GameObject>>) { if let Some(g) = go { scene::destroy(g); } }
/// `Object.Destroy(go, t)`.
pub fn destroy_after(go: &Option<Gc<GameObject>>, t: f32) { if let Some(g) = go { scene::destroy_after(g, t); } }
/// `Object.Destroy(component)`.
pub fn destroy_comp<T: scene::Component>(c: &Gc<T>) { scene::destroy_component(&CompSlot::of(c)); }
/// `transform.parent = p`.
pub fn set_parent(t: &Gc<Transform>, p: Option<&Gc<Transform>>) { scene::set_parent(t, p, true) }

/// `gameObject.active = v` (Unity 4: this object only).
pub fn set_active(go: &Gc<GameObject>, v: bool) { scene::set_active(go, v) }
/// `gameObject.SetActiveRecursively(v)` (Unity 4: the whole tree).
pub fn set_active_recursively(go: &Gc<GameObject>, v: bool) {
    fn walk(t: &Gc<Transform>, v: bool) {
        for c in t.children.clone().iter() { walk(c, v); }
        scene::set_active(&t.game_object(), v);
    }
    walk(&go.transform, v);
}

// ------------------------------------------------------------------ math

pub fn v3_eq(a: Vec3, b: Vec3) -> bool { (a - b).length_squared() < 9.999_999_4e-11 }
pub fn normalized(v: Vec3) -> Vec3 { let m = v.length(); if m > 1e-5 { v / m } else { Vec3::ZERO } }
/// `q.x = 0; q.y = 0;` on a Quaternion copy (no renormalisation, like the C# struct edit).
pub fn zero_xy(q: Quat) -> Quat { Quat::from_xyzw(0.0, 0.0, q.z, q.w) }
pub fn look_rotation(f: Vec3, up: Vec3) -> Quat { crate::engine::umath3::look_rotation(f, up) }
pub fn euler(x: f32, y: f32, z: f32) -> Quat { crate::engine::umath3::euler(Vec3::new(x, y, z)) }
pub fn angle_axis(deg: f32, axis: Vec3) -> Quat { crate::engine::umath3::angle_axis(deg, axis) }
pub fn f2i(f: f32) -> i32 { crate::engine::clr::f32_to_i32(f) }

// ------------------------------------------------------------------ coroutines by name

/// `StartCoroutine("Name")` / `StartCoroutine(Name())` that a later `StopCoroutine("Name")` can stop.
pub fn start_named(owner: &Base, name: &str, fut: impl std::future::Future<Output = ()> + 'static) {
    coroutine::start_coroutine_named(owner, name, fut);
}
pub fn stop_named(owner: &Base, name: &str) { coroutine::stop_coroutine_named(owner, name); }
pub fn start(owner: &Base, fut: impl std::future::Future<Output = ()> + 'static) { coroutine::start_coroutine(owner, fut); }

// ------------------------------------------------------------------ multicast delegates

thread_local! {
    /// Combined delegate (by address) -> (weak handle, invocation list) as `Box<(Weak<D>, Vec<Rc<D>>)>`.
    static MULTICAST: RefCell<HashMap<usize, Box<dyn Any>>> = RefCell::new(HashMap::new());
    /// (target address, method) -> the delegate value made for it (`Box<(Rc<D>, alive-check)>`).
    static BOUND: RefCell<HashMap<(usize, &'static str), Box<dyn Any>>> = RefCell::new(HashMap::new());
}

fn rc_addr<D: ?Sized>(d: &Rc<D>) -> usize { Rc::as_ptr(d) as *const u8 as usize }

/// `new Delegate(target.Method)`: one delegate value per (target, method), so `Delegate.Remove` with a new
/// `new Delegate(target.Method)` finds the one `Delegate.Combine` added (C# delegate equality).
/// `alive` tells whether the target the cached value was made for still exists (its address may be reused).
pub fn bound<D: ?Sized + 'static>(target: usize, method: &'static str, alive: Rc<dyn Fn() -> bool>, make: impl FnOnce() -> Rc<D>) -> Rc<D> {
    let hit = BOUND.with(|b| {
        let b = b.borrow();
        b.get(&(target, method)).and_then(|x| x.downcast_ref::<(Rc<D>, Rc<dyn Fn() -> bool>)>()).and_then(|(d, a)| if a() { Some(d.clone()) } else { None })
    });
    if let Some(d) = hit { return d; }
    let d = make();
    BOUND.with(|b| b.borrow_mut().insert((target, method), Box::new((d.clone(), alive)) as Box<dyn Any>));
    d
}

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
/// Entries match when they are the same `Rc` (`bound` gives one per target + method, as C# compares them).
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

use crate::btb2::assembly_c_sharp::boss_id::BossID;
use crate::btb2::assembly_c_sharp::weapon_id::WeaponID;
use crate::btb2::assembly_c_sharp::weapon_level::WeaponLevel;

pub type BossDeathFn = dyn Fn(bool, BossID, WeaponID, Option<Gc<dyn BodyPartVirtual>>);
pub fn make_boss_death(v: Vec<Rc<BossDeathFn>>) -> Rc<BossDeathFn> {
    Rc::new(move |a: bool, b: BossID, c: WeaponID, d: Option<Gc<dyn BodyPartVirtual>>| { for f in v.iter() { f(a, b.clone(), c.clone(), d.clone()); } })
}
pub type DestroyWeaponFn = dyn Fn(Option<Gc<dyn WeaponScriptVirtual>>);
pub fn make_destroy_weapon(v: Vec<Rc<DestroyWeaponFn>>) -> Rc<DestroyWeaponFn> {
    Rc::new(move |a: Option<Gc<dyn WeaponScriptVirtual>>| { for f in v.iter() { f(a.clone()); } })
}
pub type WeaponLevelFn = dyn Fn(WeaponLevel);
pub fn make_weapon_level(v: Vec<Rc<WeaponLevelFn>>) -> Rc<WeaponLevelFn> {
    Rc::new(move |a: WeaponLevel| { for f in v.iter() { f(a.clone()); } })
}

/// The bound `WeaponManager.bossDeathHandler` of a manager (one value per manager, see `bound`).
pub fn wm_boss_death_handler<T: WeaponManagerVirtual + ?Sized>(this: &Gc<T>) -> Rc<BossDeathFn> {
    let w = this.downgrade();
    let w2 = this.downgrade();
    bound(this.addr(), "bossDeathHandler", Rc::new(move || w2.upgrade().is_some()), move || {
        Rc::new(move |a: bool, b: BossID, c: WeaponID, d: Option<Gc<dyn BodyPartVirtual>>| {
            if let Some(t) = w.upgrade() { t.boss_death_handler(a, b, c, d); }
        }) as Rc<BossDeathFn>
    })
}
/// The bound `WeaponManager.DestroyWeaponHandler` of a manager.
pub fn wm_destroy_weapon_handler<T: WeaponManagerVirtual + ?Sized>(this: &Gc<T>) -> Rc<DestroyWeaponFn> {
    let w = this.downgrade();
    let w2 = this.downgrade();
    bound(this.addr(), "DestroyWeaponHandler", Rc::new(move || w2.upgrade().is_some()), move || {
        Rc::new(move |a: Option<Gc<dyn WeaponScriptVirtual>>| {
            if let Some(t) = w.upgrade() { t.destroy_weapon_handler(a); }
        }) as Rc<DestroyWeaponFn>
    })
}
/// The bound `WeaponManager.UpdatedWeaponLevelHandler` of a manager.
pub fn wm_updated_weapon_level_handler<T: WeaponManagerVirtual + ?Sized>(this: &Gc<T>) -> Rc<WeaponLevelFn> {
    let w = this.downgrade();
    let w2 = this.downgrade();
    bound(this.addr(), "UpdatedWeaponLevelHandler", Rc::new(move || w2.upgrade().is_some()), move || {
        Rc::new(move |a: WeaponLevel| {
            if let Some(t) = w.upgrade() { WeaponManager::updated_weapon_level_handler(&t, a); }
        }) as Rc<WeaponLevelFn>
    })
}

// ------------------------------------------------------------------ legacy particles (Unity 4 ParticleEmitter)

/// `particleEmitter.emit = v` on a `uc::ParticleEmitter` reference.
/// ENGINE-GAP: btb2's `uc::ParticleEmitter` is still an opaque stub (the btb2-engine job points it at
/// engine::legacy_particles::ParticleEmitter); this finds the engine emitter on the same GameObject.
pub fn pe_set_emit(pe: &Gc<uc::ParticleEmitter>, v: bool) {
    if let Some(e) = pe.base.game_object().get_component::<crate::engine::legacy_particles::ParticleEmitter>() { e.m().emit = v; }
}
/// `particleEmitter.emit` (read).
pub fn pe_emit_get(pe: &Gc<uc::ParticleEmitter>) -> bool {
    pe.base.game_object().get_component::<crate::engine::legacy_particles::ParticleEmitter>().map(|e| e.emit).unwrap_or(false)
}
/// `go.particleEmitter.emit = v` (Unity 4 shortcut property on the GameObject).
pub fn go_set_emit(go: &Gc<GameObject>, v: bool) {
    if let Some(e) = go.get_component::<crate::engine::legacy_particles::ParticleEmitter>() { e.m().emit = v; }
}
/// `particleEmitter.Emit()`.
pub fn pe_emit(pe: &Gc<uc::ParticleEmitter>) {
    if let Some(e) = pe.base.game_object().get_component::<crate::engine::legacy_particles::ParticleEmitter>() { e.emit(); }
}
/// `particleEmitter.Emit(n)`.
pub fn pe_emit_count(pe: &Gc<uc::ParticleEmitter>, n: i32) {
    if let Some(e) = pe.base.game_object().get_component::<crate::engine::legacy_particles::ParticleEmitter>() { e.emit_count(n); }
}
/// `go.GetComponent<ParticleEmitter>()` as the btb2 type.
pub fn pe_of(go: &Gc<GameObject>) -> Option<Gc<uc::ParticleEmitter>> { go.get_component::<uc::ParticleEmitter>() }

// ------------------------------------------------------------------ small engine helpers

/// `transform.Rotate(axis, angle)` (Space.Self).
pub fn rotate_axis(t: &Gc<Transform>, axis: Vec3, angle: f32) {
    let q = t.local_rotation * angle_axis(angle, axis);
    t.m().local_rotation = q;
}
/// `transform.Rotate(x, y, z)` (Space.Self).
pub fn rotate_xyz(t: &Gc<Transform>, x: f32, y: f32, z: f32) { t.m().rotate_euler(Vec3::new(x, y, z)); }
/// `behaviour.enabled = v` / `collider.enabled = v`.
pub fn set_enabled<T: scene::Component>(c: &Gc<T>, v: bool) {
    let d: Gc<dyn scene::Component> = c.clone();
    scene::set_enabled(&d, v);
}
/// `PlayScene.instance.GetCurrentStage().transform`.
pub fn stage_transform() -> Gc<Transform> {
    use crate::btb2::assembly_c_sharp::stage_script::StageScriptVirtual;
    ps().get_current_stage().expect("GetCurrentStage()").stage_script().base.transform()
}
/// `boss.head.transform`.
pub fn boss_head_t(b: &Gc<dyn BossScriptVirtual>) -> Gc<Transform> { b.boss_script().head.clone().expect("boss.head").body_part().base.transform() }
/// `boss.body.transform`.
pub fn boss_body_t(b: &Gc<dyn BossScriptVirtual>) -> Gc<Transform> { b.boss_script().body.clone().expect("boss.body").body_part().base.transform() }
/// `Mathf.Pow`.
pub fn powf(x: f32, y: f32) -> f32 { (x as f64).powf(y as f64) as f32 }
/// `Quaternion.Slerp`.
pub fn slerp(a: Quat, b: Quat, t: f32) -> Quat { crate::engine::umath3::quat_slerp(a, b, t) }
/// `Quaternion.eulerAngles`.
pub fn euler_angles(q: Quat) -> Vec3 { crate::engine::umath3::euler_angles(q) }

/// A bound `UpdatedWeaponLevelDelegate` for `target.method` (one value per target + method, see `bound`).
pub fn bound_level<T: ?Sized + 'static>(this: &Gc<T>, method: &'static str, f: fn(&Gc<T>, WeaponLevel)) -> Rc<WeaponLevelFn> {
    let w = this.downgrade();
    let w2 = this.downgrade();
    bound(this.addr(), method, Rc::new(move || w2.upgrade().is_some()), move || {
        Rc::new(move |a: WeaponLevel| { if let Some(t) = w.upgrade() { f(&t, a); } }) as Rc<WeaponLevelFn>
    })
}
/// A bound `BossScript.BossDeathDelegate` for `target.method`.
pub fn bound_boss_death<T: ?Sized + 'static>(this: &Gc<T>, method: &'static str, f: fn(&Gc<T>, bool, BossID, WeaponID, Option<Gc<dyn BodyPartVirtual>>)) -> Rc<BossDeathFn> {
    let w = this.downgrade();
    let w2 = this.downgrade();
    bound(this.addr(), method, Rc::new(move || w2.upgrade().is_some()), move || {
        Rc::new(move |a: bool, b: BossID, c: WeaponID, d: Option<Gc<dyn BodyPartVirtual>>| { if let Some(t) = w.upgrade() { f(&t, a, b, c, d); } }) as Rc<BossDeathFn>
    })
}
/// A bound `WeaponScript.DestroyWeaponDelegate` for `target.method`.
pub fn bound_destroy_weapon<T: ?Sized + 'static>(this: &Gc<T>, method: &'static str, f: fn(&Gc<T>, Option<Gc<dyn WeaponScriptVirtual>>)) -> Rc<DestroyWeaponFn> {
    let w = this.downgrade();
    let w2 = this.downgrade();
    bound(this.addr(), method, Rc::new(move || w2.upgrade().is_some()), move || {
        Rc::new(move |a: Option<Gc<dyn WeaponScriptVirtual>>| { if let Some(t) = w.upgrade() { f(&t, a); } }) as Rc<DestroyWeaponFn>
    })
}

// ------------------------------------------------------------------ base-class override bodies
// Overrides declared in base classes owned by other porting jobs. C# subclasses inherit them; Rust trait
// impls do not, so the skeleton asks to copy the body: these are those copies, ported from the C# in the
// base class's file (one copy shared by every q4 subclass).

use crate::btb2::assembly_c_sharp::arrow_weapon_script::{ArrowWeaponScript, ArrowWeaponScriptVirtual};
use crate::btb2::assembly_c_sharp::body_part_type::BodyPartType;
use crate::btb2::assembly_c_sharp::boss_script::BossScript;
use crate::btb2::assembly_c_sharp::draggable_object::DraggableObject;
use crate::btb2::assembly_c_sharp::fps_weapon_manager::{FPSWeaponManager, FPSWeaponManagerVirtual};
use crate::btb2::assembly_c_sharp::fps_weapon_movement_type::FPSWeaponMovementType;
use crate::btb2::assembly_c_sharp::fps_weapon_script::FPSWeaponScriptVirtual;
use crate::btb2::assembly_c_sharp::gh_const::GHConst;
use crate::btb2::assembly_c_sharp::gh_tool::GHTool;
use crate::btb2::assembly_c_sharp::grenade_weapon_script::{GrenadeWeaponScript, GrenadeWeaponScriptVirtual};
use crate::btb2::assembly_c_sharp::gun_weapon_manager::GunWeaponManagerVirtual;
use crate::btb2::assembly_c_sharp::gun_weapon_script::GunWeaponScriptVirtual;
use crate::btb2::assembly_c_sharp::hero_sword_weapon_script::{HeroSwordWeaponScript, HeroSwordWeaponScriptVirtual};
use crate::btb2::assembly_c_sharp::melee_weapon_script::{MeleeWeaponScript, MeleeWeaponScriptVirtual};
use crate::btb2::assembly_c_sharp::point_towards_boss_action_melee_weapon::{PointTowardsBossActionMeleeWeapon, PointTowardsBossActionMeleeWeaponVirtual};
use crate::btb2::assembly_c_sharp::shard_maker_weapon_script::ShardMakerWeaponScriptVirtual;
use crate::btb2::assembly_c_sharp::slash_weapon_manager::SlashWeaponManagerVirtual;
use crate::btb2::assembly_c_sharp::touch_type::TouchType;
use crate::btb2::assembly_c_sharp::weapon_manager_handler::WeaponManagerHandler;
use crate::engine::physics::Collision;
use crate::engine::{random, time};

// ---- GunWeaponManager

// protected override void Awake()
pub fn gun_wm_awake<T: GunWeaponManagerVirtual + ?Sized>(this: Gc<T>) {
    WeaponManager::base_awake(this.clone());
    let s = this.m().gun_weapon_manager_mut();
    if alive(&s.pump) {
        let pump = s.pump.clone().unwrap();
        s.pump_t = Some(pump.transform.clone());
        s.pump_pos = pump.transform.local_position;
    }
    s.weapon_active = false;
}

// protected override void Update()
pub fn gun_wm_update<T: GunWeaponManagerVirtual + ?Sized>(this: Gc<T>) {
    this.clone().wait_and_pump();
    this.clone().execute_kick();
    WeaponManager::base_update(this.clone());
    if this.gun_weapon_manager().follow_camera {
        let cam = ps().main_camera.clone().expect("mainCamera").base.transform().position();
        let vector = cam - this.gun_weapon_manager().last_camera_pos;
        this.m().gun_weapon_manager_mut().last_camera_pos = cam;
        let t = this.weapon_manager().base.transform();
        let p = t.position();
        t.m().set_position(p + vector);
    }
}

// public override void InitWeaponManager(WeaponID iWeaponID)
pub fn gun_wm_init_weapon_manager<T: GunWeaponManagerVirtual + ?Sized>(this: Gc<T>, i_weapon_id: WeaponID) {
    WeaponManager::base_init_weapon_manager(this.clone(), i_weapon_id);
    let lvl = WeaponManager::get_weapon_level(&this) as usize;
    let s = this.m().gun_weapon_manager_mut();
    s.ammo_remain = s.ammo_count[lvl];
}

// protected override WeaponScript CreateWeapon(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float iLaunchForce, TouchType iTouchType)
pub fn gun_wm_create_weapon<T: GunWeaponManagerVirtual + ?Sized>(this: Gc<T>, i_touched_go: Option<Gc<GameObject>>, i_began_pos: Vec3, i_ended_pos: Vec3, i_launch_force: f32, i_touch_type: TouchType) -> Option<Gc<dyn WeaponScriptVirtual>> {
    let _ = i_touch_type;
    let mut weapon_script: Option<Gc<dyn WeaponScriptVirtual>> = None;
    let num = WeaponManager::get_weapon_level(&this) as usize;
    let game_object = WeaponManagerHandler::instantiate_weapon_1(this.weapon_manager().weapon_prefab.clone());
    if alive(&game_object) {
        weapon_script = weapon_script_of(game_object.as_ref().unwrap());
        let ws = weapon_script.clone().expect("GetComponent<WeaponScript>()");
        let muzzle = this.gun_weapon_manager().muzzle_transform.clone().expect("muzzleTransform").position();
        ws.clone().init_weapon_script(i_touched_go, muzzle, WeaponLevel::from_i32(WeaponManager::get_weapon_level(&this)));
        let mut vector = i_began_pos - i_ended_pos;
        vector.z = 0.0;
        let tap = this.weapon_manager().tap_to_auto_aim;
        let acc = this.gun_weapon_manager().accuracy_angle[num];
        if acc == 0.0 {
            this.clone().launch_weapon(weapon_script.clone(), vector, i_launch_force, tap);
        } else {
            let z = random::range_f32((0.0 - acc) * 0.5, acc * 0.5);
            vector = euler(0.0, 0.0, z) * vector;
            this.clone().launch_weapon(weapon_script.clone(), vector, i_launch_force, tap);
        }
        let game_object2 = this.gun_weapon_manager().shot_ps_on_bullet_creation_prefab[num].clone();
        if alive(&game_object2) {
            let mut position = this.gun_weapon_manager().muzzle_transform.clone().unwrap().position();
            position.z = -0.7;
            let i_rotation = zero_xy(look_rotation(vector, Vec3::new(0.0, 0.0, 1.0)));
            ps().instantiate_managed_go(game_object2, position, i_rotation);
        }
    }
    weapon_script
}

// protected override void LaunchWeapon(WeaponScript iWeaponScript, Vector3 iLaunchVector, float iLaunchForce, bool iTapToAutoAim)
pub fn gun_wm_launch_weapon<T: GunWeaponManagerVirtual + ?Sized>(this: Gc<T>, i_weapon_script: Option<Gc<dyn WeaponScriptVirtual>>, i_launch_vector: Vec3, i_launch_force: f32, i_tap_to_auto_aim: bool) {
    let _ = (this, i_tap_to_auto_aim);
    let ws = i_weapon_script.expect("iWeaponScript");
    let go = ws.weapon_script().base.game_object();
    let zero = i_launch_vector;
    add_force_mode(&rbx(&go), normalized(zero) * i_launch_force, ForceMode::Acceleration);
    let rotation = zero_xy(look_rotation(zero, Vec3::new(0.0, 0.0, -1.0)));
    go.transform.m().set_rotation(rotation);
}

// ---- GunWeaponScript

// protected override void Start()
pub fn gun_ws_start<T: GunWeaponScriptVirtual + ?Sized>(this: Gc<T>) {
    WeaponScript::base_start(this.clone());
    let go = this.weapon_script().base.game_object();
    this.m().gun_weapon_script_mut().the_physics = rb(&go);
}

// protected override void OnCollisionEnter(Collision iCollision)
pub fn gun_ws_on_collision_enter<T: GunWeaponScriptVirtual + ?Sized>(this: Gc<T>, i_collision: &Collision) {
    WeaponScript::base_on_collision_enter(this.clone(), i_collision);
    let s = this.gun_weapon_script();
    let go = i_collision.game_object.clone();
    if !is_in_review() && !gm().below_level_to_have_blood() && s.blood_on_camera && GameModel::is_rated_r() && go.tag == GHConst::tag_body_part() {
        ps().main_camera_script.clone().expect("mainCameraScript").add_screen_blood();
    }
    if GameModel::is_rated_r() && go.tag == GHConst::tag_body_part() {
        let current_boss = ps().get_current_boss();
        if GameModel::is_rated_r() && boss_alive(&current_boss) && !BossScript::is_boss_dead(current_boss.as_ref().unwrap()) && s.bullet_holes && random::value() < s.bullet_chance {
            BossScript::add_bullet_hole(current_boss.as_ref().unwrap(), Some(go.clone()));
        }
        if !go.name.contains("head") && random::value() < s.chance_to_sever_limbs_on_hit[WeaponScript::weapon_level_in_int(&this) as usize] {
            let current_boss = current_boss.expect("currentBoss");
            if go.name.contains("body") {
                let value = random::value();
                let mut body_type = BodyPartType::LeftFoot;
                if value < 0.25 {
                    body_type = BodyPartType::LeftHand;
                } else if value < 0.5 {
                    body_type = BodyPartType::RightFoot;
                } else if value < 0.75 {
                    body_type = BodyPartType::RightHand;
                }
                BossScript::sever_boss_limb(&current_boss, body_type);
            } else {
                BossScript::sever_boss_limb_2(&current_boss, Some(go.clone()));
            }
        }
    }
    if s.destroy_on_collision {
        this.clone().destroy_weapon();
    }
}

// ---- FPSWeaponScript

// public override void InitWeaponScript(GameObject iTouchedGO, Vector3 iWeaponPosition, WeaponLevel iWeaponLevel)
pub fn fps_ws_init_weapon_script<T: FPSWeaponScriptVirtual + ?Sized>(this: Gc<T>, i_touched_go: Option<Gc<GameObject>>, i_weapon_position: Vec3, i_weapon_level: WeaponLevel) {
    WeaponScript::base_init_weapon_script(this.clone(), i_touched_go, i_weapon_position, i_weapon_level);
    let z = this.weapon_script().base.transform().position().z;
    let s = this.m().fps_weapon_script_mut();
    s.target_position = i_weapon_position;
    s.target_position.z = z;
}

// ---- FPSWeaponManager

// public override void WeaponManagerAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
pub fn fps_wm_weapon_manager_action<T: FPSWeaponManagerVirtual + ?Sized>(this: Gc<T>, i_touched_go: Option<Gc<GameObject>>, i_began_pos: Vec3, mut i_ended_pos: Vec3, i_touch_type: TouchType) {
    WeaponManager::base_weapon_manager_action(this.clone(), i_touched_go, i_began_pos, i_ended_pos, i_touch_type);
    let s = this.fps_weapon_manager();
    i_ended_pos -= s.maincamera.clone().expect("maincamera").base.transform().position();
    let t = this.weapon_manager().base.transform();
    let go = this.weapon_manager().base.game_object();
    if s.movement == FPSWeaponMovementType::rotateFromCenter {
        let forward = i_ended_pos - t.position();
        let quaternion = zero_xy(look_rotation(forward, Vec3::new(0.0, 0.0, -1.0)));
        GHTool::rotate_to(Some(go.clone()), euler_angles(quaternion), s.rotate_to_speed);
    } else if s.movement == FPSWeaponMovementType::slideAcrossScreen {
        let num = i_ended_pos.x * -1.0;
        let mut position = t.position();
        position.x = num;
        let ez = euler_angles(t.rotation()).z;
        let y = FPSWeaponManager::get_initial_position(&this).y + num * num * 0.002 * (if !(ez <= 180.0) { 360.0 - ez } else { ez });
        position.y = y;
        GHTool::move_to(Some(go.clone()), position, s.move_to_speed);
        let forward2 = i_ended_pos - t.position();
        let quaternion2 = zero_xy(look_rotation(forward2, Vec3::new(0.0, 0.0, -1.0)));
        GHTool::rotate_to(Some(go.clone()), euler_angles(quaternion2), s.rotate_to_speed);
    } else if s.movement == FPSWeaponMovementType::slideAcrossScreenInverted {
        let num2 = i_ended_pos.x * 0.6;
        let mut position2 = t.position();
        position2.x = num2;
        let ez = euler_angles(t.rotation()).z;
        let y2 = FPSWeaponManager::get_initial_position(&this).y + num2 * num2 * 0.002 * (if !(ez <= 180.0) { 360.0 - ez } else { ez });
        position2.y = y2;
        GHTool::move_to(Some(go.clone()), position2, s.move_to_speed);
        let forward3 = i_ended_pos - t.position();
        let quaternion3 = zero_xy(look_rotation(forward3, Vec3::new(0.0, 0.0, -1.0)));
        GHTool::rotate_to(Some(go.clone()), euler_angles(quaternion3), s.rotate_to_speed);
    }
}

// protected override WeaponScript CreateWeapon(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float iLaunchForce, TouchType iTouchType)
pub fn fps_wm_create_weapon<T: FPSWeaponManagerVirtual + ?Sized>(this: Gc<T>, i_touched_go: Option<Gc<GameObject>>, i_began_pos: Vec3, i_ended_pos: Vec3, i_launch_force: f32, i_touch_type: TouchType) -> Option<Gc<dyn WeaponScriptVirtual>> {
    let _ = i_began_pos;
    let mut weapon_script: Option<Gc<dyn WeaponScriptVirtual>> = None;
    let num = WeaponManager::get_weapon_level(&this) as usize;
    let mut flag = false;
    let s = this.m().weapon_manager_mut();
    if s.current_weapon_count < s.maximum_count[num] || !s.max_count_prevents_creation {
        flag = true;
    }
    if flag && alive(&i_touched_go) && i_touch_type == TouchType::OnMoved {
        flag = false;
    }
    if flag && s.current_weapon_count >= s.maximum_count[num] && !s.max_count_prevents_creation && ws_alive(&weapon_script_of(s.weapon_prefab.as_ref().expect("weaponPrefab"))) {
        let dt = weapon_script_of(s.weapon_prefab.as_ref().unwrap()).unwrap().weapon_script().destroy_time;
        WeaponManagerHandler::remove_weapon_go(s.weapon_id, dt);
        s.current_weapon_count -= 1;
    }
    if flag {
        let game_object = WeaponManagerHandler::instantiate_weapon_1(s.weapon_prefab.clone());
        if alive(&game_object) {
            weapon_script = weapon_script_of(game_object.as_ref().unwrap());
            let weapon_script2 = weapon_script.clone().expect("GetComponent<WeaponScript>()");
            let d = weapon_script2.weapon_script().destroy_weapon_delegate.clone();
            weapon_script2.m().weapon_script_mut().destroy_weapon_delegate = delegate_combine(d, Some(wm_destroy_weapon_handler(&this)), make_destroy_weapon);
            this.m().weapon_manager_mut().current_weapon_count += 1;
            weapon_script2.clone().init_weapon_script(i_touched_go, i_ended_pos, WeaponLevel::from_i32(WeaponManager::get_weapon_level(&this)));
            let tap = this.weapon_manager().tap_to_auto_aim;
            this.clone().launch_weapon(weapon_script.clone(), i_ended_pos, i_launch_force, tap);
        }
        let f = this.fps_weapon_manager();
        let game_object2 = f.shot_ps_on_bullet_creation_prefab[WeaponManager::get_weapon_level(&this) as usize].clone();
        if alive(&game_object2) {
            let muzzle = f.muzzle_transform.clone().expect("muzzleTransform");
            let mut position = muzzle.position();
            position.z = -0.7;
            let i_rotation = if f.movement != FPSWeaponMovementType::slideAcrossScreenInverted { look_rotation(muzzle.position(), Vec3::new(0.0, 0.0, 1.0)) } else { muzzle.rotation() };
            let i_rotation = zero_xy(i_rotation);
            ps().instantiate_managed_go(game_object2, position, i_rotation);
        }
    }
    weapon_script
}

// public override void ReselectWeaponManager()
pub fn fps_wm_reselect_weapon_manager<T: FPSWeaponManagerVirtual + ?Sized>(this: Gc<T>) {
    WeaponManager::base_reselect_weapon_manager(this.clone());
    set_enabled(&this.fps_weapon_manager().fpscamera.clone().expect("fpscamera"), true);
    let p = FPSWeaponManager::get_initial_position(&this);
    this.weapon_manager().the_transform.clone().expect("theTransform").m().set_position(p);
}

// protected override IEnumerator DestroyManagerSoon()
pub fn fps_wm_destroy_manager_soon<T: FPSWeaponManagerVirtual + ?Sized>(this: Gc<T>) -> uc::IEnumerator {
    uc::IEnumerator::new(async move {
        if let Some(f) = WeaponManager::base_destroy_manager_soon(this.clone()).take() {
            f.await;
        }
        if ps().get_current_weapon_id() != this.weapon_manager().weapon_id {
            this.weapon_manager().the_transform.clone().expect("theTransform").m().set_position(GHConst::pos_off_screen());
        }
    })
}

// protected override void DestroyWeaponHandler(WeaponScript iWeaponScript)
pub fn fps_wm_destroy_weapon_handler<T: FPSWeaponManagerVirtual + ?Sized>(this: Gc<T>, i_weapon_script: Option<Gc<dyn WeaponScriptVirtual>>) {
    let ws = i_weapon_script.clone().expect("iWeaponScript");
    let d = ws.weapon_script().destroy_weapon_delegate.clone();
    ws.m().weapon_script_mut().destroy_weapon_delegate = delegate_remove(d, Some(wm_destroy_weapon_handler(&this)), make_destroy_weapon);
    WeaponManager::base_destroy_weapon_handler(this, i_weapon_script);
}

// ---- GrenadeWeaponScript

// protected override void Start()
pub fn grenade_ws_start<T: GrenadeWeaponScriptVirtual + ?Sized>(this: Gc<T>) {
    WeaponScript::base_start(this.clone());
    let go = this.weapon_script().base.game_object();
    let component = go.get_component::<DraggableObject>();
    if comp_alive(&component) {
        component.clone().unwrap().m().is_draggable = false;
        let t = this.grenade_weapon_script().drag_wait_time;
        start(&this.weapon_script().base, GrenadeWeaponScript::wait_and_enable_dragging(this.clone(), t, component));
    }
    let explosion_time = this.grenade_weapon_script().explosion_time;
    if explosion_time > 0.0 {
        uc::start_ie(&this.weapon_script().base, this.clone().wait_and_explode(explosion_time));
    }
}

// public override void DoExplosion(Vector3 iPosition)
pub fn grenade_ws_do_explosion<T: GrenadeWeaponScriptVirtual + ?Sized>(this: Gc<T>, i_position: Vec3) {
    let _ = i_position;
    let s = this.weapon_script();
    let p = s.base.game_object().transform.position();
    this.clone().do_explosion_with_damage(s.explosion_radius, s.explosion_force, s.explosion_upward_mult, p);
}

// protected override void OnCollisionEnter(Collision iCollision)
pub fn grenade_ws_on_collision_enter<T: GrenadeWeaponScriptVirtual + ?Sized>(this: Gc<T>, i_collision: &Collision) {
    if i_collision.game_object.tag == GHConst::tag_body_part() {
        GHTool::play_sound_1(&mut this.m().weapon_script_mut().collide_boss_sounds, i_collision.transform().position());
    } else if i_collision.game_object.tag == GHConst::tag_wall() {
        GHTool::play_sound_1(&mut this.m().weapon_script_mut().collide_wall_sounds, i_collision.transform().position());
    }
}

// ---- ArrowWeaponScript

// protected override void Start()
pub fn arrow_ws_start<T: ArrowWeaponScriptVirtual + ?Sized>(this: Gc<T>) {
    WeaponScript::base_start(this.clone());
    start(&this.weapon_script().base, ArrowWeaponScript::start_can_collide_timer(this.clone()));
    this.m().arrow_weapon_script_mut().boss = ps().get_boss();
    let r = this.weapon_script().the_transform.clone().expect("theTransform").rotation();
    this.m().arrow_weapon_script_mut().initial_rotation = r;
}

// protected override void Update()
pub fn arrow_ws_update<T: ArrowWeaponScriptVirtual + ?Sized>(this: Gc<T>) {
    let s = this.m().arrow_weapon_script_mut();
    if !boss_alive(&s.boss) {
        ps().get_boss();
    }
    let go = this.weapon_script().base.game_object();
    if boss_alive(&s.boss) && s.homing_enabled && rb(&go).is_some() {
        let r = rbx(&go);
        let num = s.homing_force * time::delta_time() * r.mass;
        let body = boss_body_t(s.boss.as_ref().unwrap()).position();
        add_force(&r, normalized(body - go.transform.position()) * num);
        if !v3_eq(r.velocity, Vec3::ZERO) {
            let to = zero_xy(look_rotation(r.velocity, Vec3::new(0.0, 0.0, -1.0)));
            let from = go.transform.rotation();
            go.transform.m().set_rotation(slerp(from, to, time::delta_time() * s.homing_rotate_speed));
        }
        if r.velocity.length() > s.homing_maximum_speed {
            r.m().velocity = normalized(r.velocity) * s.homing_maximum_speed;
        }
    }
}

// ---- MeleeWeaponScript

// protected override void Start()
pub fn melee_ws_start<T: MeleeWeaponScriptVirtual + ?Sized>(this: Gc<T>) {
    WeaponScript::base_start(this.clone());
    let s = this.m().melee_weapon_script_mut();
    if alive(&s.dragger) {
        s.drag_script = s.dragger.as_ref().unwrap().get_component::<DraggableObject>();
    } else {
        crate::error!("{}", format!("{:?} HAS NO DRAGGER!", this.weapon_script().weapon_id));
    }
    s.minimum_ypos = ps().get_stage_floor_y() - 2.0;
}

// protected override void Update()
pub fn melee_ws_update<T: MeleeWeaponScriptVirtual + ?Sized>(this: Gc<T>) {
    WeaponScript::base_update(this.clone());
    let s = this.melee_weapon_script();
    if comp_alive(&s.wall_collider) && comp_alive(&s.drag_script) {
        set_enabled(s.wall_collider.as_ref().unwrap(), !s.drag_script.as_ref().unwrap().is_being_dragged);
    }
    let t = this.weapon_script().the_transform.clone().expect("theTransform");
    if t.position().y < s.minimum_ypos && this.weapon_script().weapon_id != WeaponID::ThorsHammer {
        let mut position = stage_transform().position();
        position.z = t.position().z;
        t.m().set_position(position);
    }
}

// protected override void OnCollisionEnter(Collision iCollision)
pub fn melee_ws_on_collision_enter<T: MeleeWeaponScriptVirtual + ?Sized>(this: Gc<T>, i_collision: &Collision) {
    let go = this.weapon_script().base.game_object();
    let sqr_magnitude = rbx(&go).velocity.length_squared();
    let mut game_object: Option<Gc<GameObject>>;
    let lvl = WeaponScript::weapon_level_in_int(&this) as usize;
    let tag = i_collision.game_object.tag.clone();
    let m = this.melee_weapon_script();
    let w = this.weapon_script();
    // theTransform.position is read where the C# reads it (after SendBossMeleeDamage).
    let pos = || w.the_transform.clone().expect("theTransform").position();
    if !m.has_collided_boss && tag == GHConst::tag_body_part() && sqr_magnitude >= m.hit_boss_velocity_square {
        game_object = if !GameModel::is_rated_r() { w.explosion_ps_on_boss_prefab[lvl].clone() } else { w.explosion_psrr_on_boss_prefab[lvl].clone() };
        let mut flag = true;
        if comp_alive(&m.drag_script) && !m.drag_script.as_ref().unwrap().is_being_dragged {
            flag = false;
        }
        let _ = flag;
        WeaponScript::send_boss_melee_damage(&this, i_collision, m.drag_script.clone().expect("dragScript").is_being_dragged);
        this.m().melee_weapon_script_mut().has_collided_boss = true;
        start_named(&w.base, "RunHitCoolDownTimer", MeleeWeaponScript::run_hit_cool_down_timer(this.clone()));
        this.clone().do_explosion_1(game_object, w.explosion_force, w.explosion_torque, w.explosion_radius, w.explosion_upward_mult, pos());
        GHTool::play_sound_1(&mut this.m().weapon_script_mut().collide_boss_sounds, go.transform.position());
    } else if sqr_magnitude >= m.hit_wall_velocity_square && tag == GHConst::tag_wall() {
        game_object = w.explosion_ps_on_wall_prefab[lvl].clone();
        this.clone().do_explosion_1(game_object, w.explosion_force, w.explosion_torque, w.explosion_radius, w.explosion_upward_mult, pos());
    }
    if tag == GHConst::tag_wall() {
        GHTool::play_sound_1(&mut this.m().weapon_script_mut().collide_wall_sounds, go.transform.position());
    }
}

// public override void WeaponAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
pub fn melee_ws_weapon_action<T: MeleeWeaponScriptVirtual + ?Sized>(this: Gc<T>, i_touched_go: Option<Gc<GameObject>>, i_began_pos: Vec3, i_ended_pos: Vec3, i_touch_type: TouchType) {
    WeaponScript::base_weapon_action(this, i_touched_go, i_began_pos, i_ended_pos, i_touch_type);
}

// ---- PointTowardsBossActionMeleeWeapon

// protected override void Start()
pub fn ptb_ws_start<T: PointTowardsBossActionMeleeWeaponVirtual + ?Sized>(this: Gc<T>) {
    melee_ws_start(this.clone());
    let t = this.point_towards_boss_action_melee_weapon().flip_cool_down_time;
    start(&this.weapon_script().base, PointTowardsBossActionMeleeWeapon::flip_cool_down_timer_enum(this.clone(), t));
}

// protected override void OnDragBegin()
pub fn ptb_ws_on_drag_begin<T: PointTowardsBossActionMeleeWeaponVirtual + ?Sized>(this: Gc<T>) {
    this.m().sword_action_melee_weapon_script_mut().is_being_dragged = true;
    rbx(&this.weapon_script().base.game_object()).m().constraints = 120;
}

// protected override void OnDragMoved()
pub fn ptb_ws_on_drag_moved<T: PointTowardsBossActionMeleeWeaponVirtual + ?Sized>(this: Gc<T>) {
    let game_object = ps().get_boss().expect("GetBoss()").boss_script().head.clone().expect("boss.head").body_part().base.game_object();
    let p = this.m().point_towards_boss_action_melee_weapon_mut();
    let tp = this.weapon_script().base.transform();
    let forward = (if !p.aim_for_body { game_object.transform.position() } else { game_object.transform.position() - Vec3::new(0.0, 0.4, 0.0) }) - tp.position();
    let rotation = zero_xy(look_rotation(forward, Vec3::new(0.0, 0.0, -1.0)));
    if !(forward.length_squared() > p.min_distance_away_to_rotate) || !this.sword_action_melee_weapon_script().use_rotation_action {
        return;
    }
    tp.m().set_rotation(rotation);
    if !p.flip_weapon_action {
        return;
    }
    if tp.position().x > game_object.transform.position().x {
        if p.on_right && p.flip_cool_down_timer <= 0.0 {
            p.on_right = false;
            let mut local_scale = tp.local_scale;
            local_scale.x *= -1.0;
            tp.m().local_scale = local_scale;
            p.flip_cool_down_timer = p.flip_cool_down_time;
        }
    } else if !p.on_right && p.flip_cool_down_timer <= 0.0 {
        p.on_right = true;
        let mut local_scale2 = tp.local_scale;
        local_scale2.x *= -1.0;
        tp.m().local_scale = local_scale2;
        p.flip_cool_down_timer = p.flip_cool_down_time;
    }
}

// ---- ShardMakerWeaponScript

// protected override void OnCollisionEnter(Collision collision)
pub fn shard_ws_on_collision_enter<T: ShardMakerWeaponScriptVirtual + ?Sized>(this: Gc<T>, collision: &Collision) {
    if !this.shard_maker_weapon_script().exploded {
        let sqr_magnitude = collision.relative_velocity.length_squared();
        let vte = this.shard_maker_weapon_script().velocity_to_explode;
        if collision.game_object.tag == "BodyPart" && sqr_magnitude >= vte / 3.0 {
            WeaponScript::send_boss_damage(&this, collision);
        }
        if sqr_magnitude >= vte {
            this.m().shard_maker_weapon_script_mut().exploded = true;
            let pos = this.weapon_script().base.transform().position();
            GHTool::play_sound_1(&mut this.m().weapon_script_mut().collide_boss_sounds, pos);
            let w = this.weapon_script();
            let prefab = this.shard_maker_weapon_script().explosion_ps[WeaponScript::weapon_level_in_int(&this) as usize].clone();
            let p = this.weapon_script().base.transform().position();
            this.clone().do_explosion_1(prefab, w.explosion_force, w.explosion_torque, w.explosion_radius, w.explosion_upward_mult, p);
            this.clone().destroy_weapon();
        }
    }
    if collision.game_object.tag == GHConst::tag_wall() {
        let p = this.weapon_script().base.transform().position();
        GHTool::play_sound_1(&mut this.m().weapon_script_mut().collide_wall_sounds, p);
    }
}

// protected override void Start() (ShardMakerWeaponScript's body, for `base.Start()` of its subclasses)
pub fn shard_ws_start<T: ShardMakerWeaponScriptVirtual + ?Sized>(this: Gc<T>) {
    use crate::btb2::assembly_c_sharp::shards_weapon_script::ShardsWeaponScript;
    WeaponScript::base_start(this.clone());
    let n = this.shard_maker_weapon_script().num_of_shards;
    this.m().shard_maker_weapon_script_mut().all_shards = vec![None; n.max(0) as usize];
    for i in 0..n {
        let game_object = if this.weapon_script().weapon_id != WeaponID::Molotov {
            resources_load_go(&format!("Weapons/Shard{}Prefab", random::range_i32(1, 5)))
        } else {
            resources_load_go(&format!("Weapons/MolotovShard{}Prefab", random::range_i32(1, 5)))
        };
        if alive(&game_object) {
            let game_object2 = instantiate_at(&game_object, Vec3::new(1000.0, 1000.0, 100000.0), Quat::IDENTITY);
            if alive(&game_object2) {
                set_parent(&game_object2.as_ref().unwrap().transform, Some(&stage_transform()));
            }
            let game_object2 = game_object2.expect("Instantiate(shard)");
            // Unity 4 `gameObject.active = false`: this object only.
            set_active(&game_object2, false);
            this.m().shard_maker_weapon_script_mut().all_shards[i as usize] = Some(game_object2.clone());
            let num = 180.0f32;
            let mut zero = Vec3::ZERO;
            zero.z = random::range_f32(0.0 - num, num);
            set_euler(&game_object2.transform, zero);
            let shard_color = this.shard_maker_weapon_script().shard_color;
            ShardsWeaponScript::set_color(&get_dyn(&game_object2, ShardsWeaponScript::dyn_from_slot).expect("GetComponent<ShardsWeaponScript>()"), shard_color);
        }
    }
}

// public override void DestroyWeapon()
pub fn shard_ws_destroy_weapon<T: ShardMakerWeaponScriptVirtual + ?Sized>(this: Gc<T>) {
    if !this.shard_maker_weapon_script().exploded {
        for game_object in this.shard_maker_weapon_script().all_shards.clone() {
            if alive(&game_object) {
                destroy(&game_object);
            }
        }
    }
    WeaponScript::base_destroy_weapon(this);
}

// ---- HeroSwordWeaponScript

/// `new BossScript.BossDeathDelegate(bossDeathHandler)` of a HeroSwordWeaponScript.
pub fn hero_boss_death_handler<T: HeroSwordWeaponScriptVirtual + ?Sized>(this: &Gc<T>) -> Rc<BossDeathFn> {
    bound_boss_death(this, "HeroSwordWeaponScript.bossDeathHandler", |t, a, b, c, d| HeroSwordWeaponScript::boss_death_handler(t, a, b, c, d))
}

// protected override void OnDestroy()
pub fn hero_ws_on_destroy<T: HeroSwordWeaponScriptVirtual + ?Sized>(this: Gc<T>) {
    BossScript::set_boss_death_delegate(delegate_remove(BossScript::boss_death_delegate(), Some(hero_boss_death_handler(&this)), make_boss_death));
    WeaponScript::base_on_destroy(this);
}

// ---- SlashWeaponManager

// protected override void Start()
pub fn slash_wm_start<T: SlashWeaponManagerVirtual + ?Sized>(this: Gc<T>) { WeaponManager::base_start(this); }

// protected override void Update()
pub fn slash_wm_update<T: SlashWeaponManagerVirtual + ?Sized>(this: Gc<T>) { WeaponManager::base_update(this); }

// protected override WeaponScript CreateWeapon(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float iLaunchForce, TouchType iTouchType)
pub fn slash_wm_create_weapon<T: SlashWeaponManagerVirtual + ?Sized>(this: Gc<T>, i_touched_go: Option<Gc<GameObject>>, i_began_pos: Vec3, i_ended_pos: Vec3, i_launch_force: f32, i_touch_type: TouchType) -> Option<Gc<dyn WeaponScriptVirtual>> {
    let _ = (i_touched_go, i_began_pos, i_ended_pos, i_launch_force, i_touch_type);
    let mut weapon_script: Option<Gc<dyn WeaponScriptVirtual>> = None;
    let i_weapon_level = WeaponManager::get_weapon_level(&this);
    let game_object = WeaponManagerHandler::instantiate_weapon_1(this.weapon_manager().weapon_prefab.clone());
    if alive(&game_object) {
        weapon_script = weapon_script_of(game_object.as_ref().unwrap());
    }
    if ws_alive(&weapon_script) {
        weapon_script.clone().unwrap().init_weapon_script_1(GHConst::pos_off_screen(), i_weapon_level);
    }
    weapon_script
}

/// `transform != null` for a stored Transform reference (destroyed with its GameObject).
pub fn t_alive(t: &Option<Gc<Transform>>) -> bool { t.as_ref().map(|t| !t.game_object().destroyed).unwrap_or(false) }
/// The engine emitter behind a btb2 `uc::ParticleEmitter` reference (see pe_set_emit). ENGINE-GAP.
pub fn pe_engine(pe: &Gc<uc::ParticleEmitter>) -> Option<Gc<crate::engine::legacy_particles::ParticleEmitter>> {
    pe.base.game_object().get_component::<crate::engine::legacy_particles::ParticleEmitter>()
}
/// `Physics.Raycast(origin, dir, out hit, dist, mask)`.
pub fn raycast(origin: Vec3, dir: Vec3, dist: f32, mask: i32) -> Option<physics::RaycastHit> {
    physics::raycast(origin, dir, dist, mask, physics::QueryTriggerInteraction::UseGlobal)
}
/// `gameObject.particleSystem` (Unity 4 shortcut).
pub fn psys(go: &Gc<GameObject>) -> Option<Gc<crate::engine::particles::ParticleSystem>> { go.get_component::<crate::engine::particles::ParticleSystem>() }
/// `audioSource` alive check + `Play()`.
pub fn audio(go: &Gc<GameObject>) -> Option<Gc<crate::engine::audio::AudioSource>> { go.get_component::<crate::engine::audio::AudioSource>() }
/// `Handheld.Vibrate()`.
/// ENGINE-GAP: the engine has no rumble/vibration call yet; a no-op until it does (Wii U GamePad rumble).
pub fn handheld_vibrate() {}
/// `(T)weaponScript` cast of a WeaponScript reference (None when it is another class).
pub fn ws_as<T: 'static>(w: &Gc<dyn WeaponScriptVirtual>) -> Option<Gc<T>> { Gc::<T>::from_any(&w.clone().into_any_rc()) }
/// `(T)weaponManager` cast of a WeaponManager reference.
pub fn wm_as<T: 'static>(w: &Gc<dyn WeaponManagerVirtual>) -> Option<Gc<T>> { Gc::<T>::from_any(&w.clone().into_any_rc()) }
/// `GameModel.instance.GetObjectiveInfo(id).objectiveState == ObjectiveState.Showing`.
pub fn objective_showing(id: crate::btb2::assembly_c_sharp::objective_id::ObjectiveID) -> bool {
    gm().get_objective_info(id).expect("GetObjectiveInfo").objective_state() == crate::btb2::assembly_c_sharp::objective_state::ObjectiveState::Showing
}
// protected virtual void RotateLauncher(Vector3 aimPosition) (GunWeaponManager's body, for `base.RotateLauncher`)
pub fn gun_wm_rotate_launcher<T: GunWeaponManagerVirtual + ?Sized>(this: Gc<T>, aim_position: Vec3) {
    if !v3_eq(aim_position, Vec3::ZERO) {
        let rotation = zero_xy(look_rotation(aim_position, Vec3::new(0.0, 0.0, 1.0)));
        this.weapon_manager().base.game_object().transform.m().set_rotation(rotation);
        let s = this.gun_weapon_manager();
        if alive(&s.stationary_shell) {
            let transform = s.stationary_shell.as_ref().unwrap().transform.clone();
            transform.m().set_rotation(rotation);
            transform.m().set_position(s.bullet_shell_pop_transform.clone().expect("bulletShellPopTransform").position());
        }
    }
}
/// `Resources.Load(path) as GameObject` (the prefab asset's root). Same code as BTB1 compat_p10.
pub fn resources_load_go(path: &str) -> Option<Gc<GameObject>> {
    use crate::engine::assets;
    for e in assets::resources_find(path) {
        if assets::entry_kind(e) != assets::KIND_OBJECTS { continue; }
        if let Some(a) = uc::prefab_asset(e) {
            if let Some(r) = a.loaded.roots.first() { return Some(r.clone()); }
        }
    }
    None
}

// protected override void Start() (FPSWeaponManager's body, for `base.Start()` of its subclasses)
pub fn fps_wm_start<T: FPSWeaponManagerVirtual + ?Sized>(this: Gc<T>) {
    WeaponManager::base_start(this.clone());
    let p = FPSWeaponManager::get_initial_position(&this);
    this.weapon_manager().base.transform().m().set_position(p);
    let fpscamera = ps().fps_camera.clone();
    this.m().fps_weapon_manager_mut().fpscamera = fpscamera;
    set_enabled(&this.fps_weapon_manager().fpscamera.clone().expect("fpscamera"), true);
    let maincamera = ps().main_camera.clone();
    this.m().fps_weapon_manager_mut().maincamera = maincamera;
}
/// `sprite != null` for a stored tk2dSprite reference.
pub fn tk2d_alive(s: &Option<Gc<dyn tk2dSpriteVirtual>>) -> bool {
    use crate::btb2::assembly_c_sharp::tk2d_base_sprite::tk2dBaseSpriteVirtual;
    s.as_ref().map(|s| !s.tk2d_base_sprite().base.is_destroyed()).unwrap_or(false)
}
/// `Mathf.Sin` (Mono: `(float)Math.Sin((double)f)`).
pub fn sin(x: f32) -> f32 { (x as f64).sin() as f32 }
/// `Mathf.Cos`.
pub fn cos(x: f32) -> f32 { (x as f64).cos() as f32 }

// protected override void Start() (FPSWeaponScript's body, for `base.Start()` of its subclasses)
pub fn fps_ws_start<T: FPSWeaponScriptVirtual + ?Sized>(this: Gc<T>) {
    WeaponScript::base_start(this.clone());
    uc::start_ie(&this.weapon_script().base, this.clone().launch_and_attack());
}
/// `transform.RotateAround(point, axis, angle)`. Same code as BTB1 compat_p3.
pub fn rotate_around(t: &Gc<Transform>, point: Vec3, axis: Vec3, angle: f32) {
    let q = crate::engine::umath3::angle_axis(angle, axis);
    let pos = t.position();
    let rot = t.rotation();
    t.m().set_position(point + q * (pos - point));
    t.m().set_rotation(q * rot);
}
/// `GetComponentsInChildren<Transform>()` (active objects, depth first, this one first). Same code as BTB1 compat_p3.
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
/// `Mathf.Atan2` (Mono: `(float)Math.Atan2((double)y, (double)x)`).
pub fn atan2(y: f32, x: f32) -> f32 { (y as f64).atan2(x as f64) as f32 }
// ------------------------------------------------------------------ ColliderDelegate.OnTriggerDelegate
pub type TriggerFn = dyn Fn(Option<Gc<Collider>>);
pub fn make_trigger(v: Vec<Rc<TriggerFn>>) -> Rc<TriggerFn> {
    Rc::new(move |a: Option<Gc<Collider>>| { for f in v.iter() { f(a.clone()); } })
}
/// A bound `ColliderDelegate.OnTriggerDelegate` for `target.method` (one value per target + method, see `bound`).
pub fn bound_trigger<T: ?Sized + 'static>(this: &Gc<T>, method: &'static str, f: fn(&Gc<T>, Option<Gc<Collider>>)) -> Rc<TriggerFn> {
    let w = this.downgrade();
    let w2 = this.downgrade();
    bound(this.addr(), method, Rc::new(move || w2.upgrade().is_some()), move || {
        Rc::new(move |a: Option<Gc<Collider>>| { if let Some(t) = w.upgrade() { f(&t, a); } }) as Rc<TriggerFn>
    })
}
/// `Vector3.Angle(from, to)` (Unity 4: acos(clamp(dot(from.normalized, to.normalized))) in degrees).
pub fn v3_angle(from: Vec3, to: Vec3) -> f32 {
    let d = normalized(from).dot(normalized(to)).clamp(-1.0, 1.0);
    ((d as f64).acos() as f32) * 57.29578
}
/// `transform.localEulerAngles = e`.
pub fn set_local_euler(t: &Gc<Transform>, e: Vec3) { t.m().local_rotation = crate::engine::umath3::euler(e); }
/// `transform.eulerAngles = e`.
pub fn set_euler(t: &Gc<Transform>, e: Vec3) { t.m().set_rotation(crate::engine::umath3::euler(e)); }
// ---- FlakcannonWeaponManagerScript

// public override void WeaponManagerAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
// (FlakcannonWeaponManagerScript's body, for `base.WeaponManagerAction` of TeslaGunWeaponManager)
pub fn flak_wm_weapon_manager_action<T: crate::btb2::assembly_c_sharp::flakcannon_weapon_manager_script::FlakcannonWeaponManagerScriptVirtual + ?Sized>(this: Gc<T>, i_touched_go: Option<Gc<GameObject>>, i_began_pos: Vec3, i_ended_pos: Vec3, i_touch_type: TouchType) {
    use crate::btb2::assembly_c_sharp::flakcannon_weapon_manager_script::FlakcannonWeaponManagerScript;
    use crate::btb2::assembly_c_sharp::gun_weapon_manager::GunWeaponManager;
    let lvl = WeaponManager::get_weapon_level(&this) as usize;
    let num = this.weapon_manager().cool_down_click[lvl];
    let num2 = this.weapon_manager().cool_down_auto_fire[lvl];
    let mut flag = false;
    let g = this.m().gun_weapon_manager_mut();
    let w = this.m().weapon_manager_mut();
    g.just_reloaded = false;
    if !boss_alive(&g.boss) {
        g.boss = ps().get_boss();
    }
    let the_transform = w.the_transform.clone().expect("theTransform");
    match i_touch_type {
        TouchType::OnBegan => {
            g.weapon_active = true;
            let mut vector = Vec3::ZERO;
            if boss_alive(&g.boss) {
                vector = normalized(boss_head_t(g.boss.as_ref().unwrap()).position() - i_began_pos);
            }
            let mut position = i_began_pos + vector * 0.3;
            if g.is_gun_in_front_of_boss {
                position.z = -0.54;
            } else {
                position.z = -0.48;
            }
            the_transform.m().set_position(position);
            if boss_alive(&g.boss) {
                let head = boss_head_t(g.boss.as_ref().unwrap());
                this.clone().rotate_launcher(the_transform.local_position - head.position());
                g.flip_scale = 1.0;
                if head.position().x < the_transform.position().x {
                    g.flip_scale = -1.0;
                }
                let local_scale = the_transform.local_scale;
                the_transform.m().local_scale = Vec3::new(g.flip_scale * local_scale.x.abs(), local_scale.y, local_scale.z);
            }
            w.initial_auto_fire_timer = w.cool_down_initial_auto_fire;
        }
        TouchType::OnMoved => {
            let aim_position = i_ended_pos - the_transform.position();
            this.clone().rotate_launcher(aim_position);
            if w.initial_auto_fire_timer <= 0.0 && w.cool_down_timer <= 0.0 {
                flag = true;
                w.cool_down_timer = num2;
            }
        }
        TouchType::OnEnded => {
            if g.allow_manual_firing && w.cool_down_timer <= 0.0 {
                flag = true;
                w.cool_down_timer = num;
            }
        }
        #[allow(unreachable_patterns)]
        _ => {}
    }
    if g.ammo_remain <= 0 {
        this.clone().reload_gun();
        flag = false;
        if alive(&g.weapon_trigger) && g.trigger_rotated {
            rotate_xyz(&g.weapon_trigger.as_ref().unwrap().transform, 0.0, 0.0, g.flip_scale * g.trigger_rotation.abs());
            g.trigger_rotated = false;
        }
    }
    if flag {
        g.ammo_remain -= 1;
        if alive(&g.weapon_trigger) && !g.trigger_rotated {
            rotate_xyz(&g.weapon_trigger.as_ref().unwrap().transform, 0.0, 0.0, (0.0 - g.flip_scale) * g.trigger_rotation.abs());
            g.trigger_rotated = true;
        }
        let fl = this.flakcannon_weapon_manager_script();
        let num3 = fl.bullets_per_shot[WeaponManager::get_weapon_level(&this) as usize];
        let mut offset = Vec3::new(0.0 - fl.muzzle_spread, 0.0, 0.0);
        for _i in 0..num3 {
            let weapon_script = FlakcannonWeaponManagerScript::create_weapon(&this, i_touched_go.clone(), the_transform.position(), i_ended_pos, w.launch_force, i_touch_type, offset);
            offset.x += fl.muzzle_spread / num3 as f32;
            if !ws_alive(&weapon_script) {
                return;
            }
        }
        if g.pump_delay.len() > 0 {
            let d = g.pump_delay[WeaponManager::get_weapon_level(&this) as usize];
            this.clone().do_pump(d);
        }
        if g.kick_dist.len() > 0 && g.kick_time.len() > 0 {
            this.clone().do_kick(i_ended_pos - the_transform.position());
        }
        if alive(&g.bullet_shell_prefab) && t_alive(&g.bullet_shell_pop_transform) {
            GunWeaponManager::pop_bullet_shell(&this, g.bullet_shell_pop_transform.clone().unwrap().position());
        }
    }
    if i_touch_type == TouchType::OnEnded {
        the_transform.m().set_position(GHConst::pos_off_screen());
        if alive(&g.weapon_trigger) && g.trigger_rotated {
            rotate_xyz(&g.weapon_trigger.as_ref().unwrap().transform, 0.0, 0.0, g.flip_scale * g.trigger_rotation.abs());
            g.trigger_rotated = false;
        }
        g.weapon_active = false;
    }
}
// protected override void OnCollisionEnter(Collision iCollision) (ArrowWeaponScript's body, for `base.OnCollisionEnter`)
pub fn arrow_ws_on_collision_enter<T: ArrowWeaponScriptVirtual + ?Sized>(this: Gc<T>, i_collision: &Collision) {
    let transform = i_collision.transform();
    WeaponScript::base_on_collision_enter(this.clone(), i_collision);
    let a = this.arrow_weapon_script();
    if GameModel::is_rated_r() && !BossScript::is_boss_dead(&ps().get_boss().expect("GetBoss()")) && a.bullet_holes && random::value() < a.bullet_chance {
        BossScript::add_bullet_hole(&ps().get_boss().expect("GetBoss()"), Some(i_collision.game_object.clone()));
    }
    arrow_attach_tail(this, i_collision, transform, true);
}

/// The part of ArrowWeaponScript.OnCollisionEnter after `base.OnCollisionEnter` / the bullet hole, shared by
/// its subclasses that copy it (ThrowingKnife, Thumbtack): attach on boss/wall, then `destroyAfterExplosion`.
/// `rotation_only_if_not_homing`: Arrow writes `if (!homingEnabled) theTransform.rotation = initialRotation;`,
/// the subclasses write it unconditionally.
pub fn arrow_attach<T: ArrowWeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_collision: &Collision, transform: Gc<Transform>, rotation_only_if_not_homing: bool) {
    let _ = transform;
    let w = this.weapon_script();
    let a = this.m().arrow_weapon_script_mut();
    if i_collision.game_object.tag == GHConst::tag_body_part() {
        if !a.has_attached && a.will_attach_to_boss {
            a.has_attached = true;
            a.has_stabbed_boss = true;
        }
        if !ps().is_back_wall(transform.position()) {
        }
    } else if i_collision.game_object.tag == GHConst::tag_wall() || w.do_wall_explosion_on_others {
        if !a.has_attached && a.will_attach_to_wall && a.can_collide_wall {
            a.has_attached = true;
        }
    } else if !a.has_attached && a.will_attach_to_wall && a.can_collide_wall {
        a.has_attached = true;
    }
    if a.has_attached {
        let go = w.base.game_object();
        if let Some(r) = rb(&go) { destroy_comp(&r); }
        let the_transform = w.the_transform.clone().expect("theTransform");
        set_parent(&the_transform, Some(&i_collision.transform()));
        let mut local_position = the_transform.local_position;
        if w.weapon_in_front_of_boss {
            local_position.z = -0.03;
        } else {
            local_position.z = 0.03;
        }
        the_transform.m().local_position = local_position;
        if !rotation_only_if_not_homing || !a.homing_enabled {
            the_transform.m().set_rotation(a.initial_rotation);
        }
        if a.destroy_collider_after_stabbed {
            set_enabled(&col(&go).expect("collider"), false);
        }
    }
}

fn arrow_attach_tail<T: ArrowWeaponScriptVirtual + ?Sized>(this: Gc<T>, i_collision: &Collision, transform: Gc<Transform>, rotation_only_if_not_homing: bool) {
    arrow_attach(&this, i_collision, transform, rotation_only_if_not_homing);
    if this.arrow_weapon_script().destroy_after_explosion {
        this.clone().destroy_weapon();
    }
}
/// `go.renderer.enabled = v` (Unity 4 shortcut: the object's own Renderer). Same code as BTB1 compat_p10.
pub fn set_renderer_enabled(go: &Gc<GameObject>, v: bool) {
    use crate::engine::render::MeshRenderer;
    if let Some(r) = go.get_component::<MeshRenderer>() { scene::set_enabled(&CompSlot::of(&r).c, v); return; }
    if let Some(r) = go.get_component::<crate::engine::skinning::SkinnedMeshRenderer>() { scene::set_enabled(&CompSlot::of(&r).c, v); }
}
/// `sprite.renderer.enabled = v` for a tk2dSprite reference.
pub fn tk2d_set_renderer_enabled(s: &Option<Gc<dyn tk2dSpriteVirtual>>, v: bool) {
    use crate::btb2::assembly_c_sharp::tk2d_base_sprite::tk2dBaseSpriteVirtual;
    let go = s.as_ref().expect("sprite").tk2d_base_sprite().base.game_object();
    set_renderer_enabled(&go, v);
}
// protected override void Start() (HeroSwordWeaponScript's body, for `base.Start()` of its subclasses)
pub fn hero_ws_start<T: HeroSwordWeaponScriptVirtual + ?Sized>(this: Gc<T>) {
    melee_ws_start(this.clone());
    HeroSwordWeaponScript::turn_ps_off(&this);
    BossScript::set_boss_death_delegate(delegate_combine(BossScript::boss_death_delegate(), Some(hero_boss_death_handler(&this)), make_boss_death));
}
// protected override void OnDragBegin() (HeroSwordWeaponScript's body, for `base.OnDragBegin()`)
pub fn hero_ws_on_drag_begin<T: HeroSwordWeaponScriptVirtual + ?Sized>(this: Gc<T>) {
    crate::btb2::assembly_c_sharp::sword_action_melee_weapon_script::SwordActionMeleeWeaponScript::base_on_drag_begin(this.clone());
    HeroSwordWeaponScript::turn_ps_on(&this);
}
/// Unity `"..." + transform` (Object.ToString: "name (UnityEngine.Transform)", "" for null).
pub fn transform_to_string(t: &Option<Gc<Transform>>) -> String {
    match t { Some(t) if !t.game_object().destroyed => format!("{} (UnityEngine.Transform)", t.game_object().name), _ => String::new() }
}
// public virtual void DoExplosionWithDamage(float iRadius, float iPower, float iUpwardMult, Vector3 iPosition)
// (GrenadeWeaponScript's body, for `base.DoExplosionWithDamage` of its subclasses)
pub fn grenade_ws_do_explosion_with_damage<T: GrenadeWeaponScriptVirtual + ?Sized>(this: Gc<T>, i_radius: f32, i_power: f32, i_upward_mult: f32, i_position: Vec3) {
    use crate::btb2::assembly_c_sharp::body_part::BodyPartVirtual as _;
    let mut position = i_position;
    if this.weapon_script().explosion_ps_in_front_of_boss {
        position.z = -0.54;
    }
    let lvl = WeaponScript::weapon_level_in_int(&this) as usize;
    let g = this.grenade_weapon_script();
    if alive(&g.explosion_prefab[lvl]) {
        instantiate_at(&g.explosion_prefab[lvl], position, Quat::IDENTITY);
    }
    if this.weapon_script().explosion_sounds.len() > 0 {
        let p = this.weapon_script().base.transform().position();
        GHTool::play_sound_1(&mut this.m().weapon_script_mut().explosion_sounds, p);
    }
    if this.weapon_script().explosion_force > 1.0 {
        let array = overlap_sphere(i_position, i_radius);
        let array2 = array;
        for collider in array2.iter() {
            if collider.base.is_destroyed() {
                continue;
            }
            let component = body_part_of(&collider.base.game_object());
            if bp_alive(&component) {
                let c = component.clone().unwrap();
                if c.body_part().body_part_type == BodyPartType::Head {
                    this.clone().send_boss_damage_4(component.clone());
                } else if GameModel::is_rated_r() && random::value() < this.grenade_weapon_script().chance_to_sever_limbs_on_hit[WeaponScript::weapon_level_in_int(&this) as usize] {
                    BossScript::sever_boss_limb_2(&ps().get_boss().expect("GetBoss()"), Some(c.body_part().base.game_object()));
                }
            }
            if let Some(r) = col_rb(collider) {
                add_explosion_force(&r, i_power, i_position, i_radius, i_upward_mult);
            }
            if this.weapon_script().can_detonate_other_object {
                WeaponScript::detonate_object(&this, Some(collider.base.game_object()));
            }
        }
    }
    this.clone().destroy_weapon();
}
// protected virtual void ReloadGun() (GunWeaponManager's body, for `base.ReloadGun()` of its subclasses)
pub fn gun_wm_reload_gun<T: GunWeaponManagerVirtual + ?Sized>(this: Gc<T>) {
    use crate::btb2::assembly_c_sharp::gun_weapon_manager::GunWeaponManager;
    let lvl = WeaponManager::get_weapon_level(&this) as usize;
    let g = this.m().gun_weapon_manager_mut();
    g.just_reloaded = true;
    g.ammo_remain = g.ammo_count[lvl];
    this.m().weapon_manager_mut().cool_down_timer = g.reload_time[lvl];
    if alive(&g.clip) {
        start(&this.weapon_manager().base, GunWeaponManager::execute_reload_animation(this.clone(), g.reload_time[lvl]));
    } else {
        start(&this.weapon_manager().base, GunWeaponManager::wait_and_play_reload_sound(this.clone(), g.reload_time[lvl] / 2.0));
    }
}

/// Unity 4 `particleSystem.emissionRate` (get).
pub fn ps_emission_rate(p: &Gc<crate::engine::particles::ParticleSystem>) -> f32 { p.emission.rate_over_time.scalar }
/// Unity 4 `particleSystem.emissionRate = v`.
pub fn ps_set_emission_rate(p: &Gc<crate::engine::particles::ParticleSystem>, v: f32) { p.m().emission.rate_over_time.scalar = v; }
/// Unity 4 `particleSystem.startSpeed = v`.
pub fn ps_set_start_speed(p: &Gc<crate::engine::particles::ParticleSystem>, v: f32) { p.m().set_start_speed(v); }
/// Unity 4 `particleSystem.startSize = v`.
pub fn ps_set_start_size(p: &Gc<crate::engine::particles::ParticleSystem>, v: f32) { p.m().main.start_size.scalar = v; }
// public override void WeaponManagerAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
// (GunWeaponManager's body, inherited by subclasses that do not override it)
pub fn gun_wm_weapon_manager_action<T: GunWeaponManagerVirtual + ?Sized>(this: Gc<T>, i_touched_go: Option<Gc<GameObject>>, i_began_pos: Vec3, i_ended_pos: Vec3, i_touch_type: TouchType) {
    use crate::btb2::assembly_c_sharp::gun_weapon_manager::GunWeaponManager;
    let lvl = WeaponManager::get_weapon_level(&this) as usize;
    let num = this.weapon_manager().cool_down_click[lvl];
    let num2 = this.weapon_manager().cool_down_auto_fire[lvl];
    let mut flag = false;
    let g = this.m().gun_weapon_manager_mut();
    let w = this.m().weapon_manager_mut();
    g.just_reloaded = false;
    if !boss_alive(&g.boss) {
        g.boss = ps().get_boss();
    }
    let the_transform = w.the_transform.clone().expect("theTransform");
    match i_touch_type {
        TouchType::OnBegan => {
            g.weapon_active = true;
            let mut vector = Vec3::ZERO;
            if boss_alive(&g.boss) {
                vector = normalized(boss_head_t(g.boss.as_ref().unwrap()).position() - i_began_pos);
            }
            let mut position = i_began_pos + vector * 0.3;
            if g.is_gun_in_front_of_boss {
                position.z = -0.54;
            } else {
                position.z = -0.48;
            }
            the_transform.m().set_position(position);
            if boss_alive(&g.boss) {
                let head = boss_head_t(g.boss.as_ref().unwrap());
                this.clone().rotate_launcher(the_transform.local_position - head.position());
                g.flip_scale = 1.0;
                if head.position().x < the_transform.position().x {
                    g.flip_scale = -1.0;
                }
                let local_scale = the_transform.local_scale;
                the_transform.m().local_scale = Vec3::new(g.flip_scale * local_scale.x.abs(), local_scale.y, local_scale.z);
            }
            w.initial_auto_fire_timer = w.cool_down_initial_auto_fire;
        }
        TouchType::OnMoved => {
            let aim_position = i_ended_pos - the_transform.position();
            this.clone().rotate_launcher(aim_position);
            if w.initial_auto_fire_timer <= 0.0 && w.cool_down_timer <= 0.0 {
                flag = true;
                w.cool_down_timer = num2;
            }
        }
        TouchType::OnEnded => {
            if g.allow_manual_firing && w.cool_down_timer <= 0.0 {
                flag = true;
                w.cool_down_timer = num;
            }
        }
        #[allow(unreachable_patterns)]
        _ => {}
    }
    if g.ammo_remain <= 0 {
        this.clone().reload_gun();
        flag = false;
        if alive(&g.weapon_trigger) && g.trigger_rotated {
            rotate_xyz(&g.weapon_trigger.as_ref().unwrap().transform, 0.0, 0.0, g.flip_scale * g.trigger_rotation.abs());
            g.trigger_rotated = false;
        }
    }
    if flag {
        g.ammo_remain -= 1;
        if alive(&g.weapon_trigger) && !g.trigger_rotated {
            rotate_xyz(&g.weapon_trigger.as_ref().unwrap().transform, 0.0, 0.0, (0.0 - g.flip_scale) * g.trigger_rotation.abs());
            g.trigger_rotated = true;
        }
        let weapon_script = this.clone().create_weapon(i_touched_go, the_transform.position(), i_ended_pos, w.launch_force, i_touch_type);
        if !ws_alive(&weapon_script) {
            return;
        }
        if g.pump_delay.len() > 0 {
            let d = g.pump_delay[WeaponManager::get_weapon_level(&this) as usize];
            this.clone().do_pump(d);
        }
        if g.kick_dist.len() > 0 && g.kick_time.len() > 0 {
            this.clone().do_kick(i_ended_pos - the_transform.position());
        }
        if alive(&g.bullet_shell_prefab) && t_alive(&g.bullet_shell_pop_transform) {
            GunWeaponManager::pop_bullet_shell(&this, g.bullet_shell_pop_transform.clone().unwrap().position());
        }
    }
    if i_touch_type == TouchType::OnEnded {
        the_transform.m().set_position(GHConst::pos_off_screen());
        if alive(&g.weapon_trigger) && g.trigger_rotated {
            rotate_xyz(&g.weapon_trigger.as_ref().unwrap().transform, 0.0, 0.0, g.flip_scale * g.trigger_rotation.abs());
            g.trigger_rotated = false;
        }
        g.weapon_active = false;
    }
}
/// Unity `WeaponManager != null` on a `Gc<dyn WeaponManagerVirtual>`.
pub fn wm_alive(w: &Option<Gc<dyn WeaponManagerVirtual>>) -> bool { w.as_ref().map(|w| !w.weapon_manager().base.is_destroyed()).unwrap_or(false) }
/// C# `"" + gameObject` (Object.ToString: "name (UnityEngine.GameObject)", "" for null).
pub fn go_to_string(g: &Option<Gc<GameObject>>) -> String {
    match g { Some(g) if !g.destroyed => format!("{} (UnityEngine.GameObject)", g.name), _ => String::new() }
}
/// Unity `Color == Color` (Vector4 sqrMagnitude of the difference < 9.99999944E-11).
pub fn color_eq(a: crate::engine::Vec4, b: crate::engine::Vec4) -> bool { (a - b).length_squared() < 9.999_999_4e-11 }

pub type WeaponIdFn = dyn Fn(WeaponID);
pub fn make_weapon_id(v: Vec<Rc<WeaponIdFn>>) -> Rc<WeaponIdFn> {
    Rc::new(move |a: WeaponID| { for f in v.iter() { f(a.clone()); } })
}
pub type WeaponPartFn = dyn Fn(crate::btb2::assembly_c_sharp::weapon_part_id::WeaponPartID);
pub fn make_weapon_part(v: Vec<Rc<WeaponPartFn>>) -> Rc<WeaponPartFn> {
    Rc::new(move |a: crate::btb2::assembly_c_sharp::weapon_part_id::WeaponPartID| { for f in v.iter() { f(a.clone()); } })
}
/// A bound `WeaponPartInfo.UpdatedWeaponPartCountDelegate` for `target.method`.
pub fn bound_weapon_part<T: ?Sized + 'static>(this: &Gc<T>, method: &'static str, f: fn(&Gc<T>, crate::btb2::assembly_c_sharp::weapon_part_id::WeaponPartID)) -> Rc<WeaponPartFn> {
    let w = this.downgrade();
    let w2 = this.downgrade();
    bound(this.addr(), method, Rc::new(move || w2.upgrade().is_some()), move || {
        Rc::new(move |a: crate::btb2::assembly_c_sharp::weapon_part_id::WeaponPartID| { if let Some(t) = w.upgrade() { f(&t, a); } }) as Rc<WeaponPartFn>
    })
}
/// A bound `EZInputDelegate` for `target.method` (one value per target + method).
pub fn bound_input<T: ?Sized + 'static>(this: &Gc<T>, method: &'static str, f: fn(&Gc<T>, &mut crate::btb2::assembly_c_sharp::pointer_info::POINTER_INFO)) -> Rc<dyn Fn(&mut crate::btb2::assembly_c_sharp::pointer_info::POINTER_INFO)> {
    let w = this.downgrade();
    let w2 = this.downgrade();
    bound(this.addr(), method, Rc::new(move || w2.upgrade().is_some()), move || {
        Rc::new(move |p: &mut crate::btb2::assembly_c_sharp::pointer_info::POINTER_INFO| { if let Some(t) = w.upgrade() { f(&t, p); } }) as Rc<dyn Fn(&mut crate::btb2::assembly_c_sharp::pointer_info::POINTER_INFO)>
    })
}
/// `tk2dSprite` reference passed where C# expects a `tk2dBaseSprite` (implicit upcast).
pub fn tk2d_as_base(s: &Option<Gc<dyn tk2dSpriteVirtual>>) -> Option<Gc<dyn crate::btb2::assembly_c_sharp::tk2d_base_sprite::tk2dBaseSpriteVirtual>> {
    s.clone().map(|s| s as Gc<dyn crate::btb2::assembly_c_sharp::tk2d_base_sprite::tk2dBaseSpriteVirtual>)
}
pub type SpawnBossFn = dyn Fn(BossID);
pub fn make_spawn_boss(v: Vec<Rc<SpawnBossFn>>) -> Rc<SpawnBossFn> {
    Rc::new(move |a: BossID| { for f in v.iter() { f(a.clone()); } })
}
/// A bound `BossHandler.SpawnBossDelegate` for `target.method`.
pub fn bound_spawn_boss<T: ?Sized + 'static>(this: &Gc<T>, method: &'static str, f: fn(&Gc<T>, BossID)) -> Rc<SpawnBossFn> {
    let w = this.downgrade();
    let w2 = this.downgrade();
    bound(this.addr(), method, Rc::new(move || w2.upgrade().is_some()), move || {
        Rc::new(move |a: BossID| { if let Some(t) = w.upgrade() { f(&t, a); } }) as Rc<SpawnBossFn>
    })
}
/// `bodyPart.transform` for a `BossScript` limb field.
pub fn bp_t(b: &Option<Gc<dyn BodyPartVirtual>>) -> Gc<Transform> { b.as_ref().expect("bodyPart").body_part().base.transform() }
// public override void WeaponManagerAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
// (SlashWeaponManager's body, for `base.WeaponManagerAction` of its subclasses)
pub fn slash_wm_weapon_manager_action<T: SlashWeaponManagerVirtual + ?Sized>(this: Gc<T>, i_touched_go: Option<Gc<GameObject>>, i_began_pos: Vec3, i_ended_pos: Vec3, i_touch_type: TouchType) {
    use crate::btb2::assembly_c_sharp::slash_weapon_script::{SlashWeaponScript, SlashWeaponScriptVirtual};
    let sws_alive = |s: &Option<Gc<dyn SlashWeaponScriptVirtual>>| s.as_ref().map(|s| !s.weapon_script().base.is_destroyed()).unwrap_or(false);
    match i_touch_type {
        TouchType::OnBegan => {
            if !sws_alive(&this.slash_weapon_manager().slash_weapon_script) {
                let launch_force = this.weapon_manager().launch_force;
                let ws = this.clone().create_weapon(i_touched_go, i_began_pos, i_ended_pos, launch_force, i_touch_type);
                // `as SlashWeaponScript`: PORT: found through the component slot of the same object (null if it is not one)
                this.m().slash_weapon_manager_mut().slash_weapon_script = ws.and_then(|w| {
                    get_dyn(&w.weapon_script().base.game_object(), SlashWeaponScript::dyn_from_slot).filter(|s| s.addr() == w.addr())
                });
            } else if sws_alive(&this.slash_weapon_manager().slash_weapon_script) {
                let s = this.slash_weapon_manager().slash_weapon_script.clone().unwrap();
                GHTool::play_sound_1(&mut s.m().weapon_script_mut().creation_sounds, i_ended_pos);
                s.weapon_script().base.game_object().transform.m().set_position(i_ended_pos);
            }
        }
        TouchType::OnMoved => {
            if sws_alive(&this.slash_weapon_manager().slash_weapon_script) {
                this.slash_weapon_manager().slash_weapon_script.clone().unwrap().do_slash(i_touched_go, i_began_pos, i_ended_pos);
            }
        }
        TouchType::OnEnded => {
            if sws_alive(&this.slash_weapon_manager().slash_weapon_script) {
                this.slash_weapon_manager().slash_weapon_script.clone().unwrap().weapon_script().base.game_object().transform.m().set_position(GHConst::pos_off_screen());
            }
        }
        #[allow(unreachable_patterns)]
        _ => {}
    }
}