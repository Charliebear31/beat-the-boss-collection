//! uGUI + TextMeshPro for the port (UnityEngine.UI, UnityEngine.EventSystems, TMPro).
//!
//! - `rect`: RectTransform math (anchors, pivot, sizeDelta, anchoredPosition, offsets, rect, corners).
//! - `canvas`: Canvas, CanvasScaler, CanvasGroup, GraphicRaycaster.
//! - `graphic`: Graphic base, Image (Simple/Sliced/Tiled/Filled), RawImage, Sprite.
//! - `font` + `text`: TMP font assets (.jgf, made by `examples/fontconv.rs` from the exported TMP assets),
//!   TextMeshProUGUI / TextMeshPro (3D) layout: rich text, wrapping, alignment, autosize, textInfo.
//! - `mask`: Mask and RectMask2D (rectangular clipping in the UI shaders).
//! - `layout`: LayoutElement, Horizontal/Vertical/Grid LayoutGroup, ContentSizeFitter.
//! - `selectable` + `widgets` + `scroll` + `dropdown` + `input_field`: Selectable, Button, Toggle,
//!   ToggleGroup, Slider, Scrollbar, ScrollRect, TMP_Dropdown, TMP_InputField.
//! - `events`: EventSystem (selection, gamepad navigation, Submit/Cancel), ExecuteEvents, EventTrigger,
//!   GamePad touchscreen pointer (DRC 854x480 -> TV-space canvas).
//! - `draw`: batches UI quads into host meshes (screen-space VIEW) after the 3D cameras.
//! - `clone`: Instantiate for UI hierarchies (DynaGUI instantiates its tmp_* templates).
//! - `templates`: DynaGUI's tmp_* templates as they are in the exported Title Screen scene.
//!
//! Positions: uGUI world space of a Screen Space canvas is TV pixels with y up (Unity screen space).
//! `Transform.local_position` stays the truth for positions; `anchored_position` is derived from it
//! against the parent's rect whenever it is read (so game code may set `transform.position` freely).

pub mod canvas;
pub mod clone;
pub mod draw;
pub mod dropdown;
pub mod events;
pub mod font;
pub mod graphic;
pub mod input_field;
pub mod layout;
pub mod mask;
pub mod rect;
pub mod scroll;
pub mod selectable;
pub mod templates;
pub mod text;
pub mod tmp_import;
pub mod widgets;

use crate::engine::gc::{Gc, WeakGc};
use crate::engine::scene::{CompSlot, Component, GameObject};
use glam::{Vec2, Vec4};
use std::any::Any;
use std::cell::RefCell;
use std::collections::HashMap;
use std::rc::Rc;

pub use canvas::{Canvas, CanvasGroup, CanvasScaler, GraphicRaycaster, RenderMode};
pub use dropdown::TmpDropdown;
pub use events::{EventSystem, EventTrigger, EventTriggerType};
pub use graphic::{Image, ImageType, RawImage, Sprite};
pub use input_field::TmpInputField;
pub use layout::{ContentSizeFitter, GridLayoutGroup, HorizontalLayoutGroup, LayoutElement, VerticalLayoutGroup};
pub use mask::{Mask, RectMask2D};
pub use rect::{Axis, Rect, RectTransformExt};
pub use scroll::{ScrollRect, Scrollbar};
pub use selectable::{Navigation, NavigationMode, Selectable};
pub use text::{TextAlignment, TextMeshPro, TextMeshProUgui};
pub use widgets::{Button, Slider, Toggle, ToggleGroup};

/// RectTransform data, kept in `Transform::rect` (see rect.rs for the math).
#[derive(Clone, Copy, Debug, PartialEq)]
pub struct RectData {
    pub anchor_min: Vec2,
    pub anchor_max: Vec2,
    pub anchored_position: Vec2,
    pub size_delta: Vec2,
    pub pivot: Vec2,
}

impl Default for RectData {
    fn default() -> Self {
        RectData {
            anchor_min: Vec2::splat(0.5),
            anchor_max: Vec2::splat(0.5),
            anchored_position: Vec2::ZERO,
            size_delta: Vec2::splat(100.0),
            pivot: Vec2::splat(0.5),
        }
    }
}

/// UnityEvent / UnityEvent<T>: persistent (inspector) calls from the scene/prefab, then runtime listeners.
/// Instantiate copies the persistent calls but not the runtime listeners (Unity), so Clone keeps only those.
pub struct UnityEvent<T: Clone + 'static> {
    listeners: Vec<(u32, Rc<dyn Fn(T)>)>,
    next: u32,
    pub persistent: Vec<PersistentCall>,
}

