//! Helpers for job q16 (BTB2 misc: stage objects, playground/spaceship stages, workshop, chest game, stats,
//! panels): small Unity/C# idioms the ported files share that neither the engine nor unity_compat provides.
//! The first part is BTB1's reviewed helpers (btb1::compat_p11 / compat_p5) used by the byte-identical files
//! taken over from BTB1 (RadioBtnGroup, RunAnimClip, SimpleSprite).

use crate::btb2::assembly_c_sharp::anim_params::AnimParams;
use crate::btb2::assembly_c_sharp::ez_animation::{EZAnimationVirtual, EZAnimation_ANIM_TYPE, EZAnimation_CompletionDelegate};
use crate::btb2::assembly_c_sharp::ez_animator::EZAnimator;
use crate::btb2::assembly_c_sharp::i_radio_button::IRadioButton;
use crate::btb2::assembly_c_sharp::i_sprite_mesh::ISpriteMesh;
use crate::btb2::assembly_c_sharp::sprite_root::SpriteRootVirtual;
use crate::btb2::unity_compat as uc;
use crate::engine::scene::{Component, GameObject, Transform};
use crate::engine::ui::Rect;
pub use crate::engine::{Gc, Quat, Vec2, Vec3, Vec4};
use std::any::Any;
use std::cell::UnsafeCell;
use std::rc::Rc;

// ================================================================ C# / Unity idioms (BTB1 compat_p11)

/// C# `obj == null` for a GameObject reference (destroyed objects compare equal to null).
pub fn go_null(g: &Option<Gc<GameObject>>) -> bool {
    match g { None => true, Some(g) => g.destroyed }
}
/// C# `comp == null` for a component reference (destroyed components compare equal to null).
pub fn comp_null<T: Component>(c: &Option<Gc<T>>) -> bool {
    match c { None => true, Some(c) => c.base().is_destroyed() }
}
/// C# `trans == null` for a Transform reference (Unity: true once its GameObject is destroyed).
pub fn trans_null(t: &Option<Gc<Transform>>) -> bool {
    match t { None => true, Some(t) => match t.game_object.upgrade() { None => true, Some(g) => g.destroyed } }
}
/// A Unity object reference as C# `object`.
pub fn as_object<T: 'static>(g: &Option<Gc<T>>) -> uc::Object { g.clone().map(|g| g.into_any()) }

/// `animation.Blend(name, targetWeight, fadeLength)`.
pub fn animation_blend(a: &Gc<crate::engine::animation::Animation>, name: &str, target_weight: f32, fade_length: f32) {
    a.m().blend(name, target_weight, fade_length);
}

// ================================================================ EZ GUI animation helpers (BTB1 compat_p11)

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
/// `parms.transition.OnAnimEnd` as a CompletionDelegate.
pub fn on_anim_end_del(parms: &Gc<AnimParams>) -> EZAnimation_CompletionDelegate {
    let t = parms.transition().expect("NullReferenceException: AnimParams.transition");
    Some(Rc::new(move |a: Option<Gc<dyn EZAnimationVirtual>>| t.on_anim_end(a)))
}

/// `(IRadioButton)obj` for an element of `RadioBtnGroup.buttons` (an ArrayList of the group's buttons: UIRadioBtn
/// or UIRadioBtn3D, added as `object`).
pub fn as_radio_button(o: &uc::Object) -> Option<Gc<dyn IRadioButton>> {
    use crate::btb2::assembly_c_sharp::ui_radio_btn::UIRadioBtn;
    use crate::btb2::assembly_c_sharp::ui_radio_btn3d::UIRadioBtn3D;
    let a = o.as_ref()?;
    if let Some(b) = Gc::<UIRadioBtn>::from_any(a) { return Some(b); }
    if let Some(b) = Gc::<UIRadioBtn3D>::from_any(a) { return Some(b); }
    panic!("InvalidCastException: RadioBtnGroup.buttons element is not an IRadioButton")
}

// ================================================================ Rect setters, casts (BTB1 compat_p5)

/// `r.xMax = v` (Rect keeps xMin, width = v - xMin).
pub fn rect_set_x_max(r: &mut Rect, v: f32) { r.width = v - r.x; }
/// `r.yMax = v`.
pub fn rect_set_y_max(r: &mut Rect, v: f32) { r.height = v - r.y; }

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
gc_downcast!(root_as, SpriteRootVirtual);

