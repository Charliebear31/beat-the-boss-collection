//! UnityEngine.ParticleSystem + ParticleSystemRenderer: the subset Juice Galaxy uses (see the survey in
//! wip/particles/PIECE.md, made by examples/particle_survey.rs over all 125 systems in the export).
//!
//! Modules implemented (everything any of the 125 systems enables): Main (InitialModule), Emission (rate
//! over time/distance, bursts with cycles/interval/probability), Shape (sphere, hemisphere, cone, box,
//! circle; thickness, shape transform, random/spherical direction), SizeOverLifetime, RotationOverLifetime,
//! ColorOverLifetime, ColorBySpeed, RotationBySpeed, LimitVelocityOverLifetime (limit, dampen, drag),
//! Noise, TextureSheetAnimation, Trails (particle mode). SubModule is parsed nowhere: all 26 enabled
//! SubModules in the export have no emitter (fileID 0). Collision/Force/Velocity/Lights/... are never
//! enabled. Renderer: billboard (view/world/local/facing/velocity alignment), stretched billboard,
//! horizontal/vertical billboard, mesh, none (trails only); pivot, max particle size, length scale.
//!
//! Simulation runs once per frame from `engine::tick` (after Update + coroutines, before LateUpdate, like
//! Unity's PreLateUpdate.ParticleSystemBeginUpdateAll), unless the system is paused (scripts that call
//! Pause() then Simulate() every FixedUpdate drive it themselves, as MarchedSurface and Spell do).
//! Rendering builds one camera-facing vertex batch per renderer per camera on the CPU into reused buffers
//! and uploads it with `host::mesh_update` (one host mesh per renderer per camera slot).
//!
//! Per-particle randomness: every particle has `random_seed`; module values that are "random between two
//! constants/curves" draw `rnd(seed, MODULE_SALT)` so they are stable over the particle's life, like Unity.

use super::curves::{MinMaxCurve, MinMaxGradient};
use super::gc::{Gc, WeakGc};
use super::host::{self, Cmds, Vertex};
use super::render::{Blend, Material, Mesh, Texture};
use super::scene::{Base, Component, GameObject};
use super::umath3::{self, DEG2RAD, RAD2DEG};
use super::uyaml::Node;
use glam::{Quat, Vec2, Vec3, Vec4};
use std::cell::RefCell;

// ---------------------------------------------------------------- enums

#[derive(Clone, Copy, Debug, PartialEq, Eq, Default)]
pub enum SimulationSpace {
    #[default]
    Local = 0,
    World = 1,
}

#[derive(Clone, Copy, Debug, PartialEq, Eq, Default)]
pub enum ScalingMode {
    Hierarchy = 0,
    #[default]
    Local = 1,
    Shape = 2,
}

/// ParticleSystemShapeType (serialized numbers).
#[derive(Clone, Copy, Debug, PartialEq, Eq, Default)]
pub enum ShapeType {
    Sphere = 0,
    Hemisphere = 2,
    #[default]
    Cone = 4,
    Box = 5,
    ConeVolume = 8,
    Circle = 10,
}

impl ShapeType {
    pub fn from_i32(v: i32) -> ShapeType {
        match v {
            0 | 1 => ShapeType::Sphere,
            2 | 3 => ShapeType::Hemisphere,
            5 | 15 | 16 => ShapeType::Box,
            8 | 9 => ShapeType::ConeVolume,
            10 | 11 => ShapeType::Circle,
            _ => ShapeType::Cone,
        }
    }
}

/// ParticleSystemRenderMode.
#[derive(Clone, Copy, Debug, PartialEq, Eq, Default)]
pub enum RenderMode {
    #[default]
    Billboard = 0,
    Stretch = 1,
    HorizontalBillboard = 2,
    VerticalBillboard = 3,
    Mesh = 4,
    None = 5,
}

/// ParticleSystemRenderSpace.
#[derive(Clone, Copy, Debug, PartialEq, Eq, Default)]
pub enum RenderAlignment {
    #[default]
    View = 0,
    World = 1,
    Local = 2,
    Facing = 3,
    Velocity = 4,
}

/// ParticleSystemStopBehavior.
#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub enum StopBehavior {
    StopEmittingAndClear,
    StopEmitting,
}

// ---------------------------------------------------------------- modules

#[derive(Clone, Debug)]
pub struct MainModule {
    pub duration: f32,
    pub looping: bool,
    pub prewarm: bool,
    pub start_delay: MinMaxCurve,
    pub start_lifetime: MinMaxCurve,
    pub start_speed: MinMaxCurve,
    pub start_size_3d: bool,
    /// startSize (= startSizeX).
    pub start_size: MinMaxCurve,
    pub start_size_y: MinMaxCurve,
    pub start_size_z: MinMaxCurve,
    pub start_rotation_3d: bool,
    /// Radians, like Unity's serialized/main-module values (Particle.rotation is degrees).
    pub start_rotation: MinMaxCurve,
    pub start_rotation_x: MinMaxCurve,
    pub start_rotation_y: MinMaxCurve,
    pub flip_rotation: f32,
    pub start_color: MinMaxGradient,
    pub gravity_modifier: MinMaxCurve,
    pub simulation_space: SimulationSpace,
    pub simulation_speed: f32,
    pub scaling_mode: ScalingMode,
    pub play_on_awake: bool,
    pub max_particles: usize,
    /// 0 = Transform, 1 = Rigidbody.
    pub emitter_velocity_mode: u8,
    pub use_unscaled_time: bool,
    /// Unity 4 InitialModule.inheritVelocity: world-space systems add this fraction of the emitter's
    /// velocity to new particles.
    pub inherit_velocity: f32,
}

impl Default for MainModule {
    fn default() -> Self {
        MainModule {
            duration: 5.0,
            looping: true,
            prewarm: false,
            start_delay: 0.0.into(),
            start_lifetime: 5.0.into(),
            start_speed: 5.0.into(),
            start_size_3d: false,
            start_size: 1.0.into(),
            start_size_y: 1.0.into(),
            start_size_z: 1.0.into(),
            start_rotation_3d: false,
            start_rotation: 0.0.into(),
            start_rotation_x: 0.0.into(),
            start_rotation_y: 0.0.into(),
            flip_rotation: 0.0,
            start_color: Vec4::ONE.into(),
            gravity_modifier: 0.0.into(),
            simulation_space: SimulationSpace::Local,
            simulation_speed: 1.0,
            scaling_mode: ScalingMode::Local,
            play_on_awake: true,
            max_particles: 1000,
            emitter_velocity_mode: 1,
            use_unscaled_time: false,
            inherit_velocity: 0.0,
        }
    }
}

impl MainModule {
    // The *Multiplier properties are the MinMaxCurve scalar (constantMax / curve multiplier).
    pub fn start_size_multiplier(&self) -> f32 { self.start_size.scalar }
    pub fn set_start_size_multiplier(&mut self, v: f32) { self.start_size.scalar = v }
    pub fn start_speed_multiplier(&self) -> f32 { self.start_speed.scalar }
    pub fn set_start_speed_multiplier(&mut self, v: f32) { self.start_speed.scalar = v }
    pub fn start_lifetime_multiplier(&self) -> f32 { self.start_lifetime.scalar }
    pub fn set_start_lifetime_multiplier(&mut self, v: f32) { self.start_lifetime.scalar = v }
    pub fn gravity_modifier_multiplier(&self) -> f32 { self.gravity_modifier.scalar }
    pub fn set_gravity_modifier_multiplier(&mut self, v: f32) { self.gravity_modifier.scalar = v }
}

#[derive(Clone, Debug)]
pub struct Burst {
    pub time: f32,
    pub count: MinMaxCurve,
    /// 0 = infinite.
    pub cycle_count: i32,
    pub repeat_interval: f32,
    pub probability: f32,
}

impl Burst {
    pub fn new(time: f32, count: f32) -> Burst {
        Burst { time, count: count.into(), cycle_count: 1, repeat_interval: 0.01, probability: 1.0 }
    }
}

#[derive(Clone, Debug)]
pub struct EmissionModule {
    pub enabled: bool,
    pub rate_over_time: MinMaxCurve,
    pub rate_over_distance: MinMaxCurve,
    pub bursts: Vec<Burst>,
}

impl Default for EmissionModule {
    fn default() -> Self { EmissionModule { enabled: true, rate_over_time: 10.0.into(), rate_over_distance: 0.0.into(), bursts: Vec::new() } }
}

impl EmissionModule {
    pub fn burst_count(&self) -> usize { self.bursts.len() }
    pub fn get_burst(&self, i: usize) -> Burst { self.bursts[i].clone() }
    pub fn set_burst(&mut self, i: usize, b: Burst) {
        if i < self.bursts.len() { self.bursts[i] = b } else { self.bursts.push(b) }
    }
}

#[derive(Clone, Debug)]
pub struct ShapeModule {
    pub enabled: bool,
    pub shape_type: ShapeType,
    /// Cone angle, degrees.
    pub angle: f32,
    pub radius: f32,
    /// 0 = emit from the surface/edge, 1 = the whole volume.
    pub radius_thickness: f32,
    /// Degrees (always 360 in the game).
    pub arc: f32,
    pub length: f32,
    pub position: Vec3,
    /// Euler degrees.
    pub rotation: Vec3,
    pub scale: Vec3,
    pub random_direction_amount: f32,
    pub spherical_direction_amount: f32,
    pub random_position_amount: f32,
    pub align_to_direction: bool,
}

impl Default for ShapeModule {
    fn default() -> Self {
        ShapeModule {
            enabled: true,
            shape_type: ShapeType::Cone,
            angle: 25.0,
            radius: 1.0,
            radius_thickness: 1.0,
            arc: 360.0,
            length: 5.0,
            position: Vec3::ZERO,
            rotation: Vec3::ZERO,
            scale: Vec3::ONE,
            random_direction_amount: 0.0,
            spherical_direction_amount: 0.0,
            random_position_amount: 0.0,
            align_to_direction: false,
        }
    }
}

#[derive(Clone, Debug, Default)]
pub struct SizeOverLifetimeModule {
    pub enabled: bool,
    pub separate_axes: bool,
    /// `size` (= x).
    pub size: MinMaxCurve,
    pub y: MinMaxCurve,
    pub z: MinMaxCurve,
}

#[derive(Clone, Debug, Default)]
pub struct RotationOverLifetimeModule {
    pub enabled: bool,
    pub separate_axes: bool,
    pub x: MinMaxCurve,
    pub y: MinMaxCurve,
    /// Angular velocity around z, radians/second (Unity's `z`/serialized `curve`).
    pub z: MinMaxCurve,
}

#[derive(Clone, Debug, Default)]
pub struct ColorOverLifetimeModule {
    pub enabled: bool,
    pub color: MinMaxGradient,
}

#[derive(Clone, Debug, Default)]
pub struct ColorBySpeedModule {
    pub enabled: bool,
    pub color: MinMaxGradient,
    pub range: Vec2,
}

#[derive(Clone, Debug, Default)]
pub struct RotationBySpeedModule {
    pub enabled: bool,
    pub separate_axes: bool,
    pub x: MinMaxCurve,
    pub y: MinMaxCurve,
    pub z: MinMaxCurve,
    pub range: Vec2,
}

#[derive(Clone, Debug, Default)]
pub struct LimitVelocityOverLifetimeModule {
    pub enabled: bool,
    pub separate_axes: bool,
    pub limit: MinMaxCurve,
    pub limit_x: MinMaxCurve,
    pub limit_y: MinMaxCurve,
    pub limit_z: MinMaxCurve,
    pub dampen: f32,
    pub drag: MinMaxCurve,
    pub multiply_drag_by_particle_size: bool,
    pub multiply_drag_by_particle_velocity: bool,
    /// Separate-axis limits are world-space values (Unity 4 ClampVelocityModule.inWorldSpace).
    pub in_world_space: bool,
}

#[derive(Clone, Debug, Default)]
pub struct NoiseModule {
    pub enabled: bool,
    pub separate_axes: bool,
    pub strength: MinMaxCurve,
    pub strength_y: MinMaxCurve,
    pub strength_z: MinMaxCurve,
    pub frequency: f32,
    pub damping: bool,
    pub octave_count: i32,
    pub octave_multiplier: f32,
    pub octave_scale: f32,
    pub scroll_speed: MinMaxCurve,
    pub position_amount: MinMaxCurve,
    /// Degrees/second at full noise.
    pub rotation_amount: MinMaxCurve,
    pub size_amount: MinMaxCurve,
}

#[derive(Clone, Debug, Default)]
pub struct TextureSheetAnimationModule {
    pub enabled: bool,
    pub tiles_x: i32,
    pub tiles_y: i32,
    /// 0 = whole sheet, 1 = single row.
    pub animation_type: i32,
    /// 0 = custom row, 1 = random row.
    pub row_mode: i32,
    pub row_index: i32,
    /// Normalized frame over the particle lifetime (0..1 of the frame count).
    pub frame_over_time: MinMaxCurve,
    /// Start frame, in frames (Unity serializes 0..1 of the count for the UI; see from_yaml).
    pub start_frame: MinMaxCurve,
    pub cycle_count: i32,
    /// 0 = lifetime, 1 = speed, 2 = fps.
    pub time_mode: i32,
    pub fps: f32,
    pub speed_range: Vec2,
    pub flip_u: f32,
    pub flip_v: f32,
}

#[derive(Clone, Debug, Default)]
pub struct TrailModule {
    pub enabled: bool,
    pub ratio: f32,
    /// Fraction of the particle's lifetime a trail vertex lives.
    pub lifetime: MinMaxCurve,
    pub min_vertex_distance: f32,
    pub world_space: bool,
    pub die_with_particles: bool,
    pub size_affects_width: bool,
    pub size_affects_lifetime: bool,
    pub inherit_particle_color: bool,
    pub color_over_lifetime: MinMaxGradient,
    pub width_over_trail: MinMaxCurve,
    pub color_over_trail: MinMaxGradient,
    /// 0 stretch, 1 tile.
    pub texture_mode: i32,
}

/// Velocity over Lifetime (Unity 4 `VelocityModule`): an animated velocity added to the particle's own
/// velocity when moving it (it is not accumulated into `Particle::velocity`).
#[derive(Clone, Debug, Default)]
pub struct VelocityOverLifetimeModule {
    pub enabled: bool,
    pub x: MinMaxCurve,
    pub y: MinMaxCurve,
    pub z: MinMaxCurve,
    /// The curves are world-space values (else the system's local space).
    pub in_world_space: bool,
}

/// Force over Lifetime (Unity 4 `ForceModule`): an acceleration added to the velocity every step.
#[derive(Clone, Debug, Default)]
pub struct ForceOverLifetimeModule {
    pub enabled: bool,
    pub x: MinMaxCurve,
    pub y: MinMaxCurve,
    pub z: MinMaxCurve,
    pub in_world_space: bool,
    /// Two-constants / two-curves modes pick a new random value every step (else one per particle).
    pub randomize_per_frame: bool,
}

/// Size by Speed (Unity 4 `SizeBySpeedModule`).
#[derive(Clone, Debug, Default)]
pub struct SizeBySpeedModule {
    pub enabled: bool,
    pub size: MinMaxCurve,
    pub range: Vec2,
}

/// External Forces (Unity 4 `ExternalForcesModule`): scales WindZone forces. BTB has no WindZone, so it
/// changes nothing; it is kept for the API.
#[derive(Clone, Debug, Default)]
pub struct ExternalForcesModule {
    pub enabled: bool,
    pub multiplier: f32,
}

/// Collision (Unity 4 `CollisionModule`): against up to six planes (a Transform's position and up axis)
/// or against the physics world (colliders on `collides_with` layers).
#[derive(Clone, Default)]
pub struct CollisionModule {
    pub enabled: bool,
    /// 0 = planes, 1 = world.
    pub kind: i32,
    pub planes: Vec<WeakGc<super::scene::Transform>>,
    /// Fraction of the speed lost on a collision.
    pub dampen: f32,
    /// Fraction of the speed along the normal kept (reflected).
    pub bounce: f32,
    /// Fraction of the start lifetime lost on a collision.
    pub lifetime_loss: f32,
    pub min_kill_speed: f32,
    pub particle_radius: f32,
    pub collides_with: u32,
    pub quality: i32,
    pub voxel_size: f32,
    pub send_collision_messages: bool,
}

/// Sub Emitters (Unity 4 `SubModule`): systems that emit at each particle while it lives (birth), where it
/// collides, and where it dies.
#[derive(Clone, Default)]
pub struct SubEmittersModule {
    pub enabled: bool,
    pub birth: Vec<WeakGc<ParticleSystem>>,
    pub collision: Vec<WeakGc<ParticleSystem>>,
    pub death: Vec<WeakGc<ParticleSystem>>,
}

/// Per-particle state of the birth sub-emitters (parallel to the particle list).
#[derive(Clone, Copy, Debug, Default)]
struct SubState {
    /// Seconds since the particle was born.
    age: f32,
    /// Rate accumulators, one per birth sub-emitter (Unity has two slots).
    acc: [f32; 2],
}

/// One deferred sub-emission (world position + the parent particle's world velocity).
#[derive(Clone)]
struct SubEmit {
    sys: WeakGc<ParticleSystem>,
    pos: Vec3,
    vel: Vec3,
    count: usize,
}

// ---------------------------------------------------------------- particle + emit params

/// ParticleSystem.Particle (what GetParticles/SetParticles exchange).
#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct Particle {
    /// In the system's simulation space.
    pub position: Vec3,
    pub velocity: Vec3,
    /// Degrees (z is `rotation`).
    pub rotation3d: Vec3,
    /// Degrees/second.
    pub angular_velocity3d: Vec3,
    pub start_size3d: Vec3,
    pub start_color: Vec4,
    pub remaining_lifetime: f32,
    pub start_lifetime: f32,
    pub random_seed: u32,
    /// Noise module size factor (internal, 1 when noise is off).
    pub noise_size: f32,
}

