//! Physics queries: Raycast(All/NonAlloc), SphereCast(All), CapsuleCast, BoxCast, Overlap*, Check*,
//! ComputePenetration, ClosestPoint, with layer masks and QueryTriggerInteraction like Unity:
//! - a ray (or sweep) starting inside a collider does not hit it (single-hit versions),
//! - triangle meshes are hit on front faces only unless `queries_hit_backfaces` is set,
//! - triggers follow `queries_hit_triggers` (false in this project) unless the call says otherwise.

use super::conv::*;
use super::sim::{self, phys, Phys};
use super::{Collider, Rigidbody};
use crate::engine::gc::Gc;
use crate::engine::scene::Transform;
use glam::{Quat, Vec3};
use rapier3d::geometry::{Ray, SharedShape};
use rapier3d::parry::query::{RayCullingMode, ShapeCastOptions};
use rapier3d::parry::shape::{FeatureId, Shape};
use rapier3d::pipeline::QueryFilter;

/// Physics.DefaultRaycastLayers (everything but "Ignore Raycast").
pub const DEFAULT_RAYCAST_LAYERS: i32 = !(1 << 2);
pub const ALL_LAYERS: i32 = -1;
/// Physics.IgnoreRaycastLayer.
pub const IGNORE_RAYCAST_LAYER: i32 = 1 << 2;

#[derive(Clone, Copy, PartialEq, Eq, Debug, Default)]
pub enum QueryTriggerInteraction {
    #[default]
    UseGlobal = 0,
    Ignore = 1,
    Collide = 2,
}

/// UnityEngine.RaycastHit.
#[derive(Clone)]
pub struct RaycastHit {
    pub point: Vec3,
    pub normal: Vec3,
    pub distance: f32,
    pub collider: Gc<Collider>,
    /// Triangle index for mesh colliders, else -1.
    pub triangle_index: i32,
}

impl RaycastHit {
    pub fn rigidbody(&self) -> Option<Gc<Rigidbody>> { self.collider.attached_rigidbody() }
    /// The Rigidbody's transform if any, else the collider's (Unity).
    pub fn transform(&self) -> Gc<Transform> {
        match self.rigidbody() { Some(b) => b.base.transform(), None => self.collider.base.transform() }
    }
    /// `hit.textureCoord`: the barycentric UV (channel 0) of the hit triangle of a non-convex MeshCollider's
    /// mesh, as PhysX reports it; (0, 0) for other colliders or a mesh without UVs.
    pub fn texture_coord(&self) -> glam::Vec2 {
        use glam::Vec2;
        let h = self;
        if h.triangle_index < 0 || !h.collider.is_mesh() || h.collider.convex { return Vec2::ZERO; }
        let Some(mesh) = h.collider.mesh.clone() else { return Vec2::ZERO };
        if mesh.uv.len() != mesh.vertices.len() { return Vec2::ZERO; }
        let tris: Vec<u32> = mesh.submeshes.iter().flat_map(|s| s.chunks_exact(3).flatten().copied()).collect();
        let t = h.triangle_index as usize * 3;
        if t + 2 >= tris.len() { return Vec2::ZERO; }
        let (i0, i1, i2) = (tris[t] as usize, tris[t + 1] as usize, tris[t + 2] as usize);
        let n = mesh.vertices.len();
        if i0 >= n || i1 >= n || i2 >= n { return Vec2::ZERO; }
        let l2w = h.collider.base.transform().local_to_world();
        let p0 = l2w.transform_point3(mesh.vertices[i0]);
        let p1 = l2w.transform_point3(mesh.vertices[i1]);
        let p2 = l2w.transform_point3(mesh.vertices[i2]);
        let (e0, e1, ep) = (p1 - p0, p2 - p0, h.point - p0);
        let (d00, d01, d11) = (e0.dot(e0), e0.dot(e1), e1.dot(e1));
        let (d20, d21) = (ep.dot(e0), ep.dot(e1));
        let denom = d00 * d11 - d01 * d01;
        if denom == 0.0 { return Vec2::ZERO; }
        let v = (d11 * d20 - d01 * d21) / denom;
        let w = (d00 * d21 - d01 * d20) / denom;
        let u = 1.0 - v - w;
        let uv = |i: usize| Vec2::new(mesh.uv[i][0], mesh.uv[i][1]);
        uv(i0) * u + uv(i1) * v + uv(i2) * w
    }
}

