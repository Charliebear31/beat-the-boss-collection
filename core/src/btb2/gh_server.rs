//! Game Hive's Kick the Boss 2 server (http://www.kicktheboss2.com/KTB2/Android/), answered locally through
//! engine/www.rs. Every WWW use in BTB2 2.8.0 (src/btb2):
//!   ServerHandler.CheckConnectionToGHServerEnum  GetServerUTCTime.php (POST notEmpty)          -> ServerTime
//!   ServerHandler.LoadServerVarsEnum             ServerVars/KTB2_Vars.php?dummyVar=Y_M_D_h_m_s (GET; iOS:
//!                                                KTB2_Vars_<appVersion>.php, test mode: KTB2_Vars_Test.php)
//!                                                -> needToDoPlayerLogin + every ServerVars.LoadServerVarsFromServer key
//!   ServerHandler.UpdatePlayerInfoEnum           PlayerLogin.php (test mode PlayerLoginTest.php; POST GHID, deviceID,
//!                                                stats...) -> DiamondRewardAmount, CoinRewardAmount (crowned boss),
//!                                                isHacker, GHID
//!   ServerHandler.PromptGHID                     LogCustomerService.php (POST GHID; reply unread)
//!   ServerHandler.UpdatePlayerLastRatedVersion   UpdateLastRatedVersion.php (POST GHID, appVersion; reply unread)
//!   ServerHandler.UpdatePlayerPushNotificationToken UpdateToken.php (POST GHID, deviceToken; reply unread)
//!   AdsHandler.CheckFlurryRewardsEnum            FlurryGetRewards.php (POST sha1Mac, imei, appBundle, needToClear)
//!                                                -> adsRewardCoins, adsRewardDiamonds, returnLog
//!   IAPHandler                                   android_verify_iap_prime31.php / amazon_verify_iap_rvs.php: after
//!                                                a bank purchase, which the port's billing reports as complete
//!                                                for free (user choice) -> verificationResult "1" (passed).
//! Not answered (network error, like an offline device): the stage asset stream (GHConst.Bundle_URL_Home on S3,
//! BundleVersionURL on EC2; unused in 2.8.0, InitStageBundleMaps is empty), the SDK hosts, and `file://` reads
//! (BossCustomFaceScript / PlayScene: local files, not this server).
//!
//! Replies are JSON objects whose values are all strings (PHP json_encode of the MySQL row), which is what the
//! game's MiniJSON + `TryGettingResponseData` (= `obj.ToString()`) + `X.TryParse` read.
//!
//! The real replies are lost (the server is gone, nothing archived: NOTES.md "Events"). Every value is rebuilt
//! from the game itself: SaveFile.cs defaults (which the ServerVars constructor copies, i.e. the values the
//! game ran with before its first server reply), GameModel.appVersion, the Localization strings that describe
//! each event. Each value that is not simply the shipped default is marked `// PORT: reconstructed` with its
//! reason. Ad networks (Tapjoy, Kiip, PlayHaven, Chartboost, Flurry) have no SDK in the port; their shares
//! keep the shipped defaults (the port's SDK stubs answer "no ad").
//!
//! Rotating events follow the real date (UTC, like the port's DateTime.Now / UtcNow):
//! - "Bonus Goodies" promotion (GameModel.BossDeathHandler -> AdsHandler.RewardPromotionPackage): every weekend,
//!   Friday 00:00 to Monday 00:00; collected once per window (playerInfo.lastPromotionCollectedDateTime).
//! - crowned boss (PlayerLogin -> BossScript.AddCrownToBoss): once per week (the first PlayerLogin of each
//!   Monday-based week), remembered in PlayerPrefs.
//! - daily reward (AdsHandler.CheckDailyReward) is the game's own: it only needs GetServerUTCTime to answer.

use crate::engine::application::PlayerPrefs;
use crate::engine::www;

/// The game's server root on Android (ServerHandler.SetBaseServerURL, regular version).
pub const BASE_URL: &str = "http://www.kicktheboss2.com/KTB2/Android/";
/// Prefix registered with engine::www (KTB2 and KTB2R, every platform folder).
pub const PREFIX: &str = "http://www.kicktheboss2.com/";

