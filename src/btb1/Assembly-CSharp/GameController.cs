using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Net.NetworkInformation;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

public class GameController : MonoBehaviour
{
	private static GameController shareInstance;

	public SaveFile saveFile;

	private float autosaveTimer;

	public bool isGameLoaded;

	public GHTool ghTool;

	public Dictionary<CostumeType, int> bossDieCount = new Dictionary<CostumeType, int>();

	public bool isFirstTimePlaying;

	public bool isFirstDayPlaying = true;

	public bool serverVarsLoaded;

	public bool serverVarsChecked;

	private int weaponsUpgraded;

	private int weaponsBought;

	private Dictionary<WeaponType, WeaponInfo> weaponInfo = new Dictionary<WeaponType, WeaponInfo>();

	private WeaponInfo[][] weaponInfoOrder = new WeaponInfo[GHConst.WEAPON_CATEGORY_COUNT][];

	public Language playerLanguage;

	public FontController fontController;

	public HUD hud;

	public GameObject explosionRemainsWall;

	public ForegroundController foregroundController;

	public BossController currentBossRef;

	private string[] mostRecentWeapons;

	private bool[] favWeapons;

	public Dictionary<string, string[]> allBossText = new Dictionary<string, string[]>();

	public Dictionary<int, string[]> allSystemLocalization = new Dictionary<int, string[]>();

	private Dictionary<string, StoreItemRecord> storeItemRecords = new Dictionary<string, StoreItemRecord>();

	private Dictionary<int, ObjRecord[]> objectives = new Dictionary<int, ObjRecord[]>();

	public DateTime lastPlayedTime;

	public SponsorPayScript sponsorPayScript;

	private GameObject russianDoll;

	public bool kiipRewardIsOn;

	public static float alertPanelZ = -7.2f;

	private DateTime lastFocusTime;

	private bool startUpPlacementShown;

	private bool dailyRewardGiven;

	private int rewardCoins;

	private int rewardHearts;

	private int newConsectiveDays;

	private DateTime lastServerVarsCheckedTime;

	public bool isSalesOn;

	public Dictionary<WeaponType, float> OnSaleWeaponPercentage = new Dictionary<WeaponType, float>();

	public Dictionary<StoreItem, float> OnSaleStoreItemPercentage = new Dictionary<StoreItem, float>();

	private bool queryingTapPoints;

	private int tapjoyRewardCoins;

	private bool tapjoyInitialized;

	private float checkingGamesRewardAmount;

	private float currentDiamondReward;

	private float currentCoinReward;

	private string baseGHServerURL = string.Empty;

	private bool isQueryingForCrownBoss;

	private int MAX_PS = 4;

	private int currentPSCount;

	private float minPSDelta = 0.05f;

	private int MAX_REMAIN = 10;

	private int currentRemainCount;

	private float minRemainDelta = 0.3f;

	private HintsRecord[] allHints;

	private int hintCount;

	public int[] freeCoinsTasksShownCount;

	private bool showComeBackTomorrow = true;

	private int currentTask;

	public bool needToCheckTapjoy;

	private bool alreadyShownTapjoyCom;

	private DateTime freeCoinTaskStartTime;

	public GameObject playHavenFreeCoinAdsGO;

	public GameObject playHavenDeathAdsGO;

	public GameObject playHavenUpdateGO;

	public GameObject playHavenGeneralAnnouncementGO;

	public GameObject playHavenAnnouncementAdsGO;

	public IAP_Android iAP_AndroidManager;

	private string playerMacAddress = string.Empty;

	public static GameController instance => shareInstance;

	public float Coins { get; private set; }

	public float Diamonds { get; private set; }

	private int[] storePurchaseCount { get; set; }

	private int[] tutorialSave { get; set; }

	public string GH_UDID { get; set; }

	public float Volume { get; set; }

	public float BossVoice { get; set; }

	public bool MessageOn { get; set; }

	public bool HintOn { get; set; }

	public bool ShowFavBar { get; set; }

	public bool PreviousWeaponButtonOn { get; set; }

	public DeviceType deviceType { get; set; }

	public string bundleVersion { get; set; }

	public int FavInstructionRemain { get; set; }

	public int UpgradeInstructionRemain { get; set; }

	public bool isSuperMode { get; private set; }

	public bool isTestMode { get; private set; }

	public bool addTestWeapons { get; private set; }

	public WeaponType CurrentWeapon { get; set; }

	public WeaponType PreviousWeapon { get; set; }

	public WeaponCategory CurrentWeaponCategory { get; set; }

	public Dictionary<WeaponType, WeaponInfo> WeaponInfo => weaponInfo;

	public bool[] NewUnlockedWeapons { get; set; }

	public bool[] NewUnlockedStoreItems { get; set; }

	public int ReviveCount { get; set; }

	public StoreCategory CurrentStoreCategory { get; set; }

	public Dictionary<string, StoreItemRecord> StoreItemRecords => storeItemRecords;

	public int CurrentObjSet { get; set; }

	private void Awake()
	{
		isSuperMode = false;
		isTestMode = false;
		addTestWeapons = false;
		GHUtility.initAllSoundClips();
		SetDeviceAndBundleType();
		Application.targetFrameRate = 60;
		shareInstance = this;
		loadHints();
		CreateLocalizationDictionary();
		CreateAllWeaponsInfo();
		CreateAllBossText();
		CreateAllObjectivesInfo();
		CreateAllStoreItems();
		LoadGame();
		GetServerURL();
		LoadOnSaleItems(null);
		explosionRemainsWall = GameObject.FindGameObjectWithTag("explosionRemainsWall");
	}

	private IEnumerator CheckLastFreeCoinTask()
	{
		yield return new WaitForSeconds(1.5f);
		if (saveFile.needToRewardFreeCoinTaskOnStartUp)
		{
			saveFile.needToRewardFreeCoinTaskOnStartUp = false;
			freeCoinsTasksShownCount[saveFile.lastFreeCoinTask] = 7;
			ShowFreeCoinTaskRewardPanel(GHConst.FREE_COINS_TASK_AMOUNT_BIG);
		}
	}

	private IEnumerator InitAds()
	{
		yield return new WaitForSeconds(3f);
		FlurryAndroid.onStartSession(GetFlurryAppKey());
		FlurryAndroid.logEvent("UserStartedAppInVersion:" + GHConst.APP_VERSION, isTimed: false);
		if (saveFile.enabledTapjoy)
		{
			InitTapjoy();
		}
		if (saveFile.enabledChartboost)
		{
			ChartBoostAndroid.init(GetChartboostAppKey(), GetChartboostAppSignature());
		}
	}

	private void Start()
	{
		if (!Application.isEditor)
		{
			StartCoroutine(InitAds());
		}
		if (hud == null)
		{
			if (deviceType == DeviceType.iPad)
			{
				hud = GameObject.Find("HUD_IPAD").GetComponent<HUD>();
			}
			else if (deviceType == DeviceType.iPhone)
			{
				hud = GameObject.Find("HUD_IPHONE").GetComponent<HUD>();
			}
			else if (deviceType == DeviceType.Android)
			{
				hud = GameObject.Find("HUD_IPHONE").GetComponent<HUD>();
			}
		}
		autosaveTimer = 180f;
		OnEnterForegroundMethod();
		new MessageRefreshStore();
		StartCoroutine(CheckLastFreeCoinTask());
	}

	private void Update()
	{
		autosaveTimer -= Time.deltaTime;
		if (autosaveTimer < 0f)
		{
			autosaveTimer = 180f;
			saveGame();
		}
		if (instance.isTestMode)
		{
			if (Input.GetKeyDown("1"))
			{
				new MessageSpawnBoss(CostumeType.BossVampireJoe, Vector3.zero);
			}
			if (Input.GetKeyDown("2"))
			{
				new MessageSelectWeapon(WeaponType.GiantPumpkin);
			}
			if (Input.GetKeyDown("3"))
			{
				new MessageSelectWeapon(WeaponType.Skull);
			}
			if (Input.GetKeyDown("4"))
			{
				ShowGHAds(GHAds.KTB2);
			}
			if (Input.GetKeyDown("5"))
			{
				new MessageSelectWeapon(WeaponType.Ghost);
			}
			if (Input.GetKeyDown("6"))
			{
				new MessageSelectWeapon(WeaponType.VampireStake);
			}
			if (Input.GetKeyDown("7"))
			{
				new MessageInsertStoreItem(StoreCategory.Office, StoreItem.OfficeDmitry);
				new MessageSpawnBoss(CostumeType.BossDmitry, GHConst.BOSS_SPAWN_POS);
				IncrementStoreItemPurchaseCount(StoreItem.BossDmitry);
				IncrementStoreItemPurchaseCount(StoreItem.OfficeDmitry);
				new MessageRefreshStore();
			}
			else if (Input.GetKeyDown("9"))
			{
				new MessageInsertStoreItem(StoreCategory.Office, StoreItem.OfficeAmber);
				new MessageInsertStoreItem(StoreCategory.Office, StoreItem.OfficeAmberModern);
				new MessageSpawnBoss(CostumeType.BossAmber, GHConst.BOSS_SPAWN_POS);
				IncrementStoreItemPurchaseCount(StoreItem.BossAmber);
				IncrementStoreItemPurchaseCount(StoreItem.OfficeAmber);
				IncrementStoreItemPurchaseCount(StoreItem.OfficeAmberModern);
				new MessageRefreshStore();
			}
			else if (Input.GetKeyDown("8"))
			{
				DateTime.TryParse("03/01/2009 15:42:00 +0:00", out var result);
				MonoBehaviour.print("test time:" + result);
			}
			else if (Input.GetKeyDown("\\"))
			{
				MonoBehaviour.print("Downgrade ALL weapons to level 1. Must Restart App!");
				DowngradeAllWeapons();
			}
			else if (Input.GetKeyDown("["))
			{
				MonoBehaviour.print("show diamond panel");
				ShowDiamondsPanel(isFirstTimeSeeingPanel: true);
			}
			else if (Input.GetKeyDown("]"))
			{
				MonoBehaviour.print("Reset ALl Tutorials!");
				ResetTutorials();
			}
			else if (Input.GetKeyDown("k"))
			{
				PromptToRate();
			}
		}
	}

	private void OnApplicationQuit()
	{
		MonoBehaviour.print("GH: application quitting!");
		saveGame();
		autosaveTimer = 180f;
	}

	private void OnApplicationPause(bool pause)
	{
		if (pause)
		{
			UpdateTimeElapsed();
			saveGame();
			autosaveTimer = 180f;
		}
		else
		{
			OnEnterForegroundMethod();
		}
	}

	public void UpdateTimeElapsed()
	{
		saveFile.timeElapsed += DateTime.Now - lastFocusTime;
		lastFocusTime = DateTime.Now;
	}

	private void OnEnterForegroundMethod()
	{
		if (HasInternet())
		{
			StopCoroutine("CheckDailyRewardSoon");
			StartCoroutine("CheckDailyRewardSoon");
		}
		lastFocusTime = DateTime.Now;
		if (!HasInternet())
		{
			return;
		}
		if (isGameLoaded && saveFile.enabledAarki)
		{
			StartCoroutine(UpdateAarkiUserBalance());
		}
		if (isGameLoaded && saveFile.enabledTapjoy)
		{
			StartCoroutine(UpdateTapjoyUserBalance());
		}
		if (isGameLoaded)
		{
			StartCoroutine(UpdateSponsorPayBalance());
		}
		if (!startUpPlacementShown)
		{
			if (!dailyRewardGiven && (int)(DateTime.Now.Date - saveFile.lastDailyRewardDate.Date).TotalDays == 0)
			{
				dailyRewardGiven = true;
			}
			if (dailyRewardGiven)
			{
				startUpPlacementShown = true;
				StartCoroutine(ShowStartUpPlacementSoon());
			}
		}
		if (isGameLoaded && (DateTime.Now - lastServerVarsCheckedTime).TotalHours > 1.0)
		{
			LoadGHServerVariables();
		}
	}

	private void GHAdsOkayHandler(PanelScript iPanelScript)
	{
		Application.OpenURL(saveFile.adsLink);
	}

	private void GHAdsOfficeJerkOkayHandler(PanelScript iPanelScript)
	{
		string url = "https://play.google.com/store/apps/details?id=com.fluik.OfficeJerkFree";
		Application.OpenURL(url);
	}

	private void ShowGHAds(GHAds iGHAds)
	{
		GameObject original = Resources.Load("Prefabs/MISC/AlertPanel/GHAdsPanelPrefab") as GameObject;
		GameObject gameObject = UnityEngine.Object.Instantiate(original) as GameObject;
		if (deviceType == DeviceType.iPad)
		{
			gameObject.transform.localPosition += new Vector3(0f, 1.09f, 0f);
		}
		PanelScript component = gameObject.GetComponent<PanelScript>();
		if (iGHAds == GHAds.OfficeJerk)
		{
			string iAdsMessage = "Office Jerk is Free and Awesome! Go DOWNLOAD it!";
			component.InitPanel(iAdsMessage, "ghAds2", GHAdsOfficeJerkOkayHandler, null);
		}
		else
		{
			component.InitPanel(saveFile.gHAdsMessage, "ghAds1", GHAdsOkayHandler, null);
		}
		MonoBehaviour.print(string.Concat("Showing gh ads:", saveFile.gHAds, "(", saveFile.gHAdsShowCountLeft, " left)"));
	}

	private IEnumerator ShowStartUpPlacementSoon()
	{
		yield return new WaitForSeconds(0.1f);
		bool ghAdsShown = false;
		DateTime currentTime = DateTime.UtcNow;
		if (currentTime > saveFile.gHAdsStartTime && currentTime < saveFile.gHAdsEndTime)
		{
			if (saveFile.gHAdsShowCountLeft > 0)
			{
				if (saveFile.gHAds == GHAds.KTB2 && saveFile.isOfficeJerkAvailable)
				{
					saveFile.gHAds = GHAds.OfficeJerk;
					MonoBehaviour.print("GH: Ad is Office Jerk");
				}
				else
				{
					saveFile.gHAds = GHAds.KTB2;
					MonoBehaviour.print("GH: Ad is Kick the Boss 2");
				}
				int TIMES_MUST_SHOW_BOSS2 = 2;
				if (saveFile.shownTimesBoss2Ads < TIMES_MUST_SHOW_BOSS2)
				{
					saveFile.shownTimesBoss2Ads++;
					saveFile.gHAds = GHAds.KTB2;
					MonoBehaviour.print("GH: Force chagned to KTB2 because need 2 consecutive times");
				}
				saveFile.gHAdsShowCountLeft--;
				ghAdsShown = true;
				ShowGHAds(saveFile.gHAds);
			}
			else
			{
				MonoBehaviour.print("gh ads show count left = 0");
			}
		}
		else
		{
			saveFile.gHAdsShowCountLeft = saveFile.gHAdsMaxShowCount;
			MonoBehaviour.print("Resetting gh ads show count");
		}
		if (!ghAdsShown)
		{
			if (serverVarsLoaded && !GHConst.APP_VERSION.Equals(saveFile.latestVersion))
			{
				ShowPlayHavenAd(PlayHavenPlacementType.newUpdate);
			}
			if (saveFile.timeElapsed.TotalHours > (double)saveFile.hoursToShowAnnouncement)
			{
				ShowPlayHavenAd(PlayHavenPlacementType.announcement);
			}
			if (saveFile.IAP_Count < 0)
			{
				ShowPlayHavenAd(PlayHavenPlacementType.announcementAds);
			}
		}
	}

	private void SetDeviceAndBundleType()
	{
		deviceType = DeviceType.Android;
		if (deviceType == DeviceType.iPhone)
		{
			bundleVersion = GHConst.BUNDLE_FREE;
		}
		else if (deviceType == DeviceType.iPad)
		{
			bundleVersion = GHConst.BUNDLE_HD;
		}
		else if (deviceType == DeviceType.Android)
		{
			bundleVersion = GHConst.BUNDLE_ANDROID;
		}
	}

	public int GetAppID()
	{
		int result = 504656060;
		if (bundleVersion == GHConst.BUNDLE_FREE)
		{
			result = 504656060;
		}
		else if (bundleVersion == GHConst.BUNDLE_HD)
		{
			result = 519565643;
		}
		if (isTestMode)
		{
			result = 504656060;
		}
		return result;
	}

	public float CurrentCoinsMultiplier()
	{
		float num = 1f;
		if (weaponsBought < 8)
		{
			num = 1.3f;
		}
		if (storePurchaseCount[5] >= 1)
		{
			num += 1f;
		}
		return num;
	}

	private int calculateRewardMultiplier(int iConsectiveDays)
	{
		int num = 1;
		if (iConsectiveDays <= 1)
		{
			return 1;
		}
		return iConsectiveDays switch
		{
			2 => 2, 
			3 => 3, 
			4 => 4, 
			_ => 5, 
		};
	}

	private IEnumerator CheckDailyRewardSoon()
	{
		if (isSuperMode)
		{
			yield return new WaitForSeconds(1f);
		}
		else
		{
			yield return new WaitForSeconds(5f);
		}
		checkDailyReward();
	}

