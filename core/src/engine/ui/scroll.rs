//! Scrollbar and ScrollRect (UnityEngine.UI).

use super::canvas::fresh_base;
use super::events::{MoveDirection, PointerEventData};
use super::rect::{screen_point_to_local, Rect, RectTransformExt};
use super::selectable::{Selectable, SelectableRef};
use super::widgets::Direction;
use super::UnityEvent;
use crate::engine::gc::Gc;
use crate::engine::scene::{Base, Component, Remap, Transform, MSG_LATE};
use glam::{Vec2, Vec3};

fn ax(v: Vec2, a: usize) -> f32 { if a == 0 { v.x } else { v.y } }
fn set_ax(v: &mut Vec2, a: usize, f: f32) { if a == 0 { v.x = f } else { v.y = f } }

// ---------------------------------------------------------------- Scrollbar

#[derive(Clone)]
pub struct Scrollbar {
    pub base: Base,
    pub sel: Selectable,
    pub handle_rect: Option<Gc<Transform>>,
    pub direction: Direction,
    pub value: f32,
    pub size: f32,
    pub number_of_steps: i32,
    pub on_value_changed: UnityEvent<f32>,
    pub(crate) offset: Vec2,
}

impl Default for Scrollbar {
    fn default() -> Self {
        Scrollbar { base: Base::default(), sel: Selectable::default(), handle_rect: None, direction: Direction::LeftToRight, value: 0.0, size: 0.2, number_of_steps: 0, on_value_changed: UnityEvent::default(), offset: Vec2::ZERO }
    }
}

impl Component for Scrollbar {
    crate::component_base!(Scrollbar, 0);
    fn on_enable(self: Gc<Self>) { SelectableRef::Scrollbar(self.clone()).register(); self.update_visuals(); }
    fn on_disable(self: Gc<Self>) { SelectableRef::Scrollbar(self).unregister(); }
    fn clone_box(&self) -> Option<Box<dyn Component>> { Some(Box::new(Scrollbar { base: fresh_base(&self.base), ..self.clone() })) }
    fn remap(&mut self, map: &Remap) {
        self.sel.remap_refs(map);
        if let Some(h) = self.handle_rect.clone() { self.handle_rect = Some(map.transform(&h)); }
    }
}

impl Scrollbar {
    pub fn horizontal(&self) -> bool { self.direction.axis() == 0 }
    fn stepped(&self, v: f32) -> f32 {
        let mut v = v.clamp(0.0, 1.0);
        if self.number_of_steps > 1 { let n = (self.number_of_steps - 1) as f32; v = (v * n).round() / n; }
        v
    }
    pub fn set_value(self: &Gc<Self>, v: f32) { self.set(v, true); }
    pub fn set_value_without_notify(self: &Gc<Self>, v: f32) { self.set(v, false); }
    fn set(self: &Gc<Self>, v: f32, send: bool) {
        let n = self.stepped(v);
        let s = self.m();
        if s.value == n { return; }
        s.value = n;
        self.update_visuals();
        if send { self.on_value_changed.invoke(n); }
    }
    pub fn set_size(self: &Gc<Self>, v: f32) { let s = self.m(); s.size = v.clamp(0.0, 1.0); self.update_visuals(); }
    pub fn update_visuals(self: &Gc<Self>) {
        let Some(h) = self.handle_rect.clone() else { return };
        let a = self.direction.axis();
        let mv = self.value.clamp(0.0, 1.0) * (1.0 - self.size);
        let mut amin = Vec2::ZERO;
        let mut amax = Vec2::ONE;
        if self.direction.reverse() {
            set_ax(&mut amin, a, 1.0 - mv - self.size);
            set_ax(&mut amax, a, 1.0 - mv);
        } else {
            set_ax(&mut amin, a, mv);
            set_ax(&mut amax, a, mv + self.size);
        }
        h.set_anchors(amin, amax);
    }
    fn step(&self) -> f32 { if self.number_of_steps > 1 { 1.0 / (self.number_of_steps - 1) as f32 } else { 0.1 } }
    pub fn on_move(self: &Gc<Self>, dir: MoveDirection, r: &SelectableRef) {
        if !r.is_active() || !r.is_interactable() { return r.base_on_move(dir); }
        let a = self.direction.axis();
        let rev = self.direction.reverse();
        let st = self.step();
        match dir {
            MoveDirection::Left if a == 0 && r.find_selectable_on_left().is_none() => self.set(if rev { self.value + st } else { self.value - st }, true),
            MoveDirection::Right if a == 0 && r.find_selectable_on_right().is_none() => self.set(if rev { self.value - st } else { self.value + st }, true),
            MoveDirection::Up if a == 1 && r.find_selectable_on_up().is_none() => self.set(if rev { self.value - st } else { self.value + st }, true),
            MoveDirection::Down if a == 1 && r.find_selectable_on_down().is_none() => self.set(if rev { self.value + st } else { self.value - st }, true),
            _ => r.base_on_move(dir),
        }
    }
    fn container(&self) -> Option<Gc<Transform>> { self.handle_rect.as_ref().and_then(|h| h.parent()) }
    pub fn on_pointer_down(self: &Gc<Self>, e: &PointerEventData) {
        self.m().offset = Vec2::ZERO;
        if let Some(h) = self.handle_rect.clone() {
            if super::rect::rectangle_contains_screen_point(&h, e.position) {
                if let Some(p) = screen_point_to_local(&h, e.position) { self.m().offset = p - h.rect().center(); }
                return;
            }
        }
        self.update_drag(e);
    }
    pub fn on_drag(self: &Gc<Self>, e: &PointerEventData) { self.update_drag(e); }
    fn update_drag(self: &Gc<Self>, e: &PointerEventData) {
        let (Some(c), Some(h)) = (self.container(), self.handle_rect.clone()) else { return };
        let a = self.direction.axis();
        let Some(p) = screen_point_to_local(&c, e.position) else { return };
        let cr = c.rect();
        let hs = ax(h.rect().size(), a);
        let remaining = ax(cr.size(), a) * (1.0 - self.size);
        if remaining <= 0.0 { return; }
        let pos = ax(p - self.offset - cr.position(), a) - hs * 0.5;
        let mut v = pos / remaining;
        if self.direction.reverse() { v = 1.0 - v; }
        self.set(v, true);
    }
}

