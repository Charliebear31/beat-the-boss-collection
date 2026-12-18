//! UnityEngine.EventSystems for the port: EventSystem (current selection), the input module (gamepad
//! navigation with StandaloneInputModule's repeat timing, Submit = A, Cancel = B; the GamePad
//! touchscreen as the pointer), ExecuteEvents (move / submit / cancel / select / pointer / drag handlers
//! on Selectables, ScrollRects and EventTriggers), and the GraphicRaycaster over every canvas.
//!
//! Touch: the GamePad screen (854x480, y down) mirrors the TV, so a touch maps to TV pixels
//! (`x * w / 854`, `h - y * h / 480`) and hits the TV-space canvases.
//!
//! The game turns `send_navigation_events` off and drives navigation itself (MyGUI.UpdateGamepad):
//! it calls `execute_move` / `execute_submit` / `execute_cancel` on the selected object, as ExecuteEvents.

use super::canvas::{group_allows, root_canvases, Canvas};
use super::graphic::GraphicRef;
use super::mask::point_visible;
use super::scroll::ScrollRect;
use super::selectable::SelectableRef;
use super::UnityEvent;
use crate::engine::gc::{Gc, WeakGc};
use crate::engine::input::{self, BTN_A, BTN_B, BTN_DOWN, BTN_LEFT, BTN_RIGHT, BTN_UP};
use crate::engine::scene::{Base, Component, GameObject, Transform, MSG_UPDATE};
use glam::Vec2;
use std::cell::RefCell;

#[derive(Clone, Copy, Debug, PartialEq, Eq, Default)]
pub enum MoveDirection {
    Left = 0,
    Up = 1,
    Right = 2,
    Down = 3,
    #[default]
    None = 4,
}

#[derive(Clone, Default)]
pub struct PointerEventData {
    pub position: Vec2,
    pub delta: Vec2,
    pub press_position: Vec2,
    pub button: i32,
    pub click_count: i32,
    pub dragging: bool,
    pub use_drag_threshold: bool,
    pub pointer_enter: Option<Gc<GameObject>>,
    pub pointer_press: Option<Gc<GameObject>>,
    pub pointer_drag: Option<Gc<GameObject>>,
    pub scroll_delta: Vec2,
}

#[derive(Clone, Default)]
pub struct AxisEventData {
    pub move_dir: MoveDirection,
    pub move_vector: Vec2,
    pub selected_object: Option<Gc<GameObject>>,
}

/// BaseEventData / PointerEventData / AxisEventData as EventTrigger callbacks receive them.
#[derive(Clone)]
pub enum EventData {
    Base,
    Pointer(PointerEventData),
    Axis(AxisEventData),
}

#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub enum EventTriggerType {
    PointerEnter = 0,
    PointerExit = 1,
    PointerDown = 2,
    PointerUp = 3,
    PointerClick = 4,
    Drag = 5,
    Drop = 6,
    Scroll = 7,
    UpdateSelected = 8,
    Select = 9,
    Deselect = 10,
    Move = 11,
    InitializePotentialDrag = 12,
    BeginDrag = 13,
    EndDrag = 14,
    Submit = 15,
    Cancel = 16,
}

#[derive(Clone)]
pub struct EventTriggerEntry {
    pub event_id: EventTriggerType,
    pub callback: UnityEvent<EventData>,
}

impl EventTriggerEntry {
    pub fn new(id: EventTriggerType, f: impl Fn(EventData) + 'static) -> EventTriggerEntry {
        let mut callback = UnityEvent::default();
        callback.add_listener(f);
        EventTriggerEntry { event_id: id, callback }
    }
}

/// UnityEngine.EventSystems.EventTrigger. Like Unity's, it is a handler for every event type, so it also
/// stops pointer events from bubbling to its parents.
#[derive(Clone, Default)]
pub struct EventTrigger {
    pub base: Base,
    pub triggers: Vec<EventTriggerEntry>,
    /// PORT (touch): its PointerClick callback tells right clicks apart (Input.GetMouseButtonUp(1), the
    /// inventory items), so a long touch on it is released as a right click (engine/input.rs LONG_PRESS).
    pub reads_right_button: bool,
}

impl Component for EventTrigger {
    crate::component_base!(EventTrigger, 0);
    fn clone_box(&self) -> Option<Box<dyn Component>> {
        // Runtime listeners are not copied by Instantiate (entries stay, callbacks empty).
        Some(Box::new(EventTrigger { base: super::canvas::fresh_base(&self.base), triggers: self.triggers.clone(), reads_right_button: self.reads_right_button }))
    }
}

