//! Collection: the EXIT sign button on BTB2's Options panel (original collection code, user request
//! 2026-12-16, the user's own EXIT sign art). Drawn over the panel beside its "Options" title, following the
//! panel (its title and close button) through the HUD camera; a click / tap on it runs `on_click` (the panel
//! closes and the game asks its own quit question).

use crate::engine::gc::Gc;
use crate::engine::host::{self, Cmds};
use crate::engine::input;
use crate::engine::render::{self, shader, Camera, Texture};
use crate::engine::scene::GameObject;
use glam::{Vec2, Vec3, Vec4};
use std::cell::RefCell;
use std::rc::Rc;

/// The sign's centre: this far from the title towards the close button (in x), at the title's height.
const ALONG: f32 = 0.66;
/// Sign width as a share of the title-to-close-button distance; height from the art's aspect.
const WIDTH: f32 = 0.36 / 1.037;

pub struct Track {
    pub title_go: Gc<GameObject>,
    pub close_go: Gc<GameObject>,
    pub camera: Gc<Camera>,
    /// False while something covers the panel (its language panel).
    pub visible: Rc<dyn Fn() -> bool>,
    pub on_click: Rc<dyn Fn()>,
}

struct St {
    tex: Option<(Gc<Texture>, f32)>,
    track: Option<Track>,
    hover: f32,
}

thread_local! { static ST: RefCell<St> = RefCell::new(St { tex: None, track: None, hover: 0.0 }); }

fn gone(t: &Track) -> bool { t.title_go.destroyed || t.close_go.destroyed }

fn texture() -> Option<(Gc<Texture>, f32)> {
    let bytes = std::fs::read("/data/launcher/exit_sign.png").ok()?;
    let (w, h, rgba) = crate::engine::gltf_import::decode_image(&bytes, "image/png")?;
    Some((Texture::from_rgba("exit_sign", w, h, &rgba, true, true), h as f32 / w.max(1) as f32))
}

/// The Options panel opened: show the sign on it until its objects are gone.
pub fn show(t: Track) {
    ST.with(|s| {
        let mut s = s.borrow_mut();
        if s.tex.is_none() {
            s.tex = texture();
            if s.tex.is_none() { crate::warn!("exit sign: /data/launcher/exit_sign.png missing"); }
        }
        s.track = Some(t);
    });
}

/// Screen rectangle (pixels, y down): centre and half size, or None when the panel is gone or covered.
fn rect(t: &Track, aspect: f32) -> Option<(Vec2, Vec2)> {
    let live = |g: &Gc<GameObject>| g.active_in_hierarchy();
    if !live(&t.title_go) || !live(&t.close_go) || !(t.visible)() { return None; }
    let a = t.title_go.transform.position();
    let b = t.close_go.transform.position();
    let span = b.x - a.x;
    if span.abs() < 1e-4 { return None; }
    let c = Vec3::new(a.x + span * ALONG, a.y, b.z);
    let hw = span.abs() * WIDTH * 0.5;
    let p0 = t.camera.world_to_screen_point(c);
    let p1 = t.camera.world_to_screen_point(c + Vec3::new(hw, hw * aspect, 0.0));
    let (_, sh) = render::screen_size();
    let centre = Vec2::new(p0.x, sh as f32 - p0.y);
    Some((centre, Vec2::new((p1.x - p0.x).abs(), (p1.y - p0.y).abs())))
}

pub fn tick(dt: f32) {
    let click = ST.with(|s| {
        let mut s = s.borrow_mut();
        let aspect = s.tex.as_ref().map(|t| t.1).unwrap_or(0.66);
        let Some(t) = s.track.as_ref() else { return None };
        if gone(t) { s.track = None; return None; }
        let Some((c, hs)) = rect(t, aspect) else { s.hover = 0.0; return None };
        let (_, sh) = render::screen_size();
        let m = input::cursor_screen().unwrap_or_else(input::mouse_position);
        let p = Vec2::new(m.x, sh as f32 - m.y);
        let over = (p.x - c.x).abs() <= hs.x && (p.y - c.y).abs() <= hs.y;
        let click = if over && input::get_mouse_button_down(0) { Some(t.on_click.clone()) } else { None };
        s.hover = if over { (s.hover + dt * 8.0).min(1.0) } else { (s.hover - dt * 8.0).max(0.0) };
        click
    });
    if let Some(f) = click {
        ST.with(|s| s.borrow_mut().track = None);
        f();
    }
}

pub fn draw(cmds: &mut Cmds) {
    ST.with(|s| {
        let s = s.borrow();
        let (Some((tex, aspect)), Some(t)) = (s.tex.as_ref(), s.track.as_ref()) else { return };
        if gone(t) { return; }
        let Some((c, hs)) = rect(t, *aspect) else { return };
        let k = 1.0 + 0.08 * s.hover;
        let lit = 1.0 + 0.12 * s.hover;
        let (sw, sh) = render::screen_size();
        let (sw, sh) = (sw as f32, sh as f32);
        let y = sh - c.y;
        let rows = [hs.x * k / (sw * 0.5), 0.0, 0.0, c.x / (sw * 0.5) - 1.0, 0.0, hs.y * k / (sh * 0.5), 0.0, y / (sh * 0.5) - 1.0, 0.0, 0.0, 1.0, 0.0];
        let state = host::STATE_BLEND_ALPHA | host::STATE_NO_DEPTH_TEST | host::STATE_NO_DEPTH_WRITE | host::STATE_CULL_NONE;
        let id = tex.clone().m().gpu_id();
        cmds.draw(crate::engine::graphics::screen_quad(), shader::UNLIT_COLOR, state, &rows, &[Vec4::new(lit, lit, lit, 1.0).to_array()], &[id]);
    });
}
