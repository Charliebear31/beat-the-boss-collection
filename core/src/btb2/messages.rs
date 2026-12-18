//! BTB2's methods that Unity calls by name (SendMessage / BroadcastMessage / Invoke / InvokeRepeating / the
//! application messages / native plugins' UnitySendMessage), registered in engine/messages.rs. Rust has no
//! reflection, so each (script, method) pair the game reaches by name is listed here. The list comes from the C#
//! sources (src/btb2: every SendMessage/BroadcastMessage/Invoke/InvokeRepeating/MessageController/tk2dButton
//! call) and BTB2's scenes and prefabs (work/btb2/export: tk2dButton `messageName`, EZ GUI
//! `scriptWithMethodToInvoke`/`methodToInvoke`, tk2dUI `SendMessageOn*MethodName`, iTweenEvent callbacks).
//!
//! Found and covered:
//! - Application messages: OnApplicationPause (EZAnimator, GameModel, IAPHandler, SpriteAnimationPump,
//!   StatsHandler, TapjoySample, Kiip), OnLevelWasLoaded (EZAnimator, UIManager). OnApplicationQuit goes through
//!   the registry's ExtraMsg, not here. No BTB2 script has OnApplicationFocus.
//! - EZ GUI animations: BroadcastMessage("OnEZTranslated" / "OnEZRotated" / "OnEZScaled") -> UITextField.
//! - MessageController: SendMessage("_" + MessageX type name minus "Message") to the listeners; the only
//!   listener is MapPanel (MSG_UPDATE_ACTIVE_CAMERA -> _UpdateActiveCamera(MessageUpdateActiveCamera)).
//! - tk2dButton.messageName: ChestGame.prefab "ContinueSpeedUpButtonDelegate" -> ChestGame.
//! - Invoke / InvokeRepeating by name: AutoSpriteBase "CallAnimCompleteDelegate" (on every AutoSpriteBase
//!   subclass), BlizzardWeaponManager "Blizzard", PinataWeaponScript "DestroyWeapon", PumpkinChunkWeaponScript
//!   "switchImage", SpriteManager "UpdateBounds", UIBtnLoadScene "DoLoadScene", UIBtnWWW "DoURL",
//!   randomRotate "randomRot", EtceteraUIManager "hideProgress".
//! - PlayHaven's OnPlayHavenContentDismissed -> GHPlayHavenScript.
//! - Native plugins' UnitySendMessage targets (GoogleIABManager, AmazonIAPManager, EtceteraAndroidManager,
//!   ChartboostAndroidManager, FlurryAndroidManager, TapjoyPlugin): no plugin exists in the port, but an SDK stub
//!   that reports "not supported / failed" by name reaches the same C# handler.
//!
//! Checked, nothing to register: EZ GUI `scriptWithMethodToInvoke` is null in every scene/prefab and never set
//! in code; no iTween call or iTweenEvent passes oncomplete/onstart/onupdate; no tk2dUI item has a
//! SendMessageOn*MethodName; EZDragDropHelper's "OnEZDragDrop" and EZScreenPlacement's "OnReposition" have no
//! receiver in BTB2 (DontRequireReceiver); GHPlayHavenScript.ShowPlacement's "RequestPlayHavenContent" has no
//! receiver in BTB2's assemblies (Unity logs "SendMessage RequestPlayHavenContent has no receiver!", as the
//! engine does for an unregistered name). StartCoroutine("Name") / StopCoroutine("Name") are ported with
//! engine::coroutine::start_coroutine_named / stop_coroutine_named and need no registration.

