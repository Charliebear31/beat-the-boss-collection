//! Helpers for job q8 (BTB2 EZ GUI: SpriteRoot/SpriteText/SpriteRootMirror/SpriteTextMirror/SpriteState and
//! UIActionBtn/UIBistateInteractivePanel/UIBtnChangePanel/UIBtnLoadScene). Started from BTB1's reviewed
//! btb1/compat_p5.rs (top level) and btb1/compat_p6.rs (`ctl`), cut to what these files use; bodies whose
//! BTB2 C# differs from BTB1 are re-ported from BTB2's C# (marked `BTB2:`).


use crate::btb2::assembly_c_sharp as cs;
use crate::btb2::assembly_c_sharp::i_control::IControl;
use crate::btb2::assembly_c_sharp::i_sprite_mesh::ISpriteMesh;
use crate::btb2::assembly_c_sharp::sprite_root::SpriteRootVirtual;
use crate::btb2::unity_compat as uc;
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
        None => panic!("compat_q8::root_dyn: not a known SpriteRoot class"),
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


// ==================================================================== ctl (from btb1 compat_p6)
/// p6 (EZGUI buttons and panels) helpers: copies of the base-class bodies C# `base.X()` reaches.
pub mod ctl {

    use std::rc::Rc;

    use crate::btb2::unity_compat as uc;
    use crate::btb2::assembly_c_sharp::auto_sprite_base::{AutoSpriteBase, AutoSpriteBaseVirtual};
    use crate::btb2::assembly_c_sharp::auto_sprite_control_base::{AutoSpriteControlBase, AutoSpriteControlBaseVirtual};
    use crate::btb2::assembly_c_sharp::asset_loader_delegate::AssetLoaderDelegate;
    use crate::btb2::assembly_c_sharp::control_base::{ControlBase, ControlBaseVirtual};
    use crate::btb2::assembly_c_sharp::control_copy_flags::ControlCopyFlags;
    use crate::btb2::assembly_c_sharp::ez_animation::EZAnimation_EASING_TYPE;
    use crate::btb2::assembly_c_sharp::ez_animator::EZAnimator;
    use crate::btb2::assembly_c_sharp::ez_drag_drop_helper::EZDragDropHelper;
    use crate::btb2::assembly_c_sharp::ez_screen_placement::EZScreenPlacement;
    use crate::btb2::assembly_c_sharp::ez_transition::EZTransition;
    use crate::btb2::assembly_c_sharp::ez_transition_list::EZTransitionList;
    use crate::btb2::assembly_c_sharp::i_control::IControl;
    use crate::btb2::assembly_c_sharp::i_sprite_mesh::ISpriteMesh;
    use crate::btb2::assembly_c_sharp::iui_container::IUIContainer;
    use crate::btb2::assembly_c_sharp::iui_object::IUIObject;
    use crate::btb2::assembly_c_sharp::path_from_guid_delegate::PathFromGUIDDelegate;
    use crate::btb2::assembly_c_sharp::pointer_info::{POINTER_INFO, POINTER_INFO_INPUT_EVENT, POINTER_INFO_POINTER_TYPE};
    use crate::btb2::assembly_c_sharp::rect3d::Rect3D;
    use crate::btb2::assembly_c_sharp::sprite_animation_pump::SpriteAnimationPump;
    use crate::btb2::assembly_c_sharp::sprite_base::{SpriteBase, SpriteBaseVirtual};
    use crate::btb2::assembly_c_sharp::sprite_mesh::SpriteMesh;
    use crate::btb2::assembly_c_sharp::sprite_mesh_managed::SpriteMesh_Managed;
    use crate::btb2::assembly_c_sharp::sprite_root::{SpriteRoot, SpriteRootVirtual, SpriteRoot_ANCHOR_METHOD};
    use crate::btb2::assembly_c_sharp::sprite_text::SpriteText;
    use crate::btb2::assembly_c_sharp::ui_button::{UIButton, UIButtonVirtual, UIButton_CONTROL_STATE};
    use crate::btb2::assembly_c_sharp::ui_manager::UIManager;
    use crate::btb2::assembly_c_sharp::ui_panel_base::{UIPanelBase, UIPanelBaseVirtual};
    use crate::btb2::assembly_c_sharp::ui_panel_manager::UIPanelManager_SHOW_MODE;
    use crate::btb2::assembly_c_sharp::ui_state_toggle_btn::UIStateToggleBtn;
    use crate::btb2::assembly_c_sharp::ui_state_toggle_btn3d::UIStateToggleBtn3D;
    use crate::btb2::assembly_c_sharp::uv_animation::{UVAnimation, UVAnimationVirtual, UVAnimation_ANIM_END_ACTION};
    use crate::btb2::assembly_c_sharp::hud::HUD;
    use crate::engine::application;
    use crate::engine::assets;
    use crate::engine::builtin::MeshFilter;
    use crate::engine::coroutine;
    use crate::engine::physics::{Collider, ColliderShape};
    use crate::engine::render::{Camera, MeshRenderer, Texture};
    use crate::engine::scene::{self, Base, CompSlot, Component, GameObject};
    use crate::engine::{Gc, Quat, Vec2, Vec3, Vec4};

    // ------------------------------------------------------------------ small Unity helpers

    /// `Mathf.Clamp01`.
    pub fn clamp01(v: f32) -> f32 { if v < 0.0 { 0.0 } else if v > 1.0 { 1.0 } else { v } }

    /// `ControlCopyFlags` test `(flags & f) == f`.
    pub fn has_flag(flags: ControlCopyFlags, f: ControlCopyFlags) -> bool { (flags as i32 & f as i32) == f as i32 }

    /// `component.collider` (GetComponent<Collider>()).
    pub fn collider_of(base: &Base) -> Option<Gc<Collider>> { base.game_object().get_component::<Collider>() }

    /// `new Plane(inNormal, inPoint)`.
    pub fn plane_new(in_normal: Vec3, in_point: Vec3) -> uc::Plane {
        let n = in_normal.normalize_or_zero();
        uc::Plane { normal: n, distance: -n.dot(in_point) }
    }

    /// `plane.GetDistanceToPoint(p)`.
    pub fn plane_distance_to_point(p: &uc::Plane, pt: Vec3) -> f32 { p.normal.dot(pt) + p.distance }

    /// `collider.Raycast(ray, out hit, maxDistance)` (hit discarded).
    pub fn collider_raycast(c: &Gc<Collider>, ray: &uc::Ray, max_distance: f32) -> bool {
        c.raycast(ray.origin, ray.direction, max_distance).is_some()
    }

    /// The component slot of the object at `addr` on `go` (to re-type a `Gc<dyn X>` with `<Class>::dyn_from_slot`).
    pub fn slot_of(go: &Gc<GameObject>, addr: usize) -> Option<CompSlot> {
        go.comps.iter().find(|s| s.c.addr() == addr).cloned()
    }

    /// `s is SpriteBase` -> the same object as `Gc<dyn SpriteBaseVirtual>`.
    pub fn as_sprite_base(s: &Gc<dyn SpriteRootVirtual>) -> Option<Gc<dyn SpriteBaseVirtual>> {
        let go = s.sprite_root().base.game_object.upgrade()?;
        slot_of(&go, s.addr()).and_then(|sl| SpriteBase::dyn_from_slot(&sl))
    }
    /// `s is AutoSpriteBase`.
    pub fn as_auto_sprite_base(s: &Gc<dyn SpriteRootVirtual>) -> Option<Gc<dyn AutoSpriteBaseVirtual>> {
        let go = s.sprite_root().base.game_object.upgrade()?;
        slot_of(&go, s.addr()).and_then(|sl| AutoSpriteBase::dyn_from_slot(&sl))
    }
    /// `s is AutoSpriteControlBase`.
    pub fn as_ascb(s: &Gc<dyn SpriteRootVirtual>) -> Option<Gc<dyn AutoSpriteControlBaseVirtual>> {
        let go = s.sprite_root().base.game_object.upgrade()?;
        slot_of(&go, s.addr()).and_then(|sl| AutoSpriteControlBase::dyn_from_slot(&sl))
    }
    /// `s is UIButton`.
    pub fn as_ui_button(s: &Gc<dyn SpriteRootVirtual>) -> Option<Gc<dyn UIButtonVirtual>> {
        let go = s.sprite_root().base.game_object.upgrade()?;
        slot_of(&go, s.addr()).and_then(|sl| UIButton::dyn_from_slot(&sl))
    }

    /// `(T)container` for an IUIContainer reference (e.g. `(UIPanelManager)loadingPanel.Container`).
    pub fn container_downcast<T: std::any::Any>(c: &Gc<dyn IUIContainer>) -> Option<Gc<T>> {
        let r: &dyn IUIContainer = &**c;
        let a: &dyn std::any::Any = r;
        if a.is::<T>() {
            unsafe {
                let p = Rc::as_ptr(&c.0) as *const core::cell::UnsafeCell<T>;
                Rc::increment_strong_count(p);
                Some(Gc(Rc::from_raw(p)))
            }
        } else {
            None
        }
    }

    /// `(SpriteMesh)m_spriteMesh` when the sprite mesh is the unmanaged SpriteMesh.
    pub fn as_sprite_mesh(m: &Option<Gc<dyn ISpriteMesh>>) -> Option<Gc<SpriteMesh>> {
        let m = m.as_ref()?;
        let r: &dyn ISpriteMesh = &**m;
        let a: &dyn std::any::Any = r;
        if a.is::<SpriteMesh>() {
            // Same allocation, viewed as the concrete type (the Rc holds an UnsafeCell<SpriteMesh>).
            unsafe {
                let p = Rc::as_ptr(&m.0) as *const core::cell::UnsafeCell<SpriteMesh>;
                Rc::increment_strong_count(p);
                Some(Gc(Rc::from_raw(p)))
            }
        } else {
            None
        }
    }

    /// `Vector2[] uvs = m_spriteMesh.uvs2; uvs[i] = ...` : C# mutates the mesh's own array in place; the
    /// ISpriteMesh getters return copies here, so write through the concrete mesh.
    pub fn sprite_mesh_uvs2_mut(m: &Option<Gc<dyn ISpriteMesh>>, f: impl FnOnce(&mut Vec<Vec2>)) {
        let Some(m) = m.as_ref() else { return };
        let r: &mut dyn ISpriteMesh = m.m();
        let a: &mut dyn std::any::Any = r;
        if let Some(sm) = a.downcast_mut::<SpriteMesh>() {
            f(&mut sm.m_uvs2);
            return;
        }
        let r: &mut dyn ISpriteMesh = m.m();
        let a: &mut dyn std::any::Any = r;
        if let Some(sm) = a.downcast_mut::<SpriteMesh_Managed>() {
            f(&mut sm.m_uvs2);
        }
    }

