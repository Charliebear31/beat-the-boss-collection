//! Helpers for the SDK-wrapper ports of job p12 (CallJavaCode, Kiip/PlayHaven/SponsorPay/Tapjoy scripts,
//! Aarki/ChartBoost/Flurry/IAB Prime31 wrappers) that exist nowhere else:
//! - `Application.platform` against RuntimePlatform values (Unity 4 enum);
//! - C# events with method-group handlers (`Event += Method;` / `Event -= Method;`) over the generated
//!   `Vec<Rc<dyn Fn..>>` event fields;
//! - `DateTime.Now`, DateTime/TimeSpan arithmetic and ToString (GHPlayHavenScript);
//! - `GameObject.SendMessage` for the two receivers these scripts message.

use std::any::Any;
use std::cell::RefCell;
use std::collections::HashMap;
use std::rc::{Rc, Weak};

use crate::btb1::unity_compat as uc;
use crate::engine::scene::GameObject;
use crate::engine::Gc;

// ------------------------------------------------------------------ Application.platform

/// UnityEngine.RuntimePlatform (Unity 4.0) values these scripts compare with.
pub const RUNTIME_PLATFORM_IPHONE_PLAYER: i32 = 8;
pub const RUNTIME_PLATFORM_ANDROID: i32 = 11;

/// `Application.platform` (the engine reports WindowsPlayer on PC and Wii U, so the Android SDK paths are
/// skipped exactly as on a desktop player).
pub fn application_platform() -> i32 { crate::engine::application::platform() }

// ------------------------------------------------------------------ events with method-group handlers

thread_local! {
    /// Handler (by address) -> (target object address, method name, `Weak<F>` to check the address is
    /// still that handler).
    static HANDLERS: RefCell<HashMap<usize, (usize, &'static str, Box<dyn Any>)>> = RefCell::new(HashMap::new());
}

fn rc_addr<F: ?Sized>(f: &Rc<F>) -> usize { Rc::as_ptr(f) as *const u8 as usize }

fn is_handler<F: ?Sized + 'static>(f: &Rc<F>, target: usize, method: &'static str) -> bool {
    let a = rc_addr(f);
    HANDLERS.with(|h| match h.borrow().get(&a) {
        Some((t, m, w)) if *t == target && *m == method => match w.downcast_ref::<Weak<F>>().and_then(|w| w.upgrade()) {
            Some(live) => Rc::ptr_eq(&live, f),
            None => false,
        },
        _ => false,
    })
}

/// `Event += target.Method;`: appends the handler, remembering which (target, method) it stands for.
pub fn event_add<F: ?Sized + 'static>(list: &mut Vec<Rc<F>>, target: usize, method: &'static str, f: Rc<F>) {
    let w: Weak<F> = Rc::downgrade(&f);
    HANDLERS.with(|h| h.borrow_mut().insert(rc_addr(&f), (target, method, Box::new(w) as Box<dyn Any>)));
    list.push(f);
}

/// `Event -= target.Method;`: removes the last handler that stands for the same (target, method), as
/// Delegate.Remove does (method-group delegates compare by target object + method).
pub fn event_remove<F: ?Sized + 'static>(list: &mut Vec<Rc<F>>, target: usize, method: &'static str) {
    let mut i = list.len();
    while i > 0 {
        i -= 1;
        if is_handler(&list[i], target, method) {
            let f = list.remove(i);
            let a = rc_addr(&f);
            HANDLERS.with(|h| h.borrow_mut().remove(&a));
            return;
        }
    }
}

// ------------------------------------------------------------------ DateTime / TimeSpan

const TICKS_PER_MILLISECOND: i64 = 10_000;
const TICKS_PER_SECOND: i64 = 10_000_000;
/// Ticks from 0001-01-01 to 1970-01-01.
const UNIX_EPOCH_TICKS: i64 = 621_355_968_000_000_000;

