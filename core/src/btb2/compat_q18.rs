//! Helpers for job q18 (HUD, Narrator, PlayScene, PlaySceneController, SaveFile/SaveLoad, ServerHandler/ServerVars,
//! objectives, MessageController and the messages): C#/Unity idioms these files share that neither the engine
//! nor btb2/unity_compat provides. Parts are BTB1's reviewed helpers (btb1/compat_p14.rs, compat_p11.rs) rewritten
//! for btb2 (never called across games).

use crate::btb2::unity_compat as uc;
use crate::engine::scene::{CompSlot, Component, GameObject, Transform};
use crate::engine::{Gc, Vec3};
use std::rc::Rc;

// ------------------------------------------------------------------ logging

/// `Debug.Log` / `print`.
pub fn log(msg: &str) { crate::info!("{msg}"); }
/// `Debug.LogWarning`.
pub fn log_warning(msg: &str) { crate::warn!("{msg}"); }
/// `Debug.LogError`.
pub fn log_error(msg: &str) { crate::error!("{msg}"); }

// ------------------------------------------------------------------ Unity object helpers

/// C# `obj == null` for a GameObject reference (destroyed objects compare equal to null).
pub fn go_null(g: &Option<Gc<GameObject>>) -> bool {
    match g { None => true, Some(g) => g.destroyed }
}

/// C# `comp == null` for a component reference (destroyed components compare equal to null).
pub fn comp_null<T: Component>(c: &Option<Gc<T>>) -> bool {
    match c { None => true, Some(c) => c.base().is_destroyed() }
}

/// The component when it is alive (Unity's implicit bool), else None.
pub fn live<T: Component>(c: &Option<Gc<T>>) -> Option<Gc<T>> {
    if comp_null(c) { None } else { c.clone() }
}

/// `component.gameObject` for any component.
pub fn comp_go<T: Component + ?Sized>(c: &Gc<T>) -> Gc<GameObject> {
    Component::base(&**c).game_object()
}

/// `component.transform` for any component.
pub fn comp_transform<T: Component + ?Sized>(c: &Gc<T>) -> Gc<Transform> {
    Component::base(&**c).transform()
}

/// Unity 4 `gameObject.active = v`: sets the object only (activeSelf).
pub fn set_go_active(go: &Gc<GameObject>, v: bool) { crate::engine::scene::set_active(go, v); }

/// Unity 4 `gameObject.SetActiveRecursively(v)`: the object and every child.
pub fn set_active_recursively(go: &Gc<GameObject>, v: bool) {
    let kids: Vec<Gc<Transform>> = go.transform.children.iter().cloned().collect();
    for k in kids { set_active_recursively(&k.game_object(), v); }
    crate::engine::scene::set_active(go, v);
}

/// `behaviour.enabled = v` for any component.
pub fn set_comp_enabled<T: Component>(c: &Gc<T>, v: bool) {
    crate::engine::scene::set_enabled(&CompSlot::of(c).c, v);
}

/// `transform.FindChild(name)` (C# returns null when missing).
pub fn find_child(t: &Gc<Transform>, name: &str) -> Option<Gc<Transform>> { t.find(name) }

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

/// `transform.parent = p` (Unity keeps the world position).
pub fn set_parent(t: &Gc<Transform>, p: Option<&Gc<Transform>>) { crate::engine::scene::set_parent(t, p, true); }

/// `transform.eulerAngles = v`.
pub fn set_euler_angles(t: &Gc<Transform>, v: Vec3) { t.m().set_rotation(crate::engine::umath3::euler(v)); }
/// `transform.eulerAngles` (get).
pub fn euler_angles(t: &Gc<Transform>) -> Vec3 { crate::engine::umath3::euler_angles(t.rotation()) }
/// `transform.localEulerAngles` (get).
pub fn local_euler_angles(t: &Gc<Transform>) -> Vec3 { crate::engine::umath3::euler_angles(t.local_rotation) }
/// `transform.localEulerAngles = v`.
pub fn set_local_euler_angles(t: &Gc<Transform>, v: Vec3) { t.m().local_rotation = crate::engine::umath3::euler(v); }

/// `Resources.Load(path) as GameObject` (the prefab asset).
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

/// `Object.Destroy(go)` on a nullable reference (Unity ignores null).
pub fn destroy(go: &Option<Gc<GameObject>>) {
    if let Some(g) = go { crate::engine::scene::destroy(g); }
}

/// `behaviour.enabled = v` for a component reached through its `Base` (trait objects of generated classes).
pub fn set_base_enabled(base: &crate::engine::scene::Base, v: bool) {
    let go = base.game_object();
    let slots: Vec<CompSlot> = go.comps.iter().cloned().collect();
    for s in slots {
        if std::ptr::eq(s.c.base() as *const _, base as *const _) {
            crate::engine::scene::set_enabled(&s.c, v);
            return;
        }
    }
}

/// The `Base` (Unity Component fields) of a tk2d sprite trait object.
pub fn tk_base<T: crate::btb2::assembly_c_sharp::tk2d_base_sprite::tk2dBaseSpriteVirtual + ?Sized>(s: &Gc<T>) -> &crate::engine::scene::Base {
    &s.tk2d_base_sprite().base
}
/// `sprite.gameObject` for a tk2d sprite trait object.
pub fn tk_go<T: crate::btb2::assembly_c_sharp::tk2d_base_sprite::tk2dBaseSpriteVirtual + ?Sized>(s: &Gc<T>) -> Gc<GameObject> {
    s.tk2d_base_sprite().base.game_object()
}
/// `sprite.color = c` for a tk2d sprite trait object.
pub fn tk_set_color<T: crate::btb2::assembly_c_sharp::tk2d_base_sprite::tk2dBaseSpriteVirtual + ?Sized>(s: &Gc<T>, c: crate::engine::Vec4) {
    crate::btb2::assembly_c_sharp::tk2d_base_sprite::tk2dBaseSprite::set_color(s, c);
}
/// `sprite.color` for a tk2d sprite trait object.
pub fn tk_color<T: crate::btb2::assembly_c_sharp::tk2d_base_sprite::tk2dBaseSpriteVirtual + ?Sized>(s: &Gc<T>) -> crate::engine::Vec4 {
    crate::btb2::assembly_c_sharp::tk2d_base_sprite::tk2dBaseSprite::color(s)
}

