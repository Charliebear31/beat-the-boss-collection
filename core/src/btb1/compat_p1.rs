//! Helpers for job p1 (weapons): small Unity-API shims the weapon ports share, and line-by-line copies of
//! the base-class bodies of WeaponScript, SlashWeaponScript, MeleeWeaponScript and LauncherScript (files owned
//! by other jobs) so the subclasses here can call `base.X()` (Rust trait default bodies cannot be called once
//! overridden). Each `ws_*` / `slash_*` / `melee_*` / `launcher_*` function is the C# body of that virtual
//! method; the owning files' trait defaults can call these same functions after the merge.

use crate::btb1::unity_compat as uc;
use crate::btb1::assembly_c_sharp::body_part::{BodyPart, BodyPartVirtual};
use crate::btb1::assembly_c_sharp::game_controller::GameController;
use crate::btb1::assembly_c_sharp::gh_utility::GHUtility;
use crate::btb1::assembly_c_sharp::launcher_script::{LauncherScript, LauncherScriptVirtual};
use crate::btb1::assembly_c_sharp::message_attack_boss::MessageAttackBoss;
use crate::btb1::assembly_c_sharp::melee_weapon_script::MeleeWeaponScriptVirtual;
use crate::btb1::assembly_c_sharp::slash_weapon_script::SlashWeaponScriptVirtual;
use crate::btb1::assembly_c_sharp::tk2d_base_sprite::tk2dBaseSprite;
use crate::btb1::assembly_c_sharp::tk2d_sprite::{tk2dSprite, tk2dSpriteVirtual};
use crate::btb1::assembly_c_sharp::touch_type::TouchType;
use crate::btb1::assembly_c_sharp::weapon_script::{WeaponScript, WeaponScriptVirtual};
use crate::engine::coroutine;
use crate::engine::physics::{self, Collider, ForceMode, Rigidbody};
use crate::engine::random;
use crate::engine::render::MeshRenderer;
use crate::engine::scene::{self, CompSlot, Component, GameObject, Transform};
use crate::engine::time;
use crate::engine::umath3;
use crate::engine::{Gc, Quat, Vec3};

/// What every p1 file imports with `use crate::btb1::compat_p1::prelude::*;` (a glob: the files' own
/// explicit imports of the same names take precedence without conflicts).
pub mod prelude {
    pub use crate::btb1::compat_p1 as cp;
    pub use crate::btb1::assembly_c_sharp::game_controller::GameController;
    pub use crate::btb1::assembly_c_sharp::gh_utility::GHUtility;
    pub use crate::btb1::assembly_c_sharp::weapon_script::{WeaponScript, WeaponScriptVirtual};
    pub use crate::btb1::assembly_c_sharp::body_part::{BodyPart, BodyPartVirtual};
    pub use crate::btb1::assembly_c_sharp::body_part_type::BodyPartType;
    pub use crate::btb1::assembly_c_sharp::air_strike_attack_mode::AirStrikeAttackMode;
    pub use crate::btb1::assembly_c_sharp::wound_type::WoundType;
    pub use crate::btb1::assembly_c_sharp::audio_repeat::AudioRepeat;
    pub use crate::btb1::assembly_c_sharp::boss_state::BossState;
    pub use crate::btb1::assembly_c_sharp::gh_sprite_animation_script::GHSpriteAnimationScript;
    pub use crate::btb1::assembly_c_sharp::slash_weapon_script::{SlashWeaponScript, SlashWeaponScriptVirtual};
    pub use crate::btb1::assembly_c_sharp::melee_weapon_script::{MeleeWeaponScript, MeleeWeaponScriptVirtual};
    pub use crate::btb1::assembly_c_sharp::boss_controller::BossController;
    pub use crate::btb1::assembly_c_sharp::gh_draggable_object::{GHDraggableObject, GHDraggableObjectVirtual};
    pub use crate::btb1::assembly_c_sharp::launcher_script::{LauncherScript, LauncherScriptVirtual};
    pub use crate::btb1::assembly_c_sharp::message_attack_boss::MessageAttackBoss;
    pub use crate::btb1::assembly_c_sharp::sound::Sound;
    pub use crate::btb1::assembly_c_sharp::tk2d_base_sprite::{tk2dBaseSprite, tk2dBaseSpriteVirtual};
    pub use crate::btb1::assembly_c_sharp::tk2d_sprite::{tk2dSprite, tk2dSpriteVirtual};
    pub use crate::btb1::assembly_c_sharp::touch_type::TouchType;
    pub use crate::btb1::assembly_c_sharp::weapon_type::WeaponType;
    pub use crate::engine::particles::ParticleSystem;
    pub use crate::engine::physics::{Collider, Collision, ForceMode, Rigidbody};
    pub use crate::engine::scene::{CompSlot, Component, GameObject, Transform};
    pub use crate::engine::{coroutine, random, scene, time, umath3};
    pub use crate::engine::{Gc, Quat, Vec2, Vec3, Vec4};
}

// ================================================================ Unity API shims

/// `GameController.instance` where the C# dereferences it (a null instance would throw there).
pub fn gcon() -> Gc<GameController> {
    GameController::instance().expect("NullReferenceException: GameController.instance")
}

