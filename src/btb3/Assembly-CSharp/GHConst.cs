using System;
using UnityEngine;

public static class GHConst
{
	public const float RECORDING_DELAY = 2f;

	public const string SAVE_FILE_NAME = "BEAT_THE_BOSS_3_SAVE_";

	public const string SAVE_FILE_NAME_EXTENSION = ".adat";

	public const int SAVE_FILE_COUNT = 3;

	public const float LOW_HEAL_RATE = 1f;

	public const float LOW_HEAL_RATE_DMG_MULTIPLIER = 0.8f;

	public const int WEAPON_PARTS_PER_WEAPON = 3;

	public const float CLICK_DURATION = 0.2f;

	public const int HEARTS_PER_PACK = 15;

	public const int HEART_PACK_DIAMOND_COST = 35;

	public const float INITIAL_COIN_RATE = 1.5f;

	public const float DIAMOND_RATIO_BOSS_CUSTOMIZATION = 20f;

	public const int MAX_FREE_SCRATCHES = 3;

	public const int SECONDS_TO_BUY_SCRATCH = 15;

	public const float WEAPON_Z = -0.48f;

	public const float WEAPON_FRONT_Z = -0.54f;

	public const float BOSS_Z = -0.5f;

	public const float BOSS_HEAD_WOUND_Z = -0.51026f;

	public const float BACK_WALL_Z = 1f;

	public const float WEAPON_FRONT_PS_Z = -0.7f;

	public const float BUBBLE_Z = -2f;

	public const int WEAPON_MAX_LEVEL = 2;

	public const float MAP_Z = -3f;

	public const float WORKSHOP_Z = -4f;

	public const float CHEST_GAME_Z = -6f;

	public const float HUD_Z = -10f;

	public const float PANEL_BASE_Z = -35f;

	public const float NARRATOR_Z = -40f;

	public const float LOADING_MODEL_Z = -45f;

	public const float BLACK_BOX_Z = -55f;

	public const float PANEL_DELTA_Z = 0.47f;

	public static Vector3 LWF_SPRITE_SCALE = new Vector3(0.0032f, 0.0032f, 1E-05f);

	public static int BODY_PART_TYPE_COUNT = Enum.GetNames(typeof(BodyPartType)).Length;

	public static int WOUND_ID_COUNT = Enum.GetNames(typeof(WoundID)).Length;

	public const float VELOCITY_TO_HIT_WALL = 70f;

	public static int IAP_TYPE_COUNT = Enum.GetNames(typeof(IAPItem)).Length;

	public const int MAX_RATE_GAME_COUNT = 3;

	public const int NUM_SCRATCH_SLOTS = 9;

	public const int NUM_PRIZES = 6;

	public static int LANGUAGE_COUNT = Enum.GetNames(typeof(Language)).Length;

	public const float BOSS_SOUND_VOLUME = 0.25f;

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

	public static string EZ_TEXT_BLACK = "[#000000]";

	public static string EZ_TEXT_WHITE = "[#FFFFFF]";

	public static string EZ_TEXT_PANEL_DESCRIPTION = "[#852a2a]";

	public static string COLOR_BRIGHT_RED = "[#b9150e]";

	public static string COLOR_ALERT_PANEL_TITLE = "[#499AAF]";

	public static string COLOR_ALERT_PANEL_DESCRIPTION = "[#74694F]";

	public static string COLOR_ALERT_PANEL_NAME = "[#86B14F]";

	public static string COLOR_DARK_BLUE = "[#33678a]";

	public static string COLOR_LIGHT_BLUE = "[#57bed9]";

	public static string COLOR_HEX_BLUE = "[#4D9A87]";

	public static string COLOR_HEX_BROWN = "[#5d3923]";

	public static string COLOR_HEX_RED = "[#ff3923]";

	public static Vector3 POS_OFF_SCREEN = new Vector3(1000f, 1000f, 0f);

	public static Vector3 OUT_OF_SCREEN_POS = new Vector3(999999f, 999999f, 999999f);

	public static int LEVEL_TO_UNLOCK_UNIQUE_WEAPONS = 3;

	public static int LEVEL_TO_UNLOCK_OBJECTIVES = 4;