	private void checkDailyReward()
	{
		int num = (int)(DateTime.Now.Date - saveFile.lastDailyRewardDate.Date).TotalDays;
		string empty = string.Empty;
		bool flag = false;
		switch (num)
		{
		case 1:
			newConsectiveDays = saveFile.playedConsectiveDays + 1;
			flag = true;
			break;
		default:
			flag = true;
			newConsectiveDays = 1;
			break;
		case 0:
			break;
		}
		if (isSuperMode)
		{
		}
		if (flag)
		{
			int playedConsectiveDays = saveFile.playedConsectiveDays;
			rewardCoins = (int)saveFile.dailyRewardCoinBase + (int)saveFile.dailyRewardCoinIncrement * calculateRewardMultiplier(playedConsectiveDays);
			rewardHearts = GHConst.DAILY_REWARD_HEART_BASE + calculateRewardMultiplier(playedConsectiveDays);
			int num2 = (int)saveFile.dailyRewardCoinBase + (int)saveFile.dailyRewardCoinIncrement * calculateRewardMultiplier(playedConsectiveDays + 1);
			int num3 = GHConst.DAILY_REWARD_HEART_BASE + calculateRewardMultiplier(playedConsectiveDays + 1);
			empty = ((playerLanguage != Language.Korean) ? (GetLocalizedString(33) + "\n" + rewardCoins + GetLocalizedString(34) + rewardHearts + GetLocalizedString(35) + ".\n\n" + GetLocalizedString(36) + "\n" + num2 + GetLocalizedString(34) + num3 + GetLocalizedString(35) + "!") : (GetLocalizedString(33) + "\n" + rewardCoins + GetLocalizedString(34) + rewardHearts + GetLocalizedString(35) + ".\n" + GetLocalizedString(36) + "\n" + num2 + GetLocalizedString(34) + num3 + GetLocalizedString(35) + "!"));
			GameObject gameObject = GHUtility.AlertPanel(empty, GetLocalizedString(37));
			UIButton component = gameObject.transform.FindChild("OkayButton").GetComponent<UIButton>();
			UIButton component2 = gameObject.transform.FindChild("CloseButton").GetComponent<UIButton>();
			component.SetValueChangedDelegate(DailyRewardOkButtonDelegate);
			component2.SetValueChangedDelegate(DailyRewardOkButtonDelegate);
			new MessageBringInReviveButton(isBringIn: true);
			GHUtility.PlaySound(Sound.soundPanel);
			saveFile.hasShownPurchaseAlertToday = false;
		}
	}

	private void DailyRewardOkButtonDelegate(IUIObject obj)
	{
		GHUtility.PlaySound(Sound.SoundPurchase);
		saveFile.lastDailyRewardDate = DateTime.Now.Date;
		saveFile.playedConsectiveDays = newConsectiveDays;
		new MessageCreateCoins(rewardCoins);
		saveFile.coinsEarnt_DailyReward += rewardCoins;
		ReviveCount += rewardHearts;
		UpdateHudReviveCount();
		saveFile.canViewAdsCount = saveFile.maxDailyFreeCoinAdsCount;
		saveFile.canViewDeadAdsCount = GHConst.MAX_DEAD_ADS_ACOUNT;
		StartCoroutine(HideHeartSoon());
		UnityEngine.Object.DestroyObject(obj.transform.parent.gameObject);
		saveGame();
	}

	private IEnumerator HideHeartSoon()
	{
		yield return new WaitForSeconds(2f);
		new MessageBringInReviveButton(isBringIn: false);
	}

	private void CreateLocalizationDictionary()
	{
		string path = "Documents/Localization";
		StringReader stringReader = null;
		TextAsset textAsset = (TextAsset)Resources.Load(path, typeof(TextAsset));
		stringReader = new StringReader(textAsset.text);
		if (stringReader == null)
		{
			Debug.Log("hints.txt not found or not readable");
			return;
		}
		bool flag = true;
		string text;
		while ((text = stringReader.ReadLine()) != null)
		{
			if (text.Trim() == string.Empty)
			{
				continue;
			}
			string[] array = ParseRow(text);
			if (flag)
			{
				flag = false;
				continue;
			}
			int lANGUAGE_COUNT = GHConst.LANGUAGE_COUNT;
			string[] array2 = new string[lANGUAGE_COUNT];
			for (int i = 0; i < lANGUAGE_COUNT; i++)
			{
				array2[i] = array[i + 1];
			}
			allSystemLocalization.Add(int.Parse(array[0]), array2);
		}
	}

	public string GetLocalizedString(int textID)
	{
		return allSystemLocalization[textID][(int)playerLanguage];
	}

	private void CreateAllBossText()
	{
		string path = "Documents/BossText";
		StringReader stringReader = null;
		TextAsset textAsset = (TextAsset)Resources.Load(path, typeof(TextAsset));
		stringReader = new StringReader(textAsset.text);
		if (stringReader == null)
		{
			Debug.Log("hints.txt not found or not readable");
			return;
		}
		bool flag = true;
		BossText iBossText = BossText.None;
		int num = 0;
		List<string> list = new List<string>();
		List<string> list2 = new List<string>();
		List<string> list3 = new List<string>();
		List<string> list4 = new List<string>();
		List<string> list5 = new List<string>();
		List<string> list6 = new List<string>();
		List<string> list7 = new List<string>();
		List<string> list8 = new List<string>();
		List<string> list9 = new List<string>();
		List<string>[] array = new List<string>[9] { list, list2, list3, list4, list5, list6, list7, list8, list9 };
		string text;
		while ((text = stringReader.ReadLine()) != null)
		{
			if (text.Trim() == string.Empty)
			{
				continue;
			}
			string[] array2 = ParseRow(text);
			if (flag)
			{
				flag = false;
				continue;
			}
			string text2 = array2[1];
			if (text2.Equals(string.Empty))
			{
				num++;
			}
			else
			{
				for (int i = 0; i < 9; i++)
				{
					allBossText.Add(GetBossTextKey(iBossText, (Language)i), array[i].ToArray());
					array[i].Clear();
				}
				object @enum = GHUtility.GetEnum(typeof(BossText), text2);
				if (@enum == null)
				{
					Debug.LogError("can't find " + text2);
				}
				else
				{
					iBossText = (BossText)(int)@enum;
				}
				num = 0;
			}
			for (int j = 0; j < 9; j++)
			{
				if (array2[j + 3] != string.Empty)
				{
					array[j].Add(array2[j + 3]);
				}
			}
		}
		for (int k = 0; k < 9; k++)
		{
			allBossText.Add(GetBossTextKey(iBossText, (Language)k), array[k].ToArray());
		}
	}

	public string GetBossTextKey(BossText iBossText, Language iLanguage)
	{
		return iBossText.ToString() + "_" + iLanguage;
	}

	public string GetRandomBossText(BossText iBossText)
	{
		string[] array = allBossText[GetBossTextKey(iBossText, playerLanguage)];
		int num = array.Length;
		if (num > 0)
		{
			return array[Random.Range(0, num)];
		}
		return null;
	}

	public string GetBossText(BossText iBossText, int iQuoteID)
	{
		return allBossText[GetBossTextKey(iBossText, playerLanguage)][iQuoteID];
	}

	public void resetCoins()
	{
		Coins = 0f;
	}

	public void resetDiamonds()
	{
		Diamonds = 0f;
	}

	private void loadDefaultLanguage()
	{
		if (deviceType == DeviceType.iPhone || deviceType == DeviceType.iPad)
		{
			string @string = PlayerPrefs.GetString("Language");
			Language iLanguage = Language.English;
			if (@string.Equals("zh-Hant"))
			{
				iLanguage = Language.Chinese_Trad;
			}
			else if (@string.Equals("zh-Hans"))
			{
				iLanguage = Language.Chinese_Simp;
			}
			else if (@string.Equals("ja"))
			{
				iLanguage = Language.Japanese;
			}
			else if (@string.Equals("sv"))
			{
				iLanguage = Language.Swedish;
			}
			else if (@string.Equals("fr"))
			{
				iLanguage = Language.French;
			}
			else if (@string.Equals("de"))
			{
				iLanguage = Language.German;
			}
			else if (@string.Equals("es"))
			{
				iLanguage = Language.Spanish;
			}
			else if (@string.Equals("ko"))
			{
				iLanguage = Language.Korean;
			}
			ChangeLanguage(iLanguage);
		}
	}

	private void InitializeSavedIAPNames()
	{
		saveFile.savedIAPName = new string[10] { "Dmitry", "2 500 Coins", "25 000 Coins", "75 000 Coins", "200 000 Coins", "Double Income", "110 Diamonds", "660 Diamonds", "1375 Diamonds", "3100 Diamonds" };
		saveFile.savedIAPDescription = new string[10] { "Meet Dmitry with new background and weapon", "Get 2,500 Coins", "Get 25,000 Coins", "Get 75,000 Coins", "Get 200,000 Coins", "Double your income rate", "Get 110 Diamonds", "Get 660 Diamonds. 20% More Free!", "Get 1375 Diamonds. 25% More Free!", "Get 3100 Diamonds. (40% More Free. Best Value!)" };
		saveFile.savedIAPPrice = new string[10] { "0.99", "0.99", "4.99", "9.99", "19.99", "1.99", "0.99", "4.99", "9.99", "19.99" };
	}

	private SaveFile GetLatestSaveFile()
	{
		SaveFile saveFile = null;
		int num = 0;
		for (int i = 0; i < 3; i++)
		{
			if (SaveLoad.ReadSaveFile("KICK_THE_BOSS_SAVE_" + i + ".bin") is SaveFile saveFile2 && saveFile2.saveCount > num)
			{
				num = saveFile2.saveCount;
				saveFile = saveFile2;
			}
		}
		if (saveFile == null)
		{
			saveFile = SaveLoad.ReadSaveFile("KICK_THE_BOSS_SAVE.bin") as SaveFile;
		}
		return saveFile;
	}

	private void LoadGame()
	{
		NewUnlockedWeapons = new bool[GHConst.WEAPON_COUNT];
		for (int i = 0; i < NewUnlockedWeapons.Length; i++)
		{
			NewUnlockedWeapons[i] = false;
		}
		NewUnlockedStoreItems = new bool[GHConst.STORE_ITEM_COUNT];
		for (int j = 0; j < NewUnlockedStoreItems.Length; j++)
		{
			NewUnlockedStoreItems[j] = false;
		}
		for (int k = 0; k < Enum.GetNames(typeof(CostumeType)).Length; k++)
		{
			bossDieCount.Add((CostumeType)k, 0);
		}
		freeCoinsTasksShownCount = new int[Enum.GetNames(typeof(FreeCoinsTaskType)).Length];
		for (int l = 0; l < freeCoinsTasksShownCount.Length; l++)
		{
			freeCoinsTasksShownCount[l] = 0;
		}
		storePurchaseCount = new int[Enum.GetNames(typeof(StoreItem)).Length];
		for (int m = 0; m < storePurchaseCount.Length; m++)
		{
			storePurchaseCount[m] = 0;
		}
		tutorialSave = new int[GHConst.TUTORIAL_TYPE_COUNT];
		for (int n = 0; n < GHConst.TUTORIAL_TYPE_COUNT; n++)
		{
			tutorialSave[n] = 0;
		}
		SaveFile latestSaveFile = GetLatestSaveFile();
		PreviousWeapon = WeaponType.None;
		if (latestSaveFile == null)
		{
			saveFile = new SaveFile();
			MonoBehaviour.print("New Game");
			GH_UDID = string.Empty;
			isFirstTimePlaying = true;
			CurrentWeapon = WeaponType.None;
			CurrentWeaponCategory = WeaponCategory.Office;
			weaponsUpgraded = 0;
			weaponsBought = 1;
			CurrentStoreCategory = StoreCategory.Boss;
			ReviveCount = 0;
			Volume = 1f;
			BossVoice = 1f;
			HintOn = true;
			MessageOn = true;
			PreviousWeaponButtonOn = true;
			playerLanguage = Language.English;
			Coins = 800f;
			Diamonds = 0f;
			ReviveCount = 5;
			ShowFavBar = false;
			saveFile.lastDailyRewardDate = DateTime.Now.Date;
			IncrementStoreItemPurchaseCount(StoreItem.BossJoe);
			saveFile.isInTutorialSequence = true;
			DateTime.TryParse("12/13/2012 00:00:00 +0:00", out saveFile.gHAdsStartTime);
			DateTime.TryParse("12/17/2012 23:59:00 +0:00", out saveFile.gHAdsEndTime);
			saveFile.timeElapsed = TimeSpan.FromSeconds(0.0);
			saveFile.installedTime = DateTime.Now;
			saveFile.totalCoinsEarnt = 0f;
			SetIMEI_ID();
			loadDefaultLanguage();
			InitializeSavedIAPNames();
		}
		else
		{
			saveFile = latestSaveFile;
			bool flag = false;
			MonoBehaviour.print("last saved version:" + saveFile.appVersion + ", currnet version:" + GHConst.APP_VERSION);
			if (!saveFile.appVersion.Equals(GHConst.APP_VERSION))
			{
				flag = true;
				saveFile.SaveBackUp();
			}
			Coins = saveFile.coins;
			Diamonds = saveFile.diamonds;
			lastPlayedTime = saveFile.lastPlayedTime;
			GH_UDID = saveFile.GH_UDID;
			if (GH_UDID == null || GH_UDID == string.Empty)
			{
				MonoBehaviour.print("werid ghudid, creating a new one...");
				GH_UDID = CreateOpenUDID();
			}
			Debug.Log(string.Concat("loading save: Coins:", Coins, ", last time:", lastPlayedTime, ", diamonds:", Diamonds));
			CurrentWeapon = saveFile.currentWeapon;
			CurrentWeaponCategory = saveFile.currentWeaponCategory;
			LoadAllWeaponLevels(saveFile.weaponLevels);
			weaponsUpgraded = saveFile.weaponsUpgraded;
			weaponsBought = saveFile.weaponsBought;
			if (isFirstDayPlaying && (DateTime.Now.Date - instance.saveFile.installedTime.Date).Days >= 1)
			{
				isFirstDayPlaying = false;
			}
			CurrentStoreCategory = saveFile.currentStoreCategory;
			ReviveCount = saveFile.reviveCount;
			int[] buddyDieCount = saveFile.buddyDieCount;
			if (buddyDieCount != null)
			{
				for (int num = 0; num < buddyDieCount.Length; num++)
				{
					bossDieCount[(CostumeType)num] = buddyDieCount[num];
				}
			}
			int[] array = saveFile.freeCoinsTasksShownCount;
			if (array != null)
			{
				for (int num2 = 0; num2 < array.Length; num2++)
				{
					if (num2 < freeCoinsTasksShownCount.Length)
					{
						freeCoinsTasksShownCount[num2] = array[num2];
					}
				}
			}
			int[] array2 = saveFile.storePurchaseCount;
			if (array2 != null)
			{
				for (int num3 = 0; num3 < array2.Length; num3++)
				{
					if (num3 < storePurchaseCount.Length)
					{
						storePurchaseCount[num3] = array2[num3];
					}
				}
			}
			int[] array3 = saveFile.tutorialSave;
			if (array3 != null)
			{
				for (int num4 = 0; num4 < array3.Length; num4++)
				{
					if (num4 < tutorialSave.Length)
					{
						tutorialSave[num4] = array3[num4];
					}
				}
			}
			if (saveFile.newUnlockedWeapons != null)
			{
				for (int num5 = 0; num5 < NewUnlockedWeapons.Length; num5++)
				{
					if (num5 < saveFile.newUnlockedWeapons.Length)
					{
						NewUnlockedWeapons[num5] = saveFile.newUnlockedWeapons[num5];
					}
				}
			}
			if (saveFile.newUnlockedStoreItems != null)
			{
				for (int num6 = 0; num6 < NewUnlockedStoreItems.Length; num6++)
				{
					if (num6 < saveFile.newUnlockedStoreItems.Length)
					{
						NewUnlockedStoreItems[num6] = saveFile.newUnlockedStoreItems[num6];
					}
				}
			}
			float result = 0f;
			float.TryParse(saveFile.appVersion, out result);
			result += 1E-06f;
			if ((double)result < 2.0)
			{
				SetIMEI_ID();
			}
			if ((double)result < 2.2)
			{
				saveFile.currentNotEnoughCoinThreshold = 3;
			}
			if ((double)result < 2.4)
			{
				DateTime.TryParse("12/13/2012 00:00:00 +0:00", out saveFile.gHAdsStartTime);
				DateTime.TryParse("12/17/2012 23:59:00 +0:00", out saveFile.gHAdsEndTime);
				saveFile.gHAds = GHAds.KTB2;
				saveFile.gHAdsMaxShowCount = 5;
				saveFile.gHAdsShowCountLeft = saveFile.gHAdsMaxShowCount;
				saveFile.gHAdsMessage = "Kick the Boss 2 is available!";
				saveFile.adsLink = "https://play.google.com/store/apps/details?id=com.gamehivecorp.kicktheboss2";
			}
			if (flag)
			{
				InitializeSavedIAPNames();
				MonoBehaviour.print("player just updated");
				if (deviceType != DeviceType.Android)
				{
					freeCoinsTasksShownCount[0] = 0;
				}
			}
			Volume = saveFile.volume;
			HintOn = saveFile.hintOn;
			BossVoice = saveFile.bossVoice;
			MessageOn = saveFile.messageOn;
			PreviousWeaponButtonOn = saveFile.previousWeaponButtonOn;
			playerLanguage = (Language)saveFile.playerLanguage;
			ShowFavBar = false;
			if (!isSuperMode)
			{
			}
		}
		if (deviceType != DeviceType.Android)
		{
			freeCoinsTasksShownCount[0] = 7;
		}
		freeCoinsTasksShownCount[3] = 7;
		if (isSuperMode)
		{
		}
		storePurchaseCount[11] = 1;
		if (isTestMode)
		{
			Coins = 1000000f;
			Diamonds = 10000f;
		}
		isGameLoaded = true;
	}

