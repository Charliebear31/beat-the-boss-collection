//! UnityEngine scene model: GameObject, Transform, components (built-in and MonoBehaviour scripts),
//! Instantiate/Destroy, GetComponent, and the per-frame message loop (Awake/OnEnable/Start/FixedUpdate/
//! Update/LateUpdate). Mirrors Unity's semantics closely enough that ported scripts keep their order.

use super::gc::{Gc, WeakGc};
/// `Transform.GetSiblingIndex / SetSiblingIndex / SetAsFirstSibling / SetAsLastSibling` (any Transform).
pub use super::ui::rect::{get_sibling_index, set_as_first_sibling, set_as_last_sibling, set_sibling_index};
use glam::{Mat4, Quat, Vec3};
use std::any::Any;
use std::cell::RefCell;
use std::rc::Rc;

thread_local! {
    /// Frame-scoped world-matrix cache (render.rs draw_camera: no script runs while the cameras' renderers are
    /// gathered, so transforms cannot change). None = off: every call computes.
    static W2L_CACHE: RefCell<Option<std::collections::HashMap<usize, Mat4>>> = const { RefCell::new(None) };
}

/// Turns the world-matrix cache on (empty) or off.
pub fn matrix_cache(on: bool) { W2L_CACHE.with(|c| *c.borrow_mut() = if on { Some(std::collections::HashMap::with_capacity(4096)) } else { None }); }

/// Every component (built-in or script) implements this. Default methods are Unity's "message not
/// implemented". `as_any` is provided by the `component!` macro.
/// Moves a boxed component (a `clone_box` result) into a fresh `Gc` slot. Blanket-implemented for every
/// component type, so `Box<dyn Component>` can become a normal slot (Instantiate).
pub trait Rehome {
    fn rehome(self: Box<Self>) -> CompSlot;
}
impl<T: Component> Rehome for T {
    fn rehome(self: Box<Self>) -> CompSlot { CompSlot::of(&Gc::new(*self)) }
}

#[allow(unused_variables)]
pub trait Component: Any + Rehome {
    fn base(&self) -> &Base;
    fn base_mut(&mut self) -> &mut Base;
    fn type_name(&self) -> &'static str;
    // Messages take `self: Gc<Self>` (never `&mut self`; see gc.rs).
    fn awake(self: Gc<Self>) {}
    fn on_enable(self: Gc<Self>) {}
    fn on_disable(self: Gc<Self>) {}
    fn start(self: Gc<Self>) {}
    fn update(self: Gc<Self>) {}
    fn fixed_update(self: Gc<Self>) {}
    fn late_update(self: Gc<Self>) {}
    fn on_destroy(self: Gc<Self>) {}
    fn on_collision_enter(self: Gc<Self>, c: &super::physics::Collision) {}
    fn on_collision_stay(self: Gc<Self>, c: &super::physics::Collision) {}
    fn on_collision_exit(self: Gc<Self>, c: &super::physics::Collision) {}
    fn on_trigger_enter(self: Gc<Self>, other: &Gc<super::physics::Collider>) {}
    fn on_trigger_stay(self: Gc<Self>, other: &Gc<super::physics::Collider>) {}
    fn on_trigger_exit(self: Gc<Self>, other: &Gc<super::physics::Collider>) {}
    /// OnJointBreak(breakForce): sent to every component of a joint's GameObject before the joint goes.
    fn on_joint_break(self: Gc<Self>, break_force: f32) {}
    /// Which messages this type implements (so the loop skips the rest). Set by `component!`.
    fn messages(&self) -> u32 { MSG_ALL }
    /// Copy for Instantiate. Script components are cloned field by field (references to objects inside
    /// the copied hierarchy are remapped afterwards by `remap`).
    fn clone_box(&self) -> Option<Box<dyn Component>> { None }
    fn remap(&mut self, map: &Remap) {}
}

pub const MSG_UPDATE: u32 = 1;
pub const MSG_FIXED: u32 = 2;
pub const MSG_LATE: u32 = 4;
pub const MSG_COLLISION: u32 = 8;
pub const MSG_TRIGGER: u32 = 16;
pub const MSG_ALL: u32 = 31;

/// The fields Unity's Component/Behaviour/MonoBehaviour carry.
#[derive(Clone)]
pub struct Base {
    pub game_object: WeakGc<GameObject>,
    pub enabled: bool,
    pub(crate) awoken: bool,
    pub(crate) started: bool,
    pub(crate) destroyed: bool,
    pub(crate) enabled_called: bool,
    /// Creation order (Unity's instance ID order): set when the component is registered with the loop.
    /// Scene components are registered in scene file order, so this is the file order for them.
    pub(crate) seq: u64,
}

impl Default for Base {
    fn default() -> Self {
        Base { game_object: WeakGc::default(), enabled: true, awoken: false, started: false, destroyed: false, enabled_called: false, seq: 0 }
    }
}

impl Base {
    pub fn game_object(&self) -> Gc<GameObject> { self.game_object.upgrade().expect("component without GameObject") }
    pub fn transform(&self) -> Gc<Transform> { self.game_object().transform.clone() }
    /// Destroyed (a C# `component == null` after Destroy).
    pub fn is_destroyed(&self) -> bool { self.destroyed }
}

/// A component slot: the same allocation seen as `dyn Component` (messages) and `dyn Any` (GetComponent).
#[derive(Clone)]
pub struct CompSlot {
    pub c: Gc<dyn Component>,
    pub any: Rc<dyn Any>,
}

impl CompSlot {
    /// The slot for a component value (not attached to anything yet).
    pub fn of<T: Component>(g: &Gc<T>) -> CompSlot {
        CompSlot { c: Gc(g.0.clone() as Rc<core::cell::UnsafeCell<dyn Component>>), any: g.0.clone() }
    }
}

/// Asset loader: attach a component without running Awake (all objects of a scene/prefab are created and
/// their fields loaded first; `register_loaded` then runs Awake/OnEnable).
pub fn attach_loaded(go: &Gc<GameObject>, slot: &CompSlot) {
    let mut c = slot.c.clone();
    c.base_mut().game_object = go.downgrade();
    let mut go = go.clone();
    go.comps.push(slot.clone());
}

