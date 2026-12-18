//! Helpers for job p10 (misc game behaviours): small Unity/C# idioms the ported files share that neither the
//! engine nor unity_compat provides.

use crate::btb1::assembly_c_sharp::anim_params::AnimParams;
use crate::btb1::assembly_c_sharp::ez_animation::{EZAnimationVirtual, EZAnimation_ANIM_TYPE, EZAnimation_CompletionDelegate};
use crate::btb1::assembly_c_sharp::ez_animator::EZAnimator;
use crate::btb1::unity_compat as uc;
use crate::engine::scene::{GameObject, Transform};
use crate::engine::{Gc, Vec3};
use std::rc::Rc;

/// `(T)EZAnimator.instance.GetAnimation(type)`.
pub fn get_anim<T: 'static>(ty: EZAnimation_ANIM_TYPE) -> Option<Gc<T>> {
    let a = EZAnimator::instance().expect("EZAnimator.instance").get_animation(ty)?;
    Gc::<T>::from_any(&a.into_any_rc())
}

/// `EZAnimator.instance.AddAnimation(this)`.
pub fn add_anim<T: EZAnimationVirtual>(this: &Gc<T>) {
    let d: Gc<dyn EZAnimationVirtual> = this.clone();
    EZAnimator::instance().expect("EZAnimator.instance").add_animation(Some(d));
}

/// `EZAnimator.instance.Stop(subject, type, end)`.
pub fn ez_stop(subject: uc::Object, ty: EZAnimation_ANIM_TYPE, end: bool) {
    EZAnimator::instance().expect("EZAnimator.instance").stop_2(subject, ty, end);
}

/// `parms.transition.OnAnimEnd` as a CompletionDelegate.
pub fn on_anim_end_del(parms: &Gc<AnimParams>) -> EZAnimation_CompletionDelegate {
    let t = parms.transition().expect("AnimParams.transition");
    Some(Rc::new(move |a: Option<Gc<dyn EZAnimationVirtual>>| t.on_anim_end(a)))
}

/// A Unity object reference as C# `object`.
pub fn as_object<T: 'static>(g: &Option<Gc<T>>) -> uc::Object { g.clone().map(|g| g.into_any()) }

/// Calls an EZ Interpolator delegate (C# throws on a null delegate).
pub fn interp(f: &crate::btb1::assembly_c_sharp::ez_animation::EZAnimation_Interpolator, t: f32, s: f32, d: f32, dur: f32) -> f32 {
    (f.as_ref().expect("Interpolator"))(t, s, d, dur)
}

/// `transform.localEulerAngles` (get).
pub fn local_euler_angles(t: &Gc<Transform>) -> Vec3 { crate::engine::umath3::euler_angles(t.local_rotation) }
/// `transform.localEulerAngles = v`.
pub fn set_local_euler_angles(t: &Gc<Transform>, v: Vec3) { t.m().local_rotation = crate::engine::umath3::euler(v); }
/// `transform.eulerAngles` (get).
pub fn euler_angles(t: &Gc<Transform>) -> Vec3 { crate::engine::umath3::euler_angles(t.rotation()) }
/// `transform.eulerAngles = v`.
pub fn set_euler_angles(t: &Gc<Transform>, v: Vec3) { t.m().set_rotation(crate::engine::umath3::euler(v)); }

/// `transform.BroadcastMessage(name, SendMessageOptions.DontRequireReceiver)` (no argument; engine/messages.rs,
/// receivers registered in btb1/messages.rs).
pub fn broadcast_message(t: &Gc<Transform>, name: &str) {
    use crate::engine::messages::{broadcast_message, SendMessageOptions};
    broadcast_message(&t.game_object(), name, None, SendMessageOptions::DontRequireReceiver);
}

/// C# `obj == null` for a Unity object reference (destroyed objects compare equal to null).
pub fn go_null(g: &Option<Gc<GameObject>>) -> bool {
    match g { None => true, Some(g) => g.destroyed_flag() }
}

/// C# `comp == null` for a component reference (destroyed components compare equal to null).
pub fn comp_null<T: crate::engine::scene::Component>(c: &Option<Gc<T>>) -> bool {
    match c { None => true, Some(c) => c.base().is_destroyed() }
}

