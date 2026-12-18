//! Unity / .NET bits the game's signatures need that engine/ does not provide (yet), and the field loaders
//! the generated `load_serialized` functions call. Written by hand in tools/skelgen/unity_compat_head.rs;
//! the generated stubs at the end of this file are appended by skelgen. Move things into engine/ when the
//! engine grows them (and change the skelgen type table to point there).

use crate::engine::assets::{self, LoadCtx, ObjRef, Prefab, Value};
use crate::engine::scene::{CompSlot, Component, GameObject, Remap, Transform};
use crate::engine::{Gc, Quat, Vec2, Vec3, Vec4};
use std::any::{Any, TypeId};
use std::cell::RefCell;
use std::collections::HashMap;
use std::future::Future;
use std::hash::Hash;
use std::pin::Pin;
use std::rc::Rc;

// ---------------------------------------------------------------- .NET

/// C# `object`: any reference (null = None). Boxed value types are `Rc<T>` too.
pub type Object = Option<Rc<dyn Any>>;

/// `System.Collections.Generic.Dictionary<K, V>` with .NET's iteration order: entries in insertion order,
/// a removed entry's slot is reused by the next insert (last removed first), as in the BCL's free list.
#[derive(Clone)]
pub struct Dictionary<K, V> {
    slots: Vec<Option<(K, V)>>,
    free: Vec<usize>,
    index: HashMap<K, usize>,
}

impl<K, V> Default for Dictionary<K, V> {
    fn default() -> Self { Dictionary { slots: Vec::new(), free: Vec::new(), index: HashMap::new() } }
}

impl<K: Hash + Eq + Clone, V> Dictionary<K, V> {
    pub fn new() -> Self { Self::default() }
    pub fn count(&self) -> i32 { self.index.len() as i32 }
    pub fn len(&self) -> usize { self.index.len() }
    pub fn is_empty(&self) -> bool { self.index.is_empty() }
    pub fn contains_key(&self, k: &K) -> bool { self.index.contains_key(k) }
    pub fn get(&self, k: &K) -> Option<&V> { self.index.get(k).and_then(|&i| self.slots[i].as_ref().map(|e| &e.1)) }
    pub fn get_mut(&mut self, k: &K) -> Option<&mut V> {
        let i = *self.index.get(k)?;
        self.slots[i].as_mut().map(|e| &mut e.1)
    }
    /// `d[k] = v`: replaces in place (keeps the position) or inserts.
    pub fn set(&mut self, k: K, v: V) {
        if let Some(&i) = self.index.get(&k) {
            self.slots[i].as_mut().unwrap().1 = v;
            return;
        }
        let i = match self.free.pop() {
            Some(i) => i,
            None => { self.slots.push(None); self.slots.len() - 1 }
        };
        self.index.insert(k.clone(), i);
        self.slots[i] = Some((k, v));
    }
    /// `d.Add(k, v)`: C# throws if the key exists.
    pub fn add(&mut self, k: K, v: V) {
        if self.index.contains_key(&k) { panic!("Dictionary.Add: duplicate key"); }
        self.set(k, v);
    }
    pub fn try_add(&mut self, k: K, v: V) -> bool {
        if self.index.contains_key(&k) { return false; }
        self.set(k, v);
        true
    }
    pub fn remove(&mut self, k: &K) -> bool {
        match self.index.remove(k) {
            Some(i) => { self.slots[i] = None; self.free.push(i); true }
            None => false,
        }
    }
    pub fn clear(&mut self) { self.slots.clear(); self.free.clear(); self.index.clear(); }
    pub fn iter(&self) -> impl Iterator<Item = (&K, &V)> { self.slots.iter().filter_map(|e| e.as_ref().map(|(k, v)| (k, v))) }
    pub fn iter_mut(&mut self) -> impl Iterator<Item = (&K, &mut V)> { self.slots.iter_mut().filter_map(|e| e.as_mut().map(|(k, v)| (&*k, v))) }
    pub fn keys(&self) -> Vec<K> { self.iter().map(|(k, _)| k.clone()).collect() }
    pub fn values(&self) -> Vec<V> where V: Clone { self.iter().map(|(_, v)| v.clone()).collect() }
}

impl<K: Hash + Eq + Clone, V> std::ops::Index<&K> for Dictionary<K, V> {
    type Output = V;
    fn index(&self, k: &K) -> &V { self.get(k).expect("KeyNotFoundException") }
}

/// `System.Collections.Generic.HashSet<T>` with .NET's iteration order (see Dictionary).
#[derive(Clone)]
pub struct HashSet<T> {
    d: Dictionary<T, ()>,
}
impl<T> Default for HashSet<T> {
    fn default() -> Self { HashSet { d: Dictionary::default() } }
}
impl<T: Hash + Eq + Clone> HashSet<T> {
    pub fn new() -> Self { Self::default() }
    pub fn count(&self) -> i32 { self.d.count() }
    pub fn len(&self) -> usize { self.d.len() }
    pub fn contains(&self, v: &T) -> bool { self.d.contains_key(v) }
    pub fn add(&mut self, v: T) -> bool { self.d.try_add(v, ()) }
    pub fn remove(&mut self, v: &T) -> bool { self.d.remove(v) }
    pub fn clear(&mut self) { self.d.clear() }
    pub fn iter(&self) -> impl Iterator<Item = &T> { self.d.iter().map(|(k, _)| k) }
    pub fn to_vec(&self) -> Vec<T> { self.d.keys() }
}