impl<T: Clone + 'static> Default for UnityEvent<T> {
    fn default() -> Self { UnityEvent { listeners: Vec::new(), next: 1, persistent: Vec::new() } }
}
impl<T: Clone + 'static> Clone for UnityEvent<T> {
    fn clone(&self) -> Self { UnityEvent { persistent: self.persistent.clone(), ..UnityEvent::default() } }
}

// ---------------------------------------------------------------- persistent calls

/// The target of a persistent call (m_Target): a component or a GameObject, held weakly.
#[derive(Clone)]
pub enum PTarget {
    Comp(WeakGc<dyn Component>, std::rc::Weak<dyn Any>),
    Go(WeakGc<GameObject>),
}

/// A live target.
#[derive(Clone)]
pub enum PTargetLive {
    Comp(CompSlot),
    Go(Gc<GameObject>),
}

impl PTargetLive {
    pub fn game_object(&self) -> Gc<GameObject> {
        match self { PTargetLive::Comp(s) => s.c.base().game_object(), PTargetLive::Go(g) => g.clone() }
    }
    pub fn slot(&self) -> Option<&CompSlot> { match self { PTargetLive::Comp(s) => Some(s), _ => None } }
}

impl PTarget {
    pub fn of_slot(s: &CompSlot) -> PTarget { PTarget::Comp(s.c.downgrade(), Rc::downgrade(&s.any)) }
    pub fn upgrade(&self) -> Option<PTargetLive> {
        match self {
            PTarget::Comp(c, a) => {
                let s = CompSlot { c: c.upgrade()?, any: a.upgrade()? };
                if s.c.base().destroyed { None } else { Some(PTargetLive::Comp(s)) }
            }
            PTarget::Go(g) => g.upgrade().filter(|g| !g.destroyed).map(PTargetLive::Go),
        }
    }
}

/// The argument of a persistent call, by PersistentListenerMode: EventDefined (0) passes the event's own
/// value (`Dynamic`), Void (1) none, Object (2), Int (3), Float (4), String (5), Bool (6).
#[derive(Clone)]
pub enum PArg {
    Void,
    Object(Option<PTarget>),
    Int(i32),
    Float(f32),
    Str(String),
    Bool(bool),
    /// The UnityEvent<T> argument (downcast to bool / f32 / i32 / String / Vec2 / EventData...).
    Dynamic(Rc<dyn Any>),
}

impl PArg {
    pub fn as_bool(&self) -> Option<bool> { match self { PArg::Bool(b) => Some(*b), PArg::Dynamic(d) => d.downcast_ref::<bool>().copied(), _ => None } }
    pub fn as_f32(&self) -> Option<f32> { match self { PArg::Float(f) => Some(*f), PArg::Dynamic(d) => d.downcast_ref::<f32>().copied(), _ => None } }
    pub fn as_i32(&self) -> Option<i32> { match self { PArg::Int(i) => Some(*i), PArg::Dynamic(d) => d.downcast_ref::<i32>().copied(), _ => None } }
    pub fn as_str(&self) -> Option<String> { match self { PArg::Str(s) => Some(s.clone()), PArg::Dynamic(d) => d.downcast_ref::<String>().cloned(), _ => None } }
}

/// One entry of m_PersistentCalls.m_Calls.
#[derive(Clone)]
pub struct PersistentCall {
    pub target: Option<PTarget>,
    /// Class name of m_TargetAssemblyTypeName without namespace / assembly ("DynaTitleMenu"), or the
    /// target component's type name.
    pub class: String,
    pub method: String,
    /// PersistentListenerMode.
    pub mode: i32,
    pub arg: PArg,
    /// UnityEventCallState: 0 Off, 1 EditorAndRuntime, 2 RuntimeOnly.
    pub call_state: i32,
}

/// Runs a persistent call on its target; true when a handler ran.
pub type PersistentFn = fn(&PTargetLive, &PArg) -> bool;

thread_local! {
    static PERSISTENT: RefCell<HashMap<(String, String), PersistentFn>> = RefCell::new(HashMap::new());
    static PERSISTENT_MISSES: RefCell<std::collections::HashSet<(String, String)>> = RefCell::new(Default::default());
}

