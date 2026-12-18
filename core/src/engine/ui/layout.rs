//! Auto layout: LayoutElement, HorizontalLayoutGroup, VerticalLayoutGroup, GridLayoutGroup,
//! ContentSizeFitter, LayoutUtility. Ports Unity's algorithms (HorizontalOrVerticalLayoutGroup.
//! CalcAlongAxis / SetChildrenAlongAxis, GridLayoutGroup, LayoutUtility.GetLayoutProperty) and runs them in
//! Unity's order once per frame: horizontal input (children first), horizontal set (parents first),
//! then the same vertically.

use super::canvas::{fresh_base, root_canvases};
use super::graphic::GraphicRef;
use super::rect::{Axis, RectTransformExt};
use crate::engine::gc::Gc;
use crate::engine::scene::{Base, Component, GameObject, Transform};
use glam::Vec2;
use std::cell::RefCell;
use std::collections::HashMap;

/// RectOffset.
#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct RectOffset {
    pub left: f32,
    pub right: f32,
    pub top: f32,
    pub bottom: f32,
}

impl RectOffset {
    pub fn new(l: f32, r: f32, t: f32, b: f32) -> RectOffset { RectOffset { left: l, right: r, top: t, bottom: b } }
    pub fn horizontal(&self) -> f32 { self.left + self.right }
    pub fn vertical(&self) -> f32 { self.top + self.bottom }
}

#[derive(Clone)]
pub struct LayoutElement {
    pub base: Base,
    pub ignore_layout: bool,
    pub min_width: f32,
    pub min_height: f32,
    pub preferred_width: f32,
    pub preferred_height: f32,
    pub flexible_width: f32,
    pub flexible_height: f32,
    pub layout_priority: i32,
}

impl Default for LayoutElement {
    fn default() -> Self {
        LayoutElement { base: Base::default(), ignore_layout: false, min_width: -1.0, min_height: -1.0, preferred_width: -1.0, preferred_height: -1.0, flexible_width: -1.0, flexible_height: -1.0, layout_priority: 1 }
    }
}

impl Component for LayoutElement {
    crate::component_base!(LayoutElement, 0);
    fn clone_box(&self) -> Option<Box<dyn Component>> { Some(Box::new(LayoutElement { base: fresh_base(&self.base), ..self.clone() })) }
}

/// Fields shared by the layout groups.
#[derive(Clone, Copy, Debug)]
pub struct LayoutGroupData {
    pub padding: RectOffset,
    /// TextAnchor: 0 UpperLeft .. 8 LowerRight.
    pub child_alignment: i32,
    pub spacing: f32,
    pub child_force_expand_width: bool,
    pub child_force_expand_height: bool,
    pub child_control_width: bool,
    pub child_control_height: bool,
    pub child_scale_width: bool,
    pub child_scale_height: bool,
    pub reverse_arrangement: bool,
}

impl Default for LayoutGroupData {
    fn default() -> Self {
        LayoutGroupData {
            padding: RectOffset::default(),
            child_alignment: 0,
            spacing: 0.0,
            child_force_expand_width: true,
            child_force_expand_height: true,
            child_control_width: true,
            child_control_height: true,
            child_scale_width: false,
            child_scale_height: false,
            reverse_arrangement: false,
        }
    }
}

#[derive(Clone, Default)]
pub struct HorizontalLayoutGroup {
    pub base: Base,
    pub l: LayoutGroupData,
}
#[derive(Clone, Default)]
pub struct VerticalLayoutGroup {
    pub base: Base,
    pub l: LayoutGroupData,
}

impl Component for HorizontalLayoutGroup {
    crate::component_base!(HorizontalLayoutGroup, 0);
    fn clone_box(&self) -> Option<Box<dyn Component>> { Some(Box::new(HorizontalLayoutGroup { base: fresh_base(&self.base), ..self.clone() })) }
}
impl Component for VerticalLayoutGroup {
    crate::component_base!(VerticalLayoutGroup, 0);
    fn clone_box(&self) -> Option<Box<dyn Component>> { Some(Box::new(VerticalLayoutGroup { base: fresh_base(&self.base), ..self.clone() })) }
}

#[derive(Clone, Copy, Debug, PartialEq, Eq, Default)]
pub enum GridConstraint {
    #[default]
    Flexible = 0,
    FixedColumnCount = 1,
    FixedRowCount = 2,
}

