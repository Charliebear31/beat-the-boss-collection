//! Unity 4 legacy particles: ParticleEmitter (EllipsoidParticleEmitter, class 15), ParticleAnimator (12) and
//! ParticleRenderer (26). BTB1 has 374 of each in its prefabs/scene (weapon effects: fire, smoke, sparks,
//! rain, snow, blood...); scripts toggle `particleEmitter.emit`, call `Emit()` and rewrite
//! `ParticleAnimator.colorAnimation`.
//!
//! Update: once per frame after LateUpdate (Unity's PostLateUpdate.ParticlesLegacyUpdateAllParticleSystems),
//! skipped when deltaTime is 0. Per system: emission (emitter), then aging / forces / colour / movement /
//! autodestruct (animator; without an animator the particles only age and move). Draw: camera-facing quads
//! built on the CPU per camera, sorted with the other transparent renderers (render.rs draw_camera).
//!
//! What is exact and what is not: the serialized fields, their defaults, the property semantics the Unity 4
//! manual documents (emission counts per second, one-shot bursts, energy, size, rotation, world/local
//! simulation, colour animation over 5 keys, damping, forces, rotation axes, size grow, autodestruct, the 5
//! render modes, max particle size relative to the view, UV tile animation) follow Unity. Unity's own C++
//! (ParticleEmitter.cpp & co.) is not available, so the internal details below carry `// PORT:` notes:
//! the order of the internal random draws (Unity uses its own generator, separate from UnityEngine.Random,
//! so the game's random sequence is not affected), sub-frame spreading of continuous emission, the
//! growth formula of sizeGrow, and the exact quad layout of stretched particles.

use super::assets::{LoadCtx, LoadFields, Value};
use super::gc::{Gc, WeakGc};
use super::host::{Cmds, Vertex};
use super::particles::{DynMeshes, ViewCtx};
use super::random::UnityRandom;
use super::render::{Blend, Material};
use super::scene::{Base, Component, GameObject};
use glam::{Mat4, Quat, Vec3, Vec4};
use std::cell::RefCell;

/// UnityEngine.Particle (legacy). Rotation and angular velocity in degrees, like the C# struct.
#[derive(Clone, Copy, Debug, PartialEq)]
pub struct LegacyParticle {
    pub position: Vec3,
    pub velocity: Vec3,
    pub energy: f32,
    pub start_energy: f32,
    pub size: f32,
    pub rotation: f32,
    pub angular_velocity: f32,
    pub color: Vec4,
}

impl Default for LegacyParticle {
    fn default() -> Self {
        LegacyParticle {
            position: Vec3::ZERO,
            velocity: Vec3::ZERO,
            energy: 0.0,
            start_energy: 0.0,
            size: 0.0,
            rotation: 0.0,
            angular_velocity: 0.0,
            color: Vec4::ONE,
        }
    }
}

/// Unity's legacy particle cap per emitter (kMaxParticleCount).
pub const MAX_PARTICLES: usize = 16000;

thread_local! {
    // PORT: Unity's legacy emitters draw from one internal generator (not UnityEngine.Random); its seed is
    // not known, so this is a xorshift128 (Unity's Rand) with a fixed seed.
    static RNG: RefCell<UnityRandom> = RefCell::new(UnityRandom::new(5));
    static EMITTERS: RefCell<Vec<WeakGc<ParticleEmitter>>> = const { RefCell::new(Vec::new()) };
    static RENDERERS: RefCell<Vec<WeakGc<ParticleRenderer>>> = const { RefCell::new(Vec::new()) };
    /// Camera position per camera slot last frame (cameraVelocityScale).
    static CAM_PREV: RefCell<Vec<Option<Vec3>>> = const { RefCell::new(Vec::new()) };
}

fn rnd01() -> f32 { RNG.with(|r| r.borrow_mut().value()) }
/// Unity's RangedRandom(min, max).
fn ranged(min: f32, max: f32) -> f32 { let v = rnd01(); min + (max - min) * v }
fn rnd_cube(e: Vec3) -> Vec3 { Vec3::new(ranged(-e.x, e.x), ranged(-e.y, e.y), ranged(-e.z, e.z)) }
fn rnd_inside_unit_sphere() -> Vec3 { RNG.with(|r| r.borrow_mut().inside_unit_sphere()) }
fn rnd_on_unit_sphere() -> Vec3 { RNG.with(|r| r.borrow_mut().on_unit_sphere()) }

/// Reseeds the legacy particle generator (tests / deterministic recordings).
pub fn seed_random(seed: i32) { RNG.with(|r| r.borrow_mut().init_state(seed)) }

/// Unity's RoundfToInt (round half away from zero).
fn round_to_int(v: f32) -> i32 { if v >= 0.0 { (v + 0.5).floor() as i32 } else { (v - 0.5).ceil() as i32 } }

/// The emitter's transform as the simulation needs it (world position, rotation, local-to-world matrix).
#[derive(Clone, Copy, Debug)]
pub struct EmitterXf {
    pub pos: Vec3,
    pub rot: Quat,
    pub l2w: Mat4,
}

impl EmitterXf {
    pub fn identity() -> Self { EmitterXf { pos: Vec3::ZERO, rot: Quat::IDENTITY, l2w: Mat4::IDENTITY } }
    pub fn of(go: &GameObject) -> Self {
        let t = &go.transform;
        EmitterXf { pos: t.position(), rot: t.rotation(), l2w: t.local_to_world() }
    }
}

/// A packed Unity 4 ColorRGBA32 (`rgba: <u32>`, r in the low byte) or a float colour.
fn read_color32(v: &Value) -> Vec4 {
    if v.has("rgba") {
        let b = v.get("rgba").i64() as u32;
        return Vec4::new((b & 255) as f32 / 255.0, (b >> 8 & 255) as f32 / 255.0, (b >> 16 & 255) as f32 / 255.0, (b >> 24 & 255) as f32 / 255.0);
    }
    v.color()
}

/// Colours are stored as ColorRGBA32 by the legacy animator: quantize like Unity does on assignment.
fn quantize(c: Vec4) -> Vec4 {
    let q = |x: f32| (x.clamp(0.0, 1.0) * 255.0 + 0.5).floor() / 255.0;
    Vec4::new(q(c.x), q(c.y), q(c.z), q(c.w))
}

// ---------------------------------------------------------------- ParticleEmitter

/// UnityEngine.ParticleEmitter as an EllipsoidParticleEmitter (the only legacy emitter kind BTB1 has).
/// `unity_compat::ParticleEmitter` is this type.
pub struct ParticleEmitter {
    pub base: Base,
    /// `particleEmitter.emit`.
    pub emit: bool,
    pub min_size: f32,
    pub max_size: f32,
    pub min_energy: f32,
    pub max_energy: f32,
    pub min_emission: f32,
    pub max_emission: f32,
    pub world_velocity: Vec3,
    pub local_velocity: Vec3,
    pub rnd_velocity: Vec3,
    pub emitter_velocity_scale: f32,
    pub tangent_velocity: Vec3,
    /// Degrees per second.
    pub angular_velocity: f32,
    pub rnd_angular_velocity: f32,
    pub rnd_rotation: bool,
    pub use_world_space: bool,
    pub one_shot: bool,
    /// EllipsoidParticleEmitter.ellipsoid (extents of the spawn volume).
    pub ellipsoid: Vec3,
    pub min_emitter_range: f32,
    particles: Vec<LegacyParticle>,
    emission_frac: f32,
    /// Emitter world position at the end of the last update (None = first frame / emission just enabled).
    emitter_pos: Option<Vec3>,
    last_emit: bool,
    ever_emitted: bool,
}

