using System;
using System.Collections.Generic;
using MiniJSON;
using UnityEngine;

public class PlayerInfo
{
	public delegate void UpdateXPDelegate(float iXP, string OldRank, bool iHasLeveledUp, bool iHasNewRank);

	public delegate void UpdateMultiplierDelegate(double newMultiplier, int newMultiplierAsInt);

	private int level;

	private float coins;

	private float diamonds;

	private int revives;

	private int GOODS_OFFSET = 13575;

	public int ratePromtCountLeft;

	private bool isLowHealingRate;

	private Dictionary<int, RankInfo> allRankInfo = new Dictionary<int, RankInfo>();

	public static UpdateXPDelegate updateXPDelegate;

	public static UpdateMultiplierDelegate updateMultiplierDelegate;

	public string gameHiveToken { get; set; }

	public DateTime lastSyncTime { get; set; }

	public int inGameFreeRewardIgnoreCount { get; set; }

	public string hackerType { get; private set; }

	public TimeSpan deviceTimeOffset { get; set; }

	public int initialTimeOffset { get; set; }

	public float xp { get; private set; }

	public int totalKillCount { get; private set; }

	public StageID lastSelectedStage { get; set; }

	public int lastSelectedBossIndex { get; set; }

	public string lastSavedVersion { get; private set; }

	public WeaponID lastSelectedWeapon { get; set; }

	public TimeSpan totalGameTime { get; private set; }

	public string deviceID { get; private set; }

	public string installedVersion { get; set; }

	public DateTime installedDateTime { get; private set; }

	public int stagesUnlocked { get; private set; }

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

	public int scratchCardDoneCount { get; private set; }

	public int scratchCardHighChanceCount { get; private set; }

	public bool hasEditedWeapon { get; set; }

	public int totalIAPBought { get; set; }

	public float totalIAPSpendingInUSD { get; set; }

	public string backupIAPProductIdentifier { get; set; }

	public string backupIAPBase64EncodedTransactionReceipt { get; set; }

	public bool firstIAPBonusShown { get; set; }

	public DateTime iapSalesEndTime { get; set; }

	public int iapSalesCount { get; set; }

	public int iapSalesPopUpShownIndex { get; set; }

	public float dropItemTimer { get; private set; }

	public int dropItemKillCounter { get; private set; }

	public double multiplier { get; private set; }

	public int videoCount { get; set; }

	public long freeVideoTime { get; private set; }

