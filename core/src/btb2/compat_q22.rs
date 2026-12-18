//! Helpers for the firstpass SDK-wrapper ports of job q22 (Amazon IAP, AppLovin, Chartboost, Etcetera,
//! Flurry, Google IAB, IAP, CubeRotator) that exist nowhere else in btb2:
//! - `Application.platform` against RuntimePlatform values (Unity 4.5 enum);
//! - C# static constructors (run once, before the first use of the class);
//! - C# events with method-group handlers (`Event += Method;` / `Event -= Method;`) over the generated
//!   `Vec<Rc<dyn Fn..>>` event fields (same scheme as btb1's compat_p12);
//! - Prime31's `AbstractManager` (P31RestKit.dll, no C# source in the tree: ported here from its ILSpy output);
//! - Prime31's `Json.decode` / `JsonExtensions.dictionaryFromJson` (P31RestKit SimpleJson, ported here);
//! - `object.ToString()`, `Hashtable[key]`, `ArrayList` casts on `uc::Object`;
//! - `Transform.Rotate(axis, angle)`, `Texture2D.LoadImage` from a file (ENGINE-GAP).

use std::any::Any;
use std::cell::RefCell;
use std::collections::{HashMap, HashSet};
use std::rc::{Rc, Weak};

use crate::btb2::unity_compat as uc;
use crate::engine::render::Texture;
use crate::engine::scene::{self, Base, Component, GameObject, Transform};
use crate::engine::{Gc, Quat, Vec3};

// ------------------------------------------------------------------ Application.platform

/// UnityEngine.RuntimePlatform (Unity 4.5) values these scripts compare with.
pub const RUNTIME_PLATFORM_IPHONE_PLAYER: i32 = 8;
pub const RUNTIME_PLATFORM_ANDROID: i32 = 11;

/// `Application.platform` (the engine reports WindowsPlayer on PC and Wii U, so the Android SDK paths are
/// skipped exactly as on a desktop player).
pub fn application_platform() -> i32 { crate::engine::application::platform() }

// ------------------------------------------------------------------ static constructors

thread_local! {
    static CCTORS_RUN: RefCell<HashSet<&'static str>> = RefCell::new(HashSet::new());
}

/// Runs the C# static constructor `f` of class `class` once, on the first use of the class (the first access
/// to its statics or a static method). The class is marked before `f` runs, so a use of the class from inside
/// its own static constructor sees the class as initialised, as the CLR does.
pub fn run_cctor(class: &'static str, f: fn()) {
    let first = CCTORS_RUN.with(|s| s.borrow_mut().insert(class));
    if first {
        f();
    }
}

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

// ------------------------------------------------------------------ Prime31.AbstractManager

thread_local! {
    /// `AbstractManager._prime31GameObject`.
    static PRIME31_GAME_OBJECT: RefCell<Option<Gc<GameObject>>> = RefCell::new(None);
}

/// `obj != null` for a Unity object reference (a destroyed object compares equal to null).
fn alive(go: &Option<Gc<GameObject>>) -> bool { go.as_ref().map_or(false, |g| !g.destroyed) }

/// `AbstractManager.getPrime31ManagerGameObject()`.
pub fn abstract_manager_get_prime31_manager_game_object() -> Gc<GameObject> {
    let cur = PRIME31_GAME_OBJECT.with(|g| g.borrow().clone());
    if alive(&cur) {
        return cur.unwrap();
    }
    let mut go = scene::find("prime[31]");
    if !alive(&go) {
        let g = GameObject::new("prime[31]");
        crate::engine::assets::dont_destroy_on_load(&g);
        go = Some(g);
    }
    let go = go.unwrap();
    PRIME31_GAME_OBJECT.with(|g| *g.borrow_mut() = Some(go.clone()));
    go
}

