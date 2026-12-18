//! Helpers for job q2 (BTB2 weapons): small Unity-API shims the weapon ports share, .NET delegate
//! Combine/Remove with .NET equality (same target + same method), and line-by-line copies of the base-class
//! bodies of WeaponScript and WeaponManager (files owned by job q4) so the subclasses here can call
//! `base.X()` (a Rust trait default body cannot be called once a type overrides it).
//! Each `ws::base_*` / `wm::base_*` function is the C# body of that virtual method; after the merge the
//! owning files' trait defaults should call these same bodies (or q4's equivalents replace them).

use crate::btb2::unity_compat as uc;
use crate::btb2::assembly_c_sharp::body_part::{BodyPart, BodyPartVirtual};
use crate::btb2::assembly_c_sharp::body_part_type::BodyPartType;
use crate::btb2::assembly_c_sharp::boss_expression::BossExpression;
use crate::btb2::assembly_c_sharp::boss_id::BossID;
use crate::btb2::assembly_c_sharp::boss_script::{BossScript, BossScriptVirtual};
use crate::btb2::assembly_c_sharp::boss_sound::BossSound;
use crate::btb2::assembly_c_sharp::detonatable_object_script::{DetonatableObjectScript, DetonatableObjectScriptVirtual};
use crate::btb2::assembly_c_sharp::draggable_object::DraggableObject;
use crate::btb2::assembly_c_sharp::game_model::GameModel;
use crate::btb2::assembly_c_sharp::gh_const::GHConst;
use crate::btb2::assembly_c_sharp::gh_tool::GHTool;
use crate::btb2::assembly_c_sharp::play_scene::PlayScene;
use crate::btb2::assembly_c_sharp::stage_id::StageID;
use crate::btb2::assembly_c_sharp::stage_object_script::StageObjectScript;
use crate::btb2::assembly_c_sharp::tk2d_base_sprite::{tk2dBaseSprite, tk2dBaseSpriteVirtual};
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
use crate::engine::scene::{self, Base, CompSlot, Component, GameObject, Transform};
use crate::engine::time;
use crate::engine::umath3;
use crate::engine::{Gc, Quat, Vec3, Vec4};
use std::any::Any;
use std::cell::RefCell;
use std::collections::HashMap;
use std::rc::{Rc, Weak};

/// What every q2 file imports with `use crate::btb2::compat_q2::prelude::*;` (a glob: the files' own
/// explicit imports of the same names take precedence without conflicts).
pub mod prelude {
    pub use crate::btb2::compat_q2 as cq;
    pub use crate::btb2::compat_q2::{ws, wm, arrow, slash, food, sword, ptb, crowbar, pt, shard, shards};
    pub use crate::btb2::assembly_c_sharp::melee_weapon_script::{MeleeWeaponScript, MeleeWeaponScriptVirtual};
    pub use crate::btb2::assembly_c_sharp::objective_id::ObjectiveID;
    pub use crate::btb2::assembly_c_sharp::boss_expression::BossExpression;
    pub use crate::btb2::assembly_c_sharp::boss_sound::BossSound;
    pub use crate::btb2::assembly_c_sharp::body_part::{BodyPart, BodyPartVirtual};
    pub use crate::btb2::assembly_c_sharp::body_part_type::BodyPartType;
    pub use crate::btb2::assembly_c_sharp::boss_script::{BossScript, BossScriptVirtual};
    pub use crate::btb2::assembly_c_sharp::game_model::GameModel;
    pub use crate::btb2::assembly_c_sharp::gh_const::GHConst;
    pub use crate::btb2::assembly_c_sharp::gh_tool::GHTool;
    pub use crate::btb2::assembly_c_sharp::play_scene::PlayScene;
    pub use crate::btb2::assembly_c_sharp::weapon_manager_handler::WeaponManagerHandler;
    pub use crate::btb2::assembly_c_sharp::weapon_script::{WeaponScript, WeaponScriptVirtual};
    pub use crate::btb2::assembly_c_sharp::weapon_manager::{WeaponManager, WeaponManagerVirtual};
    pub use crate::btb2::assembly_c_sharp::draggable_object::DraggableObject;
    pub use crate::btb2::assembly_c_sharp::tk2d_base_sprite::{tk2dBaseSprite, tk2dBaseSpriteVirtual};
    pub use crate::btb2::assembly_c_sharp::tk2d_sprite::{tk2dSprite, tk2dSpriteVirtual};
    pub use crate::btb2::assembly_c_sharp::weapon_id::WeaponID;
    pub use crate::btb2::assembly_c_sharp::weapon_level::WeaponLevel;
    pub use crate::btb2::assembly_c_sharp::touch_type::TouchType;
    pub use crate::engine::particles::ParticleSystem;
    pub use crate::engine::physics::{Collider, Collision, ForceMode, Rigidbody};
    pub use crate::engine::scene::{Base, CompSlot, Component, GameObject, Transform};
    pub use crate::engine::{coroutine, random, scene, time, umath3};
    pub use crate::engine::{Gc, Quat, Vec2, Vec3, Vec4};
}

// ================================================================ Unity API shims

/// `GameModel.instance` where the C# dereferences it.
pub fn gm() -> Gc<GameModel> { GameModel::instance().expect("NullReferenceException: GameModel.instance") }
/// `PlayScene.instance` where the C# dereferences it.
pub fn ps() -> Gc<PlayScene> { PlayScene::instance().expect("NullReferenceException: PlayScene.instance") }
/// `GameModel.instance.serverVars.isInReview`.
pub fn is_in_review() -> bool { gm().server_vars().expect("NullReferenceException: serverVars").is_in_review }
/// `PlayScene.instance.GetBoss()` where the C# dereferences the result.
pub fn boss() -> Gc<dyn BossScriptVirtual> { ps().get_boss().expect("NullReferenceException: boss") }
/// `PlayScene.instance.GetCurrentBoss()` where the C# dereferences the result.
pub fn current_boss() -> Gc<dyn BossScriptVirtual> { ps().get_current_boss().expect("NullReferenceException: boss") }

/// `boss.head.gameObject` where the C# dereferences it.
pub fn head_go(b: &Gc<dyn BossScriptVirtual>) -> Gc<GameObject> {
    b.boss_script().head.clone().expect("NullReferenceException: boss.head").body_part().base.game_object()
}
/// `boss.body.gameObject` where the C# dereferences it.
pub fn body_go(b: &Gc<dyn BossScriptVirtual>) -> Gc<GameObject> {
    b.boss_script().body.clone().expect("NullReferenceException: boss.body").body_part().base.game_object()
}
/// `bodyPart.gameObject` where the C# dereferences the reference.
pub fn bp_go(bp: &Option<Gc<dyn BodyPartVirtual>>) -> Gc<GameObject> {
    bp.as_ref().expect("NullReferenceException: BodyPart").body_part().base.game_object()
}
/// `this.gameObject` of a WeaponScript reference where the C# dereferences it.
pub fn ws_go(w: &Option<Gc<dyn WeaponScriptVirtual>>) -> Gc<GameObject> {
    w.as_ref().expect("NullReferenceException: WeaponScript").weapon_script().base.game_object()
}
/// `go` where the C# dereferences a GameObject field.
pub fn gox(g: &Option<Gc<GameObject>>) -> Gc<GameObject> { g.clone().expect("NullReferenceException: GameObject") }
/// Any component field where the C# dereferences it (NullReferenceException on null).
pub fn tx_c<T: ?Sized>(c: &Option<Gc<T>>) -> Gc<T> { c.clone().expect("NullReferenceException: component") }
/// `t` where the C# dereferences a Transform field.
pub fn tx(t: &Option<Gc<Transform>>) -> Gc<Transform> { t.clone().expect("NullReferenceException: Transform") }

/// Unity `go != null` (a destroyed GameObject compares equal to null).
pub fn alive(g: &Option<Gc<GameObject>>) -> bool {
    match g {
        Some(g) => !g.destroyed,
        None => false,
    }
}
/// Unity `t != null` for a Transform.
pub fn alive_t(t: &Option<Gc<Transform>>) -> bool {
    match t {
        Some(t) => t.game_object.upgrade().map_or(false, |g| !g.destroyed),
        None => false,
    }
}
/// Unity `component != null` for a concrete component type.
pub fn alive_c<T: Component>(c: &Option<Gc<T>>) -> bool {
    match c {
        Some(c) => !c.base().is_destroyed(),
        None => false,
    }
}
/// Unity `x != null` for any component reference reachable as `Base` (dyn references: pass `|c| &c.x().base`).
pub fn alive_b<D: ?Sized>(c: &Option<Gc<D>>, base: impl Fn(&D) -> &Base) -> bool {
    match c {
        Some(c) => !base(&**c).is_destroyed(),
        None => false,
    }
}
/// Unity `bodyPart != null` for a BodyPart reference (any subclass).
pub fn alive_bp(c: &Option<Gc<dyn BodyPartVirtual>>) -> bool {
    match c {
        Some(c) => !c.body_part().base.is_destroyed(),
        None => false,
    }
}
/// Unity `weaponScript != null` for a WeaponScript reference (any subclass).
pub fn alive_ws(c: &Option<Gc<dyn WeaponScriptVirtual>>) -> bool {
    match c {
        Some(c) => !c.weapon_script().base.is_destroyed(),
        None => false,
    }
}
/// Unity `boss != null` for a BossScript reference (any subclass).
pub fn alive_boss(c: &Option<Gc<dyn BossScriptVirtual>>) -> bool {
    match c {
        Some(c) => !c.boss_script().base.is_destroyed(),
        None => false,
    }
}

/// `go.rigidbody` (None = null).
pub fn rb(go: &Gc<GameObject>) -> Option<Gc<Rigidbody>> { go.get_component::<Rigidbody>() }
/// `go.rigidbody` where the C# dereferences it.
pub fn rbx(go: &Gc<GameObject>) -> Gc<Rigidbody> {
    go.get_component::<Rigidbody>().expect("NullReferenceException: rigidbody")
}
/// `go.collider` (None = null).
pub fn col(go: &Gc<GameObject>) -> Option<Gc<Collider>> { go.get_component::<Collider>() }
/// `go.collider` where the C# dereferences it.
pub fn colx(go: &Gc<GameObject>) -> Gc<Collider> {
    go.get_component::<Collider>().expect("NullReferenceException: collider")
}
/// `behaviour.enabled = v` for a concrete component.
pub fn set_enabled<T: Component>(c: &Gc<T>, v: bool) {
    let d: Gc<dyn Component> = c.clone();
    scene::set_enabled(&d, v);
}
/// `go.SetActive(v)` / `go.active = v`.
pub fn set_active(go: &Gc<GameObject>, v: bool) { scene::set_active(go, v); }
/// `go.SetActive(v)` where the C# dereferences a possibly-null field.
pub fn set_active_x(go: &Option<Gc<GameObject>>, v: bool) {
    scene::set_active(go.as_ref().expect("NullReferenceException: GameObject"), v);
}

/// `GetComponent<Base>()` for a class with subclasses (`Base::dyn_from_slot`).
pub fn get_dyn<D: ?Sized>(go: &Gc<GameObject>, f: fn(&CompSlot) -> Option<Gc<D>>) -> Option<Gc<D>> {
    go.comps.iter().filter(|s| !s.c.base().is_destroyed()).find_map(|s| f(s))
}
/// `GetComponents<Base>()`.
pub fn get_dyns<D: ?Sized>(go: &Gc<GameObject>, f: fn(&CompSlot) -> Option<Gc<D>>) -> Vec<Gc<D>> {
    go.comps.iter().filter(|s| !s.c.base().is_destroyed()).filter_map(|s| f(s)).collect()
}
/// `GetComponentsInChildren<Base>()` (active objects only, this object first, depth first).
pub fn get_dyn_in_children<D: ?Sized>(go: &Gc<GameObject>, f: fn(&CompSlot) -> Option<Gc<D>>, include_inactive: bool) -> Vec<Gc<D>> {
    fn walk<D: ?Sized>(g: &Gc<GameObject>, f: fn(&CompSlot) -> Option<Gc<D>>, inc: bool, out: &mut Vec<Gc<D>>) {
        if !inc && !g.active_in_hierarchy() { return; }
        for s in g.comps.iter() {
            if s.c.base().is_destroyed() { continue; }
            if let Some(c) = f(s) { out.push(c); }
        }
        for ch in g.transform.children.clone() { walk(&ch.game_object(), f, inc, out); }
    }
    let mut out = Vec::new();
    walk(go, f, include_inactive, &mut out);
    out
}
/// `GetComponentInChildren<Base>()`.
pub fn get_dyn_in_child<D: ?Sized>(go: &Gc<GameObject>, f: fn(&CompSlot) -> Option<Gc<D>>) -> Option<Gc<D>> {
    get_dyn_in_children(go, f, false).into_iter().next()
}
/// `GetComponent<tk2dSprite>()` (tk2dSprite or a subclass).
pub fn sprite(go: &Gc<GameObject>) -> Option<Gc<dyn tk2dSpriteVirtual>> { get_dyn(go, tk2dSprite::dyn_from_slot) }
/// `GetComponent<tk2dBaseSprite>()` (any tk2d sprite).
pub fn base_sprite(go: &Gc<GameObject>) -> Option<Gc<dyn tk2dBaseSpriteVirtual>> { get_dyn(go, tk2dBaseSprite::dyn_from_slot) }
/// `GetComponent<BodyPart>()` (BodyPart or a subclass).
pub fn body_part(go: &Gc<GameObject>) -> Option<Gc<dyn BodyPartVirtual>> { get_dyn(go, BodyPart::dyn_from_slot) }
/// `GetComponent<WeaponScript>()` (WeaponScript or a subclass).
pub fn weapon_script(go: &Gc<GameObject>) -> Option<Gc<dyn WeaponScriptVirtual>> { get_dyn(go, WeaponScript::dyn_from_slot) }

