//! Helpers for job q3 (BTB2 weapons). Three kinds:
//! 1. Small Unity-API helpers (GetComponent<Base>() through dyn_from_slot, OverlapSphere defaults, renderer.enabled,
//!    Resources.Load, string-named coroutines, legacy ParticleEmitter, Shuriken enableEmission).
//! 2. C# delegate semantics: multicast `Delegate.Combine` / `Delegate.Remove`, and `new D(obj.Method)` giving the
//!    same delegate value for the same (object, method) pair, so a later `Delegate.Remove(.., new D(obj.Method))`
//!    finds it (C# compares delegates by target + method).
//! 3. Base-class bodies for `base.X()` calls: Rust traits cannot call an overridden default, so the C# body of the
//!    base class's version is ported here (line by line, same C#) and called from the overrides in q3's files.
//!    These belong to files owned by other jobs (WeaponScript / WeaponManager = q4, ArrowWeaponScript,
//!    CannonWeaponScript, GrenadeWeaponScript, GunWeaponManager, GunWeaponScript, FPSWeaponManager, FPSWeaponScript,
//!    MeleeWeaponScript, SwordActionMeleeWeaponScript, HeroSwordWeaponScript, TeethToyWeaponScript,
//!    BananaWeaponManager, ClawWeaponManager, FlakcannonWeaponManagerScript = their owners).
//!    PORT: at merge, these should forward to `base_*` functions in those files (if their owners add them) so there is
//!    one copy of each body; WeaponManager's bossDeathDelegate registration must use the same delegate identity as
//!    the owner's OnDestroy (see `method_delegate`).

use std::any::Any;
use std::cell::RefCell;
use std::collections::HashMap;
use std::rc::{Rc, Weak};

use crate::btb2::unity_compat as uc;
use crate::btb2::assembly_c_sharp::body_part::{BodyPart, BodyPartVirtual};
use crate::btb2::assembly_c_sharp::body_part_type::BodyPartType;
use crate::btb2::assembly_c_sharp::boss_script::{BossScript, BossScriptVirtual};
use crate::btb2::assembly_c_sharp::draggable_object::DraggableObject;
use crate::btb2::assembly_c_sharp::game_model::GameModel;
use crate::btb2::assembly_c_sharp::gh_const::GHConst;
use crate::btb2::assembly_c_sharp::gh_tool::GHTool;
use crate::btb2::assembly_c_sharp::play_scene::PlayScene;
use crate::btb2::assembly_c_sharp::stage_id::StageID;
use crate::btb2::assembly_c_sharp::weapon_id::WeaponID;
use crate::btb2::assembly_c_sharp::weapon_level::WeaponLevel;
use crate::btb2::assembly_c_sharp::weapon_manager::{WeaponManager, WeaponManagerVirtual, WeaponManager_Sever};
use crate::btb2::assembly_c_sharp::weapon_manager_handler::WeaponManagerHandler;
use crate::btb2::assembly_c_sharp::weapon_script::{WeaponScript, WeaponScriptVirtual};
use crate::btb2::assembly_c_sharp::wound_id::WoundID;
use crate::btb2::assembly_c_sharp::touch_type::TouchType;
use crate::engine::coroutine;
use crate::engine::physics::{self, Collider, Collision, ForceMode, QueryTriggerInteraction, Rigidbody};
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

/// `go.GetComponentsInChildren<Base>()` for a class with subclasses.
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

/// The component slot of a component `this` (found on its own GameObject by address).
pub fn slot_of_addr(go: &Gc<GameObject>, addr: usize) -> Option<CompSlot> {
    go.comps.iter().find(|s| Rc::as_ptr(&s.any) as *const u8 as usize == addr).cloned()
}

/// `this` (a generic WeaponScript subclass reference) as the `WeaponScript` reference C# passes around.
pub fn ws_dyn<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>) -> Option<Gc<dyn WeaponScriptVirtual>> {
    let go = this.weapon_script().base.game_object();
    let addr = this.addr();
    slot_of_addr(&go, addr).and_then(|s| WeaponScript::dyn_from_slot(&s))
}

/// `this` (a generic WeaponManager subclass reference) as `WeaponManager`.
pub fn wm_dyn<T: WeaponManagerVirtual + ?Sized>(this: &Gc<T>) -> Option<Gc<dyn WeaponManagerVirtual>> {
    let go = this.weapon_manager().base.game_object();
    let addr = this.addr();
    slot_of_addr(&go, addr).and_then(|s| WeaponManager::dyn_from_slot(&s))
}

/// A slot as a concrete component type (for `ws_cast` to a class without subclasses).
pub fn slot_as<T: Any>(s: &CompSlot) -> Option<Gc<T>> { Gc::<T>::from_any(&s.any) }
/// `weaponScript as Sub` (C# `as` cast of a WeaponScript reference to a subclass; null when it is not one).
pub fn ws_cast<D: ?Sized>(w: &Option<Gc<dyn WeaponScriptVirtual>>, conv: fn(&CompSlot) -> Option<Gc<D>>) -> Option<Gc<D>> {
    let w = w.as_ref()?;
    let go = w.weapon_script().base.game_object();
    slot_of_addr(&go, w.addr()).and_then(|s| conv(&s))
}

/// `go.GetComponent<WeaponScript>()` (WeaponScript or any subclass).
pub fn weapon_script_of(go: &Gc<GameObject>) -> Option<Gc<dyn WeaponScriptVirtual>> { get_dyn(go, WeaponScript::dyn_from_slot) }

/// `x.GetComponent<BodyPart>()`.
pub fn body_part_of(go: &Gc<GameObject>) -> Option<Gc<dyn BodyPartVirtual>> { get_dyn(go, BodyPart::dyn_from_slot) }

/// `go.rigidbody`.
pub fn rb(go: &Gc<GameObject>) -> Option<Gc<Rigidbody>> { go.get_component::<Rigidbody>() }

/// `go.collider`.
pub fn col(go: &Gc<GameObject>) -> Option<Gc<Collider>> { go.get_component::<Collider>() }

/// `collider.rigidbody`: Unity 4 Component.rigidbody = GetComponent<Rigidbody>() on the collider's own object
/// only (not attachedRigidbody, which also finds a parent's body).
pub fn col_rb(c: &Gc<Collider>) -> Option<Gc<Rigidbody>> { c.game_object().get_component::<Rigidbody>().filter(|r| !r.base.is_destroyed()) }

/// `GetComponent<SphereCollider>()`: the first Collider of sphere shape.
pub fn sphere_collider(go: &Gc<GameObject>) -> Option<Gc<Collider>> {
    go.get_components::<Collider>().into_iter().find(|c| c.is_sphere())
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
    c.m().shape_changed();
}
/// `go.AddComponent<destroyThisTimed>().destroyTime = t`.
pub fn add_destroy_this_timed(go: &Gc<GameObject>, t: f32) {
    let d = scene::add_component(go, crate::btb2::assembly_unity_script_firstpass::destroy_this_timed::destroyThisTimed::default());
    d.m().destroy_time = t;
}
/// `sphereCollider.radius`.
pub fn sphere_radius(c: &Gc<Collider>) -> f32 {
    match c.shape { physics::ColliderShape::Sphere { radius, .. } => radius, _ => 0.0 }
}
/// `sphereCollider.radius = v`.
pub fn set_sphere_radius(c: &Gc<Collider>, v: f32) {
    if let physics::ColliderShape::Sphere { radius, .. } = &mut c.m().shape { *radius = v; }
    c.m().shape_changed();
}

/// Unity `rigidbody != null` (false once destroyed).
pub fn rb_alive(r: &Option<Gc<Rigidbody>>) -> bool { r.as_ref().map(|r| !r.base.is_destroyed()).unwrap_or(false) }

/// `Physics.OverlapSphere(pos, r)` (layerMask = AllLayers, Unity 4 default).
pub fn overlap_sphere(pos: Vec3, r: f32) -> Vec<Gc<Collider>> {
    physics::overlap_sphere(pos, r, physics::ALL_LAYERS, QueryTriggerInteraction::UseGlobal)
}

/// `GameObject.Find(name)`: a plain name is any active object with that name; a name with '/' is a hierarchy path.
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
/// `rigidbody.AddForce(f, mode)`.
pub fn add_force_mode(r: &Gc<Rigidbody>, f: Vec3, mode: ForceMode) { r.add_force(f, mode) }
/// `rigidbody.AddTorque(t)` (ForceMode.Force).
pub fn add_torque(r: &Gc<Rigidbody>, t: Vec3) { r.add_torque(t, ForceMode::Force) }
/// `rigidbody.AddExplosionForce(force, pos, radius, upwards)` (ForceMode.Force).
pub fn add_explosion_force(r: &Gc<Rigidbody>, force: f32, pos: Vec3, radius: f32, upwards: f32) {
    r.add_explosion_force(force, pos, radius, upwards, ForceMode::Force)
}
/// `rigidbody.AddExplosionForce(force, pos, radius)` (upwardsModifier 0).
pub fn add_explosion_force3(r: &Gc<Rigidbody>, force: f32, pos: Vec3, radius: f32) {
    r.add_explosion_force(force, pos, radius, 0.0, ForceMode::Force)
}
/// `rigidbody.AddRelativeForce(f)` (ForceMode.Force).
pub fn add_relative_force(r: &Gc<Rigidbody>, f: Vec3) { r.add_relative_force(f, ForceMode::Force) }
pub fn add_relative_force_mode(r: &Gc<Rigidbody>, f: Vec3, mode: ForceMode) { r.add_relative_force(f, mode) }

/// `Object.Instantiate(prefab, pos, rot) as GameObject`.
pub fn instantiate(prefab: &Option<Gc<GameObject>>, pos: Vec3, rot: Quat) -> Option<Gc<GameObject>> {
    match prefab { Some(p) => uc::instantiate_at(p, pos, rot, None), None => None }
}
/// `Object.Instantiate(prefab) as GameObject`.
pub fn instantiate0(prefab: &Option<Gc<GameObject>>) -> Option<Gc<GameObject>> {
    match prefab { Some(p) => uc::instantiate(p), None => None }
}
/// `Object.Destroy(go)` (null-safe like Unity).
pub fn destroy(go: &Option<Gc<GameObject>>) { if let Some(g) = go { if !g.destroyed { scene::destroy(g); } } }
/// `Object.Destroy(go, t)`.
pub fn destroy_after(go: &Option<Gc<GameObject>>, t: f32) { if let Some(g) = go { scene::destroy_after(g, t); } }
/// `Object.Destroy(component)`.
pub fn destroy_comp<T: scene::Component>(c: &Option<Gc<T>>) {
    if let Some(c) = c {
        if c.base().is_destroyed() { return; }
        let go = c.base().game_object();
        if let Some(s) = slot_of_addr(&go, c.addr()) { scene::destroy_component(&s); }
    }
}
/// Unity `obj != null` on a GameObject (false once destroyed).
/// Unity `transform != null` (false once its GameObject is destroyed).
pub fn t_alive(t: &Option<Gc<Transform>>) -> bool { t.as_ref().map(|t| t.game_object.upgrade().map(|g| !g.destroyed).unwrap_or(false)).unwrap_or(false) }
pub fn alive(go: &Option<Gc<GameObject>>) -> bool { go.as_ref().map(|g| !g.destroyed).unwrap_or(false) }
/// Unity `component != null` (false once destroyed).
pub fn comp_alive<T: ?Sized + scene::Component>(c: &Option<Gc<T>>) -> bool { c.as_ref().map(|c| !c.base().is_destroyed()).unwrap_or(false) }
/// Unity `bodyPart != null` (false once destroyed).
pub fn bp_alive(bp: &Option<Gc<dyn BodyPartVirtual>>) -> bool { bp.as_ref().map(|b| !b.body_part().base.is_destroyed()).unwrap_or(false) }
/// Unity `boss != null` (false once destroyed).
pub fn boss_alive(b: &Option<Gc<dyn BossScriptVirtual>>) -> bool { b.as_ref().map(|b| !b.boss_script().base.is_destroyed()).unwrap_or(false) }
/// Unity `weaponScript != null` (false once destroyed).
pub fn ws_alive<T: WeaponScriptVirtual + ?Sized>(w: &Option<Gc<T>>) -> bool { w.as_ref().map(|w| !w.weapon_script().base.is_destroyed()).unwrap_or(false) }

/// `transform.parent = p` (Unity 4 property = SetParent(p, true)).
pub fn set_parent(t: &Gc<Transform>, p: Option<&Gc<Transform>>) { scene::set_parent(t, p, true) }
/// `gameObject.active = v` (Unity 4: the object only).
pub fn set_active(go: &Gc<GameObject>, v: bool) { scene::set_active(go, v) }

/// `go.renderer.enabled = v`: the object's renderer component (any component whose type name ends with "Renderer").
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
/// `go.renderer.material.color = c` (the first material of the object's MeshRenderer).
pub fn set_renderer_material_color(go: &Gc<GameObject>, c: crate::engine::Vec4) {
    if let Some(r) = go.get_component::<crate::engine::render::MeshRenderer>() {
        if let Some(m) = r.materials.first().cloned() { m.m().set_color("_Color", c); }
    }
}

/// `Vector3 == Vector3` (Unity: `sqrMagnitude < 9.99999944E-11f`).
pub fn v3_eq(a: Vec3, b: Vec3) -> bool { (a - b).length_squared() < 9.99999944E-11 }
/// `Vector3.Lerp(a, b, t)` (t clamped to 0..1 like Unity).
pub fn v3_lerp(a: Vec3, b: Vec3, t: f32) -> Vec3 { a.lerp(b, t.clamp(0.0, 1.0)) }
/// `Vector3.normalized` (zero below 1e-5 like Unity).
pub fn normalized(v: Vec3) -> Vec3 { let m = v.length(); if m > 1e-5 { v / m } else { Vec3::ZERO } }
/// `(int)f` (C# truncation, CLR rules for NaN / out of range).
pub fn f2i(f: f32) -> i32 { crate::engine::clr::f32_to_i32(f) }
/// `Quaternion.LookRotation(forward, up)` with `rotation.x = 0; rotation.y = 0;` (the 2D weapon facing).
/// PORT: the quaternion is not renormalized after zeroing x/y, as in the C# (Unity normalizes on assignment to
/// transform.rotation; `set_rot` does the same).
pub fn look_rotation_xy0(forward: Vec3, up: Vec3) -> Quat {
    let mut q = umath3::look_rotation(forward, up);
    q.x = 0.0;
    q.y = 0.0;
    q
}
/// `transform.rotation = q` (Unity normalizes the quaternion it is given).
pub fn set_rot(t: &Gc<Transform>, q: Quat) { t.m().set_rotation(q.normalize()); }
/// `transform.eulerAngles = e`.
pub fn set_euler(t: &Gc<Transform>, e: Vec3) { t.m().set_rotation(umath3::euler(e)); }
/// `transform.eulerAngles`.
pub fn euler(t: &Gc<Transform>) -> Vec3 { umath3::euler_angles(t.rotation()) }
/// `transform.localEulerAngles = e`.
pub fn set_local_euler(t: &Gc<Transform>, e: Vec3) { t.m().local_rotation = umath3::euler(e); }
/// `transform.localEulerAngles`.
pub fn local_euler(t: &Gc<Transform>) -> Vec3 { umath3::euler_angles(t.local_rotation) }
/// `transform.Rotate(axis, angle)` (Space.Self, degrees): localRotation * AngleAxis(angle, axis).
pub fn rotate_axis(t: &Gc<Transform>, axis: Vec3, angle_deg: f32) {
    let q = umath3::angle_axis(angle_deg, axis);
    let lr = t.local_rotation;
    t.m().local_rotation = lr * q;
}
/// `transform.Rotate(euler)` (Space.Self, degrees).
pub fn rotate_euler(t: &Gc<Transform>, e: Vec3) { t.m().rotate_euler(e); }
/// `transform.Translate(d)` (Space.Self): position += rotation * d.
pub fn translate_self(t: &Gc<Transform>, d: Vec3) {
    let p = t.position() + t.rotation() * d;
    t.m().set_position(p);
}
/// `transform.Translate(d, Space.World)`.
pub fn translate_world(t: &Gc<Transform>, d: Vec3) {
    let p = t.position() + d;
    t.m().set_position(p);
}
/// `transform.localScale = v`.
pub fn set_local_scale(t: &Gc<Transform>, v: Vec3) { t.m().local_scale = v; }

