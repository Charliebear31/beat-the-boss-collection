//! Unity joints on Rapier impulse joints: ConfigurableJoint (the PhysX D6 joint), CharacterJoint,
//! HingeJoint, FixedJoint, SpringJoint. Every Unity joint is described as one `D6` (motions, limits,
//! drives, targets) and built as up to four Rapier generic joints between the same two bodies:
//! - main: locked axes, hard limits, drives (force-based motors = PhysX drives),
//! - coupled linear limit (2-3 Limited linear axes share one distance limit, like PhysX),
//! - soft limits (limit spring > 0) as softened limit rows, one joint per spring setting.
//! Conventions (PhysX through Unity, actor0 = this body):
//! - The rest pose is the bodies' relative pose when the joint is configured (connectedBody/anchor/axis
//!   change re-captures it).
//! - Joint frame: X = axis, Y = secondaryAxis (orthogonalized), Z = X x Y; anchor in the transform's local
//!   (scaled) space.
//! - `targetRotation` is inverted: the drive holds this body at `inverse(targetRotation)` relative to the
//!   connected body in joint space; `targetPosition`/`targetVelocity`/`targetAngularVelocity` likewise.
//! - Slerp and X/YZ drives both become three per-axis angular motors on the target's 2*asin(q.xyz)
//!   (Rapier's angular motor measure), so the equilibrium is exactly the target rotation.

use super::conv::*;
use super::sim::Phys;
use super::Rigidbody;
use crate::engine::gc::Gc;
use crate::engine::scene::{Base, Component, GameObject, Remap};
use glam::{Mat3, Quat, Vec3};
use rapier3d::dynamics::{GenericJoint, ImpulseJointHandle, JointAxesMask, JointAxis, MotorModel};
use rapier3d::dynamics::SpringCoefficients;

// ------------------------------------------------------------------ Unity value types

#[derive(Clone, Copy, PartialEq, Eq, Debug, Default)]
pub enum ConfigurableJointMotion {
    Locked = 0,
    Limited = 1,
    #[default]
    Free = 2,
}
impl ConfigurableJointMotion {
    pub fn from_i32(v: i32) -> Self { match v { 0 => Self::Locked, 1 => Self::Limited, _ => Self::Free } }
}

#[derive(Clone, Copy, PartialEq, Eq, Debug, Default)]
pub enum RotationDriveMode {
    #[default]
    XYAndZ = 0,
    Slerp = 1,
}

#[derive(Clone, Copy, PartialEq, Eq, Debug, Default)]
pub enum JointProjectionMode {
    #[default]
    None = 0,
    PositionAndRotation = 1,
    PositionOnly = 2,
}

#[derive(Clone, Copy, PartialEq, Debug, Default)]
pub struct SoftJointLimit {
    /// Distance (linear) or degrees (angular).
    pub limit: f32,
    pub bounciness: f32,
    pub contact_distance: f32,
}
impl SoftJointLimit {
    pub fn new(limit: f32) -> Self { SoftJointLimit { limit, ..Default::default() } }
}

#[derive(Clone, Copy, PartialEq, Debug, Default)]
pub struct SoftJointLimitSpring {
    pub spring: f32,
    pub damper: f32,
}

#[derive(Clone, Copy, PartialEq, Debug)]
pub struct JointDrive {
    pub position_spring: f32,
    pub position_damper: f32,
    pub maximum_force: f32,
}
impl Default for JointDrive {
    fn default() -> Self { JointDrive { position_spring: 0.0, position_damper: 0.0, maximum_force: f32::MAX } }
}
impl JointDrive {
    fn active(&self) -> bool { self.position_spring > 0.0 || self.position_damper > 0.0 }
}

/// HingeJoint.limits (degrees).
#[derive(Clone, Copy, PartialEq, Debug, Default)]
pub struct JointLimits {
    pub min: f32,
    pub max: f32,
    pub bounciness: f32,
    pub bounce_min_velocity: f32,
    pub contact_distance: f32,
}

/// HingeJoint.motor (targetVelocity in degrees per second).
#[derive(Clone, Copy, PartialEq, Debug, Default)]
pub struct JointMotor {
    pub target_velocity: f32,
    pub force: f32,
    pub free_spin: bool,
}

/// HingeJoint.spring (targetPosition in degrees).
#[derive(Clone, Copy, PartialEq, Debug, Default)]
pub struct JointSpring {
    pub spring: f32,
    pub damper: f32,
    pub target_position: f32,
}

// ------------------------------------------------------------------ state shared by all joints

#[derive(Clone, PartialEq, Debug)]
struct FrameKey {
    body: u64,
    conn: u64,
    anchor: Vec3,
    axis: Vec3,
    secondary: Vec3,
    conn_anchor: Option<Vec3>,
    world: bool,
    scale: Vec3,
    conn_scale: Vec3,
}

#[derive(Default)]
pub(crate) struct JointState {
    pub handles: Vec<ImpulseJointHandle>,
    frame_key: Option<FrameKey>,
    /// Joint frames in the connected body's (or world's) and this body's local space.
    f1: (Vec3, Quat),
    f2: (Vec3, Quat),
    applied: Option<(D6, f32, f32)>,
    pub broken: bool,
    pub force: Vec3,
    pub torque: Vec3,
    body: Option<Gc<Rigidbody>>,
    /// This body's and the connected body's world poses when the joint was enabled (Unity creates the PhysX joint
    /// and fixes its rest pose then, at Awake/OnEnable, before any Start moves things). Used by the first capture.
    enable_pose: Option<((Vec3, Quat), Option<(Vec3, Quat)>)>,
}

/// Every joint as a PhysX D6 description (Unity units: degrees, joint space).
#[derive(Clone, PartialEq, Debug, Default)]
pub(crate) struct D6 {
    anchor: Vec3,
    axis: Vec3,
    secondary: Vec3,
    auto: bool,
    conn_anchor: Vec3,
    world_space: bool,
    /// x, y, z, angular x, y, z
    motion: [ConfigurableJointMotion; 6],
    lin_limit: f32,
    lin_spring: SoftJointLimitSpring,
    low_x: f32,
    high_x: f32,
    x_spring: SoftJointLimitSpring,
    y_limit: f32,
    z_limit: f32,
    yz_spring: SoftJointLimitSpring,
    lin_drive: [JointDrive; 3],
    /// Desired position of this body's anchor relative to the connected anchor (joint space).
    rel_pos: Vec3,
    rel_vel: Vec3,
    ang_drive: [JointDrive; 3],
    /// Desired rotation of this body's joint frame relative to the connected one.
    rel_rot: Quat,
    rel_angvel: Vec3,
    /// Velocity-only angular X drive (hinge motor).
    enable_collision: bool,
    break_force: f32,
    break_torque: f32,
    projection: Option<f32>,
    /// SpringJoint: a true spring (PhysX 2.8 distance joint), not a ConfigurableJoint soft limit.
    distance_spring: bool,
}

/// A registered joint component.
#[derive(Clone)]
pub(crate) enum JointRef {
    Cfg(Gc<ConfigurableJoint>),
    Char(Gc<CharacterJoint>),
    Hinge(Gc<HingeJoint>),
    Fixed(Gc<FixedJoint>),
    Spring(Gc<SpringJoint>),
}