/// C# `trans == null` for a Transform reference (Unity: true once its GameObject is destroyed).
pub fn trans_null(t: &Option<Gc<Transform>>) -> bool {
    match t { None => true, Some(t) => match t.game_object.upgrade() { None => true, Some(g) => g.destroyed_flag() } }
}

/// The Transform reference when C# `trans != null` holds (not destroyed), else None.
pub fn live_trans(t: &Option<Gc<Transform>>) -> Option<Gc<Transform>> {
    if trans_null(t) { None } else { t.clone() }
}

/// The component reference when C# `comp != null` holds (not destroyed), else None.
pub fn live_comp<T: crate::engine::scene::Component>(c: &Option<Gc<T>>) -> Option<Gc<T>> {
    if comp_null(c) { None } else { c.clone() }
}

/// C# `sprite == null` for a SpriteRoot reference.
pub fn sprite_null(c: &Option<Gc<dyn crate::btb1::assembly_c_sharp::sprite_root::SpriteRootVirtual>>) -> bool {
    match c { None => true, Some(c) => c.sprite_root().base.is_destroyed() }
}

/// `(SpriteRoot)go.GetComponent(typeof(SpriteRoot))`: any SpriteRoot subclass. Needs registry.rs to register
/// every SpriteRoot subclass with `register_interface::<dyn SpriteRootVirtual, T>()`.
pub fn get_sprite_root(go: &Gc<GameObject>) -> Option<Gc<dyn crate::btb1::assembly_c_sharp::sprite_root::SpriteRootVirtual>> {
    go.get_component_iface::<dyn crate::btb1::assembly_c_sharp::sprite_root::SpriteRootVirtual>()
}

/// `audio.volume = v` (Unity clamps the volume to 0..1).
pub fn set_volume(a: &Gc<crate::engine::audio::AudioSource>, v: f32) { a.m().volume = v.clamp(0.0, 1.0); }

/// `go.renderer != null` (MeshRenderer or SkinnedMeshRenderer, the renderers BTB1's objects carry).
pub fn has_renderer(go: &Gc<GameObject>) -> bool {
    go.get_component::<crate::engine::render::MeshRenderer>().is_some() || go.get_component::<crate::engine::skinning::SkinnedMeshRenderer>().is_some()
}

/// `go.renderer.material`: the renderer's own copy of its material, made on first access and kept (engine
/// RendererRef::material / Material::instance_for). None when the object has no renderer.
pub fn renderer_material(go: &Gc<GameObject>) -> Option<Gc<crate::engine::render::Material>> {
    crate::engine::generic::RendererRef::of(go).and_then(|r| r.material())
}

/// `go.renderer.enabled = v`.
pub fn set_renderer_enabled(go: &Gc<GameObject>, v: bool) {
    use crate::engine::render::MeshRenderer;
    use crate::engine::scene::CompSlot;
    if let Some(r) = go.get_component::<MeshRenderer>() { crate::engine::scene::set_enabled(&CompSlot::of(&r).c, v); return; }
    if let Some(r) = go.get_component::<crate::engine::skinning::SkinnedMeshRenderer>() { crate::engine::scene::set_enabled(&CompSlot::of(&r).c, v); }
}

/// `go.renderer.enabled` (get).
pub fn renderer_enabled(go: &Gc<GameObject>) -> bool {
    use crate::engine::render::MeshRenderer;
    if let Some(r) = go.get_component::<MeshRenderer>() { return r.base.enabled; }
    if let Some(r) = go.get_component::<crate::engine::skinning::SkinnedMeshRenderer>() { return r.base.enabled; }
    panic!("MissingComponentException: no renderer on '{}'", go.name)
}

/// Extension: GameObject destroyed check (the field is crate-private in scene.rs, readable here).
pub trait GoDestroyed {
    fn destroyed_flag(&self) -> bool;
}
impl GoDestroyed for GameObject {
    fn destroyed_flag(&self) -> bool { self.destroyed }
}

/// `Resources.Load(path) as GameObject` (the prefab asset's root).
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

