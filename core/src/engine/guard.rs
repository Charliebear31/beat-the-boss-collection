//! Unity's exception tolerance: an exception inside a script message (Awake, Start, Update, OnCollision...),
//! a coroutine step or an event callback is logged with the script and message name, that one call is
//! abandoned, and the game goes on. In the port a C# exception is a Rust panic (unwrap / expect on None =
//! NullReferenceException, index out of range, explicit `panic!` of a C# `throw`).
//!
//! How (wasm32, the PC and Wii U builds): the release core is panic=abort, so a panic cannot unwind
//! inside wasm (the prebuilt wasm32-wasip1 std is panic=abort; panic=unwind would need `-Zbuild-std`).
//! Instead `call` hands the closure to the host import `jg.guard_call`, which sets a wasm2c trap target
//! (setjmp) and calls back into the `jg_guard_entry` export. The panic hook records the message; the
//! abort that follows is a wasm `unreachable` trap, which wasm2c turns into a longjmp to that target. The
//! host restores the shadow stack pointer and call depth and returns the trap code; the core logs and goes
//! on. The abandoned Rust frames run no destructors (their memory leaks; Rc counts stay high) - the same
//! state a C# method leaves when it throws halfway through, plus leaks. A RefCell borrowed by an abandoned
//! frame would stay borrowed: engine code keeps RefCell borrows short and never calls scripts inside one.
//! A failed coroutine is dropped without running its destructors (`std::mem::forget`), since its state
//! machine was left mid-step.
//!
//! Native builds (cargo test, fncli) use `catch_unwind` (tests are built with panic=unwind; a native
//! panic=abort build simply aborts as before).

use std::cell::{Cell, RefCell};

thread_local! {
    /// The closure `jg_guard_entry` runs (set by `call` for the duration of one guarded call).
    static SLOT: Cell<Option<*mut (dyn FnMut() + 'static)>> = const { Cell::new(None) };
    /// Nesting depth of guarded calls (0 = a panic now kills the core).
    static DEPTH: Cell<u32> = const { Cell::new(0) };
    /// Text of the last panic, taken by the guard that catches it.
    static LAST: RefCell<String> = const { RefCell::new(String::new()) };
    /// How many exceptions were caught (tests, logs).
    static COUNT: Cell<u64> = const { Cell::new(0) };
}

#[cfg(target_arch = "wasm32")]
#[link(wasm_import_module = "jg")]
extern "C" {
    fn guard_call() -> u32;
}

/// Called by the host from inside `jg.guard_call`.
#[no_mangle]
pub extern "C" fn jg_guard_entry() {
    if let Some(p) = SLOT.with(|s| s.take()) {
        // SAFETY: `call` keeps the closure alive (on its stack) until guard_call returns.
        unsafe { (*p)() }
    }
}

/// Installs the panic hook (jg_start): inside a guarded call the message is kept for the guard's log line;
/// outside one it is logged at once, since the core is about to stop.
pub fn install_hook() {
    std::panic::set_hook(Box::new(|info| {
        let msg = if let Some(s) = info.payload().downcast_ref::<&str>() {
            s.to_string()
        } else if let Some(s) = info.payload().downcast_ref::<String>() {
            s.clone()
        } else {
            "panic".to_string()
        };
        let at = info.location().map(|l| format!(" ({}:{})", l.file(), l.line())).unwrap_or_default();
        let text = format!("{}{at}", clr_exception_text(&msg));
        if DEPTH.with(|d| d.get()) == 0 {
            super::host::log(0, &format!("uncaught exception, core stops: {text}"));
        } else {
            LAST.with(|l| *l.borrow_mut() = text);
        }
    }));
}

/// The C# exception a Rust panic message stands for (Unity prints "<Type>: <message>").
fn clr_exception_text(msg: &str) -> String {
    if msg.starts_with("called `Option::unwrap()` on a `None` value") || msg.contains("is null") || msg.starts_with("NullReferenceException") {
        if msg.starts_with("NullReferenceException") { return msg.to_string(); }
        return format!("NullReferenceException: Object reference not set to an instance of an object [{msg}]");
    }
    if msg.starts_with("index out of bounds") || msg.contains("out of range for slice") || msg.starts_with("removal index") || msg.starts_with("insertion index") {
        return format!("IndexOutOfRangeException: Index was outside the bounds of the array. [{msg}]");
    }
    if msg.starts_with("attempt to divide by zero") || msg.starts_with("attempt to calculate the remainder with a divisor of zero") {
        return format!("DivideByZeroException: Attempted to divide by zero. [{msg}]");
    }
    if msg.contains("Exception") { return msg.to_string(); }
    // expect("Field.name") messages and the rest: a NullReference in nearly every ported case.
    format!("Exception: {msg}")
}

fn trap_name(code: u32) -> &'static str {
    match code {
        1 => "out-of-bounds memory access or stack exhausted",
        2 => "integer overflow",
        3 => "integer divide by zero",
        4 => "invalid conversion",
        5 => "unreachable (panic)",
        6 => "invalid indirect call",
        7 => "null reference",
        8 => "uncaught wasm exception",
        9 => "unaligned access",
        _ => "trap",
    }
}

