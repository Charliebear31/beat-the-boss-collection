//! Helpers for job p14 (GameController, HUD, PlaySceneController, OfficeController, MessageController, HUDFPS):
//! C#/Unity idioms these files share that neither the engine nor unity_compat provides.

use crate::btb1::assembly_c_sharp::iui_object::IUIObject;
use crate::btb1::assembly_c_sharp::message::MessageVirtual;
use crate::btb1::assembly_c_sharp::ui_button::UIButton;
use crate::btb1::assembly_c_sharp::ui_button::UIButtonVirtual;
use crate::btb1::assembly_c_sharp::auto_sprite_control_base::AutoSpriteControlBaseVirtual;
use crate::btb1::unity_compat as uc;
use crate::engine::scene::{GameObject, Transform};
use crate::engine::{Gc, Vec3};
use std::rc::Rc;

// ------------------------------------------------------------------ Unity object helpers

/// C# `obj == null` for a GameObject reference (destroyed objects compare equal to null).
pub fn go_null(g: &Option<Gc<GameObject>>) -> bool {
    match g { None => true, Some(g) => g.destroyed }
}

/// C# `comp == null` for a component reference (destroyed components compare equal to null).
pub fn comp_null<T: crate::engine::scene::Component>(c: &Option<Gc<T>>) -> bool {
    match c { None => true, Some(c) => c.base().is_destroyed() }
}

/// `component.gameObject` for any component.
pub fn comp_go<T: crate::engine::scene::Component + ?Sized>(c: &Gc<T>) -> Gc<GameObject> {
    crate::engine::scene::Component::base(&**c).game_object()
}

/// `component.transform` for any component.
pub fn comp_transform<T: crate::engine::scene::Component + ?Sized>(c: &Gc<T>) -> Gc<Transform> {
    crate::engine::scene::Component::base(&**c).transform()
}

/// `GameObject.Find(name)`: by name, or a '/' path (first element = an object's name, the rest searched
/// under it like Transform.Find). Only active objects are found, as in Unity.
pub fn go_find(path: &str) -> Option<Gc<GameObject>> {
    let p = path.trim_start_matches('/');
    match p.split_once('/') {
        None => crate::engine::scene::find(p),
        Some((first, rest)) => {
            let objs: Vec<Gc<GameObject>> = crate::engine::scene::world().objects.iter().cloned().collect();
            for g in objs {
                if g.destroyed || g.name != first || !g.active_in_hierarchy() { continue; }
                if let Some(t) = g.transform.find(rest) {
                    let go = t.game_object();
                    if go.active_in_hierarchy() { return Some(go); }
                }
            }
            None
        }
    }
}

/// `GameObject.FindGameObjectWithTag(tag)` (engine scene tag lookup).
pub fn find_with_tag(tag: &str) -> Option<Gc<GameObject>> { crate::engine::scene::find_game_object_with_tag(tag) }

/// `GameObject.FindGameObjectsWithTag(tag)`.
pub fn find_all_with_tag(tag: &str) -> Vec<Gc<GameObject>> { crate::engine::scene::find_game_objects_with_tag(tag) }

/// `go.GetComponent<tk2dSprite>()` (the class or a subclass).
pub fn get_tk2d_sprite(go: &Gc<GameObject>) -> Option<Gc<dyn crate::btb1::assembly_c_sharp::tk2d_sprite::tk2dSpriteVirtual>> {
    use crate::btb1::assembly_c_sharp::tk2d_sprite::tk2dSprite;
    for s in go.comps.iter() {
        if s.c.base().is_destroyed() { continue; }
        if let Some(d) = tk2dSprite::dyn_from_slot(s) { return Some(d); }
    }
    None
}

/// `t.FindChild(name).GetComponent<tk2dSprite>()` (NullReferenceException in C# when either is missing).
pub fn child_tk2d_sprite(t: &Gc<Transform>, name: &str) -> Gc<dyn crate::btb1::assembly_c_sharp::tk2d_sprite::tk2dSpriteVirtual> {
    let c = t.find(name).unwrap_or_else(|| panic!("NullReferenceException: FindChild(\"{name}\")"));
    get_tk2d_sprite(&c.game_object()).unwrap_or_else(|| panic!("NullReferenceException: {name}.GetComponent<tk2dSprite>()"))
}

/// `t.FindChild(name).GetComponent<SpriteText>()` (NullReferenceException in C# when either is missing).
pub fn child_sprite_text(t: &Gc<Transform>, name: &str) -> Gc<crate::btb1::assembly_c_sharp::sprite_text::SpriteText> {
    let c = t.find(name).unwrap_or_else(|| panic!("NullReferenceException: FindChild(\"{name}\")"));
    c.game_object().get_component::<crate::btb1::assembly_c_sharp::sprite_text::SpriteText>().unwrap_or_else(|| panic!("NullReferenceException: {name}.GetComponent<SpriteText>()"))
}

