//! The collection's animated game-select screen (original code, user requests 2026-12-16): the four games'
//! own title logos in a list on the left, and the hovered game's background (the user's ad art) filling the
//! screen behind it, cross-fading as the focus moves. BTB3 and BTB4 are marked COMING SOON. An EVENTS button
//! opens a panel with each game's special-event switches (events.rs). Picking a playable game plays BTB2's
//! "complete" sound (LevelUpPanel's soundGetItem), its logo flies to the middle, fade out, then the host is
//! asked for the game. Mouse / touch: hover + click or tap. Controller: d-pad / left stick, A to pick or
//! switch, B or Escape closes the panel / quits. Art: tools/make-launcher-art.ps1 (+ make-covers.ps1).
//!
//! Drawn straight to the screen (collection::draw_screen) in a 1280x720 canvas, y down.

use super::events::{self, Mode, EVENTS};
use super::options;
use crate::engine::audio::{AudioClip, AudioSource};
use crate::engine::gc::Gc;
use crate::engine::host::{self, Cmds};
use crate::engine::input;
use crate::engine::render::{self, shader, Texture};
use crate::engine::scene::{self, GameObject};
use glam::{Vec2, Vec4};
use std::cell::RefCell;
use std::collections::HashMap;

const W: f32 = 1280.0;
const H: f32 = 720.0;
// BTB3 startable (user 2026-12-18); its port is still in progress.
const PLAYABLE: [bool; 4] = [true, true, true, false];
const PICK_TIME: f32 = 0.9;
// The game list (left side): each game's logo centred at LIST_X, LOGO_H tall (at most LOGO_W wide).
const LIST_X: f32 = 340.0;
const LIST_Y: [f32; 4] = [158.0, 290.0, 422.0, 554.0];
const LOGO_H: f32 = 104.0;
const LOGO_W: f32 = 560.0;
// The pop-up panels (canvas), BTB2 Objectives panel style (user request 2026-12-16): centre, size, the events
// panel's game rows, and the close gear (top right corner, like objectiveCloseButton).
const PANEL: Vec2 = Vec2::new(640.0, 380.0);
const PANEL_SIZE: Vec2 = Vec2::new(820.0, 560.0);
const ROW_Y: [f32; 4] = [262.0, 386.0, 486.0, 552.0];
const CLOSE: Vec2 = Vec2::new(1036.0, 122.0);
#[derive(Clone)]
struct Img { t: Gc<Texture>, w: f32, h: f32 }

/// `Event(k)` = switch k of the open switch panel (events, overrides or cheats); `Open(r)` = settings row r
/// (5..) that opens a panel (ROW_PAN).
#[derive(Clone, Copy, PartialEq, Debug)]
enum Item { Card(usize), Events, Event(usize), Close, Gear, Heart, Setting(usize), Open(usize), Scroll }

/// Which pop-up panel is (or was last) open.
#[derive(Clone, Copy, PartialEq, Debug)]
enum Pan { Events, Settings, Overrides, Cheats, Controls, Credits }

const GEAR: Vec2 = Vec2::new(1218.0, 660.0);
/// BTB2's heart button (HUDCollection hudHeartButton; user request 2026-12-17), bottom middle: opens CREDITS
/// with BTB2's revive sound (soundRevive1, BossScript.PlayReviveAction).
const HEART: Vec2 = Vec2::new(1126.0, 660.0);
/// The settings panel's rows (user request 2026-12-17: a scrolling list): the four settings
/// (collection::settings::KEYS), SPECIAL EVENTS, GAME OVERRIDES, CHEATS, CONTROLS. Five show at once.
/// CREDITS moved to the heart button.
const ROW_NAMES: [&str; 8] = ["fps", "counter", "full", "vol", "events", "overrides", "cheats", "controls"];
const ROW_PAN: [Pan; 3] = [Pan::Overrides, Pan::Cheats, Pan::Controls];
const ROW0: f32 = 244.0;
const ROW_STEP: f32 = 86.0;
const ROWS_SHOWN: usize = 5;
const MAX_SCROLL: f32 = (ROW_NAMES.len() - ROWS_SHOWN) as f32 * ROW_STEP;
/// The scroll bar right of the rows: x, top, bottom (canvas).
const BAR_X: f32 = 1012.0;
const BAR_TOP: f32 = 210.0;
const BAR_BOT: f32 = 622.0;
fn row_item(r: usize) -> Item { match r { 0..=3 => Item::Setting(r), 4 => Item::Events, _ => Item::Open(r) } }
fn item_row(it: Item) -> Option<usize> { match it { Item::Setting(k) => Some(k), Item::Events => Some(4), Item::Open(r) => Some(r), _ => None } }
/// Settings row `r`'s centre, scrolled.
fn row_pos(s: &St, r: usize) -> Vec2 { Vec2::new(640.0, ROW0 + r as f32 * ROW_STEP - s.scroll) }
/// A row fades out as it scrolls past the list's top / bottom.
fn row_alpha(y: f32) -> f32 {
    let over = (ROW0 - y).max(y - (ROW0 + (ROWS_SHOWN - 1) as f32 * ROW_STEP)).max(0.0);
    (1.0 - over / (ROW_STEP * 0.5)).clamp(0.0, 1.0)
}
/// The scroll bar's thumb: centre y and length.
fn thumb(s: &St) -> (f32, f32) {
    let len = (BAR_BOT - BAR_TOP) * ROWS_SHOWN as f32 / ROW_NAMES.len() as f32;
    (BAR_TOP + len * 0.5 + (BAR_BOT - BAR_TOP - len) * s.scroll / MAX_SCROLL, len)
}
/// Scrolls so row `r` is fully shown.
fn show_row(s: &mut St, r: usize) {
    let y = r as f32 * ROW_STEP;
    s.scroll_to = s.scroll_to.clamp(y - (ROWS_SHOWN - 1) as f32 * ROW_STEP, y).clamp(0.0, MAX_SCROLL);
}

/// The switches of a switch panel (Overrides / Cheats: collection::options).
fn opts(p: Pan) -> &'static [options::Opt] { match p { Pan::Overrides => &options::OVERRIDES, Pan::Cheats => &options::CHEATS, _ => &[] } }
fn chip_count(p: Pan) -> usize { match p { Pan::Events => EVENTS.len(), _ => opts(p).len() } }
/// Index of switch `k` of panel `p` in St::optv.
fn opt_index(p: Pan, k: usize) -> usize { if p == Pan::Cheats { options::OVERRIDES.len() + k } else { k } }
/// Switch `k` of panel `p`: two per game row (left / right).
fn chip_pos(p: Pan, k: usize) -> Vec2 {
    if p == Pan::Events { return event_pos(k); }
    let o = opts(p);
    let g = o[k].game;
    let slot = o[..k].iter().filter(|x| x.game == g).count();
    Vec2::new(if slot == 0 { 565.0 } else { 835.0 }, ROW_Y[g as usize - 1] + 22.0)
}
/// Panels with only text and the close gear.
fn is_text_panel(p: Pan) -> bool { matches!(p, Pan::Credits | Pan::Controls) }

fn is_switch_panel(p: Pan) -> bool { matches!(p, Pan::Events | Pan::Overrides | Pan::Cheats) }