// ---------------------------------------------------------------- ScrollRect

#[derive(Clone, Copy, Debug, PartialEq, Eq, Default)]
pub enum MovementType {
    Unrestricted = 0,
    #[default]
    Elastic = 1,
    Clamped = 2,
}

#[derive(Clone, Copy, Debug, PartialEq, Eq, Default)]
pub enum ScrollbarVisibility {
    #[default]
    Permanent = 0,
    AutoHide = 1,
    AutoHideAndExpandViewport = 2,
}

#[derive(Clone)]
pub struct ScrollRect {
    pub base: Base,
    pub content: Option<Gc<Transform>>,
    pub horizontal: bool,
    pub vertical: bool,
    pub movement_type: MovementType,
    pub elasticity: f32,
    pub inertia: bool,
    pub deceleration_rate: f32,
    pub scroll_sensitivity: f32,
    pub viewport: Option<Gc<Transform>>,
    pub horizontal_scrollbar: Option<Gc<Scrollbar>>,
    pub vertical_scrollbar: Option<Gc<Scrollbar>>,
    pub horizontal_scrollbar_visibility: ScrollbarVisibility,
    pub vertical_scrollbar_visibility: ScrollbarVisibility,
    pub horizontal_scrollbar_spacing: f32,
    pub vertical_scrollbar_spacing: f32,
    pub on_value_changed: UnityEvent<Vec2>,
    pub velocity: Vec2,
    pub(crate) dragging: bool,
    pub(crate) content_start: Vec2,
    pub(crate) pointer_start: Vec2,
    pub(crate) prev_pos: Vec2,
    pub(crate) prev_view: Rect,
    pub(crate) prev_content: Rect,
    pub(crate) listeners: Option<(u32, u32)>,
}

impl Default for ScrollRect {
    fn default() -> Self {
        ScrollRect {
            base: Base::default(),
            content: None,
            horizontal: true,
            vertical: true,
            movement_type: MovementType::Elastic,
            elasticity: 0.1,
            inertia: true,
            deceleration_rate: 0.135,
            scroll_sensitivity: 1.0,
            viewport: None,
            horizontal_scrollbar: None,
            vertical_scrollbar: None,
            horizontal_scrollbar_visibility: ScrollbarVisibility::Permanent,
            vertical_scrollbar_visibility: ScrollbarVisibility::Permanent,
            horizontal_scrollbar_spacing: 0.0,
            vertical_scrollbar_spacing: 0.0,
            on_value_changed: UnityEvent::default(),
            velocity: Vec2::ZERO,
            dragging: false,
            content_start: Vec2::ZERO,
            pointer_start: Vec2::ZERO,
            prev_pos: Vec2::ZERO,
            prev_view: Rect::default(),
            prev_content: Rect::default(),
            listeners: None,
        }
    }
}

