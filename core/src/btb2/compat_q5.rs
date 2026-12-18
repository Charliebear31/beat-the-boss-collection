//! Helpers for the q5 batch (BossScript, body parts, wounds, boss menu/custom boss): Unity calls the
//! engine has no direct API for. Adapted from btb1/compat_p3.rs (copied, never imported: BTB1 and BTB2
//! are separate games). Each helper says which Unity call it stands for.

use crate::btb2::assembly_c_sharp::body_part::{BodyPart, BodyPartVirtual};
use crate::btb2::assembly_c_sharp::body_part_head::BodyPartHead;
use crate::btb2::assembly_c_sharp::tk2d_base_sprite::{tk2dBaseSprite, tk2dBaseSpriteVirtual};
use crate::btb2::assembly_c_sharp::tk2d_sprite::{tk2dSprite, tk2dSpriteVirtual};
use crate::btb2::unity_compat as uc;
use crate::engine::assets;
use crate::engine::audio::AudioClip;
use crate::engine::coroutine;
use crate::engine::physics::{Collider, ConfigurableJoint, Rigidbody};
use crate::engine::scene::{self, Base, CompSlot, GameObject, Transform};
use crate::engine::{Gc, Quat, Vec3, Vec4};
use std::future::Future;

// ---------------------------------------------------------------- Unity null / lifetime

/// Unity `go != null` (destroyed objects compare equal to null).
pub fn alive(go: &Option<Gc<GameObject>>) -> bool {
    match go { Some(g) => !g.destroyed, None => false }
}

/// Unity `x != null` for any component reference.
pub fn comp_alive<T: ?Sized + crate::engine::scene::Component>(c: &Option<Gc<T>>) -> bool {
    match c { Some(c) => !c.base().is_destroyed(), None => false }
}

/// Unity `bodyPart != null` for a BodyPart reference (BodyPart or BodyPartHead).
pub fn bp_alive<B: BodyPartVirtual + ?Sized>(b: &Option<Gc<B>>) -> bool {
    match b { Some(b) => !b.body_part().base.is_destroyed(), None => false }
}

/// `Object.Destroy(go)` (Unity ignores null and already destroyed objects).
pub fn destroy(go: &Option<Gc<GameObject>>) {
    if let Some(g) = go { if !g.destroyed { scene::destroy(g); } }
}

/// Unity `(bool)go` / implicit bool of an Object.
pub fn truthy(go: &Option<Gc<GameObject>>) -> bool { alive(go) }

/// Same object (C# reference `==` for GameObjects; null == null).
pub fn same_go(a: &Option<Gc<GameObject>>, b: &Option<Gc<GameObject>>) -> bool {
    match (a, b) {
        (None, None) => true,
        (Some(a), Some(b)) => Gc::ptr_eq(a, b),
        // Unity: a destroyed object equals null.
        (Some(a), None) => a.destroyed,
        (None, Some(b)) => b.destroyed,
    }
}

// ---------------------------------------------------------------- singletons

/// `GameModel.instance` (NullReferenceException in C# when null).
pub fn gm() -> Gc<crate::btb2::assembly_c_sharp::game_model::GameModel> {
    crate::btb2::assembly_c_sharp::game_model::GameModel::instance().expect("GameModel.instance is null")
}

/// `GameModel.instance.playerInfo`.
pub fn player_info() -> Gc<crate::btb2::assembly_c_sharp::player_info::PlayerInfo> {
    gm().player_info().expect("GameModel.instance.playerInfo is null")
}

/// `GameModel.instance.serverVars`.
pub fn server_vars() -> Gc<crate::btb2::assembly_c_sharp::server_vars::ServerVars> {
    gm().server_vars().expect("GameModel.instance.serverVars is null")
}

/// `PlayScene.instance`.
pub fn ps() -> Gc<crate::btb2::assembly_c_sharp::play_scene::PlayScene> {
    crate::btb2::assembly_c_sharp::play_scene::PlayScene::instance().expect("PlayScene.instance is null")
}

/// `PlayScene.instance.mainCameraScript`.
pub fn main_camera_script() -> Gc<crate::btb2::assembly_c_sharp::camera_script::CameraScript> {
    ps().main_camera_script.clone().expect("PlayScene.instance.mainCameraScript is null")
}