/// GameModel.appVersion of the shipped build.
pub const APP_VERSION: &str = "2.8.0";

const PREF_CROWN_WEEK: &str = "KTB2Server_CrownWeek";

/// Registers the server (btb2::boot).
pub fn register() {
    www::register_handler(PREFIX, handle);
}

/// The request handler (engine::www::Handler).
pub fn handle(url: &str, form: &[(String, String)]) -> Result<String, String> {
    handle_at(url, form, now_unix())
}

/// Same as `handle` at a given time (seconds since 1970, UTC) - tests.
pub fn handle_at(url: &str, form: &[(String, String)], now: i64) -> Result<String, String> {
    let path = url.split(['?', '#']).next().unwrap_or("");
    let page = path.rsplit('/').next().unwrap_or("");
    let field = |k: &str| form.iter().find(|(n, _)| n == k).map(|(_, v)| v.as_str()).unwrap_or("");
    match page {
        "GetServerUTCTime.php" => Ok(json(&[("ServerTime".into(), fmt_time(now))])),
        // KTB2_Vars.php (Android), KTB2_Vars_<appVersion>.php (iOS), KTB2_Vars_Test.php (GameModel.isTestMode):
        // one table. PORT: reconstructed - the test page's own values are unknown; it serves the live ones.
        p if p.starts_with("KTB2_Vars") && p.ends_with(".php") => Ok(json(&server_vars(now))),
        "PlayerLogin.php" | "PlayerLoginTest.php" => Ok(json(&player_login(field("GHID"), field("deviceID"), now))),
        "FlurryGetRewards.php" => Ok(json(&flurry_rewards())),
        // IAPHandler.CheckIAPReceiptEnumAndroid: verificationResult "0" = rejected ("IAP hack"), anything else passes.
        // PORT: user choice 2026-12-11 - bank purchases are granted free (google_iab.rs reports every purchase as
        // complete), so the local server passes every receipt. The log keys are printed by the game.
        "android_verify_iap_prime31.php" | "amazon_verify_iap_rvs.php" => Ok(json(&[
            ("verificationResult".into(), "1".into()),
            ("iapProduct".into(), field("productID").to_string()),
            ("iapLog".into(), "port: offline purchase".into()),
            ("ghLog".into(), String::new()),
        ])),
        // Fire and forget (the game never reads the reply).
        // PORT: reconstructed - reply body unknown; any text works.
        "LogCustomerService.php" | "UpdateLastRatedVersion.php" | "UpdateToken.php" => Ok(json(&[("result".into(), "ok".into())])),
        // PORT: reconstructed - an unknown page on a live PHP host answers 404 (Unity: www.error set).
        _ => Err("404 Not Found".to_string()),
    }
}

// ---------------------------------------------------------------- KTB2_Vars.php