	public void LoadGHServerVariables()
	{
		if (!(baseGHServerURL == string.Empty) && HasInternet())
		{
			lastServerVarsCheckedTime = DateTime.Now;
			StartCoroutine(LoadGHServerVariablesEnum());
			UpdatePlayerInfo();
		}
	}

	private string TryGettingResponseData(object iResponseData)
	{
		if (iResponseData != null)
		{
			return iResponseData.ToString();
		}
		Debug.LogError("Failed to parse the json object");
		return string.Empty;
	}

	private string TryGettingResponseData(Hashtable iResponse, string iKey, bool iNeedToLogError)
	{
		string result = string.Empty;
		if (iResponse == null)
		{
			Debug.LogError("Hashtable is null!");
		}
		else
		{
			object obj = iResponse[iKey];
			if (obj == null)
			{
				if (iNeedToLogError)
				{
					Debug.LogError("Failed to parse the json object:" + iKey);
				}
			}
			else
			{
				result = obj.ToString();
			}
		}
		return result;
	}

	private string TryGettingResponseData(Hashtable iResponse, string iKey)
	{
		return TryGettingResponseData(iResponse, iKey, iNeedToLogError: true);
	}

	private IEnumerator LoadGHServerVariablesEnum()
	{
		if (baseGHServerURL == string.Empty)
		{
			yield return null;
			yield break;
		}
		string url2 = baseGHServerURL + "ServerVars/ktb_vars.php";
		DateTime timeNow = DateTime.Now;
		string text = url2;
		url2 = text + "?dummyVar=" + timeNow.Year + "_" + timeNow.Month + "_" + timeNow.Day + "_" + timeNow.Hour + "_" + timeNow.Minute + "_" + timeNow.Second;
		WWWForm form = new WWWForm();
		form.AddField("bundleVersion", bundleVersion);
		WWW www = new WWW(url2, form);
		yield return www;
		if (www.error == null)
		{
			if (www.text == string.Empty)
			{
				MonoBehaviour.print("No result returned. Don't do anything...");
			}
			else if (MiniJSON.jsonDecode(www.text) == null)
			{
				MonoBehaviour.print("error in parsing the www.text (Probably page missing)");
			}
			else if (MiniJSON.jsonDecode(www.text) is Hashtable responseData)
			{
				if (TryGettingResponseData(responseData, "isTesting") == "false" || (TryGettingResponseData(responseData, "isTesting") == "true" && isSuperMode))
				{
					serverVarsLoaded = true;
					saveFile.updateTimeStamp = TryGettingResponseData(responseData, "updateTimeStamp");
					saveFile.latestVersion = TryGettingResponseData(responseData, "latestVersion");
					DateTime.TryParse(TryGettingResponseData(responseData, "gHAdsStartTime"), out saveFile.gHAdsStartTime);
					DateTime.TryParse(TryGettingResponseData(responseData, "gHAdsEndTime"), out saveFile.gHAdsEndTime);
					int gHAdsInInt = 0;
					int.TryParse(TryGettingResponseData(responseData, "gHAds"), out gHAdsInInt);
					saveFile.gHAds = (GHAds)gHAdsInInt;
					int.TryParse(TryGettingResponseData(responseData, "gHAdsMaxShowCount"), out saveFile.gHAdsMaxShowCount);
					saveFile.adsLink = TryGettingResponseData(responseData, "adsLink");
					saveFile.gHAdsMessage = TryGettingResponseData(responseData, "gHAdsMessage");
					float.TryParse(TryGettingResponseData(responseData, "deathAdsPercentage"), out saveFile.deathAdsPercentage);
					bool.TryParse(TryGettingResponseData(responseData, "deathAdsShowOnFirstDay"), out saveFile.deathAdsShowOnFirstDay);
					float.TryParse(TryGettingResponseData(responseData, "deathAdsWait"), out saveFile.deathAdsWait);
					float.TryParse(TryGettingResponseData(responseData, "deathAdsPercentageChartBoost"), out saveFile.deathAdsPercentageChartBoost);
					float.TryParse(TryGettingResponseData(responseData, "deathAdsPercentagePlayHaven"), out saveFile.deathAdsPercentagePlayHaven);
					float.TryParse(TryGettingResponseData(responseData, "deathAdsPercentageGameHive"), out saveFile.deathAdsPercentageGameHive);
					float.TryParse(TryGettingResponseData(responseData, "freeCoinsAdsFlurry"), out saveFile.freeCoinsAdsFlurry);
					float.TryParse(TryGettingResponseData(responseData, "freeCoinsAdsFlurryVideo"), out saveFile.freeCoinsAdsFlurryVideo);
					float.TryParse(TryGettingResponseData(responseData, "freeCoinsAdsTapjoy"), out saveFile.freeCoinsAdsTapjoy);
					float.TryParse(TryGettingResponseData(responseData, "freeCoinsAdsChartBoost"), out saveFile.freeCoinsAdsChartBoost);
					float.TryParse(TryGettingResponseData(responseData, "freeCoinsAdsPlayHaven"), out saveFile.freeCoinsAdsPlayHaven);
					float.TryParse(TryGettingResponseData(responseData, "freeCoinsAdsAarki"), out saveFile.freeCoinsAdsAarki);
					float.TryParse(TryGettingResponseData(responseData, "freeCoinsAdsSponsorPay"), out saveFile.freeCoinsAdsSponsorPay);
					float.TryParse(TryGettingResponseData(responseData, "freeDiamondsAdsFlurry"), out saveFile.freeDiamondsAdsFlurry);
					float.TryParse(TryGettingResponseData(responseData, "freeDiamondsAdsFlurryVideo"), out saveFile.freeDiamondsAdsFlurryVideo);
					float.TryParse(TryGettingResponseData(responseData, "freeDiamondsAdsTapjoy"), out saveFile.freeDiamondsAdsTapjoy);
					float.TryParse(TryGettingResponseData(responseData, "freeDiamondsAdsChartBoost"), out saveFile.freeDiamondsAdsChartBoost);
					float.TryParse(TryGettingResponseData(responseData, "freeDiamondsAdsPlayHaven"), out saveFile.freeDiamondsAdsPlayHaven);
					float.TryParse(TryGettingResponseData(responseData, "freeDiamondsAdsAarki"), out saveFile.freeDiamondsAdsAarki);
					float.TryParse(TryGettingResponseData(responseData, "flurryVideoRewardCoins"), out saveFile.flurryVideoRewardCoins);
					float.TryParse(TryGettingResponseData(responseData, "dailyRewardCoinBase"), out saveFile.dailyRewardCoinBase);
					float.TryParse(TryGettingResponseData(responseData, "dailyRewardCoinIncrement"), out saveFile.dailyRewardCoinIncrement);
					float.TryParse(TryGettingResponseData(responseData, "playHavenClickCoinReward"), out saveFile.playHavenClickCoinReward);
					float.TryParse(TryGettingResponseData(responseData, "chartBoostClickCoinReward"), out saveFile.chartBoostClickCoinReward);
					float.TryParse(TryGettingResponseData(responseData, "flurryVideoRewardDiamonds"), out saveFile.flurryVideoRewardDiamonds);
					bool.TryParse(TryGettingResponseData(responseData, "enabledAarki"), out saveFile.enabledAarki);
					bool.TryParse(TryGettingResponseData(responseData, "enabledFlurry"), out saveFile.enabledFlurry);
					bool.TryParse(TryGettingResponseData(responseData, "enabledTapjoy"), out saveFile.enabledTapjoy);
					bool.TryParse(TryGettingResponseData(responseData, "enabledChartboost"), out saveFile.enabledChartboost);
					int.TryParse(TryGettingResponseData(responseData, "deathAdsGameHiveStoreItem"), out saveFile.deathAdsGameHiveStoreItem);
					float.TryParse(TryGettingResponseData(responseData, "hoursToShowAnnouncement"), out saveFile.hoursToShowAnnouncement);
					int.TryParse(TryGettingResponseData(responseData, "dieCountToShowDiamond"), out saveFile.dieCountToShowDiamond);
					int.TryParse(TryGettingResponseData(responseData, "firstDiamondReward"), out saveFile.firstDiamondReward);
					bool.TryParse(TryGettingResponseData(responseData, "showDiamondIAP4"), out saveFile.showDiamondIAP4);
					DateTime.TryParse(TryGettingResponseData(responseData, "currentTime"), out saveFile.lastServerCheckedTime);
					int.TryParse(TryGettingResponseData(responseData, "maxTapJoyComShowCount"), out saveFile.maxTapJoyComShowCount);
					bool.TryParse(TryGettingResponseData(responseData, "doUnrealisticOuch"), out saveFile.doUnrealisticOuch);
					bool.TryParse(TryGettingResponseData(responseData, "doUnrealisticOuchFemale"), out saveFile.doUnrealisticOuchFemale);
					int.TryParse(TryGettingResponseData(responseData, "maxDailyFreeCoinAdsCount"), out saveFile.maxDailyFreeCoinAdsCount);
					float.TryParse(TryGettingResponseData(responseData, "playHavenFreeCoinWaitTime"), out saveFile.playHavenFreeCoinWaitTime);
					bool.TryParse(TryGettingResponseData(responseData, "isOfficeJerkAvailable"), out saveFile.isOfficeJerkAvailable);
					LoadOnSaleItems(responseData);
					MonoBehaviour.print("done loading server vars");
				}
			}
			else
			{
				MonoBehaviour.print("GH var page not reacting.");
			}
		}
		serverVarsChecked = true;
	}

	public int GetTotalDieCount()
	{
		int num = 0;
		for (int i = 0; i < bossDieCount.Count; i++)
		{
			num += bossDieCount[(CostumeType)i];
		}
		return num;
	}

	public void IncrementDieCount(CostumeType iCostumeType)
	{
		Dictionary<CostumeType, int> dictionary;
		Dictionary<CostumeType, int> dictionary2 = (dictionary = bossDieCount);
		CostumeType key;
		CostumeType key2 = (key = iCostumeType);
		int num = dictionary[key];
		dictionary2[key2] = num + 1;
		saveFile.totalDieCount++;
		CheckCanShowDiamonds();
	}

	private void CheckCanShowDiamonds()
	{
		if (!saveFile.canShowDiamonds && saveFile.totalDieCount > saveFile.dieCountToShowDiamond)
		{
			if (saveFile.totalDieCount - saveFile.dieCountToShowDiamond > 5)
			{
				ShowDiamondsPanel(isFirstTimeSeeingPanel: false);
			}
			else
			{
				ShowDiamondsPanel(isFirstTimeSeeingPanel: true);
			}
			saveFile.canShowDiamonds = true;
		}
		MonoBehaviour.print("die count:" + saveFile.totalDieCount + ", can show diamond:" + saveFile.canShowDiamonds);
		new MessageRefreshStore();
	}

	public bool CanShowDiamonds()
	{
		return saveFile.canShowDiamonds;
	}

	private void ShowDiamondsPanel(bool isFirstTimeSeeingPanel)
	{
		GameObject original = Resources.Load("Prefabs/MISC/AlertPanel/DiamondUnlockPanel") as GameObject;
		GameObject gameObject = UnityEngine.Object.Instantiate(original) as GameObject;
		if (gameObject == null)
		{
			Debug.LogError("Alert Panel prefab not found!");
			return;
		}
		if (deviceType == DeviceType.iPad)
		{
			gameObject.transform.localPosition += new Vector3(0f, 1.09f, 0f);
		}
		Transform transform = gameObject.transform;
		if (playerLanguage != 0)
		{
			tk2dSprite component = transform.FindChild("text1").GetComponent<tk2dSprite>();
			tk2dSprite component2 = transform.FindChild("text2").GetComponent<tk2dSprite>();
			tk2dSprite component3 = transform.FindChild("text3").GetComponent<tk2dSprite>();
			component.spriteId = component.GetSpriteIdByName("transparentSquare");
			component2.spriteId = component2.GetSpriteIdByName("diamondRewardPanelText2_2");
			component3.spriteId = component3.GetSpriteIdByName("transparentSquare");
		}
		if (!isFirstTimeSeeingPanel)
		{
			tk2dSprite component4 = transform.FindChild("text1").GetComponent<tk2dSprite>();
			component4.spriteId = component4.GetSpriteIdByName("transparentSquare");
		}
		UIButton component5 = transform.FindChild("OkayButton").GetComponent<UIButton>();
		component5.SetValueChangedDelegate(DiamondPanelOkayButtonDelegate);
		UIButton component6 = transform.FindChild("CloseButton").GetComponent<UIButton>();
		component6.SetValueChangedDelegate(DiamondPanelOkayButtonDelegate);
		UIButton component7 = transform.FindChild("FakeButton").GetComponent<UIButton>();
		component7.width = 10f;
		component7.height = 7f;
		alertPanelZ -= 0.2f;
		transform.localPosition = new Vector3(transform.localPosition.x, transform.localPosition.y, alertPanelZ);
		if (alertPanelZ < -14f)
		{
			alertPanelZ = -7.2f;
		}
	}

	private void DiamondPanelOkayButtonDelegate(IUIObject obj)
	{
		int num = 10;
		new MessageCreateDiamonds(num);
		new MessageAddDiamond(saveFile.firstDiamondReward - num);
		UnityEngine.Object.DestroyObject(obj.transform.parent.gameObject);
	}

	public string GetSaveFileName(int iSaveCount)
	{
		return "KICK_THE_BOSS_SAVE_" + iSaveCount % 3 + ".bin";
	}

	public void saveGame()
	{
		if (isGameLoaded)
		{
			UpdateTimeElapsed();
			saveFile.appVersion = GHConst.APP_VERSION;
			MonoBehaviour.print("saving app version:" + GHConst.APP_VERSION);
			saveFile.coins = Coins;
			saveFile.diamonds = Diamonds;
			saveFile.lastPlayedTime = DateTime.Now;
			if (currentBossRef != null)
			{
				saveFile.lastUsedCostume = currentBossRef.costumeType;
			}
			saveFile.storePurchaseCount = storePurchaseCount;
			saveFile.tutorialSave = tutorialSave;
			saveFile.weaponsUpgraded = weaponsUpgraded;
			saveFile.weaponsBought = weaponsBought;
			saveFile.weaponLevels = GetAllWeaponLevels();
			saveFile.currentWeapon = CurrentWeapon;
			saveFile.currentWeaponCategory = CurrentWeaponCategory;
			saveFile.showFavBar = ShowFavBar;
			saveFile.mostRecentWeapons = GetMostRecentWeaponsFromHUD();
			saveFile.favWeapons = GetFavWeaponsFromHUD();
			saveFile.currentStoreCategory = CurrentStoreCategory;
			saveFile.buddyDieCount = GetBossDieCount();
			saveFile.freeCoinsTasksShownCount = freeCoinsTasksShownCount;
			saveFile.reviveCount = ReviveCount;
			saveFile.GH_UDID = GH_UDID;
			saveFile.volume = Volume;
			saveFile.bossVoice = BossVoice;
			saveFile.hintOn = HintOn;
			saveFile.messageOn = MessageOn;
			saveFile.playerLanguage = (int)playerLanguage;
			saveFile.previousWeaponButtonOn = PreviousWeaponButtonOn;
			saveFile.newUnlockedWeapons = NewUnlockedWeapons;
			saveFile.newUnlockedStoreItems = NewUnlockedStoreItems;
			saveFile.Save();
			LogFlurryEvent("FLURRY_EVENT_GENERAL_SAVE");
		}
	}

	public bool HasInternet()
	{
		if (Application.internetReachability == NetworkReachability.NotReachable)
		{
			return false;
		}
		return true;
	}