/// `GHTool.hud.GetComponent<HUD>()`.
pub fn hud() -> Gc<crate::btb2::assembly_c_sharp::hud::HUD> {
    crate::btb2::assembly_c_sharp::gh_tool::GHTool::hud().expect("GHTool.hud is null")
        .get_component::<crate::btb2::assembly_c_sharp::hud::HUD>().expect("GHTool.hud has no HUD")
}

/// `sprite.gameObject` for a tk2d sprite reference.
pub fn sp_go<S: tk2dBaseSpriteVirtual + ?Sized>(s: &Gc<S>) -> Gc<GameObject> { s.tk2d_base_sprite().base.game_object() }

/// `sprite.transform` for a tk2d sprite reference.
pub fn sp_t<S: tk2dBaseSpriteVirtual + ?Sized>(s: &Gc<S>) -> Gc<Transform> { s.tk2d_base_sprite().base.transform() }

/// `collider.isTrigger = v`.
pub fn set_trigger(c: &Gc<Collider>, v: bool) { c.m().is_trigger = v; }

/// `Object.Destroy(component)` (null ignored).
pub fn destroy_comp<T: crate::engine::scene::Component>(c: &Option<Gc<T>>) {
    if let Some(c) = c { if !c.base().is_destroyed() { scene::destroy_component(&CompSlot::of(c)); } }
}

/// `this` (a BossScript or subclass) as a `BossScript` reference: the BossScript component of its own
/// GameObject (a boss object carries exactly one).
pub fn boss_dyn<B: crate::btb2::assembly_c_sharp::boss_script::BossScriptVirtual + ?Sized>(b: &Gc<B>) -> Gc<dyn crate::btb2::assembly_c_sharp::boss_script::BossScriptVirtual> {
    let go = b.boss_script().base.game_object();
    let me = b.boss_script() as *const _ as usize;
    go.comps.iter().filter_map(|s| crate::btb2::assembly_c_sharp::boss_script::BossScript::dyn_from_slot(s))
        .find(|d| d.boss_script() as *const _ as usize == me)
        .expect("BossScript not on its own GameObject")
}

/// `this` (a BodyPart or BodyPartHead) as a `BodyPart` reference: the matching component on its GameObject.
pub fn bp_dyn<B: BodyPartVirtual + ?Sized>(b: &Gc<B>) -> Gc<dyn BodyPartVirtual> {
    let go = b.body_part().base.game_object();
    let me = b.body_part() as *const _ as usize;
    go.comps.iter().filter_map(|s| BodyPart::dyn_from_slot(s))
        .find(|d| d.body_part() as *const _ as usize == me)
        .expect("BodyPart not on its own GameObject")
}

/// Unity `bossScript != null` for a BossScript reference.
pub fn boss_alive<B: crate::btb2::assembly_c_sharp::boss_script::BossScriptVirtual + ?Sized>(b: &Option<Gc<B>>) -> bool {
    match b { Some(b) => !b.boss_script().base.is_destroyed(), None => false }
}

// ---------------------------------------------------------------- delegates
// PORT: C# multicast delegates. Rust closures have no invocation list, so a combined delegate keeps its
// parts here (by the combined Rc's address) for `Delegate.Remove`, and `new D(obj.Method)` is the same Rc
// every time for one (object, method) so Remove can find it (C# compares target + method).
// Same scheme as btb1's compat_p6 (copied, not imported).

thread_local! {
    /// Combined delegate address -> (Weak of that combined delegate, its parts). The Weak tells a live entry
    /// from a stale one whose address a new delegate now reuses.
    static Q5_MULTICAST: std::cell::RefCell<std::collections::HashMap<usize, (std::rc::Rc<dyn std::any::Any>, Vec<std::rc::Rc<dyn std::any::Any>>)>> = std::cell::RefCell::new(std::collections::HashMap::new());
    static Q5_METHODS: std::cell::RefCell<std::collections::HashMap<(usize, &'static str), std::rc::Rc<dyn std::any::Any>>> = std::cell::RefCell::new(std::collections::HashMap::new());
}

fn q5_rc_addr<A>(r: &std::rc::Rc<dyn Fn(A)>) -> usize { std::rc::Rc::as_ptr(r) as *const u8 as usize }

/// `new D(owner.Method)`: one delegate object per (owner, method) so `Delegate.Remove` matches it.
pub fn method_delegate<A: 'static>(owner: usize, method: &'static str, make: impl FnOnce() -> std::rc::Rc<dyn Fn(A)>) -> std::rc::Rc<dyn Fn(A)> {
    if let Some(d) = Q5_METHODS.with(|m| m.borrow().get(&(owner, method)).cloned()) {
        if let Ok(d) = d.downcast::<std::rc::Rc<dyn Fn(A)>>() { return (*d).clone(); }
    }
    let d = make();
    Q5_METHODS.with(|m| m.borrow_mut().insert((owner, method), std::rc::Rc::new(d.clone()) as std::rc::Rc<dyn std::any::Any>));
    d
}