struct St {
    img: HashMap<String, Img>,
    t: f32,
    focus: Option<Item>,
    last_mouse: Vec2,
    /// Per game: hover grow (1 = rest), shake (coming soon), slide-out of the focused logo.
    hover_s: [f32; 4],
    shake: [f32; 4],
    slide: [f32; 4],
    bump: [f32; 4],
    modes: [Mode; 4],
    picked: Option<(usize, f32)>,
    clip: Option<Gc<AudioClip>>,
    revive: Option<Gc<AudioClip>>,
    stick_x: f32,
    stick_y: f32,
    /// Events panel: open, and its 0..1 open animation.
    panel: bool,
    panel_k: f32,
    which: Pan,
    /// Settings rows' bump animation; the gear's spin angle.
    sbump: [f32; 4],
    gear_rot: f32,
    /// Game info panel (right side): slide-in 0..1, the game shown, the one before, the content fade, the
    /// screenshot clock.
    info_k: f32,
    info_g: usize,
    info_prev: usize,
    info_fade: f32,
    shot_t: f32,
    /// Background: the game shown (last focused), the one fading out, and the 0..1 cross-fade.
    bg: usize,
    bg_prev: usize,
    bg_k: f32,
    /// BTB1 / BTB3 backgrounds (user requests 2026-12-17): the game's trailer plays first when it is hovered,
    /// then its ad and pictures cross-fade (GAME_PICS). Loaded on the first hover. `tr_t[g]` = seconds since
    /// that hover (-1 = not started: the ad alone); `tr_on` = the game whose trailer (and sound) is running.
    trailers: [Option<Trailer>; 4],
    trailer_failed: [bool; 4],
    tr_t: [f32; 4],
    tr_on: Option<usize>,
    /// Each trailer's fade (0..1): its sound volume while it fades in on hover and out when left.
    tr_vol: [f32; 4],
    /// Settings list scroll (canvas px, eased toward scroll_to); the scroll bar is being dragged.
    scroll: f32,
    scroll_to: f32,
    drag: bool,
    /// Overrides then cheats switches (collection::options), on / off.
    optv: Vec<bool>,
}

/// Each game's trailer (data/launcher/<name>.mjpg + .mp3), if it has one.
const TRAILERS: [Option<&str>; 4] = [Some("trailer1"), Some("trailer2"), Some("trailer3"), Some("trailer4")];
/// The pictures after a game's trailer: its ad first, then the user's pictures.
const GAME_PICS: [&[&str]; 4] = [&["art1", "art1_pic1", "art1_pic2", "art1_pic3"],
    &["art2", "art2_pic1", "art2_pic2", "art2_pic3", "art2_pic4", "art2_pic5"],
    &["art3", "art3_pic1", "art3_pic2", "art3_pic3", "art3_pic4"],
    &["art4", "art4_pic1", "art4_pic2", "art4_pic3", "art4_pic4", "art4_pic5", "art4_pic6", "art4_pic7"]];

/// <name>.mjpg: the trailer as 854x480 JPEGs back to back at TRAILER_FPS (ffmpeg -f mjpeg, see NOTES.md);
/// <name>.mp3: its sound. Frames are decoded one at a time as the clock reaches them.
struct Trailer {
    data: Vec<u8>,
    frames: Vec<(usize, usize)>,
    cur: Option<usize>,
    tex: Option<Img>,
    src: Option<Gc<AudioSource>>,
}
const TRAILER_FPS: f32 = 24.0;
/// The slideshow after the trailer: each picture holds PIC_HOLD s, then cross-fades over PIC_FADE s.
const PIC_HOLD: f32 = 4.0;
const PIC_FADE: f32 = 1.0;

impl Trailer {
    fn load(name: &str) -> Option<Trailer> {
        let data = match std::fs::read(format!("/data/launcher/{name}.mjpg")) { Ok(d) => d, Err(e) => { crate::warn!("launcher: {name}.mjpg: {e}"); return None; } };
        // Each JPEG starts with SOI FF D8 FF; FF in the coded data is always followed by 00 or a marker, so an
        // SOI can only be a frame start.
        let starts: Vec<usize> = (0..data.len().saturating_sub(2)).filter(|&i| data[i] == 0xFF && data[i + 1] == 0xD8 && data[i + 2] == 0xFF).collect();
        let frames: Vec<(usize, usize)> = starts.iter().enumerate().map(|(k, &a)| (a, starts.get(k + 1).copied().unwrap_or(data.len()))).collect();
        if frames.is_empty() { crate::warn!("launcher: {name}.mjpg has no frames"); return None; }
        let src = match AudioClip::load(&format!("/data/launcher/{name}.mp3")) {
            Ok(c) => {
                let go = GameObject::new("Launcher trailer");
                let mut a = AudioSource::new();
                a.play_on_awake = false;
                a.set_spatial_blend(0.0);
                a.volume = 1.0;
                let a = scene::add_component(&go, a);
                a.set_clip(Some(c));
                Some(a)
            }
            Err(e) => { crate::warn!("launcher: {name}.mp3: {e}"); None }
        };
        crate::info!("launcher: {name} {} frames ({:.1} s)", frames.len(), frames.len() as f32 / TRAILER_FPS);
        Some(Trailer { data, frames, cur: None, tex: None, src })
    }
    fn duration(&self) -> f32 { self.frames.len() as f32 / TRAILER_FPS }
    /// Shows the frame for time `t` (decodes it if it is a new one).
    fn seek(&mut self, t: f32) {
        let k = ((t * TRAILER_FPS) as usize).min(self.frames.len() - 1);
        if self.cur == Some(k) { return; }
        self.cur = Some(k);
        let (a, b) = self.frames[k];
        if let Some((w, h, rgba)) = crate::engine::gltf_import::decode_image(&self.data[a..b], "image/jpeg") {
            self.tex = Some(Img { t: Texture::from_rgba("trailer", w, h, &rgba, false, true), w: W, h: H });
        }
    }
}

thread_local! { static ST: RefCell<Option<St>> = const { RefCell::new(None) }; }

/// Event switch `k` in the panel: BTB1's row (k 0, 1) or BTB2's (k 2, 3), two side by side.
fn event_pos(k: usize) -> Vec2 { Vec2::new(if k % 2 == 0 { 565.0 } else { 835.0 }, ROW_Y[EVENTS[k].1 as usize - 1] + 22.0) }

/// Draw size of game `i`'s logo at scale 1.
fn logo_size(s: &St, i: usize) -> Vec2 {
    match s.img.get(&format!("logo{}", i + 1)) {
        Some(l) => { let k = (LOGO_H / l.h).min(LOGO_W / l.w); Vec2::new(l.w * k, l.h * k) }
        None => Vec2::new(LOGO_W, LOGO_H),
    }
}

fn load(name: &str) -> Option<Img> {
    let path = format!("/data/launcher/{name}.png");
    let bytes = match std::fs::read(&path) { Ok(b) => b, Err(e) => { crate::warn!("launcher: {path}: {e}"); return None; } };
    let (w, h, rgba) = crate::engine::gltf_import::decode_image(&bytes, "image/png")?;
    // Labels and panels from make-launcher-art.ps1 are drawn at 2x for sharpness: their size in canvas units
    // is half their pixels. Copied art (icons, logos, backgrounds, the BTB2 gear) is used at drawn sizes.
    // Screenshots (shotN_K, 832x468) count as 2x too; shot_frame is a 2x panel.
    let copied = ["icon", "logo", "art", "shade", "gear", "heart", "splash"].iter().any(|p| name.starts_with(p));
    let k = if copied { 1.0 } else { 0.5 };
    Some(Img { t: Texture::from_rgba(name, w, h, &rgba, true, true), w: w as f32 * k, h: h as f32 * k })
}