/// `System.Type` (FullSerializer / `GetType()` / `typeof`): Rust TypeId plus the C# name.
#[derive(Clone, Copy, Debug, PartialEq, Eq, Hash)]
pub struct Type {
    pub id: Option<TypeId>,
    pub name: &'static str,
}
impl Default for Type {
    fn default() -> Self { Type { id: None, name: "" } }
}
impl Type {
    pub fn of<T: 'static>(name: &'static str) -> Type { Type { id: Some(TypeId::of::<T>()), name } }
}

#[derive(Clone, Debug, Default)]
pub struct Exception {
    pub message: String,
}

/// `System.Random` (seeded .NET Random). PORT: the subtractive generator is not written yet.
#[derive(Clone, Debug, Default)]
pub struct SysRandom {
    pub seed: i32,
}

#[derive(Clone, Debug, Default)]
pub struct StringBuilder {
    pub s: String,
}

#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct DateTime {
    pub ticks: i64,
}
#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct TimeSpan {
    pub ticks: i64,
}
#[derive(Clone, Copy, Debug, Default, PartialEq, Eq, Hash)]
pub struct Guid(pub u128);
#[derive(Clone, Copy, Debug, Default)]
pub struct Stopwatch {
    pub start: f64,
}

// ---------------------------------------------------------------- coroutines

/// A stored C# `IEnumerator` (a coroutine not started yet, or a `Func<IEnumerator>` result).
#[derive(Clone, Default)]
pub struct IEnumerator(pub Option<Rc<RefCell<Option<Pin<Box<dyn Future<Output = ()>>>>>>>);
impl IEnumerator {
    pub fn new(f: impl Future<Output = ()> + 'static) -> Self { IEnumerator(Some(Rc::new(RefCell::new(Some(Box::pin(f)))))) }
    pub fn is_null(&self) -> bool { self.0.is_none() }
    /// Takes the future out (a C# IEnumerator can only be run once).
    pub fn take(&self) -> Option<Pin<Box<dyn Future<Output = ()>>>> { self.0.as_ref().and_then(|c| c.borrow_mut().take()) }
}

/// `StartCoroutine(IEnumerator)` for a stored enumerator.
pub fn start_ie(owner: &crate::engine::scene::Base, ie: IEnumerator) -> Option<crate::engine::coroutine::CoroutineId> {
    let f = ie.take()?;
    Some(crate::engine::coroutine::start_coroutine(owner, f))
}

/// Unity.Jobs.IJob: the game's job structs implement this; jobs run synchronously here.
pub trait IJob {
    fn execute(&mut self);
}
#[derive(Clone, Copy, Debug, Default)]
pub struct JobHandle {
    pub done: bool,
}

// ---------------------------------------------------------------- Unity value types the engine lacks

#[derive(Clone, Copy, Debug, Default, PartialEq, Eq, Hash)]
pub struct Color32 {
    pub r: u8,
    pub g: u8,
    pub b: u8,
    pub a: u8,
}
impl Color32 {
    pub const fn new(r: u8, g: u8, b: u8, a: u8) -> Self { Color32 { r, g, b, a } }
    pub fn to_color(self) -> Vec4 { Vec4::new(self.r as f32 / 255.0, self.g as f32 / 255.0, self.b as f32 / 255.0, self.a as f32 / 255.0) }
}

#[derive(Clone, Copy, Debug, Default, PartialEq, Eq, Hash)]
pub struct Vector3Int {
    pub x: i32,
    pub y: i32,
    pub z: i32,
}
impl Vector3Int {
    pub const fn new(x: i32, y: i32, z: i32) -> Self { Vector3Int { x, y, z } }
}

#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct Ray {
    pub origin: Vec3,
    pub direction: Vec3,
}
impl Ray {
    pub fn new(origin: Vec3, direction: Vec3) -> Self { Ray { origin, direction: direction.normalize_or_zero() } }
    pub fn get_point(&self, d: f32) -> Vec3 { self.origin + self.direction * d }
}

#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct Plane {
    pub normal: Vec3,
    pub distance: f32,
}

#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct Resolution {
    pub width: i32,
    pub height: i32,
    pub refresh_rate: i32,
}

/// SceneManagement.Scene (by name / build index).
#[derive(Clone, Debug, Default, PartialEq)]
pub struct Scene {
    pub name: String,
    pub build_index: i32,
    pub handle: u32,
}

/// UnityEngine.Random.State (xorshift128 words).
#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct RandomState {
    pub s: [u32; 4],
}

/// UnityEngine.Shader: just the name (host shaders are picked from it, see engine/assets.rs material()).
#[derive(Clone, Debug, Default)]
pub struct Shader {
    pub name: String,
}

/// UnityEngine.TextAsset.
#[derive(Clone, Debug, Default)]
pub struct TextAsset {
    pub name: String,
    pub bytes: Vec<u8>,
}
impl TextAsset {
    pub fn text(&self) -> String { String::from_utf8_lossy(&self.bytes).into_owned() }
}

// ---------------------------------------------------------------- prefab assets

/// A prefab referenced from a field is a live, inactive copy (Unity keeps prefab assets loaded as objects
/// too): `ld_go` / `ld_comp` return objects of this copy, and `instantiate` of one of them loads a fresh
/// copy from the pack. Nothing of the copy runs (its root is inactive). Cached per pack entry.
pub struct PrefabAsset {
    pub entry: u32,
    pub loaded: assets::Loaded,
}

thread_local! {
    static PREFABS: RefCell<HashMap<u32, Option<Rc<PrefabAsset>>>> = RefCell::new(HashMap::new());
    static ORIGIN: RefCell<HashMap<usize, ObjRef>> = RefCell::new(HashMap::new());
    static CACHE: RefCell<HashMap<(TypeId, u32, u32), Rc<dyn Any>>> = RefCell::new(HashMap::new());
}