/// Registers the method a persistent call names, per class (game/registry.rs fills the game's; the engine
/// adds GameObject.SetActive and Behaviour.set_enabled).
pub fn register_persistent(class: &str, method: &str, f: PersistentFn) {
    PERSISTENT.with(|p| p.borrow_mut().insert((class.to_string(), method.to_string()), f));
}

fn builtin_persistent(t: &PTargetLive, method: &str, arg: &PArg) -> bool {
    match (method, t) {
        ("SetActive", _) => {
            if let Some(b) = arg.as_bool() { crate::engine::scene::set_active(&t.game_object(), b); return true; }
            false
        }
        ("set_enabled", PTargetLive::Comp(s)) => {
            if let Some(b) = arg.as_bool() { crate::engine::scene::set_enabled(&s.c, b); return true; }
            false
        }
        _ => false,
    }
}

/// Dispatches one persistent call (`dynamic` = the event's value for EventDefined calls).
pub fn dispatch_persistent(c: &PersistentCall, dynamic: Option<Rc<dyn Any>>) -> bool {
    if c.call_state == 0 { return false; }
    let Some(t) = c.target.as_ref().and_then(|t| t.upgrade()) else { return false };
    let arg = if c.mode == 0 { dynamic.map(PArg::Dynamic).unwrap_or(PArg::Void) } else { c.arg.clone() };
    let class = match &t { PTargetLive::Comp(s) if c.class.is_empty() => s.c.type_name().to_string(), _ => c.class.clone() };
    if let Some(f) = PERSISTENT.with(|p| p.borrow().get(&(class.clone(), c.method.clone())).copied()) { return f(&t, &arg); }
    if builtin_persistent(&t, &c.method, &arg) { return true; }
    let key = (class, c.method.clone());
    if PERSISTENT_MISSES.with(|m| m.borrow_mut().insert(key.clone())) {
        crate::warn!("UnityEvent: no handler for persistent call {}.{} (game/registry.rs register_persistent_calls)", key.0, key.1);
    }
    false
}

impl<T: Clone + 'static> UnityEvent<T> {
    /// The serialized event (`m_OnClick`, `onValueChanged`...): its m_PersistentCalls, targets resolved
    /// against the file being loaded.
    pub fn from_value(v: &crate::engine::assets::Value, cx: &crate::engine::assets::LoadCtx) -> Self {
        UnityEvent { persistent: read_persistent_calls(v, cx), ..UnityEvent::default() }
    }
    /// Instantiate: targets inside the copied hierarchy point at the copies.
    pub fn remap(&mut self, map: &crate::engine::scene::Remap) {
        for c in &mut self.persistent {
            let Some(t) = c.target.as_ref().and_then(|t| t.upgrade()) else { continue };
            c.target = Some(match t {
                PTargetLive::Comp(s) => match map.slot(&s) { Some(n) => PTarget::of_slot(&n), None => PTarget::of_slot(&s) },
                PTargetLive::Go(g) => PTarget::Go(map.go(&g).downgrade()),
            });
        }
    }
    pub fn persistent_count(&self) -> usize { self.persistent.len() }
    /// AddListener; the id can be passed to `remove_listener`.
    pub fn add_listener(&mut self, f: impl Fn(T) + 'static) -> u32 {
        let id = self.next;
        self.next += 1;
        self.listeners.push((id, Rc::new(f)));
        id
    }
    pub fn remove_listener(&mut self, id: u32) { self.listeners.retain(|(i, _)| *i != id); }
    pub fn remove_all_listeners(&mut self) { self.listeners.clear(); }
    pub fn listener_count(&self) -> usize { self.listeners.len() }
    /// Invoke: persistent calls first, then runtime listeners (Unity's InvokableCallList order); listeners
    /// added or removed by a listener take effect from the next Invoke (like Unity).
    pub fn invoke(&self, v: T) {
        if !self.persistent.is_empty() {
            let pc = self.persistent.clone();
            for c in &pc {
                let dynamic: Option<Rc<dyn Any>> = if c.mode == 0 { Some(Rc::new(v.clone())) } else { None };
                // Unity's ExecuteEvents logs an exception from a handler and the event system goes on.
                crate::engine::guard::call("UnityEvent", &c.method, || { dispatch_persistent(c, dynamic); });
            }
        }
        let ls: Vec<Rc<dyn Fn(T)>> = self.listeners.iter().map(|(_, f)| f.clone()).collect();
        for f in ls {
            let v = v.clone();
            crate::engine::guard::call("UnityEvent", "listener", move || f(v));
        }
    }
}

