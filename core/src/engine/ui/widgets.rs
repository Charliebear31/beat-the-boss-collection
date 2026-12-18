//! Button, Toggle, ToggleGroup, Slider (UnityEngine.UI).

use super::canvas::fresh_base;
use super::events::{MoveDirection, PointerEventData};
use super::graphic::{GraphicRef, ImageType};
use super::rect::{screen_point_to_local, RectTransformExt};
use super::selectable::{Selectable, SelectableRef, SelectionState};
use super::UnityEvent;
use crate::engine::coroutine::{start_coroutine, wait_realtime};
use crate::engine::gc::{Gc, WeakGc};
use crate::engine::scene::{Base, Component, GameObject, Remap, Transform};
use glam::Vec2;

fn remap_go(o: &mut Option<WeakGc<GameObject>>, map: &Remap) {
    if let Some(g) = o.as_ref().and_then(|g| g.upgrade()) { *o = Some(map.go(&g).downgrade()); }
}
fn remap_t(o: &mut Option<Gc<Transform>>, map: &Remap) {
    if let Some(t) = o.clone() { *o = Some(map.transform(&t)); }
}

// ---------------------------------------------------------------- Button

#[derive(Clone, Default)]
pub struct Button {
    pub base: Base,
    pub sel: Selectable,
    pub on_click: UnityEvent<()>,
}

impl Component for Button {
    crate::component_base!(Button, 0);
    fn on_enable(self: Gc<Self>) { SelectableRef::Button(self).register(); }
    fn on_disable(self: Gc<Self>) { SelectableRef::Button(self).unregister(); }
    fn clone_box(&self) -> Option<Box<dyn Component>> { Some(Box::new(Button { base: fresh_base(&self.base), ..self.clone() })) }
    fn remap(&mut self, map: &Remap) { self.sel.remap_refs(map); self.on_click.remap(map); }
}

impl Button {
    pub fn new(sel: Selectable) -> Button { Button { sel, ..Default::default() } }
    fn r(self: &Gc<Self>) -> SelectableRef { SelectableRef::Button(self.clone()) }
    /// Button.Press.
    pub fn press(self: &Gc<Self>) {
        let r = self.r();
        if !r.is_active() || !r.is_interactable() { return; }
        self.on_click.invoke(());
    }
    /// ISubmitHandler: click, flash the Pressed colour, fade back.
    pub fn on_submit(self: &Gc<Self>) {
        self.press();
        let r = self.r();
        if !r.is_active() || !r.is_interactable() { return; }
        r.do_state_transition(SelectionState::Pressed, false);
        let fade = self.sel.colors.fade_duration;
        let me = self.clone();
        start_coroutine(&self.base, async move {
            wait_realtime(fade).await;
            let r = SelectableRef::Button(me);
            r.do_state_transition(r.current_state(), false);
        });
    }
}

// ---------------------------------------------------------------- Toggle

#[derive(Clone, Copy, Debug, PartialEq, Eq, Default)]
pub enum ToggleTransition {
    None = 0,
    #[default]
    Fade = 1,
}

#[derive(Clone, Default)]
pub struct Toggle {
    pub base: Base,
    pub sel: Selectable,
    pub is_on: bool,
    pub toggle_transition: ToggleTransition,
    /// The checkmark Graphic's GameObject.
    pub graphic: Option<WeakGc<GameObject>>,
    pub group: Option<Gc<ToggleGroup>>,
    pub on_value_changed: UnityEvent<bool>,
}

impl Component for Toggle {
    crate::component_base!(Toggle, 0);
    fn on_enable(self: Gc<Self>) {
        SelectableRef::Toggle(self.clone()).register();
        if let Some(g) = self.group.clone() { g.register(&self); }
        self.play_effect(true);
    }
    fn on_disable(self: Gc<Self>) {
        SelectableRef::Toggle(self.clone()).unregister();
        if let Some(g) = self.group.clone() { g.unregister(&self); }
    }
    fn clone_box(&self) -> Option<Box<dyn Component>> { Some(Box::new(Toggle { base: fresh_base(&self.base), ..self.clone() })) }
    fn remap(&mut self, map: &Remap) {
        self.sel.remap_refs(map);
        remap_go(&mut self.graphic, map);
        if let Some(g) = self.group.clone() { self.group = Some(map.comp(&g)); }
        self.on_value_changed.remap(map);
    }
}

