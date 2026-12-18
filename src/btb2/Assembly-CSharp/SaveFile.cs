using System;
using System.Text;

[Serializable]
public class SaveFile
{
	public int battleRunAdCount;

	public bool canDoPhoto;

	public BossID customBossCostume;

	public string customBossName = "Name your boss!";

	public bool promptCopyRegularSaveFiles = true;

	public bool[] isNewWeapon = new bool[GHConst.WEAPON_ID_COUNT];

	public string[] allStoredReceipts;

	public bool previousReceiptsStored;

	public int inGameFreeRewardShowCount;

	public int inGameFreeRewardIgnoreCount;

	public int defaultInGameFreeRewardAmount = 250;

	public int objectiveExMarkCount;

	public bool isLowHealingRate = true;

	public bool isHacker;

	public Language language;

	public float gameVolume = 1f;

	public float bossVoiceVolume = 0.25f;

	public bool bossTalkBubbleIsOn = true;

	public string GHID = string.Empty;

	public string playerName = string.Empty;

	public TimeSpan deviceTimeOffset = TimeSpan.Zero;

	public float xp;

	public int level = 1;

	public float coins = 2000f;

	public float diamonds;

	public bool workshopUnlocked;

	public int revives = 8;

	public int saveCount;

	public bool needToPromptRate;

	public int ratePromtCountLeft = 3;

	public int[] bossDieCount = new int[GHConst.BOSS_ID_COUNT];

	public int totalKillCount;

	public string lastSavedVersion = "1.0";

	public WeaponID lastSelectedWeapon = WeaponID.None;

	public TimeSpan totalGameTime = TimeSpan.Zero;

	public int pirateTokens = 1;

	public int freePirateContinueLeft = 1;

	public DateTime lastPromotionCollectedDateTime = DateTime.MinValue;

	public float dropItemTimer = 600f;

	public int dropItemKillCounter = 3;

	public StageID lastSelectedStage = StageID.HighSchool;

	public bool lastSelectedMap;

	public BossID lastSelectedBoss;

	public string backupIAPProductIdentifier = string.Empty;

	public string backupIAPBase64EncodedTransactionReceipt = string.Empty;

	public string deviceID = string.Empty;

	public DateTime lastConnectToGHServerTime = DateTime.MinValue;

	public DateTime lastStatsSubmissionTime = DateTime.MinValue;

	public DateTime lastSavedDateTime = DateTime.MinValue;

	public int tapJoyComShownCount = 3;

	public string pushNotificationToken = string.Empty;

	public int[] freeCoinTaskLeft = new int[GHConst.FREE_COINT_TASK_TYPE_COUNT];

	public FreeCoinsTaskType currentFreeCoinsTaskType;

	public bool needToRewardFreeCoinTaskOnStartUp;

	public int freeDiamondsTaskLeft = 5;

	public bool needToRewardFreeDiamondTaskOnStartUp;

	public DateTime lastDailyRewardReceivedTime = DateTime.MinValue;

	public DateTime freePirateTokenUsedTime = DateTime.MinValue;

	public bool isPirateTokenTimeRunning;

	public string installedVersion = string.Empty;

	public DateTime installedDateTime = DateTime.MinValue;

	public bool needToUpdateInstalledDateTimeFromServer = true;

	public bool isFirstDayPlaying = true;

	public int stagesUnlocked;

	public int objectivesCompleted;

	public int totalWeaponsBought;

	public int totalWeaponsUpgraded;

	public int totalWeaponPartCollected;

	public int totalAssembleWeaponCount;

	public int coinWeaponsBought;

	public int uniqueWeaponsBought;

	public int coinWeaponsUpgraded;

	public int uniqueWeaponsUpgraded;

	public int weaponsSpedUp;

	public float coinsSpentCoinWeaponUpgrade;

	public float coinsSpentUniqueWeaponUpgrade;

	public IAPItem[] purchasedIAPType = new IAPItem[StatsHandler.MAX_IAP_TRACK_COUNT];

	public TimeSpan[] purchasedIAPPlayTime = new TimeSpan[StatsHandler.MAX_IAP_TRACK_COUNT];

	public int[] purchasedIAPLevel = new int[StatsHandler.MAX_IAP_TRACK_COUNT];

	public int totalIAPBought;

	public float totalIAPSpendingInUSD;

	public float totalIAPSpending;

	public int[] weaponLevel = new int[GHConst.WEAPON_ID_COUNT];