/// Unity `go != null` (a destroyed GameObject compares equal to null).
pub fn alive(g: &Option<Gc<GameObject>>) -> bool {
    match g {
        Some(g) => !g.destroyed,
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
/// Unity `bodyPart != null` for a BodyPart reference (any subclass).
pub fn alive_bp(c: &Option<Gc<dyn BodyPartVirtual>>) -> bool {
    match c {
        Some(c) => !c.body_part().base.is_destroyed(),
        None => false,
    }
}

/// `go.rigidbody` (None = null).
pub fn rb(go: &Gc<GameObject>) -> Option<Gc<Rigidbody>> { go.get_component::<Rigidbody>() }
/// `go.rigidbody` where the C# dereferences it.
pub fn rbx(go: &Gc<GameObject>) -> Gc<Rigidbody> {
    go.get_component::<Rigidbody>().expect("NullReferenceException: rigidbody")
}
/// `go.collider` / `GetComponent<Collider>()` where the C# dereferences it.
pub fn colx(go: &Gc<GameObject>) -> Gc<Collider> {
    go.get_component::<Collider>().expect("NullReferenceException: collider")
}
/// `collider.enabled = v`.
pub fn set_collider_enabled(go: &Gc<GameObject>, v: bool) { colx(go).set_enabled(v); }
/// `behaviour.enabled = v` for a concrete component.
pub fn set_enabled<T: Component>(c: &Gc<T>, v: bool) {
    let d: Gc<dyn Component> = c.clone();
    scene::set_enabled(&d, v);
}

/// `GetComponent<Base>()` for a class with subclasses (`Base::dyn_from_slot`).
pub fn get_dyn<D: ?Sized>(go: &Gc<GameObject>, f: fn(&CompSlot) -> Option<Gc<D>>) -> Option<Gc<D>> {
    go.comps.iter().filter(|s| !s.c.base().is_destroyed()).find_map(|s| f(s))
}
/// `GetComponent<Base>().enabled = v` for a class with subclasses (the first matching component, as GetComponent
/// returns it).
pub fn set_dyn_enabled<D: ?Sized>(go: &Gc<GameObject>, f: fn(&CompSlot) -> Option<Gc<D>>, v: bool) {
    if let Some(s) = go.comps.iter().filter(|s| !s.c.base().is_destroyed()).find(|s| f(s).is_some()) {
        scene::set_enabled(&s.c, v);
    }
}
/// `GetComponentsInChildren<Base>()` (active objects only, this object first, depth first).
pub fn get_dyn_in_children<D: ?Sized>(go: &Gc<GameObject>, f: fn(&CompSlot) -> Option<Gc<D>>) -> Vec<Gc<D>> {
    fn walk<D: ?Sized>(g: &Gc<GameObject>, f: fn(&CompSlot) -> Option<Gc<D>>, out: &mut Vec<Gc<D>>) {
        if !g.active_in_hierarchy() { return; }
        for s in g.comps.iter() {
            if s.c.base().is_destroyed() { continue; }
            if let Some(c) = f(s) { out.push(c); }
        }
        for ch in g.transform.children.clone() { walk(&ch.game_object(), f, out); }
    }
    let mut out = Vec::new();
    walk(go, f, &mut out);
    out
}
/// `GetComponent<tk2dSprite>()` (tk2dSprite or a subclass).
pub fn sprite(go: &Gc<GameObject>) -> Option<Gc<dyn tk2dSpriteVirtual>> { get_dyn(go, tk2dSprite::dyn_from_slot) }
/// `GetComponent<BodyPart>()` (BodyPart or a subclass).
pub fn body_part(go: &Gc<GameObject>) -> Option<Gc<dyn BodyPartVirtual>> { get_dyn(go, BodyPart::dyn_from_slot) }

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
/// `AddComponent<SphereCollider>()`: Unity fits a new collider to the renderer's mesh bounds (center = the
/// bounds center, radius = the largest extent); without a mesh it keeps the defaults (0, 0.5).
pub fn add_sphere_collider(go: &Gc<GameObject>) -> Gc<Collider> {
    let (c, r) = match mesh_local_aabb(go) {
        Some((lo, hi)) => { let e = (hi - lo) * 0.5; ((lo + hi) * 0.5, e.x.max(e.y).max(e.z)) }
        None => (Vec3::ZERO, 0.5),
    };
    scene::add_component(go, Collider::new_sphere(c, r))
}
/// `AddComponent<CapsuleCollider>()` (fitted like Unity: center = mesh bounds center; radius = the larger of the
/// two extents across the longest axis, height = the full size along it, direction = that axis).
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
/// `capsuleCollider.radius/height/direction = ...`.
pub fn set_capsule(c: &Gc<Collider>, radius: f32, height: f32, direction: u8) {
    if let crate::engine::physics::ColliderShape::Capsule { center, .. } = c.shape {
        c.m().shape = crate::engine::physics::ColliderShape::Capsule { center, radius, height, direction };
    }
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
/// `Quaternion.AngleAxis(deg, axis)`.
pub fn angle_axis(deg: f32, axis: Vec3) -> Quat { umath3::angle_axis(deg, axis) }

/// `transform.position`.
pub fn pos(go: &Gc<GameObject>) -> Vec3 { go.transform.position() }
/// `transform.position = p`.
pub fn set_pos(go: &Gc<GameObject>, p: Vec3) { go.transform.m().set_position(p); }
/// `transform.rotation = q`.
pub fn set_rot(go: &Gc<GameObject>, q: Quat) { go.transform.m().set_rotation(q); }
/// `transform.Rotate(x, y, z)` (Space.Self).
pub fn rotate(t: &Gc<Transform>, e: Vec3) { t.m().rotate_euler(e); }
/// `transform.Rotate(axis, angle)` (Space.Self).
pub fn rotate_axis(t: &Gc<Transform>, axis: Vec3, angle: f32) {
    let m = t.m();
    m.local_rotation = m.local_rotation * umath3::angle_axis(angle, axis);
}
/// `transform.FindChild(name)` / `transform.Find(name)`.
pub fn find_child(t: &Gc<Transform>, name: &str) -> Option<Gc<Transform>> { t.find(name) }
/// `transform.parent = p` (Unity keeps the world pose).
pub fn set_parent(t: &Gc<Transform>, p: Option<&Gc<Transform>>) { scene::set_parent(t, p, true); }

/// `GameObject.Find(path)`: a name, or a "Root/Child/..." path (Unity 4 accepts both).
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

/// `go.renderer.enabled = v`: Unity's `renderer` is the first Renderer of any kind (MeshRenderer, the legacy
/// ParticleRenderer, ...); NullReferenceException when there is none.
pub fn renderer_set_enabled(go: &Gc<GameObject>, v: bool) {
    match crate::engine::generic::RendererRef::of(go) {
        Some(r) => r.set_enabled(v),
        None => panic!("NullReferenceException: {} has no renderer", go.name),
    }
}

/// `GetComponent<ParticleEmitter>()`.
pub fn emitter(go: &Gc<GameObject>) -> Option<Gc<uc::ParticleEmitter>> { go.get_component::<uc::ParticleEmitter>() }
/// `particleEmitter.emit = v`.
pub fn set_emit(e: &Gc<uc::ParticleEmitter>, v: bool) { e.m().emit = v; }
/// `particleEmitter.Emit()`: one burst of minEmission..maxEmission particles (engine/legacy_particles.rs).
pub fn emitter_emit(e: &Gc<uc::ParticleEmitter>) { e.emit(); }

/// `GetComponentInChildren<ParticleAnimator>().colorAnimation` (5 colours); NullReferenceException when the
/// object has no (active) ParticleAnimator, as in Unity.
pub fn particle_animator_color_animation(go: &Gc<GameObject>) -> Option<Vec<crate::engine::Vec4>> {
    let a = go.get_component_in_children::<uc::ParticleAnimator>(false).expect("NullReferenceException: ParticleAnimator");
    Some(a.get_color_animation())
}
/// `GetComponentInChildren<ParticleAnimator>().colorAnimation = colors`.
pub fn set_particle_animator_color_animation(go: &Gc<GameObject>, colors: Vec<crate::engine::Vec4>) {
    let a = go.get_component_in_children::<uc::ParticleAnimator>(false).expect("NullReferenceException: ParticleAnimator");
    a.m().set_color_animation(&colors);
}

/// `StartCoroutine("Name")`: starts `fut` (the named IEnumerator method's result) under `name` for
/// `StopCoroutine("Name")` (engine/coroutine.rs named coroutines).
pub fn start_coroutine_named(owner: &scene::Base, name: &'static str, fut: impl std::future::Future<Output = ()> + 'static) {
    coroutine::start_coroutine_named(owner, name, fut);
}
/// `StopCoroutine("Name")`: stops every coroutine this behaviour started with `StartCoroutine("Name")`.
pub fn stop_coroutine_named(owner: &scene::Base, name: &'static str) { coroutine::stop_coroutine_named(owner, name); }

/// `bodyPart.gameObject` / `bodyPart.transform` where the C# dereferences the reference.
pub fn bp_go(bp: &Option<Gc<dyn BodyPartVirtual>>) -> Gc<GameObject> {
    bp.as_ref().expect("NullReferenceException: BodyPart").body_part().base.game_object()
}
/// `Object.Destroy(component)`.
pub fn destroy_comp<T: Component>(c: &Gc<T>) { scene::destroy_component(&CompSlot::of(c)); }
/// `Object.Destroy(go.collider)` / `Object.Destroy(go.rigidbody)` on a possibly missing component (Unity
/// logs and ignores a null argument).
pub fn destroy_opt<T: Component>(c: Option<Gc<T>>) { if let Some(c) = c { destroy_comp(&c); } }

/// `Input.GetKeyDown("r")` (debug keys in the weapons): the host keyboard (PC; the Wii U has none, so never).
pub fn get_key_down(key: &str) -> bool { crate::engine::input::get_key_down_named(key) }

/// `Debug.Log` / `MonoBehaviour.print`.
pub fn print(msg: &str) { crate::info!("{msg}"); }

/// `rigidbody.AddForce(f)` (ForceMode.Force).
pub fn add_force(r: &Gc<Rigidbody>, f: Vec3) { r.add_force(f, ForceMode::Force); }
/// `rigidbody.AddTorque(t)` (ForceMode.Force).
pub fn add_torque(r: &Gc<Rigidbody>, t: Vec3) { r.add_torque(t, ForceMode::Force); }

/// `Physics.OverlapSphere(p, r)` (Unity 4 default mask: all layers).
pub fn overlap_sphere(p: Vec3, r: f32) -> Vec<Gc<Collider>> {
    physics::overlap_sphere(p, r, physics::ALL_LAYERS, physics::QueryTriggerInteraction::UseGlobal)
}

/// `GHUtility.PlaySound(AudioClip[] array, pos)` (the C# passes the array by reference; it is not changed).
pub fn play_sounds(arr: &Vec<Option<Gc<crate::engine::audio::AudioClip>>>, p: Vec3) {
    GHUtility::play_sound_1(&mut arr.clone(), p);
}

// ================================================================ WeaponScript base bodies

fn ws_go<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>) -> Gc<GameObject> { this.weapon_script().base.game_object() }

// protected virtual void Awake()
pub fn ws_awake<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    if let Some(gc) = GameController::instance() {
        if alive_c(&gc.current_boss_ref) {
            let b = gc.current_boss_ref.clone().unwrap();
            let ws = this.m().weapon_script_mut();
            ws.boss_head = b.head.clone().map(|h| { let d: Gc<dyn BodyPartVirtual> = h; d });
            ws.boss_body = b.body.clone();
        }
    }
}

// protected virtual void Start()
pub fn ws_start<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    if !this.weapon_script().last_forever {
        let t = this.weapon_script().time_to_destroy;
        coroutine::start_coroutine(&this.weapon_script().base, WeaponScript::auto_destroy_weapon(this.clone(), t));
    }
    let name = format!("{:?}", this.weapon_script().weapon_type);
    ws_go(this).m().name = name;
    this.clone().set_random_image();
    let p = this.clone().get_current_explosion_prefab();
    this.m().weapon_script_mut().prefab_explosion = p;
    ws_awake(this);
}

// protected virtual void Update()
pub fn ws_update<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    let gc = gcon();
    if !alive_bp(&this.weapon_script().boss_head) && alive_c(&gc.current_boss_ref) {
        let b = gc.current_boss_ref.clone().unwrap();
        let ws = this.m().weapon_script_mut();
        ws.boss_head = b.head.clone().map(|h| { let d: Gc<dyn BodyPartVirtual> = h; d });
        ws.boss_body = b.body.clone();
    }
}