use crate::btb2::assembly_c_sharp::auto_sprite::AutoSprite;
use crate::btb2::assembly_c_sharp::auto_sprite_base::{AutoSpriteBase, AutoSpriteBaseVirtual};
use crate::btb2::assembly_c_sharp::blizzard_weapon_manager::BlizzardWeaponManager;
use crate::btb2::assembly_c_sharp::chest_game::ChestGame;
use crate::btb2::assembly_c_sharp::ez_animator::EZAnimator;
use crate::btb2::assembly_c_sharp::game_model::GameModel;
use crate::btb2::assembly_c_sharp::gh_play_haven_script::GHPlayHavenScript;
use crate::btb2::assembly_c_sharp::iap_handler::IAPHandler;
use crate::btb2::assembly_c_sharp::map_panel::MapPanel;
use crate::btb2::assembly_c_sharp::message_update_active_camera::MessageUpdateActiveCamera;
use crate::btb2::assembly_c_sharp::pinata_weapon_script::PinataWeaponScript;
use crate::btb2::assembly_c_sharp::pumpkin_chunk_weapon_script::PumpkinChunkWeaponScript;
use crate::btb2::assembly_c_sharp::sprite_animation_pump::SpriteAnimationPump;
use crate::btb2::assembly_c_sharp::sprite_manager::SpriteManager;
use crate::btb2::assembly_c_sharp::stats_handler::StatsHandler;
use crate::btb2::assembly_c_sharp::tapjoy_plugin::TapjoyPlugin;
use crate::btb2::assembly_c_sharp::tapjoy_sample::TapjoySample;
use crate::btb2::assembly_c_sharp::ui_action_btn::UIActionBtn;
use crate::btb2::assembly_c_sharp::ui_btn_change_panel::UIBtnChangePanel;
use crate::btb2::assembly_c_sharp::ui_btn_load_scene::UIBtnLoadScene;
use crate::btb2::assembly_c_sharp::ui_btn_www::UIBtnWWW;
use crate::btb2::assembly_c_sharp::ui_button::UIButton;
use crate::btb2::assembly_c_sharp::ui_list_button::UIListButton;
use crate::btb2::assembly_c_sharp::ui_list_item::UIListItem;
use crate::btb2::assembly_c_sharp::ui_manager::UIManager;
use crate::btb2::assembly_c_sharp::ui_panel_tab::UIPanelTab;
use crate::btb2::assembly_c_sharp::ui_progress_bar::UIProgressBar;
use crate::btb2::assembly_c_sharp::ui_radio_btn::UIRadioBtn;
use crate::btb2::assembly_c_sharp::ui_scroll_knob::UIScrollKnob;
use crate::btb2::assembly_c_sharp::ui_slider::UISlider;
use crate::btb2::assembly_c_sharp::ui_state_toggle_btn::UIStateToggleBtn;
use crate::btb2::assembly_c_sharp::ui_text_field::UITextField;
use crate::btb2::assembly_c_sharp::weapon_script::WeaponScriptVirtual;
use crate::btb2::assembly_c_sharp_firstpass::amazon_iap_manager::AmazonIAPManager;
use crate::btb2::assembly_c_sharp_firstpass::chartboost_android_manager::ChartboostAndroidManager;
use crate::btb2::assembly_c_sharp_firstpass::etcetera_android_manager::EtceteraAndroidManager;
use crate::btb2::assembly_c_sharp_firstpass::etcetera_ui_manager::EtceteraUIManager;
use crate::btb2::assembly_c_sharp_firstpass::flurry_android_manager::FlurryAndroidManager;
use crate::btb2::assembly_c_sharp_firstpass::google_iab_manager::GoogleIABManager;
use crate::btb2::assembly_c_sharp_firstpass::kiip::Kiip;
use crate::btb2::assembly_unity_script_firstpass::random_rotate::randomRotate;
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

/// AutoSpriteBase's `Invoke("CallAnimCompleteDelegate", ...)` on each concrete AutoSpriteBase subclass.
macro_rules! anim_complete {
    ($($t:ty => $class:literal),* $(,)?) => {
        $( register_method::<$t>($class, "CallAnimCompleteDelegate", |s, _| if let Some(g) = s.get::<$t>() { AutoSpriteBase::call_anim_complete_delegate(&g); }); )*
    };
}

thread_local! {
    static DONE: std::cell::Cell<bool> = const { std::cell::Cell::new(false) };
}

