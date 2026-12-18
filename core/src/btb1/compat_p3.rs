//! Helpers for the p3 batch (weapons + boss): Unity calls the engine has no direct API for.
//! Each helper says which Unity call it stands for.

use crate::btb1::assembly_c_sharp::game_controller::GameController;
use crate::btb1::assembly_c_sharp::weapon_script::{WeaponScript, WeaponScriptVirtual};
use crate::btb1::unity_compat as uc;
use crate::engine::assets;
use crate::engine::audio::AudioClip;
use crate::engine::coroutine::{self, CoroutineId};
use crate::engine::scene::{self, Base, CompSlot, GameObject, Transform};
use crate::engine::{Gc, Quat, Vec3};
use std::cell::RefCell;
use std::collections::HashMap;
use std::future::Future;

/// `GameController.instance`.
pub fn gc() -> Gc<GameController> { GameController::instance().expect("GameController.instance") }

/// `GameController.instance` when it is not null.
pub fn gc_opt() -> Option<Gc<GameController>> {
    GameController::instance().filter(|g| !g.base.is_destroyed())
}

/// `GameController.instance.currentBossRef` when it is not null (Unity: destroyed == null).
pub fn boss_ref() -> Option<Gc<crate::btb1::assembly_c_sharp::boss_controller::BossController>> {
    gc_opt()?.current_boss_ref.clone().filter(|b| !b.base.is_destroyed())
}

/// `go.GetComponent<BodyPart>()` (BodyPart or BodyPartHead).
pub fn body_part_of(go: &Gc<GameObject>) -> Option<Gc<dyn crate::btb1::assembly_c_sharp::body_part::BodyPartVirtual>> {
    get_comp_dyn(go, crate::btb1::assembly_c_sharp::body_part::BodyPart::dyn_from_slot)
}

/// Unity `x != null` for any component reference.
pub fn comp_alive<T: ?Sized + crate::engine::scene::Component>(c: &Option<Gc<T>>) -> bool {
    match c { Some(c) => !c.base().is_destroyed(), None => false }
}

/// Unity `bodyPart != null` for a BodyPart reference.
pub fn bp_alive(b: &Option<Gc<dyn crate::btb1::assembly_c_sharp::body_part::BodyPartVirtual>>) -> bool {
    match b { Some(b) => !b.body_part().base.is_destroyed(), None => false }
}

/// `bodyPart.gameObject` (NullReferenceException in C# when null).
pub fn bp_go(b: &Option<Gc<dyn crate::btb1::assembly_c_sharp::body_part::BodyPartVirtual>>) -> Gc<GameObject> {
    b.as_ref().expect("BodyPart is null").body_part().base.game_object()
}

/// `x.GetComponent<GHDraggableObject>()` (GHDraggableObject or a subclass).
pub fn dragger_of(go: &Gc<GameObject>) -> Option<Gc<dyn crate::btb1::assembly_c_sharp::gh_draggable_object::GHDraggableObjectVirtual>> {
    get_comp_dyn(go, crate::btb1::assembly_c_sharp::gh_draggable_object::GHDraggableObject::dyn_from_slot)
}

/// Unity `Vector3 ==` (approximate: squared distance below 1e-10).
pub fn v3_eq(a: Vec3, b: Vec3) -> bool { (a - b).length_squared() < 9.999_999_4e-11 }

/// Unity `Vector3.normalized` (zero below magnitude 1e-5).
pub fn normalized(v: Vec3) -> Vec3 { let m = v.length(); if m > 1e-5 { v / m } else { Vec3::ZERO } }

/// `Resources.Load(path) as GameObject`: the prefab asset (template copy) under any Resources folder.
pub fn resources_load_go(path: &str) -> Option<Gc<GameObject>> {
    for e in assets::resources_find(path) {
        if assets::entry_kind(e) != assets::KIND_OBJECTS { continue; }
        if let Some(a) = uc::prefab_asset(e) {
            if let Some(r) = a.loaded.roots.first() { return Some(r.clone()); }
        }
    }
    None
}

/// `Resources.Load(path) as AudioClip`.
pub fn resources_load_clip(path: &str) -> Option<Gc<AudioClip>> {
    for e in assets::resources_find(path) {
        if assets::entry_kind(e) != assets::KIND_AUDIO { continue; }
        if let Some(c) = assets::engine_clip(e) { return Some(c); }
    }
    None
}