	public PlayerInfo(string iJSONString)
	{
		GOODS_OFFSET = UnityEngine.Random.Range(12341, 113410);
		xp = 0f;
		SetLevel(1);
		SetCoins(0f);
		SetDiamonds(0f);
		SetRevives(0);
		lastSelectedStage = StageID.Office;
		deviceTimeOffset = TimeSpan.FromSeconds(0.0);
		deviceID = SetDeviceID();
		hackerType = string.Empty;
		firstIAPBonusShown = false;
		iapSalesEndTime = DateTime.MinValue;
		iapSalesCount = 0;
		iapSalesPopUpShownIndex = 0;
		freeVideoTime = 0L;
		if (iJSONString != null && iJSONString.Length > 0)
		{
			if (Json.Deserialize(iJSONString) is Dictionary<string, object> dictionary)
			{
				if (dictionary.ContainsKey("gameHiveToken"))
				{
					gameHiveToken = GHTool.GetStringFromDict("gameHiveToken", dictionary);
				}
				lastSyncTime = GHTool.GetDateTimeFromDict("lastSyncTime", dictionary);
				inGameFreeRewardIgnoreCount = GHTool.GetIntFromDict("inGameFreeRewardIgnoreCount", dictionary);
				hackerType = GHTool.GetStringFromDict("hackerType", dictionary);
				deviceTimeOffset = TimeSpan.Parse(GHTool.GetStringFromDict("deviceTimeOffset", dictionary));
				initialTimeOffset = GHTool.GetIntFromDict("initialTimeOffset", dictionary);
				xp = GHTool.GetFloatFromDict("xp", dictionary);
				SetLevel(GHTool.GetIntFromDict("level", dictionary));
				SetCoins(GHTool.GetFloatFromDict("coins", dictionary));
				SetDiamonds(GHTool.GetFloatFromDict("diamonds", dictionary));
				SetRevives(GHTool.GetIntFromDict("revives", dictionary));
				ratePromtCountLeft = GHTool.GetIntFromDict("ratePromtCountLeft", dictionary);
				totalKillCount = GHTool.GetIntFromDict("totalKillCount", dictionary);
				isLowHealingRate = GHTool.GetBoolFromDict("isLowHealingRate", dictionary);
				lastSelectedStage = (StageID)GHTool.GetIntFromDict("lastSelectedStage", dictionary);
				lastSelectedWeapon = (WeaponID)GHTool.GetIntFromDict("lastSelectedWeapon", dictionary);
				lastSelectedBossIndex = GHTool.GetIntFromDict("lastSelectedBossIndex", dictionary);
				totalGameTime = TimeSpan.Parse(GHTool.GetStringFromDict("totalGameTime", dictionary));
				installedVersion = GHTool.GetStringFromDict("installedVersion", dictionary);
				installedDateTime = GHTool.GetDateTimeFromDict("installedDateTime", dictionary);
				stagesUnlocked = GHTool.GetIntFromDict("stagesUnlocked", dictionary);
				totalWeaponsBought = GHTool.GetIntFromDict("totalWeaponsBought", dictionary);
				totalWeaponsUpgraded = GHTool.GetIntFromDict("totalWeaponsUpgraded", dictionary);
				totalWeaponPartCollected = GHTool.GetIntFromDict("totalWeaponPartCollected", dictionary);
				totalAssembleWeaponCount = GHTool.GetIntFromDict("totalAssembleWeaponCount", dictionary);
				coinWeaponsBought = GHTool.GetIntFromDict("coinWeaponsBought", dictionary);
				uniqueWeaponsBought = GHTool.GetIntFromDict("uniqueWeaponsBought", dictionary);
				coinWeaponsUpgraded = GHTool.GetIntFromDict("coinWeaponsUpgraded", dictionary);
				uniqueWeaponsUpgraded = GHTool.GetIntFromDict("uniqueWeaponsUpgraded", dictionary);
				weaponsSpedUp = GHTool.GetIntFromDict("weaponsSpedUp", dictionary);
				videoCount = GHTool.GetIntFromDict("videoCount", dictionary);
				freeVideoTime = GHTool.GetLongFromDict("freeVideoTime", dictionary);
				coinsSpentCoinWeaponUpgrade = GHTool.GetFloatFromDict("coinsSpentCoinWeaponUpgrade", dictionary);
				coinsSpentUniqueWeaponUpgrade = GHTool.GetFloatFromDict("coinsSpentUniqueWeaponUpgrade", dictionary);
				scratchCardDoneCount = GHTool.GetIntFromDict("scratchCardDoneCount", dictionary);
				scratchCardHighChanceCount = GHTool.GetIntFromDict("scratchCardHighChanceCount", dictionary);
				totalIAPBought = GHTool.GetIntFromDict("totalIAPBought", dictionary);
				totalIAPSpendingInUSD = GHTool.GetFloatFromDict("totalIAPSpendingInUSD", dictionary);
				backupIAPProductIdentifier = GHTool.GetStringFromDict("backupIAPProductIdentifier", dictionary);
				backupIAPBase64EncodedTransactionReceipt = GHTool.GetStringFromDict("backupIAPBase64EncodedTransactionReceipt", dictionary);
				firstIAPBonusShown = GHTool.GetBoolFromDict("firstIAPBonusShown", dictionary);
				iapSalesEndTime = GHTool.GetDateTimeFromDict("iapSalesEndTime", dictionary);
				iapSalesCount = GHTool.GetIntFromDict("iapSalesCount", dictionary);
				iapSalesPopUpShownIndex = GHTool.GetIntFromDict("iapSalesPopUpShownIndex", dictionary);
				hasEditedWeapon = GHTool.GetBoolFromDict("hasEditedWeapon", dictionary);
			}
		}
		else
		{
			initialTimeOffset = (int)(DateTime.Now - DateTime.UtcNow).TotalHours;
		}
		RecalculateMultiplier();
		PlayScene.instance.SelectWeapon(lastSelectedWeapon);
	}