macro_rules! each {
    ($s:expr, $j:ident => $e:expr) => {
        match $s {
            JointRef::Cfg($j) => $e,
            JointRef::Char($j) => $e,
            JointRef::Hinge($j) => $e,
            JointRef::Fixed($j) => $e,
            JointRef::Spring($j) => $e,
        }
    };
}

impl JointRef {
    fn addr(&self) -> usize { each!(self, j => j.addr()) }
    pub fn same(&self, o: &JointRef) -> bool { self.addr() == o.addr() }
    fn base(&self) -> &Base { each!(self, j => &j.base) }
    fn st(&self) -> &mut JointState { each!(self, j => &mut j.m().st) }
    fn connected(&self) -> Option<Gc<Rigidbody>> { each!(self, j => j.connected_body.clone()) }
    /// Records both bodies' world poses now (OnEnable) for the first rest-pose capture (see sync_one).
    fn record_enable_pose(&self) {
        if self.st().frame_key.is_some() { return; }
        let t = &self.base().game_object().transform;
        let c = self.connected().map(|c| { let ct = &c.base.game_object().transform; (ct.position(), ct.rotation()) });
        self.st().enable_pose = Some(((t.position(), t.rotation()), c));
    }
    fn desc(&self) -> D6 {
        match self {
            JointRef::Cfg(j) => j.desc(),
            JointRef::Char(j) => j.desc(),
            JointRef::Hinge(j) => j.desc(),
            JointRef::Fixed(j) => j.desc(),
            JointRef::Spring(j) => j.desc(),
        }
    }
    fn set_connected_anchor(&self, v: Vec3) { each!(self, j => j.m().connected_anchor = v) }
    /// Destroys the joint component (after OnJointBreak).
    pub fn destroy_component(&self) {
        let go = self.base().game_object();
        let a = self.addr();
        if let Some(s) = go.comps.iter().find(|s| s.c.addr() == a).cloned() {
            crate::engine::scene::destroy_component(&s);
        }
    }
}

// ------------------------------------------------------------------ the components

macro_rules! joint_component {
    ($t:ident, $variant:ident) => {
        impl Component for $t {
            crate::component_base!($t, 0);
            fn on_enable(self: Gc<Self>) { let r = JointRef::$variant(self.clone()); r.record_enable_pose(); super::sim::register_joint(r); }
            fn on_disable(self: Gc<Self>) { super::sim::unregister_joint(&JointRef::$variant(self.clone())); }
            fn on_destroy(self: Gc<Self>) { super::sim::unregister_joint(&JointRef::$variant(self.clone())); }
            fn clone_box(&self) -> Option<Box<dyn Component>> {
                let mut c = self.clone_fields();
                c.base = Base { enabled: self.base.enabled, ..Base::default() };
                Some(Box::new(c))
            }
            fn remap(&mut self, map: &Remap) {
                if let Some(b) = &self.connected_body { self.connected_body = Some(map.comp(b)); }
            }
        }
        impl $t {
            /// `joint.currentForce` (world space, N).
            pub fn current_force(&self) -> Vec3 { self.st.force }
            /// `joint.currentTorque` (world space, N*m).
            pub fn current_torque(&self) -> Vec3 { self.st.torque }
            pub fn game_object(&self) -> Gc<GameObject> { self.base.game_object() }
        }
    };
}

/// UnityEngine.ConfigurableJoint (defaults as `AddComponent<ConfigurableJoint>()`: all motions Free).
#[derive(Clone)]
pub struct ConfigurableJoint {
    pub base: Base,
    pub connected_body: Option<Gc<Rigidbody>>,
    pub anchor: Vec3,
    pub axis: Vec3,
    pub secondary_axis: Vec3,
    pub auto_configure_connected_anchor: bool,
    pub connected_anchor: Vec3,
    pub x_motion: ConfigurableJointMotion,
    pub y_motion: ConfigurableJointMotion,
    pub z_motion: ConfigurableJointMotion,
    pub angular_x_motion: ConfigurableJointMotion,
    pub angular_y_motion: ConfigurableJointMotion,
    pub angular_z_motion: ConfigurableJointMotion,
    pub linear_limit_spring: SoftJointLimitSpring,
    pub linear_limit: SoftJointLimit,
    pub angular_x_limit_spring: SoftJointLimitSpring,
    pub low_angular_x_limit: SoftJointLimit,
    pub high_angular_x_limit: SoftJointLimit,
    pub angular_yz_limit_spring: SoftJointLimitSpring,
    pub angular_y_limit: SoftJointLimit,
    pub angular_z_limit: SoftJointLimit,
    pub target_position: Vec3,
    pub target_velocity: Vec3,
    pub x_drive: JointDrive,
    pub y_drive: JointDrive,
    pub z_drive: JointDrive,
    pub target_rotation: Quat,
    /// Radians per second, joint space.
    pub target_angular_velocity: Vec3,
    pub rotation_drive_mode: RotationDriveMode,
    pub angular_x_drive: JointDrive,
    pub angular_yz_drive: JointDrive,
    pub slerp_drive: JointDrive,
    pub projection_mode: JointProjectionMode,
    pub projection_distance: f32,
    pub projection_angle: f32,
    pub configured_in_world_space: bool,
    /// Not simulated differently (see PIECE.md).
    pub swap_bodies: bool,
    pub break_force: f32,
    pub break_torque: f32,
    pub enable_collision: bool,
    pub enable_preprocessing: bool,
    /// Not supported by Rapier (kept for the game code; see PIECE.md).
    pub mass_scale: f32,
    pub connected_mass_scale: f32,
    pub(crate) st: JointState,
}

impl Clone for JointState {
    fn clone(&self) -> Self { JointState::default() }
}

impl Default for ConfigurableJoint {
    fn default() -> Self { Self::new() }
}