/// Registers every BTB2 by-name method (once).
pub fn register_all() {
    if DONE.with(|d| d.replace(true)) {
        return;
    }

    // Application messages (sent to every script).
    m1!(EZAnimator, "EZAnimator", arg_bool, "OnApplicationPause" => on_application_pause);
    m1!(GameModel, "GameModel", arg_bool, "OnApplicationPause" => on_application_pause);
    m1!(IAPHandler, "IAPHandler", arg_bool, "OnApplicationPause" => on_application_pause);
    m1!(SpriteAnimationPump, "SpriteAnimationPump", arg_bool, "OnApplicationPause" => on_application_pause);
    m1!(StatsHandler, "StatsHandler", arg_bool, "OnApplicationPause" => on_application_pause);
    m1!(TapjoySample, "TapjoySample", arg_bool, "OnApplicationPause" => on_application_pause);
    m1!(Kiip, "Kiip", arg_bool, "OnApplicationPause" => on_application_pause);
    m1!(EZAnimator, "EZAnimator", arg_i32, "OnLevelWasLoaded" => on_level_was_loaded);
    m1!(UIManager, "UIManager", arg_i32, "OnLevelWasLoaded" => on_level_was_loaded);

    // EZ GUI animations: BroadcastMessage("OnEZTranslated" / "OnEZRotated" / "OnEZScaled").
    m0!(UITextField, "UITextField",
        "OnEZTranslated" => on_ez_translated,
        "OnEZRotated" => on_ez_rotated,
        "OnEZScaled" => on_ez_scaled,
    );

    // MessageController: gameObject.SendMessage(msg.methodName, msg, DontRequireReceiver).
    m1!(MapPanel, "MapPanel", obj, "_UpdateActiveCamera" => _update_active_camera);
    let _: Option<Gc<MessageUpdateActiveCamera>> = None; // the argument type `obj` converts to

    // tk2dButton: targetObject.SendMessage(messageName) (ChestGame.prefab).
    m0!(ChestGame, "ChestGame", "ContinueSpeedUpButtonDelegate" => continue_speed_up_button_delegate);

    // Invoke / InvokeRepeating by name.
    anim_complete!(
        AutoSprite => "AutoSprite",
        UIActionBtn => "UIActionBtn",
        UIBtnChangePanel => "UIBtnChangePanel",
        UIBtnLoadScene => "UIBtnLoadScene",
        UIBtnWWW => "UIBtnWWW",
        UIButton => "UIButton",
        UIListButton => "UIListButton",
        UIListItem => "UIListItem",
        UIPanelTab => "UIPanelTab",
        UIProgressBar => "UIProgressBar",
        UIRadioBtn => "UIRadioBtn",
        UIScrollKnob => "UIScrollKnob",
        UISlider => "UISlider",
        UIStateToggleBtn => "UIStateToggleBtn",
        UITextField => "UITextField",
    );
    m0!(BlizzardWeaponManager, "BlizzardWeaponManager", "Blizzard" => blizzard);
    // WeaponScript.DestroyWeapon (virtual; PinataWeaponScript keeps the base body).
    register_method::<PinataWeaponScript>("PinataWeaponScript", "DestroyWeapon", |s, _| {
        if let Some(g) = s.get::<PinataWeaponScript>() { WeaponScriptVirtual::destroy_weapon(g); }
    });
    m0!(PumpkinChunkWeaponScript, "PumpkinChunkWeaponScript", "switchImage" => switch_image);
    m0!(SpriteManager, "SpriteManager", "UpdateBounds" => update_bounds);
    m0!(UIBtnLoadScene, "UIBtnLoadScene", "DoLoadScene" => do_load_scene);
    m0!(UIBtnWWW, "UIBtnWWW", "DoURL" => do_url);
    m0!(randomRotate, "randomRotate", "randomRot" => random_rot);
    m0!(EtceteraUIManager, "EtceteraUIManager", "hideProgress" => hide_progress);

    // PlayHaven's message to its listener.
    m0!(GHPlayHavenScript, "GHPlayHavenScript", "OnPlayHavenContentDismissed" => on_play_haven_content_dismissed);

    // Native plugins' UnitySendMessage(manager, method, string).
    ms!(GoogleIABManager, "GoogleIABManager",
        "billingSupported" => billing_supported,
        "billingNotSupported" => billing_not_supported,
        "queryInventorySucceeded" => query_inventory_succeeded,
        "queryInventoryFailed" => query_inventory_failed,
        "purchaseCompleteAwaitingVerification" => purchase_complete_awaiting_verification,
        "purchaseSucceeded" => purchase_succeeded,
        "purchaseFailed" => purchase_failed,
        "consumePurchaseSucceeded" => consume_purchase_succeeded,
        "consumePurchaseFailed" => consume_purchase_failed,
    );
    ms!(AmazonIAPManager, "AmazonIAPManager",
        "itemDataRequestFailed" => item_data_request_failed,
        "itemDataRequestFinished" => item_data_request_finished,
        "purchaseFailed" => purchase_failed,
        "purchaseSuccessful" => purchase_successful,
        "purchaseUpdatesRequestFailed" => purchase_updates_request_failed,
        "purchaseUpdatesRequestSuccessful" => purchase_updates_request_successful,
        "onSdkAvailable" => on_sdk_available,
        "onGetUserIdResponse" => on_get_user_id_response,
    );
    ms!(EtceteraAndroidManager, "EtceteraAndroidManager",
        "alertButtonClicked" => alert_button_clicked,
        "alertCancelled" => alert_cancelled,
        "promptFinishedWithText" => prompt_finished_with_text,
        "promptCancelled" => prompt_cancelled,
        "twoFieldPromptCancelled" => two_field_prompt_cancelled,
        "webViewCancelled" => web_view_cancelled,
        "albumChooserCancelled" => album_chooser_cancelled,
        "albumChooserSucceeded" => album_chooser_succeeded,
        "photoChooserCancelled" => photo_chooser_cancelled,
        "photoChooserSucceeded" => photo_chooser_succeeded,
        "videoRecordingSucceeded" => video_recording_succeeded,
        "videoRecordingCancelled" => video_recording_cancelled,
        "ttsInitialized" => tts_initialized,
        "ttsUtteranceCompleted" => tts_utterance_completed,
        "askForReviewWillOpenMarket" => ask_for_review_will_open_market,
        "askForReviewRemindMeLater" => ask_for_review_remind_me_later,
        "askForReviewDontAskAgain" => ask_for_review_dont_ask_again,
        "notificationReceived" => notification_received,
    );
    ms!(ChartboostAndroidManager, "ChartboostAndroidManager",
        "didCacheInterstitial" => did_cache_interstitial,
        "didFailToLoadInterstitial" => did_fail_to_load_interstitial,
        "didDismissInterstitial" => did_dismiss_interstitial,
        "didClickInterstitial" => did_click_interstitial,
        "didCloseInterstitial" => did_close_interstitial,
        "didCacheMoreApps" => did_cache_more_apps,
        "didFailToLoadMoreApps" => did_fail_to_load_more_apps,
        "didDismissMoreApps" => did_dismiss_more_apps,
        "didCloseMoreApps" => did_close_more_apps,
        "didClickMoreApps" => did_click_more_apps,
        "didCacheRewardedVideo" => did_cache_rewarded_video,
        "didFailToLoadRewardedVideo" => did_fail_to_load_rewarded_video,
        "didDismissRewardedVideo" => did_dismiss_rewarded_video,
        "didCloseRewardedVideo" => did_close_rewarded_video,
        "didClickRewardedVideo" => did_click_rewarded_video,
        "didCompleteRewardedVideo" => did_complete_rewarded_video,
        "didFailToLoadUrl" => did_fail_to_load_url,
    );
    ms!(FlurryAndroidManager, "FlurryAndroidManager",
        "adAvailableForSpace" => ad_available_for_space,
        "adNotAvailableForSpace" => ad_not_available_for_space,
        "onAdClosed" => on_ad_closed,
        "onApplicationExit" => on_application_exit,
        "onRenderFailed" => on_render_failed,
        "spaceDidFailToReceiveAd" => space_did_fail_to_receive_ad,
        "spaceDidReceiveAd" => space_did_receive_ad,
        "onAdClicked" => on_ad_clicked,
        "onAdOpened" => on_ad_opened,
        "onVideoCompleted" => on_video_completed,
    );
    ms!(TapjoyPlugin, "TapjoyPlugin",
        "TapjoyConnectSuccess" => tapjoy_connect_success,
        "TapjoyConnectFail" => tapjoy_connect_fail,
        "TapPointsLoaded" => tap_points_loaded,
        "TapPointsLoadedError" => tap_points_loaded_error,
        "TapPointsSpent" => tap_points_spent,
        "TapPointsSpendError" => tap_points_spend_error,
        "TapPointsAwarded" => tap_points_awarded,
        "TapPointsAwardError" => tap_points_award_error,
        "CurrencyEarned" => currency_earned,
        "FullScreenAdLoaded" => full_screen_ad_loaded,
        "FullScreenAdError" => full_screen_ad_error,
        "DisplayAdLoaded" => display_ad_loaded,
        "DisplayAdError" => display_ad_error,
        "VideoAdStart" => video_ad_start,
        "VideoAdError" => video_ad_error,
        "VideoAdComplete" => video_ad_complete,
        "ShowOffersError" => show_offers_error,
        "ViewOpened" => view_opened,
        "ViewClosed" => view_closed,
        "SendEventCompleteWithContent" => send_event_complete_with_content,
        "SendEventComplete" => send_event_complete,
        "ContentIsReady" => content_is_ready,
        "SendEventFail" => send_event_fail,
        "ContentDidAppear" => content_did_appear,
        "ContentDidDisappear" => content_did_disappear,
        "DidRequestAction" => did_request_action,
    );
}