impl Component for ScrollRect {
    crate::component_base!(ScrollRect, MSG_LATE);
    fn on_enable(self: Gc<Self>) {
        let s = self.m();
        let (mut a, mut b) = (0, 0);
        if let Some(h) = s.horizontal_scrollbar.clone() { let me = self.downgrade(); a = h.m().on_value_changed.add_listener(move |v| if let Some(m) = me.upgrade() { m.set_normalized_position(v, 0) }); }
        if let Some(v) = s.vertical_scrollbar.clone() { let me = self.downgrade(); b = v.m().on_value_changed.add_listener(move |x| if let Some(m) = me.upgrade() { m.set_normalized_position(x, 1) }); }
        s.listeners = Some((a, b));
    }
    fn on_disable(self: Gc<Self>) {
        let s = self.m();
        if let Some((a, b)) = s.listeners.take() {
            if let Some(h) = s.horizontal_scrollbar.clone() { h.m().on_value_changed.remove_listener(a); }
            if let Some(v) = s.vertical_scrollbar.clone() { v.m().on_value_changed.remove_listener(b); }
        }
        s.dragging = false;
        s.velocity = Vec2::ZERO;
    }
    fn late_update(self: Gc<Self>) { self.late(); }
    fn clone_box(&self) -> Option<Box<dyn Component>> { Some(Box::new(ScrollRect { base: fresh_base(&self.base), listeners: None, ..self.clone() })) }
    fn remap(&mut self, map: &Remap) {
        if let Some(c) = self.content.clone() { self.content = Some(map.transform(&c)); }
        if let Some(c) = self.viewport.clone() { self.viewport = Some(map.transform(&c)); }
        if let Some(c) = self.horizontal_scrollbar.clone() { self.horizontal_scrollbar = Some(map.comp(&c)); }
        if let Some(c) = self.vertical_scrollbar.clone() { self.vertical_scrollbar = Some(map.comp(&c)); }
    }
}

impl ScrollRect {
    pub fn view_rect(&self) -> Gc<Transform> { self.viewport.clone().unwrap_or_else(|| self.base.transform()) }

    /// (viewBounds, contentBounds) in the view rect's space, content adjusted like Unity's AdjustBounds.
    fn bounds(&self) -> (Rect, Rect) {
        let v = self.view_rect();
        let vb = v.rect();
        let Some(c) = self.content.clone() else { return (vb, vb) };
        let inv = v.local_to_world().inverse();
        let mut lo = Vec2::splat(f32::MAX);
        let mut hi = Vec2::splat(f32::MIN);
        for p in c.get_world_corners() {
            let q = inv.transform_point3(p).truncate();
            lo = lo.min(q);
            hi = hi.max(q);
        }
        let mut size = hi - lo;
        let mut center = (lo + hi) * 0.5;
        let pivot = c.pivot();
        let excess = vb.size() - size;
        if excess.x > 0.0 { center.x -= excess.x * (pivot.x - 0.5); size.x = vb.width; }
        if excess.y > 0.0 { center.y -= excess.y * (pivot.y - 0.5); size.y = vb.height; }
        (vb, Rect::min_max(center - size * 0.5, center + size * 0.5))
    }

    fn calculate_offset(&self, delta: Vec2) -> Vec2 {
        let mut off = Vec2::ZERO;
        if self.movement_type == MovementType::Unrestricted { return off; }
        let (vb, cb) = self.bounds();
        let (mut min, mut max) = (cb.min(), cb.max());
        if self.horizontal {
            min.x += delta.x; max.x += delta.x;
            let max_off = vb.x_max() - max.x;
            let min_off = vb.x_min() - min.x;
            if min_off < -0.001 { off.x = min_off; } else if max_off > 0.001 { off.x = max_off; }
        }
        if self.vertical {
            min.y += delta.y; max.y += delta.y;
            let max_off = vb.y_max() - max.y;
            let min_off = vb.y_min() - min.y;
            if max_off > 0.001 { off.y = max_off; } else if min_off < -0.001 { off.y = min_off; }
        }
        off
    }