/// Unity's name for the component class (class 15).
pub type EllipsoidParticleEmitter = ParticleEmitter;

impl Default for ParticleEmitter {
    /// `AddComponent<EllipsoidParticleEmitter>()` defaults (Unity 4 inspector defaults).
    fn default() -> Self {
        ParticleEmitter {
            base: Base::default(),
            emit: true,
            min_size: 0.1,
            max_size: 0.1,
            min_energy: 3.0,
            max_energy: 3.0,
            min_emission: 50.0,
            max_emission: 100.0,
            world_velocity: Vec3::ZERO,
            local_velocity: Vec3::ZERO,
            rnd_velocity: Vec3::ZERO,
            emitter_velocity_scale: 0.05,
            tangent_velocity: Vec3::ZERO,
            angular_velocity: 0.0,
            rnd_angular_velocity: 0.0,
            rnd_rotation: false,
            use_world_space: true,
            one_shot: false,
            ellipsoid: Vec3::ONE,
            min_emitter_range: 0.0,
            particles: Vec::new(),
            emission_frac: 0.0,
            emitter_pos: None,
            last_emit: true,
            ever_emitted: false,
        }
    }
}

impl Clone for ParticleEmitter {
    /// Instantiate copy: settings only (Unity does not copy live particles).
    fn clone(&self) -> Self {
        ParticleEmitter {
            base: Base { enabled: self.base.enabled, ..Base::default() },
            emit: self.emit,
            min_size: self.min_size,
            max_size: self.max_size,
            min_energy: self.min_energy,
            max_energy: self.max_energy,
            min_emission: self.min_emission,
            max_emission: self.max_emission,
            world_velocity: self.world_velocity,
            local_velocity: self.local_velocity,
            rnd_velocity: self.rnd_velocity,
            emitter_velocity_scale: self.emitter_velocity_scale,
            tangent_velocity: self.tangent_velocity,
            angular_velocity: self.angular_velocity,
            rnd_angular_velocity: self.rnd_angular_velocity,
            rnd_rotation: self.rnd_rotation,
            use_world_space: self.use_world_space,
            one_shot: self.one_shot,
            ellipsoid: self.ellipsoid,
            min_emitter_range: self.min_emitter_range,
            last_emit: self.emit,
            ..Default::default()
        }
    }
}

impl Component for ParticleEmitter {
    crate::component_base!(ParticleEmitter, 0);
    fn awake(self: Gc<Self>) { EMITTERS.with(|l| l.borrow_mut().push(self.downgrade())); }
    fn clone_box(&self) -> Option<Box<dyn Component>> { Some(Box::new(self.clone())) }
}

impl LoadFields for ParticleEmitter {
    fn load_fields(self: &Gc<Self>, f: &Value, _cx: &LoadCtx) {
        let s = self.m();
        s.emit = f.get("m_Emit").bool();
        s.last_emit = s.emit;
        s.min_size = f.get("minSize").f32();
        s.max_size = f.get("maxSize").f32();
        s.min_energy = f.get("minEnergy").f32();
        s.max_energy = f.get("maxEnergy").f32();
        s.min_emission = f.get("minEmission").f32();
        s.max_emission = f.get("maxEmission").f32();
        s.world_velocity = f.get("worldVelocity").vec3();
        s.local_velocity = f.get("localVelocity").vec3();
        s.rnd_velocity = f.get("rndVelocity").vec3();
        s.emitter_velocity_scale = f.get("emitterVelocityScale").f32();
        s.tangent_velocity = f.get("tangentVelocity").vec3();
        s.angular_velocity = f.get("angularVelocity").f32();
        s.rnd_angular_velocity = f.get("rndAngularVelocity").f32();
        s.rnd_rotation = f.get("rndRotation").bool();
        s.use_world_space = f.get("Simulate in Worldspace?").bool();
        s.one_shot = f.get("m_OneShot").bool();
        if f.has("m_Ellipsoid") { s.ellipsoid = f.get("m_Ellipsoid").vec3(); }
        s.min_emitter_range = f.get("m_MinEmitterRange").f32();
    }
}

impl ParticleEmitter {
    pub fn new() -> Self { Self::default() }

    // ---- C# API

    /// `particleEmitter.particleCount`.
    pub fn particle_count(&self) -> i32 { self.particles.len() as i32 }
    /// `particleEmitter.particles` (a copy, like the C# getter).
    pub fn particles(&self) -> Vec<LegacyParticle> { self.particles.clone() }
    /// The live particles (engine/test access).
    pub fn particles_ref(&self) -> &[LegacyParticle] { &self.particles }
    /// `particleEmitter.particles = array`: replaces the particles (those with energy <= 0 die at the next update).
    pub fn set_particles(&mut self, ps: &[LegacyParticle]) {
        self.particles = ps.iter().copied().take(MAX_PARTICLES).collect();
    }
    /// `particleEmitter.ClearParticles()`.
    pub fn clear_particles(&mut self) { self.particles.clear(); }

    /// `particleEmitter.Emit()`: one burst of a random count between minEmission and maxEmission, from the
    /// emitter's current position (no inherited emitter velocity).
    pub fn emit(self: &Gc<Self>) {
        let n = round_to_int(ranged(self.min_emission, self.max_emission));
        self.emit_count(n);
    }
    /// `particleEmitter.Emit(count)`.
    pub fn emit_count(self: &Gc<Self>, count: i32) {
        let xf = self.xf();
        let s = self.m();
        s.emitter_pos = Some(xf.pos);
        s.emit_n(&xf, count.max(0) as usize, Vec3::ZERO);
    }
    /// `particleEmitter.Emit(pos, velocity, size, energy, color)`.
    pub fn emit_particle(&mut self, pos: Vec3, velocity: Vec3, size: f32, energy: f32, color: Vec4) {
        self.emit_particle_rot(pos, velocity, size, energy, color, 0.0, 0.0);
    }
    /// `particleEmitter.Emit(pos, velocity, size, energy, color, rotation, angularVelocity)`.
    pub fn emit_particle_rot(&mut self, pos: Vec3, velocity: Vec3, size: f32, energy: f32, color: Vec4, rotation: f32, angular_velocity: f32) {
        if self.particles.len() >= MAX_PARTICLES { return; }
        self.particles.push(LegacyParticle { position: pos, velocity, energy, start_energy: energy, size, rotation, angular_velocity, color });
        self.ever_emitted = true;
    }
    /// `particleEmitter.Simulate(deltaTime)`: advances this system by `dt` now.
    pub fn simulate(self: &Gc<Self>, dt: f32) {
        let Some(go) = self.base.game_object.upgrade() else { return };
        let anim = go.get_component::<ParticleAnimator>();
        let destroy = self.m().update(&EmitterXf::of(&go), anim.as_deref(), dt);
        if destroy { super::scene::destroy(&go); }
    }

    fn xf(&self) -> EmitterXf { self.base.game_object.upgrade().map(|g| EmitterXf::of(&g)).unwrap_or_else(EmitterXf::identity) }

    // ---- simulation