#[derive(Clone)]
pub struct GridLayoutGroup {
    pub base: Base,
    pub padding: RectOffset,
    pub child_alignment: i32,
    pub cell_size: Vec2,
    pub spacing: Vec2,
    /// 0 UpperLeft, 1 UpperRight, 2 LowerLeft, 3 LowerRight.
    pub start_corner: i32,
    /// 0 Horizontal, 1 Vertical.
    pub start_axis: i32,
    pub constraint: GridConstraint,
    pub constraint_count: i32,
}

impl Default for GridLayoutGroup {
    fn default() -> Self {
        GridLayoutGroup { base: Base::default(), padding: RectOffset::default(), child_alignment: 0, cell_size: Vec2::splat(100.0), spacing: Vec2::ZERO, start_corner: 0, start_axis: 0, constraint: GridConstraint::Flexible, constraint_count: 2 }
    }
}

impl Component for GridLayoutGroup {
    crate::component_base!(GridLayoutGroup, 0);
    fn clone_box(&self) -> Option<Box<dyn Component>> { Some(Box::new(GridLayoutGroup { base: fresh_base(&self.base), ..self.clone() })) }
}

#[derive(Clone, Copy, Debug, PartialEq, Eq, Default)]
pub enum FitMode {
    #[default]
    Unconstrained = 0,
    MinSize = 1,
    PreferredSize = 2,
}

#[derive(Clone, Default)]
pub struct ContentSizeFitter {
    pub base: Base,
    pub horizontal_fit: FitMode,
    pub vertical_fit: FitMode,
}

impl Component for ContentSizeFitter {
    crate::component_base!(ContentSizeFitter, 0);
    fn clone_box(&self) -> Option<Box<dyn Component>> { Some(Box::new(ContentSizeFitter { base: fresh_base(&self.base), ..self.clone() })) }
}

// ---------------------------------------------------------------- LayoutUtility

thread_local! {
    /// Group layout inputs of this rebuild: transform addr -> [min, preferred, flexible] per axis.
    static INPUTS: RefCell<HashMap<usize, [[f32; 3]; 2]>> = RefCell::new(HashMap::new());
}

#[derive(Clone, Copy)]
enum Prop { Min, Preferred, Flexible }

/// LayoutUtility.GetLayoutProperty over the ILayoutElements of a GameObject.
fn layout_property(go: &GameObject, axis: usize, p: Prop) -> f32 {
    let mut best_pri = i32::MIN;
    let mut best = match p { Prop::Min | Prop::Preferred => 0.0, Prop::Flexible => 0.0 };
    let mut consider = |pri: i32, v: f32| {
        if v < 0.0 { return; }
        if pri > best_pri { best_pri = pri; best = v; } else if pri == best_pri && v > best { best = v; }
    };
    let pick = |m: [f32; 3]| match p { Prop::Min => m[0], Prop::Preferred => m[1], Prop::Flexible => m[2] };
    for le in go.get_components::<LayoutElement>() {
        if !le.base.enabled || le.ignore_layout { continue; }
        let v = match (p, axis) {
            (Prop::Min, 0) => le.min_width,
            (Prop::Min, _) => le.min_height,
            (Prop::Preferred, 0) => le.preferred_width,
            (Prop::Preferred, _) => le.preferred_height,
            (Prop::Flexible, 0) => le.flexible_width,
            (Prop::Flexible, _) => le.flexible_height,
        };
        consider(le.layout_priority, v);
    }
    if let Some(g) = GraphicRef::of(go) {
        if g.base().enabled {
            let (mn, pr, fl) = g.layout_sizes(axis);
            consider(0, pick([mn, pr, fl]));
        }
    }
    let addr = go.transform.addr();
    if let Some(v) = INPUTS.with(|i| i.borrow().get(&addr).copied()) { consider(0, pick(v[axis])); }
    best
}

pub fn get_min_size(t: &Gc<Transform>, axis: usize) -> f32 { layout_property(&t.game_object(), axis, Prop::Min) }
pub fn get_preferred_size(t: &Gc<Transform>, axis: usize) -> f32 {
    let go = t.game_object();
    layout_property(&go, axis, Prop::Min).max(layout_property(&go, axis, Prop::Preferred))
}
pub fn get_flexible_size(t: &Gc<Transform>, axis: usize) -> f32 { layout_property(&t.game_object(), axis, Prop::Flexible) }