fn hit_triggers(q: QueryTriggerInteraction, p: &Phys) -> bool {
    match q {
        QueryTriggerInteraction::UseGlobal => p.settings.queries_hit_triggers,
        QueryTriggerInteraction::Ignore => false,
        QueryTriggerInteraction::Collide => true,
    }
}

/// Collider user_data: id | layer << 32 | trigger << 40 | has_body << 41 (see sim.rs).
fn accept(ud: u128, mask: i32, triggers: bool) -> bool {
    let layer = ((ud >> 32) & 31) as u32;
    let trig = (ud >> 40) & 1 == 1;
    (mask as u32 >> layer) & 1 == 1 && (triggers || !trig)
}

fn col_of(p: &Phys, ud: u128) -> Option<Gc<Collider>> { p.col_by_id.get(&(ud as u32)).cloned() }

/// Ray against one Rapier collider with the Unity rules; distance along the unit direction.
fn ray_one(co: &rapier3d::geometry::Collider, ray: &Ray, max: f32, backfaces: bool, all: bool) -> Option<(f32, Vec3, i32)> {
    if let Some(tm) = co.shape().as_trimesh() {
        let hit = if backfaces {
            co.shape().cast_ray_and_get_normal(co.position(), ray, max, false)
        } else {
            tm.cast_ray_with_culling(co.position(), ray, max, RayCullingMode::IgnoreBackfaces)
        }?;
        let tri = match hit.feature { FeatureId::Face(i) => (i % tm.indices().len().max(1) as u32) as i32, _ => -1 };
        return Some((hit.time_of_impact, gv(hit.normal), tri));
    }
    let hit = co.shape().cast_ray_and_get_normal(co.position(), ray, max, true)?;
    // Origin inside a solid: Unity's single raycast ignores it; RaycastAll too.
    if hit.time_of_impact <= 0.0 && !all { return None; }
    if hit.time_of_impact <= 0.0 { return None; }
    Some((hit.time_of_impact, gv(hit.normal), -1))
}

fn ray_hits(origin: Vec3, dir: Vec3, max_distance: f32, mask: i32, qti: QueryTriggerInteraction, all: bool) -> Vec<RaycastHit> {
    sim::ensure_synced();
    let p = phys();
    let d = dir.normalize_or_zero();
    if d == Vec3::ZERO { return Vec::new(); }
    let max = if max_distance.is_finite() { max_distance.max(0.0) } else { 1.0e30 };
    let trig = hit_triggers(qti, &p);
    let ray = Ray::new(rv(origin), rv(d));
    let backfaces = p.settings.queries_hit_backfaces;
    let pred = |_h, c: &rapier3d::geometry::Collider| accept(c.user_data, mask, trig);
    let filter = QueryFilter::default().predicate(&pred);
    let qp = p.w.query_pipeline_with_filter(filter);
    let mut out: Vec<RaycastHit> = Vec::new();
    for (_h, co, _i) in qp.intersect_ray(ray, max, false) {
        let Some((t, n, tri)) = ray_one(co, &ray, max, backfaces, all) else { continue };
        let Some(c) = col_of(&p, co.user_data) else { continue };
        out.push(RaycastHit { point: origin + d * t, normal: n, distance: t, collider: c, triangle_index: tri });
    }
    out.sort_by(|a, b| a.distance.partial_cmp(&b.distance).unwrap_or(core::cmp::Ordering::Equal));
    out
}

