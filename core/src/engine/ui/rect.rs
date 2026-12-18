//! RectTransform (UnityEngine.RectTransform) on top of `Transform::rect`.
//!
//! Unity keeps anchoredPosition and derives localPosition from it and the parent's rect. Here
//! `local_position` stays the truth (scene.rs and game code write it directly, e.g. `rt.position = p`),
//! and anchoredPosition is re-derived from it whenever needed ("absorb"). When a rect changes size, its
//! descendants' anchored positions are absorbed first, then their local positions recomputed ("sync"),
//! so children keep their anchored offsets the way Unity's do.

use super::RectData;
use crate::engine::gc::Gc;
use crate::engine::scene::{GameObject, Transform};
use glam::{Vec2, Vec3};

#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct Rect {
    pub x: f32,
    pub y: f32,
    pub width: f32,
    pub height: f32,
}

impl Rect {
    pub fn new(x: f32, y: f32, w: f32, h: f32) -> Rect { Rect { x, y, width: w, height: h } }
    pub fn min_max(min: Vec2, max: Vec2) -> Rect { Rect::new(min.x, min.y, max.x - min.x, max.y - min.y) }
    pub fn position(&self) -> Vec2 { Vec2::new(self.x, self.y) }
    pub fn size(&self) -> Vec2 { Vec2::new(self.width, self.height) }
    pub fn min(&self) -> Vec2 { Vec2::new(self.x, self.y) }
    pub fn max(&self) -> Vec2 { Vec2::new(self.x + self.width, self.y + self.height) }
    pub fn x_min(&self) -> f32 { self.x }
    pub fn y_min(&self) -> f32 { self.y }
    pub fn x_max(&self) -> f32 { self.x + self.width }
    pub fn y_max(&self) -> f32 { self.y + self.height }
    pub fn center(&self) -> Vec2 { Vec2::new(self.x + self.width * 0.5, self.y + self.height * 0.5) }
    /// Rect.Contains (min inclusive, max exclusive).
    pub fn contains(&self, p: Vec2) -> bool { p.x >= self.x && p.x < self.x_max() && p.y >= self.y && p.y < self.y_max() }
    pub fn intersect(&self, o: &Rect) -> Rect {
        let lo = self.min().max(o.min());
        let hi = self.max().min(o.max()).max(lo);
        Rect::min_max(lo, hi)
    }
}

#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub enum Axis {
    Horizontal = 0,
    Vertical = 1,
}

#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub enum Edge {
    Left = 0,
    Right = 1,
    Top = 2,
    Bottom = 3,
}

fn ax(v: Vec2, a: usize) -> f32 { if a == 0 { v.x } else { v.y } }
fn set_ax(v: &mut Vec2, a: usize, f: f32) { if a == 0 { v.x = f } else { v.y = f } }

/// Makes `go`'s Transform a RectTransform (defaults: anchors and pivot at the centre, 100x100).
pub fn make_rect(go: &Gc<GameObject>) -> Gc<Transform> {
    let mut t = go.transform.clone();
    if t.rect.is_none() { t.rect = Some(Box::default()); }
    t
}

/// A new active UI GameObject (RectTransform) under `parent` (keeping local values, like
/// `new GameObject(name, typeof(RectTransform))` + `SetParent(parent, false)`).
pub fn new_ui_object(name: &str, parent: Option<&Gc<Transform>>) -> Gc<GameObject> {
    let go = GameObject::new(name);
    let t = make_rect(&go);
    if let Some(p) = parent {
        go.clone().layer = p.game_object().layer;
        set_parent(&t, Some(p), false);
    }
    go
}

fn parent_rect(t: &Transform) -> Option<Rect> {
    let p = t.parent()?;
    p.rect.as_ref()?;
    Some(rect_of(&p))
}

fn rect_of(t: &Transform) -> Rect {
    let r = t.rect.as_deref().copied().unwrap_or_default();
    let ps = parent_rect(t).map(|p| p.size()).unwrap_or(Vec2::ZERO);
    let size = ps * (r.anchor_max - r.anchor_min) + r.size_delta;
    Rect::new(-r.pivot.x * size.x, -r.pivot.y * size.y, size.x, size.y)
}