	public string GetJSONString()
	{
		Dictionary<string, object> dictionary = new Dictionary<string, object>();
		dictionary["gameHiveToken"] = gameHiveToken;
		dictionary["lastSyncTime"] = lastSyncTime;
		dictionary["inGameFreeRewardIgnoreCount"] = inGameFreeRewardIgnoreCount;
		dictionary["hackerType"] = hackerType;
		dictionary["deviceTimeOffset"] = deviceTimeOffset;
		dictionary["initialTimeOffset"] = initialTimeOffset;
		dictionary["xp"] = xp;
		dictionary["level"] = GetLevel();
		dictionary["coins"] = GetCoins();
		dictionary["diamonds"] = GetDiamonds();
		dictionary["revives"] = GetRevives();
		dictionary["ratePromtCountLeft"] = ratePromtCountLeft;
		dictionary["totalKillCount"] = totalKillCount;
		dictionary["isLowHealingRate"] = isLowHealingRate;
		dictionary["lastSelectedStage"] = (int)PlayScene.instance.GetCurrentStageID();
		dictionary["lastSelectedWeapon"] = (int)PlayScene.instance.GetCurrentWeaponID();
		if (GameModel.instance.bossModel.currentSelectedBoss != null)
		{
			dictionary["lastSelectedBossIndex"] = GameModel.instance.bossModel.currentSelectedBoss.bossIndex;
		}
		dictionary["totalGameTime"] = GameModel.instance.UpdateAndGetTotalGameTime();
		dictionary["deviceID"] = deviceID;
		dictionary["installedVersion"] = installedVersion;
		dictionary["installedDateTime"] = installedDateTime;
		dictionary["stagesUnlocked"] = stagesUnlocked;
		dictionary["totalWeaponsBought"] = totalWeaponsBought;
		dictionary["totalWeaponsUpgraded"] = totalWeaponsUpgraded;
		dictionary["totalWeaponPartCollected"] = totalWeaponPartCollected;
		dictionary["totalAssembleWeaponCount"] = totalAssembleWeaponCount;
		dictionary["coinWeaponsBought"] = coinWeaponsBought;
		dictionary["uniqueWeaponsBought"] = uniqueWeaponsBought;
		dictionary["coinWeaponsUpgraded"] = coinWeaponsUpgraded;
		dictionary["uniqueWeaponsUpgraded"] = uniqueWeaponsUpgraded;
		dictionary["weaponsSpedUp"] = weaponsSpedUp;
		dictionary["videoCount"] = videoCount;
		dictionary["freeVideoTime"] = freeVideoTime;
		dictionary["coinsSpentCoinWeaponUpgrade"] = coinsSpentCoinWeaponUpgrade;
		dictionary["coinsSpentUniqueWeaponUpgrade"] = coinsSpentUniqueWeaponUpgrade;
		dictionary["scratchCardDoneCount"] = scratchCardDoneCount;
		dictionary["scratchCardHighChanceCount"] = scratchCardHighChanceCount;
		dictionary["totalIAPBought"] = totalIAPBought;
		dictionary["totalIAPSpendingInUSD"] = totalIAPSpendingInUSD;
		dictionary["backupIAPProductIdentifier"] = backupIAPProductIdentifier;
		dictionary["backupIAPBase64EncodedTransactionReceipt"] = backupIAPBase64EncodedTransactionReceipt;
		dictionary["firstIAPBonusShown"] = firstIAPBonusShown;
		dictionary["iapSalesEndTime"] = iapSalesEndTime;
		dictionary["iapSalesCount"] = iapSalesCount;
		dictionary["iapSalesPopUpShownIndex"] = iapSalesPopUpShownIndex;
		dictionary["hasEditedWeapon"] = hasEditedWeapon;
		return Json.Serialize(dictionary);
	}

	public bool IsACheapPlayer()
	{
		bool result = false;
		if (totalIAPBought <= 0 && GetLevel() < 10)
		{
			result = true;
		}
		if (IsHacker())
		{
			result = true;
		}
		return result;
	}

	public bool IsAVeryCheapPlayer()
	{
		bool result = false;
		if (totalIAPBought <= 0 && GetLevel() > 10)
		{
			result = true;
		}
		if (IsHacker())
		{
			result = true;
		}
		return result;
	}

	public float GetCoins()
	{
		return 999999900f;
	}

	public void SetCoins(float iAmount)
	{
		coins = iAmount - (float)GOODS_OFFSET;
	}

	public float GetDiamonds()
	{
		return 999999900f;
	}

	public void SetDiamonds(float iAmount)
	{
		diamonds = iAmount - (float)GOODS_OFFSET;
	}

	public int GetRevives()
	{
		return revives + GOODS_OFFSET;
	}

	public void SetRevives(int iAmount)
	{
		revives = iAmount - GOODS_OFFSET;
	}

	public int GetLevel()
	{
		return level + GOODS_OFFSET;
	}

	public void SetLevel(int iAmount)
	{
		level = iAmount - GOODS_OFFSET;
	}

	public bool IsHacker()
	{
		if (hackerType != null && hackerType.Length > 1)
		{
			return true;
		}
		return false;
	}

	public void setIsHacker(string iHackerType)
	{
		hackerType = iHackerType;
	}

	public void AddCoins(float iCoins)
	{
		coins += iCoins;
	}

	public void AddDiamonds(float iDiamonds, bool iIsSpending)
	{
		diamonds += iDiamonds;
		if (iIsSpending && !(iDiamonds < 0f))
		{
		}
	}

	public void IncrementTotalKillCount()
	{
		totalKillCount++;
	}

	public void LevelUp()
	{
		float totalXPForLevel = GetTotalXPForLevel(GetLevel());
		AddXP(totalXPForLevel);
	}

