//! UnityEngine.UI.Selectable: navigation (None / Horizontal / Vertical / Automatic / Explicit with
//! FindSelectable's scoring), interactable (incl. CanvasGroups), selection state and the ColorTint /
//! SpriteSwap transitions. Widgets embed a `Selectable` and are reached through `SelectableRef`.

use super::canvas::group_allows;
use super::dropdown::TmpDropdown;
use super::events::{AxisEventData, EventSystem, MoveDirection, PointerEventData};
use super::graphic::{GraphicRef, Sprite};
use super::input_field::TmpInputField;
use super::rect::RectTransformExt;
use super::scroll::Scrollbar;
use super::widgets::{Button, Slider, Toggle};
use crate::engine::gc::{Gc, WeakGc};
use crate::engine::scene::{Base, GameObject, Remap};
use glam::{Vec2, Vec3, Vec4};
use std::cell::RefCell;

#[derive(Clone, Copy, Debug, PartialEq, Eq, Default)]
pub enum NavigationMode {
    None = 0,
    Horizontal = 1,
    Vertical = 2,
    #[default]
    Automatic = 3,
    Explicit = 4,
}

impl NavigationMode {
    pub fn from_i32(v: i32) -> NavigationMode {
        match v { 0 => NavigationMode::None, 1 => NavigationMode::Horizontal, 2 => NavigationMode::Vertical, 4 => NavigationMode::Explicit, _ => NavigationMode::Automatic }
    }
    fn bits(self) -> i32 { self as i32 }
}

/// UnityEngine.UI.Navigation (explicit targets by GameObject; Unity stores the Selectable).
#[derive(Clone, Default)]
pub struct Navigation {
    pub mode: NavigationMode,
    pub wrap_around: bool,
    pub select_on_up: Option<WeakGc<GameObject>>,
    pub select_on_down: Option<WeakGc<GameObject>>,
    pub select_on_left: Option<WeakGc<GameObject>>,
    pub select_on_right: Option<WeakGc<GameObject>>,
}

#[derive(Clone, Copy, Debug, PartialEq)]
pub struct ColorBlock {
    pub normal: Vec4,
    pub highlighted: Vec4,
    pub pressed: Vec4,
    pub selected: Vec4,
    pub disabled: Vec4,
    pub color_multiplier: f32,
    pub fade_duration: f32,
}

impl Default for ColorBlock {
    fn default() -> Self {
        let g = 245.0 / 255.0;
        let p = 200.0 / 255.0;
        ColorBlock {
            normal: Vec4::ONE,
            highlighted: Vec4::new(g, g, g, 1.0),
            pressed: Vec4::new(p, p, p, 1.0),
            selected: Vec4::new(g, g, g, 1.0),
            disabled: Vec4::new(p, p, p, 128.0 / 255.0),
            color_multiplier: 1.0,
            fade_duration: 0.1,
        }
    }
}

#[derive(Clone, Copy, Debug, PartialEq, Eq, Default)]
pub enum Transition {
    None = 0,
    #[default]
    ColorTint = 1,
    SpriteSwap = 2,
    Animation = 3,
}

#[derive(Clone, Default)]
pub struct SpriteState {
    pub highlighted: Option<Gc<Sprite>>,
    pub pressed: Option<Gc<Sprite>>,
    pub selected: Option<Gc<Sprite>>,
    pub disabled: Option<Gc<Sprite>>,
}

#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub enum SelectionState {
    Normal,
    Highlighted,
    Pressed,
    Selected,
    Disabled,
}

/// The Selectable fields every widget embeds.
#[derive(Clone)]
pub struct Selectable {
    pub navigation: Navigation,
    pub transition: Transition,
    pub colors: ColorBlock,
    pub sprite_state: SpriteState,
    pub interactable: bool,
    /// The GameObject of the target Graphic.
    pub target_graphic: Option<WeakGc<GameObject>>,
    pub is_pointer_inside: bool,
    pub is_pointer_down: bool,
    pub has_selection: bool,
}

impl Default for Selectable {
    fn default() -> Self {
        Selectable {
            navigation: Navigation::default(),
            transition: Transition::ColorTint,
            colors: ColorBlock::default(),
            sprite_state: SpriteState::default(),
            interactable: true,
            target_graphic: None,
            is_pointer_inside: false,
            is_pointer_down: false,
            has_selection: false,
        }
    }
}