/// C# `x as T` on a WeaponScript reference.
pub fn downcast<T: 'static>(w: &Gc<dyn WeaponScriptVirtual>) -> Option<Gc<T>> {
    Gc::<T>::from_any(&WeaponScriptVirtual::into_any_rc(w.clone()))
}
/// C# `x as T` on a WeaponManager reference.
pub fn downcast_wm<T: 'static>(w: &Gc<dyn WeaponManagerVirtual>) -> Option<Gc<T>> {
    Gc::<T>::from_any(&WeaponManagerVirtual::into_any_rc(w.clone()))
}

/// The `Gc<dyn WeaponScriptVirtual>` of a WeaponScript seen through a generic `Gc<T>` (C# `this` as a
/// WeaponScript reference): the slot of this component on its GameObject.
pub fn as_dyn_ws<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>) -> Option<Gc<dyn WeaponScriptVirtual>> {
    let go = this.weapon_script().base.game_object.upgrade()?;
    let a = this.addr();
    go.comps.iter().find(|s| s.c.addr() == a).and_then(|s| WeaponScript::dyn_from_slot(s))
}
/// The `Gc<dyn WeaponManagerVirtual>` of a WeaponManager seen through a generic `Gc<T>`.
pub fn as_dyn_wm<T: WeaponManagerVirtual + ?Sized>(this: &Gc<T>) -> Option<Gc<dyn WeaponManagerVirtual>> {
    let go = this.weapon_manager().base.game_object.upgrade()?;
    let a = this.addr();
    go.comps.iter().find(|s| s.c.addr() == a).and_then(|s| WeaponManager::dyn_from_slot(s))
}

/// `Object.Instantiate(original, pos, rot) as GameObject`: a prefab asset copy -> fresh copy from the pack,
/// a live object -> deep copy (engine scene::instantiate_live). PORT: a null original throws in Unity; here it
/// logs and returns None (the next dereference then fails the same way).
pub fn instantiate_at(prefab: &Option<Gc<GameObject>>, pos: Vec3, rot: Quat) -> Option<Gc<GameObject>> {
    match prefab {
        Some(p) => match uc::prefab_of(p.addr()) {
            Some(r) => crate::engine::assets::instantiate_at(crate::engine::assets::Prefab(r), pos, rot, None),
            None => Some(scene::instantiate_live(p, None, Some((pos, rot)), false).0),
        },
        None => { crate::warn!("Instantiate: the original is null"); None }
    }
}
/// `Object.Instantiate(original) as GameObject`.
pub fn instantiate(prefab: &Option<Gc<GameObject>>) -> Option<Gc<GameObject>> {
    match prefab {
        Some(p) => match uc::prefab_of(p.addr()) {
            Some(r) => crate::engine::assets::instantiate(crate::engine::assets::Prefab(r)),
            None => Some(scene::instantiate_live(p, None, None, false).0),
        },
        None => { crate::warn!("Instantiate: the original is null"); None }
    }
}
/// `Resources.Load(path) as GameObject`.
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

/// Unity `Vector3 == Vector3` (approximate: squared distance below 9.99999944e-11).
pub fn v3_eq(a: Vec3, b: Vec3) -> bool { (a - b).length_squared() < 9.99999944e-11 }
/// `theTransform` of a WeaponManager where the C# dereferences it.
pub fn wm_tt<T: WeaponManagerVirtual + ?Sized>(this: &Gc<T>) -> Gc<Transform> { this.weapon_manager().the_transform.clone().expect("NullReferenceException: theTransform") }
/// `theTransform` of a WeaponScript where the C# dereferences it.
pub fn ws_tt<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>) -> Gc<Transform> { this.weapon_script().the_transform.clone().expect("NullReferenceException: theTransform") }
/// `go.AddComponent<Rigidbody>()`.
pub fn add_rigidbody(go: &Gc<GameObject>) -> Gc<Rigidbody> { scene::add_component(go, Rigidbody::default()) }
/// Local AABB of the GameObject's MeshFilter mesh (None: no mesh or no vertices).
fn mesh_local_aabb(go: &Gc<GameObject>) -> Option<(Vec3, Vec3)> {
    let mf = go.get_component::<crate::engine::builtin::MeshFilter>()?;
    let mesh = mf.mesh.clone()?;
    let mut it = mesh.vertices.iter();
    let first = *it.next()?;
    let (mut lo, mut hi) = (first, first);
    for v in it { lo = lo.min(*v); hi = hi.max(*v); }
    Some((lo, hi))
}
/// `AddComponent<CapsuleCollider>()` (fitted like Unity: center = mesh bounds center; radius = the larger of the
/// two extents across the longest axis, height = the full size along it, direction = that axis).
/// `AddComponent<BoxCollider>()` (fitted like Unity to the mesh bounds; unit cube without a mesh).
pub fn add_box_collider(go: &Gc<GameObject>) -> Gc<Collider> {
    let (c, s) = match mesh_local_aabb(go) {
        Some((lo, hi)) => ((lo + hi) * 0.5, hi - lo),
        None => (Vec3::ZERO, Vec3::ONE),
    };
    scene::add_component(go, Collider::new_box(c, s))
}
pub fn add_capsule_collider(go: &Gc<GameObject>) -> Gc<Collider> {
    let (c, r, h, d) = match mesh_local_aabb(go) {
        Some((lo, hi)) => {
            let s = hi - lo;
            let d: u8 = if s.x >= s.y && s.x >= s.z { 0 } else if s.y >= s.z { 1 } else { 2 };
            let (a, b) = match d { 0 => (s.y, s.z), 1 => (s.x, s.z), _ => (s.x, s.y) };
            let h = match d { 0 => s.x, 1 => s.y, _ => s.z };
            ((lo + hi) * 0.5, a.max(b) * 0.5, h, d)
        }
        None => (Vec3::ZERO, 0.5, 2.0, 1),
    };
    scene::add_component(go, Collider::new_capsule(c, r, h, d))
}
/// `AddComponent<SphereCollider>()` (fitted like Unity to the mesh bounds; defaults (0, 0.5) without a mesh).
pub fn add_sphere_collider(go: &Gc<GameObject>) -> Gc<Collider> {
    let (c, r) = match mesh_local_aabb(go) {
        Some((lo, hi)) => { let e = (hi - lo) * 0.5; ((lo + hi) * 0.5, e.x.max(e.y).max(e.z)) }
        None => (Vec3::ZERO, 0.5),
    };
    scene::add_component(go, Collider::new_sphere(c, r))
}
/// `collider.material` (Unity: the first access gives the collider its own instance of the shared material).
pub fn collider_material(c: &Gc<Collider>) -> Gc<physics::PhysicMaterial> {
    let inst = match &c.shared_material {
        Some(m) if m.name.ends_with(" (Instance)") => return m.clone(),
        Some(m) => { let mut n = (**m).clone(); n.name = format!("{} (Instance)", m.name); n }
        None => { let mut n = physics::PhysicMaterial::default(); n.name = format!("{} (Instance)", n.name); n }
    };
    let g = Gc::new(inst);
    c.m().shared_material = Some(g.clone());
    g
}
/// Unity 4 `particleSystem.startSize` (the main module's constant start size).
pub fn ps_start_size(p: &Gc<crate::engine::particles::ParticleSystem>) -> f32 { p.main.start_size.constant_value() }
/// Unity 4 `particleSystem.startSize = v`.
pub fn ps_set_start_size(p: &Gc<crate::engine::particles::ParticleSystem>, v: f32) { p.m().main.start_size = v.into(); }
/// `Physics.gravity`.
pub fn gravity() -> Vec3 { physics::gravity() }
/// Unity 4 `Color ==` (Vector4 compare: sqrMagnitude of the difference < 9.99999944E-11).
pub fn color_eq(a: Vec4, b: Vec4) -> bool { (a - b).length_squared() < 9.99999944e-11 }
/// `Vector3.normalized` (Unity: zero below magnitude 1e-5).
pub fn normalized(v: Vec3) -> Vec3 {
    let m = v.length();
    if m > 1e-5 { v / m } else { Vec3::ZERO }
}
/// `Quaternion.LookRotation(f, up)`.
pub fn look_rotation(f: Vec3, up: Vec3) -> Quat { umath3::look_rotation(f, up) }
/// `rotation.x = 0f; rotation.y = 0f;` on a quaternion then assigned to a transform. PORT: Unity normalizes a
/// quaternion assigned to `transform.rotation`; the result is normalized here for the same effect.
pub fn zero_xy(q: Quat) -> Quat { Quat::from_xyzw(0.0, 0.0, q.z, q.w).normalize() }
/// `Quaternion.Euler(x, y, z)`.
pub fn euler(x: f32, y: f32, z: f32) -> Quat { umath3::euler(Vec3::new(x, y, z)) }
/// `transform.eulerAngles`.
pub fn euler_angles(t: &Gc<Transform>) -> Vec3 { umath3::euler_angles(t.rotation()) }
/// `transform.localEulerAngles`.
pub fn local_euler_angles(t: &Gc<Transform>) -> Vec3 { umath3::euler_angles(t.local_rotation) }

/// `transform.position = p`.
pub fn set_pos(t: &Gc<Transform>, p: Vec3) { t.m().set_position(p); }
/// `transform.rotation = q`.
pub fn set_rot(t: &Gc<Transform>, q: Quat) { t.m().set_rotation(q); }
/// `transform.Rotate(x, y, z)` (Space.Self).
pub fn rotate(t: &Gc<Transform>, e: Vec3) { t.m().rotate_euler(e); }
/// `transform.Rotate(axis, angle)` (Space.Self).
pub fn rotate_axis(t: &Gc<Transform>, axis: Vec3, angle: f32) {
    let q = t.local_rotation * umath3::angle_axis(angle, axis);
    t.m().local_rotation = q;
}
/// `transform.Rotate(eulers, Space.World)`.
pub fn rotate_world(t: &Gc<Transform>, e: Vec3) {
    let q = umath3::euler(e) * t.rotation();
    set_rot(t, q);
}
/// `transform.RotateAround(point, axis, angle)` (world space).
pub fn rotate_around(t: &Gc<Transform>, point: Vec3, axis: Vec3, angle: f32) {
    let q = umath3::angle_axis(angle, axis);
    let p = point + q * (t.position() - point);
    set_pos(t, p);
    let r = q * t.rotation();
    set_rot(t, r);
}
/// `transform.Translate(d)` (Space.Self: the offset is in the transform's own axes).
pub fn translate(t: &Gc<Transform>, d: Vec3) {
    let p = t.position() + t.transform_direction(d);
    set_pos(t, p);
}
/// `transform.Translate(d, Space.World)`.
pub fn translate_world(t: &Gc<Transform>, d: Vec3) {
    let p = t.position() + d;
    set_pos(t, p);
}
/// `transform.parent = p` (Unity keeps the world pose).
pub fn set_parent(t: &Gc<Transform>, p: Option<&Gc<Transform>>) { scene::set_parent(t, p, true); }
/// `transform.Find(name)` / `FindChild(name)`.
pub fn find_child(t: &Gc<Transform>, name: &str) -> Option<Gc<Transform>> { t.find(name) }
/// C# `"..." + transform` : a C# null concatenates as "", a live Transform as "name (UnityEngine.Transform)",
/// a destroyed one as "null" (UnityEngine.Object.ToString).
pub fn obj_to_string_t(t: &Option<Gc<Transform>>) -> String {
    match t {
        None => String::new(),
        Some(_) if !alive_t(t) => "null".to_string(),
        Some(t) => format!("{} (UnityEngine.Transform)", t.game_object().name),
    }
}

/// `GameObject.Find(path)`: a name, or a "Root/Child/..." path.
pub fn find_go(path: &str) -> Option<Gc<GameObject>> {
    if !path.contains('/') { return scene::find(path); }
    let (root, rest) = path.split_once('/').unwrap();
    let w = scene::world();
    for g in w.objects.iter() {
        if g.destroyed || g.name != root || g.transform.parent().is_some() || !g.active_in_hierarchy() { continue; }
        if let Some(t) = g.transform.find(rest) {
            let go = t.game_object();
            if go.active_in_hierarchy() { return Some(go); }
        }
    }
    None
}

/// `go.renderer.enabled = v`: Unity's `renderer` is the first Renderer of any kind; NullReferenceException
/// when there is none.
pub fn renderer_set_enabled(go: &Gc<GameObject>, v: bool) {
    match crate::engine::generic::RendererRef::of(go) {
        Some(r) => r.set_enabled(v),
        None => panic!("NullReferenceException: {} has no renderer", go.name),
    }
}

/// `Object.Destroy(go)` on a possibly-null reference (Unity logs and ignores null).
pub fn destroy(go: &Option<Gc<GameObject>>) { if let Some(g) = go { scene::destroy(g); } }
/// `Object.Destroy(go, t)`.
pub fn destroy_after(go: &Option<Gc<GameObject>>, t: f32) { if let Some(g) = go { scene::destroy_after(g, t); } }
/// `Object.Destroy(component)`.
pub fn destroy_comp<T: Component>(c: &Gc<T>) { scene::destroy_component(&CompSlot::of(c)); }
/// `Object.Destroy(go.collider)` / `Object.Destroy(go.rigidbody)` on a possibly missing component.
pub fn destroy_opt<T: Component>(c: Option<Gc<T>>) { if let Some(c) = c { destroy_comp(&c); } }