/// `Physics.Raycast(origin, direction, out hit, maxDistance, layerMask, qti)`.
pub fn raycast(origin: Vec3, dir: Vec3, max_distance: f32, layer_mask: i32, qti: QueryTriggerInteraction) -> Option<RaycastHit> {
    ray_hits(origin, dir, max_distance, layer_mask, qti, false).into_iter().next()
}
/// `Physics.Raycast(origin, direction, maxDistance)` with the default layers.
pub fn raycast_simple(origin: Vec3, dir: Vec3, max_distance: f32) -> Option<RaycastHit> {
    raycast(origin, dir, max_distance, DEFAULT_RAYCAST_LAYERS, QueryTriggerInteraction::UseGlobal)
}
/// `Physics.RaycastAll` (sorted by distance here; Unity's order is unspecified).
pub fn raycast_all(origin: Vec3, dir: Vec3, max_distance: f32, layer_mask: i32, qti: QueryTriggerInteraction) -> Vec<RaycastHit> {
    ray_hits(origin, dir, max_distance, layer_mask, qti, true)
}
/// `Physics.RaycastNonAlloc`: fills `results` (cleared first) up to `max`, returns the count.
pub fn raycast_non_alloc(origin: Vec3, dir: Vec3, results: &mut Vec<RaycastHit>, max: usize, max_distance: f32, layer_mask: i32, qti: QueryTriggerInteraction) -> usize {
    results.clear();
    results.extend(ray_hits(origin, dir, max_distance, layer_mask, qti, true).into_iter().take(max));
    results.len()
}
/// `Physics.Linecast(start, end, out hit, layerMask)`.
pub fn linecast(start: Vec3, end: Vec3, layer_mask: i32, qti: QueryTriggerInteraction) -> Option<RaycastHit> {
    let d = end - start;
    raycast(start, d, d.length(), layer_mask, qti)
}

// ------------------------------------------------------------------ sweeps

fn capsule_shape(p0: Vec3, p1: Vec3, r: f32) -> (SharedShape, Vec3) {
    let c = (p0 + p1) * 0.5;
    if (p1 - p0).length_squared() < 1e-12 { return (SharedShape::ball(r.max(1e-5)), c); }
    (SharedShape::capsule(rv(p0 - c), rv(p1 - c), r.max(1e-5)), c)
}

fn sweep(shape: &dyn Shape, pos: Vec3, rot: Quat, dir: Vec3, max_distance: f32, mask: i32, qti: QueryTriggerInteraction, all: bool) -> Vec<RaycastHit> {
    sim::ensure_synced();
    let p = phys();
    let d = dir.normalize_or_zero();
    if d == Vec3::ZERO { return Vec::new(); }
    let max = if max_distance.is_finite() { max_distance.max(0.0) } else { 1.0e30 };
    let trig = hit_triggers(qti, &p);
    let start = pose(pos, rot);
    // Colliders overlapping the start: skipped by single sweeps, reported at distance 0 by *All.
    let pred = |_h, c: &rapier3d::geometry::Collider| accept(c.user_data, mask, trig);
    let qp = p.w.query_pipeline_with_filter(QueryFilter::default().predicate(&pred));
    let overl: Vec<u128> = qp.intersect_shape(start, shape).map(|(_, c)| c.user_data).collect();
    let mut out = Vec::new();
    if all {
        for ud in &overl {
            if let Some(c) = col_of(&p, *ud) {
                out.push(RaycastHit { point: Vec3::ZERO, normal: -d, distance: 0.0, collider: c, triangle_index: -1 });
            }
        }
    }
    let pred2 = |_h, c: &rapier3d::geometry::Collider| accept(c.user_data, mask, trig) && !overl.contains(&c.user_data);
    let qp2 = p.w.query_pipeline_with_filter(QueryFilter::default().predicate(&pred2));
    let mut opts = ShapeCastOptions::with_max_time_of_impact(max);
    opts.stop_at_penetration = false;
    if !all {
        if let Some((_h, hit)) = qp2.cast_shape(&start, rv(d), shape, opts) {
            if let Some(c) = p.w.colliders.get(_h).and_then(|co| col_of(&p, co.user_data)) {
                out.push(RaycastHit { point: gv(hit.witness1), normal: gv(hit.normal1), distance: hit.time_of_impact, collider: c, triangle_index: -1 });
            }
        }
        return out;
    }
    // All hits: sweep against each candidate along the swept AABB.
    let a0 = shape.compute_aabb(&start);
    let a1 = shape.compute_aabb(&pose(pos + d * max.min(1.0e6), rot));
    let swept = rapier3d::geometry::Aabb::new(a0.mins.min(a1.mins), a0.maxs.max(a1.maxs));
    let cands: Vec<rapier3d::geometry::ColliderHandle> = qp2.intersect_aabb_conservative(swept).map(|(h, _)| h).collect();
    for h in cands {
        let co = &p.w.colliders[h];
        let hit = rapier3d::parry::query::cast_shapes(&start, rv(d), shape, co.position(), rapier3d::math::Vector::ZERO, co.shape(), opts);
        if let Ok(Some(hit)) = hit {
            if let Some(c) = col_of(&p, co.user_data) {
                let wp = gv(co.position().transform_point(hit.witness2));
                let wn = gv(co.position().rotation * hit.normal2);
                out.push(RaycastHit { point: wp, normal: wn, distance: hit.time_of_impact, collider: c, triangle_index: -1 });
            }
        }
    }
    out.sort_by(|a, b| a.distance.partial_cmp(&b.distance).unwrap_or(core::cmp::Ordering::Equal));
    out
}