// ================================================================ q16: Unity component access

/// `go.GetComponent<BoxCollider>()` (the first live box-shaped Collider).
pub fn box_collider(go: &Gc<GameObject>) -> Option<Gc<crate::engine::physics::Collider>> {
    go.get_components::<crate::engine::physics::Collider>().into_iter().find(|c| c.is_box() && !c.base.is_destroyed())
}
/// `boxCollider.size`.
pub fn box_size(c: &Gc<crate::engine::physics::Collider>) -> Vec3 {
    if let crate::engine::physics::ColliderShape::Box { size, .. } = c.shape { size } else { Vec3::ZERO }
}
/// `go.rigidbody` where the C# dereferences it.
pub fn rbx(go: &Gc<GameObject>) -> Gc<crate::engine::physics::Rigidbody> {
    go.get_component::<crate::engine::physics::Rigidbody>().expect("NullReferenceException: rigidbody")
}
/// `go.collider` where the C# dereferences it (the first live Collider).
pub fn colx(go: &Gc<GameObject>) -> Gc<crate::engine::physics::Collider> {
    go.get_components::<crate::engine::physics::Collider>().into_iter().find(|c| !c.base.is_destroyed()).expect("NullReferenceException: collider")
}
/// `boxCollider.size = v`.
pub fn box_set_size(c: &Gc<crate::engine::physics::Collider>, v: Vec3) {
    let cm = c.m();
    if let crate::engine::physics::ColliderShape::Box { size, .. } = &mut cm.shape { *size = v; }
    cm.shape_changed();
}
/// `Quaternion q = ...; q.x = 0f; q.y = 0f;` then used as a rotation. PORT: Unity's Transform/Instantiate
/// normalize the (now non-unit) quaternion on assignment; done here so glam gets a unit quaternion.
pub fn quat_zero_xy(q: Quat) -> Quat {
    let r = Quat::from_xyzw(0.0, 0.0, q.z, q.w);
    let l = (r.z * r.z + r.w * r.w).sqrt();
    if l > 1e-5 { Quat::from_xyzw(0.0, 0.0, r.z / l, r.w / l) } else { Quat::IDENTITY }
}
/// `boss.head.transform` / `boss.body.transform` of `PlayScene.instance.GetBoss()`.
pub fn boss_head_t(boss: &Gc<dyn crate::btb2::assembly_c_sharp::boss_script::BossScriptVirtual>) -> Gc<Transform> {
    boss.boss_script().head.as_ref().expect("NullReferenceException: boss.head").base_class.base.transform()
}
pub fn boss_body_t(boss: &Gc<dyn crate::btb2::assembly_c_sharp::boss_script::BossScriptVirtual>) -> Gc<Transform> {
    use crate::btb2::assembly_c_sharp::body_part::BodyPartVirtual;
    boss.boss_script().body.as_ref().expect("NullReferenceException: boss.body").body_part().base.transform()
}
/// `bodyPart.gameObject` for a boss body-part field (`boss.body`, `boss.leftFoot`, ...) the C# dereferences.
pub fn bp_go(o: &Option<Gc<dyn crate::btb2::assembly_c_sharp::body_part::BodyPartVirtual>>) -> Gc<GameObject> {
    o.as_ref().expect("NullReferenceException: boss body part").body_part().base.game_object()
}
/// `boss.head.gameObject`.
pub fn head_go(boss: &Gc<dyn crate::btb2::assembly_c_sharp::boss_script::BossScriptVirtual>) -> Gc<GameObject> {
    boss.boss_script().head.as_ref().expect("NullReferenceException: boss.head").base_class.base.game_object()
}
/// `boss.head` as a `BodyPart` argument.
pub fn head_bp(boss: &Gc<dyn crate::btb2::assembly_c_sharp::boss_script::BossScriptVirtual>) -> Option<Gc<dyn crate::btb2::assembly_c_sharp::body_part::BodyPartVirtual>> {
    boss.boss_script().head.clone().map(|h| { let d: Gc<dyn crate::btb2::assembly_c_sharp::body_part::BodyPartVirtual> = h; d })
}
/// C# `boss == null` for a BossScript reference.
pub fn boss_null(o: &Option<Gc<dyn crate::btb2::assembly_c_sharp::boss_script::BossScriptVirtual>>) -> bool {
    dyn_null(o, |b| &b.boss_script().base)
}
/// `Object.Destroy(component)`.
pub fn destroy_comp<T: Component>(c: &Gc<T>) {
    crate::engine::scene::destroy_component(&crate::engine::scene::CompSlot::of(c));
}
/// `transform.Rotate(axis, angle)` (Space.Self: local rotation * AngleAxis(angle, axis)).
pub fn rotate_axis(t: &Gc<Transform>, axis: Vec3, angle_deg: f32) {
    let q = Quat::from_axis_angle(v3_normalized(axis), angle_deg.to_radians());
    let tm = t.m();
    tm.local_rotation = tm.local_rotation * q;
}
/// `transform.parent = p` (Unity keeps the world position).
pub fn set_parent(t: &Gc<Transform>, p: Option<Gc<Transform>>) {
    crate::engine::scene::set_parent(t, p.as_ref(), true);
}
/// `go.GetComponent<Base>()` for a class with subclasses: `conv` is the class's `dyn_from_slot`.
pub fn get_dyn<D: ?Sized>(go: &Gc<GameObject>, conv: fn(&crate::engine::scene::CompSlot) -> Option<Gc<D>>) -> Option<Gc<D>> {
    go.comps.iter().filter(|s| !s.c.base().is_destroyed()).find_map(|s| conv(s))
}
/// C# `x == null` for a reference held as a trait object: `base` reaches the component's Base.
pub fn dyn_null<D: ?Sized>(o: &Option<Gc<D>>, base: impl Fn(&D) -> &crate::engine::scene::Base) -> bool {
    match o { None => true, Some(g) => base(&**g).is_destroyed() }
}