/// Asset loader: register an attached component with the message loop (Awake + OnEnable now if its object
/// is active in the hierarchy, else on activation).
pub fn register_loaded(slot: &CompSlot) {
    let active = slot.c.base().game_object().active_in_hierarchy();
    register(slot.clone(), active);
}

pub struct GameObject {
    pub name: String,
    pub tag: String,
    pub layer: i32,
    pub active_self: bool,
    pub transform: Gc<Transform>,
    pub comps: Vec<CompSlot>,
    pub(crate) destroyed: bool,
    /// Scene this object belongs to (0 = DontDestroyOnLoad).
    pub scene: u32,
    /// Part of a prefab asset kept loaded as a template (Unity's in-memory prefab): never active in the
    /// hierarchy, nothing on it runs, `active_self` keeps the prefab's value.
    pub template: bool,
}

pub struct Transform {
    pub game_object: WeakGc<GameObject>,
    pub parent: Option<WeakGc<Transform>>,
    pub children: Vec<Gc<Transform>>,
    pub local_position: Vec3,
    pub local_rotation: Quat,
    pub local_scale: Vec3,
    /// RectTransform data when this is a UI object.
    pub rect: Option<Box<super::ui::RectData>>,
}

impl Transform {
    pub fn game_object(&self) -> Gc<GameObject> { self.game_object.upgrade().expect("transform without GameObject") }
    pub fn parent(&self) -> Option<Gc<Transform>> { self.parent.as_ref().and_then(|p| p.upgrade()) }

    pub fn local_to_world(&self) -> Mat4 {
        let key = self as *const Transform as usize;
        if let Some(m) = W2L_CACHE.with(|c| c.borrow().as_ref().and_then(|c| c.get(&key).copied())) { return m; }
        let local = Mat4::from_scale_rotation_translation(self.local_scale, self.local_rotation, self.local_position);
        let m = match self.parent() {
            Some(p) => p.local_to_world() * local,
            None => local,
        };
        W2L_CACHE.with(|c| if let Some(c) = c.borrow_mut().as_mut() { c.insert(key, m); });
        m
    }
    pub fn world_to_local(&self) -> Mat4 { self.local_to_world().inverse() }
    pub fn position(&self) -> Vec3 {
        match self.parent() {
            Some(p) => p.local_to_world().transform_point3(self.local_position),
            None => self.local_position,
        }
    }
    pub fn set_position(&mut self, w: Vec3) {
        self.local_position = match self.parent() {
            Some(p) => p.world_to_local().transform_point3(w),
            None => w,
        };
    }
    pub fn rotation(&self) -> Quat {
        match self.parent() {
            Some(p) => p.rotation() * self.local_rotation,
            None => self.local_rotation,
        }
    }
    pub fn set_rotation(&mut self, q: Quat) {
        // Unity normalizes the quaternion it is given (BTB1 RotateLauncher zeroes x/y of a LookRotation, which
        // leaves |q| < 1; unnormalized, the launcher drew at |q|^2 size and fired bullets at reduced force).
        let len = q.length();
        let q = if len > 1e-6 && len.is_finite() { q / len } else { Quat::IDENTITY };
        self.local_rotation = match self.parent() {
            Some(p) => p.rotation().inverse() * q,
            None => q,
        };
    }
    pub fn lossy_scale(&self) -> Vec3 {
        match self.parent() {
            Some(p) => p.lossy_scale() * self.local_scale,
            None => self.local_scale,
        }
    }
    pub fn forward(&self) -> Vec3 { self.rotation() * Vec3::Z }
    pub fn right(&self) -> Vec3 { self.rotation() * Vec3::X }
    pub fn up(&self) -> Vec3 { self.rotation() * Vec3::Y }
    pub fn transform_point(&self, p: Vec3) -> Vec3 { self.local_to_world().transform_point3(p) }
    pub fn inverse_transform_point(&self, p: Vec3) -> Vec3 { self.world_to_local().transform_point3(p) }
    pub fn transform_direction(&self, d: Vec3) -> Vec3 { self.rotation() * d }
    pub fn inverse_transform_direction(&self, d: Vec3) -> Vec3 { self.rotation().inverse() * d }
    pub fn transform_vector(&self, v: Vec3) -> Vec3 { self.local_to_world().transform_vector3(v) }
    pub fn child_count(&self) -> usize { self.children.len() }
    pub fn get_child(&self, i: usize) -> Gc<Transform> { self.children[i].clone() }
    pub fn find(&self, path: &str) -> Option<Gc<Transform>> {
        let mut cur: Option<Gc<Transform>> = None;
        for part in path.split('/') {
            let list = match &cur { Some(t) => t.children.clone(), None => self.children.clone() };
            cur = Some(list.into_iter().find(|c| c.game_object().name == part)?);
        }
        cur
    }
    pub fn translate(&mut self, d: Vec3) { self.local_position += d; }
    pub fn rotate_euler(&mut self, euler_deg: Vec3) {
        self.local_rotation = self.local_rotation * super::umath3::euler(euler_deg);
    }
    pub fn look_at(&mut self, target: Vec3, up: Vec3) {
        let f = (target - self.position()).normalize_or_zero();
        if f != Vec3::ZERO { self.set_rotation(super::umath3::look_rotation(f, up)); }
    }
}

/// `t.SetParent(parent, worldPositionStays)`.
pub fn set_parent(t: &Gc<Transform>, parent: Option<&Gc<Transform>>, world_position_stays: bool) {
    // Unity (Transform::SetParent) refuses a new parent that is this transform or one of its children and
    // leaves the hierarchy as it was; without this a cycle makes every later world-matrix walk recurse forever.
    if let Some(p) = parent {
        let mut cur = Some(p.clone());
        while let Some(c) = cur {
            if Gc::ptr_eq(&c, t) {
                crate::warn!("SetParent: '{}' under its own child '{}' refused (as in Unity)", t.game_object().name, p.game_object().name);
                return;
            }
            cur = c.parent();
        }
    }
    let mut tm = t.clone();
    let ui_kept = super::ui::rect::before_reparent(t);
    let (wp, wr, ws) = (tm.position(), tm.rotation(), tm.lossy_scale());
    if let Some(old) = tm.parent() {
        let mut old = old;
        old.children.retain(|c| !Gc::ptr_eq(c, t));
    }
    tm.parent = parent.map(|p| p.downgrade());
    if let Some(p) = parent {
        let mut p = p.clone();
        p.children.push(t.clone());
    }
    if world_position_stays {
        tm.set_position(wp);
        tm.set_rotation(wr);
        let ps = parent.map(|p| p.lossy_scale()).unwrap_or(Vec3::ONE);
        // Keep the sign: a flipped parent (negative scale, BTB2 guns' flipScale) must not be clamped to 1e-12, which
        // made a parented bullet shell 1e12 units wide and blew up the solver (the boss froze on every gun shot).
        let div = |w: f32, p: f32| if p.abs() > 1e-12 { w / p } else { w };
        tm.local_scale = Vec3::new(div(ws.x, ps.x), div(ws.y, ps.y), div(ws.z, ps.z));
    }
    super::ui::rect::after_reparent(t, ui_kept, world_position_stays);
    let go = tm.game_object();
    world().roots_dirty = true;
    let _ = go;
}

