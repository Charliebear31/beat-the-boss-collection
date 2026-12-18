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
pub const TICKS_PER_SECOND: i64 = 10_000_000;
pub const TICKS_PER_DAY: i64 = TICKS_PER_SECOND * 86_400;
/// Ticks from 0001-01-01 to 1970-01-01.
const UNIX_EPOCH_TICKS: i64 = 621_355_968_000_000_000;
impl DateTime {
    /// `DateTime.UtcNow` (same clock as BTB2's compat, BTB_CLOCK_OFFSET_SECS moves it on PC).
    pub fn utc_now() -> DateTime {
        let d = std::time::SystemTime::now().duration_since(std::time::UNIX_EPOCH).unwrap_or_default();
        #[cfg(not(target_arch = "wasm32"))]
        let d = d + std::time::Duration::from_secs(std::env::var("BTB_CLOCK_OFFSET_SECS").ok().and_then(|s| s.parse().ok()).unwrap_or(0));
        DateTime { ticks: UNIX_EPOCH_TICKS + d.as_secs() as i64 * TICKS_PER_SECOND + (d.subsec_nanos() / 100) as i64 }
    }
    /// `DateTime.Now`: local time (UTC + the host's offset).
    pub fn now() -> DateTime { DateTime { ticks: Self::utc_now().ticks + crate::engine::time::utc_offset_ticks() } }
    /// `DateTime.MinValue`.
    pub fn min_value() -> DateTime { DateTime { ticks: 0 } }
}
impl TimeSpan {
    /// `TimeSpan.Zero`.
    pub fn zero() -> TimeSpan { TimeSpan { ticks: 0 } }
    pub fn from_seconds(s: f64) -> TimeSpan { TimeSpan { ticks: (s * TICKS_PER_SECOND as f64) as i64 } }
    pub fn from_minutes(m: f64) -> TimeSpan { Self::from_seconds(m * 60.0) }
    pub fn from_hours(h: f64) -> TimeSpan { Self::from_seconds(h * 3600.0) }
    pub fn from_days(d: f64) -> TimeSpan { Self::from_seconds(d * 86_400.0) }
    pub fn total_seconds(&self) -> f64 { self.ticks as f64 / TICKS_PER_SECOND as f64 }
    pub fn total_minutes(&self) -> f64 { self.total_seconds() / 60.0 }
    pub fn total_hours(&self) -> f64 { self.total_seconds() / 3600.0 }
    pub fn total_days(&self) -> f64 { self.ticks as f64 / TICKS_PER_DAY as f64 }
}
impl std::ops::Sub for DateTime { type Output = TimeSpan; fn sub(self, b: DateTime) -> TimeSpan { TimeSpan { ticks: self.ticks - b.ticks } } }
impl std::ops::Add<TimeSpan> for DateTime { type Output = DateTime; fn add(self, b: TimeSpan) -> DateTime { DateTime { ticks: self.ticks + b.ticks } } }
impl std::ops::Sub<TimeSpan> for DateTime { type Output = DateTime; fn sub(self, b: TimeSpan) -> DateTime { DateTime { ticks: self.ticks - b.ticks } } }
impl std::ops::AddAssign<TimeSpan> for DateTime { fn add_assign(&mut self, b: TimeSpan) { self.ticks += b.ticks; } }
impl std::ops::Add for TimeSpan { type Output = TimeSpan; fn add(self, b: TimeSpan) -> TimeSpan { TimeSpan { ticks: self.ticks + b.ticks } } }
impl std::ops::Sub for TimeSpan { type Output = TimeSpan; fn sub(self, b: TimeSpan) -> TimeSpan { TimeSpan { ticks: self.ticks - b.ticks } } }
impl PartialOrd for DateTime { fn partial_cmp(&self, b: &Self) -> Option<std::cmp::Ordering> { self.ticks.partial_cmp(&b.ticks) } }
impl PartialOrd for TimeSpan { fn partial_cmp(&self, b: &Self) -> Option<std::cmp::Ordering> { self.ticks.partial_cmp(&b.ticks) } }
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

