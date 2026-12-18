using System;
using System.Collections.Generic;

public class ServerVars
{
	public int defaultInGameFreeRewardAmount;

	public bool showFreeDiamondButton;

	public bool canCutLimbsAndBulletHoles;

	public bool canDoPhoto;

	public float bossRecoverWaitTime;

	public float bossRecoverWaitTimeMin;

	public float dramaticKillChance;

	public float bossDeathAdsWait;

	public float bossKillCoins;

	public float bossKillDramaticCoins;

	public float bossGroanChance;

	public float bossSayMessageChance;

	public float bossRandomActionWait;

	public float bossDefaultHealRate;

	public float bossFastRecoverPowerUpRate;

	public float bossDeathHealRate;

	public float boosDefaultHP;

	public int maxLevelCap;

	public float bossWeaponPartDropChance;

	public float freeCoinTaskRewardAmount;

	public int defaultCoinsOnGround;

	public int defaultDiamondsOnGround;

	public int initialBoostWeaponsUnlocked;

	public float initialBoostRate;

	public int numCoinsPerDiamondSell;

	public int chestGamePlayCost;

	public int chestGameContinueMaxTime;

	public float chestGameHeartValue;

	public float chestGameDiamondValue;

	public float chestGameCoinValue;

	public int pirateContinueCost1;

	public int pirateContinueCost2;

	public int pirateContinueCost3;

	public int pirateContinueCost4;

	public int pirateContinueCost5;

	public int pirateContinueCost6;

	public int pirateContinueCost7;

	public int pirateContinueCost8;

	public float maxDropItemTime;

	public float timeDecreasedByKill;

	public int maxDropItemKillCount;

	public float timeToShowSpeedUpButton;

	public DateTime promotionStartTime;

	public DateTime promotionEndTime;

	public int promotionBonusCoins;

	public int promotionBonusDiamonds;

	public int promotionBonusHearts;

	public bool needToShowBattleRunAds;

	public DateTime iapPromotionStartTime;

	public float iapPromotionDurationInHours;

	public float iapPromotionPercentage;

	public int iapPromotionMaxCount;

	public float firstTimeBonusPercentage;

	public int levelToStartShowingAds;

	public int levelToStartShowingGHAds;

	public float secondsToRewardFreeCoinTask;

	public float bossDeathShowAdsPercentage;

	public float bossDeathShowGHMessagePercentage;

	public int dailyCheckOutGameFreeCoinCount;

	public int dailyCheckOutGameFreeDiamondCount;

	public float freeDiamondTaskRewardAmount;

	public bool enableTapjoy;

	public bool enableKiip;

	public bool enablePlayHaven;

	public bool enableChartboost;

	public bool enableFlurry;

	public float bossDeathAdsTapjoyPercentage;

	public float bossDeathAdsKiipPercentage;

	public float bossDeathAdsPlayHavenPercentage;

	public float bossDeathAdsChartboostPercentage;

	public float bossDeathAdsFlurryPercentage;

	public float freeCoinsTapjoyPercentage;

	public float freeCoinsKiipPercentage;

	public float freeCoinsPlayHavenPercentage;

	public float freeCoinsChartboostPercentage;

	public float freeCoinsFlurryPercentage;

	public float freeDiamondsTapjoyPercentage;

	public float freeDiamondsKiipPercentage;

	public float freeDiamondsPlayHavenPercentage;

	public float freeDiamondsChartboostPercentage;

	public float freeDiamondsFlurryPercentage;

	public float moreGamesTapjoyPercentage;

	public float moreGamesKiipPercentage;

	public float moreGamesPlayHavenPercentage;

	public float moreGamesChartboostPercentage;

	public float moreGamesFlurryPercentage;

	public int coins1Amount;

	public int coins2Amount;

	public int coins3Amount;

	public int coins4Amount;

	public int coins5Amount;

	public int coins6Amount;

	public int diamonds1Amount;

	public int diamonds2Amount;

	public int diamonds3Amount;

	public int diamonds4Amount;

	public int diamonds5Amount;

	public int diamonds6Amount;

	public bool showCoinPack5;

	public bool showCoinPack6;

	public bool showDiamondPack5;

	public bool showDiamondPack6;