/// The `Base` of an EZ GUI control (UIButton & co.) trait object.
pub fn ctl_base<T: crate::btb2::assembly_c_sharp::auto_sprite_control_base::AutoSpriteControlBaseVirtual + ?Sized>(b: &Gc<T>) -> &crate::engine::scene::Base {
    &b.auto_sprite_control_base().base_class.base_class.base_class.base
}
/// `control.gameObject` for an EZ GUI control trait object.
pub fn ctl_go<T: crate::btb2::assembly_c_sharp::auto_sprite_control_base::AutoSpriteControlBaseVirtual + ?Sized>(b: &Gc<T>) -> Gc<GameObject> {
    ctl_base(b).game_object()
}
/// `control.transform` for an EZ GUI control trait object.
pub fn ctl_transform<T: crate::btb2::assembly_c_sharp::auto_sprite_control_base::AutoSpriteControlBaseVirtual + ?Sized>(b: &Gc<T>) -> Gc<Transform> {
    ctl_base(b).transform()
}
/// `control.enabled = v` for an EZ GUI control trait object.
pub fn ctl_set_enabled<T: crate::btb2::assembly_c_sharp::auto_sprite_control_base::AutoSpriteControlBaseVirtual + ?Sized>(b: &Gc<T>, v: bool) {
    set_base_enabled(ctl_base(b), v);
}
/// `control.AddInputDelegate(del)` for an EZ GUI control trait object.
pub fn ctl_add_input_delegate<T: crate::btb2::assembly_c_sharp::auto_sprite_control_base::AutoSpriteControlBaseVirtual + ?Sized>(b: &Gc<T>, del: impl Fn(&mut crate::btb2::assembly_c_sharp::pointer_info::POINTER_INFO) + 'static) {
    crate::btb2::assembly_c_sharp::auto_sprite_control_base::AutoSpriteControlBaseVirtual::add_input_delegate(b.clone(), Some(Rc::new(del)));
}

/// `GetComponent<VirtualBase>()` through the class's `dyn_from_slot` (btb2 registers no interfaces).
pub fn get_dyn<D: ?Sized>(go: &Gc<GameObject>, conv: fn(&crate::engine::scene::CompSlot) -> Option<Gc<D>>) -> Option<Gc<D>> {
    go.comps.iter().filter(|s| !s.c.base().destroyed).find_map(conv)
}

/// `GetComponentsInChildren<VirtualBase>(includeInactive)` (depth first, this object first).
pub fn get_dyn_in_children<D: ?Sized>(go: &Gc<GameObject>, conv: fn(&crate::engine::scene::CompSlot) -> Option<Gc<D>>, include_inactive: bool) -> Vec<Gc<D>> {
    fn walk<D: ?Sized>(g: &Gc<GameObject>, conv: fn(&crate::engine::scene::CompSlot) -> Option<Gc<D>>, inc: bool, out: &mut Vec<Gc<D>>) {
        if !inc && !g.active_in_hierarchy() { return; }
        out.extend(g.comps.iter().filter(|s| !s.c.base().destroyed).filter_map(conv));
        let kids: Vec<_> = g.transform.children.iter().map(|c| c.game_object()).collect();
        for k in &kids { walk(k, conv, inc, out); }
    }
    let mut out = Vec::new();
    walk(go, conv, include_inactive, &mut out);
    out
}

/// `GetComponentInChildren<VirtualBase>()` (active objects only, as Unity 4).
pub fn get_dyn_in_child<D: ?Sized>(go: &Gc<GameObject>, conv: fn(&crate::engine::scene::CompSlot) -> Option<Gc<D>>) -> Option<Gc<D>> {
    get_dyn_in_children(go, conv, false).into_iter().next()
}

/// A tk2dSprite reference as its tk2dBaseSprite base (C# implicit upcast): the same component's slot read
/// through `tk2dBaseSprite::dyn_from_slot`.
pub fn tk_upcast<T: crate::btb2::assembly_c_sharp::tk2d_base_sprite::tk2dBaseSpriteVirtual + ?Sized>(s: &Option<Gc<T>>) -> Option<Gc<dyn crate::btb2::assembly_c_sharp::tk2d_base_sprite::tk2dBaseSpriteVirtual>> {
    let s = s.as_ref()?;
    let a = s.addr();
    let go = tk_go(s);
    go.comps.iter().find(|sl| Rc::as_ptr(&sl.any) as *const u8 as usize == a)
        .and_then(crate::btb2::assembly_c_sharp::tk2d_base_sprite::tk2dBaseSprite::dyn_from_slot)
}

/// Unity `Quaternion * Vector3` with Unity's own formula, which assumes a unit quaternion (glam's
/// `Quat * Vec3` gives a different result for a non-unit one, e.g. after the C# zeroes q.x / q.y).
pub fn quat_mul_v3(q: crate::engine::Quat, v: crate::engine::Vec3) -> crate::engine::Vec3 {
    let num = q.x * 2.0;
    let num2 = q.y * 2.0;
    let num3 = q.z * 2.0;
    let num4 = q.x * num;
    let num5 = q.y * num2;
    let num6 = q.z * num3;
    let num7 = q.x * num2;
    let num8 = q.x * num3;
    let num9 = q.y * num3;
    let num10 = q.w * num;
    let num11 = q.w * num2;
    let num12 = q.w * num3;
    crate::engine::Vec3::new(
        (1.0 - (num5 + num6)) * v.x + (num7 - num12) * v.y + (num8 + num11) * v.z,
        (num7 + num12) * v.x + (1.0 - (num4 + num6)) * v.y + (num9 - num10) * v.z,
        (num8 - num11) * v.x + (num9 + num10) * v.y + (1.0 - (num4 + num5)) * v.z,
    )
}

/// What Unity stores when a non-unit quaternion is assigned to `transform.rotation` / passed to
/// `Instantiate`: the normalized quaternion (identity when its length is ~0).
pub fn quat_normalize_safe(q: crate::engine::Quat) -> crate::engine::Quat {
    let len = q.length();
    if len > 1e-5 { q / len } else { crate::engine::Quat::IDENTITY }
}

/// Unity `Color ==` (squared distance under 9.99999944E-11).
pub fn color_eq(a: crate::engine::Vec4, b: crate::engine::Vec4) -> bool { (a - b).length_squared() < 9.99999944e-11 }

/// `GetComponentInChildren<T>()` for a concrete class (active objects only).
pub fn get_in_child<T: Component>(go: &Gc<GameObject>) -> Option<Gc<T>> {
    fn walk<T: Component>(g: &Gc<GameObject>) -> Option<Gc<T>> {
        if !g.active_in_hierarchy() { return None; }
        if let Some(c) = g.get_component::<T>() { return Some(c); }
        let kids: Vec<_> = g.transform.children.iter().map(|c| c.game_object()).collect();
        kids.iter().find_map(walk::<T>)
    }
    walk(go)
}

