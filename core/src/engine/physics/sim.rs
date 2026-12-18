//! The physics scene: Rapier world, component registry, Unity <-> Rapier sync, the step, and the
//! collision/trigger messages. Engine code (not a game object), so it works on `&mut Phys` directly;
//! no borrow is held while script messages run.

use super::conv::*;
use super::joints::{self, JointRef};
use super::{
    constraints, Bounds, Collider, ColliderShape, Collision, CollisionDetectionMode, ContactPoint, ForceMode,
    PhysicMaterial, PhysicMaterialCombine, Rigidbody,
};
use crate::engine::gc::Gc;
use crate::engine::scene::{Component, GameObject, MSG_COLLISION, MSG_TRIGGER};
use crate::engine::time;
use glam::{Mat3, Quat, Vec3};
use rapier3d::dynamics::{CoefficientCombineRule, LockedAxes, RigidBodyBuilder, RigidBodyHandle, RigidBodyType};
use rapier3d::geometry::{
    ActiveCollisionTypes, ColliderBuilder, ColliderHandle, Group, InteractionGroups, InteractionTestMode, SharedShape,
    SolverFlags,
};
use rapier3d::parry::mass_properties::MassProperties;
use rapier3d::pipeline::{ActiveHooks, PairFilterContext, PhysicsHooks, PhysicsWorld};
use std::cell::RefCell;
use std::collections::{HashMap, HashSet};

// ------------------------------------------------------------------ settings

/// Physics settings (ProjectSettings/DynamicsManager.asset of the game).
#[derive(Clone)]
pub(crate) struct Settings {
    pub gravity: Vec3,
    pub bounce_threshold: f32,
    pub sleep_threshold: f32,
    pub default_solver_iterations: i32,
    /// Rapier substeps per fixed step (Rapier's `num_solver_iterations`); Unity's 15 PhysX iterations are
    /// far stiffer per iteration than Rapier's, see PIECE.md.
    pub substeps: usize,
    pub queries_hit_backfaces: bool,
    pub queries_hit_triggers: bool,
    /// Unity 4 (PhysX 2.8) sleep velocities: m_SleepVelocity / m_SleepAngularVelocity. 0 = use
    /// `sleep_threshold` (Unity 5+ mass-normalized energy) instead.
    pub sleep_velocity: f32,
    pub sleep_angular_velocity: f32,
    /// Default Rigidbody.maxAngularVelocity (m_MaxAngularVelocity), radians per second.
    pub max_angular_velocity: f32,
    /// Unity 4 (PhysX 2.8): Joint.breakForce / breakTorque are the largest impulse per step the joint takes
    /// (NxJoint::setBreakable uses the values "directly as ... the maximum impulse"), not a force. Set from
    /// the project settings: a Unity 4 DynamicsManager (m_SleepVelocity) means PhysX 2.8.
    pub break_limits_are_impulses: bool,
}

impl Default for Settings {
    fn default() -> Self {
        Settings {
            gravity: Vec3::new(0.0, -20.0, 0.0),
            bounce_threshold: 2.0,
            sleep_threshold: 0.005,
            default_solver_iterations: 15,
            substeps: 4,
            queries_hit_backfaces: false,
            queries_hit_triggers: false,
            sleep_velocity: 0.0,
            sleep_angular_velocity: 0.0,
            max_angular_velocity: 7.0,
            break_limits_are_impulses: false,
        }
    }
}

/// A game's ProjectSettings/DynamicsManager.asset (PhysicsManager) values.
#[derive(Clone, Debug, PartialEq)]
pub struct ProjectPhysics {
    pub gravity: Vec3,
    pub bounce_threshold: f32,
    /// Unity 4: m_SleepVelocity / m_SleepAngularVelocity (None on Unity 5+ projects).
    pub sleep_velocity: Option<(f32, f32)>,
    /// Unity 5+: m_SleepThreshold.
    pub sleep_threshold: Option<f32>,
    pub max_angular_velocity: f32,
    pub solver_iterations: i32,
    pub raycasts_hit_triggers: bool,
    /// m_LayerCollisionMatrix as hex text (32 little-endian u32 rows).
    pub layer_collision_matrix: String,
}

impl ProjectPhysics {
    /// From the PhysicsManager field tree of DynamicsManager.asset (as the converter packs it).
    pub fn from_value(v: &crate::engine::assets::Value) -> ProjectPhysics {
        let has = |k: &str| v.has(k);
        ProjectPhysics {
            gravity: v.get("m_Gravity").vec3(),
            bounce_threshold: v.get("m_BounceThreshold").f32(),
            sleep_velocity: if has("m_SleepVelocity") { Some((v.get("m_SleepVelocity").f32(), v.get("m_SleepAngularVelocity").f32())) } else { None },
            sleep_threshold: if has("m_SleepThreshold") { Some(v.get("m_SleepThreshold").f32()) } else { None },
            max_angular_velocity: if has("m_MaxAngularVelocity") { v.get("m_MaxAngularVelocity").f32() } else if has("m_DefaultMaxAngularSpeed") { v.get("m_DefaultMaxAngularSpeed").f32() } else { 7.0 },
            solver_iterations: if has("m_SolverIterationCount") { v.get("m_SolverIterationCount").i32() } else { v.get("m_DefaultSolverIterations").i32().max(1) },
            raycasts_hit_triggers: if has("m_RaycastsHitTriggers") { v.get("m_RaycastsHitTriggers").bool() } else { v.get("m_QueriesHitTriggers").bool() },
            layer_collision_matrix: v.get("m_LayerCollisionMatrix").str(),
        }
    }
}

/// Applies a game's physics settings (call before its first scene loads, so new Rigidbodies take the
/// defaults). Rapier substeps are not a Unity setting and stay as they are.
pub fn apply_project_settings(s: &ProjectPhysics) {
    let ph = phys();
    let p = ph.m();
    p.settings.gravity = s.gravity;
    p.settings.bounce_threshold = s.bounce_threshold;
    match s.sleep_velocity {
        Some((lin, ang)) => {
            p.settings.sleep_velocity = lin;
            p.settings.sleep_angular_velocity = ang;
            // The Unity 5 energy equivalent for code that reads Physics.sleepThreshold.
            p.settings.sleep_threshold = 0.5 * lin * lin;
            p.settings.break_limits_are_impulses = true;
        }
        None => {
            p.settings.sleep_velocity = 0.0;
            p.settings.sleep_angular_velocity = 0.0;
            p.settings.break_limits_are_impulses = false;
        }
    }
    if let Some(t) = s.sleep_threshold { p.settings.sleep_threshold = t; }
    p.settings.max_angular_velocity = s.max_angular_velocity;
    p.settings.default_solver_iterations = s.solver_iterations.max(1);
    p.settings.queries_hit_triggers = s.raycasts_hit_triggers;
    if !s.layer_collision_matrix.is_empty() {
        p.layer_mask = parse_layer_matrix(&s.layer_collision_matrix);
        p.groups_gen += 1;
    }
}

/// Unity 4 `Physics.sleepVelocity` / `sleepAngularVelocity`.
pub fn sleep_velocity() -> f32 { phys().settings.sleep_velocity }
pub fn set_sleep_velocity(v: f32) { phys().m().settings.sleep_velocity = v; }
pub fn sleep_angular_velocity() -> f32 { phys().settings.sleep_angular_velocity }
pub fn set_sleep_angular_velocity(v: f32) { phys().m().settings.sleep_angular_velocity = v; }
/// `Physics.maxAngularVelocity` (Unity 4: the default for new Rigidbodies).
pub fn max_angular_velocity() -> f32 { phys().settings.max_angular_velocity }
pub fn set_max_angular_velocity(v: f32) { phys().m().settings.max_angular_velocity = v; }

/// m_LayerCollisionMatrix from DynamicsManager.asset: 32 little-endian u32, bit j of row i = layers i and j
/// collide.
const LAYER_MATRIX_HEX: &str = "ff6fee8fff6fee8fff6fee8fffffffffff6fee8fff6fee8fffffffffffffffffff7fef8fff6ffe8fff6fee8fff6fee8fc821e08fff7fee8fff6fee8fc880e08fc801e08fff6fe68fff6fee8fff6fec8fc802e08fffffffffffffffffffffffffffffffffffffffffffffffffffffffffc800e00fc800e02fc800e08fffffffcf";

pub(crate) fn parse_layer_matrix(hex: &str) -> [u32; 32] {
    let mut m = [!0u32; 32];
    let b = hex.as_bytes();
    let nib = |c: u8| -> u32 { (c as char).to_digit(16).unwrap_or(15) };
    for (i, row) in m.iter_mut().enumerate() {
        if b.len() < (i + 1) * 8 { break; }
        let mut v = 0u32;
        for k in 0..4 {
            let byte = nib(b[i * 8 + k * 2]) << 4 | nib(b[i * 8 + k * 2 + 1]);
            v |= byte << (8 * k);
        }
        *row = v;
    }
    m
}

// ------------------------------------------------------------------ component state

#[derive(Clone, Copy, PartialEq, Debug)]
pub(crate) struct RbApplied {
    kinematic: bool,
    drag: f32,
    angular_drag: f32,
    gravity: bool,
    constraints: u32,
    ccd: CollisionDetectionMode,
    iterations: i32,
    sleep: f32,
    sleep_vel: (f32, f32),
    detect: bool,
}

#[derive(Clone, Copy, PartialEq, Debug)]
pub(crate) struct MassKey {
    mass: f32,
    com: Option<Vec3>,
    inertia: Option<Vec3>,
    inertia_rot: Quat,
    col_gen: u32,
    /// The rotation freezes (they set the frozen axes' inertia, see sync_mass).
    rot_freeze: u32,
}

#[derive(Default)]
pub(crate) struct RbState {
    pub id: u32,
    pub handle: Option<RigidBodyHandle>,
    pub registered: bool,
    /// World pose last read from / written to the transform.
    pub w_pos: Vec3,
    pub w_rot: Quat,
    /// Pose before the last physics step (render interpolation, see interpolate_for_render).
    pub prev_pose: Option<(Vec3, Quat)>,
    /// Velocity last written to the component fields.
    pub w_vel: Vec3,
    pub w_angvel: Vec3,
    /// Velocities just before the last step (for Collision.relativeVelocity).
    pub pre_vel: Vec3,
    pub pre_angvel: Vec3,
    pub scale: Vec3,
    // Accumulated AddForce/AddTorque by mode: force, acceleration, impulse, velocity change.
    pub f: [Vec3; 4],
    pub t: [Vec3; 4],
    pub forces: bool,
    pub move_pos: Option<Vec3>,
    pub move_rot: Option<Quat>,
    pub sleep_req: bool,
    pub wake_req: bool,
    applied: Option<RbApplied>,
    mass_key: Option<MassKey>,
    pub col_gen: u32,
    pub depth: u32,
    pub auto_com: Vec3,
    pub auto_inertia: Vec3,
}

#[derive(Clone, PartialEq, Debug)]
struct ShapeKey {
    shape: ColliderShape,
    scale: Vec3,
    mesh: usize,
    mesh_len: (usize, usize),
    convex: bool,
}

#[derive(Clone, Copy, PartialEq, Debug)]
struct MatKey {
    friction: f32,
    /// PhysicMaterial.staticFriction (see Hooks::modify_solver_contacts).
    sfric: f32,
    bounce: f32,
    fc: PhysicMaterialCombine,
    bc: PhysicMaterialCombine,
}

#[derive(Default)]
pub(crate) struct ColState {
    pub id: u32,
    pub handle: Option<ColliderHandle>,
    pub registered: bool,
    pub body: Option<Gc<Rigidbody>>,
    attach_parent: usize,
    shape_key: Option<ShapeKey>,
    /// The built shape and its offset inside the collider's transform (center, capsule axis).
    pub shape: Option<SharedShape>,
    pub offset: Vec3,
    /// Pose relative to the body (or world pose for static colliders), offset included.
    rel: Option<(Vec3, Quat)>,
    mat: Option<MatKey>,
    layer: i32,
    trigger: bool,
    groups_gen: u32,
    enabled_in_rapier: bool,
    pub ignore_count: u32,
    /// Bit 0: pair filter hooks (ignore list), bit 1: the static friction contact hook.
    hooks_applied: u8,
}

