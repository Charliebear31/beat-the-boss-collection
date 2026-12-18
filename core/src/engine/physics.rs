//! UnityEngine physics (Rigidbody, colliders, joints, queries, collision messages) on Rapier.
//!
//! Scripts use the components the way the C# used PhysX through Unity:
//! - `Rigidbody`, `Collider` (Box/Sphere/Capsule/Mesh in one type, see `ColliderShape`) and the joints
//!   (`ConfigurableJoint`, `CharacterJoint`, `HingeJoint`, `FixedJoint`, `SpringJoint`, in `joints`) are
//!   ordinary components with Unity's field names. Plain fields are read/written directly
//!   (`rb.m().velocity = v`, `cj.m().target_rotation = q`); the engine pushes changes to Rapier at the
//!   next physics step (like Unity with autoSyncTransforms off) and writes the simulated pose/velocity
//!   back after it.
//! - Methods with side effects (`add_force`, `move_position`, `sleep`...) take `self: &Gc<Self>`.
//! - Static `Physics.*` calls are free functions here (`physics::raycast`, `physics::ignore_collision`,
//!   `physics::set_gravity`...), in `query.rs` and `sim.rs`.
//! - `step()` runs once per fixed step after FixedUpdate (engine::tick), then sends
//!   OnTriggerEnter/Stay/Exit, then OnCollisionEnter/Stay/Exit, to every component on the collider's
//!   GameObject and on its Rigidbody's GameObject.
//! Coordinates are Unity's (left-handed data used as-is); angles in the Unity API are degrees.

mod conv;
pub mod joints;
pub mod query;
pub(crate) mod sim;
pub use sim::debug_body;
pub use sim::debug_collider;
pub use sim::{interpolate_for_render, restore_after_render};

pub use joints::*;
pub use query::*;
pub use sim::{
    bounce_threshold, default_solver_iterations, get_ignore_collision, get_ignore_layer_collision, gravity,
    ignore_collision, ignore_layer_collision, layer_collision_mask, queries_hit_backfaces, queries_hit_triggers,
    set_bounce_threshold, set_default_solver_iterations, set_gravity, set_queries_hit_backfaces,
    set_queries_hit_triggers, set_sleep_threshold, sleep_threshold, solver_substeps, set_solver_substeps, stats,
    step, sync_transforms, PhysicsStats,
};
pub use sim::{
    apply_project_settings, max_angular_velocity, set_max_angular_velocity, set_sleep_angular_velocity, set_sleep_velocity,
    sleep_angular_velocity, sleep_velocity, ProjectPhysics,
};

use super::gc::Gc;
use super::scene::{Base, Component, GameObject, Transform};
use glam::{Quat, Vec3};

// ------------------------------------------------------------------ enums

/// UnityEngine.ForceMode.
#[derive(Clone, Copy, PartialEq, Eq, Debug, Default)]
pub enum ForceMode {
    #[default]
    Force = 0,
    Acceleration = 5,
    Impulse = 1,
    VelocityChange = 2,
}

/// UnityEngine.RigidbodyConstraints (bit flags, same values).
pub mod constraints {
    pub const NONE: u32 = 0;
    pub const FREEZE_POSITION_X: u32 = 2;
    pub const FREEZE_POSITION_Y: u32 = 4;
    pub const FREEZE_POSITION_Z: u32 = 8;
    pub const FREEZE_POSITION: u32 = 14;
    pub const FREEZE_ROTATION_X: u32 = 16;
    pub const FREEZE_ROTATION_Y: u32 = 32;
    pub const FREEZE_ROTATION_Z: u32 = 64;
    pub const FREEZE_ROTATION: u32 = 112;
    pub const FREEZE_ALL: u32 = 126;
}

#[derive(Clone, Copy, PartialEq, Eq, Debug, Default)]
pub enum RigidbodyInterpolation {
    #[default]
    None = 0,
    Interpolate = 1,
    Extrapolate = 2,
}