// PORT: the same types as BTB2's (not copies), so BTB3 files reused from BTB2 can call btb2::compat_* helpers.
pub use crate::btb2::unity_compat::{BoxCollider2D, Color32};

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

pub fn ld_vec<T>(v: &Value, mut f: impl FnMut(&Value) -> T) -> Vec<T> { v.seq().iter().map(|e| f(e)).collect() }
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

/// C# `BestHTTP.HTTPMethods` (Enum, 10 uses in signatures).
#[repr(u8)]
#[derive(Clone, Copy, Debug, Default, PartialEq, Eq, Hash)]
pub enum HTTPMethods {
    #[default]
    Get = 0,
    Head = 1,
    Post = 2,
    Put = 3,
    Delete = 4,
    Patch = 5,
    Merge = 6,
}
impl HTTPMethods {
    pub fn from_i32(v: i32) -> Self {
        match v as i64 {
            0 => Self::Get,
            1 => Self::Head,
            2 => Self::Post,
            3 => Self::Put,
            4 => Self::Delete,
            5 => Self::Patch,
            6 => Self::Merge,
            _ => Self::default(),
        }
    }
}

/// C# `BestHTTP.HTTPRequest` (Class, 1 uses in signatures).
#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct HTTPRequest {
    pub _opaque: (),
}

/// C# `BestHTTP.HTTPResponse` (Class, 1 uses in signatures).
#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct HTTPResponse {
    pub _opaque: (),
}

/// C# `System.Array` (Class, 1 uses in signatures).
#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct Array {
    pub _opaque: (),
}

/// C# `System.Collections.Generic.IEqualityComparer<T>` (Interface, 3 uses in signatures).
pub struct IEqualityComparer<T>(pub core::marker::PhantomData<(T,)>);
impl<T> Default for IEqualityComparer<T> { fn default() -> Self { Self(core::marker::PhantomData) } }
impl<T> Clone for IEqualityComparer<T> { fn clone(&self) -> Self { Self(core::marker::PhantomData) } }

/// C# `System.Collections.Hashtable` (Class, 51 uses in signatures).
#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct Hashtable {
    pub _opaque: (),
}

/// C# `System.Collections.IDictionary` (Interface, 2 uses in signatures).
#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct IDictionary {
    pub _opaque: (),
}

/// C# `System.ComponentModel.PropertyChangedEventArgs` (Class, 1 uses in signatures).
#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct PropertyChangedEventArgs {
    pub _opaque: (),
}

/// C# `System.IO.BinaryReader` (Class, 38 uses in signatures).
#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct BinaryReader {
    pub _opaque: (),
}

/// C# `System.IO.StringReader` (Class, 2 uses in signatures).
#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct StringReader {
    pub _opaque: (),
}

/// C# `System.Runtime.Serialization.SerializationInfo`: the named values an ISerializable writes
/// (SaveFile writes an int and two strings).
/// PORT: BinaryFormatter's stream is replaced by `to_bytes`/`from_bytes` (little-endian: entry count, then
/// per entry name, type tag 0 = Int32 / 1 = String, value; strings are u32 length + UTF-8). Saves are
/// not shared with the phone game, so only the port reads them.
#[derive(Clone, Debug, Default)]
pub struct SerializationInfo {
    pub entries: Vec<(String, SerializationValue)>,
}
#[derive(Clone, Debug)]
pub enum SerializationValue { Int32(i32), String(String) }