// ------------------------------------------------------------------ the scene

pub(crate) struct Phys {
    pub w: PhysicsWorld,
    /// Fixed body for joints without connectedBody (Unity: attached to the world).
    pub ground: RigidBodyHandle,
    pub bodies: Vec<Gc<Rigidbody>>,
    pub colliders: Vec<Gc<Collider>>,
    pub joints: Vec<JointRef>,
    pub col_by_id: HashMap<u32, Gc<Collider>>,
    next_id: u32,
    order_dirty: bool,
    attach_dirty: bool,
    pub structure_dirty: bool,
    pub ignore: HashSet<(u32, u32)>,
    pub layer_mask: [u32; 32],
    groups_gen: u32,
    touching: HashSet<(u32, u32)>,
    triggers: HashSet<(u32, u32)>,
    pub settings: Settings,
    default_material: PhysicMaterial,
    pub stats: PhysicsStats,
    in_step: bool,
}

/// Counts for performance reports.
#[derive(Clone, Copy, Default, Debug)]
pub struct PhysicsStats {
    pub bodies: usize,
    pub awake_bodies: usize,
    pub colliders: usize,
    pub joints: usize,
    pub rapier_joints: usize,
    pub contact_pairs: usize,
    pub steps: u64,
    /// Wall time of the last step() (sync + Rapier + write-back, without the messages), from the host
    /// clock (0 in native tests, which time it themselves).
    pub last_step_ms: f32,
    pub avg_step_ms: f32,
}

impl Phys {
    fn new() -> Self {
        let mut w = PhysicsWorld::default();
        if std::env::var("JG_BOOT").unwrap_or_default().contains("norecycle") { w.integration_parameters.contact_recycling = false; crate::info!("TEMPDBG contact_recycling off"); }
        if std::env::var("JG_BOOT").unwrap_or_default().contains("nocluster") { w.integration_parameters.contact_clustering = false; crate::info!("TEMPDBG contact_clustering off"); }
        let ground = w.insert_body(RigidBodyBuilder::fixed());
        Phys {
            w,
            ground,
            bodies: Vec::new(),
            colliders: Vec::new(),
            joints: Vec::new(),
            col_by_id: HashMap::new(),
            next_id: 1,
            order_dirty: true,
            attach_dirty: true,
            structure_dirty: true,
            ignore: HashSet::new(),
            layer_mask: parse_layer_matrix(LAYER_MATRIX_HEX),
            groups_gen: 1,
            touching: HashSet::new(),
            triggers: HashSet::new(),
            settings: Settings::default(),
            default_material: PhysicMaterial::default(),
            stats: PhysicsStats::default(),
            in_step: false,
        }
    }
    fn new_id(&mut self) -> u32 {
        let id = self.next_id;
        self.next_id += 1;
        id
    }
}

thread_local! {
    static PHYS: RefCell<Option<Gc<Phys>>> = const { RefCell::new(None) };
}

/// DEBUG (examples/btb2_probe.rs): the Rapier state of every body on objects named `name`.
pub fn debug_body(name: &str) -> String {
    let ph = phys();
    let p = ph.m();
    let mut out = String::new();
    for r in &p.bodies {
        let go = r.base.game_object();
        if go.name != name { continue; }
        match r.st.handle.and_then(|h| p.w.bodies.get(h)) {
            Some(b) => out += &format!("[{:?} pos ({:.3},{:.3}) v ({:.2},{:.2}) w {:.2} sleep {} m {:.1} cols {} locked {:?} unity_v ({:.2},{:.2}) kin {}] ",
                b.body_type(), b.translation().x, b.translation().y, b.linvel().x, b.linvel().y, b.angvel().z, b.is_sleeping(), b.mass(), b.colliders().len(), b.locked_axes(), r.velocity.x, r.velocity.y, r.is_kinematic),
            None => out += "[no body] ",
        }
        if let Some(h) = r.st.handle {
            for (h1, h2, _jh, _j) in p.w.impulse_joints.attached_joints(h) {
                let other = if h1 == h { h2 } else { h1 };
                let on = p.bodies.iter().find(|x| x.st.handle == Some(other)).map(|x| x.base.game_object().name.clone()).unwrap_or_else(|| "?".into());
                let op = p.w.bodies.get(other).map(|b| (b.translation().x, b.translation().y)).unwrap_or((0.0, 0.0));
                out += &format!("<joint to '{}' at ({:.2},{:.2})> ", on, op.0, op.1);
                let (b1, b2) = (p.w.bodies.get(h1), p.w.bodies.get(h2));
                if let (Some(b1), Some(b2)) = (b1, b2) {
                    let a1 = b1.position() * _j.data.local_frame1;
                    let a2 = b2.position() * _j.data.local_frame2;
                    out += &format!("<anchors ({:.2},{:.2}) ({:.2},{:.2}) locked {:?} limits {:?} motors {:?}> ", a1.translation.x, a1.translation.y, a2.translation.x, a2.translation.y, _j.data.locked_axes, _j.data.limit_axes, _j.data.motor_axes);
                }
            }
            if let Some(b) = p.w.bodies.get(h) {
                for &ch in b.colliders() {
                    for pair in p.w.narrow_phase.contact_pairs_with(ch) {
                        if !pair.has_any_active_contact() { continue; }
                        let other = if pair.collider1 == ch { pair.collider2 } else { pair.collider1 };
                        let oname = p.colliders.iter().find(|c| c.st.handle == Some(other)).map(|c| c.base.game_object().name.clone()).unwrap_or_else(|| "?".into());
                        let depth = pair.manifolds().iter().flat_map(|m| m.points.iter()).map(|pt| pt.dist).fold(f32::INFINITY, f32::min);
                        out += &format!("<contact '{}' dist {:.3}> ", oname, depth);
                    }
                }
            }
        }
    }
    out
}

pub(crate) fn phys() -> Gc<Phys> {
    PHYS.with(|p| p.borrow_mut().get_or_insert_with(|| Gc::new(Phys::new())).clone())
}

pub(crate) fn collider_id(c: &Gc<Collider>) -> u32 {
    let mut c = c.clone();
    if c.st.id == 0 {
        let mut p = phys();
        c.st.id = p.new_id();
    }
    c.st.id
}

// ------------------------------------------------------------------ public Physics.* settings

pub fn gravity() -> Vec3 { phys().settings.gravity }
pub fn set_gravity(g: Vec3) { phys().m().settings.gravity = g; }
pub fn bounce_threshold() -> f32 { phys().settings.bounce_threshold }
pub fn set_bounce_threshold(v: f32) { phys().m().settings.bounce_threshold = v; }
pub fn sleep_threshold() -> f32 { phys().settings.sleep_threshold }
pub fn set_sleep_threshold(v: f32) { phys().m().settings.sleep_threshold = v; }
pub fn default_solver_iterations() -> i32 { phys().settings.default_solver_iterations }
pub fn set_default_solver_iterations(v: i32) { phys().m().settings.default_solver_iterations = v; }
pub fn queries_hit_backfaces() -> bool { phys().settings.queries_hit_backfaces }
/// Forces the collider's Rapier shape to be rebuilt at the next sync.
pub(crate) fn invalidate_shape(c: &mut Collider) { c.st.shape_key = None; }
pub fn set_queries_hit_backfaces(v: bool) { phys().m().settings.queries_hit_backfaces = v; }
pub fn queries_hit_triggers() -> bool { phys().settings.queries_hit_triggers }
pub fn set_queries_hit_triggers(v: bool) { phys().m().settings.queries_hit_triggers = v; }
/// Rapier substeps per fixed step (not a Unity setting; the cost/quality knob for the Wii U).
pub fn solver_substeps() -> usize { phys().settings.substeps }
pub fn set_solver_substeps(n: usize) { phys().m().settings.substeps = n.max(1); }
pub fn stats() -> PhysicsStats { phys().stats }

/// `Physics.IgnoreCollision(a, b, ignore)`.
pub fn ignore_collision(a: &Gc<Collider>, b: &Gc<Collider>, ignore: bool) {
    let (ia, ib) = (collider_id(a), collider_id(b));
    let key = (ia.min(ib), ia.max(ib));
    let mut p = phys();
    let changed = if ignore { p.ignore.insert(key) } else { p.ignore.remove(&key) };
    {
        let f = crate::engine::time::frame_count();
        if (5150..=5170).contains(&f) && !ignore {
            crate::info!("TEMPDBG f{f} unignore '{}' '{}' changed {}", a.base.game_object().name, b.base.game_object().name, changed);
        }
    }
    if changed {
        for c in [a, b] {
            let mut c = c.clone();
            if ignore { c.st.ignore_count += 1 } else { c.st.ignore_count = c.st.ignore_count.saturating_sub(1) }
        }
    }
}
pub fn get_ignore_collision(a: &Gc<Collider>, b: &Gc<Collider>) -> bool {
    let (ia, ib) = (collider_id(a), collider_id(b));
    phys().ignore.contains(&(ia.min(ib), ia.max(ib)))
}
/// `Physics.IgnoreLayerCollision(l1, l2, ignore)`.
pub fn ignore_layer_collision(l1: i32, l2: i32, ignore: bool) {
    let mut p = phys();
    let (a, b) = ((l1 & 31) as usize, (l2 & 31) as usize);
    if ignore {
        p.layer_mask[a] &= !(1 << b);
        p.layer_mask[b] &= !(1 << a);
    } else {
        p.layer_mask[a] |= 1 << b;
        p.layer_mask[b] |= 1 << a;
    }
    p.groups_gen += 1;
}
pub fn get_ignore_layer_collision(l1: i32, l2: i32) -> bool {
    phys().layer_mask[(l1 & 31) as usize] & (1 << (l2 & 31)) == 0
}
/// The collision mask of a layer (`Physics.GetLayerCollisionMask`).
pub fn layer_collision_mask(layer: i32) -> u32 { phys().layer_mask[(layer & 31) as usize] }

// ------------------------------------------------------------------ registration

pub(crate) fn register_body(rb: &Gc<Rigidbody>) {
    let mut p = phys();
    let mut r = rb.clone();
    if r.st.registered { return; }
    if r.st.id == 0 { r.st.id = p.new_id(); }
    r.st.registered = true;
    p.bodies.push(rb.clone());
    p.order_dirty = true;
    p.attach_dirty = true;
    p.structure_dirty = true;
}

pub(crate) fn unregister_body(rb: &Gc<Rigidbody>) {
    let mut p = phys();
    let mut r = rb.clone();
    if !r.st.registered { return; }
    r.st.registered = false;
    p.bodies.retain(|b| !Gc::ptr_eq(b, rb));
    if let Some(h) = r.st.handle.take() {
        // Its colliders go with it; they are re-created (static or on another body) at the next sync.
        let f = crate::engine::time::frame_count(); let bt = std::env::var("JG_BOOT").unwrap_or_default();
        if f >= 5150 && bt.contains("lorphan") { crate::info!("TEMPDBG f{f} orphan body {}", r.base.game_object().name); } else { if f >= 5150 && bt.contains("lkeepbody") { let cs: Vec<_> = p.w.bodies[h].colliders().to_vec(); for c in cs { p.w.remove_collider(c); } let js: Vec<_> = p.w.impulse_joints.attached_joints(h).map(|x| x.2).collect(); for j in js { p.w.impulse_joints.remove(j, true); } crate::info!("TEMPDBG f{f} keepbody"); } else if bt.contains("ljfirst") { let js: Vec<_> = p.w.impulse_joints.attached_joints(h).map(|x| x.2).collect(); for j in js { p.w.impulse_joints.remove(j, true); } } if !(f >= 5150 && bt.contains("lkeepbody")) { p.w.remove_body_with_colliders(h, true); } }
        for c in p.colliders.iter() {
            if c.st.body.as_ref().is_some_and(|b| Gc::ptr_eq(b, rb)) {
                let mut c = c.clone();
                c.st.handle = None;
                c.st.body = None;
                c.st.rel = None;
            }
        }
    }
    r.st.applied = None;
    r.st.mass_key = None;
    p.attach_dirty = true;
    p.structure_dirty = true;
}

