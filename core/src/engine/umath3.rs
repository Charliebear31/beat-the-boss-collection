//! UnityEngine Quaternion/Vector3/Mathf helpers on glam types, with Unity's conventions (left-handed,
//! Y up, Z forward; Euler order Z, X, Y; angles in degrees).

use glam::{Quat, Vec3};

pub const DEG2RAD: f32 = core::f32::consts::PI / 180.0;
pub const RAD2DEG: f32 = 180.0 / core::f32::consts::PI;

/// `Quaternion.Lerp(a, b, t)`: t clamped, shortest path, normalized (Unity's nlerp).
pub fn quat_lerp(a: Quat, b: Quat, t: f32) -> Quat { quat_lerp_unclamped(a, b, t.clamp(0.0, 1.0)) }
/// `Quaternion.LerpUnclamped`.
pub fn quat_lerp_unclamped(a: Quat, b: Quat, t: f32) -> Quat {
    let b = if a.dot(b) < 0.0 { -b } else { b };
    let q = Quat::from_xyzw(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t, a.z + (b.z - a.z) * t, a.w + (b.w - a.w) * t);
    q.normalize()
}
/// `Quaternion.Slerp(a, b, t)` (t clamped).
pub fn quat_slerp(a: Quat, b: Quat, t: f32) -> Quat { a.slerp(b, t.clamp(0.0, 1.0)) }
/// `Quaternion.RotateTowards(from, to, maxDegreesDelta)`.
pub fn rotate_towards(from: Quat, to: Quat, max_degrees_delta: f32) -> Quat {
    let angle = quat_angle(from, to);
    if angle == 0.0 { return to; }
    from.slerp(to, (max_degrees_delta / angle).min(1.0))
}
/// `Vector3.RotateTowards(current, target, maxRadiansDelta, maxMagnitudeDelta)`.
pub fn rotate_towards_v3(current: Vec3, target: Vec3, max_radians: f32, max_magnitude: f32) -> Vec3 {
    let (lc, lt) = (current.length(), target.length());
    if lc < 1e-6 || lt < 1e-6 { return move_towards(current, target, max_magnitude); }
    let (dc, dt) = (current / lc, target / lt);
    let dot = dc.dot(dt).clamp(-1.0, 1.0);
    let ang = dot.acos();
    let len = move_towards_f(lc, lt, max_magnitude);
    if ang <= max_radians || ang < 1e-6 { return dt * len; }
    let axis = dc.cross(dt);
    let axis = if axis.length_squared() < 1e-12 { dc.any_orthonormal_vector() } else { axis.normalize() };
    (Quat::from_axis_angle(axis, max_radians) * dc) * len
}
fn move_towards_f(c: f32, t: f32, d: f32) -> f32 { if (t - c).abs() <= d { t } else { c + (t - c).signum() * d } }
/// `Quaternion.Inverse`.
pub fn quat_inverse(q: Quat) -> Quat { q.inverse() }
/// `Vector3.Slerp(a, b, t)` (t clamped; lengths lerped).
pub fn slerp_v3(a: Vec3, b: Vec3, t: f32) -> Vec3 {
    let t = t.clamp(0.0, 1.0);
    let (la, lb) = (a.length(), b.length());
    if la < 1e-6 || lb < 1e-6 { return a.lerp(b, t); }
    let (da, db) = (a / la, b / lb);
    let ang = da.dot(db).clamp(-1.0, 1.0).acos();
    if ang < 1e-6 { return a.lerp(b, t); }
    let axis = da.cross(db);
    let axis = if axis.length_squared() < 1e-12 { da.any_orthonormal_vector() } else { axis.normalize() };
    (Quat::from_axis_angle(axis, ang * t) * da) * (la + (lb - la) * t)
}

/// `Quaternion.Euler(x, y, z)`: rotate around Z, then X, then Y.
pub fn euler(e: Vec3) -> Quat {
    Quat::from_rotation_y(e.y * DEG2RAD) * Quat::from_rotation_x(e.x * DEG2RAD) * Quat::from_rotation_z(e.z * DEG2RAD)
}

/// `q.eulerAngles` (0..360).
pub fn euler_angles(q: Quat) -> Vec3 {
    let (y, x, z) = q.to_euler(glam::EulerRot::YXZ);
    let w = |a: f32| { let d = a * RAD2DEG; if d < 0.0 { d + 360.0 } else { d } };
    Vec3::new(w(x), w(y), w(z))
}

/// `Quaternion.LookRotation(forward, up)`.
pub fn look_rotation(forward: Vec3, up: Vec3) -> Quat {
    let f = forward.normalize_or_zero();
    if f == Vec3::ZERO { return Quat::IDENTITY; }
    let mut r = up.cross(f);
    if r.length_squared() < 1e-12 { r = f.any_orthonormal_vector(); }
    let r = r.normalize();
    let u = f.cross(r);
    Quat::from_mat3(&glam::Mat3::from_cols(r, u, f)).normalize()
}

/// `Quaternion.FromToRotation(from, to)`.
pub fn from_to_rotation(from: Vec3, to: Vec3) -> Quat { Quat::from_rotation_arc(from.normalize_or_zero(), to.normalize_or_zero()) }