/// m_PersistentCalls.m_Calls of a serialized UnityEvent.
pub fn read_persistent_calls(v: &crate::engine::assets::Value, cx: &crate::engine::assets::LoadCtx) -> Vec<PersistentCall> {
    let target_of = |r: &crate::engine::assets::Value| -> Option<PTarget> {
        if let Some(s) = cx.slot(r) { return Some(PTarget::of_slot(&s)); }
        cx.game_object(r).map(|g| PTarget::Go(g.downgrade()))
    };
    v.get("m_PersistentCalls")
        .get("m_Calls")
        .seq()
        .iter()
        .map(|c| {
            let tn = c.get("m_TargetAssemblyTypeName").str();
            let class = tn.split(',').next().unwrap_or("").trim().rsplit('.').next().unwrap_or("").to_string();
            let a = c.get("m_Arguments");
            let mode = c.get("m_Mode").i32();
            let arg = match mode {
                2 => PArg::Object(target_of(a.get("m_ObjectArgument"))),
                3 => PArg::Int(a.get("m_IntArgument").i32()),
                4 => PArg::Float(a.get("m_FloatArgument").f32()),
                5 => PArg::Str(a.get("m_StringArgument").str()),
                6 => PArg::Bool(a.get("m_BoolArgument").bool()),
                _ => PArg::Void,
            };
            PersistentCall { target: target_of(c.get("m_Target")), class, method: c.get("m_MethodName").str(), mode, arg, call_state: if c.has("m_CallState") { c.get("m_CallState").i32() } else { 2 } }
        })
        .collect()
}

/// Unity Color helpers (linear floats, no colour-space conversion: the game is in Gamma space).
pub fn rgba(r: f32, g: f32, b: f32, a: f32) -> Vec4 { Vec4::new(r, g, b, a) }

/// `#rgb`, `#rgba`, `#rrggbb`, `#rrggbbaa` (TMP rich text / ColorUtility).
pub fn parse_hex_color(s: &str) -> Option<Vec4> {
    let h = s.strip_prefix('#')?;
    let d = |c: u8| -> Option<f32> { (c as char).to_digit(16).map(|v| v as f32) };
    let b = h.as_bytes();
    match b.len() {
        3 | 4 => {
            let mut c = [1.0f32; 4];
            for i in 0..b.len() { c[i] = d(b[i])? * 17.0 / 255.0; }
            Some(Vec4::from_array(c))
        }
        6 | 8 => {
            let mut c = [1.0f32; 4];
            for i in 0..b.len() / 2 { c[i] = (d(b[2 * i])? * 16.0 + d(b[2 * i + 1])?) / 255.0; }
            Some(Vec4::from_array(c))
        }
        _ => None,
    }
}

/// TMP's named colours (`<color=red>`).
pub fn named_color(s: &str) -> Option<Vec4> {
    Some(match s.to_ascii_lowercase().as_str() {
        "red" => rgba(1.0, 0.0, 0.0, 1.0),
        "lightblue" => rgba(173.0 / 255.0, 216.0 / 255.0, 230.0 / 255.0, 1.0),
        "blue" => rgba(0.0, 0.0, 1.0, 1.0),
        "grey" | "gray" => rgba(128.0 / 255.0, 128.0 / 255.0, 128.0 / 255.0, 1.0),
        "black" => rgba(0.0, 0.0, 0.0, 1.0),
        "green" => rgba(0.0, 1.0, 0.0, 1.0),
        "white" => rgba(1.0, 1.0, 1.0, 1.0),
        "orange" => rgba(1.0, 128.0 / 255.0, 0.0, 1.0),
        "purple" => rgba(160.0 / 255.0, 32.0 / 255.0, 240.0 / 255.0, 1.0),
        "yellow" => rgba(1.0, 1.0, 0.0, 1.0),
        _ => return None,
    })
}

/// Everything the UI does once per frame after LateUpdate (Unity: Canvas.willRenderCanvases):
/// canvas scaling, layout rebuild, ScrollRect/transition tweens.
pub fn late_update() {
    canvas::update_canvases();
    layout::rebuild_all();
    graphic::update_tweens();
}

/// Canvas.ForceUpdateCanvases.
pub fn force_update_canvases() {
    canvas::update_canvases();
    layout::rebuild_all();
}
