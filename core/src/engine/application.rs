//! UnityEngine.Application, PlayerPrefs and Cursor.
//!
//! Files: the core runs under WASI with the game folder as `/` (PC host: juice\run, Wii U: the SD/content
//! root the host preopens), so `persistent_data_path()` is "/save" and `data_path()` is "/data".
//! PlayerPrefs live in `/save/playerprefs.txt` (one `kind<TAB>key<TAB>value` line each, kind i/f/s; tabs,
//! newlines and backslashes escaped), read on first use and written by `PlayerPrefs::save()` and on quit
//! (Unity writes them on quit too).

use std::cell::RefCell;
use std::collections::BTreeMap;

// ---------------------------------------------------------------- Application

/// `Application.persistentDataPath`.
pub fn persistent_data_path() -> String {
    // Native probe runs only: BTB_SAVE_DIR keeps their saves away from the player's (C:\save).
    #[cfg(not(target_arch = "wasm32"))]
    if let Ok(d) = std::env::var("BTB_SAVE_DIR") { return d; }
    "/save".to_string()
}
/// `Application.dataPath`.
pub fn data_path() -> String { "/data".to_string() }
/// `Application.streamingAssetsPath`.
pub fn streaming_assets_path() -> String { "/data/StreamingAssets".to_string() }
/// `Application.temporaryCachePath`.
pub fn temporary_cache_path() -> String { format!("{}/cache", persistent_data_path()) }
/// `Application.isEditor` (never).
pub fn is_editor() -> bool { false }
/// `Application.isPlaying` (always: there is no edit mode).
pub fn is_playing() -> bool { true }
/// `Application.isMobilePlatform` / `isConsolePlatform` (PORT: the game's PC code paths are kept, so
/// this reports a desktop player).
pub fn is_mobile_platform() -> bool { false }
pub fn is_console_platform() -> bool { false }
/// `Application.platform` as RuntimePlatform (2 = WindowsPlayer: the player the game was built for).
pub fn platform() -> i32 { 2 }
/// `Application.version` / `productName` / `companyName` / `unityVersion` (from the game's build).
pub fn version() -> String { VERSION.with(|v| v.borrow().clone()) }
pub fn set_version(v: &str) { VERSION.with(|x| *x.borrow_mut() = v.to_string()) }
pub fn product_name() -> String { "Juice Galaxy".to_string() }
pub fn company_name() -> String { "Juice Galaxy".to_string() }
pub fn unity_version() -> String { "2019.4".to_string() }
/// `Application.systemLanguage` (SystemLanguage.English = 10).
pub fn system_language() -> i32 { 10 }
/// `Application.internetReachability` (0 NotReachable, 1 ReachableViaCarrierDataNetwork, 2
/// ReachableViaLocalAreaNetwork). Default 0; a game whose servers are answered locally (engine/www.rs
/// handlers, e.g. BTB1's gh_server) sets 2 at boot so its online paths run.
pub fn internet_reachability() -> i32 { REACHABILITY.with(|r| r.get()) }
/// Sets what `internet_reachability()` reports.
pub fn set_internet_reachability(v: i32) { REACHABILITY.with(|r| r.set(v)) }

thread_local! {
    static REACHABILITY: core::cell::Cell<i32> = const { core::cell::Cell::new(0) };
}

thread_local! {
    static VERSION: RefCell<String> = RefCell::new(String::new());
    static TARGET_FPS: core::cell::Cell<i32> = const { core::cell::Cell::new(-1) };
    static RUN_IN_BG: core::cell::Cell<bool> = const { core::cell::Cell::new(false) };
    static QUIT_REQUESTED: core::cell::Cell<bool> = const { core::cell::Cell::new(false) };
    static FOCUSED: core::cell::Cell<bool> = const { core::cell::Cell::new(true) };
}

/// `Application.targetFrameRate` (kept for scripts; the host paces frames to the display).
pub fn target_frame_rate() -> i32 { TARGET_FPS.with(|t| t.get()) }
pub fn set_target_frame_rate(v: i32) { TARGET_FPS.with(|t| t.set(v)) }
pub fn run_in_background() -> bool { RUN_IN_BG.with(|t| t.get()) }
pub fn set_run_in_background(v: bool) { RUN_IN_BG.with(|t| t.set(v)) }
/// `Application.isFocused`.
pub fn is_focused() -> bool { FOCUSED.with(|t| t.get()) }
pub fn set_focused(v: bool) { FOCUSED.with(|t| t.set(v)) }
/// `Application.Quit()`: recorded for the host (PORT: a Wii U app returns to the HOME menu itself;
/// the hosts do not act on it, `quit_requested` lets them).
pub fn quit() {
    crate::info!("Application.Quit()");
    QUIT_REQUESTED.with(|q| q.set(true));
}
pub fn quit_requested() -> bool { QUIT_REQUESTED.with(|q| q.get()) }
/// `Application.OpenURL` (no browser on the console: logged).
pub fn open_url(url: &str) { crate::info!("Application.OpenURL({url}) ignored (no browser)"); }

// ---------------------------------------------------------------- SystemInfo