/// Maps original -> copy for Instantiate (objects and components inside the copied hierarchy).
#[derive(Default)]
pub struct Remap {
    pub objects: Vec<(usize, Gc<GameObject>)>,
    pub comps: Vec<(usize, CompSlot)>,
}

impl Remap {
    pub fn go(&self, g: &Gc<GameObject>) -> Gc<GameObject> {
        self.objects.iter().find(|(a, _)| *a == g.addr()).map(|(_, b)| b.clone()).unwrap_or_else(|| g.clone())
    }
    pub fn transform(&self, t: &Gc<Transform>) -> Gc<Transform> {
        let go = t.game_object();
        self.go(&go).transform.clone()
    }
    pub fn comp<T: Component>(&self, c: &Gc<T>) -> Gc<T> {
        self.comps
            .iter()
            .find(|(a, _)| *a == c.addr())
            .and_then(|(_, s)| Gc::<T>::from_any(&s.any))
            .unwrap_or_else(|| c.clone())
    }
}

impl Remap {
    /// The copy of a component slot (any type).
    pub fn slot(&self, s: &CompSlot) -> Option<CompSlot> { self.comps.iter().find(|(a, _)| *a == s.c.addr()).map(|(_, n)| n.clone()) }
    /// The copy of a component given by address (`Gc::addr`).
    pub fn slot_at(&self, addr: usize) -> Option<CompSlot> { self.comps.iter().find(|(a, _)| *a == addr).map(|(_, n)| n.clone()) }
}

// ---------------------------------------------------------------- Instantiate (live objects)

fn copy_tree(src: &Gc<GameObject>, parent: Option<&Gc<Transform>>, map: &mut Remap, made: &mut Vec<CompSlot>, root: bool) -> Gc<GameObject> {
    let go = GameObject::new(&src.name);
    {
        let mut g = go.clone();
        g.tag = src.tag.clone();
        g.layer = src.layer;
        // The root waits inactive until the whole copy exists (Awake/OnEnable then run in one pass).
        g.active_self = if root { false } else { src.active_self };
    }
    let st = src.transform.clone();
    {
        let mut t = go.transform.clone();
        if let Some(p) = parent {
            t.parent = Some(p.downgrade());
            let mut p = p.clone();
            p.children.push(go.transform.clone());
        }
        t.local_position = st.local_position;
        t.local_rotation = st.local_rotation;
        t.local_scale = st.local_scale;
        t.rect = st.rect.clone();
    }
    map.objects.push((src.addr(), go.clone()));
    for s in src.comps.clone() {
        if s.c.base().destroyed { continue; }
        match s.c.clone_box() {
            Some(b) => {
                // clone_box gives a Box<dyn Component>; re-home it in a Gc so it is a normal slot.
                let ns = b.rehome();
                attach_loaded(&go, &ns);
                // The copy answers assets::serialized_fields like its source.
                super::assets::copy_origin(&s, &ns);
                map.comps.push((s.c.addr(), ns.clone()));
                made.push(ns);
            }
            None => crate::warn!("Instantiate: {} on '{}' cannot be copied (no clone_box)", s.c.type_name(), src.name),
        }
    }
    for c in st.children.clone() { copy_tree(&c.game_object(), Some(&go.transform), map, made, false); }
    go
}

/// `Object.Instantiate(original, parent?, position/rotation?)` of a live GameObject (or of a prefab
/// template object): a deep copy of the hierarchy and every component (`clone_box`), references inside the
/// copy remapped (`remap`), then Awake/OnEnable on the copies in hierarchy order. The root is named
/// "<name>(Clone)" and is active per the original's activeSelf. Returns the root and the original -> copy
/// map (to find the copy of a component).
pub fn instantiate_live(src: &Gc<GameObject>, parent: Option<&Gc<Transform>>, pos_rot: Option<(Vec3, Quat)>, world_stays: bool) -> (Gc<GameObject>, Remap) {
    let mut map = Remap::default();
    let mut made = Vec::new();
    let go = copy_tree(src, None, &mut map, &mut made, true);
    go.m().name = format!("{}(Clone)", src.name);
    let st = src.transform.clone();
    match (parent, pos_rot) {
        (p, Some((pos, rot))) => {
            if let Some(p) = p { set_parent(&go.transform, Some(p), false); }
            let t = go.transform.m();
            t.set_position(pos);
            t.set_rotation(rot);
        }
        (Some(p), None) => {
            if world_stays {
                // Instantiate(original, parent, true): the original's world pose under the new parent.
                let (wp, wr) = (st.position(), st.rotation());
                set_parent(&go.transform, Some(p), false);
                let t = go.transform.m();
                t.set_position(wp);
                t.set_rotation(wr);
            } else {
                set_parent(&go.transform, Some(p), false);
            }
        }
        (None, None) => {
            // No parent: the clone sits at the original's world position and rotation.
            let t = go.transform.m();
            t.local_position = st.position();
            t.local_rotation = st.rotation();
        }
    }
    for s in &made {
        let mut c = s.c.clone();
        c.remap(&map);
    }
    for s in &made { register_loaded(s); }
    world().roots_dirty = true;
    if src.active_self { set_active(&go, true); }
    (go, map)
}

/// `Instantiate(component)`: copies the component's GameObject (and children) and returns the copy of it.
pub fn instantiate_live_comp<T: Component>(c: &Gc<T>, parent: Option<&Gc<Transform>>, pos_rot: Option<(Vec3, Quat)>) -> Option<Gc<T>> {
    let go = c.base().game_object();
    let (_, map) = instantiate_live(&go, parent, pos_rot, false);
    map.slot_at(c.addr()).and_then(|s| Gc::<T>::from_any(&s.any))
}