/// `GHConst.TAG_BODY_PART`.
pub fn tag_body_part() -> String { GHConst::tag_body_part() }
/// `GHConst.TAG_WALL`.
pub fn tag_wall() -> String { GHConst::tag_wall() }

/// `PlayScene.instance` (unwrapped: weapons only exist in the play scene).
pub fn ps() -> Gc<PlayScene> { PlayScene::instance().expect("PlayScene.instance") }
/// `PlayScene.instance.GetBoss()`.
pub fn get_boss() -> Option<Gc<dyn BossScriptVirtual>> { ps().get_boss() }
/// `GameModel.instance`.
/// `PlayScene.instance.GetBoss().head.gameObject`.
pub fn boss_head_go() -> Gc<GameObject> { get_boss().expect("boss").boss_script().head.clone().expect("head").body_part().base.game_object() }
/// `boss.head.gameObject` for a given boss.
pub fn boss_part_go_head(b: &Gc<dyn BossScriptVirtual>) -> Gc<GameObject> { b.boss_script().head.clone().expect("head").body_part().base.game_object() }
/// `PlayScene.instance.GetBoss().body.gameObject`.
pub fn boss_body_go() -> Gc<GameObject> { get_boss().expect("boss").boss_script().body.clone().expect("body").body_part().base.game_object() }
pub fn gm() -> Gc<GameModel> { GameModel::instance().expect("GameModel.instance") }
/// `GameModel.instance.serverVars.isInReview || GameModel.instance.BelowLevelToHaveBlood()`.
pub fn no_blood() -> bool {
    let g = gm();
    g.server_vars().expect("serverVars").is_in_review || g.below_level_to_have_blood()
}

/// `Resources.Load(path) as GameObject`: the prefab asset copy's root (instantiate it with `instantiate`).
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

/// `GHTool.PlaySound(array, pos)`.
pub fn play_sounds(a: &Vec<Option<Gc<crate::engine::audio::AudioClip>>>, pos: Vec3) { GHTool::play_sound_1(&mut a.clone(), pos); }
/// `GHTool.PlaySound(array, pos, volume)`.
pub fn play_sounds_vol(a: &Vec<Option<Gc<crate::engine::audio::AudioClip>>>, pos: Vec3, vol: f32) { GHTool::play_sound(&mut a.clone(), pos, vol); }

/// `StartCoroutine("Name")` / `StartCoroutine(Name())` of an `IEnumerator`-returning (virtual) method, by name so a
/// later `StopCoroutine("Name")` finds it.
pub fn start_named_ie(owner: &scene::Base, name: &str, ie: uc::IEnumerator) {
    if let Some(f) = ie.take() { coroutine::start_coroutine_named_boxed(owner, name, f); }
}
/// `StartCoroutine("Name")` of an async body.
pub fn start_named(owner: &scene::Base, name: &str, fut: impl std::future::Future<Output = ()> + 'static) {
    coroutine::start_coroutine_named(owner, name, fut);
}
/// `StopCoroutine("Name")`.
pub fn stop_named(owner: &scene::Base, name: &str) { coroutine::stop_coroutine_named(owner, name); }
/// `StartCoroutine(X())`.
pub fn start(owner: &scene::Base, fut: impl std::future::Future<Output = ()> + 'static) { coroutine::start_coroutine(owner, fut); }

/// `MonoBehaviour.print(s)` / `Debug.Log(s)`.
pub fn print(s: &str) { crate::info!("{}", s); }

/// `GetComponent<ParticleSystem>().enableEmission = v` (Unity 4 Shuriken).
pub fn ps_set_enable_emission(p: &Gc<crate::engine::particles::ParticleSystem>, v: bool) { p.m().emission.enabled = v; }
/// `particleSystem.loop = v`.
pub fn ps_set_loop(p: &Gc<crate::engine::particles::ParticleSystem>, v: bool) { p.m().main.looping = v; }

/// `particleEmitter.emit = v` (Unity 4 legacy particles).
/// (uc::ParticleEmitter is the engine's legacy emitter now; these were no-ops while it was a stub.)
pub fn pe_set_emit(pe: &Gc<uc::ParticleEmitter>, v: bool) { pe.m().emit = v; }
/// `particleEmitter.localVelocity = v`.
pub fn pe_set_local_velocity(pe: &Gc<uc::ParticleEmitter>, v: Vec3) { pe.m().local_velocity = v; }

// ------------------------------------------------------------------ delegates

thread_local! {
    /// Combined delegate (by address) -> (weak handle, its invocation list as `Box<(Weak<D>, Vec<Rc<D>>)>`).
    static MULTICAST: RefCell<HashMap<usize, Box<dyn Any>>> = RefCell::new(HashMap::new());
    /// `new D(obj.Method)` values: (target address, method name, delegate type) -> the one delegate value.
    static METHOD_DELEGATES: RefCell<HashMap<(usize, &'static str, std::any::TypeId), Box<dyn Any>>> = RefCell::new(HashMap::new());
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
/// Entries match when they are the same `Rc`; `method_delegate` makes `new D(obj.Method)` the same `Rc` each time.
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

/// `new D(target.Method)`: the same delegate value for the same (target, method), like C# delegate equality.
pub fn method_delegate<D: ?Sized + 'static>(target: usize, method: &'static str, make: impl FnOnce() -> Rc<D>) -> Rc<D> {
    let key = (target, method, std::any::TypeId::of::<Rc<D>>());
    if let Some(d) = METHOD_DELEGATES.with(|m| m.borrow().get(&key).and_then(|b| b.downcast_ref::<Rc<D>>()).cloned()) {
        return d;
    }
    let d = make();
    METHOD_DELEGATES.with(|m| m.borrow_mut().insert(key, Box::new(d.clone()) as Box<dyn Any>));
    d
}

/// Multicast builder for `WeaponScript.DestroyWeaponDelegate`.
pub fn mc_destroy_weapon(v: Vec<Rc<dyn Fn(Option<Gc<dyn WeaponScriptVirtual>>)>>) -> Rc<dyn Fn(Option<Gc<dyn WeaponScriptVirtual>>)> {
    Rc::new(move |w| for f in v.iter() { f(w.clone()) })
}
/// Multicast builder for a `delegate void D(Collider c)` (e.g. SpinningTorchFlameScript.FlameTriggerDelegate).
pub fn mc_collider(v: Vec<Rc<dyn Fn(Option<Gc<Collider>>)>>) -> Rc<dyn Fn(Option<Gc<Collider>>)> {
    Rc::new(move |c| for f in v.iter() { f(c.clone()) })
}
/// Multicast builder for a `delegate void D()`.
pub fn mc_void(v: Vec<Rc<dyn Fn()>>) -> Rc<dyn Fn()> {
    Rc::new(move || for f in v.iter() { f() })
}
/// Multicast builder for `BossScript.BossDeathDelegate`.
pub fn mc_boss_death(v: Vec<Rc<dyn Fn(bool, crate::btb2::assembly_c_sharp::boss_id::BossID, WeaponID, Option<Gc<dyn BodyPartVirtual>>)>>)
    -> Rc<dyn Fn(bool, crate::btb2::assembly_c_sharp::boss_id::BossID, WeaponID, Option<Gc<dyn BodyPartVirtual>>)> {
    Rc::new(move |a, b, c, d| for f in v.iter() { f(a, b, c, d.clone()) })
}
/// Multicast builder for `WeaponInfo.UpdatedWeaponLevelDelegate`.
pub fn mc_weapon_level(v: Vec<Rc<dyn Fn(WeaponLevel)>>) -> Rc<dyn Fn(WeaponLevel)> {
    Rc::new(move |l| for f in v.iter() { f(l) })
}

/// `new WeaponScript.DestroyWeaponDelegate(DestroyWeaponHandler)` of a weapon manager.
pub fn wm_destroy_weapon_handler_delegate<T: WeaponManagerVirtual + ?Sized>(this: &Gc<T>) -> Rc<dyn Fn(Option<Gc<dyn WeaponScriptVirtual>>)> {
    let w = this.downgrade();
    method_delegate(this.addr(), "DestroyWeaponHandler", move || {
        Rc::new(move |ws: Option<Gc<dyn WeaponScriptVirtual>>| { if let Some(t) = w.upgrade() { t.destroy_weapon_handler(ws); } })
            as Rc<dyn Fn(Option<Gc<dyn WeaponScriptVirtual>>)>
    })
}

/// `new BossScript.BossDeathDelegate(bossDeathHandler)` of a weapon manager.
pub fn wm_boss_death_handler_delegate<T: WeaponManagerVirtual + ?Sized>(this: &Gc<T>)
    -> Rc<dyn Fn(bool, crate::btb2::assembly_c_sharp::boss_id::BossID, WeaponID, Option<Gc<dyn BodyPartVirtual>>)> {
    let w = this.downgrade();
    method_delegate(this.addr(), "bossDeathHandler", move || {
        Rc::new(move |a: bool, b: crate::btb2::assembly_c_sharp::boss_id::BossID, c: WeaponID, d: Option<Gc<dyn BodyPartVirtual>>| {
            if let Some(t) = w.upgrade() { t.boss_death_handler(a, b, c, d); }
        }) as Rc<dyn Fn(bool, crate::btb2::assembly_c_sharp::boss_id::BossID, WeaponID, Option<Gc<dyn BodyPartVirtual>>)>
    })
}

// ------------------------------------------------------------------ WeaponScript base bodies (q4's file)

/// `WeaponScript.Awake()` body.
// protected virtual void Awake()
// {
//     theTransform = base.transform;
// }
pub fn ws_awake<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    let t = this.weapon_script().base.transform();
    this.m().weapon_script_mut().the_transform = Some(t);
}

/// `WeaponScript.Start()` body.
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

/// `WeaponScript.Update()` body: empty.
pub fn ws_update<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>) { let _ = this; }

/// `WeaponScript.WeaponAction(...)` body: empty.
pub fn ws_weapon_action<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>) { let _ = this; }

/// `WeaponScript.InitWeaponScript(iTouchedGO, iWeaponPosition, iWeaponLevel)` body.
// public virtual void InitWeaponScript(GameObject iTouchedGO, Vector3 iWeaponPosition, WeaponLevel iWeaponLevel)
// {
//     InitWeaponScript(iWeaponPosition, (int)iWeaponLevel);
// }
pub fn ws_init_weapon_script<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_touched_go: Option<Gc<GameObject>>, i_weapon_position: Vec3, i_weapon_level: WeaponLevel) {
    let _ = i_touched_go;
    this.clone().init_weapon_script_1(i_weapon_position, i_weapon_level as i32);
}

/// `WeaponScript.InitWeaponScript(iWeaponPosition, iWeaponLevel)` body.
// public virtual void InitWeaponScript(Vector3 iWeaponPosition, int iWeaponLevel)
// {
//     Vector3 position = iWeaponPosition;
//     if (weaponInFrontOfBoss) position.z = -0.54f; else position.z = -0.48f;
//     theTransform.position = position;
//     weaponLevelInInt = 0;
//     if (iWeaponLevel == 1) weaponLevelInInt = 1;
//     SetAlternateImage();
// }
pub fn ws_init_weapon_script_1<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_weapon_position: Vec3, i_weapon_level: i32) {
    let mut position = i_weapon_position;
    if this.weapon_script().weapon_in_front_of_boss {
        position.z = -0.54;
    } else {
        position.z = -0.48;
    }
    this.weapon_script().the_transform.clone().expect("theTransform").m().set_position(position);
    this.m().weapon_script_mut().bk_weapon_level_in_int = 0;
    if i_weapon_level == 1 {
        this.m().weapon_script_mut().bk_weapon_level_in_int = 1;
    }
    this.clone().set_alternate_image();
}

/// `WeaponScript.OnCollisionEnter(iCollision)` body.
// protected virtual void OnCollisionEnter(Collision iCollision)  (see weapon_script.rs for the C#)
pub fn ws_on_collision_enter<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_collision: &Collision) {
    if !this.weapon_script().has_collided {
        let game_object: Option<Gc<GameObject>>;
        if i_collision.game_object.tag == tag_body_part() {
            game_object = WeaponScript::get_explosion_prefab_on_boss(this);
            play_sounds(&this.weapon_script().collide_boss_sounds, i_collision.transform().position());
            if this.weapon_script().weapon_id == WeaponID::BB && random::value() > 0.8 {
                WeaponScript::send_boss_damage_1(this, i_collision, false);
                let boss = get_boss().expect("boss");
                if !BossScript::is_boss_dead(&boss) {
                    BossScript::set_boss_expression_with_sound_2(&boss,
                        crate::btb2::assembly_c_sharp::boss_expression::BossExpression::Laugh,
                        crate::btb2::assembly_c_sharp::boss_sound::BossSound::ShortLaugh1);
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
        let p = w.the_transform.clone().expect("theTransform").position();
        this.clone().do_explosion_1(game_object, f, tq, r, u, p);
        if this.weapon_script().remain_prefabs.len() > 0 {
            let rp = this.weapon_script().remain_prefabs[0].clone();
            this.clone().create_remains(Some(i_collision.game_object.clone()), i_collision.transform().position(), rp);
        }
    }
    this.m().weapon_script_mut().has_collided = true;
}

/// `WeaponScript.DoExplosion(iPosition)` body.
// public virtual void DoExplosion(Vector3 iPosition)
// {
//     GameObject gameObject = null;
//     gameObject = GetExplosionPrefabOnWall();
//     if (gameObject == null) gameObject = destroyPSPrefab;
//     if (gameObject == null) gameObject = GetExplosionPrefabOnBoss();
//     DoExplosion(gameObject, explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, iPosition);
// }
pub fn ws_do_explosion<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_position: Vec3) {
    let mut game_object = WeaponScript::get_explosion_prefab_on_wall(this);
    if game_object.is_none() {
        game_object = this.weapon_script().destroy_ps_prefab.clone();
    }
    if game_object.is_none() {
        game_object = WeaponScript::get_explosion_prefab_on_boss(this);
    }
    let w = this.weapon_script();
    let (f, tq, r, u) = (w.explosion_force, w.explosion_torque, w.explosion_radius, w.explosion_upward_mult);
    this.clone().do_explosion_1(game_object, f, tq, r, u, i_position);
}

/// `WeaponScript.DoExplosion(iExplosionPrefab, iForce, iTorque, iRadius, iUpwardMult, iPosition)` body.
// protected virtual void DoExplosion(GameObject iExplosionPrefab, float iForce, float iTorque, float iRadius, float iUpwardMult, Vector3 iPosition)
// {
//     if ((GameModel.instance.serverVars.isInReview || GameModel.instance.BelowLevelToHaveBlood()) && iExplosionPrefab != null)
//     {
//         string text = iExplosionPrefab.name;
//         if (text != null && text.ToLower().Contains("blood"))
//         {
//             iExplosionPrefab = ((explosionPSOnWallPrefab.Length <= 0) ? null : explosionPSOnWallPrefab[0]);
//         }
//     }
//     Vector3 iPosition2 = iPosition;
//     if (explosionPSInFrontOfBoss) iPosition2.z = -0.7f;
//     if (iExplosionPrefab != null) PlayScene.instance.InstantiateManagedGO(iExplosionPrefab, iPosition2, Quaternion.identity);
//     GHTool.PlaySound(explosionSounds, iPosition, soundVolume);
//     AddForceAndTorque(iForce, iTorque, iRadius, iUpwardMult, iPosition);
// }
pub fn ws_do_explosion_1<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_explosion_prefab: Option<Gc<GameObject>>, i_force: f32, i_torque: f32, i_radius: f32, i_upward_mult: f32, i_position: Vec3) {
    let mut i_explosion_prefab = i_explosion_prefab;
    if no_blood() && i_explosion_prefab.is_some() {
        let text = i_explosion_prefab.as_ref().unwrap().name.clone();
        if text.to_lowercase().contains("blood") {
            let w = this.weapon_script();
            i_explosion_prefab = if w.explosion_ps_on_wall_prefab.len() <= 0 { None } else { w.explosion_ps_on_wall_prefab[0].clone() };
        }
    }
    let mut i_position2 = i_position;
    if this.weapon_script().explosion_ps_in_front_of_boss {
        i_position2.z = -0.7;
    }
    if i_explosion_prefab.is_some() {
        ps().instantiate_managed_go(i_explosion_prefab, i_position2, Quat::IDENTITY);
    }
    let v = this.weapon_script().sound_volume;
    play_sounds_vol(&this.weapon_script().explosion_sounds, i_position, v);
    WeaponScript::add_force_and_torque(this, i_force, i_torque, i_radius, i_upward_mult, i_position);
}

/// `WeaponScript.DestroyWeapon()` body.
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
        scene::destroy(&go);
        if this.weapon_script().destroy_ps_prefab.is_some() {
            ps().instantiate_managed_go(this.weapon_script().destroy_ps_prefab.clone(), go.transform.position(), Quat::IDENTITY);
        }
    }
}