/// `go.GetComponent<tk2dSprite>()` (tk2dSprite or a subclass).
pub fn tk2d_sprite(go: &Gc<GameObject>) -> Option<Gc<dyn crate::btb2::assembly_c_sharp::tk2d_sprite::tk2dSpriteVirtual>> {
    get_dyn(go, crate::btb2::assembly_c_sharp::tk2d_sprite::tk2dSprite::dyn_from_slot)
}
/// `go.GetComponent<tk2dSprite>()` where the C# dereferences it.
pub fn tk2d_spritex(go: &Gc<GameObject>) -> Gc<dyn crate::btb2::assembly_c_sharp::tk2d_sprite::tk2dSpriteVirtual> {
    tk2d_sprite(go).expect("NullReferenceException: GetComponent<tk2dSprite>()")
}
/// `sprite.color = c` on a tk2dSprite.
pub fn tk2d_set_color(sp: &Gc<dyn crate::btb2::assembly_c_sharp::tk2d_sprite::tk2dSpriteVirtual>, c: Vec4) {
    crate::btb2::assembly_c_sharp::tk2d_base_sprite::tk2dBaseSprite::set_color(sp, c);
}
/// `sprite.SetSprite(name)` on a tk2dSprite.
pub fn tk2d_set_sprite(sp: &Gc<dyn crate::btb2::assembly_c_sharp::tk2d_sprite::tk2dSpriteVirtual>, name: &str) -> bool {
    crate::btb2::assembly_c_sharp::tk2d_base_sprite::tk2dBaseSprite::set_sprite_1(sp, name)
}
/// C# `sprite == null` for a tk2dSprite reference.
pub fn tk2d_null(o: &Option<Gc<dyn crate::btb2::assembly_c_sharp::tk2d_sprite::tk2dSpriteVirtual>>) -> bool {
    use crate::btb2::assembly_c_sharp::tk2d_base_sprite::tk2dBaseSpriteVirtual;
    dyn_null(o, |c| &c.tk2d_base_sprite().base)
}

// ================================================================ q16: Unity / .NET idioms