    pub fn set_content_anchored_position(self: &Gc<Self>, p: Vec2) {
        let Some(c) = self.content.clone() else { return };
        let cur = c.anchored_position();
        let mut p = p;
        if !self.horizontal { p.x = cur.x; }
        if !self.vertical { p.y = cur.y; }
        if p != cur { c.set_anchored_position(p); }
    }

    pub fn normalized_position(&self, a: usize) -> f32 {
        let (vb, cb) = self.bounds();
        let (cs, vs) = (ax(cb.size(), a), ax(vb.size(), a));
        if cs <= vs || (cs - vs).abs() < 1e-4 { return if ax(vb.min(), a) > ax(cb.min(), a) { 1.0 } else { 0.0 }; }
        (ax(vb.min(), a) - ax(cb.min(), a)) / (cs - vs)
    }
    pub fn horizontal_normalized_position(&self) -> f32 { self.normalized_position(0) }
    pub fn vertical_normalized_position(&self) -> f32 { self.normalized_position(1) }
    pub fn set_horizontal_normalized_position(self: &Gc<Self>, v: f32) { self.set_normalized_position(v, 0) }
    pub fn set_vertical_normalized_position(self: &Gc<Self>, v: f32) { self.set_normalized_position(v, 1) }
    pub fn set_normalized_position(self: &Gc<Self>, v: f32, a: usize) {
        let Some(c) = self.content.clone() else { return };
        let (vb, cb) = self.bounds();
        let hidden = ax(cb.size(), a) - ax(vb.size(), a);
        let content_min = ax(vb.min(), a) - v * hidden;
        let mut lp = Vec2::new(c.local_position.x, c.local_position.y);
        let new = ax(lp, a) + content_min - ax(cb.min(), a);
        if (ax(lp, a) - new).abs() > 0.01 {
            set_ax(&mut lp, a, new);
            let mut cm = c.clone();
            cm.local_position.x = lp.x;
            cm.local_position.y = lp.y;
            super::rect::refresh_tree(&c);
            set_ax(&mut self.m().velocity, a, 0.0);
        }
    }
    pub fn stop_movement(self: &Gc<Self>) { self.m().velocity = Vec2::ZERO; }

    fn late(self: &Gc<Self>) {
        let s = self.m();
        let Some(c) = s.content.clone() else { return };
        let dt = crate::engine::time::unscaled_delta_time();
        let off = s.calculate_offset(Vec2::ZERO);
        if !s.dragging && (off != Vec2::ZERO || s.velocity != Vec2::ZERO) && dt > 0.0 {
            let mut pos = c.anchored_position();
            for a in 0..2 {
                if s.movement_type == MovementType::Elastic && ax(off, a) != 0.0 {
                    let mut speed = ax(s.velocity, a);
                    let cur = ax(pos, a);
                    let v = smooth_damp(cur, cur + ax(off, a), &mut speed, s.elasticity, dt);
                    if speed.abs() < 1.0 { speed = 0.0; }
                    set_ax(&mut pos, a, v);
                    set_ax(&mut s.velocity, a, speed);
                } else if s.inertia {
                    let mut vel = ax(s.velocity, a) * s.deceleration_rate.powf(dt);
                    if vel.abs() < 1.0 { vel = 0.0; }
                    set_ax(&mut s.velocity, a, vel);
                    let np = ax(pos, a) + vel * dt;
                    set_ax(&mut pos, a, np);
                } else {
                    set_ax(&mut s.velocity, a, 0.0);
                }
            }
            if s.movement_type == MovementType::Clamped {
                let o = s.calculate_offset(pos - c.anchored_position());
                pos += o;
            }
            self.set_content_anchored_position(pos);
        }
        if s.dragging && s.inertia && dt > 0.0 {
            let nv = (c.anchored_position() - s.prev_pos) / dt;
            s.velocity = s.velocity.lerp(nv, (dt * 10.0).min(1.0));
        }
        let (vb, cb) = s.bounds();
        let p = c.anchored_position();
        if vb != s.prev_view || cb != s.prev_content || p != s.prev_pos {
            self.update_scrollbars(off);
            let np = Vec2::new(s.normalized_position(0), s.normalized_position(1));
            s.on_value_changed.invoke(np);
            s.prev_view = vb;
            s.prev_content = cb;
            s.prev_pos = p;
        }
        self.update_scrollbar_layout();
    }