	public DateTime[] weaponAssembleStartTime = new DateTime[GHConst.WEAPON_ID_COUNT];

	public BossPurchaseState[] bossPurchaseStates = new BossPurchaseState[GHConst.BOSS_ID_COUNT];

	public StageState[] stageStates = new StageState[GHConst.STAGE_ID_COUNT];

	public DateTime[] stageConstructionStartTimes = new DateTime[GHConst.STAGE_ID_COUNT];

	public int[] stage0SavedVars = new int[30];

	public int[] stage1SavedVars = new int[30];

	public int[] stage2SavedVars = new int[30];

	public int[] stage3SavedVars = new int[30];

	public int[] stage4SavedVars = new int[30];

	public int[] stage5SavedVars = new int[30];

	public int[] stage6SavedVars = new int[30];

	public int[] stage7SavedVars = new int[30];

	public int[] stage8SavedVars = new int[30];

	public int[] stage9SavedVars = new int[30];

	public int[] stage10SavedVars = new int[30];

	public int[] stage11SavedVars = new int[30];

	public int[] weaponPartCount = new int[GHConst.WEAPON_PART_ID_COUNT];

	public bool[] weaponPartHasFound = new bool[GHConst.WEAPON_PART_ID_COUNT];

	public ObjectiveState[] objectiveState = new ObjectiveState[GHConst.OBJECTIVE_ID_COUNT];

	public ObjectiveID[] objectiveID = new ObjectiveID[GHConst.OBJECTIVE_ID_COUNT];

	public int[] objectiveCompleteCount = new int[GHConst.OBJECTIVE_ID_COUNT];

	public int[] allNarratorMessageTimesHasShownKey = new int[GHConst.NARRATOR_EVENT_COUNT];

	public int[] allNarratorMessageTimesHasShownValue = new int[GHConst.NARRATOR_EVENT_COUNT];

	public float[] savedIAPPrice = new float[GHConst.IAP_ITEM_COUNT];

	public string[] savedIAPFormattedPrice = new string[GHConst.IAP_ITEM_COUNT];

	public string savedIAPCurrencySymbol = "$";

	public string savedIAPCurrencyCode = "Unknown";

	public bool canDoFirstTimeBonus = true;

	public bool isDoingFirstTimeBonus;

	public int iapPromotionCountLeft;

	public bool showFreeDiamondButton;

	public bool canCutLimbsAndBulletHoles;

	public float bossRecoverWaitTime = 25f;

	public float bossRecoverWaitTimeMin = 15f;

	public float dramaticKillChance = 0.03f;

	public float bossDeathAdsWait = 1f;

	public float bossKillCoins = 8f;

	public float bossKillDramaticCoins = 15f;

	public float bossGroanChance = 0.3f;

	public float bossSayMessageChance = 0.6f;

	public float bossRandomActionWait = 5f;

	public float bossDefaultHealRate = 1f;

	public float bossDeathHealRate = 10f;

	public float bossFastRecoverPowerUpRate = 60f;

	public float boosDefaultHP = 200f;

	public int maxLevelCap = 50;

	public float bossWeaponPartDropChance = 0.15f;

	public float freeCoinTaskRewardAmount = 500f;

	public int defaultCoinsOnGround = 10;

	public int defaultDiamondsOnGround = 10;

	public int initialBoostWeaponsUnlocked = 7;

	public float initialBoostRate = 2f;

	public int numCoinsPerDiamondSell = 15;

	public int chestGameContinueMaxTime = 10;

	public float chestGameHeartValue = 3f;

	public float chestGameDiamondValue = 1.2f;

	public float chestGameCoinValue = 0.04f;

	public int chestGamePlayCost = 9;

	public int pirateContinueCost1 = 19;

	public int pirateContinueCost2 = 29;

	public int pirateContinueCost3 = 49;

	public int pirateContinueCost4 = 99;

	public int pirateContinueCost5 = 149;

	public int pirateContinueCost6 = 299;

	public int pirateContinueCost7 = 399;

	public int pirateContinueCost8 = 499;

	public float timeToShowSpeedUpButton = 3f;

	public DateTime iapPromotionStartTime = DateTime.MinValue;

	public float iapPromotionDurationInHours = 24f;

	public float iapPromotionPercentage = 0.5f;

	public int iapPromotionMaxCount = 1;

	public float firstTimeBonusPercentage = 0.5f;

	public float maxDropItemTime = 600f;

	public float timeDecreasedByKill = 60f;

	public int maxDropItemKillCount = 3;