// ---------------------------------------------------------------- extra Unity messages

/// Unity messages the generated `impl Component` does not wire (they need no per-frame trait slot):
/// OnApplicationQuit, OnRenderImage, OnGUI, OnRenderObject, OnPostRender. game/registry.rs fills a
/// per-class table; the engine calls through it.
#[derive(Clone, Copy, PartialEq, Eq, Debug, Hash)]
pub enum ExtraMsg {
    ApplicationQuit,
    /// Post effect: (source, destination) render textures. Not sent as an extra message: each camera runs its
    /// image effects itself (`register_render_image` / `render_image_handlers`, render.rs).
    RenderImage,
    Gui,
    RenderObject,
    PostRender,
}

thread_local! {
    static EXTRA: RefCell<Vec<(std::any::TypeId, ExtraMsg, &'static str, fn(&CompSlot))>> = const { RefCell::new(Vec::new()) };
    static EXTRA_LOGGED: RefCell<Vec<(std::any::TypeId, ExtraMsg)>> = const { RefCell::new(Vec::new()) };
}

/// Registers the handler of an extra message for script type T (game/registry.rs).
pub fn register_extra_message<T: Component>(msg: ExtraMsg, class: &'static str, f: fn(&CompSlot)) {
    let id = super::gc::any_type_id::<T>();
    EXTRA.with(|e| {
        let mut e = e.borrow_mut();
        e.retain(|(t, m, _, _)| !(*t == id && *m == msg));
        e.push((id, msg, class, f));
    });
}

/// Classes that handle `msg` (for tests / logs).
pub fn extra_message_classes(msg: ExtraMsg) -> Vec<&'static str> {
    EXTRA.with(|e| e.borrow().iter().filter(|x| x.1 == msg).map(|x| x.2).collect())
}

