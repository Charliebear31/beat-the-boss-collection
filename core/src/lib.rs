//! Beat the Boss Collection core. `engine` is the UnityEngine subset, forked from juice/core/src/engine on
//! 2026-12-10 (changes for Unity 4 behaviour live here, not in Juice). Each game is its own module tree of
//! hand ports of its decompiled C# (btb/src/btbN): `btb1` for now, `btb2`..`btb4` later.
//! Built with RUSTC_BOOTSTRAP=1 (tools/env.ps1) for the features below (see engine/gc.rs).
#![feature(arbitrary_self_types, dispatch_from_dyn, coerce_unsized, unsize)]

pub mod btb1;
pub mod btb2;
pub mod btb3;
pub mod collection;
pub mod engine;
pub mod umath;
pub mod unity;

use engine::input::RawInput;

static mut INPUT: RawInput = RawInput { buttons: 0, lx: 0.0, ly: 0.0, rx: 0.0, ry: 0.0, lt: 0.0, rt: 0.0, touch: 0, tx: 0.0, ty: 0.0 };
static mut AUDIO: Vec<u32> = Vec::new();

/// Where the host writes its input each tick.
#[no_mangle]
pub extern "C" fn jg_input_ptr() -> *mut RawInput { core::ptr::addr_of_mut!(INPUT) }

/// DEV boot text: environment variable JG_BOOT (set by the host's `-boot "<text>"`; `;` separates lines),
/// else `<root>/boot.txt`. Empty = default.
fn boot_text() -> String {
    if let Ok(s) = std::env::var("JG_BOOT") {
        if !s.trim().is_empty() { return s.replace(';', "\n"); }
    }
    std::fs::read_to_string("/boot.txt").or_else(|_| std::fs::read_to_string("boot.txt")).unwrap_or_default()
}

/// Boot: first word of the first non-comment line. `btb1 [scene]` = Beat the Boss 1 (its pack, build scene 0
/// unless a scene is named). Default (nothing) = the collection launcher.
fn boot(txt: &str, with_scripts: bool) {
    let first = txt.lines().map(str::trim).find(|l| !l.is_empty() && !l.starts_with('#')).unwrap_or("");
    let mode = first.split_whitespace().next().unwrap_or("");
    let rest = first[mode.len()..].trim();
    info!("boot mode '{}'", if mode.is_empty() { "launcher" } else { mode });
    match mode {
        "" | "launcher" => collection::boot_launcher(),
        "btb1" => {
            collection::set_in_game();
            collection::leave::enable();
            collection::options::boot(1);
            collection::pad::enable(1);
            if with_scripts { btb1::registry::register_all(); btb1::poly_registry::register_all(); }
            btb1::boot(if rest.is_empty() { None } else { Some(rest) })
        }
        "btb2" => {
            collection::set_in_game();
            collection::options::boot(2);
            collection::pad::enable(2);
            btb2::boot(if rest.is_empty() { None } else { Some(rest) }, with_scripts)
        }
        "btb3" => {
            collection::set_in_game();
            collection::options::boot(3);
            btb3::boot(if rest.is_empty() { None } else { Some(rest) }, with_scripts)
        }
        other => error!("boot: unknown mode '{other}'"),
    }
}

#[no_mangle]
pub extern "C" fn jg_start(w: u32, h: u32) -> u32 {
    engine::render::set_screen_size(w, h);
    engine::guard::install_hook();
    info!("Beat the Boss Collection core starting ({w}x{h})");
    let txt = boot_text();
    // DEV: `camlog` = a log line per camera and its draw counts (engine/render.rs).
    if txt.lines().any(|l| l.trim() == "camlog") { engine::render::set_camlog(true); }
    // Each game registers its scripts when it boots (BTB1 and BTB2 share script names).
    let with_scripts = !txt.lines().any(|l| l.trim() == "noscripts");
    if !with_scripts { info!("boot: noscripts (game scripts not registered)"); }
    collection::start();
    boot(&txt, with_scripts);
    1
}

#[no_mangle]
pub extern "C" fn jg_tick(dt: f64) -> u32 {
    let raw = unsafe { core::ptr::read(core::ptr::addr_of!(INPUT)) };
    engine::input::set_ext(unsafe { core::ptr::read(core::ptr::addr_of!(EXT_INPUT)) });
    engine::tick(dt as f32, raw);
    // 1 = go on; collection::SWITCH + n = the host runs game n next (launcher pick / a game quit back); 0 = exit.
    collection::tick(dt as f32)
}

#[no_mangle]
pub extern "C" fn jg_render() { engine::render(); }

/// The device's local time minus UTC, in seconds (before jg_start): DateTime.Now is local time in Unity.
#[no_mangle]
pub extern "C" fn jg_set_utc_offset(secs: i32) { engine::time::set_utc_offset_secs(secs as i64); }

/// The host is about to exit: Unity's OnApplicationQuit.
#[no_mangle]
pub extern "C" fn jg_quit() { engine::quit(); }

/// A buffer of `frames` stereo i16 frames (one u32 each) in wasm memory.
#[no_mangle]
pub extern "C" fn jg_audio_buffer(frames: u32) -> *mut u32 {
    unsafe {
        let a = &mut *core::ptr::addr_of_mut!(AUDIO);
        a.resize(frames as usize, 0);
        a.as_mut_ptr()
    }
}

#[no_mangle]
pub extern "C" fn jg_audio_mix(buf: *mut u32, frames: u32) {
    let out = unsafe { core::slice::from_raw_parts_mut(buf, frames as usize) };
    engine::audio::mix(out);
    collection::settings::apply_volume(out);
}