/// Debug: the registration state of every collider on GameObjects named `name`.
pub fn debug_collider(name: &str) -> String {
    let p = phys();
    let mut out = String::new();
    for c in p.colliders.iter() {
        let go = c.base.game_object();
        if go.name != name { continue; }
        out += &format!("[registered {} enabled {} enabled_called {} awoken {} go_active {} handle {}] ", c.st.registered, c.base.enabled, c.base.enabled_called, c.base.awoken, go.active_in_hierarchy(), c.st.handle.is_some());
    }
    if out.is_empty() { out = "not in the registered list".into(); }
    out
}

pub(crate) fn register_collider(c: &Gc<Collider>) {
    collider_id(c);
    #[cfg(not(target_arch = "wasm32"))]
    if std::env::var("PROBE_REGCOL").is_ok_and(|n| n == c.base.game_object().name) {
        println!("      register_collider f{} '{}' enabled {} go_active {}\n{}", crate::engine::time::frame_count(), c.base.game_object().name, c.base.enabled, c.base.game_object().active_in_hierarchy(), std::backtrace::Backtrace::force_capture());
    }
    let mut p = phys();
    let mut cm = c.clone();
    if cm.st.registered { return; }
    cm.st.registered = true;
    p.colliders.push(c.clone());
    p.col_by_id.insert(cm.st.id, c.clone());
    p.structure_dirty = true;
}

pub(crate) fn unregister_collider(c: &Gc<Collider>) {
    let mut p = phys();
    let mut cm = c.clone();
    if !cm.st.registered { return; }
    cm.st.registered = false;
    p.colliders.retain(|x| !Gc::ptr_eq(x, c));
    p.col_by_id.remove(&cm.st.id);
    if let Some(h) = cm.st.handle.take() {
        p.w.remove_collider(h);
    }
    if let Some(mut b) = cm.st.body.take() { b.st.col_gen += 1; }
    // Look the Rigidbody up again when it comes back: sync_colliders only does when the parent changed, so
    // `enabled = false; enabled = true` (ScytheWeaponScript.OnTriggerEnter on what it hits) re-added the collider
    // as a static one and left the boss's body with none: it fell through the floor (user, 2026-12-16; the boss
    // diag logged the free fall twice, both with the Scythe).
    cm.st.attach_parent = usize::MAX;
    cm.st.rel = None;
    cm.st.mat = None;
    p.structure_dirty = true;
}

pub(crate) fn register_joint(j: JointRef) {
    let mut p = phys();
    if p.joints.iter().any(|x| x.same(&j)) { return; }
    p.joints.push(j);
}

pub(crate) fn unregister_joint(j: &JointRef) {
    let p = phys();
    let pp = p.m();
    if let Some(i) = pp.joints.iter().position(|x| x.same(j)) {
        let jr = pp.joints.remove(i);
        joints::remove_rapier(pp, &jr);
    }
}

// ------------------------------------------------------------------ Rigidbody API helpers

pub(crate) fn add_force(rb: &Gc<Rigidbody>, f: Vec3, mode: ForceMode) {
    #[cfg(not(target_arch = "wasm32"))]
    if std::env::var("PROBE_FORCE").is_ok() { println!("      force f{} {} {:?} {:?}", time::frame_count(), rb.base.game_object().name, f, mode); }
    // PORT: PhysX (Unity) rejects a non-finite force ("Rigidbody.AddForce: force is not valid") and keeps going;
    // passing it on would make Rapier quarantine (disable) the body for good: the BTB1/BTB2 "gun freezes the boss".
    if !f.is_finite() { warn_not_finite(rb, "AddForce", f); return; }
    let r = rb.m();
    let i = mode_index(mode);
    r.st.f[i] += f;
    r.st.forces = true;
}
/// Unity's console error for a rejected non-finite physics value (the first few per kind, then quiet).
fn warn_not_finite(rb: &Gc<Rigidbody>, what: &str, v: Vec3) {
    thread_local! { static N: core::cell::Cell<u32> = const { core::cell::Cell::new(0) }; }
    let n = N.with(|c| { let n = c.get(); c.set(n + 1); n });
    if n < 20 { crate::warn!("{what} on '{}' is not valid ({v:?}): ignored, as Unity does", rb.base.game_object().name); }
}
pub(crate) fn add_torque(rb: &Gc<Rigidbody>, t: Vec3, mode: ForceMode) {
    if !t.is_finite() { warn_not_finite(rb, "AddTorque", t); return; }
    let r = rb.m();
    let i = mode_index(mode);
    r.st.t[i] += t;
    r.st.forces = true;
}
fn mode_index(m: ForceMode) -> usize {
    match m { ForceMode::Force => 0, ForceMode::Acceleration => 1, ForceMode::Impulse => 2, ForceMode::VelocityChange => 3 }
}

pub(crate) fn sleep(rb: &Gc<Rigidbody>) {
    let r = rb.m();
    r.st.sleep_req = true;
    r.st.wake_req = false;
    r.velocity = Vec3::ZERO;
    r.angular_velocity = Vec3::ZERO;
    if let Some(h) = r.st.handle {
        let mut p = phys();
        if let Some(b) = p.w.bodies.get_mut(h) { b.sleep(); }
        r.st.sleep_req = false;
        r.st.w_vel = Vec3::ZERO;
        r.st.w_angvel = Vec3::ZERO;
    }
}
pub(crate) fn wake_up(rb: &Gc<Rigidbody>) {
    let r = rb.m();
    r.st.sleep_req = false;
    if let Some(h) = r.st.handle {
        let mut p = phys();
        if let Some(b) = p.w.bodies.get_mut(h) { b.wake_up(true); }
    } else {
        r.st.wake_req = true;
    }
}
pub(crate) fn is_sleeping(rb: &Gc<Rigidbody>) -> bool {
    match rb.st.handle {
        Some(h) => phys().w.bodies.get(h).is_some_and(|b| b.is_sleeping()),
        None => rb.st.sleep_req,
    }
}
// Unity 4 (PhysX 2.8) pushes a script's transform write to the actor at once, so rigidbody.position /
// rotation (and AddRelativeForce) see it in the same frame. Here the body is only moved at the next sync, so
// when the transform differs from the pose last synced (st.w_pos / st.w_rot), the transform is the answer.
// (BTB1 GunWeaponScript.FireBullet sets the bullet's localRotation, then AddRelativeForce: with the stale body
// rotation the bullets flew off in the spawn direction and never hit.)
fn script_moved(rb: &Rigidbody) -> Option<(Vec3, Quat)> {
    let (pos, rot, _) = world_trs(&rb.base.transform());
    let moved = (pos - rb.st.w_pos).length_squared() > 1e-10 * (1.0 + pos.length_squared())
        || rb.st.w_rot.dot(rot).abs() < 1.0 - 2e-7;
    if moved { Some((pos, rot)) } else { None }
}
pub(crate) fn body_position(rb: &Rigidbody) -> Vec3 {
    if let Some(h) = rb.st.handle {
        if let Some((p, _)) = script_moved(rb) { return p; }
        if let Some(b) = phys().w.bodies.get(h) { return gv(b.translation()); }
    }
    world_trs(&rb.base.transform()).0
}
pub(crate) fn body_rotation(rb: &Rigidbody) -> Quat {
    if let Some(h) = rb.st.handle {
        if let Some((_, q)) = script_moved(rb) { return q; }
        if let Some(b) = phys().w.bodies.get(h) { return gq(*b.rotation()); }
    }
    world_trs(&rb.base.transform()).1
}
pub(crate) fn set_body_pose(rb: &Gc<Rigidbody>, p: Option<Vec3>, q: Option<Quat>) {
    let r = rb.m();
    let pos = p.unwrap_or_else(|| body_position(r));
    let rot = q.unwrap_or_else(|| body_rotation(r)).normalize();
    let mut t = r.base.transform();
    set_world_pose(&mut t, pos, rot);
    r.st.w_pos = pos;
    r.st.w_rot = rot;
    if let Some(h) = r.st.handle {
        let mut ph = phys();
        if let Some(b) = ph.w.bodies.get_mut(h) {
            b.set_position(pose(pos, rot), true);
        }
    }
}

pub(crate) fn attached_rigidbody(c: &Gc<Collider>) -> Option<Gc<Rigidbody>> {
    if c.st.registered && c.st.body.is_some() && !phys().attach_dirty { return c.st.body.clone(); }
    c.base.game_object().get_component_in_parent::<Rigidbody>()
}

pub(crate) fn collider_bounds(c: &Gc<Collider>) -> Bounds {
    ensure_synced();
    let p = phys();
    if let Some(h) = c.st.handle {
        if let Some(co) = p.w.colliders.get(h) {
            let a = co.compute_aabb();
            return Bounds { min: gv(a.mins), max: gv(a.maxs) };
        }
    }
    // Not in the world (disabled): from the transform.
    let (pos, rot, scale) = world_trs(&c.base.transform());
    match build_shape(c, scale) {
        Some((s, off)) => {
            let a = s.compute_aabb(&pose(pos + rot * off, rot));
            Bounds { min: gv(a.mins), max: gv(a.maxs) }
        }
        None => Bounds { min: pos, max: pos },
    }
}

// ------------------------------------------------------------------ shapes

/// The Rapier shape of a collider at a lossy scale, and its offset in the collider transform's frame.
pub(crate) fn build_shape(c: &Collider, scale: Vec3) -> Option<(SharedShape, Vec3)> {
    let sa = scale.abs();
    match c.shape {
        ColliderShape::Box { center, size } => {
            let h = (size * scale).abs() * 0.5;
            Some((SharedShape::cuboid(h.x.max(1e-4), h.y.max(1e-4), h.z.max(1e-4)), center * scale))
        }
        ColliderShape::Sphere { center, radius } => {
            let r = (radius * sa.max_element()).abs().max(1e-4);
            Some((SharedShape::ball(r), center * scale))
        }
        ColliderShape::Capsule { center, radius, height, direction } => {
            let d = (direction as usize).min(2);
            let axis_s = sa[d];
            let rad_s = match d { 0 => sa.y.max(sa.z), 1 => sa.x.max(sa.z), _ => sa.x.max(sa.y) };
            let r = (radius.abs() * rad_s).max(1e-4);
            let hh = (height.abs() * axis_s * 0.5 - r).max(0.0);
            let mut a = Vec3::ZERO;
            a[d] = hh;
            let s = if hh > 0.0 { SharedShape::capsule(rv(-a), rv(a), r) } else { SharedShape::ball(r) };
            Some((s, center * scale))
        }
        ColliderShape::Mesh => {
            let mesh = c.mesh.as_ref()?;
            if mesh.vertices.is_empty() { return None; }
            let verts: Vec<rapier3d::math::Vector> = mesh.vertices.iter().map(|v| rv(*v * scale)).collect();
            if c.convex {
                SharedShape::convex_hull(&verts).map(|s| (s, Vec3::ZERO))
            } else {
                let mut idx: Vec<[u32; 3]> = Vec::new();
                // A negative scale determinant flips the winding (keeps front faces outward).
                let flip = scale.x * scale.y * scale.z < 0.0;
                for sm in &mesh.submeshes {
                    for t in sm.chunks_exact(3) {
                        if t[0] as usize >= verts.len() || t[1] as usize >= verts.len() || t[2] as usize >= verts.len() { continue; }
                        idx.push(if flip { [t[0], t[2], t[1]] } else { [t[0], t[1], t[2]] });
                    }
                }
                if idx.is_empty() { return None; }
                SharedShape::trimesh(verts, idx).ok().map(|s| (s, Vec3::ZERO))
            }
        }
    }
}