impl ConfigurableJoint {
    pub fn new() -> Self {
        use ConfigurableJointMotion::Free;
        ConfigurableJoint {
            base: Base::default(),
            connected_body: None,
            anchor: Vec3::ZERO,
            axis: Vec3::X,
            secondary_axis: Vec3::Y,
            auto_configure_connected_anchor: true,
            connected_anchor: Vec3::ZERO,
            x_motion: Free,
            y_motion: Free,
            z_motion: Free,
            angular_x_motion: Free,
            angular_y_motion: Free,
            angular_z_motion: Free,
            linear_limit_spring: SoftJointLimitSpring::default(),
            linear_limit: SoftJointLimit::default(),
            angular_x_limit_spring: SoftJointLimitSpring::default(),
            low_angular_x_limit: SoftJointLimit::default(),
            high_angular_x_limit: SoftJointLimit::default(),
            angular_yz_limit_spring: SoftJointLimitSpring::default(),
            angular_y_limit: SoftJointLimit::default(),
            angular_z_limit: SoftJointLimit::default(),
            target_position: Vec3::ZERO,
            target_velocity: Vec3::ZERO,
            x_drive: JointDrive::default(),
            y_drive: JointDrive::default(),
            z_drive: JointDrive::default(),
            target_rotation: Quat::IDENTITY,
            target_angular_velocity: Vec3::ZERO,
            rotation_drive_mode: RotationDriveMode::XYAndZ,
            angular_x_drive: JointDrive::default(),
            angular_yz_drive: JointDrive::default(),
            slerp_drive: JointDrive::default(),
            projection_mode: JointProjectionMode::None,
            projection_distance: 0.1,
            projection_angle: 180.0,
            configured_in_world_space: false,
            swap_bodies: false,
            break_force: f32::INFINITY,
            break_torque: f32::INFINITY,
            enable_collision: false,
            enable_preprocessing: true,
            mass_scale: 1.0,
            connected_mass_scale: 1.0,
            st: JointState::default(),
        }
    }
    fn clone_fields(&self) -> Self { self.clone() }
    /// All linear and angular motions at once (ported code sets them in chains).
    pub fn set_motions(&mut self, lin: ConfigurableJointMotion, ang: ConfigurableJointMotion) {
        self.x_motion = lin;
        self.y_motion = lin;
        self.z_motion = lin;
        self.angular_x_motion = ang;
        self.angular_y_motion = ang;
        self.angular_z_motion = ang;
    }
    fn desc(&self) -> D6 {
        let (ad, a_rot) = match self.rotation_drive_mode {
            RotationDriveMode::Slerp => ([self.slerp_drive; 3], ()),
            RotationDriveMode::XYAndZ => ([self.angular_x_drive, self.angular_yz_drive, self.angular_yz_drive], ()),
        };
        let _ = a_rot;
        D6 {
            anchor: self.anchor,
            axis: self.axis,
            secondary: self.secondary_axis,
            auto: self.auto_configure_connected_anchor,
            conn_anchor: if self.auto_configure_connected_anchor { Vec3::ZERO } else { self.connected_anchor },
            world_space: self.configured_in_world_space,
            motion: [self.x_motion, self.y_motion, self.z_motion, self.angular_x_motion, self.angular_y_motion, self.angular_z_motion],
            lin_limit: self.linear_limit.limit,
            lin_spring: self.linear_limit_spring,
            low_x: self.low_angular_x_limit.limit,
            high_x: self.high_angular_x_limit.limit,
            x_spring: self.angular_x_limit_spring,
            y_limit: self.angular_y_limit.limit,
            z_limit: self.angular_z_limit.limit,
            yz_spring: self.angular_yz_limit_spring,
            lin_drive: [self.x_drive, self.y_drive, self.z_drive],
            rel_pos: -self.target_position,
            rel_vel: -self.target_velocity,
            ang_drive: ad,
            rel_rot: self.target_rotation.normalize().inverse(),
            rel_angvel: -self.target_angular_velocity,
            enable_collision: self.enable_collision,
            break_force: self.break_force,
            break_torque: self.break_torque,
            projection: if self.projection_mode != JointProjectionMode::None { Some(self.projection_distance) } else { None },
            distance_spring: false,
        }
    }
}
joint_component!(ConfigurableJoint, Cfg);

/// UnityEngine.CharacterJoint (PhysX D6: linear locked, twist about `axis`, swing1 about `swing_axis`).
#[derive(Clone)]
pub struct CharacterJoint {
    pub base: Base,
    pub connected_body: Option<Gc<Rigidbody>>,
    pub anchor: Vec3,
    pub axis: Vec3,
    pub swing_axis: Vec3,
    pub auto_configure_connected_anchor: bool,
    pub connected_anchor: Vec3,
    pub twist_limit_spring: SoftJointLimitSpring,
    pub low_twist_limit: SoftJointLimit,
    pub high_twist_limit: SoftJointLimit,
    pub swing_limit_spring: SoftJointLimitSpring,
    pub swing1_limit: SoftJointLimit,
    pub swing2_limit: SoftJointLimit,
    pub enable_projection: bool,
    pub projection_distance: f32,
    pub projection_angle: f32,
    pub break_force: f32,
    pub break_torque: f32,
    pub enable_collision: bool,
    pub enable_preprocessing: bool,
    pub mass_scale: f32,
    pub connected_mass_scale: f32,
    pub(crate) st: JointState,
}

impl Default for CharacterJoint {
    fn default() -> Self { Self::new() }
}

impl CharacterJoint {
    pub fn new() -> Self {
        CharacterJoint {
            base: Base::default(),
            connected_body: None,
            anchor: Vec3::ZERO,
            axis: Vec3::X,
            swing_axis: Vec3::Y,
            auto_configure_connected_anchor: true,
            connected_anchor: Vec3::ZERO,
            twist_limit_spring: SoftJointLimitSpring::default(),
            low_twist_limit: SoftJointLimit::new(-20.0),
            high_twist_limit: SoftJointLimit::new(70.0),
            swing_limit_spring: SoftJointLimitSpring::default(),
            swing1_limit: SoftJointLimit::new(40.0),
            swing2_limit: SoftJointLimit::new(40.0),
            enable_projection: false,
            projection_distance: 0.1,
            projection_angle: 180.0,
            break_force: f32::INFINITY,
            break_torque: f32::INFINITY,
            enable_collision: false,
            enable_preprocessing: true,
            mass_scale: 1.0,
            connected_mass_scale: 1.0,
            st: JointState::default(),
        }
    }
    fn clone_fields(&self) -> Self { self.clone() }
    fn desc(&self) -> D6 {
        use ConfigurableJointMotion::{Limited, Locked};
        D6 {
            anchor: self.anchor,
            axis: self.axis,
            secondary: self.swing_axis,
            auto: self.auto_configure_connected_anchor,
            conn_anchor: if self.auto_configure_connected_anchor { Vec3::ZERO } else { self.connected_anchor },
            motion: [Locked, Locked, Locked, Limited, Limited, Limited],
            low_x: self.low_twist_limit.limit,
            high_x: self.high_twist_limit.limit,
            x_spring: self.twist_limit_spring,
            y_limit: self.swing1_limit.limit,
            z_limit: self.swing2_limit.limit,
            yz_spring: self.swing_limit_spring,
            rel_rot: Quat::IDENTITY,
            enable_collision: self.enable_collision,
            break_force: self.break_force,
            break_torque: self.break_torque,
            projection: if self.enable_projection { Some(self.projection_distance) } else { None },
            ..D6::default()
        }
    }
}
joint_component!(CharacterJoint, Char);

/// UnityEngine.HingeJoint (rotation about `axis` only).
#[derive(Clone)]
pub struct HingeJoint {
    pub base: Base,
    pub connected_body: Option<Gc<Rigidbody>>,
    pub anchor: Vec3,
    pub axis: Vec3,
    pub auto_configure_connected_anchor: bool,
    pub connected_anchor: Vec3,
    pub use_limits: bool,
    pub limits: JointLimits,
    pub use_motor: bool,
    pub motor: JointMotor,
    pub use_spring: bool,
    pub spring: JointSpring,
    pub break_force: f32,
    pub break_torque: f32,
    pub enable_collision: bool,
    pub enable_preprocessing: bool,
    pub mass_scale: f32,
    pub connected_mass_scale: f32,
    pub(crate) st: JointState,
}

impl Default for HingeJoint {
    fn default() -> Self { Self::new() }
}