/// `go.GetComponent<UIButton>()` (the class or a subclass).
pub fn get_ui_button(go: &Gc<GameObject>) -> Option<Gc<dyn crate::btb1::assembly_c_sharp::ui_button::UIButtonVirtual>> {
    for s in go.comps.iter() {
        if s.c.base().is_destroyed() { continue; }
        if let Some(d) = UIButton::dyn_from_slot(s) { return Some(d); }
    }
    None
}

/// `transform.FindChild(name)` (C# returns null when missing).
pub fn find_child(t: &Gc<Transform>, name: &str) -> Option<Gc<Transform>> { t.find(name) }

/// `t.FindChild(name).GetComponent<UIButton>()` (throws NullReferenceException on a missing child in C#).
pub fn child_button(t: &Gc<Transform>, name: &str) -> Gc<dyn UIButtonVirtual> {
    let c = t.find(name).unwrap_or_else(|| panic!("NullReferenceException: FindChild(\"{name}\")"));
    c.game_object().get_component_iface::<dyn crate::btb1::assembly_c_sharp::ui_button::UIButtonVirtual>().unwrap_or_else(|| panic!("NullReferenceException: {name}.GetComponent<UIButton>()"))
}

/// `button.SetValueChangedDelegate(del)` for a UIButton.
pub fn set_value_changed<B: UIButtonVirtual + ?Sized>(b: &Gc<B>, f: impl Fn(Option<Gc<dyn IUIObject>>) + 'static) {
    AutoSpriteControlBaseVirtual::set_value_changed_delegate(b.clone(), Some(Rc::new(f)));
}

/// `obj.transform.parent.gameObject` of an EZ GUI control.
pub fn ui_parent_go(obj: &Option<Gc<dyn IUIObject>>) -> Gc<GameObject> {
    let o = obj.clone().expect("NullReferenceException: IUIObject");
    let t = o.transform().expect("NullReferenceException: transform");
    t.parent().expect("NullReferenceException: transform.parent").game_object()
}

/// `UnityEngine.Object.DestroyObject(obj.transform.parent.gameObject)`.
pub fn destroy_ui_parent(obj: &Option<Gc<dyn IUIObject>>) {
    crate::engine::scene::destroy(&ui_parent_go(obj));
}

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

/// `Object.Instantiate(go) as GameObject`: prefab assets load a fresh copy, live objects are cloned.
pub fn instantiate(go: &Option<Gc<GameObject>>) -> Option<Gc<GameObject>> {
    let go = go.as_ref().expect("ArgumentException: The thing you want to instantiate is null.");
    if uc::prefab_of(go.addr()).is_some() { return uc::instantiate(go); }
    Some(crate::engine::scene::instantiate_live(go, None, None, false).0)
}

/// `Object.Instantiate(go, pos, rot) as GameObject`.
pub fn instantiate_at(go: &Option<Gc<GameObject>>, pos: Vec3, rot: crate::engine::Quat) -> Option<Gc<GameObject>> {
    let go = go.as_ref().expect("ArgumentException: The thing you want to instantiate is null.");
    if uc::prefab_of(go.addr()).is_some() { return uc::instantiate_at(go, pos, rot, None); }
    Some(crate::engine::scene::instantiate_live(go, None, Some((pos, rot)), false).0)
}

/// `transform.parent = p` (Unity keeps the world position).
pub fn set_parent(t: &Gc<Transform>, p: Option<&Gc<Transform>>) { crate::engine::scene::set_parent(t, p, true); }

/// `transform.eulerAngles = v`.
pub fn set_euler_angles(t: &Gc<Transform>, v: Vec3) { t.m().set_rotation(crate::engine::umath3::euler(v)); }
/// `transform.eulerAngles` (get).
pub fn euler_angles(t: &Gc<Transform>) -> Vec3 { crate::engine::umath3::euler_angles(t.rotation()) }
/// `transform.localEulerAngles = v`.
pub fn set_local_euler_angles(t: &Gc<Transform>, v: Vec3) { t.m().local_rotation = crate::engine::umath3::euler(v); }

/// `go.renderer.enabled = v` (MeshRenderer or SkinnedMeshRenderer).
pub fn set_renderer_enabled(go: &Gc<GameObject>, v: bool) {
    use crate::engine::render::MeshRenderer;
    use crate::engine::scene::CompSlot;
    if let Some(r) = go.get_component::<MeshRenderer>() { crate::engine::scene::set_enabled(&CompSlot::of(&r).c, v); return; }
    if let Some(r) = go.get_component::<crate::engine::skinning::SkinnedMeshRenderer>() { crate::engine::scene::set_enabled(&CompSlot::of(&r).c, v); return; }
    panic!("MissingComponentException: no renderer on '{}'", go.name)
}

