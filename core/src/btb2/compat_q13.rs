//! Helpers for job q13 (BTB2 misc: stage objects, chest game, panels, weapons with small bodies): small
//! Unity-API shims the q13 ports share, plus line-by-line copies of the virtual base-class bodies of
//! StageObjectScript, StageScript, InsertCoinScript, WeaponScript and GrenadeWeaponScript (files owned by other
//! jobs) so the subclasses here can call `base.X()` (Rust trait default bodies cannot be called once
//! overridden). Each `sos_*` / `ss_*` / `ics_*` / `ws_*` / `gws_*` function is the C# body of that virtual
//! method; the owning files' trait defaults can call these same functions after the merge.

use crate::btb2::unity_compat as uc;
use crate::btb2::assembly_c_sharp::boss_script::BossScriptVirtual;
use crate::btb2::assembly_c_sharp::body_part::{BodyPart, BodyPartVirtual};
use crate::btb2::assembly_c_sharp::boss_id::BossID;
use crate::btb2::assembly_c_sharp::language::Language;
use crate::btb2::assembly_c_sharp::stage_id::StageID;
use crate::btb2::assembly_c_sharp::weapon_id::WeaponID;
use crate::btb2::assembly_c_sharp::weapon_script::{WeaponScript, WeaponScriptVirtual};
use crate::btb2::assembly_c_sharp::wound_id::WoundID;
use crate::btb2::assembly_c_sharp::boss_expression::BossExpression;
use crate::btb2::assembly_c_sharp::boss_sound::BossSound;
use crate::btb2::assembly_c_sharp::boss_script::BossScript;
use crate::btb2::assembly_c_sharp::gh_const::GHConst;
use crate::engine::physics::Collision;
use crate::engine::random;
use crate::btb2::assembly_c_sharp::game_model::GameModel;
use crate::btb2::assembly_c_sharp::gh_tool::GHTool;
use crate::btb2::assembly_c_sharp::insert_coin_script::InsertCoinScriptVirtual;
use crate::btb2::assembly_c_sharp::objective_id::ObjectiveID;
use crate::btb2::assembly_c_sharp::objective_state::ObjectiveState;
use crate::btb2::assembly_c_sharp::play_scene::PlayScene;
use crate::btb2::assembly_c_sharp::sound::Sound;
use crate::btb2::assembly_c_sharp::stage_object_script::{StageObjectScript, StageObjectScriptVirtual};
use crate::btb2::assembly_c_sharp::stage_script::{StageScript, StageScriptVirtual};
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
/// Unity `rigidbody != null`.
pub fn alive_rb(c: &Option<Gc<Rigidbody>>) -> bool {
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

/// Unity 4 `gameObject.active` (get): true when active in the hierarchy.
pub fn go_active(go: &Gc<GameObject>) -> bool { go.active_in_hierarchy() }
/// Unity 4 `gameObject.active = v` / `SetActive(v)`: sets the object only (activeSelf).
pub fn set_go_active(go: &Gc<GameObject>, v: bool) { scene::set_active(go, v); }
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
/// `sprite.gameObject` of a tk2dSprite reference.
pub fn sprite_go(s: &Gc<dyn tk2dSpriteVirtual>) -> Gc<GameObject> { s.tk2d_base_sprite().base.game_object() }
/// `sprite.gameObject` of a tk2dBaseSprite reference.
pub fn base_sprite_go(s: &Gc<dyn tk2dBaseSpriteVirtual>) -> Gc<GameObject> { s.tk2d_base_sprite().base.game_object() }
/// Unity `sprite != null` for a tk2dSprite reference.
pub fn alive_sprite(s: &Option<Gc<dyn tk2dSpriteVirtual>>) -> bool {
    match s { Some(s) => !s.tk2d_base_sprite().base.is_destroyed(), None => false }
}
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
/// `Quaternion.Euler(v)` (also `q.eulerAngles = v`).
pub fn euler_v(v: Vec3) -> Quat { umath3::euler(v) }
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

/// `obj.name` of a `UnityEngine.Object` reference.
/// ENGINE-GAP: `uc::UnityEngine_Object` is an opaque stub (no name, no link to the asset it stands for). Until the
/// engine job gives it a name, this returns "" (C# would return the asset's name; only AssetBundleEntry.Add reads
/// it, an editor/bundle-building path that the shipped 2.8.0 never runs, see NOTES.md "Stage asset streaming").
pub fn object_name(obj: &Option<Gc<uc::UnityEngine_Object>>) -> String {
    let _ = nn(obj, "obj");
    String::new()
}
/// Unity's implicit `bool` on a `UnityEngine.Object` (`!obj` = null or destroyed). The opaque stub cannot be
/// destroyed, so this is the null test.
pub fn object_truthy(obj: &Option<Gc<uc::UnityEngine_Object>>) -> bool { obj.is_some() }
/// `go.particleEmitter` (Unity 4 legacy emitter, None = null). The btb2 `uc::ParticleEmitter` is still an opaque
/// stub in this copy, so the engine's legacy emitter (engine/legacy_particles.rs) on that GameObject is used.
pub fn legacy_emitter(go: &Gc<GameObject>) -> Option<Gc<crate::engine::legacy_particles::ParticleEmitter>> {
    go.get_component::<crate::engine::legacy_particles::ParticleEmitter>()
}
/// `iTween.MoveTo(go, iTween.Hash("path", path, "time", time))` with iTween's defaults (easeOutExpo, delay 0,
/// movetopath true, world space).
/// ENGINE-GAP: `uc::Hashtable` is an opaque stub, so `iTween.Hash(...)` / `iTween.MoveTo(go, Hashtable)` cannot
/// carry a path. This runs iTween 2.0's path tween itself: GenerateMoveToPathTargets (control points, closed-loop
/// case, plot-to-start when the object is not on path[0]), CRSpline.Interp, easeOutExpo, and the
/// TweenUpdate/UpdatePercentage/TweenComplete order (apply, then advance; the first apply is the frame after the
/// call). A new path move on the same owner replaces the running one, as iTween's ConflictCheck disposes an older
/// "move" tween with different arguments. The coroutine belongs to `owner` (a component on the moved object).
pub fn itween_move_path(owner: &scene::Base, go: &Gc<GameObject>, path: &[Vec3], time: f32) {
    fn ease_out_expo(value: f32) -> f32 { 1.0 * (-(2.0f32).powf(-10.0 * value / 1.0) + 1.0) + 0.0 }
    itween_move_path_eased(owner, go, path, time, ease_out_expo);
}

/// iTween 2.0 `linear` ease as called by the path tween: `Mathf.Lerp(0, 1, value)`.
pub fn itween_ease_linear(value: f32) -> f32 { value.clamp(0.0, 1.0) }

/// `itween_move_path` with an explicit "easetype" (the path tween calls `ease(0, 1, percentage)`).
pub fn itween_move_path_eased(owner: &scene::Base, go: &Gc<GameObject>, path: &[Vec3], time: f32, ease: fn(f32) -> f32) {
    let pos = go.transform.position();
    let plot = !v3_eq(pos, path[0]);
    let offset = if plot { 3 } else { 2 };
    let mut v = vec![Vec3::ZERO; path.len() + offset];
    if plot {
        v[1] = pos;
        v[2..2 + path.len()].copy_from_slice(path);
    } else {
        v[1..1 + path.len()].copy_from_slice(path);
    }
    let n = v.len();
    v[0] = v[1] + (v[1] - v[2]);
    v[n - 1] = v[n - 2] + (v[n - 2] - v[n - 3]);
    if v3_eq(v[1], v[n - 2]) {
        let mut tmp = v.clone();
        tmp[0] = tmp[n - 3];
        tmp[n - 1] = tmp[2];
        v = tmp;
    }
    fn interp(pts: &[Vec3], t: f32) -> Vec3 {
        let num_sections = pts.len() as i32 - 3;
        let curr_pt = ((t * num_sections as f32).floor() as i32).min(num_sections - 1) as usize;
        let u = t * num_sections as f32 - curr_pt as f32;
        let (a, b, c, d) = (pts[curr_pt], pts[curr_pt + 1], pts[curr_pt + 2], pts[curr_pt + 3]);
        0.5 * ((-a + 3.0 * b - 3.0 * c + d) * (u * u * u) + (2.0 * a - 5.0 * b + 4.0 * c - d) * (u * u) + (-a + c) * u + 2.0 * b)
    }
    let go = go.clone();
    coroutine::stop_coroutine_named(owner, "iTween.MoveTo.path");
    coroutine::start_coroutine_named(owner, "iTween.MoveTo.path", async move {
        let mut running_time = 0.0f32;
        let mut percentage = 0.0f32;
        loop {
            coroutine::next_frame().await;
            if percentage < 1.0 {
                set_pos(&go.transform, interp(&v, ease(percentage).clamp(0.0, 1.0)));
                running_time += time::delta_time();
                percentage = running_time / time;
            } else {
                set_pos(&go.transform, interp(&v, ease(1.0).clamp(0.0, 1.0)));
                break;
            }
        }
    });
}

/// `hashtable.ContainsKey(key)` / `hashtable.Contains(key)`.
/// ENGINE-GAP: `uc::Hashtable` is an opaque stub (no storage). The only Hashtables q13 reads are BundleHandler's
/// stage maps, which BTB2 2.8.0 never fills (InitStageBundleMaps() is empty, NOTES.md "Stage asset streaming"), so
/// an empty table is the exact behaviour: no key is ever present.
pub fn ht_contains_key<K: std::fmt::Debug>(_ht: &Option<Gc<uc::Hashtable>>, _key: K) -> bool { false }
/// `hashtable[key] == null` (missing keys read as null). ENGINE-GAP: see `ht_contains_key` (always empty).
pub fn ht_is_null<K: std::fmt::Debug>(_ht: &Option<Gc<uc::Hashtable>>, _key: K) -> bool { true }
/// `hashtable[key] = value`. ENGINE-GAP: see `ht_contains_key`; only reached from bundle paths that need a
/// non-empty stage map first, so it never runs in 2.8.0. Logs if it ever does.
pub fn ht_set<K: std::fmt::Debug>(_ht: &Option<Gc<uc::Hashtable>>, key: K, what: &str) {
    crate::warn!("ENGINE-GAP: Hashtable[{key:?}] = {what} not stored (opaque uc::Hashtable)");
}
/// `Caching.ready`. ENGINE-GAP: no Unity asset-bundle cache on PC/Wii U; the (empty) cache is always ready.
pub fn caching_ready() -> bool { true }

/// `particleSystem.enableEmission = v`.
pub fn ps_set_enable_emission(p: &Gc<crate::engine::particles::ParticleSystem>, v: bool) { p.m().emission.enabled = v; }

/// `go.renderer` as a component slot (MeshRenderer, SkinnedMeshRenderer, particle renderers, LineRenderer).
pub fn renderer_slot(go: &Gc<GameObject>) -> Option<CompSlot> {
    use crate::engine::render::MeshRenderer;
    use crate::engine::skinning::SkinnedMeshRenderer;
    use crate::engine::particles::ParticleSystemRenderer;
    use crate::engine::lines::LineRenderer;
    use crate::engine::legacy_particles::ParticleRenderer;
    go.comps.iter().filter(|s| !s.c.base().is_destroyed()).find(|s| {
        Gc::<MeshRenderer>::from_any(&s.any).is_some()
            || Gc::<SkinnedMeshRenderer>::from_any(&s.any).is_some()
            || Gc::<ParticleSystemRenderer>::from_any(&s.any).is_some()
            || Gc::<LineRenderer>::from_any(&s.any).is_some()
            || Gc::<ParticleRenderer>::from_any(&s.any).is_some()
    }).cloned()
}
/// `go.renderer.enabled = v`. PORT: a missing renderer throws MissingComponentException in Unity (the handler
/// stops); here it logs and goes on.
pub fn set_renderer_enabled(go: &Gc<GameObject>, v: bool) {
    match renderer_slot(go) {
        Some(s) => scene::set_enabled(&s.c, v),
        None => crate::warn!("MissingComponentException: {} has no renderer", go.name),
    }
}
/// `go.renderer.enabled`.
pub fn renderer_enabled(go: &Gc<GameObject>) -> bool {
    renderer_slot(go).map_or(false, |s| s.c.base().enabled)
}
/// `particleSystem.Emit(n)`.
pub fn ps_emit(p: &Option<Gc<crate::engine::particles::ParticleSystem>>, n: i32) {
    nn(p, "particleSystem").emit(n.max(0) as usize);
}

/// `particleSystem.emissionRate` (Unity 4: a constant rate).
pub fn ps_emission_rate(p: &Gc<crate::engine::particles::ParticleSystem>) -> f32 { p.emission.rate_over_time.scalar }
/// `particleSystem.emissionRate = v`.
pub fn ps_set_emission_rate(p: &Gc<crate::engine::particles::ParticleSystem>, v: f32) {
    p.m().emission.rate_over_time = crate::engine::curves::MinMaxCurve::constant(v);
}
/// `GetComponent<AutoShakeScript>().shakeFlag = v`.
pub fn set_shake_flag(go: &Gc<GameObject>, v: bool) {
    use crate::btb2::assembly_c_sharp::auto_shake_script::AutoShakeScript;
    nn(&go.get_component::<AutoShakeScript>(), "GetComponent<AutoShakeScript>()").m().shake_flag = v;
}

/// `TimeSpan.FromHours(h)` (Mono 2.x: rounded to whole milliseconds, Math.Round = ties to even).
pub fn timespan_from_hours(h: f64) -> uc::TimeSpan {
    let ms = (h * 3_600_000.0).round_ties_even() as i64;
    uc::TimeSpan { ticks: ms * 10_000 }
}
/// `DateTime - DateTime`.
pub fn datetime_sub(a: uc::DateTime, b: uc::DateTime) -> uc::TimeSpan { uc::TimeSpan { ticks: a.ticks - b.ticks } }
/// `TimeSpan + TimeSpan`.
pub fn timespan_add(a: uc::TimeSpan, b: uc::TimeSpan) -> uc::TimeSpan { uc::TimeSpan { ticks: a.ticks + b.ticks } }
/// `TimeSpan.TotalSeconds`.
pub fn timespan_total_seconds(t: uc::TimeSpan) -> f64 { t.ticks as f64 / 10_000_000.0 }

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
    StageScript::set_wall_locations(this);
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
impl Multicast for dyn Fn(crate::btb2::assembly_c_sharp::bank_item_id::BankItemID) {
    fn build(parts: Vec<Rc<Self>>) -> Rc<Self> {
        Rc::new(move |a: crate::btb2::assembly_c_sharp::bank_item_id::BankItemID| for f in &parts { f(a) })
    }
}
impl Multicast for dyn Fn(&mut crate::btb2::assembly_c_sharp::pointer_info::POINTER_INFO) {
    fn build(parts: Vec<Rc<Self>>) -> Rc<Self> {
        Rc::new(move |a: &mut crate::btb2::assembly_c_sharp::pointer_info::POINTER_INFO| for f in &parts { f(a) })
    }
}
impl Multicast for dyn Fn(Language) {
    fn build(parts: Vec<Rc<Self>>) -> Rc<Self> { Rc::new(move |a: Language| for f in &parts { f(a) }) }
}
impl Multicast for dyn Fn(Option<Gc<crate::btb2::assembly_c_sharp::chest_script::ChestScript>>) {
    fn build(parts: Vec<Rc<Self>>) -> Rc<Self> {
        Rc::new(move |a: Option<Gc<crate::btb2::assembly_c_sharp::chest_script::ChestScript>>| for f in &parts { f(a.clone()) })
    }
}
impl Multicast for dyn Fn(StageID) {
    fn build(parts: Vec<Rc<Self>>) -> Rc<Self> { Rc::new(move |a: StageID| for f in &parts { f(a) }) }
}
// ================================================================ WeaponScript base bodies
// Copies of WeaponScript's virtual bodies (WeaponScript.cs) for `base.X()` calls from overrides; the WeaponScript
// file itself belongs to another porter (same bodies as their port, checked line by line vs the C#).

/// `GameModel.instance.serverVars.isInReview || GameModel.instance.BelowLevelToHaveBlood()` (C# `||` order kept).
pub fn no_blood() -> bool {
    gm().server_vars().expect("NullReferenceException: serverVars").is_in_review || gm().below_level_to_have_blood()
}
pub fn is_rated_r() -> bool { GameModel::is_rated_r() }
pub fn tag_body_part() -> String { GHConst::tag_body_part() }
pub fn tag_wall() -> String { GHConst::tag_wall() }
/// `GetComponent<BodyPart>()` (BodyPart or a subclass).
pub fn body_part(go: &Gc<GameObject>) -> Option<Gc<dyn BodyPartVirtual>> { get_dyn(go, BodyPart::dyn_from_slot) }
/// `GetComponent<WeaponScript>()` (WeaponScript or a subclass).
pub fn weapon_script(go: &Gc<GameObject>) -> Option<Gc<dyn WeaponScriptVirtual>> { get_dyn(go, WeaponScript::dyn_from_slot) }
/// WeaponScript.theTransform where the C# dereferences it.
pub fn the_transform<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>) -> Gc<Transform> {
    this.weapon_script().the_transform.clone().expect("NullReferenceException: theTransform")
}
pub fn ws_go<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>) -> Gc<GameObject> { this.weapon_script().base.game_object() }
pub fn ws_transform<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>) -> Gc<Transform> { this.weapon_script().base.transform() }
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