/// Sends `msg` to every live, enabled component of a registered type (active objects only, like Unity).
/// Returns how many handlers ran.
pub fn send_extra_message(msg: ExtraMsg) -> usize {
    let table: Vec<(std::any::TypeId, &'static str, fn(&CompSlot))> = EXTRA.with(|e| e.borrow().iter().filter(|x| x.1 == msg).map(|x| (x.0, x.2, x.3)).collect());
    if table.is_empty() { return 0; }
    let list = world().behaviours.clone();
    let mut n = 0;
    for s in &list {
        let b = s.c.base();
        if b.destroyed || !b.enabled || !b.awoken { continue; }
        if !b.game_object().active_in_hierarchy() { continue; }
        let tid = (*s.any).type_id();
        let Some((_, class, f)) = table.iter().find(|(t, _, _)| *t == tid) else { continue };
        if msg == ExtraMsg::RenderImage && !post_chain_enabled() {
            let logged = EXTRA_LOGGED.with(|l| { let mut l = l.borrow_mut(); if l.contains(&(tid, msg)) { true } else { l.push((tid, msg)); false } });
            if !logged { crate::warn!("OnRenderImage on {class}: image effects run per camera (render_image_handlers), not as a message"); }
            continue;
        }
        let what = match msg {
            ExtraMsg::ApplicationQuit => "OnApplicationQuit",
            ExtraMsg::RenderImage => "OnRenderImage",
            ExtraMsg::Gui => "OnGUI",
            ExtraMsg::RenderObject => "OnRenderObject",
            ExtraMsg::PostRender => "OnPostRender",
        };
        super::guard::call(class, what, || f(s));
        n += 1;
    }
    n
}

/// Whether OnRenderImage goes through `send_extra_message`. It does not: image effects run per camera inside
/// render::render_frame (the post chain, `render_image_handlers`), with their source/destination targets.
pub fn post_chain_enabled() -> bool { false }

/// An OnRenderImage handler: (component slot, source, destination) - destination None = the screen.
pub type RenderImageFn = fn(&CompSlot, Option<Gc<super::render::Texture>>, Option<Gc<super::render::Texture>>);

thread_local! {
    /// OnRenderImage handlers per script type, and why a type is left out of the chain (None = it runs).
    static RENDER_IMAGE: RefCell<Vec<(std::any::TypeId, &'static str, RenderImageFn, Option<&'static str>)>> = const { RefCell::new(Vec::new()) };
}

/// Registers T's OnRenderImage (game/registry.rs). `skip`: Some(reason) keeps the effect out of the camera's
/// chain (logged once; the picture goes on unchanged), e.g. an effect too slow for the Wii U or whose shader
/// is not translated.
pub fn register_render_image<T: Component>(class: &'static str, skip: Option<&'static str>, f: RenderImageFn) {
    let id = super::gc::any_type_id::<T>();
    RENDER_IMAGE.with(|e| {
        let mut e = e.borrow_mut();
        e.retain(|x| x.0 != id);
        e.push((id, class, f, skip));
    });
}

thread_local! {
    static IMAGE_EFFECTS: core::cell::Cell<bool> = const { core::cell::Cell::new(true) };
}
/// Boot line `nopost` (cost measurements): cameras run no image effects at all.
pub fn set_image_effects(on: bool) { IMAGE_EFFECTS.with(|e| e.set(on)) }

/// Registered OnRenderImage classes and why each is left out of the chain (None = runs).
pub fn render_image_classes() -> Vec<(&'static str, Option<&'static str>)> {
    RENDER_IMAGE.with(|e| e.borrow().iter().map(|x| (x.1, x.3)).collect())
}

/// The image effects of a camera's GameObject that run this frame, in component order (Unity's order):
/// enabled, awoken components with a registered OnRenderImage that is not skipped.
pub fn render_image_handlers(go: &Gc<GameObject>) -> Vec<(&'static str, CompSlot, RenderImageFn)> {
    if !IMAGE_EFFECTS.with(|e| e.get()) { return Vec::new(); }
    let table: Vec<(std::any::TypeId, &'static str, RenderImageFn, Option<&'static str>)> = RENDER_IMAGE.with(|e| e.borrow().clone());
    if table.is_empty() { return Vec::new(); }
    let mut out = Vec::new();
    for s in &go.comps {
        let b = s.c.base();
        if b.destroyed || !b.enabled || !b.awoken { continue; }
        let tid = (*s.any).type_id();
        let Some((_, class, f, skip)) = table.iter().find(|x| x.0 == tid) else { continue };
        if let Some(why) = skip {
            let logged = EXTRA_LOGGED.with(|l| { let mut l = l.borrow_mut(); if l.contains(&(tid, ExtraMsg::RenderImage)) { true } else { l.push((tid, ExtraMsg::RenderImage)); false } });
            if !logged { crate::info!("OnRenderImage on {class}: left out of the camera's image effects ({why})"); }
            continue;
        }
        out.push((*class, s.clone(), *f));
    }
    out
}

/// The host is quitting: OnApplicationQuit on every live script that has one (Unity sends it before
/// OnDisable/OnDestroy of the last frame).
pub fn application_quit() -> usize { send_extra_message(ExtraMsg::ApplicationQuit) }

// ---------------------------------------------------------------- world

/// A running coroutine (Unity StartCoroutine), owned by a component.
pub struct Coroutine {
    pub owner: usize,
    pub owner_go: WeakGc<GameObject>,
    pub fut: std::pin::Pin<Box<dyn core::future::Future<Output = ()>>>,
    pub id: u64,
    /// `StartCoroutine("Name")`: the method name (for `StopCoroutine("Name")`); None = started from an
    /// IEnumerator.
    pub name: Option<String>,
    /// Diagnostics: times polled, frame of the last poll.
    pub polls: u32,
    pub last_frame: u64,
}

#[derive(Default)]
pub struct World {
    pub objects: Vec<Gc<GameObject>>,
    pub behaviours: Vec<CompSlot>,
    pub pending_awake: Vec<CompSlot>,
    pub pending_start: Vec<CompSlot>,
    pub to_destroy: Vec<Gc<GameObject>>,
    pub comps_to_destroy: Vec<CompSlot>,
    pub coroutines: Vec<Coroutine>,
    pub new_coroutines: Vec<Coroutine>,
    pub stopped_coroutines: Vec<u64>,
    pub next_coroutine: u64,
    pub roots_dirty: bool,
    pub active_scene: u32,
    pub active_scene_name: String,
}

thread_local! {
    static WORLD: RefCell<Option<Gc<World>>> = const { RefCell::new(None) };
}

pub fn world() -> Gc<World> {
    WORLD.with(|w| w.borrow_mut().get_or_insert_with(|| Gc::new(World::default())).clone())
}

impl GameObject {
    /// `new GameObject(name)`: an active object at the origin in the active scene.
    pub fn new(name: &str) -> Gc<GameObject> {
        let t = Gc::new(Transform {
            game_object: WeakGc::default(),
            parent: None,
            children: Vec::new(),
            local_position: Vec3::ZERO,
            local_rotation: Quat::IDENTITY,
            local_scale: Vec3::ONE,
            rect: None,
        });
        let w = world();
        let go = Gc::new(GameObject {
            name: name.to_string(),
            tag: "Untagged".into(),
            layer: 0,
            active_self: true,
            transform: t.clone(),
            comps: Vec::new(),
            destroyed: false,
            scene: w.active_scene,
            template: false,
        });
        t.clone().game_object = go.downgrade();
        let mut w = w;
        w.objects.push(go.clone());
        go
    }

    pub fn active_in_hierarchy(&self) -> bool {
        if !self.active_self || self.destroyed || self.template { return false; }
        match self.transform.parent() {
            Some(p) => p.game_object().active_in_hierarchy(),
            None => true,
        }
    }

    pub fn get_component<T: Component>(&self) -> Option<Gc<T>> {
        self.comps.iter().filter(|s| !s.c.base().destroyed).find_map(|s| Gc::<T>::from_any(&s.any))
    }
    pub fn get_components<T: Component>(&self) -> Vec<Gc<T>> {
        self.comps.iter().filter(|s| !s.c.base().destroyed).filter_map(|s| Gc::<T>::from_any(&s.any)).collect()
    }
    pub fn get_component_in_children<T: Component>(&self, include_inactive: bool) -> Option<Gc<T>> {
        if include_inactive || self.active_in_hierarchy() {
            if let Some(c) = self.get_component::<T>() { return Some(c); }
        }
        for ch in &self.transform.children {
            if let Some(c) = ch.game_object().get_component_in_children::<T>(include_inactive) { return Some(c); }
        }
        None
    }
    pub fn get_components_in_children<T: Component>(&self, include_inactive: bool) -> Vec<Gc<T>> {
        let mut out = Vec::new();
        fn walk<T: Component>(g: &GameObject, inc: bool, out: &mut Vec<Gc<T>>) {
            if !inc && !g.active_in_hierarchy() { return; }
            out.extend(g.get_components::<T>());
            for ch in &g.transform.children { walk(&ch.game_object(), inc, out); }
        }
        walk(self, include_inactive, &mut out);
        out
    }
    pub fn get_component_in_parent<T: Component>(&self) -> Option<Gc<T>> {
        if let Some(c) = self.get_component::<T>() { return Some(c); }
        self.transform.parent().and_then(|p| p.game_object().get_component_in_parent::<T>())
    }
}

/// `go.AddComponent<T>()` with a constructed value. Runs Awake (and OnEnable) now if the object is active,
/// like Unity.
pub fn add_component<T: Component>(go: &Gc<GameObject>, mut c: T) -> Gc<T> {
    c.base_mut().game_object = go.downgrade();
    let g = Gc::new(c);
    let slot = CompSlot { c: Gc(g.0.clone() as Rc<core::cell::UnsafeCell<dyn Component>>), any: g.0.clone() };
    let mut go = go.clone();
    go.comps.push(slot.clone());
    register(slot, go.active_in_hierarchy());
    g
}

thread_local! {
    static NEXT_SEQ: core::cell::Cell<u64> = const { core::cell::Cell::new(0) };
}

fn register(slot: CompSlot, active: bool) {
    {
        let mut c = slot.c.clone();
        let n = NEXT_SEQ.with(|s| { let n = s.get() + 1; s.set(n); n });
        c.base_mut().seq = n;
    }
    let mut w = world();
    w.behaviours.push(slot.clone());
    if active {
        awake_slot(&slot);
    } else {
        w.pending_awake.push(slot);
    }
}

/// One message to one component under Unity's exception rule (engine/guard.rs): a panic in it is logged
/// as "<Class>.<Message>: ..." and the loop goes on with the next one.
#[inline]
pub(crate) fn send(c: &Gc<dyn Component>, what: &'static str, f: impl FnOnce(Gc<dyn Component>)) -> bool {
    let cc = c.clone();
    super::guard::call(c.type_name(), what, move || f(cc))
}

fn awake_slot(slot: &CompSlot) {
    let mut c = slot.c.clone();
    if c.base().awoken { return; }
    c.base_mut().awoken = true;
    // Unity: an exception in Awake is logged; OnEnable and Start still follow.
    send(&c, "Awake", |c| c.awake());
    if c.base().enabled && !c.base().destroyed && !c.base().enabled_called && c.base().game_object().active_in_hierarchy() {
        c.base_mut().enabled_called = true;
        send(&c, "OnEnable", |c| c.on_enable());
    }
    let mut w = world();
    w.pending_start.push(slot.clone());
}

/// `go.SetActive(v)`.
pub fn set_active(go: &Gc<GameObject>, v: bool) {
    let mut g = go.clone();
    if g.active_self == v { return; }
    let was = g.active_in_hierarchy();
    g.active_self = v;
    let now = g.active_in_hierarchy();
    if was != now { activation_changed(go, now); }
}

/// The components of a hierarchy that becomes active, depth first, stopping at inactive children.
fn collect_activated(go: &Gc<GameObject>, out: &mut Vec<CompSlot>) {
    if !go.active_self { return; }
    out.extend(go.comps.iter().cloned());
    for ch in go.transform.children.clone() { collect_activated(&ch.game_object(), out); }
}

fn activation_changed(go: &Gc<GameObject>, now: bool) {
    // The object whose SetActive changed is always handled (when it was deactivated its active_self is
    // already false); below it, children that are inactive themselves did not change.
    activation_changed_in(go, now, true);
}

fn activation_changed_in(go: &Gc<GameObject>, now: bool, root: bool) {
    if !root && !go.active_self { return; }
    if now {
        // Unity wakes a newly active hierarchy in creation (instance ID) order, not hierarchy order:
        // Player.log of the PC game, Title Screen: Init.Start activates "Everything" and DynaTitleMenu.Awake
        // (fileID 729, under GUI/.../TitleMenu) runs before MyGUI.Awake (730, on GUI, its ancestor).
        let mut list = Vec::new();
        collect_activated(go, &mut list);
        // Components not registered yet (seq 0: a file still being loaded) wake through their own
        // registration.
        list.retain(|s| s.c.base().seq != 0);
        list.sort_by_key(|s| s.c.base().seq);
        for s in list {
            let mut c = s.c.clone();
            if c.base().destroyed || !c.base().game_object().active_in_hierarchy() { continue; }
            if !c.base().awoken {
                awake_slot(&s);
            } else if c.base().enabled && !c.base().enabled_called {
                c.base_mut().enabled_called = true;
                send(&c, "OnEnable", |c| c.on_enable());
            }
        }
        return;
    }
    for s in go.comps.clone() {
        let mut c = s.c.clone();
        if c.base().enabled_called {
            c.base_mut().enabled_called = false;
            send(&c, "OnDisable", |c| c.on_disable());
            stop_coroutines_of(s.c.addr());
        }
    }
    for ch in go.transform.children.clone() {
        activation_changed_in(&ch.game_object(), now, false);
    }
}

/// `behaviour.enabled = v`.
pub fn set_enabled(slot_c: &Gc<dyn Component>, v: bool) {
    let mut c = slot_c.clone();
    if c.base().enabled == v { return; }
    c.base_mut().enabled = v;
    let active = c.base().game_object().active_in_hierarchy();
    if !active || !c.base().awoken { return; }
    if v && !c.base().enabled_called {
        c.base_mut().enabled_called = true;
        send(&c, "OnEnable", |c| c.on_enable());
    } else if !v && c.base().enabled_called {
        c.base_mut().enabled_called = false;
        send(&c, "OnDisable", |c| c.on_disable());
    }
}

/// `Object.Destroy(gameObject)`: at the end of the frame, with its children.
pub fn destroy(go: &Gc<GameObject>) {
    if go.destroyed { return; }
    let mut w = world();
    if !w.to_destroy.iter().any(|g| Gc::ptr_eq(g, go)) { w.to_destroy.push(go.clone()); }
}

/// `Object.Destroy(component)`.
pub fn destroy_component(slot: &CompSlot) {
    let mut w = world();
    w.comps_to_destroy.push(slot.clone());
}

enum Delayed {
    Go(super::gc::WeakGc<GameObject>),
    Comp(CompSlot),
}
thread_local! {
    static DELAYED: core::cell::RefCell<Vec<(f32, Delayed)>> = const { core::cell::RefCell::new(Vec::new()) };
    static INSTANCE_IDS: core::cell::RefCell<(std::collections::HashMap<usize, i32>, i32)> = core::cell::RefCell::new((Default::default(), 0));
}

/// `Object.Destroy(gameObject, t)`: destroyed at the end of the first frame at least `t` seconds (scaled
/// time) from now.
pub fn destroy_after(go: &Gc<GameObject>, t: f32) {
    if t <= 0.0 { return destroy(go); }
    let end = super::time::time() + t;
    DELAYED.with(|d| d.borrow_mut().push((end, Delayed::Go(go.downgrade()))));
}
/// `Object.Destroy(component, t)`.
pub fn destroy_component_after(slot: &CompSlot, t: f32) {
    if t <= 0.0 { return destroy_component(slot); }
    let end = super::time::time() + t;
    DELAYED.with(|d| d.borrow_mut().push((end, Delayed::Comp(slot.clone()))));
}
fn run_delayed_destroys() {
    let now = super::time::time();
    let due: Vec<Delayed> = DELAYED.with(|d| {
        let mut d = d.borrow_mut();
        if d.is_empty() { return Vec::new(); }
        let mut due = Vec::new();
        let mut keep = Vec::new();
        for (t, x) in d.drain(..) { if t <= now { due.push(x) } else { keep.push((t, x)) } }
        *d = keep;
        due
    });
    for x in due {
        match x {
            Delayed::Go(w) => { if let Some(g) = w.upgrade() { destroy(&g); } }
            Delayed::Comp(s) => { if !s.c.base().destroyed { destroy_component(&s); } }
        }
    }
}

// ---------------------------------------------------------------- GetComponent<Interface>

thread_local! {
    /// Interface (trait object) TypeId -> its implementors' slot converters (game/registry.rs).
    static IFACES: RefCell<std::collections::HashMap<std::any::TypeId, Box<dyn Any>>> = RefCell::new(Default::default());
}

/// Registers component type `T` as an implementor of the C# interface `I` (a trait object type, e.g.
/// `dyn ITalk`), so `get_components_iface::<dyn ITalk>()` finds it. Called from game/registry.rs.
pub fn register_interface<I: ?Sized + 'static, T: Component + core::marker::Unsize<I>>() {
    fn conv<I: ?Sized + 'static, T: Component + core::marker::Unsize<I>>(s: &CompSlot) -> Option<Gc<I>> {
        Gc::<T>::from_any(&s.any).map(|g| { let d: Gc<I> = g; d })
    }
    IFACES.with(|m| {
        let mut m = m.borrow_mut();
        let e = m.entry(std::any::TypeId::of::<I>()).or_insert_with(|| Box::new(Vec::<fn(&CompSlot) -> Option<Gc<I>>>::new()));
        if let Some(v) = e.downcast_mut::<Vec<fn(&CompSlot) -> Option<Gc<I>>>>() {
            let f: fn(&CompSlot) -> Option<Gc<I>> = conv::<I, T>;
            if !v.iter().any(|x| *x as usize == f as usize) { v.push(f); }
        }
    })
}