/// `Debug.Log` / `MonoBehaviour.print`.
pub fn print(msg: &str) { crate::info!("{msg}"); }
/// `Debug.LogError`.
pub fn log_error(msg: &str) { crate::error!("{msg}"); }
/// `Debug.LogWarning`.
pub fn log_warning(msg: &str) { crate::warn!("{msg}"); }

/// `Physics.OverlapSphere(p, r)` (default mask: all layers).
pub fn overlap_sphere(p: Vec3, r: f32) -> Vec<Gc<Collider>> {
    physics::overlap_sphere(p, r, physics::ALL_LAYERS, physics::QueryTriggerInteraction::UseGlobal)
}
/// `Physics.OverlapSphere(p, r, mask)`.
pub fn overlap_sphere_mask(p: Vec3, r: f32, mask: i32) -> Vec<Gc<Collider>> {
    physics::overlap_sphere(p, r, mask, physics::QueryTriggerInteraction::UseGlobal)
}

/// `GHTool.PlaySound(AudioClip[] array, pos)` (the C# passes the array by reference; it is not changed).
pub fn play_sounds(arr: &Vec<Option<Gc<AudioClip>>>, p: Vec3) { GHTool::play_sound_1(&mut arr.clone(), p); }
/// `GHTool.PlaySound(AudioClip[] array, pos, volume)`.
pub fn play_sounds_v(arr: &Vec<Option<Gc<AudioClip>>>, p: Vec3, v: f32) { GHTool::play_sound(&mut arr.clone(), p, v); }
/// `GHTool.PlaySound(AudioClip clip, pos)`.
pub fn play_sound(c: &Option<Gc<AudioClip>>, p: Vec3) { GHTool::play_sound_6(c.clone(), p); }
/// `GHTool.PlaySound(AudioClip clip, pos, volume)`.
pub fn play_sound_v(c: &Option<Gc<AudioClip>>, p: Vec3, v: f32) { GHTool::play_sound_2(c.clone(), p, v); }

/// `StartCoroutine("Name")`: starts `fut` under `name` for `StopCoroutine("Name")`.
pub fn start_named(owner: &Base, name: &str, fut: impl std::future::Future<Output = ()> + 'static) {
    coroutine::start_coroutine_named(owner, name, fut);
}
/// `StopCoroutine("Name")`.
pub fn stop_named(owner: &Base, name: &str) { coroutine::stop_coroutine_named(owner, name); }
/// `StartCoroutine(ie)` for a stored IEnumerator (virtual coroutine methods return `uc::IEnumerator`).
pub fn start_ie(owner: &Base, ie: uc::IEnumerator) { uc::start_ie(owner, ie); }
/// `StartCoroutine("Name")` of a virtual coroutine method (returns `uc::IEnumerator`).
pub fn start_ie_named(owner: &Base, name: &str, ie: uc::IEnumerator) {
    if let Some(f) = ie.take() { coroutine::start_coroutine_named_boxed(owner, name, f); }
}

// ---------------------------------------------------------------- legacy particles (Unity 4 ParticleEmitter)

/// The engine's legacy emitter on the same GameObject as `e` (ENGINE-GAP: btb2 `uc::ParticleEmitter` is still
/// a skelgen stub; BTB1's unity_compat re-exports `engine::legacy_particles::ParticleEmitter` as it. Until
/// btb2's does too, the real emitter is looked up on the stub's GameObject).
pub fn legacy_of(e: &Gc<uc::ParticleEmitter>) -> Option<Gc<crate::engine::legacy_particles::ParticleEmitter>> {
    e.base.game_object.upgrade()?.get_component::<crate::engine::legacy_particles::ParticleEmitter>()
}
/// `go.particleEmitter` / `GetComponent<ParticleEmitter>()`.
pub fn emitter(go: &Gc<GameObject>) -> Option<Gc<crate::engine::legacy_particles::ParticleEmitter>> {
    go.get_component::<crate::engine::legacy_particles::ParticleEmitter>()
}
/// `particleEmitter.emit = v` (NullReferenceException when there is no emitter).
pub fn set_emit(go: &Gc<GameObject>, v: bool) {
    emitter(go).expect("NullReferenceException: particleEmitter").m().emit = v;
}
/// `particleEmitter.emit = v` through a (stub-typed) ParticleEmitter field.
pub fn set_emit_uc(e: &Option<Gc<uc::ParticleEmitter>>, v: bool) {
    let e = e.as_ref().expect("NullReferenceException: ParticleEmitter");
    if let Some(l) = legacy_of(e) { l.m().emit = v; }
}
/// `emitter.Emit(n)` on a btb2 `uc::ParticleEmitter` field (see `legacy_of`).
pub fn emit_count_uc(e: &Option<Gc<uc::ParticleEmitter>>, n: i32) {
    let e = e.as_ref().expect("NullReferenceException: ParticleEmitter");
    if let Some(l) = legacy_of(e) { l.emit_count(n); }
}
/// `emitter.Emit()` on a btb2 `uc::ParticleEmitter` field (see `legacy_of`).
pub fn emit_uc(e: &Option<Gc<uc::ParticleEmitter>>) {
    let e = e.as_ref().expect("NullReferenceException: ParticleEmitter");
    if let Some(l) = legacy_of(e) { l.emit(); }
}
/// `particleEmitter.Emit()`.
pub fn emit_burst(go: &Gc<GameObject>) {
    emitter(go).expect("NullReferenceException: particleEmitter").emit();
}

// ---------------------------------------------------------------- Shuriken (Unity 4.5 ParticleSystem API)

/// `go.particleSystem` / `GetComponent<ParticleSystem>()`.
pub fn psys(go: &Gc<GameObject>) -> Option<Gc<crate::engine::particles::ParticleSystem>> {
    go.get_component::<crate::engine::particles::ParticleSystem>()
}
/// `particleSystem.Play()` (Unity: with children).
pub fn ps_play(p: &Gc<crate::engine::particles::ParticleSystem>) {
    p.play();
    let go = p.base.game_object();
    for c in go.get_components_in_children::<crate::engine::particles::ParticleSystem>(false) {
        if !Gc::ptr_eq(&c, p) { c.play(); }
    }
}
/// `particleSystem.Stop()` (Unity: with children).
pub fn ps_stop(p: &Gc<crate::engine::particles::ParticleSystem>) {
    p.m().stop();
    let go = p.base.game_object();
    for c in go.get_components_in_children::<crate::engine::particles::ParticleSystem>(false) {
        if !Gc::ptr_eq(&c, p) { c.m().stop(); }
    }
}
/// `particleSystem.enableEmission = v` (Unity 4.5).
pub fn ps_set_enable_emission(p: &Gc<crate::engine::particles::ParticleSystem>, v: bool) { p.m().emission.enabled = v; }
/// `particleSystem.enableEmission`.
pub fn ps_enable_emission(p: &Gc<crate::engine::particles::ParticleSystem>) -> bool { p.emission.enabled }
/// `particleSystem.emissionRate = v` (Unity 4.5).
pub fn ps_set_emission_rate(p: &Gc<crate::engine::particles::ParticleSystem>, v: f32) { p.m().emission.rate_over_time = v.into(); }
/// `particleSystem.emissionRate` (Unity 4.5).
pub fn ps_emission_rate(p: &Gc<crate::engine::particles::ParticleSystem>) -> f32 { p.emission.rate_over_time.constant_value() }
/// `particleSystem.Emit(n)`.
pub fn ps_emit(p: &Gc<crate::engine::particles::ParticleSystem>, n: i32) { p.emit(n.max(0) as usize); }
/// `particleSystem.isPlaying`.
pub fn ps_is_playing(p: &Gc<crate::engine::particles::ParticleSystem>) -> bool { p.is_playing() }

// ================================================================ .NET delegates

/// .NET delegate equality key: (target object address, method name).
pub type DelKey = (usize, &'static str);

struct DelList<F: ?Sized> {
    me: Weak<F>,
    items: Vec<(Option<DelKey>, Rc<F>)>,
}

thread_local! {
    static DELS: RefCell<HashMap<usize, Rc<dyn Any>>> = RefCell::new(HashMap::new());
}

fn rc_addr<F: ?Sized>(r: &Rc<F>) -> usize { Rc::as_ptr(r) as *const u8 as usize }

fn list_of<F: ?Sized + 'static>(d: &Option<Rc<F>>) -> Vec<(Option<DelKey>, Rc<F>)> {
    let Some(r) = d else { return Vec::new() };
    let a = rc_addr(r);
    let found = DELS.with(|m| {
        m.borrow().get(&a).and_then(|x| x.clone().downcast::<DelList<F>>().ok()).and_then(|l| {
            let me = l.me.upgrade()?;
            if Rc::ptr_eq(&me, r) { Some(l.items.clone()) } else { None }
        })
    });
    found.unwrap_or_else(|| vec![(None, r.clone())])
}

fn from_list<F: ?Sized + 'static>(items: Vec<(Option<DelKey>, Rc<F>)>, make: fn(Vec<Rc<F>>) -> Rc<F>) -> Option<Rc<F>> {
    if items.is_empty() { return None; }
    let d = if items.len() == 1 { items[0].1.clone() } else { make(items.iter().map(|x| x.1.clone()).collect()) };
    let l: Rc<dyn Any> = Rc::new(DelList::<F> { me: Rc::downgrade(&d), items });
    DELS.with(|m| { m.borrow_mut().insert(rc_addr(&d), l); });
    Some(d)
}

/// `d = (D)Delegate.Combine(d, new D(target.Method))`: `key` = (target address, method name), `f` the call.
pub fn del_combine<F: ?Sized + 'static>(d: &Option<Rc<F>>, key: DelKey, f: Rc<F>, make: fn(Vec<Rc<F>>) -> Rc<F>) -> Option<Rc<F>> {
    let mut items = list_of(d);
    items.push((Some(key), f));
    from_list(items, make)
}
/// `d = (D)Delegate.Remove(d, new D(target.Method))`: removes the last entry with the same target and method.
pub fn del_remove<F: ?Sized + 'static>(d: &Option<Rc<F>>, key: DelKey, make: fn(Vec<Rc<F>>) -> Rc<F>) -> Option<Rc<F>> {
    let mut items = list_of(d);
    if let Some(i) = items.iter().rposition(|x| x.0 == Some(key)) {
        items.remove(i);
        return from_list(items, make);
    }
    d.clone()
}

type BossDeathFn = dyn Fn(bool, BossID, WeaponID, Option<Gc<dyn BodyPartVirtual>>);
pub fn make_boss_death(l: Vec<Rc<BossDeathFn>>) -> Rc<BossDeathFn> {
    Rc::new(move |a, b, c, d: Option<Gc<dyn BodyPartVirtual>>| { for f in &l { f(a, b, c, d.clone()); } })
}
type DestroyWeaponFn = dyn Fn(Option<Gc<dyn WeaponScriptVirtual>>);
pub fn make_destroy_weapon(l: Vec<Rc<DestroyWeaponFn>>) -> Rc<DestroyWeaponFn> {
    Rc::new(move |w: Option<Gc<dyn WeaponScriptVirtual>>| { for f in &l { f(w.clone()); } })
}
type WeaponLevelFn = dyn Fn(WeaponLevel);
pub fn make_weapon_level(l: Vec<Rc<WeaponLevelFn>>) -> Rc<WeaponLevelFn> {
    Rc::new(move |w: WeaponLevel| { for f in &l { f(w); } })
}

type VoidFn = dyn Fn();
/// Multicast `Action`-like delegate (`DetonateCall` and other `void()` delegates).
pub fn make_void(l: Vec<Rc<VoidFn>>) -> Rc<VoidFn> {
    Rc::new(move || { for f in &l { f(); } })
}
/// Multicast for `delegate void X(Collider c)` (SpinningTorchFlameScript.FlameTriggerDelegate).
pub fn make_collider(l: Vec<Rc<dyn Fn(Option<Gc<Collider>>)>>) -> Rc<dyn Fn(Option<Gc<Collider>>)> {
    Rc::new(move |c| { for f in &l { f(c.clone()); } })
}

/// `GameModel.instance.GetObjectiveInfo(id).objectiveState == ObjectiveState.Showing`.
pub fn objective_showing(id: crate::btb2::assembly_c_sharp::objective_id::ObjectiveID) -> bool {
    use crate::btb2::assembly_c_sharp::objective_state::ObjectiveState;
    gm().get_objective_info(id).expect("NullReferenceException: objectiveInfo").objective_state() == ObjectiveState::Showing
}
/// `GameModel.instance.CompleteObjective(id)`.
pub fn complete_objective(id: crate::btb2::assembly_c_sharp::objective_id::ObjectiveID) { gm().complete_objective(id); }

/// `PlayScene.instance.mainCameraScript` where the C# dereferences it.
pub fn main_camera_script() -> Gc<crate::btb2::assembly_c_sharp::camera_script::CameraScript> {
    ps().main_camera_script.clone().expect("NullReferenceException: mainCameraScript")
}

/// A boxed C# `object` (`iTween.Hash` arguments and other `object` parameters). Strings are boxed as `String`,
/// arrays as `Vec<T>`, floats as `f32`, enums as the enum value.
pub fn obj<T: Any>(v: T) -> uc::Object { Some(Rc::new(v) as Rc<dyn Any>) }