impl SerializationInfo {
    pub fn add_value_i32(&mut self, name: &str, v: i32) { self.entries.push((name.to_string(), SerializationValue::Int32(v))); }
    pub fn add_value_str(&mut self, name: &str, v: &str) { self.entries.push((name.to_string(), SerializationValue::String(v.to_string()))); }
    fn find(&self, name: &str) -> &SerializationValue {
        match self.entries.iter().find(|e| e.0 == name) {
            Some(e) => &e.1,
            None => panic!("SerializationException: Member '{name}' was not found."),
        }
    }
    /// `info.GetInt32(name)`.
    pub fn get_int32(&self, name: &str) -> i32 {
        match self.find(name) { SerializationValue::Int32(v) => *v, SerializationValue::String(s) => s.trim().parse().unwrap_or_else(|_| panic!("FormatException: GetInt32('{name}')")) }
    }
    /// `info.GetString(name)`.
    pub fn get_string(&self, name: &str) -> String {
        match self.find(name) { SerializationValue::String(s) => s.clone(), SerializationValue::Int32(v) => v.to_string() }
    }
    pub fn to_bytes(&self) -> Vec<u8> {
        let mut o = Vec::new();
        let ws = |o: &mut Vec<u8>, s: &str| { o.extend_from_slice(&(s.len() as u32).to_le_bytes()); o.extend_from_slice(s.as_bytes()); };
        o.extend_from_slice(&(self.entries.len() as u32).to_le_bytes());
        for (n, v) in &self.entries {
            ws(&mut o, n);
            match v {
                SerializationValue::Int32(i) => { o.push(0); o.extend_from_slice(&i.to_le_bytes()); }
                SerializationValue::String(s) => { o.push(1); ws(&mut o, s); }
            }
        }
        o
    }
    /// None for a truncated or malformed stream (BinaryFormatter throws SerializationException there).
    pub fn from_bytes(b: &[u8]) -> Option<Self> {
        let mut p = 0usize;
        let u32_at = |p: &mut usize| -> Option<u32> { let v = u32::from_le_bytes(b.get(*p..*p + 4)?.try_into().ok()?); *p += 4; Some(v) };
        let n = u32_at(&mut p)?;
        let mut entries = Vec::new();
        for _ in 0..n {
            let l = u32_at(&mut p)? as usize;
            let name = String::from_utf8(b.get(p..p + l)?.to_vec()).ok()?; p += l;
            let tag = *b.get(p)?; p += 1;
            let v = match tag {
                0 => SerializationValue::Int32(u32_at(&mut p)? as i32),
                1 => { let l = u32_at(&mut p)? as usize; let s = String::from_utf8(b.get(p..p + l)?.to_vec()).ok()?; p += l; SerializationValue::String(s) }
                _ => return None,
            };
            entries.push((name, v));
        }
        Some(SerializationInfo { entries })
    }
}

/// C# `System.Runtime.Serialization.StreamingContext` (Struct, 2 uses in signatures).
#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct StreamingContext {
    pub _opaque: (),
}

/// C# `System.Text.UTF8Encoding` (Class, 2 uses in signatures).
#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct UTF8Encoding {
    pub _opaque: (),
}

/// C# `UnityEngine.AndroidJavaObject` (Class, 6 uses in signatures).
#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct AndroidJavaObject {
    pub _opaque: (),
}

/// C# `UnityEngine.AssetBundleRequest` (Class, 1 uses in signatures).
#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct AssetBundleRequest {
    pub _opaque: (),
}

/// C# `UnityEngine.BoneWeight` (Struct, 1 uses in signatures).
#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct BoneWeight {
    pub _opaque: (),
}

/// C# `UnityEngine.Collider2D` (Class, 1 uses in signatures).
#[derive(Clone, Default)]
pub struct Collider2D {
    pub base: crate::engine::scene::Base,
}
impl crate::engine::scene::Component for Collider2D {
    crate::component_base!(Collider2D, 0);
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

/// C# `UnityEngine.MaterialPropertyBlock` (Class, 2 uses in signatures).
#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct MaterialPropertyBlock {
    pub _opaque: (),
}

/// C# `UnityEngine.Object` (Class, 9 uses in signatures).
#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct UnityEngine_Object {
    pub _opaque: (),
}