    /// One new particle (EllipsoidParticleEmitter::SetupParticle), in the simulation space.
    // PORT: the order of the random draws inside Unity's SetupParticle is not known (energy, position,
    // velocity, size, rotation, angular velocity here); the distributions follow the documented fields.
    fn setup_particle(&self, xf: &EmitterXf, velocity_offset: Vec3) -> LegacyParticle {
        let energy = ranged(self.min_energy, self.max_energy);
        // Spawn point in the ellipsoid (extents = `ellipsoid`), minEmitterRange = empty core.
        let unit = if self.min_emitter_range <= 0.0 {
            rnd_inside_unit_sphere()
        } else {
            rnd_on_unit_sphere() * ranged(self.min_emitter_range.min(1.0), 1.0)
        };
        let local_pos = unit * self.ellipsoid;
        // Tangent velocity: along the ellipsoid surface at the spawn point.
        // PORT: Unity's exact tangent construction is not known (BTB1 has tangentVelocity 0 everywhere).
        let tangent = if self.tangent_velocity != Vec3::ZERO {
            let n = (unit / self.ellipsoid.max(Vec3::splat(1e-6))).normalize_or_zero();
            let t = rnd_cube(self.tangent_velocity);
            t - n * n.dot(t)
        } else {
            Vec3::ZERO
        };
        let rnd = rnd_cube(self.rnd_velocity);
        let size = ranged(self.min_size, self.max_size);
        let rotation = if self.rnd_rotation { rnd01() * 360.0 } else { 0.0 };
        let angular = self.angular_velocity + ranged(-self.rnd_angular_velocity, self.rnd_angular_velocity);
        let (position, velocity) = if self.use_world_space {
            let p = xf.l2w.transform_point3(local_pos);
            let v = xf.rot * (self.local_velocity + tangent) + self.world_velocity + rnd + velocity_offset;
            (p, v)
        } else {
            // Local simulation: positions/velocities relative to the emitter (rotation, no scale).
            let inv = xf.rot.inverse();
            let p = local_pos * xf.l2w.to_scale_rotation_translation().0;
            let v = self.local_velocity + tangent + inv * (self.world_velocity + rnd + velocity_offset);
            (p, v)
        };
        LegacyParticle { position, velocity, energy, start_energy: energy, size, rotation, angular_velocity: angular, color: Vec4::ONE }
    }

    /// Emits `n` particles at once at the current emitter position.
    fn emit_n(&mut self, xf: &EmitterXf, n: usize, velocity_offset: Vec3) {
        let n = n.min(MAX_PARTICLES.saturating_sub(self.particles.len()));
        for _ in 0..n {
            let p = self.setup_particle(xf, velocity_offset);
            self.particles.push(p);
        }
        if n > 0 { self.ever_emitted = true; }
    }

    /// The emission part of a frame (ParticleEmitter::TimedEmit).
    pub fn timed_emit(&mut self, xf: &EmitterXf, dt: f32) {
        let prev = self.emitter_pos.unwrap_or(xf.pos);
        let velocity_offset = if dt > 0.0 { (xf.pos - prev) / dt * self.emitter_velocity_scale } else { Vec3::ZERO };
        if self.one_shot {
            // One shot: the whole burst at once, again only when the previous burst has died out.
            if self.particles.is_empty() {
                let n = round_to_int(ranged(self.min_emission, self.max_emission));
                if n > 0 { self.emit_n(xf, n as usize, velocity_offset); }
            }
        } else {
            let count = ranged(self.min_emission, self.max_emission) * dt + self.emission_frac;
            let n = count.floor().max(0.0);
            self.emission_frac = count - n;
            let n = n as usize;
            let first = self.particles.len();
            self.emit_n(xf, n, velocity_offset);
            // Spread over the frame: particle k is born at fraction f = (k+1)/n of the frame, where the
            // emitter was then; it is pre-rolled by f*dt so the animator's full-frame step leaves it at its true
            // age. PORT: Unity's sub-frame interpolation is reconstructed (it emits continuously along the
            // emitter's path; the exact spacing is not known).
            let made = self.particles.len() - first;
            if made > 0 && self.use_world_space {
                for k in 0..made {
                    let f = (k + 1) as f32 / made as f32;
                    let p = &mut self.particles[first + k];
                    p.position += prev - xf.pos;
                    p.position += (xf.pos - prev) * f;
                    p.position -= p.velocity * (dt * f);
                    p.energy += dt * f;
                }
            } else if made > 0 {
                for k in 0..made {
                    let f = (k + 1) as f32 / made as f32;
                    let p = &mut self.particles[first + k];
                    p.position -= p.velocity * (dt * f);
                    p.energy += dt * f;
                }
            }
        }
    }

    /// One frame of this system: emission (when `emit`), then the animator (or plain aging/movement).
    /// Returns true when the animator's autodestruct asks for the GameObject to go.
    pub fn update(&mut self, xf: &EmitterXf, animator: Option<&ParticleAnimator>, dt: f32) -> bool {
        if dt == 0.0 { return false; }
        if self.emit && !self.last_emit {
            // Unity: switching emission on resets the emitter position (no velocity inherited from the jump).
            self.emitter_pos = None;
            self.emission_frac = 0.0;
        }
        self.last_emit = self.emit;
        if self.emit { self.timed_emit(xf, dt); }
        self.emitter_pos = Some(xf.pos);
        match animator {
            Some(a) => a.update_particles(&mut self.particles, xf, self.use_world_space, dt),
            None => {
                let mut i = 0;
                while i < self.particles.len() {
                    let p = &mut self.particles[i];
                    p.energy -= dt;
                    if p.energy <= 0.0 {
                        self.particles.swap_remove(i);
                        continue;
                    }
                    p.position += p.velocity * dt;
                    p.rotation += p.angular_velocity * dt;
                    i += 1;
                }
            }
        }
        // Autodestruct: once the system has emitted and every particle is gone (a one-shot burst is over,
        // or emission was switched off). PORT: Unity's exact trigger condition is reconstructed.
        if let Some(a) = animator {
            if a.autodestruct && self.ever_emitted && self.particles.is_empty() && (self.one_shot || !self.emit) {
                return true;
            }
        }
        false
    }
}

// ---------------------------------------------------------------- ParticleAnimator

#[derive(Clone)]
pub struct ParticleAnimator {
    pub base: Base,
    pub does_animate_color: bool,
    /// The 5 colours a particle goes through over its life (ColorRGBA32 precision).
    pub color_animation: [Vec4; 5],
    pub world_rotation_axis: Vec3,
    pub local_rotation_axis: Vec3,
    pub size_grow: f32,
    pub rnd_force: Vec3,
    pub force: Vec3,
    pub damping: f32,
    pub autodestruct: bool,
}

impl Default for ParticleAnimator {
    fn default() -> Self {
        ParticleAnimator {
            base: Base::default(),
            does_animate_color: true,
            color_animation: [Vec4::ONE; 5],
            world_rotation_axis: Vec3::ZERO,
            local_rotation_axis: Vec3::ZERO,
            size_grow: 0.0,
            rnd_force: Vec3::ZERO,
            force: Vec3::ZERO,
            damping: 1.0,
            autodestruct: false,
        }
    }
}

impl Component for ParticleAnimator {
    crate::component_base!(ParticleAnimator, 0);
    fn clone_box(&self) -> Option<Box<dyn Component>> {
        Some(Box::new(ParticleAnimator { base: Base { enabled: self.base.enabled, ..Base::default() }, ..self.clone() }))
    }
}