fn combine(c: PhysicMaterialCombine) -> CoefficientCombineRule {
    match c {
        PhysicMaterialCombine::Average => CoefficientCombineRule::Average,
        PhysicMaterialCombine::Minimum => CoefficientCombineRule::Min,
        PhysicMaterialCombine::Multiply => CoefficientCombineRule::Multiply,
        PhysicMaterialCombine::Maximum => CoefficientCombineRule::Max,
    }
}

// ------------------------------------------------------------------ sync (Unity -> Rapier)

fn parent_addr(go: &GameObject) -> usize { go.transform.parent().map(|p| p.addr()).unwrap_or(0) }

fn depth_of(go: &GameObject) -> u32 {
    let mut d = 0;
    let mut cur = go.transform.parent();
    while let Some(t) = cur { d += 1; cur = t.parent(); }
    d
}

fn sync_bodies(p: &mut Phys) {
    if p.order_dirty {
        for b in &p.bodies {
            let mut b = b.clone();
            b.st.depth = depth_of(&b.base.game_object());
        }
        p.bodies.sort_by_key(|b| b.st.depth);
        p.order_dirty = false;
    }
    let dt = time::fixed_delta_time();
    let default_iters = p.settings.default_solver_iterations.max(1);
    let substeps = p.settings.substeps.max(1) as i32;
    for i in 0..p.bodies.len() {
        let rbg = p.bodies[i].clone();
        let r = rbg.m();
        let go = r.base.game_object();
        let (pos, rot, scale) = world_trs(&go.transform);
        r.st.scale = scale;
        let kin = r.is_kinematic;
        let h = match r.st.handle {
            Some(h) if p.w.bodies.get(h).is_some() => {
                let moved = (pos - r.st.w_pos).length_squared() > 1e-10 * (1.0 + pos.length_squared())
                    || r.st.w_rot.dot(rot).abs() < 1.0 - 2e-7;
                // PORT: Unity rejects a non-finite transform position/rotation ("assign attempt ... is not valid") and
                // keeps the old pose; passing it on makes Rapier quarantine the body (the boss freeze).
                let moved = if moved && !(pos.is_finite() && rot.is_finite()) {
                    warn_not_finite(&rbg, "transform pose", pos);
                    let mut t = r.base.transform();
                    set_world_pose(&mut t, r.st.w_pos, r.st.w_rot);
                    false
                } else { moved };
                if moved {
                    #[cfg(not(target_arch = "wasm32"))]
                    if std::env::var("PROBE_TELEPORT").is_ok() { println!("      teleport f{} '{}' from {:?} to {:?}", time::frame_count(), go.name, r.st.w_pos, pos); }
                    let b = &mut p.w.bodies[h];
                    // A body made kinematic this frame is still Dynamic in Rapier here (the type is switched below),
                    // and Rapier ignores a kinematic target on a dynamic body: the move was lost and write_back put
                    // the old pose back on the transform (BossScript.Flatten: parts made kinematic, root rotated and
                    // moved in one frame; the parts stayed put, then flew apart at Unflatten). Teleport it instead.
                    if kin && b.is_kinematic() { b.set_next_kinematic_position(pose(pos, rot)); } else { b.set_position(pose(pos, rot), true); }
                    r.st.w_pos = pos;
                    r.st.w_rot = rot;
                }
                h
            }
            _ => {
                let ty = if kin { RigidBodyType::KinematicPositionBased } else { RigidBodyType::Dynamic };
                let b = RigidBodyBuilder::new(ty)
                    .pose(pose(pos, rot))
                    .linvel(rv(r.velocity))
                    .angvel(rv(r.angular_velocity))
                    .user_data(r.st.id as u128)
                    .build();
                let h = p.w.bodies.insert(b);
                r.st.handle = Some(h);
                r.st.w_pos = pos;
                r.st.w_rot = rot;
                r.st.w_vel = r.velocity;
                r.st.w_angvel = r.angular_velocity;
                r.st.applied = None;
                r.st.mass_key = None;
                p.attach_dirty = true;
                if r.st.sleep_req { p.w.bodies[h].sleep(); r.st.sleep_req = false; }
                h
            }
        };
        let cons = r.constraints | if r.freeze_rotation { constraints::FREEZE_ROTATION } else { 0 };
        let ap = RbApplied {
            kinematic: kin,
            drag: r.drag,
            angular_drag: r.angular_drag,
            gravity: r.use_gravity,
            constraints: cons,
            ccd: r.collision_detection_mode,
            iterations: r.solver_iterations,
            sleep: r.sleep_threshold,
            sleep_vel: (r.sleep_velocity, r.sleep_angular_velocity),
            detect: r.detect_collisions,
        };
        let b = &mut p.w.bodies[h];
        if r.st.applied != Some(ap) {
            let ty = if kin { RigidBodyType::KinematicPositionBased } else { RigidBodyType::Dynamic };
            if b.body_type() != ty { b.set_body_type(ty, true); }
            b.set_linear_damping(r.drag.max(0.0));
            b.set_angular_damping(r.angular_drag.max(0.0));
            b.set_gravity_scale(if r.use_gravity { 1.0 } else { 0.0 }, true);
            let mut la = LockedAxes::empty();
            if cons & constraints::FREEZE_POSITION_X != 0 { la |= LockedAxes::TRANSLATION_LOCKED_X; }
            if cons & constraints::FREEZE_POSITION_Y != 0 { la |= LockedAxes::TRANSLATION_LOCKED_Y; }
            if cons & constraints::FREEZE_POSITION_Z != 0 { la |= LockedAxes::TRANSLATION_LOCKED_Z; }
            // Rotation freezes are a huge inertia on the frozen axes (sync_mass), not Rapier rotation locks.
            #[cfg(not(target_arch = "wasm32"))]
            if std::env::var("PROBE_ROTLOCK").is_ok() {
                if cons & constraints::FREEZE_ROTATION_X != 0 || r.freeze_rotation { la |= LockedAxes::ROTATION_LOCKED_X; }
                if cons & constraints::FREEZE_ROTATION_Y != 0 || r.freeze_rotation { la |= LockedAxes::ROTATION_LOCKED_Y; }
                if cons & constraints::FREEZE_ROTATION_Z != 0 || r.freeze_rotation { la |= LockedAxes::ROTATION_LOCKED_Z; }
            }
            #[cfg(not(target_arch = "wasm32"))]
            if kin && std::env::var("PROBE_KINNOLOCK").is_ok() { la = LockedAxes::empty(); }
            // (Frozen position axes: see rapier_pos_locks and joints::drop_immovable_rows.)
            if !kin && !rapier_pos_locks() { la.remove(LockedAxes::TRANSLATION_LOCKED_X | LockedAxes::TRANSLATION_LOCKED_Y | LockedAxes::TRANSLATION_LOCKED_Z); }
            b.set_locked_axes(la, true);
            // PORT: the boss's parts (tag "BodyPart" in BTB1 and BTB2) always get CCD. The originals use discrete
            // detection and a small limb flung hard could pass through the 1 m floor box between two 50 Hz steps
            // (user: "make sure the boss cant fall thru the floor"); CCD only stops tunnelling, it changes no
            // contact that discrete detection would have found.
            let ccd = matches!(r.collision_detection_mode, CollisionDetectionMode::Continuous | CollisionDetectionMode::ContinuousDynamic)
                || (!kin && go.tag == "BodyPart");
            b.enable_ccd(ccd);
            b.set_soft_ccd_prediction(if r.collision_detection_mode == CollisionDetectionMode::ContinuousSpeculative { 0.5 } else { 0.0 });
            // Extra substeps only when a body asks for clearly more than the project default.
            let extra = ((r.solver_iterations - default_iters).max(0) * substeps / default_iters).min(8) as usize;
            b.set_additional_solver_iterations(extra);
            // Unity 4 (PhysX 2.8): separate linear / angular sleep velocities; Unity 5+: one energy threshold.
            let (lin, ang) = if r.sleep_velocity > 0.0 || r.sleep_angular_velocity > 0.0 {
                (r.sleep_velocity.max(0.0), r.sleep_angular_velocity.max(0.0))
            } else {
                let v = (2.0 * r.sleep_threshold.max(0.0)).sqrt();
                (v, v)
            };
            let act = b.activation_mut();
            act.normalized_linear_threshold = lin;
            act.angular_threshold = ang;
            act.time_until_sleep = 0.4;
            if r.st.applied.is_some_and(|a| a.detect != r.detect_collisions) { p.attach_dirty = true; }
            r.st.applied = Some(ap);
        }
        let b = &mut p.w.bodies[h];
        if !kin {
            #[cfg(not(target_arch = "wasm32"))]
            if std::env::var("PROBE_DT").is_ok() && (r.velocity != r.st.w_vel || r.angular_velocity != r.st.w_angvel) { println!("      setvel f{} '{}' v {:?} (was {:?}) w {:?} (was {:?})", time::frame_count(), go.name, r.velocity, r.st.w_vel, r.angular_velocity, r.st.w_angvel); }
            // PORT: Unity ignores a non-finite velocity assignment ("... assign attempt ... is not valid").
            if !r.velocity.is_finite() { warn_not_finite(&rbg, "Rigidbody.velocity", r.velocity); r.velocity = r.st.w_vel; }
            if !r.angular_velocity.is_finite() { warn_not_finite(&rbg, "Rigidbody.angularVelocity", r.angular_velocity); r.angular_velocity = r.st.w_angvel; }
            if r.velocity != r.st.w_vel { b.set_linvel(rv(r.velocity), true); r.st.w_vel = r.velocity; }
            if r.angular_velocity != r.st.w_angvel { b.set_angvel(rv(r.angular_velocity), true); r.st.w_angvel = r.angular_velocity; }
            if r.st.forces {
                let f = r.st.f;
                let t = r.st.t;
                let imp = f[0] * dt + f[2];
                let dv = f[1] * dt + f[3];
                let timp = t[0] * dt + t[2];
                let dw = t[1] * dt + t[3];
                if imp != Vec3::ZERO {
                    if b.mass() > 0.0 {
                        b.apply_impulse(rv(imp), true);
                    } else if r.mass > 0.0 {
                        // A body made this frame has no Rapier mass until the step attaches its colliders (an impulse
                        // on it is dropped); Unity's rb.mass is valid at once (BTB1 guns: Instantiate + AddRelativeForce
                        // in one frame left the bullets still).
                        let v = b.linvel() + rv(imp / r.mass);
                        b.set_linvel(v, true);
                    }
                }
                #[cfg(not(target_arch = "wasm32"))]
                if std::env::var("PROBE_FORCE").is_ok() { println!("      impulse f{} '{}' imp {:?} rapier mass {} colliders {} linvel {:?}", time::frame_count(), go.name, imp, b.mass(), b.colliders().len(), b.linvel()); }
                if timp != Vec3::ZERO { b.apply_torque_impulse(rv(timp), true); }
                if dv != Vec3::ZERO { let v = b.linvel() + rv(dv); b.set_linvel(v, true); }
                if dw != Vec3::ZERO { let w = b.angvel() + rv(dw); b.set_angvel(w, true); }
            }
            // Rigidbody.maxAngularVelocity (PhysX clamps the angular speed).
            let w = b.angvel();
            let ww = w.length();
            if ww > r.max_angular_velocity && ww > 0.0 { b.set_angvel(w * (r.max_angular_velocity / ww), false); }
        }
        r.st.f = [Vec3::ZERO; 4];
        r.st.t = [Vec3::ZERO; 4];
        r.st.forces = false;
        if r.st.move_pos.is_some() || r.st.move_rot.is_some() {
            let mp = r.st.move_pos.take().unwrap_or(gv(b.translation()));
            let mr = r.st.move_rot.take().unwrap_or(gq(*b.rotation()));
            let (mp, mr) = if mp.is_finite() && mr.is_finite() { (mp, mr) } else { warn_not_finite(&rbg, "MovePosition/MoveRotation", mp); (gv(b.translation()), gq(*b.rotation())) };
            if kin { b.set_next_kinematic_position(pose(mp, mr)); } else { b.set_position(pose(mp, mr), true); }
            // write_back holds frozen position axes at w_pos: a MovePosition moves them too.
            if !kin { r.st.w_pos = mp; }
        }
        if r.st.sleep_req { b.sleep(); r.st.sleep_req = false; }
        if r.st.wake_req { b.wake_up(true); r.st.wake_req = false; }
        r.st.pre_vel = gv(b.linvel());
        r.st.pre_angvel = gv(b.angvel());
    }
}

