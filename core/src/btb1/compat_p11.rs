//! Helpers for job p11 (misc game behaviours + ad/offer-wall SDK wrappers): small Unity/C# idioms the ported
//! files share that neither the engine nor unity_compat provides, line-by-line copies of WeaponScript's base
//! bodies (so SantaStrikeSantaScript can call `base.Start()` / `base.Update()`; Rust trait default bodies cannot
//! be called once overridden; same bodies as compat_p1), the "SDK not installed" stand-ins of rule 6, and the
//! SaveFile writer/reader behind SaveLoad.

use crate::btb1::assembly_c_sharp::anim_params::AnimParams;
use crate::btb1::assembly_c_sharp::body_part::BodyPartVirtual;
use crate::btb1::assembly_c_sharp::ez_animation::{EZAnimationVirtual, EZAnimation_ANIM_TYPE, EZAnimation_CompletionDelegate};
use crate::btb1::assembly_c_sharp::ez_animator::EZAnimator;
use crate::btb1::assembly_c_sharp::game_controller::GameController;
use crate::btb1::assembly_c_sharp::i_radio_button::IRadioButton;
use crate::btb1::assembly_c_sharp::save_file::SaveFile;
use crate::btb1::assembly_c_sharp::weapon_script::{WeaponScript, WeaponScriptVirtual};
use crate::btb1::unity_compat as uc;
use crate::engine::physics::{self, Collider, ForceMode, Rigidbody};
use crate::engine::scene::{Component, GameObject, Transform};
use crate::engine::{coroutine, umath3};
use crate::engine::{Gc, Quat, Vec3};
use std::rc::Rc;

// ================================================================ C# / Unity idioms

/// `Debug.isDebugBuild`: the shipped BTB1 2.64 APK is a release (non-development) player.
pub const IS_DEBUG_BUILD: bool = false;

/// `Debug.Log` / `MonoBehaviour.print`.
pub fn print(msg: &str) { crate::info!("{msg}"); }
/// `Debug.LogWarning`.
pub fn log_warning(msg: &str) { crate::warn!("{msg}"); }
/// `Debug.LogError`.
pub fn log_error(msg: &str) { crate::error!("{msg}"); }

/// `GameController.instance` where the C# dereferences it.
pub fn gcon() -> Gc<GameController> {
    GameController::instance().expect("NullReferenceException: GameController.instance")
}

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
/// The Transform when C# `trans != null` holds (not destroyed), else None.
pub fn live_trans(t: &Option<Gc<Transform>>) -> Option<Gc<Transform>> {
    if trans_null(t) { None } else { t.clone() }
}

/// A Unity object reference as C# `object`.
pub fn as_object<T: 'static>(g: &Option<Gc<T>>) -> uc::Object { g.clone().map(|g| g.into_any()) }

/// Unity `Vector3 == Vector3` (approximate: squared distance below 9.99999944e-11).
pub fn v3_eq(a: Vec3, b: Vec3) -> bool { (a - b).length_squared() < 9.99999944e-11 }
/// `Quaternion.AngleAxis(deg, axis)`.
pub fn angle_axis(deg: f32, axis: Vec3) -> Quat { umath3::angle_axis(deg, axis) }
/// `Quaternion.Euler(v)`.
pub fn euler(v: Vec3) -> Quat { umath3::euler(v) }
/// `transform.localEulerAngles` (get).
pub fn local_euler_angles(t: &Gc<Transform>) -> Vec3 { umath3::euler_angles(t.local_rotation) }
/// `transform.localEulerAngles = v`.
pub fn set_local_euler_angles(t: &Gc<Transform>, v: Vec3) { t.m().local_rotation = umath3::euler(v); }
/// `transform.position = p`.
pub fn set_pos(go: &Gc<GameObject>, p: Vec3) { go.transform.m().set_position(p); }
/// `Mathf.Sin(f)` (Unity: `(float)Math.Sin(f)`).
pub fn sin(f: f32) -> f32 { libm::sin(f as f64) as f32 }