/// `Convert.ToInt32(string)` / `int.Parse`: optional surrounding whitespace and sign; throws on bad input.
pub fn convert_to_int32(s: &str) -> i32 {
    s.trim().parse::<i32>().unwrap_or_else(|_| panic!("FormatException: Input string was not in a correct format ('{s}')"))
}

// ---- `base.X()` from a WeaponScript subclass override (ProjectileScript). The WeaponScript bodies live as trait
// default methods in weapon_script.rs (job p3), which an override cannot call; p3 adds `WeaponScript::base_*`
// for this. Until the merge these are line-by-line ports of the same C# blocks; afterwards they can forward
// to `WeaponScript::base_*`.
use crate::btb1::assembly_c_sharp::weapon_script::{WeaponScript, WeaponScriptVirtual};

fn boss_ref() -> Option<Gc<crate::btb1::assembly_c_sharp::boss_controller::BossController>> {
    let gc = crate::btb1::assembly_c_sharp::game_controller::GameController::instance()?;
    let b = gc.current_boss_ref.clone();
    if comp_null(&b) { None } else { b }
}

/// WeaponScript.Reset(): `{ }`.
pub fn ws_base_reset<T: WeaponScriptVirtual + ?Sized>(this: Gc<T>) { let _ = this; }

/// WeaponScript.Awake(): `if (GameController.instance != null && currentBossRef != null) { bossHead = ..head; bossBody = ..body; }`.
pub fn ws_base_awake<T: WeaponScriptVirtual + ?Sized>(this: Gc<T>) {
    use crate::btb1::assembly_c_sharp::body_part::BodyPartVirtual;
    if let Some(b) = boss_ref() {
        let s = this.m().weapon_script_mut();
        s.boss_head = b.head.clone().map(|h| h as Gc<dyn BodyPartVirtual>);
        s.boss_body = b.body.clone();
    }
}

/// WeaponScript.Start(): auto-destroy coroutine, name = weaponType, SetRandomImage, explosion prefab, boss refs.
pub fn ws_base_start<T: WeaponScriptVirtual + ?Sized>(this: Gc<T>) {
    use crate::btb1::assembly_c_sharp::body_part::BodyPartVirtual;
    let s = this.m().weapon_script_mut();
    if !s.last_forever {
        crate::engine::coroutine::start_coroutine(&s.base, WeaponScript::auto_destroy_weapon(this.clone(), s.time_to_destroy));
    }
    s.base.game_object().m().name = format!("{:?}", s.weapon_type);
    this.clone().set_random_image();
    let p = this.clone().get_current_explosion_prefab();
    this.m().weapon_script_mut().prefab_explosion = p;
    if let Some(b) = boss_ref() {
        let s = this.m().weapon_script_mut();
        s.boss_head = b.head.clone().map(|h| h as Gc<dyn BodyPartVirtual>);
        s.boss_body = b.body.clone();
    }
}

/// WeaponScript.Update(): `if (bossHead == null && GameController.instance.currentBossRef != null) { refresh boss refs }`.
pub fn ws_base_update<T: WeaponScriptVirtual + ?Sized>(this: Gc<T>) {
    use crate::btb1::assembly_c_sharp::body_part::BodyPartVirtual;
    let s = this.m().weapon_script_mut();
    let head_null = match &s.boss_head { None => true, Some(h) => h.body_part().base.is_destroyed() };
    let gc = crate::btb1::assembly_c_sharp::game_controller::GameController::instance().expect("GameController.instance");
    if head_null && !comp_null(&gc.current_boss_ref) {
        let b = gc.current_boss_ref.clone().unwrap();
        s.boss_head = b.head.clone().map(|h| h as Gc<dyn BodyPartVirtual>);
        s.boss_body = b.body.clone();
    }
}

/// `Vector3.Normalize(v)` (Unity: zero when the magnitude is not above 1e-5).
pub fn v3_normalize(v: Vec3) -> Vec3 {
    let m = v.length();
    if m > 1E-05 { v / m } else { Vec3::ZERO }
}

