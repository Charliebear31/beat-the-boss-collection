//! Unity coroutines as Rust async: `IEnumerator Foo()` becomes `async fn foo(this: Gc<Self>)` and is
//! started with `start_coroutine(&self.base, foo(this))`. Yields:
//! - `yield return null`                 -> `next_frame().await`
//! - `yield return new WaitForFixedUpdate()` -> `wait_fixed().await`
//! - `yield return new WaitForSeconds(t)` -> `wait_seconds(t).await` (scaled time)
//! - `WaitForSecondsRealtime(t)`          -> `wait_realtime(t).await`
//! - `yield return StartCoroutine(x)`     -> `x.await`
//! - `WaitUntil(f)` / `WaitWhile(f)`       -> `wait_until(f).await` / `wait_until(|| !f()).await`
//! Coroutines resume after Update (frame waits) or after FixedUpdate (fixed waits), like Unity. They stop
//! when their component is disabled/destroyed or its GameObject is deactivated.

use super::gc::Gc;
use super::scene::{world, Base, Coroutine};
use core::future::Future;
use core::pin::Pin;
use core::task::{Context, Poll, RawWaker, RawWakerVTable, Waker};
use std::cell::Cell;

#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub enum Phase {
    Frame,
    Fixed,
    /// After the frame's cameras and OnGUI (`yield return new WaitForEndOfFrame()`).
    EndOfFrame,
}

thread_local! {
    static PHASE: Cell<Phase> = const { Cell::new(Phase::Frame) };
}

pub type CoroutineId = u64;

pub fn start_coroutine(owner: &Base, fut: impl Future<Output = ()> + 'static) -> CoroutineId {
    start(owner, None, Box::pin(fut))
}

fn start(owner: &Base, name: Option<String>, fut: core::pin::Pin<Box<dyn Future<Output = ()>>>) -> CoroutineId {
    let mut w = world();
    w.next_coroutine += 1;
    let id = w.next_coroutine;
    let go = owner.game_object();
    let owner_addr = owner_addr(owner);
    let c = Coroutine { owner: owner_addr, owner_go: go.downgrade(), fut, id, name, polls: 0, last_frame: 0 };
    w.new_coroutines.push(c);
    // Unity runs a new coroutine up to its first yield right away.
    run_new();
    id
}

fn owner_addr(owner: &Base) -> usize {
    let go = owner.game_object();
    go.comps.iter().find(|s| core::ptr::eq(s.c.base() as *const Base, owner as *const Base)).map(|s| s.c.addr()).unwrap_or(0)
}

/// `StartCoroutine("Name")` / `StartCoroutine("Name", arg)`: `fut` is the named IEnumerator method called with
/// the argument; the coroutine is remembered under `name` for `StopCoroutine("Name")`.
pub fn start_coroutine_named(owner: &Base, name: &str, fut: impl Future<Output = ()> + 'static) -> CoroutineId {
    start(owner, Some(name.to_string()), Box::pin(fut))
}

/// `StartCoroutine("Name")` for an already made IEnumerator (a virtual IEnumerator method's result).
pub fn start_coroutine_named_boxed(owner: &Base, name: &str, fut: core::pin::Pin<Box<dyn Future<Output = ()>>>) -> CoroutineId {
    start(owner, Some(name.to_string()), fut)
}

/// `StopCoroutine("Name")`: stops every coroutine this behaviour started with `StartCoroutine("Name")` (not the
/// ones started from an IEnumerator, as in Unity).
pub fn stop_coroutine_named(owner: &Base, name: &str) {
    let addr = owner_addr(owner);
    if addr == 0 { return; }
    let mut w = world();
    let ids: Vec<u64> = w.coroutines.iter().chain(w.new_coroutines.iter()).filter(|c| c.owner == addr && c.name.as_deref() == Some(name)).map(|c| c.id).collect();
    w.stopped_coroutines.extend(ids);
}

/// Gives a running coroutine its `StartCoroutine("Name")` name (for ports that start the method's future
/// first and name it after).
pub fn set_coroutine_name(id: CoroutineId, name: &str) {
    let mut w = world();
    let w = &mut *w;
    if let Some(c) = w.coroutines.iter_mut().chain(w.new_coroutines.iter_mut()).find(|c| c.id == id) { c.name = Some(name.to_string()); }
}

