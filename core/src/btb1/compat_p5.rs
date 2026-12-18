//! Helpers for job p5 (EZ GUI: SpriteRoot/SpriteText/SpriteManager...). Small .NET / UnityEngine pieces the
//! engine has no direct call for, written to Unity 4's behaviour, plus casts between the skeleton's trait
//! objects (C# `x is T` / `(T)x` on a base or interface reference) and C# multicast delegates.

use crate::btb1::assembly_c_sharp as cs;
use crate::btb1::assembly_c_sharp::i_control::IControl;
use crate::btb1::assembly_c_sharp::i_sprite_mesh::ISpriteMesh;
use crate::btb1::assembly_c_sharp::sprite_root::SpriteRootVirtual;
use crate::btb1::unity_compat as uc;
use crate::engine::scene::{CompSlot, Component};
use crate::engine::ui::Rect;
use crate::engine::{Gc, Vec2, Vec3, Vec4};
use std::any::Any;
use std::cell::{RefCell, UnsafeCell};
use std::collections::HashMap;
use std::rc::{Rc, Weak};

// ---------------------------------------------------------------- UnityEngine.Rect setters (Unity 4)

/// `r.xMax = v` (Rect keeps xMin, width = v - xMin).
pub fn rect_set_x_max(r: &mut Rect, v: f32) { r.width = v - r.x; }
/// `r.yMax = v`.
pub fn rect_set_y_max(r: &mut Rect, v: f32) { r.height = v - r.y; }
/// `Rect.MinMaxRect(l, t, r, b)` (Unity 4 names: left, top=yMin, right, bottom=yMax).
pub fn rect_min_max(xmin: f32, ymin: f32, xmax: f32, ymax: f32) -> Rect { Rect::new(xmin, ymin, xmax - xmin, ymax - ymin) }

// ---------------------------------------------------------------- Mathf (Unity 4)

pub fn clamp(v: f32, min: f32, max: f32) -> f32 {
    if v < min { min } else if v > max { max } else { v }
}
pub fn clamp_i(v: i32, min: i32, max: i32) -> i32 {
    if v < min { min } else if v > max { max } else { v }
}
pub fn clamp01(v: f32) -> f32 {
    if v < 0.0 { 0.0 } else if v > 1.0 { 1.0 } else { v }
}
/// `Mathf.Lerp` (t clamped to 0..1).
pub fn lerp(a: f32, b: f32, t: f32) -> f32 { a + (b - a) * clamp01(t) }
pub fn max(a: f32, b: f32) -> f32 { if a > b { a } else { b } }
pub fn min(a: f32, b: f32) -> f32 { if a < b { a } else { b } }
pub fn max_i(a: i32, b: i32) -> i32 { if a > b { a } else { b } }
pub fn min_i(a: i32, b: i32) -> i32 { if a < b { a } else { b } }

/// `Vector3.Normalize(v)` (zero below magnitude 1e-5).
pub fn v3_normalize(v: Vec3) -> Vec3 {
    let m = v.length();
    if m > 1e-5 { v / m } else { Vec3::ZERO }
}
/// Unity 4 `Vector2 == Vector2` (squared distance below 1e-10).
pub fn v2_eq(a: Vec2, b: Vec2) -> bool { (a - b).length_squared() < 9.99999944E-11 }
/// Unity 4 `Vector3 == Vector3`.
pub fn v3_eq(a: Vec3, b: Vec3) -> bool { (a - b).length_squared() < 9.99999944E-11 }
/// `Vector3.Distance(a, b)`.
pub fn v3_distance(a: Vec3, b: Vec3) -> f32 { (a - b).length() }

/// `new Plane(inNormal, inPoint).GetDistanceToPoint(p)`.
pub fn plane_distance_to_point(in_normal: Vec3, in_point: Vec3, p: Vec3) -> f32 {
    let normal = v3_normalize(in_normal);
    let distance = -normal.dot(in_point);
    normal.dot(p) + distance
}

/// `Color * Color` (component-wise).
pub fn color_mul(a: Vec4, b: Vec4) -> Vec4 { a * b }

// ---------------------------------------------------------------- .NET strings