// protected virtual void Update() { }
pub fn ws_update<T: WeaponScriptVirtual + ?Sized>(_this: &Gc<T>) {}

// public virtual void WeaponAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType) { }
pub fn ws_weapon_action<T: WeaponScriptVirtual + ?Sized>(_this: &Gc<T>, _i_touched_go: Option<Gc<GameObject>>, _i_began_pos: Vec3, _i_ended_pos: Vec3, _i_touch_type: TouchType) {}

// protected virtual void OnCollisionEnter(Collision iCollision)
pub fn ws_on_collision_enter<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_collision: &Collision) {
    if !this.weapon_script().has_collided {
        let game_object: Option<Gc<GameObject>>;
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

// ================================================================ GrenadeWeaponScript / BombBombWeaponScript base bodies
// Copies of GrenadeWeaponScript.cs / BombBombWeaponScript.cs virtual bodies for subclasses here that override
// them (or inherit an override) and call `base.X()` (both files belong to another porter).

// protected override void Start()   (GrenadeWeaponScript)
// {
//     base.Start();
//     DraggableObject component = base.gameObject.GetComponent<DraggableObject>();
//     if (component != null)
//     {
//         component.isDraggable = false;
//         StartCoroutine(WaitAndEnableDragging(DRAG_WAIT_TIME, component));
//     }
//     if (explosionTime > 0f)
//     {
//         StartCoroutine(WaitAndExplode(explosionTime));
//     }
// }
pub fn gws_start<T: crate::btb2::assembly_c_sharp::grenade_weapon_script::GrenadeWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    use crate::btb2::assembly_c_sharp::draggable_object::DraggableObject;
    use crate::btb2::assembly_c_sharp::grenade_weapon_script::GrenadeWeaponScript;
    ws_start(this);
    let component = ws_go(this).get_component::<DraggableObject>();
    if alive_c(&component) {
        component.as_ref().unwrap().m().is_draggable = false;
        let t = this.grenade_weapon_script().drag_wait_time;
        coroutine::start_coroutine(&this.weapon_script().base, GrenadeWeaponScript::wait_and_enable_dragging(this.clone(), t, component));
    }
    if this.grenade_weapon_script().explosion_time > 0.0 {
        let ie = T::wait_and_explode(this.clone(), this.grenade_weapon_script().explosion_time);
        uc::start_ie(&this.weapon_script().base, ie);
    }
}

// public override void DoExplosion(Vector3 iPosition)   (GrenadeWeaponScript)
// {
//     DoExplosionWithDamage(explosionRadius, explosionForce, explosionUpwardMult, base.gameObject.transform.position);
// }
pub fn gws_do_explosion<T: crate::btb2::assembly_c_sharp::grenade_weapon_script::GrenadeWeaponScriptVirtual + ?Sized>(this: &Gc<T>, _i_position: Vec3) {
    let ws = this.weapon_script();
    let (r, f, u) = (ws.explosion_radius, ws.explosion_force, ws.explosion_upward_mult);
    T::do_explosion_with_damage(this.clone(), r, f, u, ws_go(this).transform.position());
}

// protected override void OnCollisionEnter(Collision iCollision)   (GrenadeWeaponScript)
// {
//     if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
//     {
//         GHTool.PlaySound(collideBossSounds, iCollision.transform.position);
//     }
//     else if (iCollision.gameObject.tag == GHConst.TAG_WALL)
//     {
//         GHTool.PlaySound(collideWallSounds, iCollision.transform.position);
//     }
// }
pub fn gws_on_collision_enter<T: crate::btb2::assembly_c_sharp::grenade_weapon_script::GrenadeWeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_collision: &Collision) {
    if i_collision.game_object.tag == tag_body_part() {
        play_sounds(&this.weapon_script().collide_boss_sounds, i_collision.transform().position());
    } else if i_collision.game_object.tag == tag_wall() {
        play_sounds(&this.weapon_script().collide_wall_sounds, i_collision.transform().position());
    }
}