impl EventTrigger {
    pub fn add(self: &Gc<Self>, id: EventTriggerType, f: impl Fn(EventData) + 'static) { self.m().triggers.push(EventTriggerEntry::new(id, f)); }
    fn fire(&self, id: EventTriggerType, d: &EventData) {
        // By index (a callback may add entries; UnityEvent clones are empty, so no snapshot).
        let n = self.triggers.len();
        for i in 0..n {
            if i >= self.triggers.len() { break; }
            if self.triggers[i].event_id == id { self.triggers[i].callback.invoke(d.clone()); }
        }
    }
}

fn triggers_of(go: &GameObject) -> Vec<Gc<EventTrigger>> { go.get_components::<EventTrigger>().into_iter().filter(|t| t.base.enabled).collect() }

// ---------------------------------------------------------------- EventSystem

/// UnityEngine.EventSystems.EventSystem + its input module.
#[derive(Clone)]
pub struct EventSystem {
    pub base: Base,
    pub first_selected: Option<WeakGc<GameObject>>,
    pub send_navigation_events: bool,
    pub pixel_drag_threshold: f32,
    pub current_selected: Option<WeakGc<GameObject>>,
    pub already_selecting: bool,
    // StandaloneInputModule
    pub repeat_delay: f32,
    pub input_actions_per_second: f32,
    consecutive_moves: i32,
    prev_action_time: f32,
    last_move: Vec2,
    // Touch pointer
    pointer: PointerEventData,
    touching: bool,
    last_touch_frame_pos: Vec2,
    eligible_for_click: bool,
}

impl Default for EventSystem {
    fn default() -> Self {
        EventSystem {
            base: Base::default(),
            first_selected: None,
            send_navigation_events: true,
            pixel_drag_threshold: 10.0,
            current_selected: None,
            already_selecting: false,
            repeat_delay: 0.5,
            input_actions_per_second: 10.0,
            consecutive_moves: 0,
            prev_action_time: f32::NEG_INFINITY,
            last_move: Vec2::ZERO,
            pointer: PointerEventData::default(),
            touching: false,
            last_touch_frame_pos: Vec2::ZERO,
            eligible_for_click: false,
        }
    }
}

thread_local! {
    static CURRENT: RefCell<Option<WeakGc<EventSystem>>> = const { RefCell::new(None) };
}

impl Component for EventSystem {
    crate::component_base!(EventSystem, MSG_UPDATE);
    fn on_enable(self: Gc<Self>) { CURRENT.with(|c| *c.borrow_mut() = Some(self.downgrade())); }
    fn on_disable(self: Gc<Self>) {
        CURRENT.with(|c| {
            let mut c = c.borrow_mut();
            if c.as_ref().and_then(|w| w.upgrade()).map(|e| Gc::ptr_eq(&e, &self)).unwrap_or(false) { *c = None; }
        });
    }
    fn start(self: Gc<Self>) {
        if let Some(g) = self.first_selected.as_ref().and_then(|g| g.upgrade()) { EventSystem::set_selected(Some(&g)); }
    }
    fn update(self: Gc<Self>) {
        self.process_touch();
        if self.send_navigation_events { self.process_navigation(); }
    }
    fn clone_box(&self) -> Option<Box<dyn Component>> {
        Some(Box::new(EventSystem {
            base: super::canvas::fresh_base(&self.base),
            first_selected: self.first_selected.clone(),
            send_navigation_events: self.send_navigation_events,
            pixel_drag_threshold: self.pixel_drag_threshold,
            repeat_delay: self.repeat_delay,
            input_actions_per_second: self.input_actions_per_second,
            ..EventSystem::default()
        }))
    }
    fn remap(&mut self, map: &crate::engine::scene::Remap) {
        if let Some(g) = self.first_selected.as_ref().and_then(|g| g.upgrade()) { self.first_selected = Some(map.go(&g).downgrade()); }
    }
}

impl EventSystem {
    /// EventSystem.current.
    pub fn current() -> Option<Gc<EventSystem>> { CURRENT.with(|c| c.borrow().as_ref().and_then(|w| w.upgrade())) }
    /// EventSystem.current.currentSelectedGameObject.
    pub fn current_selected() -> Option<Gc<GameObject>> {
        Self::current().and_then(|e| e.current_selected.as_ref().and_then(|g| g.upgrade())).filter(|g| !g.destroyed)
    }
    /// EventSystem.current.SetSelectedGameObject(go).
    pub fn set_selected(go: Option<&Gc<GameObject>>) {
        let Some(es) = Self::current() else { return };
        let s = es.m();
        if s.already_selecting { return; }
        let old = Self::current_selected();
        if old.as_ref().map(|o| go.map(|g| Gc::ptr_eq(o, g)).unwrap_or(false)).unwrap_or(go.is_none()) { return; }
        s.already_selecting = true;
        if let Some(o) = &old { execute_deselect(o); }
        s.current_selected = go.map(|g| g.downgrade());
        if let Some(g) = go { execute_select(g); }
        s.already_selecting = false;
    }