/// `Resources.Load(path) as Texture2D`.
pub fn resources_load_texture(path: &str) -> Option<Gc<crate::engine::render::Texture>> {
    use crate::engine::assets;
    for e in assets::resources_find(path) {
        if assets::entry_kind(e) != assets::KIND_TEXTURE { continue; }
        if let Some(t) = assets::texture_asset(e) { return Some(t.tex.clone()); }
    }
    None
}

/// `Resources.Load(path) as Texture2D` for a texture whose pixels the script reads (Unity: Read/Write
/// enabled). PORT: pack textures keep no CPU copy; this one gets it from the pack (same row order as the
/// GPU upload, which is also the CPU copy's order).
pub fn resources_load_texture_readable(path: &str) -> Option<Gc<crate::engine::render::Texture>> {
    use crate::engine::assets;
    for e in assets::resources_find(path) {
        if assets::entry_kind(e) != assets::KIND_TEXTURE { continue; }
        if let Some(t) = assets::texture_asset(e) {
            if t.tex.pixels.is_none() {
                if let Some(px) = assets::texture_rgba(e) { t.tex.m().pixels = Some(px); }
            }
            return Some(t.tex.clone());
        }
    }
    None
}

/// `Texture2D.EncodeToPNG()` (RGBA8; the CPU copy is bottom row first like Unity's, PNG is top row first).
pub fn encode_to_png(tex: &Gc<crate::engine::render::Texture>) -> Vec<u8> {
    let (w, h) = (tex.width, tex.height);
    let px = tex.pixels.clone().unwrap_or_else(|| vec![205u8; (w * h * 4) as usize]);
    let row = w as usize * 4;
    let mut top_down = Vec::with_capacity(px.len());
    for y in (0..h as usize).rev() { top_down.extend_from_slice(&px[y * row..(y + 1) * row]); }
    let mut out = Vec::new();
    {
        let mut enc = png::Encoder::new(&mut out, w, h);
        enc.set_color(png::ColorType::Rgba);
        enc.set_depth(png::BitDepth::Eight);
        let mut wr = enc.write_header().expect("EncodeToPNG");
        wr.write_image_data(&top_down).expect("EncodeToPNG");
    }
    out
}

/// `gameObject.collider.enabled = v` (NullReferenceException when there is no collider, as in C#).
pub fn set_collider_enabled(go: &Gc<GameObject>, v: bool) {
    go.get_component::<crate::engine::physics::Collider>().expect("NullReferenceException: collider").set_enabled(v);
}

/// `transform.localPosition = v`.
pub fn set_local_position(t: &Gc<Transform>, v: Vec3) { t.m().local_position = v; }

/// `Screen.width` / `Screen.height`.
pub fn screen_width() -> i32 { crate::engine::render::screen_size().0 as i32 }
pub fn screen_height() -> i32 { crate::engine::render::screen_size().1 as i32 }

/// Box a value as `object`.
pub fn boxed<T: 'static>(v: T) -> uc::Object { Some(Rc::new(v) as Rc<dyn std::any::Any>) }

/// `(int)x` for a float (C# truncation toward zero; NaN -> int.MinValue like the CLR on x86).
pub fn f2i(x: f32) -> i32 { if x.is_nan() { i32::MIN } else { x as i32 } }

/// C# enum `ToString()` (the variant name; the generated enums derive Debug with the C# names).
pub fn enum_str<E: std::fmt::Debug>(e: E) -> String { format!("{e:?}") }

/// `((E)i).ToString()`: the variant name, or the number when `i` is not a defined value (.NET).
pub fn enum_name_of<E: Copy + std::fmt::Debug>(i: i32, from: fn(i32) -> E, to: fn(E) -> i32) -> String {
    match enum_of(i, from, to) { Some(e) => format!("{e:?}"), None => i.to_string() }
}

/// `(E)i` as a key: `from_i32` maps an undefined value to the default variant; None for an undefined value.
pub fn enum_of<E: Copy>(i: i32, from: fn(i32) -> E, to: fn(E) -> i32) -> Option<E> {
    let e = from(i);
    if to(e) == i { Some(e) } else { None }
}

// ------------------------------------------------------------------ named coroutines

/// `StartCoroutine("name")` (engine named coroutines).
pub fn start_named(owner: &crate::engine::scene::Base, name: &'static str, fut: impl std::future::Future<Output = ()> + 'static) {
    crate::engine::coroutine::start_coroutine_named(owner, name, fut);
}

/// `StopCoroutine("name")`: every coroutine this behaviour started by that name.
pub fn stop_named(owner: &crate::engine::scene::Base, name: &'static str) {
    crate::engine::coroutine::stop_coroutine_named(owner, name);
}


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

// ------------------------------------------------------------------ delegates (Delegate.Combine / Remove)

thread_local! {
    /// Combined delegates: combined Rc address -> (Weak of it, invocation list).
    static MULTI: std::cell::RefCell<std::collections::HashMap<usize, Box<dyn std::any::Any>>> = std::cell::RefCell::new(std::collections::HashMap::new());
    /// Bound handlers: Rc address -> (Weak of it, target address, method name), for C# delegate equality.
    static BOUND: std::cell::RefCell<std::collections::HashMap<usize, Box<dyn std::any::Any>>> = std::cell::RefCell::new(std::collections::HashMap::new());
}

fn rc_addr<F: ?Sized>(r: &Rc<F>) -> usize { Rc::as_ptr(r) as *const u8 as usize }