/// C# `UnityEngine.ParticleEmitter` (Class, 2 uses in signatures).
#[derive(Clone, Default)]
pub struct ParticleEmitter {
    pub base: crate::engine::scene::Base,
}
impl crate::engine::scene::Component for ParticleEmitter {
    crate::component_base!(ParticleEmitter, 0);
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

/// C# `UnityEngine.Purchasing.ConfigurationBuilder` (Class, 1 uses in signatures).
#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct ConfigurationBuilder {
    pub _opaque: (),
}

/// C# `UnityEngine.Purchasing.IAppleExtensions` (Interface, 1 uses in signatures).
#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct IAppleExtensions {
    pub _opaque: (),
}

/// C# `UnityEngine.Purchasing.IExtensionProvider` (Interface, 7 uses in signatures).
#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct IExtensionProvider {
    pub _opaque: (),
}

/// C# `UnityEngine.Purchasing.IMicrosoftExtensions` (Interface, 1 uses in signatures).
#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct IMicrosoftExtensions {
    pub _opaque: (),
}

/// C# `UnityEngine.Purchasing.IMoolahExtension` (Interface, 1 uses in signatures).
#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct IMoolahExtension {
    pub _opaque: (),
}

/// C# `UnityEngine.Purchasing.ISamsungAppsExtensions` (Interface, 1 uses in signatures).
#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct ISamsungAppsExtensions {
    pub _opaque: (),
}

/// C# `UnityEngine.Purchasing.IStoreController` (Interface, 8 uses in signatures).
#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct IStoreController {
    pub _opaque: (),
}

/// C# `UnityEngine.Purchasing.ITransactionHistoryExtensions` (Interface, 1 uses in signatures).
#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct ITransactionHistoryExtensions {
    pub _opaque: (),
}

/// C# `UnityEngine.Purchasing.IUnityChannelExtensions` (Interface, 1 uses in signatures).
#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct IUnityChannelExtensions {
    pub _opaque: (),
}

/// C# `UnityEngine.Purchasing.InitializationFailureReason` (Enum, 3 uses in signatures).
#[repr(i32)]
#[derive(Clone, Copy, Debug, Default, PartialEq, Eq, Hash)]
pub enum InitializationFailureReason {
    #[default]
    PurchasingUnavailable = 0,
    NoProductsAvailable = 1,
    AppNotKnown = 2,
}
impl InitializationFailureReason {
    pub fn from_i32(v: i32) -> Self {
        match v as i64 {
            0 => Self::PurchasingUnavailable,
            1 => Self::NoProductsAvailable,
            2 => Self::AppNotKnown,
            _ => Self::default(),
        }
    }
}

/// C# `UnityEngine.Purchasing.Product` (Class, 17 uses in signatures).
#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct Product {
    pub _opaque: (),
}

/// C# `UnityEngine.Purchasing.ProductCatalog` (Class, 2 uses in signatures).
#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct ProductCatalog {
    pub _opaque: (),
}

/// C# `UnityEngine.Purchasing.PurchaseEventArgs` (Class, 6 uses in signatures).
#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct PurchaseEventArgs {
    pub _opaque: (),
}

/// C# `UnityEngine.Purchasing.PurchaseFailureReason` (Enum, 5 uses in signatures).
#[repr(i32)]
#[derive(Clone, Copy, Debug, Default, PartialEq, Eq, Hash)]
pub enum PurchaseFailureReason {
    #[default]
    PurchasingUnavailable = 0,
    ExistingPurchasePending = 1,
    ProductUnavailable = 2,
    SignatureInvalid = 3,
    UserCancelled = 4,
    PaymentDeclined = 5,
    DuplicateTransaction = 6,
    Unknown = 7,
}
impl PurchaseFailureReason {
    pub fn from_i32(v: i32) -> Self {
        match v as i64 {
            0 => Self::PurchasingUnavailable,
            1 => Self::ExistingPurchasePending,
            2 => Self::ProductUnavailable,
            3 => Self::SignatureInvalid,
            4 => Self::UserCancelled,
            5 => Self::PaymentDeclined,
            6 => Self::DuplicateTransaction,
            7 => Self::Unknown,
            _ => Self::default(),
        }
    }
}