// ================================================================ SwordActionMeleeWeaponScript bodies
/// Line-by-line copies of SwordActionMeleeWeaponScript's bodies (file owned by another job) so the q2
/// subclasses can call `base.X()`.
pub mod sword {
    use super::*;
    use crate::btb2::assembly_c_sharp::melee_weapon_script::MeleeWeaponScript;
    use crate::btb2::assembly_c_sharp::sword_action_melee_weapon_script::SwordActionMeleeWeaponScriptVirtual;

    // protected virtual void OnDragBegin()
    pub fn base_on_drag_begin<T: SwordActionMeleeWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
        this.m().sword_action_melee_weapon_script_mut().is_being_dragged = true;
        let go = this.weapon_script().base.game_object();
        rbx(&go).m().constraints = 120;
        GHTool::rotate_to(Some(go), Vec3::ZERO, 0.5);
    }

    // protected virtual void OnDragMoved()
    pub fn base_on_drag_moved<T: SwordActionMeleeWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
        if this.sword_action_melee_weapon_script().use_rotation_action {
            let t = this.weapon_script().base.game_object().transform.clone();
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
    pub fn base_on_drag_end<T: SwordActionMeleeWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
        this.m().sword_action_melee_weapon_script_mut().is_being_dragged = false;
        let go = this.weapon_script().base.game_object();
        rbx(&go).m().constraints = 56;
        if !this.sword_action_melee_weapon_script().use_rotation_action {
            rbx(&go).add_torque(Vec3::new(0.0, 0.0, 1.0) * 25.0, ForceMode::Force);
        }
    }

    // protected override void Update()
    pub fn base_update<T: SwordActionMeleeWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
        MeleeWeaponScript::base_update(this);
        if !alive(&this.melee_weapon_script().dragger) {
            print("The Dragger is Null");
        }
        if !alive_c(&this.melee_weapon_script().drag_script) {
            print("The DragScript is Null");
        }
        let dragged = || this.melee_weapon_script().drag_script.as_ref().expect("NullReferenceException: dragScript").is_being_dragged;
        if this.sword_action_melee_weapon_script().is_being_dragged {
            if dragged() {
                this.clone().on_drag_moved();
            } else {
                this.clone().on_drag_end();
            }
        } else if dragged() {
            this.clone().on_drag_begin();
        }
    }
}

// ================================================================ PointTowardsBossActionMeleeWeapon bodies
/// Line-by-line copies of PointTowardsBossActionMeleeWeapon's bodies (file owned by another job) so the q2
/// subclasses can call `base.X()` and inherit them.
pub mod ptb {
    use super::*;
    use crate::btb2::assembly_c_sharp::melee_weapon_script::MeleeWeaponScript;
    use crate::btb2::assembly_c_sharp::point_towards_boss_action_melee_weapon::PointTowardsBossActionMeleeWeaponVirtual;

    // protected IEnumerator flipCoolDownTimerEnum(float delay)
    pub async fn flip_cool_down_timer_enum<T: PointTowardsBossActionMeleeWeaponVirtual + ?Sized>(this: Gc<T>, delay: f32) {
        loop {
            coroutine::wait_seconds(delay).await;
            this.m().point_towards_boss_action_melee_weapon_mut().flip_cool_down_time -= delay;
        }
    }

    // protected override void OnDragBegin()
    pub fn base_on_drag_begin<T: PointTowardsBossActionMeleeWeaponVirtual + ?Sized>(this: &Gc<T>) {
        this.m().sword_action_melee_weapon_script_mut().is_being_dragged = true;
        rbx(&this.weapon_script().base.game_object()).m().constraints = 120;
    }

    // protected override void OnDragMoved()
    pub fn base_on_drag_moved<T: PointTowardsBossActionMeleeWeaponVirtual + ?Sized>(this: &Gc<T>) {
        let game_object = head_go(&boss());
        let t = this.weapon_script().base.game_object().transform.clone();
        let p = this.point_towards_boss_action_melee_weapon();
        let forward = (if !p.aim_for_body { game_object.transform.position() } else { game_object.transform.position() - Vec3::new(0.0, 0.4, 0.0) }) - t.position();
        let rotation = zero_xy(look_rotation(forward, Vec3::new(0.0, 0.0, -1.0)));
        if !(forward.length_squared() > p.min_distance_away_to_rotate) || !this.sword_action_melee_weapon_script().use_rotation_action {
            return;
        }
        set_rot(&t, rotation);
        if !this.point_towards_boss_action_melee_weapon().flip_weapon_action {
            return;
        }
        if t.position().x > game_object.transform.position().x {
            let p = this.point_towards_boss_action_melee_weapon();
            if p.on_right && p.flip_cool_down_timer <= 0.0 {
                this.m().point_towards_boss_action_melee_weapon_mut().on_right = false;
                let mut local_scale = t.local_scale;
                local_scale.x *= -1.0;
                t.m().local_scale = local_scale;
                let ft = this.point_towards_boss_action_melee_weapon().flip_cool_down_time;
                this.m().point_towards_boss_action_melee_weapon_mut().flip_cool_down_timer = ft;
            }
        } else {
            let p = this.point_towards_boss_action_melee_weapon();
            if !p.on_right && p.flip_cool_down_timer <= 0.0 {
                this.m().point_towards_boss_action_melee_weapon_mut().on_right = true;
                let mut local_scale2 = t.local_scale;
                local_scale2.x *= -1.0;
                t.m().local_scale = local_scale2;
                let ft = this.point_towards_boss_action_melee_weapon().flip_cool_down_time;
                this.m().point_towards_boss_action_melee_weapon_mut().flip_cool_down_timer = ft;
            }
        }
    }

    // protected override void Start()
    pub fn base_start<T: PointTowardsBossActionMeleeWeaponVirtual + ?Sized>(this: &Gc<T>) {
        MeleeWeaponScript::base_start(this);
        let ft = this.point_towards_boss_action_melee_weapon().flip_cool_down_time;
        coroutine::start_coroutine(&this.weapon_script().base, flip_cool_down_timer_enum(this.clone(), ft));
    }
}

// ================================================================ CrowbarMeleeWeaponScript bodies
/// Line-by-line copies of CrowbarMeleeWeaponScript's bodies (file owned by another job) so HandAxeWeaponScript
/// can call `base.X()` and inherit them.
pub mod crowbar {
    use super::*;
    use crate::btb2::assembly_c_sharp::melee_weapon_script::MeleeWeaponScript;
    use crate::btb2::assembly_c_sharp::crowbar_melee_weapon_script::CrowbarMeleeWeaponScriptVirtual;

    // protected override void OnDragBegin()
    pub fn base_on_drag_begin<T: CrowbarMeleeWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
        this.m().sword_action_melee_weapon_script_mut().is_being_dragged = true;
        let go = this.weapon_script().base.game_object();
        rbx(&go).m().constraints = 120;
        GHTool::rotate_to(Some(go), Vec3::new(0.0, 0.0, 90.0), 0.5);
    }

    // protected override void Start()
    pub fn base_start<T: CrowbarMeleeWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
        MeleeWeaponScript::base_start(this);
    }

    // protected override void Update()
    pub fn base_update<T: CrowbarMeleeWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
        super::sword::base_update(this);
        if this.crowbar_melee_weapon_script().vibrate_delay > 0.0 {
            this.m().crowbar_melee_weapon_script_mut().vibrate_delay -= time::delta_time();
        }
        let c = this.crowbar_melee_weapon_script();
        if alive_boss(&c.boss) && c.vibrate_num > 0.0 && c.vibrate_delay <= 0.0 {
            let b = c.boss.clone().unwrap();
            let lvl = WeaponScript::weapon_level_in_int(this) as usize;
            let f = c.vibrate_force[lvl] * (c.vibrate_num / c.times_to_vibrate) * c.turn as f32;
            rbx(&head_go(&b)).add_relative_force(Vec3::new(f, 0.0, 0.0), ForceMode::Force);
            rbx(&body_go(&b)).add_relative_force(Vec3::new(f, 0.0, 0.0), ForceMode::Force);
            let m = this.m().crowbar_melee_weapon_script_mut();
            m.vibrate_num -= 1.0;
            m.vibrate_delay = m.time_between_vibration;
            m.turn *= -1;
        }
    }
}

// ================================================================ PassThroughWeaponScript bodies
/// Line-by-line copy of PassThroughWeaponScript.OnTriggerEnter (file owned by another job) so the q2
/// subclasses can call `base.OnTriggerEnter()`.
pub mod pt {
    use super::*;
    use crate::btb2::assembly_c_sharp::pass_through_weapon_script::{PassThroughWeaponScript, PassThroughWeaponScriptVirtual};

    // public virtual void OnTriggerEnter(Collider iCollider)
    pub fn base_on_trigger_enter<T: PassThroughWeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_collider: Option<Gc<Collider>>) {
        let i_collider = i_collider.expect("NullReferenceException: iCollider");
        let cgo = i_collider.game_object();
        if cgo.tag == GHConst::tag_body_part() && !this.pass_through_weapon_script().has_collided_boss {
            WeaponScript::send_boss_damage_2(this, Some(i_collider.clone()));
            stop_named(&this.weapon_script().base, "RunHitCoolDownTimer");
            coroutine::start_coroutine(&this.weapon_script().base, PassThroughWeaponScript::run_hit_cool_down_timer(this.clone()));
            let lvl = WeaponScript::weapon_level_in_int(this) as usize;
            let w = this.weapon_script();
            let (p, f, tq, r, u) = (w.explosion_ps_on_boss_prefab[lvl].clone(), w.explosion_force, w.explosion_torque, w.explosion_radius, w.explosion_upward_mult);
            this.clone().do_explosion_1(p, f, tq, r, u, cgo.transform.position());
            play_sounds(&this.weapon_script().collide_boss_sounds, this.weapon_script().base.game_object().transform.position());
        }
    }
}

// ================================================================ ShardMakerWeaponScript bodies
/// Line-by-line copies of ShardMakerWeaponScript's bodies (file owned by another job) so the q2 subclass
/// LightBulbsWeaponScript can call `base.X()` and inherit them.
pub mod shard {
    use super::*;
    use crate::btb2::assembly_c_sharp::shard_maker_weapon_script::ShardMakerWeaponScriptVirtual;
    use crate::btb2::assembly_c_sharp::shards_weapon_script::ShardsWeaponScript;

    // protected override void Start()
    pub fn base_start<T: ShardMakerWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
        ws::base_start(this);
        let n = this.shard_maker_weapon_script().num_of_shards;
        this.m().shard_maker_weapon_script_mut().all_shards = vec![None; n.max(0) as usize];
        for i in 0..n {
            let mut game_object: Option<Gc<GameObject>> = None;
            game_object = if this.weapon_script().weapon_id != WeaponID::Molotov {
                resources_load_go(&format!("Weapons/Shard{}Prefab", random::range_i32(1, 5)))
            } else {
                resources_load_go(&format!("Weapons/MolotovShard{}Prefab", random::range_i32(1, 5)))
            };
            if alive(&game_object) {
                let game_object2 = instantiate_at(&game_object, Vec3::new(1000.0, 1000.0, 100000.0), Quat::IDENTITY);
                if alive(&game_object2) {
                    let stage_t = ps().get_current_stage().expect("NullReferenceException: stage").stage_script().base.game_object().transform.clone();
                    set_parent(&gox(&game_object2).transform, Some(&stage_t));
                }
                let game_object2 = gox(&game_object2);
                set_active(&game_object2, false);
                this.m().shard_maker_weapon_script_mut().all_shards[i as usize] = Some(game_object2.clone());
                let num = 180.0;
                let mut zero = Vec3::ZERO;
                zero.z = random::range_f32(0.0 - num, num);
                set_rot(&game_object2.transform, euler(zero.x, zero.y, zero.z));
                let c = this.shard_maker_weapon_script().shard_color;
                ShardsWeaponScript::set_color(&get_dyn(&game_object2, ShardsWeaponScript::dyn_from_slot).expect("NullReferenceException: ShardsWeaponScript"), c);
            }
        }
    }

    // protected override void DoExplosion(GameObject iExplosionPrefab, float iForce, float iTorque, float iRadius, float iUpwardMult, Vector3 iPosition)
    pub fn base_do_explosion<T: ShardMakerWeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_explosion_prefab: Option<Gc<GameObject>>, i_force: f32, _i_torque: f32, i_radius: f32, i_upward_mult: f32, i_position: Vec3) {
        let mut position = i_position;
        if this.weapon_script().explosion_ps_in_front_of_boss {
            position.z = -0.7;
        }
        if alive(&i_explosion_prefab) {
            instantiate_at(&i_explosion_prefab, position, Quat::IDENTITY);
        }
        play_sounds(&this.weapon_script().explosion_sounds, i_position);
        if this.weapon_script().explosion_force > 1.0 {
            let array = overlap_sphere(i_position, i_radius);
            let array2 = array;
            for collider in array2.iter() {
                if collider.base.is_destroyed() {
                    continue;
                }
                if let Some(r) = rb(&collider.game_object()) {
                    r.add_explosion_force(i_force, i_position, i_radius, i_upward_mult, ForceMode::Force);
                }
            }
        }
        if is_in_review() || gm().below_level_to_have_blood() {
            return;
        }
        let array3 = this.shard_maker_weapon_script().all_shards.clone();
        for game_object in array3.iter() {
            if alive(game_object) {
                let game_object = game_object.clone().unwrap();
                ShardsWeaponScript::add_to_shard_count(&get_dyn(&game_object, ShardsWeaponScript::dyn_from_slot).expect("NullReferenceException: ShardsWeaponScript"));
                set_active(&game_object, true);
                let mut position2 = i_position;
                let num = 0.6;
                position2.x += (random::value() - 0.5) * num;
                position2.y += random::value() * num;
                position2.z = -0.54;
                set_pos(&game_object.transform, position2);
                rbx(&game_object).add_explosion_force(100.0 * (random::value() * 0.5 + 0.5), i_position, 2.5, 0.0, ForceMode::Force);
            }
        }
    }

    // protected override void OnCollisionEnter(Collision collision)
    pub fn base_on_collision_enter<T: ShardMakerWeaponScriptVirtual + ?Sized>(this: &Gc<T>, collision: &Collision) {
        let pos = || this.weapon_script().base.game_object().transform.position();
        if !this.shard_maker_weapon_script().exploded {
            let sqr_magnitude = collision.relative_velocity.length_squared();
            if collision.game_object.tag == "BodyPart" && sqr_magnitude >= this.shard_maker_weapon_script().velocity_to_explode / 3.0 {
                WeaponScript::send_boss_damage(this, collision);
            }
            if sqr_magnitude >= this.shard_maker_weapon_script().velocity_to_explode {
                this.m().shard_maker_weapon_script_mut().exploded = true;
                play_sounds(&this.weapon_script().collide_boss_sounds, pos());
                let lvl = WeaponScript::weapon_level_in_int(this) as usize;
                let p = this.shard_maker_weapon_script().explosion_ps[lvl].clone();
                let w = this.weapon_script();
                let (f, tq, r, u) = (w.explosion_force, w.explosion_torque, w.explosion_radius, w.explosion_upward_mult);
                this.clone().do_explosion_1(p, f, tq, r, u, pos());
                this.clone().destroy_weapon();
            }
        }
        if collision.game_object.tag == GHConst::tag_wall() {
            play_sounds(&this.weapon_script().collide_wall_sounds, pos());
        }
    }

    // public override void DestroyWeapon()
    pub fn base_destroy_weapon<T: ShardMakerWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
        if !this.shard_maker_weapon_script().exploded {
            let array = this.shard_maker_weapon_script().all_shards.clone();
            for game_object in array.iter() {
                if alive(game_object) {
                    destroy(game_object);
                }
            }
        }
        ws::base_destroy_weapon(this);
    }
}