/// `go.renderer.enabled` (get).
pub fn renderer_enabled(go: &Gc<GameObject>) -> bool {
    use crate::engine::render::MeshRenderer;
    if let Some(r) = go.get_component::<MeshRenderer>() { return r.base.enabled; }
    if let Some(r) = go.get_component::<crate::engine::skinning::SkinnedMeshRenderer>() { return r.base.enabled; }
    panic!("MissingComponentException: no renderer on '{}'", go.name)
}

/// `behaviour.enabled = v` for any component.
pub fn set_comp_enabled<T: crate::engine::scene::Component>(c: &Gc<T>, v: bool) {
    crate::engine::scene::set_enabled(&crate::engine::scene::CompSlot::of(c).c, v);
}

/// Unity 4 `gameObject.active = v`: sets the object only (activeSelf).
pub fn set_go_active(go: &Gc<GameObject>, v: bool) { crate::engine::scene::set_active(go, v); }

/// Unity 4 `gameObject.SetActiveRecursively(v)`: the object and every child.
pub fn set_active_recursively(go: &Gc<GameObject>, v: bool) {
    let kids: Vec<Gc<Transform>> = go.transform.children.iter().cloned().collect();
    for k in kids { set_active_recursively(&k.game_object(), v); }
    crate::engine::scene::set_active(go, v);
}

/// `Input.GetKeyDown(key)`: the host keyboard (PC; the Wii U has none). The callers are the developers'
/// isTestMode shortcuts (isTestMode is false in the shipped game).
pub fn get_key_down(key: &str) -> bool { crate::engine::input::get_key_down_named(key) }
/// `Screen.width` / `Screen.height`.
pub fn screen_width() -> i32 { crate::engine::render::screen_size().0 as i32 }
pub fn screen_height() -> i32 { crate::engine::render::screen_size().1 as i32 }

// ------------------------------------------------------------------ named coroutines

/// `StartCoroutine("name")` (engine named coroutines).
pub fn start_named(owner: &crate::engine::scene::Base, name: &'static str, fut: impl std::future::Future<Output = ()> + 'static) {
    crate::engine::coroutine::start_coroutine_named(owner, name, fut);
}

/// `StopCoroutine("name")`: every coroutine this behaviour started by that name.
pub fn stop_named(owner: &crate::engine::scene::Base, name: &'static str) {
    crate::engine::coroutine::stop_coroutine_named(owner, name);
}

// ------------------------------------------------------------------ SendMessage (MessageController)

/// `gameObject.SendMessage(msg.methodName, msg, SendMessageOptions.DontRequireReceiver)` (engine/messages.rs;
/// the `_X` receivers on HUD, PlaySceneController, BossController and WeaponController are registered in
/// btb1/messages.rs).
pub fn send_message(go: &Gc<GameObject>, msg: &Gc<dyn MessageVirtual>) {
    use crate::engine::messages::{send_message, SendMessageOptions};
    let name = msg.message().method_name.clone();
    send_message(go, &name, Some(msg.clone().into_any_rc()), SendMessageOptions::DontRequireReceiver);
}
// ------------------------------------------------------------------ text / parsing

/// `new StringReader(text)` + `ReadLine()` until null: lines split at "\r\n", "\r" or "\n" (.NET), no
/// trailing empty line after a final terminator.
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

/// .NET `string.Trim()` (Unicode whitespace).
pub fn trim(s: &str) -> String { s.trim().to_string() }

/// `Convert.ToInt32(string)` (null -> 0; FormatException on bad input).
pub fn convert_to_int32(s: &Option<String>) -> i32 {
    match s {
        None => 0,
        Some(s) => s.trim().parse::<i32>().unwrap_or_else(|_| panic!("FormatException: Input string was not in a correct format ('{s}')")),
    }
}

/// `int.Parse(string)` (FormatException on bad input).
pub fn int_parse(s: &str) -> i32 {
    s.trim().parse::<i32>().unwrap_or_else(|_| panic!("FormatException: Input string was not in a correct format ('{s}')"))
}

/// `float.Parse(string)` (FormatException on bad input).
pub fn float_parse(s: &str) -> f32 {
    crate::engine::clr::try_parse_f32(s.trim()).unwrap_or_else(|| panic!("FormatException: Input string was not in a correct format ('{s}')"))
}

/// `Convert.ToDouble(string)` (null -> 0; FormatException on bad input).
pub fn convert_to_double(s: &Option<String>) -> f64 {
    match s {
        None => 0.0,
        Some(s) => crate::engine::clr::try_parse_f64(s.trim()).unwrap_or_else(|| panic!("FormatException: Input string was not in a correct format ('{s}')")),
    }
}

/// `Convert.ToBoolean(string)` (null -> false; FormatException otherwise).
pub fn convert_to_boolean(s: &Option<String>) -> bool {
    match s {
        None => false,
        Some(s) => {
            let t = s.trim_matches(|c: char| c.is_whitespace() || c == '\0');
            if t.eq_ignore_ascii_case("True") { return true; }
            if t.eq_ignore_ascii_case("False") { return false; }
            panic!("FormatException: String was not recognized as a valid Boolean ('{s}')")
        }
    }
}

