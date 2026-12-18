//! PORT: BTB3 copy of the type-independent helpers from btb2/compat_q17.rs that the transplanted BTB2 bodies
//! (GHTool etc.) call as `cq::`. Same code, typed to BTB3's unity_compat.

use crate::btb3::unity_compat as uc;
use crate::engine::scene::GameObject;
use crate::engine::Gc;

/// `obj` as a C# `object` (EZAnimator.Stop(object) etc.).
pub fn as_object<T: 'static>(g: &Option<Gc<T>>) -> uc::Object { g.clone().map(|g| g.into_any()) }
/// `Convert.ToString(byte, 16)`: lower-case hex without leading zeros.
pub fn byte_to_hex(b: u8) -> String { format!("{:x}", b) }
/// `component.gameObject` for any component.
pub fn comp_go<T: crate::engine::scene::Component>(c: &Gc<T>) -> Gc<GameObject> {
    crate::engine::scene::Component::base(&**c).game_object()
}
/// `Enum.IsDefined(t, s) ? Enum.Parse(t, s) : null` for one generated enum: matches the variant names
/// (the generated enums derive Debug with the C# names), first value in -1..4096 wins as in Enum.Parse.
pub fn enum_parse<E: core::fmt::Debug>(from_i32: fn(i32) -> E, value: &str) -> Option<E> {
    for i in -1..4096 {
        let e = from_i32(i);
        if format!("{:?}", e) == value { return Some(e); }
    }
    None
}
/// `go.GetComponent<T>()` skipping destroyed components (Unity: a destroyed component is gone).
pub fn get_comp<T: crate::engine::scene::Component>(go: &Gc<GameObject>) -> Option<Gc<T>> {
    let c = go.get_component::<T>();
    if crate::btb3::compat_q9::c7::comp_null(&c) { None } else { c }
}
/// `go.GetComponent<Base>()` for a class with subclasses: `conv` is the class's `dyn_from_slot`.
pub fn get_dyn<D: ?Sized>(go: &Gc<GameObject>, conv: fn(&crate::engine::scene::CompSlot) -> Option<Gc<D>>) -> Option<Gc<D>> {
    for s in go.comps.iter() {
        if s.c.base().is_destroyed() { continue; }
        if let Some(d) = conv(s) { return Some(d); }
    }
    None
}
/// C# `go == null` for a GameObject reference (destroyed objects compare equal to null).
pub fn go_null(g: &Option<Gc<GameObject>>) -> bool {
    match g { None => true, Some(g) => g.destroyed }
}
/// `s.IndexOf(sub)` (ordinal here; chars index), -1 when missing.
pub fn index_of(s: &str, sub: &str) -> i32 {
    match s.find(sub) { Some(b) => s[..b].chars().count() as i32, None => -1 }
}
/// `s.Length` (chars).
pub fn len(s: &str) -> i32 { s.chars().count() as i32 }
/// `s.PadLeft(n, c)`.
pub fn pad_left(s: &str, n: usize, c: char) -> String {
    let l = s.chars().count();
    if l >= n { return s.to_string(); }
    let mut o: String = std::iter::repeat(c).take(n - l).collect();
    o.push_str(s);
    o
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
/// `(E)obj` for a boxed enum / value (GHTool.GetEnum result). None for null or another type.
pub fn unbox<T: Copy + 'static>(o: &uc::Object) -> Option<T> {
    o.as_ref().and_then(|r| r.downcast_ref::<T>().copied())
}

// ================================================================ DateTime text (btb2 compat_q17)
const TICKS_PER_DAY: i64 = uc::TICKS_PER_DAY;
const TICKS_PER_SECOND: i64 = uc::TICKS_PER_SECOND;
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
    let fail = (false, uc::DateTime::min_value());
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