/// `Physics.SphereCast(origin, radius, direction, out hit, maxDistance, layerMask, qti)`.
pub fn sphere_cast(origin: Vec3, radius: f32, dir: Vec3, max_distance: f32, layer_mask: i32, qti: QueryTriggerInteraction) -> Option<RaycastHit> {
    let s = SharedShape::ball(radius.max(1e-5));
    sweep(&*s.0, origin, Quat::IDENTITY, dir, max_distance, layer_mask, qti, false).into_iter().next()
}
pub fn sphere_cast_all(origin: Vec3, radius: f32, dir: Vec3, max_distance: f32, layer_mask: i32, qti: QueryTriggerInteraction) -> Vec<RaycastHit> {
    let s = SharedShape::ball(radius.max(1e-5));
    sweep(&*s.0, origin, Quat::IDENTITY, dir, max_distance, layer_mask, qti, true)
}
/// `Physics.CapsuleCast(point1, point2, radius, direction, out hit, maxDistance, layerMask, qti)`.
pub fn capsule_cast(p0: Vec3, p1: Vec3, radius: f32, dir: Vec3, max_distance: f32, layer_mask: i32, qti: QueryTriggerInteraction) -> Option<RaycastHit> {
    let (s, c) = capsule_shape(p0, p1, radius);
    sweep(&*s.0, c, Quat::IDENTITY, dir, max_distance, layer_mask, qti, false).into_iter().next()
}
pub fn capsule_cast_all(p0: Vec3, p1: Vec3, radius: f32, dir: Vec3, max_distance: f32, layer_mask: i32, qti: QueryTriggerInteraction) -> Vec<RaycastHit> {
    let (s, c) = capsule_shape(p0, p1, radius);
    sweep(&*s.0, c, Quat::IDENTITY, dir, max_distance, layer_mask, qti, true)
}
/// `Physics.BoxCast(center, halfExtents, direction, out hit, orientation, maxDistance, layerMask, qti)`.
pub fn box_cast(center: Vec3, half: Vec3, dir: Vec3, rot: Quat, max_distance: f32, layer_mask: i32, qti: QueryTriggerInteraction) -> Option<RaycastHit> {
    let h = half.abs().max(Vec3::splat(1e-5));
    let s = SharedShape::cuboid(h.x, h.y, h.z);
    sweep(&*s.0, center, rot, dir, max_distance, layer_mask, qti, false).into_iter().next()
}

// ------------------------------------------------------------------ overlaps

fn overlap(shape: &dyn Shape, pos: Vec3, rot: Quat, mask: i32, qti: QueryTriggerInteraction) -> Vec<Gc<Collider>> {
    sim::ensure_synced();
    let p = phys();
    let trig = hit_triggers(qti, &p);
    let pred = |_h, c: &rapier3d::geometry::Collider| accept(c.user_data, mask, trig);
    let qp = p.w.query_pipeline_with_filter(QueryFilter::default().predicate(&pred));
    let mut v: Vec<Gc<Collider>> = qp.intersect_shape(pose(pos, rot), shape).filter_map(|(_, c)| col_of(&p, c.user_data)).collect();
    v.sort_by_key(|c| c.st.id);
    v
}