fn q5_parts<A: Clone + 'static>(d: &Option<std::rc::Rc<dyn Fn(A)>>) -> Vec<std::rc::Rc<dyn Fn(A)>> {
    let Some(d) = d else { return Vec::new() };
    let addr = q5_rc_addr(d);
    let stored = Q5_MULTICAST.with(|m| m.borrow().get(&addr).cloned());
    if let Some((w, v)) = stored {
        let live = w.downcast_ref::<std::rc::Weak<dyn Fn(A)>>()
            .and_then(|w| w.upgrade())
            .map_or(false, |r| q5_rc_addr(&r) == addr);
        if live {
            return v.into_iter().filter_map(|p| p.downcast::<std::rc::Rc<dyn Fn(A)>>().ok().map(|x| (*x).clone())).collect();
        }
        // Stale entry: the combined delegate it described is gone and `d` only reuses its address.
        Q5_MULTICAST.with(|m| { m.borrow_mut().remove(&addr); });
    }
    vec![d.clone()]
}

fn q5_from_parts<A: Clone + 'static>(parts: Vec<std::rc::Rc<dyn Fn(A)>>) -> Option<std::rc::Rc<dyn Fn(A)>> {
    match parts.len() {
        0 => None,
        1 => Some(parts[0].clone()),
        _ => {
            let list = parts.clone();
            let d: std::rc::Rc<dyn Fn(A)> = std::rc::Rc::new(move |a: A| { for p in &list { p(a.clone()); } });
            let stored: Vec<std::rc::Rc<dyn std::any::Any>> = parts.into_iter().map(|p| std::rc::Rc::new(p) as std::rc::Rc<dyn std::any::Any>).collect();
            let weak: std::rc::Rc<dyn std::any::Any> = std::rc::Rc::new(std::rc::Rc::downgrade(&d));
            Q5_MULTICAST.with(|m| {
                let mut m = m.borrow_mut();
                // Drop entries (of this delegate type) whose combined delegate is gone: they only keep their parts alive.
                m.retain(|_, (w, _)| !w.downcast_ref::<std::rc::Weak<dyn Fn(A)>>().map_or(false, |w| w.strong_count() == 0));
                m.insert(q5_rc_addr(&d), (weak, stored));
            });
            Some(d)
        }
    }
}

/// `Delegate.Combine(a, b)` for one-argument delegates.
pub fn delegate_combine<A: Clone + 'static>(a: Option<std::rc::Rc<dyn Fn(A)>>, b: Option<std::rc::Rc<dyn Fn(A)>>) -> Option<std::rc::Rc<dyn Fn(A)>> {
    let mut parts = q5_parts(&a);
    parts.extend(q5_parts(&b));
    q5_from_parts(parts)
}

/// `Delegate.Remove(a, b)`: removes the last occurrence of b's invocation list from a's.
pub fn delegate_remove<A: Clone + 'static>(a: Option<std::rc::Rc<dyn Fn(A)>>, b: Option<std::rc::Rc<dyn Fn(A)>>) -> Option<std::rc::Rc<dyn Fn(A)>> {
    let mut parts = q5_parts(&a);
    let rem = q5_parts(&b);
    if rem.is_empty() { return a; }
    let n = rem.len();
    if parts.len() >= n {
        let mut i = parts.len() - n + 1;
        while i > 0 {
            i -= 1;
            if (0..n).all(|k| q5_rc_addr(&parts[i + k]) == q5_rc_addr(&rem[k])) {
                parts.drain(i..i + n);
                return q5_from_parts(parts);
            }
        }
    }
    a
}