	private void LoadOnSaleItems(Hashtable responseData)
	{
		bool flag = false;
		if (responseData != null)
		{
			DateTime.TryParse(TryGettingResponseData(responseData, "salesBeginTime"), out var result);
			bool flag2 = true;
			if (!(result == saveFile.salesBeginTime) || (flag2 && isSuperMode))
			{
				flag = true;
				DateTime.TryParse(TryGettingResponseData(responseData, "salesBeginTime"), out saveFile.salesBeginTime);
				DateTime.TryParse(TryGettingResponseData(responseData, "salesEndTime"), out saveFile.salesEndTime);
				if (isSuperMode)
				{
					saveFile.salesEndTime = DateTime.Now + TimeSpan.FromSeconds(5.0);
				}
				int i;
				for (i = 0; !(TryGettingResponseData(responseData, "onSaleItemIndex" + i, iNeedToLogError: false) == string.Empty) && !(TryGettingResponseData(responseData, "onSaleItemType" + i, iNeedToLogError: false) == string.Empty) && !(TryGettingResponseData(responseData, "onSaleItemPercentage" + i, iNeedToLogError: false) == string.Empty); i++)
				{
				}
				List<WeaponType> list = new List<WeaponType>();
				foreach (WeaponType key in WeaponInfo.Keys)
				{
					if (GetWeaponLevel(key) < 0 && (CanShowDiamonds() || (!CanShowDiamonds() && weaponInfo[key].CostRealMoney <= 1f)))
					{
						list.Add(key);
					}
				}
				int.TryParse(TryGettingResponseData(responseData, "minWeaponOnSaleCount"), out saveFile.minWeaponOnSaleCount);
				int a = Mathf.Max(i, saveFile.minWeaponOnSaleCount);
				a = Mathf.Min(a, list.Count);
				int num = saveFile.minWeaponOnSaleCount;
				int[] array = new int[a];
				int[] array2 = new int[a];
				float[] array3 = new float[a];
				for (int j = 0; j < a; j++)
				{
					if (j < i)
					{
						int.TryParse(TryGettingResponseData(responseData, "onSaleItemIndex" + j), out array[j]);
						int.TryParse(TryGettingResponseData(responseData, "onSaleItemType" + j), out array2[j]);
						float.TryParse(TryGettingResponseData(responseData, "onSaleItemPercentage" + j), out array3[j]);
						if (array2[j] == 1)
						{
							WeaponType weaponType = (WeaponType)array[j];
							if (list.Contains(weaponType))
							{
								list.Remove(weaponType);
							}
							else if (GetWeaponLevel(weaponType) < 0)
							{
								num--;
							}
							MonoBehaviour.print(string.Concat((WeaponType)array[j], " is on sale (forced)"));
						}
						else if (array2[j] == 2)
						{
							MonoBehaviour.print(string.Concat((StoreItem)array[j], " is on sale (forced)"));
						}
					}
					else
					{
						int index = Random.Range(0, list.Count);
						array2[j] = 1;
						array[j] = (int)list[index];
						array3[j] = saveFile.masterOnSalePercentage;
						list.RemoveAt(index);
					}
				}
				for (int k = 0; k < i; k++)
				{
					if (num <= 0)
					{
						break;
					}
					if (list.Count <= 0)
					{
						break;
					}
					MonoBehaviour.print("randomWeaponCountToAdd:" + num + ", list count:" + list.Count);
					bool flag3 = false;
					if (array2[k] == 1)
					{
						WeaponType weaponType2 = (WeaponType)array[k];
						if (GetWeaponLevel(weaponType2) >= 0)
						{
							flag3 = true;
						}
					}
					else if (array2[k] == 0)
					{
						flag3 = true;
					}
					if (flag3)
					{
						int index2 = Random.Range(0, list.Count);
						array2[k] = 1;
						array[k] = (int)list[index2];
						array3[k] = saveFile.masterOnSalePercentage;
						list.RemoveAt(index2);
						num--;
					}
				}
				saveFile.onSaleItemIndex = array;
				saveFile.onSaleItemType = array2;
				saveFile.onSaleItemPercentage = array3;
			}
			if (flag)
			{
				OnSaleWeaponPercentage.Clear();
				OnSaleStoreItemPercentage.Clear();
			}
		}
		DateTime now = DateTime.Now;
		if (now > saveFile.salesBeginTime && now < saveFile.salesEndTime)
		{
			int num2 = 0;
			if (OnSaleWeaponPercentage.Count == 0 || OnSaleStoreItemPercentage.Count == 0)
			{
				OnSaleWeaponPercentage = new Dictionary<WeaponType, float>();
				OnSaleStoreItemPercentage = new Dictionary<StoreItem, float>();
				for (int l = 0; l < saveFile.onSaleItemIndex.Length; l++)
				{
					if (saveFile.onSaleItemType[l] == 1)
					{
						if (GetWeaponLevel((WeaponType)saveFile.onSaleItemIndex[l]) < 0)
						{
							OnSaleWeaponPercentage.Add((WeaponType)saveFile.onSaleItemIndex[l], saveFile.onSaleItemPercentage[l]);
							num2++;
						}
					}
					else if (saveFile.onSaleItemType[l] == 2)
					{
						OnSaleStoreItemPercentage.Add((StoreItem)saveFile.onSaleItemIndex[l], saveFile.onSaleItemPercentage[l]);
						num2++;
					}
				}
			}
			MonoBehaviour.print("Sales is ON!");
			if (num2 > 0)
			{
				MonoBehaviour.print("Sales is ON!");
				isSalesOn = true;
			}
			else
			{
				MonoBehaviour.print("isSalesOn is turned back to off because all sales weapons are bought");
				isSalesOn = false;
			}
			StartCoroutine(EndSalesIEnum((float)(saveFile.salesEndTime - DateTime.Now).TotalSeconds));
		}
		else
		{
			isSalesOn = false;
		}
		if (0 == 0)
		{
			return;
		}
		MonoBehaviour.print("sales begin time: " + saveFile.salesBeginTime);
		MonoBehaviour.print("sales end time: " + saveFile.salesEndTime);
		MonoBehaviour.print("current time: " + now);
		MonoBehaviour.print("==== on sale percentage ===" + OnSaleWeaponPercentage.Count);
		string text = string.Empty;
		foreach (WeaponType key2 in OnSaleWeaponPercentage.Keys)
		{
			string text2 = text;
			text = text2 + "(" + key2.ToString() + ":" + OnSaleWeaponPercentage[key2] + ")\n";
		}
		Debug.Log(text);
	}

	private IEnumerator EndSalesIEnum(float iSalesTimeLeft)
	{
		yield return new WaitForSeconds(iSalesTimeLeft);
		if ((saveFile.salesEndTime - DateTime.Now).TotalSeconds < 3.0)
		{
			isSalesOn = false;
			saveFile.salesBeginTime = DateTime.MinValue;
			saveFile.salesEndTime = DateTime.MinValue;
			new MessageRefreshStore();
		}
	}

	public float GetOnSalePercentage(StoreItem iStoreItem)
	{
		if (isSalesOn && OnSaleStoreItemPercentage != null && OnSaleStoreItemPercentage.ContainsKey(iStoreItem))
		{
			return OnSaleStoreItemPercentage[iStoreItem];
		}
		return 0f;
	}

	public float GetOnSalePercentage(WeaponType iWeaponType)
	{
		if (isSalesOn && OnSaleWeaponPercentage != null && OnSaleWeaponPercentage.ContainsKey(iWeaponType))
		{
			return OnSaleWeaponPercentage[iWeaponType];
		}
		return 0f;
	}

	public TimeSpan GetSalesTimeLeft()
	{
		return saveFile.salesEndTime - DateTime.Now;
	}

	private void InitTapjoy()
	{
		JavaVM.AttachCurrentThread();
		TapjoyPlugin.EnableLogging(enable: true);
		TapjoyPlugin.SetCallbackHandler("GameController");
		TapjoyPlugin.RequestTapjoyConnect(GetTapjoyAppID(), GetTapjoyAppSecretKey());
		TapjoyPlugin.InitVideoAd();
		TapjoyPlugin.SetUserDefinedColorWithIntValue(21913);
		tapjoyInitialized = true;
	}

	public string GetTapjoyAppID()
	{
		string result = null;
		if (bundleVersion.Equals(GHConst.BUNDLE_FREE))
		{
			result = "fa8ab371-d84e-4a5a-b6f5-c002072db91b";
		}
		else if (bundleVersion == GHConst.BUNDLE_HD)
		{
			result = "4859ea93-a5e9-4030-a716-59e0091ef0c1";
		}
		else if (bundleVersion.Equals(GHConst.BUNDLE_ANDROID))
		{
			result = "b7115ca2-72c5-4a06-b2a6-076839b71140";
		}
		return result;
	}

	public string GetTapjoyActionKillBossID()
	{
		string result = null;
		if (bundleVersion.Equals(GHConst.BUNDLE_FREE))
		{
			result = "1bab8448-105e-4c7f-b627-1fe97f5d611f";
		}
		else if (bundleVersion == GHConst.BUNDLE_HD)
		{
			result = "6cdc5a63-8168-471d-960c-45f764945814";
		}
		else if (bundleVersion.Equals(GHConst.BUNDLE_ANDROID))
		{
			result = "6c0ad96c-b167-462b-aff5-a00857019374";
		}
		return result;
	}

	public string GetTapjoyAppSecretKey()
	{
		string result = null;
		if (bundleVersion.Equals(GHConst.BUNDLE_FREE))
		{
			result = "7gutEP2ewR7531w4Mdti";
		}
		else if (bundleVersion == GHConst.BUNDLE_HD)
		{
			result = "HX67duUFeyPXmS3yPpJN";
		}
		else if (bundleVersion.Equals(GHConst.BUNDLE_ANDROID))
		{
			result = "sg4WMaW8Wtu9jQatMicI";
		}
		return result;
	}

	public string GetTapjoyEarnLink()
	{
		string result = string.Empty;
		if (bundleVersion.Equals(GHConst.BUNDLE_FREE))
		{
			result = "https://www.tapjoy.com/earn/b4e0dca0fc2cdc02a252af614a46010cebd47bb7d5cd4e796ac5073790cb4f0ac80ebd99efd99eb9b6f47048ae553c74";
		}
		else if (bundleVersion == GHConst.BUNDLE_HD)
		{
			result = "https://www.tapjoy.com/earn/1c7cd5542c6dc250c597a9302d33ef786fd7bd9f0be4a6686d7ac58d465827a1014303b79dcac21d89b03aa9e83494c3";
		}
		else if (bundleVersion == GHConst.BUNDLE_ANDROID)
		{
			result = "https://www.tapjoy.com/earn/99ba8cc7cad73e842cb2fa46216426f6a6613ee242a7fdcc59a85dbd633df361dc0a381c198bde84e0326a119de12f88";
		}
		return result;
	}

	public IEnumerator UpdateTapjoyUserBalance()
	{
		if (tapjoyInitialized && !queryingTapPoints && HasInternet())
		{
			queryingTapPoints = true;
			TapjoyPlugin.GetTapPoints();
			yield return null;
		}
	}

	public IEnumerator UpdateSponsorPayBalance()
	{
		if (!sponsorPayScript.isQuerying && HasInternet())
		{
			sponsorPayScript.requestNewCoins();
			yield return null;
		}
	}

	public void TapPointsLoaded(string message)
	{
		queryingTapPoints = false;
		tapjoyRewardCoins = TapjoyPlugin.QueryTapPoints();
		if (tapjoyRewardCoins > 0)
		{
			MonoBehaviour.print("Showing tapjoy diamond reward panel:" + tapjoyRewardCoins);
			ShowDiamondRewardPanel(tapjoyRewardCoins);
		}
	}

	public void TapPointsLoadedError(string message)
	{
		MonoBehaviour.print("TapPointsLoadedError: " + message);
	}

	public void TapPointsAwarded(string message)
	{
		MonoBehaviour.print("TapPointsAwarded: " + message);
	}

	private void CheckingGamesOkayButtonDelegate(IUIObject obj)
	{
		GHUtility.PlaySound(Sound.SoundPurchase);
		new MessageAddCash(checkingGamesRewardAmount);
		new MessageCreateCoins(15f);
		UnityEngine.Object.DestroyObject(obj.transform.parent.gameObject);
		saveFile.coinsEarnt_Tapjoy += (int)checkingGamesRewardAmount;
	}

	public void ShowCheckingGamesRewardPanel(float iCoins)
	{
		GameObject gameObject = null;
		checkingGamesRewardAmount = iCoins;
		gameObject = GHUtility.AlertPanel(GetLocalizedString(17) + " " + GetLocalizedString(3) + " " + iCoins + " " + GetLocalizedString(4) + "!", GetLocalizedString(16));
		UIButton component = gameObject.transform.FindChild("OkayButton").GetComponent<UIButton>();
		component.SetValueChangedDelegate(CheckingGamesOkayButtonDelegate);
		UIButton component2 = gameObject.transform.FindChild("CloseButton").GetComponent<UIButton>();
		component2.SetValueChangedDelegate(CheckingGamesOkayButtonDelegate);
	}

	public void ShowRewardPanel(float iCoins)
	{
		GameObject gameObject = null;
		tapjoyRewardCoins = (int)iCoins;
		gameObject = GHUtility.AlertPanel(GetLocalizedString(18) + " " + GetLocalizedString(3) + " " + iCoins + " " + GetLocalizedString(4) + "!", GetLocalizedString(16));
		UIButton component = gameObject.transform.FindChild("OkayButton").GetComponent<UIButton>();
		component.SetValueChangedDelegate(TapjoyOkayButtonDelegate);
		UIButton component2 = gameObject.transform.FindChild("CloseButton").GetComponent<UIButton>();
		component2.SetValueChangedDelegate(TapjoyOkayButtonDelegate);
	}

	private void TapjoyOkayButtonDelegate(IUIObject obj)
	{
		TapjoyPlugin.SpendTapPoints(tapjoyRewardCoins);
		saveFile.coinsEarnt_Tapjoy += tapjoyRewardCoins;
		GHUtility.PlaySound(Sound.SoundPurchase);
		new MessageAddCash(tapjoyRewardCoins);
		new MessageCreateCoins(15f);
		UnityEngine.Object.DestroyObject(obj.transform.parent.gameObject);
	}

	public void ShowDiamondRewardPanel(float iDiamonds)
	{
		GameObject gameObject = null;
		currentDiamondReward = iDiamonds;
		TapjoyPlugin.SpendTapPoints((int)currentDiamondReward);
		gameObject = GHUtility.AlertPanel(GetLocalizedString(18) + " " + GetLocalizedString(3) + " " + (int)iDiamonds + " " + GetDiamondLocalization((int)iDiamonds) + "!", GetLocalizedString(16));
		UIButton component = gameObject.transform.FindChild("OkayButton").GetComponent<UIButton>();
		component.SetValueChangedDelegate(DiamondRewardPanelOkayButtonDelegate);
		UIButton component2 = gameObject.transform.FindChild("CloseButton").GetComponent<UIButton>();
		component2.SetValueChangedDelegate(DiamondRewardPanelOkayButtonDelegate);
	}

	private void DiamondRewardPanelOkayButtonDelegate(IUIObject obj)
	{
		GHUtility.PlaySound(Sound.SoundPurchase);
		int num = 5;
		if (currentDiamondReward < (float)num)
		{
			new MessageCreateDiamonds(currentDiamondReward);
		}
		else
		{
			new MessageCreateDiamonds(num);
			new MessageAddDiamond(currentDiamondReward - (float)num);
		}
		UnityEngine.Object.DestroyObject(obj.transform.parent.gameObject);
	}

	public void ShowCoinRewardPanel(float iCoins)
	{
		if (!(iCoins < 1f))
		{
			GameObject gameObject = null;
			currentCoinReward = iCoins;
			gameObject = GHUtility.AlertPanel(GetLocalizedString(18) + " " + GetLocalizedString(3) + " " + (int)iCoins + " " + GetLocalizedString(4) + "!", GetLocalizedString(16));
			UIButton component = gameObject.transform.FindChild("OkayButton").GetComponent<UIButton>();
			component.SetValueChangedDelegate(CoinRewardPanelOkayButtonDelegate);
			UIButton component2 = gameObject.transform.FindChild("CloseButton").GetComponent<UIButton>();
			component2.SetValueChangedDelegate(CoinRewardPanelOkayButtonDelegate);
		}
	}

	private void CoinRewardPanelOkayButtonDelegate(IUIObject obj)
	{
		GHUtility.PlaySound(Sound.SoundPurchase);
		int num = 15;
		if (currentCoinReward < (float)num)
		{
			new MessageCreateCoins(currentCoinReward);
		}
		else
		{
			new MessageCreateCoins(num);
			new MessageAddCash(currentCoinReward - (float)num);
		}
		UnityEngine.Object.DestroyObject(obj.transform.parent.gameObject);
	}

	private void GetServerURL()
	{
		if (isTestMode || isSuperMode)
		{
			baseGHServerURL = "http://www.gamehivegames.com/KTB/Android/";
		}
		else
		{
			baseGHServerURL = "http://www.gamehivegames.com/KTB/Android/";
		}
	}

	private void UpdatePlayerInfo()
	{
		if (!(baseGHServerURL == string.Empty))
		{
			StartCoroutine(UpdatePlayerInfoEnum());
		}
	}

	private IEnumerator UpdatePlayerInfoEnum()
	{
		MonoBehaviour.print("GH: updating player info");
		string url = baseGHServerURL + "PlayerLogin.php";
		WWWForm form = new WWWForm();
		form.AddField("GHID", GH_UDID);
		form.AddField("IMEI_ID", saveFile.IMEI_ID);
		form.AddField("deviceType", deviceType.ToString());
		form.AddField("STATS_CurrentVersion", GHConst.APP_VERSION);
		form.AddField("STATS_CoinCount", Coins.ToString());
		form.AddField("STATS_DiamondCount", Diamonds.ToString());
		form.AddField("STATS_KillCount", saveFile.totalDieCount.ToString());
		form.AddField("STATS_IAPCount", saveFile.IAP_Count.ToString());
		form.AddField("STATS_IAPAmount", saveFile.IAP_Amount.ToString());
		form.AddField("STATS_WeaponsBought", saveFile.weaponsBought.ToString());
		form.AddField("STATS_WeaponsUpgraded", saveFile.weaponsUpgraded.ToString());
		form.AddField("STATS_FirstIAPPurchaseTime", saveFile.firstIAPPurchaseTime.ToString());
		form.AddField("STATS_FirstIAPItem", saveFile.firstIAPItem.ToString());
		form.AddField("STATS_TimePlayed", saveFile.timeElapsed.ToString());
		if (Application.isEditor)
		{
			form.AddField("isTestUser", "1");
		}
		else
		{
			form.AddField("isTestUser", isTestMode.ToString());
		}
		WWW www = new WWW(url, form);
		yield return www;
		if (www.error == null)
		{
			if (www.text == string.Empty)
			{
				MonoBehaviour.print("No result returned. Don't do anything...(UpdatePlayerInfoEnum)");
			}
			else if (MiniJSON.jsonDecode(www.text) == null)
			{
				MonoBehaviour.print("error in parsing the www.text (Probably page missing)");
			}
			else if (MiniJSON.jsonDecode(www.text) is Hashtable responseData)
			{
				float pushDiamondReward = 0f;
				float pushCoinReward = 0f;
				float.TryParse(TryGettingResponseData(responseData, "DiamondRewardAmount"), out pushDiamondReward);
				float.TryParse(TryGettingResponseData(responseData, "CoinRewardAmount"), out pushCoinReward);
				GH_UDID = TryGettingResponseData(responseData, "GHID");
				bool.TryParse(TryGettingResponseData(responseData, "IsTestUser"), out saveFile.isTestUser);
				if (saveFile.isTestUser)
				{
					SetTestUserPrivileges();
				}
				if ((pushDiamondReward >= 1f || pushCoinReward > 1f) && currentBossRef != null)
				{
					currentBossRef.SetHasCrown(iHasCrown: true, pushDiamondReward, pushCoinReward);
				}
				MonoBehaviour.print("GH: Done updating player info");
			}
			else
			{
				MonoBehaviour.print("GH: var page not reacting.");
			}
		}
		serverVarsChecked = true;
	}

