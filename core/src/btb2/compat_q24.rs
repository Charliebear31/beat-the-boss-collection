//! Helpers for the q24 (sdk) ports: AdsHandler, IAPHandler, IAPPromotionPanelScript, TapjoyEvent,
//! TapjoyEventRequest, TapjoyPlugin, TapjoyPluginAndroid, TapjoySample. Things that exist nowhere else in btb2:
//! - C# event / delegate subscription by method group (`X.evt += Handler; X.evt -= Handler;`) over the
//!   generated `Vec<Rc<dyn Fn..>>` event fields and `Option<Rc<dyn Fn..>>` delegate types;
//! - the Tapjoy Java plugin's `UnitySendMessage(handlerClass, method, msg)` failure callbacks;
//! - DateTime / TimeSpan arithmetic, int/float parsing, Guid.NewGuid, WWW.EscapeURL;
//! - reading MiniJSON results (Dictionary<string, object>, Hashtable) as objects.

use std::any::Any;
use std::cell::RefCell;
use std::collections::HashMap;
use std::rc::{Rc, Weak};

use crate::btb2::unity_compat as uc;
use crate::engine::scene::GameObject;
use crate::engine::Gc;

// ------------------------------------------------------------------ method-group delegates

thread_local! {
    /// (target object address, method name) -> the delegate made for it (`Box<Rc<D>>`).
    static HANDLERS: RefCell<HashMap<(usize, &'static str), Box<dyn Any>>> = RefCell::new(HashMap::new());
}

/// `new SomeDelegate(target.Method)`: C# delegates compare equal by target + method, so the port makes one
/// closure per (target, method) and hands out the same `Rc` each time (so `-=` / Delegate.Remove find it).
pub fn handler<D: ?Sized + 'static>(target: usize, method: &'static str, make: impl FnOnce() -> Rc<D>) -> Rc<D> {
    if let Some(h) = HANDLERS.with(|m| m.borrow().get(&(target, method)).and_then(|b| b.downcast_ref::<Rc<D>>().cloned())) {
        return h;
    }
    let h = make();
    HANDLERS.with(|m| m.borrow_mut().insert((target, method), Box::new(h.clone()) as Box<dyn Any>));
    h
}

fn rc_addr<D: ?Sized>(d: &Rc<D>) -> usize { Rc::as_ptr(d) as *const u8 as usize }

/// `evt += h` on an event stored as its invocation list.
pub fn event_add<D: ?Sized>(list: &mut Vec<Rc<D>>, h: Rc<D>) { list.push(h); }

/// `evt -= h`: removes the last occurrence of `h` (Delegate.Remove semantics).
pub fn event_remove<D: ?Sized>(list: &mut Vec<Rc<D>>, h: &Rc<D>) {
    if let Some(i) = list.iter().rposition(|x| rc_addr(x) == rc_addr(h)) {
        list.remove(i);
    }
}

thread_local! {
    /// Combined delegate (by address) -> `Box<(Weak<D>, Vec<Rc<D>>)>` (its invocation list).
    static MULTICAST: RefCell<HashMap<usize, Box<dyn Any>>> = RefCell::new(HashMap::new());
}

/// The invocation list of a delegate: the parts of one combined here, else itself.
fn delegate_parts<D: ?Sized + 'static>(d: &Rc<D>) -> Vec<Rc<D>> {
    let a = rc_addr(d);
    let found = MULTICAST.with(|m| {
        let mut m = m.borrow_mut();
        let mut stale = false;
        let r = match m.get(&a).and_then(|b| b.downcast_ref::<(Weak<D>, Vec<Rc<D>>)>()) {
            Some((w, v)) => match w.upgrade() {
                Some(live) if Rc::ptr_eq(&live, d) => Some(v.clone()),
                _ => { stale = true; None }
            },
            None => None,
        };
        if stale { m.remove(&a); }
        r
    });
    found.unwrap_or_else(|| vec![d.clone()])
}

fn delegate_from_parts<D: ?Sized + 'static>(v: Vec<Rc<D>>, make: fn(Vec<Rc<D>>) -> Rc<D>) -> Option<Rc<D>> {
    match v.len() {
        0 => None,
        1 => v.into_iter().next(),
        _ => {
            let c = make(v.clone());
            let w = Rc::downgrade(&c);
            MULTICAST.with(|m| m.borrow_mut().insert(rc_addr(&c), Box::new((w, v)) as Box<dyn Any>));
            Some(c)
        }
    }
}