    fn process_navigation(self: &Gc<Self>) {
        let s = self.m();
        let sel = Self::current_selected();
        if let Some(g) = &sel {
            if input::pressed(BTN_A) { execute_submit(g); }
            if input::pressed(BTN_B) { execute_cancel(g); }
        }
        // GetRawMoveVector: d-pad + left stick.
        let mut mv = input::left_stick();
        if input::held(BTN_LEFT) { mv.x = -1.0; }
        if input::held(BTN_RIGHT) { mv.x = 1.0; }
        if input::held(BTN_UP) { mv.y = 1.0; }
        if input::held(BTN_DOWN) { mv.y = -1.0; }
        if mv.length_squared() < 1e-6 { s.consecutive_moves = 0; return; }
        let time = crate::engine::time::unscaled_time();
        let similar = mv.dot(s.last_move) > 0.0;
        if similar && s.consecutive_moves == 1 {
            if time <= s.prev_action_time + s.repeat_delay { return; }
        } else if time <= s.prev_action_time + 1.0 / s.input_actions_per_second {
            return;
        }
        let dir = move_dir(mv, 0.6);
        if dir == MoveDirection::None { s.consecutive_moves = 0; return; }
        if let Some(g) = Self::current_selected() { execute_move(&g, dir); }
        if !similar { s.consecutive_moves = 0; }
        s.consecutive_moves += 1;
        s.prev_action_time = time;
        s.last_move = mv;
    }