    /// AutoHide / AutoHideAndExpandViewport (ScrollRect.SetLayoutHorizontal/Vertical +
    /// UpdateScrollbarVisibility + UpdateScrollbarLayout).
    fn update_scrollbar_layout(self: &Gc<Self>) {
        let s = self.m();
        let hb = s.horizontal_scrollbar.clone();
        let vb_ = s.vertical_scrollbar.clone();
        let hexp = hb.is_some() && s.horizontal_scrollbar_visibility == ScrollbarVisibility::AutoHideAndExpandViewport;
        let vexp = vb_.is_some() && s.vertical_scrollbar_visibility == ScrollbarVisibility::AutoHideAndExpandViewport;
        let bar_w = vb_.as_ref().map(|b| b.base.transform().rect().width).unwrap_or(0.0);
        let bar_h = hb.as_ref().map(|b| b.base.transform().rect().height).unwrap_or(0.0);
        let (vb, cb) = s.bounds();
        let mut h_needed = cb.width > vb.width + 0.01;
        let mut v_needed = cb.height > vb.height + 0.01;
        if hexp || vexp {
            if let (Some(v), Some(c)) = (s.viewport.clone(), s.content.clone()) {
                // Sized against the whole ScrollRect (the viewport expands where a bar is hidden).
                let full = s.base.transform().rect().size();
                let cs = c.rect().size();
                let mut sd = Vec2::ZERO;
                v_needed = cs.y > full.y + 0.01;
                if vexp && v_needed { sd.x = -(bar_w + s.vertical_scrollbar_spacing); }
                h_needed = cs.x > full.x + sd.x + 0.01;
                if hexp && h_needed { sd.y = -(bar_h + s.horizontal_scrollbar_spacing); }
                v_needed = cs.y > full.y + sd.y + 0.01;
                v.set_anchors(Vec2::ZERO, Vec2::ONE);
                v.set_anchored_position(Vec2::ZERO);
                v.set_size_delta(sd);
            }
        }
        if let Some(h) = hb.clone() {
            if s.horizontal_scrollbar_visibility != ScrollbarVisibility::Permanent { crate::engine::set_active(&h.base.game_object(), h_needed); }
            if vexp && hexp {
                let t = h.base.transform();
                let sd = t.size_delta();
                t.set_size_delta(Vec2::new(if v_needed { -(bar_w + s.vertical_scrollbar_spacing) } else { 0.0 }, sd.y));
            }
        }
        if let Some(v) = vb_ {
            if s.vertical_scrollbar_visibility != ScrollbarVisibility::Permanent { crate::engine::set_active(&v.base.game_object(), v_needed); }
            if vexp && hexp {
                let t = v.base.transform();
                let sd = t.size_delta();
                t.set_size_delta(Vec2::new(sd.x, if h_needed { -(bar_h + s.horizontal_scrollbar_spacing) } else { 0.0 }));
            }
        }
    }

    fn update_scrollbars(self: &Gc<Self>, off: Vec2) {
        let (vb, cb) = self.bounds();
        if let Some(h) = self.horizontal_scrollbar.clone() {
            let sz = if cb.width > 0.0 { ((vb.width - off.x.abs()) / cb.width).clamp(0.0, 1.0) } else { 1.0 };
            h.set_size(sz);
            h.set_value_without_notify(self.normalized_position(0));
        }
        if let Some(v) = self.vertical_scrollbar.clone() {
            let sz = if cb.height > 0.0 { ((vb.height - off.y.abs()) / cb.height).clamp(0.0, 1.0) } else { 1.0 };
            v.set_size(sz);
            v.set_value_without_notify(self.normalized_position(1));
        }
    }

    pub fn on_initialize_potential_drag(self: &Gc<Self>) { self.m().velocity = Vec2::ZERO; }
    pub fn on_begin_drag(self: &Gc<Self>, e: &PointerEventData) {
        let s = self.m();
        let Some(c) = s.content.clone() else { return };
        s.pointer_start = screen_point_to_local(&s.view_rect(), e.position).unwrap_or(Vec2::ZERO);
        s.content_start = c.anchored_position();
        s.dragging = true;
    }
    pub fn on_drag(self: &Gc<Self>, e: &PointerEventData) {
        let s = self.m();
        if !s.dragging { return; }
        let Some(c) = s.content.clone() else { return };
        let Some(lc) = screen_point_to_local(&s.view_rect(), e.position) else { return };
        let delta = lc - s.pointer_start;
        let mut pos = s.content_start + delta;
        let off = s.calculate_offset(pos - c.anchored_position());
        pos += off;
        if s.movement_type == MovementType::Elastic {
            let (vb, _) = s.bounds();
            if off.x != 0.0 { pos.x -= rubber_delta(off.x, vb.width); }
            if off.y != 0.0 { pos.y -= rubber_delta(off.y, vb.height); }
        }
        self.set_content_anchored_position(pos);
    }
    pub fn on_end_drag(self: &Gc<Self>) { self.m().dragging = false; }