/// `int.TryParse(s, out v)`: (success, value; 0 on failure).
pub fn int_try_parse(s: &str) -> (bool, i32) {
    match s.trim().parse::<i32>() { Ok(v) => (true, v), Err(_) => (false, 0) }
}

/// `float.TryParse(s, out v)`: (success, value; 0 on failure).
pub fn float_try_parse(s: &str) -> (bool, f32) {
    match crate::engine::clr::try_parse_f32(s.trim()) { Some(v) => (true, v), None => (false, 0.0) }
}

/// `bool.TryParse(s, out v)`: (success, value; false on failure).
pub fn bool_try_parse(s: &str) -> (bool, bool) {
    let t = s.trim_matches(|c: char| c.is_whitespace() || c == '\0');
    if t.eq_ignore_ascii_case("True") { return (true, true); }
    if t.eq_ignore_ascii_case("False") { return (true, false); }
    (false, false)
}

/// C# `bool.ToString()`.
pub fn bool_str(b: bool) -> String { if b { "True".into() } else { "False".into() } }

/// C# `float` in string concatenation / `ToString()`.
pub fn f32_str(v: f32) -> String { crate::engine::clr::f32_to_string(v) }

/// C# `double` in string concatenation / `ToString()`.
pub fn f64_str(v: f64) -> String { crate::engine::clr::f64_to_string(v) }

/// `Enum.GetNames(typeof(E)).Length` for an enum with values 0..n-1 (`v` = `|i| E::from_i32(i) as i32`).
pub fn enum_count(v: fn(i32) -> i32) -> i32 {
    let mut n = 0;
    while v(n) == n { n += 1; }
    n
}

/// `(E)(int)GHUtility.GetEnum(typeof(E), s)` unboxing (GetEnum returns the boxed enum value).
pub fn unbox_enum<E: Copy + 'static>(o: &uc::Object) -> Option<E> {
    let a = o.as_ref()?;
    if let Some(e) = a.downcast_ref::<E>() { return Some(*e); }
    None
}

/// `array[i] = v` on a C# array allocated with a fixed length that the generated default left empty.
pub fn set_at<T: Default + Clone>(v: &mut Vec<T>, i: usize, x: T) {
    if v.len() <= i { v.resize(i + 1, T::default()); }
    v[i] = x;
}

/// `string.Substring(start, len)` on chars.
pub fn substring(s: &str, start: usize, len: usize) -> String { s.chars().skip(start).take(len).collect() }
/// `string.Substring(start)` on chars.
pub fn substring_from(s: &str, start: usize) -> String { s.chars().skip(start).collect() }
/// `string.Length`.
pub fn str_len(s: &str) -> usize { s.chars().count() }

// ------------------------------------------------------------------ Hashtable / MiniJSON results

/// `obj is Hashtable responseData` for a MiniJSON.jsonDecode result (uc::as_hashtable).
pub fn as_hashtable(o: &uc::Object) -> Option<Gc<uc::Hashtable>> { uc::as_hashtable(o) }

/// `hashtable[key]` (null when missing; NullReferenceException on a null table).
pub fn hashtable_get(h: &Option<Gc<uc::Hashtable>>, key: &str) -> uc::Object {
    let h = h.as_ref().expect("NullReferenceException: Hashtable");
    uc::Hashtable::get(h, key)
}

/// `obj.ToString()` for a value MiniJSON returns (string, double, bool, null). PORT: other objects print
/// their type name.
pub fn object_to_string(o: &uc::Object) -> String {
    let Some(a) = o.as_ref() else { panic!("NullReferenceException: object.ToString()") };
    if let Some(s) = a.downcast_ref::<String>() { return s.clone(); }
    if let Some(d) = a.downcast_ref::<f64>() { return f64_str(*d); }
    if let Some(f) = a.downcast_ref::<f32>() { return f32_str(*f); }
    if let Some(b) = a.downcast_ref::<bool>() { return bool_str(*b); }
    if let Some(i) = a.downcast_ref::<i32>() { return i.to_string(); }
    if as_hashtable(o).is_some() { return "System.Collections.Hashtable".into(); }
    "System.Object".into()
}

/// `string + obj` (null concatenates as "").
pub fn object_concat(o: &uc::Object) -> String { if o.is_none() { String::new() } else { object_to_string(o) } }