/// `Object.Instantiate(prefab, pos, rot) as GameObject`. PORT: a null prefab throws in Unity; here it logs and
/// returns None (the next dereference then fails the same way).
pub fn instantiate_at(prefab: &Option<Gc<GameObject>>, pos: Vec3, rot: Quat) -> Option<Gc<GameObject>> {
    match prefab {
        Some(p) => {
            if uc::prefab_of(p.addr()).is_some() { return uc::instantiate_at(p, pos, rot, None); }
            Some(crate::engine::scene::instantiate_live(p, None, Some((pos, rot)), false).0)
        }
        None => { crate::warn!("Instantiate: the prefab is null"); None }
    }
}
/// `go.rigidbody` where the C# dereferences it.
pub fn rbx(go: &Gc<GameObject>) -> Gc<Rigidbody> {
    go.get_component::<Rigidbody>().expect("NullReferenceException: rigidbody")
}
/// `rigidbody.AddForce(f)` (ForceMode.Force).
pub fn add_force(r: &Gc<Rigidbody>, f: Vec3) { r.add_force(f, ForceMode::Force); }
/// `rigidbody.AddTorque(t)` (ForceMode.Force).
pub fn add_torque(r: &Gc<Rigidbody>, t: Vec3) { r.add_torque(t, ForceMode::Force); }
/// `Physics.OverlapSphere(p, r)` (Unity 4 default mask: all layers).
pub fn overlap_sphere(p: Vec3, r: f32) -> Vec<Gc<Collider>> {
    physics::overlap_sphere(p, r, physics::ALL_LAYERS, physics::QueryTriggerInteraction::UseGlobal)
}
/// `go.GetComponent<Base>()` for a class with subclasses: `conv` is the class's `dyn_from_slot`.
pub fn get_dyn<D: ?Sized>(go: &Gc<GameObject>, conv: fn(&crate::engine::scene::CompSlot) -> Option<Gc<D>>) -> Option<Gc<D>> {
    go.comps.iter().filter(|s| !s.c.base().is_destroyed()).find_map(|s| conv(s))
}
/// `GetComponentsInChildren<Base>()` (active objects only, this object first, depth first).
pub fn get_dyn_in_children<D: ?Sized>(go: &Gc<GameObject>, conv: fn(&crate::engine::scene::CompSlot) -> Option<Gc<D>>) -> Vec<Gc<D>> {
    fn walk<D: ?Sized>(g: &Gc<GameObject>, f: fn(&crate::engine::scene::CompSlot) -> Option<Gc<D>>, out: &mut Vec<Gc<D>>) {
        if !g.active_in_hierarchy() { return; }
        for s in g.comps.iter() {
            if s.c.base().is_destroyed() { continue; }
            if let Some(c) = f(s) { out.push(c); }
        }
        for ch in g.transform.children.clone() { walk(&ch.game_object(), f, out); }
    }
    let mut out = Vec::new();
    walk(go, conv, &mut out);
    out
}
/// `GetComponentInChildren<ParticleEmitter>()` (this object first, then the active children depth first).
pub fn emitter_in_children(go: &Gc<GameObject>) -> Option<Gc<uc::ParticleEmitter>> {
    go.get_component_in_children::<uc::ParticleEmitter>(false)
}
/// `audio.volume = v` (Unity clamps the volume to 0..1).
pub fn set_volume(a: &Gc<crate::engine::audio::AudioSource>, v: f32) { a.m().volume = v.clamp(0.0, 1.0); }

/// `animation.Blend(name, targetWeight, fadeLength)` (engine legacy Animation: fades only this state towards
/// `target_weight`, the other states are left alone).
pub fn animation_blend(a: &Gc<crate::engine::animation::Animation>, name: &str, target_weight: f32, fade_length: f32) {
    a.m().blend(name, target_weight, fade_length);
}

/// `InvokeRepeating("name", delay, rate)`: an engine delayed call (engine/messages.rs) running `f` (the named
/// method) after `delay`, then every `rate` scaled seconds.
pub fn invoke_repeating(owner: &crate::engine::scene::Base, name: &'static str, delay: f32, rate: f32, f: Rc<dyn Fn()>) {
    crate::engine::messages::invoke_repeating_fn(owner, name, delay, rate, f);
}
/// `CancelInvoke("name")`.
pub fn cancel_invoke(owner: &crate::engine::scene::Base, name: &'static str) {
    crate::engine::messages::cancel_invoke(owner, Some(name));
}

/// `Convert.ToInt32(string)` (null -> 0; otherwise int.Parse with the invariant culture, which throws on bad
/// input).
pub fn convert_to_int32(s: &str) -> i32 {
    s.trim().parse::<i32>().unwrap_or_else(|_| panic!("FormatException: Input string was not in the correct format: '{s}'"))
}

