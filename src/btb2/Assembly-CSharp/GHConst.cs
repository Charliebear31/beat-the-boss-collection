using System;
using UnityEngine;

public static class GHConst
{
	public const string SAVE_FILE_NAME = "KICK_THE_BOSS_2_SAVE_";

	public const string SAVE_FILE_NAME_EXTENSION = ".sav";

	public const int SAVE_FILE_COUNT = 3;

	public const float CAMERA_SIZE_HUD_NORMAL = 1f;

	public const float CAMERA_SIZE_MAIN_NORMAL = 1f;

	public const float CAMERA_SIZE_HUD_IPAD = 1.333f;

	public const float CAMERA_SIZE_MAIN_IPAD = 1.333f;

	public const float COMMON_DROP_CHANCE = 100f;

	public const int WEAPON_PARTS_PER_WEAPON = 3;

	public const int HEARTS_PER_PACK = 15;

	public const int HEART_PACK_COST = 25;

	public const float CLICK_DURATION = 0.2f;

	public const float RARE_DROP_CHANCE = 40f;

	public const float TIMER_CHECK_DUR = 1f;

	public const int DEFAULT_COINS_ON_GROUND = 15;

	public const int DEFAULT_DIAMONDS_ON_GROUND = 8;

	public const int MAX_STAGE_SAVE_VAR_COUNT = 30;

	public const float VELOCITY_TO_HIT_WALL = 70f;

	public const int MAX_RATE_GAME_COUNT = 3;

	public const float DRAMATIC_KILL_DURATION = 5f;

	public const float BOSS_SOUND_VOLUME = 0.25f;

	public const float LOW_HEAL_RATE = 1f;

	public const float LOW_HEAL_RATE_DMG_MULTIPLIER = 0.8f;

	public const int MAX_LEVEL_CAP = 60;

	public const string WOUND_PREFIX = "Wound";

	public const string WEAPON_PART_ICON_PREFIX = "iconWeaponPart";

	public const string WEAPON_ICON_PREFIX = "iconWeapon";

	public const string RES_MAP = "Map/";

	public const string RES_HUD = "HUD/";

	public const string RES_MISC = "MISC/";

	public const string RES_STAGES = "Stages/";

	public const string RES_STAGES_IPAD = "StagesIPAD/";

	public const string RES_WEAPONS = "Weapons/";

	public const string RES_BOSS = "Boss/";

	public const string RES_AUDIO = "Audio/";

	public const string RES_WOUNDS = "Wounds/";

	public const string RES_FONT_FULL = "Font/Full/";

	public const string RES_FONT_PARTIAL = "Font/Partial/";

	public const string WEAPON_INFO_FILE = "Documents/WeaponInfo";

	public const string WEAPON_PART_INFO_FILE = "Documents/WeaponPartInfo";

	public const string STORE_INFO_FILE = "Documents/StoreInfo";

	public const string OBJECTIVES_INFO_FILE = "Documents/objectives";

	public const string HINT_FILE = "Documents/hints";

	public const string MISC_FILE = "Documents/misc";

	public const string LOCALIZATION_FILE = "Documents/Localization";

	public const string POWER_UP_INFO_FILE = "Documents/PowerUpInfo";

	public const string STAGE_INFO_FILE = "Documents/StageInfo";

	public const string BOSS_INFO_FILE = "Documents/BossInfo";

	public const string BOSS_TEXT_FILE = "Documents/BossText";

	public const string OBJECTIVE_INFO_FILE = "Documents/ObjectiveInfo";

	public const string NARRATOR_MESSAGE_INFO_FILE = "Documents/NarratorMessagesInfo";

	public const string RANK_INFO_FILE = "Documents/RankInfo";

	public const string GH_PAGE_GET_SERVER_UTC_TIME = "GetServerUTCTime";

	public const string GH_PAGE_GET_FLURRY_REWARD = "FlurryGetRewards";

	public const string GH_PAGE_SERVER_VARS = "ServerVars/KTB2_Vars";

	public const string MSG_ADD_COIN = "MSG_ADD_COIN";

	public const string MSG_UPDATE_ACTIVE_CAMERA = "MSG_UPDATE_ACTIVE_CAMERA";

	public const string MSG_LOAD_MAP = "MSG_LOAD_MAP";

	public const float BACK_WALL_Z = 1f;

	public const float DARK_BACKGROUND_Z = -0.3f;

	public const float STAGE_BACK_WEAPONS = -0.46f;

	public const float WEAPON_Z = -0.48f;

	public const float BOSS_LIMBS_Z = -0.49f;

	public const float BOSS_LIMBS_WOUND_Z = -0.492f;

	public const float BOSS_Z = -0.5f;

	public const float BOSS_BETWEEN_LIMB_HEAD_Z = -0.5f;

	public const float BOSS_HEAD_Z = -0.51f;

	public const float BOSS_HAIR_Z = -0.5105f;

