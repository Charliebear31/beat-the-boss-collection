//! A small re-implementation of the parts of UnityEngine the game uses, for the Wii U port.
//! Ported scripts call into this the way the C# called UnityEngine.

pub mod animation;
pub mod application;
pub mod assets;
pub mod audio;
pub mod builtin;
pub mod clr;
pub mod coroutine;
pub mod curves;
pub mod dotnet;
pub mod gc;
pub mod generic;
pub mod gltf_import;
pub mod graphics;
pub mod guard;
pub mod prof;
pub mod host;
pub mod input;
pub mod json;
pub mod legacy_particles;
pub mod lines;
pub mod messages;
pub mod particles;
pub mod perlin;
pub mod physics;
pub mod random;
pub mod render;
pub mod render_settings;
pub mod scene;
pub mod shader_table;
pub mod skinning;
pub mod time;
pub mod touch_keyboard;
pub mod ui;
pub mod umath3;
pub mod uyaml;
pub mod www;

pub use gc::Gc;
pub use glam::{Mat4, Quat, Vec2, Vec3, Vec4};
pub use scene::{add_component, destroy, set_active, Base, Component, GameObject, Transform};

use coroutine::Phase;

/// One host frame: Unity's player loop order.
pub fn tick(dt: f32, raw: input::RawInput) {
    prof::start();
    input::begin_frame(raw, dt);
    time::begin_frame(dt);
    // Input.mousePosition / GetMouseButton* from the GamePad touch (needs this frame's time).
    input::update_mouse();
    // WWW requests made in an earlier frame complete now (local servers, engine/www.rs).
    www::pump();
    scene::run_starts();
    prof::lap(0);
    while time::next_fixed_step() {
        coroutine::fixed_messages(true);
        scene::run_message(scene::MSG_FIXED);
        coroutine::fixed_messages(false);
        // Rapier step, then OnJointBreak/OnTrigger*/OnCollision* messages (engine/physics).
        physics::step();
        coroutine::resume(Phase::Fixed);
        time::end_fixed();
    }
    prof::lap(1);
    scene::run_starts();
    scene::run_message(scene::MSG_UPDATE);
    prof::lap(2);
    coroutine::resume(Phase::Frame);
    // Update.ScriptRunDelayedDynamicFrameRate: Invoke / InvokeRepeating calls that are due (engine/messages.rs).
    messages::run_invokes();
    prof::lap(3);
    // Unity: PreLateUpdate.DirectorUpdateAnimationBegin/End (Animator, legacy Animation)...
    animation::update_all();
    prof::lap(4);
    // ...then PreLateUpdate.ParticleSystemBeginUpdateAll (after Update, before LateUpdate).
    particles::update_all();
    prof::lap(5);
    scene::run_message(scene::MSG_LATE);
    prof::lap(6);
    // PostLateUpdate.ParticlesLegacyUpdateAllParticleSystems (Unity 4 legacy particles), then the trail points.
    legacy_particles::update_all();
    lines::update_trails();
    prof::lap(7);
    // PostLateUpdate: canvas layout/rebuild (Canvas.willRenderCanvases).
    ui::late_update();
    prof::lap(8);
    scene::flush_destroyed();
    render::flush_destroyed_meshes();
    // A queued SceneManager.LoadScene runs once this frame's destroys are done.
    assets::process_pending();
    // PostLateUpdate.UpdateAudio.
    audio::update(time::delta_time());
    let mut g = render::globals();
    g.time = time::time();
    render::set_globals(g);
    prof::lap(9);
    // Cost of the exception guard (engine/guard.rs): guarded calls per frame, every 600 frames.
    let fc = time::frame_count();
    if fc > 0 && fc % 600 == 0 {
        thread_local! { static LAST: core::cell::Cell<u64> = const { core::cell::Cell::new(0) }; }
        let now = guard::calls();
        let prev = LAST.with(|l| l.replace(now));
        crate::info!("guard: {:.0} guarded calls per frame (frames {}..{})", (now - prev) as f64 / 600.0, fc - 600, fc);
        prof::report(600);
        let w = scene::world();
        crate::info!(
            "frame {fc}: scene '{}', {} behaviours, {} coroutines, scene ops: {:?}",
            w.active_scene_name,
            w.behaviours.len(),
            w.coroutines.len() + w.new_coroutines.len(),
            assets::async_ops_state()
        );
        if w.coroutines.len() + w.new_coroutines.len() <= 8 {
            crate::info!("coroutines: {:?}; last pending wait: {}", coroutine::describe(), coroutine::last_wait());
        }
    }
}

pub fn render() {
    prof::start();
    let mut cmds = host::Cmds::default();
    // Bodies drawn between their last two physics poses (physics::sim::interpolate_for_render), then put back.
    let interp = physics::interpolate_for_render();
    render::render_frame(&mut cmds);
    physics::restore_after_render(interp);
    prof::lap(10);
    // Unity: OnRenderImage runs per camera inside render_frame (its image effects, render.rs
    // render_camera_full); OnRenderObject after the cameras drew, then OnGUI. Nothing is drawn by these two
    // (no GL immediate mode / IMGUI); the handlers run so their state updates like in Unity.
    scene::send_extra_message(scene::ExtraMsg::RenderObject);
    scene::send_extra_message(scene::ExtraMsg::Gui);
    // WaitForEndOfFrame coroutines resume after the cameras and OnGUI.
    coroutine::resume(Phase::EndOfFrame);
    cmds.submit();
    prof::lap(11);
}

/// The host is quitting (PC window closed / autotest `quit`, Wii U HOME menu exit): OnApplicationQuit.
pub fn quit() {
    let n = scene::application_quit();
    crate::info!("OnApplicationQuit sent to {n} scripts");
    // Unity writes PlayerPrefs on quit.
    application::PlayerPrefs::save_if_dirty();
}