// ================================================================ ShardsWeaponScript bodies
/// Line-by-line copies of ShardsWeaponScript's override bodies (file owned by another job) so
/// MolotovShardWeaponScript can call `base.X()` and inherit them.
pub mod shards {
    use super::*;
    use crate::btb2::assembly_c_sharp::shards_weapon_script::{ShardsWeaponScript, ShardsWeaponScriptVirtual};

    // protected override void Start()
    pub fn base_start<T: ShardsWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
        ws::base_start(this);
        if (random::value() as f64) < 0.2 {
            this.m().shards_weapon_script_mut().can_stab = true;
        }
    }

    // protected override void OnCollisionEnter(Collision collision)
    pub fn base_on_collision_enter<T: ShardsWeaponScriptVirtual + ?Sized>(this: &Gc<T>, collision: &Collision) {
        ws::base_on_collision_enter(this, collision);
        if this.shards_weapon_script().can_stab && collision.game_object.tag == "BodyPart" {
            ShardsWeaponScript::stab_boss(this, collision);
        } else if collision.game_object.tag == "Wall" {
            this.m().shards_weapon_script_mut().can_stab = true;
        }
    }

    // public override void DestroyWeapon()
    pub fn base_destroy_weapon<T: ShardsWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
        ShardsWeaponScript::set_shard_count(ShardsWeaponScript::shard_count() - 1);
        ws::base_destroy_weapon(this);
    }
}

// ================================================================ FoodWeaponScript base bodies (food_weapon_script.rs, q2)
/// FoodWeaponScript's own bodies, callable as `base.X()` from its subclasses.
pub mod food {
    use super::*;
    use crate::btb2::assembly_c_sharp::food_weapon_script::{FoodWeaponScript, FoodWeaponScriptVirtual};
    use crate::btb2::assembly_c_sharp::boss_sound::BossSound;

    // protected override void Start()
    pub fn base_start<T: FoodWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
        ws::base_start(this);
        let component = this.weapon_script().base.game_object().get_component::<DraggableObject>();
        if let Some(component) = component {
            component.m().is_draggable = false;
            coroutine::start_coroutine(&this.weapon_script().base, FoodWeaponScript::wait_and_enable_dragging(this.clone(), 0.8, Some(component)));
        }
    }

    // protected override void OnCollisionEnter(Collision collision)
    pub fn base_on_collision_enter<T: FoodWeaponScriptVirtual + ?Sized>(this: &Gc<T>, collision: &Collision) {
        let sqr_magnitude = collision.relative_velocity.length_squared();
        if !(sqr_magnitude >= this.food_weapon_script().velocity_to_explode) {
            return;
        }
        let pos = this.weapon_script().base.game_object().transform.position();
        if collision.game_object.tag == GHConst::tag_body_part() {
            if random::value() > 0.9 {
                WeaponScript::send_boss_damage_1(this, collision, false);
                if !BossScript::is_boss_dead(&boss()) {
                    BossScript::set_boss_expression_with_sound_2(&boss(), BossExpression::Surprised, BossSound::Ah);
                }
            } else {
                WeaponScript::send_boss_damage(this, collision);
            }
            play_sounds(&this.weapon_script().collide_boss_sounds, pos);
            let lvl = WeaponScript::weapon_level_in_int(this) as usize;
            if alive(&this.weapon_script().explosion_ps_on_boss_prefab[lvl]) {
                let mut vector = (pos + collision.transform().position()) / 2.0;
                vector.z = -0.7;
                let w = this.weapon_script();
                let (p, f, t, r, u) = (w.explosion_ps_on_boss_prefab[lvl].clone(), w.explosion_force, w.explosion_torque, w.explosion_radius, w.explosion_upward_mult);
                this.clone().do_explosion_1(p, f, t, r, u, pos);
            }
            let mut random_scale = 1.0f32;
            let mut random_pos = 0.1f32;
            if collision.game_object.name == "head" {
                let mut r = this.food_weapon_script().prefab_remains_on_head.clone();
                this.clone().show_fruit_remains(&mut r, collision.game_object.transform.position(), Some(collision.game_object.clone()), random_scale, random_pos);
            } else {
                random_scale = 0.5;
                random_pos = 0.05;
                let mut r = this.food_weapon_script().prefab_remains_on_body.clone();
                this.clone().show_fruit_remains(&mut r, collision.game_object.transform.position(), Some(collision.game_object.clone()), random_scale, random_pos);
            }
            if this.food_weapon_script().destory_on_hit {
                this.clone().destroy_weapon();
            } else if !this.food_weapon_script().can_explode_multiple_times {
                this.m().food_weapon_script_mut().velocity_to_explode = 100000.0;
            }
        } else {
            play_sounds(&this.weapon_script().collide_wall_sounds, pos);
            let lvl = WeaponScript::weapon_level_in_int(this) as usize;
            if alive(&this.weapon_script().explosion_ps_on_boss_prefab[lvl]) {
                let mut vector2 = (pos + collision.transform().position()) / 2.0;
                vector2.z = -0.7;
                let w = this.weapon_script();
                let (p, f, t, r, u) = (w.explosion_ps_on_boss_prefab[lvl].clone(), w.explosion_force, w.explosion_torque, w.explosion_radius, w.explosion_upward_mult);
                this.clone().do_explosion_1(p, f, t, r, u, pos);
            }
            let other = &this.food_weapon_script().prefab_remains_on_other;
            if other.len() >= 1 {
                let rp = other[random::range_i32(0, other.len() as i32) as usize].clone();
                this.clone().create_remains(Some(collision.game_object.clone()), pos, rp);
            }
        }
        if this.food_weapon_script().destory_on_hit {
            this.clone().destroy_weapon();
        } else if !this.food_weapon_script().can_explode_multiple_times {
            this.m().food_weapon_script_mut().velocity_to_explode = 100000.0;
        }
    }
}

// ================================================================ WeaponScript base bodies (WeaponScript.cs, job q4's file)

pub mod ws {
    use super::*;