/// The machine the core runs on: the host names it in the WASI environment variable JG_PLATFORM ("wiiu";
/// anything else / unset = the PC host).
pub fn host_is_wiiu() -> bool { std::env::var("JG_PLATFORM").map(|v| v.eq_ignore_ascii_case("wiiu")).unwrap_or(false) }

/// UnityEngine.SystemInfo.
// PORT: under WASI the core cannot ask the OS or the hardware, so the strings name the host machine kind
// (Unity reports e.g. "Windows 7 Service Pack 1 (6.1.7601) 64bit" and the board's product name).
pub struct SystemInfo;
impl SystemInfo {
    /// `SystemInfo.operatingSystem`.
    pub fn operating_system() -> String { if host_is_wiiu() { "Wii U".into() } else { "Windows".into() } }
    /// `SystemInfo.deviceModel`.
    pub fn device_model() -> String { if host_is_wiiu() { "Nintendo Wii U".into() } else { "PC".into() } }
    /// `SystemInfo.deviceName`.
    pub fn device_name() -> String { if host_is_wiiu() { "Wii U".into() } else { "PC".into() } }
    /// `SystemInfo.deviceType` as its name (DeviceType.Console / Desktop).
    pub fn device_type() -> String { if host_is_wiiu() { "Console".into() } else { "Desktop".into() } }
    /// `SystemInfo.deviceUniqueIdentifier`: stable per install. Unity hashes hardware ids into 40 hex digits;
    /// here the id is made once (SHA-1 of the first start's clock, not from UnityEngine.Random so the game's
    /// random sequence is untouched) and kept in PlayerPrefs.
    pub fn device_unique_identifier() -> String {
        const KEY: &str = "__port_deviceUniqueIdentifier";
        let v = PlayerPrefs::get_string(KEY);
        if !v.is_empty() { return v; }
        let d = std::time::SystemTime::now().duration_since(std::time::UNIX_EPOCH).unwrap_or_default();
        let seed = format!("{}:{}", d.as_secs(), d.subsec_nanos());
        let id: String = super::dotnet::sha1(seed.as_bytes()).iter().map(|b| format!("{b:02x}")).collect();
        PlayerPrefs::set_string(KEY, &id);
        id
    }
}

// ---------------------------------------------------------------- PlayerPrefs

#[derive(Clone, Debug, PartialEq)]
enum Pref {
    I(i32),
    F(f32),
    S(String),
}

thread_local! {
    static PREFS: RefCell<Option<BTreeMap<String, Pref>>> = const { RefCell::new(None) };
    static PREFS_DIRTY: core::cell::Cell<bool> = const { core::cell::Cell::new(false) };
    static PREFS_PATH: RefCell<Option<String>> = const { RefCell::new(None) };
}

fn prefs_path() -> String { PREFS_PATH.with(|p| p.borrow().clone()).unwrap_or_else(|| format!("{}/playerprefs.txt", persistent_data_path())) }

fn esc(s: &str) -> String { s.replace('\\', "\\\\").replace('\t', "\\t").replace('\n', "\\n").replace('\r', "\\r") }
fn unesc(s: &str) -> String {
    let mut o = String::with_capacity(s.len());
    let mut it = s.chars();
    while let Some(c) = it.next() {
        if c == '\\' {
            match it.next() { Some('t') => o.push('\t'), Some('n') => o.push('\n'), Some('r') => o.push('\r'), Some(x) => o.push(x), None => {} }
        } else {
            o.push(c);
        }
    }
    o
}

fn with_prefs<R>(f: impl FnOnce(&mut BTreeMap<String, Pref>) -> R) -> R {
    PREFS.with(|p| {
        let mut p = p.borrow_mut();
        if p.is_none() {
            let mut m = BTreeMap::new();
            if let Ok(txt) = std::fs::read_to_string(prefs_path()) {
                for l in txt.lines() {
                    let mut it = l.splitn(3, '\t');
                    let (Some(k), Some(key), Some(v)) = (it.next(), it.next(), it.next()) else { continue };
                    let key = unesc(key);
                    let val = match k {
                        "i" => v.parse().ok().map(Pref::I),
                        "f" => v.parse::<u32>().ok().map(|b| Pref::F(f32::from_bits(b))),
                        "s" => Some(Pref::S(unesc(v))),
                        _ => None,
                    };
                    if let Some(val) = val { m.insert(key, val); }
                }
            }
            *p = Some(m);
        }
        f(p.as_mut().unwrap())
    })
}

/// UnityEngine.PlayerPrefs.
pub struct PlayerPrefs;