impl LoadFields for ParticleAnimator {
    fn load_fields(self: &Gc<Self>, f: &Value, _cx: &LoadCtx) {
        let s = self.m();
        s.does_animate_color = f.get("Does Animate Color?").bool();
        for i in 0..5 {
            let k = format!("colorAnimation[{i}]");
            if f.has(&k) { s.color_animation[i] = read_color32(f.get(&k)); }
        }
        s.world_rotation_axis = f.get("worldRotationAxis").vec3();
        s.local_rotation_axis = f.get("localRotationAxis").vec3();
        s.size_grow = f.get("sizeGrow").f32();
        s.rnd_force = f.get("rndForce").vec3();
        s.force = f.get("force").vec3();
        s.damping = if f.has("damping") { f.get("damping").f32() } else { 1.0 };
        s.autodestruct = f.get("autodestruct").bool();
    }
}

impl ParticleAnimator {
    /// `particleAnimator.colorAnimation` (a copy of the 5 colours).
    pub fn get_color_animation(&self) -> Vec<Vec4> { self.color_animation.to_vec() }
    /// `particleAnimator.colorAnimation = colors` (Unity takes the first 5; stored as 32-bit colours).
    pub fn set_color_animation(&mut self, colors: &[Vec4]) {
        for (i, c) in colors.iter().take(5).enumerate() { self.color_animation[i] = quantize(*c); }
    }

    /// The colour of a particle at life fraction `t` (0 = born, 1 = dead): linear between the 5 keys.
    pub fn color_at(&self, t: f32) -> Vec4 {
        let x = t.clamp(0.0, 1.0) * 4.0;
        let i = (x.floor() as usize).min(3);
        let f = x - i as f32;
        self.color_animation[i].lerp(self.color_animation[i + 1], f)
    }

    /// ParticleAnimator::UpdateAnimator: ages, kills, colours, applies forces/damping/rotation axes, moves
    /// and grows the particles of one emitter.
    pub fn update_particles(&self, particles: &mut Vec<LegacyParticle>, xf: &EmitterXf, world: bool, dt: f32) {
        // Damping per second: velocity *= damping^dt (1 = none).
        let damp = if self.damping == 1.0 { 1.0 } else { self.damping.max(0.0).powf(dt) };
        // Forces are world space; for a local-space system they are turned into the emitter's frame.
        let inv = xf.rot.inverse();
        let force = if world { self.force } else { inv * self.force } * dt;
        let has_rnd = self.rnd_force != Vec3::ZERO;
        // Rotation axes (radians per second around the emitter position).
        // PORT: the angular unit of the rotation axes (radians/second here) is not documented.
        let (axis, center) = if world {
            (self.world_rotation_axis + xf.rot * self.local_rotation_axis, xf.pos)
        } else {
            (inv * self.world_rotation_axis + self.local_rotation_axis, Vec3::ZERO)
        };
        let speed = axis.length();
        let spin = if speed > 1e-5 { Some(Quat::from_axis_angle(axis / speed, speed * dt)) } else { None };
        // PORT: sizeGrow is applied as a relative growth per second (size += size * sizeGrow * dt).
        let grow = self.size_grow * dt;
        let mut i = 0;
        while i < particles.len() {
            let p = &mut particles[i];
            p.energy -= dt;
            if p.energy <= 0.0 {
                particles.swap_remove(i);
                continue;
            }
            if self.does_animate_color {
                let life = if p.start_energy > 0.0 { 1.0 - p.energy / p.start_energy } else { 1.0 };
                p.color = self.color_at(life);
            }
            if let Some(q) = spin {
                p.position = center + q * (p.position - center);
                p.velocity = q * p.velocity;
            }
            p.velocity *= damp;
            p.velocity += force;
            if has_rnd {
                let r = rnd_cube(self.rnd_force) * dt;
                p.velocity += if world { r } else { inv * r };
            }
            p.position += p.velocity * dt;
            p.rotation += p.angular_velocity * dt;
            p.size += p.size * grow;
            i += 1;
        }
    }
}

// ---------------------------------------------------------------- ParticleRenderer

/// UnityEngine.ParticleRenderMode (Unity 4 values).
#[repr(i32)]
#[derive(Clone, Copy, Debug, PartialEq, Eq, Default)]
pub enum ParticleRenderMode {
    #[default]
    Billboard = 0,
    SortedBillboard = 2,
    Stretch = 3,
    HorizontalBillboard = 4,
    VerticalBillboard = 5,
}

impl ParticleRenderMode {
    pub fn from_i32(v: i32) -> Self {
        match v {
            2 => Self::SortedBillboard,
            3 => Self::Stretch,
            4 => Self::HorizontalBillboard,
            5 => Self::VerticalBillboard,
            _ => Self::Billboard,
        }
    }
}

pub struct ParticleRenderer {
    pub base: Base,
    /// `renderer.sharedMaterials` (each one draws all particles).
    pub materials: Vec<Gc<Material>>,
    pub particle_render_mode: ParticleRenderMode,
    pub length_scale: f32,
    pub velocity_scale: f32,
    pub camera_velocity_scale: f32,
    /// Largest particle size as a fraction of the view height.
    pub max_particle_size: f32,
    pub uv_animation_x_tile: i32,
    pub uv_animation_y_tile: i32,
    pub uv_animation_cycles: f32,
    verts: Vec<Vertex>,
    idx: Vec<u32>,
    host_meshes: DynMeshes,
}

impl Default for ParticleRenderer {
    fn default() -> Self {
        ParticleRenderer {
            base: Base::default(),
            materials: Vec::new(),
            particle_render_mode: ParticleRenderMode::Billboard,
            length_scale: 2.0,
            velocity_scale: 0.0,
            camera_velocity_scale: 0.0,
            max_particle_size: 0.25,
            uv_animation_x_tile: 1,
            uv_animation_y_tile: 1,
            uv_animation_cycles: 1.0,
            verts: Vec::new(),
            idx: Vec::new(),
            host_meshes: DynMeshes::default(),
        }
    }
}

impl Clone for ParticleRenderer {
    fn clone(&self) -> Self {
        ParticleRenderer {
            base: Base { enabled: self.base.enabled, ..Base::default() },
            materials: self.materials.clone(),
            particle_render_mode: self.particle_render_mode,
            length_scale: self.length_scale,
            velocity_scale: self.velocity_scale,
            camera_velocity_scale: self.camera_velocity_scale,
            max_particle_size: self.max_particle_size,
            uv_animation_x_tile: self.uv_animation_x_tile,
            uv_animation_y_tile: self.uv_animation_y_tile,
            uv_animation_cycles: self.uv_animation_cycles,
            ..Default::default()
        }
    }
}

impl Component for ParticleRenderer {
    crate::component_base!(ParticleRenderer, 0);
    fn awake(self: Gc<Self>) { RENDERERS.with(|l| l.borrow_mut().push(self.downgrade())); }
    fn clone_box(&self) -> Option<Box<dyn Component>> { Some(Box::new(self.clone())) }
}

impl LoadFields for ParticleRenderer {
    fn load_fields(self: &Gc<Self>, f: &Value, cx: &LoadCtx) {
        let mats = cx.materials(f.get("m_Materials"));
        let s = self.m();
        s.materials = mats;
        s.particle_render_mode = ParticleRenderMode::from_i32(f.get("m_StretchParticles").i32());
        s.length_scale = if f.has("m_LengthScale") { f.get("m_LengthScale").f32() } else { 2.0 };
        s.velocity_scale = f.get("m_VelocityScale").f32();
        s.camera_velocity_scale = f.get("m_CameraVelocityScale").f32();
        s.max_particle_size = if f.has("m_MaxParticleSize") { f.get("m_MaxParticleSize").f32() } else { 0.25 };
        let uv = f.get("UV Animation");
        if uv.has("x Tile") {
            s.uv_animation_x_tile = uv.get("x Tile").i32();
            s.uv_animation_y_tile = uv.get("y Tile").i32();
            s.uv_animation_cycles = uv.get("cycles").f32();
        }
    }
}