// protected virtual void SetRandomImage()
pub fn ws_set_random_image<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    let mut num = random::value();
    let ws = this.weapon_script();
    let mut num2 = ws.random_image_percentage.len() as i32;
    if ws.random_image_restricted_by_level && ws.current_level < 2 && num2 > ws.current_level {
        num2 = ws.current_level;
    }
    for i in 0..num2 {
        let iu = i as usize;
        let pct = this.weapon_script().random_image_percentage[iu];
        if num > pct {
            num -= pct;
            continue;
        }
        let go = ws_go(this);
        let component = sprite(&go);
        let names = this.weapon_script().random_image_names.clone();
        if let Some(component) = component {
            if iu < names.len() && names[iu].trim() != "" {
                let sprite_id_by_name = tk2dBaseSprite::get_sprite_id_by_name(&component, &names[iu]);
                if sprite_id_by_name > 0 {
                    tk2dBaseSprite::set_sprite_id(&component, sprite_id_by_name);
                    let n = format!("{}_{}", go.name, names[iu]);
                    go.m().name = n;
                    this.m().weapon_script_mut().random_image_index = i;
                }
            }
        }
        if iu < this.weapon_script().random_image_critical_multiplier.len() {
            let m = this.weapon_script().random_image_critical_multiplier[iu];
            this.m().weapon_script_mut().critical_multiplier = m;
        }
        break;
    }
}