	public void UpdatePlayerLastRatedVersion()
	{
		if (!(baseGHServerURL == string.Empty))
		{
			string url = baseGHServerURL + "UpdateLastRatedVersion.php";
			WWWForm wWWForm = new WWWForm();
			wWWForm.AddField("GHID", GH_UDID);
			wWWForm.AddField("appVersion", GHConst.APP_VERSION);
			new WWW(url, wWWForm);
		}
	}

	public void PromptGHID()
	{
		if (!(baseGHServerURL == string.Empty))
		{
			int num = 8;
			if (num > GH_UDID.Length)
			{
				num = GH_UDID.Length;
			}
			GHUtility.AlertPanel("\n\n" + GH_UDID.Substring(0, num), "Game Hive ID");
			string url = baseGHServerURL + "LogCustomerService.php";
			WWWForm wWWForm = new WWWForm();
			wWWForm.AddField("GHID", GH_UDID);
			new WWW(url, wWWForm);
		}
	}

	public void SetTestUserPrivileges()
	{
		GHUtility.AlertPanel("You are running tester mode. If this is not expected, please contact admin@gamehive.com immediately. Thank you.");
		saveFile.dieCountToShowDiamond = 0;
		if (Coins < 100000f)
		{
			new MessageAddCash(100000f);
		}
		if (Diamonds < 10000f)
		{
			new MessageAddDiamond(10000f);
		}
	}

	public void CheckForCrownBoss(bool iNeedToClearReward)
	{
		if (!isQueryingForCrownBoss)
		{
			StartCoroutine(CheckForCrownBossIEnum(iNeedToClearReward));
		}
	}

	private IEnumerator CheckForCrownBossIEnum(bool iNeedToClearReward)
	{
		isQueryingForCrownBoss = true;
		string url = baseGHServerURL + "CheckForCrownBoss.php";
		WWWForm form = new WWWForm();
		form.AddField("GHID", GH_UDID);
		form.AddField("NeedToClearReward", iNeedToClearReward.ToString());
		WWW www = new WWW(url, form);
		yield return www;
		isQueryingForCrownBoss = false;
		if (www.error != null)
		{
			yield break;
		}
		if (www.text == string.Empty)
		{
			MonoBehaviour.print("No result returned. Don't do anything...(CheckForCrownBossIEnum)");
		}
		else if (MiniJSON.jsonDecode(www.text) == null)
		{
			MonoBehaviour.print("error in parsing the www.text (Probably page missing)");
		}
		else if (MiniJSON.jsonDecode(www.text) is Hashtable responseData)
		{
			float pushDiamondReward = 0f;
			float pushCoinReward = 0f;
			float.TryParse(TryGettingResponseData(responseData, "DiamondRewardAmount"), out pushDiamondReward);
			float.TryParse(TryGettingResponseData(responseData, "CoinRewardAmount"), out pushCoinReward);
			if ((pushDiamondReward >= 1f || pushCoinReward > 1f) && currentBossRef != null)
			{
				currentBossRef.SetHasCrown(iHasCrown: true, pushDiamondReward, pushCoinReward);
			}
			MonoBehaviour.print("GH: Done checking crowned boss");
		}
		else
		{
			MonoBehaviour.print("GH: var page not reacting.");
		}
	}

	private bool CheckIfNeedDiamondCrown()
	{
		return true;
	}