/// Boot mode "launcher": loads the art (collection::draw_screen draws it).
pub fn boot() {
    crate::info!("collection launcher");
    let mut img = HashMap::new();
    let mut names: Vec<String> = ["subtitle", "ribbon", "pill", "soon", "hint", "hint2", "hint3", "events_title", "settings_title", "evbtn", "close", "panel", "button", "shade", "gear", "heart", "pill_wide"]
        .iter().map(|s| s.to_string()).collect();
    for v in super::settings::FPS { names.push(format!("setv_fps_{v}")); }
    for v in super::settings::VOL { names.push(format!("setv_vol_{v}")); }
    for v in ["on", "off"] { names.push(format!("setv_counter_{v}")); names.push(format!("setv_full_{v}")); }
    // BTB2 Objectives-style panels (tools/make-launcher-art.ps1).
    for n in ["set_panel", "set_row", "set_row_big", "set_row_small", "set_chip", "set_close", "set_icon_settings", "set_icon_events",
              "set_title_settings", "set_title_events", "setv_events", "set_soon", "set_ev_hint"] { names.push(n.into()); }
    for k in ROW_NAMES { names.push(format!("set_t_{k}")); names.push(format!("set_d_{k}")); }
    for k in ["overrides", "cheats", "controls", "credits"] { names.push(format!("set_title_{k}")); }
    for n in ["set_opt_hint", "credits_1", "credits_2", "credits_3", "credits_4", "credits_5", "controls_pc", "controls_pad"] { names.push(n.into()); }
    for o in options::OVERRIDES.iter().chain(options::CHEATS.iter()) { for m in ["on", "off"] { names.push(format!("opt_{}_{m}", o.key)); } }
    for i in 1..=4 { names.push(format!("set_g{i}")); }
    for (key, _, _) in EVENTS { for m in ["auto", "on", "off"] { names.push(format!("evs_{key}_{m}")); } }
    for i in 1..=4 { for n in ["icon", "name", "logo", "art"] { names.push(format!("{n}{i}")); } }
    for i in 1..=2 { names.push(format!("splash{i}")); }
    for p in GAME_PICS { for n in &p[1..] { names.push(n.to_string()); } }
    names.push("info_panel".into());
    names.push("shot_frame".into());
    for i in 1..=4 {
        names.push(format!("info{i}"));
        names.push(format!("desc{i}"));
        names.push(format!("iconapk{i}"));
        for k in 1..=3 { names.push(format!("shot{i}_{k}")); }
        for k in 1..=MAX_FACTS { names.push(format!("fact{i}_{k}")); }
    }
    names.push("fact_hdr".into());
    for (key, _, _) in EVENTS { for m in ["auto", "on", "off"] { names.push(format!("ev_{key}_{m}")); } }
    // Screenshots are optional (shotN_3 only for some games): load them quietly.
    for n in names {
        if n.starts_with("shot") && !n.starts_with("shot_") && std::fs::metadata(format!("/data/launcher/{n}.png")).is_err() { continue; }
        // Each game has up to MAX_FACTS fact cards; the ones it doesn't have are not an error.
        if n.starts_with("fact") && n != "fact_hdr" && std::fs::metadata(format!("/data/launcher/{n}.png")).is_err() { continue; }
        if let Some(i) = load(&n) { img.insert(n, i); }
    }
    img.insert("white".into(), Img { t: Texture::from_rgba("white", 1, 1, &[255; 4], false, true), w: 1.0, h: 1.0 });
    let clip = match AudioClip::load("/data/launcher/select.mp3") { Ok(c) => Some(c), Err(e) => { crate::warn!("launcher: {e}"); None } };
    let revive = match AudioClip::load("/data/launcher/revive.mp3") { Ok(c) => Some(c), Err(e) => { crate::warn!("launcher: {e}"); None } };
    let modes = [0, 1, 2, 3].map(|k| events::mode(EVENTS[k].0));
    ST.with(|s| *s.borrow_mut() = Some(St {
        img, t: 0.0, focus: None, last_mouse: Vec2::splat(-1.0), hover_s: [1.0; 4], shake: [0.0; 4], slide: [0.0; 4],
        bump: [0.0; 4], modes, picked: None, clip, revive, stick_x: 0.0, stick_y: 0.0, panel: false, panel_k: 0.0,
        bg: 0, bg_prev: 0, bg_k: 1.0, which: Pan::Events, sbump: [0.0; 4], gear_rot: 0.0,
        info_k: 0.0, info_g: 0, info_prev: 0, info_fade: 1.0, shot_t: 0.0,
        trailers: [None, None, None, None], trailer_failed: [false; 4], tr_t: [-1.0; 4], tr_on: None, tr_vol: [0.0; 4],
        scroll: 0.0, scroll_to: 0.0, drag: false,
        optv: options::OVERRIDES.iter().chain(options::CHEATS.iter()).map(|o| options::on(o.key)).collect(),
    }));
}

// ---------------------------------------------------------------- update

/// The canvas point under the mouse / finger (None off the picture).
fn pointer() -> Option<Vec2> {
    let (sw, sh) = render::screen_size();
    if sw == 0 || sh == 0 { return None; }
    // The PC cursor (follows the mouse with no button held, so hovering works); Input.mousePosition only
    // moves with the touch / held button. Wii U and scripted runs have no cursor: the touch it is.
    let m = input::cursor_screen().unwrap_or_else(input::mouse_position);
    let p = Vec2::new(m.x * W / sw as f32, (sh as f32 - m.y) * H / sh as f32);
    (p.x >= 0.0 && p.y >= 0.0 && p.x <= W && p.y <= H).then_some(p)
}

fn inside(p: Vec2, c: Vec2, half: Vec2) -> bool { (p.x - c.x).abs() < half.x && (p.y - c.y).abs() < half.y }

fn hit(s: &St, p: Vec2) -> Option<Item> {
    if s.panel && s.which == Pan::Settings {
        if (p - CLOSE).length() < 42.0 { return Some(Item::Close); }
        if inside(p, Vec2::new(BAR_X, (BAR_TOP + BAR_BOT) * 0.5), Vec2::new(22.0, (BAR_BOT - BAR_TOP) * 0.5)) { return Some(Item::Scroll); }
        for r in 0..ROW_NAMES.len() {
            let c = row_pos(s, r);
            if row_alpha(c.y) > 0.6 && inside(p, c, Vec2::new(350.0, 38.0)) { return Some(row_item(r)); }
        }
        return None;
    }
    if s.panel && is_text_panel(s.which) {
        if (p - CLOSE).length() < 42.0 { return Some(Item::Close); }
        return None;
    }
    if s.panel {
        for k in 0..chip_count(s.which) { if inside(p, chip_pos(s.which, k), Vec2::new(131.0, 23.0)) { return Some(Item::Event(k)); } }
        if (p - CLOSE).length() < 42.0 { return Some(Item::Close); }
        return None;
    }
    // The whole row is the target: the logo's width (plus a margin) and half the row spacing.
    for i in 0..4 {
        let sz = logo_size(s, i);
        if inside(p, Vec2::new(LIST_X, LIST_Y[i]), Vec2::new(sz.x * 0.5 + 30.0, 64.0)) { return Some(Item::Card(i)); }
    }
    if (p - GEAR).length() < 44.0 { return Some(Item::Gear); }
    if (p - HEART).length() < 44.0 { return Some(Item::Heart); }
    None
}

/// Controller move from `from` in direction (dx, dy).
fn nav(panel: bool, which: Pan, from: Option<Item>, dx: i32, dy: i32) -> Item {
    if panel && which == Pan::Settings {
        let last = ROW_NAMES.len() - 1;
        return match from.and_then(item_row) {
            // The close gear sits above the rows (top right corner).
            Some(r) => if dy > 0 { row_item((r + 1).min(last)) } else if dy < 0 { if r == 0 { Item::Close } else { row_item(r - 1) } } else { row_item(r) },
            None if from == Some(Item::Close) => if dy > 0 { row_item(0) } else { Item::Close },
            None => row_item(0),
        };
    }
    if panel && is_text_panel(which) { return Item::Close; }
    if panel {
        // Switches: the nearest one in the pressed direction (same row for left / right); up from the top
        // row is the close gear.
        let n = chip_count(which);
        return match from {
            Some(Item::Event(k)) if k < n => {
                let c = chip_pos(which, k);
                let best = (0..n).filter(|&j| j != k).filter(|&j| {
                    let d = chip_pos(which, j) - c;
                    if dx != 0 { d.y.abs() < 1.0 && d.x * dx as f32 > 0.0 } else { d.y * dy as f32 > 1.0 }
                }).min_by(|&a, &b| {
                    let (da, db) = (chip_pos(which, a) - c, chip_pos(which, b) - c);
                    (da.y.abs() * 4.0 + da.x.abs()).total_cmp(&(db.y.abs() * 4.0 + db.x.abs()))
                });
                match best { Some(j) => Item::Event(j), None if dy < 0 => Item::Close, None => Item::Event(k) }
            }
            Some(Item::Close) if dy > 0 => Item::Event(if n > 1 && chip_pos(which, 1).y == chip_pos(which, 0).y { 1 } else { 0 }),
            Some(Item::Close) => Item::Close,
            _ => Item::Event(0),
        };
    }
    // The list runs top to bottom, EVENTS under it.
    match from {
        // The gear (bottom right) is under the list's last game, and to the right of any game.
        // The heart (bottom middle) is under the last game; the gear right of the heart.
        Some(Item::Card(i)) => if dx > 0 { Item::Gear } else if dy > 0 && i == 3 { Item::Heart } else if dy > 0 { Item::Card(i + 1) } else if dy < 0 { Item::Card(i.saturating_sub(1)) } else { Item::Card(i) },
        Some(Item::Gear) => if dx < 0 { Item::Heart } else if dy < 0 { Item::Card(3) } else { Item::Gear },
        Some(Item::Heart) => if dx > 0 { Item::Gear } else if dy < 0 || dx < 0 { Item::Card(3) } else { Item::Heart },
        _ => Item::Card(0),
    }
}