impl Particle {
    pub fn rotation(&self) -> f32 { self.rotation3d.z }
    pub fn set_rotation(&mut self, deg: f32) { self.rotation3d.z = deg }
    pub fn start_size(&self) -> f32 { self.start_size3d.x }
    pub fn set_start_size(&mut self, s: f32) { self.start_size3d = Vec3::splat(s) }
    pub fn normalized_age(&self) -> f32 {
        if self.start_lifetime <= 0.0 { 1.0 } else { (1.0 - self.remaining_lifetime / self.start_lifetime).clamp(0.0, 1.0) }
    }
}

/// ParticleSystem.EmitParams; `None` = use the system's settings.
#[derive(Clone, Copy, Debug, Default)]
pub struct EmitParams {
    pub position: Option<Vec3>,
    pub velocity: Option<Vec3>,
    pub start_size: Option<f32>,
    pub start_size3d: Option<Vec3>,
    pub start_lifetime: Option<f32>,
    pub start_color: Option<Vec4>,
    /// Degrees.
    pub rotation: Option<f32>,
    pub rotation3d: Option<Vec3>,
    pub angular_velocity: Option<f32>,
    pub angular_velocity3d: Option<Vec3>,
    pub random_seed: Option<u32>,
    pub apply_shape_to_position: bool,
}

// ---------------------------------------------------------------- random

/// Per-particle random in [0, 1): hash of (seed, salt).
#[inline]
pub fn rnd(seed: u32, salt: u32) -> f32 {
    let mut x = seed ^ salt.wrapping_mul(0x9E37_79B9);
    x ^= x >> 16;
    x = x.wrapping_mul(0x7feb_352d);
    x ^= x >> 15;
    x = x.wrapping_mul(0x846c_a68b);
    x ^= x >> 16;
    (x >> 8) as f32 * (1.0 / 16_777_216.0)
}

const S_LIFE: u32 = 1;
const S_SPEED: u32 = 2;
const S_SIZE: u32 = 3;
const S_ROT: u32 = 4;
const S_COLOR: u32 = 5;
const S_GRAV: u32 = 6;
const S_SOL: u32 = 7;
const S_ROL: u32 = 8;
const S_COL: u32 = 9;
const S_LIMIT: u32 = 10;
const S_NOISE: u32 = 11;
const S_UV: u32 = 12;
const S_TRAIL: u32 = 13;
const S_RBS: u32 = 14;
const S_FLIP: u32 = 15;
const S_VEL: u32 = 16;
const S_FORCE: u32 = 17;
const S_SBS: u32 = 18;
const S_CLAMP: u32 = 19;

fn xorshift(s: &mut u32) -> u32 {
    let mut x = *s;
    x ^= x << 13;
    x ^= x >> 17;
    x ^= x << 5;
    *s = x;
    x
}

thread_local! {
    static SEEDS: core::cell::Cell<u32> = const { core::cell::Cell::new(0x1234_5678) };
    static GRAVITY: core::cell::Cell<Vec3> = const { core::cell::Cell::new(Vec3::new(0.0, -9.81, 0.0)) };
    static SYSTEMS: RefCell<Vec<WeakGc<ParticleSystem>>> = const { RefCell::new(Vec::new()) };
    static RENDERERS: RefCell<Vec<WeakGc<ParticleSystemRenderer>>> = const { RefCell::new(Vec::new()) };
}

fn new_seed() -> u32 { SEEDS.with(|s| { let mut v = s.get(); let r = xorshift(&mut v); s.set(v); r }) }

/// Physics.gravity as the particle systems see it (physics owns the real value once it exists).
pub fn gravity() -> Vec3 { GRAVITY.with(|g| g.get()) }
pub fn set_gravity(g: Vec3) { GRAVITY.with(|x| x.set(g)) }

fn rand_unit_vector(s: &mut u32) -> Vec3 {
    let z = rf(s) * 2.0 - 1.0;
    let a = rf(s) * core::f32::consts::TAU;
    let r = (1.0 - z * z).max(0.0).sqrt();
    Vec3::new(r * a.cos(), r * a.sin(), z)
}
fn rf(s: &mut u32) -> f32 { (xorshift(s) >> 8) as f32 * (1.0 / 16_777_216.0) }

// ---------------------------------------------------------------- noise (3D gradient noise)

fn hash3(x: i32, y: i32, z: i32) -> u32 {
    let mut h = (x as u32).wrapping_mul(0x8da6_b343) ^ (y as u32).wrapping_mul(0xd816_3841) ^ (z as u32).wrapping_mul(0xcb1a_b31f);
    h ^= h >> 13;
    h = h.wrapping_mul(0x5bd1_e995);
    h ^ (h >> 15)
}

fn grad3(h: u32, x: f32, y: f32, z: f32) -> f32 {
    match h % 12 {
        0 => x + y, 1 => -x + y, 2 => x - y, 3 => -x - y,
        4 => x + z, 5 => -x + z, 6 => x - z, 7 => -x - z,
        8 => y + z, 9 => -y + z, 10 => y - z, _ => -y - z,
    }
}

/// Perlin-style gradient noise, about -1..1.
pub fn noise3(p: Vec3) -> f32 {
    let (xi, yi, zi) = (p.x.floor() as i32, p.y.floor() as i32, p.z.floor() as i32);
    let (xf, yf, zf) = (p.x - p.x.floor(), p.y - p.y.floor(), p.z - p.z.floor());
    let f = |t: f32| t * t * t * (t * (t * 6.0 - 15.0) + 10.0);
    let (u, v, w) = (f(xf), f(yf), f(zf));
    let g = |dx: i32, dy: i32, dz: i32| grad3(hash3(xi + dx, yi + dy, zi + dz), xf - dx as f32, yf - dy as f32, zf - dz as f32);
    let l = |a: f32, b: f32, t: f32| a + (b - a) * t;
    let x00 = l(g(0, 0, 0), g(1, 0, 0), u);
    let x10 = l(g(0, 1, 0), g(1, 1, 0), u);
    let x01 = l(g(0, 0, 1), g(1, 0, 1), u);
    let x11 = l(g(0, 1, 1), g(1, 1, 1), u);
    (l(l(x00, x10, v), l(x01, x11, v), w) * 0.97).clamp(-1.0, 1.0)
}

fn fractal(p: Vec3, octaves: i32, mul: f32, scale: f32) -> f32 {
    let (mut sum, mut amp, mut fq) = (0.0, 1.0, 1.0);
    for _ in 0..octaves.clamp(1, 4) {
        sum += noise3(p * fq) * amp;
        amp *= mul;
        fq *= scale;
    }
    sum.clamp(-1.0, 1.0)
}

// ---------------------------------------------------------------- the system

#[derive(Clone, Copy, Debug, Default)]
struct State {
    playing: bool,
    paused: bool,
    emitting: bool,
    time: f32,
    delay_left: f32,
    rate_accum: f32,
    dist_accum: f32,
    last_emitter_pos: Option<Vec3>,
    prewarmed: bool,
    /// This step's dt (for the sub-frame spread of emitted particles).
    frame_dt: f32,
}

/// One stored trail vertex: world position + the time it was laid down.
#[derive(Clone, Copy, Debug)]
struct TrailPt {
    pos: Vec3,
    t: f32,
}

pub struct ParticleSystem {
    pub base: Base,
    pub main: MainModule,
    pub emission: EmissionModule,
    pub shape: ShapeModule,
    pub size_over_lifetime: SizeOverLifetimeModule,
    pub rotation_over_lifetime: RotationOverLifetimeModule,
    pub color_over_lifetime: ColorOverLifetimeModule,
    pub color_by_speed: ColorBySpeedModule,
    pub rotation_by_speed: RotationBySpeedModule,
    pub limit_velocity_over_lifetime: LimitVelocityOverLifetimeModule,
    pub noise: NoiseModule,
    pub texture_sheet_animation: TextureSheetAnimationModule,
    pub trails: TrailModule,
    pub velocity_over_lifetime: VelocityOverLifetimeModule,
    pub force_over_lifetime: ForceOverLifetimeModule,
    pub size_by_speed: SizeBySpeedModule,
    pub external_forces: ExternalForcesModule,
    pub collision: CollisionModule,
    pub sub_emitters: SubEmittersModule,
    /// Another system uses this one as a sub-emitter: its own emission is driven by that parent (Unity
    /// does not let a sub-emitter emit by itself) and its particles live in world space.
    pub is_sub_emitter: bool,
    pub auto_random_seed: bool,
    pub random_seed: u32,
    particles: Vec<Particle>,
    trail_pts: Vec<Vec<TrailPt>>,
    sub_state: Vec<SubState>,
    sub_out: Vec<SubEmit>,
    st: State,
    rng: u32,
    burst_fired: Vec<i32>,
    /// Running clock for trails/noise scroll (seconds simulated).
    clock: f32,
}

impl Clone for ParticleSystem {
    /// Instantiate copies the configuration; the copy starts with no particles.
    fn clone(&self) -> Self {
        ParticleSystem {
            base: Base { enabled: self.base.enabled, ..Base::default() },
            main: self.main.clone(),
            emission: self.emission.clone(),
            shape: self.shape.clone(),
            size_over_lifetime: self.size_over_lifetime.clone(),
            rotation_over_lifetime: self.rotation_over_lifetime.clone(),
            color_over_lifetime: self.color_over_lifetime.clone(),
            color_by_speed: self.color_by_speed.clone(),
            rotation_by_speed: self.rotation_by_speed.clone(),
            limit_velocity_over_lifetime: self.limit_velocity_over_lifetime.clone(),
            noise: self.noise.clone(),
            texture_sheet_animation: self.texture_sheet_animation.clone(),
            trails: self.trails.clone(),
            velocity_over_lifetime: self.velocity_over_lifetime.clone(),
            force_over_lifetime: self.force_over_lifetime.clone(),
            size_by_speed: self.size_by_speed.clone(),
            external_forces: self.external_forces.clone(),
            collision: self.collision.clone(),
            sub_emitters: self.sub_emitters.clone(),
            is_sub_emitter: self.is_sub_emitter,
            auto_random_seed: self.auto_random_seed,
            random_seed: self.random_seed,
            particles: Vec::new(),
            trail_pts: Vec::new(),
            sub_state: Vec::new(),
            sub_out: Vec::new(),
            st: State::default(),
            rng: 0,
            burst_fired: Vec::new(),
            clock: 0.0,
        }
    }
}

impl Default for ParticleSystem {
    fn default() -> Self {
        ParticleSystem {
            base: Base::default(),
            main: MainModule::default(),
            emission: EmissionModule::default(),
            shape: ShapeModule::default(),
            size_over_lifetime: Default::default(),
            rotation_over_lifetime: Default::default(),
            color_over_lifetime: Default::default(),
            color_by_speed: Default::default(),
            rotation_by_speed: Default::default(),
            limit_velocity_over_lifetime: Default::default(),
            noise: Default::default(),
            texture_sheet_animation: Default::default(),
            trails: Default::default(),
            velocity_over_lifetime: Default::default(),
            force_over_lifetime: Default::default(),
            size_by_speed: Default::default(),
            external_forces: ExternalForcesModule { enabled: false, multiplier: 1.0 },
            collision: CollisionModule { bounce: 1.0, collides_with: u32::MAX, particle_radius: 0.01, voxel_size: 0.5, ..Default::default() },
            sub_emitters: Default::default(),
            is_sub_emitter: false,
            auto_random_seed: true,
            random_seed: 0,
            particles: Vec::new(),
            trail_pts: Vec::new(),
            sub_state: Vec::new(),
            sub_out: Vec::new(),
            st: State::default(),
            rng: 0,
            burst_fired: Vec::new(),
            clock: 0.0,
        }
    }
}

/// Where the emitter is this step (gathered from the scene before the pure simulation runs).
#[derive(Clone, Copy, Debug)]
pub struct Emitter {
    /// Emitter world position / rotation (no scale).
    pub pos: Vec3,
    pub rot: Quat,
    /// Scale applied to shape positions (per scaling mode).
    pub shape_scale: Vec3,
    /// Emitter world velocity (rigidbody or transform delta), for rate over distance.
    pub prev_pos: Vec3,
}

impl Emitter {
    pub fn at(pos: Vec3) -> Emitter { Emitter { pos, rot: Quat::IDENTITY, shape_scale: Vec3::ONE, prev_pos: pos } }
}

impl Component for ParticleSystem {
    crate::component_base!(ParticleSystem, 0);
    fn awake(self: Gc<Self>) {
        SYSTEMS.with(|s| s.borrow_mut().push(self.downgrade()));
    }
    fn on_enable(self: Gc<Self>) {
        let s = self.m();
        if s.main.play_on_awake && !s.st.playing { self.play(); }
    }
    fn clone_box(&self) -> Option<Box<dyn Component>> { Some(Box::new(self.clone())) }
    /// Instantiate: collision planes and sub-emitters inside the copied hierarchy point at the copies.
    fn remap(&mut self, map: &super::scene::Remap) {
        for w in self.collision.planes.iter_mut() {
            if let Some(t) = w.upgrade() { *w = map.transform(&t).downgrade(); }
        }
        for list in [&mut self.sub_emitters.birth, &mut self.sub_emitters.collision, &mut self.sub_emitters.death] {
            for w in list.iter_mut() {
                if let Some(p) = w.upgrade() { *w = map.comp(&p).downgrade(); }
            }
        }
    }
}

impl ParticleSystem {
    pub fn new() -> Self { ParticleSystem::default() }

    // ---- Unity API (state)
    pub fn is_playing(&self) -> bool { self.st.playing && !self.st.paused }
    pub fn is_emitting(&self) -> bool { self.st.playing && self.st.emitting && !self.st.paused }
    pub fn is_paused(&self) -> bool { self.st.paused }
    pub fn is_stopped(&self) -> bool { !self.st.playing && !self.st.paused }
    pub fn is_alive(&self) -> bool { self.st.playing || !self.particles.is_empty() }
    pub fn particle_count(&self) -> usize { self.particles.len() }
    /// `ps.time` (seconds into the current loop).
    pub fn time(&self) -> f32 { self.st.time }
    pub fn set_time(&mut self, t: f32) { self.st.time = t.clamp(0.0, self.main.duration) }
    /// Legacy `ps.startSpeed` (main.startSpeed multiplier).
    pub fn start_speed(&self) -> f32 { self.main.start_speed.scalar }
    pub fn set_start_speed(&mut self, v: f32) { self.main.start_speed.scalar = v }
    /// Legacy `ps.startColor` (main.startColor.color).
    pub fn start_color(&self) -> Vec4 { self.main.start_color.max_color }
    pub fn set_start_color(&mut self, c: Vec4) { self.main.start_color = MinMaxGradient::color(c) }
    pub fn particles(&self) -> &[Particle] { &self.particles }

    // ---- Unity 4.x ParticleSystem properties (BTB2's scripts use these)
    /// `ps.enableEmission`.
    pub fn enable_emission(&self) -> bool { self.emission.enabled }
    pub fn set_enable_emission(&mut self, v: bool) { self.emission.enabled = v }
    /// `ps.emissionRate` (the rate curve's scalar).
    pub fn emission_rate(&self) -> f32 { self.emission.rate_over_time.scalar }
    pub fn set_emission_rate(&mut self, v: f32) {
        self.emission.rate_over_time.scalar = v;
        if self.emission.rate_over_time.mode == super::curves::CurveMode::Constant { self.emission.rate_over_time.min_scalar = v; }
    }
    /// `ps.startSize`.
    pub fn start_size(&self) -> f32 { self.main.start_size.scalar }
    pub fn set_start_size(&mut self, v: f32) {
        self.main.start_size.scalar = v;
        if self.main.start_size.mode == super::curves::CurveMode::Constant { self.main.start_size.min_scalar = v; }
    }
    /// `ps.startLifetime`.
    pub fn start_lifetime(&self) -> f32 { self.main.start_lifetime.scalar }
    pub fn set_start_lifetime(&mut self, v: f32) {
        self.main.start_lifetime.scalar = v;
        if self.main.start_lifetime.mode == super::curves::CurveMode::Constant { self.main.start_lifetime.min_scalar = v; }
    }
    /// `ps.startRotation` (radians).
    pub fn start_rotation(&self) -> f32 { self.main.start_rotation.scalar }
    pub fn set_start_rotation(&mut self, v: f32) {
        self.main.start_rotation.scalar = v;
        if self.main.start_rotation.mode == super::curves::CurveMode::Constant { self.main.start_rotation.min_scalar = v; }
    }
    /// `ps.startDelay`.
    pub fn start_delay(&self) -> f32 { self.main.start_delay.scalar }
    pub fn set_start_delay(&mut self, v: f32) { self.main.start_delay = MinMaxCurve::constant(v) }
    /// `ps.gravityModifier`.
    pub fn gravity_modifier(&self) -> f32 { self.main.gravity_modifier.scalar }
    pub fn set_gravity_modifier(&mut self, v: f32) { self.main.gravity_modifier = MinMaxCurve::constant(v) }
    /// `ps.playbackSpeed`.
    pub fn playback_speed(&self) -> f32 { self.main.simulation_speed }
    pub fn set_playback_speed(&mut self, v: f32) { self.main.simulation_speed = v }
    /// `ps.loop`.
    pub fn loop_(&self) -> bool { self.main.looping }
    pub fn set_loop(&mut self, v: bool) { self.main.looping = v }
    /// `ps.playOnAwake`.
    pub fn play_on_awake(&self) -> bool { self.main.play_on_awake }
    pub fn set_play_on_awake(&mut self, v: bool) { self.main.play_on_awake = v }
    /// `ps.maxParticles`.
    pub fn max_particles(&self) -> i32 { self.main.max_particles as i32 }
    pub fn set_max_particles(&mut self, v: i32) { self.main.max_particles = v.max(0) as usize }
    /// `ps.duration` (read-only in Unity).
    pub fn duration(&self) -> f32 { self.main.duration }
    /// `ps.simulationSpace`.
    pub fn simulation_space(&self) -> SimulationSpace { self.main.simulation_space }
    pub fn set_simulation_space(&mut self, v: SimulationSpace) { self.main.simulation_space = v }
    /// `ps.randomSeed`.
    pub fn set_random_seed(&mut self, v: u32) {
        self.random_seed = v;
        self.auto_random_seed = v == 0;
        self.rng = 0;
    }