fn rect_children(t: &Gc<Transform>, reverse: bool) -> Vec<Gc<Transform>> {
    let mut v: Vec<Gc<Transform>> = t
        .children
        .iter()
        .filter(|c| c.is_rect())
        .filter(|c| {
            let g = c.game_object();
            g.active_in_hierarchy() && !g.get_components::<LayoutElement>().iter().any(|l| l.base.enabled && l.ignore_layout)
        })
        .cloned()
        .collect();
    if reverse { v.reverse(); }
    v
}

fn ax(v: Vec2, a: usize) -> f32 { if a == 0 { v.x } else { v.y } }

fn child_sizes(c: &Gc<Transform>, axis: usize, control: bool, force: bool) -> (f32, f32, f32) {
    let (mut mn, mut pr, mut fl) = if !control {
        let s = ax(c.size_delta(), axis);
        (s, s, 0.0)
    } else {
        (get_min_size(c, axis), get_preferred_size(c, axis), get_flexible_size(c, axis))
    };
    if force { fl = fl.max(1.0); }
    if pr < mn { pr = mn; }
    let _ = &mut mn;
    (mn, pr, fl)
}

fn alignment_on_axis(child_alignment: i32, axis: usize) -> f32 {
    if axis == 0 { (child_alignment % 3) as f32 * 0.5 } else { (child_alignment / 3) as f32 * 0.5 }
}

fn start_offset(t: &Gc<Transform>, pad: &RectOffset, align: i32, axis: usize, required_without_padding: f32) -> f32 {
    let required = required_without_padding + if axis == 0 { pad.horizontal() } else { pad.vertical() };
    let available = ax(t.rect().size(), axis);
    let surplus = available - required;
    (if axis == 0 { pad.left } else { pad.top }) + surplus * alignment_on_axis(align, axis)
}

/// LayoutGroup.SetChildAlongAxisWithScale.
fn set_child_along_axis(c: &Gc<Transform>, axis: usize, pos: f32, size: Option<f32>, scale: f32) {
    let mut rd = c.rect_data();
    rd.anchor_min = Vec2::new(0.0, 1.0);
    rd.anchor_max = Vec2::new(0.0, 1.0);
    let sz = match size { Some(s) => { if axis == 0 { rd.size_delta.x = s } else { rd.size_delta.y = s }; s } None => ax(rd.size_delta, axis) };
    let p = ax(rd.pivot, axis);
    let v = if axis == 0 { pos + sz * p * scale } else { -pos - sz * (1.0 - p) * scale };
    if axis == 0 { rd.anchored_position.x = v } else { rd.anchored_position.y = v }
    c.set_anchors(rd.anchor_min, rd.anchor_max);
    c.set_size_delta(rd.size_delta);
    c.set_anchored_position(rd.anchored_position);
}

fn hv_calc(t: &Gc<Transform>, l: &LayoutGroupData, axis: usize, vertical: bool) -> [f32; 3] {
    let pad = if axis == 0 { l.padding.horizontal() } else { l.padding.vertical() };
    let control = if axis == 0 { l.child_control_width } else { l.child_control_height };
    let use_scale = if axis == 0 { l.child_scale_width } else { l.child_scale_height };
    let force = if axis == 0 { l.child_force_expand_width } else { l.child_force_expand_height };
    let (mut tmin, mut tpref, mut tflex) = (pad, pad, 0.0f32);
    let other = vertical ^ (axis == 1);
    let kids = rect_children(t, l.reverse_arrangement);
    for c in &kids {
        let (mut mn, mut pr, mut fl) = child_sizes(c, axis, control, force);
        if use_scale { let s = if axis == 0 { c.local_scale.x } else { c.local_scale.y }; mn *= s; pr *= s; fl *= s; }
        if other {
            tmin = tmin.max(mn + pad);
            tpref = tpref.max(pr + pad);
            tflex = tflex.max(fl);
        } else {
            tmin += mn + l.spacing;
            tpref += pr + l.spacing;
            tflex += fl;
        }
    }
    if !other && !kids.is_empty() { tmin -= l.spacing; tpref -= l.spacing; }
    tpref = tpref.max(tmin);
    [tmin, tpref, tflex]
}