// public virtual void DoExplosionWithDamage(float iRadius, float iPower, float iUpwardMult, Vector3 iPosition)   (GrenadeWeaponScript)
// (C# in grenade_weapon_script.rs above its trait default)
pub fn gws_do_explosion_with_damage<T: crate::btb2::assembly_c_sharp::grenade_weapon_script::GrenadeWeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_radius: f32, i_power: f32, i_upward_mult: f32, i_position: Vec3) {
    use crate::btb2::assembly_c_sharp::body_part_type::BodyPartType;
    let mut position = i_position;
    if this.weapon_script().explosion_ps_in_front_of_boss {
        position.z = -0.54;
    }
    let ep = this.grenade_weapon_script().explosion_prefab[lvl(this)].clone();
    if alive(&ep) {
        instantiate(&ep, position, Quat::IDENTITY);
    }
    if this.weapon_script().explosion_sounds.len() > 0 {
        play_sounds(&this.weapon_script().explosion_sounds, ws_transform(this).position());
    }
    if this.weapon_script().explosion_force > 1.0 {
        let array = overlap_sphere(i_position, i_radius);
        let array2 = array;
        for collider in array2.iter() {
            if collider.base.is_destroyed() {
                continue;
            }
            let cgo = collider.game_object();
            let component = body_part(&cgo);
            if let Some(component) = component {
                if component.body_part().body_part_type == BodyPartType::Head {
                    T::send_boss_damage_4(this.clone(), Some(component));
                } else if is_rated_r() && random::value() < this.grenade_weapon_script().chance_to_sever_limbs_on_hit[lvl(this)] {
                    BossScript::sever_boss_limb_2(&boss(), Some(component.body_part().base.game_object()));
                }
            }
            if alive_rb(&rb(&cgo)) {
                add_explosion_force(&rbx(&cgo), i_power, i_position, i_radius, i_upward_mult);
            }
            if this.weapon_script().can_detonate_other_object {
                WeaponScript::detonate_object(this, Some(cgo.clone()));
            }
        }
    }
    T::destroy_weapon(this.clone());
}