impl Toggle {
    fn graphic_ref(&self) -> Option<GraphicRef> { self.graphic.as_ref().and_then(|g| g.upgrade()).and_then(|g| GraphicRef::of(&g)) }
    fn play_effect(self: &Gc<Self>, instant: bool) {
        if let Some(g) = self.graphic_ref() {
            let d = if instant || self.toggle_transition == ToggleTransition::None { 0.0 } else { 0.1 };
            g.cross_fade_alpha(if self.is_on { 1.0 } else { 0.0 }, d, true);
        }
    }
    /// Toggle.isOn = v.
    pub fn set_is_on(self: &Gc<Self>, v: bool) { self.set(v, true); }
    pub fn set_is_on_without_notify(self: &Gc<Self>, v: bool) { self.set(v, false); }
    fn set(self: &Gc<Self>, v: bool, send: bool) {
        let s = self.m();
        if s.is_on == v { return; }
        s.is_on = v;
        let active = SelectableRef::Toggle(self.clone()).is_active();
        if let Some(g) = s.group.clone() {
            if active && (s.is_on || (!g.any_toggles_on() && !g.allow_switch_off)) {
                s.is_on = true;
                g.notify_toggle_on(self, send);
            }
        }
        self.play_effect(self.toggle_transition == ToggleTransition::None);
        if send { self.on_value_changed.invoke(self.is_on); }
    }
    /// InternalToggle (click / submit).
    pub fn internal_toggle(self: &Gc<Self>) {
        let r = SelectableRef::Toggle(self.clone());
        if !r.is_active() || !r.is_interactable() { return; }
        let v = !self.is_on;
        self.set(v, true);
    }
}

#[derive(Clone)]
pub struct ToggleGroup {
    pub base: Base,
    pub allow_switch_off: bool,
    toggles: Vec<WeakGc<Toggle>>,
}

impl Default for ToggleGroup {
    fn default() -> Self { ToggleGroup { base: Base::default(), allow_switch_off: false, toggles: Vec::new() } }
}

impl Component for ToggleGroup {
    crate::component_base!(ToggleGroup, 0);
    fn clone_box(&self) -> Option<Box<dyn Component>> { Some(Box::new(ToggleGroup { base: fresh_base(&self.base), toggles: Vec::new(), ..self.clone() })) }
}

impl ToggleGroup {
    fn list(&self) -> Vec<Gc<Toggle>> { self.toggles.iter().filter_map(|t| t.upgrade()).collect() }
    pub fn register(self: &Gc<Self>, t: &Gc<Toggle>) {
        let s = self.m();
        if !s.list().iter().any(|x| Gc::ptr_eq(x, t)) { s.toggles.push(t.downgrade()); }
    }
    pub fn unregister(self: &Gc<Self>, t: &Gc<Toggle>) { self.m().toggles.retain(|x| x.upgrade().map(|x| !Gc::ptr_eq(&x, t)).unwrap_or(false)); }
    pub fn any_toggles_on(&self) -> bool { self.list().iter().any(|t| t.is_on) }
    pub fn notify_toggle_on(self: &Gc<Self>, t: &Gc<Toggle>, send: bool) {
        for o in self.list() {
            if Gc::ptr_eq(&o, t) { continue; }
            if send { o.set_is_on(false); } else { o.set_is_on_without_notify(false); }
        }
    }
    pub fn set_all_toggles_off(self: &Gc<Self>, send: bool) {
        let old = self.allow_switch_off;
        self.m().allow_switch_off = true;
        for o in self.list() { if send { o.set_is_on(false); } else { o.set_is_on_without_notify(false); } }
        self.m().allow_switch_off = old;
    }
}

// ---------------------------------------------------------------- Slider

#[derive(Clone, Copy, Debug, PartialEq, Eq, Default)]
pub enum Direction {
    #[default]
    LeftToRight = 0,
    RightToLeft = 1,
    BottomToTop = 2,
    TopToBottom = 3,
}