    /// The pointer = Input's mouse (engine/input.rs: the GamePad touch, or the PC host's mouse), handled as
    /// StandaloneInputModule.ProcessMouseEvent: press (PointerDown, select, potential drag), move (enter /
    /// exit), drag (only while the pointer moves), release (PointerUp, Click when the press and release hit
    /// the same click handler and no other object took the drag, Drop, EndDrag). Like a mouse the pointer
    /// keeps hovering where it was released (no exit on release; the next press elsewhere exits). A long
    /// press on a right-click reader is released as a right click (button 1).
    fn process_touch(self: &Gc<Self>) {
        let s = self.m();
        let m = input::mouse();
        let touch = m.held[0] || m.held[1];
        let pos = m.pos;
        let pressed = touch && !s.touching;
        let released = !touch && s.touching;
        s.touching = touch;
        if !touch && !released {
            // ProcessMove: the pointer moved without a button (a touch's first frame): hover only.
            if (pos - s.last_touch_frame_pos).length_squared() > 0.0 {
                s.last_touch_frame_pos = pos;
                s.pointer.position = pos;
                let over = raycast(pos);
                handle_enter_exit(&mut s.pointer, over);
            }
            return;
        }
        let over = raycast(pos);
        let p = &mut s.pointer;
        p.delta = if pressed { Vec2::ZERO } else { pos - s.last_touch_frame_pos };
        p.position = pos;
        s.last_touch_frame_pos = pos;
        if pressed {
            // PointerEventData.button: left for a touch / PC left button, right for the PC right button alone.
            p.button = if m.held[0] { 0 } else { 1 };
            s.eligible_for_click = true;
            p.press_position = pos;
            p.use_drag_threshold = true;
            p.dragging = false;
            p.click_count = 1;
            handle_enter_exit(p, over.clone());
            // DeselectIfSelectionChanged.
            let sel_handler = over.as_ref().and_then(|g| find_handler(g, Kind::Select));
            let cur = Self::current_selected();
            if !same(&sel_handler, &cur) { EventSystem::set_selected(None); }
            let data = p.clone();
            let mut press = over.as_ref().and_then(|g| execute_hierarchy(g, Kind::PointerDown, &data));
            if press.is_none() { press = over.as_ref().and_then(|g| find_handler(g, Kind::Click)); }
            p.pointer_press = press;
            p.pointer_drag = over.as_ref().and_then(|g| find_handler(g, Kind::Drag));
            if TOUCH_LOG.with(|t| t.get()) {
                crate::info!("touch press at {:?}: over {:?} press {:?} drag {:?} (input: over ui {}, right reader {})", pos,
                    over.as_ref().map(|g| g.name.clone()), p.pointer_press.as_ref().map(|g| g.name.clone()),
                    p.pointer_drag.as_ref().map(|g| g.name.clone()), m.press_over_ui, m.press_wants_right);
            }
            if let Some(d) = p.pointer_drag.clone() { let data = p.clone(); execute(&d, Kind::InitDrag, &data); }
        } else {
            handle_enter_exit(p, over.clone());
        }
        // ProcessDrag: only while held and moving.
        if let Some(d) = p.pointer_drag.clone() {
            if touch && p.delta.length_squared() > 0.0 {
                if !p.dragging && (!p.use_drag_threshold || (p.press_position - pos).length() >= s.pixel_drag_threshold) {
                    let data = p.clone();
                    execute(&d, Kind::BeginDrag, &data);
                    p.dragging = true;
                }
                if p.dragging {
                    if let Some(pp) = p.pointer_press.clone() {
                        if !Gc::ptr_eq(&pp, &d) {
                            let data = p.clone();
                            execute(&pp, Kind::PointerUp, &data);
                            s.eligible_for_click = false;
                            p.pointer_press = None;
                        }
                    }
                    let data = p.clone();
                    execute(&d, Kind::Drag, &data);
                }
            }
        }
        if released {
            let data = p.clone();
            if let Some(pp) = p.pointer_press.clone() { execute(&pp, Kind::PointerUp, &data); }
            let up_handler = over.as_ref().and_then(|g| find_handler(g, Kind::Click));
            if TOUCH_LOG.with(|t| t.get()) {
                crate::info!("touch release at {:?}: over {:?} press {:?} up {:?} eligible {} dragging {} long-right {}", pos,
                    over.as_ref().map(|g| g.name.clone()), p.pointer_press.as_ref().map(|g| g.name.clone()),
                    up_handler.as_ref().map(|g| g.name.clone()), s.eligible_for_click, p.dragging, m.long_press_right);
            }
            if let Some(pp) = p.pointer_press.clone() {
                if same(&Some(pp.clone()), &up_handler) && s.eligible_for_click {
                    let mut click = data.clone();
                    if m.long_press_right { click.button = 1; }
                    execute(&pp, Kind::Click, &click);
                }
            }
            if p.dragging {
                if let Some(g) = &over { let _ = execute_hierarchy(g, Kind::Drop, &data); }
                if let Some(d) = p.pointer_drag.clone() { execute(&d, Kind::EndDrag, &data); }
            }
            s.eligible_for_click = false;
            p.pointer_press = None;
            p.pointer_drag = None;
            p.dragging = false;
        }
    }
}

thread_local! {
    static TOUCH_LOG: std::cell::Cell<bool> = const { std::cell::Cell::new(false) };
}
/// Boot line `touchlog`: one log line per pointer release (what was hit, pressed, clicked).
pub fn set_touch_log(v: bool) { TOUCH_LOG.with(|t| t.set(v)); }

/// For engine/input.rs at a press: (a UI raycast target is under `pos`, its click handler is an
/// EventTrigger that reads the right button).
pub fn press_target_info(pos: Vec2) -> (bool, bool) {
    let Some(over) = raycast(pos) else { return (false, false) };
    let wants_right = find_handler(&over, Kind::Click)
        .map(|h| triggers_of(&h).iter().any(|t| t.reads_right_button && t.triggers.iter().any(|e| e.event_id == EventTriggerType::PointerClick)))
        .unwrap_or(false);
    (true, wants_right)
}

fn same(a: &Option<Gc<GameObject>>, b: &Option<Gc<GameObject>>) -> bool {
    match (a, b) { (Some(x), Some(y)) => Gc::ptr_eq(x, y), (None, None) => true, _ => false }
}

/// GamePad screen pixels (854x480, y down) -> TV pixels (y up).
pub fn drc_to_tv(p: Vec2, w: f32, h: f32) -> Vec2 { Vec2::new(p.x * w / 854.0, h - p.y * h / 480.0) }

/// AxisEventData.moveDir from a vector and dead zone (BaseInputModule.DetermineMoveDirection).
pub fn move_dir(v: Vec2, dead: f32) -> MoveDirection {
    if v.length_squared() < dead * dead { return MoveDirection::None; }
    if v.x.abs() > v.y.abs() { if v.x > 0.0 { MoveDirection::Right } else { MoveDirection::Left } } else if v.y > 0.0 { MoveDirection::Up } else { MoveDirection::Down }
}

fn handle_enter_exit(p: &mut PointerEventData, new: Option<Gc<GameObject>>) {
    // Exit from the old object and its parents that are not parents of the new one; enter the rest.
    let old = p.pointer_enter.clone();
    if same(&old, &new) { return; }
    let chain = |g: &Option<Gc<GameObject>>| -> Vec<Gc<GameObject>> {
        let mut v = Vec::new();
        // The hover stays after a release (mouse semantics), so the old object may have been destroyed since
        // (a menu rebuilt its buttons): Unity drops destroyed objects from the hover list, so stop the walk there.
        if g.as_ref().map(|g| g.destroyed).unwrap_or(false) { return v; }
        let mut t = g.as_ref().map(|g| g.transform.clone());
        while let Some(tr) = t {
            match tr.game_object.upgrade() { Some(go) if !go.destroyed => v.push(go), _ => break }
            t = tr.parent();
        }
        v
    };
    let oc = chain(&old);
    let nc = chain(&new);
    let data = p.clone();
    for g in &oc { if !nc.iter().any(|x| Gc::ptr_eq(x, g)) { execute(g, Kind::Exit, &data); } }
    for g in &nc { if !oc.iter().any(|x| Gc::ptr_eq(x, g)) { execute(g, Kind::Enter, &data); } }
    p.pointer_enter = new;
}

// ---------------------------------------------------------------- ExecuteEvents

#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub enum Kind {
    Enter,
    Exit,
    PointerDown,
    PointerUp,
    Click,
    InitDrag,
    BeginDrag,
    Drag,
    EndDrag,
    Drop,
    Select,
    Deselect,
    Move,
    Submit,
    Cancel,
}

