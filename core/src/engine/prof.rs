//! Frame phase timer (lag reports): engine::tick / engine::render add the time of each player-loop phase,
//! and every 600 frames one `prof:` log line gives the average ms per frame of each phase.

use std::cell::RefCell;
use std::time::Instant;

pub const NAMES: [&str; 18] = [
    "starts", "fixed+physics", "update", "coroutines+invokes", "animation", "particles", "late", "legacy+trails",
    "ui", "destroy+load+audio", "render", "post-render",
    // render_frame parts (sub-timer, inside "render")
    "r:find", "r:skin", "r:cams", "r:overlay", "r:-", "r:-",
];

thread_local! {
    static ACC: RefCell<([f64; 18], Option<Instant>)> = const { RefCell::new(([0.0; 18], None)) };
    static SUB: core::cell::Cell<Option<Instant>> = const { core::cell::Cell::new(None) };
}

/// Sub-timer (does not disturb the main laps): `sub_start`, then `sub_lap(i)` adds the time since the last
/// sub_start/sub_lap to slot i.
pub fn sub_start() { SUB.with(|s| s.set(Some(Instant::now()))); }
pub fn sub_lap(i: usize) {
    let now = Instant::now();
    if let Some(t) = SUB.with(|s| s.replace(Some(now))) { ACC.with(|a| a.borrow_mut().0[i] += (now - t).as_secs_f64() * 1000.0); }
}

/// Starts timing from now (the next `lap` measures from here).
pub fn start() { ACC.with(|a| a.borrow_mut().1 = Some(Instant::now())); }

/// Adds the time since the last start/lap to phase `i`.
pub fn lap(i: usize) {
    ACC.with(|a| {
        let mut a = a.borrow_mut();
        let now = Instant::now();
        if let Some(t) = a.1 { a.0[i] += (now - t).as_secs_f64() * 1000.0; }
        a.1 = Some(now);
    });
}

thread_local! {
    /// Renderers drawn / culled (render.rs draw_camera), summed over the report period.
    static DRAWS: std::cell::Cell<(u64, u64)> = const { std::cell::Cell::new((0, 0)) };
}
pub fn count_draw(culled: bool) { DRAWS.with(|d| { let (a, b) = d.get(); d.set(if culled { (a, b + 1) } else { (a + 1, b) }); }); }

/// Logs the averages over `frames` frames and resets.
pub fn report(frames: u32) {
    let line = ACC.with(|a| {
        let mut a = a.borrow_mut();
        let s: Vec<String> = NAMES.iter().zip(a.0.iter()).map(|(n, v)| format!("{n} {:.2}", v / frames as f64)).collect();
        a.0 = [0.0; 18];
        s.join(", ")
    });
    let (d, c) = DRAWS.with(|x| x.replace((0, 0)));
    crate::info!("prof (ms/frame): {line}; renderers/frame drawn {} culled {}", d / frames as u64, c / frames as u64);
}