#[derive(Clone, Copy, PartialEq, Eq, Debug, Default)]
pub enum CollisionDetectionMode {
    #[default]
    Discrete = 0,
    Continuous = 1,
    ContinuousDynamic = 2,
    ContinuousSpeculative = 3,
}

/// UnityEngine.PhysicMaterialCombine (same values; Rapier's precedence order matches Unity's).
#[derive(Clone, Copy, PartialEq, Eq, Debug, Default)]
pub enum PhysicMaterialCombine {
    #[default]
    Average = 0,
    Minimum = 1,
    Multiply = 2,
    Maximum = 3,
}

impl PhysicMaterialCombine {
    pub fn from_i32(v: i32) -> Self {
        match v { 1 => Self::Minimum, 2 => Self::Multiply, 3 => Self::Maximum, _ => Self::Average }
    }
}

/// UnityEngine.PhysicMaterial. Shared by reference like the C# object (`sharedMaterial`).
#[derive(Clone, Debug, PartialEq)]
pub struct PhysicMaterial {
    pub name: String,
    pub dynamic_friction: f32,
    pub static_friction: f32,
    pub bounciness: f32,
    pub friction_combine: PhysicMaterialCombine,
    pub bounce_combine: PhysicMaterialCombine,
}

impl Default for PhysicMaterial {
    /// The project's default material (Assets/PhysicMaterial/Default.physicMaterial = Unity's default).
    fn default() -> Self {
        PhysicMaterial {
            name: "Default".into(),
            dynamic_friction: 0.6,
            static_friction: 0.6,
            bounciness: 0.0,
            friction_combine: PhysicMaterialCombine::Average,
            bounce_combine: PhysicMaterialCombine::Average,
        }
    }
}

// ------------------------------------------------------------------ Collider

#[derive(Clone, Copy, PartialEq, Debug)]
pub enum ColliderShape {
    /// BoxCollider: center and size in the collider's local (scaled) space.
    Box { center: Vec3, size: Vec3 },
    /// SphereCollider.
    Sphere { center: Vec3, radius: f32 },
    /// CapsuleCollider; direction: 0 = X, 1 = Y, 2 = Z. `height` includes the two caps (Unity).
    Capsule { center: Vec3, radius: f32, height: f32, direction: u8 },
    /// MeshCollider (`Collider::mesh`, `Collider::convex`).
    Mesh,
}

/// Box/Sphere/Capsule/MeshCollider in one component type (`shape` says which).
pub struct Collider {
    pub base: Base,
    pub shape: ColliderShape,
    pub is_trigger: bool,
    /// MeshCollider.sharedMesh.
    pub mesh: Option<Gc<super::render::Mesh>>,
    /// MeshCollider.convex (non-convex meshes only on static or kinematic bodies, like PhysX).
    pub convex: bool,
    /// MeshCollider.smoothSphereCollisions (kept for scripts and copies).
    // PORT: PhysX smooths sphere-vs-mesh contact normals with it; Rapier has no such option, so it does not
    // change the simulation.
    pub smooth_sphere_collisions: bool,
    /// Collider.sharedMaterial (None = the project default material).
    pub shared_material: Option<Gc<PhysicMaterial>>,
    pub contact_offset: f32,
    pub(crate) st: sim::ColState,
}