// public virtual void DestroyWeapon(bool autoDestoried)
pub fn ws_destroy_weapon<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>, _auto_destoried: bool) {
    let go = ws_go(this);
    if alive(&this.weapon_script().prefab_destroy_animation) {
        let mut position = go.transform.position();
        if this.weapon_script().destroy_animation_in_front_of_boss {
            position.z = -0.54;
        }
        gcon().instantiate_ps(this.weapon_script().prefab_destroy_animation.clone(), position, Quat::IDENTITY);
    }
    scene::destroy(&go);
}

// public virtual void InitialLaunch(Vector3 aimPosition, float force)
pub fn ws_initial_launch<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>, aim_position: Vec3, force: f32) {
    let go = ws_go(this);
    let mut zero = Vec3::ZERO;
    if v3_eq(aim_position, Vec3::ZERO) {
        let num = -0.3f32;
        let num2 = 0.3f32;
        let x = (num - num2) * random::value() + num2;
        zero = Vec3::new(x, 1.0, 0.0);
    } else {
        zero = aim_position - go.transform.position();
    }
    let force = force * this.weapon_script().initial_force;
    let r = rbx(&go);
    add_force(&r, normalized(zero) * force * r.mass);
    let rotation = look_rotation(zero, Vec3::new(0.0, 0.0, -1.0));
    set_rot(&go, zero_xy(rotation));
}