/// `AbstractManager.initialize(typeof(T))` (`type_name` = `type.ToString()`, the class name: these classes have
/// no namespace).
/// PORT: the C# catches a UnityException from AddComponent (manager already on a scene object) and logs a
/// warning; the engine's add_component cannot throw, so there is no catch.
pub fn abstract_manager_initialize<T: Component + Default>(type_name: &str) {
    let mono_behaviour = scene::find_objects_of_type::<T>().into_iter().next();
    if mono_behaviour.is_none() {
        let prime31_manager_game_object = abstract_manager_get_prime31_manager_game_object();
        let game_object = GameObject::new(type_name);
        scene::add_component(&game_object, T::default());
        scene::set_parent(&game_object.transform, Some(&prime31_manager_game_object.transform), true);
        crate::engine::assets::dont_destroy_on_load(&game_object);
    }
}

/// `AbstractManager.Awake()` (private, in P31RestKit.dll; Unity calls it on every AbstractManager subclass that
/// does not declare its own Awake): `gameObject.name = GetType().ToString(); DontDestroyOnLoad(this);`.
pub fn abstract_manager_awake(base: &Base, type_name: &str) {
    let go = base.game_object();
    go.m().name = type_name.to_string();
    crate::engine::assets::dont_destroy_on_load(&go);
}

// ------------------------------------------------------------------ Android activity

/// `new AndroidJavaClass("com.unity3d.player.UnityPlayer").GetStatic<AndroidJavaObject>("currentActivity")`.
/// PORT: no JNI on PC/Wii U. The Unity player activity exists on every device (unlike the SDKs), so this is a
/// non-null placeholder object: the SDK calls made through it are the no-ops of a device without the SDK.
pub fn unity_player_current_activity() -> Option<Gc<uc::AndroidJavaObject>> {
    Some(Gc::new(uc::AndroidJavaObject::default()))
}

// ------------------------------------------------------------------ object helpers

/// A C# null dereference: Unity logs the NullReferenceException and the call ends; the caller returns right
/// after this, so the game keeps running as it does in Unity.
pub fn null_reference(what: &str) {
    crate::error!("NullReferenceException: Object reference not set to an instance of an object ({what})");
}

/// C# `bool.ToString()`.
pub fn bool_str(b: bool) -> &'static str { if b { "True" } else { "False" } }

/// C# `bool.Parse(value)`: "True"/"False" in any case, surrounding whitespace allowed. A null string
/// (ArgumentNullException) or another text (FormatException) is logged and answers false.
pub fn bool_parse(value: Option<String>) -> bool {
    match value {
        None => {
            crate::error!("ArgumentNullException: Value cannot be null. (bool.Parse)");
            false
        }
        Some(v) => {
            let t = v.trim_matches(|c: char| c.is_whitespace() || c == '\0');
            if t.eq_ignore_ascii_case("true") {
                true
            } else if t.eq_ignore_ascii_case("false") {
                false
            } else {
                crate::error!("FormatException: String was not recognized as a valid Boolean. ({v})");
                false
            }
        }
    }
}

/// C# `int.Parse(s)` (NumberStyles.Integer: surrounding whitespace, a leading sign). A null/bad text
/// (ArgumentNullException/FormatException/OverflowException) is logged and answers 0.
pub fn int_parse(s: &str) -> i32 {
    match s.trim().parse::<i32>() {
        Ok(v) => v,
        Err(_) => {
            crate::error!("FormatException: Input string was not in a correct format. (int.Parse \"{s}\")");
            0
        }
    }
}

/// C# `long.Parse(s)`; a bad text is logged (FormatException) and answers 0.
pub fn long_parse(s: &str) -> i64 {
    match s.trim().parse::<i64>() {
        Ok(v) => v,
        Err(_) => {
            crate::error!("FormatException: Input string was not in a correct format. (long.Parse \"{s}\")");
            0
        }
    }
}

/// `dict[key]` on a `Dictionary<string, object>`: a missing key is a KeyNotFoundException (logged, None).
pub fn dict_get(d: &uc::Dictionary<String, uc::Object>, key: &str) -> Option<uc::Object> {
    match d.get(&key.to_string()) {
        Some(v) => Some(v.clone()),
        None => {
            crate::error!("KeyNotFoundException: The given key was not present in the dictionary. ({key})");
            None
        }
    }
}