/// `new SomeDelegate(target.Method)`: the closure, remembered as (target, method) so that a later
/// `-= target.Method` (a new closure) removes it, as C# compares delegates by target and method.
pub fn bind<F: ?Sized + 'static>(target: usize, method: &'static str, f: Rc<F>) -> Option<Rc<F>> {
    let k = rc_addr(&f);
    BOUND.with(|m| {
        let mut m = m.borrow_mut();
        m.retain(|_, e| !e.downcast_ref::<(std::rc::Weak<F>, usize, &'static str)>().map(|(w, _, _)| w.strong_count() == 0).unwrap_or(false));
        m.insert(k, Box::new((Rc::downgrade(&f), target, method)));
    });
    Some(f)
}

fn bound_key<F: ?Sized + 'static>(r: &Rc<F>) -> Option<(usize, &'static str)> {
    let k = rc_addr(r);
    BOUND.with(|m| {
        let m = m.borrow();
        let e = m.get(&k)?.downcast_ref::<(std::rc::Weak<F>, usize, &'static str)>()?;
        let alive = e.0.upgrade()?;
        if rc_addr(&alive) != k { return None; }
        Some((e.1, e.2))
    })
}

fn same_delegate<F: ?Sized + 'static>(a: &Rc<F>, b: &Rc<F>) -> bool {
    if rc_addr(a) == rc_addr(b) { return true; }
    match (bound_key(a), bound_key(b)) { (Some(x), Some(y)) => x == y, _ => false }
}

fn invocation_list<F: ?Sized + 'static>(d: &Option<Rc<F>>) -> Vec<Rc<F>> {
    let Some(r) = d else { return Vec::new() };
    let k = rc_addr(r);
    let found = MULTI.with(|m| {
        let m = m.borrow();
        let e = m.get(&k)?.downcast_ref::<(std::rc::Weak<F>, Vec<Rc<F>>)>()?;
        let alive = e.0.upgrade()?;
        if rc_addr(&alive) != k { return None; }
        Some(e.1.clone())
    });
    found.unwrap_or_else(|| vec![r.clone()])
}

fn from_list<F: ?Sized + 'static>(list: Vec<Rc<F>>, make: fn(Vec<Rc<F>>) -> Rc<F>) -> Option<Rc<F>> {
    match list.len() {
        0 => None,
        1 => Some(list[0].clone()),
        _ => {
            let r = make(list.clone());
            let k = rc_addr(&r);
            MULTI.with(|m| {
                let mut m = m.borrow_mut();
                m.retain(|_, e| !e.downcast_ref::<(std::rc::Weak<F>, Vec<Rc<F>>)>().map(|(w, _)| w.strong_count() == 0).unwrap_or(false));
                m.insert(k, Box::new((Rc::downgrade(&r), list)));
            });
            Some(r)
        }
    }
}

/// `Delegate.Combine(a, b)`.
pub fn combine<F: ?Sized + 'static>(a: &Option<Rc<F>>, b: &Option<Rc<F>>, make: fn(Vec<Rc<F>>) -> Rc<F>) -> Option<Rc<F>> {
    if a.is_none() { return b.clone(); }
    if b.is_none() { return a.clone(); }
    let mut l = invocation_list(a);
    l.extend(invocation_list(b));
    from_list(l, make)
}

/// `Delegate.Remove(a, b)`: removes the last occurrence of b's invocation list from a's.
pub fn remove<F: ?Sized + 'static>(a: &Option<Rc<F>>, b: &Option<Rc<F>>, make: fn(Vec<Rc<F>>) -> Rc<F>) -> Option<Rc<F>> {
    if a.is_none() || b.is_none() { return a.clone(); }
    let la = invocation_list(a);
    let lb = invocation_list(b);
    if lb.len() > la.len() { return a.clone(); }
    let mut i = (la.len() - lb.len()) as isize;
    while i >= 0 {
        let s = i as usize;
        if (0..lb.len()).all(|j| same_delegate(&la[s + j], &lb[j])) {
            let mut l = la.clone();
            l.drain(s..s + lb.len());
            return from_list(l, make);
        }
        i -= 1;
    }
    a.clone()
}

/// Invoker for parameterless delegates.
pub fn make0(v: Vec<Rc<dyn Fn()>>) -> Rc<dyn Fn()> { Rc::new(move || { for f in &v { f(); } }) }
/// Invoker for one-argument delegates.
pub fn make1<A: Clone + 'static>(v: Vec<Rc<dyn Fn(A)>>) -> Rc<dyn Fn(A)> {
    Rc::new(move |a: A| { for f in &v { f(a.clone()); } })
}
/// Invoker for two-argument delegates.
pub fn make2<A: Clone + 'static, B: Clone + 'static>(v: Vec<Rc<dyn Fn(A, B)>>) -> Rc<dyn Fn(A, B)> {
    Rc::new(move |a: A, b: B| { for f in &v { f(a.clone(), b.clone()); } })
}

/// Invoker for four-argument delegates.
pub fn make4<A: Clone + 'static, B: Clone + 'static, C: Clone + 'static, D: Clone + 'static>(v: Vec<Rc<dyn Fn(A, B, C, D)>>) -> Rc<dyn Fn(A, B, C, D)> {
    Rc::new(move |a: A, b: B, c: C, d: D| { for f in &v { f(a.clone(), b.clone(), c.clone(), d.clone()); } })
}

/// `event += handler` on a C# event stored as a list of handlers.
pub fn event_add<F: ?Sized>(ev: &mut Vec<Rc<F>>, h: Option<Rc<F>>) { if let Some(h) = h { ev.push(h); } }
/// `event -= handler`: removes the last equal handler.
pub fn event_remove<F: ?Sized + 'static>(ev: &mut Vec<Rc<F>>, h: Option<Rc<F>>) {
    if let Some(h) = h {
        if let Some(i) = ev.iter().rposition(|e| same_delegate(e, &h)) { ev.remove(i); }
    }
}

/// Address of a Gc (delegate target identity).
pub fn addr<T: ?Sized>(g: &Gc<T>) -> usize { g.addr() }

// ------------------------------------------------------------------ MiniJSON results

/// `Json.Deserialize(text) is Dictionary<string, object> d`: the dictionary when the object is one. MiniJSON's
/// port (another job) boxes objects in an `Rc`; the plain, Gc (UnsafeCell) and RefCell boxings are all accepted.
pub fn json_dict(o: &uc::Object) -> Option<uc::Dictionary<String, uc::Object>> {
    let a = o.as_ref()?;
    if let Some(d) = a.downcast_ref::<uc::Dictionary<String, uc::Object>>() { return Some(d.clone()); }
    if let Some(d) = a.downcast_ref::<std::cell::UnsafeCell<uc::Dictionary<String, uc::Object>>>() {
        // SAFETY: single-threaded game objects, read only here (same rule as engine::Gc).
        return Some(unsafe { (*d.get()).clone() });
    }
    if let Some(d) = a.downcast_ref::<std::cell::RefCell<uc::Dictionary<String, uc::Object>>>() { return Some(d.borrow().clone()); }
    None
}