// public virtual void SetLevel(int newLevel)
pub fn ws_set_level<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>, new_level: i32) {
    this.m().weapon_script_mut().current_level = new_level;
}

// public virtual void DoExplosion(float iRadius, float iPower, float iUpwardMult, Vector3 iPosition, GameObject collisionGO)
pub fn ws_do_explosion<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_radius: f32, i_power: f32, i_upward_mult: f32, i_position: Vec3, collision_go: Option<Gc<GameObject>>) {
    let mut i_position2 = i_position;
    if this.weapon_script().destroy_animation_in_front_of_boss {
        i_position2.z = -0.7;
    }
    if alive(&this.weapon_script().prefab_explosion) {
        let game_object = gcon().instantiate_ps(this.weapon_script().prefab_explosion.clone(), i_position2, Quat::IDENTITY);
        if alive(&collision_go) && alive(&game_object) {
            set_parent(&game_object.unwrap().transform, Some(&collision_go.unwrap().transform));
        }
    }
    play_sounds(&this.weapon_script().explosion_sounds, i_position);
    let t = this.weapon_script().torque_to_others;
    WeaponScript::add_force_and_torque(this, t, i_radius, i_power, i_upward_mult, i_position);
    this.clone().add_wall_remains(i_position);
}

// public virtual void DoExplosion(float iRadius, float iPower, float iUpwardMult, Vector3 iPosition)
pub fn ws_do_explosion_1<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_radius: f32, i_power: f32, i_upward_mult: f32, i_position: Vec3) {
    this.clone().do_explosion_2(i_position);
    let t = this.weapon_script().torque_to_others;
    WeaponScript::add_force_and_torque(this, t, i_radius, i_power, i_upward_mult, i_position);
}

// public virtual void DoExplosion(Vector3 iPosition)
pub fn ws_do_explosion_2<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_position: Vec3) {
    let mut i_position2 = i_position;
    if this.weapon_script().destroy_animation_in_front_of_boss {
        i_position2.z = -0.7;
    }
    if alive(&this.weapon_script().prefab_explosion) {
        gcon().instantiate_ps(this.weapon_script().prefab_explosion.clone(), i_position2, Quat::IDENTITY);
    }
    play_sounds(&this.weapon_script().explosion_sounds, i_position);
    this.clone().add_wall_remains(i_position);
}

// protected virtual void AddWallRemains(Vector3 iPosition)
pub fn ws_add_wall_remains<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_position: Vec3) {
    let mut num = random::value();
    let n = this.weapon_script().explosion_on_wall_percentage.len();
    for i in 0..n {
        let pct = this.weapon_script().explosion_on_wall_percentage[i];
        if num > pct {
            num -= pct;
        } else {
            let walls = this.weapon_script().prefab_explosion_on_wall.clone();
            if walls.is_empty() {
                continue;
            }
            let num2 = random::range_i32(0, walls.len() as i32) as usize;
            if !alive(&walls[num2]) {
                continue;
            }
            let gc = gcon();
            let wall = gc.explosion_remains_wall.clone().expect("NullReferenceException: explosionRemainsWall");
            let position = wall.transform.position();
            let size = colx(&wall).bounds().size();
            let num3 = position.x - size.x / 2.0;
            let num4 = position.x + size.x / 2.0;
            let num5 = position.y + size.y / 2.0;
            let num6 = position.y - size.y / 2.0;
            if i_position.x > num3 && i_position.x < num4 && i_position.y > num6 && i_position.y < num5 {
                let game_object = gc.create_fruit_remains(walls[num2].clone(), Some(wall.transform.clone()), i_position, 0.8);
                if alive(&game_object) {
                    let g = game_object.unwrap();
                    let lp = g.transform.local_position;
                    g.transform.m().local_position = Vec3::new(lp.x, lp.y, 0.0);
                }
            }
        }
    }
}

// public virtual GameObject GetCurrentExplosionPrefab()
pub fn ws_get_current_explosion_prefab<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>) -> Option<Gc<GameObject>> {
    let ws = this.weapon_script();
    if ws.current_level > ws.prefab_explosion_by_level.len() as i32 || !alive(&ws.prefab_explosion_by_level[ws.current_level as usize]) {
        return ws.prefab_explosion.clone();
    }
    ws.prefab_explosion_by_level[ws.current_level as usize].clone()
}

// ================================================================ SlashWeaponScript base bodies

fn sl_go<T: SlashWeaponScriptVirtual + ?Sized>(this: &Gc<T>) -> Gc<GameObject> { this.weapon_script().base.game_object() }

// protected override void Reset() { base.Reset(); lastForever = true; }
pub fn slash_reset<T: SlashWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    this.m().weapon_script_mut().last_forever = true;
}

// protected override void Awake() { base.Awake(); slashingPS = base.gameObject.GetComponent<ParticleSystem>(); }
pub fn slash_awake<T: SlashWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    ws_awake(this);
    let p = sl_go(this).get_component::<crate::engine::particles::ParticleSystem>();
    this.m().slash_weapon_script_mut().slashing_ps = p;
}