/// The anchor reference point in the parent's local space (where anchoredPosition is measured from).
fn ref_point(t: &Transform) -> Option<Vec2> {
    let pr = parent_rect(t)?;
    let r = t.rect.as_deref()?;
    let a = r.anchor_min + (r.anchor_max - r.anchor_min) * r.pivot;
    Some(pr.position() + pr.size() * a)
}

/// anchoredPosition := localPosition - reference point (this object only).
fn absorb(t: &Gc<Transform>) {
    let mut tm = t.clone();
    if tm.rect.is_none() { return; }
    let lp = Vec2::new(tm.local_position.x, tm.local_position.y);
    match ref_point(&tm) {
        Some(rp) => tm.rect.as_mut().unwrap().anchored_position = lp - rp,
        None => tm.rect.as_mut().unwrap().anchored_position = lp,
    }
}

pub(crate) fn absorb_tree(t: &Gc<Transform>) {
    absorb(t);
    for c in t.children.clone() { if c.rect.is_some() { absorb_tree(&c); } }
}

/// localPosition := reference point + anchoredPosition, for `t` and its descendants.
pub(crate) fn sync_tree(t: &Gc<Transform>) {
    let mut tm = t.clone();
    if tm.rect.is_none() { return; }
    let ap = tm.rect.as_ref().unwrap().anchored_position;
    let p = ref_point(&tm).unwrap_or(Vec2::ZERO) + ap;
    tm.local_position.x = p.x;
    tm.local_position.y = p.y;
    for c in tm.children.clone() { if c.rect.is_some() { sync_tree(&c); } }
}

/// Runs `f` on the RectData with Unity's semantics: anchored positions of the subtree are kept.
fn edit(t: &Gc<Transform>, f: impl FnOnce(&mut RectData)) {
    let mut tm = t.clone();
    if tm.rect.is_none() { tm.rect = Some(Box::default()); }
    absorb_tree(t);
    let before = **tm.rect.as_ref().unwrap();
    f(tm.rect.as_mut().unwrap());
    if **tm.rect.as_ref().unwrap() == before { return; }
    sync_tree(t);
}

/// Absorb + sync a whole tree (after something moved/resized outside the setters, e.g. the canvas).
pub fn refresh_tree(t: &Gc<Transform>) {
    absorb_tree(t);
    sync_tree(t);
}

/// `t.SetParent(parent, worldPositionStays)` for UI objects: like scene::set_parent, but with
/// worldPositionStays = false the anchoredPosition (not the localPosition) is kept, as in Unity.
pub fn set_parent(t: &Gc<Transform>, parent: Option<&Gc<Transform>>, world_position_stays: bool) {
    crate::engine::scene::set_parent(t, parent, world_position_stays);
}

/// Called by scene::set_parent before re-parenting: the anchoredPosition to keep.
pub(crate) fn before_reparent(t: &Gc<Transform>) -> Option<Vec2> {
    if t.rect.is_none() { return None; }
    absorb(t);
    Some(t.rect.as_ref().unwrap().anchored_position)
}

/// Called by scene::set_parent after re-parenting.
pub(crate) fn after_reparent(t: &Gc<Transform>, kept: Option<Vec2>, world_position_stays: bool) {
    let Some(ap) = kept else { return };
    let mut tm = t.clone();
    if world_position_stays {
        absorb_tree(t);
    } else {
        tm.rect.as_mut().unwrap().anchored_position = ap;
        for c in tm.children.clone() { if c.rect.is_some() { absorb_tree(&c); } }
    }
    sync_tree(t);
}