/// `needToDoPlayerLogin` (ServerHandler.LoadServerVarsEnum) + every key ServerVars.LoadServerVarsFromServer
/// reads, in that order.
pub fn server_vars(now: i64) -> Vec<(String, String)> {
    let mut v: Vec<(String, String)> = Vec::new();
    let mut put = |k: &str, val: &str| v.push((k.to_string(), val.to_string()));
    // PORT: reconstructed - the server asked for the player login (it is what delivers the crowned boss).
    put("needToDoPlayerLogin", "true");
    // SaveFile defaults (ServerVars constructor) unless marked.
    put("defaultInGameFreeRewardAmount", "250");
    // PORT: reconstructed - the bank's free-diamond button opens the Tapjoy offer wall, which has no SDK on
    // PC/Wii U; the server hides it (the shipped default, false).
    put("showFreeDiamondButton", "false");
    // PORT: reconstructed - live server (out of store review): limbs and bullet holes on (the default false
    // is the review-safe build value; isInReview below).
    put("canCutLimbsAndBulletHoles", "true");
    // PORT: reconstructed - the custom boss / photo banner (HUD.LoadBossTab, objectives 77/78) shipped live in
    // 2.x; the server switched it on.
    put("canDoPhoto", "true");
    // PORT: reconstructed - the shipped version, so the "new version available" prompt never shows
    // (GameModel: appVersion != latestVersion).
    put("latestVersion", APP_VERSION);
    put("bossRecoverWaitTime", "25");
    put("bossRecoverWaitTimeMin", "15");
    put("dramaticKillChance", "0.03");
    put("bossDeathAdsWait", "1");
    put("bossKillCoins", "8");
    put("bossKillDramaticCoins", "15");
    put("bossGroanChance", "0.3");
    put("bossSayMessageChance", "0.6");
    put("bossRandomActionWait", "5");
    put("bossDeathHealRate", "10");
    put("bossFastRecoverPowerUpRate", "60");
    put("bossWeaponPartDropChance", "0.15");
    put("freeCoinTaskRewardAmount", "500");
    put("defaultCoinsOnGround", "10");
    put("defaultDiamondsOnGround", "10");
    put("initialBoostWeaponsUnlocked", "7");
    put("initialBoostRate", "2");
    put("numCoinsPerDiamondSell", "15");
    put("chestGamePlayCost", "9");
    put("chestGameContinueMaxTime", "10");
    put("chestGameHeartValue", "3");
    put("chestGameDiamondValue", "1.2");
    put("chestGameCoinValue", "0.04");
    put("pirateContinueCost1", "19");
    put("pirateContinueCost2", "29");
    put("pirateContinueCost3", "49");
    put("pirateContinueCost4", "99");
    put("pirateContinueCost5", "149");
    put("pirateContinueCost6", "299");
    put("pirateContinueCost7", "399");
    put("pirateContinueCost8", "499");
    put("timeToShowSpeedUpButton", "3");
    let (begin, end) = promotion_window(now);
    put("promotionStartTime", &fmt_time(begin));
    put("promotionEndTime", &fmt_time(end));
    let (c, d, h) = PROMOTION_BONUS;
    put("promotionBonusCoins", &c.to_string());
    put("promotionBonusDiamonds", &d.to_string());
    put("promotionBonusHearts", &h.to_string());
    // PORT: reconstructed - the Battle Run cross-promotion links to a store page the console cannot open.
    put("needToShowBattleRunAds", "false");
    put("firstTimeBonusPercentage", "0.5");
    // PORT: reconstructed - IAP bonus promotions only change real-money purchases, which the port's billing
    // reports as not supported; no IAP promotion is running (start long past, as the shipped MinValue).
    put("iapPromotionStartTime", "2014-01-01 00:00:00");
    put("iapPromotionDurationInHours", "24");
    put("iapPromotionPercentage", "0.5");
    put("iapPromotionMaxCount", "1");
    put("maxDropItemTime", "600");
    put("timeDecreasedByKill", "60");
    put("maxDropItemKillCount", "3");
    put("secondsToRewardFreeCoinTask", "4");
    put("levelToStartShowingAds", "9");
    put("levelToStartShowingGHAds", "7");
    put("bossDeathShowAdsPercentage", "0.15");
    put("bossDeathShowGHMessagePercentage", "0.2");
    put("dailyCheckOutGameFreeCoinCount", "5");
    put("dailyCheckOutGameFreeDiamondCount", "5");
    put("freeDiamondTaskRewardAmount", "10");
    put("enableTapjoy", "true");
    put("enableKiip", "true");
    put("enablePlayHaven", "true");
    put("enableChartboost", "true");
    put("enableFlurry", "true");
    put("bossDeathAdsTapjoyPercentage", "0");
    put("bossDeathAdsKiipPercentage", "0");
    put("bossDeathAdsPlayHavenPercentage", "0");
    put("bossDeathAdsChartboostPercentage", "1");
    put("bossDeathAdsFlurryPercentage", "0");
    put("freeCoinsTapjoyPercentage", "0");
    put("freeCoinsKiipPercentage", "0");
    put("freeCoinsPlayHavenPercentage", "0");
    put("freeCoinsChartboostPercentage", "1");
    put("freeCoinsFlurryPercentage", "0");
    put("freeDiamondsTapjoyPercentage", "1");
    put("freeDiamondsKiipPercentage", "0");
    put("freeDiamondsPlayHavenPercentage", "0");
    put("freeDiamondsChartboostPercentage", "0");
    put("freeDiamondsFlurryPercentage", "0");
    put("moreGamesTapjoyPercentage", "1");
    put("moreGamesKiipPercentage", "0");
    put("moreGamesPlayHavenPercentage", "0");
    put("moreGamesChartboostPercentage", "0");
    put("moreGamesFlurryPercentage", "0");
    put("coins1Amount", "2500");
    put("coins2Amount", "14000");
    put("coins3Amount", "30000");
    put("coins4Amount", "65000");
    put("coins5Amount", "180000");
    put("coins6Amount", "450000");
    put("diamonds1Amount", "110");
    put("diamonds2Amount", "580");
    put("diamonds3Amount", "1210");
    put("diamonds4Amount", "2530");
    put("diamonds5Amount", "6600");
    put("diamonds6Amount", "15500");
    put("showCoinPack5", "true");
    put("showCoinPack6", "true");
    put("showDiamondPack5", "true");
    put("showDiamondPack6", "true");
    put("defaultCoins1Cost", "0.99");
    put("defaultCoins2Cost", "4.99");
    put("defaultCoins3Cost", "9.99");
    put("defaultCoins4Cost", "19.99");
    put("defaultCoins5Cost", "49.99");
    put("defaultCoins6Cost", "99.99");
    put("defaultDiamonds1Cost", "0.99");
    put("defaultDiamonds2Cost", "4.99");
    put("defaultDiamonds3Cost", "9.99");
    put("defaultDiamonds4Cost", "19.99");
    put("defaultDiamonds5Cost", "49.99");
    put("defaultDiamonds6Cost", "99.99");
    put("autoSaveDuration", "180");
    put("serverVarsCheckWait", "30");
    put("minutesToShowAnnouncement", "15");
    put("hoursToNextFreePirateToken", "4");
    put("needInternetToCollectWeapon", "false");
    put("speedUpCostDiamondRatio", "1.5");
    put("hoursToShowNotification1", "24");
    put("hoursToShowNotification2", "48");
    // PORT: reconstructed - the live server ended store-review mode (the shipped default true hides blood and
    // wounds on every weapon; WeaponScript etc.). Blood still waits for minLevelToShowBlood.
    put("isInReview", "false");
    put("minLevelToShowBlood", "5");
    put("iAPStatsTrackCount", "10");
    v
}