/// Collection settings the host applies (collection::settings::host_word): FPS limit in the low 16 bits
/// (0 = unlocked), bit 16 fullscreen on, bit 17 fullscreen chosen.
#[no_mangle]
pub extern "C" fn jg_host_settings() -> u32 { collection::settings::host_word() }
/// BTB2 custom boss photo: the game asks for a picture (1 camera, 2 album, 0 none); the host takes / picks
/// it, writes it to /save/collection_photo.img and answers with jg_photo_done(kind, ok).
#[no_mangle]
pub extern "C" fn jg_photo_request() -> u32 { btb2::assembly_c_sharp::gh_plugin::take_photo_request() }
#[no_mangle]
pub extern "C" fn jg_photo_done(kind: u32, ok: u32) { btb2::assembly_c_sharp::gh_plugin::GHPlugin::photo_done(kind, ok != 0) }

static mut EXT_INPUT: engine::input::ExtInput = engine::input::ExtInput { keys: [0; 16], accel: [0.0; 3], scroll: 0.0, cursor: engine::input::NO_CURSOR };

/// Where the host writes its keyboard / accelerometer / wheel each tick (engine::input::ExtInput, host
/// jg_core.h JgExtInput). Hosts that never write it leave everything released / zero.
#[no_mangle]
pub extern "C" fn jg_ext_input_ptr() -> *mut engine::input::ExtInput { core::ptr::addr_of_mut!(EXT_INPUT) }

/// The host's window / app lost (pause = 1) or regained (0) the foreground: Unity's OnApplicationPause.
#[no_mangle]
pub extern "C" fn jg_app_pause(pause: u32) { engine::messages::application_pause(pause != 0); }

/// The host's window lost (0) or got (1) the input focus: Unity's OnApplicationFocus.
#[no_mangle]
pub extern "C" fn jg_app_focus(focus: u32) { engine::messages::application_focus(focus != 0); }

// Software keyboard hooks (the host calls these every frame): a TouchScreenKeyboard.Open
// (engine/touch_keyboard.rs) or a focused TMP_InputField. -1 when nothing wants the keyboard, else the
// length of the current text (UTF-8), which is then in `jg_kbd_buffer`. Stays pending until answered: the host
// shows its keyboard once, writes the result into `jg_kbd_buffer(len)` and calls `jg_kbd_done(len, ok)`.
static mut KBD: Vec<u8> = Vec::new();
static mut KBD_HINT: Vec<u8> = Vec::new();

/// The pending request: (text, character limit, TMP_InputField.ContentType, multi-line, hint).
fn kbd_pending() -> Option<(String, i32, u32, bool, String)> {
    use engine::touch_keyboard::keyboard_type as kt;
    if let Some(k) = engine::touch_keyboard::request() {
        // TouchScreenKeyboardType -> the TMP content type the hosts understand (7 Password, 2 IntegerNumber,
        // 6 EmailAddress, 0 Standard).
        let ct = if k.secure { 7 } else {
            match k.keyboard_type { kt::NUMBER_PAD | kt::PHONE_PAD => 2, kt::EMAIL_ADDRESS => 6, _ => 0 }
        };
        return Some((k.text.clone(), 0, ct, k.multiline, k.placeholder.clone()));
    }
    engine::ui::input_field::keyboard_request().map(|r| (r.text, r.character_limit, r.content_type as u32, r.multi_line, r.hint))
}

#[no_mangle]
pub extern "C" fn jg_kbd_request() -> i32 {
    match kbd_pending() {
        Some(r) => unsafe {
            let k = &mut *core::ptr::addr_of_mut!(KBD);
            *k = r.0.into_bytes();
            k.len() as i32
        },
        None => -1,
    }
}

#[no_mangle]
pub extern "C" fn jg_kbd_buffer(len: u32) -> *mut u8 {
    unsafe {
        let k = &mut *core::ptr::addr_of_mut!(KBD);
        k.resize(len as usize, 0);
        k.as_mut_ptr()
    }
}

/// The pending request's limits: bits 0..15 characterLimit (0 = none), bits 16..23 the
/// TMP_InputField.ContentType, bit 24 multi-line; 0xFFFFFFFF when nothing is pending.
#[no_mangle]
pub extern "C" fn jg_kbd_info() -> u32 {
    match kbd_pending() {
        Some(r) => (r.1.clamp(0, 0xFFFF) as u32) | ((r.2 & 0xFF) << 16) | ((r.3 as u32) << 24),
        None => u32::MAX,
    }
}

/// The pending request's hint (placeholder text, UTF-8): its length, the bytes at `jg_kbd_hint_buffer()`.
#[no_mangle]
pub extern "C" fn jg_kbd_hint() -> i32 {
    match kbd_pending() {
        Some(r) => unsafe {
            let k = &mut *core::ptr::addr_of_mut!(KBD_HINT);
            *k = r.4.into_bytes();
            k.len() as i32
        },
        None => -1,
    }
}

#[no_mangle]
pub extern "C" fn jg_kbd_hint_buffer() -> *const u8 { unsafe { (*core::ptr::addr_of!(KBD_HINT)).as_ptr() } }

#[no_mangle]
pub extern "C" fn jg_kbd_done(len: u32, ok: u32) {
    let text = unsafe {
        let k = &*core::ptr::addr_of!(KBD);
        String::from_utf8_lossy(&k[..(len as usize).min(k.len())]).into_owned()
    };
    let text = if ok != 0 { Some(text) } else { None };
    if engine::touch_keyboard::request().is_some() {
        engine::touch_keyboard::result(text);
    } else {
        engine::ui::input_field::keyboard_result(text);
    }
}