/// Prime31 `Utils.logObject(list)`: logs the list as JSON.
/// PORT: Prime31 serialises the objects' public properties by reflection and pretty-prints; this logs a JSON
/// array of each item's ToString() (null items as null). Log text only.
pub fn log_object_list(items: Vec<Option<String>>) {
    let parts: Vec<String> = items.iter().map(|i| match i { Some(s) => json_quote(s), None => "null".to_string() }).collect();
    crate::info!("[{}]", parts.join(","));
}

/// `o.ToString()` on a C# `object` (boxed values are `Rc<T>`; a JsonObject/JsonArray is a
/// `Gc<uc::Dictionary<String, uc::Object>>` / `Gc<Vec<uc::Object>>`). None for null (the caller raises the
/// NullReferenceException).
pub fn obj_to_string(o: &uc::Object) -> Option<String> {
    let a = o.as_ref()?;
    if let Some(s) = a.downcast_ref::<String>() { return Some(s.clone()); }
    if let Some(v) = a.downcast_ref::<i64>() { return Some(v.to_string()); }
    if let Some(v) = a.downcast_ref::<i32>() { return Some(v.to_string()); }
    if let Some(v) = a.downcast_ref::<f64>() { return Some(crate::engine::clr::f64_to_string(*v)); }
    if let Some(v) = a.downcast_ref::<f32>() { return Some(crate::engine::clr::f32_to_string(*v)); }
    if let Some(v) = a.downcast_ref::<bool>() { return Some(bool_str(*v).to_string()); }
    if let Some(d) = as_dictionary(o) { return Some(json_encode_dictionary(&d)); }
    if let Some(l) = as_list(o) { return Some(json_encode_list(&l)); }
    if uc_hashtable(o).is_some() { return Some("System.Collections.Hashtable".to_string()); }
    // PORT: other boxed types print their .NET type name; none reach this from the SDK callbacks.
    Some("System.Object".to_string())
}

/// `o.ToString()` that raises (logs) the NullReferenceException on null and answers "" then.
pub fn obj_to_string_or_null_ref(o: &uc::Object, what: &str) -> String {
    match obj_to_string(o) {
        Some(s) => s,
        None => { null_reference(what); String::new() }
    }
}

/// `o as string`.
pub fn as_string(o: &uc::Object) -> Option<String> { o.as_ref().and_then(|a| a.downcast_ref::<String>().cloned()) }

/// `o as long?`.
pub fn as_long(o: &uc::Object) -> Option<i64> { o.as_ref().and_then(|a| a.downcast_ref::<i64>().copied()) }

/// `o as Dictionary<string, object>` (a decoded JsonObject).
pub fn as_dictionary(o: &uc::Object) -> Option<Gc<uc::Dictionary<String, uc::Object>>> {
    o.as_ref().and_then(|a| Gc::<uc::Dictionary<String, uc::Object>>::from_any(a))
}

/// `o as List<object>` / `o as ArrayList` (a decoded JsonArray / MiniJSON array).
pub fn as_list(o: &uc::Object) -> Option<Gc<Vec<uc::Object>>> {
    o.as_ref().and_then(|a| Gc::<Vec<uc::Object>>::from_any(a).or_else(|| a.downcast_ref::<Gc<Vec<uc::Object>>>().cloned()))
}

/// `o as Hashtable`.
pub fn uc_hashtable(o: &uc::Object) -> Option<Gc<uc::Hashtable>> {
    o.as_ref().and_then(|a| Gc::<uc::Hashtable>::from_any(a).or_else(|| a.downcast_ref::<Gc<uc::Hashtable>>().cloned()))
}

// ------------------------------------------------------------------ Hashtable (MiniJSON tables)

/// `ht[key]` (missing key -> null).
/// ENGINE-GAP: btb2 unity_compat's `Hashtable` is an opaque stub with no storage (btb1's has real entries), so
/// every key reads as missing. Reached only from the Amazon IAP Java plugin's callbacks, which never come on
/// PC/Wii U. When unity_compat gets btb1's Hashtable, forward to `uc::Hashtable::get`.
pub fn ht_get(ht: &Option<Gc<uc::Hashtable>>, key: &str) -> uc::Object {
    let _ = (ht, key);
    None
}