/// `WeaponScript.OnDestroy()` body.
// protected virtual void OnDestroy()
// {
//     if (destroyWeaponDelegate != null) destroyWeaponDelegate(this);
// }
pub fn ws_on_destroy<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    if let Some(d) = this.weapon_script().destroy_weapon_delegate.clone() {
        d(ws_dyn(this));
    }
}

// ------------------------------------------------------------------ WeaponManager base bodies (q4's file)

/// `WeaponManager.Awake()` body.
// protected virtual void Awake()
// {
//     theTransform = base.transform;
//     if (!canAutoFire) coolDownInitialAutoFire = 9999f;
// }
pub fn wm_awake<T: WeaponManagerVirtual + ?Sized>(this: &Gc<T>) {
    let t = this.weapon_manager().base.transform();
    let s = this.m().weapon_manager_mut();
    s.the_transform = Some(t);
    if !s.can_auto_fire {
        s.cool_down_initial_auto_fire = 9999.0;
    }
}

/// `WeaponManager.Start()` body.
// protected virtual void Start()
// {
//     BossScript.bossDeathDelegate = (BossScript.BossDeathDelegate)Delegate.Combine(BossScript.bossDeathDelegate, new BossScript.BossDeathDelegate(bossDeathHandler));
// }
pub fn wm_start<T: WeaponManagerVirtual + ?Sized>(this: &Gc<T>) {
    let d = wm_boss_death_handler_delegate(this);
    BossScript::set_boss_death_delegate(delegate_combine(BossScript::boss_death_delegate(), Some(d), mc_boss_death));
}

/// `WeaponManager.Update()` body.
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

/// `WeaponManager.GetWeaponLevel()` body (non-virtual; ported here so q3's managers do not depend on q4's port).
pub fn wm_get_weapon_level<T: WeaponManagerVirtual + ?Sized>(this: &Gc<T>) -> i32 {
    let result = 0;
    if this.weapon_manager().weapon_level == WeaponLevel::Maxed {
        return 1;
    }
    result
}

/// `WeaponManager.InitWeaponManager(iWeaponID)` body.
pub fn wm_init_weapon_manager<T: WeaponManagerVirtual + ?Sized>(this: &Gc<T>, i_weapon_id: WeaponID) {
    this.m().weapon_manager_mut().weapon_id = i_weapon_id;
    let weapon_info = gm().get_weapon_info(i_weapon_id);
    if weapon_info.is_none() {
        match i_weapon_id {
            WeaponID::FruitNinja => return,
            WeaponID::None | WeaponID::StageWeapon => {}
            _ => {
                crate::error!("Can't find Weapon info for weapon Manager");
                return;
            }
        }
    }
    if let Some(wi) = &weapon_info {
        let w = this.downgrade();
        let d = method_delegate(this.addr(), "UpdatedWeaponLevelHandler", move || {
            Rc::new(move |l: WeaponLevel| { if let Some(t) = w.upgrade() { WeaponManager::updated_weapon_level_handler(&t, l); } }) as Rc<dyn Fn(WeaponLevel)>
        });
        let cur = wi.updated_weapon_level_delegate.clone();
        wi.m().updated_weapon_level_delegate = delegate_combine(cur, Some(d), mc_weapon_level);
    }
    // C#: `weaponInfo.weaponLevel` with weaponInfo == null (WeaponID.None / StageWeapon) throws NullReferenceException.
    let wl = weapon_info.expect("weaponInfo").weapon_level();
    let s = this.m().weapon_manager_mut();
    s.weapon_level = wl;
    if s.weapon_level == WeaponLevel::Locked {
        s.weapon_level = WeaponLevel::Unlocked;
    }
    s.the_transform.clone().expect("theTransform").m().set_position(GHConst::pos_off_screen());
}

/// `WeaponManager.WeaponManagerAction(...)` body.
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
                    let lvl = wm_get_weapon_level(this) as usize;
                    let s = this.m().weapon_manager_mut();
                    s.is_auto_firing = true;
                    s.cool_down_timer = s.cool_down_auto_fire[lvl];
                }
            }
            TouchType::OnEnded => {
                if this.weapon_manager().swipe_timer > 0.0 {
                    if sqr_magnitude > 400.0 {
                        flag = true;
                        let lvl = wm_get_weapon_level(this) as usize;
                        let s = this.m().weapon_manager_mut();
                        s.cool_down_timer = s.cool_down_click[lvl];
                    } else if this.weapon_manager().cool_down_timer <= 0.0 && !this.weapon_manager().is_auto_firing {
                        flag = true;
                        let lvl = wm_get_weapon_level(this) as usize;
                        let s = this.m().weapon_manager_mut();
                        s.cool_down_timer = s.cool_down_click[lvl];
                    }
                }
            }
            _ => {}
        }
        if flag {
            let s = this.weapon_manager();
            let mut num = sqr_magnitude / crate::engine::random::powf(1.0 - s.swipe_timer, 2.0);
            num /= 30.0;
            let mut i_launch_force = s.launch_force;
            if s.tap_to_auto_aim {
                i_launch_force = s.launch_force;
            } else if num < 0.1 {
                i_launch_force = s.launch_force * 0.1;
            } else if num < 1.0 {
                i_launch_force = s.launch_force * num;
            }
            this.clone().create_weapon(i_touched_go, i_began_pos, i_ended_pos, i_launch_force, i_touch_type);
        }
    }
}

/// `WeaponManager.CreateWeapon(...)` body.
pub fn wm_create_weapon<T: WeaponManagerVirtual + ?Sized>(this: &Gc<T>, i_touched_go: Option<Gc<GameObject>>, i_began_pos: Vec3, i_ended_pos: Vec3, i_launch_force: f32, i_touch_type: TouchType) -> Option<Gc<dyn WeaponScriptVirtual>> {
    let _ = i_touch_type;
    let mut weapon_script: Option<Gc<dyn WeaponScriptVirtual>> = None;
    let num = wm_get_weapon_level(this) as usize;
    let mut flag = false;
    let s = this.weapon_manager();
    if s.current_weapon_count < s.maximum_count[num] || s.maximum_count[num] < 0 || !s.max_count_prevents_creation {
        flag = true;
    }
    let prefab_ws = s.weapon_prefab.as_ref().and_then(|p| weapon_script_of(p));
    if flag && s.maximum_count[num] > 0 && s.current_weapon_count >= s.maximum_count[num] && !s.max_count_prevents_creation && prefab_ws.is_some() {
        WeaponManagerHandler::remove_weapon_go(s.weapon_id, prefab_ws.as_ref().unwrap().weapon_script().destroy_time);
    }
    if flag {
        let s = this.weapon_manager();
        let game_object: Option<Gc<GameObject>> = if !s.register_weapon {
            instantiate0(&s.weapon_prefab)
        } else {
            WeaponManagerHandler::instantiate_weapon_1(s.weapon_prefab.clone())
        };
        if let Some(game_object) = game_object {
            weapon_script = weapon_script_of(&game_object);
            let weapon_script2 = weapon_script.clone().expect("weaponScript");
            let d = wm_destroy_weapon_handler_delegate(this);
            let cur = weapon_script2.weapon_script().destroy_weapon_delegate.clone();
            weapon_script2.m().weapon_script_mut().destroy_weapon_delegate = delegate_combine(cur, Some(d), mc_destroy_weapon);
            this.m().weapon_manager_mut().current_weapon_count += 1;
            let wl = this.weapon_manager().weapon_level;
            weapon_script2.clone().init_weapon_script(i_touched_go, i_ended_pos, wl);
            let tap = this.weapon_manager().tap_to_auto_aim;
            this.clone().launch_weapon(weapon_script.clone(), i_ended_pos - i_began_pos, i_launch_force, tap);
        }
    }
    weapon_script
}

/// `WeaponManager.LaunchWeapon(...)` body.
pub fn wm_launch_weapon<T: WeaponManagerVirtual + ?Sized>(this: &Gc<T>, i_weapon_script: Option<Gc<dyn WeaponScriptVirtual>>, i_launch_vector: Vec3, i_launch_force: f32, i_tap_to_auto_aim: bool) {
    let ws = i_weapon_script.expect("iWeaponScript");
    let ws_go = ws.weapon_script().base.game_object();
    let mut forward = Vec3::ZERO;
    if i_launch_vector.length_squared() > 0.001 {
        forward = i_launch_vector;
    } else if i_tap_to_auto_aim {
        let boss = get_boss();
        if !boss_alive(&boss) {
            return;
        }
        let boss = boss.unwrap();
        let head = boss.boss_script().head.clone().expect("head").body_part().base.transform().position();
        let body = boss.boss_script().body.clone().expect("body").body_part().base.transform().position();
        let vector = (head - body) * random::value() + body;
        let position = ws_go.transform.position();
        forward = vector - position;
    } else if i_launch_vector.length_squared() < 0.001 {
        let num = -0.3f32;
        let num2 = 0.3f32;
        let x = (num - num2) * random::value() + num2;
        forward = Vec3::new(x, 1.0, 0.0);
        let component = ws_go.get_component::<DraggableObject>();
        if let Some(c) = component {
            c.m().is_draggable = false;
            start(&this.weapon_manager().base, WeaponManager::wait_and_enable_dragger(this.clone(), Some(c)));
        }
    }
    add_force_mode(&rb(&ws_go).expect("rigidbody"), normalized(forward) * i_launch_force, ForceMode::Acceleration);
    let rotation = look_rotation_xy0(forward, Vec3::new(0.0, 0.0, -1.0));
    set_rot(&ws_go.transform, rotation);
}

/// `WeaponManager.DeselectWeaponManager()` body.
// public virtual void DeselectWeaponManager()
// {
//     StopCoroutine("DestroyManagerSoon");
//     StartCoroutine("DestroyManagerSoon");
// }
pub fn wm_deselect_weapon_manager<T: WeaponManagerVirtual + ?Sized>(this: &Gc<T>) {
    stop_named(&this.weapon_manager().base, "DestroyManagerSoon");
    let ie = this.clone().destroy_manager_soon();
    start_named_ie(&this.weapon_manager().base, "DestroyManagerSoon", ie);
}

/// `WeaponManager.DestroyManagerSoon()` body (an IEnumerator).
// protected virtual IEnumerator DestroyManagerSoon()
// {
//     yield return new WaitForSeconds(DEFAULT_WEAPON_MANAGER_DESTROY_TIME);
//     if (base.gameObject != null) CheckAndDestroyWeaponManager();
// }
pub fn wm_destroy_manager_soon<T: WeaponManagerVirtual + ?Sized>(this: &Gc<T>) -> uc::IEnumerator {
    let this = this.clone();
    uc::IEnumerator::new(async move {
        let t = this.weapon_manager().default_weapon_manager_destroy_time;
        coroutine::wait_seconds(t).await;
        if !this.weapon_manager().base.game_object().destroyed {
            this.clone().check_and_destroy_weapon_manager();
        }
    })
}

/// `WeaponManager.CheckAndDestroyWeaponManager()` body.
pub fn wm_check_and_destroy_weapon_manager<T: WeaponManagerVirtual + ?Sized>(this: &Gc<T>) {
    let s = this.weapon_manager();
    if s.current_weapon_count > 0 || ps().get_current_weapon_id() == s.weapon_id {
        return;
    }
    // try { if (this != null && base.gameObject != null) Destroy(base.gameObject); } catch { LogWarning }
    if !s.base.is_destroyed() {
        let go = s.base.game_object();
        if !go.destroyed {
            scene::destroy(&go);
        }
    }
}

/// `WeaponManager.ReselectWeaponManager()` body.
// public virtual void ReselectWeaponManager()
// {
//     MonoBehaviour.print("Reselected : " + weaponID);
// }
pub fn wm_reselect_weapon_manager<T: WeaponManagerVirtual + ?Sized>(this: &Gc<T>) {
    print(&format!("Reselected : {:?}", this.weapon_manager().weapon_id));
}

/// `WeaponManager.DestroyWeaponHandler(iWeaponScript)` body.
// protected virtual void DestroyWeaponHandler(WeaponScript iWeaponScript)
// {
//     iWeaponScript.destroyWeaponDelegate = (WeaponScript.DestroyWeaponDelegate)Delegate.Remove(iWeaponScript.destroyWeaponDelegate, new WeaponScript.DestroyWeaponDelegate(DestroyWeaponHandler));
//     currentWeaponCount--;
//     CheckAndDestroyWeaponManager();
// }
pub fn wm_destroy_weapon_handler<T: WeaponManagerVirtual + ?Sized>(this: &Gc<T>, i_weapon_script: Option<Gc<dyn WeaponScriptVirtual>>) {
    let ws = i_weapon_script.expect("iWeaponScript");
    let d = wm_destroy_weapon_handler_delegate(this);
    let cur = ws.weapon_script().destroy_weapon_delegate.clone();
    ws.m().weapon_script_mut().destroy_weapon_delegate = delegate_remove(cur, Some(d), mc_destroy_weapon);
    this.m().weapon_manager_mut().current_weapon_count -= 1;
    this.clone().check_and_destroy_weapon_manager();
}

