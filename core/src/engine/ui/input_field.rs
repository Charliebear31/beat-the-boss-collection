//! TMPro.TMP_InputField without a hardware keyboard: activating the field (Submit / tap / Select +
//! ActivateInputField) posts a keyboard request that the host answers with its on-screen keyboard
//! (Wii U swkbd). Hooks: `keyboard_request()` (poll; lib.rs exports jg_kbd_request for the host) and
//! `keyboard_result(Some(text) | None)`. The text is validated by contentType and characterLimit, then
//! onValueChanged, onEndEdit and onSubmit fire like after typing + Enter. No caret or selection drawing.

use super::canvas::fresh_base;
use super::graphic::GraphicRef;
use super::selectable::{Selectable, SelectableRef};
use super::text::TextMeshProUgui;
use super::UnityEvent;
use crate::engine::gc::{Gc, WeakGc};
use crate::engine::scene::{Base, Component, GameObject, Remap};
use std::cell::RefCell;

#[derive(Clone, Copy, Debug, PartialEq, Eq, Default)]
pub enum ContentType {
    #[default]
    Standard = 0,
    Autocorrected = 1,
    IntegerNumber = 2,
    DecimalNumber = 3,
    Alphanumeric = 4,
    Name = 5,
    EmailAddress = 6,
    Password = 7,
    Pin = 8,
    Custom = 9,
}

impl ContentType {
    pub fn from_i32(v: i32) -> ContentType {
        match v {
            1 => ContentType::Autocorrected, 2 => ContentType::IntegerNumber, 3 => ContentType::DecimalNumber, 4 => ContentType::Alphanumeric,
            5 => ContentType::Name, 6 => ContentType::EmailAddress, 7 => ContentType::Password, 8 => ContentType::Pin, 9 => ContentType::Custom,
            _ => ContentType::Standard,
        }
    }
}

#[derive(Clone, Copy, Debug, PartialEq, Eq, Default)]
pub enum LineType {
    #[default]
    SingleLine = 0,
    MultiLineSubmit = 1,
    MultiLineNewline = 2,
}

/// What the host's software keyboard is asked for.
#[derive(Clone, Debug, PartialEq)]
pub struct KeyboardRequest {
    pub text: String,
    pub content_type: ContentType,
    pub character_limit: i32,
    pub multi_line: bool,
    pub hint: String,
}

thread_local! {
    static REQUEST: RefCell<Option<(KeyboardRequest, WeakGc<TmpInputField>)>> = const { RefCell::new(None) };
}

/// The pending keyboard request (the host shows its keyboard, then calls `keyboard_result`).
pub fn keyboard_request() -> Option<KeyboardRequest> { REQUEST.with(|r| r.borrow().as_ref().map(|x| x.0.clone())) }

/// The keyboard closed: Some(text) = OK, None = cancelled.
pub fn keyboard_result(text: Option<String>) {
    let Some((_, f)) = REQUEST.with(|r| r.borrow_mut().take()) else { return };
    let Some(f) = f.upgrade() else { return };
    match text {
        Some(t) => f.finish_edit(&t),
        None => f.m().is_focused = false,
    }
}

#[derive(Clone)]
pub struct TmpInputField {
    pub base: Base,
    pub sel: Selectable,
    pub text: String,
    /// GameObject of the TextMeshProUGUI that shows the text.
    pub text_component: Option<WeakGc<GameObject>>,
    /// GameObject of the placeholder Graphic.
    pub placeholder: Option<WeakGc<GameObject>>,
    pub content_type: ContentType,
    pub line_type: LineType,
    pub character_limit: i32,
    pub read_only: bool,
    pub asterisk_char: char,
    pub on_value_changed: UnityEvent<String>,
    pub on_end_edit: UnityEvent<String>,
    pub on_submit: UnityEvent<String>,
    pub on_select: UnityEvent<String>,
    pub on_deselect: UnityEvent<String>,
    pub is_focused: bool,
}

impl Default for TmpInputField {
    fn default() -> Self {
        TmpInputField {
            base: Base::default(),
            sel: Selectable::default(),
            text: String::new(),
            text_component: None,
            placeholder: None,
            content_type: ContentType::Standard,
            line_type: LineType::SingleLine,
            character_limit: 0,
            read_only: false,
            asterisk_char: '*',
            on_value_changed: UnityEvent::default(),
            on_end_edit: UnityEvent::default(),
            on_submit: UnityEvent::default(),
            on_select: UnityEvent::default(),
            on_deselect: UnityEvent::default(),
            is_focused: false,
        }
    }
}

impl Component for TmpInputField {
    crate::component_base!(TmpInputField, 0);
    fn on_enable(self: Gc<Self>) { SelectableRef::InputField(self.clone()).register(); self.update_label(); }
    fn on_disable(self: Gc<Self>) { SelectableRef::InputField(self).unregister(); }
    fn clone_box(&self) -> Option<Box<dyn Component>> { Some(Box::new(TmpInputField { base: fresh_base(&self.base), is_focused: false, ..self.clone() })) }
    fn remap(&mut self, map: &Remap) {
        self.sel.remap_refs(map);
        for o in [&mut self.text_component, &mut self.placeholder] {
            if let Some(g) = o.as_ref().and_then(|g| g.upgrade()) { *o = Some(map.go(&g).downgrade()); }
        }
    }
}