/// `Delegate.Combine(a, b)`; `make` builds the delegate that calls a list in order.
/// PORT: a delegate combined by another job's helper is one opaque entry here (it is still called).
pub fn delegate_combine<D: ?Sized + 'static>(a: Option<Rc<D>>, b: Option<Rc<D>>, make: fn(Vec<Rc<D>>) -> Rc<D>) -> Option<Rc<D>> {
    match (a, b) {
        (None, b) => b,
        (a, None) => a,
        (Some(a), Some(b)) => {
            let mut v = delegate_parts(&a);
            v.extend(delegate_parts(&b));
            delegate_from_parts(v, make)
        }
    }
}

/// `Delegate.Remove(source, value)`: removes the last occurrence of value's invocation list from source's.
pub fn delegate_remove<D: ?Sized + 'static>(source: Option<Rc<D>>, value: Option<Rc<D>>, make: fn(Vec<Rc<D>>) -> Rc<D>) -> Option<Rc<D>> {
    let (s, v) = match (source, value) {
        (None, _) => return None,
        (s, None) => return s,
        (Some(s), Some(v)) => (s, v),
    };
    let sl = delegate_parts(&s);
    let vl = delegate_parts(&v);
    if vl.len() > sl.len() { return Some(s); }
    let mut i = sl.len() - vl.len() + 1;
    while i > 0 {
        i -= 1;
        if (0..vl.len()).all(|k| rc_addr(&sl[i + k]) == rc_addr(&vl[k])) {
            let mut out: Vec<Rc<D>> = sl[..i].to_vec();
            out.extend_from_slice(&sl[i + vl.len()..]);
            return delegate_from_parts(out, make);
        }
    }
    Some(s)
}

/// Invocation-list builder for `GameModel.ChangedLanguageDelegate` (`Fn(Language)`).
pub fn make_language_delegate(
    l: Vec<Rc<dyn Fn(crate::btb2::assembly_c_sharp::language::Language)>>,
) -> Rc<dyn Fn(crate::btb2::assembly_c_sharp::language::Language)> {
    Rc::new(move |x| { for f in &l { f(x); } })
}

/// Invocation-list builder for the PanelScript button delegates (`Fn(PanelScript)`).
pub type PanelFn = dyn Fn(Option<Gc<dyn crate::btb2::assembly_c_sharp::panel_script::PanelScriptVirtual>>);
pub fn make_panel_delegate(l: Vec<Rc<PanelFn>>) -> Rc<PanelFn> {
    Rc::new(move |p| { for f in &l { f(p.clone()); } })
}

// ------------------------------------------------------------------ GameObject helpers

/// `go.GetComponent<PanelScript>()` (PanelScript or a subclass).
pub fn get_panel_script(go: &Gc<GameObject>) -> Option<Gc<dyn crate::btb2::assembly_c_sharp::panel_script::PanelScriptVirtual>> {
    use crate::btb2::assembly_c_sharp::panel_script::PanelScript;
    go.comps.iter().filter(|s| !s.c.base().destroyed).find_map(|s| PanelScript::dyn_from_slot(s))
}

/// `Resources.Load(path) as GameObject` (the prefab asset's root; null when missing).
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

// ------------------------------------------------------------------ Tapjoy Java plugin callbacks

thread_local! {
    /// The Tapjoy Java plugin's handler object (`TapjoyConnect.setHandlerClass`).
    static TAPJOY_HANDLER: RefCell<String> = RefCell::new(String::new());
}

/// `TapjoyConnect.CallStatic("setHandlerClass", handlerName)`: the object the plugin messages.
pub fn tapjoy_set_handler(name: &str) { TAPJOY_HANDLER.with(|h| *h.borrow_mut() = name.to_string()); }

