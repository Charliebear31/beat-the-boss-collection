//! Game Hive's Kick the Boss server (http://www.gamehivegames.com/KTB/Android/), answered locally through
//! engine/www.rs. GameController.cs talks to it:
//!   ServerVars/ktb_vars.php?dummyVar=...   (POST bundleVersion)  -> every server variable + the store sales
//!   PlayerLogin.php                        (POST GHID, IMEI_ID, deviceType, STATS_*, isTestUser)
//!                                          -> DiamondRewardAmount, CoinRewardAmount (crowned boss), GHID, IsTestUser
//!   CheckForCrownBoss.php                  (POST GHID, NeedToClearReward) -> the same reward keys
//!   UpdateLastRatedVersion.php, LogCustomerService.php (fire and forget) -> {"result":"ok"}
//! Replies are JSON objects whose values are all strings (PHP json_encode of the MySQL row), which is what
//! the game's MiniJSON + `TryGettingResponseData` (= `obj.ToString()`) + `X.TryParse` read.
//!
//! The real replies are lost (the server is gone). Every value below is rebuilt from the game itself: the
//! SaveFile.cs defaults (which mirror the server's values at ship time), GHConst.APP_VERSION, the
//! WeaponType / StoreItem tables. Each one is marked `// PORT: reconstructed` with its source. Ad networks
//! (Flurry, Tapjoy, Chartboost, PlayHaven, Aarki, SponsorPay) have no SDK in the port; their shares keep
//! the shipped defaults (the port's SDK stubs answer "no ad"). Aarki's own host (hs.aarki.net) and other SDK
//! hosts are not answered (network error), like an offline device; `enabledAarki` is false so the game never
//! calls it.
//!
//! Rotating events follow the real date (UTC, like the port's DateTime.Now):
//! - store sale: every weekend, Friday 00:00 to Monday 00:00; LoadOnSaleItems picks the weapons itself
//!   (Random.Range over the locked weapons) when `salesBeginTime` changes.
//! - crowned boss: once per week (the first PlayerLogin of each Monday-based week), remembered in PlayerPrefs.

use crate::engine::application::PlayerPrefs;
use crate::engine::www;

/// The game's server root (GameController.baseGHServerURL).
pub const BASE_URL: &str = "http://www.gamehivegames.com/KTB/Android/";
/// Prefix registered with engine::www (every platform folder under KTB/).
pub const PREFIX: &str = "http://www.gamehivegames.com/KTB/";

/// GHConst.APP_VERSION of the shipped build.
pub const APP_VERSION: &str = "2.64";

const PREF_CROWN_WEEK: &str = "GHServer_CrownWeek";

/// Registers the server (btb1::boot).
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
        "ktb_vars.php" => Ok(json(&server_vars(now))),
        "PlayerLogin.php" => Ok(json(&player_login(field("GHID"), field("IMEI_ID"), now))),
        "CheckForCrownBoss.php" => Ok(json(&crown_reply(crown_due(now, field("NeedToClearReward").eq_ignore_ascii_case("true"))))),
        "UpdateLastRatedVersion.php" | "LogCustomerService.php" => Ok(json(&[("result".into(), "ok".into())])),
        // PORT: reconstructed - an unknown page on a live PHP host answers 404 (Unity: www.error set).
        _ => Err("404 Not Found".to_string()),
    }
}

// ---------------------------------------------------------------- ktb_vars.php