    pub fn play(self: &Gc<Self>) {
        let s = self.m();
        if s.st.paused {
            s.st.paused = false;
            s.st.playing = true;
            return;
        }
        if s.st.playing && s.st.emitting { return; }
        s.restart_state();
        if s.main.prewarm && s.main.looping && !s.st.prewarmed {
            s.st.prewarmed = true;
            let em = self.emitter();
            let step = 1.0 / 30.0;
            let mut t = 0.0;
            while t < s.main.duration {
                s.step(&em, step);
                t += step;
            }
            self.flush_sub_emitters();
        }
    }

    /// Hands this step's sub-emissions (birth / collision / death) to the sub-emitter systems.
    pub fn flush_sub_emitters(self: &Gc<Self>) {
        let out = std::mem::take(&mut self.m().sub_out);
        for e in out {
            let Some(sub) = e.sys.upgrade() else { continue };
            if sub.base.destroyed || Gc::ptr_eq(&sub, self) { continue; }
            sub.emit_from_parent(e.pos, e.vel, e.count);
        }
    }

    /// Sub-emitter emission: `count` particles at the world point `pos` (shape applied with this system's
    /// rotation), each also given `inheritVelocity` x the parent particle's velocity.
    fn emit_from_parent(self: &Gc<Self>, pos: Vec3, parent_vel: Vec3, count: usize) {
        let base = self.emitter();
        let s = self.m();
        s.ensure_seeded();
        s.is_sub_emitter = true;
        s.main.simulation_space = SimulationSpace::World;
        if !s.st.playing {
            // The parent drives it: it lives (updates its particles) without emitting on its own.
            s.st.playing = true;
            s.st.emitting = false;
        }
        let em = Emitter { pos, rot: base.rot, shape_scale: base.shape_scale, prev_pos: pos };
        let inherit = parent_vel * s.main.inherit_velocity;
        for _ in 0..count {
            let n = s.particles.len();
            s.emit_one(&em, None, 0.0);
            if s.particles.len() > n && inherit != Vec3::ZERO { s.particles[n].velocity += inherit; }
        }
    }
    fn restart_state(&mut self) {
        if self.rng == 0 {
            self.rng = if self.auto_random_seed || self.random_seed == 0 { new_seed() | 1 } else { self.random_seed | 1 };
        }
        self.st.playing = true;
        self.st.paused = false;
        self.st.emitting = true;
        self.st.time = 0.0;
        self.st.rate_accum = 0.0;
        self.st.dist_accum = 0.0;
        self.st.delay_left = self.main.start_delay.evaluate(0.0, rf(&mut self.rng));
        self.burst_fired = vec![0; self.emission.bursts.len()];
    }
    /// `Stop()` = StopEmitting: alive particles finish their lives.
    pub fn stop(&mut self) { self.stop_with(StopBehavior::StopEmitting) }
    pub fn stop_with(&mut self, b: StopBehavior) {
        self.st.emitting = false;
        self.st.paused = false;
        if b == StopBehavior::StopEmittingAndClear { self.clear(); }
        if self.particles.is_empty() { self.st.playing = false; }
        self.st.prewarmed = false;
    }
    pub fn pause(&mut self) {
        self.st.paused = true;
    }
    pub fn clear(&mut self) {
        self.particles.clear();
        self.trail_pts.clear();
        self.sub_state.clear();
    }

    /// `Emit(count)`: count particles with the system's settings, now.
    pub fn emit(self: &Gc<Self>, count: usize) {
        let em = self.emitter();
        let s = self.m();
        s.ensure_seeded();
        for _ in 0..count { s.emit_one(&em, None, 0.0); }
    }
    /// `Emit(emitParams, count)`.
    pub fn emit_params(self: &Gc<Self>, p: &EmitParams, count: usize) {
        let em = self.emitter();
        let s = self.m();
        s.ensure_seeded();
        for _ in 0..count { s.emit_one(&em, Some(p), 0.0); }
    }
    fn ensure_seeded(&mut self) {
        if self.rng == 0 { self.rng = if self.auto_random_seed || self.random_seed == 0 { new_seed() | 1 } else { self.random_seed | 1 }; }
    }

    /// `GetParticles(array)`: copies up to `out.len()` particles, returns the number copied.
    pub fn get_particles(&self, out: &mut [Particle]) -> usize {
        let n = out.len().min(self.particles.len());
        out[..n].copy_from_slice(&self.particles[..n]);
        n
    }
    pub fn get_particles_vec(&self) -> Vec<Particle> { self.particles.clone() }
    /// `SetParticles(array, size)`: replaces the live particles; ones with remaining_lifetime <= 0 die.
    pub fn set_particles(&mut self, ps: &[Particle]) {
        let n = ps.len().min(self.main.max_particles.max(ps.len()));
        let keep_trails = self.trails.enabled;
        self.particles.clear();
        self.particles.extend_from_slice(&ps[..n]);
        if keep_trails { self.trail_pts.resize(self.particles.len(), Vec::new()); } else { self.trail_pts.clear(); }
        let mut i = 0;
        while i < self.particles.len() {
            if self.particles[i].remaining_lifetime <= 0.0 { self.remove(i); } else { i += 1; }
        }
    }

    /// `Simulate(t, withChildren, restart, fixedTimeStep)`. Children are not walked here (the callers in
    /// this game pass systems without child systems).
    pub fn simulate(self: &Gc<Self>, t: f32, _with_children: bool, restart: bool, _fixed_time_step: bool) {
        let s = self.m();
        if restart {
            s.clear();
            s.restart_state();
        } else if !s.st.playing {
            s.restart_state();
        }
        let em = self.emitter();
        s.st.paused = false;
        s.step(&em, t);
        s.st.paused = true;
        self.flush_sub_emitters();
    }

    /// The emitter's placement now (reads the transform and attached rigidbody).
    pub fn emitter(self: &Gc<Self>) -> Emitter {
        let s = self.m();
        let Some(go) = s.base.game_object.upgrade() else { return Emitter::at(Vec3::ZERO) };
        let t = go.transform.clone();
        let pos = t.position();
        let rot = t.rotation();
        let scale = match s.main.scaling_mode {
            ScalingMode::Hierarchy | ScalingMode::Shape => t.lossy_scale(),
            ScalingMode::Local => t.local_scale,
        };
        let prev = s.st.last_emitter_pos.unwrap_or(pos);
        Emitter { pos, rot, shape_scale: scale, prev_pos: prev }
    }

    /// Scale applied to particle sizes when rendering (Hierarchy/Local scaling).
    fn size_scale(&self, go: &GameObject) -> f32 {
        let t = &go.transform;
        let s = match self.main.scaling_mode {
            ScalingMode::Hierarchy => t.lossy_scale(),
            ScalingMode::Local => t.local_scale,
            ScalingMode::Shape => Vec3::ONE,
        };
        s.x.abs().max(s.y.abs()).max(s.z.abs())
    }

    fn remove(&mut self, i: usize) {
        let n = self.particles.len();
        self.particles.swap_remove(i);
        if i < self.trail_pts.len() { self.trail_pts.swap_remove(i); }
        // Particles born this step are appended after the ones that have birth-sub-emitter state: give them a
        // fresh state so the indices stay aligned. (Clearing it here, as before, reset every particle's emission
        // accumulator whenever one died in a step that also emitted - the fire alarm rain lost most streaks.)
        if !self.sub_state.is_empty() {
            if self.sub_state.len() < n { self.sub_state.resize(n, SubState::default()); }
            if self.sub_state.len() == n { self.sub_state.swap_remove(i); } else { self.sub_state.clear(); }
        }
    }

    /// Unity 4 sub-emitter burst for a collision / death: what the sub-emitter would emit over one of its
    /// cycles (rate x duration + every burst), all at once.
    /// PORT: Unity 4's exact count rule for collision/death sub-emitters is not documented; this is the
    /// reconstructed "one full cycle" amount.
    fn sub_cycle_count(sub: &ParticleSystem) -> usize {
        let e = &sub.emission;
        let rate = if e.rate_over_time.mode == super::curves::CurveMode::Constant { e.rate_over_time.scalar } else { e.rate_over_time.evaluate(0.0, 0.5) };
        let mut n = (rate.max(0.0) * sub.main.duration).round();
        for b in &e.bursts { n += b.count.evaluate(0.0, 0.5).round().max(0.0); }
        n as usize
    }

    fn queue_event_subs(&mut self, death: bool, pos: Vec3, vel: Vec3) {
        if !self.sub_emitters.enabled { return; }
        let list = if death { &self.sub_emitters.death } else { &self.sub_emitters.collision };
        for w in list {
            let Some(sub) = w.upgrade() else { continue };
            let count = Self::sub_cycle_count(&sub);
            if count > 0 { self.sub_out.push(SubEmit { sys: w.clone(), pos, vel, count }); }
        }
    }

    // ---- pure simulation (no calls out: everything about the scene comes in `em`)

    /// One simulation step of `dt` seconds (scaled time). Public for tests.
    pub fn step(&mut self, em: &Emitter, dt: f32) {
        if self.st.paused { return; }
        if !self.st.playing && self.particles.is_empty() { return; }
        let dt = dt * self.main.simulation_speed;
        if dt <= 0.0 { return; }
        self.st.frame_dt = dt;
        self.clock += dt;
        self.update_particles(em, dt);
        if self.st.playing && self.st.emitting {
            self.run_emission(em, dt);
        }
        self.st.last_emitter_pos = Some(em.pos);
        if !self.st.emitting && self.particles.is_empty() { self.st.playing = false; }
    }

    fn update_particles(&mut self, em: &Emitter, dt: f32) {
        let world = self.main.simulation_space == SimulationSpace::World;
        // Gravity in simulation space.
        let g = if world { gravity() } else { em.rot.inverse() * gravity() };
        // World <-> simulation space for the Unity 4 world-space module values.
        let inv_rot = em.rot.inverse();
        let sim_dir = |v: Vec3, in_world: bool| -> Vec3 {
            if in_world == world { v } else if in_world { inv_rot * v } else { em.rot * v }
        };
        let to_world_p = |p: Vec3| if world { p } else { em.pos + em.rot * p };
        let to_world_d = |d: Vec3| if world { d } else { em.rot * d };
        let from_world_p = |p: Vec3| if world { p } else { inv_rot * (p - em.pos) };
        let from_world_d = |d: Vec3| if world { d } else { inv_rot * d };
        let has_death_subs = self.sub_emitters.enabled && !self.sub_emitters.death.is_empty();
        let has_col_subs = self.sub_emitters.enabled && !self.sub_emitters.collision.is_empty();
        // Collision planes (world point + normal), read once per step.
        let planes: Vec<(Vec3, Vec3)> = if self.collision.enabled && self.collision.kind == 0 {
            self.collision.planes.iter().filter_map(|w| w.upgrade()).map(|t| (t.position(), t.up())).collect()
        } else {
            Vec::new()
        };
        let mut i = 0;
        while i < self.particles.len() {
            let p = &mut self.particles[i];
            p.remaining_lifetime -= dt;
            if p.remaining_lifetime <= 0.0 {
                if has_death_subs {
                    let (wp, wv) = (to_world_p(p.position), to_world_d(p.velocity));
                    self.queue_event_subs(true, wp, wv);
                }
                self.remove(i);
                continue;
            }
            let seed = p.random_seed;
            let nt = p.normalized_age();
            // Gravity.
            let gm = self.main.gravity_modifier.evaluate(nt, rnd(seed, S_GRAV));
            if gm != 0.0 { p.velocity += g * gm * dt; }
            // Force over lifetime (an acceleration).
            let fo = &self.force_over_lifetime;
            if fo.enabled {
                let r = if fo.randomize_per_frame { rf(&mut self.rng) } else { rnd(seed, S_FORCE) };
                let f = Vec3::new(fo.x.evaluate(nt, r), fo.y.evaluate(nt, r), fo.z.evaluate(nt, r));
                p.velocity += sim_dir(f, fo.in_world_space) * dt;
            }
            // Limit velocity over lifetime: drag, then the speed limit with dampen.
            let lv = &self.limit_velocity_over_lifetime;
            if lv.enabled {
                let size = p.start_size3d.x;
                let mut k = lv.drag.evaluate(nt, rnd(seed, S_LIMIT));
                if k > 0.0 {
                    if lv.multiply_drag_by_particle_size {
                        let r = size * 0.5;
                        k *= core::f32::consts::PI * r * r;
                    }
                    let speed = p.velocity.length();
                    if speed > 0.0 {
                        let ns = if lv.multiply_drag_by_particle_velocity {
                            // dv/dt = -k v^2, integrated exactly over the step.
                            speed / (1.0 + k * speed * dt)
                        } else {
                            speed * (-k * dt).exp()
                        };
                        p.velocity *= ns / speed;
                    }
                }
                // Unity: the part above the limit is reduced by `dampen` (per 1/30 s, frame-rate independent).
                let d = 1.0 - (1.0 - lv.dampen.clamp(0.0, 1.0)).powf(dt * 30.0);
                if lv.separate_axes {
                    // Unity 4 ClampVelocityModule.separateAxis: each axis limited on its own.
                    let r = rnd(seed, S_CLAMP);
                    let lim = Vec3::new(lv.limit_x.evaluate(nt, r), lv.limit_y.evaluate(nt, r), lv.limit_z.evaluate(nt, r));
                    let mut v = if lv.in_world_space && !world { em.rot * p.velocity } else if !lv.in_world_space && world { inv_rot * p.velocity } else { p.velocity };
                    for k in 0..3 {
                        let (c, l) = (v[k], lim[k].abs());
                        if c.abs() > l { v[k] = c.signum() * (c.abs() - (c.abs() - l) * d); }
                    }
                    p.velocity = if lv.in_world_space && !world { inv_rot * v } else if !lv.in_world_space && world { em.rot * v } else { v };
                } else {
                    let lim = lv.limit.evaluate(nt, rnd(seed, S_LIMIT + 100));
                    let speed = p.velocity.length();
                    if speed > lim && speed > 0.0 {
                        let ns = speed - (speed - lim) * d;
                        p.velocity *= ns / speed;
                    }
                }
            }
            // Integrate (Velocity over Lifetime moves the particle without changing its velocity).
            let prev_pos = p.position;
            let vo = &self.velocity_over_lifetime;
            let anim = if vo.enabled {
                let r = rnd(seed, S_VEL);
                sim_dir(Vec3::new(vo.x.evaluate(nt, r), vo.y.evaluate(nt, r), vo.z.evaluate(nt, r)), vo.in_world_space)
            } else {
                Vec3::ZERO
            };
            p.position += (p.velocity + anim) * dt;
            // Collision (planes / world).
            let co = &self.collision;
            if co.enabled {
                let a = to_world_p(prev_pos);
                let b = to_world_p(p.position);
                let rad = co.particle_radius.max(0.0);
                let mut hit: Option<(Vec3, Vec3)> = None;
                if co.kind == 0 {
                    for &(pp, n) in &planes {
                        let n = n.normalize_or_zero();
                        let (d0, d1) = ((a - pp).dot(n) - rad, (b - pp).dot(n) - rad);
                        // A particle put back on the plane last step sits at d0 ~ 0 (float error can make it
                        // slightly negative): it must still collide, not fall through.
                        if d0 >= -1e-3 && d1 < 0.0 && d0 > d1 {
                            let t = (d0 / (d0 - d1)).clamp(0.0, 1.0);
                            hit = Some((a + (b - a) * t, n));
                            break;
                        }
                    }
                } else {
                    let delta = b - a;
                    let len = delta.length();
                    if len > 1e-6 {
                        let dir = delta / len;
                        if let Some(h) = super::physics::query::raycast(a, dir, len + rad, co.collides_with as i32, super::physics::query::QueryTriggerInteraction::Ignore) {
                            hit = Some((h.point - dir * rad, h.normal));
                        }
                    }
                }
                if let Some((point, n)) = hit {
                    let v = to_world_d(p.velocity);
                    let vn = n * v.dot(n);
                    let vt = v - vn;
                    // PORT: Unity 4 response reconstructed from its documented meaning: dampen = fraction of
                    // the speed lost, bounce = fraction of the normal speed kept (reflected).
                    let nv = (vt - vn * co.bounce) * (1.0 - co.dampen.clamp(0.0, 1.0));
                    p.velocity = from_world_d(nv);
                    p.position = from_world_p(point);
                    p.remaining_lifetime -= co.lifetime_loss * p.start_lifetime;
                    let kill = p.remaining_lifetime <= 0.0 || nv.length() < co.min_kill_speed;
                    if has_col_subs { self.queue_event_subs(false, point, nv); }
                    if kill {
                        if has_death_subs { self.queue_event_subs(true, point, nv); }
                        self.remove(i);
                        continue;
                    }
                }
            }
            let p = &mut self.particles[i];
            // Noise.
            let nz = &self.noise;
            if nz.enabled {
                let mut strength = nz.strength.evaluate(nt, rnd(seed, S_NOISE));
                let (sy, sz) = if nz.separate_axes {
                    (nz.strength_y.evaluate(nt, rnd(seed, S_NOISE)), nz.strength_z.evaluate(nt, rnd(seed, S_NOISE)))
                } else {
                    (strength, strength)
                };
                let freq = nz.frequency.max(1e-4);
                let damp = if nz.damping { 1.0 / freq } else { 1.0 };
                strength *= damp;
                let scroll = nz.scroll_speed.evaluate(nt, 0.0) * self.clock;
                let q = p.position * freq + Vec3::splat(scroll);
                let oc = nz.octave_count;
                let n = Vec3::new(
                    fractal(q, oc, nz.octave_multiplier, nz.octave_scale),
                    fractal(q + Vec3::new(31.416, 17.17, 5.3), oc, nz.octave_multiplier, nz.octave_scale),
                    fractal(q + Vec3::new(-11.7, 43.1, 91.9), oc, nz.octave_multiplier, nz.octave_scale),
                );
                let pa = nz.position_amount.evaluate(nt, 0.0);
                if pa != 0.0 {
                    p.position += Vec3::new(n.x * strength, n.y * sy * damp, n.z * sz * damp) * pa * dt;
                }
                let ra = nz.rotation_amount.evaluate(nt, 0.0);
                if ra != 0.0 { p.rotation3d.z += n.z * ra * strength * dt; }
                let sa = nz.size_amount.evaluate(nt, rnd(seed, S_NOISE + 1));
                p.noise_size = if sa != 0.0 { (1.0 + n.y * sa).max(0.0) } else { 1.0 };
            }
            // Rotation: start angular velocity + over lifetime + by speed (degrees/second).
            let mut av = p.angular_velocity3d;
            let rol = &self.rotation_over_lifetime;
            if rol.enabled {
                let r = rnd(seed, S_ROL);
                av.z += rol.z.evaluate(nt, r) * RAD2DEG;
                if rol.separate_axes {
                    av.x += rol.x.evaluate(nt, r) * RAD2DEG;
                    av.y += rol.y.evaluate(nt, r) * RAD2DEG;
                }
            }
            let rbs = &self.rotation_by_speed;
            if rbs.enabled {
                let sp = p.velocity.length();
                let span = rbs.range.y - rbs.range.x;
                let t = if span != 0.0 { ((sp - rbs.range.x) / span).clamp(0.0, 1.0) } else { 0.0 };
                let r = rnd(seed, S_RBS);
                av.z += rbs.z.evaluate(t, r) * RAD2DEG;
                if rbs.separate_axes {
                    av.x += rbs.x.evaluate(t, r) * RAD2DEG;
                    av.y += rbs.y.evaluate(t, r) * RAD2DEG;
                }
            }
            p.rotation3d += av * dt;
            i += 1;
        }
        // Birth sub-emitters: each living particle runs the sub-emitter's emission (rate and bursts over the
        // sub-emitter's cycle) at its own position.
        // PORT: Unity 4 runs the sub-emitter's emission module per parent particle; how its bursts repeat
        // over a parent life longer than the sub-emitter's duration is reconstructed (they loop with it
        // when the sub-emitter loops, else fire once). Its own Emission "enabled" flag is ignored there,
        // like BTB2's data expects (its birth sub-emitters have emission disabled and a rate set).
        if self.sub_emitters.enabled && !self.sub_emitters.birth.is_empty() {
            let subs: Vec<(usize, WeakGc<ParticleSystem>, Gc<ParticleSystem>)> =
                self.sub_emitters.birth.iter().enumerate().take(2).filter_map(|(k, w)| w.upgrade().map(|g| (k, w.clone(), g))).collect();
            self.sub_state.resize(self.particles.len(), SubState::default());
            for i in 0..self.particles.len() {
                let p = self.particles[i];
                let (wp, wv) = (to_world_p(p.position), to_world_d(p.velocity));
                let st = &mut self.sub_state[i];
                let t0 = st.age;
                let t1 = t0 + dt;
                st.age = t1;
                for (k, w, sub) in &subs {
                    let e = &sub.emission;
                    let dur = sub.main.duration.max(1e-4);
                    let local = |t: f32| if sub.main.looping { t % dur } else { t };
                    let rate = e.rate_over_time.evaluate((local(t0) / dur).clamp(0.0, 1.0), rnd(p.random_seed, S_LIFE + 50));
                    let mut n = 0usize;
                    if (sub.main.looping || t0 < dur) && rate > 0.0 {
                        st.acc[*k] += rate * dt;
                        let f = st.acc[*k].floor();
                        st.acc[*k] -= f;
                        n += f as usize;
                    }
                    let (l0, l1) = (local(t0), local(t1));
                    for b in &e.bursts {
                        let fire = if !sub.main.looping {
                            t0 <= b.time && b.time < t1 && b.time <= dur
                        } else if l1 >= l0 {
                            l0 <= b.time && b.time < l1
                        } else {
                            b.time >= l0 || b.time < l1
                        };
                        if fire { n += b.count.evaluate(0.0, rnd(p.random_seed, S_LIFE + 51)).round().max(0.0) as usize; }
                    }
                    if n > 0 { self.sub_out.push(SubEmit { sys: w.clone(), pos: wp, vel: wv, count: n }); }
                }
            }
        }
        // Trails: lay down vertices, age out old ones.
        if self.trails.enabled {
            self.trail_pts.resize(self.particles.len(), Vec::new());
            let to_world = |p: Vec3| if world { p } else { em.pos + em.rot * p };
            for (i, p) in self.particles.iter().enumerate() {
                let life = self.trails.lifetime.evaluate(p.normalized_age(), rnd(p.random_seed, S_TRAIL)) * p.start_lifetime;
                let pts = &mut self.trail_pts[i];
                let wp = to_world(p.position);
                let far = pts.last().map(|l| (l.pos - wp).length_squared() >= self.trails.min_vertex_distance * self.trails.min_vertex_distance).unwrap_or(true);
                if far { pts.push(TrailPt { pos: wp, t: self.clock }); }
                let cut = self.clock - life;
                let dead = pts.iter().take_while(|q| q.t < cut).count();
                if dead > 0 { pts.drain(..dead); }
            }
        }
    }

