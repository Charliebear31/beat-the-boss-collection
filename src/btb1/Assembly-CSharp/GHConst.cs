using System;
using UnityEngine;

public static class GHConst
{
	public const int SAVE_FILE_COUNT = 3;

	public const string SAVE_FILE_NAME_OLD = "KICK_THE_BOSS_SAVE.bin";

	public const string SAVE_FILE_NAME = "KICK_THE_BOSS_SAVE_";

	public const string SAVE_FILE_NAME_EXTENSION = ".bin";

	public const string PROJECTILE_TRIGGER = "ProjectileTrigger";

	public const int MAX_SHOW_FREE_COINS_TASK_COUNT = 7;

	public const int NUM_WEAPONS_UPGRADED_HINT = 2;

	public const float AUTO_SAVE_TIME = 180f;

	public const int MAX_WEAPONS_DEFAULT_MULTIPLIER = 8;

	public const float IDLE_WEAPON_LESS_COINS_MULT = 0.4f;

	public const float KILL_COINS = 5f;

	public const float KILL_COINS_DRAMATIC = 35f;

	public const double COIN_TASK_MIN_TIME = 5.0;

	public const int FIRST_IAP_BONUS = 50;

	public const float CAMERA_IPHONE_ZOOM_OUT = 2.680391f;

	public const float CAMERA_IPHONE_ZOOM_IN = 1.8f;

	public const float CAMERA_IPAD_ZOOM_OUT = 3.01f;

	public const float CAMERA_IPAD_ZOOM_IN = 2.4f;

	public const float POST_IT_BACK_Z = -0.01f;

	public const float DARK_BACKGROUND_Z = -0.3f;

	public const float BRIGHT_FOREGROUND_Z = -3f;

	public const float WEAPON_Z = -0.48f;

	public const float BOSS_LIMBS_Z = -0.49f;

	public const float BOSS_LIMBS_WOUND_Z = -0.492f;

	public const float BOSS_Z = -0.5f;

	public const float BOSS_WOUND_Z = -0.502f;

	public const float BOSS_HEAD_Z = -0.51f;

	public const float BOSS_HEAD_CROWN_Z = -0.52f;

	public const float BOSS_HAIR_WOUND_Z = -0.5107f;

	public const float BOSS_HAIR_Z = -0.512f;

	public const float BOSS_HEAD_WOUND_Z = -0.5125f;

	public const float BOSS_HEAD_EXPRESSION = -0.53f;

	public const float WEAPON_FRONT_Z = -0.54f;

	public const float BOSS_BETWEEN_LIMB_HEAD_Z = -0.5f;

	public const float WEAPON_FRONT_PS_Z = -0.7f;

	public const float WOUND_Z = -0.002f;

	public const float BUBBLE_Z = -2f;

	public const float CAMERA_Z = -12.32508f;

	public const float DMG_HIT_WALL = 170f;

	public const int NUM_DIE_COUNT_PER_SEQUENCE = 3;

	public const float DMG_COOL_DOWN_HIT_WALL = 0.5f;

	public const string MSG_ATTACK_BOSS = "MSG_ATTACK_BOSS";

	public const string MSG_BOSS_TEXT = "MSG_BOSS_TEXT";

	public const string MSG_ADD_CASH = "MSG_ADD_CASH";

	public const string MSG_ADD_DIAMOND = "MSG_ADD_DIAMOND";

	public const string MSG_ADD_HEART = "MSG_ADD_HEART";

	public const string MSG_INSERT_STORE_ITEM = "MSG_INSERT_STORE_ITEM";

	public const string MSG_REFRESH_STORE = "MSG_REFRESH_STORE";

	public const string MSG_HUD_TOUCH = "MSG_HUD_TOUCH";

	public const string MSG_BRING_IN_REVIVE_BUTTON = "MSG_BRING_IN_REVIVE_BUTTON";

	public const string MSG_UNLOCK_OBJ = "MSG_UNLOCK_OBJ";

	public const string MSG_SPAWN_BOSS = "MSG_SPAWN_BOSS";

	public const string MSG_SELECT_WEAPON = "MSG_SELECT_WEAPON";

	public const string MSG_CREATE_WEAPON = "MSG_CREATE_WEAPON";

	public const string MSG_ADD_WEAPON_ARRAY = "MSG_ADD_WEAPON_ARRAY";

	public const string MSG_SHOW_HINT = "MSG_SHOW_HINT";

	public const string MSG_CREATE_COINS = "MSG_CREATE_COINS";