    fn go<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>) -> Gc<GameObject> { this.weapon_script().base.game_object() }
    fn the_transform<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>) -> Gc<Transform> {
        this.weapon_script().the_transform.clone().expect("NullReferenceException: theTransform")
    }

    // protected virtual void Awake() { theTransform = base.transform; }
    pub fn base_awake<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
        let t = go(this).transform.clone();
        this.m().weapon_script_mut().the_transform = Some(t);
    }

    // protected virtual void Start()
    pub fn base_start<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
        let w = this.weapon_script().wound_id;
        if (is_in_review() || gm().below_level_to_have_blood()) && (w == WoundID::Cut || w == WoundID::Bruise || w == WoundID::Swollen || w == WoundID::Burn) {
            this.m().weapon_script_mut().wound_id = WoundID::None;
        }
        start_named(&this.weapon_script().base, "AutoDestoryGameObject", WeaponScript::auto_destory_game_object(this.clone()));
        play_sounds(&this.weapon_script().creation_sounds, go(this).transform.position());
        if ps().get_current_stage_id() == StageID::Spaceship {
            this.m().weapon_script_mut().explosion_upward_mult = 0.0;
        }
    }

    // protected virtual void Update() { }
    pub fn base_update<T: WeaponScriptVirtual + ?Sized>(_this: &Gc<T>) {}

    // public virtual void InitWeaponScript(GameObject iTouchedGO, Vector3 iWeaponPosition, WeaponLevel iWeaponLevel)
    pub fn base_init_weapon_script<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>, _i_touched_go: Option<Gc<GameObject>>, i_weapon_position: Vec3, i_weapon_level: WeaponLevel) {
        this.clone().init_weapon_script_1(i_weapon_position, i_weapon_level as i32);
    }

    // public virtual void InitWeaponScript(Vector3 iWeaponPosition, int iWeaponLevel)
    pub fn base_init_weapon_script_1<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_weapon_position: Vec3, i_weapon_level: i32) {
        let mut position = i_weapon_position;
        if this.weapon_script().weapon_in_front_of_boss {
            position.z = -0.54;
        } else {
            position.z = -0.48;
        }
        set_pos(&the_transform(this), position);
        WeaponScript::set_weapon_level_in_int(this, 0);
        if i_weapon_level == 1 {
            WeaponScript::set_weapon_level_in_int(this, 1);
        }
        this.clone().set_alternate_image();
    }

    // public virtual void WeaponAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType) { }
    pub fn base_weapon_action<T: WeaponScriptVirtual + ?Sized>(_this: &Gc<T>, _i_touched_go: Option<Gc<GameObject>>, _i_began_pos: Vec3, _i_ended_pos: Vec3, _i_touch_type: TouchType) {}

    // protected virtual void OnCollisionEnter(Collision iCollision)
    pub fn base_on_collision_enter<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_collision: &Collision) {
        if !this.weapon_script().has_collided {
            let mut game_object: Option<Gc<GameObject>> = None;
            if i_collision.game_object.tag == GHConst::tag_body_part() {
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
            } else if i_collision.game_object.tag == GHConst::tag_wall() || this.weapon_script().do_wall_explosion_on_others {
                game_object = WeaponScript::get_explosion_prefab_on_wall(this);
                play_sounds_v(&this.weapon_script().collide_wall_sounds, i_collision.transform().position(), this.weapon_script().sound_volume);
            } else {
                game_object = WeaponScript::get_explosion_prefab_on_wall(this);
                play_sounds_v(&this.weapon_script().collide_wall_sounds, i_collision.transform().position(), this.weapon_script().sound_volume);
            }
            let w = this.weapon_script();
            let (f, t, r, u) = (w.explosion_force, w.explosion_torque, w.explosion_radius, w.explosion_upward_mult);
            let p = the_transform(this).position();
            this.clone().do_explosion_1(game_object, f, t, r, u, p);
            if this.weapon_script().remain_prefabs.len() > 0 {
                let rp = this.weapon_script().remain_prefabs[0].clone();
                this.clone().create_remains(Some(i_collision.game_object.clone()), i_collision.transform().position(), rp);
            }
        }
        this.m().weapon_script_mut().has_collided = true;
    }

    // protected virtual GameObject CreateRemains(GameObject iCollidedGO, Vector3 iCollidedPos, GameObject iRemainPrefab)
    pub fn base_create_remains<T: WeaponScriptVirtual + ?Sized>(_this: &Gc<T>, i_collided_go: Option<Gc<GameObject>>, i_collided_pos: Vec3, i_remain_prefab: Option<Gc<GameObject>>) -> Option<Gc<GameObject>> {
        let mut game_object: Option<Gc<GameObject>> = None;
        let mut game_object2: Option<Gc<GameObject>> = None;
        let mut vector = i_collided_pos;
        let mut flag = false;
        if !alive(&i_remain_prefab) {
            return None;
        }
        if alive(&i_collided_go) {
            let cgo = i_collided_go.clone().unwrap();
            let component = weapon_script(&cgo);
            let component2 = body_part(&cgo);
            let component3 = get_dyn(&cgo, StageObjectScript::dyn_from_slot);
            if component2.is_some() {
                vector.z = -0.512;
                flag = true;
            } else if component3.as_ref().map_or(false, |c| c.stage_object_script().can_have_remains) {
                flag = true;
            } else if component.as_ref().map_or(false, |c| c.weapon_script().can_have_remains) {
                flag = true;
            }
            if flag && !alive(&game_object2) {
                game_object = ps().instantiate_managed_go(i_remain_prefab.clone(), vector, Quat::IDENTITY);
                game_object2 = Some(cgo);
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
            set_parent(&game_object.clone().unwrap().transform, Some(&game_object2.unwrap().transform));
        }
        game_object
    }

    // public virtual void DoExplosion(Vector3 iPosition)
    pub fn base_do_explosion<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_position: Vec3) {
        let mut game_object: Option<Gc<GameObject>> = None;
        game_object = WeaponScript::get_explosion_prefab_on_wall(this);
        if !alive(&game_object) {
            game_object = this.weapon_script().destroy_ps_prefab.clone();
        }
        if !alive(&game_object) {
            game_object = WeaponScript::get_explosion_prefab_on_boss(this);
        }
        let w = this.weapon_script();
        let (f, t, r, u) = (w.explosion_force, w.explosion_torque, w.explosion_radius, w.explosion_upward_mult);
        this.clone().do_explosion_1(game_object, f, t, r, u, i_position);
    }

    // protected virtual void DoExplosion(GameObject iExplosionPrefab, float iForce, float iTorque, float iRadius, float iUpwardMult, Vector3 iPosition)
    pub fn base_do_explosion_1<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_explosion_prefab: Option<Gc<GameObject>>, i_force: f32, i_torque: f32, i_radius: f32, i_upward_mult: f32, i_position: Vec3) {
        let mut i_explosion_prefab = i_explosion_prefab;
        if (is_in_review() || gm().below_level_to_have_blood()) && alive(&i_explosion_prefab) {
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
        if alive(&i_explosion_prefab) {
            ps().instantiate_managed_go(i_explosion_prefab, i_position2, Quat::IDENTITY);
        }
        play_sounds_v(&this.weapon_script().explosion_sounds, i_position, this.weapon_script().sound_volume);
        WeaponScript::add_force_and_torque(this, i_force, i_torque, i_radius, i_upward_mult, i_position);
    }

    // protected virtual void SendBossDamage(BodyPart iBodyPart) { SendBossDamage(iBodyPart, iCanSetExpression: true); }
    pub fn base_send_boss_damage_4<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_body_part: Option<Gc<dyn BodyPartVirtual>>) {
        this.clone().send_boss_damage_5(i_body_part, true);
    }

    // protected virtual void SendBossDamage(BodyPart iBodyPart, bool iCanSetExpression)
    pub fn base_send_boss_damage_5<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_body_part: Option<Gc<dyn BodyPartVirtual>>, i_can_set_expression: bool) {
        if alive_bp(&i_body_part) && alive_boss(&i_body_part.as_ref().unwrap().body_part().boss_script) {
            let lvl = WeaponScript::weapon_level_in_int(this) as usize;
            let w = this.weapon_script();
            let mut num = w.damage[lvl];
            let ai = w.alternate_image_index;
            if ai > -1 && (ai as usize) < w.alternate_image_critical_multiplier.len() && w.alternate_image_critical_multiplier[ai as usize] > 0.0 {
                num *= w.alternate_image_critical_multiplier[ai as usize];
            }
            let mut i_drop_coins_on_ground = 0.0f32;
            if random::value() < num / 200.0 {
                i_drop_coins_on_ground = random::range_f32(2.0, 10.0);
            }
            let bs = i_body_part.as_ref().unwrap().body_part().boss_script.clone().unwrap();
            let w = this.weapon_script();
            BossScript::attack_boss_2(&bs, num, w.coins_per_hit[lvl], w.wound_id, w.weapon_id, i_body_part.clone(), i_drop_coins_on_ground, i_can_set_expression);
        }
    }

    // protected virtual void SendBossDamage(Collision iCollision, float iCoinMultiplier, float iDamageMultiplier)
    pub fn base_send_boss_damage_6<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_collision: &Collision, i_coin_multiplier: f32, i_damage_multiplier: f32) {
        this.clone().send_boss_damage_7(i_collision, i_coin_multiplier, i_damage_multiplier, true);
    }

    // protected virtual void SendBossDamage(Collision iCollision, float iCoinMultiplier, float iDamageMultiplier, bool iCanSetExpression)
    pub fn base_send_boss_damage_7<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_collision: &Collision, i_coin_multiplier: f32, i_damage_multiplier: f32, _i_can_set_expression: bool) {
        let component = body_part(&i_collision.game_object);
        if component.is_some() && alive_boss(&component.as_ref().unwrap().body_part().boss_script) {
            let lvl = WeaponScript::weapon_level_in_int(this) as usize;
            let w = this.weapon_script();
            let i_damage_amount = w.damage[lvl] * i_damage_multiplier;
            let i_coin_per_hit = w.coins_per_hit[lvl] * i_coin_multiplier;
            let bs = component.as_ref().unwrap().body_part().boss_script.clone().unwrap();
            BossScript::attack_boss_3(&bs, i_damage_amount, i_coin_per_hit, w.wound_id, w.weapon_id, component.clone());
        }
    }

    // protected virtual void FlattenBoss(Collider iCollider, float iTime)
    pub fn base_flatten_boss<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_collider: Option<Gc<Collider>>, i_time: f32) {
        let component = body_part(&i_collider.expect("NullReferenceException: iCollider").game_object());
        if component.is_some() {
            this.clone().send_boss_flatten(component, i_time);
        }
    }

    // protected virtual void FlattenBoss(Collision iCollision, float iTime)
    pub fn base_flatten_boss_1<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_collision: &Collision, i_time: f32) {
        let component = body_part(&i_collision.game_object);
        if component.is_some() {
            this.clone().send_boss_flatten(component, i_time);
        }
    }

    // protected virtual void SendBossFlatten(BodyPart iBodyPart, float iTime) { iBodyPart.bossScript.FlattenBoss(iTime); }
    pub fn base_send_boss_flatten<T: WeaponScriptVirtual + ?Sized>(_this: &Gc<T>, i_body_part: Option<Gc<dyn BodyPartVirtual>>, i_time: f32) {
        let bs = i_body_part.expect("NullReferenceException: iBodyPart").body_part().boss_script.clone().expect("NullReferenceException: bossScript");
        BossScript::flatten_boss(&bs, i_time);
    }

    // protected virtual void SetAlternateImage()
    pub fn base_set_alternate_image<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
        let mut num = random::value();
        let w = this.weapon_script();
        let mut num2 = w.alternate_image_percentage.len() as i32;
        let num3 = 1;
        let lvl = WeaponScript::weapon_level_in_int(this);
        if this.weapon_script().alternate_image_restricted_by_level && lvl < num3 && num2 > lvl {
            num2 = lvl;
        }
        for i in 0..num2 {
            let iu = i as usize;
            let pct = this.weapon_script().alternate_image_percentage[iu];
            if num > pct {
                num -= pct;
                continue;
            }
            let g = go(this);
            let component = sprite(&g);
            let names = this.weapon_script().alternate_image_names.clone();
            if let Some(component) = component {
                if iu < names.len() && names[iu].trim() != "" {
                    let sprite_id_by_name = tk2dBaseSprite::get_sprite_id_by_name(&component, &names[iu]);
                    if sprite_id_by_name > 0 {
                        tk2dBaseSprite::set_sprite_id(&component, sprite_id_by_name);
                        let n = format!("{}_{}", g.name, names[iu]);
                        g.m().name = n;
                        this.m().weapon_script_mut().alternate_image_index = i;
                    }
                }
            }
            break;
        }
    }

    // public virtual void DestroyWeapon()
    pub fn base_destroy_weapon<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
        if !this.weapon_script().is_destroied {
            this.m().weapon_script_mut().is_destroied = true;
            let g = go(this);
            scene::destroy(&g);
            if alive(&this.weapon_script().destroy_ps_prefab) {
                ps().instantiate_managed_go(this.weapon_script().destroy_ps_prefab.clone(), g.transform.position(), Quat::IDENTITY);
            }
        }
    }

    // protected virtual void OnDestroy() { if (destroyWeaponDelegate != null) destroyWeaponDelegate(this); }
    pub fn base_on_destroy<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
        if let Some(d) = this.weapon_script().destroy_weapon_delegate.clone() {
            d(as_dyn_ws(this));
        }
    }
}

// ================================================================ WeaponManager base bodies (WeaponManager.cs, job q4's file)

pub mod wm {
    use super::*;

    fn the_transform<T: WeaponManagerVirtual + ?Sized>(this: &Gc<T>) -> Gc<Transform> {
        this.weapon_manager().the_transform.clone().expect("NullReferenceException: theTransform")
    }

    /// `new BossScript.BossDeathDelegate(bossDeathHandler)` (the call goes through the virtual method).
    pub fn boss_death_handler_delegate<T: WeaponManagerVirtual + ?Sized>(this: &Gc<T>) -> Rc<BossDeathFn> {
        let t = this.clone();
        Rc::new(move |a, b, c, d| t.clone().boss_death_handler(a, b, c, d))
    }
    /// `new WeaponScript.DestroyWeaponDelegate(DestroyWeaponHandler)`.
    pub fn destroy_weapon_handler_delegate<T: WeaponManagerVirtual + ?Sized>(this: &Gc<T>) -> Rc<DestroyWeaponFn> {
        let t = this.clone();
        Rc::new(move |w| t.clone().destroy_weapon_handler(w))
    }

    // protected virtual void Awake()
    pub fn base_awake<T: WeaponManagerVirtual + ?Sized>(this: &Gc<T>) {
        let t = this.weapon_manager().base.game_object().transform.clone();
        this.m().weapon_manager_mut().the_transform = Some(t);
        if !this.weapon_manager().can_auto_fire {
            this.m().weapon_manager_mut().cool_down_initial_auto_fire = 9999.0;
        }
    }

    // protected virtual void Start()
    pub fn base_start<T: WeaponManagerVirtual + ?Sized>(this: &Gc<T>) {
        let d = del_combine(&BossScript::boss_death_delegate(), (this.addr(), "bossDeathHandler"), boss_death_handler_delegate(this), make_boss_death);
        BossScript::set_boss_death_delegate(d);
    }

    // protected virtual void Update()
    pub fn base_update<T: WeaponManagerVirtual + ?Sized>(this: &Gc<T>) {
        let delta_time = time::delta_time();
        let w = this.m().weapon_manager_mut();
        if w.cool_down_timer >= 0.0 {
            w.cool_down_timer -= delta_time;
        }
        if w.initial_auto_fire_timer >= 0.0 {
            w.initial_auto_fire_timer -= delta_time;
        }
        if w.swipe_timer >= 0.0 {
            w.swipe_timer -= delta_time;
        }
    }

    // public virtual void InitWeaponManager(WeaponID iWeaponID)
    pub fn base_init_weapon_manager<T: WeaponManagerVirtual + ?Sized>(this: &Gc<T>, i_weapon_id: WeaponID) {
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
        if let Some(wi) = weapon_info.clone() {
            let t = this.clone();
            let f: Rc<WeaponLevelFn> = Rc::new(move |l| WeaponManager::updated_weapon_level_handler(&t, l));
            let d = del_combine(&wi.updated_weapon_level_delegate, (this.addr(), "UpdatedWeaponLevelHandler"), f, make_weapon_level);
            wi.m().updated_weapon_level_delegate = d;
        }
        let wl = weapon_info.expect("NullReferenceException: weaponInfo").weapon_level();
        this.m().weapon_manager_mut().weapon_level = wl;
        if this.weapon_manager().weapon_level == WeaponLevel::Locked {
            this.m().weapon_manager_mut().weapon_level = WeaponLevel::Unlocked;
        }
        set_pos(&the_transform(this), GHConst::pos_off_screen());
    }

    // public virtual void WeaponManagerAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
    pub fn base_weapon_manager_action<T: WeaponManagerVirtual + ?Sized>(this: &Gc<T>, i_touched_go: Option<Gc<GameObject>>, i_began_pos: Vec3, i_ended_pos: Vec3, i_touch_type: TouchType) {
        let sqr_magnitude = (i_ended_pos - i_began_pos).length_squared();
        if i_touch_type == TouchType::OnBegan {
            let w = this.m().weapon_manager_mut();
            w.initial_auto_fire_timer = w.cool_down_initial_auto_fire;
            w.is_auto_firing = false;
            w.swipe_timer = 1.0;
        } else {
            if this.weapon_manager().cool_down_timer > 0.0 {
                return;
            }
            let mut flag = false;
            match i_touch_type {
                TouchType::OnMoved => {
                    if this.weapon_manager().initial_auto_fire_timer < 0.0 && this.weapon_manager().can_auto_fire {
                        flag = true;
                        this.m().weapon_manager_mut().is_auto_firing = true;
                        let lvl = WeaponManager::get_weapon_level(this) as usize;
                        let cd = this.weapon_manager().cool_down_auto_fire[lvl];
                        this.m().weapon_manager_mut().cool_down_timer = cd;
                    }
                }
                TouchType::OnEnded => {
                    if this.weapon_manager().swipe_timer > 0.0 {
                        if sqr_magnitude > 400.0 {
                            flag = true;
                            let lvl = WeaponManager::get_weapon_level(this) as usize;
                            let cd = this.weapon_manager().cool_down_click[lvl];
                            this.m().weapon_manager_mut().cool_down_timer = cd;
                        } else if this.weapon_manager().cool_down_timer <= 0.0 && !this.weapon_manager().is_auto_firing {
                            flag = true;
                            let lvl = WeaponManager::get_weapon_level(this) as usize;
                            let cd = this.weapon_manager().cool_down_click[lvl];
                            this.m().weapon_manager_mut().cool_down_timer = cd;
                        }
                    }
                }
                _ => {}
            }
            if flag {
                let swipe_timer = this.weapon_manager().swipe_timer;
                let mut num = sqr_magnitude / random::powf(1.0 - swipe_timer, 2.0);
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
                this.clone().create_weapon(i_touched_go, i_began_pos, i_ended_pos, i_launch_force, i_touch_type);
            }
        }
    }