/// `WeaponManager.bossDeathHandler(...)` body.
pub fn wm_boss_death_handler<T: WeaponManagerVirtual + ?Sized>(this: &Gc<T>, i_is_dramatic_kill: bool, i_boss_id: crate::btb2::assembly_c_sharp::boss_id::BossID, i_weapon_id: WeaponID, i_body_part: Option<Gc<dyn BodyPartVirtual>>) {
    let _ = (i_is_dramatic_kill, i_boss_id);
    let s = this.weapon_manager();
    if i_weapon_id == s.weapon_id && GameModel::is_rated_r() {
        if s.sever_limbs_on_kill == WeaponManager_Sever::contactedLimbOnly && random::value() < s.sever_chance {
            let go = i_body_part.expect("iBodyPart").body_part().base.game_object();
            BossScript::sever_boss_limb_3(&get_boss().expect("boss"), Some(go), true);
        } else if s.sever_limbs_on_kill == WeaponManager_Sever::allLimbs && random::value() < s.sever_chance {
            let boss = get_boss().expect("boss");
            BossScript::sever_boss_limb_1(&boss, BodyPartType::Head, true);
            BossScript::sever_boss_limb_1(&boss, BodyPartType::LeftFoot, true);
            BossScript::sever_boss_limb_1(&boss, BodyPartType::RightFoot, true);
            BossScript::sever_boss_limb_1(&boss, BodyPartType::LeftHand, true);
            BossScript::sever_boss_limb_1(&boss, BodyPartType::RightHand, true);
        }
    }
}

/// `WeaponManager.OnDestroy()` body.
// protected virtual void OnDestroy()
// {
//     BossScript.bossDeathDelegate = (BossScript.BossDeathDelegate)Delegate.Remove(BossScript.bossDeathDelegate, new BossScript.BossDeathDelegate(bossDeathHandler));
// }
pub fn wm_on_destroy<T: WeaponManagerVirtual + ?Sized>(this: &Gc<T>) {
    let d = wm_boss_death_handler_delegate(this);
    BossScript::set_boss_death_delegate(delegate_remove(BossScript::boss_death_delegate(), Some(d), mc_boss_death));
}

/// Shared tail of the 6-argument `DoExplosion(prefab, explosionForce, explosionTorque, explosionRadius,
/// explosionUpwardMult, pos)` call with the weapon's own explosion fields (virtual dispatch).
pub fn ws_do_explosion_fields<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>, prefab: Option<Gc<GameObject>>, pos: Vec3) {
    let w = this.weapon_script();
    let (f, tq, r, u) = (w.explosion_force, w.explosion_torque, w.explosion_radius, w.explosion_upward_mult);
    this.clone().do_explosion_1(prefab, f, tq, r, u, pos);
}
/// `base.weaponLevelInInt` as an index.
pub fn lvl<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>) -> usize { WeaponScript::weapon_level_in_int(this) as usize }
/// `base.transform.position` of a weapon.
pub fn wpos<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>) -> Vec3 { this.weapon_script().base.transform().position() }
/// `base.gameObject` of a weapon.
pub fn wgo<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>) -> Gc<GameObject> { this.weapon_script().base.game_object() }
/// `base.gameObject` of a manager.
pub fn mgo<T: WeaponManagerVirtual + ?Sized>(this: &Gc<T>) -> Gc<GameObject> { this.weapon_manager().base.game_object() }

// ------------------------------------------------------------------ MeleeWeaponScript base bodies (owner: other job)
use crate::btb2::assembly_c_sharp::melee_weapon_script::{MeleeWeaponScript, MeleeWeaponScriptVirtual};
use crate::btb2::assembly_c_sharp::sword_action_melee_weapon_script::SwordActionMeleeWeaponScriptVirtual;
use crate::btb2::assembly_c_sharp::grenade_weapon_script::GrenadeWeaponScriptVirtual;

/// `MeleeWeaponScript.RunHitCoolDownTimer()` body.
pub async fn melee_run_hit_cool_down_timer<T: MeleeWeaponScriptVirtual + ?Sized>(this: Gc<T>) {
    let t = this.melee_weapon_script().hit_cool_down_time;
    coroutine::wait_seconds(t).await;
    this.m().melee_weapon_script_mut().has_collided_boss = false;
}

/// `MeleeWeaponScript.Start()` body.
pub fn melee_start<T: MeleeWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    ws_start(this);
    if alive(&this.melee_weapon_script().dragger) {
        let d = this.melee_weapon_script().dragger.clone().unwrap();
        this.m().melee_weapon_script_mut().drag_script = d.get_component::<DraggableObject>();
    } else {
        crate::warn!("{:?} HAS NO DRAGGER!", this.weapon_script().weapon_id);
    }
    this.m().melee_weapon_script_mut().minimum_ypos = ps().get_stage_floor_y() - 2.0;
}

/// `MeleeWeaponScript.Update()` body.
pub fn melee_update<T: MeleeWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    ws_update(this);
    let m = this.melee_weapon_script();
    if comp_alive(&m.wall_collider) && comp_alive(&m.drag_script) {
        let dragged = m.drag_script.as_ref().unwrap().is_being_dragged;
        m.wall_collider.as_ref().unwrap().set_enabled(!dragged);
    }
    let tt = this.weapon_script().the_transform.clone().expect("theTransform");
    if tt.position().y < this.melee_weapon_script().minimum_ypos && this.weapon_script().weapon_id != WeaponID::ThorsHammer {
        let mut position = ps().get_current_stage().expect("currentStage").stage_script().base.transform().position();
        position.z = tt.position().z;
        tt.m().set_position(position);
    }
}

/// `MeleeWeaponScript.OnCollisionEnter(iCollision)` body.
pub fn melee_on_collision_enter<T: MeleeWeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_collision: &Collision) {
    let sqr_magnitude = rb(&wgo(this)).expect("rigidbody").velocity.length_squared();
    let game_object: Option<Gc<GameObject>>;
    let tag = i_collision.game_object.tag.clone();
    if !this.melee_weapon_script().has_collided_boss && tag == tag_body_part() && sqr_magnitude >= this.melee_weapon_script().hit_boss_velocity_square {
        let l = lvl(this);
        game_object = if !GameModel::is_rated_r() { this.weapon_script().explosion_ps_on_boss_prefab[l].clone() } else { this.weapon_script().explosion_psrr_on_boss_prefab[l].clone() };
        let mut _flag = true;
        let ds = this.melee_weapon_script().drag_script.clone();
        if comp_alive(&ds) && !ds.as_ref().unwrap().is_being_dragged {
            _flag = false;
        }
        WeaponScript::send_boss_melee_damage(this, i_collision, ds.expect("dragScript").is_being_dragged);
        this.m().melee_weapon_script_mut().has_collided_boss = true;
        start_named(&this.weapon_script().base, "RunHitCoolDownTimer", melee_run_hit_cool_down_timer(this.clone()));
        let p = this.weapon_script().the_transform.clone().expect("theTransform").position();
        ws_do_explosion_fields(this, game_object, p);
        play_sounds(&this.weapon_script().collide_boss_sounds, wpos(this));
    } else if sqr_magnitude >= this.melee_weapon_script().hit_wall_velocity_square && tag == tag_wall() {
        game_object = this.weapon_script().explosion_ps_on_wall_prefab[lvl(this)].clone();
        let p = this.weapon_script().the_transform.clone().expect("theTransform").position();
        ws_do_explosion_fields(this, game_object, p);
    }
    if tag == tag_wall() {
        play_sounds(&this.weapon_script().collide_wall_sounds, wpos(this));
    }
}

/// `MeleeWeaponScript.WeaponAction(...)` body.
pub fn melee_weapon_action<T: MeleeWeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_touched_go: Option<Gc<GameObject>>, i_began_pos: Vec3, i_ended_pos: Vec3, i_touch_type: TouchType) {
    let _ = (i_touched_go, i_began_pos, i_ended_pos, i_touch_type);
    ws_weapon_action(this);
}

// ------------------------------------------------------------------ SwordActionMeleeWeaponScript base bodies

/// `SwordActionMeleeWeaponScript.OnDragBegin()` body.
pub fn sword_on_drag_begin<T: SwordActionMeleeWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    this.m().sword_action_melee_weapon_script_mut().is_being_dragged = true;
    rb(&wgo(this)).expect("rigidbody").m().constraints = 120;
    GHTool::rotate_to(Some(wgo(this)), Vec3::ZERO, 0.5);
}

/// `SwordActionMeleeWeaponScript.OnDragMoved()` body.
pub fn sword_on_drag_moved<T: SwordActionMeleeWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    if this.sword_action_melee_weapon_script().use_rotation_action {
        let s = this.m().sword_action_melee_weapon_script_mut();
        s.velocity = (s.last_x - wpos(this).x) / time::delta_time();
        let f = s.velocity;
        if s.velocity > s.max_angle {
            s.velocity = s.max_angle;
        } else if s.velocity < 0.0 - s.max_angle {
            s.velocity = 0.0 - s.max_angle;
        }
        if f.abs() > s.min_velocity_to_flip {
            s.last_x = wpos(this).x;
            let v = s.velocity;
            rotate_axis(&this.weapon_script().base.transform(), Vec3::new(0.0, 0.0, 1.0), v);
        }
    }
}

/// `SwordActionMeleeWeaponScript.OnDragEnd()` body.
pub fn sword_on_drag_end<T: SwordActionMeleeWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    this.m().sword_action_melee_weapon_script_mut().is_being_dragged = false;
    let r = rb(&wgo(this)).expect("rigidbody");
    r.m().constraints = 56;
    if !this.sword_action_melee_weapon_script().use_rotation_action {
        add_torque(&r, Vec3::new(0.0, 0.0, 1.0) * 25.0);
    }
}

/// `SwordActionMeleeWeaponScript.Update()` body (OnDrag* are virtual).
pub fn sword_update<T: SwordActionMeleeWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    melee_update(this);
    if !alive(&this.melee_weapon_script().dragger) {
        print("The Dragger is Null");
    }
    if !comp_alive(&this.melee_weapon_script().drag_script) {
        print("The DragScript is Null");
    }
    let dragged = this.melee_weapon_script().drag_script.clone().expect("dragScript").is_being_dragged;
    if this.sword_action_melee_weapon_script().is_being_dragged {
        if dragged {
            this.clone().on_drag_moved();
        } else {
            this.clone().on_drag_end();
        }
    } else if dragged {
        this.clone().on_drag_begin();
    }
}

// ------------------------------------------------------------------ GrenadeWeaponScript base bodies

/// `GrenadeWeaponScript.WaitAndEnableDragging(seconds, dragScript)` body.
pub async fn grenade_wait_and_enable_dragging(seconds: f32, drag_script: Option<Gc<DraggableObject>>) {
    coroutine::wait_seconds(seconds).await;
    drag_script.expect("dragScript").m().is_draggable = true;
}

/// `GrenadeWeaponScript.WaitAndExplode(seconds)` body (virtual DoExplosionWithDamage).
pub fn grenade_wait_and_explode<T: GrenadeWeaponScriptVirtual + ?Sized>(this: &Gc<T>, seconds: f32) -> uc::IEnumerator {
    let this = this.clone();
    uc::IEnumerator::new(async move {
        coroutine::wait_seconds(seconds).await;
        let w = this.weapon_script();
        let (r, f, u) = (w.explosion_radius, w.explosion_force, w.explosion_upward_mult);
        let p = wgo(&this).transform.position();
        this.clone().do_explosion_with_damage(r, f, u, p);
    })
}

/// `GrenadeWeaponScript.DoExplosionWithDamage(iRadius, iPower, iUpwardMult, iPosition)` body.
pub fn grenade_do_explosion_with_damage<T: GrenadeWeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_radius: f32, i_power: f32, i_upward_mult: f32, i_position: Vec3) {
    let mut position = i_position;
    if this.weapon_script().explosion_ps_in_front_of_boss {
        position.z = -0.54;
    }
    let l = lvl(this);
    if this.grenade_weapon_script().explosion_prefab[l].is_some() {
        instantiate(&this.grenade_weapon_script().explosion_prefab[l], position, Quat::IDENTITY);
    }
    if this.weapon_script().explosion_sounds.len() > 0 {
        play_sounds(&this.weapon_script().explosion_sounds, wpos(this));
    }
    if this.weapon_script().explosion_force > 1.0 {
        let array = overlap_sphere(i_position, i_radius);
        for collider in array.iter() {
            if collider.base.is_destroyed() {
                continue;
            }
            let component = body_part_of(&collider.game_object());
            if let Some(c) = &component {
                if c.body_part().body_part_type == BodyPartType::Head {
                    this.clone().send_boss_damage_4(component.clone());
                } else if GameModel::is_rated_r() && random::value() < this.grenade_weapon_script().chance_to_sever_limbs_on_hit[l] {
                    BossScript::sever_boss_limb_2(&get_boss().expect("boss"), Some(c.body_part().base.game_object()));
                }
            }
            if let Some(r) = col_rb(collider) {
                add_explosion_force(&r, i_power, i_position, i_radius, i_upward_mult);
            }
            if this.weapon_script().can_detonate_other_object {
                WeaponScript::detonate_object(this, Some(collider.game_object()));
            }
        }
    }
    this.clone().destroy_weapon();
}

/// `GrenadeWeaponScript.Start()` body.
pub fn grenade_start<T: GrenadeWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    ws_start(this);
    let component = wgo(this).get_component::<DraggableObject>();
    if comp_alive(&component) {
        component.as_ref().unwrap().m().is_draggable = false;
        let t = this.grenade_weapon_script().drag_wait_time;
        start(&this.weapon_script().base, grenade_wait_and_enable_dragging(t, component));
    }
    if this.grenade_weapon_script().explosion_time > 0.0 {
        let ie = this.clone().wait_and_explode(this.grenade_weapon_script().explosion_time);
        uc::start_ie(&this.weapon_script().base, ie);
    }
}

/// `GrenadeWeaponScript.DoExplosion(iPosition)` body.
pub fn grenade_do_explosion<T: GrenadeWeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_position: Vec3) {
    let _ = i_position;
    let w = this.weapon_script();
    let (r, f, u) = (w.explosion_radius, w.explosion_force, w.explosion_upward_mult);
    this.clone().do_explosion_with_damage(r, f, u, wgo(this).transform.position());
}

/// `GrenadeWeaponScript.OnCollisionEnter(iCollision)` body.
pub fn grenade_on_collision_enter<T: GrenadeWeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_collision: &Collision) {
    if i_collision.game_object.tag == tag_body_part() {
        play_sounds(&this.weapon_script().collide_boss_sounds, i_collision.transform().position());
    } else if i_collision.game_object.tag == tag_wall() {
        play_sounds(&this.weapon_script().collide_wall_sounds, i_collision.transform().position());
    }
}

// ------------------------------------------------------------------ ArrowWeaponScript base bodies (owner: other job)
use crate::btb2::assembly_c_sharp::arrow_weapon_script::ArrowWeaponScriptVirtual;

/// `ArrowWeaponScript.StartCanCollideTimer()` body.
pub async fn arrow_start_can_collide_timer<T: ArrowWeaponScriptVirtual + ?Sized>(this: Gc<T>) {
    coroutine::wait_seconds(0.02).await;
    this.m().arrow_weapon_script_mut().can_collide_wall = true;
}

/// `ArrowWeaponScript.Start()` body.
pub fn arrow_start<T: ArrowWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    ws_start(this);
    start(&this.weapon_script().base, arrow_start_can_collide_timer(this.clone()));
    this.m().arrow_weapon_script_mut().boss = ps().get_boss();
    let r = this.weapon_script().the_transform.clone().expect("theTransform").rotation();
    this.m().arrow_weapon_script_mut().initial_rotation = r;
}

