using System.Collections.Generic;
using MiniJSON;
using UnityEngine;

public class ServerVars : MonoBehaviour
{
	public bool canCutLimbsAndBulletHoles;

	public float bossWeaponPartDropChance;

	public float bossWeaponPartDropChanceMax;

	public float boosDefaultHP;

	public float freeCoinTaskRewardAmount;

	public float checkOutGameClickRewardAmount;

	public float checkOutVideoReward;

	public int defaultCoinsOnGround;

	public int defaultDiamondsOnGround;

	public int initialBoostWeaponsUnlocked;

	public float initialBoostRate;

	public float speedUpCostDiamondRatio;

	public float diamondToCoinRatio;

	public float diamondToHeartRatio;

	public float joeBadgeDiamondCost;

	public float joeBadgeDiamondWeight;

	public float getUniqueWeaponNowSpeedUpCostRatio;

	public int rankUpDiamondReward;

	public float highChanceScratchedPartWeight;

	public int highChanceScratchMaxCount;

	public int highChanceScratchRechargeCount;

	public bool canShowStartUpAds;

	public bool canShowBossDeathVideo;

	public bool canDoTapjoyDirectPlay;

	public bool canDoFlurryVideo;

	public int levelToStartShowingAds;

	public int levelToStartShowingGHAds;

	public float instantBattleHP;

	public float instantBattleDiamonds;

	public float instantBattleBonusDiamonds;

	public bool enableKiipForAndroid;

	public int[] IAPAmount;

	public int[] scratchCardCosts;

	public string latestVersion;

	public int syncPlayerModelWait;

	public int maxPlayerLevel;

	public bool enableEveryPlay;

	public bool isInReview;

	public int minLevelToShowBlood;

	public int videoMaxPerCycle = 5;

	public int videoCycleMins = 10;

	public int diamondsPerVideo = 5;

	public float bossDeathAdsChance = 0.25f;

	public float bossDeathAdsChanceForVeryCheap = 0.5f;

	public float kiipChance = 0.1f;

	private void Start()
	{
		WebModel.instance.SyncServerVars(SyncServerVarsSuccessfulHander, SyncServerVarsFailedfulHander);
	}

	private void SyncServerVarsSuccessfulHander(Dictionary<string, object> iResult, object iSenderID)
	{
		if (GameModel.isTestMode)
		{
			Debug.Log("GH: SyncServerVarsSuccessfulHander:" + Json.Serialize(iResult));
		}
		LoadFromJSON(Json.Serialize(iResult), iNeedToLoadDefault: false);
		GameModel.instance.saveModel.SetNeedToSaveServerVars();
	}

	private void SyncServerVarsFailedfulHander(string iErrorCode, string iErrorMessage, Dictionary<string, object> iResult, object iSenderID)
	{
		Debug.LogError("GH: SyncServerVarsFailedfulHander(" + iErrorCode + ")" + iErrorMessage);
	}