	public const string MSG_CREATE_DIAMONDS = "MSG_CREATE_DIAMONDS";

	public const string MSG_ZOOM_ON_BOSS = "MSG_ZOOM_ON_BOSS";

	public const string MSG_ADD_DIM_SCREEN = "MSG_ADD_DIM_SCREEN";

	public const string MSG_MAKE_BOSS_DIZZY = "MSG_MAKE_BOSS_DIZZY";

	public const string MSG_CHANGE_BOSS_HAIR = "MSG_CHANGE_BOSS_HAIR";

	public const string MSG_CHANGE_OFFICE = "MSG_CHANGE_OFFICE";

	public const string MSG_UNLOCK_WEAPON = "MSG_UNLOCK_WEAPON";

	public const string MSG_SHOW_WEAPON_PACK = "MSG_SHOW_WEAPON_PACK";

	public const string MSG_SNIPER_ZOOM = "MSG_SNIPER_ZOOM";

	public const int FAV_BAR_MAX_WEAPONS = 5;

	public const float FAV_BAR_HOLD_TIME = 1f;

	public const int WEAPON_COMING_SOON = -1;

	public const int WEAPON_CASH_ONLY = -2;

	public const string WEAPON_INFO_FILE = "Documents/WeaponInfo";

	public const string BOSS_TEXT_FILE = "Documents/BossText";

	public const string STORE_INFO_FILE = "Documents/StoreInfo";

	public const string OBJECTIVES_INFO_FILE = "Documents/objectives";

	public const string HINT_FILE = "Documents/hints";

	public const string MISC_FILE = "Documents/misc";

	public const string LOCALIZATION_FILE = "Documents/Localization";

	public const int MAX_OBJECTIVES_PER_SET = 3;

	public const string CHECKBOX_CHECKED = "Checked";

	public const string CHECKBOX_UNCHECKED = "Blank";

	public const int LAYER_DEFAULT = 0;

	public const int LAYER_HUD = 8;

	public const int LAYER_HAND = 9;

	public const int LAYER_BODY = 10;

	public const int LAYER_WATER = 4;

	public const int HIDDEN_LAYER = 0;

	public const int LAYER_NO_WALL_COLLIDING = 11;

	public const int LAYER_BULLET_SHELL = 18;

	public const int NonDraggingLayer = 19;

	public const int LAYER_COLLIDE_BOSS = 21;

	public const string TAG_WEAPON_HEART_ICON = "WeaponHeartIcon";

	public const string TAG_WEAPON_UPGRADE_ICON = "WeaponUpgradeIcon";

	public const string TAG_COIN = "Coin";

	public const string TAG_BODY_PART = "BodyPart";

	public const string RES_PREFABS = "Prefabs/";

	public const string RES_BOSS_PREFABS = "Prefabs/Boss/";

	public const string RES_PARTICLE_SYSTEM = "Prefabs/Particle System Prefabs/";

	public const string RES_WEAPONS = "Prefabs/Weapon Prefabs/";

	public const string RES_WOUNDS = "Prefabs/Random Wounds/";

	public const string WOUND_PREFIX = "Wound";

	public const string RES_MISC = "Prefabs/MISC/";

	public const string RES_HUD = "Prefabs/HUD/";

	public const string RES_ALERT = "Prefabs/MISC/AlertPanel/";

	public const string RES_BOX_PREFABS = "Prefabs/Box/";

	public const string RES_OFFICE_PREFABS = "Prefabs/Office/";

	public const string RES_OFFICE_PREFABS_IPAD = "Prefabs/Office_IPAD/";

	public const string RES_OFFICE_COLLECTION_IPAD = "OfficeSpriteCollections/Office_IPAD/";

	public const string RES_OFFICE_COLLECTION_IPHONE = "OfficeSpriteCollections/Office_IPHONE/";

	public const string BOSS_HEAD = "headContainer/head";

	public const string BOSS_BODY = "bodyContainer/body";

	public const string BOSS_LEFT_HAND = "leftHandContainer/leftHand";

	public const string BOSS_RIGHT_HAND = "rightHandContainer/rightHand";

	public const string BOSS_LEFT_FOOT = "leftFootContainer/leftFoot";

	public const string BOSS_RIGHT_FOOT = "rightFootContainer/rightFoot";

	public const string BOSS_JOE_PREFAB = "Joe_McLovin";

	public const string BOSS_DAVID_PREFAB = "David_Yamamoto";

	public const string BOSS_DMITRY_PREFAB = "Dmitry";

	public const string BOSS_ROSENBERG_PREFAB = "Rosenberg";