// ================================================================ EZ GUI animation helpers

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
    let t = parms.transition().expect("NullReferenceException: AnimParams.transition");
    Some(Rc::new(move |a: Option<Gc<dyn EZAnimationVirtual>>| t.on_anim_end(a)))
}

/// `transform.BroadcastMessage(name, SendMessageOptions.DontRequireReceiver)` (no argument): compat_p10's.
pub fn broadcast_message(t: &Gc<Transform>, name: &str) { crate::btb1::compat_p10::broadcast_message(t, name) }

/// `(IRadioButton)obj` for an element of `RadioBtnGroup.buttons` (an ArrayList of the group's buttons: UIRadioBtn
/// or UIRadioBtn3D, added as `object`).
pub fn as_radio_button(o: &uc::Object) -> Option<Gc<dyn IRadioButton>> {
    use crate::btb1::assembly_c_sharp::ui_radio_btn::UIRadioBtn;
    use crate::btb1::assembly_c_sharp::ui_radio_btn3d::UIRadioBtn3D;
    let a = o.as_ref()?;
    if let Some(b) = Gc::<UIRadioBtn>::from_any(a) { return Some(b); }
    if let Some(b) = Gc::<UIRadioBtn3D>::from_any(a) { return Some(b); }
    panic!("InvalidCastException: RadioBtnGroup.buttons element is not an IRadioButton")
}

// ================================================================ WeaponScript base bodies (as compat_p1)

fn ws_go<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>) -> Gc<GameObject> { this.weapon_script().base.game_object() }
fn alive_bp(c: &Option<Gc<dyn BodyPartVirtual>>) -> bool {
    match c { Some(c) => !c.body_part().base.is_destroyed(), None => false }
}

// protected virtual void Awake()
// {
//     if (GameController.instance != null && GameController.instance.currentBossRef != null)
//     {
//         bossHead = GameController.instance.currentBossRef.head;
//         bossBody = GameController.instance.currentBossRef.body;
//     }
// }
pub fn ws_awake<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    if let Some(gc) = GameController::instance() {
        if !comp_null(&gc.current_boss_ref) {
            let b = gc.current_boss_ref.clone().unwrap();
            let ws = this.m().weapon_script_mut();
            ws.boss_head = b.head.clone().map(|h| { let d: Gc<dyn BodyPartVirtual> = h; d });
            ws.boss_body = b.body.clone();
        }
    }
}

// protected virtual void Start()
// {
//     if (!lastForever)
//     {
//         StartCoroutine(AutoDestroyWeapon(timeToDestroy));
//     }
//     base.gameObject.name = weaponType.ToString();
//     SetRandomImage();
//     prefabExplosion = GetCurrentExplosionPrefab();
//     Awake();
// }
pub fn ws_start<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    if !this.weapon_script().last_forever {
        let t = this.weapon_script().time_to_destroy;
        coroutine::start_coroutine(&this.weapon_script().base, WeaponScript::auto_destroy_weapon(this.clone(), t));
    }
    let name = format!("{:?}", this.weapon_script().weapon_type);
    ws_go(this).m().name = name;
    this.clone().set_random_image();
    let p = this.clone().get_current_explosion_prefab();
    this.m().weapon_script_mut().prefab_explosion = p;
    ws_awake(this);
}

// protected virtual void Update()
// {
//     if (bossHead == null && GameController.instance.currentBossRef != null)
//     {
//         bossHead = GameController.instance.currentBossRef.head;
//         bossBody = GameController.instance.currentBossRef.body;
//     }
// }
pub fn ws_update<T: WeaponScriptVirtual + ?Sized>(this: &Gc<T>) {
    let gc = gcon();
    if !alive_bp(&this.weapon_script().boss_head) && !comp_null(&gc.current_boss_ref) {
        let b = gc.current_boss_ref.clone().unwrap();
        let ws = this.m().weapon_script_mut();
        ws.boss_head = b.head.clone().map(|h| { let d: Gc<dyn BodyPartVirtual> = h; d });
        ws.boss_body = b.body.clone();
    }
}

// ================================================================ SDK stand-ins (PORTING.md rule 6)