/// `Object.Instantiate(go)`: prefab assets load a fresh copy, live objects are cloned.
pub fn instantiate(go: &Gc<GameObject>) -> Option<Gc<GameObject>> {
    if uc::prefab_of(go.addr()).is_some() { return uc::instantiate(go); }
    Some(scene::instantiate_live(go, None, None, false).0)
}

/// `Object.Instantiate(go, pos, rot)`.
pub fn instantiate_at(go: &Gc<GameObject>, pos: Vec3, rot: Quat) -> Option<Gc<GameObject>> {
    if uc::prefab_of(go.addr()).is_some() { return uc::instantiate_at(go, pos, rot, None); }
    Some(scene::instantiate_live(go, None, Some((pos, rot)), false).0)
}

/// `Object.Destroy(obj)` with a null check (Unity ignores null).
pub fn destroy(go: &Option<Gc<GameObject>>) {
    if let Some(g) = go { if !g.destroyed { scene::destroy(g); } }
}

/// Unity `obj != null` for a GameObject (destroyed objects compare equal to null).
pub fn alive(go: &Option<Gc<GameObject>>) -> bool {
    match go { Some(g) => !g.destroyed, None => false }
}

/// `go.GetComponent<WeaponScript>()` (any subclass).
pub fn weapon_script_of(go: &Gc<GameObject>) -> Option<Gc<dyn WeaponScriptVirtual>> {
    go.comps.iter().filter(|s| !s.c.base().destroyed).find_map(|s| WeaponScript::dyn_from_slot(s))
}

/// `GetComponent<T>()` for a polymorphic base: first live component `conv` accepts.
pub fn get_comp_dyn<D: ?Sized>(go: &Gc<GameObject>, conv: fn(&CompSlot) -> Option<Gc<D>>) -> Option<Gc<D>> {
    go.comps.iter().filter(|s| !s.c.base().destroyed).find_map(|s| conv(s))
}

/// `GetComponentInChildren<T>()` for a polymorphic base (active objects, this one first).
pub fn get_comp_in_children_dyn<D: ?Sized>(go: &Gc<GameObject>, include_inactive: bool, conv: fn(&CompSlot) -> Option<Gc<D>>) -> Option<Gc<D>> {
    if include_inactive || go.active_in_hierarchy() {
        if let Some(c) = get_comp_dyn(go, conv) { return Some(c); }
    }
    for ch in go.transform.children.clone() {
        if let Some(c) = get_comp_in_children_dyn(&ch.game_object(), include_inactive, conv) { return Some(c); }
    }
    None
}

/// `GetComponentsInChildren<T>()` for a polymorphic base.
pub fn get_comps_in_children_dyn<D: ?Sized>(go: &Gc<GameObject>, include_inactive: bool, conv: fn(&CompSlot) -> Option<Gc<D>>) -> Vec<Gc<D>> {
    let mut out = Vec::new();
    fn walk<D: ?Sized>(g: &Gc<GameObject>, inc: bool, conv: fn(&CompSlot) -> Option<Gc<D>>, out: &mut Vec<Gc<D>>) {
        if !inc && !g.active_in_hierarchy() { return; }
        for s in g.comps.iter().filter(|s| !s.c.base().destroyed) { if let Some(c) = conv(s) { out.push(c); } }
        for ch in g.transform.children.clone() { walk(&ch.game_object(), inc, conv, out); }
    }
    walk(go, include_inactive, conv, &mut out);
    out
}

/// `transform.parent = p` (Unity keeps the world position).
pub fn set_parent(t: &Gc<Transform>, p: Option<&Gc<Transform>>) { scene::set_parent(t, p, true); }

/// `StartCoroutine("Name", ...)`: a coroutine that `StopCoroutine("Name")` can stop (engine named coroutines).
pub fn start_named(owner: &Base, name: &'static str, fut: impl Future<Output = ()> + 'static) {
    coroutine::start_coroutine_named(owner, name, fut);
}

