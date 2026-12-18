//! BTB1's methods that Unity calls by name (SendMessage / BroadcastMessage / Invoke / the application
//! messages), registered in engine/messages.rs. Rust has no reflection, so each (script, method) pair the game
//! reaches by name is listed here; the list comes from the C# sources (src/btb1) and the EZ GUI
//! `methodToInvoke` values in BTB1's scenes and prefabs.
//!
//! Not registered on purpose: HUD.CloseLanguagePanel (a LanguagePanel button's methodToInvoke). It takes a
//! parameter, so Unity's Invoke cannot call it and logs "Trying to Invoke method: HUD.CloseLanguagePanel
//! couldn't be called."; the engine logs the same for an unregistered name.

use crate::btb1::assembly_c_sharp::boss_controller::BossController;
use crate::btb1::assembly_c_sharp::call_java_code::CallJavaCode;
use crate::btb1::assembly_c_sharp::ez_animator::EZAnimator;
use crate::btb1::assembly_c_sharp::game_controller::GameController;
use crate::btb1::assembly_c_sharp::gh_play_haven_script::GHPlayHavenScript;
use crate::btb1::assembly_c_sharp::hud::HUD;
use crate::btb1::assembly_c_sharp::play_scene_controller::PlaySceneController;
use crate::btb1::assembly_c_sharp::sprite_animation_pump::SpriteAnimationPump;
use crate::btb1::assembly_c_sharp::ui_manager::UIManager;
use crate::btb1::assembly_c_sharp::ui_text_field::UITextField;
use crate::btb1::assembly_c_sharp::weapon_controller::WeaponController;
use crate::btb1::assembly_c_sharp_firstpass::kiip::Kiip;
use crate::btb1::assembly_c_sharp_firstpass_play_haven::play_haven_content_requester::PlayHavenContentRequester;
use crate::btb1::assembly_c_sharp_firstpass_play_haven::play_haven_manager::PlayHavenManager;
use crate::engine::messages::{register_method, Arg};
use crate::engine::Gc;
use std::any::Any;

/// A reference-type argument (`(T)arg`; null stays null).
fn obj<T: Any>(a: &Arg) -> Option<Gc<T>> {
    a.as_ref().map(|r| Gc::<T>::from_any(r).unwrap_or_else(|| panic!("ArgumentException: SendMessage argument is not a {}", std::any::type_name::<T>())))
}

/// A `bool` argument (a value type: null or another type cannot be passed).
fn arg_bool(a: &Arg) -> bool {
    *a.as_ref().and_then(|r| r.downcast_ref::<bool>()).expect("ArgumentException: SendMessage argument is not a bool")
}

/// An `int` argument.
fn arg_i32(a: &Arg) -> i32 {
    *a.as_ref().and_then(|r| r.downcast_ref::<i32>()).expect("ArgumentException: SendMessage argument is not an int")
}

/// A `string` argument. PORT: the Rust methods take `&str`, so a null string arrives as "".
fn arg_string(a: &Arg) -> String {
    match a {
        None => String::new(),
        Some(r) => r.downcast_ref::<String>().cloned().expect("ArgumentException: SendMessage argument is not a string"),
    }
}

/// `T.<name>()` with no parameter.
macro_rules! m0 {
    ($t:ty, $class:literal, $($name:literal => $f:ident),* $(,)?) => {
        $( register_method::<$t>($class, $name, |s, _| if let Some(g) = s.get::<$t>() { g.$f(); }); )*
    };
}

/// `T.<name>(arg)` with one parameter, converted by `$conv`.
macro_rules! m1 {
    ($t:ty, $class:literal, $conv:ident, $($name:literal => $f:ident),* $(,)?) => {
        $( register_method::<$t>($class, $name, |s, a| if let Some(g) = s.get::<$t>() { g.$f($conv(a)); }); )*
    };
}

/// `T.<name>(string)`.
macro_rules! ms {
    ($t:ty, $class:literal, $($name:literal => $f:ident),* $(,)?) => {
        $( register_method::<$t>($class, $name, |s, a| if let Some(g) = s.get::<$t>() { g.$f(&arg_string(a)); }); )*
    };
}

thread_local! {
    static DONE: std::cell::Cell<bool> = const { std::cell::Cell::new(false) };
}