/// C# `int.Parse(s)` (NumberStyles.Integer, invariant): leading/trailing white space and a sign allowed.
/// A bad string throws FormatException (here: a panic, caught per message by engine/guard.rs like Unity).
pub fn int_parse(s: &str) -> i32 {
    match s.trim().parse::<i32>() {
        Ok(v) => v,
        Err(_) => panic!("FormatException: Input string was not in the correct format (int.Parse \"{s}\")"),
    }
}
/// `int.Parse(s, NumberStyles.AllowHexSpecifier)`: hex digits only, no sign, no white space.
pub fn int_parse_hex(s: &str) -> Option<i32> {
    if s.is_empty() || !s.chars().all(|c| c.is_ascii_hexdigit()) { return None; }
    u32::from_str_radix(s, 16).ok().map(|v| v as i32)
}
/// C# `float.Parse(s)` on the game's Mono (invariant).
pub fn float_parse(s: &str) -> f32 {
    // NumberStyles.Float allows leading/trailing white space (the font files end lines with "\r").
    match crate::engine::clr::try_parse_f32(s.trim()) {
        Some(v) => v,
        None => panic!("FormatException: Input string was not in the correct format (float.Parse \"{s}\")"),
    }
}
/// C# `s.Split(params char[] separators)`: every piece, empty ones included.
pub fn split_chars(s: &str, seps: &[char]) -> Vec<String> { s.split(|c: char| seps.contains(&c)).map(|x| x.to_string()).collect() }
/// C# `s.Trim()` (Unicode white space).
pub fn trim(s: &str) -> String { s.trim().to_string() }
/// C# `s.Trim(c)`.
pub fn trim_char(s: &str, c: char) -> String { s.trim_matches(c).to_string() }
/// C# string as UTF-16-like code units (PORT: Rust chars; the game's texts are BMP-only, so indices match).
pub fn chars(s: &str) -> Vec<char> { s.chars().collect() }
/// C# `s.IndexOf(value, startIndex)` in chars (ordinal).
pub fn index_of_str(s: &[char], value: &[char], start: i32) -> i32 {
    let start = start.max(0) as usize;
    if value.is_empty() { return start.min(s.len()) as i32; }
    if s.len() < value.len() { return -1; }
    let mut i = start;
    while i + value.len() <= s.len() {
        if &s[i..i + value.len()] == value { return i as i32; }
        i += 1;
    }
    -1
}
/// C# `s.IndexOf(c, startIndex)`.
pub fn index_of_char(s: &[char], c: char, start: i32) -> i32 {
    let mut i = start.max(0) as usize;
    while i < s.len() {
        if s[i] == c { return i as i32; }
        i += 1;
    }
    -1
}
/// C# `Convert.ToChar(int)` (OverflowException outside 0..65535).
pub fn to_char(v: i32) -> char {
    if v < 0 || v > 0xFFFF { panic!("OverflowException: Value was either too large or too small for a character ({v})"); }
    char::from_u32(v as u32).unwrap_or('\u{FFFD}')
}
/// C# `char.IsWhiteSpace(c)`.
pub fn is_white_space(c: char) -> bool { c.is_whitespace() || c == '\u{85}' || c == '\u{a0}' }