impl Selectable {
    pub fn with_target(go: &Gc<GameObject>, colors: ColorBlock) -> Selectable {
        Selectable { target_graphic: Some(go.downgrade()), colors, ..Default::default() }
    }
    pub fn target(&self) -> Option<GraphicRef> { self.target_graphic.as_ref().and_then(|g| g.upgrade()).and_then(|g| GraphicRef::of(&g)) }
    pub(crate) fn remap_refs(&mut self, map: &Remap) {
        let r = |o: &mut Option<WeakGc<GameObject>>| { if let Some(g) = o.as_ref().and_then(|g| g.upgrade()) { *o = Some(map.go(&g).downgrade()); } };
        r(&mut self.target_graphic);
        r(&mut self.navigation.select_on_up);
        r(&mut self.navigation.select_on_down);
        r(&mut self.navigation.select_on_left);
        r(&mut self.navigation.select_on_right);
    }
    pub(crate) fn reset_runtime(&mut self) {
        self.is_pointer_inside = false;
        self.is_pointer_down = false;
        self.has_selection = false;
    }
}

/// A Selectable widget on a GameObject.
#[derive(Clone)]
pub enum SelectableRef {
    Button(Gc<Button>),
    Toggle(Gc<Toggle>),
    Slider(Gc<Slider>),
    Scrollbar(Gc<Scrollbar>),
    Dropdown(Gc<TmpDropdown>),
    InputField(Gc<TmpInputField>),
}

thread_local! {
    static ALL: RefCell<Vec<SelectableRef>> = const { RefCell::new(Vec::new()) };
}

impl SelectableRef {
    pub fn of(go: &GameObject) -> Option<SelectableRef> {
        for s in &go.comps {
            if s.c.base().destroyed || !s.c.base().enabled { continue; }
            if let Some(x) = Gc::<Button>::from_any(&s.any) { return Some(SelectableRef::Button(x)); }
            if let Some(x) = Gc::<Toggle>::from_any(&s.any) { return Some(SelectableRef::Toggle(x)); }
            if let Some(x) = Gc::<Slider>::from_any(&s.any) { return Some(SelectableRef::Slider(x)); }
            if let Some(x) = Gc::<Scrollbar>::from_any(&s.any) { return Some(SelectableRef::Scrollbar(x)); }
            if let Some(x) = Gc::<TmpDropdown>::from_any(&s.any) { return Some(SelectableRef::Dropdown(x)); }
            if let Some(x) = Gc::<TmpInputField>::from_any(&s.any) { return Some(SelectableRef::InputField(x)); }
        }
        None
    }
    pub fn base(&self) -> &Base {
        match self {
            SelectableRef::Button(x) => &x.base,
            SelectableRef::Toggle(x) => &x.base,
            SelectableRef::Slider(x) => &x.base,
            SelectableRef::Scrollbar(x) => &x.base,
            SelectableRef::Dropdown(x) => &x.base,
            SelectableRef::InputField(x) => &x.base,
        }
    }
    pub fn sel(&self) -> &mut Selectable {
        match self {
            SelectableRef::Button(x) => &mut x.m().sel,
            SelectableRef::Toggle(x) => &mut x.m().sel,
            SelectableRef::Slider(x) => &mut x.m().sel,
            SelectableRef::Scrollbar(x) => &mut x.m().sel,
            SelectableRef::Dropdown(x) => &mut x.m().sel,
            SelectableRef::InputField(x) => &mut x.m().sel,
        }
    }
    pub fn addr(&self) -> usize {
        match self {
            SelectableRef::Button(x) => x.addr(),
            SelectableRef::Toggle(x) => x.addr(),
            SelectableRef::Slider(x) => x.addr(),
            SelectableRef::Scrollbar(x) => x.addr(),
            SelectableRef::Dropdown(x) => x.addr(),
            SelectableRef::InputField(x) => x.addr(),
        }
    }
    pub fn game_object(&self) -> Gc<GameObject> { self.base().game_object() }
    /// Behaviour.isActiveAndEnabled.
    pub fn is_active(&self) -> bool { let b = self.base(); b.enabled && !b.destroyed && self.game_object().active_in_hierarchy() }
    /// Selectable.IsInteractable (its flag and every CanvasGroup above).
    pub fn is_interactable(&self) -> bool { self.sel().interactable && group_allows(&self.game_object()).0 }