/// `ArrowWeaponScript.Update()` body.
pub fn arrow_update<T: ArrowWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    if !boss_alive(&this.arrow_weapon_script().boss) {
        ps().get_boss();
    }
    let go = wgo(this);
    let r = rb(&go);
    if boss_alive(&this.arrow_weapon_script().boss) && this.arrow_weapon_script().homing_enabled && rb_alive(&r) {
        let r = r.unwrap();
        let num = this.arrow_weapon_script().homing_force * time::delta_time() * r.mass;
        let bp = this.arrow_weapon_script().boss.clone().unwrap().boss_script().body.clone().expect("body").body_part().base.transform().position();
        add_force_mode(&r, normalized(bp - go.transform.position()) * num, ForceMode::Force);
        if !v3_eq(r.velocity, Vec3::ZERO) {
            let mut to = umath3::look_rotation(r.velocity, Vec3::new(0.0, 0.0, -1.0));
            to.x = 0.0;
            to.y = 0.0;
            // PORT: Quaternion.Slerp normalizes its inputs' result; the hand-edited `to` is used as-is like Unity.
            let s = umath3::quat_slerp(go.transform.rotation(), to, time::delta_time() * this.arrow_weapon_script().homing_rotate_speed);
            set_rot(&go.transform, s);
        }
        if r.velocity.length() > this.arrow_weapon_script().homing_maximum_speed {
            r.m().velocity = normalized(r.velocity) * this.arrow_weapon_script().homing_maximum_speed;
        }
    }
}

/// `ArrowWeaponScript.OnCollisionEnter(iCollision)` body.
pub fn arrow_on_collision_enter<T: ArrowWeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_collision: &Collision) {
    let transform = i_collision.transform();
    ws_on_collision_enter(this, i_collision);
    let boss = get_boss().expect("boss");
    if GameModel::is_rated_r() && !BossScript::is_boss_dead(&boss) && this.arrow_weapon_script().bullet_holes && random::value() < this.arrow_weapon_script().bullet_chance {
        BossScript::add_bullet_hole(&get_boss().expect("boss"), Some(i_collision.game_object.clone()));
    }
    let tag = i_collision.game_object.tag.clone();
    let a = this.m().arrow_weapon_script_mut();
    if tag == tag_body_part() {
        if !a.has_attached && a.will_attach_to_boss {
            a.has_attached = true;
            a.has_stabbed_boss = true;
        }
        if !ps().is_back_wall(transform.position()) {
        }
    } else if tag == tag_wall() || this.weapon_script().do_wall_explosion_on_others {
        if !a.has_attached && a.will_attach_to_wall && a.can_collide_wall {
            a.has_attached = true;
        }
    } else if !a.has_attached && a.will_attach_to_wall && a.can_collide_wall {
        a.has_attached = true;
    }
    if this.arrow_weapon_script().has_attached {
        let go = wgo(this);
        destroy_comp(&rb(&go));
        let tt = this.weapon_script().the_transform.clone().expect("theTransform");
        set_parent(&tt, Some(&i_collision.transform()));
        let mut local_position = tt.local_position;
        if this.weapon_script().weapon_in_front_of_boss {
            local_position.z = -0.03;
        } else {
            local_position.z = 0.03;
        }
        tt.m().local_position = local_position;
        if !this.arrow_weapon_script().homing_enabled {
            tt.m().set_rotation(this.arrow_weapon_script().initial_rotation);
        }
        if this.arrow_weapon_script().destroy_collider_after_stabbed {
            col(&go).expect("collider").set_enabled(false);
        }
    }
    if this.arrow_weapon_script().destroy_after_explosion {
        this.clone().destroy_weapon();
    }
}

// ------------------------------------------------------------------ more Unity API helpers

/// `transform.RotateAround(point, axis, angle)` (degrees, world space).
pub fn rotate_around(t: &Gc<Transform>, point: Vec3, axis: Vec3, angle: f32) {
    let q = umath3::angle_axis(angle, axis);
    let pos = t.position();
    let rot = t.rotation();
    t.m().set_position(point + q * (pos - point));
    t.m().set_rotation(q * rot);
}
/// `transform.FindChild(name)`.
pub fn find_child(t: &Gc<Transform>, name: &str) -> Option<Gc<Transform>> { t.find(name) }
/// `PlayScene.instance.mainCamera.transform`.
pub fn cam_t() -> Gc<Transform> { ps().main_camera.clone().expect("mainCamera").base.transform() }
/// `GetComponentsInChildren<T>()` (active objects only, Unity default).
pub fn comps_in_children<T: scene::Component>(go: &Gc<GameObject>) -> Vec<Gc<T>> { go.get_components_in_children::<T>(false) }

// ------------------------------------------------------------------ CannonWeaponScript base bodies (owner: other job)
use crate::btb2::assembly_c_sharp::cannon_weapon_script::{CannonWeaponScript, CannonWeaponScriptVirtual};
use crate::btb2::assembly_c_sharp::screen_ratio::ScreenRatio;
use crate::btb2::assembly_c_sharp::screen_ratio_hud::ScreenRatioHUD;
use crate::btb2::assembly_c_sharp::auto_rotate_script::AutoRotateScript;

/// `CannonWeaponScript.startTreadsClockwise()` body (non-virtual).
pub fn cannon_start_treads_clockwise<T: CannonWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    let array = comps_in_children::<AutoRotateScript>(&wgo(this));
    for auto_rotate_script in array.iter() {
        auto_rotate_script.m().rotate_flag = true;
        auto_rotate_script.m().rotate_speed_z = -90.0;
    }
}
/// `CannonWeaponScript.startTreadsCounterClockwise()` body (non-virtual).
pub fn cannon_start_treads_counter_clockwise<T: CannonWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    let array = comps_in_children::<AutoRotateScript>(&wgo(this));
    for auto_rotate_script in array.iter() {
        auto_rotate_script.m().rotate_flag = true;
        auto_rotate_script.m().rotate_speed_z = 90.0;
    }
}
/// `CannonWeaponScript.stopTreads()` body (non-virtual).
pub fn cannon_stop_treads<T: CannonWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    let array = comps_in_children::<AutoRotateScript>(&wgo(this));
    for auto_rotate_script in array.iter() {
        auto_rotate_script.m().rotate_flag = false;
    }
}

/// `CannonWeaponScript.Start()` body.
pub fn cannon_start<T: CannonWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    ws_start(this);
    if GameModel::screen_ratio_hud() == ScreenRatioHUD::iPad {
        let _bottom_wall = ps().get_current_stage().expect("currentStage").stage_script().bottom_wall.clone();
        let y = this.cannon_weapon_script().drive_to_positiion_ipad.y;
        this.m().cannon_weapon_script_mut().initial_position.y = y;
        let t = this.weapon_script().base.transform();
        let mut position = t.position();
        position.y = y;
        t.m().set_position(position);
    }
}

/// `CannonWeaponScript.InitWeaponScript(iWeaponPosition, iWeaponLevel)` body (switchDirection is virtual).
pub fn cannon_init_weapon_script_1<T: CannonWeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_weapon_position: Vec3, i_weapon_level: i32) {
    let _ = i_weapon_position;
    {
        let c = this.m().cannon_weapon_script_mut();
        if GameModel::screen_ratio() == ScreenRatio::iPad {
            c.drive_to_position = c.drive_to_positiion_ipad;
        } else if GameModel::screen_ratio() == ScreenRatio::iPhoneNarrow {
            c.drive_to_position = c.drive_to_positiion_iphone;
        } else if GameModel::screen_ratio() == ScreenRatio::iPhoneWide {
            c.drive_to_position = c.drive_to_positiion_iphone5;
        } else {
            c.drive_to_position = c.drive_to_positiion_android;
        }
    }
    let mut position = cam_t().position();
    if GameModel::screen_ratio_hud() == ScreenRatioHUD::iPad {
        position.y = this.cannon_weapon_script().yi_pad_offset;
    }
    let ip = this.cannon_weapon_script().initial_position;
    this.weapon_script().base.transform().m().set_position(position + ip);
    this.m().weapon_script_mut().bk_weapon_level_in_int = i_weapon_level;
    CannonWeaponScript::set_is_in_position(this, false);
    let ammo = this.cannon_weapon_script().ammo_by_level[i_weapon_level as usize];
    this.m().cannon_weapon_script_mut().current_ammo = ammo;
    let go = wgo(this);
    let mut transform = find_child(&go.transform, "RotationPoint");
    if let Some(t) = transform.clone() {
        let trp = t.game_object();
        this.m().cannon_weapon_script_mut().turret_rotation_point = Some(trp.clone());
        transform = find_child(&trp.transform, "GunBase");
        if let Some(t) = transform.clone() {
            let tg = t.game_object();
            this.m().cannon_weapon_script_mut().tank_gun = Some(tg.clone());
            transform = find_child(&tg.transform, "Barrel");
            if let Some(t) = transform.clone() {
                let b = t.game_object();
                this.m().cannon_weapon_script_mut().barrel = Some(b.clone());
                transform = find_child(&b.transform, "Fuse");
                if let Some(t) = transform.clone() {
                    let fuse = t.game_object();
                    this.m().cannon_weapon_script_mut().fuse = Some(fuse.clone());
                    this.m().cannon_weapon_script_mut().fuse_local_pos = fuse.transform.local_position;
                    fuse.transform.m().local_position = GHConst::pos_off_screen();
                }
            }
        }
    }
    transform = find_child(&go.transform, "TankBody");
    if let Some(t) = transform {
        this.m().cannon_weapon_script_mut().tank_body = Some(t.game_object());
    }
    this.clone().switch_direction();
    if random::value() > 0.5 {
        this.clone().switch_direction();
        cannon_start_treads_clockwise(this);
    }
}

/// `CannonWeaponScript.WeaponAction(...)` body.
pub fn cannon_weapon_action<T: CannonWeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_touched_go: Option<Gc<GameObject>>, i_began_pos: Vec3, i_ended_pos: Vec3, i_touch_type: TouchType) {
    let _ = (i_touched_go, i_began_pos, i_touch_type);
    let c = this.cannon_weapon_script();
    if alive(&c.turret_rotation_point) && alive(&c.tank_gun) {
        let trp = c.turret_rotation_point.clone().unwrap().transform.clone();
        let tg = c.tank_gun.clone().unwrap().transform.clone();
        let aim = trp.position() - i_ended_pos;
        this.m().cannon_weapon_script_mut().aim_position = aim;
        let c = this.cannon_weapon_script();
        let mut num = 57.29578f32 * aim.y.atan2(aim.x);
        let num2 = if !c.direction_flag { c.rotate_right_maximum } else { c.rotate_left_maximum };
        if num < 360.0 && num >= num2 {
            if num <= c.rotate_right_maximum {
                num = c.rotate_right_maximum;
            }
        } else if num >= 0.0 && num < num2 && num > c.rotate_left_maximum {
            num = c.rotate_left_maximum;
        }
        let z = euler(&tg).z;
        rotate_around(&tg, trp.position(), Vec3::Z, num - z);
    }
    let c = this.cannon_weapon_script();
    if !CannonWeaponScript::is_in_position(this) && c.current_ammo > 0 && !c.driving {
        CannonWeaponScript::move_into_position(this);
    }
    if !CannonWeaponScript::is_in_position(this) {
        return;
    }
    let c = this.cannon_weapon_script();
    if c.current_ammo <= 0 {
        if !c.driving && !c.is_shooting {
            CannonWeaponScript::move_out_of_position(this);
        }
    } else {
        CannonWeaponScript::do_shot(this);
    }
}

/// `CannonWeaponScript.Update()` body.
pub fn cannon_update<T: CannonWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    ws_update(this);
    let dt = time::delta_time();
    {
        let c = this.m().cannon_weapon_script_mut();
        c.explosion_cool_down_timer -= dt;
        c.between_shots_timer -= dt;
    }
    let mut vector = cam_t().position() - this.cannon_weapon_script().last_camera_pos;
    vector.y = 0.0;
    this.m().cannon_weapon_script_mut().last_camera_pos = cam_t().position();
    this.m().cannon_weapon_script_mut().last_camera_pos.y = 0.0;
    let driving = this.cannon_weapon_script().driving;
    if vector.length_squared() > 0.0 && !driving {
        if vector.x > 0.0 {
            cannon_start_treads_clockwise(this);
        } else {
            cannon_start_treads_counter_clockwise(this);
        }
    } else if vector.length_squared() == 0.0 && !driving {
        cannon_stop_treads(this);
    }
    let t = this.weapon_script().base.transform();
    let p = t.position() + vector;
    t.m().set_position(p);
}

/// `CannonWeaponScript.OnCollisionEnter(collision)` body.
pub fn cannon_on_collision_enter<T: CannonWeaponScriptVirtual + ?Sized>(this: &Gc<T>, collision: &Collision) {
    if this.cannon_weapon_script().explosion_cool_down_timer <= 0.0 {
        let t = this.cannon_weapon_script().explosion_cool_down_time;
        this.m().cannon_weapon_script_mut().explosion_cool_down_timer = t;
        let prefab = this.weapon_script().explosion_ps_on_boss_prefab[lvl(this)].clone();
        ws_do_explosion_fields(this, prefab, collision.transform().position());
        play_sounds(&this.weapon_script().collide_boss_sounds, collision.transform().position());
        if collision.collider.game_object().tag == "BodyPart" {
            WeaponScript::send_boss_damage(this, collision);
        }
    }
}

// ------------------------------------------------------------------ GunWeaponManager base bodies (owner: other job)
use crate::btb2::assembly_c_sharp::gun_weapon_manager::{GunWeaponManager, GunWeaponManagerVirtual};

/// `theTransform` of a manager.
pub fn mtt<T: WeaponManagerVirtual + ?Sized>(this: &Gc<T>) -> Gc<Transform> { this.weapon_manager().the_transform.clone().expect("theTransform") }

/// `GunWeaponManager.Awake()` body.
pub fn gun_awake<T: GunWeaponManagerVirtual + ?Sized>(this: &Gc<T>) {
    wm_awake(this);
    if alive(&this.gun_weapon_manager().pump) {
        let p = this.gun_weapon_manager().pump.clone().unwrap();
        this.m().gun_weapon_manager_mut().pump_t = Some(p.transform.clone());
        this.m().gun_weapon_manager_mut().pump_pos = p.transform.local_position;
    }
    this.m().gun_weapon_manager_mut().weapon_active = false;
}

/// `GunWeaponManager.Update()` body (WaitAndPump / ExecuteKick are virtual).
pub fn gun_update<T: GunWeaponManagerVirtual + ?Sized>(this: &Gc<T>) {
    this.clone().wait_and_pump();
    this.clone().execute_kick();
    wm_update(this);
    if this.gun_weapon_manager().follow_camera {
        let vector = cam_t().position() - this.gun_weapon_manager().last_camera_pos;
        this.m().gun_weapon_manager_mut().last_camera_pos = cam_t().position();
        let t = this.weapon_manager().base.transform();
        let p = t.position() + vector;
        t.m().set_position(p);
    }
}