pub fn prefab_asset(entry: u32) -> Option<Rc<PrefabAsset>> {
    if let Some(x) = PREFABS.with(|p| p.borrow().get(&entry).cloned()) {
        if x.is_none() { crate::warn!("unity_compat: prefab entry {entry} references itself while loading"); }
        return x;
    }
    PREFABS.with(|p| p.borrow_mut().insert(entry, None));
    let loaded = assets::load_file(entry, 0, |l| {
        for r in &l.roots { r.m().active_self = false; }
    })?;
    ORIGIN.with(|o| {
        let mut o = o.borrow_mut();
        for (i, g) in loaded.cx.gos.iter().enumerate() {
            if let Some(g) = g { o.insert(g.addr(), ObjRef { entry, obj: i as u32 }); }
        }
        for (i, c) in loaded.cx.comps.iter().enumerate() {
            if let Some(c) = c { o.insert(Rc::as_ptr(&c.any) as *const u8 as usize, ObjRef { entry, obj: i as u32 }); }
        }
    });
    let a = Rc::new(PrefabAsset { entry, loaded });
    PREFABS.with(|p| p.borrow_mut().insert(entry, Some(a.clone())));
    Some(a)
}

/// The prefab an object of a prefab asset copy came from, if it is one.
pub fn prefab_of(addr: usize) -> Option<ObjRef> { ORIGIN.with(|o| o.borrow().get(&addr).copied()) }

/// `Object.Instantiate(go)`: a prefab asset -> fresh copy from the pack. PORT: cloning a live scene object
/// (engine scene.rs clone_box path) is not in the engine yet.
pub fn instantiate(go: &Gc<GameObject>) -> Option<Gc<GameObject>> {
    match prefab_of(go.addr()) {
        Some(r) => assets::instantiate(Prefab(r)),
        None => { crate::warn!("unity_compat::instantiate: live object clone not supported yet ({})", go.name); None }
    }
}
pub fn instantiate_at(go: &Gc<GameObject>, pos: Vec3, rot: Quat, parent: Option<&Gc<Transform>>) -> Option<Gc<GameObject>> {
    match prefab_of(go.addr()) {
        Some(r) => assets::instantiate_at(Prefab(r), pos, rot, parent),
        None => { crate::warn!("unity_compat::instantiate_at: live object clone not supported yet ({})", go.name); None }
    }
}
/// `Instantiate<T>(component)`.
pub fn instantiate_comp<T: Component>(c: &Gc<T>) -> Option<Gc<T>> {
    match prefab_of(Rc::as_ptr(&c.0) as *const u8 as usize) {
        Some(r) => assets::instantiate_component::<T>(Prefab(r)),
        None => { crate::warn!("unity_compat::instantiate_comp: live component clone not supported yet"); None }
    }
}

/// Runs `f` with the LoadCtx that owns the referenced object: this file's, or a prefab asset copy's.
fn with_owner<R>(v: &Value, cx: &LoadCtx, f: impl FnOnce(&LoadCtx) -> Option<R>) -> Option<R> {
    let r = v.obj_ref()?;
    if r.entry == cx.file.entry { return f(cx); }
    if assets::entry_kind(r.entry) != assets::KIND_OBJECTS { return None; }
    let a = prefab_asset(r.entry)?;
    f(&a.loaded.cx)
}

// ---------------------------------------------------------------- field loaders

pub fn ld_vec<T>(v: &Value, mut f: impl FnMut(&Value) -> T) -> Vec<T> {
    // Unity writes arrays of primitives (int[], float[], ushort[], byte[]) as one hex string of the
    // little-endian bytes ("indices: 0000000003000000..."); other arrays are YAML lists.
    // (An all-digit hex string reaches here as a number that kept its text.)
    // An all-digit hex string with no leading zero ("1400000014000000", the BB gun's ammoCount) was packed as a
    // whole number: its decimal text is the original hex text.
    let hex: Option<Rc<str>> = match v { Value::Str(s) => Some(s.clone()), Value::Num(_, t) => Some(t.clone()), Value::Int(i) if *i > 0 => Some(Rc::from(i.to_string())), _ => None };
    if let Some(s) = hex {
        let size = core::mem::size_of::<T>();
        let ty = core::any::type_name::<T>();
        if size > 0 && size <= 8 && !s.is_empty() && s.len() % (2 * size) == 0 && s.bytes().all(|b| b.is_ascii_hexdigit()) {
            let bytes: Vec<u8> = (0..s.len() / 2).map(|i| u8::from_str_radix(&s[2 * i..2 * i + 2], 16).unwrap_or(0)).collect();
            return bytes
                .chunks(size)
                .map(|c| {
                    let mut raw = [0u8; 8];
                    raw[..size].copy_from_slice(c);
                    let bits = u64::from_le_bytes(raw);
                    let e = match ty {
                        "f32" => Value::F32(f32::from_bits(bits as u32)),
                        "f64" => Value::Num(f64::from_bits(bits), Rc::from("")),
                        "i8" => Value::Int(bits as u8 as i8 as i64),
                        "i16" => Value::Int(bits as u16 as i16 as i64),
                        "i32" => Value::Int(bits as u32 as i32 as i64),
                        _ => Value::Int(bits as i64),
                    };
                    f(&e)
                })
                .collect();
        }
    }
    v.seq().iter().map(|e| f(e)).collect()
}
pub fn ld_char(v: &Value) -> char { char::from_u32(v.i64() as u32).unwrap_or('\0') }