    // protected virtual WeaponScript CreateWeapon(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float iLaunchForce, TouchType iTouchType)
    pub fn base_create_weapon<T: WeaponManagerVirtual + ?Sized>(this: &Gc<T>, i_touched_go: Option<Gc<GameObject>>, i_began_pos: Vec3, i_ended_pos: Vec3, i_launch_force: f32, _i_touch_type: TouchType) -> Option<Gc<dyn WeaponScriptVirtual>> {
        let mut weapon_script: Option<Gc<dyn WeaponScriptVirtual>> = None;
        let num = WeaponManager::get_weapon_level(this) as usize;
        let mut flag = false;
        let w = this.weapon_manager();
        if w.current_weapon_count < w.maximum_count[num] || w.maximum_count[num] < 0 || !w.max_count_prevents_creation {
            flag = true;
        }
        let prefab = this.weapon_manager().weapon_prefab.clone();
        let w = this.weapon_manager();
        if flag && w.maximum_count[num] > 0 && w.current_weapon_count >= w.maximum_count[num] && !w.max_count_prevents_creation
            && weapon_script_of_prefab(&prefab).is_some()
        {
            let dt = weapon_script_of_prefab(&prefab).unwrap().weapon_script().destroy_time;
            WeaponManagerHandler::remove_weapon_go(this.weapon_manager().weapon_id, dt);
        }
        if flag {
            let mut game_object: Option<Gc<GameObject>> = None;
            game_object = if !this.weapon_manager().register_weapon { instantiate(&prefab) } else { WeaponManagerHandler::instantiate_weapon_1(prefab.clone()) };
            if alive(&game_object) {
                weapon_script = super::weapon_script(game_object.as_ref().unwrap());
                let ws2 = weapon_script.clone().expect("NullReferenceException: weaponScript");
                let d = del_combine(&ws2.weapon_script().destroy_weapon_delegate, (this.addr(), "DestroyWeaponHandler"), destroy_weapon_handler_delegate(this), make_destroy_weapon);
                ws2.m().weapon_script_mut().destroy_weapon_delegate = d;
                this.m().weapon_manager_mut().current_weapon_count += 1;
                let wl = this.weapon_manager().weapon_level;
                ws2.clone().init_weapon_script(i_touched_go, i_ended_pos, wl);
                let tap = this.weapon_manager().tap_to_auto_aim;
                this.clone().launch_weapon(Some(ws2), i_ended_pos - i_began_pos, i_launch_force, tap);
            }
        }
        weapon_script
    }

    fn weapon_script_of_prefab(p: &Option<Gc<GameObject>>) -> Option<Gc<dyn WeaponScriptVirtual>> {
        super::weapon_script(p.as_ref().expect("NullReferenceException: weaponPrefab"))
    }

    // protected virtual void LaunchWeapon(WeaponScript iWeaponScript, Vector3 iLaunchVector, float iLaunchForce, bool iTapToAutoAim)
    pub fn base_launch_weapon<T: WeaponManagerVirtual + ?Sized>(this: &Gc<T>, i_weapon_script: Option<Gc<dyn WeaponScriptVirtual>>, i_launch_vector: Vec3, i_launch_force: f32, i_tap_to_auto_aim: bool) {
        let ws = i_weapon_script.expect("NullReferenceException: iWeaponScript");
        let wgo = ws.weapon_script().base.game_object();
        let mut forward = Vec3::ZERO;
        if i_launch_vector.length_squared() > 0.001 {
            forward = i_launch_vector;
        } else if i_tap_to_auto_aim {
            let boss = ps().get_boss();
            if !alive_boss(&boss) {
                return;
            }
            let boss = boss.unwrap();
            let head = boss.boss_script().head.clone().expect("NullReferenceException: head").body_part().base.game_object();
            let body = boss.boss_script().body.clone().expect("NullReferenceException: body").body_part().base.game_object();
            let vector = (head.transform.position() - body.transform.position()) * random::value() + body.transform.position();
            let position = wgo.transform.position();
            forward = vector - position;
        } else if i_launch_vector.length_squared() < 0.001 {
            let num = -0.3f32;
            let num2 = 0.3f32;
            let x = (num - num2) * random::value() + num2;
            forward = Vec3::new(x, 1.0, 0.0);
            let component = wgo.get_component::<DraggableObject>();
            if let Some(component) = component {
                component.m().is_draggable = false;
                coroutine::start_coroutine(&this.weapon_manager().base, WeaponManager::wait_and_enable_dragger(this.clone(), Some(component)));
            }
        }
        rbx(&wgo).add_force(normalized(forward) * i_launch_force, ForceMode::Acceleration);
        let rotation = look_rotation(forward, Vec3::new(0.0, 0.0, -1.0));
        set_rot(&wgo.transform, zero_xy(rotation));
    }

    // public virtual void DeselectWeaponManager()
    pub fn base_deselect_weapon_manager<T: WeaponManagerVirtual + ?Sized>(this: &Gc<T>) {
        stop_named(&this.weapon_manager().base, "DestroyManagerSoon");
        let ie = this.clone().destroy_manager_soon();
        start_ie_named(&this.weapon_manager().base, "DestroyManagerSoon", ie);
    }

    // protected virtual IEnumerator DestroyManagerSoon()
    pub fn base_destroy_manager_soon<T: WeaponManagerVirtual + ?Sized>(this: &Gc<T>) -> uc::IEnumerator {
        let this = this.clone();
        uc::IEnumerator::new(async move {
            coroutine::wait_seconds(this.weapon_manager().default_weapon_manager_destroy_time).await;
            if this.weapon_manager().base.game_object.upgrade().map_or(false, |g| !g.destroyed) {
                this.clone().check_and_destroy_weapon_manager();
            }
        })
    }

    // protected virtual void CheckAndDestroyWeaponManager()
    pub fn base_check_and_destroy_weapon_manager<T: WeaponManagerVirtual + ?Sized>(this: &Gc<T>) {
        if this.weapon_manager().current_weapon_count > 0 || ps().get_current_weapon_id() == this.weapon_manager().weapon_id {
            return;
        }
        // try { if (this != null && base.gameObject != null) Object.Destroy(base.gameObject); } catch { LogWarning }
        if !this.weapon_manager().base.is_destroyed() {
            if let Some(g) = this.weapon_manager().base.game_object.upgrade() {
                if !g.destroyed { scene::destroy(&g); }
            }
        }
    }

    // public virtual void ReselectWeaponManager()
    pub fn base_reselect_weapon_manager<T: WeaponManagerVirtual + ?Sized>(this: &Gc<T>) {
        print(&format!("Reselected : {:?}", this.weapon_manager().weapon_id));
    }

    // protected virtual void DestroyWeaponHandler(WeaponScript iWeaponScript)
    pub fn base_destroy_weapon_handler<T: WeaponManagerVirtual + ?Sized>(this: &Gc<T>, i_weapon_script: Option<Gc<dyn WeaponScriptVirtual>>) {
        let ws = i_weapon_script.expect("NullReferenceException: iWeaponScript");
        let d = del_remove(&ws.weapon_script().destroy_weapon_delegate, (this.addr(), "DestroyWeaponHandler"), make_destroy_weapon);
        ws.m().weapon_script_mut().destroy_weapon_delegate = d;
        this.m().weapon_manager_mut().current_weapon_count -= 1;
        this.clone().check_and_destroy_weapon_manager();
    }

    // protected virtual void bossDeathHandler(bool iIsDramaticKill, BossID iBossID, WeaponID iWeaponID, BodyPart iBodyPart)
    pub fn base_boss_death_handler<T: WeaponManagerVirtual + ?Sized>(this: &Gc<T>, _i_is_dramatic_kill: bool, _i_boss_id: BossID, i_weapon_id: WeaponID, i_body_part: Option<Gc<dyn BodyPartVirtual>>) {
        if i_weapon_id == this.weapon_manager().weapon_id && GameModel::is_rated_r() {
            let sever = this.weapon_manager().sever_limbs_on_kill;
            let chance = this.weapon_manager().sever_chance;
            if sever == WeaponManager_Sever::contactedLimbOnly && random::value() < chance {
                let g = i_body_part.expect("NullReferenceException: iBodyPart").body_part().base.game_object();
                BossScript::sever_boss_limb_3(&boss(), Some(g), true);
            } else if sever == WeaponManager_Sever::allLimbs && random::value() < chance {
                let b = boss();
                BossScript::sever_boss_limb_1(&b, BodyPartType::Head, true);
                BossScript::sever_boss_limb_1(&b, BodyPartType::LeftFoot, true);
                BossScript::sever_boss_limb_1(&b, BodyPartType::RightFoot, true);
                BossScript::sever_boss_limb_1(&b, BodyPartType::LeftHand, true);
                BossScript::sever_boss_limb_1(&b, BodyPartType::RightHand, true);
            }
        }
    }

    // protected virtual void OnDestroy()
    pub fn base_on_destroy<T: WeaponManagerVirtual + ?Sized>(this: &Gc<T>) {
        let d = del_remove(&BossScript::boss_death_delegate(), (this.addr(), "bossDeathHandler"), make_boss_death);
        BossScript::set_boss_death_delegate(d);
    }
}

// ================================================================ SlashWeaponScript / SlashWeaponManager bodies
/// Line-by-line copies of the SlashWeaponScript and SlashWeaponManager bodies (files owned by another job)
/// so the q2 subclasses can call `base.X()`.
pub mod slash {
    use super::*;
    use crate::btb2::assembly_c_sharp::slash_weapon_script::{SlashWeaponScript, SlashWeaponScriptVirtual};
    use crate::btb2::assembly_c_sharp::slash_weapon_manager::SlashWeaponManagerVirtual;

    // protected IEnumerator CheckSlashingVelocity()
    pub async fn check_slashing_velocity<T: SlashWeaponScriptVirtual + ?Sized>(this: Gc<T>) {
        loop {
            let p = this.weapon_script().base.game_object().transform.position();
            let s = this.m().slash_weapon_script_mut();
            s.current_velocity_square = (p - s.last_delta_position).length_squared();
            if s.current_velocity_square >= s.minimum_slashing_velocity_square {
                s.is_slashing = true;
            } else {
                s.is_slashing = false;
            }
            s.last_delta_position = this.weapon_script().base.game_object().transform.position();
            let d = this.slash_weapon_script().velocity_delta;
            coroutine::wait_seconds(d).await;
        }
    }

    // protected virtual void OnTriggerEnter(Collider icollider)
    pub fn base_on_trigger_enter<T: SlashWeaponScriptVirtual + ?Sized>(this: &Gc<T>, icollider: Option<Gc<Collider>>) {
        let icollider = icollider.expect("NullReferenceException: icollider");
        if this.slash_weapon_script().is_slashing && this.slash_weapon_script().explosion_cool_down_timer <= 0.0 {
            let game_object = icollider.game_object();
            this.m().slash_weapon_script_mut().explosion_cool_down_timer = this.slash_weapon_script().explosion_cool_down;
            if game_object.tag == "BodyPart" || !this.slash_weapon_script().can_only_slash_boss {
                let w = this.weapon_script();
                let mut velocity = icollider.attached_rigidbody().expect("NullReferenceException: rigidbody").velocity;
                if velocity.y <= w.explosion_force {
                    velocity.y = w.explosion_force;
                } else {
                    velocity.y += w.explosion_force;
                }
                if !rbx(&game_object).is_kinematic {
                    rbx(&game_object).m().velocity = velocity;
                }
                let lvl = WeaponScript::weapon_level_in_int(this) as usize;
                if alive(&w.explosion_ps_on_boss_prefab[lvl]) {
                    let (p, f, t, r, u) = (w.explosion_ps_on_boss_prefab[lvl].clone(), w.explosion_force, w.explosion_torque, w.explosion_radius, w.explosion_upward_mult);
                    this.clone().do_explosion_1(p, f, t, r, u, icollider.game_object().transform.position());
                }
                if game_object.tag == "BodyPart" {
                    play_sounds(&this.weapon_script().collide_boss_sounds, this.weapon_script().base.game_object().transform.position());
                    this.clone().send_boss_damage_4(body_part(&game_object));
                    if game_object.name == "body" {
                        if !rbx(&game_object).is_kinematic {
                            rbx(&game_object).m().velocity = velocity * 2.0;
                        }
                    } else {
                        let game_object2 = body_go(&boss());
                        if !rbx(&game_object2).is_kinematic {
                            rbx(&game_object2).m().velocity = velocity;
                        }
                    }
                }
            }
        }
        icollider.set_enabled(false);
        icollider.set_enabled(true);
    }

    // public virtual void DoSlash(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos)
    pub fn base_do_slash<T: SlashWeaponScriptVirtual + ?Sized>(this: &Gc<T>, _i_touched_go: Option<Gc<GameObject>>, _i_began_pos: Vec3, i_ended_pos: Vec3) {
        let s = this.slash_weapon_script();
        if s.is_slashing {
            if let Some(p) = s.slashing_ps.clone().filter(|p| !p.base.is_destroyed()) {
                ps_set_enable_emission(&p, true);
            }
        } else if let Some(p) = s.slashing_ps.clone().filter(|p| !p.base.is_destroyed()) {
            ps_set_enable_emission(&p, false);
        }
        let mut to = i_ended_pos;
        to.x += s.drag_offset.x;
        to.y += s.drag_offset.y;
        to.z = if !this.weapon_script().weapon_in_front_of_boss { -0.48 } else { -0.54 };
        let t = this.weapon_script().base.game_object().transform.clone();
        set_pos(&t, t.position().lerp(to, 0.5));
    }