/// Registers every BTB1 by-name method (once).
pub fn register_all() {
    if DONE.with(|d| d.replace(true)) {
        return;
    }

    // EZ GUI buttons' methodToInvoke (UIButton / UIStateToggleBtn / UIRadioBtn ... -> Invoke(name, delay)).
    m0!(HUD, "HUD",
        "GotoUpgradeMode" => goto_upgrade_mode,
        "TurnSoundOnOff" => turn_sound_on_off,
        "SlideInOutFavBar" => slide_in_out_fav_bar,
        "ShowLanguagePanel" => show_language_panel,
        "BringInOptionsMenu" => bring_in_options_menu,
        "BringInCategoryGun" => bring_in_category_gun,
        "ReviveDelegate" => revive_delegate,
        "TurnPreviousWeaponOnOff" => turn_previous_weapon_on_off,
        "CloseMenu" => close_menu,
        "BringInWeaponsMenu" => bring_in_weapons_menu,
        "BringInStoreCategoryOffice" => bring_in_store_category_office,
        "OpenMenu" => open_menu,
        "TurnMessageOnOff" => turn_message_on_off,
        "RateGameDelegate" => rate_game_delegate,
        "ResetWeaponsAndBoss" => reset_weapons_and_boss,
        "BringInCategoryKnife" => bring_in_category_knife,
        "BringInCategoryFood" => bring_in_category_food,
        "BringInStoreMenu" => bring_in_store_menu,
        "BringInStoreCategoryBoss" => bring_in_store_category_boss,
        "PreviousWeaponDelegate" => previous_weapon_delegate,
        "BringInCategoryOffice" => bring_in_category_office,
        "BringInStoreCategoryCoin" => bring_in_store_category_coin,
        "BringInCategoryMisc" => bring_in_category_misc,
        "TurnBossVoiceOnOff" => turn_boss_voice_on_off,
    );

    // MessageController: gameObject.SendMessage(msg.methodName, msg, DontRequireReceiver).
    m0!(HUD, "HUD",
        "_RefreshStore" => _refresh_store,
        "_AddDimScreen" => _add_dim_screen,
        "_MakeSound" => _make_sound,
    );
    m1!(HUD, "HUD", obj,
        "_AddCash" => _add_cash,
        "_AddDiamond" => _add_diamond,
        "_AddHeart" => _add_heart,
        "_BringInReviveButton" => _bring_in_revive_button,
        "_UnlockObj" => _unlock_obj,
        "_InsertStoreItem" => _insert_store_item,
        "_UnlockWeapon" => _unlock_weapon,
        "_ShowWeaponPack" => _show_weapon_pack,
    );
    m1!(PlaySceneController, "PlaySceneController", obj,
        "_SpawnBoss" => _spawn_boss,
        "_SelectWeapon" => _select_weapon,
        "_ChangeOffice" => _change_office,
        "_ShowHint" => _show_hint,
        "_CreateCoins" => _create_coins,
        "_CreateDiamonds" => _create_diamonds,
        "_ZoomOnBoss" => _zoom_on_boss,
        "_SniperZoom" => _sniper_zoom,
    );
    m1!(BossController, "BossController", obj,
        "_MakeBossDizzy" => _make_boss_dizzy,
        "_MakeBossTalk" => _make_boss_talk,
        "_AttackBoss" => _attack_boss,
        "_ChangeBossHair" => _change_boss_hair,
    );
    m1!(WeaponController, "WeaponController", obj,
        "_CreateWeapon" => _create_weapon,
        "_AddWeaponToArray" => _add_weapon_to_array,
    );

    // EZ GUI animations: BroadcastMessage("OnEZTranslated" / "OnEZRotated" / "OnEZScaled").
    m0!(UITextField, "UITextField",
        "OnEZTranslated" => on_ez_translated,
        "OnEZRotated" => on_ez_rotated,
        "OnEZScaled" => on_ez_scaled,
    );

    // Application messages (sent to every script).
    m1!(EZAnimator, "EZAnimator", arg_bool, "OnApplicationPause" => on_application_pause);
    m1!(GameController, "GameController", arg_bool, "OnApplicationPause" => on_application_pause);
    m1!(GHPlayHavenScript, "GHPlayHavenScript", arg_bool, "OnApplicationPause" => on_application_pause);
    m1!(SpriteAnimationPump, "SpriteAnimationPump", arg_bool, "OnApplicationPause" => on_application_pause);
    m1!(Kiip, "Kiip", arg_bool, "OnApplicationPause" => on_application_pause);
    m1!(PlayHavenManager, "PlayHavenManager", arg_bool, "OnApplicationPause" => on_application_pause);
    m1!(EZAnimator, "EZAnimator", arg_i32, "OnLevelWasLoaded" => on_level_was_loaded);
    m1!(UIManager, "UIManager", arg_i32, "OnLevelWasLoaded" => on_level_was_loaded);
    m1!(PlayHavenManager, "PlayHavenManager", arg_i32, "OnLevelWasLoaded" => on_level_was_loaded);

    // PlayHaven: PlayHavenContentRequester's messages to its listener, and GHPlayHavenScript's request.
    m1!(GHPlayHavenScript, "GHPlayHavenScript", obj, "OnPlayHavenRewardGiven" => on_play_haven_reward_given);
    m0!(GHPlayHavenScript, "GHPlayHavenScript", "OnPlayHavenContentDismissed" => on_play_haven_content_dismissed);
    m0!(PlayHavenContentRequester, "PlayHavenContentRequester", "RequestPlayHavenContent" => request_play_haven_content);

    // IABAndroidManager -> GameController.
    ms!(GameController, "GameController", "IAPPurchaseApproved" => iap_purchase_approved);

    // The Tapjoy plugin's UnitySendMessage(handler, method, msg).
    ms!(GameController, "GameController",
        "TapPointsLoaded" => tap_points_loaded,
        "TapPointsLoadedError" => tap_points_loaded_error,
        "TapPointsAwarded" => tap_points_awarded,
    );
    ms!(CallJavaCode, "CallJavaCode",
        "TapPointsLoaded" => tap_points_loaded,
        "TapPointsLoadedError" => tap_points_loaded_error,
        "TapPointsSpent" => tap_points_spent,
        "TapPointsSpendError" => tap_points_spend_error,
        "TapPointsAwarded" => tap_points_awarded,
        "TapPointsAwardError" => tap_points_award_error,
        "CurrencyEarned" => currency_earned,
        "FeaturedAppLoaded" => featured_app_loaded,
        "FeaturedAppError" => featured_app_error,
        "DisplayAdLoaded" => display_ad_loaded,
        "DisplayAdError" => display_ad_error,
        "VideoReady" => video_ready,
        "VideoError" => video_error,
        "VideoComplete" => video_complete,
        "VirtualGoodsDownloadListener" => virtual_goods_download_listener,
    );
}