	public int levelToStartShowingAds = 9;

	public int levelToStartShowingGHAds = 7;

	public float secondsToRewardFreeCoinTask = 4f;

	public float bossDeathShowAdsPercentage = 0.15f;

	public float bossDeathShowGHMessagePercentage = 0.2f;

	public int dailyCheckOutGameFreeCoinCount = 5;

	public int dailyCheckOutGameFreeDiamondCount = 5;

	public float freeDiamondTaskRewardAmount = 10f;

	public bool enableTapjoy = true;

	public bool enableKiip = true;

	public bool enablePlayHaven = true;

	public bool enableChartboost = true;

	public bool enableFlurry = true;

	public float bossDeathAdsTapjoyPercentage;

	public float bossDeathAdsKiipPercentage;

	public float bossDeathAdsPlayHavenPercentage;

	public float bossDeathAdsChartboostPercentage = 1f;

	public float bossDeathAdsFlurryPercentage;

	public float freeCoinsTapjoyPercentage;

	public float freeCoinsKiipPercentage;

	public float freeCoinsPlayHavenPercentage;

	public float freeCoinsChartboostPercentage = 1f;

	public float freeCoinsFlurryPercentage;

	public float freeDiamondsTapjoyPercentage = 1f;

	public float freeDiamondsKiipPercentage;

	public float freeDiamondsPlayHavenPercentage;

	public float freeDiamondsChartboostPercentage;

	public float freeDiamondsFlurryPercentage;

	public float moreGamesTapjoyPercentage = 1f;

	public float moreGamesKiipPercentage;

	public float moreGamesPlayHavenPercentage;

	public float moreGamesChartboostPercentage;

	public float moreGamesFlurryPercentage;

	public int coins1Amount = 2500;

	public int coins2Amount = 14000;

	public int coins3Amount = 30000;

	public int coins4Amount = 65000;

	public int coins5Amount = 180000;

	public int coins6Amount = 450000;

	public int diamonds1Amount = 110;

	public int diamonds2Amount = 580;

	public int diamonds3Amount = 1210;

	public int diamonds4Amount = 2530;

	public int diamonds5Amount = 6600;

	public int diamonds6Amount = 15500;

	public bool showCoinPack5 = true;

	public bool showCoinPack6 = true;

	public bool showDiamondPack5 = true;

	public bool showDiamondPack6 = true;

	public float defaultCoins1Cost = 0.99f;

	public float defaultCoins2Cost = 4.99f;

	public float defaultCoins3Cost = 9.99f;

	public float defaultCoins4Cost = 19.99f;

	public float defaultCoins5Cost = 49.99f;

	public float defaultCoins6Cost = 99.99f;

	public float defaultDiamonds1Cost = 0.99f;

	public float defaultDiamonds2Cost = 4.99f;

	public float defaultDiamonds3Cost = 9.99f;

	public float defaultDiamonds4Cost = 19.99f;

	public float defaultDiamonds5Cost = 49.99f;

	public float defaultDiamonds6Cost = 99.99f;

	public string latestVersion = "1.0";

	public float autoSaveDuration = 180f;

	public float serverVarsCheckWait = 30f;

	public float minutesToShowAnnouncement = 15f;

	public float hoursToNextFreePirateToken = 4f;

	public bool needInternetToCollectWeapon;

	public float speedUpCostDiamondRatio = 1.5f;

	public int hoursToShowNotification1 = 24;

	public int hoursToShowNotification2 = 48;

	public bool isInReview = true;

	public int minLevelToShowBlood = 5;

	public int iAPStatsTrackCount = 10;

	public WeaponID[] fastAssembleWeapons = new WeaponID[6]
	{
		WeaponID.None,
		WeaponID.None,
		WeaponID.None,
		WeaponID.None,
		WeaponID.None,
		WeaponID.None
	};

	public int[] chestGameTemplateDiamondSpent = new int[ChestGame.TEMPLATE_COUNT];

	public int[] chestGameTemplatePlayCount = new int[ChestGame.TEMPLATE_COUNT];

	public float diamondsSpentTotal;

	public float diamondsSpentWeaponPartsCommon;

	public float diamondsSpentWeaponPartsUnique;

	public float diamondsSpentWeaponAssembleSpeedUp;

	public float diamondsSpentStageBuy;

	public float diamondsSpentStageSpeedUp;

	public float diamondsSpentRevive;

	public float diamondsSpentChestGamePlay;

	public float diamondsSpentBossBuy;