    // protected override void Awake()
    pub fn base_awake<T: SlashWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
        ws::base_awake(this);
    }

    // protected override void Start()
    pub fn base_start<T: SlashWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
        ws::base_start(this);
        this.m().slash_weapon_script_mut().bs = ps().get_boss();
        if alive(&this.slash_weapon_script().slashing_effect) {
            let e = instantiate(&this.slash_weapon_script().slashing_effect);
            this.m().slash_weapon_script_mut().slashing_effect_go = e;
            if alive(&this.slash_weapon_script().slashing_effect_go) {
                let go = this.weapon_script().base.game_object();
                let eg = gox(&this.slash_weapon_script().slashing_effect_go);
                let center = match sphere_collider(&go) { Some(c) => sphere_center(&c), None => Vec3::ZERO };
                set_pos(&eg.transform, go.transform.position() + center);
                set_parent(&eg.transform, Some(&go.transform));
                this.m().slash_weapon_script_mut().slashing_ps = eg.get_component::<crate::engine::particles::ParticleSystem>();
            }
        }
        coroutine::start_coroutine(&this.weapon_script().base, check_slashing_velocity(this.clone()));
    }

    // protected override void Update()
    pub fn base_update<T: SlashWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
        if this.slash_weapon_script().explosion_cool_down_timer >= 0.0 {
            this.m().slash_weapon_script_mut().explosion_cool_down_timer -= time::delta_time();
        }
    }

    // SlashWeaponManager: protected override void Start()
    pub fn mgr_base_start<T: SlashWeaponManagerVirtual + ?Sized>(this: &Gc<T>) {
        wm::base_start(this);
    }

    // SlashWeaponManager: protected override void Update()
    pub fn mgr_base_update<T: SlashWeaponManagerVirtual + ?Sized>(this: &Gc<T>) {
        wm::base_update(this);
    }

    // SlashWeaponManager: protected override WeaponScript CreateWeapon(...)
    pub fn mgr_base_create_weapon<T: SlashWeaponManagerVirtual + ?Sized>(this: &Gc<T>, _i_touched_go: Option<Gc<GameObject>>, _i_began_pos: Vec3, _i_ended_pos: Vec3, _i_launch_force: f32, _i_touch_type: TouchType) -> Option<Gc<dyn WeaponScriptVirtual>> {
        let mut weapon_script: Option<Gc<dyn WeaponScriptVirtual>> = None;
        let i_weapon_level = WeaponManager::get_weapon_level(this);
        let game_object = WeaponManagerHandler::instantiate_weapon_1(this.weapon_manager().weapon_prefab.clone());
        if alive(&game_object) {
            weapon_script = weapon_script_of(game_object.as_ref().unwrap());
        }
        if alive_ws(&weapon_script) {
            weapon_script.clone().unwrap().init_weapon_script_1(GHConst::pos_off_screen(), i_weapon_level);
        }
        weapon_script
    }

    /// `x as SlashWeaponScript` on a WeaponScript reference (the slot of that component as a
    /// `Gc<dyn SlashWeaponScriptVirtual>`).
    pub fn as_slash(w: &Option<Gc<dyn WeaponScriptVirtual>>) -> Option<Gc<dyn SlashWeaponScriptVirtual>> {
        let w = w.as_ref()?;
        let go = w.weapon_script().base.game_object.upgrade()?;
        let a = w.addr();
        go.comps.iter().find(|s| s.c.addr() == a).and_then(|s| SlashWeaponScript::dyn_from_slot(s))
    }

    // SlashWeaponManager: public override void WeaponManagerAction(...)
    pub fn mgr_base_weapon_manager_action<T: SlashWeaponManagerVirtual + ?Sized>(this: &Gc<T>, i_touched_go: Option<Gc<GameObject>>, i_began_pos: Vec3, i_ended_pos: Vec3, i_touch_type: TouchType) {
        let alive_s = |s: &Option<Gc<dyn SlashWeaponScriptVirtual>>| s.as_ref().map_or(false, |s| !s.weapon_script().base.is_destroyed());
        match i_touch_type {
            TouchType::OnBegan => {
                if !alive_s(&this.slash_weapon_manager().slash_weapon_script) {
                    let lf = this.weapon_manager().launch_force;
                    let w = this.clone().create_weapon(i_touched_go, i_began_pos, i_ended_pos, lf, i_touch_type);
                    this.m().slash_weapon_manager_mut().slash_weapon_script = as_slash(&w);
                } else if alive_s(&this.slash_weapon_manager().slash_weapon_script) {
                    let s = this.slash_weapon_manager().slash_weapon_script.clone().unwrap();
                    play_sounds(&s.weapon_script().creation_sounds, i_ended_pos);
                    set_pos(&s.weapon_script().base.game_object().transform, i_ended_pos);
                }
            }
            TouchType::OnMoved => {
                if alive_s(&this.slash_weapon_manager().slash_weapon_script) {
                    let s = this.slash_weapon_manager().slash_weapon_script.clone().unwrap();
                    s.do_slash(i_touched_go, i_began_pos, i_ended_pos);
                }
            }
            TouchType::OnEnded => {
                if alive_s(&this.slash_weapon_manager().slash_weapon_script) {
                    let s = this.slash_weapon_manager().slash_weapon_script.clone().unwrap();
                    set_pos(&s.weapon_script().base.game_object().transform, GHConst::pos_off_screen());
                }
            }
            _ => {}
        }
    }
}

/// `GetComponent<BoxCollider>().size` (NullReferenceException when there is no BoxCollider).
pub fn box_size(go: &Gc<GameObject>) -> Vec3 {
    for c in go.get_components::<Collider>() {
        if let physics::ColliderShape::Box { size, .. } = c.shape { return size; }
    }
    panic!("NullReferenceException: BoxCollider")
}
/// The boss's root transform (`bossScript.transform`).
pub fn boss_t(b: &Gc<dyn BossScriptVirtual>) -> Gc<Transform> { b.boss_script().base.game_object().transform.clone() }
/// `GetComponent<SphereCollider>()`: the first Collider with a sphere shape.
pub fn sphere_collider(go: &Gc<GameObject>) -> Option<Gc<Collider>> {
    go.get_components::<Collider>().into_iter().find(|c| matches!(c.shape, physics::ColliderShape::Sphere { .. }))
}
/// `sphereCollider.radius = r`.
pub fn set_sphere_radius(c: &Gc<Collider>, r: f32) {
    let s = c.m();
    if let physics::ColliderShape::Sphere { radius, .. } = &mut s.shape { *radius = r; }
    s.shape_changed();
}
/// `sphereCollider.center`.
pub fn sphere_center(c: &Gc<Collider>) -> Vec3 {
    match c.shape { physics::ColliderShape::Sphere { center, .. } => center, _ => Vec3::ZERO }
}
/// `go.GetComponent<WeaponScript>()` (alias usable inside modules that shadow `weapon_script`).
pub fn weapon_script_of(go: &Gc<GameObject>) -> Option<Gc<dyn WeaponScriptVirtual>> { weapon_script(go) }

// ================================================================ ArrowWeaponScript / ArrowMultiColouredWeaponScript bodies
/// Line-by-line copies of the ArrowWeaponScript and ArrowMultiColouredWeaponScript bodies (files owned by
/// another job) so the q2 subclasses can call `base.X()`.
pub mod arrow {
    use super::*;
    use crate::btb2::assembly_c_sharp::arrow_weapon_script::{ArrowWeaponScript, ArrowWeaponScriptVirtual};
    use crate::btb2::assembly_c_sharp::arrow_multi_coloured_weapon_script::ArrowMultiColouredWeaponScriptVirtual;

    // protected IEnumerator StartCanCollideTimer()
    pub async fn start_can_collide_timer<T: ArrowWeaponScriptVirtual + ?Sized>(this: Gc<T>) {
        coroutine::wait_seconds(0.02).await;
        this.m().arrow_weapon_script_mut().can_collide_wall = true;
    }

    // protected override void Start()
    pub fn base_start<T: ArrowWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
        ws::base_start(this);
        coroutine::start_coroutine(&this.weapon_script().base, start_can_collide_timer(this.clone()));
        this.m().arrow_weapon_script_mut().boss = ps().get_boss();
        let r = this.weapon_script().the_transform.clone().expect("NullReferenceException: theTransform").rotation();
        this.m().arrow_weapon_script_mut().initial_rotation = r;
    }

    // protected override void Update()
    pub fn base_update<T: ArrowWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
        let a: &ArrowWeaponScript = this.arrow_weapon_script();
        if !alive_boss(&a.boss) {
            ps().get_boss();
        }
        let go = this.weapon_script().base.game_object();
        if !(!alive_boss(&a.boss)) && a.homing_enabled && rb(&go).is_some() {
            let r = rbx(&go);
            let num = a.homing_force * time::delta_time() * r.mass;
            let boss = a.boss.clone().unwrap();
            r.add_force(normalized(body_go(&boss).transform.position() - go.transform.position()) * num, ForceMode::Force);
            if !v3_eq(r.velocity, Vec3::ZERO) {
                let to = zero_xy(look_rotation(r.velocity, Vec3::new(0.0, 0.0, -1.0)));
                let q = umath3::quat_slerp(go.transform.rotation(), to, time::delta_time() * a.homing_rotate_speed);
                set_rot(&go.transform, q);
            }
            if r.velocity.length() > a.homing_maximum_speed {
                r.m().velocity = normalized(r.velocity) * a.homing_maximum_speed;
            }
        }
    }

    // protected override void OnCollisionEnter(Collision iCollision)
    pub fn base_on_collision_enter<T: ArrowWeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_collision: &Collision) {
        let transform = i_collision.transform();
        ws::base_on_collision_enter(this, i_collision);
        if GameModel::is_rated_r() && !BossScript::is_boss_dead(&boss()) && this.arrow_weapon_script().bullet_holes && random::value() < this.arrow_weapon_script().bullet_chance {
            BossScript::add_bullet_hole(&boss(), Some(i_collision.game_object.clone()));
        }
        arrow_attach_tail(this, i_collision, &transform, true);
        if this.arrow_weapon_script().destroy_after_explosion {
            this.clone().destroy_weapon();
        }
    }

    /// The part of ArrowWeaponScript.OnCollisionEnter after the bullet-hole block (shared by the subclasses
    /// that repeat it). `reset_rotation_only_if_not_homing`: ArrowWeaponScript checks `!homingEnabled`
    /// before resetting the rotation; DartWeaponScript always resets it.
    pub fn arrow_attach_tail<T: ArrowWeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_collision: &Collision, transform: &Gc<Transform>, reset_rotation_only_if_not_homing: bool) {
        let tag = i_collision.game_object.tag.clone();
        if tag == GHConst::tag_body_part() {
            let a = this.m().arrow_weapon_script_mut();
            if !a.has_attached && a.will_attach_to_boss {
                a.has_attached = true;
                a.has_stabbed_boss = true;
            }
            if !ps().is_back_wall(transform.position()) {
            }
        } else if tag == GHConst::tag_wall() || this.weapon_script().do_wall_explosion_on_others {
            let a = this.m().arrow_weapon_script_mut();
            if !a.has_attached && a.will_attach_to_wall && a.can_collide_wall {
                a.has_attached = true;
            }
        } else {
            let a = this.m().arrow_weapon_script_mut();
            if !a.has_attached && a.will_attach_to_wall && a.can_collide_wall {
                a.has_attached = true;
            }
        }
        if this.arrow_weapon_script().has_attached {
            let go = this.weapon_script().base.game_object();
            destroy_opt(rb(&go));
            let the_transform = this.weapon_script().the_transform.clone().expect("NullReferenceException: theTransform");
            set_parent(&the_transform, Some(transform));
            let mut local_position = the_transform.local_position;
            if this.weapon_script().weapon_in_front_of_boss {
                local_position.z = -0.03;
            } else {
                local_position.z = 0.03;
            }
            the_transform.m().local_position = local_position;
            if !reset_rotation_only_if_not_homing || !this.arrow_weapon_script().homing_enabled {
                set_rot(&the_transform, this.arrow_weapon_script().initial_rotation);
            }
            if this.arrow_weapon_script().destroy_collider_after_stabbed {
                colx(&go).set_enabled(false);
            }
        }
    }

    // ArrowMultiColouredWeaponScript: protected override void Start()
    pub fn multi_base_start<T: ArrowMultiColouredWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
        base_start(this);
        let m = this.arrow_multi_coloured_weapon_script();
        if !(!alive(&m.base_sprite)) && m.base_sprite.as_ref().and_then(|g| sprite(g)).is_some() {
            let len = m.colours.len() as i32;
            let max = if !m.colours_restrict_by_level || WeaponScript::weapon_level_in_int(this) != 0 { len } else { (len as f32 * m.colour_restrict_percentage) as i32 };
            let num = random::range_i32(0, max);
            let c = m.colours[num as usize];
            this.m().arrow_multi_coloured_weapon_script_mut().my_color = c;
            let s = sprite(this.arrow_multi_coloured_weapon_script().base_sprite.as_ref().unwrap()).unwrap();
            tk2dBaseSprite::set_color(&s, c);
        }
    }
}