// protected override void Start()
pub fn slash_start<T: SlashWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    ws_start(this);
    let fc = find_go("Controllers/PlaySceneController")
        .expect("NullReferenceException: Controllers/PlaySceneController")
        .get_component::<crate::btb1::assembly_c_sharp::foreground_controller::ForegroundController>();
    this.m().slash_weapon_script_mut().foreground_controller = fc;
    play_sounds(&this.weapon_script().creation_sounds, Vec3::ZERO);
}

// protected override void Update()
pub fn slash_update<T: SlashWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    let go = sl_go(this);
    let s = this.m().slash_weapon_script_mut();
    if s.explosion_cool_down_timer >= 0.0 {
        s.explosion_cool_down_timer -= time::delta_time();
    }
    if s.velocity_timer <= 0.0 {
        let sqr_magnitude = (go.transform.position() - s.last_delta_position).length_squared();
        s.current_velocity = sqr_magnitude;
        s.last_delta_position = go.transform.position();
        s.velocity_timer = s.velocity_delta;
    } else {
        s.velocity_timer -= time::delta_time();
    }
}

// protected virtual void OnTriggerEnter(Collider icollider)
pub fn slash_on_trigger_enter<T: SlashWeaponScriptVirtual + ?Sized>(this: &Gc<T>, icollider: Option<Gc<Collider>>) {
    let icollider = icollider.expect("NullReferenceException: icollider");
    let sl = this.slash_weapon_script();
    if sl.is_slashing && (sl.explosion_count < sl.maximum_explosion_times || sl.maximum_explosion_times == -1) && sl.explosion_cool_down_timer <= 0.0 {
        let game_object = icollider.game_object();
        let cd = this.slash_weapon_script().explosion_cool_down;
        this.m().slash_weapon_script_mut().explosion_cool_down_timer = cd;
        if game_object.tag == "BodyPart" || !this.slash_weapon_script().can_only_slash_boss {
            let mut velocity = icollider.attached_rigidbody().expect("NullReferenceException: rigidbody").velocity;
            let launch_speed = this.slash_weapon_script().launch_speed;
            if velocity.y <= launch_speed {
                velocity.y = launch_speed;
            } else {
                velocity.y += launch_speed;
            }
            if !rbx(&game_object).is_kinematic {
                rbx(&game_object).m().velocity = velocity;
            }
            if alive(&this.clone().get_current_explosion_prefab()) {
                let ws = this.weapon_script();
                let (r, f, u) = (ws.explosion_radius, ws.explosion_force, ws.explosion_upward_mult);
                this.clone().do_explosion_1(r, f, u, sl_go(this).transform.position());
            }
            if game_object.tag == "BodyPart" {
                play_sounds(&this.weapon_script().collide_boss_sounds, sl_go(this).transform.position());
                WeaponScript::send_boss_damage_3(this, Some(icollider.clone()));
                if game_object.name == "body" {
                    if !rbx(&game_object).is_kinematic {
                        rbx(&game_object).m().velocity = velocity * 2.0;
                    }
                } else {
                    let game_object2 = gcon().current_boss_ref.clone().expect("NullReferenceException: currentBossRef")
                        .body.clone().expect("NullReferenceException: body").body_part().base.game_object();
                    if !rbx(&game_object2).is_kinematic {
                        rbx(&game_object2).m().velocity = velocity;
                    }
                }
                if this.slash_weapon_script().show_bright_light {
                    this.slash_weapon_script().foreground_controller.clone().expect("NullReferenceException: foregroundController")
                        .show_bright_light(0.8, 0.001, 0.01, 0.001);
                }
            }
        }
    }
    icollider.set_enabled(false);
    icollider.set_enabled(true);
}

// public override void InitialLaunch(Vector3 aimPosition, float force)
pub fn slash_initial_launch<T: SlashWeaponScriptVirtual + ?Sized>(this: &Gc<T>, _aim_position: Vec3, _force: f32) {
    let transform = find_child(&sl_go(this).transform, "RedDaggerFireworks");
    if let Some(transform) = transform {
        let e = emitter(&transform.game_object());
        this.m().slash_weapon_script_mut().firework_ps = e;
    }
}