/// What the renderer needs to know about the camera besides `ViewCtx`.
#[derive(Clone, Copy, Debug)]
pub struct CamExtra {
    /// Orthographic size (half view height) of an orthographic camera.
    pub ortho_size: Option<f32>,
    /// Camera velocity (world units per second) for cameraVelocityScale.
    pub velocity: Vec3,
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

impl ParticleRenderer {
    /// UV rect (u0, v0, u1, v1) of a particle at life fraction `life` (UV Animation: xTile x yTile frames,
    /// played `cycles` times over the life, frame 0 = top-left).
    pub fn uv_rect(&self, life: f32) -> [f32; 4] {
        let xt = self.uv_animation_x_tile.max(1);
        let yt = self.uv_animation_y_tile.max(1);
        if xt == 1 && yt == 1 { return [0.0, 0.0, 1.0, 1.0]; }
        let tiles = xt * yt;
        let f = (life.clamp(0.0, 1.0) * self.uv_animation_cycles * tiles as f32).floor() as i32;
        let frame = f.rem_euclid(tiles);
        let (col, row) = (frame % xt, frame / xt);
        let (w, h) = (1.0 / xt as f32, 1.0 / yt as f32);
        let u0 = col as f32 * w;
        let v1 = 1.0 - row as f32 * h;
        [u0, v1 - h, u0 + w, v1]
    }