/// `Debug.Log` / `MonoBehaviour.print`.
pub fn print(msg: &str) { crate::info!("{msg}"); }
/// `Debug.LogWarning`.
pub fn log_warning(msg: &str) { crate::warn!("{msg}"); }
/// `Debug.LogError`.
pub fn log_error(msg: &str) { crate::error!("{msg}"); }
/// Unity `Vector3 == Vector3` (squared distance below 9.99999944e-11).
pub fn v3_eq(a: Vec3, b: Vec3) -> bool { (a - b).length_squared() < 9.99999944e-11 }
/// `Vector3.normalized` (zero below magnitude 1e-5).
pub fn v3_normalized(v: Vec3) -> Vec3 {
    let m = v.length();
    if m > 1e-5 { v / m } else { Vec3::ZERO }
}
/// `Mathf.Pow(f, p)` (`(float)Math.Pow(f, p)`).
pub fn pow(f: f32, p: f32) -> f32 { libm::pow(f as f64, p as f64) as f32 }
/// `Mathf.Sin` / `Mathf.Cos` (`(float)Math.Sin(f)`).
pub fn sin(f: f32) -> f32 { libm::sin(f as f64) as f32 }
pub fn cos(f: f32) -> f32 { libm::cos(f as f64) as f32 }
/// `Mathf.Clamp`.
pub fn clamp(v: f32, min: f32, max: f32) -> f32 { if v < min { min } else if v > max { max } else { v } }
/// `Mathf.Clamp01`.
pub fn clamp01(v: f32) -> f32 { if v < 0.0 { 0.0 } else if v > 1.0 { 1.0 } else { v } }
/// `Mathf.Lerp` (t clamped to 0..1).
pub fn lerp(a: f32, b: f32, t: f32) -> f32 { a + (b - a) * clamp01(t) }
/// `Physics.OverlapSphere(p, r)` (Unity 4 default mask: all layers).
pub fn overlap_sphere(p: Vec3, r: f32) -> Vec<Gc<crate::engine::physics::Collider>> {
    crate::engine::physics::overlap_sphere(p, r, crate::engine::physics::ALL_LAYERS, crate::engine::physics::QueryTriggerInteraction::UseGlobal)
}

/// Unity 4 `Vector2.ToString()`: `"({0:F1}, {1:F1})"`.
pub fn v2_to_string(v: Vec2) -> String {
    use crate::engine::clr::f32_fixed;
    format!("({}, {})", f32_fixed(v.x, 1), f32_fixed(v.y, 1))
}
/// Unity 4 `Vector3.ToString()`: `"({0:F1}, {1:F1}, {2:F1})"`.
pub fn v3_to_string(v: Vec3) -> String {
    use crate::engine::clr::f32_fixed;
    format!("({}, {}, {})", f32_fixed(v.x, 1), f32_fixed(v.y, 1), f32_fixed(v.z, 1))
}
/// .NET `float.ToString()`.
pub fn fs(v: f32) -> String { crate::engine::clr::f32_to_string(v) }

/// `GameModel.instance.GetObjectiveInfo(id).objectiveState`.
pub fn objective_state(id: crate::btb2::assembly_c_sharp::objective_id::ObjectiveID) -> crate::btb2::assembly_c_sharp::objective_state::ObjectiveState {
    gm().get_objective_info(id).expect("NullReferenceException: GetObjectiveInfo").objective_state()
}

/// `InsertCoinScript.InsertCoinAction` base body (C# `base.InsertCoinAction()` from PlaygroundTruckInsertCoinScript).
/// PORT: insert_coin_script.rs (another job) has no callable base body; this is its C#:
/// `GameModel.instance.SpendCoins(coinChargedAmount); GHTool.PlaySound(Sound.soundPurchase);`
pub fn insert_coin_script_base_insert_coin_action<T: crate::btb2::assembly_c_sharp::insert_coin_script::InsertCoinScriptVirtual + ?Sized>(this: &Gc<T>) {
    let amount = this.insert_coin_script().coin_charged_amount;
    gm().spend_coins(amount);
    crate::btb2::assembly_c_sharp::gh_tool::GHTool::play_sound_3(crate::btb2::assembly_c_sharp::sound::Sound::soundPurchase);
}

/// `GameModel.instance` where the C# dereferences it.
pub fn gm() -> Gc<crate::btb2::assembly_c_sharp::game_model::GameModel> {
    crate::btb2::assembly_c_sharp::game_model::GameModel::instance().expect("NullReferenceException: GameModel.instance")
}
/// `PlayScene.instance` where the C# dereferences it.
pub fn ps() -> Gc<crate::btb2::assembly_c_sharp::play_scene::PlayScene> {
    crate::btb2::assembly_c_sharp::play_scene::PlayScene::instance().expect("NullReferenceException: PlayScene.instance")
}