impl HingeJoint {
    pub fn new() -> Self {
        HingeJoint {
            base: Base::default(),
            connected_body: None,
            anchor: Vec3::ZERO,
            axis: Vec3::X,
            auto_configure_connected_anchor: true,
            connected_anchor: Vec3::ZERO,
            use_limits: false,
            limits: JointLimits::default(),
            use_motor: false,
            motor: JointMotor::default(),
            use_spring: false,
            spring: JointSpring::default(),
            break_force: f32::INFINITY,
            break_torque: f32::INFINITY,
            enable_collision: false,
            enable_preprocessing: true,
            mass_scale: 1.0,
            connected_mass_scale: 1.0,
            st: JointState::default(),
        }
    }
    fn clone_fields(&self) -> Self { self.clone() }
    fn desc(&self) -> D6 {
        use ConfigurableJointMotion::{Free, Limited, Locked};
        let mut d = D6 {
            anchor: self.anchor,
            axis: self.axis,
            secondary: Vec3::Y,
            auto: self.auto_configure_connected_anchor,
            conn_anchor: if self.auto_configure_connected_anchor { Vec3::ZERO } else { self.connected_anchor },
            motion: [Locked, Locked, Locked, if self.use_limits { Limited } else { Free }, Locked, Locked],
            low_x: self.limits.min,
            high_x: self.limits.max,
            rel_rot: Quat::IDENTITY,
            enable_collision: self.enable_collision,
            break_force: self.break_force,
            break_torque: self.break_torque,
            ..D6::default()
        };
        if self.use_spring {
            d.ang_drive[0] = JointDrive { position_spring: self.spring.spring, position_damper: self.spring.damper, maximum_force: f32::MAX };
            d.rel_rot = Quat::from_axis_angle(Vec3::X, self.spring.target_position.to_radians());
        }
        if self.use_motor && !self.motor.free_spin {
            // A velocity drive limited by the motor force (PhysX revolute drive).
            let mut dr = d.ang_drive[0];
            dr.position_damper = dr.position_damper.max(1.0e5);
            dr.maximum_force = self.motor.force.max(0.0);
            d.ang_drive[0] = dr;
            d.rel_angvel = Vec3::new(self.motor.target_velocity.to_radians(), 0.0, 0.0);
        }
        d
    }
    /// `hinge.angle` in degrees (this body's twist about the axis relative to the rest pose).
    pub fn angle(&self) -> f32 {
        let q = relative_rotation(&self.st, self.connected_body.as_ref(), &self.base);
        let q = if q.w < 0.0 { -q } else { q };
        (2.0 * q.x.atan2(q.w)).to_degrees()
    }
    /// `hinge.velocity` in degrees per second.
    pub fn velocity(&self) -> f32 {
        let Some(b) = self.base.game_object().get_component::<Rigidbody>() else { return 0.0 };
        let wc = self.connected_body.as_ref().map(|c| c.angular_velocity).unwrap_or(Vec3::ZERO);
        let axis_w = b.rotation() * (self.st.f2.1 * Vec3::X);
        (b.angular_velocity - wc).dot(axis_w).to_degrees()
    }
}
joint_component!(HingeJoint, Hinge);

/// UnityEngine.FixedJoint.
#[derive(Clone)]
pub struct FixedJoint {
    pub base: Base,
    pub connected_body: Option<Gc<Rigidbody>>,
    pub anchor: Vec3,
    pub auto_configure_connected_anchor: bool,
    pub connected_anchor: Vec3,
    pub break_force: f32,
    pub break_torque: f32,
    pub enable_collision: bool,
    pub enable_preprocessing: bool,
    pub mass_scale: f32,
    pub connected_mass_scale: f32,
    pub(crate) st: JointState,
}

impl Default for FixedJoint {
    fn default() -> Self { Self::new() }
}

impl FixedJoint {
    pub fn new() -> Self {
        FixedJoint {
            base: Base::default(),
            connected_body: None,
            anchor: Vec3::ZERO,
            auto_configure_connected_anchor: true,
            connected_anchor: Vec3::ZERO,
            break_force: f32::INFINITY,
            break_torque: f32::INFINITY,
            enable_collision: false,
            enable_preprocessing: true,
            mass_scale: 1.0,
            connected_mass_scale: 1.0,
            st: JointState::default(),
        }
    }
    pub fn connected_to(body: &Gc<Rigidbody>) -> Self {
        let mut j = Self::new();
        j.connected_body = Some(body.clone());
        j
    }
    fn clone_fields(&self) -> Self { self.clone() }
    fn desc(&self) -> D6 {
        use ConfigurableJointMotion::Locked;
        // Unity's FixedJoint has no anchor settings (none in its inspector or docs): it locks the bodies in
        // the relative pose they have when the joint is created, whatever the serialized anchor /
        // connectedAnchor / autoConfigureConnectedAnchor say. So the rest pose is always taken from the
        // current poses (auto). Found in the 2026-11-28 play test: the saloon's "garbo mask 2" has FixedJoints
        // on its shins with no connected body, autoConfigure 0 and connectedAnchor (0, 1.67, 0) (saloon.prefab);
        // read as a world anchor they dragged the NPC ~1000 units to the world origin and flung its parts up
        // into the school, where one hit Mrs. Slitherss (OnHit -> lasers on the player).
        D6 {
            anchor: self.anchor,
            axis: Vec3::X,
            secondary: Vec3::Y,
            auto: true,
            conn_anchor: Vec3::ZERO,
            motion: [Locked; 6],
            rel_rot: Quat::IDENTITY,
            enable_collision: self.enable_collision,
            break_force: self.break_force,
            break_torque: self.break_torque,
            ..D6::default()
        }
    }
}
joint_component!(FixedJoint, Fixed);

/// UnityEngine.SpringJoint: a soft distance limit (spring beyond `max_distance`, angular free).
#[derive(Clone)]
pub struct SpringJoint {
    pub base: Base,
    pub connected_body: Option<Gc<Rigidbody>>,
    pub anchor: Vec3,
    pub auto_configure_connected_anchor: bool,
    pub connected_anchor: Vec3,
    pub spring: f32,
    pub damper: f32,
    pub min_distance: f32,
    pub max_distance: f32,
    pub tolerance: f32,
    pub break_force: f32,
    pub break_torque: f32,
    pub enable_collision: bool,
    pub enable_preprocessing: bool,
    pub mass_scale: f32,
    pub connected_mass_scale: f32,
    pub(crate) st: JointState,
}

impl Default for SpringJoint {
    fn default() -> Self { Self::new() }
}

impl SpringJoint {
    pub fn new() -> Self {
        SpringJoint {
            base: Base::default(),
            connected_body: None,
            anchor: Vec3::ZERO,
            auto_configure_connected_anchor: true,
            connected_anchor: Vec3::ZERO,
            spring: 10.0,
            damper: 0.2,
            min_distance: 0.0,
            max_distance: 0.0,
            tolerance: 0.025,
            break_force: f32::INFINITY,
            break_torque: f32::INFINITY,
            enable_collision: false,
            enable_preprocessing: true,
            mass_scale: 1.0,
            connected_mass_scale: 1.0,
            st: JointState::default(),
        }
    }
    fn clone_fields(&self) -> Self { self.clone() }
    fn desc(&self) -> D6 {
        use ConfigurableJointMotion::{Free, Limited};
        D6 {
            anchor: self.anchor,
            axis: Vec3::X,
            secondary: Vec3::Y,
            auto: self.auto_configure_connected_anchor,
            conn_anchor: if self.auto_configure_connected_anchor { Vec3::ZERO } else { self.connected_anchor },
            motion: [Limited, Limited, Limited, Free, Free, Free],
            lin_limit: self.max_distance.max(0.0),
            lin_spring: SoftJointLimitSpring { spring: self.spring.max(1e-3), damper: self.damper },
            distance_spring: true,
            rel_rot: Quat::IDENTITY,
            enable_collision: self.enable_collision,
            break_force: self.break_force,
            break_torque: self.break_torque,
            ..D6::default()
        }
    }
}
joint_component!(SpringJoint, Spring);

