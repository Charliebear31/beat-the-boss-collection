//! Beat the Boss Collection shell (original collection code, not a port): the animated game-select launcher,
//! the special-event switches, and the game switch the host performs (a fresh core per game, host/jg_core.c
//! jg_core_reboot).

pub mod events;
pub mod exit_sign;
pub mod fps;
pub mod launcher;
pub mod leave;
pub mod options;
pub mod pad;
pub mod settings;

use std::cell::Cell;

/// jg_tick's answer that asks the host to run game `n` (0 = the launcher, 1 = BTB1, 2 = BTB2).
pub const SWITCH: u32 = 0x100;

thread_local! {
    static PENDING: Cell<Option<u32>> = const { Cell::new(None) };
    static IN_GAME: Cell<bool> = const { Cell::new(false) };
    static IN_LAUNCHER: Cell<bool> = const { Cell::new(false) };
    static EXIT_REQ: Cell<bool> = const { Cell::new(false) };
}

/// The collection's in-game exit button was pressed: the running game shows its quit question
/// (BTB2: its own "Save and exit game?" alert; BTB1: its alert panel) and leaves on yes.
pub fn request_exit() { EXIT_REQ.with(|e| e.set(true)); }
/// Taken once by the game's own update (btb1 GameController, btb2 GameModel).
pub fn take_exit_request() -> bool { EXIT_REQ.with(|e| e.replace(false)) }

/// Asks the host to switch to game `n` after this frame.
pub fn request_switch(n: u32) { PENDING.with(|p| p.set(Some(n))); }
/// A game booted (its Application.Quit returns to the launcher).
pub fn set_in_game() { IN_GAME.with(|g| g.set(true)); }

/// Once per tick (lib.rs jg_tick): runs the launcher, and returns what jg_tick answers the host.
pub fn tick(dt: f32) -> u32 {
    if IN_LAUNCHER.with(|l| l.get()) { launcher::update(dt); }
    fps::tick(dt);
    leave::tick(dt);
    exit_sign::tick(dt);
    options::tick();
    pad::tick();
    if let Some(n) = PENDING.with(|p| p.take()) { return SWITCH + n; }
    // PORT: BTB3's own back/quit code is not ported yet; Esc takes the player back to the launcher meanwhile (no exit button until the user says where).
    if options::game() == 3 && (crate::engine::input::get_key_down_named("escape")) {
        crate::info!("btb3: back to the launcher");
        return SWITCH;
    }
    if crate::engine::application::quit_requested() {
        // A game's back/quit goes back to the launcher; quitting the launcher closes the app.
        return if IN_GAME.with(|g| g.get()) { SWITCH } else { 0 };
    }
    1
}

/// Before any boot (lib.rs jg_start): the collection's screen drawing (launcher, FPS counter).
pub fn start() { crate::engine::graphics::set_screen_hook(Some(draw_screen)); }

fn draw_screen(cmds: &mut crate::engine::host::Cmds) {
    if IN_LAUNCHER.with(|l| l.get()) { launcher::draw(cmds); }
    leave::draw(cmds);
    exit_sign::draw(cmds);
    fps::draw(cmds);
    pad::draw(cmds);
}

/// Boot mode "launcher".
pub fn boot_launcher() {
    IN_LAUNCHER.with(|l| l.set(true));
    launcher::boot();
}