fn hv_set(t: &Gc<Transform>, l: &LayoutGroupData, axis: usize, vertical: bool, totals: [f32; 3]) {
    let size = ax(t.rect().size(), axis);
    let control = if axis == 0 { l.child_control_width } else { l.child_control_height };
    let use_scale = if axis == 0 { l.child_scale_width } else { l.child_scale_height };
    let force = if axis == 0 { l.child_force_expand_width } else { l.child_force_expand_height };
    let align = alignment_on_axis(l.child_alignment, axis);
    let other = vertical ^ (axis == 1);
    let inner = size - if axis == 0 { l.padding.horizontal() } else { l.padding.vertical() };
    let kids = rect_children(t, l.reverse_arrangement);
    if other {
        for c in &kids {
            let (mn, pr, fl) = child_sizes(c, axis, control, force);
            let sf = if use_scale { if axis == 0 { c.local_scale.x } else { c.local_scale.y } } else { 1.0 };
            let req = inner.clamp(mn, if fl > 0.0 { size } else { pr }.max(mn));
            let so = start_offset(t, &l.padding, l.child_alignment, axis, req * sf);
            if control {
                set_child_along_axis(c, axis, so, Some(req), sf);
            } else {
                let off = (req - ax(c.size_delta(), axis)) * align;
                set_child_along_axis(c, axis, so + off, None, sf);
            }
        }
    } else {
        let mut pos = if axis == 0 { l.padding.left } else { l.padding.top };
        let mut flex_mult = 0.0;
        let (tmin, tpref, tflex) = (totals[0], totals[1], totals[2]);
        let surplus = size - tpref;
        if surplus > 0.0 {
            if tflex == 0.0 {
                pos = start_offset(t, &l.padding, l.child_alignment, axis, tpref - if axis == 0 { l.padding.horizontal() } else { l.padding.vertical() });
            } else if tflex > 0.0 {
                flex_mult = surplus / tflex;
            }
        }
        let mut lerp = 0.0;
        if tmin != tpref { lerp = ((size - tmin) / (tpref - tmin)).clamp(0.0, 1.0); }
        for c in &kids {
            let (mn, pr, fl) = child_sizes(c, axis, control, force);
            let sf = if use_scale { if axis == 0 { c.local_scale.x } else { c.local_scale.y } } else { 1.0 };
            let mut cs = mn + (pr - mn) * lerp;
            cs += fl * flex_mult;
            if control {
                set_child_along_axis(c, axis, pos, Some(cs), sf);
            } else {
                let off = (cs - ax(c.size_delta(), axis)) * align;
                set_child_along_axis(c, axis, pos + off, None, sf);
            }
            pos += cs * sf + l.spacing;
        }
    }
}

fn grid_calc(t: &Gc<Transform>, g: &GridLayoutGroup, axis: usize) -> [f32; 3] {
    let n = rect_children(t, false).len() as f32;
    if axis == 0 {
        let (minc, prefc) = match g.constraint {
            GridConstraint::FixedColumnCount => (g.constraint_count as f32, g.constraint_count as f32),
            GridConstraint::FixedRowCount => { let c = (n / g.constraint_count as f32 - 0.001).ceil(); (c, c) }
            GridConstraint::Flexible => (1.0, n.sqrt().ceil()),
        };
        let p = g.padding.horizontal();
        [p + (g.cell_size.x + g.spacing.x) * minc - g.spacing.x, p + (g.cell_size.x + g.spacing.x) * prefc - g.spacing.x, -1.0]
    } else {
        let minr = match g.constraint {
            GridConstraint::FixedColumnCount => (n / g.constraint_count as f32 - 0.001).ceil(),
            GridConstraint::FixedRowCount => g.constraint_count as f32,
            GridConstraint::Flexible => {
                let w = t.rect().width;
                let cx = ((w - g.padding.horizontal() + g.spacing.x + 0.001) / (g.cell_size.x + g.spacing.x)).floor().max(1.0);
                (n / cx).ceil()
            }
        };
        let v = g.padding.vertical() + (g.cell_size.y + g.spacing.y) * minr - g.spacing.y;
        [v, v, -1.0]
    }
}