// ================================================================ q16: Resources / Instantiate (BTB1 compat_p10)

/// `Resources.Load(path) as GameObject` (the prefab's root).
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
/// `Object.Instantiate(go) as GameObject` (prefab asset or live object).
pub fn instantiate(go: &Option<Gc<GameObject>>) -> Option<Gc<GameObject>> {
    let go = go.as_ref()?;
    if uc::prefab_of(go.addr()).is_some() { return uc::instantiate(go); }
    Some(crate::engine::scene::instantiate_live(go, None, None, false).0)
}
/// `Object.Instantiate(go, pos, rot) as GameObject`.
pub fn instantiate_at(go: &Option<Gc<GameObject>>, pos: Vec3, rot: Quat) -> Option<Gc<GameObject>> {
    let go = go.as_ref()?;
    if uc::prefab_of(go.addr()).is_some() { return uc::instantiate_at(go, pos, rot, None); }
    Some(crate::engine::scene::instantiate_live(go, None, Some((pos, rot)), false).0)
}
// ================================================================ multicast delegates (BTB1 compat_p5)
// ---------------------------------------------------------------- multicast delegates

thread_local! {
    /// Combined delegate (by address) -> (weak self, its invocation list).
    static MULTI: std::cell::RefCell<std::collections::HashMap<usize, Box<dyn Any>>> = std::cell::RefCell::new(std::collections::HashMap::new());
}

fn rc_addr<F: ?Sized>(r: &Rc<F>) -> usize { Rc::as_ptr(r) as *const u8 as usize }