/// C# `obj.ToString()` for the values MiniJSON / the game box as `object` (string, long, double, int, float,
/// bool, enums are boxed by callers as their name strings). Other objects print their .NET type name.
pub fn object_to_string(o: &uc::Object) -> String {
    let Some(a) = o.as_ref() else { return String::new() };
    if let Some(s) = a.downcast_ref::<String>() { return s.clone(); }
    if let Some(s) = a.downcast_ref::<&'static str>() { return s.to_string(); }
    if let Some(v) = a.downcast_ref::<i64>() { return v.to_string(); }
    if let Some(v) = a.downcast_ref::<i32>() { return v.to_string(); }
    if let Some(v) = a.downcast_ref::<f64>() { return f64_str(*v); }
    if let Some(v) = a.downcast_ref::<f32>() { return f32_str(*v); }
    if let Some(v) = a.downcast_ref::<bool>() { return bool_str(*v); }
    if a.downcast_ref::<Vec<uc::Object>>().is_some() { return "System.Collections.Generic.List`1[System.Object]".to_string(); }
    if json_dict(o).is_some() { return "System.Collections.Generic.Dictionary`2[System.String,System.Object]".to_string(); }
    "System.Object".to_string()
}

/// `dt.ToString("yyyy-MM-dd HH:mm:ss")`.
pub fn dt_format_sql(t: uc::DateTime) -> String {
    let (y, m, d, h, mi, se) = dt_parts(t);
    format!("{y:04}-{m:02}-{d:02} {h:02}:{mi:02}:{se:02}")
}

// ------------------------------------------------------------------ SendMessage (MessageController)

/// `gameObject.SendMessage(msg.methodName, msg, SendMessageOptions.DontRequireReceiver)` (engine/messages.rs;
/// the `_X` receivers are registered by name in btb2's messages registry).
pub fn send_message(go: &Gc<GameObject>, msg: &Gc<dyn crate::btb2::assembly_c_sharp::message::MessageVirtual>) {
    use crate::engine::messages::{send_message, SendMessageOptions};
    let name = msg.message().method_name.clone();
    send_message(go, &name, Some(msg.clone().into_any_rc()), SendMessageOptions::DontRequireReceiver);
}

// ================================================================ SaveFile <-> file (BinaryFormatter stand-in)

use crate::btb2::assembly_c_sharp::save_file::SaveFile;

trait SaveVisit {
    fn i32(&mut self, v: &mut i32);
    fn i64(&mut self, v: &mut i64);
    fn f32(&mut self, v: &mut f32);
    fn bool(&mut self, v: &mut bool);
    fn str(&mut self, v: &mut String);
    fn vi32(&mut self, v: &mut Vec<i32>) { let mut n = v.len() as i32; self.i32(&mut n); v.resize(n.max(0) as usize, 0); for x in v.iter_mut() { self.i32(x); } }
    fn vf32(&mut self, v: &mut Vec<f32>) { let mut n = v.len() as i32; self.i32(&mut n); v.resize(n.max(0) as usize, 0.0); for x in v.iter_mut() { self.f32(x); } }
    fn vbool(&mut self, v: &mut Vec<bool>) { let mut n = v.len() as i32; self.i32(&mut n); v.resize(n.max(0) as usize, false); for x in v.iter_mut() { self.bool(x); } }
    fn vstr(&mut self, v: &mut Vec<String>) { let mut n = v.len() as i32; self.i32(&mut n); v.resize(n.max(0) as usize, String::new()); for x in v.iter_mut() { self.str(x); } }
    fn vu8(&mut self, v: &mut Vec<u8>) {
        let mut n = v.len() as i32;
        self.i32(&mut n);
        v.resize(n.max(0) as usize, 0);
        for x in v.iter_mut() { let mut b = *x as i32; self.i32(&mut b); *x = b as u8; }
    }
    fn dt(&mut self, v: &mut uc::DateTime) { self.i64(&mut v.ticks); }
    fn ts(&mut self, v: &mut uc::TimeSpan) { self.i64(&mut v.ticks); }
}

struct SaveWriter(Vec<u8>);
impl SaveVisit for SaveWriter {
    fn i32(&mut self, v: &mut i32) { self.0.extend_from_slice(&v.to_le_bytes()); }
    fn i64(&mut self, v: &mut i64) { self.0.extend_from_slice(&v.to_le_bytes()); }
    fn f32(&mut self, v: &mut f32) { self.0.extend_from_slice(&v.to_bits().to_le_bytes()); }
    fn bool(&mut self, v: &mut bool) { self.0.push(*v as u8); }
    fn str(&mut self, v: &mut String) { let mut n = v.len() as i32; self.i32(&mut n); self.0.extend_from_slice(v.as_bytes()); }
}

struct SaveReader<'a> { b: &'a [u8], p: usize, bad: bool }
impl<'a> SaveReader<'a> {
    fn take(&mut self, n: usize) -> &'a [u8] {
        if self.bad || self.p + n > self.b.len() { self.bad = true; return &[]; }
        let s = &self.b[self.p..self.p + n];
        self.p += n;
        s
    }
}
impl<'a> SaveVisit for SaveReader<'a> {
    fn i32(&mut self, v: &mut i32) { let s = self.take(4); if s.len() == 4 { *v = i32::from_le_bytes([s[0], s[1], s[2], s[3]]); } }
    fn i64(&mut self, v: &mut i64) { let s = self.take(8); if s.len() == 8 { let mut a = [0u8; 8]; a.copy_from_slice(s); *v = i64::from_le_bytes(a); } }
    fn f32(&mut self, v: &mut f32) { let s = self.take(4); if s.len() == 4 { *v = f32::from_bits(u32::from_le_bytes([s[0], s[1], s[2], s[3]])); } }
    fn bool(&mut self, v: &mut bool) { let s = self.take(1); if s.len() == 1 { *v = s[0] != 0; } }
    fn str(&mut self, v: &mut String) {
        let mut n = 0i32;
        self.i32(&mut n);
        if n < 0 { self.bad = true; return; }
        let s = self.take(n as usize);
        if !self.bad { *v = String::from_utf8_lossy(s).into_owned(); }
    }
    // Lengths are checked before growing a list so a damaged file cannot ask for gigabytes.
    fn vi32(&mut self, v: &mut Vec<i32>) { let mut n = 0; self.i32(&mut n); if n < 0 || n as usize > self.b.len() { self.bad = true; return; } v.clear(); v.resize(n as usize, 0); for x in v.iter_mut() { self.i32(x); } }
    fn vf32(&mut self, v: &mut Vec<f32>) { let mut n = 0; self.i32(&mut n); if n < 0 || n as usize > self.b.len() { self.bad = true; return; } v.clear(); v.resize(n as usize, 0.0); for x in v.iter_mut() { self.f32(x); } }
    fn vbool(&mut self, v: &mut Vec<bool>) { let mut n = 0; self.i32(&mut n); if n < 0 || n as usize > self.b.len() { self.bad = true; return; } v.clear(); v.resize(n as usize, false); for x in v.iter_mut() { self.bool(x); } }
    fn vstr(&mut self, v: &mut Vec<String>) { let mut n = 0; self.i32(&mut n); if n < 0 || n as usize > self.b.len() { self.bad = true; return; } v.clear(); v.resize(n as usize, String::new()); for x in v.iter_mut() { self.str(x); } }
    fn vu8(&mut self, v: &mut Vec<u8>) { let mut n = 0; self.i32(&mut n); if n < 0 || n as usize > self.b.len() { self.bad = true; return; } v.clear(); v.resize(n as usize, 0); for x in v.iter_mut() { let mut b = 0; self.i32(&mut b); *x = b as u8; } }
}