/// `ht.ContainsKey(key)`. ENGINE-GAP: see `ht_get` (opaque Hashtable, always empty).
pub fn ht_contains_key(ht: &Option<Gc<uc::Hashtable>>, key: &str) -> bool {
    let _ = (ht, key);
    false
}

/// `ht[key].ToString()`: NullReferenceException (logged, "" returned) on a null table or a missing key.
pub fn ht_item_to_string(ht: &Option<Gc<uc::Hashtable>>, key: &str) -> String {
    if ht.is_none() {
        null_reference("Hashtable");
        return String::new();
    }
    obj_to_string_or_null_ref(&ht_get(ht, key), key)
}

/// `ht[key] as ArrayList` -> the list (null = None).
pub fn ht_array_list(ht: &Option<Gc<uc::Hashtable>>, key: &str) -> Option<Gc<Vec<uc::Object>>> {
    as_list(&ht_get(ht, key))
}

// ------------------------------------------------------------------ Prime31 SimpleJson.decode

/// `json.dictionaryFromJson()` = `Json.decode(json) as Dictionary<string, object>` (Prime31 JsonExtensions;
/// `Json.useSimpleJson` is true, so this is SimpleJson.decode).
pub fn dictionary_from_json(json: &str) -> Option<Gc<uc::Dictionary<String, uc::Object>>> {
    as_dictionary(&simple_json_decode(Some(json)))
}

/// Prime31 `SimpleJson.decode(json)`.
pub fn simple_json_decode(json: Option<&str>) -> uc::Object {
    let mut obj: uc::Object = None;
    if simple_json_try_deserialize_object(json, &mut obj) {
        return obj;
    }
    // Utils.logObject(string) logs Json.encode(text) pretty-printed: the text as a JSON string.
    crate::info!("{}", json_quote(&format!("Something went wrong deserializing the json. We got a null return. Here is the json we tried to deserialize: {}", json.unwrap_or(""))));
    None
}

fn simple_json_try_deserialize_object(json: Option<&str>, obj: &mut uc::Object) -> bool {
    let mut success = true;
    if let Some(json) = json {
        let json2: Vec<char> = json.chars().collect();
        let mut index = 0usize;
        *obj = sj_parse_value(&json2, &mut index, &mut success);
    } else {
        *obj = None;
    }
    success
}

const TOKEN_NONE: i32 = 0;
const TOKEN_CURLY_OPEN: i32 = 1;
const TOKEN_CURLY_CLOSE: i32 = 2;
const TOKEN_SQUARED_OPEN: i32 = 3;
const TOKEN_SQUARED_CLOSE: i32 = 4;
const TOKEN_COLON: i32 = 5;
const TOKEN_COMMA: i32 = 6;
const TOKEN_STRING: i32 = 7;
const TOKEN_NUMBER: i32 = 8;
const TOKEN_TRUE: i32 = 9;
const TOKEN_FALSE: i32 = 10;
const TOKEN_NULL: i32 = 11;

fn sj_parse_object(json: &[char], index: &mut usize, success: &mut bool) -> uc::Object {
    let dictionary: Gc<uc::Dictionary<String, uc::Object>> = Gc::new(uc::Dictionary::new());
    sj_next_token(json, index);
    loop {
        match sj_look_ahead(json, *index) {
            TOKEN_NONE => {
                *success = false;
                return None;
            }
            TOKEN_COMMA => {
                sj_next_token(json, index);
                continue;
            }
            TOKEN_CURLY_CLOSE => {
                sj_next_token(json, index);
                return Some(dictionary.into_any());
            }
            _ => {}
        }
        let key = sj_parse_string(json, index, success);
        if !*success {
            *success = false;
            return None;
        }
        let num = sj_next_token(json, index);
        if num != TOKEN_COLON {
            *success = false;
            return None;
        }
        let value = sj_parse_value(json, index, success);
        if !*success {
            *success = false;
            return None;
        }
        // PORT: a null key (unterminated string) already failed above (success = false).
        dictionary.m().set(key.unwrap_or_default(), value);
    }
}