// ------------------------------------------------------------------ DateTime / TimeSpan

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
    // Native test runs only: env BTB_CLOCK_OFFSET_SECS moves the clock (daily reward / sale / crown tests).
    #[cfg(not(target_arch = "wasm32"))]
    let d = d + std::time::Duration::from_secs(std::env::var("BTB_CLOCK_OFFSET_SECS").ok().and_then(|s| s.parse().ok()).unwrap_or(0));
    uc::DateTime { ticks: UNIX_EPOCH_TICKS + d.as_secs() as i64 * TICKS_PER_SECOND + (d.subsec_nanos() / 100) as i64 }
}
/// `DateTime.MinValue`.
pub fn min_value() -> uc::DateTime { uc::DateTime { ticks: 0 } }
/// `dt.Date`.
pub fn date(t: uc::DateTime) -> uc::DateTime { uc::DateTime { ticks: t.ticks - t.ticks.rem_euclid(TICKS_PER_DAY) } }
/// `a - b` (DateTime).
pub fn dt_sub(a: uc::DateTime, b: uc::DateTime) -> uc::TimeSpan { uc::TimeSpan { ticks: a.ticks - b.ticks } }
/// `dt + ts`.
pub fn dt_add(a: uc::DateTime, b: uc::TimeSpan) -> uc::DateTime { uc::DateTime { ticks: a.ticks + b.ticks } }
/// `ts + ts`.
pub fn ts_add(a: uc::TimeSpan, b: uc::TimeSpan) -> uc::TimeSpan { uc::TimeSpan { ticks: a.ticks + b.ticks } }
/// `a > b`, `a < b` (DateTime).
pub fn dt_gt(a: uc::DateTime, b: uc::DateTime) -> bool { a.ticks > b.ticks }
pub fn dt_lt(a: uc::DateTime, b: uc::DateTime) -> bool { a.ticks < b.ticks }
/// `ts.TotalDays` / `TotalHours` / `TotalSeconds`.
pub fn total_days(t: uc::TimeSpan) -> f64 { t.ticks as f64 / TICKS_PER_DAY as f64 }
pub fn total_hours(t: uc::TimeSpan) -> f64 { t.ticks as f64 / (TICKS_PER_SECOND * 3600) as f64 }
pub fn total_seconds(t: uc::TimeSpan) -> f64 { t.ticks as f64 / TICKS_PER_SECOND as f64 }
/// `ts.Days` / `Hours` / `Minutes` / `Seconds`.
pub fn ts_days(t: uc::TimeSpan) -> i32 { (t.ticks / TICKS_PER_DAY) as i32 }
pub fn ts_hours(t: uc::TimeSpan) -> i32 { (t.ticks / (TICKS_PER_SECOND * 3600) % 24) as i32 }
pub fn ts_minutes(t: uc::TimeSpan) -> i32 { (t.ticks / (TICKS_PER_SECOND * 60) % 60) as i32 }
pub fn ts_seconds(t: uc::TimeSpan) -> i32 { (t.ticks / TICKS_PER_SECOND % 60) as i32 }

/// `TimeSpan.FromSeconds(double)` (Mono: whole milliseconds, Math.Round half to even).
pub fn ts_from_seconds(value: f64) -> uc::TimeSpan {
    let ms = value * (TICKS_PER_SECOND / TICKS_PER_MILLISECOND) as f64;
    let r = ms.round();
    let r = if (ms - ms.trunc()).abs() == 0.5 && (r as i64) % 2 != 0 { r - ms.signum() } else { r };
    uc::TimeSpan { ticks: (r as i64) * TICKS_PER_MILLISECOND }
}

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

/// `DateTime.ToString()`. PORT: Mono on the device used the invariant culture's general pattern
/// (`MM/dd/yyyy HH:mm:ss`).
pub fn dt_to_string(t: uc::DateTime) -> String {
    let (y, m, d, h, mi, se) = dt_parts(t);
    format!("{m:02}/{d:02}/{y:04} {h:02}:{mi:02}:{se:02}")
}