// ---------------------------------------------------------------- textures / files

/// `go.renderer.material.mainTexture = t` (MeshRenderer: the per-renderer material copy).
pub fn set_renderer_main_texture(go: &Gc<GameObject>, t: Option<Gc<crate::engine::render::Texture>>) {
    match go.get_component::<crate::engine::render::MeshRenderer>() {
        Some(r) => { let m = r.m().material(); m.m().set_main_texture(t); }
        None => crate::warn!("compat_q5: {} has no MeshRenderer", go.name),
    }
}

/// `System.IO.File.Exists(path)` (the save folder is mounted; the custom boss face is saved there).
pub fn file_exists(path: &str) -> bool { std::path::Path::new(path).is_file() }

/// Unity `transform != null` (a Transform dies with its GameObject).
pub fn t_alive(t: &Option<Gc<Transform>>) -> bool { t.as_ref().map_or(false, |t| !t.game_object().destroyed) }

/// `Screen.height` (pixels).
pub fn screen_height() -> i32 { crate::engine::render::screen_size().1 as i32 }
/// `Screen.width` (pixels).
pub fn screen_width() -> i32 { crate::engine::render::screen_size().0 as i32 }

/// ENGINE-GAP: `Resources.UnloadUnusedAssets()`. The engine frees assets by reference count; nothing to do.
pub fn unload_unused_assets() {}

// ---------------------------------------------------------------- TouchScreenKeyboard
// engine/touch_keyboard.rs: the host's software keyboard (PC: typed text; Wii U: swkbd), as UIManager uses.

/// `TouchScreenKeyboard.Open(text, type, autocorrection, multiline, secure, alert, placeholder)`.
pub fn touch_screen_keyboard_open(text: &str, kind: uc::TouchScreenKeyboardType, autocorrection: bool, multiline: bool, secure: bool, alert: bool, placeholder: &str) -> Option<Gc<uc::TouchScreenKeyboard>> {
    Some(uc::TouchScreenKeyboard::open(text, kind as i32, autocorrection, multiline, secure, alert, placeholder))
}
/// `keyboard.done`.
pub fn keyboard_done(k: &Gc<uc::TouchScreenKeyboard>) -> bool { k.done }
/// `keyboard.wasCanceled`.
pub fn keyboard_was_canceled(k: &Gc<uc::TouchScreenKeyboard>) -> bool { k.was_canceled }
/// `keyboard.text`.
pub fn keyboard_text(k: &Gc<uc::TouchScreenKeyboard>) -> String { k.text.clone() }

// ---------------------------------------------------------------- body parts

/// `bodyPart` (NullReferenceException in C# when null): the reference.
pub fn bp<B: ?Sized>(b: &Option<Gc<B>>) -> Gc<B> { b.clone().expect("BodyPart is null") }

/// `bodyPart.gameObject`.
pub fn bp_go<B: BodyPartVirtual + ?Sized>(b: &Option<Gc<B>>) -> Gc<GameObject> {
    b.as_ref().expect("BodyPart is null").body_part().base.game_object()
}

/// `bodyPart.transform`.
pub fn bp_t<B: BodyPartVirtual + ?Sized>(b: &Option<Gc<B>>) -> Gc<Transform> {
    b.as_ref().expect("BodyPart is null").body_part().base.transform()
}

/// `head` (a BodyPartHead) used as a `BodyPart`.
pub fn head_bp(h: &Option<Gc<BodyPartHead>>) -> Option<Gc<dyn BodyPartVirtual>> {
    h.clone().map(|h| h as Gc<dyn BodyPartVirtual>)
}

/// `bodyPart.rigidbody` (Unity 4 shortcut property). NullReferenceException in C# if missing.
pub fn bp_rb<B: BodyPartVirtual + ?Sized>(b: &Option<Gc<B>>) -> Gc<Rigidbody> {
    rigidbody(&bp_go(b)).expect("bodyPart.rigidbody is null")
}

/// `bodyPart.collider` (Unity 4 shortcut property).
pub fn bp_collider<B: BodyPartVirtual + ?Sized>(b: &Option<Gc<B>>) -> Gc<Collider> {
    collider(&bp_go(b)).expect("bodyPart.collider is null")
}