/// `GunWeaponManager.InitWeaponManager(iWeaponID)` body.
pub fn gun_init_weapon_manager<T: GunWeaponManagerVirtual + ?Sized>(this: &Gc<T>, i_weapon_id: WeaponID) {
    wm_init_weapon_manager(this, i_weapon_id);
    let l = wm_get_weapon_level(this) as usize;
    let a = this.gun_weapon_manager().ammo_count[l];
    this.m().gun_weapon_manager_mut().ammo_remain = a;
}

/// `GunWeaponManager.ReloadGun()` body.
pub fn gun_reload_gun<T: GunWeaponManagerVirtual + ?Sized>(this: &Gc<T>) {
    let l = wm_get_weapon_level(this) as usize;
    {
        let g = this.m().gun_weapon_manager_mut();
        g.just_reloaded = true;
        g.ammo_remain = g.ammo_count[l];
    }
    let rt = this.gun_weapon_manager().reload_time[l];
    this.m().weapon_manager_mut().cool_down_timer = rt;
    if alive(&this.gun_weapon_manager().clip) {
        start(&this.weapon_manager().base, GunWeaponManager::execute_reload_animation(this.clone(), rt));
    } else {
        start(&this.weapon_manager().base, GunWeaponManager::wait_and_play_reload_sound(this.clone(), rt / 2.0));
    }
}

/// `GunWeaponManager.RotateLauncher(aimPosition)` body.
pub fn gun_rotate_launcher<T: GunWeaponManagerVirtual + ?Sized>(this: &Gc<T>, aim_position: Vec3) {
    if !v3_eq(aim_position, Vec3::ZERO) {
        let rotation = look_rotation_xy0(aim_position, Vec3::new(0.0, 0.0, 1.0));
        set_rot(&this.weapon_manager().base.game_object().transform, rotation);
        if alive(&this.gun_weapon_manager().stationary_shell) {
            let transform = this.gun_weapon_manager().stationary_shell.clone().unwrap().transform.clone();
            set_rot(&transform, rotation);
            let p = this.gun_weapon_manager().bullet_shell_pop_transform.clone().expect("bulletShellPopTransform").position();
            transform.m().set_position(p);
        }
    }
}

/// `GunWeaponManager.WeaponManagerAction(...)` body (RotateLauncher, ReloadGun, CreateWeapon, DoPump, DoKick virtual).
pub fn gun_weapon_manager_action<T: GunWeaponManagerVirtual + ?Sized>(this: &Gc<T>, i_touched_go: Option<Gc<GameObject>>, i_began_pos: Vec3, i_ended_pos: Vec3, i_touch_type: TouchType) {
    let l = wm_get_weapon_level(this) as usize;
    let num = this.weapon_manager().cool_down_click[l];
    let num2 = this.weapon_manager().cool_down_auto_fire[l];
    let mut flag = false;
    this.m().gun_weapon_manager_mut().just_reloaded = false;
    if !boss_alive(&this.gun_weapon_manager().boss) {
        this.m().gun_weapon_manager_mut().boss = ps().get_boss();
    }
    let tt = mtt(this);
    match i_touch_type {
        TouchType::OnBegan => {
            this.m().gun_weapon_manager_mut().weapon_active = true;
            let mut vector = Vec3::ZERO;
            let boss = this.gun_weapon_manager().boss.clone();
            if boss_alive(&boss) {
                vector = normalized(boss_part_go_head(boss.as_ref().unwrap()).transform.position() - i_began_pos);
            }
            let mut position = i_began_pos + vector * 0.3;
            if this.gun_weapon_manager().is_gun_in_front_of_boss {
                position.z = -0.54;
            } else {
                position.z = -0.48;
            }
            tt.m().set_position(position);
            if boss_alive(&boss) {
                let head = boss_part_go_head(boss.as_ref().unwrap()).transform.position();
                this.clone().rotate_launcher(tt.local_position - head);
                this.m().gun_weapon_manager_mut().flip_scale = 1.0;
                if head.x < tt.position().x {
                    this.m().gun_weapon_manager_mut().flip_scale = -1.0;
                }
                let local_scale = tt.local_scale;
                let fs = this.gun_weapon_manager().flip_scale;
                tt.m().local_scale = Vec3::new(fs * local_scale.x.abs(), local_scale.y, local_scale.z);
            }
            let w = this.m().weapon_manager_mut();
            w.initial_auto_fire_timer = w.cool_down_initial_auto_fire;
        }
        TouchType::OnMoved => {
            let aim_position = i_ended_pos - tt.position();
            this.clone().rotate_launcher(aim_position);
            let w = this.m().weapon_manager_mut();
            if w.initial_auto_fire_timer <= 0.0 && w.cool_down_timer <= 0.0 {
                flag = true;
                w.cool_down_timer = num2;
            }
        }
        TouchType::OnEnded => {
            if this.gun_weapon_manager().allow_manual_firing && this.weapon_manager().cool_down_timer <= 0.0 {
                flag = true;
                this.m().weapon_manager_mut().cool_down_timer = num;
            }
        }
        _ => {}
    }
    if this.gun_weapon_manager().ammo_remain <= 0 {
        this.clone().reload_gun();
        flag = false;
        if alive(&this.gun_weapon_manager().weapon_trigger) && this.gun_weapon_manager().trigger_rotated {
            let g = this.gun_weapon_manager();
            rotate_euler(&g.weapon_trigger.clone().unwrap().transform, Vec3::new(0.0, 0.0, g.flip_scale * g.trigger_rotation.abs()));
            this.m().gun_weapon_manager_mut().trigger_rotated = false;
        }
    }
    if flag {
        this.m().gun_weapon_manager_mut().ammo_remain -= 1;
        if alive(&this.gun_weapon_manager().weapon_trigger) && !this.gun_weapon_manager().trigger_rotated {
            let g = this.gun_weapon_manager();
            rotate_euler(&g.weapon_trigger.clone().unwrap().transform, Vec3::new(0.0, 0.0, (0.0 - g.flip_scale) * g.trigger_rotation.abs()));
            this.m().gun_weapon_manager_mut().trigger_rotated = true;
        }
        let lf = this.weapon_manager().launch_force;
        let weapon_script = this.clone().create_weapon(i_touched_go, tt.position(), i_ended_pos, lf, i_touch_type);
        if weapon_script.is_none() {
            return;
        }
        if this.gun_weapon_manager().pump_delay.len() > 0 {
            let d = this.gun_weapon_manager().pump_delay[wm_get_weapon_level(this) as usize];
            this.clone().do_pump(d);
        }
        if this.gun_weapon_manager().kick_dist.len() > 0 && this.gun_weapon_manager().kick_time.len() > 0 {
            this.clone().do_kick(i_ended_pos - tt.position());
        }
        if this.gun_weapon_manager().bullet_shell_prefab.is_some() && t_alive(&this.gun_weapon_manager().bullet_shell_pop_transform) {
            let p = this.gun_weapon_manager().bullet_shell_pop_transform.clone().unwrap().position();
            GunWeaponManager::pop_bullet_shell(this, p);
        }
    }
    if i_touch_type == TouchType::OnEnded {
        tt.m().set_position(GHConst::pos_off_screen());
        if alive(&this.gun_weapon_manager().weapon_trigger) && this.gun_weapon_manager().trigger_rotated {
            let g = this.gun_weapon_manager();
            rotate_euler(&g.weapon_trigger.clone().unwrap().transform, Vec3::new(0.0, 0.0, g.flip_scale * g.trigger_rotation.abs()));
            this.m().gun_weapon_manager_mut().trigger_rotated = false;
        }
        this.m().gun_weapon_manager_mut().weapon_active = false;
    }
}

/// `GunWeaponManager.CreateWeapon(...)` body (LaunchWeapon virtual).
pub fn gun_create_weapon<T: GunWeaponManagerVirtual + ?Sized>(this: &Gc<T>, i_touched_go: Option<Gc<GameObject>>, i_began_pos: Vec3, i_ended_pos: Vec3, i_launch_force: f32, i_touch_type: TouchType) -> Option<Gc<dyn WeaponScriptVirtual>> {
    let _ = i_touch_type;
    let mut weapon_script: Option<Gc<dyn WeaponScriptVirtual>> = None;
    let num = wm_get_weapon_level(this) as usize;
    let game_object = WeaponManagerHandler::instantiate_weapon_1(this.weapon_manager().weapon_prefab.clone());
    if let Some(game_object) = game_object {
        weapon_script = weapon_script_of(&game_object);
        let muzzle = this.gun_weapon_manager().muzzle_transform.clone().expect("muzzleTransform").position();
        weapon_script.clone().expect("weaponScript").init_weapon_script(i_touched_go, muzzle, WeaponLevel::from_i32(wm_get_weapon_level(this)));
        let mut vector = i_began_pos - i_ended_pos;
        vector.z = 0.0;
        let tap = this.weapon_manager().tap_to_auto_aim;
        let acc = this.gun_weapon_manager().accuracy_angle[num];
        if acc == 0.0 {
            this.clone().launch_weapon(weapon_script.clone(), vector, i_launch_force, tap);
        } else {
            let z = random::range_f32((0.0 - acc) * 0.5, acc * 0.5);
            vector = umath3::euler(Vec3::new(0.0, 0.0, z)) * vector;
            this.clone().launch_weapon(weapon_script.clone(), vector, i_launch_force, tap);
        }
        let game_object2 = this.gun_weapon_manager().shot_ps_on_bullet_creation_prefab[num].clone();
        if game_object2.is_some() {
            let mut position = this.gun_weapon_manager().muzzle_transform.clone().expect("muzzleTransform").position();
            position.z = -0.7;
            let i_rotation = look_rotation_xy0(vector, Vec3::new(0.0, 0.0, 1.0));
            ps().instantiate_managed_go(game_object2, position, i_rotation);
        }
    }
    weapon_script
}

/// `GunWeaponManager.LaunchWeapon(...)` body.
pub fn gun_launch_weapon<T: GunWeaponManagerVirtual + ?Sized>(this: &Gc<T>, i_weapon_script: Option<Gc<dyn WeaponScriptVirtual>>, i_launch_vector: Vec3, i_launch_force: f32, i_tap_to_auto_aim: bool) {
    let _ = (this, i_tap_to_auto_aim);
    let ws = i_weapon_script.expect("iWeaponScript");
    let go = ws.weapon_script().base.game_object();
    let zero = i_launch_vector;
    add_force_mode(&rb(&go).expect("rigidbody"), normalized(zero) * i_launch_force, ForceMode::Acceleration);
    let rotation = look_rotation_xy0(zero, Vec3::new(0.0, 0.0, -1.0));
    set_rot(&go.transform, rotation);
}

// ------------------------------------------------------------------ FPSWeaponManager base bodies (owner: other job)
use crate::btb2::assembly_c_sharp::fps_weapon_manager::{FPSWeaponManager, FPSWeaponManagerVirtual};
use crate::btb2::assembly_c_sharp::fps_weapon_movement_type::FPSWeaponMovementType;
use crate::btb2::assembly_c_sharp::fps_weapon_script::FPSWeaponScript;

/// `camera.enabled = v`.
pub fn set_camera_enabled(c: &Gc<crate::engine::render::Camera>, v: bool) { c.m().base.enabled = v; }

/// `FPSWeaponManager.Start()` body.
pub fn fps_start<T: FPSWeaponManagerVirtual + ?Sized>(this: &Gc<T>) {
    wm_start(this);
    let p = FPSWeaponManager::get_initial_position(this);
    this.weapon_manager().base.transform().m().set_position(p);
    this.m().fps_weapon_manager_mut().fpscamera = ps().fps_camera.clone();
    set_camera_enabled(this.fps_weapon_manager().fpscamera.as_ref().expect("fpscamera"), true);
    this.m().fps_weapon_manager_mut().maincamera = ps().main_camera.clone();
}

/// `FPSWeaponManager.CreateWeapon(...)` body (LaunchWeapon virtual).
pub fn fps_create_weapon<T: FPSWeaponManagerVirtual + ?Sized>(this: &Gc<T>, i_touched_go: Option<Gc<GameObject>>, i_began_pos: Vec3, i_ended_pos: Vec3, i_launch_force: f32, i_touch_type: TouchType) -> Option<Gc<dyn WeaponScriptVirtual>> {
    let _ = i_began_pos;
    let mut weapon_script: Option<Gc<dyn WeaponScriptVirtual>> = None;
    let num = wm_get_weapon_level(this) as usize;
    let mut flag = false;
    let s = this.weapon_manager();
    if s.current_weapon_count < s.maximum_count[num] || !s.max_count_prevents_creation {
        flag = true;
    }
    if flag && i_touched_go.is_some() && i_touch_type == TouchType::OnMoved {
        flag = false;
    }
    let s = this.weapon_manager();
    let prefab_ws = s.weapon_prefab.as_ref().and_then(|p| weapon_script_of(p));
    if flag && s.current_weapon_count >= s.maximum_count[num] && !s.max_count_prevents_creation && prefab_ws.is_some() {
        WeaponManagerHandler::remove_weapon_go(s.weapon_id, prefab_ws.as_ref().unwrap().weapon_script().destroy_time);
        this.m().weapon_manager_mut().current_weapon_count -= 1;
    }
    if flag {
        let game_object = WeaponManagerHandler::instantiate_weapon_1(this.weapon_manager().weapon_prefab.clone());
        if let Some(game_object) = game_object {
            weapon_script = weapon_script_of(&game_object);
            let weapon_script2 = weapon_script.clone().expect("weaponScript");
            let d = wm_destroy_weapon_handler_delegate(this);
            let cur = weapon_script2.weapon_script().destroy_weapon_delegate.clone();
            weapon_script2.m().weapon_script_mut().destroy_weapon_delegate = delegate_combine(cur, Some(d), mc_destroy_weapon);
            this.m().weapon_manager_mut().current_weapon_count += 1;
            weapon_script2.clone().init_weapon_script(i_touched_go, i_ended_pos, WeaponLevel::from_i32(wm_get_weapon_level(this)));
            let tap = this.weapon_manager().tap_to_auto_aim;
            this.clone().launch_weapon(weapon_script.clone(), i_ended_pos, i_launch_force, tap);
        }
        let game_object2 = this.fps_weapon_manager().shot_ps_on_bullet_creation_prefab[wm_get_weapon_level(this) as usize].clone();
        if game_object2.is_some() {
            let mt = this.fps_weapon_manager().muzzle_transform.clone().expect("muzzleTransform");
            let mut position = mt.position();
            position.z = -0.7;
            let mut i_rotation = if this.fps_weapon_manager().movement != FPSWeaponMovementType::slideAcrossScreenInverted {
                umath3::look_rotation(mt.position(), Vec3::new(0.0, 0.0, 1.0))
            } else {
                mt.rotation()
            };
            i_rotation.x = 0.0;
            i_rotation.y = 0.0;
            ps().instantiate_managed_go(game_object2, position, i_rotation);
        }
    }
    weapon_script
}

/// `FPSWeaponManager.LaunchWeapon(...)` body.
pub fn fps_launch_weapon<T: FPSWeaponManagerVirtual + ?Sized>(this: &Gc<T>, i_weapon_script: Option<Gc<dyn WeaponScriptVirtual>>, i_launch_vector: Vec3, i_launch_force: f32, i_tap_to_auto_aim: bool) {
    let _ = (i_launch_force, i_tap_to_auto_aim);
    let main = ps().main_camera.clone().expect("mainCamera");
    let sp = main.world_to_screen_point(i_launch_vector);
    let game_object = ps().pick_game_object(crate::engine::Vec2::new(sp.x, sp.y));
    if let Some(g) = &game_object {
        print(&format!("FPS Attack: {}", g.name));
    }
    let ws = i_weapon_script.expect("iWeaponScript");
    let wgo_ = ws.weapon_script().base.game_object();
    if let Some(f) = get_dyn(&wgo_, FPSWeaponScript::dyn_from_slot) {
        f.attack_on_object(game_object);
    }
    if t_alive(&this.fps_weapon_manager().muzzle_transform) && comp_alive(&this.fps_weapon_manager().fpscamera) {
        let fc = this.fps_weapon_manager().fpscamera.clone().unwrap();
        let mp = this.fps_weapon_manager().muzzle_transform.clone().unwrap().position();
        let p = main.screen_to_world_point(fc.world_to_screen_point(mp));
        ws.weapon_script().base.transform().m().set_position(p);
    }
}