fn sj_parse_array(json: &[char], index: &mut usize, success: &mut bool) -> uc::Object {
    let json_array: Gc<Vec<uc::Object>> = Gc::new(Vec::new());
    sj_next_token(json, index);
    loop {
        match sj_look_ahead(json, *index) {
            TOKEN_NONE => {
                *success = false;
                return None;
            }
            TOKEN_COMMA => {
                sj_next_token(json, index);
                continue;
            }
            TOKEN_SQUARED_CLOSE => {}
            _ => {
                let item = sj_parse_value(json, index, success);
                if !*success {
                    return None;
                }
                json_array.m().push(item);
                continue;
            }
        }
        sj_next_token(json, index);
        break;
    }
    Some(json_array.into_any())
}

fn sj_parse_value(json: &[char], index: &mut usize, success: &mut bool) -> uc::Object {
    match sj_look_ahead(json, *index) {
        TOKEN_STRING => sj_parse_string(json, index, success).map(|s| Rc::new(s) as Rc<dyn Any>),
        TOKEN_NUMBER => sj_parse_number(json, index, success),
        TOKEN_CURLY_OPEN => sj_parse_object(json, index, success),
        TOKEN_SQUARED_OPEN => sj_parse_array(json, index, success),
        TOKEN_TRUE => {
            sj_next_token(json, index);
            Some(Rc::new(true))
        }
        TOKEN_FALSE => {
            sj_next_token(json, index);
            Some(Rc::new(false))
        }
        TOKEN_NULL => {
            sj_next_token(json, index);
            None
        }
        _ => {
            *success = false;
            None
        }
    }
}

fn sj_parse_string(json: &[char], index: &mut usize, success: &mut bool) -> Option<String> {
    let mut string_builder = String::new();
    sj_eat_whitespace(json, index);
    // char c = json[index++]; (the opening quote)
    *index += 1;
    let mut flag = false;
    while !flag && *index != json.len() {
        let c = json[*index];
        *index += 1;
        match c {
            '"' => {
                flag = true;
                break;
            }
            '\\' => {
                if *index == json.len() {
                    break;
                }
                let e = json[*index];
                *index += 1;
                match e {
                    '"' => { string_builder.push('"'); continue; }
                    '\\' => { string_builder.push('\\'); continue; }
                    '/' => { string_builder.push('/'); continue; }
                    'b' => { string_builder.push('\u{8}'); continue; }
                    'f' => { string_builder.push('\u{c}'); continue; }
                    'n' => { string_builder.push('\n'); continue; }
                    'r' => { string_builder.push('\r'); continue; }
                    't' => { string_builder.push('\t'); continue; }
                    'u' => {}
                    _ => continue,
                }
                let mut num = json.len() - *index;
                if num < 4 {
                    break;
                }
                let hex: String = json[*index..*index + 4].iter().collect();
                let result = u32::from_str_radix(&hex, 16).ok();
                *success = result.is_some();
                let Some(result) = result else { return Some(String::new()); };
                if (55296..=56319).contains(&result) {
                    *index += 4;
                    num = json.len() - *index;
                    let ok2 = if num < 6 { None } else {
                        let pre: String = json[*index..*index + 2].iter().collect();
                        let hex2: String = json[*index + 2..*index + 6].iter().collect();
                        if pre != "\\u" { None } else { u32::from_str_radix(&hex2, 16).ok().filter(|r2| (56320..=57343).contains(r2)) }
                    };
                    let Some(result2) = ok2 else {
                        *success = false;
                        return Some(String::new());
                    };
                    // (char)result + (char)result2: a surrogate pair = one code point.
                    let cp = 0x10000 + ((result - 0xD800) << 10) + (result2 - 0xDC00);
                    if let Some(ch) = char::from_u32(cp) { string_builder.push(ch); }
                    *index += 6;
                } else {
                    // char.ConvertFromUtf32: PORT: a lone low surrogate throws ArgumentOutOfRangeException in .NET
                    // (out of decode); here it ends the parse as a failure.
                    match char::from_u32(result) {
                        Some(ch) => string_builder.push(ch),
                        None => { *success = false; return Some(String::new()); }
                    }
                    *index += 4;
                }
                continue;
            }
            _ => {
                string_builder.push(c);
                continue;
            }
        }
    }
    if !flag {
        *success = false;
        return None;
    }
    Some(string_builder)
}