/// `Physics.OverlapSphere(position, radius, layerMask, qti)`.
pub fn overlap_sphere(pos: Vec3, radius: f32, layer_mask: i32, qti: QueryTriggerInteraction) -> Vec<Gc<Collider>> {
    let s = SharedShape::ball(radius.max(1e-5));
    overlap(&*s.0, pos, Quat::IDENTITY, layer_mask, qti)
}
/// `Physics.OverlapBox(center, halfExtents, orientation, layerMask, qti)`.
pub fn overlap_box(center: Vec3, half: Vec3, rot: Quat, layer_mask: i32, qti: QueryTriggerInteraction) -> Vec<Gc<Collider>> {
    let h = half.abs().max(Vec3::splat(1e-5));
    let s = SharedShape::cuboid(h.x, h.y, h.z);
    overlap(&*s.0, center, rot, layer_mask, qti)
}
/// `Physics.OverlapCapsule(point0, point1, radius, layerMask, qti)`.
pub fn overlap_capsule(p0: Vec3, p1: Vec3, radius: f32, layer_mask: i32, qti: QueryTriggerInteraction) -> Vec<Gc<Collider>> {
    let (s, c) = capsule_shape(p0, p1, radius);
    overlap(&*s.0, c, Quat::IDENTITY, layer_mask, qti)
}
pub fn check_sphere(pos: Vec3, radius: f32, layer_mask: i32, qti: QueryTriggerInteraction) -> bool {
    !overlap_sphere(pos, radius, layer_mask, qti).is_empty()
}
pub fn check_box(center: Vec3, half: Vec3, rot: Quat, layer_mask: i32, qti: QueryTriggerInteraction) -> bool {
    !overlap_box(center, half, rot, layer_mask, qti).is_empty()
}
pub fn check_capsule(p0: Vec3, p1: Vec3, radius: f32, layer_mask: i32, qti: QueryTriggerInteraction) -> bool {
    !overlap_capsule(p0, p1, radius, layer_mask, qti).is_empty()
}

// ------------------------------------------------------------------ per-collider queries

/// A collider's shape placed at the given transform pose (its own lossy scale).
fn shape_at(c: &Gc<Collider>, pos: Vec3, rot: Quat) -> Option<(SharedShape, rapier3d::math::Pose)> {
    let (_, _, scale) = world_trs(&c.base.transform());
    let (s, off) = match (&c.st.shape, c.st.handle.is_some()) {
        (Some(s), true) => (s.clone(), c.st.offset),
        _ => sim::build_shape(c, scale)?,
    };
    Some((s, pose(pos + rot * off, rot)))
}

/// `Physics.ComputePenetration(a, posA, rotA, b, posB, rotB, out direction, out distance)`:
/// the direction to move A and the distance to separate them, if they overlap.
pub fn compute_penetration(a: &Gc<Collider>, pa: Vec3, ra: Quat, b: &Gc<Collider>, pb: Vec3, rb: Quat) -> Option<(Vec3, f32)> {
    let (sa, posa) = shape_at(a, pa, ra)?;
    let (sb, posb) = shape_at(b, pb, rb)?;
    let c = rapier3d::parry::query::contact(&posa, &*sa.0, &posb, &*sb.0, 0.0).ok()??;
    if c.dist >= 0.0 { return None; }
    Some((-gv(c.normal1).normalize_or_zero(), -c.dist))
}

/// `Physics.ClosestPoint(point, collider, position, rotation)`.
pub fn closest_point(point: Vec3, c: &Gc<Collider>, pos: Vec3, rot: Quat) -> Vec3 {
    let Some((s, ps)) = shape_at(c, pos, rot) else { return point };
    gv(s.project_point(&ps, rv(point), true).point)
}

pub(crate) fn collider_closest_point(c: &Gc<Collider>, point: Vec3) -> Vec3 {
    sim::ensure_synced();
    let p = phys();
    if let Some(co) = c.st.handle.and_then(|h| p.w.colliders.get(h)) {
        return gv(co.shape().project_point(co.position(), rv(point), true).point);
    }
    let (pos, rot, _) = world_trs(&c.base.transform());
    drop(p);
    closest_point(point, c, pos, rot)
}

pub(crate) fn collider_raycast(c: &Gc<Collider>, origin: Vec3, dir: Vec3, max_distance: f32) -> Option<RaycastHit> {
    sim::ensure_synced();
    let p = phys();
    let co = c.st.handle.and_then(|h| p.w.colliders.get(h))?;
    let d = dir.normalize_or_zero();
    if d == Vec3::ZERO { return None; }
    let max = if max_distance.is_finite() { max_distance.max(0.0) } else { 1.0e30 };
    let ray = Ray::new(rv(origin), rv(d));
    let (t, n, tri) = ray_one(co, &ray, max, p.settings.queries_hit_backfaces, false)?;
    Some(RaycastHit { point: origin + d * t, normal: n, distance: t, collider: c.clone(), triangle_index: tri })
}