macro_rules! en {
    ($v:expr, $f:expr, $t:ty) => {{
        let mut i = $f.clone() as i32;
        $v.i32(&mut i);
        $f = <$t>::from_i32(i);
    }};
}

macro_rules! ven {
    ($v:expr, $f:expr, $t:ty) => {{
        let mut iv: Vec<i32> = $f.iter().map(|e| *e as i32).collect();
        $v.vi32(&mut iv);
        $f = iv.into_iter().map(<$t>::from_i32).collect();
    }};
}

fn vts(v: &mut dyn SaveVisit, x: &mut Vec<uc::TimeSpan>) {
    let mut t: Vec<i64> = x.iter().map(|e| e.ticks).collect();
    let mut n = t.len() as i32;
    v.i32(&mut n);
    t.resize(n.max(0) as usize, 0);
    for e in t.iter_mut() { v.i64(e); }
    *x = t.into_iter().map(|ticks| uc::TimeSpan { ticks }).collect();
}

fn vdt(v: &mut dyn SaveVisit, x: &mut Vec<uc::DateTime>) {
    let mut t: Vec<i64> = x.iter().map(|e| e.ticks).collect();
    let mut n = t.len() as i32;
    v.i32(&mut n);
    t.resize(n.max(0) as usize, 0);
    for e in t.iter_mut() { v.i64(e); }
    *x = t.into_iter().map(|ticks| uc::DateTime { ticks }).collect();
}