impl Collider {
    fn with_shape(shape: ColliderShape) -> Self {
        Collider {
            base: Base::default(),
            shape,
            is_trigger: false,
            mesh: None,
            convex: false,
            smooth_sphere_collisions: false,
            shared_material: None,
            contact_offset: 0.01,
            st: sim::ColState::default(),
        }
    }
    /// `AddComponent<BoxCollider>()` with Unity's defaults (unit box).
    pub fn new_box(center: Vec3, size: Vec3) -> Self { Self::with_shape(ColliderShape::Box { center, size }) }
    pub fn new_sphere(center: Vec3, radius: f32) -> Self { Self::with_shape(ColliderShape::Sphere { center, radius }) }
    pub fn new_capsule(center: Vec3, radius: f32, height: f32, direction: u8) -> Self {
        Self::with_shape(ColliderShape::Capsule { center, radius, height, direction })
    }
    pub fn new_mesh(mesh: Gc<super::render::Mesh>, convex: bool) -> Self {
        let mut c = Self::with_shape(ColliderShape::Mesh);
        c.mesh = Some(mesh);
        c.convex = convex;
        c
    }
    pub fn is_box(&self) -> bool { matches!(self.shape, ColliderShape::Box { .. }) }
    pub fn is_sphere(&self) -> bool { matches!(self.shape, ColliderShape::Sphere { .. }) }
    pub fn is_capsule(&self) -> bool { matches!(self.shape, ColliderShape::Capsule { .. }) }
    pub fn is_mesh(&self) -> bool { matches!(self.shape, ColliderShape::Mesh) }
    /// The Rapier shape is rebuilt at the next step (shape fields, center and the mesh's address/size are
    /// compared every step already; call this after editing a MeshCollider's mesh in place).
    pub fn shape_changed(&mut self) { sim::invalidate_shape(self) }
    /// `meshCollider.sharedMesh = m` (rebuilt even when it is the same, edited mesh, like Unity).
    pub fn set_shared_mesh(self: &Gc<Self>, m: Option<Gc<super::render::Mesh>>) {
        let s = self.m();
        s.mesh = m;
        s.shape_changed();
    }
    /// `boxCollider.center` / `size`, `sphereCollider.radius`... setters for any shape.
    pub fn set_center(&mut self, c: Vec3) {
        match &mut self.shape {
            ColliderShape::Box { center, .. } | ColliderShape::Sphere { center, .. } | ColliderShape::Capsule { center, .. } => *center = c,
            _ => {}
        }
    }
    pub fn center(&self) -> Vec3 {
        match self.shape {
            ColliderShape::Box { center, .. } | ColliderShape::Sphere { center, .. } | ColliderShape::Capsule { center, .. } => center,
            _ => Vec3::ZERO,
        }
    }

    pub fn game_object(&self) -> Gc<GameObject> { self.base.game_object() }
    pub fn transform(&self) -> Gc<Transform> { self.base.transform() }

    /// `collider.attachedRigidbody`.
    pub fn attached_rigidbody(self: &Gc<Self>) -> Option<Gc<Rigidbody>> { sim::attached_rigidbody(self) }
    /// `collider.bounds` (world AABB): (min, max).
    pub fn bounds(self: &Gc<Self>) -> Bounds { sim::collider_bounds(self) }
    /// `collider.ClosestPoint(p)`: the point itself when inside.
    pub fn closest_point(self: &Gc<Self>, p: Vec3) -> Vec3 { query::collider_closest_point(self, p) }
    /// `collider.ClosestPointOnBounds(p)`.
    pub fn closest_point_on_bounds(self: &Gc<Self>, p: Vec3) -> Vec3 {
        let b = self.bounds();
        p.clamp(b.min, b.max)
    }
    /// `collider.Raycast(ray, out hit, maxDistance)` against this collider only.
    pub fn raycast(self: &Gc<Self>, origin: Vec3, dir: Vec3, max_distance: f32) -> Option<RaycastHit> {
        query::collider_raycast(self, origin, dir, max_distance)
    }
    /// `collider.enabled = v` (runs OnDisable/OnEnable like Unity).
    pub fn set_enabled(self: &Gc<Self>, v: bool) {
        let c: Gc<dyn Component> = self.clone();
        super::scene::set_enabled(&c, v);
    }
}