/// The Tapjoy Java plugin's `UnitySendMessage(handlerClass, method, msg)` (here: only its "failed / not
/// available" callbacks, the SDK being absent). Delivered like SendMessage(DontRequireReceiver) to the handler
/// object; when the by-name registry (btb2/messages.rs, another job) has no receiver for it, the receivers the
/// game's Tapjoy handlers define are called directly (TapjoyPlugin's callbacks, AdsHandler.TapPointsLoaded/Spent).
/// PORT: the plugin delivers on the next frame; here it is delivered at once.
pub fn tapjoy_send_message(method: &str, msg: &str) {
    use crate::engine::messages::{send_message, SendMessageOptions};
    let handler = TAPJOY_HANDLER.with(|h| h.borrow().clone());
    if handler.is_empty() {
        return;
    }
    let Some(go) = crate::engine::scene::find(&handler) else {
        crate::error!("SendMessage: object {handler} not found!");
        return;
    };
    if send_message(&go, method, Some(Rc::new(msg.to_string())), SendMessageOptions::DontRequireReceiver) {
        return;
    }
    use crate::btb2::assembly_c_sharp::ads_handler::AdsHandler;
    use crate::btb2::assembly_c_sharp::tapjoy_plugin::TapjoyPlugin;
    for a in go.get_components::<AdsHandler>() {
        match method {
            "TapPointsLoaded" => a.tap_points_loaded(msg),
            "TapPointsSpent" => a.tap_points_spent(msg),
            _ => {}
        }
    }
    for t in go.get_components::<TapjoyPlugin>() {
        match method {
            "TapjoyConnectSuccess" => t.tapjoy_connect_success(msg),
            "TapjoyConnectFail" => t.tapjoy_connect_fail(msg),
            "TapPointsLoaded" => t.tap_points_loaded(msg),
            "TapPointsLoadedError" => t.tap_points_loaded_error(msg),
            "TapPointsSpent" => t.tap_points_spent(msg),
            "TapPointsSpendError" => t.tap_points_spend_error(msg),
            "TapPointsAwarded" => t.tap_points_awarded(msg),
            "TapPointsAwardError" => t.tap_points_award_error(msg),
            "CurrencyEarned" => t.currency_earned(msg),
            "FullScreenAdLoaded" => t.full_screen_ad_loaded(msg),
            "FullScreenAdError" => t.full_screen_ad_error(msg),
            "DisplayAdLoaded" => t.display_ad_loaded(msg),
            "DisplayAdError" => t.display_ad_error(msg),
            "VideoAdStart" => t.video_ad_start(msg),
            "VideoAdError" => t.video_ad_error(msg),
            "VideoAdComplete" => t.video_ad_complete(msg),
            "ShowOffersError" => t.show_offers_error(msg),
            "ViewOpened" => t.view_opened(msg),
            "ViewClosed" => t.view_closed(msg),
            "SendEventCompleteWithContent" => t.send_event_complete_with_content(msg),
            "SendEventComplete" => t.send_event_complete(msg),
            "ContentIsReady" => t.content_is_ready(msg),
            "SendEventFail" => t.send_event_fail(msg),
            "ContentDidAppear" => t.content_did_appear(msg),
            "ContentDidDisappear" => t.content_did_disappear(msg),
            "DidRequestAction" => t.did_request_action(msg),
            _ => {}
        }
    }
}

// ------------------------------------------------------------------ UnityEngine.RuntimePlatform

/// The `RuntimePlatform` values the q24 classes compare `Application.platform` with.
#[allow(non_snake_case)]
pub mod RuntimePlatform {
    pub const IPhonePlayer: i32 = 8;
    pub const Android: i32 = 11;
}

// ------------------------------------------------------------------ parsing / formatting

/// `int.Parse(string)` (FormatException on bad input).
pub fn int_parse(s: &str) -> i32 {
    s.trim().parse::<i32>().unwrap_or_else(|_| panic!("FormatException: Input string was not in a correct format ('{s}')"))
}

/// `int.TryParse(string, out result)`: result 0 when it fails.
pub fn int_try_parse(s: &str, result: &mut i32) -> bool {
    match s.trim().parse::<i32>() {
        Ok(v) => { *result = v; true }
        Err(_) => { *result = 0; false }
    }
}

/// `float.TryParse(string, out result)`: result 0 when it fails (null fails too).
pub fn float_try_parse(s: &str, result: &mut f32) -> bool {
    match crate::engine::clr::try_parse_f32(s.trim()) {
        Some(v) => { *result = v; true }
        None => { *result = 0.0; false }
    }
}

/// `Convert.ToInt32(string)` (FormatException on bad input).
pub fn convert_to_int32(s: &str) -> i32 {
    s.trim().parse::<i32>().unwrap_or_else(|_| panic!("FormatException: Input string was not in a correct format ('{s}')"))
}

/// `bool.ToString()`.
pub fn bool_str(b: bool) -> String { if b { "True".into() } else { "False".into() } }