/// `FPSWeaponManager.ReselectWeaponManager()` body.
pub fn fps_reselect_weapon_manager<T: FPSWeaponManagerVirtual + ?Sized>(this: &Gc<T>) {
    wm_reselect_weapon_manager(this);
    set_camera_enabled(this.fps_weapon_manager().fpscamera.as_ref().expect("fpscamera"), true);
    let p = FPSWeaponManager::get_initial_position(this);
    mtt(this).m().set_position(p);
}

/// `FPSWeaponManager.DestroyManagerSoon()` body (an IEnumerator; `yield return base.DestroyManagerSoon()` runs it nested).
pub fn fps_destroy_manager_soon<T: FPSWeaponManagerVirtual + ?Sized>(this: &Gc<T>) -> uc::IEnumerator {
    let this = this.clone();
    uc::IEnumerator::new(async move {
        if let Some(f) = wm_destroy_manager_soon(&this).take() { f.await; }
        if ps().get_current_weapon_id() != this.weapon_manager().weapon_id {
            mtt(&this).m().set_position(GHConst::pos_off_screen());
        }
    })
}

/// `FPSWeaponManager.DestroyWeaponHandler(iWeaponScript)` body.
pub fn fps_destroy_weapon_handler<T: FPSWeaponManagerVirtual + ?Sized>(this: &Gc<T>, i_weapon_script: Option<Gc<dyn WeaponScriptVirtual>>) {
    let ws = i_weapon_script.clone().expect("iWeaponScript");
    let d = wm_destroy_weapon_handler_delegate(this);
    let cur = ws.weapon_script().destroy_weapon_delegate.clone();
    ws.m().weapon_script_mut().destroy_weapon_delegate = delegate_remove(cur, Some(d), mc_destroy_weapon);
    wm_destroy_weapon_handler(this, i_weapon_script);
}

// ------------------------------------------------------------------ FPSWeaponScript base bodies (owner: other job)
use crate::btb2::assembly_c_sharp::fps_weapon_script::FPSWeaponScriptVirtual;

/// `theTransform` of a weapon.
pub fn wtt<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>) -> Gc<Transform> { this.weapon_script().the_transform.clone().expect("theTransform") }

/// `FPSWeaponScript.InitWeaponScript(iTouchedGO, iWeaponPosition, iWeaponLevel)` body.
pub fn fps_ws_init_weapon_script<T: FPSWeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_touched_go: Option<Gc<GameObject>>, i_weapon_position: Vec3, i_weapon_level: WeaponLevel) {
    ws_init_weapon_script(this, i_touched_go, i_weapon_position, i_weapon_level);
    this.m().fps_weapon_script_mut().target_position = i_weapon_position;
    let z = this.weapon_script().base.transform().position().z;
    this.m().fps_weapon_script_mut().target_position.z = z;
}

/// `FPSWeaponScript.Start()` body (LaunchAndAttack virtual).
pub fn fps_ws_start<T: FPSWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    ws_start(this);
    let ie = this.clone().launch_and_attack();
    uc::start_ie(&this.weapon_script().base, ie);
}

/// `FPSWeaponScript.AttackObject(iAttachToObject)` body.
pub fn fps_ws_attack_object<T: FPSWeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_attach_to_object: Option<Gc<GameObject>>) {
    let mut i_explosion_prefab: Option<Gc<GameObject>> = None;
    if alive(&i_attach_to_object) {
        let a = i_attach_to_object.clone().unwrap();
        if a.tag == tag_body_part() {
            this.clone().send_boss_damage_4(body_part_of(&a));
            play_sounds(&this.weapon_script().collide_boss_sounds, wpos(this));
            this.m().fps_weapon_script_mut().target_position.z = a.transform.position().z - 0.08;
            i_explosion_prefab = WeaponScript::get_explosion_prefab_on_boss(this);
        } else {
            this.m().fps_weapon_script_mut().target_position.z = a.transform.position().z - 0.01;
            play_sounds(&this.weapon_script().collide_wall_sounds, wpos(this));
            i_explosion_prefab = WeaponScript::get_explosion_prefab_on_wall(this);
        }
    }
    let rp = &this.weapon_script().remain_prefabs;
    if rp.len() >= 1 {
        let idx = random::range_i32(0, rp.len() as i32) as usize;
        let prefab = rp[idx].clone();
        let r = this.clone().create_remains(i_attach_to_object.clone(), wtt(this).position(), prefab);
        this.m().fps_weapon_script_mut().current_remain = r;
    }
    ws_do_explosion_fields(this, i_explosion_prefab, wtt(this).position());
    if this.fps_weapon_script().destroy_this_on_hit {
        this.clone().destroy_weapon();
    } else if alive(&i_attach_to_object) {
        let a = i_attach_to_object.unwrap();
        this.m().fps_weapon_script_mut().target_position.z = a.transform.position().z - 0.01;
        let t = this.weapon_script().base.transform();
        t.m().set_position(this.fps_weapon_script().target_position);
        set_parent(&t, Some(&a.transform));
    }
}

// ------------------------------------------------------------------ more helpers (second pass)
use crate::btb2::assembly_c_sharp::tk2d_base_sprite::{tk2dBaseSprite, tk2dBaseSpriteVirtual};
use crate::btb2::assembly_c_sharp::tk2d_sprite::tk2dSprite;

/// `go.GetComponent<tk2dSprite>()` (tk2dSprite or a subclass) as the `tk2dBaseSprite` reference GHTool takes.
pub fn tk2d_sprite(go: &Gc<GameObject>) -> Option<Gc<dyn tk2dBaseSpriteVirtual>> {
    for s in go.comps.iter() {
        if tk2dSprite::dyn_from_slot(s).is_some() { return tk2dBaseSprite::dyn_from_slot(s); }
    }
    None
}
/// `go.GetComponent<tk2dBaseSprite>()`.
pub fn tk2d_base_sprite(go: &Gc<GameObject>) -> Option<Gc<dyn tk2dBaseSpriteVirtual>> { get_dyn(go, tk2dBaseSprite::dyn_from_slot) }
/// `go.collider.isTrigger = v`.
pub fn set_is_trigger(go: &Gc<GameObject>, v: bool) { col(go).expect("collider").m().is_trigger = v; }
/// `PlayScene.instance.mainCameraScript.shakeCamera(a, b)`.
pub fn shake_camera(a: f32, b: f32) { ps().main_camera_script.clone().expect("mainCameraScript").shake_camera(a, b); }
// ------------------------------------------------------------------ BananaWeaponManager base bodies (owner: other job)
use crate::btb2::assembly_c_sharp::banana_weapon_manager::{BananaWeaponManager, BananaWeaponManagerVirtual};

/// `BananaWeaponManager.CanSlip(iInterval)` body.
// protected IEnumerator CanSlip(float iInterval)
// {
//     while (true)
//     {
//         yield return new WaitForSeconds(iInterval);
//         bossSlipping = false;
//     }
// }
pub async fn banana_can_slip<T: BananaWeaponManagerVirtual + ?Sized>(this: Gc<T>, i_interval: f32) {
    let _ = this;
    loop {
        coroutine::wait_seconds(i_interval).await;
        BananaWeaponManager::set_boss_slipping(false);
    }
}

/// `BananaWeaponManager.DestroyWeapon(iInterval)` body.
// protected IEnumerator DestroyWeapon(float iInterval)
// {
//     yield return new WaitForSeconds(iInterval);
//     Object.Destroy(base.gameObject);
// }
pub async fn banana_destroy_weapon<T: BananaWeaponManagerVirtual + ?Sized>(this: Gc<T>, i_interval: f32) {
    coroutine::wait_seconds(i_interval).await;
    scene::destroy(&this.weapon_manager().base.game_object());
}

/// `BananaWeaponManager.Start()` body.
// protected override void Start()
// {
//     base.Start();
//     bossSlipping = false;
//     hasBananaDick = false;
//     StartCoroutine(CanSlip(2f));
// }
pub fn banana_start<T: BananaWeaponManagerVirtual + ?Sized>(this: &Gc<T>) {
    wm_start(this);
    BananaWeaponManager::set_boss_slipping(false);
    BananaWeaponManager::set_has_banana_dick(false);
    start(&this.weapon_manager().base, banana_can_slip(this.clone(), 2.0));
}

/// `BananaWeaponManager.CreateWeapon(...)` body.
// protected override WeaponScript CreateWeapon(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float iLaunchForce, TouchType iTouchType)
// {
//     WeaponScript result = base.CreateWeapon(iTouchedGO, iBeganPos, iEndedPos, iLaunchForce, iTouchType);
//     StopCoroutine("DestroyWeapon");
//     return result;
// }
pub fn banana_create_weapon<T: BananaWeaponManagerVirtual + ?Sized>(this: &Gc<T>, i_touched_go: Option<Gc<GameObject>>, i_began_pos: Vec3, i_ended_pos: Vec3, i_launch_force: f32, i_touch_type: TouchType) -> Option<Gc<dyn WeaponScriptVirtual>> {
    let result = wm_create_weapon(this, i_touched_go, i_began_pos, i_ended_pos, i_launch_force, i_touch_type);
    stop_named(&this.weapon_manager().base, "DestroyWeapon");
    result
}

/// `BananaWeaponManager.DeselectWeaponManager()` body.
// public override void DeselectWeaponManager()
// {
//     StopCoroutine("DestroyWeapon");
//     StartCoroutine("DestroyWeapon", 180f);
// }
pub fn banana_deselect_weapon_manager<T: BananaWeaponManagerVirtual + ?Sized>(this: &Gc<T>) {
    stop_named(&this.weapon_manager().base, "DestroyWeapon");
    start_named(&this.weapon_manager().base, "DestroyWeapon", banana_destroy_weapon(this.clone(), 180.0));
}

/// `BananaWeaponManager.ReselectWeaponManager()` body.
// public override void ReselectWeaponManager()
// {
//     StopCoroutine("DestroyWeapon");
// }
pub fn banana_reselect_weapon_manager<T: BananaWeaponManagerVirtual + ?Sized>(this: &Gc<T>) {
    stop_named(&this.weapon_manager().base, "DestroyWeapon");
}
// ------------------------------------------------------------------ GunWeaponScript base bodies (owner: other job)
use crate::btb2::assembly_c_sharp::gun_weapon_script::GunWeaponScriptVirtual;

/// `GunWeaponScript.Start()` body.
// protected override void Start()
// {
//     base.Start();
//     thePhysics = base.rigidbody;
// }
pub fn gun_ws_start<T: GunWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    ws_start(this);
    let r = rb(&wgo(this));
    this.m().gun_weapon_script_mut().the_physics = r;
}

/// `GunWeaponScript.OnCollisionEnter(iCollision)` body (C# in gun_weapon_script.rs).
pub fn gun_ws_on_collision_enter<T: GunWeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_collision: &Collision) {
    ws_on_collision_enter(this, i_collision);
    if !no_blood() && this.gun_weapon_script().blood_on_camera && GameModel::is_rated_r() && i_collision.game_object.tag == tag_body_part() {
        ps().main_camera_script.clone().expect("mainCameraScript").add_screen_blood();
    }
    if GameModel::is_rated_r() && i_collision.game_object.tag == tag_body_part() {
        let current_boss = ps().get_current_boss();
        if GameModel::is_rated_r() && boss_alive(&current_boss) && !BossScript::is_boss_dead(current_boss.as_ref().unwrap()) && this.gun_weapon_script().bullet_holes && random::value() < this.gun_weapon_script().bullet_chance {
            BossScript::add_bullet_hole(current_boss.as_ref().unwrap(), Some(i_collision.game_object.clone()));
        }
        let l = lvl(this);
        if !i_collision.game_object.name.contains("head") && random::value() < this.gun_weapon_script().chance_to_sever_limbs_on_hit[l] {
            let current_boss = current_boss.expect("currentBoss");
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
                BossScript::sever_boss_limb(&current_boss, body_type);
            } else {
                BossScript::sever_boss_limb_2(&current_boss, Some(i_collision.game_object.clone()));
            }
        }
    }
    if this.gun_weapon_script().destroy_on_collision {
        this.clone().destroy_weapon();
    }
}
// ------------------------------------------------------------------ CapsuleCollider / hierarchy helpers
/// `GetComponent<CapsuleCollider>()`: the first Collider of capsule shape.
pub fn capsule_collider(go: &Gc<GameObject>) -> Option<Gc<Collider>> {
    go.get_components::<Collider>().into_iter().find(|c| c.is_capsule())
}
/// `capsuleCollider.direction = v`.
pub fn set_capsule_direction(c: &Gc<Collider>, v: i32) {
    if let physics::ColliderShape::Capsule { direction, .. } = &mut c.m().shape { *direction = v as u8; }
    c.m().shape_changed();
}
/// `capsuleCollider.height = v`.
pub fn set_capsule_height(c: &Gc<Collider>, v: f32) {
    if let physics::ColliderShape::Capsule { height, .. } = &mut c.m().shape { *height = v; }
    c.m().shape_changed();
}
/// `capsuleCollider.radius = v`.
pub fn set_capsule_radius(c: &Gc<Collider>, v: f32) {
    if let physics::ColliderShape::Capsule { radius, .. } = &mut c.m().shape { *radius = v; }
    c.m().shape_changed();
}
/// `collider.center = v` (Box/Sphere/Capsule).
pub fn set_collider_center(c: &Gc<Collider>, v: Vec3) { c.m().set_center(v); c.m().shape_changed(); }
/// `go.GetComponentsInChildren<Transform>()` (includeInactive false): depth-first, the object itself first.
pub fn transforms_in_children(go: &Gc<GameObject>) -> Vec<Gc<Transform>> {
    let mut out = Vec::new();
    fn walk(t: &Gc<Transform>, out: &mut Vec<Gc<Transform>>) {
        if !t.game_object().active_in_hierarchy() { return; }
        out.push(t.clone());
        for c in t.children.clone().iter() { walk(c, out); }
    }
    walk(&go.transform, &mut out);
    out
}
/// Unity `transform != null` for a plain `Gc<Transform>` slot comparison (`a == b` on Transforms).
pub fn t_eq(a: &Option<Gc<Transform>>, b: &Option<Gc<Transform>>) -> bool {
    match (a, b) { (Some(a), Some(b)) => a == b, (None, None) => true, _ => false }
}
// ------------------------------------------------------------------ AddComponent<Rigidbody/CapsuleCollider>, collider.material
/// `go.AddComponent<Rigidbody>()`.
pub fn add_rigidbody(go: &Gc<GameObject>) -> Gc<Rigidbody> { scene::add_component(go, Rigidbody::new()) }
/// `go.AddComponent<CapsuleCollider>()`.
// Unity fits an added primitive collider to the mesh bounds (dropped gun clips); compat_q2 has the fit.
pub fn add_capsule_collider(go: &Gc<GameObject>) -> Gc<Collider> {
    crate::btb2::compat_q2::add_capsule_collider(go)
}
/// `collider.material.bounciness = v` (the `material` getter makes the collider its own material instance).
pub fn set_collider_bounciness(c: &Gc<Collider>, v: f32) {
    let mut m = match &c.shared_material { Some(sm) => (**sm).clone(), None => physics::PhysicMaterial::default() };
    m.bounciness = v;
    c.m().shared_material = Some(Gc::new(m));
}