    fn run_emission(&mut self, em: &Emitter, dt: f32) {
        if self.is_sub_emitter { return; }
        if self.st.delay_left > 0.0 {
            self.st.delay_left -= dt;
            if self.st.delay_left > 0.0 { return; }
        }
        let dur = self.main.duration.max(1e-4);
        let t0 = self.st.time;
        let t1 = t0 + dt;
        let nt = (t0 / dur).clamp(0.0, 1.0);
        if self.emission.enabled {
            // Rate over time, spread over the frame (oldest first).
            let rate = self.emission.rate_over_time.evaluate(nt, rf(&mut self.rng));
            if rate > 0.0 {
                self.st.rate_accum += rate * dt;
                let n = self.st.rate_accum.floor();
                self.st.rate_accum -= n;
                let n = n as usize;
                for k in 0..n {
                    let age = dt * (1.0 - (k as f32 + 1.0) / n as f32);
                    self.emit_one(em, None, age);
                }
            }
            // Rate over distance.
            let rd = self.emission.rate_over_distance.evaluate(nt, rf(&mut self.rng));
            if rd > 0.0 {
                let d = (em.pos - em.prev_pos).length();
                self.st.dist_accum += d * rd;
                let n = self.st.dist_accum.floor();
                self.st.dist_accum -= n;
                let n = n as usize;
                for k in 0..n {
                    let age = dt * (1.0 - (k as f32 + 1.0) / n as f32);
                    self.emit_one(em, None, age);
                }
            }
            // Bursts.
            if self.burst_fired.len() != self.emission.bursts.len() { self.burst_fired.resize(self.emission.bursts.len(), 0); }
            for bi in 0..self.emission.bursts.len() {
                loop {
                    let b = &self.emission.bursts[bi];
                    let fired = self.burst_fired[bi];
                    if b.cycle_count > 0 && fired >= b.cycle_count { break; }
                    let ft = b.time + fired as f32 * b.repeat_interval.max(1e-4);
                    if ft >= t1 || ft > dur + 1e-6 { break; }
                    self.burst_fired[bi] += 1;
                    let prob = b.probability;
                    let cnt = b.count.evaluate(nt, rf(&mut self.rng));
                    if prob < 1.0 && rf(&mut self.rng) >= prob { continue; }
                    let n = cnt.round().max(0.0) as usize;
                    let age = (t1 - ft).clamp(0.0, dt);
                    for _ in 0..n { self.emit_one(em, None, age); }
                }
            }
        }
        // Advance the system clock / loop.
        self.st.time = t1;
        if self.st.time >= dur {
            if self.main.looping {
                self.st.time -= dur * (self.st.time / dur).floor();
                for f in self.burst_fired.iter_mut() { *f = 0; }
            } else {
                self.st.time = dur;
                self.st.emitting = false;
            }
        }
    }

    /// Emits one particle; `age` seconds of it are simulated right away (sub-frame spread).
    fn emit_one(&mut self, em: &Emitter, prm: Option<&EmitParams>, age: f32) {
        if self.particles.len() >= self.main.max_particles { return; }
        let seed = prm.and_then(|p| p.random_seed).unwrap_or_else(|| xorshift(&mut self.rng));
        let dur = self.main.duration.max(1e-4);
        let snt = (self.st.time / dur).clamp(0.0, 1.0);
        let (mut lp, mut dir) = if self.shape.enabled { self.sample_shape() } else { (Vec3::ZERO, Vec3::Z) };
        let m = &self.main;
        let lifetime = prm.and_then(|p| p.start_lifetime).unwrap_or_else(|| m.start_lifetime.evaluate(snt, rnd(seed, S_LIFE)));
        let speed = m.start_speed.evaluate(snt, rnd(seed, S_SPEED));
        lp *= em.shape_scale;
        let world = m.simulation_space == SimulationSpace::World;
        // Sub-frame: a particle emitted `age` seconds ago left from where the emitter was then.
        let dt_frac = if age > 0.0 { age } else { 0.0 };
        let frame_dt = self.st.frame_dt.max(1e-6);
        let origin = em.pos + (em.prev_pos - em.pos) * (dt_frac / frame_dt).clamp(0.0, 1.0);
        let mut pos = match prm.and_then(|p| p.position) {
            Some(p) => {
                if prm.map(|p| p.apply_shape_to_position).unwrap_or(false) { p + if world { em.rot * lp } else { lp } } else { p }
            }
            None => if world { origin + em.rot * lp } else { lp },
        };
        if world { dir = em.rot * dir; }
        let mut vel = prm.and_then(|p| p.velocity).unwrap_or(dir * speed);
        // Unity 4 inheritVelocity (world space only): a share of the emitter's own velocity.
        if world && prm.is_none() && m.inherit_velocity != 0.0 && self.st.frame_dt > 0.0 {
            vel += (em.pos - em.prev_pos) / self.st.frame_dt * m.inherit_velocity;
        }
        let size3 = match prm.and_then(|p| p.start_size3d) {
            Some(s) => s,
            None => match prm.and_then(|p| p.start_size) {
                Some(s) => Vec3::splat(s),
                None => {
                    let r = rnd(seed, S_SIZE);
                    if m.start_size_3d {
                        Vec3::new(m.start_size.evaluate(snt, r), m.start_size_y.evaluate(snt, r), m.start_size_z.evaluate(snt, r))
                    } else {
                        Vec3::splat(m.start_size.evaluate(snt, r))
                    }
                }
            },
        };
        let rot3 = match prm.and_then(|p| p.rotation3d) {
            Some(r) => r,
            None => match prm.and_then(|p| p.rotation) {
                Some(r) => Vec3::new(0.0, 0.0, r),
                None => {
                    let r = rnd(seed, S_ROT);
                    let mut z = m.start_rotation.evaluate(snt, r) * RAD2DEG;
                    if m.flip_rotation > 0.0 && rnd(seed, S_FLIP) < m.flip_rotation { z = -z; }
                    if m.start_rotation_3d {
                        Vec3::new(m.start_rotation_x.evaluate(snt, r) * RAD2DEG, m.start_rotation_y.evaluate(snt, r) * RAD2DEG, z)
                    } else {
                        Vec3::new(0.0, 0.0, z)
                    }
                }
            },
        };
        let av3 = match prm.and_then(|p| p.angular_velocity3d) {
            Some(a) => a,
            None => Vec3::new(0.0, 0.0, prm.and_then(|p| p.angular_velocity).unwrap_or(0.0)),
        };
        let color = prm.and_then(|p| p.start_color).unwrap_or_else(|| m.start_color.evaluate(snt, rnd(seed, S_COLOR)));
        if age > 0.0 { pos += vel * age; }
        self.particles.push(Particle {
            position: pos,
            velocity: vel,
            rotation3d: rot3,
            angular_velocity3d: av3,
            start_size3d: size3,
            start_color: color,
            remaining_lifetime: (lifetime - age).max(1e-6),
            start_lifetime: lifetime.max(1e-6),
            random_seed: seed,
            noise_size: 1.0,
        });
        if self.trails.enabled {
            self.trail_pts.resize(self.particles.len() - 1, Vec::new());
            let wp = if world { pos } else { em.pos + em.rot * pos };
            self.trail_pts.push(vec![TrailPt { pos: wp, t: self.clock - age }]);
        }
    }

    /// A point + direction from the shape module, in emitter-local space (before the scaling-mode scale).
    fn sample_shape(&mut self) -> (Vec3, Vec3) {
        let sh = self.shape.clone();
        let r = &mut self.rng;
        let thick = sh.radius_thickness.clamp(0.0, 1.0);
        let (mut p, mut d) = match sh.shape_type {
            ShapeType::Sphere | ShapeType::Hemisphere => {
                let mut u = rand_unit_vector(r);
                if sh.shape_type == ShapeType::Hemisphere { u.z = u.z.abs(); }
                let inner = (1.0 - thick).powi(3);
                let rad = sh.radius * (inner + (1.0 - inner) * rf(r)).cbrt();
                (u * rad, u)
            }
            ShapeType::Cone | ShapeType::ConeVolume | ShapeType::Circle => {
                let a = rf(r) * sh.arc.to_radians();
                let inner = (1.0 - thick).powi(2);
                let rr = (inner + (1.0 - inner) * rf(r)).sqrt();
                let disc = Vec3::new(a.cos() * rr, a.sin() * rr, 0.0);
                if sh.shape_type == ShapeType::Circle {
                    (disc * sh.radius, Vec3::new(disc.x, disc.y, 0.0).normalize_or_zero())
                } else {
                    let ang = sh.angle.clamp(0.0, 90.0).to_radians();
                    let dir = Vec3::new(disc.x * ang.sin(), disc.y * ang.sin(), ang.cos()).normalize_or_zero();
                    let mut pos = disc * sh.radius;
                    if sh.shape_type == ShapeType::ConeVolume { pos += dir * sh.length * rf(r); }
                    (pos, dir)
                }
            }
            ShapeType::Box => (Vec3::new(rf(r) - 0.5, rf(r) - 0.5, rf(r) - 0.5), Vec3::Z),
        };
        if sh.random_direction_amount > 0.0 {
            let rv = rand_unit_vector(r);
            d = d.lerp(rv, sh.random_direction_amount).normalize_or_zero();
        }
        if sh.spherical_direction_amount > 0.0 {
            let s = p.normalize_or_zero();
            d = d.lerp(s, sh.spherical_direction_amount).normalize_or_zero();
        }
        if sh.random_position_amount > 0.0 {
            p += rand_unit_vector(r) * rf(r) * sh.random_position_amount;
        }
        let q = umath3::euler(sh.rotation);
        p = q * (p * sh.scale) + sh.position;
        d = (q * d).normalize_or_zero();
        if d == Vec3::ZERO { d = Vec3::Z; }
        (p, d)
    }

    // ---- what the renderer needs per particle

    /// Current size (start size x size over lifetime x noise).
    pub fn current_size3d(&self, p: &Particle) -> Vec3 {
        let mut s = p.start_size3d * p.noise_size;
        let sol = &self.size_over_lifetime;
        if sol.enabled {
            let nt = p.normalized_age();
            let r = rnd(p.random_seed, S_SOL);
            if sol.separate_axes {
                s *= Vec3::new(sol.size.evaluate(nt, r), sol.y.evaluate(nt, r), sol.z.evaluate(nt, r));
            } else {
                s *= sol.size.evaluate(nt, r);
            }
        }
        let sbs = &self.size_by_speed;
        if sbs.enabled {
            let span = sbs.range.y - sbs.range.x;
            let t = if span != 0.0 { ((p.velocity.length() - sbs.range.x) / span).clamp(0.0, 1.0) } else { 0.0 };
            s *= sbs.size.evaluate(t, rnd(p.random_seed, S_SBS));
        }
        s
    }
    /// `GetCurrentColor`.
    pub fn current_color(&self, p: &Particle) -> Vec4 {
        let mut c = p.start_color;
        if self.color_over_lifetime.enabled { c *= self.color_over_lifetime.color.evaluate(p.normalized_age(), rnd(p.random_seed, S_COL)); }
        let cbs = &self.color_by_speed;
        if cbs.enabled {
            let span = cbs.range.y - cbs.range.x;
            let t = if span != 0.0 { ((p.velocity.length() - cbs.range.x) / span).clamp(0.0, 1.0) } else { 0.0 };
            c *= cbs.color.evaluate(t, rnd(p.random_seed, S_COL + 1));
        }
        c
    }
    /// The texture-sheet uv rect (u0, v0, u1, v1).
    fn uv_rect(&self, p: &Particle) -> [f32; 4] {
        let ts = &self.texture_sheet_animation;
        if !ts.enabled || ts.tiles_x <= 0 || ts.tiles_y <= 0 { return [0.0, 0.0, 1.0, 1.0]; }
        let (tx, ty) = (ts.tiles_x, ts.tiles_y);
        let frames = if ts.animation_type == 1 { tx } else { tx * ty };
        let nt = p.normalized_age();
        let t = match ts.time_mode {
            1 => {
                let span = ts.speed_range.y - ts.speed_range.x;
                if span != 0.0 { ((p.velocity.length() - ts.speed_range.x) / span).clamp(0.0, 1.0) } else { 0.0 }
            }
            2 => ((p.start_lifetime - p.remaining_lifetime) * ts.fps / frames as f32).fract(),
            _ => (nt * ts.cycle_count.max(1) as f32).fract(),
        };
        let r = rnd(p.random_seed, S_UV);
        let f = ts.frame_over_time.evaluate(t, r) * frames as f32 + ts.start_frame.evaluate(0.0, r);
        let fi = (f.floor() as i32).rem_euclid(frames.max(1));
        let (col, row) = if ts.animation_type == 1 {
            let row = if ts.row_mode == 1 { (rnd(p.random_seed, S_UV + 1) * ty as f32) as i32 } else { ts.row_index };
            (fi, row.clamp(0, ty - 1))
        } else {
            (fi % tx, fi / tx)
        };
        let (w, h) = (1.0 / tx as f32, 1.0 / ty as f32);
        // Unity: frame 0 is the top-left tile; v grows upwards.
        let u0 = col as f32 * w;
        let v1 = 1.0 - row as f32 * h;
        [u0, v1 - h, u0 + w, v1]
    }