/// The "Bonus Goodies" package (coins, diamonds, hearts).
// PORT: reconstructed - the real amounts are unknown: the smallest coin pack (coins1Amount 2500), the
// free-diamond task (freeDiamondTaskRewardAmount 10) and one heart.
pub const PROMOTION_BONUS: (i32, i32, i32) = (2500, 10, 1);

/// The current (or last) weekend promotion: Friday 00:00 to Monday 00:00.
// PORT: reconstructed - Game Hive's real promotion calendar is unknown; promotions rotate by the real date.
// The game compares these times with GetCurrentDateTime().ToLocalTime(); the port's clock is UTC.
pub fn promotion_window(now: i64) -> (i64, i64) {
    // Collection launcher switch (AUTO = this calendar, ON = a promotion now, OFF = none).
    crate::collection::events::window("btb2.promo", now, promotion_window_auto(now), 3 * 86400)
}

fn promotion_window_auto(now: i64) -> (i64, i64) {
    let day = now.div_euclid(86400);
    // 1970-01-01 was a Thursday: weekday 0 = Monday.
    let wd = (day + 3).rem_euclid(7);
    let days_since_friday = (wd - 4).rem_euclid(7);
    let begin = (day - days_since_friday) * 86400;
    (begin, begin + 3 * 86400)
}

// ---------------------------------------------------------------- PlayerLogin.php

/// Monday-based week number (days since 1970-01-05, the first Monday, / 7).
pub fn week_of(now: i64) -> i64 { (now.div_euclid(86400) - 4).div_euclid(7) }