    /// DynaGUI.Update: scrolls so that a selected rect's world corners are inside the viewport.
    pub fn scroll_into_view(self: &Gc<Self>, target: &Gc<Transform>) {
        let Some(c) = self.content.clone() else { return };
        let a = target.get_world_corners();
        let v = self.view_rect().get_world_corners();
        let (lo, hi, vlo, vhi) = (a[0], a[2], v[0], v[2]);
        let mut d = Vec3::ZERO;
        if lo.x < vlo.x { d.x = vlo.x - lo.x; }
        if lo.y < vlo.y { d.y = vlo.y - lo.y; }
        if hi.x > vhi.x { d.x = vhi.x - hi.x; }
        if hi.y > vhi.y { d.y = vhi.y - hi.y; }
        if !self.horizontal { d.x = 0.0; }
        if !self.vertical { d.y = 0.0; }
        if d != Vec3::ZERO { c.set_anchored_position(c.anchored_position() + d.truncate()); }
    }
}

fn rubber_delta(over: f32, view: f32) -> f32 {
    (1.0 - 1.0 / ((over.abs() * 0.55 / view.max(1e-3)) + 1.0)) * view * over.signum()
}

/// Mathf.SmoothDamp.
pub fn smooth_damp(current: f32, target: f32, vel: &mut f32, smooth_time: f32, dt: f32) -> f32 {
    let st = smooth_time.max(0.0001);
    let omega = 2.0 / st;
    let x = omega * dt;
    let exp = 1.0 / (1.0 + x + 0.48 * x * x + 0.235 * x * x * x);
    let change = current - target;
    let t2 = target;
    let temp = (*vel + omega * change) * dt;
    *vel = (*vel - omega * temp) * exp;
    let mut out = target + (change + temp) * exp;
    if (t2 - current > 0.0) == (out > t2) { out = t2; *vel = (out - t2) / dt; }
    out
}

#[cfg(test)]
mod tests {
    use super::*;
    use crate::engine::add_component;
    use crate::engine::ui::rect::new_ui_object;

    #[test]
    fn normalized_position_and_clamp() {
        let root = new_ui_object("sv", None);
        root.transform.set_size_delta(Vec2::new(100.0, 100.0));
        let view = new_ui_object("Viewport", Some(&root.transform)).transform.clone();
        view.set_anchors(Vec2::ZERO, Vec2::ONE);
        view.set_size_delta(Vec2::ZERO);
        view.set_pivot(Vec2::new(0.0, 1.0));
        let content = new_ui_object("Content", Some(&view)).transform.clone();
        content.set_anchors(Vec2::new(0.0, 1.0), Vec2::new(1.0, 1.0));
        content.set_pivot(Vec2::new(0.5, 1.0));
        content.set_size_delta(Vec2::new(0.0, 400.0));
        content.set_anchored_position(Vec2::ZERO);
        let sr = add_component(&root, ScrollRect { content: Some(content.clone()), viewport: Some(view.clone()), horizontal: false, movement_type: MovementType::Clamped, ..Default::default() });
        assert!((sr.vertical_normalized_position() - 1.0).abs() < 1e-4);
        sr.set_vertical_normalized_position(0.0);
        assert!((content.anchored_position().y - 300.0).abs() < 1e-3, "{}", content.anchored_position().y);
        sr.set_vertical_normalized_position(0.5);
        assert!((content.anchored_position().y - 150.0).abs() < 1e-3);
        // A rect below the view scrolls up into it.
        let item = new_ui_object("item", Some(&content)).transform.clone();
        item.set_anchors(Vec2::new(0.0, 1.0), Vec2::new(1.0, 1.0));
        item.set_pivot(Vec2::new(0.5, 1.0));
        item.set_size_delta(Vec2::new(0.0, 20.0));
        item.set_anchored_position(Vec2::new(0.0, -380.0));
        sr.scroll_into_view(&item);
        let c = item.get_world_corners();
        let v = view.get_world_corners();
        assert!((c[0].y - v[0].y).abs() < 1e-3);
    }
}