// ------------------------------------------------------------------ building

fn joint_rotation(axis: Vec3, secondary: Vec3) -> Quat {
    let x = axis.normalize_or_zero();
    let x = if x == Vec3::ZERO { Vec3::X } else { x };
    let mut y = secondary - x * x.dot(secondary);
    if y.length_squared() < 1e-10 { y = x.any_orthonormal_vector(); }
    let y = y.normalize();
    let z = x.cross(y);
    Quat::from_mat3(&Mat3::from_cols(x, y, z)).normalize()
}

fn body_mass_inertia(b: Option<&Gc<Rigidbody>>) -> (f32, f32) {
    match b {
        Some(b) if !b.is_kinematic => {
            let i = b.inertia_tensor_get();
            (1.0 / b.mass.max(1e-7), 3.0 / (i.x + i.y + i.z).max(1e-9))
        }
        _ => (0.0, 0.0),
    }
}

fn softness(s: SoftJointLimitSpring, m_eff: f32) -> SpringCoefficients<f32> {
    let k = s.spring.max(1e-6);
    let m = m_eff.max(1e-9);
    let omega = (k / m).sqrt();
    let zeta = s.damper.max(0.0) / (2.0 * (k * m).sqrt());
    SpringCoefficients::new(omega / core::f32::consts::TAU, zeta)
}

const LIN: [JointAxis; 3] = [JointAxis::LinX, JointAxis::LinY, JointAxis::LinZ];
const ANG: [JointAxis; 3] = [JointAxis::AngX, JointAxis::AngY, JointAxis::AngZ];

fn new_joint(d: &D6, f1: (Vec3, Quat), f2: (Vec3, Quat)) -> GenericJoint {
    let mut g = GenericJoint::default();
    g.local_frame1 = pose(f1.0, f1.1);
    g.local_frame2 = pose(f2.0, f2.1);
    g.contacts_enabled = d.enable_collision;
    g
}

/// The Rapier joints for one Unity joint (see the module header).
fn build(d: &D6, f1: (Vec3, Quat), f2: (Vec3, Quat), m_lin: f32, m_ang: f32) -> Vec<GenericJoint> {
    use ConfigurableJointMotion::{Limited, Locked};
    let mut main = new_joint(d, f1, f2);
    let mut out = Vec::new();
    // Linear axes.
    let mut lim_lin = Vec::new();
    for i in 0..3 {
        match d.motion[i] {
            Locked => { main.lock_axes(LIN[i].into()); }
            Limited => lim_lin.push(i),
            _ => {}
        }
    }
    let lin_soft = d.lin_spring.spring > 0.0;
    // PORT: PhysX 2.8 (Unity 4, BTB1/BTB2) builds a soft limit as a hard velocity constraint whose spring/damper only
    // set how fast the position error is closed: forces cannot stretch it. That is Rapier's joint softness on a
    // locked axis (the `l <= 1e-5` branch below). The force-based spring here made BTB1's boss's head float ~0.1 m
    // above his collar at idle (stand-up force 126 N vs spring 700) and stretch far on jumps; the reference video
    // shows his head on his shoulders standing and jumping. Old model with PROBE_SPRINGLIMIT. (BTB2 has no such
    // joints. PhysX 3 / Unity 2017 soft limits are real springs: revisit for BTB3.)
    #[cfg(not(target_arch = "wasm32"))]
    let spring_limit = std::env::var("PROBE_SPRINGLIMIT").is_ok();
    #[cfg(target_arch = "wasm32")]
    let spring_limit = false;
    if (spring_limit || d.distance_spring) && !lim_lin.is_empty() && lin_soft && d.lin_limit.max(0.0) <= 1e-5 {
        // A soft limit of size 0 (PhysX: a spring that starts at the anchor) is a spring toward the anchor on each
        // limited axis. Rapier's joint softness only slows the error correction (no compliance), so it cannot
        // model a spring; a force-based motor is one (k = spring, c = damper). BTB1's boss joints: XYZ Limited,
        // limit 0, spring 700.
        // PORT: PhysX 2.8 (Unity 4) solves the soft limit implicitly once per fixed step (0.02 s), which bleeds
        // off a large part of an undamped spring's swing every step; Rapier solves it once per substep, which
        // damps far less, so Joe's limbs (spring 700, damper 0, no drag) wobbled much longer than in the
        // original. Add the viscous damping that makes the decay per fixed step equal: implicit Euler on
        // x'' = -w^2 x keeps (1 + w^2 h^2)^-1/2 of the amplitude per step of h.
        let k = d.lin_spring.spring;
        let m = m_lin.max(1e-6);
        let w2 = k / m;
        let h = crate::engine::time::fixed_delta_time().max(1e-4);
        let n = super::sim::solver_substeps().max(1) as f32;
        let hs = h / n;
        let sigma = (((1.0 + w2 * h * h).ln() - n * (1.0 + w2 * hs * hs).ln()) / (2.0 * h)).max(0.0);
        let damper = d.lin_spring.damper.max(0.0) + 2.0 * m * sigma;
        // PORT: a SpringJoint (PhysX 2.8 distance joint spring, Unity 4) is solved like the soft limits above: a
        // locked axis whose error closes at the spring's own rate, critically damped. BTB1's finger drag
        // (GHDraggableObject: spring 3000 x mass, damper 0) as a force motor let a dragged weapon trail the finger
        // by metres and swing past it at 30 m/s when shaken (btb1_probe PROBE_SHAKE, user: "too bouncy ... start
        // moving crazy"); PhysX 2.8 applies the spring once per 0.02 s step implicitly (w h = 1.1 for that spring),
        // which holds the weapon on the finger. Only springs that stiff ((w h)^2 >= 1, where one implicit step is
        // overdamped): Joe's limbs (0.34) and the HUD wall dragger (0.13) keep the motor above. PROBE_DRAGMODE=motor
        // keeps the old force spring for all.
        #[cfg(not(target_arch = "wasm32"))]
        let motor = std::env::var("PROBE_DRAGMODE").map(|m| m == "motor").unwrap_or(false);
        #[cfg(target_arch = "wasm32")]
        let motor = false;
        if d.distance_spring && !motor && w2 * h * h >= 1.0 {
            for &i in &lim_lin { main.lock_axes(LIN[i].into()); }
            main.softness = softness(SoftJointLimitSpring { spring: k, damper: 2.0 * (k * m).sqrt() }, m);
            lim_lin.clear();
        }
        for &i in &lim_lin {
            main.set_motor(LIN[i], 0.0, 0.0, d.lin_spring.spring, damper);
            main.set_motor_max_force(LIN[i], f32::MAX);
            main.set_motor_model(LIN[i], MotorModel::ForceBased);
        }
        lim_lin.clear();
    }
    if !lim_lin.is_empty() {
        let l = d.lin_limit.max(0.0);
        // A zero-size soft limit (PhysX 2.8, see above) is a plain lock: Rapier's softness is compliant (a ~2 Hz
        // spring for BTB1's limbs, worse than the motor), and PhysX's spring only paced the error correction.
        let mut j = if lin_soft && l > 1e-5 {
            let mut j = new_joint(d, f1, f2);
            j.softness = softness(d.lin_spring, m_lin);
            Some(j)
        } else if lim_lin.len() > 1 {
            Some(new_joint(d, f1, f2))
        } else {
            None
        };
        let target = j.as_mut().unwrap_or(&mut main);
        if l <= 1e-5 {
            // A hard zero-size limit holds the anchor in place: Rapier's coupled (distance) limit of length 0 has no
            // direction when the anchors meet, so the axes are locked instead.
            for &i in &lim_lin { target.lock_axes(LIN[i].into()); }
        } else if lim_lin.len() == 1 {
            target.set_limits(LIN[lim_lin[0]], [-l, l]);
        } else {
            let mut mask = JointAxesMask::empty();
            for &i in &lim_lin { mask |= LIN[i].into(); }
            target.coupled_axes |= mask;
            target.set_limits(LIN[lim_lin[0]], [0.0, l]);
        }
        if let Some(j) = j { out.push(j); }
    }
    // Angular limits.
    let mut ang_lims: [Option<[f32; 2]>; 3] = [None; 3];
    for i in 0..3 {
        match d.motion[3 + i] {
            Locked => { main.lock_axes(ANG[i].into()); }
            Limited => {
                ang_lims[i] = Some(match i {
                    0 => {
                        let (lo, hi) = (d.low_x.min(d.high_x), d.low_x.max(d.high_x));
                        [lo.to_radians(), hi.to_radians()]
                    }
                    1 => [-d.y_limit.abs().to_radians(), d.y_limit.abs().to_radians()],
                    _ => [-d.z_limit.abs().to_radians(), d.z_limit.abs().to_radians()],
                });
            }
            _ => {}
        }
    }
    let x_soft = d.x_spring.spring > 0.0;
    let yz_soft = d.yz_spring.spring > 0.0;
    let mut soft_x: Option<GenericJoint> = None;
    let mut soft_yz: Option<GenericJoint> = None;
    for i in 0..3 {
        let Some(lim) = ang_lims[i] else { continue };
        let (soft, spring, slot) = if i == 0 { (x_soft, d.x_spring, &mut soft_x) } else { (yz_soft, d.yz_spring, &mut soft_yz) };
        if soft {
            let j = slot.get_or_insert_with(|| {
                let mut j = new_joint(d, f1, f2);
                j.softness = softness(spring, m_ang);
                j
            });
            j.set_limits(ANG[i], lim);
        } else {
            main.set_limits(ANG[i], lim);
        }
    }
    // Same spring for twist and swing: one joint.
    match (soft_x, soft_yz) {
        (Some(mut a), Some(b)) if d.x_spring == d.yz_spring => {
            for i in 1..3 {
                if b.limit_axes.contains(ANG[i].into()) { a.set_limits(ANG[i], [b.limits[3 + i].min, b.limits[3 + i].max]); }
            }
            out.push(a);
        }
        (a, b) => {
            if let Some(a) = a { out.push(a); }
            if let Some(b) = b { out.push(b); }
        }
    }
    // Linear drives.
    for i in 0..3 {
        if d.motion[i] == Locked || !d.lin_drive[i].active() { continue; }
        let dr = d.lin_drive[i];
        main.set_motor(LIN[i], d.rel_pos[i], d.rel_vel[i], dr.position_spring, dr.position_damper);
        main.set_motor_max_force(LIN[i], dr.maximum_force.max(0.0));
        main.set_motor_model(LIN[i], MotorModel::ForceBased);
    }
    // Angular drives toward rel_rot.
    let q = if d.rel_rot.w < 0.0 { -d.rel_rot } else { d.rel_rot };
    let targets = [2.0 * q.x.clamp(-1.0, 1.0).asin(), 2.0 * q.y.clamp(-1.0, 1.0).asin(), 2.0 * q.z.clamp(-1.0, 1.0).asin()];
    for i in 0..3 {
        if d.motion[3 + i] == Locked || !d.ang_drive[i].active() { continue; }
        let dr = d.ang_drive[i];
        main.set_motor(ANG[i], targets[i], d.rel_angvel[i], dr.position_spring, dr.position_damper);
        main.set_motor_max_force(ANG[i], dr.maximum_force.max(0.0));
        main.set_motor_model(ANG[i], MotorModel::ForceBased);
    }
    out.insert(0, main);
    out
}