/// Whether this week's crown is still to give; marks it given.
fn crown_due(now: i64) -> bool {
    // Collection launcher switch (AUTO = once a week, ON = every login, OFF = never).
    crate::collection::events::due("btb2.crown", || crown_due_auto(now))
}

fn crown_due_auto(now: i64) -> bool {
    let week = week_of(now);
    let given = PlayerPrefs::get_int_or(PREF_CROWN_WEEK, i32::MIN) as i64;
    if given == week { return false; }
    // Written to disk with the other prefs (PlayerPrefs.Save / quit), like Unity.
    PlayerPrefs::set_int(PREF_CROWN_WEEK, week as i32);
    true
}

/// The crowned-boss reward (coins, diamonds).
// PORT: reconstructed - the real push rewards are unknown: 500 coins (freeCoinTaskRewardAmount) and 10
// diamonds (freeDiamondTaskRewardAmount), once per week. The game crowns the boss when diamonds >= 1 or
// coins > 1, and pays them when the crowned boss is killed.
pub const CROWN_REWARD: (i32, i32) = (500, 10);

fn player_login(ghid: &str, device_id: &str, now: i64) -> Vec<(String, String)> {
    let (c, d) = if crown_due(now) { CROWN_REWARD } else { (0, 0) };
    let mut v = vec![("DiamondRewardAmount".to_string(), d.to_string()), ("CoinRewardAmount".to_string(), c.to_string())];
    // Never a hacker (int.TryParse -> Convert.ToBoolean).
    v.push(("isHacker".into(), "0".into()));
    // The game stores the returned GHID as its id (playerInfo.SetGHID): echo it, or give a new player one.
    // PORT: reconstructed - Game Hive's id format is unknown; a new id is 32 hex digits from the device id/time.
    let id = if ghid.is_empty() { new_ghid(device_id, now) } else { ghid.to_string() };
    v.push(("GHID".into(), id));
    v
}

fn new_ghid(seed: &str, now: i64) -> String {
    // FNV-1a 64 twice (two seeds) -> 128 bits.
    let h = |salt: u64| {
        let mut x: u64 = 0xcbf29ce484222325 ^ salt;
        for b in seed.bytes().chain(now.to_le_bytes()) {
            x ^= b as u64;
            x = x.wrapping_mul(0x100000001b3);
        }
        x
    };
    format!("{:016x}{:016x}", h(1), h(2))
}

// ---------------------------------------------------------------- FlurryGetRewards.php

/// Flurry video rewards waiting for this device: none (no Flurry SDK, so no video was ever watched).
fn flurry_rewards() -> Vec<(String, String)> {
    vec![
        ("adsRewardCoins".into(), "0".into()),
        ("adsRewardDiamonds".into(), "0".into()),
        // PORT: reconstructed - log text unknown (only printed).
        ("returnLog".into(), "no rewards".into()),
    ]
}

// ---------------------------------------------------------------- helpers

/// Seconds since 1970 (UTC), the port's DateTime.UtcNow. Native test runs can shift it with
/// env BTB_CLOCK_OFFSET_SECS (as BTB1's probe).
pub fn now_unix() -> i64 {
    let t = std::time::SystemTime::now().duration_since(std::time::UNIX_EPOCH).map(|d| d.as_secs() as i64).unwrap_or(0);
    #[cfg(not(target_arch = "wasm32"))]
    let t = t + std::env::var("BTB_CLOCK_OFFSET_SECS").ok().and_then(|s| s.parse::<i64>().ok()).unwrap_or(0);
    t
}

/// "yyyy-MM-dd HH:mm:ss" (what DateTime.TryParse reads in every culture).
pub fn fmt_time(t: i64) -> String {
    let days = t.div_euclid(86400);
    let s = t.rem_euclid(86400);
    let (y, m, d) = civil_from_days(days);
    format!("{y:04}-{m:02}-{d:02} {:02}:{:02}:{:02}", s / 3600, s / 60 % 60, s % 60)
}