/// Keeps the characters a content type allows (TMP_InputField.Validate, simplified).
pub fn validate(ct: ContentType, s: &str, limit: i32) -> String {
    let mut out = String::new();
    let mut dot = false;
    for (i, c) in s.chars().enumerate() {
        let ok = match ct {
            ContentType::IntegerNumber => c.is_ascii_digit() || (c == '-' && i == 0),
            ContentType::DecimalNumber => {
                if c == '.' || c == ',' { let first = !dot; dot = true; first } else { c.is_ascii_digit() || (c == '-' && i == 0) }
            }
            ContentType::Pin => c.is_ascii_digit(),
            ContentType::Alphanumeric => c.is_ascii_alphanumeric(),
            ContentType::Name => c.is_alphabetic() || c == ' ' || c == '-' || c == '\'',
            ContentType::EmailAddress => c.is_ascii_alphanumeric() || "!#$%&'*+-/=?^_`{|}~.@".contains(c),
            _ => c != '\n' && c != '\r',
        };
        if ok { out.push(if ct == ContentType::DecimalNumber && c == ',' { '.' } else { c }); }
        if limit > 0 && out.chars().count() >= limit as usize { break; }
    }
    out
}

impl TmpInputField {
    pub fn is_focused(&self) -> bool { self.is_focused }
    fn label(&self) -> Option<Gc<TextMeshProUgui>> { self.text_component.as_ref().and_then(|g| g.upgrade()).and_then(|g| g.get_component::<TextMeshProUgui>()) }
    fn update_label(self: &Gc<Self>) {
        let shown = if matches!(self.content_type, ContentType::Password | ContentType::Pin) {
            self.asterisk_char.to_string().repeat(self.text.chars().count())
        } else {
            self.text.clone()
        };
        if let Some(l) = self.label() { l.set_text(&shown); }
        if let Some(p) = self.placeholder.as_ref().and_then(|g| g.upgrade()).and_then(|g| GraphicRef::of(&g)) {
            match p { GraphicRef::Image(i) => i.m().base.enabled = self.text.is_empty(), GraphicRef::Raw(i) => i.m().base.enabled = self.text.is_empty(), GraphicRef::Text(t) => t.m().base.enabled = self.text.is_empty() }
        }
    }
    /// TMP_InputField.text = v.
    pub fn set_text(self: &Gc<Self>, v: &str) {
        let n = validate(self.content_type, v, self.character_limit);
        if n == self.text { return; }
        self.m().text = n.clone();
        self.update_label();
        self.on_value_changed.invoke(n);
    }
    pub fn set_text_without_notify(self: &Gc<Self>, v: &str) {
        self.m().text = validate(self.content_type, v, self.character_limit);
        self.update_label();
    }
    /// ActivateInputField: ask the host keyboard for text.
    pub fn activate_input_field(self: &Gc<Self>) {
        let r = SelectableRef::InputField(self.clone());
        if !r.is_active() || !r.is_interactable() || self.read_only { return; }
        self.m().is_focused = true;
        let hint = self.placeholder.as_ref().and_then(|g| g.upgrade()).and_then(|g| g.get_component::<TextMeshProUgui>()).map(|t| t.t.text.clone()).unwrap_or_default();
        let req = KeyboardRequest { text: self.text.clone(), content_type: self.content_type, character_limit: self.character_limit, multi_line: self.line_type != LineType::SingleLine, hint };
        REQUEST.with(|r| *r.borrow_mut() = Some((req, self.downgrade())));
    }
    pub fn deactivate_input_field(self: &Gc<Self>) {
        if !self.is_focused { return; }
        self.m().is_focused = false;
        let t = self.text.clone();
        self.on_end_edit.invoke(t);
    }
    fn finish_edit(self: &Gc<Self>, t: &str) {
        self.set_text(t);
        self.m().is_focused = false;
        let t = self.text.clone();
        self.on_end_edit.invoke(t.clone());
        self.on_submit.invoke(t);
    }
    pub fn on_submit(self: &Gc<Self>) { if !self.is_focused { self.activate_input_field(); } }
    pub fn on_cancel(self: &Gc<Self>) {
        if self.is_focused {
            REQUEST.with(|r| { let mut r = r.borrow_mut(); if r.as_ref().map(|x| x.1.upgrade().map(|f| Gc::ptr_eq(&f, self)).unwrap_or(false)).unwrap_or(false) { *r = None; } });
            self.deactivate_input_field();
        }
    }
    pub fn on_select(self: &Gc<Self>) { let t = self.text.clone(); self.on_select.invoke(t); }
    pub fn on_deselect(self: &Gc<Self>) {
        self.deactivate_input_field();
        let t = self.text.clone();
        self.on_deselect.invoke(t);
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    use crate::engine::add_component;
    use crate::engine::ui::rect::new_ui_object;

    #[test]
    fn keyboard_roundtrip_and_validation() {
        assert_eq!(validate(ContentType::DecimalNumber, "-1,5.3x", 0), "-1.53");
        assert_eq!(validate(ContentType::IntegerNumber, "12-3", 0), "123");
        assert_eq!(validate(ContentType::Standard, "abcdef", 3), "abc");
        let go = new_ui_object("in", None);
        let f = add_component(&go, TmpInputField { content_type: ContentType::DecimalNumber, ..Default::default() });
        let got = std::rc::Rc::new(RefCell::new(String::new()));
        let g2 = got.clone();
        f.m().on_end_edit.add_listener(move |s| *g2.borrow_mut() = s);
        f.on_submit();
        assert!(f.is_focused());
        assert_eq!(keyboard_request().unwrap().content_type, ContentType::DecimalNumber);
        keyboard_result(Some("0.25".into()));
        assert_eq!(f.text, "0.25");
        assert_eq!(*got.borrow(), "0.25");
        assert!(keyboard_request().is_none());
    }
}