	public void LoadFromJSON(string iJSONString, bool iNeedToLoadDefault)
	{
		if (iNeedToLoadDefault)
		{
			canCutLimbsAndBulletHoles = true;
			bossWeaponPartDropChance = 0.05f;
			bossWeaponPartDropChanceMax = 0.35f;
			boosDefaultHP = 200f;
			freeCoinTaskRewardAmount = 500f;
			checkOutGameClickRewardAmount = 200f;
			checkOutVideoReward = 200f;
			defaultCoinsOnGround = 10;
			defaultDiamondsOnGround = 10;
			initialBoostWeaponsUnlocked = 7;
			initialBoostRate = 2f;
			speedUpCostDiamondRatio = 0.2f;
			diamondToCoinRatio = 25f;
			diamondToHeartRatio = 0.4f;
			joeBadgeDiamondCost = 500f;
			joeBadgeDiamondWeight = 250f;
			getUniqueWeaponNowSpeedUpCostRatio = 0.3f;
			rankUpDiamondReward = 40;
			highChanceScratchedPartWeight = 3f;
			highChanceScratchMaxCount = 20;
			highChanceScratchRechargeCount = 3;
			canShowStartUpAds = false;
			canShowBossDeathVideo = true;
			canDoTapjoyDirectPlay = true;
			canDoFlurryVideo = true;
			levelToStartShowingAds = 9;
			levelToStartShowingGHAds = 7;
			bossDeathAdsChance = 0.25f;
			bossDeathAdsChanceForVeryCheap = 0.5f;
			kiipChance = 0.1f;
			instantBattleHP = 400f;
			instantBattleBonusDiamonds = 10f;
			instantBattleDiamonds = 10f;
			enableKiipForAndroid = false;
			IAPAmount = new int[GHConst.IAP_TYPE_COUNT];
			IAPAmount[0] = 5000;
			IAPAmount[1] = 14000;
			IAPAmount[2] = 30000;
			IAPAmount[3] = 82000;
			IAPAmount[4] = 180000;
			IAPAmount[5] = 450000;
			IAPAmount[6] = 220;
			IAPAmount[7] = 580;
			IAPAmount[8] = 1210;
			IAPAmount[9] = 3200;
			IAPAmount[10] = 6600;
			IAPAmount[11] = 15500;
			scratchCardCosts = new int[9];
			scratchCardCosts[0] = 29;
			scratchCardCosts[1] = 0;
			scratchCardCosts[2] = 0;
			scratchCardCosts[3] = 39;
			scratchCardCosts[4] = 59;
			scratchCardCosts[5] = 79;
			scratchCardCosts[6] = 99;
			scratchCardCosts[7] = 199;
			scratchCardCosts[8] = 399;
			latestVersion = GameModel.appVersion;
			syncPlayerModelWait = 30;
			maxPlayerLevel = 100;
			enableEveryPlay = true;
			isInReview = true;
			minLevelToShowBlood = 5;
			videoMaxPerCycle = 5;
			videoCycleMins = 10;
			diamondsPerVideo = 5;
		}
		if (iJSONString == null || !(Json.Deserialize(iJSONString) is Dictionary<string, object> dictionary))
		{
			return;
		}
		Debug.Log("jsonDict:" + iJSONString);
		if (dictionary.ContainsKey("canCutLimbsAndBulletHoles"))
		{
			canCutLimbsAndBulletHoles = GHTool.GetBoolFromDict("canCutLimbsAndBulletHoles", dictionary);
		}
		if (dictionary.ContainsKey("bossWeaponPartDropChance"))
		{
			bossWeaponPartDropChance = GHTool.GetFloatFromDict("bossWeaponPartDropChance", dictionary);
		}
		if (dictionary.ContainsKey("bossWeaponPartDropChanceMax"))
		{
			bossWeaponPartDropChanceMax = GHTool.GetFloatFromDict("bossWeaponPartDropChanceMax", dictionary);
		}
		if (dictionary.ContainsKey("boosDefaultHP"))
		{
			boosDefaultHP = GHTool.GetFloatFromDict("boosDefaultHP", dictionary);
		}
		if (dictionary.ContainsKey("freeCoinTaskRewardAmount"))
		{
			freeCoinTaskRewardAmount = GHTool.GetFloatFromDict("freeCoinTaskRewardAmount", dictionary);
		}
		if (dictionary.ContainsKey("checkOutGameClickRewardAmount"))
		{
			checkOutGameClickRewardAmount = GHTool.GetFloatFromDict("checkOutGameClickRewardAmount", dictionary);
		}
		if (dictionary.ContainsKey("checkOutVideoReward"))
		{
			checkOutVideoReward = GHTool.GetFloatFromDict("checkOutVideoReward", dictionary);
		}
		if (dictionary.ContainsKey("defaultCoinsOnGround"))
		{
			defaultCoinsOnGround = GHTool.GetIntFromDict("defaultCoinsOnGround", dictionary);
		}
		if (dictionary.ContainsKey("defaultDiamondsOnGround"))
		{
			defaultDiamondsOnGround = GHTool.GetIntFromDict("defaultDiamondsOnGround", dictionary);
		}
		if (dictionary.ContainsKey("initialBoostWeaponsUnlocked"))
		{
			initialBoostWeaponsUnlocked = GHTool.GetIntFromDict("initialBoostWeaponsUnlocked", dictionary);
		}
		if (dictionary.ContainsKey("initialBoostRate"))
		{
			initialBoostRate = GHTool.GetFloatFromDict("initialBoostRate", dictionary);
		}
		if (dictionary.ContainsKey("speedUpCostDiamondRatio"))
		{
			speedUpCostDiamondRatio = GHTool.GetFloatFromDict("speedUpCostDiamondRatio", dictionary);
		}
		if (dictionary.ContainsKey("diamondToCoinRatio"))
		{
			diamondToCoinRatio = GHTool.GetFloatFromDict("diamondToCoinRatio", dictionary);
		}
		if (dictionary.ContainsKey("joeBadgeDiamondCost"))
		{
			joeBadgeDiamondCost = GHTool.GetFloatFromDict("joeBadgeDiamondCost", dictionary);
		}
		if (dictionary.ContainsKey("joeBadgeDiamondWeight"))
		{
			joeBadgeDiamondWeight = GHTool.GetFloatFromDict("joeBadgeDiamondWeight", dictionary);
		}
		if (dictionary.ContainsKey("getUniqueWeaponNowSpeedUpCostRatio"))
		{
			getUniqueWeaponNowSpeedUpCostRatio = GHTool.GetFloatFromDict("getUniqueWeaponNowSpeedUpCostRatio", dictionary);
		}
		if (dictionary.ContainsKey("rankUpDiamondReward"))
		{
			rankUpDiamondReward = GHTool.GetIntFromDict("rankUpDiamondReward", dictionary);
		}
		if (dictionary.ContainsKey("highChanceScratchedPartWeight"))
		{
			highChanceScratchedPartWeight = GHTool.GetFloatFromDict("highChanceScratchedPartWeight", dictionary);
		}
		if (dictionary.ContainsKey("highChanceScratchMaxCount"))
		{
			highChanceScratchMaxCount = GHTool.GetIntFromDict("highChanceScratchMaxCount", dictionary);
		}
		if (dictionary.ContainsKey("highChanceScratchRechargeCount"))
		{
			highChanceScratchRechargeCount = GHTool.GetIntFromDict("highChanceScratchRechargeCount", dictionary);
		}
		if (dictionary.ContainsKey("diamondToHeartRatio"))
		{
			diamondToHeartRatio = GHTool.GetFloatFromDict("diamondToHeartRatio", dictionary);
		}
		if (dictionary.ContainsKey("canShowStartUpAds"))
		{
			canShowStartUpAds = GHTool.GetBoolFromDict("canShowStartUpAds", dictionary);
		}
		if (dictionary.ContainsKey("canShowBossDeathVideo"))
		{
			canShowBossDeathVideo = GHTool.GetBoolFromDict("canShowBossDeathVideo", dictionary);
		}
		if (dictionary.ContainsKey("canDoTapjoyDirectPlay"))
		{
			canDoTapjoyDirectPlay = GHTool.GetBoolFromDict("canDoTapjoyDirectPlay", dictionary);
		}
		if (dictionary.ContainsKey("canDoFlurryVideo"))
		{
			canDoFlurryVideo = GHTool.GetBoolFromDict("canDoFlurryVideo", dictionary);
		}
		if (dictionary.ContainsKey("levelToStartShowingAds"))
		{
			levelToStartShowingAds = GHTool.GetIntFromDict("levelToStartShowingAds", dictionary);
		}
		if (dictionary.ContainsKey("levelToStartShowingGHAds"))
		{
			levelToStartShowingGHAds = GHTool.GetIntFromDict("levelToStartShowingGHAds", dictionary);
		}
		if (dictionary.ContainsKey("bossDeathAdsChance"))
		{
			bossDeathAdsChance = GHTool.GetFloatFromDict("bossDeathAdsChance", dictionary);
		}
		if (dictionary.ContainsKey("bossDeathAdsChanceForVeryCheap"))
		{
			bossDeathAdsChanceForVeryCheap = GHTool.GetFloatFromDict("bossDeathAdsChanceForVeryCheap", dictionary);
		}
		if (dictionary.ContainsKey("kiipChance"))
		{
			kiipChance = GHTool.GetFloatFromDict("kiipChance", dictionary);
		}
		if (dictionary.ContainsKey("instantBattleHP"))
		{
			instantBattleHP = GHTool.GetIntFromDict("instantBattleHP", dictionary);
		}
		if (dictionary.ContainsKey("instantBattleBonusDiamonds"))
		{
			instantBattleBonusDiamonds = GHTool.GetIntFromDict("instantBattleBonusDiamonds", dictionary);
		}
		if (dictionary.ContainsKey("instantBattleDiamonds"))
		{
			instantBattleDiamonds = GHTool.GetIntFromDict("instantBattleDiamonds", dictionary);
		}
		if (dictionary.ContainsKey("enableKiipForAndroid"))
		{
			enableKiipForAndroid = GHTool.GetBoolFromDict("enableKiipForAndroid", dictionary);
		}
		if (dictionary.ContainsKey("IAPAmount"))
		{
			List<object> iList = dictionary["IAPAmount"] as List<object>;
			List<int> list = GHTool.ConvertToIntList(iList);
			IAPAmount = list.ToArray();
		}
		for (int i = 0; i <= 11; i++)
		{
			string text = "coins" + (i + 1);
			if (i >= 6)
			{
				text = "diamonds" + (i - 5);
			}
			if (dictionary.ContainsKey(text))
			{
				IAPAmount[i] = GHTool.GetIntFromDict(text, dictionary);
			}
		}
		if (dictionary.ContainsKey("scratchCardCosts"))
		{
			List<object> iList2 = dictionary["scratchCardCosts"] as List<object>;
			List<int> list2 = GHTool.ConvertToIntList(iList2);
			scratchCardCosts = list2.ToArray();
		}
		if (dictionary.ContainsKey("latestVersion"))
		{
			latestVersion = GHTool.GetStringFromDict("latestVersion", dictionary);
		}
		if (dictionary.ContainsKey("syncPlayerModelWait"))
		{
			syncPlayerModelWait = GHTool.GetIntFromDict("syncPlayerModelWait", dictionary);
		}
		if (dictionary.ContainsKey("maxPlayerLevel"))
		{
			maxPlayerLevel = GHTool.GetIntFromDict("maxPlayerLevel", dictionary);
		}
		if (dictionary.ContainsKey("enableEveryPlay"))
		{
			enableEveryPlay = GHTool.GetBoolFromDict("enableEveryPlay", dictionary);
		}
		if (dictionary.ContainsKey("isInReview"))
		{
			isInReview = GHTool.GetBoolFromDict("isInReview", dictionary);
		}
		if (dictionary.ContainsKey("minLevelToShowBlood"))
		{
			minLevelToShowBlood = GHTool.GetIntFromDict("minLevelToShowBlood", dictionary);
		}
		if (dictionary.ContainsKey("videoMaxPerCycle"))
		{
			videoMaxPerCycle = GHTool.GetIntFromDict("videoMaxPerCycle", dictionary);
		}
		if (dictionary.ContainsKey("videoCycleMins"))
		{
			videoCycleMins = GHTool.GetIntFromDict("videoCycleMins", dictionary);
		}
		if (dictionary.ContainsKey("diamondsPerVideo"))
		{
			diamondsPerVideo = GHTool.GetIntFromDict("diamondsPerVideo", dictionary);
		}
	}