    // ---- YAML (the AssetRipper export)

    /// Builds the configuration from a `ParticleSystem:` document body.
    pub fn from_yaml(b: &Node) -> ParticleSystem {
        let mut s = ParticleSystem::default();
        let mmc = |n: &Node| MinMaxCurve::from_yaml(n);
        // Unity 4.x data (BTB1 4.0, BTB2 4.5): `speed` instead of `simulationSpeed`, plain floats for
        // startDelay / gravityModifier, packed colours, the old Emission / Shape fields, and
        // `moveWithTransform` = "simulate in local space".
        let u4 = b.has("speed") && !b.has("simulationSpeed");
        let mmc_f = |n: &Node| match n {
            Node::Scalar(v) if !v.is_empty() => MinMaxCurve::constant(n.f32()),
            _ => MinMaxCurve::from_yaml(n),
        };
        let im = b.at("InitialModule");
        s.main = MainModule {
            duration: b.at("lengthInSec").f32_or(5.0),
            looping: b.at("looping").bool(),
            prewarm: b.at("prewarm").bool(),
            start_delay: mmc_f(b.at("startDelay")),
            start_lifetime: mmc(im.at("startLifetime")),
            start_speed: mmc(im.at("startSpeed")),
            start_size_3d: im.at("size3D").bool(),
            start_size: mmc(im.at("startSize")),
            start_size_y: mmc(im.at("startSizeY")),
            start_size_z: mmc(im.at("startSizeZ")),
            start_rotation_3d: im.at("rotation3D").bool(),
            start_rotation: mmc(im.at("startRotation")),
            start_rotation_x: mmc(im.at("startRotationX")),
            start_rotation_y: mmc(im.at("startRotationY")),
            flip_rotation: im.at("randomizeRotationDirection").f32(),
            start_color: MinMaxGradient::from_yaml(im.at("startColor")),
            gravity_modifier: mmc_f(im.at("gravityModifier")),
            simulation_space: if u4 {
                // Unity 4: moveWithTransform true = Local (particles move with the transform).
                if b.at("moveWithTransform").bool() { SimulationSpace::Local } else { SimulationSpace::World }
            } else if b.at("moveWithTransform").i32() == 1 {
                SimulationSpace::World
            } else {
                SimulationSpace::Local
            },
            simulation_speed: if u4 { b.at("speed").f32_or(1.0) } else { b.at("simulationSpeed").f32_or(1.0) },
            // Unity 4 had no scaling mode: the transform scale reaches the shape only (5.3 upgrades old
            // systems to Shape for that reason).
            scaling_mode: if !b.has("scalingMode") && u4 {
                ScalingMode::Shape
            } else {
                match b.at("scalingMode").i32() { 0 => ScalingMode::Hierarchy, 2 => ScalingMode::Shape, _ => ScalingMode::Local }
            },
            play_on_awake: b.at("playOnAwake").bool(),
            max_particles: im.at("maxNumParticles").i64().max(0) as usize,
            emitter_velocity_mode: b.at("emitterVelocityMode").i32() as u8,
            use_unscaled_time: b.at("useUnscaledTime").bool(),
            inherit_velocity: im.at("inheritVelocity").f32(),
        };
        // Unity 4: randomSeed 0 = a new seed every play.
        s.auto_random_seed = if b.has("autoRandomSeed") { b.at("autoRandomSeed").bool() } else { b.at("randomSeed").i64() == 0 };
        s.random_seed = b.at("randomSeed").i64() as u32;
        let e = b.at("EmissionModule");
        if e.has("rate") && !e.has("rateOverTime") {
            // Unity 4: one rate (m_Type 0 = per second, 1 = per metre) and up to four fixed bursts.
            let rate = mmc(e.at("rate"));
            let by_distance = e.at("m_Type").i32() == 1;
            let n = e.at("m_BurstCount").i32().clamp(0, 4) as usize;
            s.emission = EmissionModule {
                enabled: e.at("enabled").bool(),
                rate_over_time: if by_distance { 0.0.into() } else { rate.clone() },
                rate_over_distance: if by_distance { rate } else { 0.0.into() },
                bursts: (0..n)
                    .map(|k| Burst {
                        time: e.at(&format!("time{k}")).f32(),
                        count: MinMaxCurve::constant(e.at(&format!("cnt{k}")).f32()),
                        cycle_count: 1,
                        repeat_interval: 0.01,
                        probability: 1.0,
                    })
                    .collect(),
            };
        } else {
        s.emission = EmissionModule {
            enabled: e.at("enabled").bool(),
            rate_over_time: mmc(e.at("rateOverTime")),
            rate_over_distance: mmc(e.at("rateOverDistance")),
            bursts: e
                .at("m_Bursts")
                .list()
                .iter()
                .map(|k| Burst {
                    time: k.at("time").f32(),
                    count: mmc(k.at("countCurve")),
                    cycle_count: k.at("cycleCount").i32(),
                    repeat_interval: k.at("repeatInterval").f32(),
                    probability: k.at("probability").f32_or(1.0),
                })
                .collect(),
        };
        }
        let sh = b.at("ShapeModule");
        let shape_kind = sh.at("type").i32();
        let shape_type = ShapeType::from_i32(shape_kind);
        // Unity 4: radius is a float, `boxX/Y/Z` are the box size, `randomDirection` a bool (fully random
        // directions), shells (1 SphereShell, 3 HemisphereShell, 7 ConeShell, 9 ConeVolumeShell) emit from
        // the surface, and there is no shape transform.
        let old_shape = !sh.has("m_Scale") && (sh.has("boxX") || matches!(sh.at("radius"), Node::Scalar(v) if !v.is_empty()));
        s.shape = ShapeModule {
            enabled: sh.at("enabled").bool(),
            shape_type,
            angle: sh.at("angle").f32(),
            radius: match sh.at("radius") { Node::Scalar(v) if !v.is_empty() => sh.at("radius").f32(), _ => sh.at("radius.value").f32() },
            radius_thickness: if old_shape { if matches!(shape_kind, 1 | 3 | 7 | 9) { 0.0 } else { 1.0 } } else { sh.at("radiusThickness").f32_or(1.0) },
            arc: sh.at("arc.value").f32_or(360.0),
            length: sh.at("length").f32(),
            position: Vec3::from_array(sh.at("m_Position").vec3()),
            rotation: Vec3::from_array(sh.at("m_Rotation").vec3()),
            scale: if sh.has("m_Scale") {
                Vec3::from_array(sh.at("m_Scale").vec3())
            } else if shape_type == ShapeType::Box && sh.has("boxX") {
                Vec3::new(sh.at("boxX").f32(), sh.at("boxY").f32(), sh.at("boxZ").f32())
            } else {
                Vec3::ONE
            },
            random_direction_amount: if sh.has("randomDirectionAmount") {
                sh.at("randomDirectionAmount").f32()
            } else if sh.at("randomDirection").bool() {
                1.0
            } else {
                0.0
            },
            spherical_direction_amount: sh.at("sphericalDirectionAmount").f32(),
            random_position_amount: sh.at("randomPositionAmount").f32(),
            align_to_direction: sh.at("alignToDirection").bool(),
        };
        let so = b.at("SizeModule");
        s.size_over_lifetime = SizeOverLifetimeModule {
            enabled: so.at("enabled").bool(),
            separate_axes: so.at("separateAxes").bool(),
            size: mmc(so.at("curve")),
            y: mmc(so.at("y")),
            z: mmc(so.at("z")),
        };
        let ro = b.at("RotationModule");
        s.rotation_over_lifetime = RotationOverLifetimeModule {
            enabled: ro.at("enabled").bool(),
            separate_axes: ro.at("separateAxes").bool(),
            x: mmc(ro.at("x")),
            y: mmc(ro.at("y")),
            z: mmc(ro.at("curve")),
        };
        let co = b.at("ColorModule");
        s.color_over_lifetime = ColorOverLifetimeModule { enabled: co.at("enabled").bool(), color: MinMaxGradient::from_yaml(co.at("gradient")) };
        let cs = b.at("ColorBySpeedModule");
        s.color_by_speed = ColorBySpeedModule {
            enabled: cs.at("enabled").bool(),
            color: MinMaxGradient::from_yaml(cs.at("gradient")),
            range: Vec2::from_array(cs.at("range").vec2()),
        };
        let rs = b.at("RotationBySpeedModule");
        s.rotation_by_speed = RotationBySpeedModule {
            enabled: rs.at("enabled").bool(),
            separate_axes: rs.at("separateAxes").bool(),
            x: mmc(rs.at("x")),
            y: mmc(rs.at("y")),
            z: mmc(rs.at("curve")),
            range: Vec2::from_array(rs.at("range").vec2()),
        };
        let cv = b.at("ClampVelocityModule");
        s.limit_velocity_over_lifetime = LimitVelocityOverLifetimeModule {
            enabled: cv.at("enabled").bool(),
            separate_axes: cv.at("separateAxis").bool(),
            limit: mmc(cv.at("magnitude")),
            limit_x: mmc(cv.at("x")),
            limit_y: mmc(cv.at("y")),
            limit_z: mmc(cv.at("z")),
            dampen: cv.at("dampen").f32(),
            drag: mmc(cv.at("drag")),
            multiply_drag_by_particle_size: cv.at("multiplyDragByParticleSize").bool(),
            multiply_drag_by_particle_velocity: cv.at("multiplyDragByParticleVelocity").bool(),
            in_world_space: cv.at("inWorldSpace").bool(),
        };
        let nz = b.at("NoiseModule");
        s.noise = NoiseModule {
            enabled: nz.at("enabled").bool(),
            separate_axes: nz.at("separateAxes").bool(),
            strength: mmc(nz.at("strength")),
            strength_y: mmc(nz.at("strengthY")),
            strength_z: mmc(nz.at("strengthZ")),
            frequency: nz.at("frequency").f32_or(0.5),
            damping: nz.at("damping").bool(),
            octave_count: nz.at("octaves").i32().max(1),
            octave_multiplier: nz.at("octaveMultiplier").f32_or(0.5),
            octave_scale: nz.at("octaveScale").f32_or(2.0),
            scroll_speed: mmc(nz.at("scrollSpeed")),
            position_amount: mmc(nz.at("positionAmount")),
            rotation_amount: mmc(nz.at("rotationAmount")),
            size_amount: mmc(nz.at("sizeAmount")),
        };
        let uv = b.at("UVModule");
        let tiles_x = uv.at("tilesX").i32().max(1);
        let tiles_y = uv.at("tilesY").i32().max(1);
        let anim = uv.at("animationType").i32();
        let frames = if anim == 1 { tiles_x } else { tiles_x * tiles_y } as f32;
        let mut start_frame = mmc(uv.at("startFrame"));
        // Serialized startFrame is a 0..1 fraction of the frame count; keep it in frames.
        start_frame.scalar *= frames;
        start_frame.min_scalar *= frames;
        s.texture_sheet_animation = TextureSheetAnimationModule {
            enabled: uv.at("enabled").bool(),
            tiles_x,
            tiles_y,
            animation_type: anim,
            // Unity 4 serializes `randomRow` (bool) instead of rowMode.
            row_mode: if uv.has("rowMode") { uv.at("rowMode").i32() } else { uv.at("randomRow").i32() },
            row_index: uv.at("rowIndex").i32(),
            frame_over_time: mmc(uv.at("frameOverTime")),
            start_frame,
            cycle_count: uv.at("cycles").i32().max(1),
            time_mode: uv.at("timeMode").i32(),
            fps: uv.at("fps").f32_or(30.0),
            speed_range: Vec2::from_array(uv.at("speedRange").vec2()),
            flip_u: uv.at("flipU").f32(),
            flip_v: uv.at("flipV").f32(),
        };
        let tr = b.at("TrailModule");
        s.trails = TrailModule {
            enabled: tr.at("enabled").bool(),
            ratio: tr.at("ratio").f32_or(1.0),
            lifetime: mmc(tr.at("lifetime")),
            min_vertex_distance: tr.at("minVertexDistance").f32_or(0.2),
            world_space: tr.at("worldSpace").bool(),
            die_with_particles: tr.at("dieWithParticles").bool(),
            size_affects_width: tr.at("sizeAffectsWidth").bool(),
            size_affects_lifetime: tr.at("sizeAffectsLifetime").bool(),
            inherit_particle_color: tr.at("inheritParticleColor").bool(),
            color_over_lifetime: MinMaxGradient::from_yaml(tr.at("colorOverLifetime")),
            width_over_trail: mmc(tr.at("widthOverTrail")),
            color_over_trail: MinMaxGradient::from_yaml(tr.at("colorOverTrail")),
            texture_mode: tr.at("textureMode").i32(),
        };
        let vm = b.at("VelocityModule");
        s.velocity_over_lifetime = VelocityOverLifetimeModule {
            enabled: vm.at("enabled").bool(),
            x: mmc(vm.at("x")),
            y: mmc(vm.at("y")),
            z: mmc(vm.at("z")),
            in_world_space: vm.at("inWorldSpace").bool(),
        };
        let fm = b.at("ForceModule");
        s.force_over_lifetime = ForceOverLifetimeModule {
            enabled: fm.at("enabled").bool(),
            x: mmc(fm.at("x")),
            y: mmc(fm.at("y")),
            z: mmc(fm.at("z")),
            in_world_space: fm.at("inWorldSpace").bool(),
            randomize_per_frame: fm.at("randomizePerFrame").bool(),
        };
        let sb = b.at("SizeBySpeedModule");
        s.size_by_speed = SizeBySpeedModule { enabled: sb.at("enabled").bool(), size: mmc(sb.at("curve")), range: Vec2::from_array(sb.at("range").vec2()) };
        let ef = b.at("ExternalForcesModule");
        s.external_forces = ExternalForcesModule { enabled: ef.at("enabled").bool(), multiplier: ef.at("multiplier").f32_or(1.0) };
        let cm = b.at("CollisionModule");
        s.collision = CollisionModule {
            enabled: cm.at("enabled").bool(),
            kind: cm.at("type").i32(),
            planes: Vec::new(),
            dampen: cm.at("dampen").f32(),
            bounce: cm.at("bounce").f32_or(1.0),
            lifetime_loss: cm.at("energyLossOnCollision").f32(),
            min_kill_speed: cm.at("minKillSpeed").f32(),
            particle_radius: cm.at("particleRadius").f32_or(0.01),
            collides_with: if cm.has("collidesWith") { cm.at("collidesWith.m_Bits").i64() as u32 } else { u32::MAX },
            quality: cm.at("quality").i32(),
            voxel_size: cm.at("voxelSize").f32_or(0.5),
            send_collision_messages: cm.at("collisionMessages").bool(),
        };
        s.sub_emitters = SubEmittersModule { enabled: b.at("SubModule.enabled").bool(), ..Default::default() };
        // Collision planes and sub-emitters are object references: `resolve_refs` fills them in.
        s
    }

    /// Fills in the object references of a `ParticleSystem:` body (collision planes plane0..5, sub-emitters
    /// subEmitterBirth/Collision/Death and their `1` slots) and marks the sub-emitters as driven by this
    /// system. `tf` resolves a Transform reference, `ps` a ParticleSystem reference.
    pub fn resolve_refs(
        &mut self,
        planes: impl IntoIterator<Item = Gc<super::scene::Transform>>,
        birth: impl IntoIterator<Item = Gc<ParticleSystem>>,
        collision: impl IntoIterator<Item = Gc<ParticleSystem>>,
        death: impl IntoIterator<Item = Gc<ParticleSystem>>,
    ) {
        self.collision.planes = planes.into_iter().map(|t| t.downgrade()).collect();
        let mark = |v: Vec<Gc<ParticleSystem>>| -> Vec<WeakGc<ParticleSystem>> {
            v.into_iter()
                .map(|g| {
                    let m = g.m();
                    m.is_sub_emitter = true;
                    m.main.simulation_space = SimulationSpace::World;
                    g.downgrade()
                })
                .collect()
        };
        self.sub_emitters.birth = mark(birth.into_iter().collect());
        self.sub_emitters.collision = mark(collision.into_iter().collect());
        self.sub_emitters.death = mark(death.into_iter().collect());
    }
}

// ---------------------------------------------------------------- simulation driver

/// All live particle systems (registered in Awake).
pub fn systems() -> Vec<Gc<ParticleSystem>> {
    SYSTEMS.with(|s| {
        let mut v = s.borrow_mut();
        v.retain(|w| w.upgrade().map(|g| !g.base.destroyed).unwrap_or(false));
        v.iter().filter_map(|w| w.upgrade()).collect()
    })
}