/// `new AndroidJavaObject(className, ...)`. PORT: no Android/Java SDKs on PC/Wii U: the class is "not
/// installed", so no object is made (null).
pub fn ajo_new(class_name: &str) -> Option<Gc<uc::AndroidJavaObject>> {
    let _ = class_name;
    None
}
/// `obj.Call(method, args...)` (void). PORT: no Java SDK on PC/Wii U: no-op (also on a null object, where the
/// device without the SDK would already have failed at the constructor).
pub fn ajo_call(obj: &Option<Gc<uc::AndroidJavaObject>>, method: &str) {
    let _ = (obj, method);
}
/// `obj.Call<string>(...)` / `obj.GetStatic<string>(...)`. PORT: no Java SDK: "".
pub fn ajo_string(obj: &Option<Gc<uc::AndroidJavaObject>>, member: &str) -> String {
    let _ = (obj, member);
    String::new()
}
/// `obj.Call<double>(...)`. PORT: no Java SDK: 0.
pub fn ajo_f64(obj: &Option<Gc<uc::AndroidJavaObject>>, member: &str) -> f64 {
    let _ = (obj, member);
    0.0
}
/// `obj.Call<bool>(...)`. PORT: no Java SDK: false.
pub fn ajo_bool(obj: &Option<Gc<uc::AndroidJavaObject>>, member: &str) -> bool {
    let _ = (obj, member);
    false
}
/// `obj.Call<long>(...)`. PORT: no Java SDK: 0.
pub fn ajo_i64(obj: &Option<Gc<uc::AndroidJavaObject>>, member: &str) -> i64 {
    let _ = (obj, member);
    0
}
/// `obj.Call<string[]>(...)`. PORT: no Java SDK: an empty array.
pub fn ajo_strings(obj: &Option<Gc<uc::AndroidJavaObject>>, member: &str) -> Vec<String> {
    let _ = (obj, member);
    Vec::new()
}

/// The parts of a PlayHaven native-event JSON object that PlayHavenManager.HandleNativeEvent reads
/// (`JsonMapper.ToObject(json)` then `(int)jsonData["hash"]`, `(string)jsonData["name"]`, `jsonData["data"]`).
/// (engine/json.rs LitJson; the exceptions LitJson throws are raised as panics, which the caller's Unity-style
/// guard logs.) Native events only come from the Android PlayHaven SDK, which is not on PC/Wii U.
pub fn playhaven_event_json(json: &str) -> (i32, String, Option<Gc<uc::JsonData>>) {
    let d = uc::JsonData::to_object(json).unwrap_or_else(|e| panic!("{e}"));
    let d = d.expect("NullReferenceException: jsonData");
    let item = |k: &str| d.item(k).unwrap_or_else(|e| panic!("{e}"));
    let hash = item("hash").expect("NullReferenceException: (int)jsonData[\"hash\"]").as_i32().unwrap_or_else(|e| panic!("{e}"));
    let name = match item("name") { Some(n) => n.as_string().unwrap_or_else(|e| panic!("{e}")), None => String::new() };
    let data = item("data");
    (hash, name, data)
}

thread_local! {
    /// PlayHavenVGPHandler address -> its `purchases` Hashtable (requestId -> Purchase), in insertion order.
    static VGP_PURCHASES: std::cell::RefCell<std::collections::HashMap<usize, Vec<(i32, Option<Gc<crate::btb1::assembly_c_sharp_firstpass_play_haven::purchase::Purchase>>)>>> = Default::default();
}
/// The `Hashtable purchases` of one PlayHavenVGPHandler. PORT: uc::Hashtable is opaque; the table is kept here
/// per handler (keys are the int request ids, values the Purchase objects; iteration in insertion order).
pub fn vgp_purchases<R>(handler: usize, f: impl FnOnce(&mut Vec<(i32, Option<Gc<crate::btb1::assembly_c_sharp_firstpass_play_haven::purchase::Purchase>>)>) -> R) -> R {
    VGP_PURCHASES.with(|m| f(m.borrow_mut().entry(handler).or_default()))
}

// ================================================================ SaveFile <-> file (BinaryFormatter stand-in)

/// One pass over every field of SaveFile, in declaration order (SaveFile.cs), for both writing and reading.
/// PORT: BinaryFormatter's NRBF stream is replaced by this field-by-field binary layout ("BTB1SAVE" + version);
/// BinaryFormatter also serializes every field of the [Serializable] class, so the same fields round-trip.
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