	public float[] diamondsSpentChestGameContinue = new float[ChestGame.CONTINUE_COUNT];

	public int totalIAPConvert;

	public string[] iapConvertTypeAndNote = new string[StatsHandler.MAX_IAP_TRACK_COUNT];

	public float totalCoinsEarnt;

	public float totalDiamondsEarnt;

	public float totalHeartsEarnt;

	public float[] coinsEarntType = new float[StatsHandler.INCOME_TYPE_COUNT];

	public float[] diamondsEarntType = new float[StatsHandler.INCOME_TYPE_COUNT];

	public float[] heartsEarntType = new float[StatsHandler.INCOME_TYPE_COUNT];

	public int lastLoggedPlayTimeMinute;

	public SaveFile()
	{
		for (int i = 0; i < weaponLevel.Length; i++)
		{
			weaponLevel[i] = -3;
		}
		if (GameModel.isPreReleaseBuild)
		{
			coins = 3000f;
			diamonds = 250f;
		}
		stageStates[1] = StageState.Unlocked;
		bossPurchaseStates[0] = BossPurchaseState.Unlocked;
		savedIAPPrice[0] = 0.99f;
		savedIAPFormattedPrice[0] = "$0.99";
		savedIAPPrice[1] = 4.99f;
		savedIAPFormattedPrice[1] = "$4.99";
		savedIAPPrice[2] = 9.99f;
		savedIAPFormattedPrice[2] = "$9.99";
		savedIAPPrice[3] = 19.99f;
		savedIAPFormattedPrice[3] = "$19.99";
		savedIAPPrice[4] = 49.99f;
		savedIAPFormattedPrice[4] = "$49.99";
		savedIAPPrice[5] = 99.99f;
		savedIAPFormattedPrice[5] = "$99.99";
		savedIAPPrice[6] = 0.99f;
		savedIAPFormattedPrice[6] = "$0.99";
		savedIAPPrice[7] = 4.99f;
		savedIAPFormattedPrice[7] = "$4.99";
		savedIAPPrice[8] = 9.99f;
		savedIAPFormattedPrice[8] = "$9.99";
		savedIAPPrice[9] = 19.99f;
		savedIAPFormattedPrice[9] = "$19.99";
		savedIAPPrice[10] = 49.99f;
		savedIAPFormattedPrice[10] = "$49.99";
		savedIAPPrice[11] = 99.99f;
		savedIAPFormattedPrice[11] = "$99.99";
		for (int j = 0; j < iapConvertTypeAndNote.Length; j++)
		{
			iapConvertTypeAndNote[j] = string.Empty;
		}
		iapPromotionCountLeft = iapPromotionMaxCount;
	}

	public void Save(string saveFileName)
	{
		SaveLoad.WriteSaveFile(saveFileName, this);
	}

	public void Save()
	{
		Save(GameModel.instance.GetSaveFileName());
	}

	public void SaveBackUp()
	{
		Save(GameModel.appVersion + "_KICK_THE_BOSS_2_SAVE_");
	}