/// `StopCoroutine("Name")`: stops every coroutine started by name on this behaviour.
pub fn stop_named(owner: &Base, name: &'static str) { coroutine::stop_coroutine_named(owner, name); }

/// `go.rigidbody` (Unity 4 shortcut property; null if none).
pub fn rigidbody(go: &Gc<GameObject>) -> Option<Gc<crate::engine::physics::Rigidbody>> {
    go.get_component::<crate::engine::physics::Rigidbody>()
}

/// `go.collider` (Unity 4 shortcut property; null if none).
pub fn collider(go: &Gc<GameObject>) -> Option<Gc<crate::engine::physics::Collider>> {
    go.get_component::<crate::engine::physics::Collider>()
}

/// `rotation.x = 0f; rotation.y = 0f; transform.rotation = rotation;` (Unity normalizes on assignment).
pub fn zero_xy(q: Quat) -> Quat {
    Quat::from_xyzw(0.0, 0.0, q.z, q.w).normalize()
}

/// `go.GetComponent<tk2dSprite>()` (tk2dSprite or a subclass).
pub fn tk2d_sprite(go: &Gc<GameObject>) -> Option<Gc<dyn crate::btb1::assembly_c_sharp::tk2d_sprite::tk2dSpriteVirtual>> {
    get_comp_dyn(go, crate::btb1::assembly_c_sharp::tk2d_sprite::tk2dSprite::dyn_from_slot)
}

/// `go.GetComponent<tk2dBaseSprite>()`.
pub fn tk2d_base_sprite(go: &Gc<GameObject>) -> Option<Gc<dyn crate::btb1::assembly_c_sharp::tk2d_base_sprite::tk2dBaseSpriteVirtual>> {
    get_comp_dyn(go, crate::btb1::assembly_c_sharp::tk2d_base_sprite::tk2dBaseSprite::dyn_from_slot)
}

/// `go.renderer` (Unity 4): the first Renderer component of the object, as its slot.
pub fn renderer_slot(go: &Gc<GameObject>) -> Option<CompSlot> {
    use crate::engine::render::MeshRenderer;
    use crate::engine::skinning::SkinnedMeshRenderer;
    use crate::engine::particles::ParticleSystemRenderer;
    use crate::engine::lines::LineRenderer;
    go.comps.iter().filter(|s| !s.c.base().destroyed).find(|s| {
        Gc::<MeshRenderer>::from_any(&s.any).is_some()
            || Gc::<SkinnedMeshRenderer>::from_any(&s.any).is_some()
            || Gc::<ParticleSystemRenderer>::from_any(&s.any).is_some()
            || Gc::<LineRenderer>::from_any(&s.any).is_some()
    }).cloned()
}

/// `go.renderer.enabled = v`.
pub fn set_renderer_enabled(go: &Gc<GameObject>, v: bool) {
    match renderer_slot(go) {
        Some(s) => scene::set_enabled(&s.c, v),
        None => crate::warn!("compat_p3: {} has no renderer", go.name),
    }
}

/// `go.renderer.enabled`.
pub fn renderer_enabled(go: &Gc<GameObject>) -> bool {
    renderer_slot(go).map_or(false, |s| s.c.base().enabled)
}

/// `transform.RotateAround(point, axis, angle)` (degrees, world space).
pub fn rotate_around(t: &Gc<Transform>, point: Vec3, axis: Vec3, angle: f32) {
    let q = crate::engine::umath3::angle_axis(angle, axis);
    let pos = t.position();
    let rot = t.rotation();
    t.m().set_position(point + q * (pos - point));
    t.m().set_rotation(q * rot);
}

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

/// `transform.FindChild(name)` -> its GameObject.
pub fn find_child_go(t: &Gc<Transform>, name: &str) -> Option<Gc<GameObject>> { t.find(name).map(|c| c.game_object()) }

/// ArrayList element `as GameObject`.
pub fn obj_go(o: &uc::Object) -> Option<Gc<GameObject>> { o.as_ref().and_then(|r| Gc::<GameObject>::from_any(r)) }
/// GameObject stored into an ArrayList.
pub fn go_obj(g: &Option<Gc<GameObject>>) -> uc::Object { g.clone().map(|g| g.into_any()) }

/// PORT: MeleeWeaponScript.Update body (C#: `base.Update()` from a MeleeWeaponScript subclass, or the
/// inherited override). MeleeWeaponScript is another batch's file; this is a copy of its C# body:
///     base.Update();
///     if (swingCDTimer <= 0f && dragger != null && dragger.isBeingDragged && allSoundSwing.Length > 0) {
///         float sqrMagnitude = forceDrivingObject.rigidbody.velocity.sqrMagnitude;
///         if (sqrMagnitude >= MIN_SWING_VELOCITY) { GHUtility.PlaySound(allSoundSwing[0], base.transform.position); swingCDTimer = SWING_SOUND_COOL_DOWN; }
///     } else { swingCDTimer -= Time.deltaTime; }
///     if (explosionCoolDownTimer >= 0f) { explosionCoolDownTimer -= Time.deltaTime; }
///     if (wallCollider != null) { wallCollider.enabled = !dragger.isBeingDragged; }
pub fn melee_update<T: crate::btb1::assembly_c_sharp::melee_weapon_script::MeleeWeaponScriptVirtual + ?Sized>(this: Gc<T>) {
    use crate::btb1::assembly_c_sharp::gh_utility::GHUtility;
    WeaponScript::base_update(this.clone());
    let s = this.m().melee_weapon_script_mut();
    let dragger_alive = s.dragger.as_ref().map_or(false, |d| !d.gh_draggable_object().base.is_destroyed());
    if s.swing_cd_timer <= 0.0 && dragger_alive && s.dragger.as_ref().unwrap().gh_draggable_object().is_being_dragged && s.all_sound_swing.len() > 0 {
        let sqr_magnitude = rigidbody(s.force_driving_object.as_ref().unwrap()).unwrap().velocity.length_squared();
        if sqr_magnitude >= s.min_swing_velocity {
            GHUtility::play_sound_6(s.all_sound_swing[0].clone(), s.base_class.base.transform().position());
            s.swing_cd_timer = s.swing_sound_cool_down;
        }
    } else {
        s.swing_cd_timer -= crate::engine::time::delta_time();
    }
    if s.explosion_cool_down_timer >= 0.0 {
        s.explosion_cool_down_timer -= crate::engine::time::delta_time();
    }
    if let Some(wc) = s.wall_collider.clone() {
        if !wc.base.is_destroyed() {
            wc.set_enabled(!s.dragger.as_ref().unwrap().gh_draggable_object().is_being_dragged);
        }
    }
}

/// PORT: MeleeWeaponScript.Awake body (copy, see melee_update): `base.Awake(); forceDrivingObject = base.gameObject;`
pub fn melee_awake<T: crate::btb1::assembly_c_sharp::melee_weapon_script::MeleeWeaponScriptVirtual + ?Sized>(this: Gc<T>) {
    WeaponScript::base_awake(this.clone());
    let s = this.m().melee_weapon_script_mut();
    s.force_driving_object = Some(s.base_class.base.game_object());
}

// ---------------------------------------------------------------- inherited bodies of other batches' classes
// PORT: C# `base.X()` from a p3 subclass of ArrowWeaponScript / FruitWeaponScript needs the parent's override
// body callable for the subclass. Those classes are other batches' files (their bodies sit in
// `impl WeaponScriptVirtual for ArrowWeaponScript`, callable only on that exact type), so these are
// line-by-line copies of their C# bodies, generic over the subclass. Replace with the parents'
// `base_*` functions once those files expose them.

use crate::btb1::assembly_c_sharp::arrow_weapon_script::{ArrowWeaponScript, ArrowWeaponScriptVirtual};
use crate::btb1::assembly_c_sharp::fruit_weapon_script::{FruitWeaponScript, FruitWeaponScriptVirtual};

/// ArrowWeaponScript.Reset: `base.Reset(); lastForever = false;`
pub fn arrow_reset<T: ArrowWeaponScriptVirtual + ?Sized>(this: Gc<T>) {
    WeaponScript::base_reset(this.clone());
    this.m().weapon_script_mut().last_forever = false;
}

/// ArrowWeaponScript.Awake: `base.Awake();`
pub fn arrow_awake<T: ArrowWeaponScriptVirtual + ?Sized>(this: Gc<T>) {
    WeaponScript::base_awake(this);
}

/// ArrowWeaponScript.Start: `base.Start(); StartCoroutine(DisableFirstWallGrabbingSoon());`
pub fn arrow_start<T: ArrowWeaponScriptVirtual + ?Sized>(this: Gc<T>) {
    WeaponScript::base_start(this.clone());
    coroutine::start_coroutine(&this.weapon_script().base, ArrowWeaponScript::disable_first_wall_grabbing_soon(this.clone()));
}

/// ArrowWeaponScript.Update (homing).
pub fn arrow_update<T: ArrowWeaponScriptVirtual + ?Sized>(this: Gc<T>) {
    use crate::engine::physics::ForceMode;
    WeaponScript::base_update(this.clone());
    let a = this.m().arrow_weapon_script_mut();
    a.weapon_timer += crate::engine::time::delta_time();
    if a.homing_enabled {
        let go = this.weapon_script().base.game_object();
        let rb = rigidbody(&go).unwrap();
        let num = a.homing_force * crate::engine::time::delta_time() * rb.mass;
        let body_pos = bp_go(&this.weapon_script().boss_body).transform.position();
        rb.add_force(normalized(body_pos - go.transform.position()) * num, ForceMode::Force);
        if !v3_eq(rb.velocity, Vec3::ZERO) {
            let to = zero_xy_raw(crate::engine::umath3::look_rotation(rb.velocity, Vec3::new(0.0, 0.0, -1.0)));
            let r = crate::engine::umath3::quat_slerp(go.transform.rotation(), to, crate::engine::time::delta_time() * a.homing_rotate_speed);
            go.transform.m().set_rotation(r);
        }
        if rb.velocity.length_squared() > a.homing_maximum_speed {
            rb.m().velocity = normalized(rb.velocity) * a.homing_maximum_speed;
        }
    }
}

/// ArrowWeaponScript.InitialLaunch (auto aim between boss body and head).
pub fn arrow_initial_launch<T: ArrowWeaponScriptVirtual + ?Sized>(this: Gc<T>, aim_position: Vec3, force: f32) {
    use crate::btb1::assembly_c_sharp::gh_utility::GHUtility;
    let _ = force;
    let mut zero = Vec3::ZERO;
    let game_object = this.weapon_script().base.game_object();
    if this.arrow_weapon_script().auto_aim || v3_eq(aim_position, Vec3::ZERO) {
        game_object.m().layer = 11;
        let head = bp_go(&this.weapon_script().boss_head).transform.position();
        let body = bp_go(&this.weapon_script().boss_body).transform.position();
        let vector = (head - body) * crate::engine::random::value() + body;
        zero = vector - game_object.transform.position();
    } else {
        zero = aim_position - game_object.transform.position();
    }
    let rb = rigidbody(&game_object).unwrap();
    rb.add_force(normalized(zero) * this.weapon_script().initial_force * rb.mass, crate::engine::physics::ForceMode::Force);
    let rotation = crate::engine::umath3::look_rotation(zero, Vec3::new(0.0, 0.0, -1.0));
    game_object.transform.m().set_rotation(zero_xy(rotation));
    let p = this.weapon_script().base.transform().position();
    GHUtility::play_sound_1(&mut this.m().weapon_script_mut().creation_sounds, p);
}

/// ArrowWeaponScript.OnCollisionEnter (stab boss / wall).
pub fn arrow_on_collision_enter<T: ArrowWeaponScriptVirtual + ?Sized>(this: Gc<T>, i_collision: &crate::engine::physics::Collision) {
    use crate::btb1::assembly_c_sharp::gh_utility::GHUtility;
    if i_collision.game_object.tag == "Launcher" {
        return;
    }
    let mut flag = false;
    let a = this.m().arrow_weapon_script_mut();
    let w = this.m().weapon_script_mut();
    let t = w.base.transform();
    if !a.has_attached {
        let mut flag2 = false;
        let mut position = t.position();
        if i_collision.game_object.tag == "BodyPart" {
            position = (t.position() + i_collision.transform().position()) / 2.0;
            a.has_stabbed_boss = true;
            WeaponScript::send_boss_damage_2(&this, i_collision);
            if a.will_attach_to_boss {
                flag2 = true;
                set_parent(&t, Some(&i_collision.transform()));
            }
            GHUtility::play_sound_1(&mut w.collide_boss_sounds, t.position());
            this.clone().do_explosion(w.explosion_radius, w.explosion_force, w.explosion_upward_mult, position, Some(i_collision.game_object.clone()));
        } else if i_collision.game_object.tag == "Wall" {
            if !a.first_wall_grabbed {
                a.first_wall_go = Some(i_collision.game_object.clone());
                a.first_wall_grabbed = true;
                flag = true;
            }
            if a.first_wall_grabbed && a.first_wall_go.as_ref().map_or(false, |g| Gc::ptr_eq(g, &i_collision.game_object)) {
                flag = true;
            }
            if !flag {
                if a.will_attach_to_wall {
                    flag2 = true;
                    set_parent(&t, Some(&i_collision.transform()));
                    w.prefab_explosion = a.prefab_ps_wall.clone();
                }
                GHUtility::play_sound_1(&mut w.collide_wall_sounds, t.position());
                this.clone().do_explosion_1(w.explosion_radius, w.explosion_force, w.explosion_upward_mult, position);
            }
        } else {
            if a.will_attach_to_wall {
                flag2 = true;
                set_parent(&t, Some(&i_collision.transform()));
                w.prefab_explosion = a.prefab_ps_wall.clone();
            }
            GHUtility::play_sound_1(&mut w.collide_wall_sounds, t.position());
            this.clone().do_explosion_1(w.explosion_radius, w.explosion_force, w.explosion_upward_mult, position);
            log(&format!("explode at other object:{}", i_collision.game_object.name));
        }
        if !flag && flag2 {
            if let Some(rb) = rigidbody(&w.base.game_object()) {
                scene::destroy_component(&CompSlot::of(&rb));
            }
        }
    }
    if !flag {
        a.has_attached = true;
        if a.destroy_collider_after_stabbed {
            coroutine::start_coroutine(&w.base, ArrowWeaponScript::make_weapon_light(this.clone()));
        }
        if w.will_detonate_other_objects {
            WeaponScript::detonate_object(&this, Some(i_collision.game_object.clone()));
        }
        if a.destroy_after_explosion {
            this.clone().destroy_weapon_1();
        }
    }
}

/// ArrowWeaponScript.AddWallRemains: `if (needToAttackBossToCreateRemain && hasStabbedBoss) base.AddWallRemains(iPosition);`
pub fn arrow_add_wall_remains<T: ArrowWeaponScriptVirtual + ?Sized>(this: Gc<T>, i_position: Vec3) {
    let a = this.arrow_weapon_script();
    if a.need_to_attack_boss_to_create_remain && a.has_stabbed_boss {
        WeaponScript::base_add_wall_remains(this.clone(), i_position);
    }
}

/// FruitWeaponScript.ShowFruitRemains.
pub fn fruit_show_fruit_remains<T: FruitWeaponScriptVirtual + ?Sized>(this: Gc<T>, i_fruit_remains: &mut Vec<Option<Gc<GameObject>>>, i_pos: Vec3, i_object_to_attach: Option<Gc<GameObject>>, random_scale: f32, random_pos: f32) {
    let _ = this;
    if i_fruit_remains.len() != 0 {
        use crate::engine::random;
        let x = random::range_f32(i_pos.x - random_pos, i_pos.x + random_pos);
        let y = random::range_f32(i_pos.y - random_pos, i_pos.y + random_pos);
        let i_position = Vec3::new(x, y, -1.002);
        let num = crate::engine::clr::f32_to_i32(i_fruit_remains.len() as f32 * random::value());
        gc().create_fruit_remains(i_fruit_remains[num as usize].clone(), Some(i_object_to_attach.unwrap().transform.clone()), i_position, random_scale);
    }
}

/// FruitWeaponScript.Start: base.Start(); then dragging is disabled for 0.8 s.
pub fn fruit_start<T: FruitWeaponScriptVirtual + ?Sized>(this: Gc<T>) {
    WeaponScript::base_start(this.clone());
    let component = dragger_of(&this.weapon_script().base.game_object());
    if let Some(component) = component {
        component.m().gh_draggable_object_mut().is_draggable = false;
        coroutine::start_coroutine(&this.weapon_script().base, FruitWeaponScript::wait_and_enable_dragging(this.clone(), 0.8, Some(component)));
    }
}

/// FruitWeaponScript.Update: base.Update(); nonExplosionCollideTimer counts down.
pub fn fruit_update<T: FruitWeaponScriptVirtual + ?Sized>(this: Gc<T>) {
    WeaponScript::base_update(this.clone());
    let f = this.m().fruit_weapon_script_mut();
    if f.non_explosion_collide_timer > 0.0 {
        f.non_explosion_collide_timer -= crate::engine::time::delta_time();
    }
}

/// FruitWeaponScript.InitialLaunch: base.InitialLaunch(aimPosition, force); PlaySound(creationSounds).
pub fn fruit_initial_launch<T: FruitWeaponScriptVirtual + ?Sized>(this: Gc<T>, aim_position: Vec3, force: f32) {
    WeaponScript::base_initial_launch(this.clone(), aim_position, force);
    let p = this.weapon_script().base.transform().position();
    crate::btb1::assembly_c_sharp::gh_utility::GHUtility::play_sound_1(&mut this.m().weapon_script_mut().creation_sounds, p);
}

/// FruitWeaponScript.OnCollisionEnter.
pub fn fruit_on_collision_enter<T: FruitWeaponScriptVirtual + ?Sized>(this: Gc<T>, collision: &crate::engine::physics::Collision) {
    use crate::btb1::assembly_c_sharp::gh_utility::GHUtility;
    let f = this.m().fruit_weapon_script_mut();
    let w = this.m().weapon_script_mut();
    let t = w.base.transform();
    let sqr_magnitude = collision.relative_velocity.length_squared();
    if sqr_magnitude >= f.velocity_to_explode {
        if collision.game_object.tag == "BodyPart" {
            WeaponScript::send_boss_damage_2(&this, collision);
            GHUtility::play_sound_1(&mut w.collide_boss_sounds, t.position());
            if alive(&this.clone().get_current_explosion_prefab()) {
                let mut i_position = (t.position() + collision.transform().position()) / 2.0;
                i_position.z = -0.7;
                this.clone().do_explosion_1(w.explosion_radius, w.explosion_force, w.explosion_upward_mult, i_position);
            }
            let mut random_scale = 1.0f32;
            let mut random_pos = 0.3f32;
            if collision.game_object.name == "head" {
                if bp_alive(&w.boss_head) {
                    let hg = bp_go(&w.boss_head);
                    this.clone().show_fruit_remains(&mut f.prefab_fruit_remains_on_head, hg.transform.position(), Some(hg.clone()), random_scale, random_pos);
                }
            } else {
                random_scale = 0.5;
                random_pos = 0.2;
                if bp_alive(&w.boss_body) {
                    let bg = bp_go(&w.boss_body);
                    this.clone().show_fruit_remains(&mut f.prefab_fruit_remains_on_body, bg.transform.position(), Some(bg.clone()), random_scale, random_pos);
                }
            }
            if f.destory_on_hit {
                this.clone().destroy_weapon_1();
            } else if !f.can_explode_multiple_times {
                f.velocity_to_explode = 100000.0;
            }
        } else if collision.game_object.name == "Top Wall" || collision.game_object.name == "Left Wall" || collision.game_object.name == "Right Wall" {
            if sqr_magnitude >= f.velocity_to_explode * 2.0 {
                GHUtility::play_sound_1(&mut w.collide_wall_sounds, t.position());
                if alive(&this.clone().get_current_explosion_prefab()) {
                    let mut position = t.position();
                    position.z = -0.7;
                    this.clone().do_explosion_1(w.explosion_radius, w.explosion_force, w.explosion_upward_mult, position);
                }
                if f.destory_on_hit {
                    this.clone().destroy_weapon_1();
                } else if !f.can_explode_multiple_times {
                    f.velocity_to_explode = 100000.0;
                }
            }
        } else {
            GHUtility::play_sound_1(&mut w.collide_wall_sounds, t.position());
            if alive(&this.clone().get_current_explosion_prefab()) {
                let mut position2 = t.position();
                position2.z = -0.7;
                this.clone().do_explosion_1(w.explosion_radius, w.explosion_force, w.explosion_upward_mult, position2);
            }
            if f.destory_on_hit {
                this.clone().destroy_weapon_1();
            } else if !f.can_explode_multiple_times {
                f.velocity_to_explode = 100000.0;
            }
        }
    } else if sqr_magnitude > 20.0 && f.non_explosion_collide_timer <= 0.0 {
        GHUtility::play_sound(&mut f.non_explosion_collide_sound, w.base.game_object().transform.position(), 0.5);
        f.non_explosion_collide_timer = 0.8;
    }
}

/// `to.x = 0f; to.y = 0f;` without the normalize Unity does on assignment (used as a Slerp target).
pub fn zero_xy_raw(q: Quat) -> Quat { Quat::from_xyzw(0.0, 0.0, q.z, q.w) }

/// Boxes a float for `StartCoroutine("Name", (object)value)`.
pub fn f32_obj(v: f32) -> uc::Object { Some(std::rc::Rc::new(v) as std::rc::Rc<dyn std::any::Any>) }
/// Unboxes `(float)obj` (InvalidCastException in C# if the object is not a float).
pub fn obj_f32(o: &uc::Object) -> f32 { *o.as_ref().and_then(|r| r.downcast_ref::<f32>()).expect("(float) cast of object") }

/// `Color == Color` (Unity compares as Vector4: sqrMagnitude of the difference < 9.99999944E-11).
pub fn color_eq(a: crate::engine::Vec4, b: crate::engine::Vec4) -> bool { (a - b).length_squared() < 9.999_999_4e-11 }

/// `Input.GetKeyDown("key")` (keyboard keys by name): the host keyboard (PC; never on the Wii U).
pub fn get_key_down(key: &str) -> bool { crate::engine::input::get_key_down_named(key) }

/// `ArrayList.Remove(obj)` for a list of body parts: removes the first element that is the same object.
pub fn remove_first_bp(list: &mut Vec<Option<Gc<dyn crate::btb1::assembly_c_sharp::body_part::BodyPartVirtual>>>, item: &Option<Gc<dyn crate::btb1::assembly_c_sharp::body_part::BodyPartVirtual>>) {
    let pos = list.iter().position(|x| match (x, item) {
        (None, None) => true,
        (Some(a), Some(b)) => a.addr() == b.addr(),
        _ => false,
    });
    if let Some(p) = pos { list.remove(p); }
}

/// ArrayList element `as BodyPart` (BodyPart or BodyPartHead; null for anything else).
pub fn obj_bp(o: &uc::Object) -> Option<Gc<dyn crate::btb1::assembly_c_sharp::body_part::BodyPartVirtual>> {
    use crate::btb1::assembly_c_sharp::body_part::BodyPart;
    use crate::btb1::assembly_c_sharp::body_part_head::BodyPartHead;
    let r = o.as_ref()?;
    if let Some(g) = Gc::<BodyPart>::from_any(r) { return Some(g); }
    if let Some(g) = Gc::<BodyPartHead>::from_any(r) { return Some(g); }
    None
}
/// `(BodyPart)arrayList[i]` in a `foreach (BodyPart x in list)` (null elements stay null: NullReferenceException on use).
pub fn obj_bp_cast(o: &uc::Object) -> Gc<dyn crate::btb1::assembly_c_sharp::body_part::BodyPartVirtual> {
    obj_bp(o).expect("foreach (BodyPart ...) element is null")
}
/// BodyPart stored into an ArrayList.
pub fn bp_obj(b: &Option<Gc<dyn crate::btb1::assembly_c_sharp::body_part::BodyPartVirtual>>) -> uc::Object {
    b.clone().map(|b| b.into_any_rc())
}
/// `ArrayList.Remove(obj)`: removes the first element that is the same object (by address; null matches null).
pub fn remove_first_obj(list: &mut Vec<uc::Object>, addr: Option<usize>) {
    let pos = list.iter().position(|x| match (x, addr) {
        (None, None) => true,
        (Some(r), Some(a)) => std::rc::Rc::as_ptr(r) as *const u8 as usize == a,
        _ => false,
    });
    if let Some(p) = pos { list.remove(p); }
}

/// Unity 4 `Vector3.ToString()`: `"({0:F1}, {1:F1}, {2:F1})"`.
pub fn v3_str(v: Vec3) -> String {
    use crate::engine::clr::f32_fixed;
    format!("({}, {}, {})", f32_fixed(v.x, 1), f32_fixed(v.y, 1), f32_fixed(v.z, 1))
}

/// C# `bool.ToString()`.
pub fn bool_str(b: bool) -> &'static str { if b { "True" } else { "False" } }

/// `Debug.LogWarning`.
pub fn log_warning(s: &str) { crate::warn!("{s}"); }

/// `Debug.Log` / `Debug.LogError`.
pub fn log(s: &str) { crate::info!("{s}"); }
pub fn log_error(s: &str) { crate::warn!("{s}"); }