fn sync_colliders(p: &mut Phys) {
    let attach_all = p.attach_dirty;
    p.attach_dirty = false;
    let ggen = p.groups_gen;
    for i in 0..p.colliders.len() {
        let cg = p.colliders[i].clone();
        let c = cg.m();
        let go = c.base.game_object();
        // Which body it belongs to (nearest Rigidbody up the hierarchy).
        let pa = parent_addr(&go);
        if attach_all || pa != c.st.attach_parent {
            c.st.attach_parent = pa;
            let rb = go.get_component_in_parent::<Rigidbody>().filter(|r| r.st.registered && r.st.handle.is_some());
            let same = match (&rb, &c.st.body) { (Some(a), Some(b)) => Gc::ptr_eq(a, b), (None, None) => true, _ => false };
            if !same {
                if let Some(h) = c.st.handle.take() { p.w.remove_collider(h); }
                if let Some(mut old) = c.st.body.take() { old.st.col_gen += 1; }
                c.st.body = rb;
                c.st.rel = None;
                c.st.mat = None;
                if let Some(mut b) = c.st.body.clone() { b.st.col_gen += 1; }
            }
        }
        // Pose relative to the body (or in the world) and lossy scale.
        let (rel_p, rel_q, scale) = match &c.st.body {
            Some(rb) if Gc::ptr_eq(&rb.base.game_object(), &go) => (Vec3::ZERO, Quat::IDENTITY, rb.st.scale),
            Some(rb) => {
                let (cp, cq, cs) = world_trs(&go.transform);
                let inv = rb.st.w_rot.inverse();
                (inv * (cp - rb.st.w_pos), (inv * cq).normalize(), cs)
            }
            None => world_trs(&go.transform),
        };
        let key = ShapeKey {
            shape: c.shape,
            scale,
            mesh: c.mesh.as_ref().map(|m| m.addr()).unwrap_or(0),
            mesh_len: c.mesh.as_ref().map(|m| (m.vertices.len(), m.submeshes.iter().map(|s| s.len()).sum())).unwrap_or((0, 0)),
            convex: c.convex,
        };
        let mut shape_changed = false;
        if c.st.shape_key.as_ref() != Some(&key) {
            match build_shape(c, scale) {
                Some((s, off)) => { c.st.shape = Some(s); c.st.offset = off; }
                None => { c.st.shape = None; }
            }
            c.st.shape_key = Some(key);
            shape_changed = true;
        }
        let Some(shape) = c.st.shape.clone() else {
            if let Some(h) = c.st.handle.take() { p.w.remove_collider(h); }
            continue;
        };
        let rel = (rel_p + rel_q * c.st.offset, rel_q);
        let layer = go.layer & 31;
        let mat = c.shared_material.as_ref().map(|m| (**m).clone()).unwrap_or_else(|| p.default_material.clone());
        let mk = MatKey { friction: mat.dynamic_friction, sfric: mat.static_friction, bounce: mat.bounciness, fc: mat.friction_combine, bc: mat.bounce_combine };
        let detect = c.st.body.as_ref().map(|b| b.detect_collisions).unwrap_or(true);
        let has_body = c.st.body.is_some();
        // Bits 64..96: the static friction, 96..98: the friction combine mode (read by Hooks::modify_solver_contacts).
        let ud = c.st.id as u128 | ((layer as u128) << 32) | ((c.is_trigger as u128) << 40) | ((has_body as u128) << 41)
            | ((mk.sfric.to_bits() as u128) << 64) | ((mk.fc as u128 & 3) << 96);
        // A material whose static friction is above its dynamic friction (BTB2's BossMaterial: 0.3 / 0) needs the
        // contact hook that picks static friction at rest.
        let want_static = mk.sfric > mk.friction && !c.is_trigger;
        let groups = InteractionGroups::new(
            Group::from_bits_truncate(1u32 << layer),
            Group::from_bits_truncate(p.layer_mask[layer as usize]),
            InteractionTestMode::And,
        );
        let want_hooks = c.st.ignore_count > 0;
        let hook_flags = if want_hooks { ActiveHooks::FILTER_CONTACT_PAIRS | ActiveHooks::FILTER_INTERSECTION_PAIR } else { ActiveHooks::empty() }
            | if want_static { ActiveHooks::MODIFY_SOLVER_CONTACTS } else { ActiveHooks::empty() };
        let want_hooks = (want_hooks as u8) | ((want_static as u8) << 1);
        let act_types = if c.is_trigger {
            ActiveCollisionTypes::DYNAMIC_DYNAMIC | ActiveCollisionTypes::DYNAMIC_KINEMATIC | ActiveCollisionTypes::DYNAMIC_FIXED
                | ActiveCollisionTypes::KINEMATIC_KINEMATIC | ActiveCollisionTypes::KINEMATIC_FIXED
        } else {
            ActiveCollisionTypes::default()
        };
        match c.st.handle {
            Some(h) if p.w.colliders.get(h).is_some() => {
                let co = &mut p.w.colliders[h];
                if shape_changed { co.set_shape(shape); }
                if c.st.rel != Some(rel) {
                    if has_body { co.set_position_wrt_parent(pose(rel.0, rel.1)); } else { co.set_position(pose(rel.0, rel.1)); }
                }
                if c.st.mat != Some(mk) {
                    co.user_data = ud;
                    co.set_friction(mk.friction);
                    co.set_friction_combine_rule(combine(mk.fc));
                    co.set_restitution(mk.bounce);
                    co.set_restitution_combine_rule(combine(mk.bc));
                    c.st.mat = Some(mk);
                }
                if c.st.layer != layer || c.st.trigger != c.is_trigger || c.st.groups_gen != ggen {
                    co.set_collision_groups(groups);
                    co.set_sensor(c.is_trigger);
                    co.set_active_collision_types(act_types);
                    co.user_data = ud;
                    c.st.layer = layer;
                    c.st.trigger = c.is_trigger;
                    c.st.groups_gen = ggen;
                    if let Some(mut b) = c.st.body.clone() { b.st.col_gen += 1; }
                }
                if c.st.hooks_applied != want_hooks {
                    co.set_active_hooks(hook_flags);
                    c.st.hooks_applied = want_hooks;
                }
                if c.st.enabled_in_rapier != detect { co.set_enabled(detect); c.st.enabled_in_rapier = detect; }
            }
            _ => {
                let co = ColliderBuilder::new(shape)
                    .density(0.0)
                    .sensor(c.is_trigger)
                    .friction(mk.friction)
                    .friction_combine_rule(combine(mk.fc))
                    .restitution(mk.bounce)
                    .restitution_combine_rule(combine(mk.bc))
                    .collision_groups(groups)
                    .active_collision_types(act_types)
                    .active_hooks(hook_flags)
                    .user_data(ud)
                    .position(pose(rel.0, rel.1))
                    .enabled(detect)
                    .build();
                let h = match &c.st.body {
                    Some(rb) => {
                        let bh = rb.st.handle.unwrap();
                        p.w.colliders.insert_with_parent(co, bh, &mut p.w.bodies)
                    }
                    None => p.w.colliders.insert(co),
                };
                c.st.handle = Some(h);
                c.st.mat = Some(mk);
                c.st.layer = layer;
                c.st.trigger = c.is_trigger;
                c.st.groups_gen = ggen;
                c.st.hooks_applied = want_hooks;
                c.st.enabled_in_rapier = detect;
                shape_changed = true;
            }
        }
        if shape_changed || c.st.rel != Some(rel) {
            if let Some(mut b) = c.st.body.clone() { b.st.col_gen += 1; }
        }
        c.st.rel = Some(rel);
    }
}

/// The Rigidbody's rotation freezes (constraints + freezeRotation), as FREEZE_ROTATION_* bits.
fn rot_freeze_of(b: &Rigidbody) -> u32 {
    (b.constraints | if b.freeze_rotation { constraints::FREEZE_ROTATION } else { 0 }) & constraints::FREEZE_ROTATION
}

fn sync_mass(p: &mut Phys) {
    let mut dirty: Vec<Gc<Rigidbody>> = Vec::new();
    for b in &p.bodies {
        let key = MassKey { mass: b.mass, com: b.center_of_mass, inertia: b.inertia_tensor, inertia_rot: b.inertia_tensor_rotation, col_gen: b.st.col_gen, rot_freeze: rot_freeze_of(b) };
        if b.st.mass_key != Some(key) && b.st.handle.is_some() { dirty.push(b.clone()); }
    }
    if dirty.is_empty() { return; }
    let mut acc: HashMap<u32, MassProperties> = dirty.iter().map(|b| (b.st.id, MassProperties::default())).collect();
    for c in &p.colliders {
        if c.is_trigger { continue; }
        let (Some(b), Some(s), Some(rel)) = (&c.st.body, &c.st.shape, c.st.rel) else { continue };
        if let Some(m) = acc.get_mut(&b.st.id) {
            *m += s.mass_properties(1.0).transform_by(&pose(rel.0, rel.1));
        }
    }
    for mut b in dirty {
        let mp = acc[&b.st.id];
        let mass = b.mass.max(1e-7);
        let (com, inertia, frame) = if mp.mass() > 0.0 {
            let k = mass / mp.mass();
            (gv(mp.local_com), gv(mp.principal_inertia()) * k, gq(mp.principal_inertia_local_frame))
        } else {
            // A Rigidbody with no colliders. PORT: its inertia is that of a small ball (0.01 * mass, a ball of 16 cm),
            // not mass * 1: BTB2's bosses weld 1 kg collider-less "joint" bodies (headJoint, hand/foot joints) to a
            // 10 kg body whose own inertia is ~0.03, and an inertia of 1 made each one a flywheel that Rapier's
            // iterative solver could not keep welded - the limbs shook at 10-25 m/s and the boss was flung out of
            // the room and respawned (btb2_probe: joint errors 0.65 m -> 0 with this, boss stands up).
            {
                #[cfg(not(target_arch = "wasm32"))]
                let s: f32 = std::env::var("PROBE_NOCOLI").ok().and_then(|v| v.parse().ok()).unwrap_or(0.01);
                #[cfg(target_arch = "wasm32")]
                let s: f32 = 0.01;
                (Vec3::ZERO, Vec3::ONE * mass * s, Quat::IDENTITY)
            }
        };
        b.st.auto_com = com;
        b.st.auto_inertia = inertia;
        let com = b.center_of_mass.unwrap_or(com);
        let (inertia, frame) = match b.inertia_tensor { Some(i) => (i, b.inertia_tensor_rotation), None => (inertia, frame) };
        // Rotation freezes (RigidbodyConstraints.FreezeRotationX/Y/Z): PhysX makes the frozen axes' inverse inertia
        // zero. Rapier's LockedAxes rotation locks do that too, but together with joints they blew BTB1's boss
        // ragdoll apart within ten steps (examples/btb1_probe.rs), so the frozen axes get a huge inertia instead.
        // PORT: the off-diagonal inertia terms are dropped when an axis is frozen (body-local axes, as the bodies
        // that freeze rotation keep those axes aligned).
        let rf = rot_freeze_of(&b);
        #[cfg(not(target_arch = "wasm32"))]
        let rf = if std::env::var("PROBE_ROTLOCK").is_ok() { 0 } else { rf };
        let (inertia, frame) = if rf != 0 {
            const FROZEN: f32 = 1.0e7;
            let m = Mat3::from_quat(frame) * Mat3::from_diagonal(inertia) * Mat3::from_quat(frame.inverse());
            let pick = |bit: u32, v: f32| if rf & bit != 0 { FROZEN } else { v };
            (Vec3::new(pick(constraints::FREEZE_ROTATION_X, m.x_axis.x), pick(constraints::FREEZE_ROTATION_Y, m.y_axis.y), pick(constraints::FREEZE_ROTATION_Z, m.z_axis.z)), Quat::IDENTITY)
        } else { (inertia, frame) };
        let props = MassProperties::with_principal_inertia_frame(rv(com), mass, rv(inertia.max(Vec3::splat(1e-9))), rq(frame));
        #[cfg(not(target_arch = "wasm32"))]
        if std::env::var("PROBE_MASSLOG").is_ok() { println!("      mass f{} '{}' m {} com {:?} I {:?} colmass {}", time::frame_count(), b.base.game_object().name, mass, com, inertia, mp.mass()); }
        if let Some(rb) = p.w.bodies.get_mut(b.st.handle.unwrap()) { rb.set_additional_mass_properties(props, true); }
        b.st.mass_key = Some(MassKey { mass: b.mass, com: b.center_of_mass, inertia: b.inertia_tensor, inertia_rot: b.inertia_tensor_rotation, col_gen: b.st.col_gen, rot_freeze: rot_freeze_of(&b) });
    }
}