// ================================================================ .NET parse / format helpers
/// `string.Concat(obj, string.Empty)`: null -> "", else obj.ToString().
pub fn concat_obj(o: &uc::Object) -> String {
    if o.is_none() { return String::new(); }
    crate::btb3::compat_q23::obj_to_string(o)
}
/// `int.TryParse(s, out r)` (Integer style: surrounding white space, leading sign); 0 on failure/overflow.
pub fn int_try_parse(s: &str) -> i32 {
    let t = s.trim_matches(|c: char| c == ' ' || ('\u{9}'..='\u{d}').contains(&c));
    let (neg, digits) = if let Some(r) = t.strip_prefix('-') { (true, r) } else if let Some(r) = t.strip_prefix('+') { (false, r) } else { (false, t) };
    if digits.is_empty() || !digits.chars().all(|c| c.is_ascii_digit()) { return 0; }
    let mut v: i64 = 0;
    for c in digits.chars() {
        v = v * 10 + (c as i64 - '0' as i64);
        if v > i32::MAX as i64 + 1 { return 0; }
    }
    let v = if neg { -v } else { v };
    if v > i32::MAX as i64 || v < i32::MIN as i64 { 0 } else { v as i32 }
}
/// `int.Parse(s)` (throws FormatException).
pub fn int_parse(s: &str) -> i32 {
    let t = s.trim();
    let ok = { let d = t.strip_prefix('-').or_else(|| t.strip_prefix('+')).unwrap_or(t); !d.is_empty() && d.chars().all(|c| c.is_ascii_digit()) };
    if !ok { panic!("FormatException: int.Parse('{s}')"); }
    int_try_parse(s)
}
/// `bool.TryParse(s, out r)`: "True"/"False" in any case, white space (and trailing NULs) trimmed.
pub fn bool_try_parse(s: &str) -> bool {
    let t = s.trim().trim_end_matches('\0').trim();
    t.eq_ignore_ascii_case("true")
}
/// TimeSpan (Days, Hours, Minutes, Seconds) components (signed like .NET).
pub fn ts_parts(t: uc::TimeSpan) -> (i32, i32, i32, i32) {
    let d = t.ticks / TICKS_PER_DAY;
    let h = (t.ticks / (TICKS_PER_SECOND * 3600)) % 24;
    let m = (t.ticks / (TICKS_PER_SECOND * 60)) % 60;
    let s = (t.ticks / TICKS_PER_SECOND) % 60;
    (d as i32, h as i32, m as i32, s as i32)
}
/// `Resources.Load(path) as Texture`.
pub fn resources_load_texture(path: &str) -> Option<Gc<crate::engine::render::Texture>> {
    use crate::engine::assets;
    for e in assets::resources_find(path) {
        if assets::entry_kind(e) != assets::KIND_TEXTURE { continue; }
        if let Some(t) = assets::texture_asset(e) { return Some(t.tex.clone()); }
    }
    None
}
/// GHTool.TryConvert<T>: `obj is T`, else Convert.ChangeType for the primitive / string targets.
pub fn try_convert_obj<T: Clone + 'static>(obj: &uc::Object) -> Option<T> {
    use std::any::Any;
    let x = obj.as_ref()?;
    if let Some(v) = x.downcast_ref::<T>() { return Some(v.clone()); }
    let s = crate::btb3::compat_q23::obj_to_string(obj);
    // Convert.ToInt32(string) is int.Parse (no fraction); from a double it rounds half to even.
    let is_str = x.downcast_ref::<String>().is_some();
    let f = crate::engine::clr::try_parse_f64(&s);
    let int_ok = !is_str || { let d = s.trim().trim_start_matches(['-', '+']); !d.is_empty() && d.chars().all(|c| c.is_ascii_digit()) };
    let tid = std::any::TypeId::of::<T>();
    let b: Box<dyn Any> = if tid == std::any::TypeId::of::<String>() { Box::new(s) }
        else if tid == std::any::TypeId::of::<i32>() { { if !int_ok { return None; } Box::new(f?.round_ties_even() as i32) } }
        else if tid == std::any::TypeId::of::<i64>() { { if !int_ok { return None; } Box::new(f?.round_ties_even() as i64) } }
        else if tid == std::any::TypeId::of::<f32>() { Box::new(f? as f32) }
        else if tid == std::any::TypeId::of::<f64>() { Box::new(f?) }
        else if tid == std::any::TypeId::of::<bool>() {
            if let Some(n) = f { Box::new(n != 0.0) } else if s.eq_ignore_ascii_case("true") { Box::new(true) } else if s.eq_ignore_ascii_case("false") { Box::new(false) } else { return None }
        }
        else { return None };
    b.downcast::<T>().ok().map(|v| *v)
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
/// `float.Parse(s)` (throws FormatException).
pub fn float_parse(s: &str) -> f32 {
    crate::engine::clr::try_parse_f32(s).unwrap_or_else(|| panic!("FormatException: float.Parse('{s}')"))
}
/// `TimeSpan.ToString()` ("c" format): `[-][d.]hh:mm:ss[.fffffff]`.
pub fn ts_to_string(t: uc::TimeSpan) -> String {
    let neg = t.ticks < 0;
    let a = (t.ticks as i128).unsigned_abs();
    let tps = TICKS_PER_SECOND as u128;
    let d = a / (TICKS_PER_DAY as u128);
    let h = a / (tps * 3600) % 24;
    let m = a / (tps * 60) % 60;
    let s = a / tps % 60;
    let f = a % tps;
    let mut o = String::new();
    if neg { o.push('-'); }
    if d > 0 { o += &format!("{d}."); }
    o += &format!("{h:02}:{m:02}:{s:02}");
    if f > 0 { o += &format!(".{f:07}"); }
    o
}
/// `TimeSpan.Parse(s)`: `[ws][-]{ d | [d.]hh:mm[:ss[.ff]] }[ws]` (throws FormatException / OverflowException).
pub fn ts_parse(s: &str) -> uc::TimeSpan {
    let fail = || -> ! { panic!("FormatException: TimeSpan.Parse('{s}')") };
    let t = s.trim();
    let (neg, t) = match t.strip_prefix('-') { Some(r) => (true, r), None => (false, t) };
    if t.is_empty() { fail(); }
    let num = |x: &str| -> i64 { if x.is_empty() || !x.chars().all(|c| c.is_ascii_digit()) { fail() } x.parse::<i64>().unwrap_or_else(|_| fail()) };
    let ticks: i64 = if !t.contains(':') {
        num(t) * TICKS_PER_DAY
    } else {
        let (days, rest) = match t.find(|c| c == '.' || c == ':') {
            Some(i) if t.as_bytes()[i] == b'.' => (num(&t[..i]), &t[i + 1..]),
            _ => (0, t),
        };
        let parts: Vec<&str> = rest.split(':').collect();
        if parts.len() < 2 || parts.len() > 3 { fail(); }
        let h = num(parts[0]);
        let m = num(parts[1]);
        let (sec, frac) = if parts.len() == 3 {
            match parts[2].split_once('.') {
                Some((a, b)) => {
                    if b.is_empty() || b.len() > 7 || !b.chars().all(|c| c.is_ascii_digit()) { fail(); }
                    (num(a), format!("{b:0<7}").parse::<i64>().unwrap_or(0))
                }
                None => (num(parts[2]), 0),
            }
        } else { (0, 0) };
        if h > 23 || m > 59 || sec > 59 { panic!("OverflowException: TimeSpan.Parse('{s}')"); }
        days * TICKS_PER_DAY + (h * 3600 + m * 60 + sec) * TICKS_PER_SECOND + frac
    };
    uc::TimeSpan { ticks: if neg { -ticks } else { ticks } }
}/// `Convert.ToDouble(string)` (null -> 0; otherwise double.Parse, throws FormatException).
pub fn convert_to_double(s: &str) -> f64 {
    crate::engine::clr::try_parse_f64(s).unwrap_or_else(|| panic!("FormatException: Convert.ToDouble('{s}')"))
}