/// The slot as interface `I`, if its component type implements it (registered with `register_interface`).
pub fn as_interface<I: ?Sized + 'static>(s: &CompSlot) -> Option<Gc<I>> {
    IFACES.with(|m| {
        let m = m.borrow();
        let v = m.get(&std::any::TypeId::of::<I>())?.downcast_ref::<Vec<fn(&CompSlot) -> Option<Gc<I>>>>()?;
        v.iter().find_map(|f| f(s))
    })
}

impl GameObject {
    /// `GetComponents<IInterface>()` (component order, destroyed ones skipped).
    pub fn get_components_iface<I: ?Sized + 'static>(&self) -> Vec<Gc<I>> {
        self.comps.iter().filter(|s| !s.c.base().destroyed).filter_map(as_interface::<I>).collect()
    }
    /// `GetComponent<IInterface>()`.
    pub fn get_component_iface<I: ?Sized + 'static>(&self) -> Option<Gc<I>> {
        self.comps.iter().filter(|s| !s.c.base().destroyed).find_map(as_interface::<I>)
    }
    /// `GetComponentsInChildren<IInterface>(includeInactive)` (depth first, this object first).
    pub fn get_components_in_children_iface<I: ?Sized + 'static>(&self, include_inactive: bool) -> Vec<Gc<I>> {
        let mut out = Vec::new();
        fn walk<I: ?Sized + 'static>(g: &GameObject, inc: bool, out: &mut Vec<Gc<I>>) {
            if !inc && !g.active_in_hierarchy() { return; }
            out.extend(g.get_components_iface::<I>());
            for c in &g.transform.children { walk(&c.game_object(), inc, out); }
        }
        walk(self, include_inactive, &mut out);
        out
    }
    /// `GetComponentInChildren<IInterface>()` (active objects).
    pub fn get_component_in_children_iface<I: ?Sized + 'static>(&self) -> Option<Gc<I>> {
        self.get_components_in_children_iface::<I>(false).into_iter().next()
    }
    /// `GetComponentInParent<IInterface>()` (this object, then up).
    pub fn get_component_in_parent_iface<I: ?Sized + 'static>(&self) -> Option<Gc<I>> {
        if let Some(c) = self.get_component_iface::<I>() { return Some(c); }
        let mut t = self.transform.parent();
        while let Some(p) = t {
            let g = p.game_object();
            if let Some(c) = g.get_component_iface::<I>() { return Some(c); }
            t = p.parent();
        }
        None
    }
}