	public float defaultCoins1Cost;

	public float defaultCoins2Cost;

	public float defaultCoins3Cost;

	public float defaultCoins4Cost;

	public float defaultCoins5Cost;

	public float defaultCoins6Cost;

	public float defaultDiamonds1Cost;

	public float defaultDiamonds2Cost;

	public float defaultDiamonds3Cost;

	public float defaultDiamonds4Cost;

	public float defaultDiamonds5Cost;

	public float defaultDiamonds6Cost;

	public string latestVersion;

	public float autoSaveDuration;

	public float serverVarsCheckWait;

	public float minutesToShowAnnouncement;

	public float hoursToNextFreePirateToken;

	public bool needInternetToCollectWeapon;

	public float speedUpCostDiamondRatio;

	public int hoursToShowNotification1;

	public int hoursToShowNotification2;

	public bool isInReview;

	public int minLevelToShowBlood;

	public int iAPStatsTrackCount;

	public ServerVars(SaveFile iSaveFile)
	{
		defaultInGameFreeRewardAmount = iSaveFile.defaultInGameFreeRewardAmount;
		showFreeDiamondButton = iSaveFile.showFreeDiamondButton;
		canDoPhoto = iSaveFile.canDoPhoto;
		canCutLimbsAndBulletHoles = iSaveFile.canCutLimbsAndBulletHoles;
		bossRecoverWaitTime = iSaveFile.bossRecoverWaitTime;
		bossRecoverWaitTimeMin = iSaveFile.bossRecoverWaitTimeMin;
		dramaticKillChance = iSaveFile.dramaticKillChance;
		bossDeathAdsWait = iSaveFile.bossDeathAdsWait;
		bossKillCoins = iSaveFile.bossKillCoins;
		bossKillDramaticCoins = iSaveFile.bossKillDramaticCoins;
		bossGroanChance = iSaveFile.bossGroanChance;
		bossSayMessageChance = iSaveFile.bossSayMessageChance;
		bossRandomActionWait = iSaveFile.bossRandomActionWait;
		bossDefaultHealRate = iSaveFile.bossDefaultHealRate;
		bossFastRecoverPowerUpRate = iSaveFile.bossFastRecoverPowerUpRate;
		bossDeathHealRate = iSaveFile.bossDeathHealRate;
		boosDefaultHP = iSaveFile.boosDefaultHP;
		bossWeaponPartDropChance = iSaveFile.bossWeaponPartDropChance;
		freeCoinTaskRewardAmount = iSaveFile.freeCoinTaskRewardAmount;
		defaultCoinsOnGround = iSaveFile.defaultCoinsOnGround;
		defaultDiamondsOnGround = iSaveFile.defaultDiamondsOnGround;
		chestGamePlayCost = iSaveFile.chestGamePlayCost;
		chestGameContinueMaxTime = iSaveFile.chestGameContinueMaxTime;
		chestGameHeartValue = iSaveFile.chestGameHeartValue;
		chestGameDiamondValue = iSaveFile.chestGameDiamondValue;
		chestGameCoinValue = iSaveFile.chestGameCoinValue;
		pirateContinueCost1 = iSaveFile.pirateContinueCost1;
		pirateContinueCost2 = iSaveFile.pirateContinueCost2;
		pirateContinueCost3 = iSaveFile.pirateContinueCost3;
		pirateContinueCost4 = iSaveFile.pirateContinueCost4;
		pirateContinueCost5 = iSaveFile.pirateContinueCost5;
		pirateContinueCost6 = iSaveFile.pirateContinueCost6;
		pirateContinueCost7 = iSaveFile.pirateContinueCost7;
		pirateContinueCost8 = iSaveFile.pirateContinueCost8;
		initialBoostWeaponsUnlocked = iSaveFile.initialBoostWeaponsUnlocked;
		initialBoostRate = iSaveFile.initialBoostRate;
		numCoinsPerDiamondSell = iSaveFile.numCoinsPerDiamondSell;
		timeToShowSpeedUpButton = iSaveFile.timeToShowSpeedUpButton;
		maxDropItemTime = iSaveFile.maxDropItemTime;
		timeDecreasedByKill = iSaveFile.timeDecreasedByKill;
		maxDropItemKillCount = iSaveFile.maxDropItemKillCount;
		iapPromotionStartTime = iSaveFile.iapPromotionStartTime;
		iapPromotionDurationInHours = iSaveFile.iapPromotionDurationInHours;
		iapPromotionPercentage = iSaveFile.iapPromotionPercentage;
		iapPromotionMaxCount = iSaveFile.iapPromotionMaxCount;
		firstTimeBonusPercentage = iSaveFile.firstTimeBonusPercentage;
		levelToStartShowingAds = iSaveFile.levelToStartShowingAds;
		levelToStartShowingGHAds = iSaveFile.levelToStartShowingGHAds;
		secondsToRewardFreeCoinTask = iSaveFile.secondsToRewardFreeCoinTask;
		bossDeathShowAdsPercentage = iSaveFile.bossDeathShowAdsPercentage;
		bossDeathShowGHMessagePercentage = iSaveFile.bossDeathShowGHMessagePercentage;
		dailyCheckOutGameFreeCoinCount = iSaveFile.dailyCheckOutGameFreeCoinCount;
		dailyCheckOutGameFreeDiamondCount = iSaveFile.dailyCheckOutGameFreeDiamondCount;
		freeDiamondTaskRewardAmount = iSaveFile.freeDiamondTaskRewardAmount;
		enableTapjoy = iSaveFile.enableTapjoy;
		enableKiip = iSaveFile.enableKiip;
		enablePlayHaven = iSaveFile.enablePlayHaven;
		enableChartboost = iSaveFile.enableChartboost;
		enableFlurry = iSaveFile.enableFlurry;
		bossDeathAdsTapjoyPercentage = iSaveFile.bossDeathAdsTapjoyPercentage;
		bossDeathAdsKiipPercentage = iSaveFile.bossDeathAdsKiipPercentage;
		bossDeathAdsPlayHavenPercentage = iSaveFile.bossDeathAdsPlayHavenPercentage;
		bossDeathAdsChartboostPercentage = iSaveFile.bossDeathAdsChartboostPercentage;
		bossDeathAdsFlurryPercentage = iSaveFile.bossDeathAdsFlurryPercentage;
		freeCoinsTapjoyPercentage = iSaveFile.freeCoinsTapjoyPercentage;
		freeCoinsKiipPercentage = iSaveFile.freeCoinsKiipPercentage;
		freeCoinsPlayHavenPercentage = iSaveFile.freeCoinsPlayHavenPercentage;
		freeCoinsChartboostPercentage = iSaveFile.freeCoinsChartboostPercentage;
		freeCoinsFlurryPercentage = iSaveFile.freeCoinsFlurryPercentage;
		freeDiamondsTapjoyPercentage = iSaveFile.freeDiamondsTapjoyPercentage;
		freeDiamondsKiipPercentage = iSaveFile.freeDiamondsKiipPercentage;
		freeDiamondsPlayHavenPercentage = iSaveFile.freeDiamondsPlayHavenPercentage;
		freeDiamondsChartboostPercentage = iSaveFile.freeDiamondsChartboostPercentage;
		freeDiamondsFlurryPercentage = iSaveFile.freeDiamondsFlurryPercentage;
		moreGamesTapjoyPercentage = iSaveFile.moreGamesTapjoyPercentage;
		moreGamesKiipPercentage = iSaveFile.moreGamesKiipPercentage;
		moreGamesPlayHavenPercentage = iSaveFile.moreGamesPlayHavenPercentage;
		moreGamesChartboostPercentage = iSaveFile.moreGamesChartboostPercentage;
		moreGamesFlurryPercentage = iSaveFile.moreGamesFlurryPercentage;
		coins1Amount = iSaveFile.coins1Amount;
		coins2Amount = iSaveFile.coins2Amount;
		coins3Amount = iSaveFile.coins3Amount;
		coins4Amount = iSaveFile.coins4Amount;
		coins5Amount = iSaveFile.coins5Amount;
		coins6Amount = iSaveFile.coins6Amount;
		diamonds1Amount = iSaveFile.diamonds1Amount;
		diamonds2Amount = iSaveFile.diamonds2Amount;
		diamonds3Amount = iSaveFile.diamonds3Amount;
		diamonds4Amount = iSaveFile.diamonds4Amount;
		diamonds5Amount = iSaveFile.diamonds5Amount;
		diamonds6Amount = iSaveFile.diamonds6Amount;
		showCoinPack5 = iSaveFile.showCoinPack5;
		showCoinPack6 = iSaveFile.showCoinPack6;
		showDiamondPack5 = iSaveFile.showDiamondPack5;
		showDiamondPack6 = iSaveFile.showDiamondPack6;
		defaultCoins1Cost = iSaveFile.defaultCoins1Cost;
		defaultCoins2Cost = iSaveFile.defaultCoins2Cost;
		defaultCoins3Cost = iSaveFile.defaultCoins3Cost;
		defaultCoins4Cost = iSaveFile.defaultCoins4Cost;
		defaultCoins5Cost = iSaveFile.defaultCoins5Cost;
		defaultCoins6Cost = iSaveFile.defaultCoins6Cost;
		defaultDiamonds1Cost = iSaveFile.defaultDiamonds1Cost;
		defaultDiamonds2Cost = iSaveFile.defaultDiamonds2Cost;
		defaultDiamonds3Cost = iSaveFile.defaultDiamonds3Cost;
		defaultDiamonds4Cost = iSaveFile.defaultDiamonds4Cost;
		defaultDiamonds5Cost = iSaveFile.defaultDiamonds5Cost;
		defaultDiamonds6Cost = iSaveFile.defaultDiamonds6Cost;
		latestVersion = iSaveFile.latestVersion;
		autoSaveDuration = iSaveFile.autoSaveDuration;
		serverVarsCheckWait = iSaveFile.serverVarsCheckWait;
		minutesToShowAnnouncement = iSaveFile.minutesToShowAnnouncement;
		hoursToNextFreePirateToken = iSaveFile.hoursToNextFreePirateToken;
		needInternetToCollectWeapon = iSaveFile.needInternetToCollectWeapon;
		speedUpCostDiamondRatio = iSaveFile.speedUpCostDiamondRatio;
		hoursToShowNotification1 = iSaveFile.hoursToShowNotification1;
		hoursToShowNotification2 = iSaveFile.hoursToShowNotification2;
		isInReview = iSaveFile.isInReview;
		minLevelToShowBlood = iSaveFile.minLevelToShowBlood;
		iAPStatsTrackCount = iSaveFile.iAPStatsTrackCount;
	}