fn visit_save_file(s: &mut SaveFile, v: &mut dyn SaveVisit) {
    use crate::btb1::assembly_c_sharp::costume_type::CostumeType;
    use crate::btb1::assembly_c_sharp::gh_ads::GHAds;
    use crate::btb1::assembly_c_sharp::office::Office;
    use crate::btb1::assembly_c_sharp::store_category::StoreCategory;
    use crate::btb1::assembly_c_sharp::store_item::StoreItem;
    use crate::btb1::assembly_c_sharp::weapon_category::WeaponCategory;
    use crate::btb1::assembly_c_sharp::weapon_type::WeaponType;
    v.dt(&mut s.g_h_ads_start_time);
    v.dt(&mut s.g_h_ads_end_time);
    en!(v, s.g_h_ads, GHAds);
    v.i32(&mut s.g_h_ads_max_show_count);
    v.i32(&mut s.g_h_ads_show_count_left);
    v.str(&mut s.g_h_ads_message);
    v.str(&mut s.ads_link);
    v.bool(&mut s.is_office_jerk_available);
    v.i32(&mut s.shown_times_boss2_ads);
    v.i32(&mut s.current_not_enough_coin_threshold);
    v.i32(&mut s.save_count);
    v.ts(&mut s.first_iap_purchase_time);
    en!(v, s.first_iap_item, StoreItem);
    v.str(&mut s.imei_id);
    v.bool(&mut s.is_test_user);
    v.bool(&mut s.need_to_reward_free_coin_task_on_start_up);
    v.i32(&mut s.last_free_coin_task);
    v.i32(&mut s.max_daily_free_coin_ads_count);
    v.f32(&mut s.play_haven_free_coin_wait_time);
    v.str(&mut s.latest_version);
    v.str(&mut s.update_time_stamp);
    v.f32(&mut s.death_ads_percentage);
    v.bool(&mut s.death_ads_show_on_first_day);
    v.f32(&mut s.death_ads_wait);
    v.f32(&mut s.death_ads_percentage_chart_boost);
    v.f32(&mut s.death_ads_percentage_play_haven);
    v.f32(&mut s.death_ads_percentage_game_hive);
    v.f32(&mut s.free_coins_ads_flurry);
    v.f32(&mut s.free_coins_ads_flurry_video);
    v.f32(&mut s.free_coins_ads_tapjoy);
    v.f32(&mut s.free_coins_ads_chart_boost);
    v.f32(&mut s.free_coins_ads_play_haven);
    v.f32(&mut s.free_coins_ads_aarki);
    v.f32(&mut s.free_coins_ads_sponsor_pay);
    v.f32(&mut s.free_diamonds_ads_flurry);
    v.f32(&mut s.free_diamonds_ads_flurry_video);
    v.f32(&mut s.free_diamonds_ads_tapjoy);
    v.f32(&mut s.free_diamonds_ads_chart_boost);
    v.f32(&mut s.free_diamonds_ads_play_haven);
    v.f32(&mut s.free_diamonds_ads_aarki);
    v.f32(&mut s.flurry_video_reward_coins);
    v.f32(&mut s.daily_reward_coin_base);
    v.f32(&mut s.daily_reward_coin_increment);
    v.f32(&mut s.play_haven_click_coin_reward);
    v.f32(&mut s.chart_boost_click_coin_reward);
    v.f32(&mut s.flurry_video_reward_diamonds);
    v.bool(&mut s.enabled_aarki);
    v.bool(&mut s.enabled_flurry);
    v.bool(&mut s.enabled_tapjoy);
    v.bool(&mut s.enabled_chartboost);
    v.dt(&mut s.sales_begin_time);
    v.dt(&mut s.sales_end_time);
    v.i32(&mut s.min_weapon_on_sale_count);
    v.f32(&mut s.master_on_sale_percentage);
    v.vi32(&mut s.on_sale_item_type);
    v.vi32(&mut s.on_sale_item_index);
    v.vf32(&mut s.on_sale_item_percentage);
    v.i32(&mut s.death_ads_game_hive_store_item);
    v.f32(&mut s.hours_to_show_announcement);
    v.i32(&mut s.die_count_to_show_diamond);
    v.i32(&mut s.first_diamond_reward);
    v.vbool(&mut s.new_unlocked_weapons);
    v.vbool(&mut s.new_unlocked_store_items);
    v.bool(&mut s.can_show_diamonds);
    v.bool(&mut s.show_diamond_iap4);
    v.i32(&mut s.free_diamond_press_count);
    v.dt(&mut s.last_server_checked_time);
    v.i32(&mut s.tap_joy_com_shown_count);
    v.i32(&mut s.max_tap_joy_com_show_count);
    v.bool(&mut s.previous_weapon_button_on);
    v.bool(&mut s.do_unrealistic_ouch);
    v.bool(&mut s.do_unrealistic_ouch_female);
    v.f32(&mut s.coins);
    v.f32(&mut s.diamonds);
    en!(v, s.last_used_costume, CostumeType);
    en!(v, s.last_used_office, Office);
    v.vi32(&mut s.store_purchase_count);
    v.i32(&mut s.first_purchase_alert_show_count);
    v.bool(&mut s.has_shown_purchase_alert_today);
    v.bool(&mut s.already_showed_one_buddy_dead_task);
    v.bool(&mut s.already_showed_one_boss_dead_task);
    v.dt(&mut s.sale_time_begin);
    v.vi32(&mut s.tutorial_save);
    v.bool(&mut s.is_in_tutorial_sequence);
    v.dt(&mut s.last_daily_reward_date);
    v.dt(&mut s.last_played_time);
    v.i32(&mut s.played_consective_days);
    v.i32(&mut s.can_view_ads_count);
    v.i32(&mut s.can_view_dead_ads_count);
    en!(v, s.current_weapon, WeaponType);
    v.vi32(&mut s.weapon_levels);
    v.vstr(&mut s.most_recent_weapons);
    v.vbool(&mut s.fav_weapons);
    en!(v, s.current_weapon_category, WeaponCategory);
    en!(v, s.current_store_category, StoreCategory);
    v.str(&mut s.app_version);
    v.i32(&mut s.revive_count);
    v.str(&mut s.gh_udid);
    v.f32(&mut s.volume);
    v.f32(&mut s.buddy_voice);
    v.f32(&mut s.boss_voice);
    v.bool(&mut s.message_on);
    v.bool(&mut s.hint_on);
    v.bool(&mut s.show_fav_bar);
    v.i32(&mut s.player_language);
    v.vi32(&mut s.free_coins_tasks_shown_count);
    v.vstr(&mut s.saved_iap_name);
    v.vstr(&mut s.saved_iap_description);
    v.vstr(&mut s.saved_iap_price);
    v.vi32(&mut s.buddy_die_count);
    v.f32(&mut s.total_coins_earnt);
    v.dt(&mut s.installed_time);
    v.ts(&mut s.time_elapsed);
    v.i32(&mut s.weapons_upgraded);
    v.i32(&mut s.weapons_bought);
    v.i32(&mut s.iap_count);
    v.f32(&mut s.iap_amount);
    v.f32(&mut s.coins_earnt_iap);
    v.f32(&mut s.coins_earnt_ads);
    v.f32(&mut s.coins_earnt_offer_wall);
    v.f32(&mut s.coins_earnt_daily_reward);
    v.f32(&mut s.coins_earnt_free_coins_task);
    v.i32(&mut s.revives_used);
    v.i32(&mut s.total_die_count);
    v.i32(&mut s.total_room_owned);
    v.i32(&mut s.free_coin_press_count);
    v.i32(&mut s.total_boss_owned);
    v.vu8(&mut s.last_iap_receipt);
    v.str(&mut s.last_iap_product_id);
    v.i32(&mut s.coins_earnt_tapjoy);
}