fn activate(s: &mut St, it: Item) {
    match it {
        Item::Card(i) if PLAYABLE[i] => {
            if s.picked.is_some() { return; }
            s.picked = Some((i, 0.0));
            if let Some(c) = &s.clip { play(c); }
            crate::info!("launcher: Beat the Boss {} picked", i + 1);
        }
        Item::Card(i) => s.shake[i] = 0.5,
        Item::Events => { s.panel = true; s.which = Pan::Events; s.focus = None; }
        Item::Gear => { s.panel = true; s.which = Pan::Settings; s.focus = None; }
        Item::Heart => {
            s.panel = true; s.which = Pan::Credits; s.focus = None;
            if let Some(c) = &s.revive { play(c); }
        }
        Item::Close => close_panel(s),
        Item::Setting(k) => { super::settings::cycle(super::settings::KEYS[k]); s.sbump[k] = 1.0; }
        Item::Open(r) => { s.which = ROW_PAN[r - 5]; s.focus = None; }
        Item::Scroll => s.drag = true,
        Item::Event(k) if s.which != Pan::Events => {
            let Some(o) = opts(s.which).get(k) else { return };
            options::toggle(o.key);
            let i = opt_index(s.which, k);
            s.optv[i] = options::on(o.key);
            s.bump[k] = 1.0;
            crate::info!("launcher: {} = {}", o.key, if s.optv[i] { "on" } else { "off" });
        }
        Item::Event(k) => {
            s.modes[k] = s.modes[k].next();
            s.bump[k] = 1.0;
            events::set(EVENTS[k].0, s.modes[k]);
            crate::info!("launcher: {} = {}", EVENTS[k].0, s.modes[k].word());
        }
    }
}

/// Closes the open panel; the focus goes back to the button that opened it.
fn close_panel(s: &mut St) {
    if s.which == Pan::Credits {
        // CREDITS is opened by the heart: back to the main screen.
        s.panel = false;
        s.focus = Some(Item::Heart);
    } else if s.which != Pan::Settings {
        // EVENTS / OVERRIDES / CHEATS / CONTROLS were opened from the settings panel: go back to it.
        let r = match s.which { Pan::Overrides => 5, Pan::Cheats => 6, Pan::Controls => 7, _ => 4 };
        s.which = Pan::Settings;
        s.focus = Some(row_item(r));
        show_row(s, r);
    } else {
        s.panel = false;
        s.focus = Some(Item::Gear);
    }
}

/// A 2D one-shot (no AudioListener needed), on the launcher's own source.
fn play(clip: &Gc<AudioClip>) {
    thread_local! { static SRC: RefCell<Option<Gc<AudioSource>>> = const { RefCell::new(None) }; }
    let src = SRC.with(|s| {
        s.borrow_mut().get_or_insert_with(|| {
            let go = GameObject::new("Launcher sound");
            let mut a = AudioSource::new();
            a.play_on_awake = false;
            a.set_spatial_blend(0.0);
            a.volume = 1.0;
            scene::add_component(&go, a)
        }).clone()
    });
    src.play_one_shot(clip, 1.0);
}

