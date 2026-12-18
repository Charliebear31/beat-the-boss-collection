//! UnityEngine.Time.
use std::cell::Cell;

#[derive(Clone, Copy)]
struct T {
    time: f32,
    unscaled: f32,
    delta: f32,
    unscaled_delta: f32,
    fixed_delta: f32,
    fixed_time: f32,
    scale: f32,
    frame: u64,
    in_fixed: bool,
}

thread_local! {
    static TIME: Cell<T> = const { Cell::new(T {
        time: 0.0, unscaled: 0.0, delta: 0.0, unscaled_delta: 0.0, fixed_delta: 0.02, fixed_time: 0.0,
        scale: 1.0, frame: 0, in_fixed: false,
    }) };
}

thread_local! {
    /// The device's local time minus UTC, in seconds (the host sets it at start; WASI has no time zone).
    static UTC_OFFSET: Cell<i64> = const { Cell::new(0) };
}

/// Host: local time minus UTC in seconds (DateTime.Now = UtcNow + this).
pub fn set_utc_offset_secs(s: i64) { UTC_OFFSET.with(|c| c.set(s)) }
/// Local time minus UTC, in .NET ticks (100 ns), for DateTime.Now.
pub fn utc_offset_ticks() -> i64 { UTC_OFFSET.with(|c| c.get()) * 10_000_000 }

fn get() -> T { TIME.with(|t| t.get()) }
fn set(f: impl FnOnce(&mut T)) { TIME.with(|t| { let mut v = t.get(); f(&mut v); t.set(v) }) }

/// Time.time (fixedTime inside FixedUpdate, like Unity).
pub fn time() -> f32 { let t = get(); if t.in_fixed { t.fixed_time } else { t.time } }
pub fn unscaled_time() -> f32 { get().unscaled }
/// Time.deltaTime (fixedDeltaTime inside FixedUpdate).
pub fn delta_time() -> f32 { let t = get(); if t.in_fixed { t.fixed_delta } else { t.delta } }
pub fn unscaled_delta_time() -> f32 { get().unscaled_delta }
pub fn fixed_delta_time() -> f32 { get().fixed_delta }
pub fn set_fixed_delta_time(v: f32) { set(|t| t.fixed_delta = v) }
pub fn time_scale() -> f32 { get().scale }
pub fn set_time_scale(v: f32) { set(|t| t.scale = v) }
pub fn frame_count() -> u64 { get().frame }
pub fn fixed_time() -> f32 { get().fixed_time }
/// Time.fixedUnscaledDeltaTime (fixedDeltaTime / timeScale; fixedDeltaTime while paused).
pub fn fixed_unscaled_delta_time() -> f32 { let t = get(); if t.scale > 0.0 { t.fixed_delta / t.scale } else { t.fixed_delta } }
/// Time.fixedUnscaledTime.
pub fn fixed_unscaled_time() -> f32 { get().unscaled }
/// Time.realtimeSinceStartup (unscaled time; the host's clock between frames is not sampled).
pub fn realtime_since_startup() -> f32 { get().unscaled }
/// Time.smoothDeltaTime (PORT: the frame delta, no smoothing).
pub fn smooth_delta_time() -> f32 { get().delta }
/// Time.inFixedTimeStep.
pub fn in_fixed_time_step() -> bool { get().in_fixed }

thread_local! {
    static LEVEL_LOAD: Cell<f32> = const { Cell::new(0.0) };
    static MAX_DELTA: Cell<f32> = const { Cell::new(1.0 / 3.0) };
}
/// Time.timeSinceLevelLoad (scaled time since the last single-mode scene load).
pub fn time_since_level_load() -> f32 { time() - LEVEL_LOAD.with(|l| l.get()) }
/// Called by the scene loader (assets::load_scene_now, not additive).
pub fn mark_level_load() { let t = get().time; LEVEL_LOAD.with(|l| l.set(t)) }
/// Time.maximumDeltaTime.
pub fn maximum_delta_time() -> f32 { MAX_DELTA.with(|m| m.get()) }
pub fn set_maximum_delta_time(v: f32) { MAX_DELTA.with(|m| m.set(v.max(1e-4))) }

pub(crate) fn begin_frame(real_dt: f32) {
    // Unity caps a frame's delta at maximumDeltaTime (1/3 s by default).
    let dt = real_dt.min(maximum_delta_time());
    set(|t| {
        t.unscaled_delta = dt;
        t.unscaled += dt;
        t.delta = dt * t.scale;
        t.time += t.delta;
        t.frame += 1;
    });
}

/// Fixed steps due this frame (Unity: fixed time catches up with time).
pub(crate) fn next_fixed_step() -> bool {
    let t = get();
    if t.fixed_time + t.fixed_delta <= t.time {
        set(|t| { t.fixed_time += t.fixed_delta; t.in_fixed = true; });
        true
    } else {
        false
    }
}
pub(crate) fn end_fixed() { set(|t| t.in_fixed = false) }