/// `FindObjectsOfType<IInterface>()` is not valid C#; this is `FindObjectsOfType<MonoBehaviour>().OfType<I>()`.
pub fn find_objects_iface<I: ?Sized + 'static>() -> Vec<Gc<I>> {
    world().behaviours.clone().iter().filter(|s| !s.c.base().destroyed && s.c.base().game_object().active_in_hierarchy()).filter_map(as_interface::<I>).collect()
}

/// `Object.GetInstanceID()` for any engine object, by address: unique while the object lives, negative
/// like Unity's scene objects (the numbers themselves differ from Unity's).
pub fn instance_id(addr: usize) -> i32 {
    INSTANCE_IDS.with(|m| {
        let mut m = m.borrow_mut();
        if let Some(&i) = m.0.get(&addr) { return i; }
        m.1 -= 2;
        let id = m.1;
        m.0.insert(addr, id);
        id
    })
}
fn forget_instance_id(addr: usize) { INSTANCE_IDS.with(|m| { m.borrow_mut().0.remove(&addr); }) }
impl GameObject {
    /// `gameObject.GetInstanceID()`.
    pub fn get_instance_id(&self) -> i32 { instance_id(self as *const GameObject as usize) }
}

pub fn destroy_now(go: &Gc<GameObject>) {
    if go.destroyed { return; }
    // Unity order: the object's own components get OnDestroy first, then the children it still has are
    // destroyed (a child moved away in OnDestroy survives: BTB2's CustomBossCostumeScript moves the custom
    // face onto the new boss's head that way).
    let mut g = go.clone();
    for s in g.comps.clone() {
        let mut c = s.c.clone();
        if c.base().destroyed { continue; }
        if c.base().enabled_called {
            c.base_mut().enabled_called = false;
            send(&c, "OnDisable", |c| c.on_disable());
        }
        if c.base().awoken { send(&c, "OnDestroy", |c| c.on_destroy()); }
        c.base_mut().destroyed = true;
        stop_coroutines_of(s.c.addr());
        forget_instance_id(s.c.addr());
    }
    for ch in go.transform.children.clone() { destroy_now(&ch.game_object()); }
    g.destroyed = true;
    forget_instance_id(go.addr());
    if let Some(p) = g.transform.parent() {
        let mut p = p;
        let t = g.transform.clone();
        p.children.retain(|c| !Gc::ptr_eq(c, &t));
    }
    let mut w = world();
    w.roots_dirty = true;
}