pub fn ld_go(v: &Value, cx: &LoadCtx) -> Option<Gc<GameObject>> { with_owner(v, cx, |c| c.game_object(v)) }
pub fn ld_transform(v: &Value, cx: &LoadCtx) -> Option<Gc<Transform>> { ld_go(v, cx).map(|g| g.transform.clone()) }
pub fn ld_slot(v: &Value, cx: &LoadCtx) -> Option<CompSlot> { with_owner(v, cx, |c| c.slot(v)) }
pub fn ld_comp<T: Component>(v: &Value, cx: &LoadCtx) -> Option<Gc<T>> { with_owner(v, cx, |c| c.component::<T>(v)) }

pub fn ld_mesh(v: &Value, cx: &LoadCtx) -> Option<Gc<crate::engine::render::Mesh>> { cx.mesh(v).map(|m| m.mesh.clone()) }
pub fn ld_material(v: &Value, cx: &LoadCtx) -> Option<Gc<crate::engine::render::Material>> { cx.material(v) }
pub fn ld_texture(v: &Value, cx: &LoadCtx) -> Option<Gc<crate::engine::render::Texture>> { cx.texture(v).map(|t| t.tex.clone()) }

fn cached<T: 'static>(r: ObjRef, make: impl FnOnce() -> Option<Gc<T>>) -> Option<Gc<T>> {
    let key = (TypeId::of::<T>(), r.entry, r.obj);
    if let Some(a) = CACHE.with(|c| c.borrow().get(&key).cloned()) { return Gc::<T>::from_any(&a); }
    let g = make()?;
    CACHE.with(|c| c.borrow_mut().insert(key, g.clone().into_any()));
    Some(g)
}

pub fn ld_sprite(v: &Value, _cx: &LoadCtx) -> Option<Gc<crate::engine::ui::Sprite>> {
    let r = v.obj_ref()?;
    cached(r, || {
        let s = assets::sprite(r)?;
        let tex = s.texture.as_ref().map(|t| t.tex.clone());
        Some(Gc::new(crate::engine::ui::Sprite {
            name: s.name.clone(),
            texture: tex,
            rect: crate::engine::ui::Rect { x: s.rect.x, y: s.rect.y, width: s.rect.z, height: s.rect.w },
            border: s.border,
            pixels_per_unit: s.pixels_per_unit,
            pivot: s.pivot,
        }))
    })
}

pub fn ld_audio_clip(v: &Value, _cx: &LoadCtx) -> Option<Gc<crate::engine::audio::AudioClip>> {
    let r = v.obj_ref()?;
    cached(ObjRef { entry: r.entry, obj: 0 }, || {
        let c = assets::audio_clip(r.entry)?;
        let data = c.data();
        let res = match c.format.as_str() {
            "ogg" => crate::engine::audio::AudioClip::from_ogg(&c.name, data.to_vec()),
            "wav" => crate::engine::audio::AudioClip::from_wav(&c.name, &data),
            "mp3" => crate::engine::audio::AudioClip::from_mp3(&c.name, data.to_vec()),
            f => Err(format!("unsupported clip format {f}")),
        };
        match res {
            Ok(g) => Some(g),
            Err(e) => { crate::warn!("unity_compat: clip {}: {e}", c.name); None }
        }
    })
}

/// TMP_FontAsset: by asset name from the engine's font table (engine/ui/font.rs).
pub fn ld_font(v: &Value, _cx: &LoadCtx) -> Option<Gc<crate::engine::ui::font::FontAsset>> {
    let r = v.obj_ref()?;
    let (f, i) = assets::object(r)?;
    let name = f.objs[i as usize].value.get("m_Name").str();
    crate::engine::ui::font::get(&name)
}

pub fn ld_physic_material(v: &Value, _cx: &LoadCtx) -> Option<Gc<crate::engine::physics::PhysicMaterial>> {
    let r = v.obj_ref()?;
    cached(r, || {
        let (f, i) = assets::object(r)?;
        let m = &f.objs[i as usize].value;
        use crate::engine::physics::{PhysicMaterial, PhysicMaterialCombine};
        Some(Gc::new(PhysicMaterial {
            name: m.get("m_Name").str(),
            dynamic_friction: m.get("dynamicFriction").f32(),
            static_friction: m.get("staticFriction").f32(),
            bounciness: m.get("bounciness").f32(),
            friction_combine: PhysicMaterialCombine::from_i32(m.get("frictionCombine").i32()),
            bounce_combine: PhysicMaterialCombine::from_i32(m.get("bounceCombine").i32()),
        }))
    })
}

pub fn ld_shader(v: &Value, _cx: &LoadCtx) -> Option<Gc<Shader>> {
    let r = v.obj_ref()?;
    cached(r, || Some(Gc::new(Shader { name: assets::shader_name(r.entry)? })))
}

pub fn ld_text_asset(v: &Value, _cx: &LoadCtx) -> Option<Gc<TextAsset>> {
    let r = v.obj_ref()?;
    cached(r, || {
        let bytes = assets::raw_bytes(r.entry)?;
        let name = assets::pack().and_then(|p| p.entries.get(r.entry as usize).map(|e| e.name.clone())).unwrap_or_default();
        Some(Gc::new(TextAsset { name, bytes }))
    })
}

/// A ScriptableObject asset (shared: one instance per asset, like Unity).
pub fn ld_scriptable<T: 'static>(v: &Value, _cx: &LoadCtx, build: fn(&Value, &LoadCtx) -> T) -> Option<Gc<T>> {
    let r = v.obj_ref()?;
    cached(r, || {
        let (file, i) = assets::object(r)?;
        let n = file.objs.len();
        let cx2 = LoadCtx { file: file.clone(), gos: vec![None; n], comps: vec![None; n], owner: vec![None; n] };
        Some(Gc::new(build(&file.objs[i as usize].value, &cx2)))
    })
}