impl Component for Collider {
    crate::component_base!(Collider, 0);
    fn on_enable(self: Gc<Self>) { sim::register_collider(&self); }
    fn on_disable(self: Gc<Self>) { sim::unregister_collider(&self); }
    fn on_destroy(self: Gc<Self>) { sim::unregister_collider(&self); }
    fn clone_box(&self) -> Option<Box<dyn Component>> {
        Some(Box::new(Collider {
            base: Base { enabled: self.base.enabled, ..Base::default() },
            shape: self.shape,
            is_trigger: self.is_trigger,
            mesh: self.mesh.clone(),
            convex: self.convex,
            smooth_sphere_collisions: self.smooth_sphere_collisions,
            shared_material: self.shared_material.clone(),
            contact_offset: self.contact_offset,
            st: sim::ColState::default(),
        }))
    }
}

/// UnityEngine.Bounds as min/max.
#[derive(Clone, Copy, Debug, PartialEq, Default)]
pub struct Bounds {
    pub min: Vec3,
    pub max: Vec3,
}
impl Bounds {
    pub fn center(&self) -> Vec3 { (self.min + self.max) * 0.5 }
    pub fn size(&self) -> Vec3 { self.max - self.min }
    pub fn extents(&self) -> Vec3 { (self.max - self.min) * 0.5 }
    pub fn contains(&self, p: Vec3) -> bool { p.cmpge(self.min).all() && p.cmple(self.max).all() }
    pub fn encapsulate(&mut self, o: &Bounds) { self.min = self.min.min(o.min); self.max = self.max.max(o.max); }
    pub fn intersects(&self, o: &Bounds) -> bool { self.min.cmple(o.max).all() && o.min.cmple(self.max).all() }
}

// ------------------------------------------------------------------ Collision

/// UnityEngine.ContactPoint, as seen by the receiving collider.
#[derive(Clone)]
pub struct ContactPoint {
    pub point: Vec3,
    /// Points from the other collider toward this one (Unity).
    pub normal: Vec3,
    pub separation: f32,
    pub this_collider: Gc<Collider>,
    pub other_collider: Gc<Collider>,
}

/// UnityEngine.Collision as passed to OnCollision*: describes the OTHER object.
#[derive(Clone)]
pub struct Collision {
    pub collider: Gc<Collider>,
    pub rigidbody: Option<Gc<Rigidbody>>,
    /// The other object's Rigidbody GameObject if it has one, else the collider's (Unity).
    pub game_object: Gc<GameObject>,
    /// Velocity of the other object minus this one, at the contact.
    pub relative_velocity: Vec3,
    /// Total impulse applied to this object to resolve the contact (N*s).
    pub impulse: Vec3,
    pub contacts: Vec<ContactPoint>,
}

impl Collision {
    pub fn transform(&self) -> Gc<Transform> { self.game_object.transform.clone() }
    pub fn contact_count(&self) -> usize { self.contacts.len() }
    pub fn get_contact(&self, i: usize) -> &ContactPoint { &self.contacts[i] }
}

// ------------------------------------------------------------------ Rigidbody

pub struct Rigidbody {
    pub base: Base,
    pub mass: f32,
    pub drag: f32,
    pub angular_drag: f32,
    pub use_gravity: bool,
    pub is_kinematic: bool,
    /// Last simulated (or script-set) velocity; writing it sets the body's velocity at the next step.
    pub velocity: Vec3,
    /// Radians per second, world space.
    pub angular_velocity: Vec3,
    /// Local center of mass override (None = computed from the colliders, like Unity until set).
    pub center_of_mass: Option<Vec3>,
    /// Radians per second (project default 7).
    pub max_angular_velocity: f32,
    pub max_depenetration_velocity: f32,
    /// RigidbodyConstraints bits (`physics::constraints`).
    pub constraints: u32,
    pub interpolation: RigidbodyInterpolation,
    pub collision_detection_mode: CollisionDetectionMode,
    pub solver_iterations: i32,
    pub solver_velocity_iterations: i32,
    pub sleep_threshold: f32,
    /// Unity 4 `rigidbody.sleepVelocity` / `sleepAngularVelocity` (PhysX 2.8; 0 = use `sleep_threshold`).
    pub sleep_velocity: f32,
    pub sleep_angular_velocity: f32,
    pub detect_collisions: bool,
    /// Diagonal inertia tensor override (None = from the colliders, scaled to `mass`).
    pub inertia_tensor: Option<Vec3>,
    pub inertia_tensor_rotation: Quat,
    pub freeze_rotation: bool,
    pub(crate) st: sim::RbState,
}