    pub fn current_state(&self) -> SelectionState {
        let s = self.sel();
        if !self.is_interactable() { SelectionState::Disabled }
        else if s.is_pointer_down { SelectionState::Pressed }
        else if s.has_selection { SelectionState::Selected }
        else if s.is_pointer_inside { SelectionState::Highlighted }
        else { SelectionState::Normal }
    }

    /// DoStateTransition.
    pub fn do_state_transition(&self, state: SelectionState, instant: bool) {
        if !self.is_active() { return; }
        let s = self.sel();
        match s.transition {
            Transition::ColorTint => {
                let c = match state {
                    SelectionState::Normal => s.colors.normal,
                    SelectionState::Highlighted => s.colors.highlighted,
                    SelectionState::Pressed => s.colors.pressed,
                    SelectionState::Selected => s.colors.selected,
                    SelectionState::Disabled => s.colors.disabled,
                };
                if let Some(g) = s.target() {
                    g.cross_fade_color(c * s.colors.color_multiplier, if instant { 0.0 } else { s.colors.fade_duration }, true, true);
                }
            }
            Transition::SpriteSwap => {
                let sp = match state {
                    SelectionState::Highlighted => s.sprite_state.highlighted.clone(),
                    SelectionState::Pressed => s.sprite_state.pressed.clone(),
                    SelectionState::Selected => s.sprite_state.selected.clone(),
                    SelectionState::Disabled => s.sprite_state.disabled.clone(),
                    SelectionState::Normal => None,
                };
                if let Some(GraphicRef::Image(i)) = s.target() { i.m().override_sprite = sp; }
            }
            _ => {}
        }
    }
    /// `selectable.colors = c`: Unity's setter (OnSetProperty) applies the current state's colour at once.
    pub fn set_colors(&self, c: ColorBlock) {
        self.sel().colors = c;
        self.do_state_transition(self.current_state(), true);
    }
    pub fn evaluate_and_transition(&self) {
        if !self.is_active() { return; }
        self.do_state_transition(self.current_state(), false);
    }

    /// Called from the widgets' OnEnable / OnDisable.
    pub(crate) fn register(&self) {
        let a = self.addr();
        ALL.with(|l| { let mut l = l.borrow_mut(); if !l.iter().any(|x| x.addr() == a) { l.push(self.clone()); } });
        let st = if EventSystem::current_selected().map(|g| Gc::ptr_eq(&g, &self.game_object())).unwrap_or(false) { self.sel().has_selection = true; self.current_state() } else { self.current_state() };
        self.do_state_transition(st, true);
    }
    pub(crate) fn unregister(&self) {
        let a = self.addr();
        ALL.with(|l| l.borrow_mut().retain(|x| x.addr() != a));
        self.sel().reset_runtime();
        self.do_state_transition(SelectionState::Normal, true);
    }

    /// Selectable.Select.
    pub fn select(&self) {
        if let Some(es) = EventSystem::current() {
            if es.already_selecting { return; }
            EventSystem::set_selected(Some(&self.game_object()));
        }
    }

    fn rotation(&self) -> glam::Quat { self.game_object().transform.rotation() }