/// Whether coroutine `id` is still running (started and not finished or stopped).
pub fn is_running(id: CoroutineId) -> bool {
    let w = world();
    !w.stopped_coroutines.contains(&id) && w.coroutines.iter().chain(w.new_coroutines.iter()).any(|c| c.id == id)
}

pub fn stop_coroutine(id: CoroutineId) { world().stopped_coroutines.push(id); }

/// Diagnostics: the live coroutines as <class> on '<object>' #id polls N last F.
pub fn describe() -> Vec<String> {
    let w = world();
    w.coroutines.iter().chain(w.new_coroutines.iter()).take(8).map(|c| {
        let go = c.owner_go.upgrade().map(|g| g.name.clone()).unwrap_or_else(|| "<gone>".into());
        format!("{} on '{go}' #{} polls {} last frame {}", owner_class(c), c.id, c.polls, c.last_frame)
    }).collect()
}

/// `MonoBehaviour.StopAllCoroutines()`: every coroutine started on this component (`owner` = its base).
pub fn stop_all_coroutines(owner: &Base) {
    let go = owner.game_object();
    let addr = go.comps.iter().find(|s| core::ptr::eq(s.c.base() as *const Base, owner as *const Base)).map(|s| s.c.addr()).unwrap_or(0);
    if addr == 0 { return; }
    let mut w = world();
    let ids: Vec<u64> = w.coroutines.iter().chain(w.new_coroutines.iter()).filter(|c| c.owner == addr).map(|c| c.id).collect();
    w.stopped_coroutines.extend(ids);
}

fn noop_waker() -> Waker {
    fn clone(_: *const ()) -> RawWaker { RawWaker::new(core::ptr::null(), &VTABLE) }
    fn noop(_: *const ()) {}
    static VTABLE: RawWakerVTable = RawWakerVTable::new(clone, noop, noop, noop);
    unsafe { Waker::from_raw(RawWaker::new(core::ptr::null(), &VTABLE)) }
}

/// What one step of a coroutine did.
enum Step {
    Pending,
    Done,
    /// It threw: Unity logs the exception and the coroutine is gone.
    Threw,
}

/// The owning script's class name (for the exception log line).
fn owner_class(c: &Coroutine) -> &'static str {
    c.owner_go
        .upgrade()
        .and_then(|g| g.comps.iter().find(|s| s.c.addr() == c.owner).map(|s| s.c.type_name()))
        .unwrap_or("Coroutine")
}

fn poll_one(c: &mut Coroutine) -> Step {
    let w = noop_waker();
    let mut cx = Context::from_waker(&w);
    let mut ready = false;
    c.polls += 1;
    c.last_frame = super::time::frame_count();
    let class = owner_class(c);
    let fut = &mut c.fut;
    let ok = super::guard::call(class, "coroutine", || {
        ready = matches!(fut.as_mut().poll(&mut cx), Poll::Ready(()));
    });
    if !ok { Step::Threw } else if ready { Step::Done } else { Step::Pending }
}

/// A coroutine whose step threw: its state machine stopped mid-step, so it is leaked, not dropped (no
/// destructor runs over half-moved locals).
fn discard_thrown(c: Coroutine) { core::mem::forget(c); }

fn run_new() {
    loop {
        let list = std::mem::take(&mut world().new_coroutines);
        if list.is_empty() { break; }
        for mut c in list {
            match poll_one(&mut c) {
                Step::Pending => world().coroutines.push(c),
                Step::Done => {}
                Step::Threw => discard_thrown(c),
            }
        }
    }
}

/// Resume every coroutine waiting on `phase`. Called by the frame loop.
pub fn resume(phase: Phase) {
    PHASE.with(|p| p.set(phase));
    let list = std::mem::take(&mut world().coroutines);
    let mut keep = Vec::with_capacity(list.len());
    for mut c in list {
        let stopped = world().stopped_coroutines.contains(&c.id);
        let alive = c.owner_go.upgrade().map(|g| !g.destroyed && g.active_in_hierarchy()).unwrap_or(false);
        if stopped || !alive { continue; }
        match poll_one(&mut c) {
            Step::Pending => keep.push(c),
            Step::Done => {}
            Step::Threw => discard_thrown(c),
        }
    }
    let mut w = world();
    keep.append(&mut w.coroutines);
    w.coroutines = keep;
    w.stopped_coroutines.clear();
    drop(w);
    run_new();
}