/// `bodyPart.GetComponent<ConfigurableJoint>()`.
pub fn bp_cfg_joint<B: BodyPartVirtual + ?Sized>(b: &Option<Gc<B>>) -> Option<Gc<ConfigurableJoint>> {
    bp_go(b).get_component::<ConfigurableJoint>()
}

/// `go.GetComponent<BodyPart>()` (BodyPart or BodyPartHead).
pub fn body_part_of(go: &Gc<GameObject>) -> Option<Gc<dyn BodyPartVirtual>> {
    get_comp_dyn(go, BodyPart::dyn_from_slot)
}

/// Same body part object (C# reference `==`).
pub fn same_bp<A: ?Sized, B: ?Sized>(a: &Option<Gc<A>>, b: &Option<Gc<B>>) -> bool {
    match (a, b) {
        (None, None) => true,
        (Some(a), Some(b)) => a.addr() == b.addr(),
        _ => false,
    }
}

// ---------------------------------------------------------------- components

/// `GetComponent<T>()` for a polymorphic base: first live component `conv` accepts.
pub fn get_comp_dyn<D: ?Sized>(go: &Gc<GameObject>, conv: fn(&CompSlot) -> Option<Gc<D>>) -> Option<Gc<D>> {
    go.comps.iter().filter(|s| !s.c.base().destroyed).find_map(|s| conv(s))
}

/// `GetComponentsInChildren<T>()` for a polymorphic base (active objects only, depth first).
pub fn get_comps_in_children_dyn<D: ?Sized>(go: &Gc<GameObject>, include_inactive: bool, conv: fn(&CompSlot) -> Option<Gc<D>>) -> Vec<Gc<D>> {
    let mut out = Vec::new();
    fn walk<D: ?Sized>(g: &Gc<GameObject>, inc: bool, conv: fn(&CompSlot) -> Option<Gc<D>>, out: &mut Vec<Gc<D>>) {
        if !inc && !g.active_in_hierarchy() { return; }
        for s in g.comps.iter().filter(|s| !s.c.base().destroyed) { if let Some(c) = conv(s) { out.push(c); } }
        for ch in g.transform.children.clone() { walk(&ch.game_object(), inc, conv, out); }
    }
    walk(go, include_inactive, conv, &mut out);
    out
}

/// `GetComponentsInChildren<T>()` for a sealed component type (active objects only).
pub fn get_comps_in_children<T: crate::engine::scene::Component>(go: &Gc<GameObject>) -> Vec<Gc<T>> {
    go.get_components_in_children::<T>(false)
}

/// `go.rigidbody` (Unity 4 shortcut property; null if none).
pub fn rigidbody(go: &Gc<GameObject>) -> Option<Gc<Rigidbody>> { go.get_component::<Rigidbody>() }

/// `go.collider` (Unity 4 shortcut property; null if none).
pub fn collider(go: &Gc<GameObject>) -> Option<Gc<Collider>> { go.get_component::<Collider>() }

/// `go.GetComponent<tk2dSprite>()` (tk2dSprite or a subclass).
pub fn tk2d_sprite(go: &Gc<GameObject>) -> Option<Gc<dyn tk2dSpriteVirtual>> {
    get_comp_dyn(go, tk2dSprite::dyn_from_slot)
}

/// `go.GetComponent<tk2dBaseSprite>()`.
pub fn tk2d_base_sprite(go: &Gc<GameObject>) -> Option<Gc<dyn tk2dBaseSpriteVirtual>> {
    get_comp_dyn(go, tk2dBaseSprite::dyn_from_slot)
}

/// `sprite.color` (NullReferenceException in C# when null).
pub fn sprite_color(s: &Option<Gc<dyn tk2dSpriteVirtual>>) -> Vec4 {
    tk2dBaseSprite::color(s.as_ref().expect("tk2dSprite is null"))
}

/// `sprite.color = c`.
pub fn set_sprite_color(s: &Option<Gc<dyn tk2dSpriteVirtual>>, c: Vec4) {
    tk2dBaseSprite::set_color(s.as_ref().expect("tk2dSprite is null"), c)
}