// StringBuilder (uc::StringBuilder holds a String; indices are chars).
/// A `new StringBuilder()` field initializer (the skeleton leaves such fields None): made on first use.
pub fn sb_field(f: &mut Option<Gc<uc::StringBuilder>>) -> Gc<uc::StringBuilder> {
    f.get_or_insert_with(|| Gc::new(uc::StringBuilder::default())).clone()
}
/// C# `string.Compare(strA, indexA, strB, 0, length) == 0` for the ASCII tags EZ GUI compares (culture
/// compare of the two substrings; equal only when both substrings are the same characters).
pub fn substring_equals(a: &[char], index_a: usize, b: &[char], length: usize) -> bool {
    let ea = (index_a + length).min(a.len());
    let eb = length.min(b.len());
    if index_a > a.len() { return false; }
    a[index_a..ea] == b[..eb]
}
pub fn sb_len(sb: &Gc<uc::StringBuilder>) -> i32 { sb.s.chars().count() as i32 }
pub fn sb_chars(sb: &Gc<uc::StringBuilder>) -> Vec<char> { sb.s.chars().collect() }
pub fn sb_set_chars(sb: &Gc<uc::StringBuilder>, v: &[char]) { sb.m().s = v.iter().collect(); }
pub fn sb_append_char(sb: &Gc<uc::StringBuilder>, c: char) { sb.m().s.push(c); }
pub fn sb_append_str(sb: &Gc<uc::StringBuilder>, s: &str) { sb.m().s.push_str(s); }
pub fn sb_char_at(sb: &Gc<uc::StringBuilder>, i: i32) -> char {
    sb.s.chars().nth(i as usize).unwrap_or_else(|| panic!("IndexOutOfRangeException: StringBuilder[{i}]"))
}
pub fn sb_set_char_at(sb: &Gc<uc::StringBuilder>, i: i32, c: char) {
    let mut v = sb_chars(sb);
    if i < 0 || i as usize >= v.len() { panic!("ArgumentOutOfRangeException: StringBuilder[{i}]"); }
    v[i as usize] = c;
    sb_set_chars(sb, &v);
}
pub fn sb_insert_char(sb: &Gc<uc::StringBuilder>, i: i32, c: char) {
    let mut v = sb_chars(sb);
    if i < 0 || i as usize > v.len() { panic!("ArgumentOutOfRangeException: StringBuilder.Insert({i})"); }
    v.insert(i as usize, c);
    sb_set_chars(sb, &v);
}
pub fn sb_remove(sb: &Gc<uc::StringBuilder>, start: i32, len: i32) {
    let mut v = sb_chars(sb);
    if start < 0 || len < 0 || (start + len) as usize > v.len() { panic!("ArgumentOutOfRangeException: StringBuilder.Remove({start}, {len})"); }
    v.drain(start as usize..(start + len) as usize);
    sb_set_chars(sb, &v);
}
pub fn sb_to_string(sb: &Gc<uc::StringBuilder>) -> String { sb.s.clone() }

// ---------------------------------------------------------------- casts between trait objects

/// `(T)x` / `x as T` on a `Gc<dyn Trait>` whose trait has `Any` as supertrait: the same object as `Gc<T>`
/// when its concrete type is T.
macro_rules! gc_downcast {
    ($fname:ident, $tr:path) => {
        pub fn $fname<T: Any>(g: &Gc<dyn $tr>) -> Option<Gc<T>> {
            let a: &dyn Any = &**g;
            if !a.is::<T>() { return None; }
            let rc: Rc<UnsafeCell<dyn $tr>> = g.0.clone();
            let raw = Rc::into_raw(rc) as *const UnsafeCell<T>;
            // SAFETY: the concrete type behind the trait object is T (checked above); the cast only drops
            // the vtable, the allocation and its refcount stay the same.
            Some(Gc(unsafe { Rc::from_raw(raw) }))
        }
    };
}
gc_downcast!(mesh_as, ISpriteMesh);
gc_downcast!(control_as, IControl);
gc_downcast!(root_as, SpriteRootVirtual);

/// `this` of a SpriteRoot method (generic over the concrete class) as a `SpriteRoot` reference.
pub fn root_dyn<T: SpriteRootVirtual + ?Sized>(g: &Gc<T>) -> Gc<dyn SpriteRootVirtual> {
    let a = g.clone().into_any_rc();
    match root_from_any(&a) {
        Some(r) => r,
        None => panic!("compat_p5::root_dyn: not a known SpriteRoot class"),
    }
}

/// `GetComponent<SpriteRoot>()` on an `Rc<dyn Any>` component (same list as SpriteRoot::dyn_from_slot).
pub fn root_from_any(a: &Rc<dyn Any>) -> Option<Gc<dyn SpriteRootVirtual>> {
    macro_rules! t { ($($ty:ty),*) => { $( if let Some(g) = Gc::<$ty>::from_any(a) { return Some(g); } )* } }
    t!(cs::simple_sprite::SimpleSprite, cs::auto_sprite::AutoSprite, cs::ui_button::UIButton, cs::ui_action_btn::UIActionBtn,
       cs::ui_btn_change_panel::UIBtnChangePanel, cs::ui_btn_load_scene::UIBtnLoadScene, cs::ui_btn_www::UIBtnWWW,
       cs::ui_list_item::UIListItem, cs::ui_list_button::UIListButton, cs::ui_scroll_knob::UIScrollKnob,
       cs::ui_progress_bar::UIProgressBar, cs::ui_radio_btn::UIRadioBtn, cs::ui_panel_tab::UIPanelTab, cs::ui_slider::UISlider,
       cs::ui_state_toggle_btn::UIStateToggleBtn, cs::ui_text_field::UITextField);
    None
}