/// Every field of SaveFile in declaration order (SaveFile.cs); BinaryFormatter also writes every field of the
/// [Serializable] class, so the same fields round-trip.
fn visit_save_file(s: &mut SaveFile, v: &mut dyn SaveVisit) {
    use crate::btb2::assembly_c_sharp::boss_id::BossID;
    use crate::btb2::assembly_c_sharp::boss_purchase_state::BossPurchaseState;
    use crate::btb2::assembly_c_sharp::free_coins_task_type::FreeCoinsTaskType;
    use crate::btb2::assembly_c_sharp::iap_item::IAPItem;
    use crate::btb2::assembly_c_sharp::language::Language;
    use crate::btb2::assembly_c_sharp::objective_id::ObjectiveID;
    use crate::btb2::assembly_c_sharp::objective_state::ObjectiveState;
    use crate::btb2::assembly_c_sharp::stage_id::StageID;
    use crate::btb2::assembly_c_sharp::stage_state::StageState;
    use crate::btb2::assembly_c_sharp::weapon_id::WeaponID;
    v.i32(&mut s.battle_run_ad_count);
    v.bool(&mut s.can_do_photo);
    en!(v, s.custom_boss_costume, BossID);
    v.str(&mut s.custom_boss_name);
    v.bool(&mut s.prompt_copy_regular_save_files);
    v.vbool(&mut s.is_new_weapon);
    v.vstr(&mut s.all_stored_receipts);
    v.bool(&mut s.previous_receipts_stored);
    v.i32(&mut s.in_game_free_reward_show_count);
    v.i32(&mut s.in_game_free_reward_ignore_count);
    v.i32(&mut s.default_in_game_free_reward_amount);
    v.i32(&mut s.objective_ex_mark_count);
    v.bool(&mut s.is_low_healing_rate);
    v.bool(&mut s.is_hacker);
    en!(v, s.language, Language);
    v.f32(&mut s.game_volume);
    v.f32(&mut s.boss_voice_volume);
    v.bool(&mut s.boss_talk_bubble_is_on);
    v.str(&mut s.ghid);
    v.str(&mut s.player_name);
    v.ts(&mut s.device_time_offset);
    v.f32(&mut s.xp);
    v.i32(&mut s.level);
    v.f32(&mut s.coins);
    v.f32(&mut s.diamonds);
    v.bool(&mut s.workshop_unlocked);
    v.i32(&mut s.revives);
    v.i32(&mut s.save_count);
    v.bool(&mut s.need_to_prompt_rate);
    v.i32(&mut s.rate_promt_count_left);
    v.vi32(&mut s.boss_die_count);
    v.i32(&mut s.total_kill_count);
    v.str(&mut s.last_saved_version);
    en!(v, s.last_selected_weapon, WeaponID);
    v.ts(&mut s.total_game_time);
    v.i32(&mut s.pirate_tokens);
    v.i32(&mut s.free_pirate_continue_left);
    v.dt(&mut s.last_promotion_collected_date_time);
    v.f32(&mut s.drop_item_timer);
    v.i32(&mut s.drop_item_kill_counter);
    en!(v, s.last_selected_stage, StageID);
    v.bool(&mut s.last_selected_map);
    en!(v, s.last_selected_boss, BossID);
    v.str(&mut s.backup_iap_product_identifier);
    v.str(&mut s.backup_iap_base64_encoded_transaction_receipt);
    v.str(&mut s.device_id);
    v.dt(&mut s.last_connect_to_gh_server_time);
    v.dt(&mut s.last_stats_submission_time);
    v.dt(&mut s.last_saved_date_time);
    v.i32(&mut s.tap_joy_com_shown_count);
    v.str(&mut s.push_notification_token);
    v.vi32(&mut s.free_coin_task_left);
    en!(v, s.current_free_coins_task_type, FreeCoinsTaskType);
    v.bool(&mut s.need_to_reward_free_coin_task_on_start_up);
    v.i32(&mut s.free_diamonds_task_left);
    v.bool(&mut s.need_to_reward_free_diamond_task_on_start_up);
    v.dt(&mut s.last_daily_reward_received_time);
    v.dt(&mut s.free_pirate_token_used_time);
    v.bool(&mut s.is_pirate_token_time_running);
    v.str(&mut s.installed_version);
    v.dt(&mut s.installed_date_time);
    v.bool(&mut s.need_to_update_installed_date_time_from_server);
    v.bool(&mut s.is_first_day_playing);
    v.i32(&mut s.stages_unlocked);
    v.i32(&mut s.objectives_completed);
    v.i32(&mut s.total_weapons_bought);
    v.i32(&mut s.total_weapons_upgraded);
    v.i32(&mut s.total_weapon_part_collected);
    v.i32(&mut s.total_assemble_weapon_count);
    v.i32(&mut s.coin_weapons_bought);
    v.i32(&mut s.unique_weapons_bought);
    v.i32(&mut s.coin_weapons_upgraded);
    v.i32(&mut s.unique_weapons_upgraded);
    v.i32(&mut s.weapons_sped_up);
    v.f32(&mut s.coins_spent_coin_weapon_upgrade);
    v.f32(&mut s.coins_spent_unique_weapon_upgrade);
    ven!(v, s.purchased_iap_type, IAPItem);
    vts(v, &mut s.purchased_iap_play_time);
    v.vi32(&mut s.purchased_iap_level);
    v.i32(&mut s.total_iap_bought);
    v.f32(&mut s.total_iap_spending_in_usd);
    v.f32(&mut s.total_iap_spending);
    v.vi32(&mut s.weapon_level);
    vdt(v, &mut s.weapon_assemble_start_time);
    ven!(v, s.boss_purchase_states, BossPurchaseState);
    ven!(v, s.stage_states, StageState);
    vdt(v, &mut s.stage_construction_start_times);
    v.vi32(&mut s.stage0_saved_vars);
    v.vi32(&mut s.stage1_saved_vars);
    v.vi32(&mut s.stage2_saved_vars);
    v.vi32(&mut s.stage3_saved_vars);
    v.vi32(&mut s.stage4_saved_vars);
    v.vi32(&mut s.stage5_saved_vars);
    v.vi32(&mut s.stage6_saved_vars);
    v.vi32(&mut s.stage7_saved_vars);
    v.vi32(&mut s.stage8_saved_vars);
    v.vi32(&mut s.stage9_saved_vars);
    v.vi32(&mut s.stage10_saved_vars);
    v.vi32(&mut s.stage11_saved_vars);
    v.vi32(&mut s.weapon_part_count);
    v.vbool(&mut s.weapon_part_has_found);
    ven!(v, s.objective_state, ObjectiveState);
    ven!(v, s.objective_id, ObjectiveID);
    v.vi32(&mut s.objective_complete_count);
    v.vi32(&mut s.all_narrator_message_times_has_shown_key);
    v.vi32(&mut s.all_narrator_message_times_has_shown_value);
    v.vf32(&mut s.saved_iap_price);
    v.vstr(&mut s.saved_iap_formatted_price);
    v.str(&mut s.saved_iap_currency_symbol);
    v.str(&mut s.saved_iap_currency_code);
    v.bool(&mut s.can_do_first_time_bonus);
    v.bool(&mut s.is_doing_first_time_bonus);
    v.i32(&mut s.iap_promotion_count_left);
    v.bool(&mut s.show_free_diamond_button);
    v.bool(&mut s.can_cut_limbs_and_bullet_holes);
    v.f32(&mut s.boss_recover_wait_time);
    v.f32(&mut s.boss_recover_wait_time_min);
    v.f32(&mut s.dramatic_kill_chance);
    v.f32(&mut s.boss_death_ads_wait);
    v.f32(&mut s.boss_kill_coins);
    v.f32(&mut s.boss_kill_dramatic_coins);
    v.f32(&mut s.boss_groan_chance);
    v.f32(&mut s.boss_say_message_chance);
    v.f32(&mut s.boss_random_action_wait);
    v.f32(&mut s.boss_default_heal_rate);
    v.f32(&mut s.boss_death_heal_rate);
    v.f32(&mut s.boss_fast_recover_power_up_rate);
    v.f32(&mut s.boos_default_hp);
    v.i32(&mut s.max_level_cap);
    v.f32(&mut s.boss_weapon_part_drop_chance);
    v.f32(&mut s.free_coin_task_reward_amount);
    v.i32(&mut s.default_coins_on_ground);
    v.i32(&mut s.default_diamonds_on_ground);
    v.i32(&mut s.initial_boost_weapons_unlocked);
    v.f32(&mut s.initial_boost_rate);
    v.i32(&mut s.num_coins_per_diamond_sell);
    v.i32(&mut s.chest_game_continue_max_time);
    v.f32(&mut s.chest_game_heart_value);
    v.f32(&mut s.chest_game_diamond_value);
    v.f32(&mut s.chest_game_coin_value);
    v.i32(&mut s.chest_game_play_cost);
    v.i32(&mut s.pirate_continue_cost1);
    v.i32(&mut s.pirate_continue_cost2);
    v.i32(&mut s.pirate_continue_cost3);
    v.i32(&mut s.pirate_continue_cost4);
    v.i32(&mut s.pirate_continue_cost5);
    v.i32(&mut s.pirate_continue_cost6);
    v.i32(&mut s.pirate_continue_cost7);
    v.i32(&mut s.pirate_continue_cost8);
    v.f32(&mut s.time_to_show_speed_up_button);
    v.dt(&mut s.iap_promotion_start_time);
    v.f32(&mut s.iap_promotion_duration_in_hours);
    v.f32(&mut s.iap_promotion_percentage);
    v.i32(&mut s.iap_promotion_max_count);
    v.f32(&mut s.first_time_bonus_percentage);
    v.f32(&mut s.max_drop_item_time);
    v.f32(&mut s.time_decreased_by_kill);
    v.i32(&mut s.max_drop_item_kill_count);
    v.i32(&mut s.level_to_start_showing_ads);
    v.i32(&mut s.level_to_start_showing_gh_ads);
    v.f32(&mut s.seconds_to_reward_free_coin_task);
    v.f32(&mut s.boss_death_show_ads_percentage);
    v.f32(&mut s.boss_death_show_gh_message_percentage);
    v.i32(&mut s.daily_check_out_game_free_coin_count);
    v.i32(&mut s.daily_check_out_game_free_diamond_count);
    v.f32(&mut s.free_diamond_task_reward_amount);
    v.bool(&mut s.enable_tapjoy);
    v.bool(&mut s.enable_kiip);
    v.bool(&mut s.enable_play_haven);
    v.bool(&mut s.enable_chartboost);
    v.bool(&mut s.enable_flurry);
    v.f32(&mut s.boss_death_ads_tapjoy_percentage);
    v.f32(&mut s.boss_death_ads_kiip_percentage);
    v.f32(&mut s.boss_death_ads_play_haven_percentage);
    v.f32(&mut s.boss_death_ads_chartboost_percentage);
    v.f32(&mut s.boss_death_ads_flurry_percentage);
    v.f32(&mut s.free_coins_tapjoy_percentage);
    v.f32(&mut s.free_coins_kiip_percentage);
    v.f32(&mut s.free_coins_play_haven_percentage);
    v.f32(&mut s.free_coins_chartboost_percentage);
    v.f32(&mut s.free_coins_flurry_percentage);
    v.f32(&mut s.free_diamonds_tapjoy_percentage);
    v.f32(&mut s.free_diamonds_kiip_percentage);
    v.f32(&mut s.free_diamonds_play_haven_percentage);
    v.f32(&mut s.free_diamonds_chartboost_percentage);
    v.f32(&mut s.free_diamonds_flurry_percentage);
    v.f32(&mut s.more_games_tapjoy_percentage);
    v.f32(&mut s.more_games_kiip_percentage);
    v.f32(&mut s.more_games_play_haven_percentage);
    v.f32(&mut s.more_games_chartboost_percentage);
    v.f32(&mut s.more_games_flurry_percentage);
    v.i32(&mut s.coins1_amount);
    v.i32(&mut s.coins2_amount);
    v.i32(&mut s.coins3_amount);
    v.i32(&mut s.coins4_amount);
    v.i32(&mut s.coins5_amount);
    v.i32(&mut s.coins6_amount);
    v.i32(&mut s.diamonds1_amount);
    v.i32(&mut s.diamonds2_amount);
    v.i32(&mut s.diamonds3_amount);
    v.i32(&mut s.diamonds4_amount);
    v.i32(&mut s.diamonds5_amount);
    v.i32(&mut s.diamonds6_amount);
    v.bool(&mut s.show_coin_pack5);
    v.bool(&mut s.show_coin_pack6);
    v.bool(&mut s.show_diamond_pack5);
    v.bool(&mut s.show_diamond_pack6);
    v.f32(&mut s.default_coins1_cost);
    v.f32(&mut s.default_coins2_cost);
    v.f32(&mut s.default_coins3_cost);
    v.f32(&mut s.default_coins4_cost);
    v.f32(&mut s.default_coins5_cost);
    v.f32(&mut s.default_coins6_cost);
    v.f32(&mut s.default_diamonds1_cost);
    v.f32(&mut s.default_diamonds2_cost);
    v.f32(&mut s.default_diamonds3_cost);
    v.f32(&mut s.default_diamonds4_cost);
    v.f32(&mut s.default_diamonds5_cost);
    v.f32(&mut s.default_diamonds6_cost);
    v.str(&mut s.latest_version);
    v.f32(&mut s.auto_save_duration);
    v.f32(&mut s.server_vars_check_wait);
    v.f32(&mut s.minutes_to_show_announcement);
    v.f32(&mut s.hours_to_next_free_pirate_token);
    v.bool(&mut s.need_internet_to_collect_weapon);
    v.f32(&mut s.speed_up_cost_diamond_ratio);
    v.i32(&mut s.hours_to_show_notification1);
    v.i32(&mut s.hours_to_show_notification2);
    v.bool(&mut s.is_in_review);
    v.i32(&mut s.min_level_to_show_blood);
    v.i32(&mut s.i_ap_stats_track_count);
    ven!(v, s.fast_assemble_weapons, WeaponID);
    v.vi32(&mut s.chest_game_template_diamond_spent);
    v.vi32(&mut s.chest_game_template_play_count);
    v.f32(&mut s.diamonds_spent_total);
    v.f32(&mut s.diamonds_spent_weapon_parts_common);
    v.f32(&mut s.diamonds_spent_weapon_parts_unique);
    v.f32(&mut s.diamonds_spent_weapon_assemble_speed_up);
    v.f32(&mut s.diamonds_spent_stage_buy);
    v.f32(&mut s.diamonds_spent_stage_speed_up);
    v.f32(&mut s.diamonds_spent_revive);
    v.f32(&mut s.diamonds_spent_chest_game_play);
    v.f32(&mut s.diamonds_spent_boss_buy);
    v.vf32(&mut s.diamonds_spent_chest_game_continue);
    v.i32(&mut s.total_iap_convert);
    v.vstr(&mut s.iap_convert_type_and_note);
    v.f32(&mut s.total_coins_earnt);
    v.f32(&mut s.total_diamonds_earnt);
    v.f32(&mut s.total_hearts_earnt);
    v.vf32(&mut s.coins_earnt_type);
    v.vf32(&mut s.diamonds_earnt_type);
    v.vf32(&mut s.hearts_earnt_type);
    v.i32(&mut s.last_logged_play_time_minute);
}

