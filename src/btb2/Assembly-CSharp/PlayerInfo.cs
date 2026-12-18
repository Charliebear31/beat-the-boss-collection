using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class PlayerInfo
{
	public delegate void UpdateXPDelegate(float iXP, string OldRank, bool iHasLeveledUp, bool iHasNewRank);

	public delegate void UpdateMultiplierDelegate(double newMultiplier, int newMultiplierAsInt);

	public int battleRunAdCount;

	private bool isHacker;

	public int saveCount;

	public bool needToPromptRate;

	public int ratePromtCountLeft;

	public string backupIAPProductIdentifier;

	public string backupIAPBase64EncodedTransactionReceipt;

	public bool needToUpdateInstalledDateTimeFromServer;

	private Dictionary<int, RankInfo> allRankInfo = new Dictionary<int, RankInfo>();

	public static UpdateXPDelegate updateXPDelegate;

	public static UpdateMultiplierDelegate updateMultiplierDelegate;

	private bool boughtDuringPaidPeriod;

	private int ObjectiveKillCount1;

	private int ObjectiveKillCount2;

	private int ObjectiveKillCount3;

	public int inGameFreeRewardShowCount { get; set; }

	public int inGameFreeRewardIgnoreCount { get; set; }

	public string GHID { get; set; }

	public string playerName { get; set; }

	public TimeSpan deviceTimeOffset { get; set; }

	public float xp { get; private set; }

	public int level { get; private set; }

	public float coins { get; private set; }

	public float diamonds { get; private set; }

	public int revives { get; private set; }

	public bool workshopUnlocked { get; set; }

	public int[] bossDieCount { get; private set; }

	public int totalKillCount { get; private set; }

	public bool isLowHealingRate { get; private set; }

	public StageID lastSelectedStage { get; set; }

	public bool lastSelectedMap { get; set; }

	public BossID lastSelectedBoss { get; set; }

	public string lastSavedVersion { get; private set; }

	public WeaponID lastSelectedWeapon { get; set; }

	private TimeSpan totalGameTime { get; set; }

	public int pirateTokens { get; private set; }

	public int freePirateContinueLeft { get; set; }

	public DateTime lastPromotionCollectedDateTime { get; set; }

	public string deviceID { get; private set; }

	public DateTime lastConnectToGHServerTime { get; private set; }

	public DateTime lastStatsSubmissionTime { get; private set; }

	public DateTime lastSavedDateTime { get; private set; }

	public int tapJoyComShownCount { get; set; }

	public string pushNotificationToken { get; private set; }

	public int[] freeCoinTaskLeft { get; private set; }

	public FreeCoinsTaskType currentFreeCoinsTaskType { get; set; }

	public bool needToRewardFreeCoinTaskOnStartUp { get; set; }

	public int freeDiamondsTaskLeft { get; set; }

	public bool needToRewardFreeDiamondTaskOnStartUp { get; set; }

	public DateTime lastDailyRewardReceivedTime { get; set; }

	public DateTime freePirateTokenUsedTime { get; set; }

	public bool isPirateTokenTimeRunning { get; set; }

	public string installedVersion { get; set; }

	public DateTime installedDateTime { get; private set; }

	public bool isFirstDayPlaying { get; private set; }

	public bool isJailBroken { get; private set; }

	public int stagesUnlocked { get; private set; }

	public int objectivesCompleted { get; private set; }

	public int totalWeaponsBought { get; private set; }

	public int totalWeaponsUpgraded { get; private set; }

	public int totalWeaponPartCollected { get; private set; }

	public int totalAssembleWeaponCount { get; private set; }

	public int coinWeaponsBought { get; private set; }

	public int uniqueWeaponsBought { get; private set; }

	public int coinWeaponsUpgraded { get; private set; }

	public int uniqueWeaponsUpgraded { get; private set; }

	public int weaponsSpedUp { get; private set; }

	public float coinsSpentCoinWeaponUpgrade { get; private set; }

	public float coinsSpentUniqueWeaponUpgrade { get; private set; }

	public IAPItem[] purchasedIAPType { get; set; }

	public TimeSpan[] purchasedIAPPlayTime { get; set; }

	public int[] purchasedIAPLevel { get; set; }

	public int totalIAPBought { get; set; }

	public float totalIAPSpendingInUSD { get; set; }

	public float totalIAPSpending { get; set; }

	public float dropItemTimer { get; private set; }

	public int dropItemKillCounter { get; private set; }

	public double multiplier { get; private set; }

	public BossID customBossCostume { get; private set; }

	public string customBossName { get; private set; }

	public Texture2D customBossFace { get; private set; }

	public string CUSTOM_FACE_PATH { get; private set; }

	public string CUSTOM_FACE_PATH_UNCROP { get; private set; }

	public int customBossFaceSize { get; private set; }

	public PlayerInfo(SaveFile iSaveFile)
	{
		inGameFreeRewardIgnoreCount = iSaveFile.inGameFreeRewardIgnoreCount;
		inGameFreeRewardIgnoreCount = iSaveFile.inGameFreeRewardIgnoreCount;
		battleRunAdCount = iSaveFile.battleRunAdCount;
		GHID = iSaveFile.GHID;
		playerName = iSaveFile.playerName;
		deviceTimeOffset = iSaveFile.deviceTimeOffset;
		xp = iSaveFile.xp;
		level = iSaveFile.level;
		coins = iSaveFile.coins;
		diamonds = iSaveFile.diamonds;
		revives = iSaveFile.revives;
		workshopUnlocked = iSaveFile.workshopUnlocked;
		saveCount = iSaveFile.saveCount;
		needToPromptRate = iSaveFile.needToPromptRate;
		ratePromtCountLeft = iSaveFile.ratePromtCountLeft;
		bossDieCount = iSaveFile.bossDieCount;
		totalKillCount = iSaveFile.totalKillCount;
		isLowHealingRate = iSaveFile.isLowHealingRate;
		lastSavedVersion = iSaveFile.lastSavedVersion;
		totalGameTime = iSaveFile.totalGameTime;
		dropItemTimer = iSaveFile.dropItemTimer;
		dropItemKillCounter = iSaveFile.dropItemKillCounter;
		pirateTokens = iSaveFile.pirateTokens;
		freePirateContinueLeft = iSaveFile.freePirateContinueLeft;
		lastPromotionCollectedDateTime = iSaveFile.lastPromotionCollectedDateTime;
		lastSelectedWeapon = iSaveFile.lastSelectedWeapon;
		lastSelectedStage = iSaveFile.lastSelectedStage;
		lastSelectedMap = iSaveFile.lastSelectedMap;
		lastSelectedBoss = iSaveFile.lastSelectedBoss;
		backupIAPProductIdentifier = iSaveFile.backupIAPProductIdentifier;
		backupIAPBase64EncodedTransactionReceipt = iSaveFile.backupIAPBase64EncodedTransactionReceipt;
		deviceID = iSaveFile.deviceID;
		totalIAPSpending = iSaveFile.totalIAPSpending;
		lastConnectToGHServerTime = iSaveFile.lastConnectToGHServerTime;
		lastStatsSubmissionTime = iSaveFile.lastStatsSubmissionTime;
		lastSavedDateTime = iSaveFile.lastSavedDateTime;
		tapJoyComShownCount = iSaveFile.tapJoyComShownCount;
		pushNotificationToken = iSaveFile.pushNotificationToken;
		freeCoinTaskLeft = iSaveFile.freeCoinTaskLeft;
		currentFreeCoinsTaskType = iSaveFile.currentFreeCoinsTaskType;
		needToRewardFreeCoinTaskOnStartUp = iSaveFile.needToRewardFreeCoinTaskOnStartUp;
		freeDiamondsTaskLeft = iSaveFile.freeDiamondsTaskLeft;
		needToRewardFreeDiamondTaskOnStartUp = iSaveFile.needToRewardFreeDiamondTaskOnStartUp;
		lastDailyRewardReceivedTime = iSaveFile.lastDailyRewardReceivedTime;
		freePirateTokenUsedTime = iSaveFile.freePirateTokenUsedTime;
		isPirateTokenTimeRunning = iSaveFile.isPirateTokenTimeRunning;
		installedVersion = iSaveFile.installedVersion;
		installedDateTime = iSaveFile.installedDateTime;
		needToUpdateInstalledDateTimeFromServer = iSaveFile.needToUpdateInstalledDateTimeFromServer;
		isFirstDayPlaying = iSaveFile.isFirstDayPlaying;
		if (Application.genuineCheckAvailable)
		{
			isJailBroken = !Application.genuine;
		}
		stagesUnlocked = iSaveFile.stagesUnlocked;
		objectivesCompleted = iSaveFile.objectivesCompleted;
		totalWeaponsBought = iSaveFile.totalWeaponsBought;
		totalWeaponsUpgraded = iSaveFile.totalWeaponsUpgraded;
		totalWeaponPartCollected = iSaveFile.totalWeaponPartCollected;
		totalAssembleWeaponCount = iSaveFile.totalAssembleWeaponCount;
		coinWeaponsBought = iSaveFile.coinWeaponsBought;
		uniqueWeaponsBought = iSaveFile.uniqueWeaponsBought;
		uniqueWeaponsUpgraded = iSaveFile.uniqueWeaponsUpgraded;
		weaponsSpedUp = iSaveFile.weaponsSpedUp;
		coinsSpentCoinWeaponUpgrade = iSaveFile.coinsSpentCoinWeaponUpgrade;
		coinsSpentUniqueWeaponUpgrade = iSaveFile.coinsSpentUniqueWeaponUpgrade;
		purchasedIAPType = iSaveFile.purchasedIAPType;
		purchasedIAPPlayTime = iSaveFile.purchasedIAPPlayTime;
		purchasedIAPLevel = iSaveFile.purchasedIAPLevel;
		totalIAPBought = iSaveFile.totalIAPBought;
		totalIAPSpendingInUSD = iSaveFile.totalIAPSpendingInUSD;
		totalIAPSpending = iSaveFile.totalIAPSpending;
		customBossCostume = iSaveFile.customBossCostume;
		customBossName = iSaveFile.customBossName;
		SetIsBoughtDuringPaidPeriod();
		if (GameModel.isTestMode)
		{
		}
		RecalculateMultipier();
	}

	private void SetIsBoughtDuringPaidPeriod()
	{
		DateTime result = DateTime.MinValue;
		DateTime.TryParse("12/08/2012", out result);
		if (installedDateTime.Date <= result.Date)
		{
			boughtDuringPaidPeriod = true;
		}
		else
		{
			boughtDuringPaidPeriod = false;
		}
	}

	public bool IsACheapPlayer()
	{
		bool result = true;
		if (level < GHConst.LEVEL_TO_BE_SHOWN_ADS || GameModel.IsRatedR() || totalIAPBought > 0 || boughtDuringPaidPeriod)
		{
			result = false;
		}
		return result;
	}

	public bool IsHacker()
	{
		return isHacker;
	}

	public void setIsHacker(bool iIsHacker)
	{
		isHacker = iIsHacker;
	}

	public void AddCoins(float iCoins)
	{
		coins += iCoins;
	}

	public void AddDiamonds(float iDiamonds, bool iIsSpending)
	{
		diamonds += iDiamonds;
		if (iIsSpending && iDiamonds < 0f)
		{
			GameModel.instance.statsHandler.IncrementDiamondSpentTotal(-1f * iDiamonds);
		}
	}

	public void SetCoins(float iCoins)
	{
		coins = iCoins;
	}

	public void SetDiamonds(float iDiamonds)
	{
		diamonds = iDiamonds;
	}

	public void AddXP(float iAmount)
	{
		float totalXPForLevel = GetTotalXPForLevel(level);
		if (level >= 60)
		{
			xp = totalXPForLevel;
			if (updateXPDelegate != null)
			{
				updateXPDelegate(totalXPForLevel, GetFullRankTitle(), iHasLeveledUp: false, iHasNewRank: false);
			}
			return;
		}
		float num = xp + iAmount;
		bool flag = false;
		bool iHasNewRank = false;
		string rankTitle = GetRankTitle();
		if (num >= totalXPForLevel)
		{
			num -= totalXPForLevel;
			level++;
			flag = true;
			totalXPForLevel = GetTotalXPForLevel(level);
			if (flag)
			{
				RecalculateMultipier();
			}
			if (level <= 7)
			{
				isLowHealingRate = true;
			}
			else
			{
				isLowHealingRate = false;
			}
			if (level >= 8 && GameModel.instance.serverVars.canDoPhoto)
			{
				GameObject gameObject = GameObject.Find("HUD");
				if (gameObject != null)
				{
					HUD component = gameObject.GetComponent<HUD>();
					if (component != null && !component.showingBanner)
					{
						component.LoadBanner();
					}
				}
			}
			GameModel.instance.statsHandler.LogFlurryLevelUp(level);
			string rankTitle2 = allRankInfo[level].GetRankTitle();
			if (rankTitle2 != allRankInfo[level - 1].GetRankTitle())
			{
				iHasNewRank = true;
			}
			if (level == GameModel.instance.serverVars.levelToStartShowingGHAds)
			{
				needToPromptRate = true;
			}
			GameModel.instance.UnlockLvlObjective();
			GameModel.instance.CompleteLvlObjective();
		}
		xp = num;
		if (updateXPDelegate != null && rankTitle != null)
		{
			updateXPDelegate(xp, rankTitle, flag, iHasNewRank);
		}
	}

	private float GetTotalXPForLevel(int iLevel)
	{
		return allRankInfo[iLevel].xpToLevelUp;
	}

	public void SetGHID(string iGHID)
	{
		GHID = iGHID;
	}

	public TimeSpan UpdateAndGetTotalGameTime()
	{
		GameModel.instance.UpdateTotalGameTime();
		return totalGameTime;
	}

	public void IncrementTotalGameTime(TimeSpan iTimeSpan)
	{
		totalGameTime += iTimeSpan;
		dropItemTimer -= (float)iTimeSpan.TotalSeconds;
	}

	public void IncrementTotalWeaponPartCollected()
	{
		totalWeaponPartCollected++;
	}

	public void IncrementTotalAssembleWeaponCount()
	{
		totalAssembleWeaponCount++;
	}

	public int GetBossDieCount(BossID iBossID)
	{
		return bossDieCount[(int)iBossID];
	}

	public void SetBossDieCount(BossID iBossID, int iDieCount)
	{
		bossDieCount[(int)iBossID] = iDieCount;
	}

	public void SetBossDieCount(int[] iBossDieCount)
	{
		for (int i = 0; i < Enum.GetNames(typeof(BossID)).Length; i++)
		{
			bossDieCount[i] = iBossDieCount[i];
		}
	}

	public void IncrementBossDieCount(BossID iBossID)
	{
		dropItemKillCounter--;
		dropItemTimer -= GameModel.instance.serverVars.timeDecreasedByKill;
		bossDieCount[(int)iBossID]++;
		totalKillCount++;
		if (GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective29).objectiveState == ObjectiveState.Showing)
		{
			GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective29).objectiveCompleteCount++;
			ObjectiveKillCount1 = GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective29).objectiveCompleteCount;
			Debug.Log("Kills For Objective 29 : " + ObjectiveKillCount1);
			if (ObjectiveKillCount1 >= 10)
			{
				GameModel.instance.CompleteObjective(ObjectiveID.Objective29);
				ObjectiveKillCount1 = 0;
			}
		}
		if (GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective39).objectiveState == ObjectiveState.Showing)
		{
			GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective39).objectiveCompleteCount++;
			ObjectiveKillCount2 = GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective39).objectiveCompleteCount;
			Debug.Log("Kills For Objective 39 : " + ObjectiveKillCount2);
			if (ObjectiveKillCount2 >= 20)
			{
				GameModel.instance.CompleteObjective(ObjectiveID.Objective39);
				ObjectiveKillCount2 = 0;
			}
		}
		if (GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective41).objectiveState == ObjectiveState.Showing)
		{
			GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective41).objectiveCompleteCount++;
			ObjectiveKillCount3 = GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective41).objectiveCompleteCount;
			Debug.Log("Kills For Objective 41 : " + ObjectiveKillCount3);
			if (ObjectiveKillCount3 >= 30)
			{
				GameModel.instance.CompleteObjective(ObjectiveID.Objective41);
				ObjectiveKillCount3 = 0;
			}
		}
		GameModel.instance.statsHandler.LogFlurryKillCount(totalKillCount);
	}

	public void ResetDropItemCounters()
	{
		dropItemTimer = GameModel.instance.serverVars.maxDropItemTime;
		dropItemKillCounter = GameModel.instance.serverVars.maxDropItemKillCount;
	}

	public void IncrementPirateTokens(int iCount)
	{
		pirateTokens += iCount;
		Debug.Log("Total pirate tokens:" + iCount);
	}

	public void DecrementPirateTokens()
	{
		pirateTokens--;
		if (pirateTokens == 0 && !isPirateTokenTimeRunning)
		{
			isPirateTokenTimeRunning = true;
			freePirateTokenUsedTime = GameModel.instance.GetCurrentDateTime();
		}
	}

	public void DecrementFreePirateContinueLeft()
	{
		freePirateContinueLeft--;
		if (freePirateContinueLeft < 0)
		{
			Debug.LogError("GH:Exception found: free pirate continue token left is < 0");
			freePirateContinueLeft = 0;
		}
	}

	public void SetLastPromotionCollectedDateTime(DateTime iDateTime)
	{
		lastPromotionCollectedDateTime = iDateTime;
	}

	public void IncrementRevives(int iCount)
	{
		revives += iCount;
	}

	public void DecrementRevives()
	{
		revives--;
	}

	public void UpdateDeviceTimeOffset(TimeSpan iTimeOffset)
	{
		deviceTimeOffset = iTimeOffset;
	}

	public void SetDeviceID(string iDeviceID)
	{
		deviceID = iDeviceID;
	}

	public void IncrementIAPBought(IAPItem iIAPItem, float iCost)
	{
		if (totalIAPBought < purchasedIAPType.Length)
		{
			purchasedIAPType[totalIAPBought] = iIAPItem;
			ref TimeSpan reference = ref purchasedIAPPlayTime[totalIAPBought];
			reference = GameModel.instance.playerInfo.UpdateAndGetTotalGameTime();
			purchasedIAPLevel[totalIAPBought] = GameModel.instance.playerInfo.level;
		}
		totalIAPBought++;
		totalIAPSpending += iCost;
		totalIAPSpendingInUSD += GameModel.instance.iAPHandler.GetIAPCostInUSD(iIAPItem);
	}

	public void IncrementStageUnlockCount()
	{
		GameModel.instance.playerInfo.stagesUnlocked++;
	}

	public void IncrementObjectiveCount()
	{
		objectivesCompleted++;
	}

	public void IncrementWeaponUnlock(WeaponID iWeaponID)
	{
		bool requiresParts = GameModel.instance.GetWeaponInfo(iWeaponID).requiresParts;
		totalWeaponsBought++;
		if (requiresParts)
		{
			uniqueWeaponsBought++;
		}
		else
		{
			coinWeaponsBought++;
		}
	}

	public void IncrementWeaponUpgrade(WeaponID iWeaponID, float iCost)
	{
		bool requiresParts = GameModel.instance.GetWeaponInfo(iWeaponID).requiresParts;
		totalWeaponsUpgraded++;
		if (requiresParts)
		{
			uniqueWeaponsUpgraded++;
			coinsSpentUniqueWeaponUpgrade += iCost;
		}
		else
		{
			coinWeaponsUpgraded++;
			coinsSpentCoinWeaponUpgrade += iCost;
		}
		RecalculateMultipier();
	}

	public void IncrementWeaponsSpedUp()
	{
		weaponsSpedUp++;
	}

	public void SetPushNotificationToken(string iPushNotificationToken)
	{
		pushNotificationToken = iPushNotificationToken;
	}

	public void SetInstalledDateTime(DateTime iNewInstalledDateTime)
	{
		installedDateTime = iNewInstalledDateTime;
		SetIsBoughtDuringPaidPeriod();
	}

	public void SetFreePirateTokenUsedTime(DateTime iFreePirateTokenUsedTime)
	{
		freePirateTokenUsedTime = iFreePirateTokenUsedTime;
	}

	public void SetIsFirstDayPlaying(bool iIsFirstDayPlaying)
	{
		isFirstDayPlaying = iIsFirstDayPlaying;
	}

	public void SetLastConnectToGHServerTime(DateTime iTime)
	{
		lastConnectToGHServerTime = iTime;
	}

	public void SetLastStatsSubmissionTime(DateTime iTime)
	{
		lastStatsSubmissionTime = iTime;
	}

	public float GetCurrentXPTotal()
	{
		return allRankInfo[level].xpToLevelUp;
	}

	public string GetRankTitle()
	{
		return allRankInfo[level].GetRankTitle();
	}

	public string GetRankTitle(int iLevel)
	{
		return allRankInfo[iLevel].GetRankTitle();
	}

	public string GetFullRankTitle()
	{
		return allRankInfo[level].GetFullRankTitle();
	}

	public string GetFullRankTitle(int iLevel)
	{
		return allRankInfo[iLevel].GetFullRankTitle();
	}

	public void SetAllRankInfoByGameModel(Dictionary<int, RankInfo> iAllRankInfo)
	{
		allRankInfo = iAllRankInfo;
	}

	public RankInfo GetRankInfo(int iLevel)
	{
		return allRankInfo[iLevel];
	}

	public int GetLevelUpReward(int iLevel)
	{
		return allRankInfo[iLevel].rewardDiamonds;
	}

	private void RecalculateMultipier()
	{
		double num = 1.0;
		if (level > 10)
		{
			num += 0.01 * (double)(level - 10);
		}
		num += 0.01 * (double)totalWeaponsUpgraded;
		multiplier = num;
		if (updateMultiplierDelegate != null)
		{
			updateMultiplierDelegate(multiplier, GetMultiplierAsInt());
		}
	}

	public int GetMultiplierAsInt()
	{
		return (int)(multiplier * 100.0 - 100.0);
	}

	public void InitCustomBoss()
	{
		CUSTOM_FACE_PATH = Path.Combine(Application.persistentDataPath, "CustomBoss.png");
		CUSTOM_FACE_PATH_UNCROP = Path.Combine(Application.persistentDataPath, "CustomBossUncrop.png");
		customBossFaceSize = 256;
		customBossFace = null;
	}

	public void SetCustomBossName(string iBossName)
	{
		customBossName = iBossName;
	}

	public void SetCustomBossCostume(BossID iBossID)
	{
		customBossCostume = iBossID;
	}

	public void SetCustomFace(Texture2D iBossFace)
	{
		customBossFace = iBossFace;
	}
}