fn sj_parse_number(json: &[char], index: &mut usize, success: &mut bool) -> uc::Object {
    sj_eat_whitespace(json, index);
    let last_index_of_number = sj_get_last_index_of_number(json, *index);
    let length = (last_index_of_number + 1).saturating_sub(*index);
    let text: String = json[*index..*index + length].iter().collect();
    let result2: Rc<dyn Any>;
    if text.contains('.') || text.to_ascii_lowercase().contains('e') {
        // double.TryParse(NumberStyles.Any, InvariantCulture)
        let r = crate::engine::clr::try_parse_f64(&text);
        *success = r.is_some();
        result2 = Rc::new(r.unwrap_or(0.0));
    } else {
        // long.TryParse(NumberStyles.Any, InvariantCulture). PORT: NumberStyles.Any also allows thousands
        // separators/currency symbols, which JSON numbers never contain.
        let r = text.trim().trim_start_matches('+').parse::<i64>().ok();
        *success = r.is_some();
        result2 = Rc::new(r.unwrap_or(0));
    }
    *index = last_index_of_number + 1;
    Some(result2)
}

/// Returns `i - 1` like the C#; `usize` keeps it as `i` - 1 >= index - 1, callers add 1 back.
fn sj_get_last_index_of_number(json: &[char], index: usize) -> usize {
    let mut i = index;
    while i < json.len() && "0123456789+-.eE".contains(json[i]) {
        i += 1;
    }
    // C# returns i - 1; callers only use (result + 1), so return i - 1 without going below 0 by wrapping.
    i.wrapping_sub(1)
}

fn sj_eat_whitespace(json: &[char], index: &mut usize) {
    while *index < json.len() && " \t\n\r\u{8}\u{c}".contains(json[*index]) {
        *index += 1;
    }
}

fn sj_look_ahead(json: &[char], index: usize) -> i32 {
    let mut index2 = index;
    sj_next_token(json, &mut index2)
}

fn sj_next_token(json: &[char], index: &mut usize) -> i32 {
    sj_eat_whitespace(json, index);
    if *index == json.len() {
        return TOKEN_NONE;
    }
    let c = json[*index];
    *index += 1;
    match c {
        '{' => TOKEN_CURLY_OPEN,
        '}' => TOKEN_CURLY_CLOSE,
        '[' => TOKEN_SQUARED_OPEN,
        ']' => TOKEN_SQUARED_CLOSE,
        ',' => TOKEN_COMMA,
        '"' => TOKEN_STRING,
        '-' | '0' | '1' | '2' | '3' | '4' | '5' | '6' | '7' | '8' | '9' => TOKEN_NUMBER,
        ':' => TOKEN_COLON,
        _ => {
            *index -= 1;
            let num = json.len() - *index;
            let at = |k: usize| json[*index + k];
            if num >= 5 && at(0) == 'f' && at(1) == 'a' && at(2) == 'l' && at(3) == 's' && at(4) == 'e' {
                *index += 5;
                return TOKEN_FALSE;
            }
            if num >= 4 && at(0) == 't' && at(1) == 'r' && at(2) == 'u' && at(3) == 'e' {
                *index += 4;
                return TOKEN_TRUE;
            }
            if num >= 4 && at(0) == 'n' && at(1) == 'u' && at(2) == 'l' && at(3) == 'l' {
                *index += 4;
                return TOKEN_NULL;
            }
            TOKEN_NONE
        }
    }
}

/// A JSON string literal (SimpleJson.serializeString's escapes).
pub fn json_quote(s: &str) -> String {
    let mut b = String::from("\"");
    for c in s.chars() {
        match c {
            '"' => b.push_str("\\\""),
            '\\' => b.push_str("\\\\"),
            '\u{8}' => b.push_str("\\b"),
            '\u{c}' => b.push_str("\\f"),
            '\n' => b.push_str("\\n"),
            '\r' => b.push_str("\\r"),
            '\t' => b.push_str("\\t"),
            c => b.push(c),
        }
    }
    b.push('"');
    b
}