/// `go.renderer` (Unity 4): the first Renderer component of the object, as its slot.
pub fn renderer_slot(go: &Gc<GameObject>) -> Option<CompSlot> {
    use crate::engine::lines::LineRenderer;
    use crate::engine::particles::ParticleSystemRenderer;
    use crate::engine::render::MeshRenderer;
    use crate::engine::skinning::SkinnedMeshRenderer;
    go.comps.iter().filter(|s| !s.c.base().destroyed).find(|s| {
        Gc::<MeshRenderer>::from_any(&s.any).is_some()
            || Gc::<SkinnedMeshRenderer>::from_any(&s.any).is_some()
            || Gc::<ParticleSystemRenderer>::from_any(&s.any).is_some()
            || Gc::<LineRenderer>::from_any(&s.any).is_some()
    }).cloned()
}

/// `go.renderer.enabled = v` (NullReferenceException in C# if there is no renderer: logged here).
pub fn set_renderer_enabled(go: &Gc<GameObject>, v: bool) {
    match renderer_slot(go) {
        Some(s) => scene::set_enabled(&s.c, v),
        None => crate::warn!("compat_q5: {} has no renderer", go.name),
    }
}

/// `collider.enabled`.
pub fn collider_enabled(c: &Gc<Collider>) -> bool { c.base.enabled }

// ---------------------------------------------------------------- resources / instantiate

/// `Resources.Load(path) as GameObject`: the prefab asset under any Resources folder.
pub fn resources_load_go(path: &str) -> Option<Gc<GameObject>> {
    for e in assets::resources_find(path) {
        if assets::entry_kind(e) != assets::KIND_OBJECTS { continue; }
        if let Some(a) = uc::prefab_asset(e) {
            if let Some(r) = a.loaded.roots.first() { return Some(r.clone()); }
        }
    }
    None
}

/// `Resources.Load(path) as AudioClip`.
pub fn resources_load_clip(path: &str) -> Option<Gc<AudioClip>> {
    for e in assets::resources_find(path) {
        if assets::entry_kind(e) != assets::KIND_AUDIO { continue; }
        if let Some(c) = assets::engine_clip(e) { return Some(c); }
    }
    None
}

/// `Object.Instantiate(go)`: prefab assets load a fresh copy, live objects are cloned.
/// C# `Instantiate(null)` throws; here a null source gives null.
pub fn instantiate(go: &Option<Gc<GameObject>>) -> Option<Gc<GameObject>> {
    let go = go.as_ref()?;
    if uc::prefab_of(go.addr()).is_some() { return uc::instantiate(go); }
    Some(scene::instantiate_live(go, None, None, false).0)
}

/// `Object.Instantiate(go, pos, rot)`.
pub fn instantiate_at(go: &Option<Gc<GameObject>>, pos: Vec3, rot: Quat) -> Option<Gc<GameObject>> {
    let go = go.as_ref()?;
    if uc::prefab_of(go.addr()).is_some() { return uc::instantiate_at(go, pos, rot, None); }
    Some(scene::instantiate_live(go, None, Some((pos, rot)), false).0)
}

// ---------------------------------------------------------------- transform

/// `transform.parent = p` (Unity keeps the world position).
pub fn set_parent(t: &Gc<Transform>, p: Option<&Gc<Transform>>) { scene::set_parent(t, p, true); }

/// `transform.RotateAround(point, axis, angle)` (degrees, world space).
pub fn rotate_around(t: &Gc<Transform>, point: Vec3, axis: Vec3, angle: f32) {
    let q = crate::engine::umath3::angle_axis(angle, axis);
    let pos = t.position();
    let rot = t.rotation();
    t.m().set_position(point + q * (pos - point));
    t.m().set_rotation(q * rot);
}

/// `Quaternion.AngleAxis(angle, axis)` (degrees).
pub fn angle_axis(angle: f32, axis: Vec3) -> Quat { crate::engine::umath3::angle_axis(angle, axis) }

/// `Quaternion.Euler(x, y, z)` (degrees).
pub fn euler(x: f32, y: f32, z: f32) -> Quat { crate::engine::umath3::euler(Vec3::new(x, y, z)) }