/// `DateTime.TryParse(s, out dt)` for the formats the game and its server use: `M/d/yyyy[ H:mm[:ss]][ +H:mm]`
/// and `yyyy-MM-dd[ HH:mm[:ss]]` (an offset converts to local time = UTC here). (false, MinValue) otherwise.
pub fn dt_try_parse(s: &str) -> (bool, uc::DateTime) {
    let fail = (false, min_value());
    let s = s.trim();
    if s.is_empty() { return fail; }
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
            let v: Vec<&str> = p.split(':').collect();
            let h = v.first().and_then(|x| x.parse::<i64>().ok());
            let mi = v.get(1).and_then(|x| x.parse::<i64>().ok());
            let se = v.get(2).map(|x| x.parse::<f64>().ok()).unwrap_or(Some(0.0));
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

/// `DateTime.TryParse(s, out field)`: writes the result (MinValue on failure) like the C# out parameter.
pub fn dt_try_parse_into(s: &str, out: &mut uc::DateTime) -> bool {
    let (ok, v) = dt_try_parse(s);
    *out = v;
    ok
}

// ------------------------------------------------------------------ System / SystemInfo

/// `new SHA1CryptoServiceProvider().ComputeHash(bytes)` (engine/dotnet.rs).
pub fn sha1(data: &[u8]) -> [u8; 20] { crate::engine::dotnet::sha1(data) }
/// `NetworkInterface.GetAllNetworkInterfaces()` as (name, physical address string). PORT: the WASI core has no
/// network interfaces, so the list is empty (the game then uses its own fallbacks).
pub fn network_interfaces() -> Vec<(String, String)> { Vec::new() }

/// `SystemInfo.operatingSystem` / `deviceModel` / `deviceName` / `deviceType` / `deviceUniqueIdentifier`
/// (engine/application.rs SystemInfo).
pub fn system_info_operating_system() -> String { crate::engine::application::SystemInfo::operating_system() }
pub fn system_info_device_model() -> String { crate::engine::application::SystemInfo::device_model() }
pub fn system_info_device_name() -> String { crate::engine::application::SystemInfo::device_name() }
pub fn system_info_device_type() -> String { crate::engine::application::SystemInfo::device_type() }
pub fn system_info_device_unique_identifier() -> String { crate::engine::application::SystemInfo::device_unique_identifier() }// ------------------------------------------------------------------ GHTouchableScene base bodies

use crate::btb1::assembly_c_sharp::gh_touchable_scene::{GHTouchableScene, GHTouchableSceneVirtual};

/// GHTouchableScene.Start (the base body; PlaySceneController.Start calls `base.Start()`, and a Rust trait
/// default cannot be called from its override). Same C# as gh_touchable_scene.rs:
///     touchBeganPositions = new Vector3[maxFingers + 1]; previousTouchPositions = ...; holdTimer = ...;
///     isHolding = ...; for (...) { holdTimer[i] = 0f; isHolding[i] = false; } if (Application.isEditor) ENABLE_MOUSE = true;
pub fn gts_base_start<T: GHTouchableSceneVirtual + ?Sized>(this: &Gc<T>) {
    let s = this.m().gh_touchable_scene_mut();
    let n = (s.max_fingers + 1).max(0) as usize;
    s.touch_began_positions = vec![Vec3::ZERO; n];
    s.previous_touch_positions = vec![Vec3::ZERO; n];
    s.hold_timer = vec![0.0; n];
    s.is_holding = vec![false; n];
    for i in 0..n {
        s.hold_timer[i] = 0.0;
        s.is_holding[i] = false;
    }
    if crate::engine::application::is_editor() {
        s.enable_mouse = true;
    }
}

/// GHTouchableScene.Update (the base body, see `gts_base_start`):
///     touchesUpdate(); if (prevPositionTimer >= 0f) prevPositionTimer -= Time.deltaTime;
///     for (...) if (holdTimer[i] >= 0f) holdTimer[i] -= Time.deltaTime;
pub fn gts_base_update<T: GHTouchableSceneVirtual + ?Sized>(this: &Gc<T>) {
    GHTouchableScene::touches_update(this);
    let s = this.m().gh_touchable_scene_mut();
    if s.prev_position_timer >= 0.0 {
        s.prev_position_timer -= crate::engine::time::delta_time();
    }
    for i in 0..(s.max_fingers + 1).max(0) as usize {
        if s.hold_timer[i] >= 0.0 {
            s.hold_timer[i] -= crate::engine::time::delta_time();
        }
    }
}

/// `Input.acceleration` (engine/input.rs; zero on a host without an accelerometer, which makes
/// PlaySceneController's tilt gravity point straight down).
pub fn input_acceleration() -> Vec3 { crate::engine::input::acceleration() }

/// `Physics.Raycast(ray, out hitInfo, distance, layerMask)`.
pub fn physics_raycast(origin: Vec3, dir: Vec3, distance: f32, layer_mask: i32) -> Option<crate::engine::physics::RaycastHit> {
    crate::engine::physics::raycast(origin, dir, distance, layer_mask, crate::engine::physics::QueryTriggerInteraction::UseGlobal)
}

/// `(bool)component` / `component != null` for a trait-object component.
pub fn dyn_alive<T: ?Sized>(c: &Option<Gc<T>>, base: impl Fn(&Gc<T>) -> bool) -> bool {
    match c { None => false, Some(c) => !base(c) }
}
// ------------------------------------------------------------------ PlaySceneController component lookups

use crate::btb1::assembly_c_sharp::gh_draggable_object::{GHDraggableObject, GHDraggableObjectVirtual};

/// `GetComponent<GHDraggableObject>()` (the class or any subclass; first live one).
pub fn get_draggable(go: &Gc<GameObject>) -> Option<Gc<dyn GHDraggableObjectVirtual>> {
    for s in go.comps.iter() {
        if s.c.base().is_destroyed() { continue; }
        if let Some(d) = GHDraggableObject::dyn_from_slot(s) { return Some(d); }
    }
    None
}

/// `GetComponent<OfficeWeaponScript>()` (the class or any subclass; first live one).
pub fn get_office_weapon(go: &Gc<GameObject>) -> Option<Gc<dyn crate::btb1::assembly_c_sharp::office_weapon_script::OfficeWeaponScriptVirtual>> {
    use crate::btb1::assembly_c_sharp::office_weapon_script::OfficeWeaponScript;
    for s in go.comps.iter() {
        if s.c.base().is_destroyed() { continue; }
        if let Some(d) = OfficeWeaponScript::dyn_from_slot(s) { return Some(d); }
    }
    None
}

/// `GetComponent<BodyPart>()` (the class or any subclass; first live one).
pub fn get_body_part(go: &Gc<GameObject>) -> Option<Gc<dyn crate::btb1::assembly_c_sharp::body_part::BodyPartVirtual>> {
    use crate::btb1::assembly_c_sharp::body_part::BodyPart;
    for s in go.comps.iter() {
        if s.c.base().is_destroyed() { continue; }
        if let Some(d) = BodyPart::dyn_from_slot(s) { return Some(d); }
    }
    None
}

/// `(bool)draggable` / `draggable != null` (Unity null for destroyed components).
pub fn drag_alive(d: &Option<Gc<dyn GHDraggableObjectVirtual>>) -> bool {
    match d { None => false, Some(d) => !d.gh_draggable_object().base.is_destroyed() }
}

/// `draggable.gameObject`.
pub fn drag_go(d: &Option<Gc<dyn GHDraggableObjectVirtual>>) -> Gc<GameObject> {
    d.as_ref().expect("NullReferenceException: GHDraggableObject").gh_draggable_object().base.game_object()
}

/// `draggable.tag` (the GameObject's tag).
pub fn drag_tag(d: &Option<Gc<dyn GHDraggableObjectVirtual>>) -> String {
    drag_go(d).tag.clone()
}

/// `(float)obj` unboxing.
pub fn unbox_f32(o: &uc::Object) -> Option<f32> {
    o.as_ref().and_then(|r| r.downcast_ref::<f32>().copied())
}
// ------------------------------------------------------------------ HUD: System.Collections.Hashtable in EZ GUI `data`

/// `new Hashtable()` as an object for `control.Data` (a uc::Hashtable boxed by reference: all holders see the
/// same entries).
pub fn ht_new() -> uc::Object { uc::box_hashtable(Some(Gc::new(uc::Hashtable::new()))) }

fn ht_ref(o: &uc::Object) -> Gc<uc::Hashtable> {
    if o.is_none() { panic!("NullReferenceException: Hashtable"); }
    uc::as_hashtable(o).expect("InvalidCastException: Hashtable")
}

/// `hashtable[key] = value` (also `Add`; the HUD never adds a key twice).
pub fn ht_set(o: &uc::Object, key: &str, value: uc::Object) {
    ht_ref(o).m().set(key, value);
}

/// `hashtable[key]` (null when missing).
pub fn ht_get(o: &uc::Object, key: &str) -> uc::Object {
    uc::Hashtable::get(&ht_ref(o), key)
}

/// Box a value as `object`.
pub fn boxed<T: 'static>(v: T) -> uc::Object { Some(Rc::new(v) as Rc<dyn std::any::Any>) }

/// `Convert.ToBoolean(object)`: null is false, a bool is itself, anything else throws.
pub fn obj_to_bool(o: &uc::Object) -> bool {
    match o {
        None => false,
        Some(r) => *r.downcast_ref::<bool>().expect("InvalidCastException: Convert.ToBoolean"),
    }
}

/// `obj as string` (null when not a string).
pub fn obj_as_string(o: &uc::Object) -> Option<String> {
    o.as_ref().and_then(|r| r.downcast_ref::<String>().cloned())
}

/// `(Color)obj` unboxing.
pub fn obj_to_color(o: &uc::Object) -> crate::engine::Vec4 {
    *o.as_ref().expect("NullReferenceException: (Color)").downcast_ref::<crate::engine::Vec4>().expect("InvalidCastException: Color")
}

/// `(T)obj` for a reference type stored as `Gc<T>`.
pub fn obj_to_gc<T: 'static>(o: &uc::Object) -> Option<Gc<T>> {
    o.as_ref().map(|r| r.downcast_ref::<Gc<T>>().expect("InvalidCastException").clone())
}