	public const float BOSS_WOUND_Z = -0.506f;

	public const float BOSS_HAIR_WOUND_Z = -0.5107f;

	public const float BOSS_HEAD_WOUND_Z = -0.512f;

	public const float BOSS_HEAD_CROWN_Z = -0.52f;

	public const float BOSS_HEAD_EXPRESSION = -0.53f;

	public const float WEAPON_FRONT_Z = -0.54f;

	public const float WEAPON_FRONT_PS_Z = -0.7f;

	public const float STAGE_FRONT_WEAPONS = -0.8f;

	public const float BRIGHT_FOREGROUND_Z = -3f;

	public const float PLAYSCENE_DOT_Z = -3.2f;

	public const float CAMERA_Z = -12.32508f;

	public const float WOUND_Z = -0.006f;

	public const float HEAD_BULLET_HOLE_Z = -0.03f;

	public const float BUBBLE_Z = -2f;

	public const float WEAPON_FRONT_OFFSET_Z = -0.03f;

	public const float WEAPON_BACK_OFFSET_Z = 0.03f;

	public const float MAP_Z = -3f;

	public const float WORKSHOP_Z = -4f;

	public const float CHEST_GAME_Z = -6f;

	public const float NARRATOR_Z = -7f;

	public const float PANEL_BASE_Z = -9f;

	public const float BLACK_BOX_Z = -15f;

	public const float PANEL_DELTA_Z = 0.001f;

	public const int LAYER_HUD = 8;

	public const int LAYER_MAP = 9;

	public const int LAYER_NON_TOUCHABLE = 10;

	public const int LAYER_BODY_PART = 11;

	public const int LAYER_WALL = 12;

	public const int LAYER_DRAGGING_COLLIDERS = 13;

	public const int LAYER_NO_WALL_COLLIDING = 14;

	public const int LAYER_NO_BOSS_COLLIDING = 15;

	public const int LAYER_WALL_FOR_EFFECTS = 16;

	public const int LAYER_HAND_LAYER = 17;

	public const int LAYER_ONLY_BOSS_COLLIDING = 18;

	public const int LAYER_NO_COLLIDE_SELF = 19;

	public const int LAYER_ONLY_COLLIDE_BOSS_WALL = 20;

	public const int LAYER_ONLY_COLLIDE_WALL = 21;

	public const int LAYER_FPS_GUN = 30;

	public const int WEAPON_MAX_LEVEL = 2;

	public const float INITIAL_COIN_RATE = 1.5f;

	public static int POWER_UP_ID_COUNT = Enum.GetNames(typeof(PowerUpID)).Length;

	public static int WEAPON_ID_COUNT = Enum.GetNames(typeof(WeaponID)).Length;

	public static int WEAPON_PART_ID_COUNT = Enum.GetNames(typeof(WeaponPartID)).Length;

	public static int WEAPON_CATEGORY_COUNT = Enum.GetNames(typeof(WeaponCategory)).Length;

	public static int STORE_CATEGORY_COUNT = Enum.GetNames(typeof(StoreCategory)).Length;

	public static int BANK_ITEM_ID_COUNT = Enum.GetNames(typeof(BankItemID)).Length;

	public static int STAGE_ID_COUNT = Enum.GetNames(typeof(StageID)).Length;

	public static int STAGE_STATE_COUNT = Enum.GetNames(typeof(StageState)).Length;

	public static int OBJECTIVE_ID_COUNT = Enum.GetNames(typeof(ObjectiveID)).Length;

	public static int OBJECTIVE_SET_ID_COUNT = Enum.GetNames(typeof(ObjectiveSetID)).Length;

	public static int LANGUAGE_COUNT = Enum.GetNames(typeof(Language)).Length;

	public static int BOSS_ID_COUNT = Enum.GetNames(typeof(BossID)).Length;

	public static int WOUND_ID_COUNT = Enum.GetNames(typeof(WoundID)).Length;

	public static int BODY_PART_TYPE_COUNT = Enum.GetNames(typeof(BodyPartType)).Length;

	public static int IAP_ITEM_COUNT = Enum.GetNames(typeof(IAPItem)).Length;

	public static int NARRATOR_EVENT_COUNT = Enum.GetNames(typeof(NarratorEvent)).Length;

	public static int NARRATOR_MESSAGE_ID_COUNT = Enum.GetNames(typeof(NarratorMessageID)).Length;

	public static int FREE_COINT_TASK_TYPE_COUNT = Enum.GetNames(typeof(FreeCoinsTaskType)).Length;

	public static int BOSS_EXPRESSION_COUNT = Enum.GetNames(typeof(BossExpression)).Length;

	public static Vector3 POS_OFF_SCREEN = new Vector3(1000f, 1000f, 0f);

	public static Vector3 OUT_OF_SCREEN_POS = new Vector3(999999f, 999999f, 999999f);