    /// Selectable.FindSelectable(dir).
    pub fn find_selectable(&self, dir: Vec3) -> Option<SelectableRef> {
        let dir = dir.normalize_or_zero();
        let t = self.game_object().transform.clone();
        let local_dir = self.rotation().inverse() * dir;
        let pos = t.transform_point(point_on_rect_edge(&t, Vec2::new(local_dir.x, local_dir.y)).extend(0.0));
        let nav = &self.sel().navigation;
        let wrap = nav.wrap_around && (nav.mode == NavigationMode::Vertical || nav.mode == NavigationMode::Horizontal);
        let mut max_score = f32::NEG_INFINITY;
        let mut max_far = f32::NEG_INFINITY;
        let mut best: Option<SelectableRef> = None;
        let mut best_far: Option<SelectableRef> = None;
        let me = self.addr();
        for s in all_selectables() {
            if s.addr() == me { continue; }
            if !s.is_interactable() || s.sel().navigation.mode == NavigationMode::None || !s.is_active() { continue; }
            let st = s.game_object().transform.clone();
            let c = if st.is_rect() { st.rect().center() } else { Vec2::ZERO };
            let v = st.transform_point(c.extend(0.0)) - pos;
            let dot = dir.dot(v);
            if wrap && dot < 0.0 {
                let score = -dot * v.length_squared();
                if score > max_far { max_far = score; best_far = Some(s.clone()); }
                continue;
            }
            if dot <= 0.0 { continue; }
            let score = dot / v.length_squared();
            if score > max_score { max_score = score; best = Some(s.clone()); }
        }
        if wrap && best.is_none() { return best_far; }
        best
    }

    fn explicit(o: &Option<WeakGc<GameObject>>) -> Option<SelectableRef> { o.as_ref().and_then(|g| g.upgrade()).and_then(|g| SelectableRef::of(&g)) }

    pub fn find_selectable_on_left(&self) -> Option<SelectableRef> {
        let nav = self.sel().navigation.clone();
        // Slider and Scrollbar: with automatic navigation the horizontal axis changes the value instead.
        if nav.mode == NavigationMode::Automatic && self.horizontal_valued() { return None; }
        if nav.mode == NavigationMode::Explicit { return Self::explicit(&nav.select_on_left); }
        if nav.mode.bits() & NavigationMode::Horizontal.bits() != 0 { return self.find_selectable(self.rotation() * -Vec3::X); }
        None
    }
    pub fn find_selectable_on_right(&self) -> Option<SelectableRef> {
        let nav = self.sel().navigation.clone();
        if nav.mode == NavigationMode::Automatic && self.horizontal_valued() { return None; }
        if nav.mode == NavigationMode::Explicit { return Self::explicit(&nav.select_on_right); }
        if nav.mode.bits() & NavigationMode::Horizontal.bits() != 0 { return self.find_selectable(self.rotation() * Vec3::X); }
        None
    }
    pub fn find_selectable_on_up(&self) -> Option<SelectableRef> {
        let nav = self.sel().navigation.clone();
        if nav.mode == NavigationMode::Automatic && self.vertical_valued() { return None; }
        if nav.mode == NavigationMode::Explicit { return Self::explicit(&nav.select_on_up); }
        if nav.mode.bits() & NavigationMode::Vertical.bits() != 0 { return self.find_selectable(self.rotation() * Vec3::Y); }
        None
    }
    pub fn find_selectable_on_down(&self) -> Option<SelectableRef> {
        let nav = self.sel().navigation.clone();
        if nav.mode == NavigationMode::Automatic && self.vertical_valued() { return None; }
        if nav.mode == NavigationMode::Explicit { return Self::explicit(&nav.select_on_down); }
        if nav.mode.bits() & NavigationMode::Vertical.bits() != 0 { return self.find_selectable(self.rotation() * -Vec3::Y); }
        None
    }

    fn horizontal_valued(&self) -> bool {
        match self {
            SelectableRef::Slider(s) => s.horizontal(),
            SelectableRef::Scrollbar(s) => s.horizontal(),
            _ => false,
        }
    }
    fn vertical_valued(&self) -> bool {
        match self {
            SelectableRef::Slider(s) => !s.horizontal(),
            SelectableRef::Scrollbar(s) => !s.horizontal(),
            _ => false,
        }
    }

    fn navigate(target: Option<SelectableRef>) {
        if let Some(t) = target { if t.is_active() { EventSystem::set_selected(Some(&t.game_object())); } }
    }

    /// Selectable.OnMove (base behaviour).
    pub fn base_on_move(&self, dir: MoveDirection) {
        match dir {
            MoveDirection::Left => Self::navigate(self.find_selectable_on_left()),
            MoveDirection::Right => Self::navigate(self.find_selectable_on_right()),
            MoveDirection::Up => Self::navigate(self.find_selectable_on_up()),
            MoveDirection::Down => Self::navigate(self.find_selectable_on_down()),
            MoveDirection::None => {}
        }
    }