pub(crate) fn remove_rapier(p: &mut Phys, j: &JointRef) {
    {
        let f = crate::engine::time::frame_count();
        if (5150..=5170).contains(&f) {
            let go = j.base().game_object();
            let live = j.st().handles.iter().filter(|h| p.w.impulse_joints.get(**h).is_some()).count();
            crate::info!("TEMPDBG f{f} remove_rapier joint on '{}' at {:?} handles {} live {}", go.name, go.transform.position(), j.st().handles.len(), live);
        }
    }
    let skip = std::env::var("JG_BOOT").unwrap_or_default().contains("skipstale");
    let st = j.st();
    for h in st.handles.drain(..) {
        if skip && p.w.impulse_joints.get(h).is_none() { continue; }
        p.w.impulse_joints.remove(h, true);
    }
    st.frame_key = None;
    st.applied = None;
}

fn handle_bits(h: rapier3d::dynamics::RigidBodyHandle) -> u64 {
    let (i, g) = h.into_raw_parts();
    (i as u64) << 32 | g as u64
}

pub(crate) fn sync_joints(p: &mut Phys) {
    for i in 0..p.joints.len() {
        let j = p.joints[i].clone();
        sync_one(p, &j);
    }
}

fn sync_one(p: &mut Phys, j: &JointRef) {
    let st = j.st();
    if st.broken { return; }
    let go = j.base().game_object();
    if st.body.as_ref().is_none_or(|b| !b.st.registered || b.base.destroyed) {
        st.body = go.get_component::<Rigidbody>();
    }
    let body = st.body.clone();
    let conn = j.connected();
    let bh = body.as_ref().and_then(|b| b.st.handle);
    let ch = match &conn { Some(c) => c.st.handle.map(Some), None => Some(None) };
    let (Some(body), Some(bh), Some(ch)) = (body, bh, ch) else {
        if !st.handles.is_empty() { remove_rapier(p, j); }
        return;
    };
    let d = j.desc();
    let conn_scale = conn.as_ref().map(|c| c.st.scale).unwrap_or(Vec3::ONE);
    let fk = FrameKey {
        body: handle_bits(bh),
        conn: ch.map(handle_bits).unwrap_or(u64::MAX),
        anchor: d.anchor,
        axis: d.axis,
        secondary: d.secondary,
        conn_anchor: if d.auto { None } else { Some(d.conn_anchor) },
        world: d.world_space,
        scale: body.st.scale,
        conn_scale,
    };
    let valid = !st.handles.is_empty() && st.handles.iter().all(|h| p.w.impulse_joints.get(*h).is_some());
    let reframe = st.frame_key.as_ref() != Some(&fk) || !valid;
    // Only a body's scale changed (same bodies, anchors and axes): Unity keeps the joint's rest pose and only
    // scales the anchors. PORT: re-capturing it made the scaled pose the new rest pose - BTB2's trash can shrinks
    // the boss's head to 0.6 and turns it upside down, and after pulling him out the head stayed wherever it was.
    let scale_only = valid && !d.world_space && st.frame_key.as_ref().is_some_and(|o| {
        o != &fk && o.conn_scale.min_element().abs() > 1e-6 && FrameKey { scale: fk.scale, conn_scale: fk.conn_scale, ..o.clone() } == fk
    });
    if scale_only {
        let old = st.frame_key.clone().unwrap();
        let a1 = if conn.is_some() { st.f1.0 / old.conn_scale * conn_scale } else { st.f1.0 };
        st.f1 = (a1, st.f1.1);
        st.f2 = (d.anchor * body.st.scale, st.f2.1);
        st.frame_key = Some(fk);
    } else if reframe {
        // Capture the rest pose from the bodies' poses: the ones they had when the joint was enabled for the first
        // capture (Unity fixes it at joint creation), the current ones after a connectedBody/anchor/axis change.
        // PORT: capturing at the first physics step took BTB2's menu push box (5HitBossBox, FixedJoint to the
        // menu's 7HitBossBoxJoint) after HUD.Start had moved the menu out, so its offset was wrong and the box
        // never reached the boss when the menu opened.
        let first = st.frame_key.is_none();
        let ep = st.enable_pose.take().filter(|(_, c)| first && c.is_some() == conn.is_some());
        let (bp, br) = ep.map(|(b, _)| b).unwrap_or((body.st.w_pos, body.st.w_rot));
        let (cp, cr) = match (ep.and_then(|(_, c)| c), conn.as_ref()) {
            (Some(c), _) => c,
            (None, Some(c)) => (c.st.w_pos, c.st.w_rot),
            (None, None) => (Vec3::ZERO, Quat::IDENTITY),
        };
        let (a2, r2) = if d.world_space {
            let inv = br.inverse();
            (inv * (d.anchor - bp), joint_rotation(inv * d.axis, inv * d.secondary))
        } else {
            (d.anchor * body.st.scale, joint_rotation(d.axis, d.secondary))
        };
        let world_anchor = bp + br * a2;
        let a1 = if d.auto {
            let a1 = cr.inverse() * (world_anchor - cp);
            j.set_connected_anchor(if conn.is_some() { a1 / conn_scale } else { a1 });
            a1
        } else if conn.is_some() {
            d.conn_anchor * conn_scale
        } else {
            d.conn_anchor
        };
        let r1 = (cr.inverse() * br * r2).normalize();
        st.f1 = (a1, r1);
        st.f2 = (a2, r2);
        st.frame_key = Some(fk);
    }
    let (im1, ii1) = body_mass_inertia(conn.as_ref());
    let (im2, ii2) = body_mass_inertia(Some(&body));
    let m_lin = if im1 + im2 > 0.0 { 1.0 / (im1 + im2) } else { 1.0 };
    let m_ang = if ii1 + ii2 > 0.0 { 1.0 / (ii1 + ii2) } else { 1.0 };
    let key = (d.clone(), m_lin, m_ang);
    if !reframe && st.applied.as_ref() == Some(&key) { return; }
    #[cfg(not(target_arch = "wasm32"))]
    if std::env::var("PROBE_JOINTS").is_ok() { println!("      rebuild f{} '{}' reframe {} f1 {:?} f2 {:?} m_lin {} m_ang {} lin_spring {:?} lin_limit {}", crate::engine::time::frame_count(), go.name, reframe, st.f1.0, st.f2.0, m_lin, m_ang, d.lin_spring, d.lin_limit); }
    let mut gjs = build(&d, st.f1, st.f2, m_lin, m_ang);
    let b1 = ch.unwrap_or(p.ground);
    for g in gjs.iter_mut() { drop_immovable_rows(p, b1, bh, g); }
    if !reframe && st.handles.len() == gjs.len() {
        for (h, g) in st.handles.iter().zip(gjs) {
            if let Some(ij) = p.w.impulse_joints.get_mut(*h, true) { ij.data = g; }
        }
    } else {
        for h in st.handles.drain(..) { p.w.impulse_joints.remove(h, true); }
        for g in gjs { st.handles.push(p.w.impulse_joints.insert(b1, bh, g, true)); }
    }
    st.applied = Some(key);
}