/// Every variable LoadGHServerVariablesEnum + LoadOnSaleItems read, in that order.
pub fn server_vars(now: i64) -> Vec<(String, String)> {
    let mut v: Vec<(String, String)> = Vec::new();
    let mut put = |k: &str, val: String| v.push((k.to_string(), val));
    // "false" = live values (the game ignores the page when it says "true" outside super mode).
    put("isTesting", "false".into());
    // PORT: reconstructed - SaveFile.updateTimeStamp default.
    put("updateTimeStamp", "2012/06/19 08:26".into());
    // PORT: reconstructed - the shipped GHConst.APP_VERSION, so the "new version available" prompt never shows.
    put("latestVersion", APP_VERSION.into());
    // PORT: reconstructed - Game Hive's cross-promotion window (Kick the Boss 2) is closed: the store link
    // cannot open on the console, so no window is active (start = end, long past).
    put("gHAdsStartTime", "2012-06-19 00:00:00".into());
    put("gHAdsEndTime", "2012-06-19 00:00:00".into());
    // PORT: reconstructed - SaveFile defaults: gHAds KTB2 (0), max show count 5, KTB2 message and store link.
    put("gHAds", "0".into());
    put("gHAdsMaxShowCount", "5".into());
    put("adsLink", "https://play.google.com/store/apps/details?id=com.gamehivecorp.kicktheboss2".into());
    put("gHAdsMessage", "Kick the Boss 2 is available!".into());
    // PORT: reconstructed - SaveFile defaults for the death ads and ad network shares.
    put("deathAdsPercentage", "0.15".into());
    put("deathAdsShowOnFirstDay", "false".into());
    put("deathAdsWait", "1".into());
    put("deathAdsPercentageChartBoost", "0.5".into());
    put("deathAdsPercentagePlayHaven", "0.5".into());
    put("deathAdsPercentageGameHive", "0".into());
    put("freeCoinsAdsFlurry", "0".into());
    put("freeCoinsAdsFlurryVideo", "0".into());
    put("freeCoinsAdsTapjoy", "0".into());
    put("freeCoinsAdsChartBoost", "0".into());
    put("freeCoinsAdsPlayHaven", "0".into());
    put("freeCoinsAdsAarki", "0".into());
    put("freeCoinsAdsSponsorPay", "1".into());
    put("freeDiamondsAdsFlurry", "0".into());
    put("freeDiamondsAdsFlurryVideo", "0.5".into());
    put("freeDiamondsAdsTapjoy", "0.5".into());
    put("freeDiamondsAdsChartBoost", "0".into());
    put("freeDiamondsAdsPlayHaven", "0".into());
    put("freeDiamondsAdsAarki", "0".into());
    // PORT: reconstructed - SaveFile defaults for rewards (daily reward = base + increment per day in a row).
    put("flurryVideoRewardCoins", "150".into());
    put("dailyRewardCoinBase", "500".into());
    put("dailyRewardCoinIncrement", "100".into());
    put("playHavenClickCoinReward", "300".into());
    put("chartBoostClickCoinReward", "500".into());
    put("flurryVideoRewardDiamonds", "1".into());
    put("enabledAarki", "false".into());
    put("enabledFlurry", "true".into());
    put("enabledTapjoy", "true".into());
    put("enabledChartboost", "true".into());
    // PORT: reconstructed - SaveFile defaults (store item 16 = BossAmber, the death-ad store item).
    put("deathAdsGameHiveStoreItem", "16".into());
    put("hoursToShowAnnouncement", "3".into());
    put("dieCountToShowDiamond", "7".into());
    put("firstDiamondReward", "50".into());
    put("showDiamondIAP4", "true".into());
    put("currentTime", fmt_time(now));
    put("maxTapJoyComShowCount", "2".into());
    put("doUnrealisticOuch", "true".into());
    put("doUnrealisticOuchFemale", "true".into());
    put("maxDailyFreeCoinAdsCount", "5".into());
    put("playHavenFreeCoinWaitTime", "6".into());
    // PORT: reconstructed - the Office Jerk boss (StoreInfo: BossOfficeJerk, 10 coins) is complete in the
    // build's data and was switched on by the server after its release, so it is available.
    put("isOfficeJerkAvailable", "true".into());
    let (begin, end) = sale_window(now);
    put("salesBeginTime", fmt_time(begin));
    put("salesEndTime", fmt_time(end));
    // PORT: reconstructed - no forced sale items (onSaleItemIndex0 missing); the game puts this many random
    // locked weapons on sale at SaveFile.masterOnSalePercentage (50%).
    put("minWeaponOnSaleCount", "3".into());
    v
}

/// The current (or last) weekend sale: Friday 00:00 to Monday 00:00 UTC.
// PORT: reconstructed - Game Hive's real sale calendar is unknown; weekend sales rotate by the real date.
pub fn sale_window(now: i64) -> (i64, i64) {
    // Collection launcher switch (AUTO = this calendar, ON = a sale now, OFF = none).
    crate::collection::events::window("btb1.sale", now, sale_window_auto(now), 3 * 86400)
}

fn sale_window_auto(now: i64) -> (i64, i64) {
    let day = now.div_euclid(86400);
    // 1970-01-01 was a Thursday: weekday 0 = Monday.
    let wd = (day + 3).rem_euclid(7);
    let days_since_friday = (wd - 4).rem_euclid(7);
    let begin = (day - days_since_friday) * 86400;
    (begin, begin + 3 * 86400)
}

// ---------------------------------------------------------------- PlayerLogin.php / CheckForCrownBoss.php