fn json_encode_value(o: &uc::Object) -> String {
    match o {
        None => "null".to_string(),
        Some(a) => {
            if let Some(s) = a.downcast_ref::<String>() { return json_quote(s); }
            if let Some(v) = a.downcast_ref::<bool>() { return if *v { "true" } else { "false" }.to_string(); }
            if let Some(d) = as_dictionary(o) { return json_encode_dictionary(&d); }
            if let Some(l) = as_list(o) { return json_encode_list(&l); }
            obj_to_string(o).unwrap_or_default()
        }
    }
}

/// JsonObject.ToString(). PORT: Prime31 pretty-prints (JsonFormatter); this is the compact JSON text.
fn json_encode_dictionary(d: &Gc<uc::Dictionary<String, uc::Object>>) -> String {
    let parts: Vec<String> = d.iter().map(|(k, v)| format!("{}:{}", json_quote(k), json_encode_value(v))).collect();
    format!("{{{}}}", parts.join(","))
}

/// JsonArray.ToString(). PORT: compact JSON text (see json_encode_dictionary).
fn json_encode_list(l: &Gc<Vec<uc::Object>>) -> String {
    let parts: Vec<String> = l.iter().map(json_encode_value).collect();
    format!("[{}]", parts.join(","))
}

// ------------------------------------------------------------------ Unity helpers

/// `transform.Rotate(axis, angle)` (Space.Self: the axis is in local space; angle in degrees).
pub fn transform_rotate_axis(t: &Gc<Transform>, axis: Vec3, angle: f32) {
    let axis = axis.normalize_or_zero();
    if axis == Vec3::ZERO {
        return;
    }
    let r = t.local_rotation * Quat::from_axis_angle(axis, angle.to_radians());
    t.m().local_rotation = r;
}

/// `EtceteraAndroidManager.textureFromFileAtPath`'s `File.ReadAllBytes` + `new Texture2D(1, 1)` +
/// `LoadImage(data)` + `Apply()`.
/// PORT: LoadImage decodes with the engine's PNG/JPG decoder (as PlayScene's WWW texture load). C# gets a
/// 1x1 texture when the file is not an image; a read error throws in C#.
pub fn texture_from_file_at_path(file_path: &str) -> Option<Gc<Texture>> {
    let data = std::fs::read(file_path).unwrap_or_else(|e| panic!("IOException: {file_path}: {e}"));
    let t = match crate::engine::gltf_import::decode_image(&data, "") {
        Some((w, h, px)) => { let t = Texture::new_2d(w, h); t.m().pixels = Some(px); t }
        None => Texture::new_2d(1, 1),
    };
    t.m().apply();
    Some(t)
}

/// `new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false)` + `ReadPixels(full screen)` +
/// `EncodeToPNG()` + `Object.Destroy(texture)`.
/// ENGINE-GAP: the engine has no frame read-back (Texture2D.ReadPixels) nor PNG encoder (EncodeToPNG); answers
/// an empty byte array. Only reached from the Etcetera demo GUI (EtceteraUIManager), which is in no BTB2 scene.
pub fn screen_to_png() -> Vec<u8> {
    crate::warn!("ENGINE-GAP: Texture2D.ReadPixels/EncodeToPNG not supported");
    Vec::new()
}

/// `Path.Combine(a, b)` (b relative: joined with '/', the engine's path separator).
pub fn path_combine(a: &str, b: &str) -> String {
    if b.starts_with('/') || b.starts_with('\\') || a.is_empty() {
        return b.to_string();
    }
    if a.ends_with('/') || a.ends_with('\\') {
        return format!("{a}{b}");
    }
    format!("{a}/{b}")
}

/// `File.WriteAllBytes(path, bytes)` (an IOException is logged).
pub fn file_write_all_bytes(path: &str, bytes: &[u8]) {
    if let Err(e) = std::fs::write(path, bytes) {
        crate::error!("IOException: {path}: {e}");
    }
}

/// `File.Exists(path)`.
pub fn file_exists(path: &str) -> bool { std::path::Path::new(path).is_file() }