const SAVE_MAGIC: &[u8; 8] = b"BTB2SAVE";
const SAVE_VERSION: i32 = 1;

/// `binaryFormatter.Serialize(stream, saveFile)`: the bytes of one SaveFile. PORT: BinaryFormatter's NRBF
/// stream is replaced by this field-by-field layout ("BTB2SAVE" + version + every field).
pub fn save_file_to_bytes(s: &Gc<SaveFile>) -> Vec<u8> {
    let mut w = SaveWriter(SAVE_MAGIC.to_vec());
    let mut ver = SAVE_VERSION;
    w.i32(&mut ver);
    visit_save_file(s.m(), &mut w);
    w.0
}
/// `binaryFormatter.Deserialize(stream)`: Err(reason) where BinaryFormatter throws a SerializationException.
pub fn save_file_from_bytes(b: &[u8]) -> Result<Gc<SaveFile>, String> {
    if b.len() < 12 || &b[..8] != SAVE_MAGIC { return Err("not a BTB2 save file".to_string()); }
    let mut r = SaveReader { b, p: 8, bad: false };
    let mut ver = 0;
    r.i32(&mut ver);
    if ver != SAVE_VERSION { return Err(format!("unknown save file version {ver}")); }
    // BinaryFormatter does not run the constructor or field initialisers; every field is then overwritten.
    let mut s = SaveFile::default();
    visit_save_file(&mut s, &mut r);
    if r.bad { return Err("End of Stream encountered before parsing was completed.".to_string()); }
    Ok(Gc::new(s))
}