/// `float.ToString()` / `string + float`.
pub fn f32_str(v: f32) -> String { crate::engine::clr::f32_to_string(v) }
/// `double.ToString()` / `string + double`.
pub fn f64_str(v: f64) -> String { crate::engine::clr::f64_to_string(v) }

/// `WWW.EscapeURL(s)` (Unity's WWWTranscoder.URLEncode over UTF-8: space -> '+', the URL-forbidden ASCII
/// characters, controls and non-ASCII bytes -> %XX).
pub fn www_escape_url(s: &str) -> String {
    const FORBIDDEN: &[u8] = b"@&;:<>=?\"'/\\!#%+$,{}|^[]`";
    let mut o = String::with_capacity(s.len());
    for &b in s.as_bytes() {
        if b == b' ' {
            o.push('+');
        } else if b < 32 || b > 126 || FORBIDDEN.contains(&b) {
            o.push_str(&format!("%{:02x}", b));
        } else {
            o.push(b as char);
        }
    }
    o
}

thread_local! {
    static GUID_COUNTER: core::cell::Cell<u64> = const { core::cell::Cell::new(0) };
}

/// `Guid.NewGuid().ToString()` (random version-4 GUID, "xxxxxxxx-xxxx-4xxx-yxxx-xxxxxxxxxxxx").
/// PORT: made from the clock and a counter through SHA-1, not UnityEngine.Random, so the game's random
/// sequence is untouched.
pub fn new_guid_string() -> String {
    let n = GUID_COUNTER.with(|c| { let v = c.get() + 1; c.set(v); v });
    let d = std::time::SystemTime::now().duration_since(std::time::UNIX_EPOCH).unwrap_or_default();
    let seed = format!("{}:{}:{}", d.as_secs(), d.subsec_nanos(), n);
    let mut h = crate::engine::dotnet::sha1(seed.as_bytes());
    h[6] = (h[6] & 0x0f) | 0x40;
    h[8] = (h[8] & 0x3f) | 0x80;
    let x: Vec<String> = h[..16].iter().map(|b| format!("{b:02x}")).collect();
    format!("{}-{}-{}-{}-{}", x[0..4].concat(), x[4..6].concat(), x[6..8].concat(), x[8..10].concat(), x[10..16].concat())
}

// ------------------------------------------------------------------ DateTime / TimeSpan

pub const TICKS_PER_MILLISECOND: i64 = 10_000;
pub const TICKS_PER_SECOND: i64 = 10_000_000;
pub const TICKS_PER_DAY: i64 = TICKS_PER_SECOND * 86_400;
/// Ticks from 0001-01-01 to 1970-01-01.
const UNIX_EPOCH_TICKS: i64 = 621_355_968_000_000_000;

/// `DateTime.Now`: local time (UTC wall clock + the offset the host passes in).
pub fn now() -> uc::DateTime {
    let d = std::time::SystemTime::now().duration_since(std::time::UNIX_EPOCH).unwrap_or_default();
    uc::DateTime { ticks: UNIX_EPOCH_TICKS + d.as_secs() as i64 * TICKS_PER_SECOND + (d.subsec_nanos() / 100) as i64 + crate::engine::time::utc_offset_ticks() }
}
/// `dt.Date`.
pub fn date(t: uc::DateTime) -> uc::DateTime { uc::DateTime { ticks: t.ticks - t.ticks.rem_euclid(TICKS_PER_DAY) } }
/// `dt.ToLocalTime()`: adds the device's UTC offset (see `now`).
pub fn to_local_time(t: uc::DateTime) -> uc::DateTime { uc::DateTime { ticks: t.ticks + crate::engine::time::utc_offset_ticks() } }
/// `a - b` (DateTime).
pub fn dt_sub(a: uc::DateTime, b: uc::DateTime) -> uc::TimeSpan { uc::TimeSpan { ticks: a.ticks - b.ticks } }
/// `ts + ts`.
pub fn ts_add(a: uc::TimeSpan, b: uc::TimeSpan) -> uc::TimeSpan { uc::TimeSpan { ticks: a.ticks + b.ticks } }
/// `a > b` (DateTime).
pub fn dt_gt(a: uc::DateTime, b: uc::DateTime) -> bool { a.ticks > b.ticks }
/// `ts.TotalDays` / `TotalSeconds`.
pub fn total_days(t: uc::TimeSpan) -> f64 { t.ticks as f64 / TICKS_PER_DAY as f64 }
pub fn total_seconds(t: uc::TimeSpan) -> f64 { t.ticks as f64 / TICKS_PER_SECOND as f64 }
/// `ts.Days`.
pub fn ts_days(t: uc::TimeSpan) -> i32 { (t.ticks / TICKS_PER_DAY) as i32 }