	public string GetJSONString()
	{
		Dictionary<string, object> dictionary = new Dictionary<string, object>();
		dictionary["canCutLimbsAndBulletHoles"] = canCutLimbsAndBulletHoles;
		dictionary["bossWeaponPartDropChance"] = bossWeaponPartDropChance;
		dictionary["bossWeaponPartDropChanceMax"] = bossWeaponPartDropChanceMax;
		dictionary["boosDefaultHP"] = boosDefaultHP;
		dictionary["freeCoinTaskRewardAmount"] = freeCoinTaskRewardAmount;
		dictionary["checkOutGameClickRewardAmount"] = checkOutGameClickRewardAmount;
		dictionary["checkOutVideoReward"] = checkOutVideoReward;
		dictionary["defaultCoinsOnGround"] = defaultCoinsOnGround;
		dictionary["defaultDiamondsOnGround"] = defaultDiamondsOnGround;
		dictionary["initialBoostWeaponsUnlocked"] = initialBoostWeaponsUnlocked;
		dictionary["initialBoostRate"] = initialBoostRate;
		dictionary["speedUpCostDiamondRatio"] = speedUpCostDiamondRatio;
		dictionary["diamondToCoinRatio"] = diamondToCoinRatio;
		dictionary["diamondToHeartRatio"] = diamondToHeartRatio;
		dictionary["joeBadgeDiamondCost"] = joeBadgeDiamondCost;
		dictionary["joeBadgeDiamondWeight"] = joeBadgeDiamondWeight;
		dictionary["getUniqueWeaponNowSpeedUpCostRatio"] = getUniqueWeaponNowSpeedUpCostRatio;
		dictionary["rankUpDiamondReward"] = rankUpDiamondReward;
		dictionary["highChanceScratchedPartWeight"] = highChanceScratchedPartWeight;
		dictionary["highChanceScratchMaxCount"] = highChanceScratchMaxCount;
		dictionary["highChanceScratchRechargeCount"] = highChanceScratchRechargeCount;
		dictionary["canShowStartUpAds"] = canShowStartUpAds;
		dictionary["canShowBossDeathVideo"] = canShowBossDeathVideo;
		dictionary["canDoTapjoyDirectPlay"] = canDoTapjoyDirectPlay;
		dictionary["canDoFlurryVideo"] = canDoFlurryVideo;
		dictionary["levelToStartShowingAds"] = levelToStartShowingAds;
		dictionary["levelToStartShowingGHAds"] = levelToStartShowingGHAds;
		dictionary["bossDeathAdsChance"] = bossDeathAdsChance;
		dictionary["bossDeathAdsChanceForVeryCheap"] = bossDeathAdsChanceForVeryCheap;
		dictionary["kiipChance"] = kiipChance;
		dictionary["instantBattleHP"] = instantBattleHP;
		dictionary["instantBattleBonusDiamonds"] = instantBattleBonusDiamonds;
		dictionary["instantBattleDiamonds"] = instantBattleDiamonds;
		dictionary["enableKiipForAndroid"] = enableKiipForAndroid;
		dictionary["IAPAmount"] = IAPAmount;
		dictionary["scratchCardCosts"] = scratchCardCosts;
		dictionary["isInReview"] = isInReview;
		dictionary["minLevelToShowBlood"] = minLevelToShowBlood;
		dictionary["videoMaxPerCycle"] = videoMaxPerCycle;
		dictionary["diamondsPerVideo"] = diamondsPerVideo;
		dictionary["videoCycleMins"] = videoCycleMins;
		dictionary["latestVersion"] = latestVersion;
		dictionary["syncPlayerModelWait"] = syncPlayerModelWait;
		dictionary["maxPlayerLevel"] = maxPlayerLevel;
		dictionary["enableEveryPlay"] = enableEveryPlay;
		return Json.Serialize(dictionary);
	}
}