/// UIButton `Data` / `data` (the same field).
pub fn btn_data<B: UIButtonVirtual + ?Sized>(b: &Gc<B>) -> uc::Object {
    crate::btb1::assembly_c_sharp::auto_sprite_control_base::AutoSpriteControlBase::data(b)
}

/// UIButton `Data = value`.
pub fn btn_set_data<B: UIButtonVirtual + ?Sized>(b: &Gc<B>, v: uc::Object) {
    crate::btb1::assembly_c_sharp::auto_sprite_control_base::AutoSpriteControlBase::set_data(b, v)
}

/// UIButton `Color`.
pub fn btn_color<B: UIButtonVirtual + ?Sized>(b: &Gc<B>) -> crate::engine::Vec4 {
    crate::btb1::assembly_c_sharp::sprite_root::SpriteRoot::color(b)
}

/// UIButton `Color = value`.
pub fn btn_set_color<B: UIButtonVirtual + ?Sized>(b: &Gc<B>, v: crate::engine::Vec4) {
    crate::btb1::assembly_c_sharp::sprite_root::SpriteRoot::set_color_1(b, v)
}

/// `go.GetComponent<UIButton>()` (must exist).
pub fn go_button(go: &Gc<GameObject>) -> Gc<dyn UIButtonVirtual> {
    go.get_component_iface::<dyn crate::btb1::assembly_c_sharp::ui_button::UIButtonVirtual>().expect("NullReferenceException: UIButton")
}

