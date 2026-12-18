//! Collection settings (launcher gear, user request 2026-12-16): FPS limit, FPS counter, fullscreen and
//! volume, for every game. Kept in /save/collection.txt next to the event switches. The host reads the
//! FPS limit and fullscreen through jg_host_settings each frame; the volume scales the mixed output
//! (jg_audio_mix), on top of each game's own sound switch.

use super::events;

pub const FPS: [u32; 5] = [0, 30, 60, 120, 144];
pub const VOL: [u32; 5] = [100, 75, 50, 25, 0];

#[derive(Clone, Copy, PartialEq, Debug)]
pub enum Key { Fps, Counter, Full, Vol }
pub const KEYS: [Key; 4] = [Key::Fps, Key::Counter, Key::Full, Key::Vol];

#[derive(Clone, Copy)]
struct Vals { fps: u32, full: Option<bool>, vol: u32 }

// Read once per core instance (the host asks every frame; every game switch is a fresh core).
thread_local! { static CACHE: std::cell::Cell<Option<Vals>> = const { std::cell::Cell::new(None) }; }

fn vals() -> Vals {
    CACHE.with(|c| match c.get() {
        Some(v) => v,
        None => {
            let v = Vals {
                fps: events::setting("fps_limit").and_then(|v| v.parse().ok()).filter(|v| FPS.contains(v)).unwrap_or(0),
                full: events::setting("fullscreen").map(|v| v == "on"),
                vol: events::setting("volume").and_then(|v| v.parse().ok()).filter(|v| VOL.contains(v)).unwrap_or(100),
            };
            c.set(Some(v));
            v
        }
    })
}

/// FPS limit (0 = unlocked, the default).
pub fn fps() -> u32 { vals().fps }
/// Fullscreen: Some(on) once chosen, None = leave the window as the host opened it.
pub fn fullscreen() -> Option<bool> { vals().full }
/// Volume in percent (100 default).
pub fn volume() -> u32 { vals().vol }

/// The art suffix of `k`'s current value (launcher labels set_<key>_<value>).
pub fn label(k: Key) -> String {
    match k {
        Key::Fps => format!("set_fps_{}", fps()),
        Key::Counter => format!("set_counter_{}", if super::fps::is_on() { "on" } else { "off" }),
        Key::Full => format!("set_full_{}", if fullscreen().unwrap_or(false) { "on" } else { "off" }),
        Key::Vol => format!("set_vol_{}", volume()),
    }
}

fn next_of(list: &[u32], cur: u32) -> u32 { list[(list.iter().position(|v| *v == cur).unwrap_or(0) + 1) % list.len()] }

/// Steps `k` to its next value and stores it.
pub fn cycle(k: Key) {
    match k {
        Key::Fps => events::set_setting("fps_limit", &next_of(&FPS, fps()).to_string()),
        Key::Counter => super::fps::set_on(!super::fps::is_on()),
        Key::Full => events::set_setting("fullscreen", if fullscreen().unwrap_or(false) { "off" } else { "on" }),
        Key::Vol => events::set_setting("volume", &next_of(&VOL, volume()).to_string()),
    }
    CACHE.with(|c| c.set(None));
    crate::info!("settings: {}", label(k));
}

/// For the host: FPS limit in the low 16 bits; bit 16 = fullscreen on, bit 17 = fullscreen chosen.
pub fn host_word() -> u32 {
    let mut w = fps() & 0xFFFF;
    if let Some(on) = fullscreen() { w |= 1 << 17; if on { w |= 1 << 16; } }
    w
}

/// Scales mixed stereo i16 frames (one u32 each) by the volume setting.
pub fn apply_volume(out: &mut [u32]) {
    let v = volume();
    if v >= 100 { return; }
    let k = v as i32;
    for f in out.iter_mut() {
        let l = ((*f & 0xFFFF) as u16 as i16) as i32 * k / 100;
        let r = ((*f >> 16) as u16 as i16) as i32 * k / 100;
        *f = (l as i16 as u16 as u32) | ((r as i16 as u16 as u32) << 16);
    }
}