/// `d.GetInvocationList()`.
pub fn invocation_list<F: ?Sized + 'static>(d: &Option<Rc<F>>) -> Vec<Rc<F>> {
    let r = match d { None => return Vec::new(), Some(r) => r };
    let k = rc_addr(r);
    let found = MULTI.with(|m| {
        let m = m.borrow();
        let e = m.get(&k)?;
        let (w, list) = e.downcast_ref::<(std::rc::Weak<F>, Vec<Rc<F>>)>()?;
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
/// Invoker for zero-argument delegates.
pub fn make0(v: Vec<Rc<dyn Fn()>>) -> Rc<dyn Fn()> {
    Rc::new(move || { for f in &v { f(); } })
}

// ================================================================ q16: panels / EZ GUI buttons

/// C# `button == null` for a UIButton reference.
pub fn btn_null(o: &Option<Gc<dyn crate::btb2::assembly_c_sharp::ui_button::UIButtonVirtual>>) -> bool {
    use crate::btb2::assembly_c_sharp::sprite_root::SpriteRootVirtual;
    dyn_null(o, |b| &b.sprite_root().base)
}
/// `this` (a PanelScript or subclass, generic) as the `PanelScript` delegate argument.
pub fn panel_dyn<T: crate::btb2::assembly_c_sharp::panel_script::PanelScriptVirtual + ?Sized>(this: &Gc<T>) -> Gc<dyn crate::btb2::assembly_c_sharp::panel_script::PanelScriptVirtual> {
    use crate::btb2::assembly_c_sharp::panel_script::PanelScript;
    use crate::btb2::assembly_c_sharp::whats_new_panel_script::WhatsNewPanelScript;
    let a = this.clone().into_any_rc();
    if let Some(g) = Gc::<PanelScript>::from_any(&a) { return g; }
    if let Some(g) = Gc::<WhatsNewPanelScript>::from_any(&a) { return g; }
    unreachable!("PanelScript subclass not listed in panel_dyn")
}

// ================================================================ DateTime / TimeSpan (BTB1 compat_p14)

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
/// and `yyyy-MM-dd[ HH:mm[:ss]]` (an offset converts to local time, as .NET does). (false, MinValue) otherwise.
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

/// `dt.TimeOfDay`.
pub fn time_of_day(t: uc::DateTime) -> uc::TimeSpan { uc::TimeSpan { ticks: t.ticks.rem_euclid(TICKS_PER_DAY) } }
/// C# `enum.ToString()` (the member name).
pub fn enum_name<E: core::fmt::Debug>(e: &E) -> String { format!("{:?}", e) }

// ================================================================ q16: EZ animation helpers (BTB1 compat_p11 / p10)

/// `subTrans` when it is a live Transform (C# `subTrans != null`).
pub fn live_trans(t: &Option<Gc<Transform>>) -> Option<Gc<Transform>> {
    if trans_null(t) { None } else { t.clone() }
}
/// `EZAnimator.instance.Stop(subject, type, end)`.
pub fn ez_stop(subject: uc::Object, ty: EZAnimation_ANIM_TYPE, end: bool) {
    EZAnimator::instance().expect("EZAnimator.instance").stop_2(subject, ty, end);
}
/// `t.BroadcastMessage(name, SendMessageOptions.DontRequireReceiver)`.
pub fn broadcast_message(t: &Gc<Transform>, name: &str) {
    use crate::engine::messages::{broadcast_message, SendMessageOptions};
    broadcast_message(&t.game_object(), name, None, SendMessageOptions::DontRequireReceiver);
}

// ================================================================ q16: physics / particles

/// `particleSystem.enableEmission = v` (Unity 4 Shuriken).
pub fn set_enable_emission(p: &Gc<crate::engine::particles::ParticleSystem>, v: bool) { p.m().emission.enabled = v; }
/// C# `ps != null` then `ps.enableEmission = v`.
pub fn set_enable_emission_opt(p: &Option<Gc<crate::engine::particles::ParticleSystem>>, v: bool) {
    if !comp_null(p) { set_enable_emission(p.as_ref().unwrap(), v); }
}
/// `transform.rigidbody` where the C# dereferences it.
pub fn trbx(t: &Gc<Transform>) -> Gc<crate::engine::physics::Rigidbody> { rbx(&t.game_object()) }
/// `collider.gameObject.tag` / `collider.name`.
pub fn col_tag(c: &Gc<crate::engine::physics::Collider>) -> String { c.base.game_object().tag.clone() }
pub fn col_name(c: &Gc<crate::engine::physics::Collider>) -> String { c.base.game_object().name.clone() }

// ================================================================ q16: Unity math

/// Unity `Quaternion * Vector3` with the raw components (no normalization: exact for the non-unit quaternions
/// the game builds by zeroing x/y).
pub fn quat_mul_v3_raw(q: Quat, v: Vec3) -> Vec3 {
    let num = q.x * 2.0; let num2 = q.y * 2.0; let num3 = q.z * 2.0;
    let num4 = q.x * num; let num5 = q.y * num2; let num6 = q.z * num3;
    let num7 = q.x * num2; let num8 = q.x * num3; let num9 = q.y * num3;
    let num10 = q.w * num; let num11 = q.w * num2; let num12 = q.w * num3;
    Vec3::new(
        (1.0 - (num5 + num6)) * v.x + (num7 - num12) * v.y + (num8 + num11) * v.z,
        (num7 + num12) * v.x + (1.0 - (num4 + num6)) * v.y + (num9 - num10) * v.z,
        (num8 - num11) * v.x + (num9 + num10) * v.y + (1.0 - (num4 + num5)) * v.z,
    )
}
/// `Quaternion.LookRotation(forward, up)`.
pub fn look_rotation(forward: Vec3, up: Vec3) -> Quat { crate::engine::umath3::look_rotation(forward, up) }

// ================================================================ q16: iTween argument boxing (q15's iTween.Hash convention)

/// A C# value boxed as `object` (`iTween.Hash` arguments).
pub fn bx<T: Any>(v: T) -> uc::Object { Some(Rc::new(v)) }
/// A string boxed as `object`.
pub fn bx_str(s: &str) -> uc::Object { Some(Rc::new(s.to_string())) }

// ================================================================ q16: delegates bound to an object's method

thread_local! {
    static METHOD_DELEGATES: std::cell::RefCell<std::collections::HashMap<(usize, &'static str), Box<dyn Any>>> = std::cell::RefCell::new(std::collections::HashMap::new());
}
/// `new SomeDelegate(obj.Method)`: C# delegates to the same target and method compare equal, so
/// `Delegate.Remove(d, new D(Method))` removes the one added earlier. Here the closure for (object, method) is
/// built once and reused, so `remove` finds it by reference. `make` gets a weak handle (the delegate must not
/// keep the object alive).
pub fn method_delegate<T: 'static, F: ?Sized + 'static>(owner: &Gc<T>, method: &'static str, make: impl FnOnce(crate::engine::gc::WeakGc<T>) -> Rc<F>) -> Rc<F> {
    let key = (owner.addr(), method);
    let found = METHOD_DELEGATES.with(|m| {
        let m = m.borrow();
        let e = m.get(&key)?;
        let (w, f) = e.downcast_ref::<(crate::engine::gc::WeakGc<T>, Rc<F>)>()?;
        let alive = w.upgrade()?;
        if !Gc::ptr_eq(&alive, owner) { return None; }
        Some(f.clone())
    });
    if let Some(f) = found { return f; }
    let f = make(owner.downgrade());
    METHOD_DELEGATES.with(|m| { m.borrow_mut().insert(key, Box::new((owner.downgrade(), f.clone()))); });
    f
}

/// `sprite.gameObject` for a tk2dSprite reference the C# dereferences.
pub fn tk2d_go(sp: &Gc<dyn crate::btb2::assembly_c_sharp::tk2d_sprite::tk2dSpriteVirtual>) -> Gc<GameObject> {
    use crate::btb2::assembly_c_sharp::tk2d_base_sprite::tk2dBaseSpriteVirtual;
    sp.tk2d_base_sprite().base.game_object()
}
/// `t.Rotate(x, y, z)` (Space.Self Euler rotation).
pub fn rotate_euler(t: &Gc<Transform>, x: f32, y: f32, z: f32) { t.m().rotate_euler(Vec3::new(x, y, z)); }

/// `Object.Destroy(component)` for a component held as a trait object (`addr` = its Gc address).
pub fn destroy_comp_at(go: &Gc<GameObject>, addr: usize) {
    if let Some(slot) = go.comps.iter().find(|s| s.c.addr() == addr).cloned() {
        crate::engine::scene::destroy_component(&slot);
    }
}
/// `boss.gameObject` / `boss.transform` of a BossScript reference.
pub fn boss_go(b: &Gc<dyn crate::btb2::assembly_c_sharp::boss_script::BossScriptVirtual>) -> Gc<GameObject> { b.boss_script().base.game_object() }
/// Invoker for four-argument delegates (BossScript.BossDeathDelegate).
pub fn make_boss_death(v: Vec<crate::btb2::assembly_c_sharp::boss_script::BossScript_BossDeathDelegate_Fn>) -> crate::btb2::assembly_c_sharp::boss_script::BossScript_BossDeathDelegate_Fn {
    Rc::new(move |a, b, c, d| { for f in &v { f(a, b, c, d.clone()); } })
}

// ================================================================ q16: Resources / asset bundles

/// `Resources.UnloadUnusedAssets()`. PORT: the engine keeps loaded assets in its pack cache and frees nothing
/// on request; nothing the game can observe depends on it.
pub fn resources_unload_unused_assets() {}
/// `assetBundleRequest.asset as GameObject`.
/// ENGINE-GAP: AssetBundleRequest is an opaque type here (BTB2 2.8.0 ships every stage in the OBB and never
/// loads stage bundles: InitStageBundleMaps is empty), so there is no asset to return.
pub fn asset_bundle_request_asset(_r: &Option<Gc<uc::AssetBundleRequest>>) -> Option<Gc<GameObject>> { None }
/// C# `stage == null` for a StageScript reference.
pub fn stage_null(o: &Option<Gc<dyn crate::btb2::assembly_c_sharp::stage_script::StageScriptVirtual>>) -> bool {
    dyn_null(o, |b| &b.stage_script().base)
}
/// `SystemInfo.processorCount`. PORT: the core runs single-threaded (wasm32-wasip1), so one processor.
pub fn processor_count() -> i32 { 1 }
/// `audioSource.volume = v` (Unity clamps to 0..1).
pub fn set_volume(a: &Gc<crate::engine::audio::AudioSource>, v: f32) { a.m().volume = v.clamp(0.0, 1.0); }

// ================================================================ q16: renderers / cameras (BTB1 compat_p10)

/// `go.renderer.material` (the renderer's own instance).
pub fn renderer_material(go: &Gc<GameObject>) -> Option<Gc<crate::engine::render::Material>> {
    crate::engine::generic::RendererRef::of(go).and_then(|r| r.material())
}
/// `material.color` / `material.color = c` (`_Color`).
pub fn material_color(m: &Gc<crate::engine::render::Material>) -> Vec4 { m.get_color("_Color") }
pub fn set_material_color(m: &Gc<crate::engine::render::Material>, c: Vec4) { m.m().set_color("_Color", c); }
/// `behaviour.enabled = v` for an engine component (Camera etc.).
pub fn set_comp_enabled<T: Component>(c: &Gc<T>, v: bool) {
    let d: Gc<dyn Component> = c.clone();
    crate::engine::scene::set_enabled(&d, v);
}
/// `go.GetComponent<AutoShakeScript>()` where the C# dereferences it.
pub fn auto_shake(go: &Option<Gc<GameObject>>) -> Gc<crate::btb2::assembly_c_sharp::auto_shake_script::AutoShakeScript> {
    go.as_ref().expect("NullReferenceException: gameObject").get_component::<crate::btb2::assembly_c_sharp::auto_shake_script::AutoShakeScript>().expect("NullReferenceException: GetComponent<AutoShakeScript>()")
}
/// `Quaternion q = t.rotation; q.z = 0f; t.rotation = q;` PORT: Unity normalizes the non-unit quaternion on
/// assignment; done here so glam gets a unit quaternion.
pub fn quat_zero_z(q: Quat) -> Quat {
    let r = Quat::from_xyzw(q.x, q.y, 0.0, q.w);
    let l = (r.x * r.x + r.y * r.y + r.w * r.w).sqrt();
    if l > 1e-5 { Quat::from_xyzw(r.x / l, r.y / l, 0.0, r.w / l) } else { Quat::IDENTITY }
}
/// `Mathf.FloorToInt(f)`.
pub fn floor_to_int(f: f32) -> i32 { crate::engine::clr::f64_to_i32(libm::floor(f as f64)) }
/// `uiButton.enabled = v` (the Behaviour flag of a UIButton held as a trait object).
pub fn btn_set_enabled(b: &Option<Gc<dyn crate::btb2::assembly_c_sharp::ui_button::UIButtonVirtual>>, v: bool) {
    use crate::btb2::assembly_c_sharp::sprite_root::SpriteRootVirtual;
    let b = b.as_ref().expect("NullReferenceException: button");
    let go = b.sprite_root().base.game_object();
    let addr = b.addr();
    if let Some(slot) = go.comps.iter().find(|s| s.c.addr() == addr).cloned() {
        crate::engine::scene::set_enabled(&slot.c, v);
    }
}
/// `tk2dSprite` reference as its `tk2dBaseSprite` base.
pub fn tk2d_base(sp: &Option<Gc<dyn crate::btb2::assembly_c_sharp::tk2d_sprite::tk2dSpriteVirtual>>) -> Option<Gc<dyn crate::btb2::assembly_c_sharp::tk2d_base_sprite::tk2dBaseSpriteVirtual>> {
    sp.clone().map(|s| { let b: Gc<dyn crate::btb2::assembly_c_sharp::tk2d_base_sprite::tk2dBaseSpriteVirtual> = s; b })
}
/// `TimeSpan - TimeSpan`.
pub fn ts_sub(a: uc::TimeSpan, b: uc::TimeSpan) -> uc::TimeSpan { uc::TimeSpan { ticks: a.ticks - b.ticks } }
/// `DateTime.Date` (midnight of the same day).
pub fn dt_date(t: uc::DateTime) -> uc::DateTime { uc::DateTime { ticks: t.ticks - t.ticks.rem_euclid(TICKS_PER_DAY) } }
/// `System.IO.Path.Combine(a, b)` ('/' separator; b rooted wins, like .NET).
pub fn path_combine(a: &str, b: &str) -> String {
    if b.starts_with('/') || b.starts_with('\\') || a.is_empty() { return b.to_string(); }
    if a.ends_with('/') || a.ends_with('\\') { format!("{a}{b}") } else { format!("{a}/{b}") }
}