impl Direction {
    pub fn from_i32(v: i32) -> Direction {
        match v { 1 => Direction::RightToLeft, 2 => Direction::BottomToTop, 3 => Direction::TopToBottom, _ => Direction::LeftToRight }
    }
    pub fn axis(self) -> usize { if matches!(self, Direction::LeftToRight | Direction::RightToLeft) { 0 } else { 1 } }
    pub fn reverse(self) -> bool { matches!(self, Direction::RightToLeft | Direction::TopToBottom) }
}

#[derive(Clone)]
pub struct Slider {
    pub base: Base,
    pub sel: Selectable,
    pub fill_rect: Option<Gc<Transform>>,
    pub handle_rect: Option<Gc<Transform>>,
    pub direction: Direction,
    pub min_value: f32,
    pub max_value: f32,
    pub whole_numbers: bool,
    pub value: f32,
    pub on_value_changed: UnityEvent<f32>,
    pub(crate) offset: Vec2,
}

impl Default for Slider {
    fn default() -> Self {
        Slider {
            base: Base::default(),
            sel: Selectable::default(),
            fill_rect: None,
            handle_rect: None,
            direction: Direction::LeftToRight,
            min_value: 0.0,
            max_value: 1.0,
            whole_numbers: false,
            value: 0.0,
            on_value_changed: UnityEvent::default(),
            offset: Vec2::ZERO,
        }
    }
}

impl Component for Slider {
    crate::component_base!(Slider, 0);
    fn on_enable(self: Gc<Self>) {
        SelectableRef::Slider(self.clone()).register();
        let v = self.value;
        self.set(v, false);
        self.update_visuals();
    }
    fn on_disable(self: Gc<Self>) { SelectableRef::Slider(self).unregister(); }
    fn clone_box(&self) -> Option<Box<dyn Component>> { Some(Box::new(Slider { base: fresh_base(&self.base), ..self.clone() })) }
    fn remap(&mut self, map: &Remap) {
        self.sel.remap_refs(map);
        remap_t(&mut self.fill_rect, map);
        remap_t(&mut self.handle_rect, map);
        self.on_value_changed.remap(map);
    }
}

fn set_axis(v: &mut Vec2, a: usize, f: f32) { if a == 0 { v.x = f } else { v.y = f } }
fn axis_of(v: Vec2, a: usize) -> f32 { if a == 0 { v.x } else { v.y } }

impl Slider {
    pub fn horizontal(&self) -> bool { self.direction.axis() == 0 }
    fn clamp_value(&self, v: f32) -> f32 {
        let mut n = v.clamp(self.min_value.min(self.max_value), self.max_value.max(self.min_value));
        if self.whole_numbers { n = n.round(); }
        n
    }
    pub fn normalized_value(&self) -> f32 {
        if (self.max_value - self.min_value).abs() < 1e-6 { return 0.0; }
        ((self.value - self.min_value) / (self.max_value - self.min_value)).clamp(0.0, 1.0)
    }
    pub fn set_normalized_value(self: &Gc<Self>, n: f32) {
        let v = self.min_value + (self.max_value - self.min_value) * n.clamp(0.0, 1.0);
        self.set(v, true);
    }
    /// Slider.value = v.
    pub fn set_value(self: &Gc<Self>, v: f32) { self.set(v, true); }
    pub fn set_value_without_notify(self: &Gc<Self>, v: f32) { self.set(v, false); }
    fn set(self: &Gc<Self>, input: f32, send: bool) {
        let s = self.m();
        let n = s.clamp_value(input);
        if s.value == n { self.update_visuals(); return; }
        s.value = n;
        self.update_visuals();
        if send { self.on_value_changed.invoke(n); }
    }
    fn step(&self) -> f32 { if self.whole_numbers { 1.0 } else { (self.max_value - self.min_value) * 0.1 } }

    /// Slider.UpdateVisuals: anchors of the fill and handle.
    pub fn update_visuals(self: &Gc<Self>) {
        let a = self.direction.axis();
        let rev = self.direction.reverse();
        let nv = self.normalized_value();
        if let Some(f) = self.fill_rect.clone() {
            let img = f.game_object().get_component::<super::graphic::Image>();
            let mut amin = Vec2::ZERO;
            let mut amax = Vec2::ONE;
            match img {
                Some(i) if i.image_type == ImageType::Filled => i.m().fill_amount = nv,
                _ => if rev { set_axis(&mut amin, a, 1.0 - nv) } else { set_axis(&mut amax, a, nv) },
            }
            f.set_anchors(amin, amax);
        }
        if let Some(h) = self.handle_rect.clone() {
            let mut amin = Vec2::ZERO;
            let mut amax = Vec2::ONE;
            let p = if rev { 1.0 - nv } else { nv };
            set_axis(&mut amin, a, p);
            set_axis(&mut amax, a, p);
            h.set_anchors(amin, amax);
        }
    }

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