/// Steps every playing, unpaused system on an active object. Called once per frame by engine::tick.
pub fn update_all() {
    for ps in systems() {
        let Some(go) = ps.base.game_object.upgrade() else { continue };
        if !go.active_in_hierarchy() { continue; }
        let s = ps.m();
        if s.st.paused || (!s.st.playing && s.particles.is_empty()) {
            if !s.st.paused { s.st.last_emitter_pos = None; }
            continue;
        }
        let dt = if s.main.use_unscaled_time { super::time::unscaled_delta_time() } else { super::time::delta_time() };
        let mut em = ps.emitter();
        // Rigidbody emitter velocity: where the body says it came from.
        if s.main.emitter_velocity_mode == 1 {
            if let Some(rb) = go.get_component_in_parent::<super::physics::Rigidbody>() {
                if s.st.last_emitter_pos.is_none() { em.prev_pos = em.pos - rb.velocity * dt; }
            }
        }
        s.step(&em, dt);
        if !s.sub_out.is_empty() { ps.flush_sub_emitters(); }
    }
}

// ---------------------------------------------------------------- renderer

/// ParticleSystemRenderer (one per system, same GameObject).
pub struct ParticleSystemRenderer {
    pub base: Base,
    pub render_mode: RenderMode,
    pub alignment: RenderAlignment,
    pub length_scale: f32,
    pub velocity_scale: f32,
    pub camera_velocity_scale: f32,
    pub pivot: Vec3,
    pub min_particle_size: f32,
    pub max_particle_size: f32,
    pub flip: Vec3,
    pub mesh: Option<Gc<Mesh>>,
    /// `material` / `sharedMaterial`.
    pub material: Option<Gc<Material>>,
    pub trail_material: Option<Gc<Material>>,
    pub force_rendering_off: bool,
    /// ParticleSystemSortMode: 0 None, 1 Distance (back to front), 2 OldestInFront, 3 YoungestInFront.
    pub sort_mode: i32,
    /// Added to the system's camera distance when transparent systems are sorted (negative = drawn later).
    pub sorting_fudge: f32,
    verts: Vec<Vertex>,
    idx: Vec<u32>,
    host_meshes: DynMeshes,
    trail_meshes: DynMeshes,
}

impl Default for ParticleSystemRenderer {
    fn default() -> Self {
        ParticleSystemRenderer {
            base: Base::default(),
            render_mode: RenderMode::Billboard,
            alignment: RenderAlignment::View,
            length_scale: 2.0,
            velocity_scale: 0.0,
            camera_velocity_scale: 0.0,
            pivot: Vec3::ZERO,
            min_particle_size: 0.0,
            max_particle_size: 0.5,
            flip: Vec3::ZERO,
            mesh: None,
            material: None,
            trail_material: None,
            force_rendering_off: false,
            sort_mode: 0,
            sorting_fudge: 0.0,
            verts: Vec::new(),
            idx: Vec::new(),
            host_meshes: DynMeshes::default(),
            trail_meshes: DynMeshes::default(),
        }
    }
}

impl Clone for ParticleSystemRenderer {
    fn clone(&self) -> Self {
        ParticleSystemRenderer {
            base: Base { enabled: self.base.enabled, ..Base::default() },
            render_mode: self.render_mode,
            alignment: self.alignment,
            length_scale: self.length_scale,
            velocity_scale: self.velocity_scale,
            camera_velocity_scale: self.camera_velocity_scale,
            pivot: self.pivot,
            min_particle_size: self.min_particle_size,
            max_particle_size: self.max_particle_size,
            flip: self.flip,
            mesh: self.mesh.clone(),
            material: self.material.clone(),
            trail_material: self.trail_material.clone(),
            force_rendering_off: self.force_rendering_off,
            sort_mode: self.sort_mode,
            sorting_fudge: self.sorting_fudge,
            ..Default::default()
        }
    }
}

impl Component for ParticleSystemRenderer {
    crate::component_base!(ParticleSystemRenderer, 0);
    fn awake(self: Gc<Self>) {
        RENDERERS.with(|s| s.borrow_mut().push(self.downgrade()));
    }
    fn clone_box(&self) -> Option<Box<dyn Component>> { Some(Box::new(self.clone())) }
}

impl ParticleSystemRenderer {
    /// From a `ParticleSystemRenderer:` body; `materials` are m_Materials resolved by the caller
    /// (index 0 = particle material, 1 = trail material), `mesh` the resolved m_Mesh.
    pub fn from_yaml(b: &Node, materials: Vec<Option<Gc<Material>>>, mesh: Option<Gc<Mesh>>) -> ParticleSystemRenderer {
        let mut m = materials.into_iter();
        ParticleSystemRenderer {
            base: Base { enabled: b.at("m_Enabled").bool(), ..Base::default() },
            render_mode: match b.at("m_RenderMode").i32() {
                1 => RenderMode::Stretch,
                2 => RenderMode::HorizontalBillboard,
                3 => RenderMode::VerticalBillboard,
                4 => RenderMode::Mesh,
                5 => RenderMode::None,
                _ => RenderMode::Billboard,
            },
            alignment: match b.at("m_RenderAlignment").i32() {
                1 => RenderAlignment::World,
                2 => RenderAlignment::Local,
                3 => RenderAlignment::Facing,
                4 => RenderAlignment::Velocity,
                _ => RenderAlignment::View,
            },
            length_scale: b.at("m_LengthScale").f32_or(2.0),
            velocity_scale: b.at("m_VelocityScale").f32(),
            camera_velocity_scale: b.at("m_CameraVelocityScale").f32(),
            pivot: Vec3::from_array(b.at("m_Pivot").vec3()),
            min_particle_size: b.at("m_MinParticleSize").f32(),
            max_particle_size: b.at("m_MaxParticleSize").f32_or(0.5),
            flip: Vec3::from_array(b.at("m_Flip").vec3()),
            mesh,
            material: m.next().flatten(),
            trail_material: m.next().flatten(),
            sort_mode: b.at("m_SortMode").i32(),
            sorting_fudge: b.at("m_SortingFudge").f32(),
            ..Default::default()
        }
    }
}

/// What the render pass knows about the camera.
#[derive(Clone, Copy, Debug)]
pub struct ViewCtx {
    pub pos: Vec3,
    pub rot: Quat,
    /// Vertical field of view, degrees.
    pub fov: f32,
    pub aspect: f32,
    /// Orthographic size (half the view height) of an orthographic camera; 0 for a perspective one.
    pub ortho_size: f32,
    pub culling_mask: u32,
    /// Camera index this frame (each gets its own host meshes).
    pub slot: usize,
}

/// One particle system's (or its trails') CPU-built batch for a camera.
pub struct Prepared {
    /// World centre of the batch (render.rs sorts it with the transparent meshes).
    pub center: Vec3,
    dist: f32,
    pub opaque: bool,
    mesh: u32,
    mat: Gc<Material>,
}

fn push_quad(verts: &mut Vec<Vertex>, idx: &mut Vec<u32>, c: [Vec3; 4], n: Vec3, uv: [f32; 4], col: Vec4) {
    let b = verts.len() as u32;
    let uvs = [[uv[0], uv[1]], [uv[0], uv[3]], [uv[2], uv[3]], [uv[2], uv[1]]];
    for k in 0..4 {
        verts.push(Vertex { pos: c[k].to_array(), normal: n.to_array(), uv: uvs[k], color: col.to_array() });
    }
    // BL, TL, TR, BR: clockwise on screen = front face in the host's convention.
    idx.extend_from_slice(&[b, b + 1, b + 2, b, b + 2, b + 3]);
}

/// Host meshes rebuilt every frame, one per camera slot (a draw list is executed after all cameras are
/// built, so two cameras must not share one). Freed on drop.
#[derive(Default)]
pub struct DynMeshes {
    ids: Vec<u32>,
}

impl DynMeshes {
    pub fn upload(&mut self, slot: usize, verts: &[Vertex], idx: &[u32]) -> u32 {
        if self.ids.len() <= slot { self.ids.resize(slot + 1, 0); }
        let id = host::mesh_update(self.ids[slot], verts, idx);
        self.ids[slot] = id;
        id
    }
}

impl Drop for DynMeshes {
    fn drop(&mut self) { for id in self.ids.drain(..) { host::mesh_free(id); } }
}

impl ParticleSystemRenderer {
    /// Builds this frame's particle batch (world space) into the reused buffers. Returns the bounds centre.
    fn build(&mut self, ps: &ParticleSystem, go: &GameObject, v: &ViewCtx) -> Option<Vec3> {
        self.verts.clear();
        self.idx.clear();
        if ps.particles.is_empty() || self.render_mode == RenderMode::None { return None; }
        let t = &go.transform;
        let world = ps.main.simulation_space == SimulationSpace::World;
        let (epos, erot) = (t.position(), t.rotation());
        let to_world = |p: Vec3| if world { p } else { epos + erot * p };
        let vel_world = |d: Vec3| if world { d } else { erot * d };
        let size_k = ps.size_scale(go);
        let cam_right = v.rot * Vec3::X;
        let cam_up = v.rot * Vec3::Y;
        let cam_fwd = v.rot * Vec3::Z;
        let tan_half = (v.fov.to_radians() * 0.5).tan();
        let mut center = Vec3::ZERO;
        let mesh_src = if self.render_mode == RenderMode::Mesh { self.mesh.clone() } else { None };
        if self.render_mode == RenderMode::Mesh && mesh_src.is_none() { return None; }
        // Draw order (sort mode): back to front by camera distance, or by age.
        let mut order: Vec<usize> = (0..ps.particles.len()).collect();
        match self.sort_mode {
            1 => {
                let d: Vec<f32> = ps.particles.iter().map(|p| (to_world(p.position) - v.pos).length_squared()).collect();
                order.sort_by(|&a, &b| d[b].partial_cmp(&d[a]).unwrap_or(core::cmp::Ordering::Equal));
            }
            // Oldest in front = drawn last: youngest (least lived) first.
            2 => order.sort_by(|&a, &b| {
                let age = |i: usize| ps.particles[i].start_lifetime - ps.particles[i].remaining_lifetime;
                age(a).partial_cmp(&age(b)).unwrap_or(core::cmp::Ordering::Equal)
            }),
            3 => order.sort_by(|&a, &b| {
                let age = |i: usize| ps.particles[i].start_lifetime - ps.particles[i].remaining_lifetime;
                age(b).partial_cmp(&age(a)).unwrap_or(core::cmp::Ordering::Equal)
            }),
            _ => {}
        }
        for &pi in &order {
            let p = &ps.particles[pi];
            let wp = to_world(p.position);
            center += wp;
            let mut size = ps.current_size3d(p) * size_k;
            let col = ps.current_color(p);
            let uv = ps.uv_rect(p);
            // Max/min particle size: a fraction of the viewport height at this depth.
            if self.render_mode != RenderMode::Mesh {
                let depth = (wp - v.pos).dot(cam_fwd).max(1e-3);
                // An orthographic camera sees 2 * orthographicSize at every depth (every BTB2 stage camera is one:
                // with the perspective formula the fire alarm's rain streaks were clamped to almost nothing).
                let view_h = if v.ortho_size > 0.0 { 2.0 * v.ortho_size } else { 2.0 * depth * tan_half };
                let m = size.x.max(size.y);
                let maxs = self.max_particle_size * view_h;
                let mins = self.min_particle_size * view_h;
                if m > maxs && m > 0.0 { size *= maxs / m; } else if m < mins && m > 0.0 { size *= mins / m; }
            }
            let piv = self.pivot;
            match self.render_mode {
                RenderMode::Billboard | RenderMode::HorizontalBillboard | RenderMode::VerticalBillboard => {
                    let (right, up, n) = match (self.render_mode, self.alignment) {
                        (RenderMode::HorizontalBillboard, _) => (Vec3::X, Vec3::Z, Vec3::Y),
                        (RenderMode::VerticalBillboard, _) => {
                            let f = Vec3::new(cam_fwd.x, 0.0, cam_fwd.z).normalize_or_zero();
                            (Vec3::Y.cross(f).normalize_or_zero(), Vec3::Y, -f)
                        }
                        (_, RenderAlignment::View) => (cam_right, cam_up, -cam_fwd),
                        (_, RenderAlignment::Facing) => {
                            let f = (wp - v.pos).normalize_or_zero();
                            let r = cam_up.cross(f).normalize_or_zero();
                            (r, f.cross(r), -f)
                        }
                        (_, RenderAlignment::Velocity) => {
                            let f = vel_world(p.velocity).normalize_or_zero();
                            let q = if f == Vec3::ZERO { v.rot } else { umath3::look_rotation(f, Vec3::Y) };
                            (q * Vec3::X, q * Vec3::Y, -(q * Vec3::Z))
                        }
                        (_, RenderAlignment::World) => {
                            let q = umath3::euler(p.rotation3d);
                            (q * Vec3::X, q * Vec3::Y, -(q * Vec3::Z))
                        }
                        (_, RenderAlignment::Local) => {
                            let q = erot * umath3::euler(p.rotation3d);
                            (q * Vec3::X, q * Vec3::Y, -(q * Vec3::Z))
                        }
                    };
                    // View/facing/velocity: spin around the normal by the particle's z rotation (clockwise).
                    let spin = matches!(self.alignment, RenderAlignment::View | RenderAlignment::Facing | RenderAlignment::Velocity)
                        || matches!(self.render_mode, RenderMode::HorizontalBillboard | RenderMode::VerticalBillboard);
                    let (sn, cs) = if spin { (-p.rotation3d.z * DEG2RAD).sin_cos() } else { (0.0, 1.0) };
                    let (r2, u2) = (right * cs + up * sn, up * cs - right * sn);
                    let hx = size.x;
                    let hy = if ps.main.start_size_3d { size.y } else { size.x };
                    let corner = |x: f32, y: f32| wp + r2 * ((x - piv.x) * hx) + u2 * ((y - piv.y) * hy);
                    let c = [corner(-0.5, -0.5), corner(-0.5, 0.5), corner(0.5, 0.5), corner(0.5, -0.5)];
                    push_quad(&mut self.verts, &mut self.idx, c, n, uv, col);
                }
                RenderMode::Stretch => {
                    let vw = vel_world(p.velocity);
                    let speed = vw.length();
                    let dir = if speed > 1e-6 { vw / speed } else { cam_up };
                    let to_cam = if v.ortho_size > 0.0 { -cam_fwd } else { (v.pos - wp).normalize_or_zero() };
                    let side = dir.cross(to_cam).normalize_or_zero();
                    let side = if side == Vec3::ZERO { cam_right } else { side };
                    let width = size.x;
                    let len_base = if ps.main.start_size_3d { size.y } else { size.x };
                    let len = len_base * self.length_scale + speed * self.velocity_scale;
                    // Centred on the particle; u runs along the stretch.
                    let corner = |a: f32, s: f32| wp + dir * ((a - piv.y) * len) + side * ((s - piv.x) * width);
                    let c = [corner(-0.5, -0.5), corner(-0.5, 0.5), corner(0.5, 0.5), corner(0.5, -0.5)];
                    let uvr = [uv[0], uv[1], uv[2], uv[3]];
                    push_quad(&mut self.verts, &mut self.idx, c, to_cam, uvr, col);
                }
                RenderMode::Mesh => {
                    let mesh = mesh_src.as_ref().unwrap();
                    let q = match self.alignment {
                        RenderAlignment::View => v.rot * umath3::euler(p.rotation3d),
                        RenderAlignment::Local => erot * umath3::euler(p.rotation3d),
                        _ => umath3::euler(p.rotation3d),
                    };
                    let base = self.verts.len() as u32;
                    for (i, mv) in mesh.vertices.iter().enumerate() {
                        let n = mesh.normals.get(i).copied().unwrap_or(Vec3::Y);
                        let uvm = mesh.uv.get(i).copied().unwrap_or([0.0, 0.0]);
                        self.verts.push(Vertex {
                            pos: (wp + q * ((*mv - piv) * size)).to_array(),
                            normal: (q * n).to_array(),
                            uv: uvm,
                            color: (col * mesh.colors.get(i).copied().unwrap_or(Vec4::ONE)).to_array(),
                        });
                    }
                    for sm in &mesh.submeshes {
                        self.idx.extend(sm.iter().map(|i| base + i));
                    }
                }
                RenderMode::None => {}
            }
        }
        Some(center / ps.particles.len() as f32)
    }

    /// Trail ribbons for every particle (camera facing).
    fn build_trails(&mut self, ps: &ParticleSystem, go: &GameObject, v: &ViewCtx) -> Option<Vec3> {
        self.verts.clear();
        self.idx.clear();
        let tr = &ps.trails;
        if !tr.enabled || ps.particles.is_empty() { return None; }
        let world = ps.main.simulation_space == SimulationSpace::World;
        let t = &go.transform;
        let (epos, erot) = (t.position(), t.rotation());
        let size_k = ps.size_scale(go);
        let mut center = Vec3::ZERO;
        let mut n_pts = 0usize;
        for (i, p) in ps.particles.iter().enumerate() {
            let Some(pts) = ps.trail_pts.get(i) else { continue };
            if pts.is_empty() { continue; }
            let head = if world { p.position } else { epos + erot * p.position };
            let life = (tr.lifetime.evaluate(p.normalized_age(), rnd(p.random_seed, S_TRAIL)) * p.start_lifetime).max(1e-4);
            let pcol = if tr.inherit_particle_color { ps.current_color(p) } else { Vec4::ONE };
            let lcol = tr.color_over_lifetime.evaluate(p.normalized_age(), rnd(p.random_seed, S_TRAIL + 1));
            let width0 = if tr.size_affects_width { ps.current_size3d(p).x * size_k } else { 1.0 };
            // Points from the head (particle) back to the tail.
            let count = pts.len() + 1;
            if count < 2 { continue; }
            let base = self.verts.len() as u32;
            let at = |k: usize| -> (Vec3, f32) {
                if k == 0 { (head, ps.clock) } else { let q = pts[pts.len() - k]; (q.pos, q.t) }
            };
            let total_len: f32 = (1..count).map(|k| (at(k).0 - at(k - 1).0).length()).sum::<f32>().max(1e-5);
            let mut run = 0.0;
            for k in 0..count {
                let (pos, tk) = at(k);
                if k > 0 { run += (pos - at(k - 1).0).length(); }
                // Width/colour over trail run over the trail's current length (0 = particle, 1 = tail end).
                let _ = (tk, life);
                let age_t = (run / total_len).clamp(0.0, 1.0);
                let tan = if k + 1 < count { at(k).0 - at(k + 1).0 } else { at(k - 1).0 - at(k).0 };
                let to_cam = (v.pos - pos).normalize_or_zero();
                // (to_cam x tan: with tan pointing at the head this winds the strip clockwise = front.)
                let side = to_cam.cross(tan).normalize_or_zero();
                let w = width0 * tr.width_over_trail.evaluate(age_t, rnd(p.random_seed, S_TRAIL + 2)) * 0.5;
                let col = pcol * lcol * tr.color_over_trail.evaluate(age_t, rnd(p.random_seed, S_TRAIL + 3));
                let u = if tr.texture_mode == 1 { run } else { run / total_len };
                self.verts.push(Vertex { pos: (pos - side * w).to_array(), normal: to_cam.to_array(), uv: [u, 0.0], color: col.to_array() });
                self.verts.push(Vertex { pos: (pos + side * w).to_array(), normal: to_cam.to_array(), uv: [u, 1.0], color: col.to_array() });
                center += pos;
                n_pts += 1;
            }
            for k in 0..(count as u32 - 1) {
                let a = base + k * 2;
                self.idx.extend_from_slice(&[a, a + 1, a + 3, a, a + 3, a + 2]);
            }
        }
        if n_pts == 0 { None } else { Some(center / n_pts as f32) }
    }
}