pub fn update(dt: f32) {
    let dt = dt.min(0.1);
    ST.with(|st| {
        let mut b = st.borrow_mut();
        let Some(s) = b.as_mut() else { return };
        s.t += dt;
        for v in s.shake.iter_mut().chain(s.bump.iter_mut()).chain(s.sbump.iter_mut()) { *v = (*v - dt * 2.5).max(0.0); }
        // The gear turns slowly, faster while focused.
        s.gear_rot += dt * if s.focus == Some(Item::Gear) { 160.0 } else { 18.0 };
        s.panel_k = if s.panel { (s.panel_k + dt * 4.0).min(1.0) } else { (s.panel_k - dt * 5.0).max(0.0) };
        if let Some((i, pt)) = s.picked {
            let pt = pt + dt;
            s.picked = Some((i, pt));
            // After the pick animation the game's own splash goes up for one drawn frame, then the switch:
            // the host loads the game while that frame stays on screen (like the APK's Unity splash).
            if pt < 0.0 && pt > -1e8 { s.picked = Some((i, -1e9)); super::request_switch(i as u32 + 1); }
            else if pt >= PICK_TIME { s.picked = Some((i, -1.0)); }
        }
        let busy = s.picked.is_some() || s.t < 0.9;
        // Mouse / touch: the item under the pointer has the focus while the pointer moves; click / tap uses it.
        if let Some(p) = pointer() {
            if (p - s.last_mouse).length() > 0.5 { let h = hit(s, p); if h.is_some() || s.panel { s.focus = h; } }
            s.last_mouse = p;
            if !busy && input::get_mouse_button_down(0) {
                match hit(s, p) {
                    Some(it) => { s.focus = Some(it); activate(s, it); }
                    // A tap outside the panel closes it.
                    None if s.panel && !inside(p, PANEL, PANEL_SIZE * 0.5) => { s.panel = false; s.focus = None; }
                    None => {}
                }
            }
        }
        // Controller.
        let st_ = input::left_stick();
        let edge = |v: f32, prev: f32, sign: f32| v * sign > 0.6 && prev * sign <= 0.6;
        let (mut dx, mut dy) = (0, 0);
        if input::pressed(input::BTN_LEFT) || edge(st_.x, s.stick_x, -1.0) { dx = -1; }
        if input::pressed(input::BTN_RIGHT) || edge(st_.x, s.stick_x, 1.0) { dx = 1; }
        if input::pressed(input::BTN_UP) || edge(st_.y, s.stick_y, 1.0) { dy = -1; }
        if input::pressed(input::BTN_DOWN) || edge(st_.y, s.stick_y, -1.0) { dy = 1; }
        s.stick_x = st_.x;
        s.stick_y = st_.y;
        if (dx != 0 || dy != 0) && !busy {
            let f = nav(s.panel, s.which, s.focus, dx, dy);
            s.focus = Some(f);
            if let Some(r) = item_row(f) { show_row(s, r); }
        }
        if !busy && input::pressed(input::BTN_A) {
            let first = if !s.panel { Item::Card(0) } else { match s.which { Pan::Settings => row_item(0), Pan::Credits | Pan::Controls => Item::Close, _ => Item::Event(0) } };
            match s.focus { Some(it) => activate(s, it), None => s.focus = Some(first) }
        }
        // Settings list: mouse wheel (one row per notch), dragging the scroll bar, easing toward the target.
        if s.panel && s.which == Pan::Settings {
            let w = input::mouse_scroll_delta().y;
            if w != 0.0 { s.scroll_to = (s.scroll_to - w * ROW_STEP).clamp(0.0, MAX_SCROLL); }
            if s.drag {
                if !input::get_mouse_button(0) { s.drag = false; }
                else if let Some(p) = pointer() {
                    let (_, len) = thumb(s);
                    let k = ((p.y - BAR_TOP - len * 0.5) / (BAR_BOT - BAR_TOP - len)).clamp(0.0, 1.0);
                    s.scroll_to = k * MAX_SCROLL;
                    s.scroll = s.scroll_to;
                }
            }
        } else { s.drag = false; }
        s.scroll += (s.scroll_to - s.scroll) * (dt * 14.0).min(1.0);
        if s.picked.is_none() && (input::pressed(input::BTN_B) || input::get_key_down_named("escape")) {
            if s.panel { close_panel(s); } else { crate::engine::application::quit(); }
        }
        // Info panel: out while a game is hovered (and no settings panel is up), its content follows the game.
        let hovered = match s.focus { Some(Item::Card(i)) if !s.panel => Some(i), _ => None };
        if let Some(i) = hovered {
            if i != s.info_g { s.info_prev = if s.info_k > 0.05 { s.info_g } else { i }; s.info_g = i; s.info_fade = 0.0; s.shot_t = 0.0; }
        }
        let want_in = hovered.is_some() && s.picked.is_none();
        s.info_k = if want_in { (s.info_k + dt * 3.5).min(1.0) } else { (s.info_k - dt * 3.5).max(0.0) };
        s.info_fade = (s.info_fade + dt * 4.0).min(1.0);
        s.shot_t += dt;
        // Background follows the focused game (the picked one while leaving).
        let want = s.picked.map(|(i, _)| i).or(match s.focus { Some(Item::Card(i)) => Some(i), _ => None });
        // Cross-fade (0.5 s). Moving on mid-fade fades out whichever picture was mostly showing, so quick
        // moves down the list never jump.
        if let Some(g) = want {
            if g != s.bg {
                if s.bg_k >= 0.5 { s.bg_prev = s.bg; }
                s.bg = g;
                s.bg_k = 0.0;
            }
        }
        s.bg_k = (s.bg_k + dt * 2.0).min(1.0);
        // A game's trailer starts when it is hovered and its trailer is not already running, runs while its
        // background stays up, stops when another game's background takes over or a game is picked (the last
        // picture stays up while it fades out; the next hover starts over).
        // Switching names fades the old trailer out (picture with bg_k, sound with tr_vol) instead of cutting it.
        if let Some(g) = s.tr_on {
            if s.bg != g || s.picked.is_some() {
                s.tr_on = None;
            }
        }
        let hovered_game = match s.focus { Some(Item::Card(i)) if !s.panel && s.picked.is_none() => Some(i), _ => None };
        if let Some(g) = hovered_game {
            if s.tr_on != Some(g) && s.bg == g {
                if let Some(name) = TRAILERS[g] {
                    if s.trailers[g].is_none() && !s.trailer_failed[g] {
                        s.trailers[g] = Trailer::load(name);
                        s.trailer_failed[g] = s.trailers[g].is_none();
                    }
                    if let Some(tr) = s.trailers[g].as_mut() {
                        s.tr_on = Some(g);
                        s.tr_t[g] = 0.0;
                        tr.cur = None;
                        s.tr_vol[g] = 0.0;
                        if let Some(a) = &tr.src { a.stop(); a.m().volume = 0.0; a.play(); }
                    }
                }
            }
        }
        // The running trailer fades in and one being left fades out, both over the 0.5 s background cross-fade;
        // a fading one keeps playing so its picture does not freeze while it goes.
        for g in 0..4 {
            let on = s.tr_on == Some(g);
            if !on && s.tr_vol[g] <= 0.0 { continue; }
            s.tr_vol[g] = if on { (s.tr_vol[g] + dt * 2.0).min(1.0) } else { (s.tr_vol[g] - dt * 2.0).max(0.0) };
            let v = s.tr_vol[g];
            s.tr_t[g] += dt;
            let t = s.tr_t[g];
            if let Some(tr) = s.trailers[g].as_mut() {
                if let Some(a) = &tr.src {
                    a.m().volume = v * v * (3.0 - 2.0 * v);
                    if v <= 0.0 { a.stop(); }
                }
                let d = tr.duration();
                // The picture follows the sound's clock while it plays (no drift).
                let vt = match &tr.src { Some(a) if a.is_playing() && t < d => a.time(), _ => t };
                if vt < d { tr.seek(vt); }
            }
        }
        for i in 0..4 {
            let on = s.focus == Some(Item::Card(i)) || s.picked.map(|(p, _)| p) == Some(i);
            let want = if on { if PLAYABLE[i] { 1.14 } else { 1.05 } } else { 1.0 };
            let k = (dt * 12.0).min(1.0);
            s.hover_s[i] += (want - s.hover_s[i]) * k;
            s.slide[i] += ((if on { 1.0 } else { 0.0 }) - s.slide[i]) * k;
        }
    });
}

// ---------------------------------------------------------------- draw

fn ease_out_back(x: f32) -> f32 {
    let x = x.clamp(0.0, 1.0);
    let (c1, c3) = (1.70158, 2.70158);
    1.0 + c3 * (x - 1.0).powi(3) + c1 * (x - 1.0).powi(2)
}

/// One image centred at canvas (cx, cy), drawn w x h, rotated `deg`, multiplied by `tint`.
fn sprite(cmds: &mut Cmds, im: &Img, cx: f32, cy: f32, w: f32, h: f32, deg: f32, tint: Vec4) {
    let (sn, cs) = deg.to_radians().sin_cos();
    let (hw, hh) = (w * 0.5, h * 0.5);
    let y = H - cy;
    let rows = [cs * hw / (W * 0.5), -sn * hh / (W * 0.5), 0.0, cx / (W * 0.5) - 1.0, sn * hw / (H * 0.5), cs * hh / (H * 0.5), 0.0, y / (H * 0.5) - 1.0, 0.0, 0.0, 1.0, 0.0];
    let state = host::STATE_BLEND_ALPHA | host::STATE_NO_DEPTH_TEST | host::STATE_NO_DEPTH_WRITE | host::STATE_CULL_NONE;
    let id = im.t.clone().m().gpu_id();
    cmds.draw(crate::engine::graphics::screen_quad(), shader::UNLIT_COLOR, state, &rows, &[tint.to_array()], &[id]);
}

/// Game `g`'s background (the whole ad, fitted to the screen by make-covers.ps1) at alpha `a`.
fn draw_bg(cmds: &mut Cmds, s: &St, g: usize, a: f32) {
    if s.tr_t[g] >= 0.0 {
        if let Some(tr) = &s.trailers[g] { draw_trailer_bg(cmds, s, g, tr, a); return; }
    }
    let Some(bg) = s.img.get(&format!("art{}", g + 1)) else { return };
    sprite(cmds, bg, W / 2.0, H / 2.0, W, H, 0.0, Vec4::new(1.0, 1.0, 1.0, a));
}

/// Game `g`'s background `tr_t[g]` seconds after the hover: the trailer, then GAME_PICS[g] in a loop, each
/// cross-fading in over PIC_FADE s (the first from the trailer's last frame).
fn draw_trailer_bg(cmds: &mut Cmds, s: &St, g: usize, tr: &Trailer, a: f32) {
    let full = |cmds: &mut Cmds, im: &Img, k: f32| sprite(cmds, im, W / 2.0, H / 2.0, W, H, 0.0, Vec4::new(1.0, 1.0, 1.0, k));
    let ts = s.tr_t[g] - tr.duration();
    if ts < 0.0 {
        if let Some(f) = &tr.tex { full(cmds, f, a); }
        return;
    }
    let pics = GAME_PICS[g];
    let period = PIC_HOLD + PIC_FADE;
    let n = (ts / period) as usize;
    let local = ts - n as f32 * period;
    let pic = |k: usize| s.img.get(pics[k % pics.len()]);
    if local < PIC_FADE {
        // Under the incoming picture: the previous one (or the trailer's last frame).
        let under = if n == 0 { tr.tex.as_ref() } else { pic(n - 1) };
        if let Some(u) = under { full(cmds, u, a); }
        let k = local / PIC_FADE;
        if let Some(p) = pic(n) { full(cmds, p, a * k * k * (3.0 - 2.0 * k)); }
    } else if let Some(p) = pic(n) {
        full(cmds, p, a);
    }
}