/// Monday-based week number (days since 1970-01-05, the first Monday, / 7).
pub fn week_of(now: i64) -> i64 { (now.div_euclid(86400) - 4).div_euclid(7) }

/// Whether this week's crown is still to give (and marks it given when `take`).
fn crown_due(now: i64, take: bool) -> bool {
    // Collection launcher switch (AUTO = once a week, ON = every login, OFF = never).
    crate::collection::events::due("btb1.crown", || crown_due_auto(now, take))
}

fn crown_due_auto(now: i64, take: bool) -> bool {
    let week = week_of(now);
    let given = PlayerPrefs::get_int_or(PREF_CROWN_WEEK, i32::MIN) as i64;
    if given == week { return false; }
    if take {
        // Written to disk with the other prefs (PlayerPrefs.Save / quit), like Unity.
        PlayerPrefs::set_int(PREF_CROWN_WEEK, week as i32);
    }
    true
}

/// The crowned-boss reward keys.
// PORT: reconstructed - the real push rewards are unknown: 1 diamond (flurryVideoRewardDiamonds) and
// 500 coins (dailyRewardCoinBase), once per week.
fn crown_reply(due: bool) -> Vec<(String, String)> {
    let (d, c) = if due { ("1", "500") } else { ("0", "0") };
    vec![("DiamondRewardAmount".into(), d.into()), ("CoinRewardAmount".into(), c.into())]
}