    /// Builds this frame's quads (world space) for one camera. Returns the bounds centre.
    pub fn build(&mut self, em: &ParticleEmitter, xf: &EmitterXf, v: &ViewCtx, cx: &CamExtra) -> Option<Vec3> {
        self.verts.clear();
        self.idx.clear();
        if em.particles.is_empty() { return None; }
        let world = em.use_world_space;
        let (epos, erot) = (xf.pos, xf.rot);
        let cam_right = v.rot * Vec3::X;
        let cam_up = v.rot * Vec3::Y;
        let cam_fwd = v.rot * Vec3::Z;
        let tan_half = (v.fov.to_radians() * 0.5).tan();
        let mut order: Vec<usize> = (0..em.particles.len()).collect();
        let wpos: Vec<Vec3> = em.particles.iter().map(|p| if world { p.position } else { epos + erot * p.position }).collect();
        if self.particle_render_mode == ParticleRenderMode::SortedBillboard {
            // Back to front along the view.
            order.sort_by(|&a, &b| {
                let da = (wpos[a] - v.pos).dot(cam_fwd);
                let db = (wpos[b] - v.pos).dot(cam_fwd);
                db.partial_cmp(&da).unwrap_or(core::cmp::Ordering::Equal)
            });
        }
        let mut center = Vec3::ZERO;
        for &i in &order {
            let p = &em.particles[i];
            let wp = wpos[i];
            center += wp;
            // Max particle size: a fraction of the view height at the particle's depth.
            let view_h = match cx.ortho_size {
                Some(o) => 2.0 * o,
                None => 2.0 * (wp - v.pos).dot(cam_fwd).max(1e-3) * tan_half,
            };
            let size = p.size.min(self.max_particle_size * view_h);
            let life = if p.start_energy > 0.0 { 1.0 - p.energy / p.start_energy } else { 0.0 };
            let uv = self.uv_rect(life);
            let col = p.color;
            let h = size * 0.5;
            match self.particle_render_mode {
                ParticleRenderMode::Billboard | ParticleRenderMode::SortedBillboard | ParticleRenderMode::HorizontalBillboard | ParticleRenderMode::VerticalBillboard => {
                    let (right, up, n) = match self.particle_render_mode {
                        ParticleRenderMode::HorizontalBillboard => (Vec3::X, Vec3::Z, Vec3::Y),
                        ParticleRenderMode::VerticalBillboard => {
                            let f = Vec3::new(cam_fwd.x, 0.0, cam_fwd.z).normalize_or_zero();
                            (Vec3::Y.cross(f).normalize_or_zero(), Vec3::Y, -f)
                        }
                        _ => (cam_right, cam_up, -cam_fwd),
                    };
                    // PORT: positive rotation turns the quad clockwise on screen (as the engine's Shuriken).
                    let (sn, cs) = (-p.rotation.to_radians()).sin_cos();
                    let (r2, u2) = (right * cs + up * sn, up * cs - right * sn);
                    let corner = |x: f32, y: f32| wp + r2 * (x * h) + u2 * (y * h);
                    let c = [corner(-1.0, -1.0), corner(-1.0, 1.0), corner(1.0, 1.0), corner(1.0, -1.0)];
                    push_quad(&mut self.verts, &mut self.idx, c, n, uv, col);
                }
                ParticleRenderMode::Stretch => {
                    let vel = (if world { p.velocity } else { erot * p.velocity }) - cx.velocity * self.camera_velocity_scale;
                    let sq = vel.length_squared();
                    // Length along the motion: velocityScale * speed + lengthScale * size.
                    let delta = if sq > 1e-12 { vel * (self.velocity_scale + self.length_scale * size / sq.sqrt()) } else { Vec3::ZERO };
                    let view_dir = if cx.ortho_size.is_some() { cam_fwd } else { (wp - v.pos).normalize_or_zero() };
                    let side = view_dir.cross(delta).normalize_or_zero() * h;
                    // PORT: the quad runs from the particle (head, u = 1) back to `position - delta` (tail, u = 0).
                    let tail = wp - delta;
                    let c = [tail - side, tail + side, wp + side, wp - side];
                    let uvq = [uv[0], uv[1], uv[2], uv[3]];
                    let b = self.verts.len() as u32;
                    let n = -view_dir;
                    let uvs = [[uvq[0], uvq[1]], [uvq[0], uvq[3]], [uvq[2], uvq[3]], [uvq[2], uvq[1]]];
                    for k in 0..4 {
                        self.verts.push(Vertex { pos: c[k].to_array(), normal: n.to_array(), uv: uvs[k], color: col.to_array() });
                    }
                    self.idx.extend_from_slice(&[b, b + 1, b + 2, b, b + 2, b + 3]);
                }
            }
        }
        Some(center / em.particles.len() as f32)
    }
}

// ---------------------------------------------------------------- driver

fn live<T: Component>(list: &'static std::thread::LocalKey<RefCell<Vec<WeakGc<T>>>>) -> Vec<Gc<T>> {
    list.with(|s| {
        let mut v = s.borrow_mut();
        v.retain(|w| w.upgrade().map(|g| !g.base().destroyed).unwrap_or(false));
        v.iter().filter_map(|w| w.upgrade()).collect()
    })
}

/// Every live legacy emitter (registered in Awake).
pub fn emitters() -> Vec<Gc<ParticleEmitter>> { live(&EMITTERS) }
/// Every live ParticleRenderer.
pub fn renderers() -> Vec<Gc<ParticleRenderer>> { live(&RENDERERS) }

/// ParticleEmitter::UpdateAllParticleSystems: every enabled emitter on an active object, after LateUpdate.
pub fn update_all() {
    let dt = super::time::delta_time();
    if dt == 0.0 { return; }
    for e in emitters() {
        if !e.base.enabled { continue; }
        let Some(go) = e.base.game_object.upgrade() else { continue };
        if !go.active_in_hierarchy() { continue; }
        let anim = go.get_component::<ParticleAnimator>().filter(|a| !a.base.destroyed);
        let xf = EmitterXf::of(&go);
        let destroy = e.m().update(&xf, anim.as_deref(), dt);
        if let Some(wc) = go.get_component::<WorldParticleCollider>().filter(|c| !c.base.destroyed) {
            let mask = wc.collides_with as i32;
            let s = e.m();
            let world = s.use_world_space;
            wc.collide(&mut s.particles, &xf, world, dt, |a, b| {
                let d = b - a;
                let len = d.length();
                if len <= 1e-6 { return None; }
                super::physics::query::raycast(a, d / len, len, mask, super::physics::query::QueryTriggerInteraction::Ignore).map(|h| LegacyHit { point: h.point, normal: h.normal })
            });
        }
        if destroy { super::scene::destroy(&go); }
    }
}

// ---------------------------------------------------------------- WorldParticleCollider

/// UnityEngine.WorldParticleCollider (class 76): legacy particles of the ParticleEmitter on the same
/// GameObject collide with the physics world. Unity 4 manual: on a hit the particle's velocity is reflected
/// and scaled by `bounceFactor`, it loses `collisionEnergyLoss` seconds of energy (dying at 0 or below), it
/// dies when its speed is under `minKillVelocity`, and with `sendCollisionMessage` OnParticleCollision(other)
/// goes to both GameObjects. Only colliders on `collidesWith` layers are hit.
#[derive(Clone)]
pub struct WorldParticleCollider {
    pub base: Base,
    pub bounce_factor: f32,
    pub collision_energy_loss: f32,
    pub collides_with: u32,
    pub send_collision_message: bool,
    pub min_kill_velocity: f32,
}

impl Default for WorldParticleCollider {
    fn default() -> Self {
        WorldParticleCollider { base: Base::default(), bounce_factor: 0.5, collision_energy_loss: 0.0, collides_with: u32::MAX, send_collision_message: false, min_kill_velocity: 0.0 }
    }
}

impl Component for WorldParticleCollider {
    crate::component_base!(WorldParticleCollider, 0);
    fn clone_box(&self) -> Option<Box<dyn Component>> { Some(Box::new(WorldParticleCollider { base: Base { enabled: self.base.enabled, ..Base::default() }, ..self.clone() })) }
}

impl LoadFields for WorldParticleCollider {
    fn load_fields(self: &Gc<Self>, f: &Value, _cx: &LoadCtx) {
        let s = self.m();
        s.bounce_factor = f.get("m_BounceFactor").f32();
        s.collision_energy_loss = f.get("m_CollisionEnergyLoss").f32();
        s.collides_with = if f.has("m_CollidesWith") { f.get("m_CollidesWith").bits() } else { u32::MAX };
        s.send_collision_message = f.get("m_SendCollisionMessage").bool();
        s.min_kill_velocity = f.get("m_MinKillVelocity").f32();
    }
}

/// The result of one particle's collision test.
#[derive(Clone, Copy, Debug, PartialEq)]
pub struct LegacyHit {
    pub point: Vec3,
    pub normal: Vec3,
}

impl WorldParticleCollider {
    /// Collides `particles` that moved this frame (`dt`) against what `cast(from, to)` reports. Positions are
    /// world space when `world`, else local to `xf`. Returns the indices of the particles that hit (before
    /// any removal, in the order tested); killed particles are removed.
    /// PORT: the segment tested is position - velocity * dt -> position (Unity keeps the previous position;
    /// with the animator's damping/force the two differ by the step's velocity change).
    pub fn collide(&self, particles: &mut Vec<LegacyParticle>, xf: &EmitterXf, world: bool, dt: f32, mut cast: impl FnMut(Vec3, Vec3) -> Option<LegacyHit>) -> usize {
        let to_w = |p: Vec3| if world { p } else { xf.l2w.transform_point3(p) };
        let w2l = xf.l2w.inverse();
        let from_w = |p: Vec3| if world { p } else { w2l.transform_point3(p) };
        let dir_w = |d: Vec3| if world { d } else { xf.l2w.transform_vector3(d) };
        let dir_l = |d: Vec3| if world { d } else { w2l.transform_vector3(d) };
        let mut hits = 0;
        let mut i = 0;
        while i < particles.len() {
            let p = particles[i];
            let a = to_w(p.position - p.velocity * dt);
            let b = to_w(p.position);
            if let Some(h) = cast(a, b) {
                hits += 1;
                let v = dir_w(p.velocity);
                let n = h.normal.normalize_or_zero();
                let r = (v - n * (2.0 * v.dot(n))) * self.bounce_factor;
                let q = &mut particles[i];
                q.velocity = dir_l(r);
                q.position = from_w(h.point);
                q.energy -= self.collision_energy_loss;
                if q.energy <= 0.0 || r.length() < self.min_kill_velocity {
                    particles.swap_remove(i);
                    continue;
                }
            }
            i += 1;
        }
        hits
    }
}

/// One prepared legacy particle batch for a camera (sorted with the camera's transparent renderers).
pub struct Draw {
    /// Sort key: larger = farther (drawn first among transparent draws).
    pub dist: f32,
    pub opaque: bool,
    pub mesh: u32,
    pub mat: Gc<Material>,
}

/// Builds every visible legacy particle system for one camera.
pub fn prepare_camera(v: &ViewCtx, ortho_size: Option<f32>) -> Vec<Draw> {
    let dt = super::time::delta_time();
    let cam_vel = CAM_PREV.with(|c| {
        let mut c = c.borrow_mut();
        if c.len() <= v.slot { c.resize(v.slot + 1, None); }
        let prev = c[v.slot].replace(v.pos);
        match prev { Some(p) if dt > 0.0 => (v.pos - p) / dt, _ => Vec3::ZERO }
    });
    let cx = CamExtra { ortho_size, velocity: cam_vel };
    let cam_fwd = v.rot * Vec3::Z;
    let mut out = Vec::new();
    for r in renderers() {
        if !r.base.enabled || r.materials.is_empty() { continue; }
        let Some(go) = r.base.game_object.upgrade() else { continue };
        if !go.active_in_hierarchy() { continue; }
        if (1u32 << (go.layer as u32 & 31)) & v.culling_mask == 0 { continue; }
        let Some(em) = go.get_component::<ParticleEmitter>() else { continue };
        if em.particles.is_empty() { continue; }
        let rm = r.m();
        let Some(c) = rm.build(&em, &EmitterXf::of(&go), v, &cx) else { continue };
        let id = rm.host_meshes.upload(v.slot, &rm.verts, &rm.idx);
        let dist = if ortho_size.is_some() { (c - v.pos).dot(cam_fwd) } else { (c - v.pos).length_squared() };
        for m in &rm.materials {
            out.push(Draw { dist, opaque: m.blend == Blend::Opaque, mesh: id, mat: m.clone() });
        }
    }
    out
}

/// Issues one prepared batch.
pub fn draw(cmds: &mut Cmds, d: &Draw) {
    let m = [1.0, 0.0, 0.0, 0.0, 0.0, 1.0, 0.0, 0.0, 0.0, 0.0, 1.0, 0.0];
    let tex: Vec<u32> = d.mat.textures.iter().map(|t| t.as_ref().map(|t| t.m().gpu_id()).unwrap_or(0)).collect();
    // Diagnostic (2026-12-16, BTB1 Scythe blood splats drew as white squares): once per material, what it draws with.
    {
        thread_local! { static TOLD: std::cell::RefCell<std::collections::HashSet<String>> = std::cell::RefCell::new(Default::default()); }
        if TOLD.with(|s| s.borrow_mut().insert(d.mat.name.clone())) {
            let names: Vec<String> = d.mat.textures.iter().flatten().map(|t| format!("{} {}x{}", t.name, t.width, t.height)).collect();
            crate::info!("legacy particles draw: mat '{}' shader {} blend {:?} tex ids {:?} {:?} params {:?}", d.mat.name, d.mat.shader, d.mat.blend, &tex[..tex.len().min(2)], names, &d.mat.params[..d.mat.params.len().min(2)]);
        }
    }
    cmds.draw(d.mesh, d.mat.shader, d.mat.state(), &m, &d.mat.params, &tex);
}

#[cfg(test)]
mod tests {
    use super::*;

