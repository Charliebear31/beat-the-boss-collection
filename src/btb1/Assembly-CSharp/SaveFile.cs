using System;

[Serializable]
public class SaveFile
{
	public DateTime gHAdsStartTime;

	public DateTime gHAdsEndTime;

	public GHAds gHAds = GHAds.KTB2;

	public int gHAdsMaxShowCount = 5;

	public int gHAdsShowCountLeft = 5;

	public string gHAdsMessage = "Kick the Boss 2 is available!";

	public string adsLink = "https://play.google.com/store/apps/details?id=com.gamehivecorp.kicktheboss2";

	public bool isOfficeJerkAvailable;

	public int shownTimesBoss2Ads;

	public int currentNotEnoughCoinThreshold = 3;

	public int saveCount;

	public TimeSpan firstIAPPurchaseTime;

	public StoreItem firstIAPItem;

	public string IMEI_ID;

	public bool isTestUser;

	public bool needToRewardFreeCoinTaskOnStartUp;

	public int lastFreeCoinTask = -1;

	public int maxDailyFreeCoinAdsCount = 5;

	public float playHavenFreeCoinWaitTime = 6f;

	public string latestVersion;

	public string updateTimeStamp = "2012/06/19 08:26";

	public float deathAdsPercentage = 0.15f;

	public bool deathAdsShowOnFirstDay;

	public float deathAdsWait = 1f;

	public float deathAdsPercentageChartBoost = 0.5f;

	public float deathAdsPercentagePlayHaven = 0.5f;

	public float deathAdsPercentageGameHive;

	public float freeCoinsAdsFlurry;

	public float freeCoinsAdsFlurryVideo;

	public float freeCoinsAdsTapjoy;

	public float freeCoinsAdsChartBoost;

	public float freeCoinsAdsPlayHaven;

	public float freeCoinsAdsAarki;

	public float freeCoinsAdsSponsorPay = 1f;

	public float freeDiamondsAdsFlurry;

	public float freeDiamondsAdsFlurryVideo = 0.5f;

	public float freeDiamondsAdsTapjoy = 0.5f;

	public float freeDiamondsAdsChartBoost;

	public float freeDiamondsAdsPlayHaven;

	public float freeDiamondsAdsAarki;

	public float flurryVideoRewardCoins = 150f;

	public float dailyRewardCoinBase = 500f;

	public float dailyRewardCoinIncrement = 100f;

	public float playHavenClickCoinReward = 300f;

	public float chartBoostClickCoinReward = 500f;

	public float flurryVideoRewardDiamonds = 1f;

	public bool enabledAarki;

	public bool enabledFlurry = true;

	public bool enabledTapjoy = true;

	public bool enabledChartboost = true;

	public DateTime salesBeginTime;

	public DateTime salesEndTime;

	public int minWeaponOnSaleCount;

	public float masterOnSalePercentage = 50f;

	public int[] onSaleItemType;

	public int[] onSaleItemIndex;

	public float[] onSaleItemPercentage;

	public int deathAdsGameHiveStoreItem = 16;

	public float hoursToShowAnnouncement = 3f;

	public int dieCountToShowDiamond = 7;

	public int firstDiamondReward = 50;

	public bool[] newUnlockedWeapons = new bool[GHConst.WEAPON_COUNT];

	public bool[] newUnlockedStoreItems = new bool[GHConst.STORE_ITEM_COUNT];

	public bool canShowDiamonds;

	public bool showDiamondIAP4 = true;

	public int freeDiamondPressCount;

	public DateTime lastServerCheckedTime;

	public int tapJoyComShownCount;

	public int maxTapJoyComShowCount = 2;

	public bool previousWeaponButtonOn = true;

	public bool doUnrealisticOuch = true;

	public bool doUnrealisticOuchFemale = true;

	public float coins = 800f;

	public float diamonds;

	public CostumeType lastUsedCostume;

	public Office lastUsedOffice;

	public int[] storePurchaseCount;

	public int firstPurchaseAlertShowCount;

	public bool hasShownPurchaseAlertToday;

	public bool alreadyShowedOneBuddyDeadTask;

	public bool alreadyShowedOneBossDeadTask;

	public DateTime saleTimeBegin = DateTime.MinValue;

	public int[] tutorialSave;

	public bool isInTutorialSequence = true;

	public DateTime lastDailyRewardDate;

	public DateTime lastPlayedTime = DateTime.MinValue;

	public int playedConsectiveDays;

	public int canViewAdsCount = GHConst.MAX_VIEW_ADS_COUNT;

	public int canViewDeadAdsCount = GHConst.MAX_VIEW_ADS_COUNT;

	public WeaponType currentWeapon = WeaponType.None;

	public int[] weaponLevels;

	public string[] mostRecentWeapons;

	public bool[] favWeapons;

	public WeaponCategory currentWeaponCategory;

	public StoreCategory currentStoreCategory = StoreCategory.Boss;

	public string appVersion = "1.0";

	public int reviveCount = 2;

	public string GH_UDID = string.Empty;

	public float volume = 1f;

	public float buddyVoice = 1f;

	public float bossVoice = 1f;

	public bool messageOn = true;

	public bool hintOn = true;

	public bool showFavBar;

	public int playerLanguage;

	public int[] freeCoinsTasksShownCount;

	public string[] savedIAPName = new string[GHConst.IAP_ITEM_COUNT];

	public string[] savedIAPDescription = new string[GHConst.IAP_ITEM_COUNT];

	public string[] savedIAPPrice = new string[GHConst.IAP_ITEM_COUNT];

	public int[] buddyDieCount;

	public float totalCoinsEarnt;

	public DateTime installedTime;

	public TimeSpan timeElapsed;

	public int weaponsUpgraded;

	public int weaponsBought = 1;

	public int IAP_Count;

	public float IAP_Amount;

	public float coinsEarnt_IAP;

	public float coinsEarnt_Ads;

	public float coinsEarnt_OfferWall;

	public float coinsEarnt_DailyReward;

	public float coinsEarnt_FreeCoinsTask;

	public int revivesUsed;

	public int totalDieCount;

	public int totalRoomOwned = 1;

	public int freeCoinPressCount;

	public int totalBossOwned = 1;

	public byte[] lastIAPReceipt;

	public string lastIAPProductID;

	public int coinsEarnt_Tapjoy;

	public void Save(string saveFileName)
	{
		SaveLoad.WriteSaveFile(saveFileName, this);
	}

	public void Save()
	{
		saveCount++;
		Save(GameController.instance.GetSaveFileName(saveCount));
	}

	public void SaveBackUp()
	{
		Save(appVersion + "_KICK_THE_BOSS_SAVE_");
	}
}