    fn click_rect(&self) -> Option<Gc<Transform>> {
        self.handle_rect.as_ref().and_then(|h| h.parent()).or_else(|| self.fill_rect.as_ref().and_then(|f| f.parent()))
    }
    pub fn on_pointer_down(self: &Gc<Self>, e: &PointerEventData) {
        let r = SelectableRef::Slider(self.clone());
        if !r.is_active() || !r.is_interactable() { return; }
        self.m().offset = Vec2::ZERO;
        if let Some(h) = self.handle_rect.clone() {
            if super::rect::rectangle_contains_screen_point(&h, e.position) {
                if let Some(p) = screen_point_to_local(&h, e.position) { self.m().offset = p; }
                return;
            }
        }
        self.update_drag(e);
    }
    pub fn on_drag(self: &Gc<Self>, e: &PointerEventData) {
        let r = SelectableRef::Slider(self.clone());
        if !r.is_active() || !r.is_interactable() { return; }
        self.update_drag(e);
    }
    fn update_drag(self: &Gc<Self>, e: &PointerEventData) {
        let Some(c) = self.click_rect() else { return };
        let rr = c.rect();
        let a = self.direction.axis();
        if axis_of(rr.size(), a) <= 0.0 { return; }
        let Some(mut p) = screen_point_to_local(&c, e.position) else { return };
        p -= rr.position();
        let v = ((axis_of(p, a) - axis_of(self.offset, a)) / axis_of(rr.size(), a)).clamp(0.0, 1.0);
        self.set_normalized_value(if self.direction.reverse() { 1.0 - v } else { v });
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    use crate::engine::add_component;
    use crate::engine::ui::rect::new_ui_object;

    #[test]
    fn slider_visuals_and_steps() {
        let root = new_ui_object("root", None);
        root.transform.set_size_delta(Vec2::new(200.0, 20.0));
        let area = new_ui_object("Fill Area", Some(&root.transform)).transform.clone();
        area.set_anchors(Vec2::ZERO, Vec2::ONE);
        area.set_size_delta(Vec2::ZERO);
        let fill = new_ui_object("Fill", Some(&area)).transform.clone();
        fill.set_size_delta(Vec2::ZERO);
        let s = add_component(&root, Slider { fill_rect: Some(fill.clone()), value: 0.5, ..Default::default() });
        assert_eq!(fill.anchor_max(), Vec2::new(0.5, 1.0));
        let changed = std::rc::Rc::new(std::cell::Cell::new(0.0f32));
        let c2 = changed.clone();
        s.m().on_value_changed.add_listener(move |v| c2.set(v));
        s.set_value(0.25);
        assert_eq!(changed.get(), 0.25);
        assert_eq!(fill.rect().width, 50.0);
        s.set_value_without_notify(0.75);
        assert_eq!(changed.get(), 0.25);
        let r = SelectableRef::Slider(s.clone());
        s.on_move(MoveDirection::Right, &r);
        assert!((s.value - 0.85).abs() < 1e-5);
        s.on_move(MoveDirection::Right, &r);
        s.on_move(MoveDirection::Right, &r);
        assert_eq!(s.value, 1.0);
    }

    #[test]
    fn toggle_group_switches() {
        let a = new_ui_object("a", None);
        let b = new_ui_object("b", None);
        let gg = new_ui_object("g", None);
        let g = add_component(&gg, ToggleGroup::default());
        let ta = add_component(&a, Toggle { is_on: true, group: Some(g.clone()), ..Default::default() });
        let tb = add_component(&b, Toggle { is_on: false, group: Some(g.clone()), ..Default::default() });
        tb.internal_toggle();
        assert!(tb.is_on && !ta.is_on);
        // Not allowed to switch the last one off.
        tb.internal_toggle();
        assert!(tb.is_on);
    }
}