    fn em() -> ParticleEmitter {
        let mut e = ParticleEmitter::default();
        e.min_energy = 1.0;
        e.max_energy = 1.0;
        e.min_size = 0.5;
        e.max_size = 0.5;
        e.ellipsoid = Vec3::ZERO;
        e.emitter_velocity_scale = 0.0;
        e
    }

    #[test]
    fn world_particle_collider_bounces_loses_energy_and_kills() {
        let wc = WorldParticleCollider { bounce_factor: 0.5, collision_energy_loss: 1.0, min_kill_velocity: 1.0, ..Default::default() };
        let mk = |vy: f32, energy: f32| LegacyParticle { position: Vec3::new(0.0, -0.1, 0.0), velocity: Vec3::new(2.0, vy, 0.0), energy, start_energy: energy, size: 1.0, ..Default::default() };
        // Ground at y = 0, hit where the segment crosses it.
        let ground = |a: Vec3, b: Vec3| -> Option<LegacyHit> {
            if a.y >= 0.0 && b.y < 0.0 {
                let t = a.y / (a.y - b.y);
                Some(LegacyHit { point: a + (b - a) * t, normal: Vec3::Y })
            } else {
                None
            }
        };
        let mut ps = vec![mk(-10.0, 3.0), mk(-10.0, 0.5), mk(-1.0, 3.0)];
        let n = wc.collide(&mut ps, &EmitterXf::identity(), true, 0.1, ground);
        assert_eq!(n, 3);
        // #0: reflected (2, 10) * 0.5 = (1, 5), energy 3 - 1. #1: energy gone. #2: (1, 0.5) is slower than 1... no:
        // |(1, 0.5)| = 1.118 > 1 so it lives.
        assert_eq!(ps.len(), 2);
        assert!((ps[0].velocity - Vec3::new(1.0, 5.0, 0.0)).length() < 1e-5, "{:?}", ps[0].velocity);
        assert!((ps[0].energy - 2.0).abs() < 1e-6);
        assert!(ps[0].position.y.abs() < 1e-5);
        assert!((ps[1].velocity - Vec3::new(1.0, 0.5, 0.0)).length() < 1e-5, "{:?}", ps[1].velocity);
        // Too slow after the bounce: killed.
        let mut slow = vec![LegacyParticle { position: Vec3::new(0.0, -0.01, 0.0), velocity: Vec3::new(0.0, -1.0, 0.0), energy: 5.0, ..Default::default() }];
        wc.collide(&mut slow, &EmitterXf::identity(), true, 0.1, ground);
        assert!(slow.is_empty());
    }

    #[test]
    fn continuous_emission_rate_times_time() {
        seed_random(1);
        let mut e = em();
        e.min_emission = 30.0;
        e.max_emission = 30.0;
        e.min_energy = 100.0;
        e.max_energy = 100.0;
        let xf = EmitterXf::identity();
        // 60 frames of 1/60 s at 30/s = 30 particles (fractions carried between frames).
        for _ in 0..60 { e.update(&xf, None, 1.0 / 60.0); }
        assert_eq!(e.particle_count(), 30);
        // dt 0 does nothing.
        e.update(&xf, None, 0.0);
        assert_eq!(e.particle_count(), 30);
    }

    #[test]
    fn one_shot_bursts_once_until_dead_then_autodestructs() {
        seed_random(2);
        let mut e = em();
        e.one_shot = true;
        e.min_emission = 15.0;
        e.max_emission = 15.0;
        e.min_energy = 0.5;
        e.max_energy = 0.5;
        let mut a = ParticleAnimator::default();
        let xf = EmitterXf::identity();
        assert!(!e.update(&xf, Some(&a), 0.125));
        assert_eq!(e.particle_count(), 15);
        // No second burst while the first lives.
        e.update(&xf, Some(&a), 0.125);
        e.update(&xf, Some(&a), 0.125);
        assert_eq!(e.particle_count(), 15);
        // All die at 0.5 s (4th frame); with emit still on and no autodestruct, a new burst comes next frame.
        e.update(&xf, Some(&a), 0.125);
        assert_eq!(e.particle_count(), 0);
        e.update(&xf, Some(&a), 0.125);
        assert_eq!(e.particle_count(), 15, "re-burst after the first one died");
        a.autodestruct = true;
        let mut died = 0;
        for k in 1..10 { if e.update(&xf, Some(&a), 0.125) { died = k; break; } }
        assert_eq!(died, 3, "destroyed on the frame the burst died out");
    }

    #[test]
    fn energy_size_rotation_ranges() {
        seed_random(3);
        let mut e = em();
        e.min_energy = 1.0;
        e.max_energy = 2.0;
        e.min_size = 0.2;
        e.max_size = 0.4;
        e.rnd_rotation = true;
        e.angular_velocity = 10.0;
        e.rnd_angular_velocity = 5.0;
        e.ellipsoid = Vec3::new(1.0, 2.0, 3.0);
        e.min_emission = 1000.0;
        e.max_emission = 1000.0;
        e.one_shot = true;
        e.timed_emit(&EmitterXf::identity(), 0.02);
        assert_eq!(e.particle_count(), 1000);
        for p in e.particles_ref() {
            assert!((1.0..=2.0).contains(&p.energy) && p.energy == p.start_energy);
            assert!((0.2..=0.4).contains(&p.size));
            assert!((0.0..=360.0).contains(&p.rotation));
            assert!((5.0..=15.0).contains(&p.angular_velocity));
            let q = p.position / Vec3::new(1.0, 2.0, 3.0);
            assert!(q.length() <= 1.0001, "inside the ellipsoid: {:?}", p.position);
        }
    }

    #[test]
    fn world_space_follows_transform_local_space_stays_relative() {
        seed_random(4);
        let mut e = em();
        e.one_shot = true;
        e.min_emission = 1.0;
        e.max_emission = 1.0;
        e.local_velocity = Vec3::new(0.0, 1.0, 0.0);
        e.world_velocity = Vec3::new(2.0, 0.0, 0.0);
        let rot = Quat::from_rotation_z(core::f32::consts::FRAC_PI_2);
        let xf = EmitterXf { pos: Vec3::new(5.0, 0.0, 0.0), rot, l2w: Mat4::from_rotation_translation(rot, Vec3::new(5.0, 0.0, 0.0)) };
        e.timed_emit(&xf, 0.02);
        let p = e.particles_ref()[0];
        assert!((p.position - Vec3::new(5.0, 0.0, 0.0)).length() < 1e-5);
        // Local up rotated 90 degrees about z = -x, plus world +2x.
        assert!((p.velocity - Vec3::new(1.0, 0.0, 0.0)).length() < 1e-5, "{:?}", p.velocity);
        let mut l = em();
        l.use_world_space = false;
        l.one_shot = true;
        l.min_emission = 1.0;
        l.max_emission = 1.0;
        l.local_velocity = Vec3::new(0.0, 1.0, 0.0);
        l.timed_emit(&xf, 0.02);
        let p = l.particles_ref()[0];
        assert!(p.position.length() < 1e-5);
        assert!((p.velocity - Vec3::Y).length() < 1e-5);
    }