	public void LoadServerVarsFromServer(Dictionary<string, object> responseData)
	{
		int.TryParse(GameModel.instance.TryGettingResponseData(responseData, "defaultInGameFreeRewardAmount"), out defaultInGameFreeRewardAmount);
		bool.TryParse(GameModel.instance.TryGettingResponseData(responseData, "showFreeDiamondButton"), out showFreeDiamondButton);
		bool.TryParse(GameModel.instance.TryGettingResponseData(responseData, "canCutLimbsAndBulletHoles"), out canCutLimbsAndBulletHoles);
		bool.TryParse(GameModel.instance.TryGettingResponseData(responseData, "canDoPhoto"), out canDoPhoto);
		latestVersion = GameModel.instance.TryGettingResponseData(responseData, "latestVersion");
		float.TryParse(GameModel.instance.TryGettingResponseData(responseData, "bossRecoverWaitTime"), out bossRecoverWaitTime);
		float.TryParse(GameModel.instance.TryGettingResponseData(responseData, "bossRecoverWaitTimeMin"), out bossRecoverWaitTimeMin);
		float.TryParse(GameModel.instance.TryGettingResponseData(responseData, "dramaticKillChance"), out dramaticKillChance);
		float.TryParse(GameModel.instance.TryGettingResponseData(responseData, "bossDeathAdsWait"), out bossDeathAdsWait);
		float.TryParse(GameModel.instance.TryGettingResponseData(responseData, "bossKillCoins"), out bossKillCoins);
		float.TryParse(GameModel.instance.TryGettingResponseData(responseData, "bossKillDramaticCoins"), out bossKillDramaticCoins);
		float.TryParse(GameModel.instance.TryGettingResponseData(responseData, "bossGroanChance"), out bossGroanChance);
		float.TryParse(GameModel.instance.TryGettingResponseData(responseData, "bossSayMessageChance"), out bossSayMessageChance);
		float.TryParse(GameModel.instance.TryGettingResponseData(responseData, "bossRandomActionWait"), out bossRandomActionWait);
		float.TryParse(GameModel.instance.TryGettingResponseData(responseData, "bossDeathHealRate"), out bossDeathHealRate);
		float.TryParse(GameModel.instance.TryGettingResponseData(responseData, "bossFastRecoverPowerUpRate"), out bossFastRecoverPowerUpRate);
		float.TryParse(GameModel.instance.TryGettingResponseData(responseData, "bossWeaponPartDropChance"), out bossWeaponPartDropChance);
		float.TryParse(GameModel.instance.TryGettingResponseData(responseData, "freeCoinTaskRewardAmount"), out freeCoinTaskRewardAmount);
		int.TryParse(GameModel.instance.TryGettingResponseData(responseData, "defaultCoinsOnGround"), out defaultCoinsOnGround);
		int.TryParse(GameModel.instance.TryGettingResponseData(responseData, "defaultDiamondsOnGround"), out defaultDiamondsOnGround);
		int.TryParse(GameModel.instance.TryGettingResponseData(responseData, "initialBoostWeaponsUnlocked"), out initialBoostWeaponsUnlocked);
		float.TryParse(GameModel.instance.TryGettingResponseData(responseData, "initialBoostRate"), out initialBoostRate);
		int.TryParse(GameModel.instance.TryGettingResponseData(responseData, "initialBoostWeaponsUnlocked"), out initialBoostWeaponsUnlocked);
		int.TryParse(GameModel.instance.TryGettingResponseData(responseData, "numCoinsPerDiamondSell"), out numCoinsPerDiamondSell);
		int.TryParse(GameModel.instance.TryGettingResponseData(responseData, "chestGamePlayCost"), out chestGamePlayCost);
		int.TryParse(GameModel.instance.TryGettingResponseData(responseData, "chestGameContinueMaxTime"), out chestGameContinueMaxTime);
		float.TryParse(GameModel.instance.TryGettingResponseData(responseData, "chestGameHeartValue"), out chestGameHeartValue);
		float.TryParse(GameModel.instance.TryGettingResponseData(responseData, "chestGameDiamondValue"), out chestGameDiamondValue);
		float.TryParse(GameModel.instance.TryGettingResponseData(responseData, "chestGameCoinValue"), out chestGameCoinValue);
		int.TryParse(GameModel.instance.TryGettingResponseData(responseData, "pirateContinueCost1"), out pirateContinueCost1);
		int.TryParse(GameModel.instance.TryGettingResponseData(responseData, "pirateContinueCost2"), out pirateContinueCost2);
		int.TryParse(GameModel.instance.TryGettingResponseData(responseData, "pirateContinueCost3"), out pirateContinueCost3);
		int.TryParse(GameModel.instance.TryGettingResponseData(responseData, "pirateContinueCost4"), out pirateContinueCost4);
		int.TryParse(GameModel.instance.TryGettingResponseData(responseData, "pirateContinueCost5"), out pirateContinueCost5);
		int.TryParse(GameModel.instance.TryGettingResponseData(responseData, "pirateContinueCost6"), out pirateContinueCost6);
		int.TryParse(GameModel.instance.TryGettingResponseData(responseData, "pirateContinueCost7"), out pirateContinueCost7);
		int.TryParse(GameModel.instance.TryGettingResponseData(responseData, "pirateContinueCost8"), out pirateContinueCost8);
		float.TryParse(GameModel.instance.TryGettingResponseData(responseData, "timeToShowSpeedUpButton"), out timeToShowSpeedUpButton);
		DateTime.TryParse(GameModel.instance.TryGettingResponseData(responseData, "promotionStartTime"), out promotionStartTime);
		DateTime.TryParse(GameModel.instance.TryGettingResponseData(responseData, "promotionEndTime"), out promotionEndTime);
		int.TryParse(GameModel.instance.TryGettingResponseData(responseData, "promotionBonusCoins"), out promotionBonusCoins);
		int.TryParse(GameModel.instance.TryGettingResponseData(responseData, "promotionBonusDiamonds"), out promotionBonusDiamonds);
		int.TryParse(GameModel.instance.TryGettingResponseData(responseData, "promotionBonusHearts"), out promotionBonusHearts);
		bool.TryParse(GameModel.instance.TryGettingResponseData(responseData, "needToShowBattleRunAds"), out needToShowBattleRunAds);
		if (GameModel.instance.iAPHandler.isDoingFirstTimeBonus)
		{
			float.TryParse(GameModel.instance.TryGettingResponseData(responseData, "firstTimeBonusPercentage"), out firstTimeBonusPercentage);
		}
		else
		{
			DateTime.TryParse(GameModel.instance.TryGettingResponseData(responseData, "iapPromotionStartTime"), out iapPromotionStartTime);
			float.TryParse(GameModel.instance.TryGettingResponseData(responseData, "iapPromotionDurationInHours"), out iapPromotionDurationInHours);
			float.TryParse(GameModel.instance.TryGettingResponseData(responseData, "iapPromotionPercentage"), out iapPromotionPercentage);
			int.TryParse(GameModel.instance.TryGettingResponseData(responseData, "iapPromotionMaxCount"), out iapPromotionMaxCount);
		}
		float.TryParse(GameModel.instance.TryGettingResponseData(responseData, "maxDropItemTime"), out maxDropItemTime);
		float.TryParse(GameModel.instance.TryGettingResponseData(responseData, "timeDecreasedByKill"), out timeDecreasedByKill);
		int.TryParse(GameModel.instance.TryGettingResponseData(responseData, "maxDropItemKillCount"), out maxDropItemKillCount);
		float.TryParse(GameModel.instance.TryGettingResponseData(responseData, "secondsToRewardFreeCoinTask"), out secondsToRewardFreeCoinTask);
		int.TryParse(GameModel.instance.TryGettingResponseData(responseData, "levelToStartShowingAds"), out levelToStartShowingAds);
		int.TryParse(GameModel.instance.TryGettingResponseData(responseData, "levelToStartShowingGHAds"), out levelToStartShowingGHAds);
		float.TryParse(GameModel.instance.TryGettingResponseData(responseData, "bossDeathShowAdsPercentage"), out bossDeathShowAdsPercentage);
		float.TryParse(GameModel.instance.TryGettingResponseData(responseData, "bossDeathShowGHMessagePercentage"), out bossDeathShowGHMessagePercentage);
		int.TryParse(GameModel.instance.TryGettingResponseData(responseData, "dailyCheckOutGameFreeCoinCount"), out dailyCheckOutGameFreeCoinCount);
		int.TryParse(GameModel.instance.TryGettingResponseData(responseData, "dailyCheckOutGameFreeDiamondCount"), out dailyCheckOutGameFreeDiamondCount);
		float.TryParse(GameModel.instance.TryGettingResponseData(responseData, "freeDiamondTaskRewardAmount"), out freeDiamondTaskRewardAmount);
		bool.TryParse(GameModel.instance.TryGettingResponseData(responseData, "enableTapjoy"), out enableTapjoy);
		bool.TryParse(GameModel.instance.TryGettingResponseData(responseData, "enableKiip"), out enableKiip);
		bool.TryParse(GameModel.instance.TryGettingResponseData(responseData, "enablePlayHaven"), out enablePlayHaven);
		bool.TryParse(GameModel.instance.TryGettingResponseData(responseData, "enableChartboost"), out enableChartboost);
		bool.TryParse(GameModel.instance.TryGettingResponseData(responseData, "enableFlurry"), out enableFlurry);
		float.TryParse(GameModel.instance.TryGettingResponseData(responseData, "bossDeathAdsTapjoyPercentage"), out bossDeathAdsTapjoyPercentage);
		float.TryParse(GameModel.instance.TryGettingResponseData(responseData, "bossDeathAdsKiipPercentage"), out bossDeathAdsKiipPercentage);
		float.TryParse(GameModel.instance.TryGettingResponseData(responseData, "bossDeathAdsPlayHavenPercentage"), out bossDeathAdsPlayHavenPercentage);
		float.TryParse(GameModel.instance.TryGettingResponseData(responseData, "bossDeathAdsChartboostPercentage"), out bossDeathAdsChartboostPercentage);
		float.TryParse(GameModel.instance.TryGettingResponseData(responseData, "bossDeathAdsFlurryPercentage"), out bossDeathAdsFlurryPercentage);
		float.TryParse(GameModel.instance.TryGettingResponseData(responseData, "freeCoinsTapjoyPercentage"), out freeCoinsTapjoyPercentage);
		float.TryParse(GameModel.instance.TryGettingResponseData(responseData, "freeCoinsKiipPercentage"), out freeCoinsKiipPercentage);
		float.TryParse(GameModel.instance.TryGettingResponseData(responseData, "freeCoinsPlayHavenPercentage"), out freeCoinsPlayHavenPercentage);
		float.TryParse(GameModel.instance.TryGettingResponseData(responseData, "freeCoinsChartboostPercentage"), out freeCoinsChartboostPercentage);
		float.TryParse(GameModel.instance.TryGettingResponseData(responseData, "freeCoinsFlurryPercentage"), out freeCoinsFlurryPercentage);
		float.TryParse(GameModel.instance.TryGettingResponseData(responseData, "freeDiamondsTapjoyPercentage"), out freeDiamondsTapjoyPercentage);
		float.TryParse(GameModel.instance.TryGettingResponseData(responseData, "freeDiamondsKiipPercentage"), out freeDiamondsKiipPercentage);
		float.TryParse(GameModel.instance.TryGettingResponseData(responseData, "freeDiamondsPlayHavenPercentage"), out freeDiamondsPlayHavenPercentage);
		float.TryParse(GameModel.instance.TryGettingResponseData(responseData, "freeDiamondsChartboostPercentage"), out freeDiamondsChartboostPercentage);
		float.TryParse(GameModel.instance.TryGettingResponseData(responseData, "freeDiamondsFlurryPercentage"), out freeDiamondsFlurryPercentage);
		float.TryParse(GameModel.instance.TryGettingResponseData(responseData, "moreGamesTapjoyPercentage"), out moreGamesTapjoyPercentage);
		float.TryParse(GameModel.instance.TryGettingResponseData(responseData, "moreGamesKiipPercentage"), out moreGamesKiipPercentage);
		float.TryParse(GameModel.instance.TryGettingResponseData(responseData, "moreGamesPlayHavenPercentage"), out moreGamesPlayHavenPercentage);
		float.TryParse(GameModel.instance.TryGettingResponseData(responseData, "moreGamesChartboostPercentage"), out moreGamesChartboostPercentage);
		float.TryParse(GameModel.instance.TryGettingResponseData(responseData, "moreGamesFlurryPercentage"), out moreGamesFlurryPercentage);
		int.TryParse(GameModel.instance.TryGettingResponseData(responseData, "coins1Amount"), out coins1Amount);
		int.TryParse(GameModel.instance.TryGettingResponseData(responseData, "coins2Amount"), out coins2Amount);
		int.TryParse(GameModel.instance.TryGettingResponseData(responseData, "coins3Amount"), out coins3Amount);
		int.TryParse(GameModel.instance.TryGettingResponseData(responseData, "coins4Amount"), out coins4Amount);
		int.TryParse(GameModel.instance.TryGettingResponseData(responseData, "coins5Amount"), out coins5Amount);
		int.TryParse(GameModel.instance.TryGettingResponseData(responseData, "coins6Amount"), out coins6Amount);
		int.TryParse(GameModel.instance.TryGettingResponseData(responseData, "diamonds1Amount"), out diamonds1Amount);
		int.TryParse(GameModel.instance.TryGettingResponseData(responseData, "diamonds2Amount"), out diamonds2Amount);
		int.TryParse(GameModel.instance.TryGettingResponseData(responseData, "diamonds3Amount"), out diamonds3Amount);
		int.TryParse(GameModel.instance.TryGettingResponseData(responseData, "diamonds4Amount"), out diamonds4Amount);
		int.TryParse(GameModel.instance.TryGettingResponseData(responseData, "diamonds5Amount"), out diamonds5Amount);
		int.TryParse(GameModel.instance.TryGettingResponseData(responseData, "diamonds6Amount"), out diamonds6Amount);
		bool.TryParse(GameModel.instance.TryGettingResponseData(responseData, "showCoinPack5"), out showCoinPack5);
		bool.TryParse(GameModel.instance.TryGettingResponseData(responseData, "showCoinPack6"), out showCoinPack6);
		bool.TryParse(GameModel.instance.TryGettingResponseData(responseData, "showDiamondPack5"), out showDiamondPack5);
		bool.TryParse(GameModel.instance.TryGettingResponseData(responseData, "showDiamondPack6"), out showDiamondPack6);
		float.TryParse(GameModel.instance.TryGettingResponseData(responseData, "defaultCoins1Cost"), out defaultCoins1Cost);
		float.TryParse(GameModel.instance.TryGettingResponseData(responseData, "defaultCoins2Cost"), out defaultCoins2Cost);
		float.TryParse(GameModel.instance.TryGettingResponseData(responseData, "defaultCoins3Cost"), out defaultCoins3Cost);
		float.TryParse(GameModel.instance.TryGettingResponseData(responseData, "defaultCoins4Cost"), out defaultCoins4Cost);
		float.TryParse(GameModel.instance.TryGettingResponseData(responseData, "defaultCoins5Cost"), out defaultCoins5Cost);
		float.TryParse(GameModel.instance.TryGettingResponseData(responseData, "defaultCoins6Cost"), out defaultCoins6Cost);
		float.TryParse(GameModel.instance.TryGettingResponseData(responseData, "defaultDiamonds1Cost"), out defaultDiamonds1Cost);
		float.TryParse(GameModel.instance.TryGettingResponseData(responseData, "defaultDiamonds2Cost"), out defaultDiamonds2Cost);
		float.TryParse(GameModel.instance.TryGettingResponseData(responseData, "defaultDiamonds3Cost"), out defaultDiamonds3Cost);
		float.TryParse(GameModel.instance.TryGettingResponseData(responseData, "defaultDiamonds4Cost"), out defaultDiamonds4Cost);
		float.TryParse(GameModel.instance.TryGettingResponseData(responseData, "defaultDiamonds5Cost"), out defaultDiamonds5Cost);
		float.TryParse(GameModel.instance.TryGettingResponseData(responseData, "defaultDiamonds6Cost"), out defaultDiamonds6Cost);
		float.TryParse(GameModel.instance.TryGettingResponseData(responseData, "autoSaveDuration"), out autoSaveDuration);
		float.TryParse(GameModel.instance.TryGettingResponseData(responseData, "serverVarsCheckWait"), out serverVarsCheckWait);
		float.TryParse(GameModel.instance.TryGettingResponseData(responseData, "minutesToShowAnnouncement"), out minutesToShowAnnouncement);
		float.TryParse(GameModel.instance.TryGettingResponseData(responseData, "hoursToNextFreePirateToken"), out hoursToNextFreePirateToken);
		bool.TryParse(GameModel.instance.TryGettingResponseData(responseData, "needInternetToCollectWeapon"), out needInternetToCollectWeapon);
		float.TryParse(GameModel.instance.TryGettingResponseData(responseData, "speedUpCostDiamondRatio"), out speedUpCostDiamondRatio);
		int.TryParse(GameModel.instance.TryGettingResponseData(responseData, "hoursToShowNotification1"), out hoursToShowNotification1);
		int.TryParse(GameModel.instance.TryGettingResponseData(responseData, "hoursToShowNotification2"), out hoursToShowNotification2);
		if (responseData.ContainsKey("isInReview"))
		{
			bool.TryParse(GameModel.instance.TryGettingResponseData(responseData, "isInReview"), out isInReview);
		}
		if (responseData.ContainsKey("minLevelToShowBlood"))
		{
			int.TryParse(GameModel.instance.TryGettingResponseData(responseData, "minLevelToShowBlood"), out minLevelToShowBlood);
		}
		int.TryParse(GameModel.instance.TryGettingResponseData(responseData, "iAPStatsTrackCount"), out iAPStatsTrackCount);
		if (GameModel.instance.BelowLevelToHaveBlood())
		{
			canCutLimbsAndBulletHoles = false;
		}
	}
}