/// `DateTime.Now`: local time (UTC wall clock + the offset the host passes in).
pub fn date_time_now() -> uc::DateTime {
    let d = std::time::SystemTime::now().duration_since(std::time::UNIX_EPOCH).unwrap_or_default();
    // Native test runs only: env BTB_CLOCK_OFFSET_SECS moves the clock (daily reward / sale / crown tests).
    #[cfg(not(target_arch = "wasm32"))]
    let d = d + std::time::Duration::from_secs(std::env::var("BTB_CLOCK_OFFSET_SECS").ok().and_then(|s| s.parse().ok()).unwrap_or(0));
    uc::DateTime { ticks: UNIX_EPOCH_TICKS + d.as_secs() as i64 * TICKS_PER_SECOND + (d.subsec_nanos() / 100) as i64 + crate::engine::time::utc_offset_ticks() }
}

/// `DateTime - DateTime`.
pub fn date_time_sub(a: uc::DateTime, b: uc::DateTime) -> uc::TimeSpan { uc::TimeSpan { ticks: a.ticks - b.ticks } }

/// `TimeSpan - TimeSpan`.
pub fn time_span_sub(a: uc::TimeSpan, b: uc::TimeSpan) -> uc::TimeSpan { uc::TimeSpan { ticks: a.ticks - b.ticks } }

/// `TimeSpan.FromSeconds(double)` as Mono 2.6 computes it: whole milliseconds, Math.Round (half to even).
pub fn time_span_from_seconds(value: f64) -> uc::TimeSpan {
    let ms = value * (TICKS_PER_SECOND / TICKS_PER_MILLISECOND) as f64;
    let r = ms.round();
    let r = if (ms - ms.trunc()).abs() == 0.5 && (r as i64) % 2 != 0 { r - ms.signum() } else { r };
    uc::TimeSpan { ticks: (r as i64) * TICKS_PER_MILLISECOND }
}

/// `TimeSpan.ToString()`: `[-][d.]hh:mm:ss[.fffffff]`.
pub fn time_span_to_string(t: uc::TimeSpan) -> String {
    let mut s = String::new();
    let mut ticks = t.ticks;
    if ticks < 0 {
        s.push('-');
        ticks = ticks.wrapping_neg();
    }
    let ticks = ticks as u64;
    let days = ticks / (TICKS_PER_SECOND as u64 * 86_400);
    let hours = ticks / (TICKS_PER_SECOND as u64 * 3_600) % 24;
    let minutes = ticks / (TICKS_PER_SECOND as u64 * 60) % 60;
    let seconds = ticks / TICKS_PER_SECOND as u64 % 60;
    let fraction = ticks % TICKS_PER_SECOND as u64;
    if days != 0 { s.push_str(&format!("{days}.")); }
    s.push_str(&format!("{hours:02}:{minutes:02}:{seconds:02}"));
    if fraction != 0 { s.push_str(&format!(".{fraction:07}")); }
    s
}