    #[test]
    fn emitter_velocity_is_inherited() {
        seed_random(5);
        let mut e = em();
        e.one_shot = true;
        e.min_emission = 1.0;
        e.max_emission = 1.0;
        e.emitter_velocity_scale = 0.5;
        let a = EmitterXf::identity();
        let b = EmitterXf { pos: Vec3::new(1.0, 0.0, 0.0), rot: Quat::IDENTITY, l2w: Mat4::from_translation(Vec3::new(1.0, 0.0, 0.0)) };
        e.emit = false;
        e.update(&a, None, 0.1);
        e.emit = true;
        // Switching emission on resets the emitter position: nothing inherited on that frame.
        e.update(&b, None, 0.1);
        assert!(e.particles_ref()[0].velocity.length() < 1e-5);
        e.clear_particles();
        let c = EmitterXf { pos: Vec3::new(2.0, 0.0, 0.0), rot: Quat::IDENTITY, l2w: Mat4::from_translation(Vec3::new(2.0, 0.0, 0.0)) };
        e.timed_emit(&c, 0.1);
        // Moved 1 unit in 0.1 s = 10/s, scale 0.5 = 5.
        assert!((e.particles_ref()[0].velocity - Vec3::new(5.0, 0.0, 0.0)).length() < 1e-4);
    }

    #[test]
    fn animator_color_damping_force_grow() {
        let mut a = ParticleAnimator::default();
        a.set_color_animation(&[
            Vec4::new(1.0, 0.0, 0.0, 1.0),
            Vec4::new(0.0, 1.0, 0.0, 1.0),
            Vec4::new(0.0, 0.0, 1.0, 1.0),
            Vec4::new(1.0, 1.0, 1.0, 1.0),
            Vec4::new(0.0, 0.0, 0.0, 0.0),
        ]);
        assert_eq!(a.color_at(0.0), Vec4::new(1.0, 0.0, 0.0, 1.0));
        assert!((a.color_at(0.125) - Vec4::new(0.5, 0.5, 0.0, 1.0)).length() < 1e-6);
        assert_eq!(a.color_at(1.0), Vec4::ZERO);
        a.damping = 0.5;
        a.force = Vec3::new(0.0, -2.0, 0.0);
        a.size_grow = 1.0;
        let mut ps = vec![LegacyParticle { velocity: Vec3::new(4.0, 0.0, 0.0), energy: 2.0, start_energy: 2.0, size: 1.0, ..Default::default() }];
        a.update_particles(&mut ps, &EmitterXf::identity(), true, 1.0);
        let p = ps[0];
        // Half the life gone: colour halfway through the 5 keys (key 2).
        assert!((p.color - Vec4::new(0.0, 0.0, 1.0, 1.0)).length() < 1e-6);
        // velocity = 4 * 0.5^1 + (0,-2) ; position moved by the new velocity.
        assert!((p.velocity - Vec3::new(2.0, -2.0, 0.0)).length() < 1e-6);
        assert!((p.position - Vec3::new(2.0, -2.0, 0.0)).length() < 1e-6);
        assert!((p.size - 2.0).abs() < 1e-6);
        a.update_particles(&mut ps, &EmitterXf::identity(), true, 1.0);
        assert!(ps.is_empty(), "energy ran out");
    }

    #[test]
    fn rotation_axis_spins_around_emitter() {
        let mut a = ParticleAnimator::default();
        a.world_rotation_axis = Vec3::new(0.0, core::f32::consts::FRAC_PI_2, 0.0);
        let mut ps = vec![LegacyParticle { position: Vec3::new(1.0, 0.0, 0.0), energy: 5.0, start_energy: 5.0, size: 1.0, ..Default::default() }];
        a.does_animate_color = false;
        a.update_particles(&mut ps, &EmitterXf::identity(), true, 1.0);
        // 90 degrees around +y: +x -> -z.
        assert!((ps[0].position - Vec3::new(0.0, 0.0, -1.0)).length() < 1e-5, "{:?}", ps[0].position);
    }

    #[test]
    fn uv_animation_tiles() {
        let mut r = ParticleRenderer::default();
        assert_eq!(r.uv_rect(0.3), [0.0, 0.0, 1.0, 1.0]);
        r.uv_animation_x_tile = 4;
        r.uv_animation_y_tile = 2;
        // Frame 0 = top-left.
        assert_eq!(r.uv_rect(0.0), [0.0, 0.5, 0.25, 1.0]);
        // life 0.5 of 8 frames = frame 4 = second row, first column.
        assert_eq!(r.uv_rect(0.5), [0.0, 0.0, 0.25, 0.5]);
        r.uv_animation_cycles = 2.0;
        assert_eq!(r.uv_rect(0.5), [0.0, 0.5, 0.25, 1.0]);
    }

    fn view() -> ViewCtx { ViewCtx { pos: Vec3::new(0.0, 0.0, -10.0), rot: Quat::IDENTITY, fov: 60.0, aspect: 1.0, ortho_size: 0.0, culling_mask: !0, slot: 0 } }

    #[test]
    fn billboard_size_and_max_particle_size() {
        let mut e = em();
        e.set_particles(&[LegacyParticle { size: 2.0, energy: 1.0, start_energy: 1.0, ..Default::default() }]);
        let mut r = ParticleRenderer::default();
        r.max_particle_size = 10.0;
        let cx = CamExtra { ortho_size: Some(2.68), velocity: Vec3::ZERO };
        r.build(&e, &EmitterXf::identity(), &view(), &cx).unwrap();
        assert_eq!(r.verts.len(), 4);
        // Full size 2 -> corners at +-1.
        assert!((r.verts[2].pos[0] - 1.0).abs() < 1e-5 && (r.verts[2].pos[1] - 1.0).abs() < 1e-5);
        // Clamped to 0.25 of the ortho view height (2 * 2.68).
        r.max_particle_size = 0.25;
        r.build(&e, &EmitterXf::identity(), &view(), &cx).unwrap();
        let half = 0.25 * 2.0 * 2.68 * 0.5;
        assert!((r.verts[2].pos[0] - half).abs() < 1e-4);
    }

    #[test]
    fn stretched_particle_runs_back_along_velocity() {
        let mut e = em();
        e.set_particles(&[LegacyParticle { size: 1.0, energy: 1.0, start_energy: 1.0, velocity: Vec3::new(4.0, 0.0, 0.0), ..Default::default() }]);
        let mut r = ParticleRenderer::default();
        r.particle_render_mode = ParticleRenderMode::Stretch;
        r.length_scale = 2.0;
        r.velocity_scale = 0.5;
        r.max_particle_size = 10.0;
        let cx = CamExtra { ortho_size: Some(5.0), velocity: Vec3::ZERO };
        r.build(&e, &EmitterXf::identity(), &view(), &cx).unwrap();
        // Length = 0.5 * 4 + 2 * 1 = 4: tail at x = -4, head at 0; width 1.
        let xs: Vec<f32> = r.verts.iter().map(|v| v.pos[0]).collect();
        assert!((xs[0] + 4.0).abs() < 1e-5 && (xs[2]).abs() < 1e-5, "{xs:?}");
        let ys: Vec<f32> = r.verts.iter().map(|v| v.pos[1]).collect();
        assert!(((ys[0] - ys[1]).abs() - 1.0).abs() < 1e-5);
    }
}