	public static string TAG_BODY_PART = "BodyPart";

	public static string TAG_WALL = "Wall";

	public static string TAG_REMAINS = "Remains";

	public static int LEVEL_TO_UNLOCK_MAP = 4;

	public static int LEVEL_TO_UNLOCK_WORKSHOP = 5;

	public static int LEVEL_TO_UNLOCK_OBJECTIVES = 6;

	public static int LEVEL_TO_UNLOCK_CHEST_GAME = 7;

	public static int LEVEL_TO_SHOW_FIRST_TIME_PURCHASE = 8;

	public static int LEVEL_TO_BE_SHOWN_RATE_PANEL = 8;

	public static int LEVEL_TO_BE_SHOWN_ADS = 9;

	public static int LEVEL_TO_BE_SHOWN_RANDOM_WEAPON_BUTTON = 30;

	public static int LEVEL_TO_BE_SHOWN_MULTIPLIER = 11;

	public static Color COLOR_REGULAR = new Color(1f, 1f, 1f, 1f);

	public static Color COLOR_DISABLED = new Color(1f, 1f, 1f, 0.5f);

	public static Color COLOR_HIDDEN = new Color(1f, 1f, 1f, 0f);

	public static Color COLOR_BLACK = new Color(0f, 0f, 0f, 1f);

	public static Color COLOR_COIN = new Color(0.93f, 0.67f, 0.13f, 1f);

	public static Color COLOR_DIAMOND = new Color(0.33f, 0.65f, 0.77f, 1f);

	public static Color COLOR_HEART = new Color(0.66f, 0f, 0.17f, 1f);

	public static Color COLOR_XP = new Color(0.27f, 0.64f, 0.33f, 1f);

	public static string EZ_TEXT_COLOR_RED = "[#fa0d0d]";

	public static string EZ_TEXT_COLOR_DIAMOND_BLUE = "[#42a8d6]";

	public static string EZ_TEXT_PIRATE_TEXT = "[#6d6d6d]";

	public static string EZ_TEXT_BOSS_TEXT = "[#000000]";

	public static string EZ_TEXT_PANEL_DESCRIPTION = "[#ce905d]";

	public static string KiipLbBossTerminator = "KiipLbBossTerminator";

	public static string CHARTBOOST_BOSS_DEATH = "CHARTBOOST_BOSS_DEATH";

	public static string CHARTBOOST_FREE_COIN = "CHARTBOOST_FREE_COIN";

	public static string CHARTBOOST_FREE_DIAMOND = "CHARTBOOST_FREE_DIAMOND";

	public static string CHARTBOOST_MORE_GAMES = "CHARTBOOST_MORE_GAMES";

	public static string CHARTBOOST_ANNOUNCEMENT = "CHARTBOOST_ANNOUNCEMENT";

	public static string CHARTBOOST_UPDATE_ANNOUNCEMENT = "CHARTBOOST_UPDATE_ANNOUNCEMENT";

	public static string CHARTBOOST_ANNOUNCEMENT_ADS = "CHARTBOOST_ANNOUNCEMENT_ADS";

	public static string CHARTBOOST_UNKNOWN = "CHARTBOOST_UNKNOWN";

	public static string COLOR_HEX_BLUE = "[#4D9A87]";

	public static string COLOR_HEX_BROWN = "[#5d3923]";

	public static string COLOR_HEX_RED = "[#ff3923]";

	public static string Bundle_URL_Home = "https://s3.amazonaws.com/KTB2_AssetStream/";

	public static string Bundle_URL_HauntedHouse = "StageHauntedHouseListing_iPhone.unity3d";

	public static string Bundle_Prefab_HauntedHouse = "StageHauntedHouse";

	public static string Bundle_URL_Garage = "StageGarageListing_iPhone.unity3d";

	public static string Bundle_Prefab_Garage = "StageGarage";

	public static string Bundle_URL_Arcade = "StageArcadeListing_iPhone.unity3d";

	public static string Bundle_Prefab_Arcade = "StageArcade";

	public static string Bundle_URL_Spaceship = "StageSpaceshipListing_iPhone.unity3d";

	public static string Bundle_Prefab_Spaceship = "StageSpaceship";

	public static string Bundle_URL_Hallway = "StageHallwayListing_iPhone.unity3d";

	public static string Bundle_Prefab_Hallway = "StageHallway";

	public static string BundleVersionURL = "http://ec2-23-22-196-5.compute-1.amazonaws.com/KTB2_AssetStreamPHP/StageVersions.php";

	public static int Bundle_Version_HauntedHouse = 17;

	public static int Bundle_Version_Garage = 17;

	public static int Bundle_Version_Arcade = 17;

	public static int Bundle_Version_Spaceship = 17;

	public static int Bundle_Version_Hallway = 17;

	public static string FACEBOOK_PAGE_ADDRESS = "http://www.facebook.com/324768127571388";
}