/// Registered renderers still alive.
pub fn renderers() -> Vec<Gc<ParticleSystemRenderer>> {
    RENDERERS.with(|s| {
        let mut v = s.borrow_mut();
        v.retain(|w| w.upgrade().map(|g| !g.base.destroyed).unwrap_or(false));
        v.iter().filter_map(|w| w.upgrade()).collect()
    })
}

fn model_identity() -> [f32; 12] { [1.0, 0.0, 0.0, 0.0, 0.0, 1.0, 0.0, 0.0, 0.0, 0.0, 1.0, 0.0] }

/// Draws every visible particle system for one camera: opaque batches first, then transparent ones
/// back to front. Called by render::render_frame after the camera's mesh renderers.
/// This camera's particle batches, unsorted (render.rs sorts them with the camera's transparent meshes).
pub fn prepare_camera(v: &ViewCtx) -> Vec<Prepared> {
    let mut list: Vec<Prepared> = Vec::new();
    for r in renderers() {
        if !r.base.enabled || r.force_rendering_off { continue; }
        let Some(go) = r.base.game_object.upgrade() else { continue };
        if !go.active_in_hierarchy() { continue; }
        if (1u32 << (go.layer as u32 & 31)) & v.culling_mask == 0 { continue; }
        let Some(ps) = go.get_component::<ParticleSystem>() else { continue };
        if !ps.base.enabled || ps.particles.is_empty() { continue; }
        let rm = r.m();
        if let Some(mat) = rm.material.clone() {
            if let Some(c) = rm.build(&ps, &go, v) {
                let id = rm.host_meshes.upload(v.slot, &rm.verts, &rm.idx);
                list.push(Prepared { center: c, dist: (c - v.pos).length() + rm.sorting_fudge, opaque: mat.blend == Blend::Opaque, mesh: id, mat });
            }
        }
        if ps.trails.enabled {
            if let Some(mat) = rm.trail_material.clone() {
                if let Some(c) = rm.build_trails(&ps, &go, v) {
                    let id = rm.trail_meshes.upload(v.slot, &rm.verts, &rm.idx);
                    list.push(Prepared { center: c, dist: (c - v.pos).length() + rm.sorting_fudge, opaque: mat.blend == Blend::Opaque, mesh: id, mat });
                }
            }
        }
    }
    list
}

/// Draws one prepared batch.
pub fn draw_prepared(cmds: &mut Cmds, d: &Prepared) {
    let m = model_identity();
    let tex: Vec<u32> = d.mat.textures.iter().map(|t| t.as_ref().map(|t| t.m().gpu_id()).unwrap_or(0)).collect();
    cmds.draw(d.mesh, d.mat.shader, d.mat.state(), &m, &d.mat.params, &tex);
}

/// All of this camera's particle batches on their own (opaque first, then back to front).
pub fn render_camera(cmds: &mut Cmds, v: &ViewCtx) {
    let mut list = prepare_camera(v);
    list.sort_by(|a, b| b.opaque.cmp(&a.opaque).then(b.dist.partial_cmp(&a.dist).unwrap_or(core::cmp::Ordering::Equal)));
    for d in &list { draw_prepared(cmds, d); }
}

// ---------------------------------------------------------------- materials + builtin meshes

/// A material for Unity's built-in "Particles/Standard Unlit" (fileID 211) and "Particles/Standard
/// Surface" (210) from its `Material:` body. Shader params (render::shader::PARTICLE): [0] _Color,
/// [1] (colour mode 0 multiply / 1 additive, lit, fog 0 off / 1 colour / 2 to black, alpha cutoff),
/// [2] _ColorAddSubDiff.
pub fn particle_material_from_yaml(b: &Node, main_tex: Option<Gc<Texture>>) -> Material {
    let props = b.at("m_SavedProperties");
    let fl = |k: &str, d: f32| props.at("m_Floats").at(k).f32_or(d);
    let color = Vec4::from_array(match props.at("m_Colors").at("_Color") {
        Node::Scalar(_) => [1.0; 4],
        n => n.color(),
    });
    let add_sub = Vec4::from_array(props.at("m_Colors").at("_ColorAddSubDiff").color());
    let mode = fl("_Mode", 0.0) as i32;
    let blend = match mode {
        2 | 3 => Blend::Alpha,
        4 => Blend::Add,
        5 => Blend::Sub,
        6 => Blend::Mul,
        _ => Blend::Opaque,
    };
    let lit = b.at("m_Shader.fileID").i64() == 210 || fl("_LightingEnabled", 0.0) > 0.5;
    let mut m = Material {
        name: b.at("m_Name").str().to_string(),
        shader: super::render::shader::PARTICLE,
        blend,
        cull: fl("_Cull", 2.0) as u32,
        depth_write: fl("_ZWrite", 0.0) > 0.5 || mode <= 1,
        render_queue: b.at("m_CustomRenderQueue").i32(),
        ..Default::default()
    };
    m.slots = &[("_Color", 0), ("_ColorAddSubDiff", 2)];
    m.params[0] = color.to_array();
    let fog = match blend { Blend::Add | Blend::Sub => 2.0, _ => 1.0 };
    let cutoff = if mode == 1 { fl("_Cutoff", 0.5) } else { 0.0 };
    m.params[1] = [fl("_ColorMode", 0.0), lit as i32 as f32, fog, cutoff];
    m.params[2] = add_sub.to_array();
    m.textures[0] = main_tex;
    m
}

/// Unity's built-in meshes referenced by fileID (guid 0000000000000000e000000000000000).
pub fn builtin_mesh(file_id: i64) -> Option<Gc<Mesh>> {
    match file_id {
        10202 => Some(cube_mesh()),
        10207 => Some(sphere_mesh(24, 16)),
        10210 => Some(quad_mesh()),
        // PORT: Cylinder / Capsule / Plane (BTB2's custom boss face is a built-in Plane) share
        // GameObject.CreatePrimitive's meshes.
        10206 => Some(super::builtin::primitive_mesh(super::builtin::PrimitiveType::Cylinder)),
        10208 => Some(super::builtin::primitive_mesh(super::builtin::PrimitiveType::Capsule)),
        10209 => Some(super::builtin::primitive_mesh(super::builtin::PrimitiveType::Plane)),
        _ => None,
    }
}

pub fn cube_mesh() -> Gc<Mesh> {
    let m = Mesh::new();
    {
        let mm = m.m();
        let faces = [(Vec3::X, Vec3::Y), (-Vec3::X, Vec3::Y), (Vec3::Y, Vec3::Z), (-Vec3::Y, Vec3::Z), (Vec3::Z, Vec3::Y), (-Vec3::Z, Vec3::Y)];
        let mut tris = Vec::new();
        for (n, up) in faces {
            let right = up.cross(n);
            let b = mm.vertices.len() as u32;
            for (x, y) in [(-0.5, -0.5), (-0.5, 0.5), (0.5, 0.5), (0.5, -0.5)] {
                mm.vertices.push(n * 0.5 + right * x + up * y);
                mm.normals.push(n);
                mm.uv.push([x + 0.5, y + 0.5]);
            }
            tris.extend_from_slice(&[b, b + 1, b + 2, b, b + 2, b + 3]);
        }
        mm.set_triangles(tris, 0);
        mm.recalculate_bounds();
    }
    m
}

pub fn quad_mesh() -> Gc<Mesh> {
    let m = Mesh::new();
    {
        let mm = m.m();
        for (x, y) in [(-0.5f32, -0.5f32), (-0.5, 0.5), (0.5, 0.5), (0.5, -0.5)] {
            mm.vertices.push(Vec3::new(x, y, 0.0));
            mm.normals.push(-Vec3::Z);
            mm.uv.push([x + 0.5, y + 0.5]);
        }
        mm.set_triangles(vec![0, 1, 2, 0, 2, 3], 0);
        mm.recalculate_bounds();
    }
    m
}

/// UV sphere of diameter 1 (Unity's built-in sphere size).
pub fn sphere_mesh(seg: u32, rings: u32) -> Gc<Mesh> {
    let m = Mesh::new();
    {
        let mm = m.m();
        for r in 0..=rings {
            let phi = core::f32::consts::PI * r as f32 / rings as f32;
            for s in 0..=seg {
                let th = core::f32::consts::TAU * s as f32 / seg as f32;
                let n = Vec3::new(phi.sin() * th.cos(), phi.cos(), phi.sin() * th.sin());
                mm.vertices.push(n * 0.5);
                mm.normals.push(n);
                mm.uv.push([s as f32 / seg as f32, 1.0 - r as f32 / rings as f32]);
            }
        }
        let mut tris = Vec::new();
        for r in 0..rings {
            for s in 0..seg {
                let a = r * (seg + 1) + s;
                let b = a + seg + 1;
                tris.extend_from_slice(&[a, a + 1, b, a + 1, b + 1, b]);
            }
        }
        mm.set_triangles(tris, 0);
        mm.recalculate_bounds();
    }
    m
}

#[cfg(test)]
mod tests {
    use super::super::curves::AnimationCurve;
    use super::*;

    fn sys() -> ParticleSystem {
        let mut s = ParticleSystem::default();
        s.rng = 12345;
        s
    }

    fn play(s: &mut ParticleSystem) {
        s.restart_state();
    }

    #[test]
    fn rate_over_time_emits_rate_times_duration() {
        let mut s = sys();
        s.main.start_lifetime = 100.0.into();
        s.main.looping = false;
        s.main.duration = 2.0;
        s.emission.rate_over_time = 30.0.into();
        s.shape.enabled = false;
        play(&mut s);
        let em = Emitter::at(Vec3::ZERO);
        for _ in 0..240 { s.step(&em, 1.0 / 60.0); }
        // 30/s over 2 s of emission (non-looping stops at the duration).
        assert!((s.particle_count() as i32 - 60).abs() <= 1, "{}", s.particle_count());
        assert!(!s.is_emitting());
        assert!(s.is_playing());
    }

    #[test]
    fn bursts_cycles_and_loop() {
        let mut s = sys();
        s.main.start_lifetime = 100.0.into();
        s.main.duration = 1.0;
        s.main.looping = true;
        s.emission.rate_over_time = 0.0.into();
        // Like the game's 2-cycle 0.333 s bursts plus a single one at 0.
        s.emission.bursts = vec![Burst { time: 0.0, count: 10.0.into(), cycle_count: 2, repeat_interval: 0.333, probability: 1.0 }, Burst::new(0.5, 3.0)];
        play(&mut s);
        let em = Emitter::at(Vec3::ZERO);
        let step = 1.0 / 60.0;
        s.step(&em, step);
        assert_eq!(s.particle_count(), 10);
        for _ in 0..25 { s.step(&em, step); } // t = 26/60 = 0.433
        assert_eq!(s.particle_count(), 20);
        for _ in 0..10 { s.step(&em, step); } // t = 0.6
        assert_eq!(s.particle_count(), 23);
        for _ in 0..30 { s.step(&em, step); } // t = 1.1 -> second loop's first burst
        assert_eq!(s.particle_count(), 33);
    }

    #[test]
    fn burst_count_two_constants_is_in_range_and_max_particles_caps() {
        let mut s = sys();
        s.main.start_lifetime = 10.0.into();
        s.main.max_particles = 25;
        s.emission.rate_over_time = 0.0.into();
        s.emission.bursts = vec![Burst { time: 0.0, count: MinMaxCurve::two_constants(30.0, 50.0), cycle_count: 1, repeat_interval: 0.01, probability: 1.0 }];
        play(&mut s);
        s.step(&Emitter::at(Vec3::ZERO), 1.0 / 60.0);
        assert_eq!(s.particle_count(), 25);
    }

    #[test]
    fn lifetime_ends_particles_and_system() {
        let mut s = sys();
        s.main.start_lifetime = 0.5.into();
        s.main.looping = false;
        s.main.duration = 0.1;
        s.emission.rate_over_time = 0.0.into();
        s.emission.bursts = vec![Burst::new(0.0, 5.0)];
        play(&mut s);
        let em = Emitter::at(Vec3::ZERO);
        s.step(&em, 0.05);
        assert_eq!(s.particle_count(), 5);
        for _ in 0..12 { s.step(&em, 0.05); }
        assert_eq!(s.particle_count(), 0);
        assert!(!s.is_playing() && s.is_stopped());
    }

    #[test]
    fn rate_over_distance_counts_metres() {
        let mut s = sys();
        s.main.start_lifetime = 100.0.into();
        s.emission.rate_over_time = 0.0.into();
        s.emission.rate_over_distance = 5.0.into();
        s.main.simulation_space = SimulationSpace::World;
        play(&mut s);
        let mut x = 0.0;
        for _ in 0..100 {
            let prev = Vec3::new(x, 0.0, 0.0);
            x += 0.1;
            let em = Emitter { pos: Vec3::new(x, 0.0, 0.0), rot: Quat::IDENTITY, shape_scale: Vec3::ONE, prev_pos: prev };
            s.step(&em, 1.0 / 60.0);
        }
        // 10 m at 5 per metre.
        assert!((s.particle_count() as i32 - 50).abs() <= 1, "{}", s.particle_count());
    }

    #[test]
    fn gravity_and_drag() {
        let mut s = sys();
        s.main.start_lifetime = 10.0.into();
        s.main.start_speed = 0.0.into();
        s.main.gravity_modifier = (-2.0).into(); // the game's fire rises at -2
        s.emission.rate_over_time = 0.0.into();
        s.shape.enabled = false;
        play(&mut s);
        s.emit_one(&Emitter::at(Vec3::ZERO), None, 0.0);
        let em = Emitter::at(Vec3::ZERO);
        for _ in 0..60 { s.step(&em, 1.0 / 60.0); }
        let p = s.particles()[0];
        assert!((p.velocity.y - 19.62).abs() < 0.01, "{:?}", p.velocity);
        // Quadratic drag (multiplyDragByParticleVelocity): v = v0 / (1 + k v0 t).
        let mut s = sys();
        s.main.start_lifetime = 10.0.into();
        s.main.start_speed = 100.0.into();
        s.emission.rate_over_time = 0.0.into();
        s.shape.enabled = false;
        s.limit_velocity_over_lifetime = LimitVelocityOverLifetimeModule { enabled: true, limit: 3600.0.into(), drag: 0.1.into(), multiply_drag_by_particle_velocity: true, ..Default::default() };
        play(&mut s);
        s.emit_one(&em, None, 0.0);
        for _ in 0..60 { s.step(&em, 1.0 / 60.0); }
        let v = s.particles()[0].velocity.length();
        assert!((v - 100.0 / 11.0).abs() < 0.05, "{v}");
    }

    #[test]
    fn emit_params_override_and_get_set_particles() {
        let mut s = sys();
        play(&mut s);
        let em = Emitter::at(Vec3::new(5.0, 0.0, 0.0));
        let p = EmitParams { position: Some(Vec3::new(1.0, 2.0, 3.0)), velocity: Some(Vec3::Y), start_size: Some(4.0), start_lifetime: Some(2.0), start_color: Some(Vec4::new(1.0, 0.0, 0.0, 0.5)), ..Default::default() };
        s.emit_one(&em, Some(&p), 0.0);
        let q = s.particles()[0];
        assert_eq!(q.position, Vec3::new(1.0, 2.0, 3.0));
        assert_eq!(q.velocity, Vec3::Y);
        assert_eq!(q.start_size3d, Vec3::splat(4.0));
        assert_eq!(q.start_lifetime, 2.0);
        assert_eq!(q.start_color, Vec4::new(1.0, 0.0, 0.0, 0.5));
        let mut all = s.get_particles_vec();
        all[0].remaining_lifetime = -1.0; // ElectricSystem kills arcs this way
        s.set_particles(&all);
        assert_eq!(s.particle_count(), 0);
    }