	public string PrintSaveFile()
	{
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append("====== Printing Save File ======\n");
		stringBuilder.Append("GHID:" + GHID + "\n");
		stringBuilder.Append(string.Concat("deviceTimeOffset:", deviceTimeOffset, "\n"));
		stringBuilder.Append("xp:" + xp + "\n");
		stringBuilder.Append("level:" + level + "\n");
		stringBuilder.Append("coins:" + coins + "\n");
		stringBuilder.Append("diamonds:" + diamonds + "\n");
		stringBuilder.Append("workshopUnlocked:" + workshopUnlocked + "\n");
		stringBuilder.Append("revives:" + revives + "\n");
		stringBuilder.Append("saveCount:" + saveCount + "\n");
		stringBuilder.Append("needToPromptRate:" + needToPromptRate + "\n");
		for (int i = 0; i < bossDieCount.Length; i++)
		{
			stringBuilder.Append("bossDieCount[" + ((BossID)i).ToString() + "]:" + bossDieCount[i] + "\t\t");
		}
		stringBuilder.Append("\n\n");
		stringBuilder.Append("totalKillCount:" + totalKillCount + "\n");
		stringBuilder.Append("lastSavedVersion:" + lastSavedVersion + "\n");
		stringBuilder.Append(string.Concat("lastSelectedWeapon:", lastSelectedWeapon, "\n"));
		stringBuilder.Append(string.Concat("totalGameTime:", totalGameTime, "\n"));
		stringBuilder.Append("pirateTokens:" + pirateTokens + "\n");
		stringBuilder.Append("freePirateContinueLeft:" + freePirateContinueLeft + "\n");
		stringBuilder.Append("dropItemTimer:" + dropItemTimer + "\n");
		stringBuilder.Append("dropItemKillCounter:" + dropItemKillCounter + "\n");
		stringBuilder.Append(string.Concat("lastSelectedStage:", lastSelectedStage, "\n"));
		stringBuilder.Append(string.Concat("lastSelectedBoss:", lastSelectedBoss, "\n"));
		stringBuilder.Append("backupIAPProductIdentifier:" + backupIAPProductIdentifier + "\n");
		stringBuilder.Append("backupIAPBase64EncodedTransactionReceipt:NOT PRINTING TOO BIG\n");
		stringBuilder.Append("deviceID:" + deviceID + "\n");
		stringBuilder.Append(string.Concat("lastConnectToGHServerTime:", lastConnectToGHServerTime, "\n"));
		stringBuilder.Append("tapJoyComShownCount:" + tapJoyComShownCount + "\n");
		stringBuilder.Append("pushNotificationToken:" + pushNotificationToken + "\n\n");
		for (int j = 0; j < freeCoinTaskLeft.Length; j++)
		{
			stringBuilder.Append("freeCoinTaskLeft[" + ((FreeCoinsTaskType)j).ToString() + "]:" + freeCoinTaskLeft[j] + "\t\t");
		}
		stringBuilder.Append("\n\n");
		stringBuilder.Append(string.Concat("currentFreeCoinsTaskType:", currentFreeCoinsTaskType, "\n"));
		stringBuilder.Append("needToRewardFreeCoinTaskOnStartUp:" + needToRewardFreeCoinTaskOnStartUp + "\n");
		stringBuilder.Append("freeDiamondsTaskLeft: " + freeDiamondsTaskLeft);
		stringBuilder.Append("needToRewardFreeDiamondTaskOnStartUp: " + needToRewardFreeDiamondTaskOnStartUp);
		stringBuilder.Append(string.Concat("lastDailyRewardReceivedTime:", lastDailyRewardReceivedTime, "\n"));
		stringBuilder.Append(string.Concat("freePirateTokenUsedTime:", freePirateTokenUsedTime, "\n"));
		stringBuilder.Append("isPirateTokenTimeRunning:" + isPirateTokenTimeRunning + "\n");
		stringBuilder.Append("installedVersion:" + installedVersion + "\n");
		stringBuilder.Append(string.Concat("installedDateTime:", installedDateTime, "\n"));
		stringBuilder.Append("needToUpdateInstalledDateTimeFromServer:" + needToUpdateInstalledDateTimeFromServer + "\n");
		stringBuilder.Append("isFirstDayPlaying:" + isFirstDayPlaying + "\n");
		stringBuilder.Append("stagesUnlocked:" + stagesUnlocked + "\n");
		stringBuilder.Append("objectivesCompleted:" + objectivesCompleted + "\n");
		stringBuilder.Append("totalWeaponsBought:" + totalWeaponsBought + "\n");
		stringBuilder.Append("totalWeaponsUpgraded:" + totalWeaponsUpgraded + "\n");
		stringBuilder.Append("coinWeaponsBought:" + coinWeaponsBought + "\n");
		stringBuilder.Append("uniqueWeaponsBought:" + uniqueWeaponsBought + "\n");
		stringBuilder.Append("coinWeaponsUpgraded:" + coinWeaponsUpgraded + "\n");
		stringBuilder.Append("uniqueWeaponsUpgraded:" + uniqueWeaponsUpgraded + "\n");
		stringBuilder.Append("weaponsSpedUp:" + weaponsSpedUp + "\n");
		stringBuilder.Append("coinsSpentCoinWeaponUpgrade:" + coinsSpentCoinWeaponUpgrade + "\n");
		stringBuilder.Append("coinsSpentUniqueWeaponUpgrade:" + coinsSpentUniqueWeaponUpgrade + "\n\n");
		for (int k = 0; k < purchasedIAPType.Length; k++)
		{
			stringBuilder.Append(string.Concat("purchasedIAPType[", k, "]:", purchasedIAPType[k], "\t\t"));
		}
		stringBuilder.Append("\n\n");
		for (int l = 0; l < purchasedIAPPlayTime.Length; l++)
		{
			stringBuilder.Append(string.Concat("purchasedIAPPlayTime[", l, "]:", purchasedIAPPlayTime[l], "\t\t"));
		}
		stringBuilder.Append("\n\n");
		for (int m = 0; m < purchasedIAPLevel.Length; m++)
		{
			stringBuilder.Append("purchasedIAPLevel[" + m + "]:" + purchasedIAPLevel[m] + "\t\t");
		}
		stringBuilder.Append("\n\n");
		stringBuilder.Append("totalIAPBought:" + totalIAPBought + "\n");
		stringBuilder.Append("totalIAPSpendingInUSD:" + totalIAPSpendingInUSD + "\n");
		stringBuilder.Append("totalIAPSpending:" + totalIAPSpending + "\n\n");
		for (int n = 0; n < chestGameTemplateDiamondSpent.Length; n++)
		{
			stringBuilder.Append("chestGameTemplateDiamondSpent[" + n + "]:" + chestGameTemplateDiamondSpent[n] + "\t\t");
		}
		stringBuilder.Append("\n\n");
		for (int num = 0; num < chestGameTemplatePlayCount.Length; num++)
		{
			stringBuilder.Append("chestGameTemplatePlayCount[" + num + "]:" + chestGameTemplatePlayCount[num] + "\t\t");
		}
		stringBuilder.Append("\n\n");
		stringBuilder.Append("diamondsSpentTotal:" + diamondsSpentTotal + "\n");
		stringBuilder.Append("diamondsSpentWeaponPartsCommon:" + diamondsSpentWeaponPartsCommon + "\n");
		stringBuilder.Append("diamondsSpentWeaponPartsUnique:" + diamondsSpentWeaponPartsUnique + "\n");
		stringBuilder.Append("diamondsSpentWeaponAssembleSpeedUp:" + diamondsSpentWeaponAssembleSpeedUp + "\n");
		stringBuilder.Append("diamondsSpentStageBuy:" + diamondsSpentStageBuy + "\n");
		stringBuilder.Append("diamondsSpentStageSpeedUp:" + diamondsSpentStageSpeedUp + "\n");
		stringBuilder.Append("diamondsSpentRevive:" + diamondsSpentRevive + "\n");
		stringBuilder.Append("diamondsSpentChestGamePlay:" + diamondsSpentChestGamePlay + "\n");
		stringBuilder.Append("diamondsSpentBossBuy:" + diamondsSpentBossBuy + "\n\n");
		for (int num2 = 0; num2 < diamondsSpentChestGameContinue.Length; num2++)
		{
			stringBuilder.Append("diamondsSpentChestGameContinue[" + num2 + "]:" + diamondsSpentChestGameContinue[num2] + "\t\t");
		}
		stringBuilder.Append("\n\n");
		stringBuilder.Append("totalIAPConvert:" + totalIAPConvert + "\n\n");
		for (int num3 = 0; num3 < iapConvertTypeAndNote.Length; num3++)
		{
			stringBuilder.Append("iapConvertTypeAndNote[" + num3 + "]:" + iapConvertTypeAndNote[num3] + "\t\t");
		}
		stringBuilder.Append("\n\n");
		stringBuilder.Append("totalCoinsEarnt:" + totalCoinsEarnt + "\n");
		stringBuilder.Append("totalDiamondsEarnt:" + totalDiamondsEarnt + "\n");
		stringBuilder.Append("totalHeartsEarnt:" + totalHeartsEarnt + "\n\n");
		for (int num4 = 0; num4 < coinsEarntType.Length; num4++)
		{
			stringBuilder.Append(string.Concat("coinsEarntType[", (IncomeType)num4, "]:", coinsEarntType[num4], "\t\t"));
		}
		stringBuilder.Append("\n\n");
		for (int num5 = 0; num5 < diamondsEarntType.Length; num5++)
		{
			stringBuilder.Append(string.Concat("diamondsEarntType[", (IncomeType)num5, "]:", diamondsEarntType[num5], "\t\t"));
		}
		stringBuilder.Append("\n\n");
		for (int num6 = 0; num6 < heartsEarntType.Length; num6++)
		{
			stringBuilder.Append(string.Concat("heartsEarntType[", (IncomeType)num6, "]:", heartsEarntType[num6], "\t\t"));
		}
		stringBuilder.Append("\n\n");
		stringBuilder.Append("lastLoggedPlayTimeMinute: " + lastLoggedPlayTimeMinute);
		stringBuilder.Append("====== End of Save File ======\n");
		return stringBuilder.ToString();
	}
}
