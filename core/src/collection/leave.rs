//! Collection: in-game LEAVE button (original collection code, user request 2026-12-16): sits on BTB1's
//! widescreen side frame, bottom right (outside the game's 3:2 room, so it never covers the game), and
//! takes the player back to the launcher. Clicked / tapped with the mouse or the touch screen.

use crate::engine::gc::Gc;
use crate::engine::host::{self, Cmds};
use crate::engine::input;
use crate::engine::render::{self, shader, Texture};
use glam::{Vec2, Vec4};
use std::cell::RefCell;

/// The game area's aspect (BTB1's 960x640 room); the frame fills the rest of the width.
const GAME_ASPECT: f32 = 1.5;

struct St {
    btn: Option<(Gc<Texture>, f32, f32)>,
    text: Option<(Gc<Texture>, f32, f32)>,
    hover: f32,
    press: f32,
}

thread_local! { static ST: RefCell<Option<St>> = const { RefCell::new(None) }; }

fn load(name: &str) -> Option<(Gc<Texture>, f32, f32)> {
    let bytes = std::fs::read(format!("/data/launcher/{name}.png")).ok()?;
    let (w, h, rgba) = crate::engine::gltf_import::decode_image(&bytes, "image/png")?;
    // make-launcher-art draws labels / panels at 2x.
    Some((Texture::from_rgba(name, w, h, &rgba, true, true), w as f32 * 0.5, h as f32 * 0.5))
}

/// BTB1 boot: show the button.
pub fn enable() {
    let btn = load("leave_btn");
    if btn.is_none() { crate::warn!("leave: /data/launcher/leave_btn.png missing"); }
    ST.with(|s| *s.borrow_mut() = Some(St { btn, text: load("leave_text"), hover: 0.0, press: 0.0 }));
}

/// Button centre and scale in screen pixels (y down), or None when the window has no room for it.
fn place() -> Option<(Vec2, f32)> {
    let (sw, sh) = render::screen_size();
    if sw == 0 || sh == 0 { return None; }
    let (sw, sh) = (sw as f32, sh as f32);
    let k = sh / 720.0; // canvas units -> pixels
    let frame = (sw - sh * GAME_ASPECT) * 0.5;
    // Fit the 84-unit button into the frame (with a margin); narrow windows get a smaller one in the corner.
    let sc = (frame / (100.0 * k)).clamp(0.6, 1.0) * k;
    let cx = if frame > 20.0 { sw - frame * 0.5 } else { sw - 50.0 * sc };
    Some((Vec2::new(cx, sh - 42.0 * sc), sc))
}

fn pointer() -> Option<Vec2> {
    let (_, sh) = render::screen_size();
    let m = input::cursor_screen().unwrap_or_else(input::mouse_position);
    Some(Vec2::new(m.x, sh as f32 - m.y))
}

fn inside(p: Vec2, c: Vec2, sc: f32) -> bool { (p.x - c.x).abs() <= 46.0 * sc && (p.y - c.y).abs() <= 26.0 * sc }

pub fn tick(dt: f32) {
    let Some((c, sc)) = place() else { return };
    ST.with(|s| {
        let mut b = s.borrow_mut();
        let Some(st) = b.as_mut() else { return };
        let over = pointer().is_some_and(|p| inside(p, c, sc));
        st.hover = if over { (st.hover + dt * 8.0).min(1.0) } else { (st.hover - dt * 8.0).max(0.0) };
        st.press = (st.press - dt * 4.0).max(0.0);
        if input::get_mouse_button_down(0) && pointer().is_some_and(|p| inside(p, c, sc)) {
            st.press = 1.0;
            // The game asks first (user request: "make sure the quit message shows up").
            super::request_exit();
        }
    });
}

fn quad(cmds: &mut Cmds, t: &Gc<Texture>, c: Vec2, w: f32, h: f32, tint: Vec4) {
    let (sw, sh) = render::screen_size();
    let (sw, sh) = (sw as f32, sh as f32);
    let y = sh - c.y;
    let rows = [w * 0.5 / (sw * 0.5), 0.0, 0.0, c.x / (sw * 0.5) - 1.0, 0.0, h * 0.5 / (sh * 0.5), 0.0, y / (sh * 0.5) - 1.0, 0.0, 0.0, 1.0, 0.0];
    let state = host::STATE_BLEND_ALPHA | host::STATE_NO_DEPTH_TEST | host::STATE_NO_DEPTH_WRITE | host::STATE_CULL_NONE;
    let id = t.clone().m().gpu_id();
    cmds.draw(crate::engine::graphics::screen_quad(), shader::UNLIT_COLOR, state, &rows, &[tint.to_array()], &[id]);
}

pub fn draw(cmds: &mut Cmds) {
    let Some((c, sc)) = place() else { return };
    ST.with(|s| {
        let b = s.borrow();
        let Some(st) = b.as_ref() else { return };
        let grow = sc * (1.0 + 0.08 * st.hover - 0.06 * st.press);
        let lit = 1.0 + 0.15 * st.hover;
        if let Some((t, w, h)) = &st.btn { quad(cmds, t, c, w * grow, h * grow, Vec4::new(lit, lit, lit, 1.0)); }
        if let Some((t, w, h)) = &st.text { quad(cmds, t, c, w * grow, h * grow, Vec4::ONE); }
    });
}