fn stop_coroutines_of(owner: usize) {
    let mut w = world();
    let ids: Vec<u64> = w.coroutines.iter().chain(w.new_coroutines.iter()).filter(|c| c.owner == owner).map(|c| c.id).collect();
    w.stopped_coroutines.extend(ids);
}

/// `GameObject.Find(name)` (active objects only, like Unity).
/// A name with '/' is a hierarchy path ("HUD_IPHONE/Close Menu Button"): the object's parents must carry the
/// earlier names, and a leading '/' means the first name is a root object (Unity's documented behaviour).
pub fn find(name: &str) -> Option<Gc<GameObject>> {
    if !name.contains('/') {
        return world().objects.iter().find(|g| !g.destroyed && g.name == name && g.active_in_hierarchy()).cloned();
    }
    let rooted = name.starts_with('/');
    let parts: Vec<&str> = name.trim_start_matches('/').split('/').collect();
    let last = *parts.last()?;
    let matches = |g: &Gc<GameObject>| -> bool {
        let mut t = g.transform.parent();
        for want in parts.iter().rev().skip(1) {
            match t {
                Some(p) => {
                    if p.game_object().name != *want { return false; }
                    t = p.parent();
                }
                None => return false,
            }
        }
        !rooted || t.is_none()
    };
    world().objects.iter().find(|g| !g.destroyed && g.name == last && g.active_in_hierarchy() && matches(g)).cloned()
}

/// `GameObject.FindGameObjectsWithTag(tag)`: the active objects with the tag, in creation order.
// PORT: Unity walks its tagged-object lists (order not documented); creation order here.
pub fn find_game_objects_with_tag(tag: &str) -> Vec<Gc<GameObject>> {
    world().objects.iter().filter(|g| !g.destroyed && g.tag == tag && g.active_in_hierarchy()).cloned().collect()
}

/// `GameObject.FindGameObjectWithTag(tag)` / `FindWithTag`: the first of `find_game_objects_with_tag`.
pub fn find_game_object_with_tag(tag: &str) -> Option<Gc<GameObject>> {
    world().objects.iter().find(|g| !g.destroyed && g.tag == tag && g.active_in_hierarchy()).cloned()
}

pub fn find_objects_of_type<T: Component>() -> Vec<Gc<T>> {
    world()
        .behaviours
        .iter()
        // Type first (cheap), then the hierarchy walk only for the matching ones.
        .filter(|s| Gc::<T>::any_is(&s.any) && !s.c.base().destroyed && s.c.base().game_object().active_in_hierarchy())
        .filter_map(|s| Gc::<T>::from_any(&s.any))
        .collect()
}

pub fn root_objects(scene: u32) -> Vec<Gc<GameObject>> {
    world().objects.iter().filter(|g| !g.destroyed && g.scene == scene && g.transform.parent().is_none()).cloned().collect()
}

/// End-of-frame bookkeeping: deferred destroys, dropping dead entries.
pub fn flush_destroyed() {
    run_delayed_destroys();
    loop {
        let (gos, comps) = {
            let mut w = world();
            (std::mem::take(&mut w.to_destroy), std::mem::take(&mut w.comps_to_destroy))
        };
        if gos.is_empty() && comps.is_empty() { break; }
        for s in comps {
            let mut c = s.c.clone();
            if c.base().destroyed { continue; }
            if c.base().enabled_called { c.base_mut().enabled_called = false; send(&c, "OnDisable", |c| c.on_disable()); }
            if c.base().awoken { send(&c, "OnDestroy", |c| c.on_destroy()); }
            c.base_mut().destroyed = true;
            stop_coroutines_of(s.c.addr());
            let mut go = c.base().game_object();
            go.comps.retain(|x| !Gc::ptr_eq(&x.c, &s.c));
        }
        for g in gos { destroy_now(&g); }
    }
    let mut w = world();
    w.objects.retain(|g| !g.destroyed);
    w.behaviours.retain(|s| !s.c.base().destroyed);
    w.pending_start.retain(|s| !s.c.base().destroyed);
    w.pending_awake.retain(|s| !s.c.base().destroyed);
}

/// Start for every component awoken since the last call (Unity runs Start before the first Update).
pub fn run_starts() {
    // Disabled / inactive ones wait for a later round (Start runs when they are first enabled); they must
    // not hold up the others (a loaded scene has many disabled components).
    let mut deferred = Vec::new();
    loop {
        let list = std::mem::take(&mut world().pending_start);
        if list.is_empty() { break; }
        for s in list {
            let mut c = s.c.clone();
            if c.base().destroyed || c.base().started { continue; }
            if !c.base().enabled || !c.base().game_object().active_in_hierarchy() {
                deferred.push(s.clone());
                continue;
            }
            c.base_mut().started = true;
            send(&c, "Start", |c| c.start());
        }
    }
    world().pending_start.extend(deferred);
}

pub fn run_message(msg: u32) {
    let list = world().behaviours.clone();
    for s in &list {
        let c = s.c.clone();
        let b = c.base();
        if b.destroyed || !b.enabled || !b.started || c.messages() & msg == 0 { continue; }
        if !b.game_object().active_in_hierarchy() { continue; }
        match msg {
            MSG_UPDATE => { send(&c, "Update", |c| c.update()); }
            MSG_FIXED => { send(&c, "FixedUpdate", |c| c.fixed_update()); }
            MSG_LATE => { send(&c, "LateUpdate", |c| c.late_update()); }
            _ => {}
        }
    }
}

/// Inside `impl Component for X { component_base!(X); fn update(&mut self) {...} }`: the boilerplate for a
/// struct with a `base: Base` field. Optionally `component_base!(X, MSG_UPDATE | MSG_FIXED)` to list the
/// messages it implements (the loop then skips it for the rest).
#[macro_export]
macro_rules! component_base {
    ($t:ty) => { $crate::component_base!($t, $crate::engine::scene::MSG_ALL); };
    ($t:ty, $msgs:expr) => {
        fn base(&self) -> &$crate::engine::scene::Base { &self.base }
        fn base_mut(&mut self) -> &mut $crate::engine::scene::Base { &mut self.base }
        fn type_name(&self) -> &'static str { stringify!($t) }
        fn messages(&self) -> u32 { $msgs }
    };
}