pub fn ld_color32(v: &Value) -> Color32 {
    if v.has("rgba") {
        let b = v.get("rgba").i64() as u32;
        return Color32::new(b as u8, (b >> 8) as u8, (b >> 16) as u8, (b >> 24) as u8);
    }
    let c = v.color();
    Color32::new((c.x * 255.0) as u8, (c.y * 255.0) as u8, (c.z * 255.0) as u8, (c.w * 255.0) as u8)
}
pub fn ld_v2i(v: &Value) -> crate::unity::Vector2Int { crate::unity::Vector2Int::new(v.get("x").i32(), v.get("y").i32()) }
pub fn ld_v3i(v: &Value) -> Vector3Int { Vector3Int::new(v.get("x").i32(), v.get("y").i32(), v.get("z").i32()) }
pub fn ld_rect_int(v: &Value) -> crate::unity::RectInt {
    crate::unity::RectInt::new(v.get("x").i32(), v.get("y").i32(), v.get("width").i32(), v.get("height").i32())
}
pub fn ld_rect(v: &Value) -> crate::engine::ui::Rect {
    crate::engine::ui::Rect { x: v.get("x").f32(), y: v.get("y").f32(), width: v.get("width").f32(), height: v.get("height").f32() }
}
pub fn ld_bounds(v: &Value) -> crate::engine::physics::Bounds {
    let c = v.get("m_Center").vec3();
    let e = v.get("m_Extent").vec3();
    crate::engine::physics::Bounds { min: c - e, max: c + e }
}
pub fn ld_layer_mask(v: &Value) -> i32 { v.bits() as i32 }
pub fn ld_f2(v: &Value) -> [f32; 2] { [v.get("x").f32(), v.get("y").f32()] }
pub fn ld_f3(v: &Value) -> [f32; 3] { [v.get("x").f32(), v.get("y").f32(), v.get("z").f32()] }
pub fn ld_f4(v: &Value) -> [f32; 4] { [v.get("x").f32(), v.get("y").f32(), v.get("z").f32(), v.get("w").f32()] }
pub fn ld_i2(v: &Value) -> [i32; 2] { [v.get("x").i32(), v.get("y").i32()] }
pub fn ld_i3(v: &Value) -> [i32; 3] { [v.get("x").i32(), v.get("y").i32(), v.get("z").i32()] }
pub fn ld_i4(v: &Value) -> [i32; 4] { [v.get("x").i32(), v.get("y").i32(), v.get("z").i32(), v.get("w").i32()] }
pub fn ld_keyframe(v: &Value) -> crate::engine::curves::Keyframe {
    crate::engine::curves::Keyframe {
        time: v.get("time").f32(),
        value: v.get("value").f32(),
        in_tangent: v.get("inSlope").f32(),
        out_tangent: v.get("outSlope").f32(),
        weighted_mode: v.get("weightedMode").i32() as u8,
        in_weight: if v.has("inWeight") { v.get("inWeight").f32() } else { 1.0 / 3.0 },
        out_weight: if v.has("outWeight") { v.get("outWeight").f32() } else { 1.0 / 3.0 },
    }
}
/// AnimationCurve (same reading as engine/curves.rs from_yaml, over the pack's field tree).
pub fn ld_curve(v: &Value) -> crate::engine::curves::AnimationCurve {
    crate::engine::curves::AnimationCurve::new(v.get("m_Curve").seq().iter().map(ld_keyframe).collect())
}
pub fn ld_gradient(v: &Value) -> crate::engine::curves::Gradient {
    use crate::engine::curves::{Gradient, GradientMode};
    let nc = v.get("m_NumColorKeys").i32().clamp(0, 8) as usize;
    let na = v.get("m_NumAlphaKeys").i32().clamp(0, 8) as usize;
    let mut ck = Vec::with_capacity(nc);
    let mut ak = Vec::with_capacity(na);
    for i in 0..nc {
        let c = v.get(&format!("key{i}")).color();
        ck.push((v.get(&format!("ctime{i}")).f32() / 65535.0, [c.x, c.y, c.z]));
    }
    for i in 0..na {
        let c = v.get(&format!("key{i}")).color();
        ak.push((v.get(&format!("atime{i}")).f32() / 65535.0, c.w));
    }
    ck.sort_by(|a, b| a.0.partial_cmp(&b.0).unwrap_or(core::cmp::Ordering::Equal));
    ak.sort_by(|a, b| a.0.partial_cmp(&b.0).unwrap_or(core::cmp::Ordering::Equal));
    let mut g = Gradient::new(ck, ak);
    if v.get("m_Mode").i32() == 1 { g.mode = GradientMode::Fixed; }
    g
}
pub fn ld_rect_offset(v: &Value) -> crate::engine::ui::layout::RectOffset {
    crate::engine::ui::layout::RectOffset::new(v.get("m_Left").f32(), v.get("m_Right").f32(), v.get("m_Top").f32(), v.get("m_Bottom").f32())
}
pub fn ld_joint_drive(v: &Value) -> crate::engine::physics::JointDrive {
    crate::engine::physics::JointDrive {
        position_spring: v.get("positionSpring").f32(),
        position_damper: v.get("positionDamper").f32(),
        maximum_force: v.get("maximumForce").f32(),
    }
}
/// UnityEvent: runtime listeners only. PORT: persistent (inspector) calls in `m_PersistentCalls` are not
/// wired; the scripts that rely on them add listeners in code or need an engine hook.
pub fn ld_unity_event(_v: &Value) -> crate::engine::ui::UnityEvent<()> { Default::default() }