fn grid_set(t: &Gc<Transform>, g: &GridLayoutGroup, axis: usize) {
    let kids = rect_children(t, false);
    if axis == 0 {
        for c in &kids {
            c.set_anchors(Vec2::new(0.0, 1.0), Vec2::new(0.0, 1.0));
            c.set_size_delta(g.cell_size);
        }
        return;
    }
    let n = kids.len() as i32;
    let r = t.rect();
    let (w, h) = (r.width, r.height);
    let (mut cx, mut cy) = (1i32, 1i32);
    match g.constraint {
        GridConstraint::FixedColumnCount => { cx = g.constraint_count; if n > cx { cy = n / cx + if n % cx > 0 { 1 } else { 0 }; } }
        GridConstraint::FixedRowCount => { cy = g.constraint_count; if n > cy { cx = n / cy + if n % cy > 0 { 1 } else { 0 }; } }
        GridConstraint::Flexible => {
            cx = if g.cell_size.x + g.spacing.x <= 0.0 { i32::MAX } else { (((w - g.padding.horizontal() + g.spacing.x + 0.001) / (g.cell_size.x + g.spacing.x)).floor() as i32).max(1) };
            cy = if g.cell_size.y + g.spacing.y <= 0.0 { i32::MAX } else { (((h - g.padding.vertical() + g.spacing.y + 0.001) / (g.cell_size.y + g.spacing.y)).floor() as i32).max(1) };
        }
    }
    let corner_x = g.start_corner % 2;
    let corner_y = g.start_corner / 2;
    let (per_main, acx, acy);
    if g.start_axis == 0 {
        per_main = cx;
        acx = cx.clamp(1, n.max(1));
        acy = cy.clamp(1, ((n as f32 / per_main as f32).ceil() as i32).max(1));
    } else {
        per_main = cy;
        acy = cy.clamp(1, n.max(1));
        acx = cx.clamp(1, ((n as f32 / per_main as f32).ceil() as i32).max(1));
    }
    let req = Vec2::new(acx as f32 * g.cell_size.x + (acx - 1) as f32 * g.spacing.x, acy as f32 * g.cell_size.y + (acy - 1) as f32 * g.spacing.y);
    let so = Vec2::new(start_offset(t, &g.padding, g.child_alignment, 0, req.x), start_offset(t, &g.padding, g.child_alignment, 1, req.y));
    for (i, c) in kids.iter().enumerate() {
        let i = i as i32;
        let (mut px, mut py) = if g.start_axis == 0 { (i % per_main, i / per_main) } else { (i / per_main, i % per_main) };
        if corner_x == 1 { px = acx - 1 - px; }
        if corner_y == 1 { py = acy - 1 - py; }
        set_child_along_axis(c, 0, so.x + (g.cell_size.x + g.spacing.x) * px as f32, Some(g.cell_size.x), 1.0);
        set_child_along_axis(c, 1, so.y + (g.cell_size.y + g.spacing.y) * py as f32, Some(g.cell_size.y), 1.0);
    }
}

// ---------------------------------------------------------------- rebuild

enum Group {
    H(Gc<HorizontalLayoutGroup>),
    V(Gc<VerticalLayoutGroup>),
    Grid(Gc<GridLayoutGroup>),
}

fn group_of(go: &GameObject) -> Option<Group> {
    if let Some(g) = go.get_component::<HorizontalLayoutGroup>() { if g.base.enabled { return Some(Group::H(g)); } }
    if let Some(g) = go.get_component::<VerticalLayoutGroup>() { if g.base.enabled { return Some(Group::V(g)); } }
    if let Some(g) = go.get_component::<GridLayoutGroup>() { if g.base.enabled { return Some(Group::Grid(g)); } }
    None
}

fn calc(t: &Gc<Transform>, axis: usize) {
    let go = t.game_object();
    if !go.active_in_hierarchy() { return; }
    for c in t.children.clone() { if c.is_rect() { calc(&c, axis); } }
    if let Some(g) = group_of(&go) {
        let v = match &g {
            Group::H(h) => hv_calc(t, &h.l, axis, false),
            Group::V(v) => hv_calc(t, &v.l, axis, true),
            Group::Grid(gr) => grid_calc(t, gr, axis),
        };
        let a = t.addr();
        INPUTS.with(|i| { let mut i = i.borrow_mut(); let e = i.entry(a).or_insert([[0.0; 3]; 2]); e[axis] = v; });
    }
}

fn set(t: &Gc<Transform>, axis: usize) {
    let go = t.game_object();
    if !go.active_in_hierarchy() { return; }
    if let Some(f) = go.get_component::<ContentSizeFitter>() {
        if f.base.enabled {
            let fit = if axis == 0 { f.horizontal_fit } else { f.vertical_fit };
            let size = match fit {
                FitMode::Unconstrained => None,
                FitMode::MinSize => Some(get_min_size(t, axis)),
                FitMode::PreferredSize => Some(get_preferred_size(t, axis)),
            };
            if let Some(s) = size { t.set_size_with_current_anchors(if axis == 0 { Axis::Horizontal } else { Axis::Vertical }, s); }
        }
    }
    if let Some(g) = group_of(&go) {
        let totals = INPUTS.with(|i| i.borrow().get(&t.addr()).map(|v| v[axis])).unwrap_or([0.0; 3]);
        match &g {
            Group::H(h) => hv_set(t, &h.l, axis, false, totals),
            Group::V(v) => hv_set(t, &v.l, axis, true, totals),
            Group::Grid(gr) => grid_set(t, gr, axis),
        }
    }
    for c in t.children.clone() { if c.is_rect() { set(&c, axis); } }
}