    /// Adds a collider of the same kind as `like` with Unity's AddComponent defaults.
    fn add_collider_like(go: &Gc<GameObject>, like: &Gc<Collider>) -> Gc<Collider> {
        let c = match like.shape {
            ColliderShape::Box { .. } => Collider::new_box(Vec3::ZERO, Vec3::ONE),
            ColliderShape::Sphere { .. } => Collider::new_sphere(Vec3::ZERO, 0.5),
            ColliderShape::Capsule { .. } => Collider::new_capsule(Vec3::ZERO, 0.5, 2.0, 1),
            ColliderShape::Mesh => {
                let mut c = Collider::new_box(Vec3::ZERO, Vec3::ONE);
                c.shape = ColliderShape::Mesh;
                c.mesh = go.get_component::<MeshFilter>().and_then(|f| f.mesh.clone());
                c
            }
        };
        scene::add_component(go, c)
    }

    fn same_collider_type(a: &Gc<Collider>, b: &Gc<Collider>) -> bool {
        core::mem::discriminant(&a.shape) == core::mem::discriminant(&b.shape)
    }

    // ------------------------------------------------------------------ MonoBehaviour.Invoke

    /// `MonoBehaviour.Invoke(methodName, delay)` on a scene-assigned script (UIButton.scriptWithMethodToInvoke):
    /// engine/messages.rs calls the method by name (the methods are registered in btb2/messages.rs); an unknown
    /// method logs Unity's "Trying to Invoke method: X.Y couldn't be called.".
    pub fn invoke(slot: &CompSlot, method: &str, delay: f32) {
        crate::engine::messages::invoke(slot.c.base(), method, delay);
    }

    /// `Invoke("Name", delay)` on the calling script itself, with the named method passed as `f` (engine delayed
    /// call; see compat_p13::invoke_after).
    pub fn invoke_after(base: &Base, delay: f32, f: impl FnOnce() + 'static) {
        crate::engine::messages::invoke_fn_once(base, "", delay, f);
    }

    // ------------------------------------------------------------------ SpriteRoot base bodies