const SAVE_MAGIC: &[u8; 8] = b"BTB1SAVE";
const SAVE_VERSION: i32 = 1;

/// `binaryFormatter.Serialize(stream, saveFile)`: the bytes of one SaveFile.
pub fn save_file_to_bytes(s: &Gc<SaveFile>) -> Vec<u8> {
    let mut w = SaveWriter(SAVE_MAGIC.to_vec());
    let mut ver = SAVE_VERSION;
    w.i32(&mut ver);
    visit_save_file(s.m(), &mut w);
    w.0
}
/// `binaryFormatter.Deserialize(stream)`: Err(reason) where BinaryFormatter throws a SerializationException.
pub fn save_file_from_bytes(b: &[u8]) -> Result<Gc<SaveFile>, String> {
    if b.len() < 12 || &b[..8] != SAVE_MAGIC { return Err("not a BTB1 save file".to_string()); }
    let mut r = SaveReader { b, p: 8, bad: false };
    let mut ver = 0;
    r.i32(&mut ver);
    if ver != SAVE_VERSION { return Err(format!("unknown save file version {ver}")); }
    let mut s = SaveFile::default();
    visit_save_file(&mut s, &mut r);
    if r.bad { return Err("End of Stream encountered before parsing was completed.".to_string()); }
    Ok(Gc::new(s))
}