// ---------------------------------------------------------------- Instantiate helpers

/// Deep copy of a [Serializable] class field (Unity copies those by value on Instantiate).
pub fn deep_gc<T: Clone>(g: &Option<Gc<T>>) -> Option<Gc<T>> { g.as_ref().map(|g| Gc::new((**g).clone())) }

pub fn remap_go(x: &mut Option<Gc<GameObject>>, map: &Remap) { if let Some(g) = x { *g = map.go(g); } }
pub fn remap_transform(x: &mut Option<Gc<Transform>>, map: &Remap) { if let Some(t) = x { *t = map.transform(t); } }
pub fn remap_comp<T: Component>(x: &mut Option<Gc<T>>, map: &Remap) { if let Some(c) = x { *c = map.comp(c); } }
pub fn remap_slot(x: &mut Option<CompSlot>, map: &Remap) {
    if let Some(s) = x {
        if let Some((_, n)) = map.comps.iter().find(|(a, _)| *a == s.c.addr()) { *s = n.clone(); }
    }
}
pub fn remap_dyn<D: ?Sized>(x: &mut Option<Gc<D>>, map: &Remap, conv: fn(&CompSlot) -> Option<Gc<D>>) {
    if let Some(g) = x {
        if let Some((_, n)) = map.comps.iter().find(|(a, _)| *a == g.addr()) {
            if let Some(c) = conv(n) { *g = c; }
        }
    }
}

// ================================================================ generated stubs
// External C# types the game names but neither the engine nor the head above provides. Enums carry
// their real values (from the game's Managed/*.dll); everything else is an opaque placeholder.

/// C# `LitJson.JsonData` (engine/json.rs).
pub use crate::engine::json::JsonData;

/// C# `System.Collections.Hashtable` (Class, 54 uses in signatures: iTween args, MiniJSON objects, bundle
/// maps): object keys -> object values. Keys compare like .NET's Equals for the boxed types the game uses
/// (string, int, long, float, double, bool, char) and by reference otherwise.
/// PORT: iteration (`keys()`, `iter()`) is in insertion order; .NET's Hashtable enumerates in bucket order.
#[derive(Clone, Default)]
pub struct Hashtable {
    pub _opaque: (),
    pub entries: Vec<(Rc<dyn Any>, Object)>,
}

impl std::fmt::Debug for Hashtable {
    fn fmt(&self, f: &mut std::fmt::Formatter<'_>) -> std::fmt::Result { write!(f, "Hashtable({} entries)", self.entries.len()) }
}
impl PartialEq for Hashtable {
    /// Reference types compare by identity in C#; two distinct tables are never equal.
    fn eq(&self, other: &Self) -> bool { std::ptr::eq(self, other) }
}

/// A Hashtable as C# `object`: the table itself (`Gc::into_any`), so every holder shares one table.
pub fn box_hashtable(h: Option<crate::engine::Gc<Hashtable>>) -> Object { h.map(|h| h.into_any()) }

/// `o as Hashtable` (also accepts a table boxed as `Rc<Gc<Hashtable>>`).
pub fn as_hashtable(o: &Object) -> Option<crate::engine::Gc<Hashtable>> {
    let a = o.as_ref()?;
    crate::engine::Gc::<Hashtable>::from_any(a).or_else(|| a.downcast_ref::<crate::engine::Gc<Hashtable>>().cloned())
}

/// .NET `object.Equals` for boxed keys.
pub fn object_key_eq(a: &Rc<dyn Any>, b: &Rc<dyn Any>) -> bool {
    if Rc::ptr_eq(a, b) { return true; }
    macro_rules! by_value { ($($t:ty),*) => { $( if let (Some(x), Some(y)) = (a.downcast_ref::<$t>(), b.downcast_ref::<$t>()) { return x == y; } )* }; }
    by_value!(String, &'static str, i32, i64, u32, u64, f32, f64, bool, char);
    if let (Some(x), Some(y)) = (a.downcast_ref::<String>(), b.downcast_ref::<&'static str>()) { return x == y; }
    if let (Some(x), Some(y)) = (a.downcast_ref::<&'static str>(), b.downcast_ref::<String>()) { return x == y; }
    false
}

impl Hashtable {
    pub fn new() -> Self { Self::default() }
    /// `ht.Count`.
    pub fn count(&self) -> i32 { self.entries.len() as i32 }
    fn find(&self, k: &Rc<dyn Any>) -> Option<usize> { self.entries.iter().position(|(x, _)| object_key_eq(x, k)) }
    /// `ht[key]` (null when missing).
    pub fn get_obj(&self, k: &Rc<dyn Any>) -> Object { self.find(k).and_then(|i| self.entries[i].1.clone()) }
    /// `ht["key"]` with a string key.
    pub fn get(&self, k: &str) -> Object {
        let key: Rc<dyn Any> = Rc::new(k.to_string());
        self.get_obj(&key)
    }
    /// `ht[key] = value` (replaces or adds).
    pub fn set_obj(&mut self, k: Rc<dyn Any>, v: Object) {
        match self.find(&k) { Some(i) => self.entries[i].1 = v, None => self.entries.push((k, v)) }
    }
    /// `ht["key"] = value`.
    pub fn set(&mut self, k: &str, v: Object) { self.set_obj(Rc::new(k.to_string()), v) }
    /// `ht.Add(key, value)` (throws ArgumentException on a duplicate key).
    pub fn add_obj(&mut self, k: Rc<dyn Any>, v: Object) {
        if self.find(&k).is_some() { panic!("ArgumentException: Item has already been added. Key in dictionary"); }
        self.entries.push((k, v));
    }
    pub fn add(&mut self, k: &str, v: Object) { self.add_obj(Rc::new(k.to_string()), v) }
    /// `ht.ContainsKey(key)` / `ht.Contains(key)`.
    pub fn contains_key_obj(&self, k: &Rc<dyn Any>) -> bool { self.find(k).is_some() }
    pub fn contains_key(&self, k: &str) -> bool { self.contains_key_obj(&(Rc::new(k.to_string()) as Rc<dyn Any>)) }
    /// `ht.Remove(key)`.
    pub fn remove_obj(&mut self, k: &Rc<dyn Any>) { if let Some(i) = self.find(k) { self.entries.remove(i); } }
    pub fn remove(&mut self, k: &str) { self.remove_obj(&(Rc::new(k.to_string()) as Rc<dyn Any>)) }
    /// `ht.Clear()`.
    pub fn clear(&mut self) { self.entries.clear() }
    /// `ht.Keys` (see the PORT note on order).
    pub fn keys(&self) -> Vec<Rc<dyn Any>> { self.entries.iter().map(|e| e.0.clone()).collect() }
    /// `ht.Values`.
    pub fn values(&self) -> Vec<Object> { self.entries.iter().map(|e| e.1.clone()).collect() }
    /// `foreach (DictionaryEntry e in ht)`.
    pub fn iter(&self) -> impl Iterator<Item = &(Rc<dyn Any>, Object)> { self.entries.iter() }
}

/// C# `System.Collections.IDictionary` (Interface, 2 uses in signatures).
#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct IDictionary {
    pub _opaque: (),
}

/// C# `System.IO.StringReader` (Class, 1 uses in signatures).
#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct StringReader {
    pub _opaque: (),
}

/// C# `System.Threading.Mutex` (Class, 2 uses in signatures).
#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct Mutex {
    pub _opaque: (),
}

/// C# `UnityEngine.AndroidJavaClass` (Class, 7 uses in signatures).
#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct AndroidJavaClass {
    pub _opaque: (),
}