	public static int LEVEL_TO_SHOW_CUSTOMIZATION_TUTORIAL = 6;

	public static int LEVEL_TO_UNLOCK_CROWN_BOSS = 6;

	public static int LEVEL_TO_UNLOCK_SCRATCH_CARD = 7;

	public static int LEVEL_TUTORIAL_DONE = 8;

	public static int LEVEL_TO_BE_SHOWN_RATE_PANEL = 8;

	public static int LEVEL_TO_BE_SHOWN_ADS = 1;

	public static int LEVEL_TO_BE_SHOWN_EVERYPLAY = 999;

	public static int LEVEL_TO_BE_SHOWN_RANDOM_WEAPON_BUTTON = 30;

	public static int LEVEL_TO_BE_SHOWN_MULTIPLIER = 11;

	public static int LEVEL_TO_SHOW_LEVEL_UP_PANEL = 5;

	public const float GRAVITY_NORMAL = 9.8f;

	public const int PLAYER_MAX_LEVEL = 100;

	public static string GDPR_SAVE_KEY = "gdprSaveKey";

	public const string BOSS_CUSTOMIZATION_FILE = "Documents/BossCustomizationInfo";

	public const string BOSS_TEXT_FILE = "Documents/BossText";

	public const string WEAPON_INFO_FILE = "Documents/WeaponInfo";

	public const string SKIN_INFO_FILE = "Documents/SkinInfo";

	public const string WEAPON_CUSTOMIZATION_INFO_FILE = "Documents/WeaponCustomizationInfo";

	public const string WEAPON_PART_INFO_FILE = "Documents/WeaponPartInfo";

	public const string STAGE_INFO_FILE = "Documents/StageInfo";

	public const string RANK_INFO_FILE = "Documents/RankInfo";

	public const string NARRATOR_MESSAGE_INFO_FILE = "Documents/NarratorMessagesInfo";

	public const string LOCALIZATION_FILE = "Documents/Localization";

	public const string OBJECTIVE_INFO_FILE = "Documents/ObjectiveInfo";

	public const string RES_STAGES = "Stages/";

	public const string RES_STAGES_IPAD = "StagesIPAD/";

	public const string RES_WEAPONS = "Weapons/";

	public const string RES_MISC = "Misc/";

	public const string RES_FONT_FULL = "Font/Full/";

	public const string RES_FONT_PARTIAL = "Font/Partial/";

	public static string TAG_BODY_PART = "BodyPart";

	public static string TAG_WALL = "Wall";

	public static string TAG_REMAINS = "Remains";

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

	public static int WEAPON_CATEGORY_COUNT = Enum.GetNames(typeof(WeaponCategory)).Length;

	public static int CUSTOMIZE_BOSS_CATEGORY_COUNT = Enum.GetNames(typeof(BossCustomizationCategory)).Length;

	public static int BOSS_VOICE_COUNT = Enum.GetNames(typeof(BossVoiceID)).Length;

	public static int WEAPON_ID_COUNT = Enum.GetNames(typeof(WeaponID)).Length;

	public static int WEAPON_PART_ID_COUNT = Enum.GetNames(typeof(WeaponPartID)).Length;

	public static int STAGE_ID_COUNT = Enum.GetNames(typeof(StageID)).Length;

	public static int BANK_ITEM_ID_COUNT = Enum.GetNames(typeof(BankItemID)).Length;

	public static int NARRATOR_MESSAGE_ID_COUNT = Enum.GetNames(typeof(NarratorMessageID)).Length;

	public static int OBJECTIVE_ID_COUNT = Enum.GetNames(typeof(ObjectiveID)).Length;

	public static int IAP_ITEM_COUNT = Enum.GetNames(typeof(IAPItem)).Length;

	public const float MAIN_CAMERA_SIZE = 1f;

	public const float HUD_CAMERA_SIZE = 1f;

	public const float MIN_ASPECT_RATIO = 1.5f;

	public const float IPAD_ASPECT_RATIO = 1.3333334f;

	public static int DEFAULT_DIAMONDS_ON_GROUND = 10;

	public static int DEFAULT_COINS_ON_GROUND = 20;
}