/// Centre of the game info panel (470 x 610 canvas units).
const INFO: Vec2 = Vec2::new(1015.0, 318.0);
const SHOT_EVERY: f32 = 2.6;

/// A pop-up panel's frame in BTB2's Objectives panel style: the panel, the header icon in the frame's round slot,
/// the title, and the close gear in the top right corner (pulses while focused).
fn panel_frame(cmds: &mut Cmds, g: &dyn Fn(&str) -> Option<Img>, at: &dyn Fn(f32, f32) -> Vec2, pop: f32, a: f32, t: f32,
               icon: &str, title: &str, close_focused: bool) {
    let white = Vec4::new(1.0, 1.0, 1.0, a);
    if let Some(p) = g("set_panel") { let c = at(PANEL.x, PANEL.y); sprite(cmds, &p, c.x, c.y, p.w * pop, p.h * pop, 0.0, white); }
    if let Some(ic) = g(icon) { let c = at(294.0, 144.0); sprite(cmds, &ic, c.x, c.y, 64.0 * pop, 64.0 * pop, 6.0 * (t * 1.3).sin(), white); }
    if let Some(tt) = g(title) { let c = at(340.0 + tt.w * 0.5, 146.0); sprite(cmds, &tt, c.x, c.y, tt.w * pop, tt.h * pop, 0.0, white); }
    if let Some(cl) = g("set_close") {
        let f = pop * if close_focused { 1.12 + 0.04 * (t * 8.0).sin() } else { 1.0 };
        let c = at(CLOSE.x, CLOSE.y);
        sprite(cmds, &cl, c.x, c.y, cl.w * f, cl.h * f, 0.0, white);
    }
}

/// One settings row: the yellow plate, title and description on the left, the value on the right.
#[allow(clippy::too_many_arguments)]
fn settings_row(cmds: &mut Cmds, g: &dyn Fn(&str) -> Option<Img>, at: &dyn Fn(f32, f32) -> Vec2, p: Vec2, pop: f32, a: f32, t: f32,
                focused: bool, bump: f32, name: &str, value: &str) {
    let sc = pop * (1.0 + 0.06 * bump * (bump * 9.0).sin().abs()) * if focused { 1.03 } else { 1.0 };
    let white = Vec4::new(1.0, 1.0, 1.0, a);
    let c = at(p.x, p.y);
    if let Some(pl) = g("set_row") {
        let glow = if focused { Vec4::new(1.0, 0.95 + 0.03 * (t * 6.0).sin(), 0.78, a) } else { white };
        sprite(cmds, &pl, c.x, c.y, pl.w * sc, pl.h * sc, 0.0, glow);
    }
    // Left edge / right edge of the plate's text area (canvas, scaled about the plate centre).
    let lx = c.x - 330.0 * sc;
    let rx = c.x + 330.0 * sc;
    if let Some(ti) = g(&format!("set_t_{name}")) { sprite(cmds, &ti, lx + ti.w * sc * 0.5, c.y - 12.0 * sc, ti.w * sc, ti.h * sc, 0.0, white); }
    if let Some(de) = g(&format!("set_d_{name}")) { sprite(cmds, &de, lx + 2.0 * sc + de.w * sc * 0.5, c.y + 17.0 * sc, de.w * sc, de.h * sc, 0.0, white); }
    if let Some(v) = g(value) {
        let vs = sc * (1.0 + 0.25 * bump * (bump * 9.0).sin().abs());
        sprite(cmds, &v, rx - v.w * vs * 0.5, c.y, v.w * vs, v.h * vs, 0.0, white);
    }
}

/// Game `gi`'s info: logo, screenshots (cycling, cross-faded), maker / year / engine, description; the panel
/// centred at x `px`. `st` = seconds the screenshots have been showing.
fn draw_info(cmds: &mut Cmds, s: &St, gi: usize, px: f32, a: f32, st: f32) {
    if a <= 0.0 { return; }
    let top = INFO.y - 305.0;
    let tint = Vec4::new(1.0, 1.0, 1.0, a);
    let get = |n: String| s.img.get(&n).cloned();
    if let Some(lg) = get(format!("logo{}", gi + 1)) {
        let k = (400.0 / lg.w).min(74.0 / lg.h);
        sprite(cmds, &lg, px, top + 62.0, lg.w * k, lg.h * k, 0.0, tint);
    }
    // Screenshots, then the game's ads (GAME_PICS: the hover background art and its pictures; user request
    // 2026-12-17 "make sure all the ads for the games show up in the info tabs"). Ads keep their own shape,
    // fitted inside the frame.
    let shots: Vec<Img> = (1..=3).filter_map(|k| get(format!("shot{}_{k}", gi + 1)))
        .chain(GAME_PICS[gi].iter().filter_map(|n| get(n.to_string()))).collect();
    let fit = |im: &Img| { let k = (416.0 / im.w).min(234.0 / im.h); (im.w * k, im.h * k) };
    let sy = top + 236.0;
    if let Some(fr) = get("shot_frame".into()) { sprite(cmds, &fr, px, sy, fr.w, fr.h, 0.0, tint); }
    if !shots.is_empty() {
        let n = shots.len();
        let cur = (st / SHOT_EVERY) as usize % n;
        let f = ((st % SHOT_EVERY) / 0.45).min(1.0);
        if f < 1.0 && st >= SHOT_EVERY { let p = &shots[(cur + n - 1) % n]; let (w, h) = fit(p); sprite(cmds, p, px, sy, w, h, 0.0, Vec4::new(1.0, 1.0, 1.0, a * (1.0 - f))); }
        let (w, h) = fit(&shots[cur]);
        sprite(cmds, &shots[cur], px, sy, w, h, 0.0, Vec4::new(1.0, 1.0, 1.0, a * if st >= SHOT_EVERY { f } else { 1.0 }));
        // Page dots under the screenshot.
        if let Some(wh) = get("white".into()) {
            for k in 0..n {
                let dx = px + (k as f32 - (n as f32 - 1.0) / 2.0) * 18.0;
                let on = k == cur;
                let c = if on { Vec4::new(0.85, 0.35, 0.05, a) } else { Vec4::new(0.42, 0.2, 0.06, 0.45 * a) };
                sprite(cmds, &wh, dx, sy + 134.0, if on { 10.0 } else { 7.0 }, if on { 10.0 } else { 7.0 }, 45.0, c);
            }
        }
    }
    // Maker / year / engine / platform, with the game's original app icon (from its APK) beside them.
    let mut y = sy + 152.0;
    if let Some(tb) = get(format!("info{}", gi + 1)) {
        if let Some(ic) = get(format!("iconapk{}", gi + 1)) {
            sprite(cmds, &ic, px + 168.0, y + tb.h / 2.0, 80.0, 80.0, 0.0, tint);
        }
        sprite(cmds, &tb, px, y + tb.h / 2.0, tb.w, tb.h, 0.0, tint);
        y += tb.h + 8.0;
    }
    // Then the description and the game's crazy facts, one card at a time, cross-fading every FACT_EVERY seconds.
    let card = |k: usize| -> Vec<Img> {
        if k == 0 { get(format!("desc{}", gi + 1)).into_iter().collect() }
        else { get("fact_hdr".into()).into_iter().chain(get(format!("fact{}_{k}", gi + 1))).collect() }
    };
    let n = 1 + (1..=MAX_FACTS).take_while(|k| s.img.contains_key(&format!("fact{}_{k}", gi + 1))).count();
    let cur = (st / FACT_EVERY) as usize % n;
    let f = ((st % FACT_EVERY) / 0.45).min(1.0);
    let mut draw_card = |k: usize, al: f32| {
        let mut yy = y;
        for tb in card(k) {
            sprite(cmds, &tb, px, yy + tb.h / 2.0, tb.w, tb.h, 0.0, Vec4::new(1.0, 1.0, 1.0, al));
            yy += tb.h - 2.0;
        }
    };
    if f < 1.0 && st >= FACT_EVERY { draw_card((cur + n - 1) % n, a * (1.0 - f)); }
    draw_card(cur, a * if st >= FACT_EVERY { f } else { 1.0 });
}