    // ---- event handlers (ExecuteEvents targets) ----

    pub fn on_move(&self, e: &AxisEventData) {
        match self {
            SelectableRef::Slider(s) => s.on_move(e.move_dir, self),
            SelectableRef::Scrollbar(s) => s.on_move(e.move_dir, self),
            SelectableRef::InputField(f) if f.is_focused() => {}
            _ => self.base_on_move(e.move_dir),
        }
    }
    /// ISubmitHandler (Button, Toggle, Dropdown, InputField).
    pub fn on_submit(&self) -> bool {
        match self {
            SelectableRef::Button(b) => { b.on_submit(); true }
            SelectableRef::Toggle(t) => { t.internal_toggle(); true }
            SelectableRef::Dropdown(d) => { d.show(); true }
            SelectableRef::InputField(f) => { f.on_submit(); true }
            _ => false,
        }
    }
    /// ICancelHandler (Dropdown; dropdown list items close their list).
    pub fn on_cancel(&self) -> bool {
        match self {
            SelectableRef::Dropdown(d) => { d.hide(); true }
            SelectableRef::Toggle(t) => super::dropdown::item_cancel(&t.base.game_object()),
            SelectableRef::InputField(f) => { f.on_cancel(); true }
            _ => false,
        }
    }
    pub fn on_select(&self) {
        self.sel().has_selection = true;
        self.evaluate_and_transition();
        if let SelectableRef::InputField(f) = self { f.on_select(); }
    }
    pub fn on_deselect(&self) {
        self.sel().has_selection = false;
        self.evaluate_and_transition();
        if let SelectableRef::InputField(f) = self { f.on_deselect(); }
    }
    pub fn on_pointer_down(&self, e: &PointerEventData) {
        if self.is_interactable() && self.sel().navigation.mode != NavigationMode::None {
            EventSystem::set_selected(Some(&self.game_object()));
        }
        self.sel().is_pointer_down = true;
        self.evaluate_and_transition();
        match self {
            SelectableRef::Slider(s) => s.on_pointer_down(e),
            SelectableRef::Scrollbar(s) => s.on_pointer_down(e),
            _ => {}
        }
    }
    pub fn on_pointer_up(&self, _e: &PointerEventData) {
        self.sel().is_pointer_down = false;
        self.evaluate_and_transition();
    }
    pub fn on_pointer_enter(&self) { self.sel().is_pointer_inside = true; self.evaluate_and_transition(); }
    pub fn on_pointer_exit(&self) { self.sel().is_pointer_inside = false; self.evaluate_and_transition(); }
    /// IPointerClickHandler: Button / Toggle / Dropdown / InputField.
    pub fn on_pointer_click(&self) -> bool {
        match self {
            SelectableRef::Button(b) => { b.press(); true }
            SelectableRef::Toggle(t) => { t.internal_toggle(); true }
            SelectableRef::Dropdown(d) => { d.show(); true }
            SelectableRef::InputField(f) => { f.activate_input_field(); true }
            _ => false,
        }
    }
    pub fn handles_click(&self) -> bool { !matches!(self, SelectableRef::Slider(_) | SelectableRef::Scrollbar(_)) }
    pub fn handles_drag(&self) -> bool { matches!(self, SelectableRef::Slider(_) | SelectableRef::Scrollbar(_)) }
    pub fn on_drag(&self, e: &PointerEventData) {
        match self {
            SelectableRef::Slider(s) => s.on_drag(e),
            SelectableRef::Scrollbar(s) => s.on_drag(e),
            _ => {}
        }
    }
}

/// Selectable.allSelectablesArray (active, enabled).
pub fn all_selectables() -> Vec<SelectableRef> {
    ALL.with(|l| l.borrow().iter().filter(|s| !s.base().destroyed).cloned().collect())
}

/// Selectable.GetPointOnRectEdge.
fn point_on_rect_edge(t: &Gc<crate::engine::scene::Transform>, dir: Vec2) -> Vec2 {
    if !t.is_rect() { return Vec2::ZERO; }
    let mut d = dir;
    if d != Vec2::ZERO { d /= d.x.abs().max(d.y.abs()); }
    let r = t.rect();
    r.center() + r.size() * d * 0.5
}