	public const string BOSS_AMBER_PREFAB = "Amber";

	public const string BOSS_JIN_PREFAB = "Jin";

	public const string BOSS_HEATHER_PREFAB = "Heather";

	public const string BOSS_VAMPIRE_JOE_PREFAB = "VampireJoe";

	public const string BOSS_OFFICE_JERK_PREFAB = "OfficeJerk";

	public const string BOSS_SANTA_JOE_PREFAB = "SantaJoe";

	public const string MISC_KEY_COIN = "coin";

	public const string FLURRY_HOOK_FREE_COINS_BUTTON = "FLURRY_HOOK_FREE_COINS_BUTTON";

	public const string FLURRY_HOOK_FREE_COINS_BUTTON_CATALOGUE = "FLURRY_HOOK_FREE_COINS_BUTTON_CATALOGUE";

	public const string FLURRY_HOOK_FREE_COINS_BUTTON_VIDEO = "FLURRY_HOOK_FREE_COINS_BUTTON_VIDEO";

	public const string FLURRY_EVENT_FIRST_FREE_COIN_CLICK = "FLURRY_EVENT_FIRST_FREE_COIN_CLICK";

	public const string FLURRY_EVENT_FREE_COINS_CLICKED = "FLURRY_EVENT_FREE_COINS_CLICKED";

	public const string FLURRY_EVENT_FIRST_FREE_DIAMOND_CLICK = "FLURRY_EVENT_FIRST_FREE_DIAMOND_CLICK";

	public const string FLURRY_EVENT_FREE_DIAMOND_CLICKED = "FLURRY_EVENT_FREE_DIAMOND_CLICKED";

	public const string FLURRY_EVENT_FAST_COIN_ENDED = "FLURRY_EVENT_FAST_COIN_ENDED";

	public const string FLURRY_EVENT_GENERAL_SAVE = "FLURRY_EVENT_GENERAL_SAVE";

	public const string FLURRY_EVENT_BOSS_DIE = "FLURRY_EVENT_BOSS_DIE";

	public const string FLURRY_EVENT_BOSS_DIE_1 = "FLURRY_EVENT_BOSS_DIE_1";

	public const string FLURRY_EVENT_BOSS_DIE_10 = "FLURRY_EVENT_BOSS_DIE_10";

	public const string FLURRY_EVENT_BOSS_DIE_50 = "FLURRY_EVENT_BOSS_DIE_50";

	public const string FLURRY_EVENT_BOSS_DIE_100 = "FLURRY_EVENT_BOSS_DIE_100";

	public const string FLURRY_EVENT_BOSS_DIE_250 = "FLURRY_EVENT_BOSS_DIE_250";

	public const string FLURRY_EVENT_BOSS_DIE_500 = "FLURRY_EVENT_BOSS_DIE_500";

	public const string FLURRY_EVENT_BOSS_DIE_1000 = "FLURRY_EVENT_BOSS_DIE_1000";

	public const string FLURRY_EVENT_FIRST_IAP_PURCHASE = "FLURRY_EVENT_FIRST_IAP_PURCHASE";

	public const string FLURRY_EVENT_IAP_PURCHASE = "FLURRY_EVENT_IAP_PURCHASE";

	public const string FLURRY_EVENT_FIRST_WEAPON_PURCHASE = "FLURRY_EVENT_FIRST_WEAPON_PURCHASE";

	public const string FLURRY_EVENT_WEAPON_PURCHASE = "FLURRY_EVENT_WEAPON_PURCHASE";

	public const string FLURRY_EVENT_FIRST_ROOM_PURCHASE = "FLURRY_EVENT_FIRST_ROOM_PURCHASE";

	public const string FLURRY_EVENT_ROOM_PURCHASE = "FLURRY_EVENT_ROOM_PURCHASE";

	public const string FLURRY_EVENT_FIRST_BOSS_PURCHASE = "FLURRY_EVENT_FIRST_BOSS_PURCHASE";

	public const string FLURRY_EVENT_BOSS_PURCHASE = "FLURRY_EVENT_BOSS_PURCHASE";

	public const string FLURRY_EVENT_WEAPON_SELECTED = "FLURRY_EVENT_WEAPON_SELECTED_";

	public const string FLURRY_EVENT_WEAPON_PURCHASED = "FLURRY_EVENT_WEAPON_PURCHASED_";

	public const string FLURRY_EVENT_OFFICE_SELECTED = "FLURRY_EVENT_OFFICE_SELECTED_";