/// Number of exceptions caught since start.
pub fn caught_count() -> u64 { COUNT.with(|c| c.get()) }

thread_local! {
    static ENABLED: Cell<bool> = const { Cell::new(true) };
    static CALLS: Cell<u64> = const { Cell::new(0) };
}

/// Boot line `noguard` (cost measurements only): messages run unguarded, a panic stops the core.
pub fn set_enabled(v: bool) { ENABLED.with(|e| e.set(v)); }
/// Guarded calls made since start (cost measurements: engine::tick logs the rate).
pub fn calls() -> u64 { CALLS.with(|c| c.get()) }

/// Runs `f` like Unity runs one script message: an exception (panic) in it is logged as
/// "<class>.<what>: <exception>" and swallowed. Returns false when it threw.
pub fn call<F: FnOnce()>(class: &str, what: &str, f: F) -> bool {
    CALLS.with(|c| c.set(c.get() + 1));
    if !ENABLED.with(|e| e.get()) {
        f();
        return true;
    }
    DEPTH.with(|d| d.set(d.get() + 1));
    let ok = run(f);
    DEPTH.with(|d| d.set(d.get() - 1));
    if !ok {
        COUNT.with(|c| c.set(c.get() + 1));
        let text = LAST.with(|l| std::mem::take(&mut *l.borrow_mut()));
        let n = COUNT.with(|c| c.get());
        // Unity logs every exception; a script that throws every frame would flood the log, so after
        // 200 the lines are thinned to every 100th.
        if n <= 200 || n % 100 == 0 {
            super::host::log(0, &format!("exception in {class}.{what}: {text} (#{n}, skipped, game continues)"));
        }
    }
    ok
}

#[cfg(target_arch = "wasm32")]
fn run<F: FnOnce()>(f: F) -> bool {
    let mut f = Some(f);
    let mut body = move || {
        if let Some(f) = f.take() { f() }
    };
    let dynf: &mut dyn FnMut() = &mut body;
    // SAFETY: the pointer is only used by jg_guard_entry, inside guard_call below, while `body` lives.
    let p: *mut (dyn FnMut() + 'static) = unsafe { core::mem::transmute(dynf as *mut dyn FnMut()) };
    let prev = SLOT.with(|s| s.replace(Some(p)));
    let code = unsafe { guard_call() };
    SLOT.with(|s| s.set(prev));
    if code != 0 {
        LAST.with(|l| {
            let mut l = l.borrow_mut();
            if l.is_empty() { *l = format!("wasm trap: {}", trap_name(code)); }
        });
        // `body` (and whatever it captured) was abandoned mid-call: do not run its destructor.
        core::mem::forget(body);
        return false;
    }
    true
}

#[cfg(not(target_arch = "wasm32"))]
fn run<F: FnOnce()>(f: F) -> bool {
    let _ = trap_name;
    std::panic::catch_unwind(std::panic::AssertUnwindSafe(f)).is_ok()
}