/// C# `UnityEngine.AndroidJavaObject` (Class, 23 uses in signatures).
#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct AndroidJavaObject {
    pub _opaque: (),
}

/// C# `UnityEngine.AssetBundleRequest` (Class, 2 uses in signatures).
#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct AssetBundleRequest {
    pub _opaque: (),
}

/// C# `UnityEngine.BoneWeight` (Struct, 1 uses in signatures).
#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct BoneWeight {
    pub _opaque: (),
}

/// C# `UnityEngine.BoxCollider2D` (Class, 1 uses in signatures).
#[derive(Clone, Default)]
pub struct BoxCollider2D {
    pub base: crate::engine::scene::Base,
}
impl crate::engine::scene::Component for BoxCollider2D {
    crate::component_base!(BoxCollider2D, 0);
}

/// C# `UnityEngine.Collider2D` (Class, 1 uses in signatures).
#[derive(Clone, Default)]
pub struct Collider2D {
    pub base: crate::engine::scene::Base,
}
impl crate::engine::scene::Component for Collider2D {
    crate::component_base!(Collider2D, 0);
}

/// C# `UnityEngine.DeviceOrientation` (Enum, 2 uses in signatures).
#[repr(i32)]
#[derive(Clone, Copy, Debug, Default, PartialEq, Eq, Hash)]
pub enum DeviceOrientation {
    #[default]
    Unknown = 0,
    Portrait = 1,
    PortraitUpsideDown = 2,
    LandscapeLeft = 3,
    LandscapeRight = 4,
    FaceUp = 5,
    FaceDown = 6,
}
impl DeviceOrientation {
    pub fn from_i32(v: i32) -> Self {
        match v as i64 {
            0 => Self::Unknown,
            1 => Self::Portrait,
            2 => Self::PortraitUpsideDown,
            3 => Self::LandscapeLeft,
            4 => Self::LandscapeRight,
            5 => Self::FaceUp,
            6 => Self::FaceDown,
            _ => Self::default(),
        }
    }
}

/// C# `UnityEngine.EdgeCollider2D` (Class, 3 uses in signatures).
#[derive(Clone, Default)]
pub struct EdgeCollider2D {
    pub base: crate::engine::scene::Base,
}
impl crate::engine::scene::Component for EdgeCollider2D {
    crate::component_base!(EdgeCollider2D, 0);
}

/// C# `UnityEngine.FilterMode` (Enum, 6 uses in signatures).
#[repr(i32)]
#[derive(Clone, Copy, Debug, Default, PartialEq, Eq, Hash)]
pub enum FilterMode {
    #[default]
    Point = 0,
    Bilinear = 1,
    Trilinear = 2,
}
impl FilterMode {
    pub fn from_i32(v: i32) -> Self {
        match v as i64 {
            0 => Self::Point,
            1 => Self::Bilinear,
            2 => Self::Trilinear,
            _ => Self::default(),
        }
    }
}

/// C# `UnityEngine.GUIText` (Class, 2 uses in signatures).
#[derive(Clone, Default)]
pub struct GUIText {
    pub base: crate::engine::scene::Base,
}
impl crate::engine::scene::Component for GUIText {
    crate::component_base!(GUIText, 0);
}

/// C# `UnityEngine.Object` (Class, 12 uses in signatures).
#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct UnityEngine_Object {
    pub _opaque: (),
}

