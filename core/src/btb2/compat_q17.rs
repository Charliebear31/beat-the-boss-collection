//! Shared helpers for job q17 (GameModel, FontModel, GHTool, GHPlugin*, GHScaledRopeScript,
//! GHSpriteAnimationScript, EventParamMappings): .NET / Unity calls the engine and unity_compat do not have.
//! Several are copies of BTB1's compat_p10 / compat_p14 helpers (btb2 code must not call into crate::btb1).

use crate::btb2::unity_compat as uc;
use crate::engine::scene::{GameObject, Transform};
use crate::engine::{Gc, Quat, Vec3};
use std::rc::Rc;

// ------------------------------------------------------------------ Application.platform

/// UnityEngine.RuntimePlatform (Unity 4.5) values the game compares `Application.platform` with
/// (engine::application::platform() reports WindowsPlayer = 2 on PC and Wii U).
pub const RUNTIME_PLATFORM_OSX_PLAYER: i32 = 1;
pub const RUNTIME_PLATFORM_WINDOWS_PLAYER: i32 = 2;
pub const RUNTIME_PLATFORM_IPHONE_PLAYER: i32 = 8;
pub const RUNTIME_PLATFORM_ANDROID: i32 = 11;

/// `File.Exists(path)`.
pub fn file_exists(path: &str) -> bool { std::path::Path::new(path).is_file() }

// ------------------------------------------------------------------ Unity object null checks

/// Extension: GameObject destroyed check (the field is crate-private in scene.rs, readable here).
pub trait GoDestroyed {
    fn destroyed_flag(&self) -> bool;
}
impl GoDestroyed for GameObject {
    fn destroyed_flag(&self) -> bool { self.destroyed }
}

/// C# `go == null` for a GameObject reference (destroyed objects compare equal to null).
pub fn go_null(g: &Option<Gc<GameObject>>) -> bool {
    match g { None => true, Some(g) => g.destroyed_flag() }
}

/// C# `comp == null` for a component reference (destroyed components compare equal to null).
pub fn comp_null<T: crate::engine::scene::Component>(c: &Option<Gc<T>>) -> bool {
    match c { None => true, Some(c) => c.base().is_destroyed() }
}

/// `go.GetComponent<Base>()` for a class with subclasses: `conv` is the class's `dyn_from_slot`.
pub fn get_dyn<D: ?Sized>(go: &Gc<GameObject>, conv: fn(&crate::engine::scene::CompSlot) -> Option<Gc<D>>) -> Option<Gc<D>> {
    for s in go.comps.iter() {
        if s.c.base().is_destroyed() { continue; }
        if let Some(d) = conv(s) { return Some(d); }
    }
    None
}

/// `go.GetComponent<T>()` skipping destroyed components (Unity: a destroyed component is gone).
pub fn get_comp<T: crate::engine::scene::Component>(go: &Gc<GameObject>) -> Option<Gc<T>> {
    let c = go.get_component::<T>();
    if comp_null(&c) { None } else { c }
}

/// `transform.parent = p` (Unity keeps the world position).
pub fn set_parent(t: &Gc<Transform>, p: &Gc<Transform>) {
    crate::engine::scene::set_parent(t, Some(p), true);
}

/// `(E)obj` for a boxed enum / value (GHTool.GetEnum result). None for null or another type.
pub fn unbox<T: Copy + 'static>(o: &uc::Object) -> Option<T> {
    o.as_ref().and_then(|r| r.downcast_ref::<T>().copied())
}

/// `component.gameObject` for any component.
pub fn comp_go<T: crate::engine::scene::Component>(c: &Gc<T>) -> Gc<GameObject> {
    crate::engine::scene::Component::base(&**c).game_object()
}

/// `obj` as a C# `object` (EZAnimator.Stop(object) etc.).
pub fn as_object<T: 'static>(g: &Option<Gc<T>>) -> uc::Object { g.clone().map(|g| g.into_any()) }

// ------------------------------------------------------------------ Resources / Instantiate / audio

/// `Resources.Load(path) as GameObject` (the prefab asset's root).
pub fn resources_load_go(path: &str) -> Option<Gc<GameObject>> {
    use crate::engine::assets;
    for e in assets::resources_find(path) {
        if assets::entry_kind(e) != assets::KIND_OBJECTS { continue; }
        if let Some(a) = uc::prefab_asset(e) {
            if let Some(r) = a.loaded.roots.first() { return Some(r.clone()); }
        }
    }
    None
}