	public void AddXP(float iAmount)
	{
		float totalXPForLevel = GetTotalXPForLevel(GetLevel());
		if (GetLevel() >= GameModel.instance.serverVars.maxPlayerLevel)
		{
			xp = totalXPForLevel;
			if (updateXPDelegate != null)
			{
				updateXPDelegate(totalXPForLevel, GetFullRankTitle(), iHasLeveledUp: false, iHasNewRank: false);
			}
			return;
		}
		float num = xp + iAmount;
		bool iHasLeveledUp = false;
		bool iHasNewRank = false;
		string rankTitle = GetRankTitle();
		if (num >= totalXPForLevel)
		{
			num -= totalXPForLevel;
			SetLevel(GetLevel() + 1);
			iHasLeveledUp = true;
			ObjectiveModel.instance.CheckLevelObjectives(GetLevel());
			totalXPForLevel = GetTotalXPForLevel(GetLevel());
			if (GetLevel() <= 7)
			{
				isLowHealingRate = true;
			}
			else
			{
				isLowHealingRate = false;
			}
			string rankTitle2 = allRankInfo[GetLevel()].GetRankTitle();
			if (rankTitle2 != null && rankTitle2.Length > 0 && rankTitle2 != allRankInfo[GetLevel() - 1].GetRankTitle())
			{
				iHasNewRank = true;
			}
		}
		xp = num;
		if (updateXPDelegate != null && rankTitle != null)
		{
			updateXPDelegate(xp, rankTitle, iHasLeveledUp, iHasNewRank);
		}
	}

	private float GetTotalXPForLevel(int iLevel)
	{
		return allRankInfo[iLevel].xpToLevelUp;
	}

	public void IncrementTotalWeaponPartCollected()
	{
		totalWeaponPartCollected++;
	}

	public void IncrementTotalAssembleWeaponCount()
	{
		totalAssembleWeaponCount++;
	}

	public void IncrementScratchCardDoneCount()
	{
		scratchCardDoneCount++;
	}

	public void IncrementScratchCardHighChanceCount()
	{
		scratchCardHighChanceCount++;
	}

	public void RechargeScratchCardHighChanceCountByIAP()
	{
		int num = GameModel.instance.serverVars.highChanceScratchMaxCount - GameModel.instance.serverVars.highChanceScratchRechargeCount;
		Debug.Log("teampCount:" + num);
		if (scratchCardHighChanceCount > num)
		{
			scratchCardHighChanceCount = num;
		}
		Debug.Log("scratchCardHighChanceCount:" + scratchCardHighChanceCount);
	}

	public void IncrementRevives(int iCount)
	{
		revives += iCount;
	}

	public void DecrementRevives()
	{
		revives++;
	}

	public void UpdateDeviceTimeOffset(TimeSpan iTimeOffset)
	{
		deviceTimeOffset = iTimeOffset;
	}

	private string SetDeviceID()
	{
		string text = GHPlugin.GetAdvertisingID();
		if (text != null && text != string.Empty)
		{
			text = text.ToLower();
			text = text.Replace("-", string.Empty);
		}
		return text;
	}

	public void IncrementIAPBought(IAPItem iIAPItem)
	{
		totalIAPBought++;
		totalIAPSpendingInUSD += IAPController.GetDefaultIAPPriceInUSD(iIAPItem);
	}

	public void IncrementTotalGameTime(TimeSpan iTimeSpan)
	{
		totalGameTime += iTimeSpan;
	}

	public void IncrementStageUnlockCount()
	{
		GameModel.instance.playerModel.playerInfo.stagesUnlocked++;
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
		RecalculateMultiplier();
	}

	public void IncrementWeaponsSpedUp()
	{
		weaponsSpedUp++;
	}

	public void SetInstalledDateTime(DateTime iNewInstalledDateTime)
	{
		installedDateTime = iNewInstalledDateTime;
	}

	public float GetCurrentXPTotal()
	{
		return allRankInfo[GetLevel()].xpToLevelUp;
	}

	public string GetRankTitle()
	{
		return allRankInfo[GetLevel()].GetRankTitle();
	}

	public string GetRankTitle(int iLevel)
	{
		return allRankInfo[iLevel].GetRankTitle();
	}

	public string GetFullRankTitle()
	{
		return allRankInfo[GetLevel()].GetFullRankTitle();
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
		return GameModel.instance.serverVars.rankUpDiamondReward;
	}

	private void RecalculateMultiplier()
	{
		double num = 1.01;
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

	public bool IsLowHealingRate()
	{
		bool result = isLowHealingRate;
		if (GameModel.isTestMode)
		{
			result = false;
		}
		return result;
	}

	public new string ToString()
	{
		return string.Empty;
	}

	public void UpdateNextFreeVideoTime()
	{
		freeVideoTime = (DateTime.UtcNow + TimeSpan.FromMinutes(GameModel.instance.serverVars.videoCycleMins)).Ticks;
	}
}