	public const string FLURRY_EVENT_OFFICE_PURCHASED = "FLURRY_EVENT_OFFICE_PURCHASED_";

	public const string FLURRY_EVENT_BOSS_SELECTED = "FLURRY_EVENT_BOSS_SELECTED_";

	public const string FLURRY_EVENT_BOSS_PURCHASED = "FLURRY_EVENT_BOSS_PURCHASED_";

	public const string FLURRY_KEY_COIN_COUNT = "FLURRY_KEY_COIN_COUNT";

	public const string FLURRY_KEY_TOTAL_DIE_COUNT = "FLURRY_KEY_TOTAL_DIE_COUNT";

	public const string FLURRY_KEY_WEAPON_BOUGHT = "FLURRY_KEY_WEAPON_BOUGHT";

	public const string FLURRY_KEY_TIME_ELAPSED = "FLURRY_KEY_TIME_ELAPSED";

	public const string FLURRY_KEY_DAYS_COUNT = "FLURRY_KEY_DAYS_COUNT";

	public const string FLURRY_KEY_CURRENT_WEAPON = "FLURRY_KEY_CURRENT_WEAPON";

	public const string FLURRY_KEY_CURRENT_BOSS = "FLURRY_KEY_CURRENT_BOSS";

	public const string FLURRY_KEY_REVIVES_USED = "FLURRY_KEY_REVIVES_USED";

	public const string FLURRY_KEY_REVIVES_CURRENT_COUNT = "FLURRY_KEY_REVIVES_CURRENT_COUNT";

	public const string FLURRY_KEY_TOTAL_COINS_EARNT = "FLURRY_KEY_TOTAL_COINS_EARNT";

	public const string FLURRY_KEY_COINS_EARNT_IAP = "FLURRY_KEY_COINS_EARNT_IAP";

	public const string FLURRY_KEY_COINS_EARNT_ADS = "FLURRY_KEY_COINS_EARNT_ADS";

	public const string FLURRY_KEY_COINS_EARNT_OFFERWALL = "FLURRY_KEY_COINS_EARNT_OFFERWALL";

	public const string FLURRY_KEY_COINS_EARNT_DAILY_REWARD = "FLURRY_KEY_COINS_EARNT_DAILY_REWARD";

	public const string FLURRY_KEY_COINS_EARNT_TASK = "FLURRY_KEY_COINS_EARNT_TASK";

	public const string FLURRY_KEY_FREE_COIN_PRESS_COUNT = "FLURRY_KEY_FREE_COIN_PRESS_COUNT";

	public const string FLURRY_KEY_TOTAL_BOSSES_OWNED = "FLURRY_KEY_TOTAL_BOSSES_OWNED";

	public const string FLURRY_KEY_TOTAL_ROOMS_OWNED = "FLURRY_KEY_TOTAL_ROOMS_OWNED";

	public const int SUBTYPE_WATERMELON_LEFT_HALF = 1;

	public const int SUBTYPE_WATERMELON_RIGHT_HALF = 2;

	public const int SUBTYPE_PUMPKIN_TOP_HALF = 1;

	public const int SUBTYPE_PUMPKIN_BOTTOM_HALF = 2;

	public const string KIIP_LB_BOSS_TERMINATOR = "KIIP_LB_BOSS_TERMINATOR";

	public const string KIIP_AC_FURY_OF_ZEUS = "KIIP_AC_FURY_OF_ZEUS";

	public const string KIIP_AC_AK_47 = "KIIP_AC_AK_47";

	public const string KIIP_AC_PLATES = "KIIP_AC_PLATES";

	public const string KIIP_AC_NEEDLE = "KIIP_AC_NEEDLE";

	public const string KIIP_AC_SLAPPING_HAND = "KIIP_AC_SLAPPING_HAND";

	public const string KIIP_AC_BUTCHER_KNIFE = "KIIP_AC_BUTCHER_KNIFE";

	public const string KIIP_AC_CLAWS = "KIIP_AC_CLAWS";

	public const string KIIP_AC_FLAME_THROWER = "KIIP_AC_FLAME_THROWER";

	public const string KIIP_AC_RPG = "KIIP_AC_RPG";

	public const string KIIP_AC_FART = "KIIP_AC_FART";

	public const string KIIP_AC_CROWS = "KIIP_AC_CROWS";

	public const string KIIP_AC_MAGNUM = "KIIP_AC_MAGNUM";

	public const string KIIP_AC_MOLOTOV = "KIIP_AC_MOLOTOV";