fn trigger_type(k: Kind) -> EventTriggerType {
    match k {
        Kind::Enter => EventTriggerType::PointerEnter,
        Kind::Exit => EventTriggerType::PointerExit,
        Kind::PointerDown => EventTriggerType::PointerDown,
        Kind::PointerUp => EventTriggerType::PointerUp,
        Kind::Click => EventTriggerType::PointerClick,
        Kind::InitDrag => EventTriggerType::InitializePotentialDrag,
        Kind::BeginDrag => EventTriggerType::BeginDrag,
        Kind::Drag => EventTriggerType::Drag,
        Kind::EndDrag => EventTriggerType::EndDrag,
        Kind::Drop => EventTriggerType::Drop,
        Kind::Select => EventTriggerType::Select,
        Kind::Deselect => EventTriggerType::Deselect,
        Kind::Move => EventTriggerType::Move,
        Kind::Submit => EventTriggerType::Submit,
        Kind::Cancel => EventTriggerType::Cancel,
    }
}

fn scroll_rect_of(go: &GameObject) -> Option<Gc<ScrollRect>> { go.get_component::<ScrollRect>().filter(|s| s.base.enabled) }

// ---------------------------------------------------------------- script handlers (IPointerDownHandler...)

/// A game script's event interface method (IPointerDownHandler.OnPointerDown, ISelectHandler.OnSelect,
/// ISubmitHandler.OnSubmit...), called with the event data like ExecuteEvents does.
pub type ScriptHandler = fn(&crate::engine::scene::CompSlot, &EventData);

thread_local! {
    static SCRIPT_HANDLERS: RefCell<Vec<(std::any::TypeId, Kind, ScriptHandler)>> = const { RefCell::new(Vec::new()) };
}

/// Registers that script type T implements the handler interface for `k` (game/registry.rs).
pub fn register_script_handler<T: Component>(k: Kind, f: ScriptHandler) {
    let id = crate::engine::gc::any_type_id::<T>();
    SCRIPT_HANDLERS.with(|h| {
        let mut h = h.borrow_mut();
        h.retain(|(t, kk, _)| !(*t == id && *kk == k));
        h.push((id, k, f));
    });
}

/// The enabled script components on `go` that handle `k`.
fn script_handlers(go: &GameObject, k: Kind) -> Vec<(crate::engine::scene::CompSlot, ScriptHandler)> {
    let empty = SCRIPT_HANDLERS.with(|h| h.borrow().is_empty());
    if empty { return Vec::new(); }
    let mut out = Vec::new();
    for s in &go.comps {
        let b = s.c.base();
        if b.destroyed || !b.enabled { continue; }
        let tid = (*s.any).type_id();
        if let Some(f) = SCRIPT_HANDLERS.with(|h| h.borrow().iter().find(|(t, kk, _)| *t == tid && *kk == k).map(|x| x.2)) { out.push((s.clone(), f)); }
    }
    out
}

fn run_scripts(go: &GameObject, k: Kind, d: &EventData) -> bool {
    let hs = script_handlers(go, k);
    for (s, f) in &hs { f(s, d); }
    !hs.is_empty()
}

/// Whether `go` has a handler for `k` (ExecuteEvents.CanHandleEvent).
fn can_handle(go: &GameObject, k: Kind) -> bool {
    if !triggers_of(go).is_empty() { return true; }
    if !script_handlers(go, k).is_empty() { return true; }
    let sel = SelectableRef::of(go);
    let sr = scroll_rect_of(go).is_some();
    match k {
        Kind::Enter | Kind::Exit | Kind::PointerDown | Kind::PointerUp | Kind::Select | Kind::Deselect | Kind::Move => sel.is_some(),
        Kind::Click | Kind::Submit => sel.map(|s| s.handles_click()).unwrap_or(false),
        Kind::Cancel => matches!(sel, Some(SelectableRef::Dropdown(_)) | Some(SelectableRef::InputField(_)))
            || matches!(&sel, Some(SelectableRef::Toggle(t)) if super::dropdown::is_item(&t.base.game_object())),
        Kind::InitDrag | Kind::BeginDrag | Kind::Drag | Kind::EndDrag => sr || sel.map(|s| s.handles_drag()).unwrap_or(false),
        // IDropHandler: only EventTriggers and scripts (no built-in uGUI component takes a drop).
        Kind::Drop => false,
    }
}