/// LayoutRebuilder.ForceRebuildLayoutImmediate(t).
pub fn force_rebuild_layout_immediate(t: &Gc<Transform>) {
    INPUTS.with(|i| i.borrow_mut().clear());
    for axis in 0..2 {
        calc(t, axis);
        set(t, axis);
    }
}

/// Every canvas's layout (Canvas.willRenderCanvases).
pub fn rebuild_all() {
    for c in root_canvases() { force_rebuild_layout_immediate(&c.base.transform()); }
}

#[cfg(test)]
mod tests {
    use super::*;
    use crate::engine::add_component;
    use crate::engine::ui::rect::new_ui_object;

    fn child(p: &Gc<GameObject>, w: f32, h: f32, flex: f32) -> Gc<Transform> {
        let c = new_ui_object("c", Some(&p.transform));
        add_component(&c, LayoutElement { preferred_width: w, preferred_height: h, min_width: w * 0.5, flexible_width: flex, ..Default::default() });
        c.transform.clone()
    }

    #[test]
    fn vertical_group_stacks() {
        let p = new_ui_object("v", None);
        p.transform.set_size_delta(Vec2::new(200.0, 300.0));
        add_component(&p, VerticalLayoutGroup { l: LayoutGroupData { spacing: 10.0, padding: RectOffset::new(5.0, 5.0, 5.0, 5.0), child_force_expand_height: false, ..Default::default() }, ..Default::default() });
        let a = child(&p, 50.0, 40.0, -1.0);
        let b = child(&p, 80.0, 60.0, -1.0);
        force_rebuild_layout_immediate(&p.transform);
        // Widths stretch (force expand width), heights preferred, stacked from the top with spacing.
        assert_eq!(a.rect().size(), Vec2::new(190.0, 40.0));
        assert_eq!(b.rect().size(), Vec2::new(190.0, 60.0));
        let ca = a.get_world_corners();
        let cb = b.get_world_corners();
        assert_eq!(ca[1].y, 150.0 - 5.0);
        assert_eq!(cb[1].y, 150.0 - 5.0 - 40.0 - 10.0);
        assert_eq!(ca[1].x, -100.0 + 5.0);
    }

    #[test]
    fn horizontal_group_flexible() {
        let p = new_ui_object("h", None);
        p.transform.set_size_delta(Vec2::new(300.0, 50.0));
        add_component(&p, HorizontalLayoutGroup { l: LayoutGroupData { child_force_expand_width: false, child_control_height: false, ..Default::default() }, ..Default::default() });
        let a = child(&p, 100.0, 10.0, 1.0);
        let b = child(&p, 100.0, 10.0, 3.0);
        force_rebuild_layout_immediate(&p.transform);
        // 100 surplus split 1:3.
        assert_eq!(a.rect().width, 125.0);
        assert_eq!(b.rect().width, 175.0);
        assert_eq!(b.get_world_corners()[0].x, -150.0 + 125.0);
    }

    #[test]
    fn grid_and_fitter() {
        let p = new_ui_object("g", None);
        p.transform.set_size_delta(Vec2::new(100.0, 10.0));
        add_component(&p, GridLayoutGroup { cell_size: Vec2::new(30.0, 20.0), spacing: Vec2::new(5.0, 5.0), constraint: GridConstraint::FixedColumnCount, constraint_count: 3, ..Default::default() });
        add_component(&p, ContentSizeFitter { vertical_fit: FitMode::PreferredSize, ..Default::default() });
        let kids: Vec<_> = (0..5).map(|_| new_ui_object("k", Some(&p.transform)).transform.clone()).collect();
        force_rebuild_layout_immediate(&p.transform);
        assert_eq!(p.transform.rect().height, 45.0);
        let c4 = kids[4].get_world_corners();
        // Row 1, column 1 (upper-left start).
        assert_eq!(c4[1].x, -50.0 + 35.0);
        assert_eq!(c4[1].y, 22.5 - 25.0);
    }
}