// public override void DoExplosionWithDamage(float iRadius, float iPower, float iUpwardMult, Vector3 iPosition)   (BombBombWeaponScript)
// {
//     PlayScene.instance.GetCurrentBoss().PlayTwitchingAction();
//     base.DoExplosionWithDamage(iRadius, iPower, iUpwardMult, iPosition);
// }
pub fn bbws_do_explosion_with_damage<T: crate::btb2::assembly_c_sharp::grenade_weapon_script::GrenadeWeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_radius: f32, i_power: f32, i_upward_mult: f32, i_position: Vec3) {
    BossScript::play_twitching_action(&current_boss());
    gws_do_explosion_with_damage(this, i_radius, i_power, i_upward_mult, i_position);
}

// protected override void Start()   (BombBombWeaponScript)
// {
//     base.Start();
//     StartCoroutine(burnFuse());
// }
pub fn bbws_start<T: crate::btb2::assembly_c_sharp::bomb_bomb_weapon_script::BombBombWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    use crate::btb2::assembly_c_sharp::bomb_bomb_weapon_script::BombBombWeaponScript;
    gws_start(this);
    coroutine::start_coroutine(&this.weapon_script().base, BombBombWeaponScript::burn_fuse(this.clone()));
}

// public virtual void DestroyWeapon()
/// `transform.RotateAround(point, axis, angle)` (degrees, world space). Copied from btb1 compat_p3.
pub fn rotate_around(t: &Gc<Transform>, point: Vec3, axis: Vec3, angle: f32) {
    let q = crate::engine::umath3::angle_axis(angle, axis);
    let pos = t.position();
    let rot = t.rotation();
    t.m().set_position(point + q * (pos - point));
    t.m().set_rotation(q * rot);
}

/// WeaponScript.OnDestroy (base body): `if (destroyWeaponDelegate != null) destroyWeaponDelegate(this);`
pub fn ws_on_destroy<T: WeaponScriptVirtual + 'static>(this: &Gc<T>) {
    let d = this.weapon_script().destroy_weapon_delegate.clone();
    if let Some(d) = d {
        let me: Gc<dyn WeaponScriptVirtual> = this.clone();
        d(Some(me));
    }
}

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