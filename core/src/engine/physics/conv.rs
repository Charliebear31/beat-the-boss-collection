//! glam 0.29 (engine) <-> Rapier's math types (glam 0.33 through glamx). Same layout, different crates.

use glam::{Quat, Vec3};
use rapier3d::math::{Pose, Rotation, Vector};

#[inline]
pub fn rv(v: Vec3) -> Vector { Vector::new(v.x, v.y, v.z) }
#[inline]
pub fn gv(v: Vector) -> Vec3 { Vec3::new(v.x, v.y, v.z) }
#[inline]
pub fn rq(q: Quat) -> Rotation { Rotation::from_xyzw(q.x, q.y, q.z, q.w) }
#[inline]
pub fn gq(q: Rotation) -> Quat { Quat::from_xyzw(q.x, q.y, q.z, q.w) }
#[inline]
pub fn pose(p: Vec3, q: Quat) -> Pose { Pose::from_parts(rv(p), rq(q)) }
#[inline]
pub fn unpose(p: &Pose) -> (Vec3, Quat) { (gv(p.translation), gq(p.rotation)) }

/// World TRS of a transform, composed without matrices (skew from non-uniform parent scale ignored).
pub fn world_trs(t: &crate::engine::scene::Transform) -> (Vec3, Quat, Vec3) {
    let mut p = t.local_position;
    let mut r = t.local_rotation;
    let mut s = t.local_scale;
    let mut cur = t.parent();
    while let Some(pt) = cur {
        p = pt.local_position + pt.local_rotation * (pt.local_scale * p);
        r = pt.local_rotation * r;
        s = pt.local_scale * s;
        cur = pt.parent();
    }
    (p, r.normalize(), s)
}

/// Sets a transform's world position/rotation (keeping scale), the inverse of `world_trs`.
pub fn set_world_pose(t: &mut crate::engine::scene::Transform, p: Vec3, r: Quat) {
    match t.parent() {
        Some(pt) => {
            let (pp, pr, ps) = world_trs(&pt);
            let inv = pr.inverse();
            let sp = Vec3::new(nz(ps.x), nz(ps.y), nz(ps.z));
            t.local_position = (inv * (p - pp)) / sp;
            t.local_rotation = (inv * r).normalize();
        }
        None => {
            t.local_position = p;
            t.local_rotation = r;
        }
    }
}

#[inline]
fn nz(v: f32) -> f32 { if v.abs() < 1e-12 { 1e-12 } else { v } }