thread_local! {
    static FIXED_STEP: Cell<u64> = const { Cell::new(0) };
    static IN_FIXED_MSGS: Cell<bool> = const { Cell::new(false) };
    /// Diagnostics: (frame, mark, in frame phase) of the last frame wait that stayed pending.
    static LAST_WAIT: Cell<(u64, u64, bool)> = const { Cell::new((0, 0, false)) };
}

/// Diagnostics: the last pending frame wait as "frame F mark M phase P".
pub fn last_wait() -> String {
    let (f, m, p) = LAST_WAIT.with(|l| l.get());
    format!("frame {f} mark {m:#x} frame-phase {p}")
}

/// Called by the frame loop around each step's FixedUpdate messages.
pub(crate) fn fixed_messages(begin: bool) {
    if begin { FIXED_STEP.with(|s| s.set(s.get() + 1)); }
    IN_FIXED_MSGS.with(|f| f.set(begin));
}

/// Unity order: `yield return null` made during frame N resumes after Update of frame N+1;
/// WaitForFixedUpdate resumes after the FixedUpdate messages of the current step if made during them,
/// else after the next step's.
struct WaitPhase {
    phase: Phase,
    mark: Option<u64>,
}

impl Future for WaitPhase {
    type Output = ();
    fn poll(mut self: Pin<&mut Self>, _cx: &mut Context<'_>) -> Poll<()> {
        let cur_phase = PHASE.with(|p| p.get());
        let frame = super::time::frame_count();
        let step = FIXED_STEP.with(|s| s.get());
        match (self.phase, self.mark) {
            (Phase::Frame, None) => { self.mark = Some(frame); Poll::Pending }
            (Phase::Frame, Some(m)) => {
                if cur_phase == Phase::Frame && frame > m {
                    Poll::Ready(())
                } else {
                    LAST_WAIT.with(|l| l.set((frame, m, cur_phase == Phase::Frame)));
                    Poll::Pending
                }
            }
            (Phase::Fixed, None) => {
                let in_msgs = IN_FIXED_MSGS.with(|f| f.get());
                self.mark = Some(if in_msgs { step - 1 } else { step });
                Poll::Pending
            }
            (Phase::Fixed, Some(m)) => if cur_phase == Phase::Fixed && step > m { Poll::Ready(()) } else { Poll::Pending },
            // WaitForEndOfFrame made during frame N resumes at the end of frame N (after rendering).
            (Phase::EndOfFrame, None) => { self.mark = Some(frame); Poll::Pending }
            (Phase::EndOfFrame, Some(m)) => if cur_phase == Phase::EndOfFrame && frame >= m { Poll::Ready(()) } else { Poll::Pending },
        }
    }
}

pub fn next_frame() -> impl Future<Output = ()> { WaitPhase { phase: Phase::Frame, mark: None } }
pub fn wait_fixed() -> impl Future<Output = ()> { WaitPhase { phase: Phase::Fixed, mark: None } }
/// `yield return new WaitForEndOfFrame()`: resumes after this frame's cameras and OnGUI (engine::render).
pub fn wait_end_of_frame() -> impl Future<Output = ()> { WaitPhase { phase: Phase::EndOfFrame, mark: None } }

pub async fn wait_seconds(t: f32) {
    let end = super::time::time() + t;
    next_frame().await;
    while super::time::time() < end { next_frame().await; }
}

pub async fn wait_realtime(t: f32) {
    let end = super::time::unscaled_time() + t;
    next_frame().await;
    while super::time::unscaled_time() < end { next_frame().await; }
}

pub async fn wait_until(mut f: impl FnMut() -> bool) {
    while !f() { next_frame().await; }
}

/// Keeps a Gc alive inside an async block that only needs `&mut T` between awaits.
pub fn this<T>(g: &Gc<T>) -> Gc<T> { g.clone() }