/// `Convert.ToBoolean(string)` / `bool.Parse`: "True"/"False" in any case, surrounding whitespace and NULs
/// allowed; throws FormatException otherwise.
pub fn convert_to_boolean(s: &str) -> bool {
    let t = s.trim_matches(|c: char| c.is_whitespace() || c == '\0');
    if t.eq_ignore_ascii_case("True") { return true; }
    if t.eq_ignore_ascii_case("False") { return false; }
    panic!("FormatException: String was not recognized as a valid Boolean ('{s}')")
}

/// `Object.Instantiate(go) as GameObject`: prefab assets load a fresh copy, live objects are cloned.
pub fn instantiate(go: &Option<Gc<GameObject>>) -> Option<Gc<GameObject>> {
    let go = go.as_ref()?;
    if uc::prefab_of(go.addr()).is_some() { return uc::instantiate(go); }
    Some(crate::engine::scene::instantiate_live(go, None, None, false).0)
}

/// `Object.Instantiate(go, pos, rot) as GameObject`.
pub fn instantiate_at(go: &Option<Gc<GameObject>>, pos: Vec3, rot: crate::engine::Quat) -> Option<Gc<GameObject>> {
    let go = go.as_ref()?;
    if uc::prefab_of(go.addr()).is_some() { return uc::instantiate_at(go, pos, rot, None); }
    Some(crate::engine::scene::instantiate_live(go, None, Some((pos, rot)), false).0)
}

/// `AudioSource.PlayClipAtPoint(clip, pos, volume)` (C# throws on a null clip).
pub fn play_clip_at_point(clip: &Option<Gc<crate::engine::audio::AudioClip>>, pos: Vec3, volume: f32) {
    crate::engine::audio::AudioSource::play_clip_at_point(clip.as_ref().expect("AudioClip"), pos, volume);
}

/// `GameController.instance.Volume`.
pub fn game_volume() -> f32 {
    crate::btb1::assembly_c_sharp::game_controller::GameController::instance().expect("GameController.instance").volume()
}

/// `Enum.IsDefined(t, s) ? Enum.Parse(t, s) : null` for one generated enum: matches the variant names
/// (the generated enums derive Debug with the C# names), first value in 0..4096 wins as in Enum.Parse.
pub fn enum_parse<E: core::fmt::Debug>(from_i32: fn(i32) -> E, value: &str) -> Option<E> {
    for i in 0..4096 {
        let e = from_i32(i);
        if format!("{:?}", e) == value { return Some(e); }
    }
    None
}

/// `Convert.ToBase64String(bytes)` (engine/dotnet.rs).
pub fn to_base64(b: &[u8]) -> String { crate::engine::dotnet::to_base64(b) }

/// `Convert.FromBase64String(s)` (white space skipped; FormatException on bad input; engine/dotnet.rs).
pub fn from_base64(s: &str) -> Vec<u8> { crate::engine::dotnet::from_base64(s) }

/// `new SHA1CryptoServiceProvider().ComputeHash(bytes)` (engine/dotnet.rs).
pub fn sha1(data: &[u8]) -> [u8; 20] { crate::engine::dotnet::sha1(data) }

/// `StartCoroutine("name")` (engine named coroutines: `StopCoroutine("name")` stops every one started so).
pub fn start_named(owner: &crate::engine::scene::Base, name: &'static str, fut: impl std::future::Future<Output = ()> + 'static) {
    crate::engine::coroutine::start_coroutine_named(owner, name, fut);
}

/// `StartCoroutine("name")` for a virtual `IEnumerator` method.
pub fn start_named_ie(owner: &crate::engine::scene::Base, name: &'static str, ie: uc::IEnumerator) {
    if let Some(f) = ie.take() {
        start_named(owner, name, f);
    }
}