/// C# `UnityEngine.ParticleEmitter` (Class, 6 uses in signatures): the engine's Unity 4 legacy emitter
/// (EllipsoidParticleEmitter, engine/legacy_particles.rs; 672 in BTB2's data), loaded from the scenes and
/// prefabs, so `GetComponent<ParticleEmitter>()` / `ld_comp::<uc::ParticleEmitter>` find the real component.
pub use crate::engine::legacy_particles::ParticleEmitter;
/// C# `UnityEngine.ParticleAnimator` / `ParticleRenderer` / `Particle` / `ParticleRenderMode` (Unity 4 legacy).
pub use crate::engine::legacy_particles::{LegacyParticle as Particle, ParticleAnimator, ParticleRenderMode, ParticleRenderer};

/// C# `UnityEngine.GUIStyle`.
#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct GUIStyle {
    pub _opaque: (),
}

/// C# `UnityEngine.TextMesh`.
#[derive(Clone, Default)]
pub struct TextMesh {
    pub base: crate::engine::scene::Base,
}
impl crate::engine::scene::Component for TextMesh {
    crate::component_base!(TextMesh, 0);
}

/// C# `UnityEngine.PhysicsMaterial2D` (Class, 1 uses in signatures).
#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct PhysicsMaterial2D {
    pub _opaque: (),
}

/// C# `UnityEngine.PolygonCollider2D` (Class, 1 uses in signatures).
#[derive(Clone, Default)]
pub struct PolygonCollider2D {
    pub base: crate::engine::scene::Base,
}
impl crate::engine::scene::Component for PolygonCollider2D {
    crate::component_base!(PolygonCollider2D, 0);
}

/// C# `UnityEngine.Space` (Enum, 6 uses in signatures).
#[repr(i32)]
#[derive(Clone, Copy, Debug, Default, PartialEq, Eq, Hash)]
pub enum Space {
    #[default]
    World = 0,
    Self_ = 1,
}
impl Space {
    pub fn from_i32(v: i32) -> Self {
        match v as i64 {
            0 => Self::World,
            1 => Self::Self_,
            _ => Self::default(),
        }
    }
}

/// C# `UnityEngine.TextAnchor` (Enum, 8 uses in signatures).
#[repr(i32)]
#[derive(Clone, Copy, Debug, Default, PartialEq, Eq, Hash)]
pub enum TextAnchor {
    #[default]
    UpperLeft = 0,
    UpperCenter = 1,
    UpperRight = 2,
    MiddleLeft = 3,
    MiddleCenter = 4,
    MiddleRight = 5,
    LowerLeft = 6,
    LowerCenter = 7,
    LowerRight = 8,
}
impl TextAnchor {
    pub fn from_i32(v: i32) -> Self {
        match v as i64 {
            0 => Self::UpperLeft,
            1 => Self::UpperCenter,
            2 => Self::UpperRight,
            3 => Self::MiddleLeft,
            4 => Self::MiddleCenter,
            5 => Self::MiddleRight,
            6 => Self::LowerLeft,
            7 => Self::LowerCenter,
            8 => Self::LowerRight,
            _ => Self::default(),
        }
    }
}

/// C# `UnityEngine.TextureWrapMode` (Enum, 3 uses in signatures).
#[repr(i32)]
#[derive(Clone, Copy, Debug, Default, PartialEq, Eq, Hash)]
pub enum TextureWrapMode {
    #[default]
    Repeat = 0,
    Clamp = 1,
}
impl TextureWrapMode {
    pub fn from_i32(v: i32) -> Self {
        match v as i64 {
            0 => Self::Repeat,
            1 => Self::Clamp,
            _ => Self::default(),
        }
    }
}

/// C# `UnityEngine.Touch` / `TouchPhase` (engine/input.rs: Input.touches; `TouchPhase::from_i32` there).
pub use crate::engine::input::{Touch, TouchPhase};

/// C# `UnityEngine.TouchScreenKeyboard` (engine/touch_keyboard.rs, on the host's software keyboard).
pub use crate::engine::touch_keyboard::TouchScreenKeyboard;

/// C# `UnityEngine.TouchScreenKeyboardType` (Enum, 3 uses in signatures).
#[repr(i32)]
#[derive(Clone, Copy, Debug, Default, PartialEq, Eq, Hash)]
pub enum TouchScreenKeyboardType {
    #[default]
    Default = 0,
    ASCIICapable = 1,
    NumbersAndPunctuation = 2,
    URL = 3,
    NumberPad = 4,
    PhonePad = 5,
    NamePhonePad = 6,
    EmailAddress = 7,
}
impl TouchScreenKeyboardType {
    pub fn from_i32(v: i32) -> Self {
        match v as i64 {
            0 => Self::Default,
            1 => Self::ASCIICapable,
            2 => Self::NumbersAndPunctuation,
            3 => Self::URL,
            4 => Self::NumberPad,
            5 => Self::PhonePad,
            6 => Self::NamePhonePad,
            7 => Self::EmailAddress,
            _ => Self::default(),
        }
    }
}

/// C# `UnityEngine.TrailRenderer` (engine/lines.rs, loaded from class 96).
pub use crate::engine::lines::TrailRenderer;
/// C# `UnityEngine.LineRenderer` (engine/lines.rs, loaded from class 120).
pub use crate::engine::lines::LineRenderer;

/// C# `UnityEngine.TransparencySortMode` (Enum, 2 uses in signatures).
#[repr(i32)]
#[derive(Clone, Copy, Debug, Default, PartialEq, Eq, Hash)]
pub enum TransparencySortMode {
    #[default]
    Default = 0,
    Perspective = 1,
    Orthographic = 2,
}
impl TransparencySortMode {
    pub fn from_i32(v: i32) -> Self {
        match v as i64 {
            0 => Self::Default,
            1 => Self::Perspective,
            2 => Self::Orthographic,
            _ => Self::default(),
        }
    }
}

