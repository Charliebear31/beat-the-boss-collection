//! FPS counter for the collection (user request 2026-12-16: "by pressing F it'll show the fps in the games").
//! F toggles it in the launcher and in every game; the choice is kept in /save/collection.txt (`show_fps`), so
//! it stays on across game switches. Frames are counted from the host's real frame times (jg_tick dt), shown
//! twice a second in the top-left corner with the digit art from tools/make-launcher-art.ps1.

use crate::engine::gc::Gc;
use crate::engine::host::{self, Cmds};
use crate::engine::render::{shader, Texture};
use glam::Vec4;
use std::cell::RefCell;

struct St {
    on: bool,
    frames: u32,
    acc: f32,
    shown: u32,
    /// Digits 0-9, the "FPS" label and a white pixel (None when the art is missing).
    art: Option<(Vec<(Gc<Texture>, f32, f32)>, (Gc<Texture>, f32, f32), Gc<Texture>)>,
}

thread_local! { static ST: RefCell<Option<St>> = const { RefCell::new(None) }; }

fn load(name: &str) -> Option<(Gc<Texture>, f32, f32)> {
    let bytes = std::fs::read(format!("/data/launcher/{name}.png")).ok()?;
    let (w, h, rgba) = crate::engine::gltf_import::decode_image(&bytes, "image/png")?;
    Some((Texture::from_rgba(name, w, h, &rgba, false, true), w as f32, h as f32))
}

fn with<R>(f: impl FnOnce(&mut St) -> R) -> R {
    ST.with(|s| {
        let mut b = s.borrow_mut();
        let st = b.get_or_insert_with(|| St { on: super::events::setting("show_fps").as_deref() == Some("on"), frames: 0, acc: 0.0, shown: 0, art: None });
        f(st)
    })
}

pub fn is_on() -> bool { with(|s| s.on) }

/// Shows / hides the counter and stores the choice (F key, launcher settings).
pub fn set_on(on: bool) {
    with(|s| s.on = on);
    super::events::set_setting("show_fps", if on { "on" } else { "off" });
    crate::info!("fps counter {}", if on { "on" } else { "off" });
}

/// Once per frame (collection::tick) with the real frame time.
pub fn tick(dt: f32) {
    if crate::engine::input::get_key_down_named("f") { set_on(!is_on()); }
    with(|s| {
        s.frames += 1;
        s.acc += dt.max(0.0);
        if s.acc >= 0.5 {
            s.shown = (s.frames as f32 / s.acc).round() as u32;
            s.frames = 0;
            s.acc = 0.0;
        }
    });
}

fn quad(cmds: &mut Cmds, tex: &Gc<Texture>, x: f32, y: f32, w: f32, h: f32, tint: Vec4) {
    let (sw, sh) = crate::engine::render::screen_size();
    let (sw, sh) = (sw as f32, sh as f32);
    let (cx, cy) = (x + w * 0.5, sh - (y + h * 0.5));
    let rows = [w / sw, 0.0, 0.0, cx / (sw * 0.5) - 1.0, 0.0, h / sh, 0.0, cy / (sh * 0.5) - 1.0, 0.0, 0.0, 1.0, 0.0];
    let state = host::STATE_BLEND_ALPHA | host::STATE_NO_DEPTH_TEST | host::STATE_NO_DEPTH_WRITE | host::STATE_CULL_NONE;
    let id = tex.clone().m().gpu_id();
    cmds.draw(crate::engine::graphics::screen_quad(), shader::UNLIT_COLOR, state, &rows, &[tint.to_array()], &[id]);
}

/// Draws the counter (screen pixels, top-left), on top of everything.
pub fn draw(cmds: &mut Cmds) {
    with(|s| {
        if !s.on { return; }
        if s.art.is_none() {
            let digits: Option<Vec<_>> = (0..10).map(|d| load(&format!("fps_{d}"))).collect();
            if let (Some(d), Some(l)) = (digits, load("fps_label")) {
                s.art = Some((d, l, Texture::from_rgba("fps white", 1, 1, &[255; 4], false, true)));
            } else {
                crate::warn!("fps counter: art missing in data/launcher");
                s.on = false;
                return;
            }
        }
        let Some((digits, label, white)) = &s.art else { return };
        let text = s.shown.to_string();
        // The digit art is drawn at 2x (make-launcher-art.ps1 $HiRes): 0.45 = 0.9 of its 1x size.
        let sc = 0.45;
        // The label art has a wide outline/shadow margin: digits advance by 70% of their image width.
        const ADV: f32 = 0.7;
        let w: f32 = text.bytes().map(|c| digits[(c - b'0') as usize].1 * sc * ADV).sum::<f32>() + label.1 * sc + 4.0;
        let h = label.2.max(digits[0].2) * sc;
        quad(cmds, white, 8.0, 8.0, w + 16.0, h + 8.0, Vec4::new(0.0, 0.0, 0.0, 0.55));
        let mut x = 16.0;
        for c in text.bytes() {
            let (t, dw, dh) = &digits[(c - b'0') as usize];
            quad(cmds, t, x, 12.0 + (h - dh * sc), dw * sc, dh * sc, Vec4::ONE);
            x += dw * sc * ADV;
        }
        quad(cmds, &label.0, x + 4.0, 12.0 + (h - label.2 * sc), label.1 * sc, label.2 * sc, Vec4::ONE);
    });
}