// public virtual void WeaponAction(Vector3 iTouchEndedPosition, TouchType iTouchType)
pub fn slash_weapon_action<T: SlashWeaponScriptVirtual + ?Sized>(this: &Gc<T>, i_touch_ended_position: Vec3, i_touch_type: TouchType) {
    let go = sl_go(this);
    match i_touch_type {
        TouchType::OnBegan => {
            {
                let s = this.m().slash_weapon_script_mut();
                s.start_slash_position = i_touch_ended_position;
                s.last_delta_position = i_touch_ended_position;
            }
            let mut world_pos = gcon().gh_tool.clone().expect("NullReferenceException: ghTool").get_world_pos(i_touch_ended_position.truncate());
            let off = this.slash_weapon_script().drag_offset;
            world_pos.x += off.x;
            world_pos.y += off.y;
            world_pos.z = -0.54;
            if let Some(ps) = this.slash_weapon_script().slashing_ps.clone() {
                ps.m().emission.enabled = false;
            }
            set_pos(&go, world_pos);
            this.m().slash_weapon_script_mut().last_delta_position = world_pos;
            play_sounds(&this.weapon_script().creation_sounds, world_pos);
            if let Some(f) = this.slash_weapon_script().firework_ps.clone() {
                renderer_set_enabled(&f.base.game_object(), true);
            }
        }
        TouchType::OnMoved => {
            if let Some(ps) = this.slash_weapon_script().slashing_ps.clone() {
                if !ps.is_playing() {
                    ps.play();
                }
            }
            if this.slash_weapon_script().is_slashing {
                if let Some(ps) = this.slash_weapon_script().slashing_ps.clone() {
                    ps.m().emission.enabled = true;
                }
                if let Some(f) = this.slash_weapon_script().firework_ps.clone() {
                    renderer_set_enabled(&f.base.game_object(), true);
                }
            }
            if !this.slash_weapon_script().is_slashing {
                let sqr_magnitude = (i_touch_ended_position - this.slash_weapon_script().start_slash_position).length_squared();
                if sqr_magnitude > this.slash_weapon_script().min_slash_distance {
                    this.m().slash_weapon_script_mut().is_slashing = true;
                }
            }
            let mut world_pos2 = gcon().gh_tool.clone().expect("NullReferenceException: ghTool").get_world_pos(i_touch_ended_position.truncate());
            let off = this.slash_weapon_script().drag_offset;
            world_pos2.x += off.x;
            world_pos2.y += off.y;
            world_pos2.z = -0.54;
            let cur = go.transform.position();
            set_pos(&go, cur.lerp(world_pos2, 0.5));
        }
        TouchType::OnStationary => {
            this.m().slash_weapon_script_mut().is_slashing = false;
            if let Some(f) = this.slash_weapon_script().firework_ps.clone() {
                renderer_set_enabled(&f.base.game_object(), true);
            }
        }
        TouchType::OnEnded => {
            let s = this.m().slash_weapon_script_mut();
            s.is_slashing = false;
            s.last_delta_position = Vec3::ZERO;
            set_pos(&go, Vec3::new(9999.0, 9999.0, 9999.0));
        }
        _ => {}
    }
}

// public override void DragEndedOnMenuButton()
pub fn slash_drag_ended_on_menu_button<T: SlashWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    if this.slash_weapon_script().is_slashing {
        let s = this.m().slash_weapon_script_mut();
        s.is_slashing = false;
        s.last_delta_position = Vec3::ZERO;
        set_pos(&sl_go(this), Vec3::new(9999.0, 9999.0, 9999.0));
    }
}

// ================================================================ MeleeWeaponScript base bodies

fn me_go<T: MeleeWeaponScriptVirtual + ?Sized>(this: &Gc<T>) -> Gc<GameObject> { this.weapon_script().base.game_object() }

// protected override void Awake() { base.Awake(); forceDrivingObject = base.gameObject; }
pub fn melee_awake<T: MeleeWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    ws_awake(this);
    let go = me_go(this);
    this.m().melee_weapon_script_mut().force_driving_object = Some(go);
}

// protected override void Start() { base.Start(); }
pub fn melee_start<T: MeleeWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    ws_start(this);
}

// protected override void Update()
pub fn melee_update<T: MeleeWeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    ws_update(this);
    let go = me_go(this);
    let dragging = this.melee_weapon_script().dragger.as_ref().filter(|d| !d.gh_draggable_object().base.is_destroyed()).map(|d| d.gh_draggable_object().is_being_dragged);
    let m = this.melee_weapon_script();
    if m.swing_cd_timer <= 0.0 && dragging.is_some() && dragging == Some(true) && m.all_sound_swing.len() > 0 {
        let fdo = m.force_driving_object.clone().expect("NullReferenceException: forceDrivingObject");
        let sqr_magnitude = rbx(&fdo).velocity.length_squared();
        if sqr_magnitude >= this.melee_weapon_script().min_swing_velocity {
            GHUtility::play_sound_6(this.melee_weapon_script().all_sound_swing[0].clone(), go.transform.position());
            let cd = this.melee_weapon_script().swing_sound_cool_down;
            this.m().melee_weapon_script_mut().swing_cd_timer = cd;
        }
    } else {
        this.m().melee_weapon_script_mut().swing_cd_timer -= time::delta_time();
    }
    if this.melee_weapon_script().explosion_cool_down_timer >= 0.0 {
        this.m().melee_weapon_script_mut().explosion_cool_down_timer -= time::delta_time();
    }
    if alive_c(&this.melee_weapon_script().wall_collider) {
        let dragged = this.melee_weapon_script().dragger.clone().expect("NullReferenceException: dragger").gh_draggable_object().is_being_dragged;
        this.melee_weapon_script().wall_collider.clone().unwrap().set_enabled(!dragged);
    }
}