impl Default for Rigidbody {
    fn default() -> Self { Rigidbody::new() }
}

impl Rigidbody {
    /// `AddComponent<Rigidbody>()` defaults (with this project's physics settings).
    pub fn new() -> Self {
        // Project defaults (DynamicsManager.asset, applied at boot by sim::apply_project_settings).
        let ps = sim::phys().settings.clone();
        Rigidbody {
            base: Base::default(),
            mass: 1.0,
            drag: 0.0,
            angular_drag: 0.05,
            use_gravity: true,
            is_kinematic: false,
            velocity: Vec3::ZERO,
            angular_velocity: Vec3::ZERO,
            center_of_mass: None,
            max_angular_velocity: ps.max_angular_velocity,
            max_depenetration_velocity: 10.0,
            constraints: 0,
            interpolation: RigidbodyInterpolation::None,
            collision_detection_mode: CollisionDetectionMode::Discrete,
            solver_iterations: ps.default_solver_iterations,
            solver_velocity_iterations: 1,
            sleep_threshold: ps.sleep_threshold,
            sleep_velocity: ps.sleep_velocity,
            sleep_angular_velocity: ps.sleep_angular_velocity,
            detect_collisions: true,
            inertia_tensor: None,
            inertia_tensor_rotation: Quat::IDENTITY,
            freeze_rotation: false,
            st: sim::RbState::default(),
        }
    }

    pub fn game_object(&self) -> Gc<GameObject> { self.base.game_object() }
    pub fn transform(&self) -> Gc<Transform> { self.base.transform() }