/// `FlakcannonWeaponManagerScript.WeaponManagerAction(...)` body (inherited by q3 subclasses).
pub fn flak_weapon_manager_action<T: FlakcannonWeaponManagerScriptVirtual + ?Sized>(this: &Gc<T>, i_touched_go: Option<Gc<GameObject>>, i_began_pos: Vec3, i_ended_pos: Vec3, i_touch_type: TouchType) {
    let l = wm_get_weapon_level(this) as usize;
    let num = this.weapon_manager().cool_down_click[l];
    let num2 = this.weapon_manager().cool_down_auto_fire[l];
    let mut flag = false;
    this.m().gun_weapon_manager_mut().just_reloaded = false;
    if !boss_alive(&this.gun_weapon_manager().boss) {
        this.m().gun_weapon_manager_mut().boss = ps().get_boss();
    }
    let tt = mtt(this);
    match i_touch_type {
        TouchType::OnBegan => {
            this.m().gun_weapon_manager_mut().weapon_active = true;
            let mut vector = Vec3::ZERO;
            let boss = this.gun_weapon_manager().boss.clone();
            if boss_alive(&boss) {
                vector = normalized(boss_part_go_head(boss.as_ref().unwrap()).transform.position() - i_began_pos);
            }
            let mut position = i_began_pos + vector * 0.3;
            if this.gun_weapon_manager().is_gun_in_front_of_boss {
                position.z = -0.54;
            } else {
                position.z = -0.48;
            }
            tt.m().set_position(position);
            if boss_alive(&boss) {
                let head = boss_part_go_head(boss.as_ref().unwrap()).transform.position();
                this.clone().rotate_launcher(tt.local_position - head);
                this.m().gun_weapon_manager_mut().flip_scale = 1.0;
                if head.x < tt.position().x {
                    this.m().gun_weapon_manager_mut().flip_scale = -1.0;
                }
                let local_scale = tt.local_scale;
                let fs = this.gun_weapon_manager().flip_scale;
                tt.m().local_scale = Vec3::new(fs * local_scale.x.abs(), local_scale.y, local_scale.z);
            }
            let w = this.m().weapon_manager_mut();
            w.initial_auto_fire_timer = w.cool_down_initial_auto_fire;
        }
        TouchType::OnMoved => {
            let aim_position = i_ended_pos - tt.position();
            this.clone().rotate_launcher(aim_position);
            let w = this.m().weapon_manager_mut();
            if w.initial_auto_fire_timer <= 0.0 && w.cool_down_timer <= 0.0 {
                flag = true;
                w.cool_down_timer = num2;
            }
        }
        TouchType::OnEnded => {
            if this.gun_weapon_manager().allow_manual_firing && this.weapon_manager().cool_down_timer <= 0.0 {
                flag = true;
                this.m().weapon_manager_mut().cool_down_timer = num;
            }
        }
        _ => {}
    }
    if this.gun_weapon_manager().ammo_remain <= 0 {
        this.clone().reload_gun();
        flag = false;
        if alive(&this.gun_weapon_manager().weapon_trigger) && this.gun_weapon_manager().trigger_rotated {
            let g = this.gun_weapon_manager();
            rotate_euler(&g.weapon_trigger.clone().unwrap().transform, Vec3::new(0.0, 0.0, g.flip_scale * g.trigger_rotation.abs()));
            this.m().gun_weapon_manager_mut().trigger_rotated = false;
        }
    }
    if flag {
        this.m().gun_weapon_manager_mut().ammo_remain -= 1;
        if alive(&this.gun_weapon_manager().weapon_trigger) && !this.gun_weapon_manager().trigger_rotated {
            let g = this.gun_weapon_manager();
            rotate_euler(&g.weapon_trigger.clone().unwrap().transform, Vec3::new(0.0, 0.0, (0.0 - g.flip_scale) * g.trigger_rotation.abs()));
            this.m().gun_weapon_manager_mut().trigger_rotated = true;
        }
        let num3 = this.flakcannon_weapon_manager_script().bullets_per_shot[wm_get_weapon_level(this) as usize];
        let ms = this.flakcannon_weapon_manager_script().muzzle_spread;
        let mut offset = Vec3::new(0.0 - ms, 0.0, 0.0);
        for _i in 0..num3 {
            let lf = this.weapon_manager().launch_force;
            let weapon_script = FlakcannonWeaponManagerScript::create_weapon(this, i_touched_go.clone(), tt.position(), i_ended_pos, lf, i_touch_type, offset);
            offset.x += this.flakcannon_weapon_manager_script().muzzle_spread / num3 as f32;
            if weapon_script.is_none() {
                return;
            }
        }
        if this.gun_weapon_manager().pump_delay.len() > 0 {
            let d = this.gun_weapon_manager().pump_delay[wm_get_weapon_level(this) as usize];
            this.clone().do_pump(d);
        }
        if this.gun_weapon_manager().kick_dist.len() > 0 && this.gun_weapon_manager().kick_time.len() > 0 {
            this.clone().do_kick(i_ended_pos - tt.position());
        }
        if this.gun_weapon_manager().bullet_shell_prefab.is_some() && t_alive(&this.gun_weapon_manager().bullet_shell_pop_transform) {
            let p = this.gun_weapon_manager().bullet_shell_pop_transform.clone().unwrap().position();
            GunWeaponManager::pop_bullet_shell(this, p);
        }
    }
    if i_touch_type == TouchType::OnEnded {
        tt.m().set_position(GHConst::pos_off_screen());
        if alive(&this.gun_weapon_manager().weapon_trigger) && this.gun_weapon_manager().trigger_rotated {
            let g = this.gun_weapon_manager();
            rotate_euler(&g.weapon_trigger.clone().unwrap().transform, Vec3::new(0.0, 0.0, g.flip_scale * g.trigger_rotation.abs()));
            this.m().gun_weapon_manager_mut().trigger_rotated = false;
        }
        this.m().gun_weapon_manager_mut().weapon_active = false;
    }
}
use crate::btb2::assembly_c_sharp::flakcannon_weapon_manager_script::{FlakcannonWeaponManagerScript, FlakcannonWeaponManagerScriptVirtual};
/// `Debug.LogWarning(s)`.
pub fn print_warning(s: &str) { crate::info!("{}", s); }

/// Unity `Vector3.ToString()`: "({0:F1}, {1:F1}, {2:F1})".
pub fn v3_to_string(v: Vec3) -> String {
    use crate::engine::clr::f32_fixed;
    format!("({}, {}, {})", f32_fixed(v.x, 1), f32_fixed(v.y, 1), f32_fixed(v.z, 1))
}
// ------------------------------------------------------------------ HeroSwordWeaponScript base bodies (for q3 subclasses)
use crate::btb2::assembly_c_sharp::hero_sword_weapon_script::{HeroSwordWeaponScript, HeroSwordWeaponScriptVirtual};
use crate::btb2::assembly_c_sharp::boss_id::BossID;

/// `new BossScript.BossDeathDelegate(bossDeathHandler)` as written inside HeroSwordWeaponScript (its private handler).
pub fn hero_boss_death_handler_delegate<T: HeroSwordWeaponScriptVirtual + ?Sized + 'static>(this: &Gc<T>) -> Rc<dyn Fn(bool, BossID, WeaponID, Option<Gc<dyn BodyPartVirtual>>)> {
    let w = this.downgrade();
    method_delegate(this.addr(), "HeroSwordWeaponScript.bossDeathHandler", move || {
        Rc::new(move |a: bool, b: BossID, c: WeaponID, d: Option<Gc<dyn BodyPartVirtual>>| {
            if let Some(t) = w.upgrade() { HeroSwordWeaponScript::boss_death_handler(&t, a, b, c, d); }
        }) as Rc<dyn Fn(bool, BossID, WeaponID, Option<Gc<dyn BodyPartVirtual>>)>
    })
}
/// `HeroSwordWeaponScript.Start()` body.
pub fn hero_start<T: HeroSwordWeaponScriptVirtual + ?Sized + 'static>(this: &Gc<T>) {
    melee_start(this);
    HeroSwordWeaponScript::turn_ps_off(this);
    let d = hero_boss_death_handler_delegate(this);
    BossScript::set_boss_death_delegate(delegate_combine(BossScript::boss_death_delegate(), Some(d), mc_boss_death));
}
/// `HeroSwordWeaponScript.OnCollisionEnter(iCollision)` body.
pub fn hero_on_collision_enter<T: HeroSwordWeaponScriptVirtual + ?Sized + 'static>(this: &Gc<T>, i_collision: &Collision) {
    if !this.melee_weapon_script().has_collided_boss && i_collision.game_object.tag == tag_body_part() && rb(&wgo(this)).expect("rigidbody").velocity.length_squared() >= this.melee_weapon_script().hit_boss_velocity_square {
        this.m().hero_sword_weapon_script_mut().hit_count += 1;
        let num = f2i(random::value() * 100.0);
        let hc = this.hero_sword_weapon_script().hit_count;
        if hc == 10 {
            this.clone().add_blood();
            this.m().hero_sword_weapon_script_mut().hit_count = 0;
        } else if hc == 6 && num < 30 {
            this.clone().add_blood();
        } else if hc == 3 && num < 10 {
            this.clone().add_blood();
        }
    }
    melee_on_collision_enter(this, i_collision);
}
/// `HeroSwordWeaponScript.OnDestroy()` body.
pub fn hero_on_destroy<T: HeroSwordWeaponScriptVirtual + ?Sized + 'static>(this: &Gc<T>) {
    let d = hero_boss_death_handler_delegate(this);
    BossScript::set_boss_death_delegate(delegate_remove(BossScript::boss_death_delegate(), Some(d), mc_boss_death));
    ws_on_destroy(this);
}
/// `HeroSwordWeaponScript.OnDragBegin()` body.
pub fn hero_on_drag_begin<T: HeroSwordWeaponScriptVirtual + ?Sized + 'static>(this: &Gc<T>) {
    sword_on_drag_begin(this);
    HeroSwordWeaponScript::turn_ps_on(this);
}
// ------------------------------------------------------------------ TeethToyWeaponScript base bodies (for q3 subclasses)
use crate::btb2::assembly_c_sharp::teeth_toy_weapon_script::{TeethToyWeaponScript, TeethToyWeaponScriptVirtual};

/// `TeethToyWeaponScript.Awake()` body.
pub fn teeth_awake<T: TeethToyWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    ws_awake(this);
    this.m().teeth_toy_weapon_script_mut().jumptimestamp = time::time() as f64;
}
/// `TeethToyWeaponScript.Start()` body.
pub fn teeth_start<T: TeethToyWeaponScriptVirtual + ?Sized>(this: &Gc<T>) { ws_start(this); }
/// `TeethToyWeaponScript.Update()` body.
pub fn teeth_update<T: TeethToyWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    use crate::btb2::assembly_c_sharp::boss_expression::BossExpression;
    use crate::btb2::assembly_c_sharp::boss_sound::BossSound;
    ws_update(this);
    let jc = this.teeth_toy_weapon_script().jump_count;
    if jc > 0 || jc == -1 {
        if time::fixed_time() as f64 - this.teeth_toy_weapon_script().jumptimestamp > this.teeth_toy_weapon_script().jump_time as f64 {
            this.m().teeth_toy_weapon_script_mut().jumptimestamp = time::time() as f64;
            if !boss_alive(&this.teeth_toy_weapon_script().boss) {
                this.m().teeth_toy_weapon_script_mut().boss = ps().get_current_boss();
            }
            let boss = this.teeth_toy_weapon_script().boss.clone();
            let tpos = this.weapon_script().base.transform().position();
            if boss_alive(&boss) && random::value() > 0.8 && !BossScript::is_boss_dead(boss.as_ref().unwrap())
                && (tpos - BossScript::body_transform(boss.as_ref().unwrap()).expect("bodyTransform").position()).length() > 1.5 {
                BossScript::set_boss_expression_with_sound_2(boss.as_ref().unwrap(), BossExpression::Surprised, BossSound::Ah);
            }
            let r = rb(&wgo(this)).expect("Rigidbody");
            if boss_alive(&boss) && ps().get_current_stage_id() == StageID::Spaceship {
                let body = boss.as_ref().unwrap().boss_script().body.clone().expect("body").body_part().base.transform().position();
                r.add_force(body - wtt(this).position(), ForceMode::VelocityChange);
            } else if this.teeth_toy_weapon_script().directionflag {
                add_force(&r, Vec3::new(this.teeth_toy_weapon_script().jump_forward_force as f32, 0.0, 0.0));
                add_force(&r, Vec3::new(0.0, this.teeth_toy_weapon_script().jump_fource as f32, 0.0));
            } else {
                add_force(&r, Vec3::new(-this.teeth_toy_weapon_script().jump_forward_force as f32, 0.0, 0.0));
                add_force(&r, Vec3::new(0.0, this.teeth_toy_weapon_script().jump_fource as f32, 0.0));
            }
        }
        if this.teeth_toy_weapon_script().jump_count > 0 {
            this.m().teeth_toy_weapon_script_mut().jump_count -= 1;
        }
    }
    if !this.teeth_toy_weapon_script().keep_looking || !(time::fixed_time() as f64 - this.teeth_toy_weapon_script().timestamp > this.teeth_toy_weapon_script().update_time) {
        return;
    }
    this.m().teeth_toy_weapon_script_mut().timestamp = time::time() as f64;
    let cb = ps().get_current_boss();
    if boss_alive(&cb) {
        let position = boss_part_go_head(cb.as_ref().unwrap()).transform.position();
        let t = this.weapon_script().base.transform();
        let forward = position - t.position();
        if position.x > t.position().x && !this.teeth_toy_weapon_script().directionflag {
            let mut local_scale = t.local_scale;
            local_scale.x *= -1.0;
            set_local_scale(&t, local_scale);
            this.m().teeth_toy_weapon_script_mut().directionflag = true;
        } else if position.x < t.position().x && this.teeth_toy_weapon_script().directionflag {
            let mut local_scale2 = t.local_scale;
            local_scale2.x *= -1.0;
            set_local_scale(&t, local_scale2);
            this.m().teeth_toy_weapon_script_mut().directionflag = false;
        }
        let rotation = look_rotation_xy0(forward, Vec3::new(0.0, 0.0, -1.0));
        set_rot(&t, rotation);
    }
}
/// `TeethToyWeaponScript.DestroyWeapon()` body.
pub fn teeth_destroy_weapon<T: TeethToyWeaponScriptVirtual + ?Sized + 'static>(this: &Gc<T>) {
    start(&this.weapon_script().base, TeethToyWeaponScript::self_destruct(this.clone()));
}
/// `sphereCollider.center` / `boxCollider.center` / `capsuleCollider.center`.
pub fn collider_center(c: &Gc<Collider>) -> Vec3 {
    match &c.shape {
        physics::ColliderShape::Box { center, .. } | physics::ColliderShape::Sphere { center, .. } | physics::ColliderShape::Capsule { center, .. } => *center,
        _ => Vec3::ZERO,
    }
}