/// ENGINE-GAP: `DateTime.Now`. The engine has no wall clock; the real time since startup (in .NET
/// ticks of 100 ns) is the closest: only differences of two `Now` values are ever used.
pub fn date_time_now() -> uc::DateTime {
    uc::DateTime { ticks: (crate::engine::time::realtime_since_startup() as f64 * 1.0e7) as i64 }
}

/// `(a - b).TotalSeconds` for two DateTimes.
pub fn total_seconds_between(a: uc::DateTime, b: uc::DateTime) -> f64 { (a.ticks - b.ticks) as f64 / 1.0e7 }

/// `double.ToString("#.#")`: one decimal at most, no trailing ".0", no leading "0" (".5"), "" for 0.
pub fn fmt_hash_dot_hash(v: f64) -> String {
    let r = (v * 10.0).round() / 10.0;
    let mut s = if r.fract() == 0.0 { format!("{}", r as i64) } else { format!("{:.1}", r) };
    if s.starts_with("0.") { s.remove(0); } else if s.starts_with("-0.") { s.remove(1); }
    if s == "0" { s.clear(); }
    s
}

/// `quaternion.eulerAngles.z` (Unity: degrees in [0, 360)).
pub fn euler_z(q: Quat) -> f32 { crate::engine::umath3::euler_angles(q).z }

// ---------------------------------------------------------------- coroutines

/// `StartCoroutine("Name", ...)`: a coroutine that `StopCoroutine("Name")` can stop.
pub fn start_named(owner: &Base, name: &'static str, fut: impl Future<Output = ()> + 'static) {
    coroutine::start_coroutine_named(owner, name, fut);
}

/// `StopCoroutine("Name")`: stops every coroutine started by that name on this behaviour.
pub fn stop_named(owner: &Base, name: &'static str) { coroutine::stop_coroutine_named(owner, name); }

/// `StartCoroutine(X())`.
pub fn start(owner: &Base, fut: impl Future<Output = ()> + 'static) { coroutine::start_coroutine(owner, fut); }

// ---------------------------------------------------------------- values / strings

/// Unity `Color ==` / `Vector4 ==` (squared distance below 1e-10).
pub fn color_eq(a: Vec4, b: Vec4) -> bool { (a - b).length_squared() < 9.999_999_4e-11 }

/// Unity `Vector3 ==`.
pub fn v3_eq(a: Vec3, b: Vec3) -> bool { (a - b).length_squared() < 9.999_999_4e-11 }

/// Boxes a float for `StartCoroutine("Name", (object)value)`.
pub fn f32_obj(v: f32) -> uc::Object { Some(std::rc::Rc::new(v) as std::rc::Rc<dyn std::any::Any>) }
/// Unboxes `(float)obj` (InvalidCastException in C# if the object is not a float).
pub fn obj_f32(o: &uc::Object) -> f32 { *o.as_ref().and_then(|r| r.downcast_ref::<f32>()).expect("(float) cast of object") }

/// `(int)f` (C# truncation toward zero, saturating like the CLR on wasm).
pub fn f2i(f: f32) -> i32 { crate::engine::clr::f32_to_i32(f) }

/// PORT: `GHTool.GetEnum(typeof(E), name)` (`Enum.IsDefined` + `Enum.Parse`, null if not a member).
/// The generic GHTool port gets a `uc::Type` it cannot turn into a Rust enum, so the lookup is done here
/// by the enum's member names (the Rust variants keep the C# names; Debug prints them).
pub fn enum_by_name<E: std::fmt::Debug + Copy>(name: &str, from_i32: fn(i32) -> E) -> Option<E> {
    let mut i = 0;
    while i < 4096 {
        let e = from_i32(i);
        if format!("{:?}", e) == name { return Some(e); }
        i += 1;
    }
    None
}

/// `Enum.GetNames(typeof(E)).Length` for a 0-based contiguous enum.
pub fn enum_len<E: PartialEq + Default + Copy>(from_i32: fn(i32) -> E) -> usize {
    let mut n = 1;
    while from_i32(n as i32) != E::default() { n += 1; }
    n
}

/// `Debug.Log` / `MonoBehaviour.print`.
pub fn log(s: &str) { crate::info!("{s}"); }
/// `Debug.LogWarning`.
pub fn log_warning(s: &str) { crate::warn!("{s}"); }
/// `Debug.LogError`.
pub fn log_error(s: &str) { crate::warn!("{s}"); }
