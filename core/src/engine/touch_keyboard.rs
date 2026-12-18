//! `UnityEngine.TouchScreenKeyboard` on the host's software keyboard (the same request the TMP_InputField
//! uses, lib.rs `jg_kbd_*`): `Open` posts a request, the host shows its keyboard (Wii U: the system keyboard;
//! PC: typing into the window), and its answer sets `text` / `done` / `wasCanceled`.
// PORT: Unity updates `text` live while the user types; the host keyboards answer once, so `text` keeps the
// opening text until the keyboard closes.

use super::gc::{Gc, WeakGc};
use std::cell::{Cell, RefCell};

/// `UnityEngine.TouchScreenKeyboardType` values.
pub mod keyboard_type {
    pub const DEFAULT: i32 = 0;
    pub const ASCII_CAPABLE: i32 = 1;
    pub const NUMBERS_AND_PUNCTUATION: i32 = 2;
    pub const URL: i32 = 3;
    pub const NUMBER_PAD: i32 = 4;
    pub const PHONE_PAD: i32 = 5;
    pub const NAME_PHONE_PAD: i32 = 6;
    pub const EMAIL_ADDRESS: i32 = 7;
}

#[derive(Clone, Debug, Default, PartialEq)]
pub struct TouchScreenKeyboard {
    pub text: String,
    pub done: bool,
    pub was_canceled: bool,
    pub active: bool,
    pub keyboard_type: i32,
    pub autocorrection: bool,
    pub multiline: bool,
    pub secure: bool,
    pub alert: bool,
    pub placeholder: String,
}

thread_local! {
    /// The keyboard on screen (one at a time, like Unity: opening another replaces it).
    static CURRENT: RefCell<Option<WeakGc<TouchScreenKeyboard>>> = const { RefCell::new(None) };
    static HIDE_INPUT: Cell<bool> = const { Cell::new(false) };
    static AUTOROTATE: Cell<[bool; 4]> = const { Cell::new([true; 4]) };
}

impl TouchScreenKeyboard {
    /// `TouchScreenKeyboard.Open(text, type, autocorrection, multiline, secure, alert, textPlaceholder)`.
    pub fn open(text: &str, keyboard_type: i32, autocorrection: bool, multiline: bool, secure: bool, alert: bool, placeholder: &str) -> Gc<TouchScreenKeyboard> {
        if let Some(old) = current() {
            let o = old.m();
            o.active = false;
        }
        let k = Gc::new(TouchScreenKeyboard {
            text: text.to_string(),
            done: false,
            was_canceled: false,
            active: true,
            keyboard_type,
            autocorrection,
            multiline,
            secure,
            alert,
            placeholder: placeholder.to_string(),
        });
        CURRENT.with(|c| *c.borrow_mut() = Some(k.downgrade()));
        k
    }
    /// `keyboard.active = v`: false closes it (Unity: as if cancelled when not done), true shows it again.
    pub fn set_active(self: &Gc<Self>, v: bool) {
        let s = self.m();
        if v == s.active { return; }
        s.active = v;
        if v {
            s.done = false;
            s.was_canceled = false;
            CURRENT.with(|c| *c.borrow_mut() = Some(self.downgrade()));
        } else if !s.done {
            s.was_canceled = true;
            CURRENT.with(|c| { if c.borrow().as_ref().and_then(|w| w.upgrade()).map(|k| Gc::ptr_eq(&k, self)).unwrap_or(false) { *c.borrow_mut() = None; } });
        }
    }
    /// `keyboard.text = v`.
    pub fn set_text(self: &Gc<Self>, v: &str) { self.m().text = v.to_string(); }
}

fn current() -> Option<Gc<TouchScreenKeyboard>> { CURRENT.with(|c| c.borrow().as_ref().and_then(|w| w.upgrade())) }

/// `TouchScreenKeyboard.hideInput` (get / set).
pub fn hide_input() -> bool { HIDE_INPUT.with(|h| h.get()) }
pub fn set_hide_input(v: bool) { HIDE_INPUT.with(|h| h.set(v)) }
/// `TouchScreenKeyboard.autorotateToPortrait / PortraitUpsideDown / LandscapeLeft / LandscapeRight`
/// (index 0..3). Kept for the scripts; the host keyboards do not rotate.
pub fn set_autorotate(i: usize, v: bool) { AUTOROTATE.with(|a| { let mut x = a.get(); if i < 4 { x[i] = v; } a.set(x) }) }
pub fn autorotate(i: usize) -> bool { AUTOROTATE.with(|a| a.get().get(i).copied().unwrap_or(false)) }

/// The open keyboard waiting for the host: (text, keyboard type, multiline, secure, placeholder).
pub fn request() -> Option<Gc<TouchScreenKeyboard>> { current().filter(|k| k.active && !k.done) }

/// The host keyboard closed: Some(text) = OK, None = cancelled.
pub fn result(text: Option<String>) {
    let Some(k) = current() else { return };
    let s = k.m();
    match text {
        Some(t) => { s.text = t; s.was_canceled = false; }
        None => s.was_canceled = true,
    }
    s.done = true;
    s.active = false;
    CURRENT.with(|c| *c.borrow_mut() = None);
}
