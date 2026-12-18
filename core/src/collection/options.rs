//! Game Overrides and Cheats (original collection code, user request 2026-12-17). Overrides lift limits the
//! phone builds had (how many thrown / fired objects and dropped items stay in the room at once); cheats keep
//! the coins / diamonds full. Each switch is "on" or "off" in collection.txt (events::setting), off by default.

use super::events;
use std::cell::Cell;

/// One switch: its collection.txt key, the game (1 = BTB1, 2 = BTB2), and its label (art: opt_<key>_<on|off>).
pub struct Opt { pub key: &'static str, pub game: u32, pub label: &'static str }

/// The Game Overrides panel's switches, laid out like the events panel (two per game row).
pub const OVERRIDES: [Opt; 3] = [
    Opt { key: "btb1.objects", game: 1, label: "No Object Limit" },
    Opt { key: "btb2.objects", game: 2, label: "No Object Limit" },
    Opt { key: "btb2.drops", game: 2, label: "No Drop Limit" },
];
/// The Cheats panel's switches.
pub const CHEATS: [Opt; 4] = [
    Opt { key: "btb1.coins", game: 1, label: "Infinite Coins" },
    Opt { key: "btb1.diamonds", game: 1, label: "Infinite Diamonds" },
    Opt { key: "btb2.coins", game: 2, label: "Infinite Coins" },
    Opt { key: "btb2.diamonds", game: 2, label: "Infinite Diamonds" },
];

/// What "no limit" means for a ring buffer of objects (the phone builds keep 15 to 100).
pub const NO_LIMIT: i32 = 1000;
/// Infinite currency: topped back up to this every frame.
const FULL: f32 = 9_999_999.0;

thread_local! {
    static GAME: Cell<u32> = const { Cell::new(0) };
    /// The running game's cheats (coins, diamonds), read once at boot (no file read per frame).
    static CHEAT: Cell<(bool, bool)> = const { Cell::new((false, false)) };
}

pub fn on(key: &str) -> bool { events::setting(key).as_deref() == Some("on") }
pub fn toggle(key: &str) { events::set_setting(key, if on(key) { "off" } else { "on" }); }

/// A game booted (lib.rs): its overrides apply now, before its scenes load; its cheats run in tick.
/// The running game (0 = launcher).
pub fn game() -> u32 { GAME.with(|g| g.get()) }

pub fn boot(game: u32) {
    GAME.with(|g| g.set(game));
    if game == 1 || game == 2 {
        let c = (on(&format!("btb{game}.coins")), on(&format!("btb{game}.diamonds")));
        CHEAT.with(|x| x.set(c));
        if c.0 || c.1 { crate::info!("cheats: btb{game} coins {} diamonds {}", c.0, c.1); }
    }
    if game == 2 {
        use crate::btb2::assembly_c_sharp::{play_scene::PlayScene, weapon_manager_handler::WeaponManagerHandler};
        if on("btb2.objects") {
            // WeaponManagerHandler: MAX_MISC_GO_COUNT 50, MAX_PERMANENT_GO_COUNT 15, MAX_TEMPORARY_GO_COUNT 100.
            WeaponManagerHandler::set_max_misc_go_count(NO_LIMIT);
            WeaponManagerHandler::set_max_permanent_go_count(NO_LIMIT);
            WeaponManagerHandler::set_max_temporary_go_count(NO_LIMIT);
            WeaponManagerHandler::set_all_misc_g_os(vec![None; NO_LIMIT as usize]);
            WeaponManagerHandler::set_all_permanent_weapons(vec![None; NO_LIMIT as usize]);
            WeaponManagerHandler::set_all_temporary_weapons(vec![None; NO_LIMIT as usize]);
            crate::info!("override: btb2 object limits {NO_LIMIT}");
        }
        if on("btb2.drops") {
            // PlayScene.MAX_DROP_ITEMS 50: past it the oldest drop is collected by itself.
            PlayScene::set_max_drop_items(NO_LIMIT);
            PlayScene::set_all_drop_items(vec![None; NO_LIMIT as usize]);
            crate::info!("override: btb2 drop limit {NO_LIMIT}");
        }
    }
}

/// BTB1 WeaponController.Start sizes its arrays from MAX_BULLET_COUNT (30) / MAX_PROJECTILE_COUNT (50).
pub fn btb1_counts(bullets: i32, projectiles: i32) -> (i32, i32) {
    if on("btb1.objects") { (NO_LIMIT, NO_LIMIT) } else { (bullets, projectiles) }
}

/// Once per frame (collection::tick): the cheats of the running game.
pub fn tick() {
    let (c, d) = CHEAT.with(|x| x.get());
    if !(c || d) { return; }
    match GAME.with(|g| g.get()) {
        1 => {
            let Some(gc) = crate::btb1::assembly_c_sharp::game_controller::GameController::instance() else { return };
            if c && gc.coins() < FULL { gc.set_coins(FULL); }
            if d && gc.diamonds() < FULL { gc.set_diamonds(FULL); }
        }
        2 => {
            let Some(pi) = crate::btb2::assembly_c_sharp::game_model::GameModel::instance().and_then(|g| g.player_info()) else { return };
            if c && pi.coins() < FULL { pi.set_coins(FULL); }
            if d && pi.diamonds() < FULL { pi.set_diamonds(FULL); }
        }
        _ => {}
    }
}