/// `DateTime.ToString()`. PORT: Mono on the device used the invariant culture's general pattern
/// (`MM/dd/yyyy HH:mm:ss`); this text only goes to the log.
pub fn date_time_to_string(t: uc::DateTime) -> String {
    let ticks = t.ticks.max(0);
    let days = ticks / (TICKS_PER_SECOND * 86_400);
    let rem = ticks % (TICKS_PER_SECOND * 86_400);
    // Days since 0001-01-01 -> days since 1970-01-01 (719162 days apart) -> civil date.
    let (y, m, d) = civil_from_days(days - 719_162);
    let h = rem / (TICKS_PER_SECOND * 3_600);
    let mi = rem / (TICKS_PER_SECOND * 60) % 60;
    let se = rem / TICKS_PER_SECOND % 60;
    format!("{m:02}/{d:02}/{y:04} {h:02}:{mi:02}:{se:02}")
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

// ------------------------------------------------------------------ NullReferenceException

/// A C# null dereference: Unity logs the NullReferenceException and the message/coroutine ends; the caller
/// returns right after this, so the game keeps running as it does in Unity.
pub fn null_reference(what: &str) {
    crate::error!("NullReferenceException: Object reference not set to an instance of an object ({what})");
}

// ------------------------------------------------------------------ Hashtable / Parse

/// `ht[key].ToString()` (FlurryOffer(Hashtable)): NullReferenceException on a null table or a missing key.
pub fn hashtable_item_to_string(ht: &Option<Gc<uc::Hashtable>>, key: &str) -> String {
    let h = ht.as_ref().expect("NullReferenceException: Hashtable");
    crate::btb1::compat_p16::obj_to_string(&uc::Hashtable::get(h, key))
}
/// `long.Parse(s)` / `int.Parse(s)`. PORT: .NET throws FormatException on bad input; this answers 0.
pub fn parse_i64(s: &str) -> i64 { s.trim().parse::<i64>().unwrap_or(0) }

/// `float.Parse(s)`. PORT: .NET throws FormatException on bad input; this answers 0.
pub fn parse_f32(s: &str) -> f32 { crate::engine::clr::try_parse_f32(s).unwrap_or(0.0) }

// ------------------------------------------------------------------ SendMessage

/// `go.SendMessage("IAPPurchaseApproved", productId)` (IABAndroidManager -> the GameController object; engine
/// SendMessage, receiver GameController.IAPPurchaseApproved registered in btb1/messages.rs).
pub fn send_message_iap_purchase_approved(go: &Gc<GameObject>, product_id: &str) {
    use crate::engine::messages::{send_message, SendMessageOptions};
    send_message(go, "IAPPurchaseApproved", Some(Rc::new(product_id.to_string())), SendMessageOptions::RequireReceiver);
}
/// The Prime31 IAB Java plugin's `UnitySendMessage("IABAndroidManager", method, arg)`: the object named
/// IABAndroidManager (IABAndroidManager.Awake renames its object so), every IABAndroidManager on it.
pub fn iab_send_message(f: impl Fn(&Gc<crate::btb1::assembly_c_sharp_firstpass::iab_android_manager::IABAndroidManager>)) {
    use crate::btb1::assembly_c_sharp_firstpass::iab_android_manager::IABAndroidManager;
    if let Some(go) = crate::engine::scene::find("IABAndroidManager") {
        for c in go.get_components::<IABAndroidManager>() {
            f(&c);
        }
    }
}

thread_local! {
    /// The Tapjoy Java plugin's handler object (TapjoyConnect.setHandlerClass).
    static TAPJOY_HANDLER: RefCell<String> = RefCell::new(String::new());
}

/// `tapjoyConnect.CallStatic("setHandlerClass", handlerName)`: the name of the object the plugin messages.
pub fn tapjoy_set_handler(name: &str) { TAPJOY_HANDLER.with(|h| *h.borrow_mut() = name.to_string()); }

/// The Tapjoy Java plugin's `UnitySendMessage(handlerClass, method, msg)` (its failure callbacks when the SDK
/// is missing): engine SendMessage to the handler object (receivers: GameController and CallJavaCode, registered
/// in btb1/messages.rs). PORT: the plugin delivers on the next frame; here it is delivered at once.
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
    send_message(&go, method, Some(Rc::new(msg.to_string())), SendMessageOptions::DontRequireReceiver);
}
/// `gameObject.SendMessage("RequestPlayHavenContent")` (GHPlayHavenScript -> PlayHavenContentRequester; engine
/// SendMessage, receiver registered in btb1/messages.rs).
pub fn send_message_request_play_haven_content(go: &Gc<GameObject>) {
    use crate::engine::messages::{send_message, SendMessageOptions};
    send_message(go, "RequestPlayHavenContent", None, SendMessageOptions::RequireReceiver);
}