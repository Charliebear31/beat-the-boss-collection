//! Helpers for porting job p13 (SDK wrappers: JNI, Kiip, SponsorPayMonoBehaviour, PlayHaven binding and
//! content requester). See PORTING.md rules 2, 3 and 6.

use crate::btb1::unity_compat as uc;
use crate::engine::Gc;

/// `Debug.isDebugBuild`: the shipped game (BTB1 2.64) is a release build.
pub const IS_DEBUG_BUILD: bool = false;

/// `RuntimePlatform.Android` (engine::application::platform() reports WindowsPlayer = 2, so the Android-only
/// SDK branches do not run: no SDK on PC/Wii U).
pub const RUNTIME_PLATFORM_ANDROID: i32 = 11;

/// `NetworkReachability` values (Application.internetReachability).
pub const NETWORK_NOT_REACHABLE: i32 = 0;
pub const NETWORK_REACHABLE_VIA_CARRIER_DATA_NETWORK: i32 = 1;
pub const NETWORK_REACHABLE_VIA_LOCAL_AREA_NETWORK: i32 = 2;

fn null_ref() -> uc::Exception { uc::Exception { message: "Object reference not set to an instance of an object".to_string() } }

fn ex(message: String) -> uc::Exception { uc::Exception { message } }

/// LitJson `jsonData[key]` (engine/json.rs; C# throws on a null object / a non-object / a missing key: the
/// callers catch it).
pub fn json_index(d: &Option<Gc<uc::JsonData>>, key: &str) -> Result<Option<Gc<uc::JsonData>>, uc::Exception> {
    match d {
        None => Err(null_ref()),
        Some(d) => d.item(key).map_err(ex),
    }
}

/// LitJson explicit `(int)jsonData` (InvalidCastException when not an int).
pub fn json_as_i32(d: &Option<Gc<uc::JsonData>>) -> Result<i32, uc::Exception> {
    match d {
        None => Err(null_ref()),
        Some(d) => d.as_i32().map_err(ex),
    }
}

/// LitJson explicit `(string)jsonData` (InvalidCastException when not a string).
pub fn json_as_string(d: &Option<Gc<uc::JsonData>>) -> Result<String, uc::Exception> {
    match d {
        None => Err(null_ref()),
        Some(d) => d.as_string().map_err(ex),
    }
}

/// LitJson `jsonData.ToJson()`.
pub fn json_to_json(d: &Option<Gc<uc::JsonData>>) -> String {
    match d {
        None => panic!("NullReferenceException: JsonData.ToJson"),
        Some(d) => d.to_json(),
    }
}

// ------------------------------------------------------------------ MonoBehaviour.Invoke / SendMessage

use crate::btb1::assembly_c_sharp_firstpass_play_haven::reward::Reward;
use crate::engine::scene::{Base, GameObject, Transform};

/// `Invoke("Name", delay)` on the calling script itself, with the named method passed as `f`: an engine
/// delayed call (engine/messages.rs: scaled time, never in the calling frame, kept while the object is
/// inactive, dropped when the script is destroyed). No BTB1 script cancels these by name (C#: no
/// CancelInvoke/IsInvoking for them), so they are scheduled without one.
pub fn invoke_after(base: &Base, delay: f32, f: impl FnOnce() + 'static) {
    crate::engine::messages::invoke_fn_once(base, "", delay, f);
}

/// `transform.root`.
pub fn transform_root(t: &Gc<Transform>) -> Gc<Transform> {
    let mut r = t.clone();
    while let Some(p) = r.parent() { r = p; }
    r
}

/// The two PlayHaven messages PlayHavenContentRequester sends by name.
pub enum PlayHavenMessage {
    /// `"OnPlayHavenContentDismissed"` with a DismissType argument (receivers take no parameter).
    ContentDismissed,
    /// `"OnPlayHavenRewardGiven"` with a Reward argument.
    RewardGiven(Option<Gc<Reward>>),
}

/// The message's method name and its argument as a C# `object` (the DismissType is not boxed: no receiver
/// in BTB1 takes it, see btb1/messages.rs).
fn msg_parts(msg: PlayHavenMessage) -> (&'static str, crate::engine::messages::Arg) {
    match msg {
        PlayHavenMessage::ContentDismissed => ("OnPlayHavenContentDismissed", None),
        PlayHavenMessage::RewardGiven(r) => ("OnPlayHavenRewardGiven", r.map(|r| r.into_any())),
    }
}

fn opts(require_receiver: bool) -> crate::engine::messages::SendMessageOptions {
    use crate::engine::messages::SendMessageOptions as O;
    if require_receiver { O::RequireReceiver } else { O::DontRequireReceiver }
}

/// `SendMessage(name, arg[, options])`: the scripts on this GameObject (engine/messages.rs).
pub fn send_message(go: &Gc<GameObject>, msg: PlayHavenMessage, require_receiver: bool) {
    let (name, arg) = msg_parts(msg);
    crate::engine::messages::send_message(go, name, arg, opts(require_receiver));
}

/// `BroadcastMessage(name, arg[, options])`: this GameObject and its children (active ones only, as Unity).
pub fn broadcast_message(go: &Gc<GameObject>, msg: PlayHavenMessage, require_receiver: bool) {
    let (name, arg) = msg_parts(msg);
    crate::engine::messages::broadcast_message(go, name, arg, opts(require_receiver));
}

/// `SendMessageUpwards(name, arg[, options])`: this GameObject and its parents.
pub fn send_message_upwards(go: &Gc<GameObject>, msg: PlayHavenMessage, require_receiver: bool) {
    let (name, arg) = msg_parts(msg);
    crate::engine::messages::send_message_upwards(go, name, arg, opts(require_receiver));
}

thread_local! {
    static NEXT_HASH: core::cell::Cell<i32> = const { core::cell::Cell::new(0) };
}

/// `object.GetHashCode()` of a fresh reference-type object (Mono's RuntimeHelpers.GetHashCode).
/// PORT: Mono derives it from the object's address/sync block; here a per-object sequence number (unique and
/// non-zero, which is all the PlayHaven code relies on: request ids and Hashtable keys).
pub fn object_get_hash_code() -> i32 {
    NEXT_HASH.with(|n| {
        let v = n.get().wrapping_add(1);
        n.set(v);
        v
    })
}