fn sync_all(p: &mut Phys) {
    sync_bodies(p);
    sync_colliders(p);
    sync_mass(p);
    joints::sync_joints(p);
    let ip = &mut p.w.integration_parameters;
    ip.num_solver_iterations = p.settings.substeps.max(1);
    #[cfg(not(target_arch = "wasm32"))]
    if let Some(n) = std::env::var("PROBE_SUBSTEPS").ok().and_then(|s| s.parse::<usize>().ok()) { ip.num_solver_iterations = n; }
    #[cfg(not(target_arch = "wasm32"))]
    if let Some(n) = std::env::var("PROBE_PGS").ok().and_then(|s| s.parse::<usize>().ok()) { ip.num_internal_pgs_iterations = n; }
    ip.normalized_max_corrective_velocity = 10.0;
    ip.warmstart_joints = true;
    p.w.gravity = rv(p.settings.gravity);
}

/// Makes queries see colliders/bodies added since the last step (Unity adds them to the scene at once).
pub(crate) fn ensure_synced() {
    let ph = phys();
    let p = ph.m();
    if !p.structure_dirty || p.in_step { return; }
    sync_all(p);
    let hooks = Hooks { ignore: &p.ignore };
    p.w.detect_collisions(&hooks, &());
    p.structure_dirty = false;
}

/// `Physics.SyncTransforms()`.
pub fn sync_transforms() {
    let ph = phys();
    let p = ph.m();
    if p.in_step { return; }
    sync_all(p);
    let hooks = Hooks { ignore: &p.ignore };
    p.w.detect_collisions(&hooks, &());
    p.structure_dirty = false;
}

// ------------------------------------------------------------------ hooks

struct Hooks<'a> {
    ignore: &'a HashSet<(u32, u32)>,
}

impl Hooks<'_> {
    fn ignored(&self, ctx: &PairFilterContext) -> bool {
        let a = ctx.colliders.get(ctx.collider1).map(|c| c.user_data as u32).unwrap_or(0);
        let b = ctx.colliders.get(ctx.collider2).map(|c| c.user_data as u32).unwrap_or(0);
        self.ignore.contains(&(a.min(b), a.max(b)))
    }
}

impl PhysicsHooks for Hooks<'_> {
    fn filter_contact_pair(&self, ctx: &PairFilterContext) -> Option<SolverFlags> {
        if self.ignored(ctx) { return None; }
        // Rapier's default rule, which a custom filter replaces: one side must be dynamic.
        let dynamic = |h: Option<RigidBodyHandle>| h.and_then(|h| ctx.bodies.get(h)).is_some_and(|b| b.is_dynamic());
        if !dynamic(ctx.rigid_body1) && !dynamic(ctx.rigid_body2) { return None; }
        Some(SolverFlags::COMPUTE_RIGID_IMPULSES)
    }
    fn filter_intersection_pair(&self, ctx: &PairFilterContext) -> bool { !self.ignored(ctx) }
    // PhysX (Unity 4 / 2017's physics) uses a material's static friction while the two surfaces do not slide
    // over each other and its dynamic friction once they do; Rapier has one coefficient (the dynamic one is
    // set on the collider). BTB2's BossMaterial is static 0.3 / dynamic 0, so without this a dead boss's body
    // parts slid across the floor forever and a boss lying on his side could not push up on his feet.
    // PORT: "not sliding" = tangential relative speed under 0.1 m/s at the manifold's contacts (PhysX's own
    // test is in its solver; this is the closest per-manifold equivalent Rapier's contact hook allows).
    fn modify_solver_contacts(&self, ctx: &mut rapier3d::pipeline::ContactModificationContext) {
        let (Some(c1), Some(c2)) = (ctx.colliders.get(ctx.collider1), ctx.colliders.get(ctx.collider2)) else { return };
        let sf = |ud: u128| f32::from_bits((ud >> 64) as u32);
        let fc = |ud: u128| ((ud >> 96) & 3) as u8;
        let (s1, s2) = (sf(c1.user_data), sf(c2.user_data));
        let rule = fc(c1.user_data).max(fc(c2.user_data));
        let stat = match rule { 0 => (s1 + s2) * 0.5, 1 => s1.min(s2), 2 => s1 * s2, _ => s1.max(s2) };
        let vel = |h: Option<RigidBodyHandle>, p: rapier3d::math::Vector| h.and_then(|h| ctx.bodies.get(h)).map(|b| b.velocity_at_point(p)).unwrap_or_default();
        let (b1, b2) = (ctx.rigid_body1, ctx.rigid_body2);
        let Some(m) = ctx.rigid_mut() else { return };
        if stat <= *m.friction || m.solver_contacts.is_empty() { return; }
        let n = *m.normal;
        let mut slide = 0.0f32;
        for sc in m.solver_contacts.iter() {
            let dv = vel(b1, sc.anchor1) - vel(b2, sc.anchor2);
            let t = dv - n * dv.dot(n);
            slide = slide.max(t.length());
        }
        if slide < 0.1 { *m.friction = stat; }
    }
}

// ------------------------------------------------------------------ the step

enum Ev {
    Trigger(u8, Gc<Collider>, Gc<Collider>),
    Collide(u8, Vec<Gc<GameObject>>, Collision),
    JointBreak(Gc<GameObject>, f32, joints::JointRef),
}