const MAX_FACTS: usize = 8;
const FACT_EVERY: f32 = 6.0;

pub(super) fn draw(cmds: &mut Cmds) {
    ST.with(|st| {
        let b = st.borrow();
        let Some(s) = b.as_ref() else { return };
        let g = |n: &str| s.img.get(n).cloned();
        let t = s.t;
        let pick = s.picked.map(|(i, pt)| (i, if pt < 0.0 { PICK_TIME } else { pt }));
        let fade_others = pick.map(|(_, pt)| (pt / 0.4).min(1.0)).unwrap_or(0.0);

        // Background: the focused game's art, cross-fading from the last one.
        if s.bg_k < 1.0 { draw_bg(cmds, s, s.bg_prev, 1.0); }
        draw_bg(cmds, s, s.bg, s.bg_k * s.bg_k * (3.0 - 2.0 * s.bg_k));
        // Dark shade behind the list so the logos read on any picture.
        if let Some(sh) = g("shade") { sprite(cmds, &sh, W * 0.5, H / 2.0, W, H, 0.0, Vec4::new(1.0, 1.0, 1.0, 1.0 - fade_others)); }

        // The game list: logos slide in from the left one after another; the focused one grows, slides right
        // and wobbles; the others rest a little dimmer.
        for i in 0..4 {
            let Some(lg) = g(&format!("logo{}", i + 1)) else { continue };
            let sz = logo_size(s, i);
            let intro = ease_out_back((t - 0.2 - i as f32 * 0.1) / 0.6);
            // Hovered: slides right, bobs, wobbles and pulses.
            let hv = s.slide[i];
            let mut cx = LIST_X - (1.0 - intro) * 800.0 + 44.0 * hv;
            let mut cy = LIST_Y[i] + 3.0 * (t * 2.0 + i as f32 * 1.3).sin() - 6.0 * hv * (t * 7.0).sin().abs();
            let mut sc = s.hover_s[i] * (1.0 + 0.035 * hv * (t * 6.0).sin());
            let mut rot = hv * 4.0 * (t * 5.0).sin();
            if s.shake[i] > 0.0 { cx += 14.0 * (s.shake[i] * 60.0).sin() * s.shake[i]; }
            let mut a = 0.82 + 0.18 * s.slide[i];
            if let Some((pi, pt)) = pick {
                if pi == i {
                    let k = (pt / PICK_TIME).min(1.0);
                    sc *= 1.0 + 0.6 * ease_out_back(k * 1.4);
                    cx += (W / 2.0 - cx) * k;
                    cy += (H / 2.0 - cy) * k;
                    rot = 0.0;
                    a = 1.0;
                } else { a *= 1.0 - fade_others; cx -= 400.0 * fade_others; }
            }
            let grey = if PLAYABLE[i] { 1.0 } else { 0.7 };
            sprite(cmds, &lg, cx, cy, sz.x * sc, sz.y * sc, rot, Vec4::new(grey, grey, grey, a));
            if !PLAYABLE[i] {
                if let (Some(rb), Some(soon)) = (g("ribbon"), g("soon")) {
                    let p = 1.0 + 0.06 * (t * 4.0 + i as f32).sin();
                    let (tx, ty) = (cx + sz.x * sc * 0.32, cy + sz.y * sc * 0.42);
                    sprite(cmds, &rb, tx, ty, rb.w * 0.5 * p, rb.h * 0.5 * p, -8.0, Vec4::new(1.0, 1.0, 1.0, a));
                    sprite(cmds, &soon, tx, ty - 1.0, soon.w * 0.45 * p, soon.h * 0.45 * p, -8.0, Vec4::new(1.0, 1.0, 1.0, a));
                }
            }
        }


        // Game info panel: slides in from the right while a game is hovered.
        if s.info_k > 0.0 {
            let e = ease_out_back(s.info_k);
            let px = INFO.x + (1.0 - e) * 640.0;
            let a = s.info_k.min(1.0);
            if let Some(p) = g("info_panel") { sprite(cmds, &p, px, INFO.y, p.w, p.h, 0.0, Vec4::new(1.0, 1.0, 1.0, 0.92 * a)); }
            // Old content fades out while the new one fades in.
            if s.info_fade < 1.0 && s.info_prev != s.info_g { draw_info(cmds, s, s.info_prev, px, a * (1.0 - s.info_fade), 0.0); }
            draw_info(cmds, s, s.info_g, px, a * s.info_fade, s.shot_t);
        }

        // Settings gear, bottom right.
        if let Some(gr) = g("gear") {
            let gi = ease_out_back((t - 0.8) / 0.6);
            let f = gi * if s.focus == Some(Item::Gear) { 1.15 } else { 1.0 };
            sprite(cmds, &gr, GEAR.x, GEAR.y, 76.0 * f, 76.0 * f, s.gear_rot, Vec4::new(1.0, 1.0, 1.0, 1.0 - fade_others));
        }
        // Credits heart, just left of the gear: a slow beat, bigger while focused.
        if let Some(hr) = g("heart") {
            let gi = ease_out_back((t - 0.9) / 0.6);
            let beat = 1.0 + 0.05 * (s.t * 3.0).sin().max(0.0);
            let f = gi * beat * if s.focus == Some(Item::Heart) { 1.15 } else { 1.0 };
            sprite(cmds, &hr, HEART.x, HEART.y, 76.0 * f, 76.0 * f, 0.0, Vec4::new(1.0, 1.0, 1.0, 1.0 - fade_others));
        }

        // The settings panel: one switch per collection setting.
        if s.panel_k > 0.0 && s.which == Pan::Settings {
            let k = s.panel_k;
            if let Some(wh) = g("white") { sprite(cmds, &wh, W / 2.0, H / 2.0, W, H, 0.0, Vec4::new(0.0, 0.0, 0.0, 0.5 * k)); }
            let pop = ease_out_back(k);
            let at = |x: f32, y: f32| Vec2::new(PANEL.x + (x - PANEL.x) * pop, PANEL.y + (y - PANEL.y) * pop);
            let a = k.min(1.0);
            panel_frame(cmds, &g, &at, pop, a, t, "set_icon_settings", "set_title_settings", s.focus == Some(Item::Close));
            // One plate per row (title, description, value on the right), scrolled; rows fade at the list's ends.
            for (r, name) in ROW_NAMES.iter().enumerate() {
                let p = row_pos(s, r);
                let ra = row_alpha(p.y);
                if ra <= 0.0 { continue; }
                let focused = s.focus == Some(row_item(r));
                let bump = if r < 4 { s.sbump[r] } else { 0.0 };
                let value = if r < 4 { format!("setv{}", &super::settings::label(super::settings::KEYS[r])[3..]) } else { "setv_events".to_string() };
                settings_row(cmds, &g, &at, p, pop, a * ra, t, focused, bump, name, &value);
            }
            // The scroll bar: a dark track and a light thumb (brighter while hovered / dragged).
            if let Some(wh) = g("white") {
                let mid = (BAR_TOP + BAR_BOT) * 0.5;
                let c = at(BAR_X, mid);
                sprite(cmds, &wh, c.x, c.y, 12.0 * pop, (BAR_BOT - BAR_TOP) * pop, 0.0, Vec4::new(0.36, 0.25, 0.08, 0.45 * a));
                let (ty, len) = thumb(s);
                let hot = s.drag || s.focus == Some(Item::Scroll);
                let c = at(BAR_X, ty);
                let col = if hot { Vec4::new(1.0, 0.78, 0.25, a) } else { Vec4::new(0.95, 0.66, 0.16, a) };
                sprite(cmds, &wh, c.x, c.y, 12.0 * pop, len * pop, 0.0, col);
            }
        }

        // Credits: the lines centred on the panel.
        if s.panel_k > 0.0 && s.which == Pan::Credits {
            let k = s.panel_k;
            if let Some(wh) = g("white") { sprite(cmds, &wh, W / 2.0, H / 2.0, W, H, 0.0, Vec4::new(0.0, 0.0, 0.0, 0.5 * k)); }
            let pop = ease_out_back(k);
            let at = |x: f32, y: f32| Vec2::new(PANEL.x + (x - PANEL.x) * pop, PANEL.y + (y - PANEL.y) * pop);
            let a = k.min(1.0);
            panel_frame(cmds, &g, &at, pop, a, t, "set_icon_settings", "set_title_credits", s.focus == Some(Item::Close));
            // credits_5: the beta tester, under the porter.
            for (i, y) in [(1, 262.0), (2, 335.0), (5, 392.0), (3, 472.0), (4, 530.0)] {
                if let Some(tx) = g(&format!("credits_{i}")) {
                    let f = (700.0 / tx.w).min(1.0);
                    let c = at(PANEL.x, y);
                    sprite(cmds, &tx, c.x, c.y, tx.w * f * pop, tx.h * f * pop, 0.0, Vec4::new(1.0, 1.0, 1.0, a));
                }
            }
        }

        // Controls: the PC keys / mouse and the controller buttons, side by side.
        if s.panel_k > 0.0 && s.which == Pan::Controls {
            let k = s.panel_k;
            if let Some(wh) = g("white") { sprite(cmds, &wh, W / 2.0, H / 2.0, W, H, 0.0, Vec4::new(0.0, 0.0, 0.0, 0.5 * k)); }
            let pop = ease_out_back(k);
            let at = |x: f32, y: f32| Vec2::new(PANEL.x + (x - PANEL.x) * pop, PANEL.y + (y - PANEL.y) * pop);
            let a = k.min(1.0);
            panel_frame(cmds, &g, &at, pop, a, t, "set_icon_settings", "set_title_controls", s.focus == Some(Item::Close));
            for (n, dx) in [("controls_pc", -190.0), ("controls_pad", 190.0)] {
                if let Some(tx) = g(n) {
                    let f = (360.0 / tx.w).min(400.0 / tx.h).min(1.0);
                    let c = at(PANEL.x + dx, 225.0 + tx.h * f * 0.5);
                    sprite(cmds, &tx, c.x, c.y, tx.w * f * pop, tx.h * f * pop, 0.0, Vec4::new(1.0, 1.0, 1.0, a));
                }
            }
        }

        // The switch panels: each game with its switches (special events, game overrides or cheats).
        if s.panel_k > 0.0 && is_switch_panel(s.which) {
            let k = s.panel_k;
            if let Some(wh) = g("white") { sprite(cmds, &wh, W / 2.0, H / 2.0, W, H, 0.0, Vec4::new(0.0, 0.0, 0.0, 0.5 * k)); }
            let pop = ease_out_back(k);
            let at = |x: f32, y: f32| Vec2::new(PANEL.x + (x - PANEL.x) * pop, PANEL.y + (y - PANEL.y) * pop);
            let a = k.min(1.0);
            let title = match s.which { Pan::Overrides => "set_title_overrides", Pan::Cheats => "set_title_cheats", _ => "set_title_events" };
            panel_frame(cmds, &g, &at, pop, a, t, "set_icon_events", title, s.focus == Some(Item::Close));
            // One plate per game: its icon and name; BTB1 / BTB2 with their two event switches, BTB3 / BTB4 coming soon.
            for gi in 0..4 {
                let small = gi >= 2;
                let y = ROW_Y[gi];
                let white = Vec4::new(1.0, 1.0, 1.0, a);
                if let Some(pl) = g(if small { "set_row_small" } else { "set_row_big" }) { let c = at(PANEL.x, y); sprite(cmds, &pl, c.x, c.y, pl.w * pop, pl.h * pop, 0.0, white); }
                let tint = if PLAYABLE[gi] { white } else { Vec4::new(0.7, 0.7, 0.75, a) };
                if let Some(ic) = g(&format!("icon{}", gi + 1)) {
                    let sz = if small { 46.0 } else { 84.0 };
                    let c = at(340.0, y);
                    sprite(cmds, &ic, c.x, c.y, sz * pop, sz * pop, 0.0, tint);
                }
                if let Some(nm) = g(&format!("set_g{}", gi + 1)) {
                    let (x, yy) = if small { (380.0, y) } else { (430.0, y - 30.0) };
                    let c = at(x + nm.w * 0.5, yy);
                    sprite(cmds, &nm, c.x, c.y, nm.w * pop, nm.h * pop, 0.0, white);
                }
                if small {
                    if let Some(soon) = g("set_soon") { let c = at(960.0 - soon.w * 0.5, y); sprite(cmds, &soon, c.x, c.y, soon.w * pop, soon.h * pop, 0.0, white); }
                }
            }
            for e in 0..chip_count(s.which) {
                let cp = chip_pos(s.which, e);
                let c = at(cp.x, cp.y);
                let focused = s.focus == Some(Item::Event(e));
                let bump = s.bump.get(e).copied().unwrap_or(0.0);
                let sc = pop * (1.0 + 0.18 * bump * (bump * 9.0).sin().abs()) * if focused { 1.07 } else { 1.0 };
                if let Some(chip) = g("set_chip") {
                    let glow = if focused { Vec4::new(1.0, 0.93, 0.7, a) } else { Vec4::new(1.0, 1.0, 1.0, a) };
                    sprite(cmds, &chip, c.x, c.y, chip.w * sc, chip.h * sc, 0.0, glow);
                }
                let label = if s.which == Pan::Events { format!("evs_{}_{}", EVENTS[e].0, s.modes[e].word()) } else {
                    format!("opt_{}_{}", opts(s.which)[e].key, if s.optv[opt_index(s.which, e)] { "on" } else { "off" })
                };
                if let Some(lb) = g(&label) {
                    let fit = (236.0 / lb.w).min(1.0);
                    sprite(cmds, &lb, c.x, c.y, lb.w * fit * sc, lb.h * fit * sc, 0.0, Vec4::new(1.0, 1.0, 1.0, a));
                }
            }
            let hint = if s.which == Pan::Events { "set_ev_hint" } else { "set_opt_hint" };
            if let Some(h2) = g(hint) { let c = at(PANEL.x, 606.0); sprite(cmds, &h2, c.x, c.y, h2.w * pop, h2.h * pop, 0.0, Vec4::new(1.0, 1.0, 1.0, a)); }
        }

        // Fade in from black at the start, out to black after a pick.
        let black = if t < 0.35 { 1.0 - t / 0.35 } else { 0.0 }.max(pick.map(|(_, pt)| ((pt - 0.45) / (PICK_TIME - 0.45)).clamp(0.0, 1.0)).unwrap_or(0.0));
        if black > 0.0 { if let Some(wh) = g("white") { sprite(cmds, &wh, W / 2.0, H / 2.0, W, H, 0.0, Vec4::new(0.0, 0.0, 0.0, black)); } }

        // The picked game's splash (its loading screen), filling the screen.
        if let Some((i, pt)) = s.picked {
            if pt < 0.0 {
                if let Some(wh) = g("white") { sprite(cmds, &wh, W / 2.0, H / 2.0, W, H, 0.0, Vec4::new(0.0, 0.0, 0.0, 1.0)); }
                if let Some(sp) = g(&format!("splash{}", i + 1)) {
                    let (sw, sh) = render::screen_size();
                    let (sw, sh) = (sw.max(1) as f32, sh.max(1) as f32);
                    // PORT: filled to the whole screen (user request "make sure btb2 loading screen fits"), not
                    // Unity's centred-at-own-size splash; both splashes have plain edges, so the trim is harmless.
                    let k = (sw / sp.w).max(sh / sp.h);
                    sprite(cmds, &sp, W / 2.0, H / 2.0, sp.w * k * W / sw, sp.h * k * H / sh, 0.0, Vec4::ONE);
                }
            }
        }
    });
}