/// A joint's linear row along a world axis that neither body can move along (the connected body is static or
/// kinematic or has that translation frozen, and this body has it frozen - RigidbodyConstraints.FreezePosition*,
/// Rapier translation locks) has no effective mass: Rapier's solver then threw the body metres off the joint for
/// single steps (BTB2's hinged classroom speaker, constraints 56 on a kinematic container). PhysX treats such a
/// row as already satisfied: drop it. Joint frames are fixed in the bodies, and frozen bodies here also freeze the
/// rotations that could turn the row away from the axis, so this is checked when the joint is (re)built.
fn drop_immovable_rows(p: &Phys, b1: rapier3d::prelude::RigidBodyHandle, b2: rapier3d::prelude::RigidBodyHandle, g: &mut GenericJoint) {
    use rapier3d::prelude::{JointAxesMask, LockedAxes};
    let (Some(r1), Some(r2)) = (p.w.bodies.get(b1), p.w.bodies.get(b2)) else { return };
    let world_locks = |b: &rapier3d::prelude::RigidBody| -> [bool; 3] {
        if !b.is_dynamic() { return [true; 3]; }
        let l = b.locked_axes();
        [l.contains(LockedAxes::TRANSLATION_LOCKED_X), l.contains(LockedAxes::TRANSLATION_LOCKED_Y), l.contains(LockedAxes::TRANSLATION_LOCKED_Z)]
    };
    let (l1, l2) = (world_locks(r1), world_locks(r2));
    if !(0..3).any(|i| l1[i] && l2[i]) { return; }
    let frame = r1.position().rotation * g.local_frame1.rotation;
    let axes = [JointAxesMask::LIN_X, JointAxesMask::LIN_Y, JointAxesMask::LIN_Z];
    for (i, ax) in axes.iter().enumerate() {
        let mut e = rapier3d::math::Vector::ZERO;
        e[i] = 1.0;
        let w: rapier3d::math::Vector = frame * e;
        for k in 0..3 {
            if l1[k] && l2[k] && w[k].abs() > 0.9999 {
                g.locked_axes.remove(*ax);
                g.limit_axes.remove(*ax);
                g.motor_axes.remove(*ax);
            }
        }
    }
}

/// This body's joint frame relative to the connected one (identity at the rest pose).
fn relative_rotation(st: &JointState, conn: Option<&Gc<Rigidbody>>, base: &Base) -> Quat {
    let Some(b) = base.game_object().get_component::<Rigidbody>() else { return Quat::IDENTITY };
    let cr = conn.map(|c| c.rotation()).unwrap_or(Quat::IDENTITY);
    let w1 = cr * st.f1.1;
    let w2 = b.rotation() * st.f2.1;
    (w1.inverse() * w2).normalize()
}