/// One physics step (Physics.Simulate(fixedDeltaTime)), then OnTrigger*/OnCollision* messages.
pub fn step() {
    let ph = phys();
    let p = ph.m();
    let dt = time::fixed_delta_time();
    let t0 = crate::engine::host::time();
    p.in_step = true;
    sync_all(p);
    // The pose before this step, for render interpolation (after sync, so a teleport is not interpolated across).
    for b in &p.bodies { let mut b = b.clone(); b.st.prev_pose = Some((b.st.w_pos, b.st.w_rot)); }
    p.w.integration_parameters.dt = dt;
    #[cfg(not(target_arch = "wasm32"))]
    if std::env::var("PROBE_DT").is_ok() { println!("      step f{} dt {} iters {} bodies {} joints {}", time::frame_count(), dt, p.w.integration_parameters.num_solver_iterations, p.w.bodies.len(), p.w.impulse_joints.len()); }
    {
        let f = crate::engine::time::frame_count();
        if (5159..=5163).contains(&f) {
            let act: Vec<RigidBodyHandle> = p.w.islands.active_bodies().collect();
            let stale = act.iter().filter(|h| p.w.bodies.get(**h).is_none()).count();
            let mut seen = HashSet::new();
            let dups = act.iter().filter(|h| !seen.insert(h.into_raw_parts())).count();
            let mut garbo = Vec::new();
            for b in p.bodies.iter() {
                if b.st.w_pos.z < 900.0 || b.st.w_pos.y > 60.0 { continue; }
                let Some(h) = b.st.handle else { continue };
                let rb = &p.w.bodies[h];
                garbo.push(format!("{}:{}{}", b.base.game_object().name, if act.contains(&h) { "A" } else { "-" }, if rb.is_sleeping() { "s" } else { "" }));
            }
            let bad: Vec<String> = act.iter().enumerate().filter_map(|(i, h)| p.w.bodies.get(*h).filter(|b| b.effective_active_set_offset() as usize != i).map(|b| format!("{}:{}", i, b.effective_active_set_offset()))).take(12).collect();
            crate::info!("TEMPDBG f{f} pre-step active {} stale {} dups {} bad {:?}", act.len(), stale, dups, bad);
        }
    }
    {
        let bt = std::env::var("JG_BOOT").unwrap_or_default();
        if crate::engine::time::frame_count() >= 5150 {
            if bt.contains("lrecycle") { p.w.integration_parameters.contact_recycling = false; }
            if bt.contains("lcluster") { p.w.integration_parameters.contact_clustering = false; }
            if bt.contains("lwarm") { p.w.integration_parameters.warmstart_coefficient = 0.0; }
            if bt.contains("lnoccd") { p.w.integration_parameters.max_ccd_substeps = 0; }
            if bt.contains("lnoextra") { let hs: Vec<_> = p.bodies.iter().filter_map(|b| b.st.handle).collect(); for h in hs { if let Some(b) = p.w.bodies.get_mut(h) { b.set_additional_solver_iterations(0); } } }
            if bt.contains("lbump") { let _ = p.w.impulse_joints.remove(rapier3d::dynamics::ImpulseJointHandle::invalid(), false); }
        }
    }
    {
        let hooks = Hooks { ignore: &p.ignore };
        p.w.step_with_events(&hooks, &());
    }
    // PORT: Rapier's NaN quarantine rolls a body back to its last valid pose, zeroes it and disables it; Unity never
    // disables a body (PhysX drops the bad value), so turn it back on, or it stays frozen while forces pile up.
    let q: Vec<_> = p.w.quarantine().bodies().to_vec();
    // TEMPDBG (BTB2 gun freeze): the first few quarantines in detail, to find what produces the NaN.
    thread_local! { static QN: core::cell::Cell<u32> = const { core::cell::Cell::new(0) }; }
    #[cfg(not(target_arch = "wasm32"))]
    let nandbg = std::env::var("PROBE_NANDBG").is_ok();
    #[cfg(target_arch = "wasm32")]
    let nandbg = false;
    if nandbg && !q.is_empty() && QN.with(|c| { let n = c.get(); c.set(n + 1); n < 3 }) {
        for &h in &q {
            let Some(b) = p.w.bodies.get(h) else { continue };
            let r = p.bodies.iter().find(|r| r.st.handle == Some(h));
            let name = r.map(|r| r.base.game_object().name.clone()).unwrap_or_default();
            let (um, uc) = r.map(|r| (r.mass, r.constraints)).unwrap_or((0.0, 0));
            let mut s = format!("NANDBG '{name}' mass {} unity mass {um} constraints {uc} mprops {:?} vel {:?}/{:?} pos {:?}", b.mass(), b.mass_properties(), b.linvel(), b.angvel(), b.position());
            for &ch in b.colliders() {
                if let Some(co) = p.w.colliders.get(ch) { s += &format!(" shape {:?}", co.shape().shape_type()); }
                for pair in p.w.narrow_phase.contact_pairs_with(ch) {
                    if !pair.has_any_active_contact() { continue; }
                    let other = if pair.collider1 == ch { pair.collider2 } else { pair.collider1 };
                    let oname = p.colliders.iter().find(|c| c.st.handle == Some(other)).map(|c| c.base.game_object().name.clone()).unwrap_or_else(|| "?".into());
                    let bad = pair.manifolds().iter().any(|m| !m.local_n1.is_finite() || m.points.iter().any(|pt| !pt.dist.is_finite()));
                    s += &format!(" <contact '{oname}' bad {bad}>");
                }
            }
            for (_, _, _, j) in p.w.impulse_joints.attached_joints(h) {
                s += &format!(" <joint locked {:?} limits {:?} motors {:?} f1 {:?} f2 {:?}>", j.data.locked_axes, j.data.limit_axes, j.data.motor_axes, j.data.local_frame1, j.data.local_frame2);
            }
            crate::warn!("{s}");
        }
    }
    for h in q {
        if let Some(b) = p.w.bodies.get_mut(h) { b.set_enabled(true); b.wake_up(true); }
        if let Some(r) = p.bodies.iter().find(|r| r.st.handle == Some(h)) {
            crate::warn!("physics: '{}' went non-finite (NaN): rolled back and re-enabled", r.base.game_object().name);
            let m = r.m(); m.velocity = Vec3::ZERO; m.angular_velocity = Vec3::ZERO; m.st.w_vel = Vec3::ZERO; m.st.w_angvel = Vec3::ZERO;
        }
    }
    p.structure_dirty = false;
    {
        let f = crate::engine::time::frame_count();
        if f == 5161 {
            for c in p.colliders.clone() {
                let go = c.base.game_object();
                let wp = go.transform.position();
                if (wp - Vec3::new(0.0, 40.0, 983.0)).length() > 4.0 { continue; }
                let chain = { let mut s = String::new(); let mut t = go.transform.parent(); let mut n = 0; while let Some(x) = t { if n < 3 { s += &format!("/{}", x.game_object().name); } n += 1; t = x.parent(); } s };
                crate::info!("TEMPDBG f{f} col id {} '{}'{} wp {:?} enabled {} destroyed {} go_active {} body '{}' handle {}", c.st.id, go.name, chain, wp, c.base.enabled, c.base.destroyed, go.active_in_hierarchy(),
                    c.st.body.as_ref().map(|b| b.base.game_object().name.clone()).unwrap_or_default(), c.st.handle.is_some());
            }
        }
        if (5160..=5162).contains(&f) {
            for c in p.colliders.clone() {
                let go = c.base.game_object();
                if go.name != "chin" || go.transform.position().z < 900.0 { continue; }
                let Some(h) = c.st.handle else { continue };
                let co = &p.w.colliders[h];
                let mut out = Vec::new();
                for pair in p.w.narrow_phase.contact_pairs_with(h) {
                    let other = if pair.collider1 == h { pair.collider2 } else { pair.collider1 };
                    let oid = p.w.colliders.get(other).map(|o| o.user_data as u32).unwrap_or(0);
                    let name = p.col_by_id.get(&oid).map(|o| o.base.game_object().name.clone()).unwrap_or_default();
                    let id = co.user_data as u32;
                    out.push(format!("{}(id {} ign {} active {} imp {:?})", name, oid, p.ignore.contains(&(id.min(oid), id.max(oid))), pair.has_any_active_contact(), pair.total_impulse()));
                    if pair.has_any_active_contact() {
                        let c1 = &p.w.colliders[pair.collider1];
                        let c2 = &p.w.colliders[pair.collider2];
                        let pts: Vec<String> = pair.manifolds().iter().flat_map(|m| m.points.iter().map(move |pt| (m.data.normal, pt.local_p1, pt.local_p2, pt.dist))).map(|(n, a, b, d)| {
                            format!("n {:?} w1 {:?} w2 {:?} dist {}", gv(n), gv(c1.position().transform_point(a)), gv(c2.position().transform_point(b)), d)
                        }).collect();
                        let shape = |c: &rapier3d::geometry::Collider| format!("{:?} r {:?}", c.shape().shape_type(), c.shape().as_ball().map(|b| b.radius).or(c.shape().as_capsule().map(|k| k.radius)));
                        crate::info!("TEMPDBG f{f}   pair chin({:?} {}) - {}({:?} {}) pts {:?}", gv(c1.position().translation), shape(c1), name, gv(c2.position().translation), shape(c2), pts);
                    }
                }
                crate::info!("TEMPDBG f{f} step chin id {} hooks {:?} ignore_count {} pairs {:?}", co.user_data as u32, co.active_hooks(), c.st.ignore_count, out);
            }
        }
    }
    #[cfg(not(target_arch = "wasm32"))]
    if std::env::var("PROBE_CONTACTS").is_ok() {
        for pair in p.w.narrow_phase.contact_pairs() {
            if !pair.has_any_active_contact() { continue; }
            let imp = pair.total_impulse().length();
            if imp < 0.5 && !(7..=10).contains(&time::frame_count()) { continue; }
            let nm = |h| p.w.colliders.get(h).and_then(|c| p.col_by_id.get(&(c.user_data as u32))).map(|c| c.base.game_object().name.clone()).unwrap_or_default();
            let depth = pair.manifolds().iter().flat_map(|m| m.points.iter().map(|pt| pt.dist)).fold(0.0f32, f32::min);
            println!("      contact f{} {} - {} imp {:.2} depth {:.3}", time::frame_count(), nm(pair.collider1), nm(pair.collider2), imp, depth);
        }
    }    let mut evs: Vec<Ev> = Vec::new();
    // Joint forces, projection (moves bodies, so before the write-back) and breaks.
    joints::post_step(p, dt, &mut |go, f, j| evs.push(Ev::JointBreak(go, f, j)));
    write_back(p);
    collect_triggers(p, &mut evs);
    collect_contacts(p, &mut evs);
    joints::diag_joint_errors(p, p.stats.steps as u64);
    p.stats.steps += 1;
    p.stats.bodies = p.bodies.len();
    p.stats.colliders = p.colliders.len();
    p.stats.joints = p.joints.len();
    p.stats.rapier_joints = p.w.impulse_joints.len();
    p.stats.awake_bodies = p.w.islands.active_bodies().count();
    let ms = ((crate::engine::host::time() - t0) * 1000.0) as f32;
    p.stats.last_step_ms = ms;
    p.stats.avg_step_ms = if p.stats.steps == 1 { ms } else { p.stats.avg_step_ms * 0.95 + ms * 0.05 };
    p.in_step = false;
    deliver(evs);
}

/// Frozen position axes are Rapier translation locks (contacts respect them exactly); the joint rows they make
/// immovable are dropped in joints::drop_immovable_rows. Native probe switch PROBE_WBFREEZE: hold them in
/// write_back instead (the first speaker fix; it made bodies resting on furniture shake).
fn rapier_pos_locks() -> bool {
    #[cfg(not(target_arch = "wasm32"))]
    { return std::env::var("PROBE_WBFREEZE").is_err(); }
    #[allow(unreachable_code)]
    true
}

fn write_back(p: &mut Phys) {
    for i in 0..p.bodies.len() {
        let rbg = p.bodies[i].clone();
        let r = rbg.m();
        let Some(h) = r.st.handle else { continue };
        let Some(b) = p.w.bodies.get_mut(h) else { continue };
        if b.is_sleeping() {
            if !r.is_kinematic {
                r.velocity = Vec3::ZERO;
                r.angular_velocity = Vec3::ZERO;
                r.st.w_vel = Vec3::ZERO;
                r.st.w_angvel = Vec3::ZERO;
            }
            continue;
        }
        let (mut pos, mut rot) = unpose(b.position());
        // PORT: a dynamic body with every rotation axis frozen (BTB2's ChristmasTree weapon: constraints 126) cannot
        // turn in PhysX (zero inverse inertia). The huge-inertia stand-in (sync_mass) still let a joint or a hard
        // contact with an off-centre anchor tip the trees over, so the rotation goes back to its value before the step.
        if !r.is_kinematic && rot_freeze_of(&r) == constraints::FREEZE_ROTATION && rot != r.st.w_rot {
            rot = r.st.w_rot;
            b.set_rotation(rq(rot), false);
            b.set_angvel(rv(Vec3::ZERO), false);
        }
        // Frozen position axes (RigidbodyConstraints.FreezePositionX/Y/Z) on a dynamic body: not Rapier axis locks
        // (see sync_bodies) but kept here - the axis goes back to its value before the step and loses its speed.
        let pf = r.constraints & (constraints::FREEZE_POSITION_X | constraints::FREEZE_POSITION_Y | constraints::FREEZE_POSITION_Z);
        if pf != 0 && !r.is_kinematic && !rapier_pos_locks() {
            let mut v = b.linvel();
            if pf & constraints::FREEZE_POSITION_X != 0 { pos.x = r.st.w_pos.x; v.x = 0.0; }
            if pf & constraints::FREEZE_POSITION_Y != 0 { pos.y = r.st.w_pos.y; v.y = 0.0; }
            if pf & constraints::FREEZE_POSITION_Z != 0 { pos.z = r.st.w_pos.z; v.z = 0.0; }
            b.set_translation(rv(pos), false);
            b.set_linvel(v, false);
        }
        if pos != r.st.w_pos || rot != r.st.w_rot {
            let mut t = r.base.transform();
            set_world_pose(&mut t, pos, rot);
            r.st.w_pos = pos;
            r.st.w_rot = rot;
        }
        if !r.is_kinematic {
            let mut w = b.angvel();
            // Frozen rotation axes (see sync_mass): drop any spin the huge inertia let through so it cannot add up.
            let rf = rot_freeze_of(&r);
            if rf != 0 {
                let q = b.rotation();
                let mut l = q.inverse() * w;
                if rf & constraints::FREEZE_ROTATION_X != 0 { l.x = 0.0; }
                if rf & constraints::FREEZE_ROTATION_Y != 0 { l.y = 0.0; }
                if rf & constraints::FREEZE_ROTATION_Z != 0 { l.z = 0.0; }
                w = *q * l;
                b.set_angvel(w, false);
            }
            let ww = w.length();
            if ww > r.max_angular_velocity && ww > 0.0 {
                w *= r.max_angular_velocity / ww;
                b.set_angvel(w, false);
            }
            r.velocity = gv(b.linvel());
            r.angular_velocity = gv(w);
            r.st.w_vel = r.velocity;
            r.st.w_angvel = r.angular_velocity;
        }
    }
    // Unity: the simulation moving a parent rigidbody does not move a non-kinematic child rigidbody (every actor
    // writes its own pose). Writing the parent's transform above carried such children along in the hierarchy
    // (sleeping ones, and ones whose pose did not change, were skipped), and the next sync took that as a
    // teleport. Put each back where its own body is (bodies are in depth order: parents first).
    // (BTB2 bosses: headJoint/leftHandJoint/... are child rigidbodies of `body`, welded by a FixedJoint, with the
    // limbs' locked ConfigurableJoints on them; the per-step teleports tore the boss apart.)
    #[cfg(not(target_arch = "wasm32"))]
    if std::env::var("PROBE_NOCARRY").is_ok() { return; }
    for i in 0..p.bodies.len() {
        let rbg = p.bodies[i].clone();
        let r = rbg.m();
        if r.is_kinematic || r.st.handle.is_none() { continue; }
        let (pos, rot, _) = world_trs(&r.base.transform());
        let carried = (pos - r.st.w_pos).length_squared() > 1e-12 * (1.0 + pos.length_squared())
            || r.st.w_rot.dot(rot).abs() < 1.0 - 1e-7;
        if carried {
            let mut t = r.base.transform();
            set_world_pose(&mut t, r.st.w_pos, r.st.w_rot);
        }
    }
}

fn collect_triggers(p: &mut Phys, evs: &mut Vec<Ev>) {
    let mut now: HashSet<(u32, u32)> = HashSet::with_capacity(p.triggers.len());
    for (h1, h2, inter) in p.w.narrow_phase.intersection_pairs() {
        if !inter { continue; }
        let (Some(c1), Some(c2)) = (p.w.colliders.get(h1), p.w.colliders.get(h2)) else { continue };
        // Unity: trigger messages need a Rigidbody on one side.
        if (c1.user_data >> 41) & 1 == 0 && (c2.user_data >> 41) & 1 == 0 { continue; }
        let (a, b) = (c1.user_data as u32, c2.user_data as u32);
        now.insert((a.min(b), a.max(b)));
    }
    let mut keys: Vec<(u32, u32)> = now.iter().copied().collect();
    keys.sort_unstable();
    for k in &keys {
        let (Some(a), Some(b)) = (p.col_by_id.get(&k.0), p.col_by_id.get(&k.1)) else { continue };
        let kind = if p.triggers.contains(k) { 1 } else { 0 };
        evs.push(Ev::Trigger(kind, a.clone(), b.clone()));
    }
    let mut gone: Vec<(u32, u32)> = p.triggers.difference(&now).copied().collect();
    gone.sort_unstable();
    for k in gone {
        if let (Some(a), Some(b)) = (p.col_by_id.get(&k.0), p.col_by_id.get(&k.1)) {
            evs.push(Ev::Trigger(2, a.clone(), b.clone()));
        }
    }
    p.triggers = now;
}