fn player_login(ghid: &str, imei: &str, now: i64) -> Vec<(String, String)> {
    let mut v = crown_reply(crown_due(now, true));
    // The game stores the returned GHID as its id: echo it, or give a new player one.
    // PORT: reconstructed - Game Hive's id format is unknown; a new id is 32 hex digits from the device id/time.
    let id = if ghid.is_empty() { new_ghid(imei, now) } else { ghid.to_string() };
    v.push(("GHID".into(), id));
    // Never a tester (testers get 100000 coins / 10000 diamonds and a warning panel).
    v.push(("IsTestUser".into(), "false".into()));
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

// ---------------------------------------------------------------- helpers

/// Seconds since 1970 (UTC), the port's DateTime.Now.
pub fn now_unix() -> i64 {
    std::time::SystemTime::now().duration_since(std::time::UNIX_EPOCH).map(|d| d.as_secs() as i64).unwrap_or(0)
        + { #[cfg(not(target_arch = "wasm32"))] { std::env::var("BTB_CLOCK_OFFSET_SECS").ok().and_then(|s| s.parse::<i64>().ok()).unwrap_or(0) } #[cfg(target_arch = "wasm32")] { 0 } }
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

    #[test]
    fn dates() {
        assert_eq!(fmt_time(0), "1970-01-01 00:00:00");
        assert_eq!(fmt_time(THU), "2026-12-10 12:00:00");
        assert_eq!(fmt_time(951_782_400), "2000-02-29 00:00:00");
    }

    #[test]
    fn weekend_sale_rotates_by_date() {
        // Thursday: the last sale (Fri 4 Dec - Mon 7 Dec) is over.
        let (b, e) = sale_window(THU);
        assert_eq!(fmt_time(b), "2026-12-04 00:00:00");
        assert_eq!(fmt_time(e), "2026-12-07 00:00:00");
        // Saturday: this weekend's sale is on.
        let sat = THU + 2 * 86400;
        let (b, e) = sale_window(sat);
        assert_eq!(fmt_time(b), "2026-12-11 00:00:00");
        assert!(b < sat && sat < e);
    }

    #[test]
    fn server_vars_have_every_key_the_game_reads() {
        let v = server_vars(THU);
        for k in [
            "isTesting", "updateTimeStamp", "latestVersion", "gHAdsStartTime", "gHAdsEndTime", "gHAds", "gHAdsMaxShowCount", "adsLink",
            "gHAdsMessage", "deathAdsPercentage", "deathAdsShowOnFirstDay", "deathAdsWait", "deathAdsPercentageChartBoost",
            "deathAdsPercentagePlayHaven", "deathAdsPercentageGameHive", "freeCoinsAdsFlurry", "freeCoinsAdsFlurryVideo", "freeCoinsAdsTapjoy",
            "freeCoinsAdsChartBoost", "freeCoinsAdsPlayHaven", "freeCoinsAdsAarki", "freeCoinsAdsSponsorPay", "freeDiamondsAdsFlurry",
            "freeDiamondsAdsFlurryVideo", "freeDiamondsAdsTapjoy", "freeDiamondsAdsChartBoost", "freeDiamondsAdsPlayHaven",
            "freeDiamondsAdsAarki", "flurryVideoRewardCoins", "dailyRewardCoinBase", "dailyRewardCoinIncrement", "playHavenClickCoinReward",
            "chartBoostClickCoinReward", "flurryVideoRewardDiamonds", "enabledAarki", "enabledFlurry", "enabledTapjoy", "enabledChartboost",
            "deathAdsGameHiveStoreItem", "hoursToShowAnnouncement", "dieCountToShowDiamond", "firstDiamondReward", "showDiamondIAP4",
            "currentTime", "maxTapJoyComShowCount", "doUnrealisticOuch", "doUnrealisticOuchFemale", "maxDailyFreeCoinAdsCount",
            "playHavenFreeCoinWaitTime", "isOfficeJerkAvailable", "salesBeginTime", "salesEndTime", "minWeaponOnSaleCount",
        ] {
            assert!(v.iter().any(|(n, _)| n == k), "missing {k}");
        }
        assert_eq!(get(&v, "isTesting"), "false");
        assert_eq!(get(&v, "latestVersion"), "2.64");
        assert_eq!(get(&v, "currentTime"), "2026-12-10 12:00:00");
        assert_eq!(get(&v, "onSaleItemIndex0"), "");
    }

    #[test]
    fn handler_routes_and_json() {
        let r = handle_at("http://www.gamehivegames.com/KTB/Android/ServerVars/ktb_vars.php?dummyVar=2026_12_10_12_0_0", &[("bundleVersion".into(), "2.64".into())], THU).unwrap();
        assert!(r.starts_with("{\"isTesting\":\"false\",\"updateTimeStamp\":\"2012\\/06\\/19 08:26\""), "{r}");
        assert!(r.ends_with("\"minWeaponOnSaleCount\":\"3\"}"));
        let r = handle_at("http://www.gamehivegames.com/KTB/Android/UpdateLastRatedVersion.php", &[], THU).unwrap();
        assert_eq!(r, "{\"result\":\"ok\"}");
        assert!(handle_at("http://www.gamehivegames.com/KTB/Android/nope.php", &[], THU).is_err());
        assert_eq!(json(&[("a".into(), "\u{e9}\"".into())]), "{\"a\":\"\\u00e9\\\"\"}");
    }

    #[test]
    fn crown_once_per_week_and_ghid_echo() {
        let tmp = std::env::temp_dir().join("btb_gh_server_test_prefs.txt");
        PlayerPrefs::set_file_for_tests(Some(tmp.to_str().unwrap()));
        PlayerPrefs::delete_key(PREF_CROWN_WEEK);
        let f = |id: &str| vec![("GHID".to_string(), id.to_string()), ("IMEI_ID".to_string(), "x".to_string())];
        let r = handle_at("http://www.gamehivegames.com/KTB/Android/PlayerLogin.php", &f("abc"), THU).unwrap();
        assert_eq!(r, "{\"DiamondRewardAmount\":\"1\",\"CoinRewardAmount\":\"500\",\"GHID\":\"abc\",\"IsTestUser\":\"false\"}");
        // Same week: no crown; CheckForCrownBoss agrees.
        let r = handle_at("http://www.gamehivegames.com/KTB/Android/PlayerLogin.php", &f("abc"), THU + 3600).unwrap();
        assert!(r.starts_with("{\"DiamondRewardAmount\":\"0\",\"CoinRewardAmount\":\"0\""));
        let r = handle_at("http://www.gamehivegames.com/KTB/Android/CheckForCrownBoss.php", &f("abc"), THU).unwrap();
        assert_eq!(r, "{\"DiamondRewardAmount\":\"0\",\"CoinRewardAmount\":\"0\"}");
        // Next Monday: a new crown.
        let mon = THU + 4 * 86400;
        let r = handle_at("http://www.gamehivegames.com/KTB/Android/CheckForCrownBoss.php", &f("abc"), mon).unwrap();
        assert!(r.contains("\"DiamondRewardAmount\":\"1\""));
        // New player: an id is made.
        let r = player_login("", "dev", THU);
        assert_eq!(get(&r, "GHID").len(), 32);
    }

    #[test]
    fn www_resolves_through_registry() {
        register();
        let ok = www::resolve("http://www.gamehivegames.com/KTB/Android/LogCustomerService.php", &[]);
        assert_eq!(ok.unwrap(), "{\"result\":\"ok\"}");
        let err = www::resolve("https://hs.aarki.net/user/balance/check.json", &[]);
        assert_eq!(err.unwrap_err(), www::NO_HOST_ERROR);
    }
}