/// `Resources.Load(path) as AudioClip`.
pub fn resources_load_clip(path: &str) -> Option<Gc<crate::engine::audio::AudioClip>> {
    use crate::engine::assets;
    for e in assets::resources_find(path) {
        if assets::entry_kind(e) != assets::KIND_AUDIO { continue; }
        if let Some(c) = assets::engine_clip(e) { return Some(c); }
    }
    None
}

/// `(TextAsset)Resources.Load(path, typeof(TextAsset))`.
pub fn resources_load_text(path: &str) -> Option<Gc<uc::TextAsset>> {
    use crate::engine::assets;
    for e in assets::resources_find(path) {
        if let Some(bytes) = assets::raw_bytes(e) {
            let name = path.rsplit('/').next().unwrap_or(path).to_string();
            return Some(Gc::new(uc::TextAsset { name, bytes }));
        }
    }
    None
}

/// `(Material)Resources.Load(path, typeof(Material))`: the first Material object (class 21) of a
/// `.mat` entry under Resources/ (the shared material, engine assets::material).
pub fn resources_load_material(path: &str) -> Option<Gc<crate::engine::render::Material>> {
    use crate::engine::assets;
    for e in assets::resources_find(path) {
        if assets::entry_kind(e) != assets::KIND_OBJECTS { continue; }
        let Some(f) = assets::objects(e) else { continue };
        if let Some(i) = f.objs.iter().position(|o| o.class_id == 21) {
            if let Some(m) = assets::material(assets::ObjRef { entry: e, obj: i as u32 }) { return Some(m); }
        }
    }
    None
}

/// `Object.Instantiate(go) as GameObject`: prefab assets load a fresh copy, live objects are cloned.
pub fn instantiate(go: &Option<Gc<GameObject>>) -> Option<Gc<GameObject>> {
    let go = go.as_ref()?;
    if uc::prefab_of(go.addr()).is_some() { return uc::instantiate(go); }
    Some(crate::engine::scene::instantiate_live(go, None, None, false).0)
}

/// `Object.Instantiate(go, pos, rot) as GameObject`.
pub fn instantiate_at(go: &Option<Gc<GameObject>>, pos: Vec3, rot: Quat) -> Option<Gc<GameObject>> {
    let go = go.as_ref()?;
    if uc::prefab_of(go.addr()).is_some() { return uc::instantiate_at(go, pos, rot, None); }
    Some(crate::engine::scene::instantiate_live(go, None, Some((pos, rot)), false).0)
}

/// `AudioSource.PlayClipAtPoint(clip, pos, volume)` (C# throws on a null clip).
pub fn play_clip_at_point(clip: &Option<Gc<crate::engine::audio::AudioClip>>, pos: Vec3, volume: f32) {
    crate::engine::audio::AudioSource::play_clip_at_point(clip.as_ref().expect("AudioClip"), pos, volume);
}

// ------------------------------------------------------------------ delegates

/// `Delegate.Combine(a, b)` for one-argument delegates (`a` runs first, then `b`; null operands drop out).
pub fn combine1<A: Clone + 'static>(a: Option<Rc<dyn Fn(A)>>, b: Option<Rc<dyn Fn(A)>>) -> Option<Rc<dyn Fn(A)>> {
    match (a, b) {
        (None, b) => b,
        (a, None) => a,
        (Some(a), Some(b)) => Some(Rc::new(move |x: A| { a(x.clone()); b(x); })),
    }
}