/// `parentControl is AutoSpriteControlBase ? (AutoSpriteControlBase)parentControl : null`.
pub fn control_as_auto_sprite_control_base(c: &Gc<dyn IControl>) -> Option<Gc<dyn cs::auto_sprite_control_base::AutoSpriteControlBaseVirtual>> {
    macro_rules! t { ($($ty:ty),*) => { $( if let Some(g) = control_as::<$ty>(c) { return Some(g); } )* } }
    t!(cs::ui_button::UIButton, cs::ui_action_btn::UIActionBtn, cs::ui_btn_change_panel::UIBtnChangePanel,
       cs::ui_btn_load_scene::UIBtnLoadScene, cs::ui_btn_www::UIBtnWWW, cs::ui_list_item::UIListItem,
       cs::ui_list_button::UIListButton, cs::ui_scroll_knob::UIScrollKnob, cs::ui_progress_bar::UIProgressBar,
       cs::ui_radio_btn::UIRadioBtn, cs::ui_panel_tab::UIPanelTab, cs::ui_slider::UISlider,
       cs::ui_state_toggle_btn::UIStateToggleBtn, cs::ui_text_field::UITextField);
    None
}

/// `parentControl is ControlBase ? (ControlBase)parentControl : null`.
pub fn control_as_control_base(c: &Gc<dyn IControl>) -> Option<Gc<dyn cs::control_base::ControlBaseVirtual>> {
    macro_rules! t { ($($ty:ty),*) => { $( if let Some(g) = control_as::<$ty>(c) { return Some(g); } )* } }
    t!(cs::ui_button3d::UIButton3D, cs::ui_list_item_container::UIListItemContainer, cs::ui_radio_btn3d::UIRadioBtn3D,
       cs::ui_state_toggle_btn3d::UIStateToggleBtn3D);
    None
}

/// The `m_vertices` array of a SpriteMesh / SpriteMesh_Managed (C# `spriteMesh.vertices` returns the array
/// itself, which callers then write into).
pub fn mesh_vertices_mut(m: &Gc<dyn ISpriteMesh>) -> &mut Vec<Vec3> {
    let a: &mut dyn Any = m.m();
    if a.is::<cs::sprite_mesh::SpriteMesh>() {
        return &mut a.downcast_mut::<cs::sprite_mesh::SpriteMesh>().unwrap().m_vertices;
    }
    &mut a.downcast_mut::<cs::sprite_mesh_managed::SpriteMesh_Managed>().expect("ISpriteMesh: unknown class").m_vertices
}
/// `spriteMesh.uvs` (the array itself).
pub fn mesh_uvs_mut(m: &Gc<dyn ISpriteMesh>) -> &mut Vec<Vec2> {
    let a: &mut dyn Any = m.m();
    if a.is::<cs::sprite_mesh::SpriteMesh>() {
        return &mut a.downcast_mut::<cs::sprite_mesh::SpriteMesh>().unwrap().m_uvs;
    }
    &mut a.downcast_mut::<cs::sprite_mesh_managed::SpriteMesh_Managed>().expect("ISpriteMesh: unknown class").m_uvs
}

/// Two references to the same object (C# reference `==`), across trait object types.
pub fn same<A: ?Sized, B: ?Sized>(a: &Option<Gc<A>>, b: &Option<Gc<B>>) -> bool {
    match (a, b) {
        (None, None) => true,
        (Some(a), Some(b)) => a.addr() == b.addr(),
        _ => false,
    }
}

/// The SpriteRoot fields of any SpriteRoot class (C# `this.field` inside SpriteRoot code).
pub fn sr<T: SpriteRootVirtual + ?Sized>(g: &Gc<T>) -> &mut cs::sprite_root::SpriteRoot { g.m().sprite_root_mut() }

/// C# `list.IndexOf(x)` on a list of references (reference equality).
pub fn index_of_gc<T: ?Sized>(v: &[Option<Gc<T>>], x: &Gc<T>) -> i32 {
    v.iter().position(|e| e.as_ref().map(|e| e.addr() == x.addr()).unwrap_or(false)).map(|i| i as i32).unwrap_or(-1)
}

// ---------------------------------------------------------------- components

/// `Object.Destroy(mesh)`: the mesh is destroyed at the end of the frame (renderers still holding it draw
/// nothing); null is ignored, as Unity.
pub fn destroy_mesh_asset(m: &Option<Gc<crate::engine::render::Mesh>>) {
    if let Some(m) = m { crate::engine::render::Mesh::destroy_later(m); }
}
/// `Object.DontDestroyOnLoad(mesh)`: engine meshes are never unloaded by a scene load while something holds
/// them (the same as a DontDestroyOnLoad mesh), so there is nothing to mark.
pub fn dont_destroy_mesh_asset(_m: &Option<Gc<crate::engine::render::Mesh>>) {}