/// ExecuteEvents.GetEventHandler: `go` or its first parent that handles `k`.
pub fn find_handler(go: &Gc<GameObject>, k: Kind) -> Option<Gc<GameObject>> {
    let mut t: Option<Gc<Transform>> = Some(go.transform.clone());
    while let Some(tr) = t {
        let g = tr.game_object();
        if g.active_in_hierarchy() && can_handle(&g, k) { return Some(g); }
        t = tr.parent();
    }
    None
}

/// ExecuteEvents.ExecuteHierarchy: runs on the first handler up the parents; returns it.
pub fn execute_hierarchy(go: &Gc<GameObject>, k: Kind, p: &PointerEventData) -> Option<Gc<GameObject>> {
    let h = find_handler(go, k)?;
    execute(&h, k, p);
    Some(h)
}

/// ExecuteEvents.Execute(go, data, handler) for pointer-style events.
pub fn execute(go: &Gc<GameObject>, k: Kind, p: &PointerEventData) -> bool {
    if !go.active_in_hierarchy() { return false; }
    let mut handled = false;
    let sel = SelectableRef::of(go);
    // uGUI's own handlers (Selectable/Button/Toggle/Slider/ScrollRect) ignore everything but the left button
    // (`if (eventData.button != PointerEventData.InputButton.Left) return;`); EventTriggers and scripts get all.
    let left = p.button == 0;
    if let Some(s) = &sel {
        handled = true;
        match k {
            Kind::Enter => s.on_pointer_enter(),
            Kind::Exit => s.on_pointer_exit(),
            Kind::PointerDown if left => s.on_pointer_down(p),
            Kind::PointerUp if left => s.on_pointer_up(p),
            Kind::Click => { handled = left && s.on_pointer_click(); }
            Kind::Drag if left => s.on_drag(p),
            _ => {}
        }
    }
    if let Some(sr) = scroll_rect_of(go).filter(|_| left) {
        match k {
            Kind::InitDrag => { sr.on_initialize_potential_drag(); handled = true; }
            Kind::BeginDrag => { sr.on_begin_drag(p); handled = true; }
            Kind::Drag => { sr.on_drag(p); handled = true; }
            Kind::EndDrag => { sr.on_end_drag(); handled = true; }
            _ => {}
        }
    }
    let d = EventData::Pointer(p.clone());
    if run_scripts(go, k, &d) { handled = true; }
    for t in triggers_of(go) { t.fire(trigger_type(k), &d); handled = true; }
    handled
}

/// ExecuteEvents.Execute(go, axisEventData, moveHandler).
pub fn execute_move(go: &Gc<GameObject>, dir: MoveDirection) -> bool {
    let e = AxisEventData { move_dir: dir, move_vector: Vec2::ZERO, selected_object: Some(go.clone()) };
    let mut h = false;
    if let Some(s) = SelectableRef::of(go) { s.on_move(&e); h = true; }
    if run_scripts(go, Kind::Move, &EventData::Axis(e.clone())) { h = true; }
    for t in triggers_of(go) { t.fire(EventTriggerType::Move, &EventData::Axis(e.clone())); h = true; }
    h
}
/// ExecuteEvents.Execute(go, data, submitHandler).
pub fn execute_submit(go: &Gc<GameObject>) -> bool {
    if !go.active_in_hierarchy() { return false; }
    let mut h = SelectableRef::of(go).map(|s| s.on_submit()).unwrap_or(false);
    if run_scripts(go, Kind::Submit, &EventData::Base) { h = true; }
    for t in triggers_of(go) { t.fire(EventTriggerType::Submit, &EventData::Base); h = true; }
    h
}
/// ExecuteEvents.Execute(go, data, cancelHandler).
pub fn execute_cancel(go: &Gc<GameObject>) -> bool {
    if !go.active_in_hierarchy() { return false; }
    let mut h = SelectableRef::of(go).map(|s| s.on_cancel()).unwrap_or(false);
    if run_scripts(go, Kind::Cancel, &EventData::Base) { h = true; }
    for t in triggers_of(go) { t.fire(EventTriggerType::Cancel, &EventData::Base); h = true; }
    h
}
fn execute_select(go: &Gc<GameObject>) {
    if let Some(s) = SelectableRef::of(go) { s.on_select(); }
    run_scripts(go, Kind::Select, &EventData::Base);
    for t in triggers_of(go) { t.fire(EventTriggerType::Select, &EventData::Base); }
}
fn execute_deselect(go: &Gc<GameObject>) {
    if let Some(s) = SelectableRef::of(go) { s.on_deselect(); }
    run_scripts(go, Kind::Deselect, &EventData::Base);
    for t in triggers_of(go) { t.fire(EventTriggerType::Deselect, &EventData::Base); }
}

// ---------------------------------------------------------------- raycast