	private void CreateAllWeaponsInfo()
	{
		string path = "Documents/WeaponInfo";
		StringReader stringReader = null;
		TextAsset textAsset = (TextAsset)Resources.Load(path, typeof(TextAsset));
		stringReader = new StringReader(textAsset.text);
		if (stringReader == null)
		{
			Debug.Log("WeaponInfo.txt not found or not readable");
			return;
		}
		List<WeaponInfo>[] array = new List<WeaponInfo>[GHConst.WEAPON_CATEGORY_COUNT];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = new List<WeaponInfo>();
		}
		string text = stringReader.ReadLine();
		while ((text = stringReader.ReadLine()) != null)
		{
			if (text.Trim() == string.Empty)
			{
				continue;
			}
			string[] array2 = ParseRow(text);
			if (array2[0].Trim() == "WeaponType" || array2[0].Trim() == string.Empty)
			{
				continue;
			}
			string text2 = array2[0].Trim();
			object @enum = GHUtility.GetEnum(typeof(WeaponType), text2);
			if (@enum == null)
			{
				Debug.LogError(text2 + " is not found in GHConst.WeaponType!");
				continue;
			}
			string text3 = array2[2].Trim();
			object enum2 = GHUtility.GetEnum(typeof(WeaponCategory), text3);
			if (enum2 == null)
			{
				Debug.LogError(text3 + " is not found in GHConst.WeaponCategory!");
				continue;
			}
			WeaponInfo weaponInfo = new WeaponInfo();
			weaponInfo.WeaponType = (WeaponType)(int)@enum;
			weaponInfo.WeaponName[0] = array2[1].Trim();
			weaponInfo.WeaponCategory = (WeaponCategory)(int)enum2;
			weaponInfo.CurrentLevel = Convert.ToInt32(array2[3]);
			weaponInfo.MaxLevel = Convert.ToInt32(array2[4]);
			float num = (float)Convert.ToDouble(array2[5]);
			float num2 = (float)Convert.ToDouble(array2[6]);
			float num3 = (float)Convert.ToDouble(array2[7]);
			float[] costCoin = new float[3] { num, num2, num3 };
			weaponInfo.CostCoin = costCoin;
			weaponInfo.CostRealMoney = (float)Convert.ToDouble(array2[8]);
			weaponInfo.WeaponName[1] = array2[11].Trim();
			weaponInfo.WeaponName[2] = array2[12].Trim();
			weaponInfo.WeaponName[3] = array2[13].Trim();
			weaponInfo.WeaponName[4] = array2[14].Trim();
			weaponInfo.WeaponName[5] = array2[15].Trim();
			weaponInfo.WeaponName[6] = array2[16].Trim();
			weaponInfo.WeaponName[7] = array2[17].Trim();
			weaponInfo.WeaponName[8] = array2[18].Trim();
			int weaponCategory = (int)weaponInfo.WeaponCategory;
			bool flag = false;
			if (addTestWeapons)
			{
				flag = true;
			}
			else if (!(num <= 1f) || weaponInfo.CurrentLevel != -1 || !(weaponInfo.CostRealMoney < 1f))
			{
				flag = true;
			}
			if (flag)
			{
				this.weaponInfo[weaponInfo.WeaponType] = weaponInfo;
				array[weaponCategory].Add(weaponInfo);
			}
		}
		for (int j = 0; j < GHConst.WEAPON_CATEGORY_COUNT; j++)
		{
			List<WeaponInfo> list = array[j];
			weaponInfoOrder[j] = list.ToArray();
		}
	}

	public WeaponInfo[] GetWeaponList(WeaponCategory category)
	{
		return weaponInfoOrder[(int)category];
	}

	public int GetWeaponLevel(WeaponType weaponType)
	{
		if (weaponInfo.ContainsKey(weaponType))
		{
			return weaponInfo[weaponType].CurrentLevel;
		}
		return -1;
	}

	public int[] GetAllWeaponLevels()
	{
		int[] array = new int[GHConst.WEAPON_COUNT];
		foreach (WeaponType key in WeaponInfo.Keys)
		{
			int num = (int)key;
			if (num >= array.Length)
			{
				Debug.LogError(string.Concat(weaponInfo[key].WeaponName, " is not found in saveFile. It is NEW!!"));
			}
			else
			{
				array[num] = weaponInfo[key].CurrentLevel;
			}
		}
		return array;
	}

	private void LoadAllWeaponLevels(int[] levelsFromSaveFile)
	{
		foreach (WeaponType key in WeaponInfo.Keys)
		{
			int num = (int)key;
			if (weaponInfo[key] == null)
			{
				MonoBehaviour.print("weapon not found");
			}
			else if (num < levelsFromSaveFile.Length)
			{
				weaponInfo[key].CurrentLevel = levelsFromSaveFile[num];
				if (isTestMode)
				{
					MonoBehaviour.print("Maxing all weapon levels in test mode");
					weaponInfo[key].CurrentLevel = 2;
				}
			}
		}
	}

	public string[] GetMostRecentWeapons()
	{
		return mostRecentWeapons;
	}

	public bool[] GetFavWeapons()
	{
		return favWeapons;
	}

	public bool IsMenuOpen()
	{
		bool result = false;
		if (hud != null && hud.isMenuOpened)
		{
			result = true;
		}
		return result;
	}

	private void UpdateHudReviveCount()
	{
		hud.UpdateReviveCount();
	}

	private string[] GetMostRecentWeaponsFromHUD()
	{
		if (hud != null)
		{
			mostRecentWeapons = hud.GetMostRecentWeapons();
		}
		return mostRecentWeapons;
	}

	private bool[] GetFavWeaponsFromHUD()
	{
		if (hud != null)
		{
			favWeapons = hud.GetFavWeaponsInMostRecentList();
		}
		return favWeapons;
	}

	private int[] GetBossDieCount()
	{
		int[] array = new int[Enum.GetNames(typeof(CostumeType)).Length];
		foreach (CostumeType key in bossDieCount.Keys)
		{
			if ((int)key < array.Length)
			{
				array[(int)key] = bossDieCount[key];
			}
		}
		return array;
	}

	public void IncrementWeaponsBought()
	{
		if (weaponsBought == 8)
		{
			LogFlurryEvent("FLURRY_EVENT_FAST_COIN_ENDED");
		}
		if (weaponsBought == 2)
		{
			LogFlurryEvent("FLURRY_EVENT_FIRST_WEAPON_PURCHASE");
		}
		LogFlurryEvent("FLURRY_EVENT_WEAPON_PURCHASE");
		weaponsBought++;
	}

	public void IncrementWeaponsUpgrade()
	{
		weaponsUpgraded++;
	}

	public int GetWeaponsUpgraded()
	{
		return weaponsUpgraded;
	}

	public void DowngradeAllWeapons()
	{
		for (int i = 0; i < GHConst.WEAPON_COUNT; i++)
		{
			if (this.weaponInfo.ContainsKey((WeaponType)i))
			{
				WeaponInfo weaponInfo = this.weaponInfo[(WeaponType)i];
				weaponInfo.CurrentLevel = 0;
			}
		}
	}

	public void ChangeLanguage(Language iLanguage)
	{
		playerLanguage = iLanguage;
		MonoBehaviour.print("Language Selected:" + iLanguage);
	}

	public string ConvertLanguageToShort(Language iLanguage)
	{
		string result = string.Empty;
		switch (iLanguage)
		{
		case Language.English:
			result = string.Empty;
			break;
		case Language.Chinese_Trad:
			result = "chTrad";
			break;
		case Language.Chinese_Simp:
			result = "chSimp";
			break;
		case Language.German:
			result = "de";
			break;
		case Language.French:
			result = "fr";
			break;
		case Language.Swedish:
			result = "sw";
			break;
		case Language.Spanish:
			result = "es";
			break;
		case Language.Japanese:
			result = "ja";
			break;
		case Language.Korean:
			result = "ko";
			break;
		}
		return result;
	}

	public int GetTutorialCount(TutorialType iTutorial)
	{
		return tutorialSave[(int)iTutorial];
	}

	private bool checkIfThereAreMoreSequenceTutorial()
	{
		if (tutorialSave[3] > 0)
		{
			return false;
		}
		return true;
	}

	public void IncrementTutorialCount(TutorialType iTutorial)
	{
		tutorialSave[(int)iTutorial]++;
		if (saveFile.isInTutorialSequence && !checkIfThereAreMoreSequenceTutorial())
		{
			saveFile.isInTutorialSequence = false;
		}
	}

	public bool IsInTutorialSequence()
	{
		return saveFile.isInTutorialSequence;
	}

	private void ResetTutorials()
	{
		for (int i = 0; i < GHConst.TUTORIAL_TYPE_COUNT; i++)
		{
			tutorialSave[i] = 0;
		}
	}

	private void CompleteTutorials()
	{
		for (int i = 0; i < GHConst.TUTORIAL_TYPE_COUNT; i++)
		{
			tutorialSave[i] = 10;
		}
	}

	public int GetCurrentHeartPrice()
	{
		int storeItemPurchaseCount = GetStoreItemPurchaseCount(StoreItem.Revive);
		int num = 0;
		if (storeItemPurchaseCount < 6)
		{
			return 100;
		}
		if (storeItemPurchaseCount < 12)
		{
			return 200;
		}
		if (storeItemPurchaseCount < 18)
		{
			return 350;
		}
		if (storeItemPurchaseCount < 24)
		{
			return 500;
		}
		if (storeItemPurchaseCount < 30)
		{
			return 700;
		}
		return 900;
	}

	public bool IsBossMale(CostumeType iCostumeType)
	{
		if (iCostumeType == CostumeType.BossAmber || iCostumeType == CostumeType.BossHeather || iCostumeType == CostumeType.BossJin)
		{
			return false;
		}
		return true;
	}

	public void IncrementStoreItemPurchaseCount(StoreItem iStoreItem)
	{
		storePurchaseCount[(int)iStoreItem]++;
	}

	public int GetStoreItemPurchaseCount(StoreItem iStoreItem)
	{
		return storePurchaseCount[(int)iStoreItem];
	}

	private void CreateAllStoreItems()
	{
		string path = "Documents/StoreInfo";
		StringReader stringReader = null;
		TextAsset textAsset = (TextAsset)Resources.Load(path, typeof(TextAsset));
		stringReader = new StringReader(textAsset.text);
		if (stringReader == null)
		{
			Debug.Log("StoreInfo.txt not found or not readable");
			return;
		}
		string text = stringReader.ReadLine();
		while ((text = stringReader.ReadLine()) != null)
		{
			if (text.Trim() == string.Empty)
			{
				continue;
			}
			string[] array = ParseRow(text);
			if (array[0].Trim() == "Key")
			{
				continue;
			}
			string text2 = array[0];
			object @enum = GHUtility.GetEnum(typeof(StoreItem), text2);
			if (@enum != null)
			{
				object obj = GHUtility.GetEnum(typeof(StoreCategory), array[2].Trim());
				if (obj == null)
				{
					MonoBehaviour.print("StoreCategory: " + array[2] + " not found for storeItem:" + text2 + ". Putting it into Coin Category by default.");
					obj = StoreCategory.Coin;
				}
				StoreItemRecord storeItemRecord = new StoreItemRecord();
				storeItemRecord.storeItem = (StoreItem)(int)@enum;
				storeItemRecord.displayName[0] = array[1].Trim();
				storeItemRecord.storeCategory = (StoreCategory)(int)obj;
				storeItemRecord.description[0] = array[3].Trim();
				storeItemRecord.isConsumable = Convert.ToBoolean(array[4]);
				storeItemRecord.costCoins = (float)Convert.ToDouble(array[5]);
				storeItemRecord.costRealMoney = (float)Convert.ToDouble(array[6]);
				storeItemRecord.descriptionUsage = array[7].Trim();
				storeItemRecord.displayName[1] = array[8].Trim();
				storeItemRecord.description[1] = array[9].Trim();
				storeItemRecord.displayName[2] = array[10].Trim();
				storeItemRecord.description[2] = array[11].Trim();
				storeItemRecord.displayName[3] = array[12].Trim();
				storeItemRecord.description[3] = array[13].Trim();
				storeItemRecord.displayName[4] = array[14].Trim();
				storeItemRecord.description[4] = array[15].Trim();
				storeItemRecord.displayName[5] = array[16].Trim();
				storeItemRecord.description[5] = array[17].Trim();
				storeItemRecord.displayName[6] = array[18].Trim();
				storeItemRecord.description[6] = array[19].Trim();
				storeItemRecord.displayName[7] = array[20].Trim();
				storeItemRecord.description[7] = array[21].Trim();
				storeItemRecord.displayName[8] = array[22].Trim();
				storeItemRecord.description[8] = array[23].Trim();
				storeItemRecords[text2] = storeItemRecord;
			}
		}
	}

	private IEnumerator DecrementPSCount()
	{
		yield return new WaitForSeconds(minPSDelta);
		currentPSCount--;
	}

	public GameObject InstantiatePS(GameObject iPrefab, Vector3 iPosition, Quaternion iRotation)
	{
		GameObject result = null;
		if (iPrefab == null)
		{
			return null;
		}
		if (currentPSCount < MAX_PS)
		{
			currentPSCount++;
			StartCoroutine(DecrementPSCount());
			result = UnityEngine.Object.Instantiate(iPrefab, iPosition, iRotation) as GameObject;
		}
		return result;
	}

	private IEnumerator DecrementRemainCount()
	{
		yield return new WaitForSeconds(minRemainDelta);
		currentRemainCount--;
	}

	public GameObject CreateFruitRemains(GameObject iPrefab, Transform iObjectToAttach, Vector3 iPosition, float iRandomScale)
	{
		if (currentRemainCount < MAX_REMAIN)
		{
			currentRemainCount++;
			StartCoroutine(DecrementRemainCount());
			GameObject gameObject = UnityEngine.Object.Instantiate(iPrefab, iPosition, Quaternion.identity) as GameObject;
			float num = Random.Range(iRandomScale, 1f);
			Vector3 localScale = new Vector3(num, num, num);
			gameObject.transform.localScale = localScale;
			float num2 = 180f;
			Vector3 zero = Vector3.zero;
			zero.z = Random.Range(0f - num2, num2);
			gameObject.transform.eulerAngles = zero;
			gameObject.transform.parent = iObjectToAttach;
			return gameObject;
		}
		return null;
	}

	public GameObject CreateFruitRemains(GameObject iPrefab, Transform iObjectToAttach, Vector3 iPosition, float iRandomScale, Color iColor)
	{
		if (currentRemainCount < MAX_REMAIN)
		{
			currentRemainCount++;
			StartCoroutine(DecrementRemainCount());
			GameObject gameObject = UnityEngine.Object.Instantiate(iPrefab, iPosition, Quaternion.identity) as GameObject;
			tk2dSprite component = gameObject.GetComponent<tk2dSprite>();
			if (component != null)
			{
				component.color = iColor;
			}
			float num = Random.Range(iRandomScale, 1f);
			Vector3 localScale = new Vector3(num, num, num);
			gameObject.transform.localScale = localScale;
			float num2 = 180f;
			Vector3 zero = Vector3.zero;
			zero.z = Random.Range(0f - num2, num2);
			gameObject.transform.eulerAngles = zero;
			gameObject.transform.parent = iObjectToAttach;
			return gameObject;
		}
		return null;
	}

	private void CreateAllObjectivesInfo()
	{
		string path = "Documents/objectives";
		StringReader stringReader = null;
		TextAsset textAsset = (TextAsset)Resources.Load(path, typeof(TextAsset));
		stringReader = new StringReader(textAsset.text);
		if (stringReader == null)
		{
			Debug.Log("objectives.txt not found or not readable");
			return;
		}
		string text;
		while ((text = stringReader.ReadLine()) != null)
		{
			if (!(text.Trim() == string.Empty))
			{
				string[] array = text.Split(',');
				int key = Convert.ToInt32(array[0]);
				ObjRecord objRecord = default(ObjRecord);
				objRecord.setIndex = Convert.ToInt32(array[0]);
				objRecord.objIndex = Convert.ToInt32(array[1]);
				objRecord.description = array[2].Trim();
				objRecord.isCompleted = Convert.ToBoolean(array[3]);
				if (!objectives.ContainsKey(key))
				{
					ObjRecord[] array2 = new ObjRecord[3];
					array2[objRecord.objIndex] = objRecord;
					objectives.Add(key, array2);
				}
				else
				{
					ObjRecord[] array3 = objectives[key];
					array3[objRecord.objIndex] = objRecord;
				}
			}
		}
	}

	public ObjRecord[] getObjRecords(int objSet)
	{
		ObjRecord[] array = objectives[objSet];
		if (array == null || array.Length == 0)
		{
			MonoBehaviour.print("Does NOT contain objective set");
			return null;
		}
		return objectives[objSet];
	}

	public bool isObjSetCompleted(int objSet)
	{
		ObjRecord[] array = objectives[objSet];
		if (array == null || array.Length == 0)
		{
			MonoBehaviour.print("Does NOT contain objective set");
			return false;
		}
		ObjRecord[] array2 = array;
		for (int i = 0; i < array2.Length; i++)
		{
			ObjRecord objRecord = array2[i];
			MonoBehaviour.print("recs complete: " + objRecord.isCompleted);
			if (!objRecord.isCompleted)
			{
				return false;
			}
		}
		return true;
	}

	public bool isObjCompleted(int objSet, int objIndex)
	{
		ObjRecord[] array = objectives[objSet];
		if (array == null || array.Length == 0 || objIndex >= array.Length)
		{
			MonoBehaviour.print("Does NOT contain objective set");
			return false;
		}
		return array[objIndex].isCompleted;
	}

	public string ObjDescription(int objSet, int objIndex)
	{
		ObjRecord[] array = objectives[objSet];
		if (array == null || array.Length == 0 || objIndex >= array.Length)
		{
			MonoBehaviour.print("Does NOT contain objective set");
			return string.Empty;
		}
		return array[objIndex].description;
	}

	public bool UnlockObjective(int objSet, int objIndex)
	{
		if (objSet == CurrentObjSet)
		{
			ObjRecord[] array = objectives[objSet];
			array[objIndex].isCompleted = true;
			return true;
		}
		return false;
	}

	private string[] ParseRow(string input)
	{
		string[] array = new string[100];
		string[] array2 = input.Split(',');
		bool flag = false;
		string text = string.Empty;
		int num = 0;
		for (int i = 0; i < array2.Length; i++)
		{
			if (!flag)
			{
				if (array2[i].Equals(string.Empty))
				{
					text = string.Empty;
				}
				else if (array2[i].Substring(0, 1).Equals("\""))
				{
					if (array2[i].Substring(array2[i].Length - 1, 1) == "\"")
					{
						text = array2[i].Substring(1, array2[i].Length - 2);
					}
					else
					{
						flag = true;
						text = array2[i].Substring(1);
					}
				}
				else
				{
					text = array2[i];
				}
			}
			else if (!array2[i].Equals(string.Empty))
			{
				if (array2[i].Substring(array2[i].Length - 1, 1) == "\"")
				{
					flag = false;
					text = text + "," + array2[i].Substring(0, array2[i].Length - 1);
				}
				else
				{
					text = text + "," + array2[i];
				}
			}
			if (!flag)
			{
				array[num] = text;
				num++;
			}
		}
		return array;
	}

	public string GetHint(int iIndex)
	{
		return allHints[iIndex].hintDescription[(int)playerLanguage];
	}

	public string getNextHint()
	{
		int iIndex = Random.Range(14, 26);
		return GetHint(iIndex);
	}

	private void loadHints()
	{
		string path = "Documents/hints";
		StringReader stringReader = null;
		TextAsset textAsset = (TextAsset)Resources.Load(path, typeof(TextAsset));
		stringReader = new StringReader(textAsset.text);
		if (stringReader == null)
		{
			Debug.Log("hints.txt not found or not readable");
			return;
		}
		List<HintsRecord> list = new List<HintsRecord>();
		bool flag = true;
		string text;
		while ((text = stringReader.ReadLine()) != null)
		{
			if (flag)
			{
				flag = false;
			}
			else if (!(text.Trim() == string.Empty))
			{
				string[] array = ParseRow(text);
				HintsRecord hintsRecord = new HintsRecord();
				hintsRecord.hintDescription = new string[GHConst.TUTORIAL_TYPE_COUNT];
				hintsRecord.hintIndex = Convert.ToInt32(array[0]);
				hintsRecord.hintDescription[0] = array[1];
				hintsRecord.hintDescription[1] = array[2];
				hintsRecord.hintDescription[2] = array[3];
				hintsRecord.hintDescription[3] = array[4];
				hintsRecord.hintDescription[4] = array[5];
				hintsRecord.hintDescription[5] = array[6];
				hintsRecord.hintDescription[6] = array[7];
				hintsRecord.hintDescription[7] = array[8];
				hintsRecord.hintDescription[8] = array[9];
				list.Add(hintsRecord);
			}
		}
		allHints = list.ToArray();
	}

	public void ShowBrightLight(float iIntensity, float iFadeInDur, float iFadeStayDur, float iFadeOutDur)
	{
		foregroundController.ShowBrightLight(iIntensity, iFadeInDur, iFadeStayDur, iFadeOutDur);
	}

	public void FadeBlackCircle(float iIntensity, float iFadeInDur)
	{
		foregroundController.FadeBlackCircle(iIntensity, iFadeInDur);
	}

	public Vector2 GetCenterPointOfScreen()
	{
		return new Vector2(Screen.width / 2, Screen.height / 2);
	}

	public int GetFreeCoinsTaskCount()
	{
		int num = 0;
		for (int i = 0; i < freeCoinsTasksShownCount.Length; i++)
		{
			if (freeCoinsTasksShownCount[i] < 7 && i != 5)
			{
				num++;
			}
		}
		return num;
	}

	public void ShowFreeCoinsTasks(bool showOnlyTask)
	{
		bool flag = false;
		bool flag2 = true;
		if (GetFreeCoinsTaskCount() > 0)
		{
			if ((double)Random.value < 0.7)
			{
				flag = true;
			}
			if (showOnlyTask)
			{
				flag = true;
			}
			if (!CanShowDiamonds())
			{
				flag = true;
			}
		}
		if (flag)
		{
			int num = freeCoinsTasksShownCount.Length;
			for (int i = 0; i < num; i++)
			{
				int num2 = (i + currentTask) % num;
				if (freeCoinsTasksShownCount[num2] < 7)
				{
					FreeCoinsTaskType freeCoinsTaskType = (FreeCoinsTaskType)num2;
					string text = string.Empty;
					switch (freeCoinsTaskType)
					{
					case FreeCoinsTaskType.facebook:
						text = GetLocalizedString(6) + "\n" + GHConst.FREE_COINS_TASK_AMOUNT_BIG + " " + GetLocalizedString(4) + "!";
						break;
					case FreeCoinsTaskType.ghWebsite:
						text = GetLocalizedString(8) + "\n" + GHConst.FREE_COINS_TASK_AMOUNT_BIG + " " + GetLocalizedString(4) + "!";
						break;
					case FreeCoinsTaskType.giftThisApp:
						text = GetLocalizedString(9) + "\n" + GHConst.FREE_COINS_TASK_AMOUNT_BIG + " " + GetLocalizedString(4) + "!";
						break;
					case FreeCoinsTaskType.twitter:
						text = GetLocalizedString(10) + "\n" + GHConst.FREE_COINS_TASK_AMOUNT_BIG + " " + GetLocalizedString(4) + "!";
						break;
					}
					if (!text.Equals(string.Empty))
					{
						currentTask = num2;
						ShowFreeCoinsTask(text, freeCoinsTaskType);
						flag2 = false;
						break;
					}
				}
			}
		}
		if (!flag2)
		{
			return;
		}
		if (saveFile.canViewAdsCount <= 0 && showComeBackTomorrow)
		{
			showComeBackTomorrow = false;
			GHUtility.AlertPanel(GetLocalizedString(15), GetLocalizedString(13));
			return;
		}
		float value = Random.value;
		if (value < saveFile.freeCoinsAdsAarki)
		{
			StopCoroutine("ShowAarkiOfferWall");
			StartCoroutine("ShowAarkiOfferWall");
		}
		else if (value < saveFile.freeCoinsAdsAarki + saveFile.freeCoinsAdsFlurry + saveFile.freeCoinsAdsFlurryVideo + saveFile.freeCoinsAdsTapjoy)
		{
			needToCheckTapjoy = true;
			TapjoyPlugin.ShowOffers();
		}
		else if (value < saveFile.freeCoinsAdsAarki + saveFile.freeCoinsAdsFlurry + saveFile.freeCoinsAdsFlurryVideo + saveFile.freeCoinsAdsTapjoy + saveFile.freeCoinsAdsChartBoost)
		{
			MonoBehaviour.print("showing chartboost");
			if (deviceType == DeviceType.Android)
			{
				ChartBoostAndroid.showInterstitial("CHART_BOOST_FREE_COIN_ANDROID");
			}
			else
			{
				ChartBoostAndroid.showInterstitial("CHART_BOOST_FREE_COIN");
			}
		}
		else if (value < saveFile.freeCoinsAdsAarki + saveFile.freeCoinsAdsFlurry + saveFile.freeCoinsAdsFlurryVideo + saveFile.freeCoinsAdsTapjoy + saveFile.freeCoinsAdsChartBoost + saveFile.freeCoinsAdsPlayHaven)
		{
			ShowPlayHavenAd(PlayHavenPlacementType.freeCoinAds);
		}
		else if (value < saveFile.freeCoinsAdsAarki + saveFile.freeCoinsAdsFlurry + saveFile.freeCoinsAdsFlurryVideo + saveFile.freeCoinsAdsTapjoy + saveFile.freeCoinsAdsChartBoost + saveFile.freeCoinsAdsPlayHaven + saveFile.freeCoinsAdsSponsorPay)
		{
			MonoBehaviour.print("doing sponsorpay");
			sponsorPayScript.launchOfferWall();
		}
		new MessageAddDimScreen();
	}

	public void ShowFreeDiamondsTasks()
	{
		bool flag = true;
		float value = Random.value;
		if (!alreadyShownTapjoyCom && saveFile.tapJoyComShownCount < saveFile.maxTapJoyComShowCount)
		{
			flag = false;
			alreadyShownTapjoyCom = true;
			saveFile.tapJoyComShownCount++;
			ShowTapjoyComPanel();
		}
		else if (value < saveFile.freeDiamondsAdsAarki)
		{
			StopCoroutine("ShowAarkiOfferWall");
			StartCoroutine("ShowAarkiOfferWall");
		}
		else if (value < saveFile.freeDiamondsAdsAarki + saveFile.freeDiamondsAdsFlurry + saveFile.freeDiamondsAdsFlurryVideo + saveFile.freeDiamondsAdsTapjoy)
		{
			needToCheckTapjoy = true;
			TapjoyPlugin.ShowOffers();
		}
		else if (value < saveFile.freeDiamondsAdsAarki + saveFile.freeDiamondsAdsFlurry + saveFile.freeDiamondsAdsFlurryVideo + saveFile.freeDiamondsAdsTapjoy + saveFile.freeDiamondsAdsChartBoost)
		{
			ChartBoostAndroid.showInterstitial("CHART_BOOST_FREE_COIN");
		}
		else if (value < saveFile.freeDiamondsAdsAarki + saveFile.freeDiamondsAdsFlurry + saveFile.freeDiamondsAdsFlurryVideo + saveFile.freeDiamondsAdsTapjoy + saveFile.freeDiamondsAdsChartBoost + saveFile.freeDiamondsAdsPlayHaven)
		{
			ShowPlayHavenAd(PlayHavenPlacementType.freeCoinAds);
		}
		if (flag)
		{
			new MessageAddDimScreen();
		}
	}

	private void ShowTapjoyComPanel()
	{
		FontController fontController = this.fontController;
		GameObject original = Resources.Load("Prefabs/MISC/AlertPanel/TapjoyComPanelPrefab") as GameObject;
		GameObject gameObject = UnityEngine.Object.Instantiate(original) as GameObject;
		if (gameObject == null)
		{
			Debug.LogError("Alert Panel prefab not found!");
			return;
		}
		if (deviceType == DeviceType.iPad)
		{
			gameObject.transform.localPosition += new Vector3(0f, 1.09f, 0f);
		}
		Transform transform = gameObject.transform;
		SpriteText component = transform.FindChild("Description").GetComponent<SpriteText>();
		component.SetFont(fontController.GetAlertPanelDescriptionFont(), fontController.GetAlertPanelDescriptionMaterial());
		component.SetCharacterSize(fontController.GetAlertPanelDescriptionFontSize());
		component.Text = GetLocalizedString(54);
		UIButton component2 = transform.FindChild("OkayButton").GetComponent<UIButton>();
		component2.SetValueChangedDelegate(TapjoyComOkayButtonDelegate);
		UIButton component3 = transform.FindChild("CloseButton").GetComponent<UIButton>();
		component3.SetValueChangedDelegate(TapjoyComCancelButtonDelegate);
		UIButton component4 = transform.FindChild("FakeButton").GetComponent<UIButton>();
		component4.width = 10f;
		component4.height = 7f;
		alertPanelZ -= 0.2f;
		transform.localPosition = new Vector3(transform.localPosition.x, transform.localPosition.y, alertPanelZ);
		if (alertPanelZ < -14f)
		{
			alertPanelZ = -7.2f;
		}
	}

	private void TapjoyComOkayButtonDelegate(IUIObject obj)
	{
		Application.OpenURL(GetTapjoyEarnLink());
		UnityEngine.Object.DestroyObject(obj.transform.parent.gameObject);
	}

	private void TapjoyComCancelButtonDelegate(IUIObject obj)
	{
		UnityEngine.Object.DestroyObject(obj.transform.parent.gameObject);
	}

	public string GetDiamondLocalization(int iAmount)
	{
		if (iAmount < 2)
		{
			return GetLocalizedString(53);
		}
		return GetLocalizedString(52);
	}

	public void ShowFreeCoinsTask(string iTaskString, FreeCoinsTaskType iFreeCoinsTaskType)
	{
		MonoBehaviour.print("task count:" + freeCoinsTasksShownCount[currentTask]);
		if (freeCoinsTasksShownCount[currentTask] <= 7)
		{
			currentTask = (int)iFreeCoinsTaskType;
			freeCoinsTasksShownCount[currentTask]++;
			CreateTaskPanel(iTaskString, GetLocalizedString(12));
		}
	}

	private void RateGameOkDelegate(IUIObject obj)
	{
		RateGameWithDiamondReward(iNeedToReward: true);
		UnityEngine.Object.DestroyObject(obj.transform.parent.gameObject);
	}

	private void RateGameCloseDelegate(IUIObject obj)
	{
		UnityEngine.Object.DestroyObject(obj.transform.parent.gameObject);
	}

	public void PromptToRate()
	{
		freeCoinsTasksShownCount[0] = 7;
		GameObject gameObject = GHUtility.AlertPanel(GetLocalizedString(56), GetLocalizedString(55));
		UIButton component = gameObject.transform.FindChild("OkayButton").GetComponent<UIButton>();
		component.SetValueChangedDelegate(RateGameOkDelegate);
		UIButton component2 = gameObject.transform.FindChild("CloseButton").GetComponent<UIButton>();
		component2.SetValueChangedDelegate(RateGameCloseDelegate);
	}

	public void ShowBossDeadTask(int deadCount)
	{
		bool flag = false;
		if (freeCoinsTasksShownCount[0] < 7 && deadCount > 10 && (double)Random.value < 0.1)
		{
			PromptToRate();
			flag = true;
		}
		if (flag)
		{
			instance.saveFile.alreadyShowedOneBossDeadTask = true;
		}
	}

	private IEnumerator PlayDelayCoinSoundBigTask()
	{
		freeCoinTaskStartTime = DateTime.Now;
		yield return new WaitForSeconds(0.5f);
		saveFile.needToRewardFreeCoinTaskOnStartUp = false;
		double timeTaken = (DateTime.Now - freeCoinTaskStartTime).TotalSeconds;
		MonoBehaviour.print("timeTaken:" + timeTaken);
		if (timeTaken > 5.0)
		{
			MonoBehaviour.print("current task:" + currentTask);
			freeCoinsTasksShownCount[currentTask] = 7;
			ShowFreeCoinTaskRewardPanel(GHConst.FREE_COINS_TASK_AMOUNT_BIG);
		}
		currentTask++;
	}

	private void ShowFreeCoinTaskRewardPanel(float iRewardCoins)
	{
		saveFile.coinsEarnt_FreeCoinsTask += iRewardCoins;
		GameObject gameObject = GHUtility.AlertPanel(GetLocalizedString(18) + " " + GetLocalizedString(3) + " " + iRewardCoins + " " + GetLocalizedString(4) + "!", GetLocalizedString(16));
		UIButton component = gameObject.transform.FindChild("OkayButton").GetComponent<UIButton>();
		component.SetValueChangedDelegate(FreeCoinTaskOkayButtonDelegate);
		UIButton component2 = gameObject.transform.FindChild("CloseButton").GetComponent<UIButton>();
		component2.SetValueChangedDelegate(FreeCoinTaskOkayButtonDelegate);
	}

	private void FreeCoinTaskOkayButtonDelegate(IUIObject obj)
	{
		GHUtility.PlaySound(Sound.SoundPurchase);
		float coinAmount = GHConst.FREE_COINS_TASK_AMOUNT_BIG;
		new MessageCreateCoins(coinAmount);
		UnityEngine.Object.DestroyObject(obj.transform.parent.gameObject);
	}

	public void AcceptFreeCoinTask(bool iAccepted)
	{
		if (iAccepted)
		{
			string url = GHConst.FACEBOOK_ADDRESS;
			int appID = GetAppID();
			switch ((FreeCoinsTaskType)currentTask)
			{
			case FreeCoinsTaskType.facebook:
				url = GHConst.FACEBOOK_ADDRESS;
				break;
			case FreeCoinsTaskType.fiveStarRating:
				url = ((deviceType != DeviceType.Android) ? ("http://itunes.apple.com/WebObjects/MZStore.woa/wa/viewContentsUserReviews?id=" + appID + "&pageNumber=0&sortOrdering=1&type=Purple+Software&mt=8") : "market://details?id=com.gamehivecorp.kicktheboss.android");
				break;
			case FreeCoinsTaskType.ghWebsite:
				url = "http://www.gamehive.com";
				break;
			case FreeCoinsTaskType.giftThisApp:
				url = "https://buy.itunes.apple.com/WebObjects/MZFinance.woa/wa/giftSongsWizard?gift=1&salableAdamId=" + appID + "&productType=C&pricingParameter=STDQ";
				break;
			case FreeCoinsTaskType.twitter:
				url = "http://twitter.com/gamehive";
				break;
			}
			StartCoroutine(PlayDelayCoinSoundBigTask());
			saveFile.needToRewardFreeCoinTaskOnStartUp = true;
			saveFile.lastFreeCoinTask = currentTask;
			saveGame();
			Application.OpenURL(url);
		}
		else
		{
			currentTask++;
		}
	}

	public void RateGameWithDiamondReward(bool iNeedToReward)
	{
		freeCoinsTasksShownCount[0] = 7;
		if (iNeedToReward)
		{
			UpdatePlayerLastRatedVersion();
		}
		string text = "market://details?id=com.gamehivecorp.kicktheboss.android";
		saveGame();
		if (Application.isEditor)
		{
			MonoBehaviour.print("GH: Editor can't open:" + text);
		}
		else
		{
			Application.OpenURL(text);
		}
	}

	private GameObject CreateTaskPanel(string iMsg, string iTitle = "")
	{
		GameObject original = Resources.Load("Prefabs/MISC/AlertPanel/AlertPanelFreeCoinPrefab") as GameObject;
		GameObject gameObject = UnityEngine.Object.Instantiate(original) as GameObject;
		if (gameObject == null)
		{
			Debug.LogError("Alert Panel prefab not found!");
			return null;
		}
		if (instance.deviceType == DeviceType.iPad)
		{
			gameObject.transform.localPosition += new Vector3(0f, 0.75f, 0f);
		}
		SpriteText component = gameObject.transform.FindChild("Title").GetComponent<SpriteText>();
		component.SetFont(fontController.GetAlertPanelTitleFont(), fontController.GetAlertPanelTitleMaterial());
		component.SetCharacterSize(fontController.GetAlertPanelTitleFontSize());
		component.Text = iTitle;
		SpriteText component2 = gameObject.transform.FindChild("Description").GetComponent<SpriteText>();
		component2.SetFont(fontController.GetAlertPanelDescriptionFont(), fontController.GetAlertPanelDescriptionMaterial());
		component2.SetCharacterSize(fontController.GetAlertPanelDescriptionFontSize());
		component2.Text = iMsg;
		UIButton component3 = gameObject.transform.FindChild("GoButton").GetComponent<UIButton>();
		component3.SetValueChangedDelegate(GoButtonDelegate);
		UIButton component4 = gameObject.transform.FindChild("MoreButton").GetComponent<UIButton>();
		component4.SetValueChangedDelegate(MoreButtonDelegate);
		UIButton component5 = gameObject.transform.FindChild("CloseButton").GetComponent<UIButton>();
		component5.SetValueChangedDelegate(CloseButtonDelegate);
		UIButton component6 = gameObject.transform.FindChild("FakeButton").GetComponent<UIButton>();
		component6.width = 10f;
		component6.height = 7f;
		return gameObject;
	}

	private void GoButtonDelegate(IUIObject obj)
	{
		MonoBehaviour.print("perform task");
		AcceptFreeCoinTask(iAccepted: true);
		UnityEngine.Object.DestroyObject(obj.transform.parent.gameObject);
	}

	private void MoreButtonDelegate(IUIObject obj)
	{
		MonoBehaviour.print("Next Task");
		AcceptFreeCoinTask(iAccepted: false);
		UnityEngine.Object.DestroyObject(obj.transform.parent.gameObject);
		ShowFreeCoinsTasks(showOnlyTask: true);
	}

	private void CloseButtonDelegate(IUIObject obj)
	{
		AcceptFreeCoinTask(iAccepted: false);
		UnityEngine.Object.DestroyObject(obj.transform.parent.gameObject);
	}

	public IEnumerator ShowPlayHavenAdEnum(PlayHavenPlacementType iType)
	{
		yield return new WaitForSeconds(0.1f);
		MonoBehaviour.print("itype:" + iType);
		if (iType.Equals(PlayHavenPlacementType.newUpdate))
		{
			playHavenUpdateGO.GetComponent<GHPlayHavenScript>().ShowPlacement();
		}
		else if (iType.Equals(PlayHavenPlacementType.freeCoinAds))
		{
			MonoBehaviour.print("AA");
			playHavenFreeCoinAdsGO.GetComponent<GHPlayHavenScript>().ShowPlacement();
		}
		else if (iType.Equals(PlayHavenPlacementType.deathAds))
		{
			playHavenDeathAdsGO.GetComponent<GHPlayHavenScript>().ShowPlacement();
		}
		else if (iType.Equals(PlayHavenPlacementType.announcement))
		{
			playHavenGeneralAnnouncementGO.GetComponent<GHPlayHavenScript>().ShowPlacement();
		}
		else if (iType.Equals(PlayHavenPlacementType.announcementAds))
		{
			playHavenAnnouncementAdsGO.GetComponent<GHPlayHavenScript>().ShowPlacement();
		}
	}

	public void ShowPlayHavenAd(PlayHavenPlacementType iType)
	{
		StartCoroutine(ShowPlayHavenAdEnum(iType));
	}

	private IEnumerator RewardPlayHavenIEnum(string iPlacementName)
	{
		yield return new WaitForSeconds(1f);
		float awardCoins = 0f;
		GameObject rewardPanel = null;
		awardCoins = saveFile.playHavenClickCoinReward;
		saveFile.coinsEarnt_Ads += awardCoins;
		bool needToReward = false;
		if (iPlacementName == "ph_deathAds" || iPlacementName == "PlayHavenFreeCoinsAds")
		{
			if (saveFile.canViewAdsCount > 0)
			{
				needToReward = true;
				saveFile.canViewAdsCount--;
				rewardPanel = GHUtility.AlertPanel(GetLocalizedString(17) + " " + GetLocalizedString(3) + " " + awardCoins + " " + GetLocalizedString(4) + "!", GetLocalizedString(16));
			}
		}
		else
		{
			needToReward = true;
			rewardPanel = GHUtility.AlertPanel(GetLocalizedString(18) + " " + GetLocalizedString(3) + " " + awardCoins + " " + GetLocalizedString(4) + "!", GetLocalizedString(16));
		}
		if (needToReward)
		{
			UIButton okayButton = rewardPanel.transform.FindChild("OkayButton").GetComponent<UIButton>();
			okayButton.SetValueChangedDelegate(FreeCoinTaskOkayButtonDelegate);
			UIButton closeButton = rewardPanel.transform.FindChild("CloseButton").GetComponent<UIButton>();
			closeButton.SetValueChangedDelegate(FreeCoinTaskOkayButtonDelegate);
		}
	}

	public void RewardPlayHaven(string iPlacementName)
	{
		StartCoroutine(RewardPlayHavenIEnum(iPlacementName));
	}

	private void FlurryVideoDidFinishEvent(Hashtable ht)
	{
		MonoBehaviour.print("GC: furry vid completed");
		new MessageCreateDiamonds(saveFile.flurryVideoRewardDiamonds);
	}

	public void LogFlurryEvent(string iEvent)
	{
		UpdateTimeElapsed();
		string value = (DateTime.Now - saveFile.installedTime).Days.ToString();
		Dictionary<string, string> dictionary = new Dictionary<string, string>();
		dictionary.Add("FLURRY_KEY_WEAPON_BOUGHT", weaponsBought.ToString());
		dictionary.Add("FLURRY_KEY_TIME_ELAPSED", saveFile.timeElapsed.ToString());
		dictionary.Add("FLURRY_KEY_DAYS_COUNT", value);
		dictionary.Add("FLURRY_KEY_TOTAL_DIE_COUNT", saveFile.totalDieCount.ToString());
		FlurryAndroid.logEvent(iEvent, dictionary, isTimed: false);
	}

	public string GetFlurryAppKey()
	{
		string result = null;
		if (bundleVersion.Equals(GHConst.BUNDLE_FREE))
		{
			result = "8V6JGM8BNGZJQQZVB4S6";
		}
		else if (bundleVersion == GHConst.BUNDLE_HD)
		{
			result = "LGIAUV76Z1UBTPCW8KVA";
		}
		else if (bundleVersion == GHConst.BUNDLE_ANDROID)
		{
			result = "X7FMJDGSC6T5JCRTNMXC";
		}
		return result;
	}

	public string GetFlurryAPIAccessKey()
	{
		return "SKL5QZBBPZP1YB5P9ZRR";
	}

	public string GetChartboostAppKey()
	{
		string result = null;
		if (bundleVersion.Equals(GHConst.BUNDLE_FREE))
		{
			result = "4fc62dfef876598909000005";
		}
		else if (bundleVersion == GHConst.BUNDLE_HD)
		{
			result = "4fc62e12f876598209000001";
		}
		else if (bundleVersion == GHConst.BUNDLE_ANDROID)
		{
			result = "5004182ef87659760300002e";
		}
		return result;
	}

	public string GetChartboostAppSignature()
	{
		string result = null;
		if (bundleVersion.Equals(GHConst.BUNDLE_FREE))
		{
			result = "67089a4fea805391e00d63599ed2d8b3126e7601";
		}
		else if (bundleVersion == GHConst.BUNDLE_HD)
		{
			result = "8208393fdb065b43711e470b319eb6be81720daa";
		}
		else if (bundleVersion == GHConst.BUNDLE_ANDROID)
		{
			result = "10ee3abcc81e744430b4f211be3fcff01bbeb542";
		}
		return result;
	}

	public void IAPPurchaseApproved(string _ProductID)
	{
		StoreItem storeItem = StoreItem.Coin1;
		if (_ProductID.Equals("com.gamehivecorp.kicktheboss.android.coins1"))
		{
			storeItem = StoreItem.Coin1;
			AwardIAPCoins(GetLocalizedString(1) + " " + GetLocalizedString(3) + ":" + GetNumCoinsReward(StoreItem.Coin1) + " " + GetLocalizedString(4), GetNumCoinsReward(StoreItem.Coin1));
		}
		else if (_ProductID.Equals("com.gamehivecorp.kicktheboss.android.coins2"))
		{
			storeItem = StoreItem.Coin2;
			AwardIAPCoins(GetLocalizedString(1) + " " + GetLocalizedString(3) + ":" + GetNumCoinsReward(StoreItem.Coin2) + " " + GetLocalizedString(4), GetNumCoinsReward(StoreItem.Coin2));
		}
		else if (_ProductID.Equals("com.gamehivecorp.kicktheboss.android.coins3"))
		{
			storeItem = StoreItem.Coin3;
			AwardIAPCoins(GetLocalizedString(1) + " " + GetLocalizedString(3) + ":" + GetNumCoinsReward(StoreItem.Coin3) + " " + GetLocalizedString(4), GetNumCoinsReward(StoreItem.Coin3));
		}
		else if (_ProductID.Equals("com.gamehivecorp.kicktheboss.android.coins4"))
		{
			storeItem = StoreItem.Coin4;
			AwardIAPCoins(GetLocalizedString(1) + " " + GetLocalizedString(3) + ":" + GetNumCoinsReward(StoreItem.Coin4) + " " + GetLocalizedString(4), GetNumCoinsReward(StoreItem.Coin4));
		}
		else if (_ProductID.Equals("com.gamehivecorp.kicktheboss.android.diamonds1"))
		{
			storeItem = StoreItem.Diamond1;
			AwardIAPDiamonds(GetLocalizedString(1) + " " + GetLocalizedString(3) + ":" + GetNumCoinsReward(storeItem) + " " + GetLocalizedString(52), GetNumCoinsReward(storeItem));
		}
		else if (_ProductID.Equals("com.gamehivecorp.kicktheboss.android.diamonds2"))
		{
			storeItem = StoreItem.Diamond2;
			AwardIAPDiamonds(GetLocalizedString(1) + " " + GetLocalizedString(3) + ":" + GetNumCoinsReward(storeItem) + " " + GetLocalizedString(52), GetNumCoinsReward(storeItem));
		}
		else if (_ProductID.Equals("com.gamehivecorp.kicktheboss.android.diamonds3"))
		{
			storeItem = StoreItem.Diamond3;
			AwardIAPDiamonds(GetLocalizedString(1) + " " + GetLocalizedString(3) + ":" + GetNumCoinsReward(storeItem) + " " + GetLocalizedString(52), GetNumCoinsReward(storeItem));
		}
		else if (_ProductID.Equals("com.gamehivecorp.kicktheboss.android.diamonds4"))
		{
			storeItem = StoreItem.Diamond4;
			AwardIAPDiamonds(GetLocalizedString(1) + " " + GetLocalizedString(3) + ":" + GetNumCoinsReward(storeItem) + " " + GetLocalizedString(52), GetNumCoinsReward(storeItem));
		}
		else if (_ProductID.Equals(GetIAPName(StoreItem.DoubleIncome)))
		{
			storeItem = StoreItem.DoubleIncome;
			IncrementStoreItemPurchaseCount(StoreItem.DoubleIncome);
			ShowMessage(GetLocalizedString(1) + " " + GetLocalizedString(5));
		}
		else if (_ProductID.Equals(GetIAPName(StoreItem.BossDmitry)))
		{
			storeItem = StoreItem.BossDmitry;
			new MessageInsertStoreItem(StoreCategory.Office, StoreItem.OfficeDmitry);
			new MessageChangeOffice(StoreItem.OfficeDmitry);
			new MessageSpawnBoss(CostumeType.BossDmitry, GHConst.BOSS_SPAWN_POS);
			IncrementStoreItemPurchaseCount(StoreItem.BossDmitry);
			IncrementStoreItemPurchaseCount(StoreItem.OfficeDmitry);
			NewUnlockedStoreItems[12] = true;
			new MessageRefreshStore();
			ShowMessage(GetLocalizedString(1) + " " + GetLocalizedString(2));
		}
		else if (_ProductID.Equals(GetIAPName(StoreItem.BossAmber)))
		{
			storeItem = StoreItem.BossAmber;
			new MessageInsertStoreItem(StoreCategory.Office, StoreItem.OfficeAmber);
			new MessageInsertStoreItem(StoreCategory.Office, StoreItem.OfficeAmberModern);
			new MessageChangeOffice(StoreItem.OfficeAmber);
			new MessageSpawnBoss(CostumeType.BossAmber, GHConst.BOSS_SPAWN_POS);
			IncrementStoreItemPurchaseCount(StoreItem.BossAmber);
			IncrementStoreItemPurchaseCount(StoreItem.OfficeAmber);
			ShowMessage(GetLocalizedString(1) + " " + GetLocalizedString(51));
			NewUnlockedStoreItems[16] = true;
			NewUnlockedStoreItems[15] = true;
			NewUnlockedStoreItems[17] = true;
			new MessageRefreshStore();
		}
		else
		{
			MonoBehaviour.print("product id:" + _ProductID + "isn't matched to any iap types. Sample iap type:" + GetIAPName(StoreItem.Coin1));
		}
		saveFile.IAP_Count++;
		UpdateTimeElapsed();
		if (saveFile.IAP_Count == 1)
		{
			saveFile.firstIAPPurchaseTime = saveFile.timeElapsed;
			saveFile.firstIAPItem = storeItem;
		}
		GHUtility.PlaySound(Sound.SoundPurchase);
		new MessageRefreshStore();
		saveGame();
		LogFlurryEvent("FLURRY_EVENT_IAP_PURCHASE");
		if (saveFile.IAP_Count == 1)
		{
			LogFlurryEvent("FLURRY_EVENT_FIRST_IAP_PURCHASE");
		}
	}

	public bool ShouldShowAds()
	{
		if (saveFile.IAP_Count > 0)
		{
			return false;
		}
		return true;
	}

	public void PurchaseIAP(StoreItem storeButtonType)
	{
		MonoBehaviour.print("purchasing store item:" + storeButtonType);
		new MessageAddDimScreen();
		if (false)
		{
			MonoBehaviour.print("purchasing in super mode!");
			IAPPurchaseApproved(GetIAPName(storeButtonType));
			return;
		}
		MonoBehaviour.print(string.Concat("purchasing ", storeButtonType, "..."));
		if (deviceType == DeviceType.iPhone || deviceType == DeviceType.iPad)
		{
			string text = iAP_AndroidManager.PurchaseIAP(storeButtonType);
			if (text == null)
			{
			}
		}
		else
		{
			string text2 = iAP_AndroidManager.PurchaseIAP(storeButtonType);
			if (text2 == null)
			{
			}
		}
	}

	public int GetNumCoinsReward(StoreItem storeButtonType)
	{
		int result = 0;
		if (storeButtonType.Equals(StoreItem.Coin1))
		{
			result = 2500;
		}
		else if (storeButtonType.Equals(StoreItem.Coin2))
		{
			result = 25000;
		}
		else if (storeButtonType.Equals(StoreItem.Coin3))
		{
			result = 75000;
		}
		else if (storeButtonType.Equals(StoreItem.Coin4))
		{
			result = 200000;
		}
		else if (storeButtonType.Equals(StoreItem.Diamond1))
		{
			result = 110;
		}
		else if (storeButtonType.Equals(StoreItem.Diamond2))
		{
			result = 660;
		}
		else if (storeButtonType.Equals(StoreItem.Diamond3))
		{
			result = 1375;
		}
		else if (storeButtonType.Equals(StoreItem.Diamond4))
		{
			result = 3100;
		}
		else
		{
			Debug.LogWarning("wrong iap type for GetNumCoinsReward");
		}
		return result;
	}

	public string GetIAPName(StoreItem storeButtonType)
	{
		string text = "Coin1";
		string text2 = "Coin1";
		if (storeButtonType.Equals(StoreItem.Coin1))
		{
			text2 = "Coins1";
		}
		else if (storeButtonType.Equals(StoreItem.Coin2))
		{
			text2 = "Coins2";
		}
		else if (storeButtonType.Equals(StoreItem.Coin3))
		{
			text2 = "Coins3";
		}
		else if (storeButtonType.Equals(StoreItem.Coin4))
		{
			text2 = "Coins4";
		}
		else if (storeButtonType.Equals(StoreItem.DoubleIncome))
		{
			text2 = "DoubleIncome";
		}
		else if (storeButtonType.Equals(StoreItem.BossDmitry))
		{
			text2 = "BuddyDmitry";
		}
		else if (storeButtonType.Equals(StoreItem.BossAmber))
		{
			text2 = "BossAmber";
		}
		else if (storeButtonType.Equals(StoreItem.Diamond1))
		{
			text2 = "Diamonds1";
		}
		else if (storeButtonType.Equals(StoreItem.Diamond2))
		{
			text2 = "Diamonds2";
		}
		else if (storeButtonType.Equals(StoreItem.Diamond3))
		{
			text2 = "Diamonds3";
		}
		else if (storeButtonType.Equals(StoreItem.Diamond4))
		{
			text2 = "Diamonds4";
		}
		return bundleVersion + "." + text2;
	}

	public void PaymentEvent_Failed(string _ProductID, string _Description)
	{
		Debug.LogError("Failed payment: " + _Description);
	}

	public void PaymentEvent_RestoreFailed(string _Description)
	{
		Debug.LogError("Restore failed: " + _Description);
	}

	public void PaymentEvent_RestoreFinished()
	{
		Debug.Log("Restore finished");
	}

	public void PaymentEvent_Restored(string _ProductID, byte[] _Receipt)
	{
		Debug.Log("Success restore payment: " + _ProductID);
	}

	public void ShowMessage(string iMessage)
	{
		GHUtility.AlertPanel(iMessage, "In-App Purchase");
	}

	public void IncrementCoins(float iAmount)
	{
		Coins += iAmount;
		if (iAmount > 0f)
		{
			saveFile.totalCoinsEarnt += iAmount;
		}
	}

	public void IncrementDiamonds(float iAmount)
	{
		Diamonds += iAmount;
	}

	public void AwardIAPCoins(string iMessage, int iCoins)
	{
		new MessageAddCash(iCoins);
		float num = 15f;
		new MessageCreateCoins(num);
		saveFile.coinsEarnt_IAP += (float)iCoins + num;
		ShowMessage(iMessage);
	}

	public void AwardIAPDiamonds(string iMessage, int iCount)
	{
		int num = 10;
		new MessageAddDiamond(iCount - num);
		IncrementDiamonds(iCount - num);
		new MessageCreateDiamonds(num);
		ShowMessage(iMessage);
	}

	public IEnumerator Storm8Click(string iGameName, int iClick)
	{
		string[] mac = new string[50];
		mac[0] = string.Empty;
		mac[1] = string.Empty;
		mac[2] = string.Empty;
		int i = 0;
		NetworkInterface[] allNetworkInterfaces = NetworkInterface.GetAllNetworkInterfaces();
		foreach (NetworkInterface temp in allNetworkInterfaces)
		{
			string macAddress = temp.GetPhysicalAddress().ToString();
			if (macAddress != null && macAddress.Trim() != string.Empty && macAddress.Trim().ToLower() != "unknown")
			{
				mac[i] = SHA1Sum(macAddress.Trim());
				MonoBehaviour.print("MAC:  " + macAddress);
				MonoBehaviour.print("MAC SHA1:" + mac[i]);
				i++;
			}
		}
		string timeStamp = DateTime.UtcNow.ToString();
		string deviceIOS = SystemInfo.operatingSystem.ToString();
		string ipAddress = "127.0.0.1";
		string url2 = "http://partners.addmired.com/index.php?controller=advertise&action=click&partner=gamehive&timestamp=" + timeStamp + "&udid1=" + mac[0] + "&udid2=" + mac[1] + "&udid3=" + mac[2] + "&ip=" + ipAddress + "&device_os=" + deviceIOS + "&game=" + iGameName + "&click=" + iClick;
		url2 = url2.Replace(" ", string.Empty);
		MonoBehaviour.print("url:" + url2);
		WWW www = new WWW(url2);
		yield return www;
		if (www.error == null)
		{
			if (MiniJSON.jsonDecode(www.text) is Hashtable responseData)
			{
				MonoBehaviour.print("response: " + responseData);
			}
		}
		else
		{
			MonoBehaviour.print("error: " + www.error);
			MonoBehaviour.print("errored url: " + url2);
		}
	}

	public string GetMacAddress()
	{
		if (playerMacAddress == null || playerMacAddress == string.Empty)
		{
			NetworkInterface[] allNetworkInterfaces = NetworkInterface.GetAllNetworkInterfaces();
			foreach (NetworkInterface networkInterface in allNetworkInterfaces)
			{
				if (networkInterface.Name.ToLower() == "en0")
				{
					playerMacAddress = networkInterface.GetPhysicalAddress().ToString();
					break;
				}
			}
		}
		return playerMacAddress;
	}

	public IEnumerator PocketGemsClick(string iGameName)
	{
		string url2 = "http://survivor.pocketgems.com/ad/click?adv=gamehive&tags=" + GetMacAddress();
		url2 = url2.Replace(" ", string.Empty);
		WWW www = new WWW(url2);
		yield return www;
		if (www.error == null)
		{
			if (MiniJSON.jsonDecode(www.text) is Hashtable responseData)
			{
				MonoBehaviour.print("response: " + responseData);
			}
		}
		else
		{
			MonoBehaviour.print("error: " + www.error);
			MonoBehaviour.print("errored url: " + url2);
		}
	}

	public IEnumerator ShowAarkiOfferWall()
	{
		yield return new WaitForSeconds(0.05f);
		AarkiAndroid.showOfferWall(options: new Dictionary<string, string> { { "user_id", GH_UDID } }, placementId: instance.GetAarkiPlacementID());
		yield return null;
	}

	public IEnumerator UpdateAarkiUserBalance()
	{
		StopCoroutine("AarkiCheckBalance");
		StartCoroutine("AarkiCheckBalance");
		yield return new WaitForSeconds(0.001f);
	}

	public string GetAarkiPlacementID()
	{
		if (bundleVersion == GHConst.BUNDLE_FREE)
		{
			return "DB9C1AC8A14ACC21AA";
		}
		if (bundleVersion == GHConst.BUNDLE_HD)
		{
			return "F7FEB5F2C55DDBADAA";
		}
		return "DB9C1AC8A14ACC21AA";
	}

	public string GetAarkiSecretKey()
	{
		if (bundleVersion == GHConst.BUNDLE_FREE)
		{
			return "G5CWpyMqM3vwcP7LsUiGxAtfudNZ";
		}
		if (bundleVersion == GHConst.BUNDLE_HD)
		{
			return "M48IPQxRbzNIG6CfOO3AxULHs9O7";
		}
		return "G5CWpyMqM3vwcP7LsUiGxAtfudNZ";
	}

	private IEnumerator AarkiCheckBalance()
	{
		string url = "https://hs.aarki.net/user/balance/check.json";
		string userID = GH_UDID;
		string placementID = instance.GetAarkiPlacementID();
		WWWForm form = new WWWForm();
		form.AddField("src", placementID);
		form.AddField("user_id", userID);
		WWW www = new WWW(url, form);
		yield return www;
		if (www.error == null)
		{
			if (!(MiniJSON.jsonDecode(www.text) is Hashtable responseData))
			{
				yield break;
			}
			MonoBehaviour.print(string.Concat("status:", responseData["status"], "Checkbalance:", responseData["balance"]));
			if (float.TryParse(responseData["balance"].ToString(), out var balance))
			{
				if (balance > 0f)
				{
					StopCoroutine("AarkiWithdrawFund");
					StartCoroutine("AarkiWithdrawFund", balance.ToString());
				}
				else if (balance < 0f)
				{
					Debug.LogError("Aarki fund became negative.");
					StopCoroutine("AarkiAddFund");
					StartCoroutine("AarkiAddFund", balance.ToString());
				}
			}
		}
		else
		{
			MonoBehaviour.print("Aarki Error");
		}
	}

	private IEnumerator AarkiWithdrawFund(string amount)
	{
		string url = "https://hs.aarki.net/user/balance/withdraw.json";
		string userID = GH_UDID;
		string placementID = instance.GetAarkiPlacementID();
		WWWForm form = new WWWForm();
		form.AddField("src", placementID);
		form.AddField("user_id", userID);
		form.AddField("amount", amount);
		WWW www = new WWW(url, form);
		yield return www;
		if (www.error == null)
		{
			if (MiniJSON.jsonDecode(www.text) is Hashtable responseData)
			{
				MonoBehaviour.print(string.Concat("status:", responseData["status"], "Withdraw balance:", responseData["balance"]));
				float balance;
				bool success = float.TryParse(amount, out balance);
				MonoBehaviour.print("successs:" + success + "balance:" + balance);
				if (success)
				{
					MonoBehaviour.print("creating aarki diamonds:" + balance);
					GHUtility.AlertPanel(GetLocalizedString(18) + " " + GetLocalizedString(3) + " " + (int)balance + " " + GetDiamondLocalization((int)balance) + "!", GetLocalizedString(16));
				}
			}
		}
		else
		{
			MonoBehaviour.print("Aarki error: " + www.text);
		}
	}

	public IEnumerator AarkiAddFund(string amount)
	{
		string url = "https://hs.aarki.net/user/balance/add.json";
		string clientSecurityKey = instance.GetAarkiSecretKey();
		string userID = GH_UDID;
		string placementID = instance.GetAarkiPlacementID();
		string sha1_signature = SHA1Sum(placementID + userID + amount + clientSecurityKey);
		WWWForm form = new WWWForm();
		form.AddField("src", placementID);
		form.AddField("user_id", userID);
		form.AddField("amount", amount);
		form.AddField("sha1_signature", sha1_signature);
		WWW www = new WWW(url, form);
		yield return www;
		if (www.error == null && www.text != null && www.text != string.Empty)
		{
			if (MiniJSON.jsonDecode(www.text) is Hashtable responseData)
			{
				MonoBehaviour.print(string.Concat("status:", responseData["status"], "AddFund balance:", responseData["balance"]));
			}
		}
		else
		{
			MonoBehaviour.print("Aarki Error");
		}
	}

	public string SHA1Sum(string strToEncrypt)
	{
		UTF8Encoding uTF8Encoding = new UTF8Encoding();
		byte[] bytes = uTF8Encoding.GetBytes(strToEncrypt);
		SHA1CryptoServiceProvider sHA1CryptoServiceProvider = new SHA1CryptoServiceProvider();
		byte[] array = sHA1CryptoServiceProvider.ComputeHash(bytes);
		string text = string.Empty;
		for (int i = 0; i < array.Length; i++)
		{
			text += Convert.ToString(array[i], 16).PadLeft(2, '0');
		}
		return text.PadLeft(32, '0');
	}

	private void SetIMEI_ID()
	{
		saveFile.IMEI_ID = SystemInfo.deviceUniqueIdentifier;
	}

	public string CreateOpenUDID()
	{
		string text = string.Empty;
		MonoBehaviour.print("gh: getting openudid");
		string[] array = new string[50];
		array[0] = string.Empty;
		array[1] = string.Empty;
		array[2] = string.Empty;
		int num = 0;
		MonoBehaviour.print("gh: getting openUDID_A");
		if (deviceType == DeviceType.iPad || deviceType == DeviceType.iPhone)
		{
			NetworkInterface[] allNetworkInterfaces = NetworkInterface.GetAllNetworkInterfaces();
			foreach (NetworkInterface networkInterface in allNetworkInterfaces)
			{
				MonoBehaviour.print("gh: getting openUDID_B");
				string text2 = networkInterface.GetPhysicalAddress().ToString();
				if (text2 != null && text2.Trim() != string.Empty && text2.Trim().ToLower() != "unknown")
				{
					MonoBehaviour.print("gh: getting openUDID_C");
					array[num] = text2.Trim();
					MonoBehaviour.print("gh MAC:  " + text2);
					num++;
				}
			}
			text = array[0];
		}
		else if (deviceType == DeviceType.Android)
		{
			text = SystemInfo.deviceUniqueIdentifier;
			MonoBehaviour.print("gh: model:" + SystemInfo.deviceModel);
			MonoBehaviour.print("gh: device name:" + SystemInfo.deviceName);
			MonoBehaviour.print("gh: device type:" + SystemInfo.deviceType);
			MonoBehaviour.print("gh: device OS:" + SystemInfo.operatingSystem);
		}
		MonoBehaviour.print("gh: result udid:" + text);
		if (text == string.Empty)
		{
			int num2 = 40;
			int num3 = 0;
			string text3 = string.Empty;
			int num4 = 0;
			while (num3 < num2)
			{
				num4 = Random.Range(48, 123);
				if ((num4 <= 57 || num4 >= 65) && (num4 <= 90 || num4 >= 97))
				{
					text3 += (char)num4;
					num3++;
				}
			}
			text = text3;
		}
		MonoBehaviour.print("result UDID:" + text);
		return text;
	}

	public void SubmitKiipMoment()
	{
	}
}