pub fn get_sibling_index(t: &Gc<Transform>) -> usize {
    t.parent().map(|p| p.children.iter().position(|c| Gc::ptr_eq(c, t)).unwrap_or(0)).unwrap_or(0)
}
pub fn set_sibling_index(t: &Gc<Transform>, i: usize) {
    let Some(mut p) = t.parent() else { return };
    p.children.retain(|c| !Gc::ptr_eq(c, t));
    let i = i.min(p.children.len());
    p.children.insert(i, t.clone());
}
pub fn set_as_first_sibling(t: &Gc<Transform>) { set_sibling_index(t, 0); }
pub fn set_as_last_sibling(t: &Gc<Transform>) { set_sibling_index(t, usize::MAX); }

/// RectTransform members on `Gc<Transform>`. Setters keep children's anchoredPositions (Unity).
pub trait RectTransformExt {
    fn is_rect(&self) -> bool;
    fn rect_data(&self) -> RectData;
    fn rect(&self) -> Rect;
    fn anchor_min(&self) -> Vec2;
    fn anchor_max(&self) -> Vec2;
    fn pivot(&self) -> Vec2;
    fn size_delta(&self) -> Vec2;
    fn anchored_position(&self) -> Vec2;
    fn offset_min(&self) -> Vec2;
    fn offset_max(&self) -> Vec2;
    fn set_anchor_min(&self, v: Vec2);
    fn set_anchor_max(&self, v: Vec2);
    /// anchorMin = anchorMax = v.
    fn set_anchors(&self, min: Vec2, max: Vec2);
    fn set_pivot(&self, v: Vec2);
    fn set_size_delta(&self, v: Vec2);
    fn set_anchored_position(&self, v: Vec2);
    fn set_offset_min(&self, v: Vec2);
    fn set_offset_max(&self, v: Vec2);
    fn set_size_with_current_anchors(&self, axis: Axis, size: f32);
    fn set_inset_and_size_from_parent_edge(&self, edge: Edge, inset: f32, size: f32);
    /// Corners in world space: bottom-left, top-left, top-right, bottom-right.
    fn get_world_corners(&self) -> [Vec3; 4];
    fn get_local_corners(&self) -> [Vec3; 4];
    /// The size of the parent's rect (zero without a RectTransform parent).
    fn parent_size(&self) -> Vec2;
}