/// `TimeSpan.FromSeconds(double)` / `FromHours(double)` (Mono: whole milliseconds, Math.Round half to even).
fn ts_interval(value: f64, scale_ms: f64) -> uc::TimeSpan {
    let ms = value * scale_ms;
    let r = ms.round();
    let r = if (ms - ms.trunc()).abs() == 0.5 && (r as i64) % 2 != 0 { r - ms.signum() } else { r };
    uc::TimeSpan { ticks: (r as i64) * TICKS_PER_MILLISECOND }
}
pub fn ts_from_seconds(value: f64) -> uc::TimeSpan { ts_interval(value, 1000.0) }
pub fn ts_from_hours(value: f64) -> uc::TimeSpan { ts_interval(value, 3_600_000.0) }

// ------------------------------------------------------------------ JSON results

/// `Json.Deserialize(text) as Dictionary<string, object>` (MiniJSON). The dictionary may be boxed as a
/// plain `Rc<Dictionary>` or a `Gc<Dictionary>` (reference type); both are accepted.
pub fn as_dictionary(o: &uc::Object) -> Option<uc::Dictionary<String, uc::Object>> {
    let a = o.as_ref()?;
    if let Some(d) = a.downcast_ref::<uc::Dictionary<String, uc::Object>>() { return Some(d.clone()); }
    if let Some(g) = Gc::<uc::Dictionary<String, uc::Object>>::from_any(a) { return Some((*g).clone()); }
    None
}

/// `MiniJSONOld.jsonDecode(text) as Hashtable`.
pub fn as_hashtable(o: &uc::Object) -> Option<Gc<uc::Hashtable>> {
    crate::btb2::compat_q23::as_hashtable(o)
}

/// `hashtable.Keys` (as strings), in insertion order. The tables are compat_q23's (MiniJSONOld fills them there).
// (These two read as an empty table before 2026-12-11, so IAPHandler.VerifyIAPReceipt threw on "orderId" and a
// bank purchase faded the screen and gave nothing.)
pub fn hashtable_keys(h: &Gc<uc::Hashtable>) -> Vec<String> {
    crate::btb2::compat_q23::ht_entries(h).iter().map(|(k, _)| crate::btb2::compat_q23::obj_to_string(k)).collect()
}

/// `hashtable[key]` (null when missing).
pub fn hashtable_get(h: &Gc<uc::Hashtable>, key: &str) -> uc::Object {
    crate::btb2::compat_q23::ht_get_str(h, key)
}

/// `obj.ToString()` for a JSON value (string, number, bool; null -> NullReferenceException like C#).
pub fn object_to_string(o: &uc::Object) -> String {
    let a = o.as_ref().expect("NullReferenceException: object.ToString()");
    if let Some(s) = a.downcast_ref::<String>() { return s.clone(); }
    if let Some(d) = a.downcast_ref::<f64>() { return f64_str(*d); }
    if let Some(f) = a.downcast_ref::<f32>() { return f32_str(*f); }
    if let Some(i) = a.downcast_ref::<i64>() { return i.to_string(); }
    if let Some(i) = a.downcast_ref::<i32>() { return i.to_string(); }
    if let Some(b) = a.downcast_ref::<bool>() { return bool_str(*b); }
    if Gc::<uc::Hashtable>::from_any(a).is_some() { return "System.Collections.Hashtable".into(); }
    "System.Object".into()
}

/// `(int)obj` unboxing an int (InvalidCastException otherwise; null -> NullReferenceException).
pub fn unbox_i32(o: &uc::Object) -> i32 {
    let a = o.as_ref().expect("NullReferenceException: (int)null");
    *a.downcast_ref::<i32>().expect("InvalidCastException: (int)object")
}

/// `(string)obj` (null stays null).
pub fn unbox_string(o: &uc::Object) -> Option<String> {
    let a = o.as_ref()?;
    Some(a.downcast_ref::<String>().cloned().expect("InvalidCastException: (string)object"))
}