/// GraphicRaycaster over all screen-space canvases: the topmost raycast-target Graphic's GameObject
/// at a TV pixel (canvas sorting order, then draw order).
pub fn raycast(pos: Vec2) -> Option<Gc<GameObject>> {
    let mut best: Option<((i32, usize), Gc<GameObject>)> = None;
    let mut seq = 0usize;
    for c in root_canvases() {
        if c.render_mode == super::canvas::RenderMode::WorldSpace { continue; }
        if c.base.game_object().get_component::<super::canvas::GraphicRaycaster>().map(|r| !r.base.enabled).unwrap_or(false) { continue; }
        walk_hits(&c.base.transform(), c.sorting_order, pos, &mut seq, &mut best, true);
    }
    best.map(|b| b.1)
}

/// All hits, topmost first (EventSystem.RaycastAll).
pub fn raycast_all(pos: Vec2) -> Vec<Gc<GameObject>> {
    let mut hits: Vec<((i32, usize), Gc<GameObject>)> = Vec::new();
    let mut seq = 0usize;
    fn walk(t: &Gc<Transform>, order: i32, pos: Vec2, seq: &mut usize, out: &mut Vec<((i32, usize), Gc<GameObject>)>, root: bool) {
        let go = t.game_object();
        if !go.active_in_hierarchy() { return; }
        let mut order = order;
        if !root { if let Some(c) = go.get_component::<Canvas>() { if c.base.enabled && c.override_sorting { order = c.sorting_order; } } }
        if hit_here(&go, pos) { *seq += 1; out.push(((order, *seq), go.clone())); }
        for ch in t.children.clone() { walk(&ch, order, pos, seq, out, false); }
    }
    for c in root_canvases() {
        if c.render_mode == super::canvas::RenderMode::WorldSpace { continue; }
        walk(&c.base.transform(), c.sorting_order, pos, &mut seq, &mut hits, true);
    }
    hits.sort_by(|a, b| b.0.cmp(&a.0));
    hits.into_iter().map(|h| h.1).collect()
}

fn hit_here(go: &Gc<GameObject>, pos: Vec2) -> bool {
    let Some(g) = GraphicRef::of(go) else { return false };
    if !g.base().enabled || !g.raycast_hit(pos) { return false; }
    if !group_allows(go).1 { return false; }
    point_visible(&go.transform, pos)
}

fn walk_hits(t: &Gc<Transform>, order: i32, pos: Vec2, seq: &mut usize, best: &mut Option<((i32, usize), Gc<GameObject>)>, root: bool) {
    let go = t.game_object();
    if !go.active_in_hierarchy() { return; }
    let mut order = order;
    if !root {
        if let Some(c) = go.get_component::<Canvas>() { if c.base.enabled && c.override_sorting { order = c.sorting_order; } }
    }
    if hit_here(&go, pos) {
        *seq += 1;
        let k = (order, *seq);
        if best.as_ref().map(|b| k > b.0).unwrap_or(true) { *best = Some((k, go.clone())); }
    }
    for ch in t.children.clone() { walk_hits(&ch, order, pos, seq, best, false); }
}

/// Input.mousePosition: the GamePad touch in TV pixels (y up); the last touched point when released
/// (engine/input.rs, updated once per frame before any script runs).
pub fn mouse_position() -> Vec2 { input::mouse_position() }

/// EventSystem.IsPointerOverGameObject: the pointer (where a mouse would be: the last touched point) is
/// over a raycast target.
pub fn is_pointer_over_game_object() -> bool {
    let m = input::mouse();
    if !m.seen { return false; }
    raycast(m.pos).is_some()
}

#[cfg(test)]
mod tests {
    use super::*;
    use crate::engine::add_component;
    use crate::engine::input::RawInput;
    use crate::engine::ui::rect::new_ui_object;
    use crate::engine::ui::{Button, Canvas, GraphicRaycaster, Image, RectTransformExt};
    use std::cell::Cell;
    use std::rc::Rc;

    fn frame(touch: Option<(f32, f32)>) {
        let raw = match touch {
            Some((x, y)) => RawInput { touch: 1, tx: x, ty: y, ..Default::default() },
            None => RawInput::default(),
        };
        crate::engine::tick(1.0 / 60.0, raw);
    }