/// `StopCoroutine("name")` for coroutines started by name on this behaviour.
pub fn stop_named(owner: &crate::engine::scene::Base, name: &'static str) {
    crate::engine::coroutine::stop_coroutine_named(owner, name);
}
/// `go.GetComponent<GHDraggableObject>()` (the class or any subclass).
pub fn get_draggable(go: &Gc<GameObject>) -> Option<Gc<dyn crate::btb1::assembly_c_sharp::gh_draggable_object::GHDraggableObjectVirtual>> {
    use crate::btb1::assembly_c_sharp::gh_draggable_object::GHDraggableObject;
    for s in go.comps.iter() {
        if s.c.base().is_destroyed() { continue; }
        if let Some(d) = GHDraggableObject::dyn_from_slot(s) { return Some(d); }
    }
    None
}

/// `go.GetComponent<Base>()` for a class with subclasses: `conv` is the class's `dyn_from_slot`.
pub fn get_dyn<D: ?Sized>(go: &Gc<GameObject>, conv: fn(&crate::engine::scene::CompSlot) -> Option<Gc<D>>) -> Option<Gc<D>> {
    for s in go.comps.iter() {
        if s.c.base().is_destroyed() { continue; }
        if let Some(d) = conv(s) { return Some(d); }
    }
    None
}

/// `go.GetComponentsInChildren<Base>(true)` style list for a class with subclasses (this object first).
pub fn get_dyn_in_children<D: ?Sized>(go: &Gc<GameObject>, include_inactive: bool, conv: fn(&crate::engine::scene::CompSlot) -> Option<Gc<D>>) -> Vec<Gc<D>> {
    let mut out = Vec::new();
    fn walk<D: ?Sized>(t: &Gc<Transform>, inc: bool, conv: fn(&crate::engine::scene::CompSlot) -> Option<Gc<D>>, out: &mut Vec<Gc<D>>) {
        let go = t.game_object();
        if !inc && !go.active_in_hierarchy() { return; }
        for s in go.comps.iter() {
            if s.c.base().is_destroyed() { continue; }
            if let Some(d) = conv(s) { out.push(d); }
        }
        for c in t.children.iter() { walk(c, inc, conv, out); }
    }
    walk(&go.transform, include_inactive, conv, &mut out);
    out
}

/// Positions of `Input.touches` whose phase is Began this frame (engine/input.rs: the GamePad touchscreen /
/// PC mouse is finger 0 and, as on the phone, also the simulated mouse the same scripts read).
pub fn touches_began() -> Vec<crate::engine::Vec2> {
    crate::engine::input::touches().into_iter().filter(|t| t.phase == crate::engine::input::TouchPhase::Began).map(|t| t.position).collect()
}

/// `TouchPhase`.
#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub enum TouchPhase { Began, Moved, Stationary, Ended, Canceled }

/// `Input.touches` as (position, phase) (engine/input.rs).
pub fn touches() -> Vec<(crate::engine::Vec2, TouchPhase)> {
    use crate::engine::input::TouchPhase as P;
    crate::engine::input::touches().into_iter().map(|t| (t.position, match t.phase {
        P::Began => TouchPhase::Began,
        P::Moved => TouchPhase::Moved,
        P::Stationary => TouchPhase::Stationary,
        P::Ended => TouchPhase::Ended,
        P::Canceled => TouchPhase::Canceled,
    })).collect()
}

/// `component.transform` for any component.
pub fn comp_transform<T: crate::engine::scene::Component>(c: &Gc<T>) -> Gc<Transform> {
    crate::engine::scene::Component::base(&**c).transform()
}

/// `component.gameObject` for any component.
pub fn comp_go<T: crate::engine::scene::Component>(c: &Gc<T>) -> Gc<GameObject> {
    crate::engine::scene::Component::base(&**c).game_object()
}

/// `behaviour.enabled = v` for any component.
pub fn set_comp_enabled<T: crate::engine::scene::Component>(c: &Gc<T>, v: bool) {
    crate::engine::scene::set_enabled(&crate::engine::scene::CompSlot::of(c).c, v);
}

/// `Camera.main.ScreenToWorldPoint(p)`.
pub fn screen_to_world(p: Vec3) -> Vec3 {
    crate::engine::render::Camera::main().expect("Camera.main").screen_to_world_point(p)
}

/// Unity 4 `gameObject.active` (get): true when active in the hierarchy.
pub fn go_active(go: &Gc<GameObject>) -> bool { go.active_in_hierarchy() }