/// A `PanelScript.*ButtonDelegate` (yes / no / close) from a closure.
pub fn d_panel(f: impl Fn(Option<Gc<dyn crate::btb2::assembly_c_sharp::panel_script::PanelScriptVirtual>>) + 'static)
    -> Option<Rc<dyn Fn(Option<Gc<dyn crate::btb2::assembly_c_sharp::panel_script::PanelScriptVirtual>>)>> {
    Some(Rc::new(f))
}

/// A `FundingPanelScript.*ButtonDelegate` from a closure.
pub fn d_funding(f: impl Fn(Option<Gc<crate::btb2::assembly_c_sharp::funding_panel_script::FundingPanelScript>>) + 'static)
    -> Option<Rc<dyn Fn(Option<Gc<crate::btb2::assembly_c_sharp::funding_panel_script::FundingPanelScript>>)>> {
    Some(Rc::new(f))
}

/// A one-argument delegate (`PanelScript.CheckBoxButtonDelegate` etc.) from a closure.
pub fn d1<A: 'static>(f: impl Fn(A) + 'static) -> Option<Rc<dyn Fn(A)>> { Some(Rc::new(f)) }

/// `Delegate.Combine(a, b)` for `BossScript.BossDeathDelegate` (four arguments).
pub fn combine_boss_death(
    a: crate::btb2::assembly_c_sharp::boss_script::BossScript_BossDeathDelegate,
    b: crate::btb2::assembly_c_sharp::boss_script::BossScript_BossDeathDelegate,
) -> crate::btb2::assembly_c_sharp::boss_script::BossScript_BossDeathDelegate {
    match (a, b) {
        (None, b) => b,
        (a, None) => a,
        (Some(a), Some(b)) => Some(Rc::new(move |k, bo, w, p: Option<Gc<dyn crate::btb2::assembly_c_sharp::body_part::BodyPartVirtual>>| {
            a(k, bo, w, p.clone());
            b(k, bo, w, p);
        })),
    }
}

// ------------------------------------------------------------------ enums

/// `Enum.GetValues(typeof(E))`: every defined value, sorted as .NET sorts them (by the unsigned value,
/// so a `None = -1` comes last).
pub fn enum_values<E: Copy>(from_i32: fn(i32) -> E, to_i32: fn(E) -> i32) -> Vec<E> {
    let mut v: Vec<i32> = (-1..4096).filter(|&i| to_i32(from_i32(i)) == i).collect();
    v.sort_by_key(|&i| i as u32);
    v.into_iter().map(from_i32).collect()
}

/// `(E)i` where the C# result may be an undefined value: None when `i` is not a defined value
/// (such a key is never found in a Dictionary).
pub fn try_enum<E: Copy>(from_i32: fn(i32) -> E, to_i32: fn(E) -> i32, i: i32) -> Option<E> {
    let e = from_i32(i);
    if to_i32(e) == i { Some(e) } else { None }
}

/// UnityEngine.SystemLanguage values (Unity 4.5) GameModel.LoadDefaultLanguage switches on.
pub const SYSTEM_LANGUAGE_CHINESE: i32 = 6;
pub const SYSTEM_LANGUAGE_DANISH: i32 = 8;
pub const SYSTEM_LANGUAGE_DUTCH: i32 = 9;
pub const SYSTEM_LANGUAGE_FRENCH: i32 = 14;
pub const SYSTEM_LANGUAGE_GERMAN: i32 = 15;
pub const SYSTEM_LANGUAGE_ITALIAN: i32 = 21;
pub const SYSTEM_LANGUAGE_JAPANESE: i32 = 22;
pub const SYSTEM_LANGUAGE_KOREAN: i32 = 23;
pub const SYSTEM_LANGUAGE_NORWEGIAN: i32 = 26;
pub const SYSTEM_LANGUAGE_RUSSIAN: i32 = 30;
pub const SYSTEM_LANGUAGE_SPANISH: i32 = 34;
pub const SYSTEM_LANGUAGE_SWEDISH: i32 = 35;
pub const SYSTEM_LANGUAGE_TURKISH: i32 = 37;

/// `NetworkReachability.NotReachable`.
pub const NETWORK_REACHABILITY_NOT_REACHABLE: i32 = 0;

// ------------------------------------------------------------------ .NET strings / parsing

/// `Enum.IsDefined(t, s) ? Enum.Parse(t, s) : null` for one generated enum: matches the variant names
/// (the generated enums derive Debug with the C# names), first value in -1..4096 wins as in Enum.Parse.
pub fn enum_parse<E: core::fmt::Debug>(from_i32: fn(i32) -> E, value: &str) -> Option<E> {
    for i in -1..4096 {
        let e = from_i32(i);
        if format!("{:?}", e) == value { return Some(e); }
    }
    None
}

/// `s.Split(c)` (.NET keeps empty entries).
pub fn split(s: &str, c: char) -> Vec<String> { s.split(c).map(|x| x.to_string()).collect() }

/// `s.Substring(start, len)` on UTF-16 units (ASCII game data: chars). Throws on a bad range.
pub fn substring(s: &str, start: i32, len: i32) -> String {
    let v: Vec<char> = s.chars().collect();
    if start < 0 || len < 0 || (start + len) as usize > v.len() { panic!("ArgumentOutOfRangeException: Substring({start}, {len}) of '{s}'"); }
    v[start as usize..(start + len) as usize].iter().collect()
}

/// `s.Substring(start)`.
pub fn substring_from(s: &str, start: i32) -> String {
    let n = s.chars().count() as i32;
    substring(s, start, n - start)
}

/// `s.Length` (chars).
pub fn len(s: &str) -> i32 { s.chars().count() as i32 }

/// `s.IndexOf(sub)` (ordinal here; chars index), -1 when missing.
pub fn index_of(s: &str, sub: &str) -> i32 {
    match s.find(sub) { Some(b) => s[..b].chars().count() as i32, None => -1 }
}

/// `Convert.ToInt32(string)` / `int.Parse`: surrounding whitespace and sign allowed; throws on bad input.
pub fn convert_to_int32(s: &str) -> i32 {
    s.trim().parse::<i32>().unwrap_or_else(|_| panic!("FormatException: Input string was not in a correct format ('{s}')"))
}

/// `Convert.ToInt16(string)` (widened to i32 where the game stores it in an int).
pub fn convert_to_int16(s: &str) -> i16 {
    s.trim().parse::<i16>().unwrap_or_else(|_| panic!("FormatException: Input string was not in a correct format ('{s}')"))
}

/// `Convert.ToDouble(string)` / `double.Parse` (invariant culture).
pub fn convert_to_double(s: &str) -> f64 {
    crate::engine::clr::try_parse_f64(s).unwrap_or_else(|| panic!("FormatException: Input string was not in a correct format ('{s}')"))
}

/// `float.Parse(string)` / `Convert.ToSingle(string)`.
pub fn parse_f32(s: &str) -> f32 {
    crate::engine::clr::try_parse_f32(s).unwrap_or_else(|| panic!("FormatException: Input string was not in a correct format ('{s}')"))
}

/// `int.TryParse(s, out v)`.
pub fn try_parse_i32(s: &str, out: &mut i32) -> bool {
    match s.trim().parse::<i32>() { Ok(v) => { *out = v; true } Err(_) => { *out = 0; false } }
}

/// `float.TryParse(s, out v)`.
pub fn try_parse_f32(s: &str, out: &mut f32) -> bool {
    match crate::engine::clr::try_parse_f32(s) { Some(v) => { *out = v; true } None => { *out = 0.0; false } }
}

/// `Convert.ToBoolean(string)` / `bool.Parse`: "True"/"False" in any case, surrounding whitespace allowed.
pub fn convert_to_boolean(s: &str) -> bool {
    let t = s.trim_matches(|c: char| c.is_whitespace() || c == '\0');
    if t.eq_ignore_ascii_case("True") { return true; }
    if t.eq_ignore_ascii_case("False") { return false; }
    panic!("FormatException: String was not recognized as a valid Boolean ('{s}')")
}

/// `bool.ToString()`: "True" / "False".
pub fn bool_str(b: bool) -> String { if b { "True".to_string() } else { "False".to_string() } }

/// `new StringReader(text)` + `ReadLine()` until null (.NET line ends, no trailing empty line).
pub fn string_reader_lines(text: &str) -> Vec<String> {
    let mut out = Vec::new();
    let b = text.as_bytes();
    let mut start = 0;
    let mut i = 0;
    while i < b.len() {
        if b[i] == b'\r' || b[i] == b'\n' {
            out.push(text[start..i].to_string());
            if b[i] == b'\r' && i + 1 < b.len() && b[i + 1] == b'\n' { i += 1; }
            start = i + 1;
        }
        i += 1;
    }
    if start < b.len() { out.push(text[start..].to_string()); }
    out
}

/// `Convert.ToString(byte, 16)`: lower-case hex without leading zeros.
pub fn byte_to_hex(b: u8) -> String { format!("{:x}", b) }

/// `s.PadLeft(n, c)`.
pub fn pad_left(s: &str, n: usize, c: char) -> String {
    let l = s.chars().count();
    if l >= n { return s.to_string(); }
    let mut o: String = std::iter::repeat(c).take(n - l).collect();
    o.push_str(s);
    o
}

// ------------------------------------------------------------------ DateTime / TimeSpan (copy of btb1 compat_p14)

pub const TICKS_PER_MILLISECOND: i64 = 10_000;
pub const TICKS_PER_SECOND: i64 = 10_000_000;
pub const TICKS_PER_DAY: i64 = TICKS_PER_SECOND * 86_400;
/// Ticks from 0001-01-01 to 1970-01-01.
const UNIX_EPOCH_TICKS: i64 = 621_355_968_000_000_000;

/// `DateTime.Now`: local time (UTC + the offset the host passes in, engine::time::utc_offset_ticks).
pub fn now() -> uc::DateTime { uc::DateTime { ticks: utc_now().ticks + crate::engine::time::utc_offset_ticks() } }
/// `DateTime.UtcNow`.
pub fn utc_now() -> uc::DateTime {
    let d = std::time::SystemTime::now().duration_since(std::time::UNIX_EPOCH).unwrap_or_default();
    #[cfg(not(target_arch = "wasm32"))]
    let d = d + std::time::Duration::from_secs(std::env::var("BTB_CLOCK_OFFSET_SECS").ok().and_then(|s| s.parse().ok()).unwrap_or(0));
    uc::DateTime { ticks: UNIX_EPOCH_TICKS + d.as_secs() as i64 * TICKS_PER_SECOND + (d.subsec_nanos() / 100) as i64 }
}
/// `DateTime.MinValue`.
pub fn min_value() -> uc::DateTime { uc::DateTime { ticks: 0 } }
/// `TimeSpan.Zero`.
pub fn ts_zero() -> uc::TimeSpan { uc::TimeSpan { ticks: 0 } }
/// `a - b` (DateTime).
pub fn dt_sub(a: uc::DateTime, b: uc::DateTime) -> uc::TimeSpan { uc::TimeSpan { ticks: a.ticks - b.ticks } }
/// `dt + ts`.
pub fn dt_add(a: uc::DateTime, b: uc::TimeSpan) -> uc::DateTime { uc::DateTime { ticks: a.ticks + b.ticks } }
/// `dt - ts`.
pub fn dt_sub_ts(a: uc::DateTime, b: uc::TimeSpan) -> uc::DateTime { uc::DateTime { ticks: a.ticks - b.ticks } }
/// `ts + ts`, `ts - ts`.
pub fn ts_add(a: uc::TimeSpan, b: uc::TimeSpan) -> uc::TimeSpan { uc::TimeSpan { ticks: a.ticks + b.ticks } }
pub fn ts_sub(a: uc::TimeSpan, b: uc::TimeSpan) -> uc::TimeSpan { uc::TimeSpan { ticks: a.ticks - b.ticks } }
/// `ts.TotalDays` / `TotalHours` / `TotalMinutes` / `TotalSeconds`.
pub fn total_days(t: uc::TimeSpan) -> f64 { t.ticks as f64 / TICKS_PER_DAY as f64 }
pub fn total_hours(t: uc::TimeSpan) -> f64 { t.ticks as f64 / (TICKS_PER_SECOND * 3600) as f64 }
pub fn total_minutes(t: uc::TimeSpan) -> f64 { t.ticks as f64 / (TICKS_PER_SECOND * 60) as f64 }
pub fn total_seconds(t: uc::TimeSpan) -> f64 { t.ticks as f64 / TICKS_PER_SECOND as f64 }
/// `ts.Days` / `Hours` / `Minutes` / `Seconds`.
pub fn ts_days(t: uc::TimeSpan) -> i32 { (t.ticks / TICKS_PER_DAY) as i32 }
pub fn ts_hours(t: uc::TimeSpan) -> i32 { (t.ticks / (TICKS_PER_SECOND * 3600) % 24) as i32 }
pub fn ts_minutes(t: uc::TimeSpan) -> i32 { (t.ticks / (TICKS_PER_SECOND * 60) % 60) as i32 }
pub fn ts_seconds(t: uc::TimeSpan) -> i32 { (t.ticks / TICKS_PER_SECOND % 60) as i32 }
/// `new TimeSpan(h, m, s)`, `new TimeSpan(d, h, m, s)`.
pub fn ts_new(h: i32, m: i32, s: i32) -> uc::TimeSpan { uc::TimeSpan { ticks: (h as i64 * 3600 + m as i64 * 60 + s as i64) * TICKS_PER_SECOND } }
pub fn ts_new_days(d: i32, h: i32, m: i32, s: i32) -> uc::TimeSpan { uc::TimeSpan { ticks: (d as i64 * 86_400 + h as i64 * 3600 + m as i64 * 60 + s as i64) * TICKS_PER_SECOND } }
/// `new TimeSpan(ticks)`.
pub fn ts_from_ticks(t: i64) -> uc::TimeSpan { uc::TimeSpan { ticks: t } }
/// `new DateTime(ticks)`.
pub fn dt_from_ticks(t: i64) -> uc::DateTime { uc::DateTime { ticks: t } }

/// `TimeSpan.FromSeconds(double)` (Mono: whole milliseconds, Math.Round half to even).
pub fn ts_from_seconds(value: f64) -> uc::TimeSpan {
    let ms = value * (TICKS_PER_SECOND / TICKS_PER_MILLISECOND) as f64;
    let r = ms.round();
    let r = if (ms - ms.trunc()).abs() == 0.5 && (r as i64) % 2 != 0 { r - ms.signum() } else { r };
    uc::TimeSpan { ticks: (r as i64) * TICKS_PER_MILLISECOND }
}
/// `TimeSpan.FromMinutes` / `FromHours` / `FromDays` (same rounding as FromSeconds).
pub fn ts_from_minutes(v: f64) -> uc::TimeSpan { ts_from_seconds(v * 60.0) }
pub fn ts_from_hours(v: f64) -> uc::TimeSpan { ts_from_seconds(v * 3600.0) }
pub fn ts_from_days(v: f64) -> uc::TimeSpan { ts_from_seconds(v * 86_400.0) }

/// `TimeSpan.ToString()`: `[-][d.]hh:mm:ss[.fffffff]`.
pub fn ts_to_string(t: uc::TimeSpan) -> String {
    let mut s = String::new();
    let mut ticks = t.ticks;
    if ticks < 0 {
        s.push('-');
        ticks = ticks.wrapping_neg();
    }
    let ticks = ticks as u64;
    let days = ticks / (TICKS_PER_DAY as u64);
    let hours = ticks / (TICKS_PER_SECOND as u64 * 3_600) % 24;
    let minutes = ticks / (TICKS_PER_SECOND as u64 * 60) % 60;
    let seconds = ticks / TICKS_PER_SECOND as u64 % 60;
    let fraction = ticks % TICKS_PER_SECOND as u64;
    if days != 0 { s.push_str(&format!("{days}.")); }
    s.push_str(&format!("{hours:02}:{minutes:02}:{seconds:02}"));
    if fraction != 0 { s.push_str(&format!(".{fraction:07}")); }
    s
}

/// `TimeSpan.Parse(s)` / `TryParse`: `[-][d.]hh:mm[:ss[.fffffff]]` or a whole number of days.
pub fn ts_try_parse(s: &str) -> Option<uc::TimeSpan> {
    let s = s.trim();
    if s.is_empty() { return None; }
    let (neg, s) = if let Some(r) = s.strip_prefix('-') { (true, r) } else { (false, s) };
    let (days, rest) = match (s.find('.'), s.find(':')) {
        (Some(d), Some(c)) if d < c => (s[..d].parse::<i64>().ok()?, &s[d + 1..]),
        (_, None) => return Some(uc::TimeSpan { ticks: s.parse::<i64>().ok()? * TICKS_PER_DAY * if neg { -1 } else { 1 } }),
        _ => (0, s),
    };
    let parts: Vec<&str> = rest.split(':').collect();
    if parts.len() < 2 || parts.len() > 3 { return None; }
    let h = parts[0].parse::<i64>().ok()?;
    let m = parts[1].parse::<i64>().ok()?;
    let (sec, frac) = if parts.len() == 3 {
        match parts[2].split_once('.') {
            Some((a, b)) => {
                let mut f = b.to_string();
                if f.len() > 7 { return None; }
                while f.len() < 7 { f.push('0'); }
                (a.parse::<i64>().ok()?, f.parse::<i64>().ok()?)
            }
            None => (parts[2].parse::<i64>().ok()?, 0),
        }
    } else { (0, 0) };
    if h > 23 || m > 59 || sec > 59 { return None; }
    let t = days * TICKS_PER_DAY + (h * 3600 + m * 60 + sec) * TICKS_PER_SECOND + frac;
    Some(uc::TimeSpan { ticks: if neg { -t } else { t } })
}

/// `TimeSpan.Parse(s)` (throws FormatException).
pub fn ts_parse(s: &str) -> uc::TimeSpan {
    ts_try_parse(s).unwrap_or_else(|| panic!("FormatException: TimeSpan.Parse('{s}')"))
}

/// Days since 1970-01-01 -> (year, month, day) (H. Hinnant's algorithm).
fn civil_from_days(z: i64) -> (i64, i64, i64) {
    let z = z + 719_468;
    let era = if z >= 0 { z } else { z - 146_096 } / 146_097;
    let doe = z - era * 146_097;
    let yoe = (doe - doe / 1_460 + doe / 36_524 - doe / 146_096) / 365;
    let y = yoe + era * 400;
    let doy = doe - (365 * yoe + yoe / 4 - yoe / 100);
    let mp = (5 * doy + 2) / 153;
    let d = doy - (153 * mp + 2) / 5 + 1;
    let m = if mp < 10 { mp + 3 } else { mp - 9 };
    (if m <= 2 { y + 1 } else { y }, m, d)
}

/// (year, month, day) -> days since 1970-01-01.
fn days_from_civil(y: i64, m: i64, d: i64) -> i64 {
    let y = if m <= 2 { y - 1 } else { y };
    let era = if y >= 0 { y } else { y - 399 } / 400;
    let yoe = y - era * 400;
    let mp = if m > 2 { m - 3 } else { m + 9 };
    let doy = (153 * mp + 2) / 5 + d - 1;
    let doe = yoe * 365 + yoe / 4 - yoe / 100 + doy;
    era * 146_097 + doe - 719_468
}

/// `new DateTime(y, m, d, h, mi, s)`.
pub fn dt_new(y: i32, m: i32, d: i32, h: i32, mi: i32, s: i32) -> uc::DateTime {
    let days = days_from_civil(y as i64, m as i64, d as i64) + 719_162;
    uc::DateTime { ticks: days * TICKS_PER_DAY + (h as i64 * 3600 + mi as i64 * 60 + s as i64) * TICKS_PER_SECOND }
}

/// (year, month, day, hour, minute, second) of a DateTime.
pub fn dt_parts(t: uc::DateTime) -> (i32, i32, i32, i32, i32, i32) {
    let ticks = t.ticks.max(0);
    let days = ticks / TICKS_PER_DAY;
    let rem = ticks % TICKS_PER_DAY;
    let (y, m, d) = civil_from_days(days - 719_162);
    let h = rem / (TICKS_PER_SECOND * 3_600);
    let mi = rem / (TICKS_PER_SECOND * 60) % 60;
    let se = rem / TICKS_PER_SECOND % 60;
    (y as i32, m as i32, d as i32, h as i32, mi as i32, se as i32)
}

/// `dt.Date`.
pub fn date(t: uc::DateTime) -> uc::DateTime { uc::DateTime { ticks: t.ticks - t.ticks.rem_euclid(TICKS_PER_DAY) } }
/// `dt.Day` / `Month` / `Year`.
pub fn dt_day(t: uc::DateTime) -> i32 { dt_parts(t).2 }
pub fn dt_month(t: uc::DateTime) -> i32 { dt_parts(t).1 }
pub fn dt_year(t: uc::DateTime) -> i32 { dt_parts(t).0 }
/// `dt.DayOfYear`.
pub fn dt_day_of_year(t: uc::DateTime) -> i32 {
    let (y, _, _, _, _, _) = dt_parts(t);
    let jan1 = days_from_civil(y as i64, 1, 1) + 719_162;
    (t.ticks / TICKS_PER_DAY - jan1) as i32 + 1
}

/// `DateTime.ToString()`. PORT: invariant culture general pattern (`MM/dd/yyyy HH:mm:ss`).
pub fn dt_to_string(t: uc::DateTime) -> String {
    let (y, m, d, h, mi, se) = dt_parts(t);
    format!("{m:02}/{d:02}/{y:04} {h:02}:{mi:02}:{se:02}")
}

/// `DateTime.TryParse(s, out dt)` for `M/d/yyyy[ H:mm[:ss]][ AM|PM][ +H:mm]` and `yyyy-MM-dd[ HH:mm[:ss]]`.
pub fn dt_try_parse(s: &str) -> (bool, uc::DateTime) {
    let fail = (false, min_value());
    let s = s.trim();
    if s.is_empty() { return fail; }
    let s = s.replace('T', " ");
    let mut parts = s.split_whitespace();
    let date_s = match parts.next() { Some(x) => x, None => return fail };
    let (y, m, d) = if date_s.contains('/') {
        let v: Vec<&str> = date_s.split('/').collect();
        if v.len() != 3 { return fail; }
        match (v[0].parse::<i64>(), v[1].parse::<i64>(), v[2].parse::<i64>()) { (Ok(m), Ok(d), Ok(y)) => (y, m, d), _ => return fail }
    } else if date_s.contains('-') {
        let v: Vec<&str> = date_s.split('-').collect();
        if v.len() != 3 { return fail; }
        match (v[0].parse::<i64>(), v[1].parse::<i64>(), v[2].parse::<i64>()) { (Ok(y), Ok(m), Ok(d)) => (y, m, d), _ => return fail }
    } else {
        return fail;
    };
    if !(1..=12).contains(&m) || d < 1 || d > 31 || !(1..=9999).contains(&y) { return fail; }
    let mut secs: i64 = 0;
    let mut offset: i64 = 0;
    let mut has_offset = false;
    for p in parts {
        if p.starts_with('+') || p.starts_with('-') {
            let neg = p.starts_with('-');
            let v: Vec<&str> = p[1..].split(':').collect();
            let hh = v.first().and_then(|x| x.parse::<i64>().ok());
            let mm = v.get(1).map(|x| x.parse::<i64>().ok()).unwrap_or(Some(0));
            match (hh, mm) { (Some(h), Some(mi)) => { offset = (h * 3600 + mi * 60) * if neg { -1 } else { 1 }; has_offset = true; } _ => return fail }
        } else if p.contains(':') {
            // A trailing 'Z' marks UTC: .NET converts it to local time too.
            if p.ends_with('Z') { has_offset = true; }
            let v: Vec<&str> = p.split(':').collect();
            let h = v.first().and_then(|x| x.parse::<i64>().ok());
            let mi = v.get(1).and_then(|x| x.parse::<i64>().ok());
            let se = v.get(2).map(|x| x.trim_end_matches('Z').parse::<f64>().ok()).unwrap_or(Some(0.0));
            match (h, mi, se) { (Some(h), Some(mi), Some(se)) if h < 24 && mi < 60 => secs = h * 3600 + mi * 60 + se as i64, _ => return fail }
        } else if p.eq_ignore_ascii_case("AM") || p.eq_ignore_ascii_case("PM") {
            let h = secs / 3600;
            if p.eq_ignore_ascii_case("PM") && h < 12 { secs += 12 * 3600; }
            if p.eq_ignore_ascii_case("AM") && h == 12 { secs -= 12 * 3600; }
        } else {
            return fail;
        }
    }
    let days = days_from_civil(y, m, d) + 719_162;
    // .NET: a string with an offset is converted to the device's local time.
    let ticks = days * TICKS_PER_DAY + (secs - offset) * TICKS_PER_SECOND + if has_offset { crate::engine::time::utc_offset_ticks() } else { 0 };
    (true, uc::DateTime { ticks })
}

/// `DateTime.Parse(s)` (throws FormatException).
pub fn dt_parse(s: &str) -> uc::DateTime {
    let (ok, v) = dt_try_parse(s);
    if !ok { panic!("FormatException: DateTime.Parse('{s}')"); }
    v
}

/// `DateTime.TryParse(s, out field)`: writes the result (MinValue on failure) like the C# out parameter.
pub fn dt_try_parse_into(s: &str, out: &mut uc::DateTime) -> bool {
    let (ok, v) = dt_try_parse(s);
    *out = v;
    ok
}