/// `Object.Destroy(component)`.
pub fn destroy_comp<T: Component>(c: &Gc<T>) { crate::engine::scene::destroy_component(&CompSlot::of(c)); }
/// `behaviour.enabled = v` / `renderer.enabled = v`.
pub fn set_comp_enabled<T: Component>(c: &Gc<T>, v: bool) {
    let d: Gc<dyn Component> = c.clone();
    crate::engine::scene::set_enabled(&d, v);
}

// ---------------------------------------------------------------- MonoBehaviour.InvokeRepeating / CancelInvoke

/// `InvokeRepeating(name, time, repeatRate)`: an engine delayed call (engine/messages.rs) that runs `f` (the
/// named method) after `time`, then every `repeat_rate` scaled seconds.
pub fn invoke_repeating(owner: &crate::engine::scene::Base, name: &'static str, time: f32, repeat_rate: f32, f: Rc<dyn Fn()>) {
    crate::engine::messages::invoke_repeating_fn(owner, name, time, repeat_rate, f);
}
/// `CancelInvoke(name)`.
pub fn cancel_invoke(owner: &crate::engine::scene::Base, name: &'static str) {
    crate::engine::messages::cancel_invoke(owner, Some(name));
}

// ---------------------------------------------------------------- multicast delegates

thread_local! {
    /// Combined delegate (by address) -> (weak self, its invocation list).
    static MULTI: RefCell<HashMap<usize, Box<dyn Any>>> = RefCell::new(HashMap::new());
}

fn rc_addr<F: ?Sized>(r: &Rc<F>) -> usize { Rc::as_ptr(r) as *const u8 as usize }

/// `d.GetInvocationList()`.
pub fn invocation_list<F: ?Sized + 'static>(d: &Option<Rc<F>>) -> Vec<Rc<F>> {
    let r = match d { None => return Vec::new(), Some(r) => r };
    let k = rc_addr(r);
    let found = MULTI.with(|m| {
        let m = m.borrow();
        let e = m.get(&k)?;
        let (w, list) = e.downcast_ref::<(Weak<F>, Vec<Rc<F>>)>()?;
        let alive = w.upgrade()?;
        if rc_addr(&alive) != k { return None; }
        Some(list.clone())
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
                m.retain(|_, e| !e.downcast_ref::<(Weak<F>, Vec<Rc<F>>)>().map(|(w, _)| w.strong_count() == 0).unwrap_or(false));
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

/// `Delegate.Remove(a, b)`: removes the last occurrence of b's invocation list (same closures, by
/// reference) from a's. PORT: C# compares target + method; here a closure is equal only to itself, so
/// a removal needs the same Rc that was added.
pub fn remove<F: ?Sized + 'static>(a: &Option<Rc<F>>, b: &Option<Rc<F>>, make: fn(Vec<Rc<F>>) -> Rc<F>) -> Option<Rc<F>> {
    if a.is_none() || b.is_none() { return a.clone(); }
    let la = invocation_list(a);
    let lb = invocation_list(b);
    if lb.len() > la.len() { return a.clone(); }
    let mut i = (la.len() - lb.len()) as isize;
    while i >= 0 {
        let s = i as usize;
        if (0..lb.len()).all(|j| rc_addr(&la[s + j]) == rc_addr(&lb[j])) {
            let mut l = la.clone();
            l.drain(s..s + lb.len());
            return from_list(l, make);
        }
        i -= 1;
    }
    a.clone()
}

/// Invoker for one-argument delegates.
pub fn make1<A: Clone + 'static>(v: Vec<Rc<dyn Fn(A)>>) -> Rc<dyn Fn(A)> {
    Rc::new(move |a: A| { for f in &v { f(a.clone()); } })
}
/// Invoker for three-argument delegates.
pub fn make3<A: Clone + 'static, B: Clone + 'static, C: Clone + 'static>(v: Vec<Rc<dyn Fn(A, B, C)>>) -> Rc<dyn Fn(A, B, C)> {
    Rc::new(move |a: A, b: B, c: C| { for f in &v { f(a.clone(), b.clone(), c.clone()); } })
}