    /// `AddForce(f, mode)` (world space). Applied at the next physics step.
    pub fn add_force(self: &Gc<Self>, f: Vec3, mode: ForceMode) { sim::add_force(self, f, mode) }
    /// `AddRelativeForce(f, mode)` (body space).
    pub fn add_relative_force(self: &Gc<Self>, f: Vec3, mode: ForceMode) {
        let r = self.rotation();
        sim::add_force(self, r * f, mode)
    }
    /// `AddTorque(t, mode)` (world space).
    pub fn add_torque(self: &Gc<Self>, t: Vec3, mode: ForceMode) { sim::add_torque(self, t, mode) }
    pub fn add_relative_torque(self: &Gc<Self>, t: Vec3, mode: ForceMode) {
        let r = self.rotation();
        sim::add_torque(self, r * t, mode)
    }
    /// `AddForceAtPosition(f, p, mode)`.
    pub fn add_force_at_position(self: &Gc<Self>, f: Vec3, p: Vec3, mode: ForceMode) {
        let com = self.world_center_of_mass();
        sim::add_force(self, f, mode);
        sim::add_torque(self, (p - com).cross(f), mode);
    }
    /// `AddExplosionForce(force, center, radius, upwardsModifier, mode)` (PhysX/Unity formula).
    pub fn add_explosion_force(self: &Gc<Self>, force: f32, center: Vec3, radius: f32, upwards: f32, mode: ForceMode) {
        let com = self.world_center_of_mass();
        let c = center - Vec3::Y * upwards;
        let d = com - c;
        let l = d.length();
        if radius > 0.0 && l > radius { return; }
        let fall = if radius > 0.0 { 1.0 - l / radius } else { 1.0 };
        let dir = if l > 1e-6 { d / l } else { Vec3::Y };
        sim::add_force(self, dir * force * fall, mode);
    }
    /// `MovePosition(p)`: kinematic bodies move there over the step (pushing others); dynamic ones teleport.
    pub fn move_position(self: &Gc<Self>, p: Vec3) { self.m().st.move_pos = Some(p); }
    pub fn move_rotation(self: &Gc<Self>, q: Quat) { self.m().st.move_rot = Some(q.normalize()); }
    pub fn sleep(self: &Gc<Self>) { sim::sleep(self) }
    pub fn wake_up(self: &Gc<Self>) { sim::wake_up(self) }
    pub fn is_sleeping(self: &Gc<Self>) -> bool { sim::is_sleeping(self) }
    /// `rb.position` (the body's pose, not the transform).
    pub fn position(&self) -> Vec3 { sim::body_position(self) }
    pub fn rotation(&self) -> Quat { sim::body_rotation(self) }
    /// `rb.position = p`: teleports the body (and its transform).
    pub fn set_position(self: &Gc<Self>, p: Vec3) { sim::set_body_pose(self, Some(p), None) }
    pub fn set_rotation(self: &Gc<Self>, q: Quat) { sim::set_body_pose(self, None, Some(q)) }
    /// `rb.worldCenterOfMass`.
    pub fn world_center_of_mass(&self) -> Vec3 { self.position() + self.rotation() * self.center_of_mass_local() }
    /// `rb.centerOfMass` getter (local).
    pub fn center_of_mass_local(&self) -> Vec3 { self.center_of_mass.unwrap_or(self.st.auto_com) }
    pub fn set_center_of_mass(&mut self, c: Vec3) { self.center_of_mass = Some(c); }
    pub fn reset_center_of_mass(&mut self) { self.center_of_mass = None; }
    pub fn reset_inertia_tensor(&mut self) { self.inertia_tensor = None; }
    /// `rb.inertiaTensor` getter.
    pub fn inertia_tensor_get(&self) -> Vec3 { self.inertia_tensor.unwrap_or(self.st.auto_inertia) }
    /// `GetPointVelocity(worldPoint)`.
    pub fn get_point_velocity(&self, p: Vec3) -> Vec3 {
        self.velocity + self.angular_velocity.cross(p - self.world_center_of_mass())
    }
    pub fn get_relative_point_velocity(&self, local: Vec3) -> Vec3 {
        let p = self.position() + self.rotation() * local;
        self.get_point_velocity(p)
    }
}

impl Component for Rigidbody {
    crate::component_base!(Rigidbody, 0);
    fn on_enable(self: Gc<Self>) { sim::register_body(&self); }
    fn on_disable(self: Gc<Self>) { sim::unregister_body(&self); }
    fn on_destroy(self: Gc<Self>) { sim::unregister_body(&self); }
    fn clone_box(&self) -> Option<Box<dyn Component>> {
        Some(Box::new(Rigidbody {
            base: Base { enabled: self.base.enabled, ..Base::default() },
            mass: self.mass,
            drag: self.drag,
            angular_drag: self.angular_drag,
            use_gravity: self.use_gravity,
            is_kinematic: self.is_kinematic,
            velocity: self.velocity,
            angular_velocity: self.angular_velocity,
            center_of_mass: self.center_of_mass,
            max_angular_velocity: self.max_angular_velocity,
            max_depenetration_velocity: self.max_depenetration_velocity,
            constraints: self.constraints,
            interpolation: self.interpolation,
            collision_detection_mode: self.collision_detection_mode,
            solver_iterations: self.solver_iterations,
            solver_velocity_iterations: self.solver_velocity_iterations,
            sleep_threshold: self.sleep_threshold,
            sleep_velocity: self.sleep_velocity,
            sleep_angular_velocity: self.sleep_angular_velocity,
            detect_collisions: self.detect_collisions,
            inertia_tensor: self.inertia_tensor,
            inertia_tensor_rotation: self.inertia_tensor_rotation,
            freeze_rotation: self.freeze_rotation,
            st: sim::RbState::default(),
        }))
    }
}
