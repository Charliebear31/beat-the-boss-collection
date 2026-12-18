//! Unity's by-name script calls: `SendMessage` / `BroadcastMessage` / `SendMessageUpwards` (with
//! SendMessageOptions), `MonoBehaviour.Invoke` / `InvokeRepeating` / `CancelInvoke` / `IsInvoking`, and the
//! application messages sent to every script (`OnApplicationPause`, `OnApplicationFocus`,
//! `OnLevelWasLoaded`).
//!
//! Rust has no reflection, so the game registers the methods that are called by name
//! (`register_method::<T>(class, name, handler)`, one table per script type, btb1/messages.rs). A handler gets
//! the receiving component's slot and the C# `object` argument (None = no argument / null).
//!
//! Unity semantics kept here:
//! - SendMessage calls every MonoBehaviour on the GameObject that has the method, in component order,
//!   disabled behaviours included; an inactive GameObject receives nothing. BroadcastMessage walks the object
//!   and its children depth first (inactive objects and their subtrees skipped); SendMessageUpwards walks the
//!   object and its parents. With RequireReceiver (the default) and no receiver Unity logs
//!   "SendMessage <name> has no receiver!" as an error.
//! - Invoke/InvokeRepeating are delayed calls owned by the behaviour (DelayedCallManager), in scaled time:
//!   they run after Update and the frame coroutines, once `Time.time` reached their time (a delay of exactly
//!   0 = the next frame's pass, Unity's CallDelayed frame stamp). They keep running while the behaviour is
//!   disabled or its GameObject is inactive (unlike coroutines) and end when the behaviour is destroyed.
//!   A repeating call advances by
//!   `repeatRate` from its previous time and runs at most once per frame.
//!   PORT: Unity runs coroutines and delayed calls from one time-sorted queue; here the frame coroutines
//!   resume first, then the due calls (the order between a coroutine and an Invoke due in the same frame can
//!   differ).

use super::gc::{Gc, WeakGc};
use super::scene::{world, Base, CompSlot, GameObject};
use std::any::{Any, TypeId};
use std::cell::{Cell, RefCell};
use std::collections::HashMap;
use std::rc::Rc;

/// The C# `object` a message carries (None = null / no argument). Same type as `unity_compat::Object`.
pub type Arg = Option<Rc<dyn Any>>;

/// A method callable by name: (the receiving component, the argument).
pub type Handler = Rc<dyn Fn(&CompSlot, &Arg)>;

/// `UnityEngine.SendMessageOptions`.
#[repr(i32)]
#[derive(Clone, Copy, Debug, Default, PartialEq, Eq, Hash)]
pub enum SendMessageOptions {
    #[default]
    RequireReceiver = 0,
    DontRequireReceiver = 1,
}