/// `Quaternion.AngleAxis(deg, axis)`.
pub fn angle_axis(deg: f32, axis: Vec3) -> Quat { Quat::from_axis_angle(axis.normalize_or_zero(), deg * DEG2RAD) }

/// `Quaternion.Angle(a, b)` in degrees.
pub fn quat_angle(a: Quat, b: Quat) -> f32 {
    let d = a.dot(b).abs().min(1.0);
    if d > 1.0 - 1e-6 { 0.0 } else { 2.0 * d.acos() * RAD2DEG }
}

/// `Vector3.Angle(a, b)` in degrees.
pub fn angle(a: Vec3, b: Vec3) -> f32 {
    let d = (a.length_squared() * b.length_squared()).sqrt();
    if d < 1e-15 { return 0.0; }
    (a.dot(b) / d).clamp(-1.0, 1.0).acos() * RAD2DEG
}

/// `Vector3.SignedAngle(from, to, axis)`.
pub fn signed_angle(from: Vec3, to: Vec3, axis: Vec3) -> f32 {
    let a = angle(from, to);
    let s = (from.y * to.z - from.z * to.y) * axis.x + (from.z * to.x - from.x * to.z) * axis.y + (from.x * to.y - from.y * to.x) * axis.z;
    if s < 0.0 { -a } else { a }
}

pub fn project_on_plane(v: Vec3, n: Vec3) -> Vec3 {
    let s = n.length_squared();
    if s < f32::EPSILON { v } else { v - n * (v.dot(n) / s) }
}

pub fn clamp_magnitude(v: Vec3, max: f32) -> Vec3 {
    let s = v.length_squared();
    if s > max * max { v / s.sqrt() * max } else { v }
}

pub fn move_towards(cur: Vec3, target: Vec3, max_delta: f32) -> Vec3 {
    let d = target - cur;
    let l = d.length();
    if l <= max_delta || l == 0.0 { target } else { cur + d / l * max_delta }
}

pub fn slerp_unclamped(a: Quat, b: Quat, t: f32) -> Quat { a.slerp(b, t) }

pub mod mathf {
    pub fn clamp01(v: f32) -> f32 { v.clamp(0.0, 1.0) }
    pub fn lerp(a: f32, b: f32, t: f32) -> f32 { a + (b - a) * clamp01(t) }
    pub fn lerp_unclamped(a: f32, b: f32, t: f32) -> f32 { a + (b - a) * t }
    pub fn inverse_lerp(a: f32, b: f32, v: f32) -> f32 { if a != b { clamp01((v - a) / (b - a)) } else { 0.0 } }
    pub fn move_towards(c: f32, t: f32, d: f32) -> f32 { if (t - c).abs() <= d { t } else { c + (t - c).signum() * d } }
    pub fn repeat(t: f32, len: f32) -> f32 { (t - (t / len).floor() * len).clamp(0.0, len) }
    pub fn delta_angle(c: f32, t: f32) -> f32 { let mut n = repeat(t - c, 360.0); if n > 180.0 { n -= 360.0; } n }
    pub fn lerp_angle(a: f32, b: f32, t: f32) -> f32 { a + delta_angle(a, b) * clamp01(t) }
    pub fn smooth_step(from: f32, to: f32, t: f32) -> f32 { let t = clamp01(t); let t = -2.0 * t * t * t + 3.0 * t * t; to * t + from * (1.0 - t) }
    pub fn ping_pong(t: f32, len: f32) -> f32 { let t = repeat(t, len * 2.0); len - (t - len).abs() }
    pub fn approximately(a: f32, b: f32) -> bool { (b - a).abs() < (1e-6 * a.abs().max(b.abs())).max(f32::EPSILON * 8.0) }
    /// (int)Math.Floor(f): NaN / out of range -> int.MinValue like the CLR (engine::clr).
    pub fn floor_to_int(f: f32) -> i32 { crate::engine::clr::f64_to_i32((f as f64).floor()) }
    pub fn ceil_to_int(f: f32) -> i32 { crate::engine::clr::f64_to_i32((f as f64).ceil()) }
    /// Banker's rounding, like Mathf.Round / RoundToInt.
    pub fn round(f: f32) -> f32 { let r = f.round(); if (f - f.trunc()).abs() == 0.5 { 2.0 * (f / 2.0).round() } else { r } }
    pub fn round_to_int(f: f32) -> i32 { crate::engine::clr::f32_to_i32(round(f)) }
    pub fn sign(f: f32) -> f32 { if f >= 0.0 { 1.0 } else { -1.0 } }
    /// Mathf.Max(a, b) = `a > b ? a : b` (NaN rule differs from f32::max).
    pub fn max(a: f32, b: f32) -> f32 { if a > b { a } else { b } }
    /// Mathf.Min(a, b) = `a < b ? a : b`.
    pub fn min(a: f32, b: f32) -> f32 { if a < b { a } else { b } }
    pub fn perlin_noise(x: f32, y: f32) -> f32 { super::super::perlin::perlin_noise(x, y) }
}