/// After the Rapier step: joint forces, projection, breaking.
pub(crate) fn post_step(p: &mut Phys, dt: f32, broke: &mut dyn FnMut(Gc<GameObject>, f32, JointRef)) {
    // Rapier keeps the impulses of the last substep: scale by the substep count to get N over the step.
    let substeps = p.w.integration_parameters.num_solver_iterations.max(1) as f32;
    let inv_dt = if dt > 0.0 { substeps / dt } else { 0.0 };
    let mut breaks: Vec<JointRef> = Vec::new();
    for i in 0..p.joints.len() {
        let j = p.joints[i].clone();
        let st = j.st();
        if st.handles.is_empty() || st.broken { continue; }
        let Some(body) = st.body.clone() else { continue };
        let conn = j.connected();
        let (cp, cr) = match conn.as_ref().and_then(|c| c.st.handle).and_then(|h| p.w.bodies.get(h)) {
            Some(b) => unpose(b.position()),
            None => (Vec3::ZERO, Quat::IDENTITY),
        };
        let basis = cr * st.f1.1;
        let mut lin = Vec3::ZERO;
        let mut ang = Vec3::ZERO;
        for h in &st.handles {
            if let Some(ij) = p.w.impulse_joints.get(*h) {
                lin += Vec3::new(ij.impulses[0], ij.impulses[1], ij.impulses[2]);
                ang += Vec3::new(ij.impulses[3], ij.impulses[4], ij.impulses[5]);
            }
        }
        st.force = basis * lin * inv_dt;
        st.torque = basis * ang * inv_dt;
        let d = st.applied.as_ref().map(|a| a.0.clone()).unwrap_or_default();
        // Projection: pull this body back when its anchor drifted past projectionDistance.
        if let (Some(dist), Some(bh)) = (d.projection, body.st.handle) {
            if !body.is_kinematic && d.motion[..3].iter().all(|m| *m == ConfigurableJointMotion::Locked) {
                if let Some(b) = p.w.bodies.get_mut(bh) {
                    let (bp, br) = unpose(b.position());
                    let a1 = cp + cr * st.f1.0;
                    let a2 = bp + br * st.f2.0;
                    let e = a1 - a2;
                    let l = e.length();
                    if l > dist.max(0.0) && l > 1e-6 {
                        let np = bp + e * (1.0 - dist.max(0.0) / l);
                        b.set_translation(rv(np), false);
                    }
                }
            }
        }
        // PhysX 2.8 (Unity 4) compares the limits with the step's impulse (force * dt), PhysX 3+ with force.
        let k = if p.settings.break_limits_are_impulses { dt } else { 1.0 };
        let f = st.force.length() * k;
        let t = st.torque.length() * k;
        if f > d.break_force || t > d.break_torque {
            // One line per break (rare): which joint, its connected body and the force/torque against the limits.
            crate::info!("joint break: '{}' -> '{}' force {:.0} (limit {}) torque {:.0} (limit {})", j.base().game_object().name,
                conn.as_ref().map(|c| c.base.game_object().name.clone()).unwrap_or_default(), f, d.break_force, t, d.break_torque);
            st.broken = true;
            breaks.push(j.clone());
            broke(j.base().game_object(), d.break_force, j.clone());
        }
    }
    for j in breaks { remove_rapier(p, &j); }
}

/// TEMP DIAG (BTB2 boss "glitching everywhere", 2026-12-11): every 15 steps, log the joints whose two anchor
/// points are more than 8 cm apart (a locked joint should keep them together), with both bodies' speeds.
/// Remove once the boss is fixed.
pub(crate) fn diag_joint_errors(p: &Phys, step: u64) {
    // Off in the game (it filled the play logs); probes turn it on with PROBE_JOINTDIAG or PROBE_DIAGALL.
    #[cfg(not(target_arch = "wasm32"))]
    let (on, every) = (std::env::var("PROBE_JOINTDIAG").is_ok() || std::env::var("PROBE_DIAGALL").is_ok(), std::env::var("PROBE_DIAGALL").is_ok());
    #[cfg(target_arch = "wasm32")]
    let (on, every) = (false, false);
    if !on { return; }
    if !every && step % 15 != 0 { return; }
    let thr = if every { 0.01 } else { 0.08 };
    let mut bad: Vec<String> = Vec::new();
    for j in &p.joints {
        let st = j.st();
        if st.handles.is_empty() || st.broken { continue; }
        let Some(body) = st.body.clone() else { continue };
        let Some(bb) = body.st.handle.and_then(|h| p.w.bodies.get(h)) else { continue };
        let (bp, br) = unpose(bb.position());
        let w2 = bp + br * st.f2.0;
        let conn = j.connected();
        let cb = conn.as_ref().and_then(|c| c.st.handle).and_then(|h| p.w.bodies.get(h));
        let (w1, cv) = match cb { Some(cb) => { let (cp, cr) = unpose(cb.position()); (cp + cr * st.f1.0, cb.linvel().length()) } None => (st.f1.0, 0.0) };
        let e = (w2 - w1).length();
        if e > thr {
            let go = j.base().game_object();
            let cn = conn.map(|c| c.base.game_object().name.clone()).unwrap_or_else(|| "world".into());
            bad.push(format!("{}->{} err {:.2} v {:.1}/{:.1}", go.name, cn, e, bb.linvel().length(), cv));
        }
    }
    if !bad.is_empty() { crate::info!("joint diag step {}: {}", step, bad.join("; ")); }
    // Fast bodies (a launch that sends a boss out of the room), every step, at most 4 a step.
    let mut fast: Vec<String> = Vec::new();
    for r in &p.bodies {
        let Some(b) = r.st.handle.and_then(|h| p.w.bodies.get(h)) else { continue };
        let v = b.linvel();
        if v.length() > 25.0 && fast.len() < 4 {
            let go = r.base.game_object();
            let (bp, _) = unpose(b.position());
            // TEMPDBG (BTB2 gun freeze: position fixed while speed grows): the Rapier side of the body and its joints.
            let js: Vec<String> = p.joints.iter().filter(|j| { let st = j.st(); !st.handles.is_empty() && !st.broken && (st.body.as_ref().map(|b| Gc::ptr_eq(b, r)).unwrap_or(false) || j.connected().map(|c| Gc::ptr_eq(&c, r)).unwrap_or(false)) })
                .map(|j| { let st = j.st(); let a = st.body.as_ref().map(|b| b.base.game_object().name.clone()).unwrap_or_default(); let c = j.connected().map(|c| format!("{}{}", c.base.game_object().name, if c.is_kinematic { "(kin)" } else { "" })).unwrap_or_else(|| "world".into()); format!("{a}->{c}") }).collect();
            fast.push(format!("{} v ({:.0},{:.0}) at ({:.1},{:.1}) kin {} rapier {:?} sleep {} en {} locks {:?} dom {} joints [{}]", go.name, v.x, v.y, bp.x, bp.y, r.is_kinematic, b.body_type(), b.is_sleeping(), b.is_enabled(), b.locked_axes(), b.dominance_group(), js.join(",")));
        }
    }
    if !fast.is_empty() { crate::info!("fast diag step {}: {}", step, fast.join("; ")); }
}

/// DEBUG (examples/btb1_probe.rs): every joint's name, kind and its anchor error (world distance between the
/// two captured anchor points) using the bodies' current Rapier poses.
pub fn debug_anchor_errors() -> Vec<(String, f32)> {
    let p = super::sim::phys();
    let p = p.m();
    let mut out = Vec::new();
    for j in p.joints.clone() {
        let st = j.st();
        let go = j.base().game_object();
        let Some(body) = st.body.clone() else { continue };
        let Some(bh) = body.st.handle else { continue };
        let Some(bb) = p.w.bodies.get(bh) else { continue };
        let (bp, br) = super::conv::unpose(bb.position());
        let w2 = bp + br * st.f2.0;
        let w1 = match j.connected().and_then(|c| c.st.handle).and_then(|h| p.w.bodies.get(h)) {
            Some(cb) => { let (cp, cr) = super::conv::unpose(cb.position()); cp + cr * st.f1.0 }
            None => st.f1.0,
        };
        let cn = j.connected().map(|c| c.base.game_object().name.clone()).unwrap_or_else(|| "world".into());
        out.push((format!("{} -> {}", go.name, cn), (w2 - w1).length()));
    }
    out
}