thread_local! {
    /// (script type, method name) -> (C# class name, handler).
    static METHODS: RefCell<HashMap<(TypeId, String), (&'static str, Handler)>> = RefCell::new(HashMap::new());
}

/// Registers `T.<name>` as callable by name (SendMessage, Invoke, the application messages).
pub fn register_method<T: Any>(class: &'static str, name: &str, f: impl Fn(&CompSlot, &Arg) + 'static) {
    register_method_id(super::gc::any_type_id::<T>(), class, name, Rc::new(f));
}

/// `register_method` by the script's `CompSlot.any` type id (`gc::any_type_id::<T>()`).
pub fn register_method_id(type_id: TypeId, class: &'static str, name: &str, f: Handler) {
    METHODS.with(|m| { m.borrow_mut().insert((type_id, name.to_string()), (class, f)); });
}

thread_local! {
    /// (component type name as `Component::type_name` reports it, method name) -> handler.
    static METHODS_BY_CLASS: RefCell<HashMap<(String, String), Handler>> = RefCell::new(HashMap::new());
}

/// `register_method` by the script's class name (`Component::type_name()`), for code that has no type at hand.
pub fn register_method_by_class(class: &str, name: &str, f: Handler) {
    METHODS_BY_CLASS.with(|m| { m.borrow_mut().insert((class.to_string(), name.to_string()), f); });
}

/// The registered method `name` of the component in `slot`, if its type has one.
pub fn find_method(slot: &CompSlot, name: &str) -> Option<(&'static str, Handler)> {
    let tid = (*slot.any).type_id();
    if let Some(h) = METHODS.with(|m| m.borrow().get(&(tid, name.to_string())).cloned()) { return Some(h); }
    let class = slot.c.type_name();
    METHODS_BY_CLASS.with(|m| m.borrow().get(&(class.to_string(), name.to_string())).cloned()).map(|h| (class, h))
}

/// Calls method `name` on one component (Unity logs an exception the receiver throws and goes on).
/// False when the component's type has no such method or the component is destroyed.
pub fn call_method(slot: &CompSlot, name: &str, arg: &Arg) -> bool {
    if slot.c.base().is_destroyed() { return false; }
    let Some((class, f)) = find_method(slot, name) else { return false };
    let s = slot.clone();
    super::guard::call(class, name, || f(&s, arg));
    true
}

/// The component slot a script's `Base` belongs to (the `this` of a MonoBehaviour method).
pub fn slot_of(owner: &Base) -> Option<CompSlot> {
    let go = owner.game_object.upgrade()?;
    go.comps.iter().find(|s| core::ptr::eq(s.c.base() as *const Base, owner as *const Base)).cloned()
}

/// Every live component on `go` that has method `name` gets it (in component order). Returns whether any did.
fn deliver(go: &Gc<GameObject>, name: &str, arg: &Arg) -> bool {
    let slots: Vec<CompSlot> = go.comps.clone();
    let mut got = false;
    for s in &slots {
        if call_method(s, name, arg) { got = true; }
    }
    got
}

fn no_receiver(what: &str, name: &str, opts: SendMessageOptions) {
    if opts == SendMessageOptions::RequireReceiver {
        crate::error!("{what} {name} has no receiver!");
    }
}

/// `go.SendMessage(name, arg, options)`.
pub fn send_message(go: &Gc<GameObject>, name: &str, arg: Arg, opts: SendMessageOptions) -> bool {
    let got = !go.destroyed && go.active_in_hierarchy() && deliver(go, name, &arg);
    if !got { no_receiver("SendMessage", name, opts); }
    got
}

/// `go.BroadcastMessage(name, arg, options)`: the object and its children, depth first.
pub fn broadcast_message(go: &Gc<GameObject>, name: &str, arg: Arg, opts: SendMessageOptions) -> bool {
    fn walk(g: &Gc<GameObject>, name: &str, arg: &Arg, got: &mut bool) {
        if g.destroyed || !g.active_in_hierarchy() { return; }
        if deliver(g, name, arg) { *got = true; }
        for ch in g.transform.children.clone() { walk(&ch.game_object(), name, arg, got); }
    }
    let mut got = false;
    walk(go, name, &arg, &mut got);
    if !got { no_receiver("BroadcastMessage", name, opts); }
    got
}

/// `go.SendMessageUpwards(name, arg, options)`: the object, then each parent up to the root.
pub fn send_message_upwards(go: &Gc<GameObject>, name: &str, arg: Arg, opts: SendMessageOptions) -> bool {
    let mut got = false;
    let mut t = Some(go.transform.clone());
    while let Some(tr) = t {
        let g = tr.game_object();
        if !g.destroyed && g.active_in_hierarchy() && deliver(&g, name, &arg) { got = true; }
        t = tr.parent();
    }
    if !got { no_receiver("SendMessageUpwards", name, opts); }
    got
}

/// A message Unity sends to every script of every active GameObject (OnApplicationPause / OnApplicationFocus /
/// OnLevelWasLoaded): each live, awoken behaviour whose type registered `name`, in creation order (disabled
/// behaviours too, like SendMessage). Returns how many got it.
pub fn send_to_all(name: &str, arg: Arg) -> usize {
    let list: Vec<CompSlot> = world().behaviours.clone();
    let mut n = 0;
    for s in &list {
        let b = s.c.base();
        if b.destroyed || !b.awoken { continue; }
        let Some(go) = b.game_object.upgrade() else { continue };
        if go.destroyed || !go.active_in_hierarchy() { continue; }
        if call_method(s, name, &arg) { n += 1; }
    }
    n
}

/// The application lost (true) or regained (false) the foreground: `OnApplicationPause(paused)`.
pub fn application_pause(paused: bool) -> usize { send_to_all("OnApplicationPause", Some(Rc::new(paused))) }
/// The application window gained (true) or lost (false) the focus: `OnApplicationFocus(focus)`.
pub fn application_focus(focus: bool) -> usize {
    super::application::set_focused(focus);
    send_to_all("OnApplicationFocus", Some(Rc::new(focus)))
}
/// A level finished loading (Application.LoadLevel): `OnLevelWasLoaded(level)` to every active script.
pub fn level_was_loaded(level: i32) -> usize { send_to_all("OnLevelWasLoaded", Some(Rc::new(level))) }

// ---------------------------------------------------------------- Invoke (DelayedCallManager)

/// What a delayed call runs.
#[derive(Clone)]
enum Target {
    /// `Invoke("Name", t)`: the registered method, looked up on the owner when it runs.
    ByName,
    /// A typed port of `Invoke("Name", t)` whose target method the caller passes directly.
    Func(Rc<dyn Fn()>),
}

struct Delayed {
    id: u64,
    /// The owning behaviour (component address) and its GameObject.
    owner: usize,
    owner_go: WeakGc<GameObject>,
    name: String,
    /// Scaled time it runs at.
    time: f32,
    /// Repeat rate (None = once).
    rate: Option<f32>,
    target: Target,
    /// Unity's Callback.frame: the frame it last ran in, or (delay exactly 0) the frame it was made in; it does
    /// not run again in that frame. None = may run in any frame.
    frame: Option<u64>,
}

thread_local! {
    static DELAYED: RefCell<Vec<Delayed>> = const { RefCell::new(Vec::new()) };
    static NEXT_ID: Cell<u64> = const { Cell::new(0) };
}

fn schedule(owner: &Base, name: &str, delay: f32, rate: Option<f32>, target: Target) {
    let Some(slot) = slot_of(owner) else {
        crate::warn!("Invoke(\"{name}\"): the behaviour is not on a GameObject");
        return;
    };
    let id = NEXT_ID.with(|n| { n.set(n.get() + 1); n.get() });
    let d = Delayed {
        id,
        owner: slot.c.addr(),
        owner_go: owner.game_object.clone(),
        name: name.to_string(),
        time: super::time::time() + delay,
        rate,
        target,
        // DelayedCallManager::CallDelayed: frame = -1, or the current frame when the delay is 0 (so
        // `Invoke(name, 0)` runs in the next frame's pass, not in this one).
        frame: if delay == 0.0 { Some(super::time::frame_count()) } else { None },
    };
    DELAYED.with(|l| l.borrow_mut().push(d));
}

fn check_method(owner: &Base, name: &str) -> bool {
    let Some(slot) = slot_of(owner) else { return false };
    if find_method(&slot, name).is_some() { return true; }
    crate::error!("Trying to Invoke method: {}.{} couldn't be called.", slot.c.type_name(), name);
    false
}

/// `MonoBehaviour.Invoke(name, time)`: calls the registered method `name` on `owner` after `time` seconds.
pub fn invoke(owner: &Base, name: &str, time: f32) {
    if check_method(owner, name) { schedule(owner, name, time, None, Target::ByName); }
}
/// `MonoBehaviour.InvokeRepeating(name, time, repeatRate)`.
pub fn invoke_repeating(owner: &Base, name: &str, time: f32, repeat_rate: f32) {
    if check_method(owner, name) { schedule(owner, name, time, Some(repeat_rate), Target::ByName); }
}
/// `Invoke("Name", time)` where the port passes the target method itself (`f`); `name` is kept for
/// CancelInvoke / IsInvoking.
pub fn invoke_fn(owner: &Base, name: &str, time: f32, f: impl Fn() + 'static) {
    schedule(owner, name, time, None, Target::Func(Rc::new(f)));
}
/// `invoke_fn` for a call that runs once (a closure that may consume what it captured).
pub fn invoke_fn_once(owner: &Base, name: &str, time: f32, f: impl FnOnce() + 'static) {
    let cell = RefCell::new(Some(f));
    invoke_fn(owner, name, time, move || { if let Some(f) = cell.borrow_mut().take() { f() } });
}
/// `InvokeRepeating("Name", time, repeatRate)` with the target method passed directly.
pub fn invoke_repeating_fn(owner: &Base, name: &str, time: f32, repeat_rate: f32, f: Rc<dyn Fn()>) {
    schedule(owner, name, time, Some(repeat_rate), Target::Func(f));
}

fn owner_addr(owner: &Base) -> Option<usize> { slot_of(owner).map(|s| s.c.addr()) }

/// `CancelInvoke()` (None) / `CancelInvoke(name)`: drops this behaviour's delayed calls.
pub fn cancel_invoke(owner: &Base, name: Option<&str>) {
    let Some(a) = owner_addr(owner) else { return };
    DELAYED.with(|l| l.borrow_mut().retain(|d| !(d.owner == a && name.map(|n| d.name == n).unwrap_or(true))));
}

/// `IsInvoking()` (None) / `IsInvoking(name)`.
pub fn is_invoking(owner: &Base, name: Option<&str>) -> bool {
    let Some(a) = owner_addr(owner) else { return false };
    DELAYED.with(|l| l.borrow().iter().any(|d| d.owner == a && name.map(|n| d.name == n).unwrap_or(true)))
}

/// The owner of a delayed call if it is still alive (not destroyed).
fn live_owner(owner: usize, go: &WeakGc<GameObject>) -> Option<CompSlot> {
    let g = go.upgrade()?;
    if g.destroyed { return None; }
    g.comps.iter().find(|s| s.c.addr() == owner && !s.c.base().is_destroyed()).cloned()
}

/// Runs the delayed calls that are due (engine tick, after Update and the frame coroutines).
pub fn run_invokes() {
    // DelayedCallManager::Update: every call whose time has come, in time order, except one stamped with this
    // frame (made with delay 0 this frame, or a repeating call that already ran this frame).
    let frame = super::time::frame_count();
    let now = super::time::time();
    // Due calls in time order (ties: scheduling order), each looked up again before it runs (an earlier call
    // may have cancelled it). Calls made while these run are not due before the next frame.
    let mut due: Vec<(f32, u64)> = DELAYED.with(|l| l.borrow().iter().filter(|d| d.time <= now && d.frame != Some(frame)).map(|d| (d.time, d.id)).collect());
    due.sort_by(|a, b| a.0.partial_cmp(&b.0).unwrap_or(core::cmp::Ordering::Equal).then(a.1.cmp(&b.1)));
    for (_, id) in due {
        let job = DELAYED.with(|l| {
            let mut l = l.borrow_mut();
            let i = l.iter().position(|d| d.id == id)?;
            let d = &mut l[i];
            let info = (d.owner, d.owner_go.clone(), d.name.clone(), d.target.clone());
            match d.rate {
                Some(r) => { d.time += r.max(0.0); d.frame = Some(frame); }
                None => { l.remove(i); }
            }
            Some(info)
        });
        let Some((owner, go, name, target)) = job else { continue };
        let Some(slot) = live_owner(owner, &go) else {
            // The behaviour is gone: its delayed calls go with it.
            DELAYED.with(|l| l.borrow_mut().retain(|d| d.owner != owner));
            continue;
        };
        match target {
            Target::ByName => { call_method(&slot, &name, &None); }
            Target::Func(f) => { super::guard::call(slot.c.type_name(), &name, || f()); }
        }
    }
}

/// Test hook: forget every delayed call.
#[cfg(test)]
pub(crate) fn reset() { DELAYED.with(|l| l.borrow_mut().clear()); }

#[cfg(test)]
mod tests {
    use super::*;
    use crate::engine::coroutine::{next_frame, start_coroutine, start_coroutine_named, stop_coroutine_named};
    use crate::engine::input::RawInput;
    use crate::engine::scene::{add_component, destroy, destroy_component, set_active, set_enabled, set_parent, Component};
    use crate::engine::time;

    type Log = Rc<RefCell<Vec<String>>>;

    /// A script with the by-name methods "Ping" (logs "<tag> Ping <frame> <arg>") and, when `in_update` is set,
    /// an Update that schedules `Invoke("Ping", delay)` once.
    struct Probe {
        base: Base,
        tag: &'static str,
        log: Log,
        in_update: Cell<Option<f32>>,
    }
    impl Component for Probe {
        crate::component_base!(Probe);
        fn update(self: Gc<Self>) {
            if let Some(d) = self.in_update.take() {
                self.log.borrow_mut().push(format!("{} scheduled {}", self.tag, time::frame_count()));
                invoke(&self.base, "Ping", d);
            }
        }
    }

    /// Another script type with no methods registered.
    struct Mute {
        base: Base,
    }
    impl Component for Mute {
        crate::component_base!(Mute);
    }

    const DT: f32 = 0.125; // exact in binary, so times add up without rounding

    fn tick() { crate::engine::tick(DT, RawInput::default()); }

    fn arg_text(a: &Arg) -> String {
        match a {
            None => "null".into(),
            Some(r) => r.downcast_ref::<i32>().map(|v| v.to_string()).or_else(|| r.downcast_ref::<bool>().map(|v| v.to_string())).unwrap_or_else(|| "?".into()),
        }
    }

    fn register() {
        register_method::<Probe>("Probe", "Ping", |s, a| {
            let p = s.get::<Probe>().unwrap();
            p.log.borrow_mut().push(format!("{} Ping {} {}", p.tag, time::frame_count(), arg_text(a)));
        });
        register_method::<Probe>("Probe", "OnApplicationPause", |s, a| {
            let p = s.get::<Probe>().unwrap();
            p.log.borrow_mut().push(format!("{} pause {}", p.tag, arg_text(a)));
        });
    }

    fn probe(go: &Gc<GameObject>, tag: &'static str, log: &Log) -> Gc<Probe> {
        add_component(go, Probe { base: Base::default(), tag, log: log.clone(), in_update: Cell::new(None) })
    }

    fn setup() -> (Gc<GameObject>, Gc<Probe>, Log) {
        reset();
        register();
        let log: Log = Rc::new(RefCell::new(Vec::new()));
        let go = GameObject::new("P");
        let p = probe(&go, "a", &log);
        tick();
        (go, p, log)
    }

    fn pings(log: &Log) -> Vec<String> { log.borrow().iter().filter(|l| l.contains(" Ping ")).cloned().collect() }

    // ------------------------------------------------------------ Invoke

    #[test]
    fn invoke_runs_once_when_its_time_comes() {
        let (_go, p, log) = setup();
        let t0 = time::time();
        invoke(&p.base, "Ping", 0.25);
        assert!(is_invoking(&p.base, Some("Ping")));
        assert!(is_invoking(&p.base, None));
        let mut at = Vec::new();
        for _ in 0..6 {
            let n = pings(&log).len();
            tick();
            if pings(&log).len() > n { at.push(time::time()); }
        }
        assert_eq!(at, vec![t0 + 0.25], "one call, in the first frame whose time reached t0 + 0.25");
        assert!(!is_invoking(&p.base, None));
    }

    #[test]
    fn invoke_zero_from_update_runs_next_frame() {
        let (_go, p, log) = setup();
        p.in_update.set(Some(0.0));
        tick();
        tick();
        tick();
        let l = log.borrow().clone();
        let f: u64 = l[0].strip_prefix("a scheduled ").unwrap().parse().unwrap();
        assert_eq!(l[1], format!("a Ping {} null", f + 1), "Invoke(name, 0) is not run in the frame that made it");
        assert_eq!(l.len(), 2);
    }

    #[test]
    fn invoke_repeating_and_cancel() {
        let (_go, p, log) = setup();
        let f0 = time::frame_count();
        invoke_repeating(&p.base, "Ping", 0.25, 0.25);
        for _ in 0..8 { tick(); }
        // Due at t0 + 0.25, 0.5, 0.75, 1.0: every second frame at dt = 0.125.
        let want: Vec<String> = [2u64, 4, 6, 8].iter().map(|k| format!("a Ping {} null", f0 + k)).collect();
        assert_eq!(pings(&log), want);
        assert!(is_invoking(&p.base, Some("Ping")));
        cancel_invoke(&p.base, Some("Ping"));
        assert!(!is_invoking(&p.base, None));
        for _ in 0..4 { tick(); }
        assert_eq!(pings(&log).len(), 4);
    }

    #[test]
    fn invoke_repeating_faster_than_frames_runs_once_per_frame() {
        let (_go, p, log) = setup();
        invoke_repeating(&p.base, "Ping", 0.0, 0.01);
        for _ in 0..5 { tick(); }
        let frames: Vec<String> = pings(&log);
        assert_eq!(frames.len(), 5, "{frames:?}");
        cancel_invoke(&p.base, None);
    }

    #[test]
    fn invoke_survives_disable_and_inactive_but_not_destroy() {
        let (go, p, log) = setup();
        invoke(&p.base, "Ping", 0.125);
        set_enabled(&CompSlot::of(&p).c, false);
        set_active(&go, false);
        tick();
        assert_eq!(pings(&log).len(), 1, "a disabled script on an inactive object still gets its Invoke");

        set_active(&go, true);
        // Destroy is done at the end of the frame (the next tick here), before the call is due.
        invoke(&p.base, "Ping", 0.25);
        destroy(&go);
        for _ in 0..3 { tick(); }
        assert_eq!(pings(&log).len(), 1, "a destroyed script's Invoke never runs");
    }

    #[test]
    fn invoke_dies_with_destroyed_component() {
        let (_go, p, log) = setup();
        invoke(&p.base, "Ping", 0.25);
        destroy_component(&CompSlot::of(&p));
        for _ in 0..3 { tick(); }
        assert!(pings(&log).is_empty());
    }

    #[test]
    fn invoke_unknown_method_is_not_scheduled_and_invoke_fn_cancels_by_name() {
        let (_go, p, _log) = setup();
        invoke(&p.base, "NoSuchMethod", 0.0);
        assert!(!is_invoking(&p.base, None));
        let ran = Rc::new(Cell::new(0));
        let r = ran.clone();
        invoke_fn(&p.base, "Later", 0.125, move || r.set(r.get() + 1));
        let r2 = ran.clone();
        invoke_fn_once(&p.base, "Other", 0.125, move || r2.set(r2.get() + 10));
        cancel_invoke(&p.base, Some("Later"));
        tick();
        tick();
        assert_eq!(ran.get(), 10);
    }

    // ------------------------------------------------------------ named coroutines

    #[test]
    fn stop_coroutine_by_name_stops_only_that_name_on_that_script() {
        let (go, p, log) = setup();
        let q = probe(&go, "b", &log);
        tick();
        let count = |name: &'static str, owner: &Gc<Probe>| {
            let c = Rc::new(Cell::new(0));
            let c2 = c.clone();
            let fut = async move { loop { c2.set(c2.get() + 1); next_frame().await; } };
            match name {
                "" => { start_coroutine(&owner.base, fut); }
                n => { start_coroutine_named(&owner.base, n, fut); }
            }
            c
        };
        let a1 = count("Loop", &p);
        let a2 = count("Loop", &p);
        let other = count("Other", &p);
        let anon = count("", &p);
        let b = count("Loop", &q);
        // Each ran to its first yield at once.
        for c in [&a1, &a2, &other, &anon, &b] { assert_eq!(c.get(), 1); }
        tick();
        for c in [&a1, &a2, &other, &anon, &b] { assert_eq!(c.get(), 2); }
        stop_coroutine_named(&p.base, "Loop");
        tick();
        tick();
        assert_eq!((a1.get(), a2.get()), (2, 2), "both 'Loop' coroutines of script a stopped");
        assert_eq!((other.get(), anon.get(), b.get()), (4, 4, 4), "other names, unnamed ones and other scripts run on");
        let _ = log;
    }

    #[test]
    fn set_coroutine_name_makes_it_stoppable_by_name() {
        let (_go, p, _log) = setup();
        let c = Rc::new(Cell::new(0));
        let c2 = c.clone();
        let id = start_coroutine(&p.base, async move { loop { c2.set(c2.get() + 1); next_frame().await; } });
        crate::engine::coroutine::set_coroutine_name(id, "Named");
        assert!(crate::engine::coroutine::is_running(id));
        stop_coroutine_named(&p.base, "Named");
        tick();
        assert_eq!(c.get(), 1);
        assert!(!crate::engine::coroutine::is_running(id));
    }

    // ------------------------------------------------------------ SendMessage

    #[test]
    fn send_message_reaches_every_script_with_the_method_including_disabled() {
        let (go, p, log) = setup();
        add_component(&go, Mute { base: Base::default() });
        let q = probe(&go, "b", &log);
        set_enabled(&CompSlot::of(&q).c, false);
        assert!(send_message(&go, "Ping", Some(Rc::new(5i32)), SendMessageOptions::RequireReceiver));
        let f = time::frame_count();
        assert_eq!(pings(&log), vec![format!("a Ping {f} 5"), format!("b Ping {f} 5")]);
        assert!(!send_message(&go, "Missing", None, SendMessageOptions::DontRequireReceiver));
        assert!(!send_message(&go, "Missing", None, SendMessageOptions::RequireReceiver));
        set_active(&go, false);
        assert!(!send_message(&go, "Ping", None, SendMessageOptions::DontRequireReceiver), "inactive objects get nothing");
        assert_eq!(pings(&log).len(), 2);
        let _ = p;
    }

    #[test]
    fn broadcast_goes_down_and_upwards_goes_up() {
        let (root, _p, log) = setup();
        let child = GameObject::new("C");
        probe(&child, "child", &log);
        set_parent(&child.transform, Some(&root.transform), false);
        let grand = GameObject::new("G");
        probe(&grand, "grand", &log);
        set_parent(&grand.transform, Some(&child.transform), false);
        let off = GameObject::new("Off");
        probe(&off, "off", &log);
        set_parent(&off.transform, Some(&root.transform), false);
        set_active(&off, false);
        let f = time::frame_count();

        assert!(broadcast_message(&root, "Ping", None, SendMessageOptions::RequireReceiver));
        assert_eq!(pings(&log), vec![format!("a Ping {f} null"), format!("child Ping {f} null"), format!("grand Ping {f} null")]);
        log.borrow_mut().clear();

        assert!(send_message_upwards(&grand, "Ping", None, SendMessageOptions::RequireReceiver));
        assert_eq!(pings(&log), vec![format!("grand Ping {f} null"), format!("child Ping {f} null"), format!("a Ping {f} null")]);
    }

    #[test]
    fn application_pause_goes_to_every_script_with_the_method() {
        let (_go, _p, log) = setup();
        let other = GameObject::new("Other");
        probe(&other, "o", &log);
        add_component(&other, Mute { base: Base::default() });
        tick();
        assert_eq!(application_pause(true), 2);
        let mut l: Vec<String> = log.borrow().iter().filter(|l| l.contains("pause")).cloned().collect();
        l.sort();
        assert_eq!(l, vec!["a pause true".to_string(), "o pause true".to_string()]);
    }
}