// public override void InitialLaunch(Vector3 aimPosition, float force)
pub fn melee_initial_launch<T: MeleeWeaponScriptVirtual + ?Sized>(this: &Gc<T>, _aim_position: Vec3, force: f32) {
    let go = me_go(this);
    let aim_position = Vec3::new(0.0, 1.0, 0.0);
    let r = rbx(&go);
    add_force(&r, normalized(aim_position) * force * r.mass);
    let rotation = look_rotation(aim_position, Vec3::new(0.0, 0.0, -1.0));
    set_rot(&go, zero_xy(rotation));
    play_sounds(&this.weapon_script().creation_sounds, go.transform.position());
}

// protected override void OnCollisionEnter(Collision collision)
pub fn melee_on_collision_enter<T: MeleeWeaponScriptVirtual + ?Sized>(this: &Gc<T>, collision: &crate::engine::physics::Collision) {
    let m = this.melee_weapon_script();
    let dragger_alive = m.dragger.as_ref().map_or(false, |d| !d.gh_draggable_object().base.is_destroyed());
    let dragged = m.dragger.as_ref().map(|d| d.gh_draggable_object().is_being_dragged).unwrap_or(false);
    if (m.explosion_count >= m.maximum_explosion_times && m.maximum_explosion_times != -1)
        || !(m.explosion_cool_down_timer <= 0.0)
        || (dragger_alive && !dragged && m.only_explode_on_dragged)
    {
        return;
    }
    let sqr_magnitude = collision.relative_velocity.length_squared();
    if sqr_magnitude >= this.melee_weapon_script().velocity_to_explode && collision.game_object.tag == "BodyPart" {
        if dragger_alive && dragged {
            WeaponScript::send_boss_damage_2(this, collision);
        } else {
            let component = body_part(&collision.game_object);
            let ws = this.weapon_script();
            let cl = ws.current_level as usize;
            MessageAttackBoss::new(component, ws.damage[cl], ws.weapon_type, ws.wound_type, ws.coins_per_hit[cl] * 0.4, ws.critical_multiplier);
        }
        let go = me_go(this);
        play_sounds(&this.weapon_script().collide_boss_sounds, go.transform.position());
        let ws = this.weapon_script();
        let (r, f, u) = (ws.explosion_radius, ws.explosion_force, ws.explosion_upward_mult);
        this.clone().do_explosion_1(r, f, u, go.transform.position());
        let cd = this.melee_weapon_script().explosion_cool_down;
        let m = this.m().melee_weapon_script_mut();
        m.explosion_cool_down_timer = cd;
        m.explosion_count += 1;
    }
}

// ================================================================ LauncherScript base bodies

// protected virtual void Start()
pub fn launcher_start<T: LauncherScriptVirtual + ?Sized>(this: &Gc<T>) {
    let lvl = LauncherScript::current_level(this);
    let a = this.launcher_script().ammo[lvl as usize];
    this.m().launcher_script_mut().ammo_remain = a;
    let go = this.launcher_script().base.game_object();
    let transform = find_child(&go.transform, "GunFirePS1");
    if let Some(transform) = transform {
        let pe: Vec<Option<Gc<uc::ParticleEmitter>>> = transform.game_object().get_components_in_children::<uc::ParticleEmitter>(false).into_iter().map(Some).collect();
        this.m().launcher_script_mut().gun_fire_pe = pe;
    }
}

// protected virtual void Update()
pub fn launcher_update<T: LauncherScriptVirtual + ?Sized>(this: &Gc<T>) {
    let l = this.m().launcher_script_mut();
    if l.ammo_reload_timer > 0.0 {
        l.ammo_reload_timer -= time::delta_time();
    }
}

// public virtual bool IsReloadingAmmo()
pub fn launcher_is_reloading_ammo<T: LauncherScriptVirtual + ?Sized>(this: &Gc<T>) -> bool {
    let lvl = LauncherScript::current_level(this);
    if this.launcher_script().ammo[lvl as usize] == -1 {
        return false;
    }
    this.launcher_script().ammo_reload_timer > 0.0
}

// public virtual bool DecrementAmmoAndReload()
pub fn launcher_decrement_ammo_and_reload<T: LauncherScriptVirtual + ?Sized>(this: &Gc<T>) -> bool {
    if this.launcher_script().ammo_remain <= 1 {
        let lvl = LauncherScript::current_level(this) as usize;
        let (a, t) = (this.launcher_script().ammo[lvl], this.launcher_script().ammo_reload_time[lvl]);
        let l = this.m().launcher_script_mut();
        l.ammo_remain = a;
        l.ammo_reload_timer = t;
        coroutine::start_coroutine(&this.launcher_script().base, LauncherScript::wait_and_play_reload_sound(this.clone()));
        return true;
    }
    this.m().launcher_script_mut().ammo_remain -= 1;
    false
}

// public virtual void FireLauncherAction()
pub fn launcher_fire_launcher_action<T: LauncherScriptVirtual + ?Sized>(this: &Gc<T>) {
    let arr = this.launcher_script().gun_fire_pe.clone();
    if arr.is_empty() {
        // PORT: C# `gunFirePE == null` (never assigned when there is no GunFirePS1 child) = empty here.
        return;
    }
    for particle_emitter in arr.iter() {
        if alive_c(particle_emitter) {
            emitter_emit(particle_emitter.as_ref().unwrap());
        }
    }
}