    #[test]
    fn shapes_stay_inside() {
        let mut s = sys();
        s.shape.shape_type = ShapeType::Sphere;
        s.shape.radius = 2.0;
        for _ in 0..500 {
            let (p, d) = s.sample_shape();
            assert!(p.length() <= 2.0001 && (d.length() - 1.0).abs() < 1e-3);
        }
        s.shape.radius_thickness = 0.0;
        for _ in 0..100 {
            let (p, _) = s.sample_shape();
            assert!((p.length() - 2.0).abs() < 1e-3);
        }
        s.shape.shape_type = ShapeType::Hemisphere;
        s.shape.radius_thickness = 1.0;
        for _ in 0..200 { assert!(s.sample_shape().0.z >= 0.0); }
        s.shape.shape_type = ShapeType::Cone;
        s.shape.angle = 25.0;
        for _ in 0..200 {
            let (_, d) = s.sample_shape();
            assert!(umath3::angle(d, Vec3::Z) <= 25.01);
        }
        s.shape.shape_type = ShapeType::Box;
        s.shape.scale = Vec3::new(2.0, 4.0, 6.0);
        for _ in 0..200 {
            let (p, _) = s.sample_shape();
            assert!(p.x.abs() <= 1.0 && p.y.abs() <= 2.0 && p.z.abs() <= 3.0);
        }
    }

    #[test]
    fn size_and_color_over_lifetime() {
        let mut s = sys();
        s.size_over_lifetime = SizeOverLifetimeModule { enabled: true, size: MinMaxCurve::curve(1.0, AnimationCurve::linear(0.0, 1.0, 1.0, 0.0)), ..Default::default() };
        s.color_over_lifetime = ColorOverLifetimeModule {
            enabled: true,
            color: MinMaxGradient::gradient(super::super::curves::Gradient::new(vec![(0.0, [1.0, 0.0, 0.0]), (1.0, [0.0, 0.0, 1.0])], vec![(0.0, 1.0), (1.0, 0.0)])),
        };
        let p = Particle { start_size3d: Vec3::splat(2.0), start_color: Vec4::ONE, start_lifetime: 4.0, remaining_lifetime: 1.0, noise_size: 1.0, ..Default::default() };
        assert!((s.current_size3d(&p).x - 0.5).abs() < 1e-5);
        let c = s.current_color(&p);
        assert!((c.x - 0.25).abs() < 1e-5 && (c.z - 0.75).abs() < 1e-5 && (c.w - 0.25).abs() < 1e-5);
    }

    #[test]
    fn random_two_constants_stable_per_particle() {
        let mut s = sys();
        s.main.start_lifetime = MinMaxCurve::two_constants(1.0, 3.0);
        s.main.start_size = MinMaxCurve::two_constants(6.0, 12.0);
        play(&mut s);
        let em = Emitter::at(Vec3::ZERO);
        for _ in 0..400 { s.emit_one(&em, None, 0.0); }
        let (mut lo, mut hi) = (f32::MAX, f32::MIN);
        for p in s.particles() {
            assert!(p.start_lifetime >= 1.0 && p.start_lifetime <= 3.0);
            assert!(p.start_size3d.x >= 6.0 && p.start_size3d.x <= 12.0);
            lo = lo.min(p.start_size3d.x);
            hi = hi.max(p.start_size3d.x);
        }
        assert!(lo < 6.5 && hi > 11.5, "spread {lo}..{hi}");
        // Same seed -> same values.
        assert_eq!(rnd(77, S_SIZE), rnd(77, S_SIZE));
        assert_ne!(rnd(77, S_SIZE), rnd(78, S_SIZE));
    }

    // ---- Unity 4.x (BTB2 4.5 / BTB1 4.0) serialization and modules

    /// A Unity 4.5 `ParticleSystem:` body as BTB2's prefabs have it (trimmed to what is tested).
    const U4: &str = "--- !u!198 &1
ParticleSystem:
  m_ObjectHideFlags: 0
  lengthInSec: 3
  startDelay: 0.25
  speed: 2
  randomSeed: 0
  looping: 0
  prewarm: 0
  playOnAwake: 1
  moveWithTransform: 1
  InitialModule:
    enabled: 1
    startLifetime:
      scalar: 1.5
      maxCurve:
        serializedVersion: 2
        m_Curve:
        - time: 0
          value: 0.6666667
          inSlope: 0
          outSlope: 0
          tangentMode: 0
        m_PreInfinity: 2
        m_PostInfinity: 2
      minCurve:
        serializedVersion: 2
        m_Curve:
        - time: 0
          value: 1
          inSlope: 0
          outSlope: 0
          tangentMode: 0
        m_PreInfinity: 2
        m_PostInfinity: 2
      minMaxState: 3
    startSpeed:
      scalar: 4
      minMaxState: 0
    startColor:
      minColor:
        serializedVersion: 2
        rgba: 4278222847
      maxColor:
        serializedVersion: 2
        rgba: 4278222847
      minMaxState: 0
    startSize:
      scalar: 2
      minMaxState: 0
    gravityModifier: 0.5
    inheritVelocity: 0.25
    maxNumParticles: 10
  ShapeModule:
    serializedVersion: 2
    enabled: 1
    type: 5
    radius: 0.3
    angle: 25
    length: 5
    boxX: 2
    boxY: 4
    boxZ: 6
    placementMode: 0
    m_Mesh: {fileID: 0}
    randomDirection: 1
  EmissionModule:
    enabled: 1
    m_Type: 0
    rate:
      scalar: 12
      minMaxState: 0
    cnt0: 5
    cnt1: 30
    cnt2: 30
    cnt3: 30
    time0: 0.5
    time1: 0
    time2: 0
    time3: 0
    m_BurstCount: 1
  UVModule:
    enabled: 0
    tilesX: 4
    tilesY: 2
    randomRow: 1
  ClampVelocityModule:
    enabled: 1
    x:
      scalar: 1
      minMaxState: 0
    y:
      scalar: 2
      minMaxState: 0
    z:
      scalar: 3
      minMaxState: 0
    magnitude:
      scalar: 1
      minMaxState: 0
    separateAxis: 1
    inWorldSpace: 0
    dampen: 1
  CollisionModule:
    enabled: 1
    type: 0
    dampen: 0.5
    bounce: 0.8
    energyLossOnCollision: 0.1
    minKillSpeed: 0.2
    particleRadius: 0.01
    collidesWith:
      serializedVersion: 2
      m_Bits: 256
    quality: 0
    voxelSize: 0.5
    collisionMessages: 0
  SubModule:
    enabled: 1
";

    fn u4() -> ParticleSystem {
        let docs = super::super::uyaml::parse_file(U4);
        ParticleSystem::from_yaml(&docs[0].body)
    }

    #[test]
    fn unity4_body_loads_like_unity_4_5() {
        let s = u4();
        // speed (not simulationSpeed); moveWithTransform 1 = local; no scaling mode = Shape.
        assert_eq!(s.main.simulation_speed, 2.0);
        assert_eq!(s.main.simulation_space, SimulationSpace::Local);
        assert_eq!(s.main.scaling_mode, ScalingMode::Shape);
        // Plain floats.
        assert_eq!(s.main.start_delay.evaluate(0.0, 0.7), 0.25);
        assert_eq!(s.main.gravity_modifier.evaluate(0.3, 0.1), 0.5);
        assert_eq!(s.main.inherit_velocity, 0.25);
        // Two constants without minScalar: min = minCurve key * scalar, max = maxCurve key * scalar.
        assert!((s.main.start_lifetime.min_scalar - 1.5).abs() < 1e-5);
        assert!((s.main.start_lifetime.scalar - 1.0).abs() < 1e-5);
        // Packed ColorRGBA32 4278222847 = 0xFF00 7FFF -> r 255, g 127, b 0, a 255.
        let c = s.main.start_color.max_color;
        assert!((c.x - 1.0).abs() < 1e-6 && (c.y - 127.0 / 255.0).abs() < 1e-6 && c.z == 0.0 && c.w == 1.0, "{c:?}");
        // Emission: rate + one burst of 5 at 0.5 s.
        assert_eq!(s.emission.rate_over_time.scalar, 12.0);
        assert_eq!(s.emission.rate_over_distance.scalar, 0.0);
        assert_eq!(s.emission.bursts.len(), 1);
        assert_eq!(s.emission.bursts[0].time, 0.5);
        assert_eq!(s.emission.bursts[0].count.evaluate(0.0, 0.3), 5.0);
        // Shape: box of boxX/Y/Z, random directions, radius a float.
        assert_eq!(s.shape.shape_type, ShapeType::Box);
        assert_eq!(s.shape.scale, Vec3::new(2.0, 4.0, 6.0));
        assert_eq!(s.shape.radius, 0.3);
        assert_eq!(s.shape.random_direction_amount, 1.0);
        assert_eq!(s.texture_sheet_animation.row_mode, 1);
        // Clamp velocity per axis, collision planes, sub emitters on.
        assert!(s.limit_velocity_over_lifetime.enabled && s.limit_velocity_over_lifetime.separate_axes);
        assert_eq!(s.limit_velocity_over_lifetime.limit_z.scalar, 3.0);
        assert!(s.collision.enabled && s.collision.kind == 0);
        assert_eq!(s.collision.collides_with, 256);
        assert_eq!(s.collision.bounce, 0.8);
        assert!(s.sub_emitters.enabled);
        // randomSeed 0 = new seed every play.
        assert!(s.auto_random_seed);
    }

    #[test]
    fn unity4_box_emits_inside_box_size() {
        let mut s = u4();
        s.rng = 99;
        s.main.max_particles = 1000;
        s.main.start_delay = 0.0.into();
        s.main.gravity_modifier = 0.0.into();
        s.limit_velocity_over_lifetime.enabled = false;
        s.collision.enabled = false;
        play(&mut s);
        let em = Emitter::at(Vec3::ZERO);
        for _ in 0..200 { s.emit_one(&em, None, 0.0); }
        let mut seen = Vec3::ZERO;
        for p in s.particles() {
            assert!(p.position.x.abs() <= 1.0 && p.position.y.abs() <= 2.0 && p.position.z.abs() <= 3.0, "{:?}", p.position);
            seen = seen.max(p.position.abs());
            // Random direction: unit vectors times start speed 4.
            assert!((p.velocity.length() - 4.0).abs() < 1e-3);
        }
        assert!(seen.x > 0.8 && seen.y > 1.6 && seen.z > 2.4, "{seen:?}");
    }

    #[test]
    fn unity4_emission_rate_and_burst() {
        let mut s = u4();
        s.rng = 7;
        s.main.max_particles = 1000;
        s.main.start_delay = 0.0.into();
        s.main.simulation_speed = 1.0;
        s.main.start_lifetime = 100.0.into();
        s.limit_velocity_over_lifetime.enabled = false;
        s.collision.enabled = false;
        play(&mut s);
        let em = Emitter::at(Vec3::ZERO);
        for _ in 0..60 { s.step(&em, 1.0 / 60.0); }
        // 12/s for 1 s + the burst of 5 at 0.5 s.
        assert!((s.particle_count() as i32 - 17).abs() <= 1, "{}", s.particle_count());
    }

    #[test]
    fn velocity_module_moves_without_changing_velocity_force_accelerates() {
        let mut s = sys();
        s.main.start_lifetime = 100.0.into();
        s.main.start_speed = 0.0.into();
        s.shape.enabled = false;
        s.velocity_over_lifetime = VelocityOverLifetimeModule { enabled: true, x: 2.0.into(), y: 0.0.into(), z: 0.0.into(), in_world_space: false };
        s.force_over_lifetime = ForceOverLifetimeModule { enabled: true, x: 0.0.into(), y: 3.0.into(), z: 0.0.into(), in_world_space: false, randomize_per_frame: false };
        play(&mut s);
        let em = Emitter::at(Vec3::ZERO);
        s.emit_one(&em, None, 0.0);
        s.st.emitting = false;
        for _ in 0..10 { s.step(&em, 0.1); }
        let p = s.particles()[0];
        assert!((p.velocity.x).abs() < 1e-5, "velocity module must not accumulate: {:?}", p.velocity);
        assert!((p.velocity.y - 3.0).abs() < 1e-4, "{:?}", p.velocity);
        assert!((p.position.x - 2.0).abs() < 1e-4, "{:?}", p.position);
        // Force: v = a t; x = sum over steps of v dt (explicit, v updated first) = 3 * 0.1 * 0.1 * (1+..+10).
        assert!((p.position.y - 1.65).abs() < 1e-3, "{:?}", p.position);
    }

    #[test]
    fn clamp_velocity_per_axis() {
        let mut s = sys();
        s.main.start_lifetime = 100.0.into();
        s.shape.enabled = false;
        s.limit_velocity_over_lifetime = LimitVelocityOverLifetimeModule {
            enabled: true,
            separate_axes: true,
            limit_x: 1.0.into(),
            limit_y: 2.0.into(),
            limit_z: 3.0.into(),
            dampen: 1.0,
            ..Default::default()
        };
        play(&mut s);
        let em = Emitter::at(Vec3::ZERO);
        s.emit_one(&em, Some(&EmitParams { velocity: Some(Vec3::new(-5.0, 1.0, 10.0)), ..Default::default() }), 0.0);
        s.st.emitting = false;
        s.step(&em, 1.0 / 30.0);
        assert_eq!(s.particles()[0].velocity, Vec3::new(-1.0, 1.0, 3.0));
    }

    #[test]
    fn collision_plane_bounces_dampens_and_loses_life() {
        let plane = GameObject::new("plane");
        let mut s = sys();
        s.main.start_lifetime = 10.0.into();
        s.main.simulation_space = SimulationSpace::World;
        s.shape.enabled = false;
        s.collision = CollisionModule { enabled: true, kind: 0, dampen: 0.5, bounce: 0.8, lifetime_loss: 0.1, particle_radius: 0.0, collides_with: u32::MAX, ..Default::default() };
        s.resolve_refs([plane.transform.clone()], [], [], []);
        play(&mut s);
        let em = Emitter::at(Vec3::new(0.0, 0.5, 0.0));
        s.emit_one(&em, Some(&EmitParams { position: Some(Vec3::new(0.0, 0.5, 0.0)), velocity: Some(Vec3::new(1.0, -10.0, 0.0)), ..Default::default() }), 0.0);
        s.st.emitting = false;
        s.step(&em, 0.1);
        let p = s.particles()[0];
        // Hit y = 0 at t = 0.05: tangential 1 * 0.5, normal 10 reflected * 0.8 * 0.5.
        assert!((p.velocity - Vec3::new(0.5, 4.0, 0.0)).length() < 1e-4, "{:?}", p.velocity);
        assert!(p.position.y.abs() < 1e-4 && (p.position.x - 0.05).abs() < 1e-4, "{:?}", p.position);
        // 10 s life - 0.1 step - 0.1 * 10 s.
        assert!((p.remaining_lifetime - 8.9).abs() < 1e-4, "{}", p.remaining_lifetime);
        // min kill speed.
        s.collision.min_kill_speed = 100.0;
        s.emit_one(&em, Some(&EmitParams { position: Some(Vec3::new(0.0, 0.5, 0.0)), velocity: Some(Vec3::new(0.0, -10.0, 0.0)), ..Default::default() }), 0.0);
        s.step(&em, 0.1);
        assert_eq!(s.particle_count(), 1);
    }

    #[test]
    fn birth_and_death_sub_emitters() {
        let parent = Gc::new(sys());
        let mut c = sys();
        c.emission.enabled = false; // like BTB2's blood sub-emitters: the rate still drives the birth emission
        c.emission.rate_over_time = 20.0.into();
        c.main.start_lifetime = 100.0.into();
        c.main.duration = 1.0;
        c.main.looping = true;
        c.main.max_particles = 10_000;
        c.shape.enabled = false;
        let child = Gc::new(c);
        let mut d = sys();
        d.emission.rate_over_time = 0.0.into();
        d.emission.bursts = vec![Burst::new(0.0, 7.0)];
        d.main.start_lifetime = 100.0.into();
        d.main.max_particles = 10_000;
        d.shape.enabled = false;
        let death = Gc::new(d);
        {
            let p = parent.m();
            p.main.start_lifetime = 0.5.into();
            p.main.max_particles = 10;
            p.shape.enabled = false;
            p.sub_emitters.enabled = true;
            p.resolve_refs([], [child.clone()], [], [death.clone()]);
            p.restart_state();
        }
        assert!(child.is_sub_emitter && death.is_sub_emitter);
        assert_eq!(child.main.simulation_space, SimulationSpace::World);
        let em = Emitter::at(Vec3::ZERO);
        parent.m().emit_one(&em, None, 0.0);
        parent.m().st.emitting = false;
        for _ in 0..10 {
            parent.m().step(&em, 0.1);
            parent.flush_sub_emitters();
        }
        // 0.5 s of life at 20/s from the birth sub-emitter; then one death burst of 7.
        assert!((8..=10).contains(&child.particle_count()), "{}", child.particle_count());
        assert_eq!(death.particle_count(), 7);
        // A sub-emitter never emits on its own.
        let c = child.m();
        let n = c.particle_count();
        c.restart_state();
        c.emission.enabled = true;
        c.step(&Emitter::at(Vec3::ZERO), 1.0);
        assert_eq!(c.particle_count(), n);
    }

    #[test]
    fn size_by_speed_and_unity4_api() {
        let mut s = sys();
        s.size_by_speed = SizeBySpeedModule { enabled: true, size: MinMaxCurve::curve(1.0, AnimationCurve::linear(0.0, 1.0, 1.0, 3.0)), range: Vec2::new(0.0, 10.0) };
        let p = Particle { velocity: Vec3::new(5.0, 0.0, 0.0), start_size3d: Vec3::ONE, noise_size: 1.0, start_lifetime: 1.0, remaining_lifetime: 1.0, ..Default::default() };
        assert!((s.current_size3d(&p).x - 2.0).abs() < 1e-4);
        s.set_enable_emission(false);
        assert!(!s.enable_emission());
        s.set_emission_rate(33.0);
        assert_eq!(s.emission_rate(), 33.0);
        assert_eq!(s.emission.rate_over_time.evaluate(0.0, 0.9), 33.0);
        s.set_start_size(4.0);
        assert_eq!(s.main.start_size.evaluate(0.0, 0.1), 4.0);
        s.set_playback_speed(0.5);
        assert_eq!(s.playback_speed(), 0.5);
    }
}