    fn sr<T: SpriteRootVirtual + ?Sized>(t: &Gc<T>) -> &'static mut SpriteRoot {
        // The Gc keeps the object alive while the caller uses the reference (same contract as Gc::m).
        unsafe { &mut *(t.m().sprite_root_mut() as *mut SpriteRoot) }
    }

    // PORT: copy of SpriteRoot.RenderCamera.set; Rust cannot call a trait default from an override; replace with p5's shared fn at merge
    pub fn sr_set_render_camera<T: SpriteRootVirtual>(this: &Gc<T>, value: Option<Gc<Camera>>) {
        sr(this).render_camera = value.clone();
        SpriteRootVirtual::set_camera_1(this.clone(), value);
    }

    // PORT: copy of SpriteRoot.ClippingRect.set (see sr_set_render_camera)
    pub fn sr_set_clipping_rect<T: SpriteRootVirtual>(this: &Gc<T>, value: Rect3D) {
        let s = sr(this);
        if !s.ignore_clipping {
            s.clipping_rect = value;
            s.local_clip_rect = Rect3D::mult_fast_1(s.clipping_rect.clone(), s.base.transform().world_to_local()).get_rect();
            s.clipped = true;
            SpriteRoot::calc_size(this);
            SpriteRootVirtual::update_u_vs(this.clone());
        }
    }

    // PORT: copy of SpriteRoot.Clipped.set (see sr_set_render_camera)
    pub fn sr_set_clipped<T: SpriteRootVirtual>(this: &Gc<T>, value: bool) {
        let s = sr(this);
        if !s.ignore_clipping {
            if value && !s.clipped {
                s.clipped = true;
                SpriteRoot::calc_size(this);
            } else if s.clipped {
                SpriteRootVirtual::unclip(this.clone());
            }
        }
    }

    // PORT: copy of SpriteRoot.Awake (see sr_set_render_camera)
    pub fn sr_awake<T: SpriteRootVirtual>(this: &Gc<T>) {
        let s = sr(this);
        s.screen_size.x = 0.0;
        s.screen_size.y = 0.0;
        let go = s.base.game_object();
        if go.name.ends_with("(Clone)") {
            s.is_clone = true;
        }
        if !s.managed {
            let mesh_filter = go.get_component::<MeshFilter>();
            if let Some(mesh_filter) = mesh_filter {
                s.old_mesh = mesh_filter.mesh.clone();
                mesh_filter.m().mesh = None;
            }
            SpriteRoot::add_mesh(this);
        } else if let Some(manager) = s.manager.clone() {
            manager.add_sprite_1(Some(this.clone() as Gc<dyn SpriteRootVirtual>));
        } else {
            crate::error!("Managed sprite \"{}\" has not been assigned to a SpriteManager!", go.name);
        }
    }

    // PORT: copy of SpriteRoot.Start (see sr_set_render_camera)
    pub fn sr_start<T: SpriteRootVirtual>(this: &Gc<T>) {
        let s = sr(this);
        s.m_started = true;
        if !s.managed {
            if application::is_playing() {
                if !s.is_clone {
                    // PORT: UnityEngine.Object.Destroy(oldMesh): meshes are reference counted; dropping the last reference frees it
                }
                s.old_mesh = None;
            }
        } else if s.m_sprite_mesh.is_some() {
            SpriteRootVirtual::init(this.clone());
        }
        if s.persistent {
            assets::dont_destroy_on_load(&s.base.game_object());
            if let Some(sm) = as_sprite_mesh(&s.m_sprite_mesh) {
                sm.set_persistent();
            }
        }
        if s.m_sprite_mesh.is_none() && !s.managed {
            SpriteRoot::add_mesh(this);
        }
        SpriteRoot::calc_size_units_per_uv(this);
        if let Some(m) = s.m_sprite_mesh.clone() {
            if let Some(tex) = m.texture() {
                SpriteRoot::set_pixel_to_uv_1(this, Some(tex));
            }
        }
        if s.render_camera.is_none() {
            s.render_camera = Camera::main();
        }
        SpriteRootVirtual::set_camera_1(this.clone(), s.render_camera.clone());
        if s.clipped {
            SpriteRootVirtual::update_u_vs(this.clone());
        }
        if s.hide_at_start {
            SpriteRootVirtual::hide(this.clone(), true);
        }
    }

    // PORT: copy of SpriteRoot.Init (see sr_set_render_camera)
    pub fn sr_init<T: SpriteRootVirtual>(this: &Gc<T>) {
        let s = sr(this);
        s.screen_placer = s.base.game_object().get_component::<EZScreenPlacement>();
        if let Some(sp) = s.screen_placer.clone() {
            sp.set_camera_1(s.render_camera.clone());
        }
        if let Some(m) = s.m_sprite_mesh.clone() {
            if s.persistent && !s.managed {
                // PORT: DontDestroyOnLoad(((SpriteMesh)m_spriteMesh).mesh): meshes are not scene objects here
            }
            if let Some(tex) = m.clone().texture() {
                SpriteRoot::set_pixel_to_uv_1(this, Some(tex));
            }
            m.init();
        }
        if !application::is_playing() {
            SpriteRoot::calc_size_units_per_uv(this);
        }
    }

    // PORT: copy of SpriteRoot.Clear (see sr_set_render_camera)
    pub fn sr_clear<T: SpriteRootVirtual>(this: &Gc<T>) {
        sr(this).billboarded = false;
        SpriteRootVirtual::set_color(this.clone(), Vec4::ONE);
        sr(this).offset = Vec3::ZERO;
    }

    // PORT: copy of SpriteRoot.Copy (see sr_set_render_camera)
    pub fn sr_copy<T: SpriteRootVirtual>(this: &Gc<T>, s: Option<Gc<dyn SpriteRootVirtual>>) {
        let Some(s) = s else { return };
        let me = sr(this);
        let o = s.sprite_root();
        if !me.managed {
            let s_mesh = SpriteRoot::sprite_mesh(&s);
            if let (Some(sm), Some(s_mesh)) = (as_sprite_mesh(&me.m_sprite_mesh), s_mesh) {
                sm.set_material(s_mesh.material());
            } else if !o.managed {
                let mr = me.base.game_object().get_component::<MeshRenderer>();
                let smr = o.base.game_object().get_component::<MeshRenderer>();
                if let (Some(mr), Some(smr)) = (mr, smr) {
                    mr.m().set_shared_material(smr.shared_material());
                }
            }
        }
        me.draw_layer = o.draw_layer;
        if o.render_camera.is_some() {
            SpriteRootVirtual::set_camera_1(this.clone(), o.render_camera.clone());
        }
        if me.render_camera.is_none() {
            me.render_camera = Camera::main();
        }
        if let Some(m) = me.m_sprite_mesh.clone() {
            if let Some(tex) = m.clone().texture() {
                SpriteRoot::set_pixel_to_uv_1(this, Some(tex));
            } else if !me.managed {
                if let Some(sm) = as_sprite_mesh(&me.m_sprite_mesh) {
                    let mat = me.base.game_object().get_component::<MeshRenderer>().and_then(|r| r.shared_material());
                    sm.set_material(mat);
                }
                SpriteRoot::set_pixel_to_uv_1(this, m.texture());
            }
        }
        me.plane = o.plane;
        me.winding = o.winding;
        me.offset = o.offset;
        me.anchor = o.anchor;
        me.bleed_compensation = o.bleed_compensation;
        me.auto_resize = o.auto_resize;
        me.pixel_perfect = o.pixel_perfect;
        me.ignore_clipping = o.ignore_clipping;
        me.uv_rect = o.uv_rect;
        me.scale_factor = o.scale_factor;
        me.top_left_offset = o.top_left_offset;
        me.bottom_right_offset = o.bottom_right_offset;
        me.width = o.width;
        me.height = o.height;
        SpriteRootVirtual::set_color(this.clone(), o.color);
    }

    // PORT: copy of SpriteRoot.InitUVs (see sr_set_render_camera)
    pub fn sr_init_u_vs<T: SpriteRootVirtual>(this: &Gc<T>) {
        let s = sr(this);
        s.uv_rect = s.frame_info.uvs;
    }

    // PORT: copy of SpriteRoot.OnEnable (see sr_set_render_camera)
    pub fn sr_on_enable<T: SpriteRootVirtual>(this: &Gc<T>) {
        let s = sr(this);
        if s.managed && s.manager.is_some() && s.m_started {
            let sprite_frame = s.frame_info.clone();
            s.manager.clone().unwrap().add_sprite_1(Some(this.clone() as Gc<dyn SpriteRootVirtual>));
            s.frame_info = sprite_frame;
            s.uv_rect = s.frame_info.uvs;
            SpriteRoot::set_bleed_compensation(this);
        } else if let Some(m) = s.saved_manager.clone() {
            m.add_sprite_1(Some(this.clone() as Gc<dyn SpriteRootVirtual>));
        }
    }

    // PORT: copy of SpriteRoot.OnDisable (see sr_set_render_camera)
    pub fn sr_on_disable<T: SpriteRootVirtual>(this: &Gc<T>) {
        let s = sr(this);
        if s.managed {
            if let Some(manager) = s.manager.clone() {
                s.saved_manager = Some(manager.clone());
                manager.remove_sprite(Some(this.clone() as Gc<dyn SpriteRootVirtual>));
            }
        }
    }

    // PORT: copy of SpriteRoot.TruncateRight (see sr_set_render_camera)
    pub fn sr_truncate_right<T: SpriteRootVirtual>(this: &Gc<T>, pct: f32) {
        let s = sr(this);
        s.tl_truncate.x = 1.0;
        s.br_truncate.x = clamp01(pct);
        if s.br_truncate.x < 1.0 || s.tl_truncate.y < 1.0 || s.br_truncate.y < 1.0 {
            s.truncated = true;
            SpriteRootVirtual::update_u_vs(this.clone());
            SpriteRoot::calc_size(this);
        } else {
            SpriteRootVirtual::untruncate(this.clone());
        }
    }

    // PORT: copy of SpriteRoot.TruncateLeft (see sr_set_render_camera)
    pub fn sr_truncate_left<T: SpriteRootVirtual>(this: &Gc<T>, pct: f32) {
        let s = sr(this);
        s.tl_truncate.x = clamp01(pct);
        s.br_truncate.x = 1.0;
        if s.tl_truncate.x < 1.0 || s.tl_truncate.y < 1.0 || s.br_truncate.y < 1.0 {
            s.truncated = true;
            SpriteRootVirtual::update_u_vs(this.clone());
            SpriteRoot::calc_size(this);
        } else {
            SpriteRootVirtual::untruncate(this.clone());
        }
    }

    // PORT: copy of SpriteRoot.TruncateTop (see sr_set_render_camera)
    pub fn sr_truncate_top<T: SpriteRootVirtual>(this: &Gc<T>, pct: f32) {
        let s = sr(this);
        s.tl_truncate.y = clamp01(pct);
        s.br_truncate.y = 1.0;
        if s.tl_truncate.y < 1.0 || s.tl_truncate.x < 1.0 || s.br_truncate.x < 1.0 {
            s.truncated = true;
            SpriteRootVirtual::update_u_vs(this.clone());
            SpriteRoot::calc_size(this);
        } else {
            SpriteRootVirtual::untruncate(this.clone());
        }
    }

    // PORT: copy of SpriteRoot.TruncateBottom (see sr_set_render_camera)
    pub fn sr_truncate_bottom<T: SpriteRootVirtual>(this: &Gc<T>, pct: f32) {
        let s = sr(this);
        s.tl_truncate.y = 1.0;
        s.br_truncate.y = clamp01(pct);
        if s.br_truncate.y < 1.0 || s.tl_truncate.x < 1.0 || s.br_truncate.x < 1.0 {
            s.truncated = true;
            SpriteRootVirtual::update_u_vs(this.clone());
            SpriteRoot::calc_size(this);
        } else {
            SpriteRootVirtual::untruncate(this.clone());
        }
    }

    // PORT: copy of SpriteRoot.Untruncate (see sr_set_render_camera)
    pub fn sr_untruncate<T: SpriteRootVirtual>(this: &Gc<T>) {
        let s = sr(this);
        s.tl_truncate.x = 1.0;
        s.tl_truncate.y = 1.0;
        s.br_truncate.x = 1.0;
        s.br_truncate.y = 1.0;
        s.truncated = false;
        s.uv_rect = s.frame_info.uvs;
        SpriteRoot::set_bleed_compensation(this);
        SpriteRoot::calc_size(this);
    }

    // PORT: copy of SpriteRoot.Unclip (see sr_set_render_camera)
    pub fn sr_unclip<T: SpriteRootVirtual>(this: &Gc<T>) {
        let s = sr(this);
        if !s.ignore_clipping {
            s.left_clip_pct = 1.0;
            s.right_clip_pct = 1.0;
            s.top_clip_pct = 1.0;
            s.bottom_clip_pct = 1.0;
            s.clipped = false;
            s.uv_rect = s.frame_info.uvs;
            SpriteRoot::set_bleed_compensation(this);
            SpriteRoot::calc_size(this);
        }
    }

    // PORT: copy of SpriteRoot.SetCamera(Camera) (see sr_set_render_camera)
    pub fn sr_set_camera_1<T: SpriteRootVirtual>(this: &Gc<T>, c: Option<Gc<Camera>>) {
        let s = sr(this);
        let Some(c) = c else { return };
        if !s.m_started {
            return;
        }
        let ct = c.base.transform();
        let plane = plane_new(ct.forward(), ct.position());
        if !application::is_playing() {
            s.screen_size.x = c.pixel_width() as f32;
            s.screen_size.y = c.pixel_height() as f32;
            if s.screen_size.x != 0.0 {
                s.render_camera = Some(c.clone());
                if let Some(sp) = s.screen_placer.clone() {
                    sp.set_camera_1(s.render_camera.clone());
                }
                let distance_to_point = plane_distance_to_point(&plane, s.base.transform().position());
                s.world_units_per_screen_pixel = c.screen_to_world_point(Vec3::new(0.0, 1.0, distance_to_point)).distance(c.screen_to_world_point(Vec3::new(0.0, 0.0, distance_to_point)));
                if !s.hide_at_start {
                    SpriteRoot::calc_size(this);
                }
            }
        } else {
            s.render_camera = Some(c.clone());
            s.screen_size.x = c.pixel_width() as f32;
            s.screen_size.y = c.pixel_height() as f32;
            if let Some(sp) = s.screen_placer.clone() {
                sp.set_camera_1(s.render_camera.clone());
            }
            let distance_to_point = plane_distance_to_point(&plane, s.base.transform().position());
            s.world_units_per_screen_pixel = c.screen_to_world_point(Vec3::new(0.0, 1.0, distance_to_point)).distance(c.screen_to_world_point(Vec3::new(0.0, 0.0, distance_to_point)));
            SpriteRoot::calc_size(this);
        }
    }

    // PORT: copy of SpriteRoot.Hide (see sr_set_render_camera)
    pub fn sr_hide<T: SpriteRootVirtual>(this: &Gc<T>, tf: bool) {
        let s = sr(this);
        if let Some(m) = s.m_sprite_mesh.clone() {
            m.hide(tf);
        }
        s.m_hidden = tf;
    }

    // ------------------------------------------------------------------ SpriteBase base bodies

    fn sb<T: SpriteBaseVirtual + ?Sized>(t: &Gc<T>) -> &'static mut SpriteBase {
        unsafe { &mut *(t.m().sprite_base_mut() as *mut SpriteBase) }
    }

    // PORT: copy of SpriteBase.Awake (base.Awake() only) (see sr_set_render_camera)
    pub fn sb_awake<T: SpriteBaseVirtual>(this: &Gc<T>) {
        sr_awake(this);
    }

    // PORT: copy of SpriteBase.Start (see sr_set_render_camera)
    pub fn sb_start<T: SpriteBaseVirtual>(this: &Gc<T>) {
        sr_start(this);
        if let Some(m) = sr(this).m_sprite_mesh.clone() {
            m.set_use_uv2(sb(this).crossfade_frames);
        }
    }

    // PORT: copy of SpriteBase.Clear (see sr_set_render_camera)
    pub fn sb_clear<T: SpriteBaseVirtual>(this: &Gc<T>) {
        sr_clear(this);
        sb(this).anim_complete_delegate = None;
    }

    // PORT: copy of SpriteBase.OnDisable (see sr_set_render_camera)
    pub fn sb_on_disable<T: SpriteBaseVirtual>(this: &Gc<T>) {
        sr_on_disable(this);
        if sb(this).animating {
            SpriteBaseVirtual::remove_from_animated_list(this.clone());
            sb(this).animating = true;
        }
    }

    // PORT: copy of SpriteRoot.Delete (see sr_set_render_camera)
    pub fn sr_delete<T: SpriteRootVirtual>(this: &Gc<T>) {
        let s = sr(this);
        s.deleted = true;
        if !s.managed && application::is_playing() {
            if let Some(sm) = as_sprite_mesh(&SpriteRoot::sprite_mesh(this)) {
                // UnityEngine.Object.Destroy(mesh): dropping the reference frees it
                sm.set_mesh(None);
            }
        }
    }

    // PORT: copy of SpriteBase.Delete (see sr_set_render_camera). BTB2: tests `animating` (BTB1:
    // `currentlyAnimating`, gone in BTB2) and sets it back to true after RemoveFromAnimatedList.
    // public override void Delete()
    // {
    //     if (animating)
    //     {
    //         RemoveFromAnimatedList();
    //         animating = true;
    //     }
    //     base.Delete();
    // }
    pub fn sb_delete<T: SpriteBaseVirtual>(this: &Gc<T>) {
        if sb(this).animating {
            SpriteBaseVirtual::remove_from_animated_list(this.clone());
            sb(this).animating = true;
        }
        sr_delete(this);
    }

    // PORT: copy of SpriteBase.OnEnable (see sr_set_render_camera)
    pub fn sb_on_enable<T: SpriteBaseVirtual>(this: &Gc<T>) {
        sr_on_enable(this);
        if application::is_playing() && sb(this).animating {
            sb(this).animating = false;
            SpriteBaseVirtual::add_to_animated_list(this.clone());
        }
    }

    // PORT: copy of SpriteBase.Copy (see sr_set_render_camera)
    pub fn sb_copy<T: SpriteBaseVirtual>(this: &Gc<T>, s: Option<Gc<dyn SpriteRootVirtual>>) {
        sr_copy(this, s.clone());
        if let Some(sprite_base) = s.as_ref().and_then(as_sprite_base) {
            sb(this).default_anim = sprite_base.sprite_base().default_anim;
            sb(this).play_anim_on_start = sprite_base.sprite_base().play_anim_on_start;
        }
    }

    // PORT: copy of SpriteBase.Hide (see sr_set_render_camera)
    pub fn sb_hide<T: SpriteBaseVirtual>(this: &Gc<T>, tf: bool) {
        sr_hide(this, tf);
        if tf {
            SpriteBase::pause_anim(this);
        }
    }

    // ------------------------------------------------------------------ AutoSpriteBase base bodies

    fn asb<T: AutoSpriteBaseVirtual + ?Sized>(t: &Gc<T>) -> &'static mut AutoSpriteBase {
        unsafe { &mut *(t.m().auto_sprite_base_mut() as *mut AutoSpriteBase) }
    }

    // PORT: copy of AutoSpriteBase.Awake (see sr_set_render_camera)
    pub fn asb_awake<T: AutoSpriteBaseVirtual>(this: &Gc<T>) {
        sb_awake(this);
        let states = AutoSpriteBaseVirtual::states(this.clone());
        asb(this).animations = Vec::with_capacity(states.len());
        for i in 0..states.len() {
            let a: Gc<dyn UVAnimationVirtual> = UVAnimation::new_1();
            asb(this).animations.push(Some(a.clone()));
            UVAnimation::set_anim_1(&a, states[i].clone(), i as i32);
        }
    }

    // PORT: copy of AutoSpriteBase.Clear (see sr_set_render_camera)
    pub fn asb_clear<T: AutoSpriteBaseVirtual>(this: &Gc<T>) {
        sb_clear(this);
        if asb(this).cur_anim.is_some() {
            SpriteBase::pause_anim(this);
            asb(this).cur_anim = None;
        }
    }

    // PORT: copy of AutoSpriteBase.Copy (see sr_set_render_camera)
    pub fn asb_copy<T: AutoSpriteBaseVirtual>(this: &Gc<T>, s: Option<Gc<dyn SpriteRootVirtual>>) {
        sb_copy(this, s.clone());
        let Some(auto_sprite_base) = s.as_ref().and_then(as_auto_sprite_base) else { return };
        if SpriteRoot::sprite_mesh(&auto_sprite_base).is_some() {
            let src = auto_sprite_base.auto_sprite_base().animations.clone();
            if src.len() > 0 {
                asb(this).animations = vec![None; src.len()];
                for i in 0..src.len() {
                    asb(this).animations[i] = src[i].as_ref().and_then(|a| UVAnimation::clone_1(a));
                }
            }
        } else {
            // States != null (always true for a Vec)
            let s_states = AutoSpriteBaseVirtual::states(auto_sprite_base.clone());
            asb(this).animations = vec![None; s_states.len()];
            for j in 0..s_states.len() {
                let a: Gc<dyn UVAnimationVirtual> = UVAnimation::new_1();
                asb(this).animations[j] = Some(a.clone());
                UVAnimation::set_anim_1(&a, s_states[j].clone(), j as i32);
            }
        }
    }

    // PORT: copy of AutoSpriteBase.StepAnim (inherited override; Rust traits have no inherited overrides)
    pub fn asb_step_anim<T: AutoSpriteBaseVirtual>(this: &Gc<T>, time: f32) -> bool {
        let Some(cur_anim) = asb(this).cur_anim.clone() else { return false };
        let b = sb(this);
        b.time_since_last_frame += 0f32.max(time);
        b.frames_to_advance = b.time_since_last_frame / b.time_between_anim_frames;
        if b.frames_to_advance < 1.0 {
            if b.crossfade_frames {
                SpriteRootVirtual::set_color(this.clone(), Vec4::new(1.0, 1.0, 1.0, 1.0 - b.frames_to_advance));
            }
            return true;
        }
        while b.frames_to_advance >= 1.0 {
            let cur_anim = asb(this).cur_anim.clone().unwrap_or(cur_anim.clone());
            if UVAnimation::get_next_frame(&cur_anim, &mut sr(this).frame_info) {
                b.frames_to_advance -= 1.0;
                b.time_since_last_frame -= b.time_between_anim_frames;
                continue;
            }
            if b.crossfade_frames {
                SpriteRootVirtual::set_color(this.clone(), Vec4::ONE);
            }
            match cur_anim.uv_animation().on_anim_end {
                UVAnimation_ANIM_END_ACTION::Do_Nothing => {
                    SpriteBase::pause_anim(this);
                    sr(this).uv_rect = sr(this).frame_info.uvs;
                    SpriteRoot::set_bleed_compensation(this);
                    if sr(this).auto_resize || sr(this).pixel_perfect {
                        SpriteRoot::calc_size(this);
                    }
                }
                UVAnimation_ANIM_END_ACTION::Revert_To_Static => {
                    SpriteBase::revert_to_static(this);
                }
                UVAnimation_ANIM_END_ACTION::Play_Default_Anim => {
                    if let Some(d) = b.anim_complete_delegate.clone() {
                        d(Some(this.clone() as Gc<dyn SpriteBaseVirtual>));
                    }
                    SpriteBaseVirtual::play_anim(this.clone(), b.default_anim);
                    return false;
                }
                UVAnimation_ANIM_END_ACTION::Hide => {
                    SpriteRootVirtual::hide(this.clone(), true);
                }
                UVAnimation_ANIM_END_ACTION::Deactivate => {
                    scene::set_active(&sr(this).base.game_object(), false);
                }
                UVAnimation_ANIM_END_ACTION::Destroy => {
                    if let Some(d) = b.anim_complete_delegate.clone() {
                        d(Some(this.clone() as Gc<dyn SpriteBaseVirtual>));
                    }
                    SpriteRootVirtual::delete(this.clone());
                    scene::destroy(&sr(this).base.game_object());
                }
            }
            if let Some(d) = b.anim_complete_delegate.clone() {
                d(Some(this.clone() as Gc<dyn SpriteBaseVirtual>));
            }
            if !b.animating {
                asb(this).cur_anim = None;
            }
            return false;
        }
        if b.crossfade_frames {
            let cur_anim = asb(this).cur_anim.clone().unwrap_or(cur_anim.clone());
            let cur_position = UVAnimation::get_cur_position(&cur_anim);
            let step_direction = UVAnimation::step_direction(&cur_anim);
            UVAnimation::get_next_frame(&cur_anim, &mut b.next_frame_info);
            let uvs2 = b.next_frame_info.uvs;
            sprite_mesh_uvs2_mut(&sr(this).m_sprite_mesh, |uvs| {
                if uvs.len() >= 4 {
                    uvs[0].x = uvs2.x_min();
                    uvs[0].y = uvs2.y_max();
                    uvs[1].x = uvs2.x_min();
                    uvs[1].y = uvs2.y_min();
                    uvs[2].x = uvs2.x_max();
                    uvs[2].y = uvs2.y_min();
                    uvs[3].x = uvs2.x_max();
                    uvs[3].y = uvs2.y_max();
                }
            });
            UVAnimation::set_current_frame(&cur_anim, cur_position);
            UVAnimation::set_step_direction(&cur_anim, step_direction);
            SpriteRootVirtual::set_color(this.clone(), Vec4::new(1.0, 1.0, 1.0, 1.0 - b.frames_to_advance));
        }
        sr(this).uv_rect = sr(this).frame_info.uvs;
        SpriteRoot::set_bleed_compensation(this);
        if sr(this).auto_resize || sr(this).pixel_perfect {
            SpriteRoot::calc_size(this);
        } else if sr(this).anchor == SpriteRoot_ANCHOR_METHOD::TEXTURE_OFFSET {
            SpriteRootVirtual::set_size(this.clone(), sr(this).width, sr(this).height);
        }
        true
    }

    // PORT: copy of AutoSpriteBase.PlayAnim(int) (inherited override)
    pub fn asb_play_anim<T: AutoSpriteBaseVirtual>(this: &Gc<T>, index: i32) {
        if index as usize >= asb(this).animations.len() || index < 0 {
            crate::error!("ERROR: Animation index {} is out of bounds!", index);
        } else {
            AutoSpriteBase::play_anim_2(this, asb(this).animations[index as usize].clone(), 0);
        }
    }

    // PORT: copy of AutoSpriteBase.PlayAnim(string) (inherited override)
    pub fn asb_play_anim_1<T: AutoSpriteBaseVirtual>(this: &Gc<T>, name: &str) {
        AutoSpriteBase::play_anim_5(this, name, 0);
    }

    // PORT: copy of AutoSpriteBase.PlayAnimInReverse(int) (inherited override)
    pub fn asb_play_anim_in_reverse<T: AutoSpriteBaseVirtual>(this: &Gc<T>, index: i32) {
        if index as usize >= asb(this).animations.len() || index < 0 {
            crate::error!("ERROR: Animation index {} is out of bounds!", index);
        } else {
            AutoSpriteBase::play_anim_in_reverse_2(this, asb(this).animations[index as usize].clone());
        }
    }

    // PORT: copy of AutoSpriteBase.PlayAnimInReverse(string) (inherited override)
    pub fn asb_play_anim_in_reverse_1<T: AutoSpriteBaseVirtual>(this: &Gc<T>, name: &str) {
        let anims = asb(this).animations.clone();
        for i in 0..anims.len() {
            if let Some(a) = &anims[i] {
                if a.uv_animation().name == name {
                    UVAnimation::play_in_reverse(a);
                    AutoSpriteBase::play_anim_in_reverse_2(this, Some(a.clone()));
                    return;
                }
            }
        }
        crate::error!("ERROR: Animation \"{}\" not found!", name);
    }

    // PORT: copy of AutoSpriteBase.StopAnim (inherited override)
    pub fn asb_stop_anim<T: AutoSpriteBaseVirtual>(this: &Gc<T>) {
        SpriteBaseVirtual::remove_from_animated_list(this.clone());
        if let Some(c) = asb(this).cur_anim.clone() {
            UVAnimation::reset(&c);
        }
        SpriteBase::revert_to_static(this);
    }

    // PORT: copy of AutoSpriteBase.AddToAnimatedList (inherited override). BTB2: no `currentlyAnimating`.
    // protected override void AddToAnimatedList()
    // {
    //     if (!animating && Application.isPlaying && base.gameObject.activeInHierarchy)
    //     {
    //         animating = true;
    //         SpriteAnimationPump.Add(this);
    //     }
    // }
    pub fn asb_add_to_animated_list<T: AutoSpriteBaseVirtual + crate::btb2::assembly_c_sharp::i_sprite_animatable::ISpriteAnimatable>(this: &Gc<T>) {
        if !sb(this).animating && application::is_playing() && sr(this).base.game_object().active_in_hierarchy() {
            sb(this).animating = true;
            SpriteAnimationPump::add(Some(this.clone() as Gc<dyn crate::btb2::assembly_c_sharp::i_sprite_animatable::ISpriteAnimatable>));
        }
    }

    // PORT: copy of AutoSpriteBase.RemoveFromAnimatedList (inherited override). BTB2: no `currentlyAnimating`.
    // protected override void RemoveFromAnimatedList()
    // {
    //     SpriteAnimationPump.Remove(this);
    //     animating = false;
    // }
    pub fn asb_remove_from_animated_list<T: AutoSpriteBaseVirtual + crate::btb2::assembly_c_sharp::i_sprite_animatable::ISpriteAnimatable>(this: &Gc<T>) {
        SpriteAnimationPump::remove(Some(this.clone() as Gc<dyn crate::btb2::assembly_c_sharp::i_sprite_animatable::ISpriteAnimatable>));
        sb(this).animating = false;
    }

    // PORT: copy of AutoSpriteBase.GetDefaultPixelSize (inherited override)
    pub fn asb_get_default_pixel_size<T: AutoSpriteBaseVirtual>(this: &Gc<T>, guid2_path: PathFromGUIDDelegate, loader: AssetLoaderDelegate) -> Vec2 {
        let default_state = AutoSpriteBaseVirtual::default_state(this.clone());
        let default_frame = AutoSpriteBaseVirtual::default_frame(this.clone());
        let Some(default_state) = default_state else { return Vec2::ZERO };
        if default_state.frame_gui_ds.len() == 0 {
            return Vec2::ZERO;
        }
        let Some(default_frame) = default_frame else {
            crate::warn!("Sprite \"{}\" does not seem to have been built to an atlas yet.", sr(this).base.game_object().name);
            return Vec2::ZERO;
        };
        let mut result = Vec2::ZERO;
        // PORT: (Texture2D)loader(guid2Path(frameGUIDs[0]), typeof(Texture2D)): the loader returns the opaque
        // UnityEngine_Object, which cannot be a Texture here, so the cast yields null like a failed load.
        let path = guid2_path.as_ref().map(|g| g(default_state.frame_gui_ds[0].clone())).unwrap_or_default();
        let _ = loader.as_ref().map(|l| l(path, uc::Type::default()));
        let texture2_d: Option<Gc<Texture>> = None;
        match texture2_d {
            None => {
                if let Some(m) = SpriteRoot::sprite_mesh(this) {
                    if let Some(t) = m.material().and_then(|mat| mat.get_texture("_MainTex")) {
                        result = Vec2::new(default_frame.uvs.width * t.width as f32, default_frame.uvs.height * t.height as f32);
                    }
                }
            }
            Some(t) => {
                result = Vec2::new(t.width as f32 * (1.0 / (default_frame.scale_factor.x * 2.0)), t.height as f32 * (1.0 / (default_frame.scale_factor.y * 2.0)));
            }
        }
        result
    }

    // PORT: copy of AutoSpriteBase.GetStateIndex (inherited override)
    pub fn asb_get_state_index<T: AutoSpriteBaseVirtual>(this: &Gc<T>, state_name: &str) -> i32 {
        let anims = &asb(this).animations;
        for i in 0..anims.len() {
            if let Some(a) = &anims[i] {
                if a.uv_animation().name.to_lowercase() == state_name.to_lowercase() {
                    return i as i32;
                }
            }
        }
        -1
    }

    // PORT: copy of AutoSpriteBase.SetState (inherited override)
    pub fn asb_set_state<T: AutoSpriteBaseVirtual>(this: &Gc<T>, index: i32) {
        SpriteBaseVirtual::play_anim(this.clone(), index);
    }

    // ------------------------------------------------------------------ AutoSpriteControlBase base bodies

    /// The interfaces every concrete AutoSpriteControlBase subclass implements (for the casts the bodies need).
    pub trait AscbObj: AutoSpriteControlBaseVirtual + crate::btb2::assembly_c_sharp::i_sprite_animatable::ISpriteAnimatable + IUIObject + IControl + 'static {}
    impl<T: AutoSpriteControlBaseVirtual + crate::btb2::assembly_c_sharp::i_sprite_animatable::ISpriteAnimatable + IUIObject + IControl + 'static> AscbObj for T {}

    fn ascb<T: AutoSpriteControlBaseVirtual + ?Sized>(t: &Gc<T>) -> &'static mut AutoSpriteControlBase {
        unsafe { &mut *(t.m().auto_sprite_control_base_mut() as *mut AutoSpriteControlBase) }
    }

    /// Runs `f` on every sprite of `aggregateLayers` (the nested null-checked loops of the ASCB overrides).
    fn each_aggregate_layer<T: AutoSpriteControlBaseVirtual + ?Sized>(this: &Gc<T>, mut f: impl FnMut(Gc<dyn SpriteRootVirtual>)) {
        let layers = ascb(this).aggregate_layers.clone();
        for i in 0..layers.len() {
            for j in 0..layers[i].len() {
                if let Some(l) = layers[i][j].clone() {
                    f(l);
                }
            }
        }
    }

    // PORT: copy of AutoSpriteControlBase.Text.get (see sr_set_render_camera)
    pub fn ascb_text<T: AscbObj>(this: &Gc<T>) -> String {
        ascb(this).text.clone().unwrap_or_default()
    }

    // PORT: copy of AutoSpriteControlBase.Text.set (see sr_set_render_camera)
    pub fn ascb_set_text<T: AscbObj>(this: &Gc<T>, value: String) {
        let a = ascb(this);
        a.text = Some(value);
        if a.sprite_text.is_none() {
            if a.text.as_deref() == Some("") {
                return;
            }
            let Some(ui) = UIManager::instance() else {
                crate::warn!("Warning: No UIManager exists in the scene. A UIManager with a default font is required to automatically add text to a control.");
                return;
            };
            if ui.default_font.is_none() {
                crate::warn!("Warning: No default font defined.  A UIManager object with a default font is required to automatically add text to a control.");
                return;
            }
            let my_go = sr(this).base.game_object();
            let game_object = GameObject::new("New Game Object");
            game_object.m().layer = my_go.layer;
            scene::set_parent(&game_object.transform, Some(&my_go.transform), true);
            game_object.transform.m().local_position = Vec3::ZERO;
            game_object.transform.m().local_rotation = Quat::IDENTITY;
            game_object.m().name = "control_text".to_string();
            let mesh_renderer = scene::add_component(&game_object, MeshRenderer::empty());
            mesh_renderer.m().set_shared_material(ui.default_font_material.clone());
            let st = scene::add_component(&game_object, SpriteText::default());
            a.sprite_text = Some(st.clone());
            st.m().font = ui.default_font.clone();
            st.m().offset_z = a.text_offset_z;
            st.set_persistent(sr(this).persistent);
            st.set_parent(Some(this.clone() as Gc<dyn IControl>));
            st.m().anchor = a.default_text_anchor;
            st.m().alignment = a.default_text_alignment;
            st.m().pixel_perfect = true;
            st.set_camera_1(sr(this).render_camera.clone());
            if application::is_playing() {
                st.set_persistent(sr(this).persistent);
            }
            st.start();
        }
        let st = a.sprite_text.clone().unwrap();
        st.set_text(a.text.clone().unwrap_or_default());
        a.text = Some(st.text());
        if a.include_text_in_auto_collider {
            AutoSpriteControlBaseVirtual::update_collider(this.clone());
        }
    }

    // PORT: copy of AutoSpriteControlBase.Start (see sr_set_render_camera)
    pub fn ascb_start<T: AscbObj>(this: &Gc<T>) {
        sb_start(this);
        let a = ascb(this);
        if UIManager::exists() {
            let ui = UIManager::instance().unwrap();
            if a.null_camera && ui.ui_cameras.len() > 0 {
                SpriteRootVirtual::set_camera_1(this.clone(), ui.ui_cameras[0].as_ref().and_then(|c| c.camera.clone()));
            }
            if application::is_playing() {
                if a.cancel_drag_easing == EZAnimation_EASING_TYPE::Default {
                    a.cancel_drag_easing = ui.cancel_drag_easing;
                }
                if a.cancel_drag_duration == -1.0 {
                    a.cancel_drag_duration = ui.cancel_drag_duration;
                }
                if a.drag_offset.is_nan() {
                    a.drag_offset = ui.default_drag_offset;
                }
            }
        }
        if let Some(st) = a.sprite_text.clone() {
            st.set_persistent(sr(this).persistent);
            st.set_parent(Some(this.clone() as Gc<dyn IControl>));
        }
    }

    // PORT: copy of AutoSpriteControlBase.OnEnable (see sr_set_render_camera)
    pub fn ascb_on_enable<T: AscbObj>(this: &Gc<T>) {
        sb_on_enable(this);
        let s = sr(this);
        if s.managed && s.m_sprite_mesh.is_some() && s.m_hidden {
            s.m_sprite_mesh.clone().unwrap().hide(true);
        }
    }

    // PORT: copy of AutoSpriteControlBase.OnDisable (see sr_set_render_camera)
    pub fn ascb_on_disable<T: AscbObj>(this: &Gc<T>) {
        sb_on_disable(this);
        if application::is_playing() {
            if EZAnimator::exists() {
                let an = EZAnimator::instance().unwrap();
                an.stop(Some(sr(this).base.game_object().into_any()));
                an.stop(Some(this.clone().into_any()));
            }
            if ascb(this).detarget_on_disable && UIManager::exists() {
                UIManager::instance().unwrap().detarget(Some(this.clone() as Gc<dyn IUIObject>));
            }
        }
    }

    // PORT: copy of AutoSpriteControlBase.OnInput(ref POINTER_INFO) (see sr_set_render_camera)
    pub fn ascb_on_input_1<T: AscbObj>(this: &Gc<T>, ptr: &mut POINTER_INFO) {
        if let Some(c) = AutoSpriteControlBaseVirtual::container(this.clone()) {
            ptr.caller_is_control = true;
            IUIObject::on_input(c, ptr.clone());
        }
    }

    // PORT: copy of AutoSpriteControlBase.Copy(SpriteRoot, ControlCopyFlags) (see sr_set_render_camera); BTB2's
    // C# (no AddComponent before the collider type check) differs from BTB1's in the Appearance/collider part.
    pub fn ascb_copy_3<T: AscbObj>(this: &Gc<T>, s: Option<Gc<dyn SpriteRootVirtual>>, flags: ControlCopyFlags) {
        let Some(s) = s else { return };
        if has_flag(flags, ControlCopyFlags::Appearance) {
            if application::is_playing() && SpriteRoot::started(&s) {
                asb_copy(this, Some(s.clone()));
            } else {
                AutoSpriteBaseVirtual::copy_all(this.clone(), Some(s.clone()));
            }
            if as_ascb(&s).is_none() {
                if sr(this).auto_resize || sr(this).pixel_perfect {
                    SpriteRoot::calc_size(this);
                } else {
                    SpriteRootVirtual::set_size(this.clone(), s.sprite_root().width, s.sprite_root().height);
                }
                SpriteRoot::set_bleed_compensation(this);
                return;
            }
        }
        // PORT: (AutoSpriteControlBase)s throws InvalidCastException in C# when s is not a control; stop here instead
        let Some(auto_sprite_control_base) = as_ascb(&s) else { return };
        let o = auto_sprite_control_base.auto_sprite_control_base();
        let me = ascb(this);
        if has_flag(flags, ControlCopyFlags::Transitions) {
            let is_toggle = Gc::<UIStateToggleBtn>::from_any(&AutoSpriteControlBaseVirtual::into_any_rc(auto_sprite_control_base.clone())).is_some();
            let src = AutoSpriteControlBaseVirtual::transitions(auto_sprite_control_base.clone());
            if is_toggle || !application::is_playing() {
                // autoSpriteControlBase.Transitions != null (always true for a Vec)
                let mut list: Vec<Option<Gc<EZTransitionList>>> = Vec::with_capacity(src.len());
                for _ in 0..src.len() {
                    list.push(Some(EZTransitionList::new_1()));
                }
                AutoSpriteControlBaseVirtual::set_transitions(this.clone(), list.clone());
                for i in 0..list.len() {
                    if let Some(t) = &src[i] {
                        t.copy_to_new_1(list[i].clone(), true);
                    }
                }
            } else {
                let dst = AutoSpriteControlBaseVirtual::transitions(this.clone());
                let mut j = 0;
                while j < dst.len() && j < src.len() {
                    if let Some(t) = &src[j] {
                        t.copy_to_1(dst[j].clone(), true);
                    }
                    j += 1;
                }
            }
        }
        if has_flag(flags, ControlCopyFlags::Text) {
            if me.sprite_text.is_none() {
                if let Some(ost) = o.sprite_text.clone() {
                    let src_go = ost.base.game_object();
                    let (game_object, _) = scene::instantiate_live(&src_go, None, None, false);
                    scene::set_parent(&game_object.transform, Some(&sr(this).base.transform()), true);
                    let ot = ost.base.transform();
                    game_object.transform.m().local_position = ot.local_position;
                    game_object.transform.m().local_scale = ot.local_scale;
                    game_object.transform.m().local_rotation = ot.local_rotation;
                }
            }
            if let Some(st) = me.sprite_text.clone() {
                st.copy(o.sprite_text.clone());
            }
            me.text = o.text.clone();
            me.text_offset_z = o.text_offset_z;
            me.include_text_in_auto_collider = o.include_text_in_auto_collider;
        }
        if has_flag(flags, ControlCopyFlags::Data) {
            me.data = o.data.clone();
        }
        if has_flag(flags, ControlCopyFlags::Appearance) {
            let my_go = sr(this).base.game_object();
            if let Some(oc) = collider_of(&auto_sprite_control_base.sprite_root().base) {
                // BTB2: base.collider.GetType() with no collider of our own throws (BTB1 added one first); the
                // per-type `if (base.collider == null) AddComponent(...)` checks after it can never run.
                let c = collider_of(&sr(this).base).expect("NullReferenceException: AutoSpriteControlBase.Copy base.collider.GetType()");
                if same_collider_type(&c, &oc) {
                    match oc.shape {
                        ColliderShape::Box { center, size } => {
                            c.m().shape = ColliderShape::Box { center, size };
                        }
                        ColliderShape::Sphere { center, radius } => {
                            c.m().shape = ColliderShape::Sphere { center, radius };
                        }
                        ColliderShape::Mesh => {
                            // PORT: meshCollider.smoothSphereCollisions has no engine equivalent
                            c.m().convex = oc.convex;
                            c.set_shared_mesh(oc.mesh.clone());
                        }
                        ColliderShape::Capsule { center, radius, height, direction } => {
                            c.m().shape = ColliderShape::Capsule { center, radius, height, direction };
                        }
                    }
                    c.m().is_trigger = oc.is_trigger;
                }
            } else if application::is_playing() {
                let s_ = sr(this);
                let ow = auto_sprite_control_base.sprite_root().width;
                let oh = auto_sprite_control_base.sprite_root().height;
                let my_col = collider_of(&s_.base);
                if my_col.is_none() && s_.width != 0.0 && s_.height != 0.0 && !s_.width.is_nan() && !s_.height.is_nan() {
                    let mut bc = Collider::new_box(Vec3::ZERO, Vec3::new(ow, oh, 0.001));
                    bc.set_center(SpriteRoot::get_center_point(&auto_sprite_control_base));
                    bc.is_trigger = true;
                    scene::add_component(&my_go, bc);
                } else if let Some(c) = my_col {
                    match c.shape {
                        ColliderShape::Box { .. } => {
                            c.m().shape = ColliderShape::Box { center: SpriteRoot::get_center_point(&auto_sprite_control_base), size: Vec3::new(ow, oh, 0.001) };
                        }
                        ColliderShape::Sphere { .. } => {
                            c.m().shape = ColliderShape::Sphere { center: SpriteRoot::get_center_point(&auto_sprite_control_base), radius: ow.max(oh) };
                        }
                        _ => {}
                    }
                }
            }
        }
        if has_flag(flags, ControlCopyFlags::DragDrop) {
            me.is_draggable = o.is_draggable;
            me.drag_offset = o.drag_offset;
            me.cancel_drag_easing = o.cancel_drag_easing;
            me.cancel_drag_duration = o.cancel_drag_duration;
        }
        if has_flag(flags, ControlCopyFlags::Settings) {
            me.detarget_on_disable = o.detarget_on_disable;
        }
        if has_flag(flags, ControlCopyFlags::Invocation) {
            me.change_delegate = o.change_delegate.clone();
            me.input_delegate = o.input_delegate.clone();
        }
        if !has_flag(flags, ControlCopyFlags::State) && !has_flag(flags, ControlCopyFlags::Appearance) {
            return;
        }
        AutoSpriteControlBaseVirtual::set_container(this.clone(), AutoSpriteControlBaseVirtual::container(auto_sprite_control_base.clone()));
        if application::is_playing() {
            AutoSpriteControlBaseVirtual::set_control_is_enabled(this.clone(), AutoSpriteControlBaseVirtual::control_is_enabled(auto_sprite_control_base.clone()));
            SpriteRootVirtual::hide(this.clone(), SpriteRoot::is_hidden(&auto_sprite_control_base));
        }
        if let Some(cur_anim) = asb(this).cur_anim.clone() {
            if cur_anim.uv_animation().index == -1 {
                if let Some(oc) = auto_sprite_control_base.auto_sprite_base().cur_anim.clone() {
                    asb(this).cur_anim = UVAnimation::clone_1(&oc);
                }
                AutoSpriteBase::play_anim_3(this, asb(this).cur_anim.clone());
            } else {
                SpriteRootVirtual::set_state(this.clone(), cur_anim.uv_animation().index);
            }
        } else {
            SpriteRootVirtual::set_state(this.clone(), 0);
        }
    }

    // PORT: copy of AutoSpriteControlBase.Clipped.set (inherited override)
    pub fn ascb_set_clipped<T: AscbObj>(this: &Gc<T>, value: bool) {
        if sr(this).ignore_clipping {
            return;
        }
        sr_set_clipped(this, value);
        if let Some(st) = ascb(this).sprite_text.clone() {
            st.set_clipped(value);
        }
        each_aggregate_layer(this, |l| SpriteRootVirtual::set_clipped(l, value));
        AutoSpriteControlBaseVirtual::update_collider(this.clone());
    }

    // PORT: copy of AutoSpriteControlBase.ClippingRect.set (inherited override)
    pub fn ascb_set_clipping_rect<T: AscbObj>(this: &Gc<T>, value: Rect3D) {
        if sr(this).ignore_clipping {
            return;
        }
        sr_set_clipping_rect(this, value.clone());
        if let Some(st) = ascb(this).sprite_text.clone() {
            st.set_clipping_rect(value.clone());
        }
        each_aggregate_layer(this, |l| SpriteRootVirtual::set_clipping_rect(l, value.clone()));
        AutoSpriteControlBaseVirtual::update_collider(this.clone());
    }

    // PORT: copy of AutoSpriteControlBase.RenderCamera.set (inherited override)
    pub fn ascb_set_render_camera<T: AscbObj>(this: &Gc<T>, value: Option<Gc<Camera>>) {
        sr_set_render_camera(this, value.clone());
        if let Some(st) = ascb(this).sprite_text.clone() {
            st.set_render_camera(value);
        }
    }

    // PORT: copy of AutoSpriteControlBase.Init (inherited override)
    pub fn ascb_init<T: AscbObj>(this: &Gc<T>) {
        ascb(this).null_camera = sr(this).render_camera.is_none();
        sr_init(this);
    }

    // PORT: copy of AutoSpriteControlBase.TruncateTop (inherited override)
    pub fn ascb_truncate_top<T: AscbObj>(this: &Gc<T>, pct: f32) {
        sr_truncate_top(this, pct);
        each_aggregate_layer(this, |l| SpriteRootVirtual::truncate_top(l, pct));
    }
    // PORT: copy of AutoSpriteControlBase.TruncateBottom (inherited override)
    pub fn ascb_truncate_bottom<T: AscbObj>(this: &Gc<T>, pct: f32) {
        sr_truncate_bottom(this, pct);
        each_aggregate_layer(this, |l| SpriteRootVirtual::truncate_bottom(l, pct));
    }
    // PORT: copy of AutoSpriteControlBase.TruncateLeft (inherited override)
    pub fn ascb_truncate_left<T: AscbObj>(this: &Gc<T>, pct: f32) {
        sr_truncate_left(this, pct);
        each_aggregate_layer(this, |l| SpriteRootVirtual::truncate_left(l, pct));
    }
    // PORT: copy of AutoSpriteControlBase.TruncateRight (inherited override)
    pub fn ascb_truncate_right<T: AscbObj>(this: &Gc<T>, pct: f32) {
        sr_truncate_right(this, pct);
        each_aggregate_layer(this, |l| SpriteRootVirtual::truncate_right(l, pct));
    }
    // PORT: copy of AutoSpriteControlBase.Untruncate (inherited override)
    pub fn ascb_untruncate<T: AscbObj>(this: &Gc<T>) {
        sr_untruncate(this);
        each_aggregate_layer(this, |l| SpriteRootVirtual::untruncate(l));
    }

    // PORT: copy of AutoSpriteControlBase.Unclip (inherited override)
    pub fn ascb_unclip<T: AscbObj>(this: &Gc<T>) {
        if sr(this).ignore_clipping {
            return;
        }
        sr_unclip(this);
        if let Some(st) = ascb(this).sprite_text.clone() {
            st.unclip();
        }
        each_aggregate_layer(this, |l| SpriteRootVirtual::unclip(l));
        AutoSpriteControlBaseVirtual::update_collider(this.clone());
    }

    // PORT: copy of AutoSpriteControlBase.SetCamera(Camera) (inherited override)
    pub fn ascb_set_camera_1<T: AscbObj>(this: &Gc<T>, c: Option<Gc<Camera>>) {
        sr_set_camera_1(this, c.clone());
        if let Some(st) = ascb(this).sprite_text.clone() {
            st.set_camera_1(c);
        }
        if sr(this).pixel_perfect {
            AutoSpriteControlBaseVirtual::update_collider(this.clone());
        }
    }

    // PORT: copy of AutoSpriteControlBase.Hide (inherited override)
    pub fn ascb_hide<T: AscbObj>(this: &Gc<T>, tf: bool) {
        if !sr(this).m_started {
            SpriteRootVirtual::start(this.clone());
        }
        let col = collider_of(&sr(this).base);
        if !SpriteRoot::is_hidden(this) && tf {
            if let Some(c) = &col {
                if let ColliderShape::Box { center, size } = c.shape {
                    if application::is_playing() {
                        ascb(this).saved_collider_size = size;
                        c.m().shape = ColliderShape::Box { center, size: Vec3::ZERO };
                    }
                }
            }
        } else if SpriteRoot::is_hidden(this) && !tf {
            if let Some(c) = &col {
                if let ColliderShape::Box { center, .. } = c.shape {
                    c.m().shape = ColliderShape::Box { center, size: ascb(this).saved_collider_size };
                }
            }
        }
        sb_hide(this, tf);
        each_aggregate_layer(this, |l| SpriteRootVirtual::hide(l, tf));
        if let Some(st) = ascb(this).sprite_text.clone() {
            st.hide(tf);
        }
        if !tf {
            AutoSpriteControlBaseVirtual::update_collider(this.clone());
        }
    }

    // PORT: copy of AutoSpriteControlBase.Awake (inherited override)
    pub fn ascb_awake<T: AscbObj>(this: &Gc<T>) {
        asb_awake(this);
        match ascb(this).drag_drop_helper.clone() {
            None => ascb(this).drag_drop_helper = Some(EZDragDropHelper::new(Some(this.clone() as Gc<dyn IUIObject>))),
            Some(h) => h.m().host = Some(this.clone() as Gc<dyn IUIObject>),
        }
        if collider_of(&sr(this).base).is_some() {
            ascb(this).custom_collider = true;
        }
        SpriteRootVirtual::init(this.clone());
        let w = this.downgrade();
        SpriteBase::add_sprite_resized_delegate(this, Some(Rc::new(move |nw: f32, nh: f32, sprite: Option<Gc<dyn SpriteRootVirtual>>| {
            if let Some(t) = w.upgrade() {
                AutoSpriteControlBase::on_resize(&t, nw, nh, sprite);
            }
        })));
    }

    // PORT: copy of AutoSpriteControlBase.DoMirror (inherited override). The body only runs in the Unity editor
    // (!Application.isPlaying); the editor mirror is not ported and is_playing() is always true.
    pub fn ascb_do_mirror<T: AscbObj>(this: &Gc<T>) {
        if !application::is_playing() {
            if sr(this).screen_size.x == 0.0 || sr(this).screen_size.y == 0.0 {
                SpriteRootVirtual::start(this.clone());
            }
            SpriteRootVirtual::init(this.clone());
        }
    }

    // ------------------------------------------------------------------ UIButton bodies (shared by its subclasses)

    /// UIButton and its subclasses (plus the interfaces the bodies cast `this` to).
    pub trait BtnObj: UIButtonVirtual + AscbObj {}
    impl<T: UIButtonVirtual + AscbObj> BtnObj for T {}

    fn btn<T: UIButtonVirtual + ?Sized>(t: &Gc<T>) -> &'static mut UIButton {
        unsafe { &mut *(t.m().ui_button_mut() as *mut UIButton) }
    }

    /// `RunFollowupTrans` as a delegate: one Rc per button (C# compares delegates by target+method, so
    /// Add/RemoveTransitionEndDelegate must see the same Rc).
    fn btn_run_followup_del<T: UIButtonVirtual + ?Sized>(this: &Gc<T>) -> crate::btb2::assembly_c_sharp::ez_transition::EZTransition_OnTransitionEndDelegate {
        let key = this.addr();
        FOLLOWUP_DELS.with(|m| {
            let mut m = m.borrow_mut();
            if let Some(d) = m.get(&key) {
                return Some(d.clone());
            }
            let w = this.downgrade();
            let d: Rc<dyn Fn(Option<Gc<EZTransition>>)> = Rc::new(move |trans| {
                if let Some(t) = w.upgrade() {
                    btn_run_followup_trans(&t, trans);
                }
            });
            m.insert(key, d.clone());
            Some(d)
        })
    }
    thread_local! {
        static FOLLOWUP_DELS: std::cell::RefCell<std::collections::HashMap<usize, Rc<dyn Fn(Option<Gc<EZTransition>>)>>> = std::cell::RefCell::new(std::collections::HashMap::new());
    }

    fn tl_get(l: &Vec<Option<Gc<EZTransitionList>>>, i: i32, j: i32) -> Option<Gc<EZTransition>> {
        l.get(i as usize).cloned().flatten().and_then(|t| t.list.get(j as usize).cloned().flatten())
    }

    /// UIButton.RunFollowupTrans.
    pub fn btn_run_followup_trans<T: UIButtonVirtual + ?Sized>(this: &Gc<T>, trans: Option<Gc<EZTransition>>) {
        if sr(this).deleted {
            if let Some(t) = &trans { t.remove_transition_end_delegate(btn_run_followup_del(this)); }
            return;
        }
        let b = btn(this);
        b.prev_transition = None;
        b.next_transition = None;
        if let Some(t) = &trans { t.remove_transition_end_delegate(btn_run_followup_del(this)); }
        b.transition_queued = false;
        UIButtonVirtual::set_control_state(this.clone(), b.next_state);
    }

    /// UIButton.controlIsEnabled.set.
    pub fn btn_set_control_is_enabled<T: BtnObj>(this: &Gc<T>, value: bool) {
        let flag = ascb(this).m_control_is_enabled;
        ascb(this).m_control_is_enabled = value;
        if !value {
            UIButtonVirtual::set_control_state(this.clone(), UIButton_CONTROL_STATE::DISABLED);
        } else if !flag {
            UIButtonVirtual::set_control_state(this.clone(), UIButton_CONTROL_STATE::NORMAL);
        }
    }

    /// UIButton.Text.set.
    pub fn btn_set_text<T: BtnObj>(this: &Gc<T>, value: String) {
        let flag = ascb(this).sprite_text.is_none();
        ascb_set_text(this, value);
        if !flag || ascb(this).sprite_text.is_none() || !application::is_playing() {
            return;
        }
        let st_go = ascb(this).sprite_text.as_ref().map(|s| s.base.game_object());
        let tr = btn(this).transitions.clone();
        for i in 0..tr.len() {
            if let Some(t) = &tr[i] {
                for j in 0..t.list.len() {
                    if let Some(e) = &t.list[j] {
                        e.add_sub_subject(st_go.clone());
                    }
                }
            }
        }
    }

    /// UIButton.GetTransitions.
    pub fn btn_get_transitions<T: BtnObj>(this: &Gc<T>, index: i32) -> Option<Gc<EZTransitionList>> {
        let tr = &btn(this).transitions;
        if index as usize >= tr.len() {
            return None;
        }
        tr[index as usize].clone()
    }

    /// UIButton.GetStateLabel.
    pub fn btn_get_state_label<T: BtnObj>(this: &Gc<T>, index: i32) -> String {
        btn(this).state_labels[index as usize].clone()
    }

    /// UIButton.SetStateLabel.
    pub fn btn_set_state_label<T: BtnObj>(this: &Gc<T>, index: i32, label: &str) {
        btn(this).state_labels[index as usize] = label.to_string();
        if index == btn(this).m_ctrl_state as i32 {
            AutoSpriteControlBase::use_state_label(this, index);
        }
    }

    /// `ptr.hitInfo.collider == base.collider`.
    fn hit_is_own_collider<T: BtnObj>(this: &Gc<T>, ptr: &POINTER_INFO) -> bool {
        let own = collider_of(&sr(this).base);
        match (&ptr.hit_info, &own) {
            (Some(h), Some(c)) => Gc::ptr_eq(&h.collider, c),
            (None, None) => true,
            _ => false,
        }
    }

    /// UIButton.OnInput(ref POINTER_INFO). `base_on_input` is the C# `base.OnInput(ref ptr)` of the class
    /// that owns the body (AutoSpriteControlBase for UIButton).
    pub fn btn_on_input_1<T: BtnObj>(this: &Gc<T>, ptr: &mut POINTER_INFO) {
        if sr(this).deleted {
            return;
        }
        if !ascb(this).m_control_is_enabled || SpriteRoot::is_hidden(this) {
            ascb_on_input_1(this, ptr);
            return;
        }
        if let Some(d) = ascb(this).input_delegate.clone() {
            d(ptr);
        }
        if !ascb(this).m_control_is_enabled || SpriteRoot::is_hidden(this) {
            ascb_on_input_1(this, ptr);
            return;
        }
        let b = btn(this);
        match ptr.evt {
            POINTER_INFO_INPUT_EVENT::MOVE => {
                if b.m_ctrl_state != UIButton_CONTROL_STATE::OVER {
                    UIButtonVirtual::set_control_state(this.clone(), UIButton_CONTROL_STATE::OVER);
                    if let Some(a) = b.sound_on_over.clone() {
                        if let Some(clip) = a.clip() { a.play_one_shot(&clip, 1.0); }
                    }
                }
            }
            POINTER_INFO_INPUT_EVENT::PRESS | POINTER_INFO_INPUT_EVENT::DRAG => {
                UIButtonVirtual::set_control_state(this.clone(), UIButton_CONTROL_STATE::ACTIVE);
            }
            POINTER_INFO_INPUT_EVENT::RELEASE | POINTER_INFO_INPUT_EVENT::TAP => {
                if ptr.type_ != POINTER_INFO_POINTER_TYPE::TOUCHPAD && hit_is_own_collider(this, ptr) {
                    UIButtonVirtual::set_control_state(this.clone(), UIButton_CONTROL_STATE::OVER);
                } else {
                    UIButtonVirtual::set_control_state(this.clone(), UIButton_CONTROL_STATE::NORMAL);
                }
            }
            POINTER_INFO_INPUT_EVENT::MOVE_OFF | POINTER_INFO_INPUT_EVENT::RELEASE_OFF => {
                UIButtonVirtual::set_control_state(this.clone(), UIButton_CONTROL_STATE::NORMAL);
            }
            _ => {}
        }
        ascb_on_input_1(this, ptr);
        if b.repeat {
            if b.m_ctrl_state != UIButton_CONTROL_STATE::ACTIVE {
                return;
            }
        } else if ptr.evt != b.when_to_invoke {
            return;
        }
        if ptr.evt == b.when_to_invoke {
            if let Some(a) = b.sound_on_click.clone() {
                if let Some(clip) = a.clip() { a.play_one_shot(&clip, 1.0); }
            }
        }
        if let Some(slot) = b.script_with_method_to_invoke.clone() {
            invoke(&slot, &b.method_to_invoke, b.delay);
        }
        if let Some(d) = ascb(this).change_delegate.clone() {
            d(Some(this.clone() as Gc<dyn IUIObject>));
        }
    }

    /// UIButton.Copy(SpriteRoot, ControlCopyFlags).
    pub fn btn_copy_3<T: BtnObj>(this: &Gc<T>, s: Option<Gc<dyn SpriteRootVirtual>>, flags: ControlCopyFlags) {
        ascb_copy_3(this, s.clone(), flags);
        let Some(ui_button) = s.as_ref().and_then(as_ui_button) else { return };
        let o = ui_button.ui_button();
        let b = btn(this);
        if has_flag(flags, ControlCopyFlags::State) {
            b.prev_transition = o.prev_transition.clone();
            if application::is_playing() {
                UIButtonVirtual::set_control_state(this.clone(), UIButton::control_state(&ui_button));
            }
        }
        if has_flag(flags, ControlCopyFlags::Invocation) {
            b.script_with_method_to_invoke = o.script_with_method_to_invoke.clone();
            b.method_to_invoke = o.method_to_invoke.clone();
            b.when_to_invoke = o.when_to_invoke;
            b.delay = o.delay;
        }
        if has_flag(flags, ControlCopyFlags::Sound) {
            b.sound_on_over = o.sound_on_over.clone();
            b.sound_on_click = o.sound_on_click.clone();
        }
        if has_flag(flags, ControlCopyFlags::Settings) {
            b.repeat = o.repeat;
        }
    }

    /// UIButton.DrawPreTransitionUI (editor GUI).
    pub fn btn_draw_pre_transition_ui<T: BtnObj>(this: &Gc<T>, sel_state: i32, gui: Option<Gc<dyn crate::btb2::assembly_c_sharp::igui_script_selector::IGUIScriptSelector>>) {
        let b = btn(this);
        if let Some(gui) = gui {
            b.script_with_method_to_invoke = gui.draw_script_selection(b.script_with_method_to_invoke.clone(), &mut b.method_to_invoke);
        }
    }

    /// UIButton.Start.
    pub fn btn_start<T: BtnObj>(this: &Gc<T>) {
        if sr(this).m_started {
            return;
        }
        ascb_start(this);
        let b = btn(this);
        if application::is_playing() {
            ascb(this).aggregate_layers = vec![b.layers.clone()];
            let go = sr(this).base.game_object();
            let st_go = ascb(this).sprite_text.as_ref().map(|s| s.base.game_object());
            for i in 0..b.transitions.len() {
                if let Some(t) = b.transitions[i].clone() {
                    for j in 0..t.list.len() {
                        if let Some(e) = t.list[j].clone() {
                            e.set_main_subject(Some(go.clone()));
                            if st_go.is_some() {
                                e.add_sub_subject(st_go.clone());
                            }
                        }
                    }
                }
            }
            b.state_indices = vec![0; b.layers.len() * 4];
            for k in 0..b.layers.len() {
                let Some(layer) = b.layers[k].clone() else {
                    crate::error!("A null layer sprite was encountered on control \"{}\". Please fill in the layer reference, or remove the empty element.", go.name);
                    continue;
                };
                b.state_indices[k * 4] = SpriteRootVirtual::get_state_index(layer.clone(), "normal");
                b.state_indices[k * 4 + 1] = SpriteRootVirtual::get_state_index(layer.clone(), "over");
                b.state_indices[k * 4 + 2] = SpriteRootVirtual::get_state_index(layer.clone(), "active");
                b.state_indices[k * 4 + 3] = SpriteRootVirtual::get_state_index(layer.clone(), "disabled");
                let lgo = Some(layer.sprite_root().base.game_object());
                let add = |i: i32, j: i32| { if let Some(e) = tl_get(&b.transitions, i, j) { e.add_sub_subject(lgo.clone()); } };
                if b.state_indices[k * 4] != -1 {
                    add(0, 0);
                    add(0, 1);
                    add(0, 2);
                }
                if b.state_indices[k * 4 + 1] != -1 {
                    add(1, 0);
                    add(1, 1);
                }
                if b.state_indices[k * 4 + 2] != -1 {
                    add(2, 0);
                    add(2, 1);
                }
                if b.state_indices[k * 4 + 3] != -1 {
                    add(3, 0);
                    add(3, 1);
                    add(3, 2);
                }
                let idx = b.state_indices.get(k * 4 + b.m_ctrl_state as usize).copied().unwrap_or(-1);
                if idx != -1 {
                    SpriteRootVirtual::set_state(layer, idx);
                } else {
                    SpriteRootVirtual::hide(layer, true);
                }
            }
            if collider_of(&sr(this).base).is_none() {
                AutoSpriteControlBaseVirtual::add_collider(this.clone());
            }
            SpriteRootVirtual::set_state(this.clone(), b.m_ctrl_state as i32);
        }
        if sr(this).managed && sr(this).m_hidden {
            SpriteRootVirtual::hide(this.clone(), true);
        }
    }

    /// UIButton.OnEnable.
    pub fn btn_on_enable<T: BtnObj>(this: &Gc<T>) {
        ascb_on_enable(this);
        if application::is_playing() && sr(this).m_started {
            // (CONTROL_STATE)(-1)
            btn(this).m_ctrl_state = UIButton_CONTROL_STATE::from_i32(-1); // PORT: = UNSET (-1) once btb2 ui_button.rs has BTB1's UNSET variant
            if AutoSpriteControlBaseVirtual::control_is_enabled(this.clone()) {
                UIButtonVirtual::set_control_state_1(this.clone(), UIButton_CONTROL_STATE::NORMAL, true);
            } else {
                UIButtonVirtual::set_control_state_1(this.clone(), UIButton_CONTROL_STATE::DISABLED, true);
            }
        }
    }

    /// UIButton.OnDisable.
    pub fn btn_on_disable<T: BtnObj>(this: &Gc<T>) {
        ascb_on_disable(this);
        let b = btn(this);
        if b.transition_queued {
            if let Some(n) = b.next_transition.clone() { n.remove_transition_end_delegate(btn_run_followup_del(this)); }
            b.transition_queued = false;
        }
        if EZAnimator::exists() && !sr(this).deleted {
            let flag = b.always_finish_active_transition;
            b.always_finish_active_transition = false;
            if let Some(p) = b.prev_transition.clone() {
                if p.is_running() {
                    p.end();
                }
            }
            b.always_finish_active_transition = flag;
        }
        b.prev_transition = None;
    }

    /// UIButton.InitUVs.
    pub fn btn_init_u_vs<T: BtnObj>(this: &Gc<T>) {
        let st0 = btn(this).states.get(0).cloned().flatten();
        if let Some(st0) = st0 {
            if st0.sprite_frames.len() != 0 {
                sr(this).frame_info.copy(st0.sprite_frames[0].clone());
            }
        }
        sr_init_u_vs(this);
    }

    // ------------------------------------------------------------------ UIPanelBase base bodies

    fn pb<T: UIPanelBaseVirtual + ?Sized>(t: &Gc<T>) -> &'static mut UIPanelBase {
        unsafe { &mut *(t.m().ui_panel_base_mut() as *mut UIPanelBase) }
    }

    // PORT: copy of UIPanelBase.OnInput(POINTER_INFO) (see sr_set_render_camera)
    pub fn pb_on_input<T: UIPanelBaseVirtual + ?Sized>(this: &Gc<T>, ptr: POINTER_INFO) {
        let mut ptr = ptr;
        if let Some(c) = pb(this).container.clone() {
            ptr.caller_is_control = true;
            IUIObject::on_input(c, ptr);
        }
    }

    // PORT: copy of UIPanelBase.StartTransition(SHOW_MODE) (see sr_set_render_camera)
    pub fn pb_start_transition<T: UIPanelBaseVirtual + ?Sized>(this: &Gc<T>, mode: UIPanelManager_SHOW_MODE) {
        if !pb(this).m_started {
            UIPanelBaseVirtual::start(this.clone());
        }
        if let Some(p) = pb(this).prev_transition.clone() {
            p.stop_safe();
        }
        pb(this).prev_trans_index = mode as i32;
        if pb(this).block_input.get(mode as usize).copied().unwrap_or(false) {
            if let Some(ui) = UIManager::instance() { ui.lock_input(); }
        }
        let tl = UIPanelBaseVirtual::transitions(this.clone());
        pb(this).prev_transition = tl.and_then(|l| l.list.get(pb(this).prev_trans_index as usize).cloned().flatten());
        if pb(this).deactivate_all_on_dismiss && (mode == UIPanelManager_SHOW_MODE::BringInBack || mode == UIPanelManager_SHOW_MODE::BringInForward) {
            scene::set_active(&pb(this).base.game_object(), true);
            UIPanelBaseVirtual::start(this.clone());
        }
        if let Some(p) = pb(this).prev_transition.clone() {
            p.start();
        }
    }

    thread_local! {
        static MULTICAST: std::cell::RefCell<std::collections::HashMap<usize, Vec<Rc<dyn std::any::Any>>>> = std::cell::RefCell::new(std::collections::HashMap::new());
    }

    fn rc_addr<A>(r: &Rc<dyn Fn(A)>) -> usize { Rc::as_ptr(r) as *const u8 as usize }

    /// `Delegate.Combine(a, b)`.
    pub fn delegate_combine<A: Clone + 'static>(a: Option<Rc<dyn Fn(A)>>, b: Option<Rc<dyn Fn(A)>>) -> Option<Rc<dyn Fn(A)>> {
        let mut parts = delegate_parts(&a);
        parts.extend(delegate_parts(&b));
        delegate_from_parts(parts)
    }

    /// `Delegate.Remove(a, b)`: removes the last occurrence of b's invocation list from a's.
    pub fn delegate_remove<A: Clone + 'static>(a: Option<Rc<dyn Fn(A)>>, b: Option<Rc<dyn Fn(A)>>) -> Option<Rc<dyn Fn(A)>> {
        let mut parts = delegate_parts(&a);
        let rem = delegate_parts(&b);
        if rem.is_empty() {
            return a;
        }
        let n = rem.len();
        if parts.len() >= n {
            let mut i = parts.len() - n + 1;
            while i > 0 {
                i -= 1;
                if (0..n).all(|k| rc_addr(&parts[i + k]) == rc_addr(&rem[k])) {
                    parts.drain(i..i + n);
                    return delegate_from_parts(parts);
                }
            }
        }
        a
    }

    fn delegate_parts<A: Clone + 'static>(d: &Option<Rc<dyn Fn(A)>>) -> Vec<Rc<dyn Fn(A)>> {
        let Some(d) = d else { return Vec::new() };
        let key = rc_addr(d);
        let stored = MULTICAST.with(|m| m.borrow().get(&key).cloned());
        match stored {
            Some(v) => v.into_iter().filter_map(|p| p.downcast::<Rc<dyn Fn(A)>>().ok().map(|x| (*x).clone())).collect(),
            None => vec![d.clone()],
        }
    }

    fn delegate_from_parts<A: Clone + 'static>(parts: Vec<Rc<dyn Fn(A)>>) -> Option<Rc<dyn Fn(A)>> {
        match parts.len() {
            0 => None,
            1 => Some(parts[0].clone()),
            _ => {
                let call = parts.clone();
                let d: Rc<dyn Fn(A)> = Rc::new(move |a: A| {
                    for p in &call {
                        p(a.clone());
                    }
                });
                let stored: Vec<Rc<dyn std::any::Any>> = parts.into_iter().map(|p| Rc::new(p) as Rc<dyn std::any::Any>).collect();
                MULTICAST.with(|m| m.borrow_mut().insert(rc_addr(&d), stored));
                Some(d)
            }
        }
    }

    use crate::btb2::assembly_c_sharp::ui_list_item::{UIListItem, UIListItemVirtual};
}

// ---------------------------------------------------------------- Debug

/// `Debug.LogError(msg)`.
pub fn log_error(msg: &str) { crate::error!("{msg}"); }

// ---------------------------------------------------------------- field initializers

/// Field initializer `new EZTransitionList(new EZTransition[n] { new EZTransition(name), ... })`
/// (same as BTB1's compat_p6::transition_list).
pub fn transition_list(names: &[&str]) -> Option<Gc<cs::ez_transition_list::EZTransitionList>> {
    let mut v: Vec<Option<Gc<cs::ez_transition::EZTransition>>> = names.iter().map(|n| Some(cs::ez_transition::EZTransition::new(n))).collect();
    Some(cs::ez_transition_list::EZTransitionList::new(&mut v))
}