impl RectTransformExt for Gc<Transform> {
    fn is_rect(&self) -> bool { self.rect.is_some() }
    fn rect_data(&self) -> RectData {
        absorb(self);
        self.rect.as_deref().copied().unwrap_or_default()
    }
    fn rect(&self) -> Rect { rect_of(self) }
    fn anchor_min(&self) -> Vec2 { self.rect_data().anchor_min }
    fn anchor_max(&self) -> Vec2 { self.rect_data().anchor_max }
    fn pivot(&self) -> Vec2 { self.rect_data().pivot }
    fn size_delta(&self) -> Vec2 { self.rect_data().size_delta }
    fn anchored_position(&self) -> Vec2 { self.rect_data().anchored_position }
    fn offset_min(&self) -> Vec2 {
        let r = self.rect_data();
        r.anchored_position - r.size_delta * r.pivot
    }
    fn offset_max(&self) -> Vec2 {
        let r = self.rect_data();
        r.anchored_position + r.size_delta * (Vec2::ONE - r.pivot)
    }
    fn set_anchor_min(&self, v: Vec2) { edit(self, |r| r.anchor_min = v) }
    fn set_anchor_max(&self, v: Vec2) { edit(self, |r| r.anchor_max = v) }
    fn set_anchors(&self, min: Vec2, max: Vec2) { edit(self, |r| { r.anchor_min = min; r.anchor_max = max; }) }
    fn set_pivot(&self, v: Vec2) { edit(self, |r| r.pivot = v) }
    fn set_size_delta(&self, v: Vec2) { edit(self, |r| r.size_delta = v) }
    fn set_anchored_position(&self, v: Vec2) { edit(self, |r| r.anchored_position = v) }
    fn set_offset_min(&self, v: Vec2) {
        edit(self, |r| {
            let offset = v - (r.anchored_position - r.size_delta * r.pivot);
            r.size_delta -= offset;
            r.anchored_position += offset * (Vec2::ONE - r.pivot);
        })
    }
    fn set_offset_max(&self, v: Vec2) {
        edit(self, |r| {
            let offset = v - (r.anchored_position + r.size_delta * (Vec2::ONE - r.pivot));
            r.size_delta += offset;
            r.anchored_position += offset * r.pivot;
        })
    }
    fn set_size_with_current_anchors(&self, axis: Axis, size: f32) {
        let a = axis as usize;
        let ps = self.parent_size();
        edit(self, |r| {
            let v = size - ax(ps, a) * (ax(r.anchor_max, a) - ax(r.anchor_min, a));
            set_ax(&mut r.size_delta, a, v);
        })
    }
    fn set_inset_and_size_from_parent_edge(&self, edge: Edge, inset: f32, size: f32) {
        let a = if edge == Edge::Top || edge == Edge::Bottom { 1 } else { 0 };
        let end = edge == Edge::Top || edge == Edge::Right;
        edit(self, |r| {
            let anchor = if end { 1.0 } else { 0.0 };
            set_ax(&mut r.anchor_min, a, anchor);
            set_ax(&mut r.anchor_max, a, anchor);
            set_ax(&mut r.size_delta, a, size);
            let p = ax(r.pivot, a);
            let pos = if end { -inset - size * (1.0 - p) } else { inset + size * p };
            set_ax(&mut r.anchored_position, a, pos);
        })
    }
    fn get_local_corners(&self) -> [Vec3; 4] {
        let r = self.rect();
        [
            Vec3::new(r.x_min(), r.y_min(), 0.0),
            Vec3::new(r.x_min(), r.y_max(), 0.0),
            Vec3::new(r.x_max(), r.y_max(), 0.0),
            Vec3::new(r.x_max(), r.y_min(), 0.0),
        ]
    }
    fn get_world_corners(&self) -> [Vec3; 4] {
        let m = self.local_to_world();
        self.get_local_corners().map(|c| m.transform_point3(c))
    }
    fn parent_size(&self) -> Vec2 { parent_rect(self).map(|r| r.size()).unwrap_or(Vec2::ZERO) }
}

/// RectTransformUtility.ScreenPointToLocalPointInRectangle for screen-space canvases (cam = None):
/// the point in `t`'s local space (z = 0 plane).
pub fn screen_point_to_local(t: &Gc<Transform>, screen: Vec2) -> Option<Vec2> {
    let inv = t.local_to_world().inverse();
    // Ray straight into the screen (overlay): intersect the rect's plane.
    let o = inv.transform_point3(Vec3::new(screen.x, screen.y, -1000.0));
    let d = inv.transform_vector3(Vec3::Z);
    if d.z.abs() < 1e-6 { return None; }
    let k = -o.z / d.z;
    let p = o + d * k;
    Some(Vec2::new(p.x, p.y))
}

/// RectTransformUtility.RectangleContainsScreenPoint (overlay).
pub fn rectangle_contains_screen_point(t: &Gc<Transform>, screen: Vec2) -> bool {
    screen_point_to_local(t, screen).map(|p| t.rect().contains(p)).unwrap_or(false)
}

#[cfg(test)]
mod tests {
    use super::*;

    fn root(w: f32, h: f32) -> Gc<Transform> {
        let go = GameObject::new("root");
        let t = make_rect(&go);
        t.set_size_delta(Vec2::new(w, h));
        t
    }

    #[test]
    fn stretch_and_offsets() {
        let r = root(800.0, 600.0);
        let c = new_ui_object("c", Some(&r)).transform.clone();
        c.set_anchors(Vec2::ZERO, Vec2::ONE);
        c.set_offset_min(Vec2::new(8.0, 8.0));
        c.set_offset_max(Vec2::new(-8.0, -8.0));
        let rc = c.rect();
        assert_eq!(rc.size(), Vec2::new(784.0, 584.0));
        assert_eq!(c.size_delta(), Vec2::new(-16.0, -16.0));
        assert_eq!(c.anchored_position(), Vec2::ZERO);
        let wc = c.get_world_corners();
        assert_eq!(wc[0], Vec3::new(-392.0, -292.0, 0.0));
        assert_eq!(wc[2], Vec3::new(392.0, 292.0, 0.0));
    }