/// C# `UnityEngine.Purchasing.PurchaseProcessingResult` (Enum, 5 uses in signatures).
#[repr(i32)]
#[derive(Clone, Copy, Debug, Default, PartialEq, Eq, Hash)]
pub enum PurchaseProcessingResult {
    #[default]
    Complete = 0,
    Pending = 1,
}
impl PurchaseProcessingResult {
    pub fn from_i32(v: i32) -> Self {
        match v as i64 {
            0 => Self::Complete,
            1 => Self::Pending,
            _ => Self::default(),
        }
    }
}

/// C# `UnityEngine.Space` (Enum, 4 uses in signatures).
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

/// C# `UnityEngine.Store.AppInfo` (Class, 1 uses in signatures).
#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct AppInfo {
    pub _opaque: (),
}

/// C# `UnityEngine.Store.UserInfo` (Class, 2 uses in signatures).
#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct UserInfo {
    pub _opaque: (),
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
    Mirror = 2,
    MirrorOnce = 3,
}
impl TextureWrapMode {
    pub fn from_i32(v: i32) -> Self {
        match v as i64 {
            0 => Self::Repeat,
            1 => Self::Clamp,
            2 => Self::Mirror,
            3 => Self::MirrorOnce,
            _ => Self::default(),
        }
    }
}

/// C# `UnityEngine.Touch` (Struct, 1 uses in signatures).
#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct Touch {
    pub _opaque: (),
}

/// C# `UnityEngine.TouchPhase` (Enum, 4 uses in signatures).
#[repr(i32)]
#[derive(Clone, Copy, Debug, Default, PartialEq, Eq, Hash)]
pub enum TouchPhase {
    #[default]
    Began = 0,
    Moved = 1,
    Stationary = 2,
    Ended = 3,
    Canceled = 4,
}
impl TouchPhase {
    pub fn from_i32(v: i32) -> Self {
        match v as i64 {
            0 => Self::Began,
            1 => Self::Moved,
            2 => Self::Stationary,
            3 => Self::Ended,
            4 => Self::Canceled,
            _ => Self::default(),
        }
    }
}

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
    NintendoNetworkAccount = 8,
    Social = 9,
    Search = 10,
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
            8 => Self::NintendoNetworkAccount,
            9 => Self::Social,
            10 => Self::Search,
            _ => Self::default(),
        }
    }
}

/// C# `UnityEngine.TransparencySortMode` (Enum, 2 uses in signatures).
#[repr(i32)]
#[derive(Clone, Copy, Debug, Default, PartialEq, Eq, Hash)]
pub enum TransparencySortMode {
    #[default]
    Default = 0,
    Perspective = 1,
    Orthographic = 2,
    CustomAxis = 3,
}
impl TransparencySortMode {
    pub fn from_i32(v: i32) -> Self {
        match v as i64 {
            0 => Self::Default,
            1 => Self::Perspective,
            2 => Self::Orthographic,
            3 => Self::CustomAxis,
            _ => Self::default(),
        }
    }
}

/// C# `UnityEngine.UI.Text` (Class, 12 uses in signatures).
#[derive(Clone, Default)]
pub struct Text {
    pub base: crate::engine::scene::Base,
    /// `Text.text` (m_Text).
    pub text: String,
}
impl crate::engine::scene::Component for Text {
    crate::component_base!(Text, 0);
}
impl Text {
    /// `text.text = v`.
    // PORT: legacy UnityEngine.UI.Text keeps its string here; drawing it is not wired into engine/ui yet.
    pub fn set_text(self: &Gc<Self>, v: &str) { self.m().text = v.to_string(); }
}

/// C# `UnityEngine.WaitForSeconds` (Class, 1 uses in signatures).
#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct WaitForSeconds {
    pub _opaque: (),
}

