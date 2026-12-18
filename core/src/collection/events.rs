//! Special-event switches set in the collection launcher (user request 2026-12-16: "in the launcher you can
//! turn on and off the special events for the games"). Original collection code, not a port.
//!
//! Each event is AUTO (the real date decides, as the reconstructed Game Hive servers do: weekend windows,
//! one crowned boss per week), ON (running now) or OFF (never). Kept in `/save/collection.txt`, one
//! `key=auto|on|off` line each; the games' local servers (btb1/btb2 gh_server.rs) read them at each request.

/// One event's switch.
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub enum Mode { Auto, On, Off }

impl Mode {
    pub fn next(self) -> Mode { match self { Mode::Auto => Mode::On, Mode::On => Mode::Off, Mode::Off => Mode::Auto } }
    pub fn word(self) -> &'static str { match self { Mode::Auto => "auto", Mode::On => "on", Mode::Off => "off" } }
    fn parse(s: &str) -> Mode { match s.trim() { "on" => Mode::On, "off" => Mode::Off, _ => Mode::Auto } }
}

/// The switchable events: key, game (1-based) and the launcher's label.
pub const EVENTS: [(&str, u32, &str); 4] = [
    ("btb1.sale", 1, "WEEKEND SALE"),
    ("btb1.crown", 1, "CROWNED BOSS"),
    ("btb2.promo", 2, "BONUS GOODIES"),
    ("btb2.crown", 2, "CROWNED BOSS"),
];

fn path() -> String { format!("{}/collection.txt", crate::engine::application::persistent_data_path()) }

fn read_all() -> Vec<(String, String)> {
    std::fs::read_to_string(path())
        .unwrap_or_default()
        .lines()
        .filter_map(|l| l.split_once('=').map(|(k, v)| (k.trim().to_string(), v.trim().to_string())))
        .collect()
}

/// Another collection setting stored in the same file (e.g. `show_fps`).
pub fn setting(key: &str) -> Option<String> { read_all().into_iter().find(|(k, _)| k == key).map(|(_, v)| v) }

/// The switch of `key` (AUTO when never set).
pub fn mode(key: &str) -> Mode {
    read_all().iter().find(|(k, _)| k == key).map(|(_, v)| Mode::parse(v)).unwrap_or(Mode::Auto)
}

/// Stores the switch of `key`.
pub fn set(key: &str, m: Mode) { set_setting(key, m.word()) }

/// Stores any collection setting.
pub fn set_setting(key: &str, value: &str) {
    let mut all = read_all();
    match all.iter_mut().find(|(k, _)| k == key) {
        Some(e) => e.1 = value.to_string(),
        None => all.push((key.to_string(), value.to_string())),
    }
    let txt: String = all.iter().map(|(k, v)| format!("{k}={v}\n")).collect();
    let p = path();
    if let Some(dir) = p.rsplit_once('/').map(|x| x.0) { let _ = std::fs::create_dir_all(dir); }
    if let Err(e) = std::fs::write(&p, txt) { crate::warn!("collection: cannot save {p}: {e}"); }
}

/// A weekend-style event window `(begin, end)` for `now`: the real one (AUTO), one that started at today's
/// midnight and lasts `len` seconds (ON; a stable start, so a game that reacts to a new window does so once a
/// day), or one long over (OFF).
pub fn window(key: &str, now: i64, auto: (i64, i64), len: i64) -> (i64, i64) {
    match mode(key) {
        Mode::Auto => auto,
        Mode::On => { let b = now.div_euclid(86400) * 86400; (b, b + len) }
        Mode::Off => (86400, 2 * 86400),
    }
}

/// Whether a once-a-week reward is due: `auto` decides for AUTO; ON gives it every time it is asked; OFF never.
pub fn due(key: &str, auto: impl FnOnce() -> bool) -> bool {
    match mode(key) {
        Mode::Auto => auto(),
        Mode::On => true,
        Mode::Off => false,
    }
}