    /// An inventory-item-like button at the screen centre: Button + EventTrigger whose PointerClick reads
    /// the right button. Counts (onClick, PointerClick with GetMouseButtonUp(1), PointerClick without, Drag).
    fn setup() -> (Rc<Cell<i32>>, Rc<Cell<i32>>, Rc<Cell<i32>>, Rc<Cell<i32>>) {
        crate::engine::render::set_screen_size(1280, 720);
        crate::engine::input::reset_mouse();
        let canvas = GameObject::new("Canvas");
        add_component(&canvas, Canvas { render_mode: crate::engine::ui::RenderMode::ScreenSpaceOverlay, ..Default::default() });
        add_component(&canvas, GraphicRaycaster::default());
        let es = GameObject::new("EventSystem");
        add_component(&es, EventSystem::default());
        let item = new_ui_object("Item", Some(&canvas.transform));
        item.transform.set_size_delta(Vec2::new(200.0, 200.0));
        add_component(&item, Image::default());
        let b = add_component(&item, Button::default());
        let on_click = Rc::new(Cell::new(0));
        let o = on_click.clone();
        b.m().on_click.add_listener(move |_| o.set(o.get() + 1));
        let t = add_component(&item, EventTrigger::default());
        t.m().reads_right_button = true;
        let (right, left, drags) = (Rc::new(Cell::new(0)), Rc::new(Cell::new(0)), Rc::new(Cell::new(0)));
        let (r, l, d) = (right.clone(), left.clone(), drags.clone());
        t.add(EventTriggerType::PointerClick, move |_| {
            if input::get_mouse_button_up(1) { r.set(r.get() + 1) } else { l.set(l.get() + 1) }
        });
        t.add(EventTriggerType::Drag, move |_| { if input::get_mouse_button(0) { d.set(d.get() + 1) } });
        crate::engine::ui::canvas::update_canvases();
        frame(None);
        (on_click, right, left, drags)
    }

    #[test]
    fn touch_is_the_left_mouse_button() {
        let _ = setup();
        // First frame: the pointer moves there (hover), the button goes down the frame after.
        frame(Some((427.0, 240.0)));
        assert!(!input::get_mouse_button(0) && !input::get_mouse_button_down(0));
        frame(Some((427.0, 240.0)));
        let m = input::mouse();
        assert!(m.down[0] && m.held[0] && !m.up[0]);
        assert!((m.pos - Vec2::new(427.0 * 1280.0 / 854.0, 720.0 - 240.0 * 1.5)).length() < 0.01, "{:?}", m.pos);
        assert!(m.press_over_ui && m.press_wants_right);
        frame(Some((500.0, 100.0)));
        assert!(input::get_mouse_button(0) && !input::get_mouse_button_down(0));
        assert!(input::mouse().delta.length() > 1.0);
        // A touch that started on UI moves no camera.
        assert_eq!(input::mouse_axis(), Vec2::ZERO);
        frame(None);
        assert!(input::get_mouse_button_up(0) && !input::get_mouse_button(0));
        // The position stays where the finger left.
        assert!((input::mouse_position() - Vec2::new(500.0 * 1280.0 / 854.0, 720.0 - 150.0)).length() < 0.01);
        frame(None);
        assert!(!input::get_mouse_button_up(0));
        // A touch on the 3D view (no UI there) is a "Mouse X/Y" drag.
        frame(Some((40.0, 40.0)));
        frame(Some((40.0, 40.0)));
        assert!(!input::mouse().press_over_ui);
        frame(Some((50.0, 40.0)));
        let a = input::mouse_axis();
        assert!((a.x - 10.0 * 1280.0 / 854.0 * 0.1).abs() < 1e-3 && a.y == 0.0, "{a:?}");
        frame(None);
    }

    #[test]
    fn tap_clicks_long_press_right_clicks() {
        let (on_click, right, left, _) = setup();
        // Tap: Button.onClick + a left PointerClick.
        frame(Some((427.0, 240.0)));
        frame(Some((427.0, 240.0)));
        frame(None);
        assert_eq!((on_click.get(), left.get(), right.get()), (1, 1, 0));
        // Held still for 0.6 s: a right click (no onClick: uGUI buttons take the left button only).
        for _ in 0..36 { frame(Some((427.0, 240.0))); }
        // After 0.5 s the press is a right press.
        assert!(input::get_mouse_button(1) && !input::get_mouse_button(0));
        frame(None);
        assert!(input::get_mouse_button_up(1) && !input::get_mouse_button_down(1));
        assert_eq!((on_click.get(), left.get(), right.get()), (1, 1, 1));
        frame(None);
        assert!(!input::get_mouse_button_up(1));
    }

    #[test]
    fn drag_and_release_on_the_same_object_still_clicks() {
        // Unity: the item is both the press and the drag handler, so its PointerClick fires after a drag
        // (that is how the PC game drops a dragged inventory item).
        let (on_click, right, left, drags) = setup();
        frame(Some((427.0, 240.0)));
        for i in 1..=10 { frame(Some((427.0 + i as f32 * 4.0, 240.0))); }
        assert!(drags.get() > 0, "drag events");
        frame(None);
        assert_eq!((left.get(), right.get()), (1, 0));
        assert_eq!(on_click.get(), 1);
        // Long press that moved: not a right click.
        frame(Some((400.0, 240.0)));
        for i in 0..40 { frame(Some((400.0 + (i % 2) as f32 * 30.0, 240.0))); }
        frame(None);
        assert_eq!(right.get(), 0);
    }
}