/// `(UIButton)Object.Instantiate(button)` for a live `UIButton` reference (the object may be a subclass):
/// clones the button's GameObject and returns the clone's matching component.
pub fn instantiate_live_button(c: &Gc<dyn UIButtonVirtual>) -> Option<Gc<dyn UIButtonVirtual>> {
    let (_, map) = crate::engine::scene::instantiate_live(&sr_go(c), None, None, false);
    map.slot_at(c.addr()).and_then(|s| UIButton::dyn_from_slot(&s))
}

/// `transform.FindChild(name)` then `GetComponent<T>()`.
pub fn child_comp<T: crate::engine::scene::Component>(t: &Gc<Transform>, name: &str) -> Option<Gc<T>> {
    find_child(t, name).and_then(|c| c.game_object().get_component::<T>())
}

/// `transform.parent` (must exist).
pub fn parent_of(go: &Gc<GameObject>) -> Gc<Transform> {
    go.transform.parent().expect("NullReferenceException: transform.parent")
}

/// `new GameObject(name).AddComponent<UIListItemContainer>()`.
pub fn new_list_item_container(name: &str) -> Gc<crate::btb1::assembly_c_sharp::ui_list_item_container::UIListItemContainer> {
    let go = GameObject::new(name);
    crate::engine::scene::add_component(&go, crate::btb1::assembly_c_sharp::ui_list_item_container::UIListItemContainer::default())
}

/// `gameObject.AddComponent<SphereCollider>()`: Unity fits a new SphereCollider to the mesh bounds
/// (compat_p1's fit; defaults (0, 0.5) without a mesh).
pub fn add_sphere_collider(go: &Gc<GameObject>) {
    crate::btb1::compat_p1::add_sphere_collider(go);
}
/// `control.transform` for any EZ GUI sprite control (also trait objects).
pub fn sr_t<T: crate::btb1::assembly_c_sharp::sprite_root::SpriteRootVirtual + ?Sized>(c: &Gc<T>) -> Gc<Transform> {
    c.sprite_root().base.transform()
}

/// `control.gameObject` for any EZ GUI sprite control (also trait objects).
pub fn sr_go<T: crate::btb1::assembly_c_sharp::sprite_root::SpriteRootVirtual + ?Sized>(c: &Gc<T>) -> Gc<GameObject> {
    c.sprite_root().base.game_object()
}

/// `(int)x` for a float (C# truncation toward zero, saturating like the CLR on x86 for NaN -> int.MinValue).
pub fn f2i(x: f32) -> i32 {
    if x.is_nan() { i32::MIN } else { x as i32 }
}
/// `(WeaponType)i` as a dictionary key: `from_i32` maps an undefined value to the default variant, which would
/// wrongly hit a real key, so an undefined value is `None` here (C#: a key that is never present).
pub fn weapon_type_of(i: i32) -> Option<crate::btb1::assembly_c_sharp::weapon_type::WeaponType> {
    let w = crate::btb1::assembly_c_sharp::weapon_type::WeaponType::from_i32(i);
    if w as i32 == i { Some(w) } else { None }
}

/// `(StoreItem)i` as a key (see `weapon_type_of`).
pub fn store_item_of(i: i32) -> Option<crate::btb1::assembly_c_sharp::store_item::StoreItem> {
    let w = crate::btb1::assembly_c_sharp::store_item::StoreItem::from_i32(i);
    if w as i32 == i { Some(w) } else { None }
}

/// `(int)(float)` written by C# as `(int)(a - b)` then `.ToString()`.
pub fn i_str(v: i32) -> String { v.to_string() }

/// `Color.cyan`.
pub const COLOR_CYAN: crate::engine::Vec4 = crate::engine::Vec4::new(0.0, 1.0, 1.0, 1.0);

/// `go.transform.parent.FindChild(name)` (parent must exist).
pub fn sibling(go: &Gc<GameObject>, name: &str) -> Option<Gc<Transform>> {
    find_child(&parent_of(go), name)
}