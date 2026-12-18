//! Collection: controller play in the games (original collection code, user request 2026-12-17: "add controller
//! support for the launcher and games"). The engine's hand cursor (engine/input.rs: left stick moves it, right
//! stick moves it fast (the boss's hand, art pad_cursor*.png), A touches, B = back key, LT/RT = wheel) is drawn here, and the shortcut buttons tap the
//! game's own on-screen buttons (engine::input::queue_tap), so the game's button code runs as for a finger:
//!   X = open / close the menu, Y = the shop tab, LB / RB = previous / next category, Start = the quit question.

use crate::engine::gc::Gc;
use crate::engine::host::{self, Cmds};
use crate::engine::input;
use crate::engine::render::{self, shader, Camera, Texture};
use crate::engine::scene::{self, GameObject};
use glam::{Vec2, Vec4};
use std::cell::RefCell;

/// The game's own buttons per shortcut (PlayScene object names, work/btbN/export PlayScene.unity). The first
/// one that is active and on screen gets the tap.
struct Names { menu: &'static [&'static str], shop: &'static [&'static str], cats: &'static [&'static str] }

const BTB1: Names = Names {
    menu: &["Main Menu", "Close Menu Button"],
    shop: &["Store"],
    cats: &["CategoryOffice", "CategoryGun", "CategoryKnife", "CategoryFood", "CategoryMisc", "CategoryBoss", "CategoryCoin"],
};
const BTB2: Names = Names {
    menu: &["OpenMenuButton", "CloseMenuButton"],
    shop: &["StoreTabButton"],
    cats: &["Office", "Gun", "Knife", "Food", "Misc"],
};

struct St { game: u32, up: Option<(Gc<Texture>, f32)>, down: Option<(Gc<Texture>, f32)>, cat: usize }

thread_local! { static ST: RefCell<Option<St>> = const { RefCell::new(None) }; }

fn load(name: &str) -> Option<(Gc<Texture>, f32)> {
    let bytes = std::fs::read(format!("/data/launcher/{name}.png")).ok()?;
    let (w, h, rgba) = crate::engine::gltf_import::decode_image(&bytes, "image/png")?;
    Some((Texture::from_rgba(name, w, h, &rgba, true, true), w as f32 * 0.5))
}

/// A game booted (collection::set_in_game): cursor on.
pub fn enable(game: u32) {
    input::set_pad_cursor(true);
    ST.with(|s| *s.borrow_mut() = Some(St { game, up: load("pad_cursor"), down: load("pad_cursor_down"), cat: 0 }));
}

/// Where the object shows on the GamePad screen (854x480, y down), if it is active and on screen.
fn on_screen(go: &Gc<GameObject>) -> Option<Vec2> {
    if !go.active_in_hierarchy() { return None; }
    let bit = 1u32 << (go.layer.clamp(0, 31) as u32);
    let mut cams = Camera::all_cameras();
    cams.sort_by(|a, b| b.depth.partial_cmp(&a.depth).unwrap_or(core::cmp::Ordering::Equal));
    let cam = cams.into_iter().find(|c| c.culling_mask & bit != 0 && c.target_texture.is_none())?;
    let (w, h) = render::screen_size();
    if w == 0 || h == 0 { return None; }
    let sp = cam.world_to_screen_point(go.transform.position());
    let p = Vec2::new(sp.x * 854.0 / w as f32, (h as f32 - sp.y) * 480.0 / h as f32);
    (p.x >= 0.0 && p.x <= 854.0 && p.y >= 0.0 && p.y <= 480.0 && sp.z > 0.0).then_some(p)
}

fn tap_first(names: &[&str]) -> bool {
    for n in names {
        if let Some(p) = scene::find(n).and_then(|g| on_screen(&g)) { input::queue_tap(p); return true; }
    }
    crate::info!("pad: no visible button among {names:?}");
    false
}

pub fn tick() {
    ST.with(|s| {
        let mut b = s.borrow_mut();
        let Some(st) = b.as_mut() else { return };
        let names = match st.game { 1 => &BTB1, 2 => &BTB2, _ => return };
        if input::pressed(input::BTN_PLUS) { super::request_exit(); }
        if input::pressed(input::BTN_X) { tap_first(names.menu); }
        if input::pressed(input::BTN_Y) { tap_first(names.shop); }
        let step: i32 = if input::pressed(input::BTN_R) { 1 } else if input::pressed(input::BTN_L) { -1 } else { 0 };
        if step != 0 {
            // Next / previous category button that is showing right now.
            let shown: Vec<(usize, Vec2)> = names.cats.iter().enumerate()
                .filter_map(|(i, n)| scene::find(n).and_then(|g| on_screen(&g)).map(|p| (i, p))).collect();
            if shown.is_empty() { crate::info!("pad: no category buttons showing"); return; }
            let k = shown.iter().position(|(i, _)| *i == st.cat).map(|k| k as i32).unwrap_or(if step > 0 { -1 } else { 0 });
            let k = (k + step).rem_euclid(shown.len() as i32) as usize;
            st.cat = shown[k].0;
            input::queue_tap(shown[k].1);
        }
    });
}

pub fn draw(cmds: &mut Cmds) {
    let Some((p, down)) = input::pad_cursor() else { return };
    ST.with(|s| {
        let b = s.borrow();
        let Some(st) = b.as_ref() else { return };
        let Some((t, size)) = (if down { st.down.as_ref() } else { st.up.as_ref() }).or(st.up.as_ref()) else { return };
        let (sw, sh) = render::screen_size();
        let (sw, sh) = (sw as f32, sh as f32);
        // GamePad pixels -> screen (y up); the boss-hand art is 56 canvas units (at 720 high) with its fingertip
        // at (8, 8) from the top-left, so the tip sits on the touch point.
        let k = sh / 720.0;
        let c = Vec2::new(p.x * sw / 854.0 + (size * 0.5 - 8.0) * k, sh - p.y * sh / 480.0 - (size * 0.5 - 8.0) * k);
        let half = size * 0.5 * k;
        let rows = [half / (sw * 0.5), 0.0, 0.0, c.x / (sw * 0.5) - 1.0, 0.0, half / (sh * 0.5), 0.0, c.y / (sh * 0.5) - 1.0, 0.0, 0.0, 1.0, 0.0];
        let state = host::STATE_BLEND_ALPHA | host::STATE_NO_DEPTH_TEST | host::STATE_NO_DEPTH_WRITE | host::STATE_CULL_NONE;
        let id = t.clone().m().gpu_id();
        cmds.draw(crate::engine::graphics::screen_quad(), shader::UNLIT_COLOR, state, &rows, &[Vec4::ONE.to_array()], &[id]);
    });
}