fn has_listener(go: &GameObject, mask: u32) -> bool {
    go.comps.iter().any(|s| !s.c.base().destroyed && s.c.messages() & mask != 0)
}

/// Where Unity sends a collider's messages: its GameObject and its Rigidbody's GameObject.
fn targets(c: &Collider, mask: u32) -> Vec<Gc<GameObject>> {
    let mut v = Vec::with_capacity(2);
    let go = c.base.game_object();
    if has_listener(&go, mask) { v.push(go.clone()); }
    if let Some(b) = &c.st.body {
        let bgo = b.base.game_object();
        if !Gc::ptr_eq(&bgo, &go) && has_listener(&bgo, mask) { v.push(bgo); }
    }
    v
}

fn collect_contacts(p: &mut Phys, evs: &mut Vec<Ev>) {
    let mut now: HashSet<(u32, u32)> = HashSet::with_capacity(p.touching.len());
    let mut pairs = 0usize;
    let mut list: Vec<((u32, u32), ColliderHandle, ColliderHandle)> = Vec::new();
    for pair in p.w.narrow_phase.contact_pairs() {
        if !pair.has_any_active_contact() { continue; }
        pairs += 1;
        let (Some(c1), Some(c2)) = (p.w.colliders.get(pair.collider1), p.w.colliders.get(pair.collider2)) else { continue };
        let (a, b) = (c1.user_data as u32, c2.user_data as u32);
        let k = (a.min(b), a.max(b));
        now.insert(k);
        list.push((k, pair.collider1, pair.collider2));
    }
    p.stats.contact_pairs = pairs;
    list.sort_unstable_by_key(|x| x.0);
    for (k, h1, h2) in list {
        let enter = !p.touching.contains(&k);
        let (Some(c1), Some(c2)) = (p.w.colliders.get(h1), p.w.colliders.get(h2)) else { continue };
        let (Some(g1), Some(g2)) = (p.col_by_id.get(&(c1.user_data as u32)), p.col_by_id.get(&(c2.user_data as u32))) else { continue };
        let t1 = targets(g1, MSG_COLLISION);
        let t2 = targets(g2, MSG_COLLISION);
        if t1.is_empty() && t2.is_empty() { continue; }
        // Unity: no OnCollisionStay for a pair whose bodies are all asleep.
        let asleep = |c: &rapier3d::geometry::Collider| c.parent().and_then(|h| p.w.bodies.get(h)).map(|b| b.is_sleeping() || !b.is_dynamic()).unwrap_or(true);
        if !enter && asleep(c1) && asleep(c2) { continue; }
        let Some(pair) = p.w.narrow_phase.contact_pair(h1, h2) else { continue };
        let kind = if enter { 0 } else { 1 };
        if !t1.is_empty() { evs.push(Ev::Collide(kind, t1, make_collision(p, pair, g1, g2, true))); }
        if !t2.is_empty() { evs.push(Ev::Collide(kind, t2, make_collision(p, pair, g2, g1, false))); }
    }
    let mut gone: Vec<(u32, u32)> = p.touching.difference(&now).copied().collect();
    gone.sort_unstable();
    for k in gone {
        let (Some(a), Some(b)) = (p.col_by_id.get(&k.0), p.col_by_id.get(&k.1)) else { continue };
        for (me, other) in [(a, b), (b, a)] {
            let t = targets(me, MSG_COLLISION);
            if t.is_empty() { continue; }
            let col = Collision {
                collider: other.clone(),
                rigidbody: other.st.body.clone(),
                game_object: other.st.body.as_ref().map(|b| b.base.game_object()).unwrap_or_else(|| other.base.game_object()),
                relative_velocity: Vec3::ZERO,
                impulse: Vec3::ZERO,
                contacts: Vec::new(),
            };
            evs.push(Ev::Collide(2, t, col));
        }
    }
    p.touching = now;
}

fn point_vel(b: &Option<Gc<Rigidbody>>, p: &Phys, at: Vec3) -> Vec3 {
    let Some(b) = b else { return Vec3::ZERO };
    if b.is_kinematic {
        if let Some(rb) = b.st.handle.and_then(|h| p.w.bodies.get(h)) { return gv(rb.velocity_at_point(rv(at))); }
        return Vec3::ZERO;
    }
    let com = b.st.handle.and_then(|h| p.w.bodies.get(h)).map(|rb| gv(rb.center_of_mass())).unwrap_or(b.st.w_pos);
    b.st.pre_vel + b.st.pre_angvel.cross(at - com)
}

fn make_collision(p: &Phys, pair: &rapier3d::geometry::ContactPair, me: &Gc<Collider>, other: &Gc<Collider>, me_first: bool) -> Collision {
    let sign = if me_first { -1.0 } else { 1.0 };
    let co1 = &p.w.colliders[pair.collider1];
    let mut contacts = Vec::new();
    for m in pair.manifolds() {
        let n = gv(m.data.normal) * sign;
        for c in &m.points {
            let wp = gv(co1.position().transform_point(c.local_p1));
            contacts.push(ContactPoint { point: wp, normal: n, separation: c.dist, this_collider: me.clone(), other_collider: other.clone() });
        }
    }
    let impulse = gv(pair.total_impulse()) * sign;
    let at = contacts.first().map(|c| c.point).unwrap_or(me.st.body.as_ref().map(|b| b.st.w_pos).unwrap_or(Vec3::ZERO));
    let rel = point_vel(&other.st.body, p, at) - point_vel(&me.st.body, p, at);
    Collision {
        collider: other.clone(),
        rigidbody: other.st.body.clone(),
        game_object: other.st.body.as_ref().map(|b| b.base.game_object()).unwrap_or_else(|| other.base.game_object()),
        relative_velocity: rel,
        impulse,
        contacts,
    }
}

fn deliver(evs: Vec<Ev>) {
    // Unity order: joint breaks (during the simulation), OnTrigger*, then OnCollision*.
    for e in &evs {
        if let Ev::JointBreak(go, f, j) = e {
            if go.destroyed { continue; }
            for s in go.comps.clone() {
                if s.c.base().destroyed { continue; }
                crate::engine::scene::send(&s.c, "OnJointBreak", |c| c.on_joint_break(*f));
            }
            j.destroy_component();
        }
    }
    for e in &evs {
        if let Ev::Trigger(kind, a, b) = e {
            for (me, other) in [(a, b), (b, a)] {
                for go in targets(me, MSG_TRIGGER) {
                    if !go.active_in_hierarchy() { continue; }
                    for s in go.comps.clone() {
                        if s.c.base().destroyed || s.c.messages() & MSG_TRIGGER == 0 { continue; }
                        match kind {
                            0 => { crate::engine::scene::send(&s.c, "OnTriggerEnter", |c| c.on_trigger_enter(other)); }
                            1 => { crate::engine::scene::send(&s.c, "OnTriggerStay", |c| c.on_trigger_stay(other)); }
                            _ => { crate::engine::scene::send(&s.c, "OnTriggerExit", |c| c.on_trigger_exit(other)); }
                        }
                    }
                }
            }
        }
    }
    for e in &evs {
        if let Ev::Collide(kind, gos, col) = e {
            for go in gos {
                if !go.active_in_hierarchy() { continue; }
                for s in go.comps.clone() {
                    if s.c.base().destroyed || s.c.messages() & MSG_COLLISION == 0 { continue; }
                    match kind {
                        0 => { crate::engine::scene::send(&s.c, "OnCollisionEnter", |c| c.on_collision_enter(col)); }
                        1 => { crate::engine::scene::send(&s.c, "OnCollisionStay", |c| c.on_collision_stay(col)); }
                        _ => { crate::engine::scene::send(&s.c, "OnCollisionExit", |c| c.on_collision_exit(col)); }
                    }
                }
            }
        }
    }
}

#[allow(dead_code)]
pub(crate) fn _assert_component<T: Component>() {}

#[cfg(test)]
mod project_settings_tests {
    use super::*;

    #[test]
    fn btb1_dynamics_manager_applies() {
        let s = crate::btb1::btb1_physics_defaults();
        apply_project_settings(&s);
        assert_eq!(gravity(), Vec3::new(0.0, -13.0, 0.0));
        assert_eq!(sleep_velocity(), 0.15);
        assert_eq!(sleep_angular_velocity(), 0.14);
        assert_eq!(max_angular_velocity(), 1000.0);
        assert_eq!(default_solver_iterations(), 10);
        assert!(queries_hit_triggers());
        // Row 0 = ef1fceff little-endian: layer 0 does not collide with layer 4 (0xef = 1110_1111).
        assert_eq!(layer_collision_mask(0), 0xffce1fef);
        assert!(get_ignore_layer_collision(0, 4));
        assert!(!get_ignore_layer_collision(0, 0));
        // New Rigidbodies take the project defaults.
        let rb = crate::engine::physics::Rigidbody::new();
        assert_eq!(rb.max_angular_velocity, 1000.0);
        assert_eq!(rb.solver_iterations, 10);
        assert_eq!((rb.sleep_velocity, rb.sleep_angular_velocity), (0.15, 0.14));
    }
}
/// Render interpolation. PORT: the games draw at 60 fps and step physics at 50 Hz (fixedDeltaTime 0.02), so
/// every sixth frame showed no step (the boss froze for a frame) and the next step carried two frames of the
/// Update-applied stand-up force (his head popped up ~4 mm): a constant small shake on PC. Unity's
/// Rigidbody.interpolation smooths exactly this; the originals left it off. Here it is applied to drawing only:
/// every awake dynamic body's transform is put between its pose before and after the last step for the
/// cameras, and the exact local poses are put back right after, so scripts and physics never see it.
pub fn interpolate_for_render() -> Vec<(Gc<GameObject>, Vec3, Quat)> {
    let mut saved = Vec::new();
    #[cfg(not(target_arch = "wasm32"))]
    if std::env::var("PROBE_NOINTERP").is_ok() { return saved; }
    let fd = time::fixed_delta_time();
    if fd <= 0.0 { return saved; }
    let alpha = ((time::time() - time::fixed_time()) / fd).clamp(0.0, 1.0);
    let ph = phys();
    let p = ph.m();
    for rb in &p.bodies {
        let r = rb.m();
        if r.is_kinematic || r.st.handle.is_none() || r.base.destroyed { continue; }
        let Some((pp, pr)) = r.st.prev_pose else { continue };
        if pp == r.st.w_pos && pr == r.st.w_rot { continue; }
        // A body whose transform a script moved since the step (a teleport not yet synced) is drawn where it is.
        let go = r.base.game_object();
        let (cp, cr, _) = world_trs(&go.transform);
        if (cp - r.st.w_pos).length_squared() > 1e-10 * (1.0 + cp.length_squared()) || cr.dot(r.st.w_rot).abs() < 1.0 - 2e-7 { continue; }
        let mut t = go.transform.clone();
        saved.push((go.clone(), t.local_position, t.local_rotation));
        let rq = if pr.dot(r.st.w_rot) < 0.0 { -pr } else { pr };
        set_world_pose(&mut t, pp.lerp(r.st.w_pos, alpha), rq.slerp(r.st.w_rot, alpha).normalize());
    }
    saved
}

/// Puts back the exact local poses interpolate_for_render changed (children first).
pub fn restore_after_render(saved: Vec<(Gc<GameObject>, Vec3, Quat)>) {
    for (go, lp, lr) in saved.into_iter().rev() {
        let mut t = go.transform.clone();
        t.local_position = lp;
        t.local_rotation = lr;
    }
}