/// Days since 1970-01-01 -> (year, month, day) (H. Hinnant's algorithm).
fn civil_from_days(z: i64) -> (i64, u32, u32) {
    let z = z + 719468;
    let era = z.div_euclid(146097);
    let doe = z - era * 146097;
    let yoe = (doe - doe / 1460 + doe / 36524 - doe / 146096) / 365;
    let y = yoe + era * 400;
    let doy = doe - (365 * yoe + yoe / 4 - yoe / 100);
    let mp = (5 * doy + 2) / 153;
    let d = (doy - (153 * mp + 2) / 5 + 1) as u32;
    let m = if mp < 10 { mp + 3 } else { mp - 9 } as u32;
    (if m <= 2 { y + 1 } else { y }, m, d)
}

/// A JSON object of string values (PHP json_encode style: "/" escaped).
pub fn json(kv: &[(String, String)]) -> String {
    fn esc(s: &str, out: &mut String) {
        out.push('"');
        for c in s.chars() {
            match c {
                '"' => out.push_str("\\\""),
                '\\' => out.push_str("\\\\"),
                '/' => out.push_str("\\/"),
                '\n' => out.push_str("\\n"),
                '\r' => out.push_str("\\r"),
                '\t' => out.push_str("\\t"),
                c if (c as u32) < 0x20 || (c as u32) > 0x7e => {
                    let mut b = [0u16; 2];
                    for u in c.encode_utf16(&mut b) { out.push_str(&format!("\\u{:04x}", u)); }
                }
                c => out.push(c),
            }
        }
        out.push('"');
    }
    let mut out = String::from("{");
    for (i, (k, v)) in kv.iter().enumerate() {
        if i > 0 { out.push(','); }
        esc(k, &mut out);
        out.push(':');
        esc(v, &mut out);
    }
    out.push('}');
    out
}

#[cfg(test)]
mod tests {
    use super::*;