	public const string KIIP_AC_WATER_BALLOONS = "KIIP_AC_WATER_BALLOONS";

	public const string KIIP_AC_MACHETE = "KIIP_AC_MACHETE";

	public const string KIIP_AC_COINS = "KIIP_AC_COINS";

	public const string KIIP_AC_NINJA_STARS = "KIIP_AC_NINJA_STARS";

	public const string KIIP_AC_BALLS = "KIIP_AC_BALLS";

	public const string KIIP_ENERGY_SWORD = "KIIP_ENERGY_SWORD";

	public const string KIIP_PITCH_FORK = "KIIP_PITCH_FORK";

	public const string KIIP_MINI_BOMBS = "KIIP_MINI_BOMBS";

	public const string KIIP_NAIL_GUN = "KIIP_NAIL_GUN";

	public const string KIIP_SHOCKWAVE = "KIIP_SHOCKWAVE";

	public const string KIIP_CAR = "KIIP_CAR";

	public const string KIIP_PAINTBALL = "KIIP_PAINTBALL";

	public const string KIIP_BEAM_GUN = "KIIP_BEAM_GUN";

	public const string KIIP_AC_CHAINSAW = "KIIP_AC_CHAINSAW";

	public const string KIIP_AC_SHOTGUN = "KIIP_AC_SHOTGUN";

	public const string KIIP_AC_PLANT = "KIIP_AC_PLANT";

	public const string KIIP_AC_WIFE = "KIIP_AC_WIFE";

	public const string KIIP_AC_MINIGUN = "KIIP_AC_MINIGUN";

	public const string KIIP_AC_TANK = "KIIP_AC_TANK";

	public const string KIIP_AC_PINEAPPLE = "KIIP_AC_PINEAPPLE";

	public const string KIIP_AC_PLUNGER = "KIIP_AC_PLUNGER";

	public const string CHART_BOOST_DEATH = "CHART_BOOST_DEATH";

	public const string CHART_BOOST_DEATH_15 = "CHART_BOOST_DEATH_15";

	public const string CHART_BOOST_DEATH_15Forced = "CHART_BOOST_DEATH_15Forced";

	public const string CHART_BOOST_FREE_COIN = "CHART_BOOST_FREE_COIN";

	public const string CHART_BOOST_FREE_COIN_ANDROID = "CHART_BOOST_FREE_COIN_ANDROID";

	public const string CHART_BOOST_TEST_ANDROID = "CHART_BOOST_TEST_ANDROID";

	public static string APP_VERSION = "2.64";

	public static string BUNDLE_FREE = "com.gamehivecorp.kickthebossfree";

	public static string BUNDLE_HD = "com.gamehivecorp.kicktheboss.hd";

	public static string BUNDLE_ANDROID = "com.gamehivecorp.kicktheboss.android";

	public static string FACEBOOK_ADDRESS = "http://www.facebook.com/324768127571388";

	public static string BUNDLE_UNITY = "unity_test";

	public static int LANGUAGE_COUNT = Enum.GetNames(typeof(Language)).Length;

	public static int WEAPON_COUNT = Enum.GetNames(typeof(WeaponType)).Length - 1;

	public static int WEAPON_CATEGORY_COUNT = Enum.GetNames(typeof(WeaponCategory)).Length;

	public static int STORE_ITEM_COUNT = Enum.GetNames(typeof(StoreItem)).Length;

	public static int STORE_CATEGORY_COUNT = Enum.GetNames(typeof(StoreCategory)).Length;

	public static int DAMAGE_TYPE_COUNT = Enum.GetNames(typeof(WoundType)).Length;

	public static int FREE_COIN_TASK_COUNT = Enum.GetNames(typeof(FreeCoinsTaskType)).Length;

	public static int TUTORIAL_TYPE_COUNT = Enum.GetNames(typeof(TutorialType)).Length;

	public static int IAP_ITEM_COUNT = Enum.GetNames(typeof(IAPItem)).Length;

	public static int MAX_VIEW_ADS_COUNT = 5;

	public static int MAX_DEAD_ADS_ACOUNT = 2;

	public static int VIEW_ADS_COIN_REWARD = 200;

	public static int FREE_COINS_TASK_AMOUNT_BIG = 500;

	public static int DAILY_REWARD_HEART_BASE = 1;

	public static float BUBBLE_FADE_TIME = 8f;

	public static readonly Vector3 OFF_SCREEN_VECTOR3 = new Vector3(-9999f, -9999f, 0f);

	public static Vector3 BOSS_SPAWN_POS = Vector3.zero;
}