impl PlayerPrefs {
    pub fn set_int(key: &str, v: i32) { with_prefs(|m| { m.insert(key.into(), Pref::I(v)); }); PREFS_DIRTY.with(|d| d.set(true)); }
    pub fn set_float(key: &str, v: f32) { with_prefs(|m| { m.insert(key.into(), Pref::F(v)); }); PREFS_DIRTY.with(|d| d.set(true)); }
    pub fn set_string(key: &str, v: &str) { with_prefs(|m| { m.insert(key.into(), Pref::S(v.into())); }); PREFS_DIRTY.with(|d| d.set(true)); }
    /// `GetInt(key, default)`: Unity returns the default when the key holds another type.
    pub fn get_int_or(key: &str, d: i32) -> i32 { with_prefs(|m| match m.get(key) { Some(Pref::I(v)) => *v, _ => d }) }
    pub fn get_float_or(key: &str, d: f32) -> f32 { with_prefs(|m| match m.get(key) { Some(Pref::F(v)) => *v, _ => d }) }
    pub fn get_string_or(key: &str, d: &str) -> String { with_prefs(|m| match m.get(key) { Some(Pref::S(v)) => v.clone(), _ => d.to_string() }) }
    pub fn get_int(key: &str) -> i32 { Self::get_int_or(key, 0) }
    pub fn get_float(key: &str) -> f32 { Self::get_float_or(key, 0.0) }
    pub fn get_string(key: &str) -> String { Self::get_string_or(key, "") }
    pub fn has_key(key: &str) -> bool { with_prefs(|m| m.contains_key(key)) }
    pub fn delete_key(key: &str) { with_prefs(|m| { m.remove(key); }); PREFS_DIRTY.with(|d| d.set(true)); }
    pub fn delete_all() { with_prefs(|m| m.clear()); PREFS_DIRTY.with(|d| d.set(true)); }
    /// `PlayerPrefs.Save()`: writes the file now.
    pub fn save() {
        let txt = with_prefs(|m| {
            let mut s = String::new();
            for (k, v) in m.iter() {
                match v {
                    Pref::I(i) => s.push_str(&format!("i\t{}\t{}\n", esc(k), i)),
                    Pref::F(f) => s.push_str(&format!("f\t{}\t{}\n", esc(k), f.to_bits())),
                    Pref::S(t) => s.push_str(&format!("s\t{}\t{}\n", esc(k), esc(t))),
                }
            }
            s
        });
        let path = prefs_path();
        if let Some(dir) = std::path::Path::new(&path).parent() { let _ = std::fs::create_dir_all(dir); }
        match std::fs::write(&path, txt) {
            Ok(()) => PREFS_DIRTY.with(|d| d.set(false)),
            Err(e) => crate::warn!("PlayerPrefs.Save: {path}: {e}"),
        }
    }
    /// Writes the file if anything changed (engine::quit).
    pub fn save_if_dirty() { if PREFS_DIRTY.with(|d| d.get()) { Self::save(); } }
    /// Tests: keep the store in memory at another file (None = the default), dropping what was loaded.
    pub fn set_file_for_tests(path: Option<&str>) {
        PREFS_PATH.with(|p| *p.borrow_mut() = path.map(str::to_string));
        PREFS.with(|p| *p.borrow_mut() = None);
        PREFS_DIRTY.with(|d| d.set(false));
    }
}

// ---------------------------------------------------------------- Cursor

// CursorLockMode: 0 None, 1 Locked, 2 Confined.
thread_local! {
    static CURSOR_LOCK: core::cell::Cell<i32> = const { core::cell::Cell::new(0) };
    static CURSOR_VISIBLE: core::cell::Cell<bool> = const { core::cell::Cell::new(true) };
}

/// UnityEngine.Cursor (no mouse on the Wii U: the values are only kept for the scripts that read them).
pub struct Cursor;
impl Cursor {
    pub fn lock_state() -> i32 { CURSOR_LOCK.with(|c| c.get()) }
    pub fn set_lock_state(v: i32) { CURSOR_LOCK.with(|c| c.set(v)) }
    pub fn locked() -> bool { Self::lock_state() == 1 }
    pub fn visible() -> bool { CURSOR_VISIBLE.with(|c| c.get()) }
    pub fn set_visible(v: bool) { CURSOR_VISIBLE.with(|c| c.set(v)) }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn player_prefs_round_trip() {
        let dir = std::env::temp_dir().join(format!("jg_prefs_{}", std::process::id()));
        let file = dir.join("playerprefs.txt");
        PlayerPrefs::set_file_for_tests(Some(file.to_str().unwrap()));
        PlayerPrefs::set_float("Sound Volume", 0.75);
        PlayerPrefs::set_int("Gamepad", 1);
        PlayerPrefs::set_string("Name\tWith\\Tab", "a\nb");
        assert!(PlayerPrefs::has_key("Gamepad"));
        assert_eq!(PlayerPrefs::get_int_or("Sound Volume", 9), 9, "wrong type -> default");
        PlayerPrefs::save();
        // Reload from the file.
        PlayerPrefs::set_file_for_tests(Some(file.to_str().unwrap()));
        assert_eq!(PlayerPrefs::get_float("Sound Volume"), 0.75);
        assert_eq!(PlayerPrefs::get_int("Gamepad"), 1);
        assert_eq!(PlayerPrefs::get_string("Name\tWith\\Tab"), "a\nb");
        PlayerPrefs::delete_all();
        assert!(!PlayerPrefs::has_key("Gamepad"));
        PlayerPrefs::set_file_for_tests(None);
        if file.starts_with(std::env::temp_dir()) { let _ = std::fs::remove_file(&file); let _ = std::fs::remove_dir(&dir); }
    }
}