    fn get<'a>(kv: &'a [(String, String)], k: &str) -> &'a str { kv.iter().find(|(n, _)| n == k).map(|(_, v)| v.as_str()).unwrap_or("") }

    // 2026-12-10 12:00:00 UTC is a Thursday.
    const THU: i64 = 1_796_904_000;

    /// Every key ServerVars.LoadServerVarsFromServer + ServerHandler.LoadServerVarsEnum read (from the C#).
    const KEYS: &[&str] = &[
        "needToDoPlayerLogin", "defaultInGameFreeRewardAmount", "showFreeDiamondButton", "canCutLimbsAndBulletHoles", "canDoPhoto",
        "latestVersion", "bossRecoverWaitTime", "bossRecoverWaitTimeMin", "dramaticKillChance", "bossDeathAdsWait", "bossKillCoins",
        "bossKillDramaticCoins", "bossGroanChance", "bossSayMessageChance", "bossRandomActionWait", "bossDeathHealRate",
        "bossFastRecoverPowerUpRate", "bossWeaponPartDropChance", "freeCoinTaskRewardAmount", "defaultCoinsOnGround",
        "defaultDiamondsOnGround", "initialBoostWeaponsUnlocked", "initialBoostRate", "numCoinsPerDiamondSell", "chestGamePlayCost",
        "chestGameContinueMaxTime", "chestGameHeartValue", "chestGameDiamondValue", "chestGameCoinValue", "pirateContinueCost1",
        "pirateContinueCost2", "pirateContinueCost3", "pirateContinueCost4", "pirateContinueCost5", "pirateContinueCost6",
        "pirateContinueCost7", "pirateContinueCost8", "timeToShowSpeedUpButton", "promotionStartTime", "promotionEndTime",
        "promotionBonusCoins", "promotionBonusDiamonds", "promotionBonusHearts", "needToShowBattleRunAds", "firstTimeBonusPercentage",
        "iapPromotionStartTime", "iapPromotionDurationInHours", "iapPromotionPercentage", "iapPromotionMaxCount", "maxDropItemTime",
        "timeDecreasedByKill", "maxDropItemKillCount", "secondsToRewardFreeCoinTask", "levelToStartShowingAds",
        "levelToStartShowingGHAds", "bossDeathShowAdsPercentage", "bossDeathShowGHMessagePercentage", "dailyCheckOutGameFreeCoinCount",
        "dailyCheckOutGameFreeDiamondCount", "freeDiamondTaskRewardAmount", "enableTapjoy", "enableKiip", "enablePlayHaven",
        "enableChartboost", "enableFlurry", "bossDeathAdsTapjoyPercentage", "bossDeathAdsKiipPercentage",
        "bossDeathAdsPlayHavenPercentage", "bossDeathAdsChartboostPercentage", "bossDeathAdsFlurryPercentage",
        "freeCoinsTapjoyPercentage", "freeCoinsKiipPercentage", "freeCoinsPlayHavenPercentage", "freeCoinsChartboostPercentage",
        "freeCoinsFlurryPercentage", "freeDiamondsTapjoyPercentage", "freeDiamondsKiipPercentage", "freeDiamondsPlayHavenPercentage",
        "freeDiamondsChartboostPercentage", "freeDiamondsFlurryPercentage", "moreGamesTapjoyPercentage", "moreGamesKiipPercentage",
        "moreGamesPlayHavenPercentage", "moreGamesChartboostPercentage", "moreGamesFlurryPercentage", "coins1Amount", "coins2Amount",
        "coins3Amount", "coins4Amount", "coins5Amount", "coins6Amount", "diamonds1Amount", "diamonds2Amount", "diamonds3Amount",
        "diamonds4Amount", "diamonds5Amount", "diamonds6Amount", "showCoinPack5", "showCoinPack6", "showDiamondPack5",
        "showDiamondPack6", "defaultCoins1Cost", "defaultCoins2Cost", "defaultCoins3Cost", "defaultCoins4Cost", "defaultCoins5Cost",
        "defaultCoins6Cost", "defaultDiamonds1Cost", "defaultDiamonds2Cost", "defaultDiamonds3Cost", "defaultDiamonds4Cost",
        "defaultDiamonds5Cost", "defaultDiamonds6Cost", "autoSaveDuration", "serverVarsCheckWait", "minutesToShowAnnouncement",
        "hoursToNextFreePirateToken", "needInternetToCollectWeapon", "speedUpCostDiamondRatio", "hoursToShowNotification1",
        "hoursToShowNotification2", "isInReview", "minLevelToShowBlood", "iAPStatsTrackCount",
    ];

    #[test]
    fn dates() {
        assert_eq!(fmt_time(0), "1970-01-01 00:00:00");
        assert_eq!(fmt_time(THU), "2026-12-10 12:00:00");
        assert_eq!(fmt_time(951_782_400), "2000-02-29 00:00:00");
    }

    #[test]
    fn server_vars_have_every_key_once() {
        let v = server_vars(THU);
        for k in KEYS {
            assert_eq!(v.iter().filter(|(n, _)| n == k).count(), 1, "key {k}");
        }
        assert_eq!(v.len(), KEYS.len());
        assert_eq!(get(&v, "latestVersion"), "2.8.0");
        assert_eq!(get(&v, "needToDoPlayerLogin"), "true");
        assert_eq!(get(&v, "isInReview"), "false");
        // Every bool parses with bool.TryParse, every number with float.TryParse.
        for (k, val) in &v {
            if k.ends_with("Time") { continue; }
            assert!(val == "true" || val == "false" || val.parse::<f64>().is_ok() || k == "latestVersion", "{k}={val}");
        }
    }

    #[test]
    fn promotion_rotates_by_date() {
        // Thursday: last weekend's promotion is over.
        let v = server_vars(THU);
        assert_eq!(get(&v, "promotionStartTime"), "2026-12-04 00:00:00");
        assert_eq!(get(&v, "promotionEndTime"), "2026-12-07 00:00:00");
        // Saturday: this weekend's promotion is on.
        let sat = THU + 2 * 86400;
        let (b, e) = promotion_window(sat);
        assert_eq!(fmt_time(b), "2026-12-11 00:00:00");
        assert!(b < sat && sat < e);
        // Friday 00:00 exactly starts a new window.
        let fri = THU + 12 * 3600;
        assert_eq!(promotion_window(fri).0, fri);
    }

    #[test]
    fn server_time_and_routes() {
        let r = handle_at("http://www.kicktheboss2.com/KTB2/Android/GetServerUTCTime.php", &[("notEmpty".into(), "notEmpty".into())], THU).unwrap();
        assert_eq!(r, "{\"ServerTime\":\"2026-12-10 12:00:00\"}");
        for p in ["KTB2_Vars.php?dummyVar=2026_12_10_12_0_0", "KTB2_Vars_2.8.0.php?dummyVar=1", "KTB2_Vars_Test.php?dummyVar=1"] {
            let r = handle_at(&format!("http://www.kicktheboss2.com/KTB2/Android/ServerVars/{p}"), &[], THU).unwrap();
            assert!(r.starts_with("{\"needToDoPlayerLogin\":\"true\",\"defaultInGameFreeRewardAmount\":\"250\""), "{r}");
            assert!(r.ends_with("\"iAPStatsTrackCount\":\"10\"}"));
        }
        let r = handle_at("http://www.kicktheboss2.com/KTB2/Android/FlurryGetRewards.php", &[], THU).unwrap();
        assert_eq!(r, "{\"adsRewardCoins\":\"0\",\"adsRewardDiamonds\":\"0\",\"returnLog\":\"no rewards\"}");
        for p in ["UpdateToken.php", "UpdateLastRatedVersion.php", "LogCustomerService.php"] {
            assert_eq!(handle_at(&format!("http://www.kicktheboss2.com/KTB2/Android/{p}"), &[], THU).unwrap(), "{\"result\":\"ok\"}");
        }
        let v = handle_at("http://www.kicktheboss2.com/KTB2/Android/android_verify_iap_prime31.php", &[("productID".into(), "x.coins2".into())], THU).unwrap();
        assert!(v.contains("\"verificationResult\":\"1\"") && v.contains("\"iapProduct\":\"x.coins2\""));
    }

    #[test]
    fn crown_once_per_week_and_ghid_echo() {
        let tmp = std::env::temp_dir().join("btb2_gh_server_test_prefs.txt");
        PlayerPrefs::set_file_for_tests(Some(tmp.to_str().unwrap()));
        PlayerPrefs::delete_key(PREF_CROWN_WEEK);
        let f = |id: &str| vec![("GHID".to_string(), id.to_string()), ("deviceID".to_string(), "x".to_string())];
        let url = "http://www.kicktheboss2.com/KTB2/Android/PlayerLogin.php";
        let r = handle_at(url, &f("abc"), THU).unwrap();
        assert_eq!(r, "{\"DiamondRewardAmount\":\"10\",\"CoinRewardAmount\":\"500\",\"isHacker\":\"0\",\"GHID\":\"abc\"}");
        // Same week: no crown.
        let r = handle_at(url, &f("abc"), THU + 3600).unwrap();
        assert!(r.starts_with("{\"DiamondRewardAmount\":\"0\",\"CoinRewardAmount\":\"0\""));
        // Next Monday: a new crown (test-mode page too).
        let mon = THU + 4 * 86400;
        let r = handle_at("http://www.kicktheboss2.com/KTB2/Android/PlayerLoginTest.php", &f("abc"), mon).unwrap();
        assert!(r.contains("\"DiamondRewardAmount\":\"10\""));
        // New player: an id is made.
        let r = player_login("", "dev", THU);
        assert_eq!(get(&r, "GHID").len(), 32);
    }

    #[test]
    fn www_resolves_through_registry() {
        register();
        let ok = www::resolve("http://www.kicktheboss2.com/KTB2R/Android/UpdateToken.php", &[]);
        assert_eq!(ok.unwrap(), "{\"result\":\"ok\"}");
        let err = www::resolve("https://s3.amazonaws.com/KTB2_AssetStream/x", &[]);
        assert_eq!(err.unwrap_err(), www::NO_HOST_ERROR);
    }
}