    #[test]
    fn top_left_pivot_and_anchor() {
        let r = root(800.0, 600.0);
        let c = new_ui_object("c", Some(&r)).transform.clone();
        // DynaGUI "topleft" with margin 16.
        c.set_pivot(Vec2::new(0.0, 1.0));
        c.set_anchors(Vec2::new(0.0, 1.0), Vec2::new(0.0, 1.0));
        c.set_anchored_position(Vec2::new(16.0, -16.0));
        c.set_size_delta(Vec2::new(100.0, 40.0));
        let wc = c.get_world_corners();
        assert_eq!(wc[1], Vec3::new(-400.0 + 16.0, 300.0 - 16.0, 0.0));
        assert_eq!(wc[3], Vec3::new(-400.0 + 116.0, 300.0 - 56.0, 0.0));
        assert_eq!(c.offset_min(), Vec2::new(16.0, -56.0));
        assert_eq!(c.offset_max(), Vec2::new(116.0, -16.0));
    }

    #[test]
    fn size_with_current_anchors_and_parent_resize() {
        let r = root(800.0, 600.0);
        let row = new_ui_object("row", Some(&r)).transform.clone();
        row.set_anchors(Vec2::new(0.0, 0.25), Vec2::new(1.0, 0.75));
        row.set_size_delta(Vec2::ZERO);
        assert_eq!(row.rect().size(), Vec2::new(800.0, 300.0));
        let b = new_ui_object("b", Some(&row)).transform.clone();
        b.set_anchors(Vec2::new(1.0, 1.0), Vec2::new(1.0, 1.0));
        b.set_pivot(Vec2::new(1.0, 1.0));
        b.set_anchored_position(Vec2::new(-10.0, -10.0));
        b.set_size_with_current_anchors(Axis::Horizontal, 50.0);
        b.set_size_with_current_anchors(Axis::Vertical, 20.0);
        assert_eq!(b.local_position.truncate(), Vec2::new(390.0, 140.0));
        // Resizing the parent keeps the child's anchoredPosition (it follows its anchor).
        r.set_size_delta(Vec2::new(1000.0, 600.0));
        assert_eq!(b.anchored_position(), Vec2::new(-10.0, -10.0));
        assert_eq!(b.local_position.truncate(), Vec2::new(490.0, 140.0));
        // Writing the position directly moves anchoredPosition (rt.position = ...).
        let mut bm = b.clone();
        bm.local_position.x = 480.0;
        assert_eq!(b.anchored_position(), Vec2::new(-20.0, -10.0));
    }

    #[test]
    fn inset_from_edge() {
        let r = root(400.0, 300.0);
        let c = new_ui_object("c", Some(&r)).transform.clone();
        c.set_inset_and_size_from_parent_edge(Edge::Top, 10.0, 30.0);
        c.set_inset_and_size_from_parent_edge(Edge::Left, 5.0, 100.0);
        let rc = c.get_world_corners();
        assert_eq!(rc[1], Vec3::new(-195.0, 140.0, 0.0));
        assert_eq!(rc[3], Vec3::new(-95.0, 110.0, 0.0));
    }

    #[test]
    fn reparent_keeps_anchored_position() {
        let a = root(400.0, 300.0);
        let b = new_ui_object("b", Some(&a)).transform.clone();
        b.set_anchors(Vec2::ZERO, Vec2::ZERO);
        b.set_anchored_position(Vec2::new(10.0, 20.0));
        let c = root(100.0, 100.0);
        set_parent(&b, Some(&c), false);
        assert_eq!(b.anchored_position(), Vec2::new(10.0, 20.0));
        assert_eq!(b.local_position.truncate(), Vec2::new(-40.0, -30.0));
    }
}
