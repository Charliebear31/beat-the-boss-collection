using System;
using System.Collections;
using System.Collections.Generic;
using MiniJSON;
using UnityEngine;

public class GameModel : MonoBehaviour
{
	public delegate void UpdateCoinsDelegate(float iCoinAmount);

	public delegate void UpdateDiamondsDelegate(float iDiamondAmount);

	public delegate void UpdateHeartsDelegate(int iHeartAmount);

	public delegate void ChangedLanguageDelegate(Language iLanguage);

	public delegate void GHConnectionStateChangedDelegate(bool iIsConnected);

	private static GameModel sharedInstance;

	public static DeviceType deviceType = DeviceType.android;

	public static ScreenRatio screenRatio;

	public static ScreenRatioHUD screenRatioHUD;

	private static bool isMuteGame;

	private static float theBossVoiceVolume;

	private static bool theBossTalkBubbleIsOn;

	private static Language theLanguage;

	public static bool allowEveryPlay;

	public static bool showLockedCustomizationPanel;

	public FontModel fontModel;

	public static bool isTestMode;

	public static bool isRatedR = true;

	public static bool isWeaponBalanceMode;

	public static bool isAmazonAppStore;

	public static string appVersion = "2.0.3";

	public static bool needToLog;

	public static bool isPreReleaseBuild;

	public static bool canDoFading = true;

	public int sessionKillCount;

	private bool promotionChecked;

	public static bool canShowQuitAlert = true;

	public DateTime lastTimeElapsedUpdateTime;

	public static UpdateCoinsDelegate updateCoinsDelegate;

	public static UpdateDiamondsDelegate updateDiamondsDelegate;

	public static UpdateHeartsDelegate updateHeartsDelegate;

	public static ChangedLanguageDelegate changedLanguageDelegate;

	public static GHConnectionStateChangedDelegate gHConnectionStateChangedDelegate;

	private int currentSection;

	private GameObject allTestWeapons;

	public bool disableClearNotificationInTestMode = true;

	private DateTime serverTimeRequestTime;

	private int serverTimeRequestCount;

	private int MAX_SERVER_TIME_REQUEST_COUNT = 3;

	private double MAX_SERVER_TIME_REQUEST_LATENCY = 1.0;

	public bool isConnectedToGHServer;

	private bool willUnloadUnusedAssetSoon;

	public static GameModel instance => sharedInstance;

	public static bool gameMuted => isMuteGame;

	public static float bossVoiceVolume => theBossVoiceVolume;

	public static bool bossTalkBubbleIsOn => theBossTalkBubbleIsOn;

	public static Language language => theLanguage;

	public static bool allowNotification { get; private set; }

	public WeaponModel weaponModel { get; protected set; }

	public PlayerModel playerModel { get; protected set; }

	public StageModel stageModel { get; protected set; }

	public SaveModel saveModel { get; protected set; }

	public BossModel bossModel { get; protected set; }

	public ObjectiveModel objectiveModel { get; protected set; }

	public NarratorModel narratorModel { get; protected set; }

	public SkinModel skinModel { get; protected set; }

	public ServerVars serverVars { get; private set; }

	public InstantBattleModel instantBattleModel { get; private set; }

	public WeaponID[] allWeaponIDs { get; private set; }

	public WeaponPartID[] allWeaponPartIDs { get; private set; }

	public StageID[] allStageIDs { get; private set; }

	public bool isNewGame { get; private set; }

	public bool isGameLoaded { get; private set; }

	public float coinEarnRate { get; private set; }

	private void Awake()
	{
		Application.targetFrameRate = 60;
		sharedInstance = this;
		isGameLoaded = false;
		isNewGame = false;
		weaponModel = base.gameObject.GetComponent<WeaponModel>();
		playerModel = base.gameObject.GetComponent<PlayerModel>();
		stageModel = base.gameObject.GetComponent<StageModel>();
		saveModel = base.gameObject.GetComponent<SaveModel>();
		bossModel = base.gameObject.GetComponent<BossModel>();
		objectiveModel = base.gameObject.GetComponent<ObjectiveModel>();
		narratorModel = base.gameObject.GetComponent<NarratorModel>();
		skinModel = base.gameObject.GetComponent<SkinModel>();
		serverVars = base.gameObject.GetComponent<ServerVars>();
		instantBattleModel = base.gameObject.GetComponent<InstantBattleModel>();
		SaveFile saveFile = GetLatestSaveFile();
		if (saveFile == null)
		{
			isNewGame = true;
			saveFile = new SaveFile();
		}
		bool flag = false;
		if (saveFile.lastSavedVersion != appVersion)
		{
			flag = true;
		}
		InitStaticVars(saveFile.gameModelSaveString);
		serverVars.LoadFromJSON(saveFile.serverVarsSaveString, iNeedToLoadDefault: true);
		InitEnumIDArrays();
		weaponModel.InitializeWeaponModel(saveFile.weaponModelSaveString);
		playerModel.InitializePlayerModel(saveFile);
		objectiveModel.InitializeObjectiveModel(saveFile.objectiveModelSaveString);
		stageModel.Initialize(saveFile.stageModelSaveString);
		bossModel.Initialize(saveFile.bossModelSaveString);
		narratorModel.Initialize(saveFile.narratorModelSaveString);
		skinModel.Initialize(saveFile);
		instantBattleModel.LoadFromJSON(saveFile.instantBattleModelSaveString);
		AdsModel.instance.Initialize(saveFile.adsModelSaveString);
		NotificationModel.instance.Initialize();
		if (flag)
		{
			float result = 0f;
			float.TryParse(GHTool.ConvertVersionTo2Digits(saveFile.lastSavedVersion), out result);
			result += 1E-06f;
			AdsModel.instance.ResetRateGameCount();
			StartCoroutine(PromptUpdateMessageSoon());
		}
		if (isNewGame)
		{
			LoadDefaultLanguage();
			playerModel.playerInfo.SetInstalledDateTime(GetCurrentUTCDateTime());
			playerModel.playerInfo.installedVersion = appVersion;
			if (IsRatedR())
			{
				AddHearts(8, IncomeType.None);
				AddCoins(3500f, IncomeType.None);
			}
			else
			{
				AddHearts(5, IncomeType.None);
				AddCoins(1000f, IncomeType.None);
			}
		}
	}

	private void Start()
	{
		GameObject gameObject = GameObject.Find("LoadingModel");
		if (gameObject == null)
		{
			float y = HUD.instance.transform.position.y;
			Transform transform = UnityEngine.Object.Instantiate(Resources.Load("HUD/LoadingModel") as GameObject, Vector3.zero, Quaternion.identity).transform;
			transform.position = new Vector3(0f, y, -45f);
		}
		BossScript.bossDeathDelegate = (BossScript.BossDeathDelegate)Delegate.Combine(BossScript.bossDeathDelegate, new BossScript.BossDeathDelegate(BossDeathHandler));
		LoadGame();
		lastTimeElapsedUpdateTime = GetCurrentUTCDateTime();
		SyncServerTimeOffset();
		if (false)
		{
			string empty = string.Empty;
			string text = empty;
			empty = text + "Screen Width:(" + Screen.width + "," + Screen.height + ")\n";
			text = empty;
			empty = text + "Screen dpi:" + Screen.dpi + "\n";
			text = empty;
			empty = text + "Camera Aspect Ratio:" + Camera.main.aspect + "\n";
			text = empty;
			empty = text + "Resolution:(" + Screen.resolutions[0].width + "," + Screen.resolutions[0].height + ")\n";
		}
		StartCoroutine(SetLanguageSoon());
		StartCoroutine(CheckBannerSoon());
		LoadingModel.instance.DoneLoadingGame();
		if (!saveModel.promptCopyRegularSaveFiles)
		{
		}
	}

	public static bool IsRatedR()
	{
		return isRatedR;
	}

	private void ToggleDoNotShowPanel(bool iValue)
	{
		if (iValue)
		{
			saveModel.promptCopyRegularSaveFiles = false;
		}
		else
		{
			saveModel.promptCopyRegularSaveFiles = true;
		}
	}

	private IEnumerator SetLanguageSoon()
	{
		yield return new WaitForSeconds(0.1f);
		ChangeLanguage(language);
	}

	private IEnumerator CheckBannerSoon()
	{
		yield return new WaitForSeconds(0.5f);
		HUD hud2 = null;
		GameObject tempGO = GameObject.Find("HUD");
		if (tempGO != null)
		{
			hud2 = tempGO.GetComponent<HUD>();
		}
	}

	private void Update()
	{
		if (Input.GetKeyDown(KeyCode.Escape))
		{
			HUD.instance.panelModel.CreateConfirmationPanel(ConfirmAndroidQuitAppYesHandler, null, null, Localization.GetLocalizedString(131), Localization.GetLocalizedString(132));
		}
		if (isTestMode)
		{
			if (Input.GetKeyDown("k"))
			{
				Debug.Log("Multiplier: " + playerModel.playerInfo.GetMultiplierAsInt() + "%, or " + playerModel.playerInfo.multiplier + " ( level " + playerModel.playerInfo.GetLevel() + " upgraded " + playerModel.playerInfo.totalWeaponsUpgraded + ")");
			}
			else if (Input.GetKeyDown("x"))
			{
				PlayScene.instance.GetCurrentBoss().KillBoss(iPrintWeaponBalanceStatsIfTestMode: false);
			}
			else if (Input.GetKeyDown("1"))
			{
				string text = "You are rewarded with " + instance.serverVars.instantBattleBonusDiamonds + " diamonds. Come back tomorrow for the next Crown Boss!";
				HUD.instance.narrator.PlayMessage(text);
			}
			else if (Input.GetKeyDown("2"))
			{
				PlayScene.instance.SelectWeapon(WeaponID.AA12);
			}
			else if (Input.GetKeyDown("3"))
			{
				PlayScene.instance.SelectWeapon(WeaponID.AK47);
			}
			else if (Input.GetKeyDown("4"))
			{
				ChangeLanguage(Language.English);
			}
			else if (Input.GetKeyDown("5"))
			{
				StartCoroutine(PromptUpdateMessageSoon());
			}
			else if (Input.GetKeyDown("6"))
			{
				TestAllWeapons(0);
			}
			else if (Input.GetKeyDown("7"))
			{
				TestAllWeapons(1);
			}
			else if (Input.GetKeyDown("8"))
			{
				StartCoroutine(PromptUpdateMessageSoon());
			}
			else if (Input.GetKeyDown("9"))
			{
				TestAllWeapons(3);
			}
			else if (Input.GetKeyDown("0"))
			{
				TestAllWeapons(4);
			}
			else if (Input.GetKeyDown(KeyCode.A))
			{
				PlayScene.instance.SelectStage(StageID.Secret);
			}
		}
	}

	private void TestAllWeapons(int iSection)
	{
		float num = 0.2f;
		int num2 = 15;
		int num3 = 0;
		int num4 = 0;
		UnityEngine.Object[] array = Resources.LoadAll("Weapons/");
		int num5 = array.Length;
		Debug.LogError("num prefabs in total:" + num5);
		int num6 = 5;
		int num7 = num5 / num6;
		int num8 = num7 * iSection;
		int num9 = num7 * (iSection + 1);
		if (num9 >= num5)
		{
			num9 = num5 - 1;
		}
		for (int i = num8; i < num9; i++)
		{
			GameObject gameObject = array[i] as GameObject;
			if (!(gameObject != null))
			{
				continue;
			}
			GameObject gameObject2 = UnityEngine.Object.Instantiate(gameObject);
			if (gameObject2 != null)
			{
				num3++;
				WeaponScript component = gameObject2.GetComponent<WeaponScript>();
				WeaponID weaponID = WeaponID.None;
				if (component != null)
				{
					weaponID = component.weaponID;
				}
				Vector3 localPosition = new Vector3((float)(num3 - num2 / 2) * num, (float)num4 * num, -0.5f);
				switch (weaponID)
				{
				case WeaponID.FireExtinguisher:
					UnityEngine.Object.Destroy(component.gameObject);
					break;
				case WeaponID.FlameThrowerGun:
					UnityEngine.Object.Destroy(component.gameObject);
					break;
				}
				gameObject2.transform.localPosition = localPosition;
				if (num3 >= num2)
				{
					num3 = 0;
					num4++;
				}
				if (gameObject2.GetComponent<Rigidbody>() != null)
				{
					gameObject2.GetComponent<Rigidbody>().isKinematic = true;
				}
			}
		}
	}

	private void ConfirmAndroidQuitAppYesHandler(PanelScript iPanelScript)
	{
		Application.Quit();
	}

	private void TestYesButtonHandler(PanelScript iPanelScript)
	{
		Debug.LogError("test yes in GM");
	}

	private void TestNoButtonHandler(PanelScript iPanelScript)
	{
		Debug.LogError("test no in GM");
	}

	private void OnApplicationQuit()
	{
		MonoBehaviour.print("GH: application quitting!");
		SaveGame();
	}

	private void OnApplicationPause(bool iPause)
	{
		if (iPause)
		{
			OnEnterBackgroundAction();
		}
		else
		{
			OnEnterForegroundAction();
		}
	}

	private void OnEnterForegroundAction()
	{
		if (isGameLoaded)
		{
			lastTimeElapsedUpdateTime = GetCurrentUTCDateTime();
			playerModel.SyncPlayerModel(iForceToSync: false);
			NotificationModel.instance.GetUnreadNotifications();
			SetIsConnectedToGHServer(iIsConnected: false);
			SyncServerTimeOffset();
		}
	}

	private void OnEnterBackgroundAction()
	{
		SaveGame();
		if (allowNotification)
		{
			SetNewLocalNotification();
		}
	}

	private void SetNewLocalNotification()
	{
	}

	public TimeSpan UpdateAndGetTotalGameTime()
	{
		if (playerModel.playerInfo != null)
		{
			playerModel.playerInfo.IncrementTotalGameTime(GetCurrentUTCDateTime() - lastTimeElapsedUpdateTime);
			lastTimeElapsedUpdateTime = GetCurrentUTCDateTime();
		}
		return playerModel.playerInfo.totalGameTime;
	}

	private IEnumerator PromptUpdateMessageSoon()
	{
		yield return new WaitForSeconds(2f);
	}

	private void BossDeathHandler(bool iIsDramaticKill, WeaponID iWeaponID, BodyPart iBodyPart, bool iHadCrown)
	{
		sessionKillCount++;
		if (iIsDramaticKill && !playerModel.playerInfo.IsHacker())
		{
		}
	}

	private IEnumerator RewardPromotionSoon(DateTime iCurrentTime, DateTime iLastDay, int iCoins, int iDiamonds, int iHearts)
	{
		yield return new WaitForSeconds(1f);
	}

	public WeaponInfo[] GetWeaponList(WeaponCategory category)
	{
		return weaponModel.GetWeaponList(category);
	}

	public WeaponInfo GetWeaponInfo(WeaponID iWeaponID)
	{
		return weaponModel.GetWeaponInfo(iWeaponID);
	}

	public bool BuyCoinWeapon(WeaponID iWeaponID)
	{
		return weaponModel.BuyCoinWeapon(iWeaponID);
	}

	public bool UpgradeWeapon(WeaponID iWeaponID)
	{
		return weaponModel.UpgradeWeapon(iWeaponID);
	}

	public WeaponLevel GetWeaponLevel(WeaponID iWeaponID)
	{
		return weaponModel.GetWeaponLevel(iWeaponID);
	}

	public void REMOVE_LATER_SetWeaponLevel(WeaponID iWeaponID, WeaponLevel iWeaponLevel)
	{
		weaponModel.REMOVE_LATER_SetWeaponLevel(iWeaponID, iWeaponLevel);
	}

	public WeaponPartInfo GetWeaponPartInfo(WeaponPartID iWeaponPartID)
	{
		return weaponModel.GetWeaponPartInfo(iWeaponPartID);
	}

	public WeaponPartID GetWeaponPartID(WeaponID iWeaponID, int iWeaponPartIndex)
	{
		return weaponModel.GetWeaponPartID(iWeaponID, iWeaponPartIndex);
	}

	public bool CanAssembleWeapon(WeaponID iWeaponID)
	{
		return weaponModel.CanAssembleWeapon(iWeaponID);
	}

	public void AssembleWeapon(WeaponID iWeaponID)
	{
		weaponModel.AssembleWeapon(iWeaponID);
	}

	public void StartAssemblingOneWeapon(WeaponInfo iWeaponInfo, bool iResumeAssembling)
	{
		weaponModel.StartAssemblingOneWeapon(iWeaponInfo, iResumeAssembling);
	}

	public bool CollectWeapon(WeaponID iWeaponID)
	{
		return weaponModel.CollectWeapon(iWeaponID);
	}

	public void BuyWeaponPart(WeaponPartID iWeaponPartID)
	{
		weaponModel.BuyWeaponPart(iWeaponPartID);
	}

	public void SellWeaponPart(WeaponPartID iWeaponPartID)
	{
		weaponModel.SellWeaponPart(iWeaponPartID);
	}

	public float GetDiamondCostToSpeedUpAssemble(WeaponID iWeaponID)
	{
		return weaponModel.GetDiamondCostToSpeedUpAssemble(iWeaponID);
	}

	public void SpeedUpAssemblingWeapon(WeaponID iWeaponID)
	{
		weaponModel.SpeedUpAssemblingWeapon(iWeaponID);
	}

	public bool HasEnoughCoins(float iCoins)
	{
		return true;
	}

	public void AddCoins(float iTotalCoins, IncomeType iIncomeType)
	{
		playerModel.AddCoins(iTotalCoins, iIncomeType);
	}

	public void SpendCoins(float iTotalCoins)
	{
		playerModel.SpendCoins(iTotalCoins);
	}

	public void AddCoins(float iTotalCoins, float iCoinsOnGround, IncomeType iIncomeType)
	{
		playerModel.AddCoins(iTotalCoins, iCoinsOnGround, iIncomeType);
	}

	public void AddCoinsViaWeapon(float iTotalCoins)
	{
		playerModel.AddCoinsViaWeapon(iTotalCoins);
	}

	public void SpendDiamonds(float iTotalDiamonds)
	{
		playerModel.SpendDiamonds(iTotalDiamonds);
	}

	public void AddDiamonds(float iTotalDiamonds, IncomeType iIncomeType)
	{
		playerModel.AddDiamonds(iTotalDiamonds, iIncomeType);
	}

	public void AddDiamonds(float iTotalDiamonds, float iDiamondsOnGround, IncomeType iIncomeType)
	{
		playerModel.AddDiamonds(iTotalDiamonds, iDiamondsOnGround, iIncomeType);
	}

	public void AddXP(float iAmount)
	{
		playerModel.AddXP(iAmount);
	}

	public void SpendHearts(int iAmount)
	{
		playerModel.SpendHearts(iAmount);
	}

	public void AddHearts(int iAmount, IncomeType iIncomeType)
	{
		playerModel.AddHearts(iAmount, iIncomeType);
	}

	public StageInfo GetStageInfo(StageID iStageID)
	{
		return stageModel.GetStageInfo(iStageID);
	}

	public bool BuyStage(StageID iStageID)
	{
		return stageModel.BuyStage(iStageID);
	}

	public bool SpeedUpStage(StageID iStageID)
	{
		return stageModel.SpeedUpStage(iStageID);
	}

	public void SaveGame()
	{
		saveModel.SaveToSaveFile();
	}

	private void LoadGame()
	{
		saveModel.LoadGame();
		isGameLoaded = true;
	}

	private SaveFile GetLatestSaveFile()
	{
		return saveModel.GetLatestSaveFile();
	}

	public string SaveAndPrintStats()
	{
		return saveModel.SaveAndPrintStats();
	}

	private void LoadDefaultLanguage()
	{
		saveModel.LoadDefaultLanguage();
	}

	public static bool IsIOS()
	{
		return false;
	}

	public static bool IsIPad()
	{
		if (HUD.instance != null)
		{
			return Camera.allCameras[0].aspect <= 1.3333334f && deviceType == DeviceType.iOS;
		}
		return GameObject.Find("0HUDCamera").GetComponent<Camera>().aspect <= 1.3333334f;
	}

	public static bool IsAndroid()
	{
		return deviceType == DeviceType.android;
	}

	public DateTime GetCurrentUTCDateTime()
	{
		return DateTime.UtcNow + playerModel.playerInfo.deviceTimeOffset;
	}

	public DateTime GetCurrentLocalDateTime()
	{
		return GetCurrentUTCDateTime() + TimeSpan.FromHours(playerModel.playerInfo.initialTimeOffset);
	}

	public TimeSpan GetDeviceTimeOffset()
	{
		if (playerModel == null)
		{
			return TimeSpan.Zero;
		}
		return playerModel.playerInfo.deviceTimeOffset;
	}

	public void SyncServerTimeOffset()
	{
		serverTimeRequestTime = DateTime.UtcNow;
		serverTimeRequestCount++;
		WebModel.instance.GetServerTime(SyncServerTimeOffsetSuccessfulHanlder, SyncServerTimeOffsetFailedHanlder);
	}

	public void SetIsConnectedToGHServer(bool iIsConnected)
	{
		bool flag = false;
		if (isConnectedToGHServer != iIsConnected)
		{
			flag = true;
		}
		isConnectedToGHServer = iIsConnected;
		if (flag && gHConnectionStateChangedDelegate != null)
		{
			gHConnectionStateChangedDelegate(iIsConnected);
		}
	}

	private void SyncServerTimeOffsetSuccessfulHanlder(Dictionary<string, object> iResult, object iSenderID)
	{
		if (isTestMode)
		{
			Debug.Log(string.Concat("GetServerTimeOffsetSuccessfulHanlder:(", iSenderID, ")", Json.Serialize(iResult)));
		}
		double totalSeconds = (DateTime.UtcNow - serverTimeRequestTime).TotalSeconds;
		if (totalSeconds > MAX_SERVER_TIME_REQUEST_LATENCY && serverTimeRequestCount <= MAX_SERVER_TIME_REQUEST_COUNT)
		{
			if (isTestMode)
			{
				Debug.Log("Getting server time delay is too long:" + totalSeconds);
			}
			SyncServerTimeOffset();
			return;
		}
		serverTimeRequestCount = 0;
		DateTime dateTimeFromDict = GHTool.GetDateTimeFromDict("server_time", iResult);
		dateTimeFromDict += TimeSpan.FromSeconds(totalSeconds / 2.0);
		TimeSpan timeSpan = dateTimeFromDict - DateTime.UtcNow;
		playerModel.playerInfo.UpdateDeviceTimeOffset(timeSpan);
		lastTimeElapsedUpdateTime = instance.GetCurrentUTCDateTime();
		if (isTestMode)
		{
			Debug.Log(string.Concat("Got new time offset from server:", timeSpan, ". Latency was:", totalSeconds));
		}
		SetIsConnectedToGHServer(iIsConnected: true);
	}

	private void SyncServerTimeOffsetFailedHanlder(string iErrorCode, string iErrorMessage, Dictionary<string, object> iResult, object iSenderID)
	{
		if (isTestMode)
		{
			Debug.Log("GetServerTimeOffsetFailedHanlder:(" + iErrorCode + ")" + iErrorMessage);
		}
		SetIsConnectedToGHServer(iIsConnected: false);
	}

	public bool HasInternet()
	{
		if (Application.internetReachability == NetworkReachability.NotReachable)
		{
			return false;
		}
		return true;
	}

	public static bool IsLowEndDevice()
	{
		return false;
	}

	public void UnloadUnusedAssetSoon(float iDur)
	{
		if (!willUnloadUnusedAssetSoon)
		{
			willUnloadUnusedAssetSoon = true;
			StartCoroutine(UnloadUnusedAssetSoonAction(iDur));
		}
	}

	private IEnumerator UnloadUnusedAssetSoonAction(float iDur)
	{
		yield return new WaitForSeconds(1f);
		Resources.UnloadUnusedAssets();
		willUnloadUnusedAssetSoon = false;
	}

	private void InitStaticVars(string iJSONString)
	{
		isMuteGame = false;
		theBossVoiceVolume = 1f;
		theBossTalkBubbleIsOn = true;
		theLanguage = Language.English;
		allowNotification = true;
		allowEveryPlay = true;
		showLockedCustomizationPanel = true;
		if (iJSONString != null && iJSONString.Length > 0 && Json.Deserialize(iJSONString) is Dictionary<string, object> iDictionary)
		{
			isMuteGame = GHTool.GetBoolFromDict("isMuteGame", iDictionary);
			theBossVoiceVolume = GHTool.GetFloatFromDict("theBossVoiceVolume", iDictionary);
			theBossTalkBubbleIsOn = GHTool.GetBoolFromDict("theBossTalkBubbleIsOn", iDictionary);
			theLanguage = (Language)GHTool.GetIntFromDict("theLanguage", iDictionary);
			allowNotification = GHTool.GetBoolFromDict("allowNotification", iDictionary);
			allowEveryPlay = GHTool.GetBoolFromDict("allowEveryPlay", iDictionary);
			showLockedCustomizationPanel = GHTool.GetBoolFromDict("showLockedCustomizationPanel", iDictionary);
		}
	}

	public string GetJSONString()
	{
		Dictionary<string, object> dictionary = new Dictionary<string, object>();
		dictionary["isMuteGame"] = isMuteGame;
		dictionary["theBossVoiceVolume"] = theBossVoiceVolume;
		dictionary["theBossTalkBubbleIsOn"] = theBossTalkBubbleIsOn;
		dictionary["theLanguage"] = (int)theLanguage;
		dictionary["allowNotification"] = allowNotification;
		dictionary["allowEveryPlay"] = allowEveryPlay;
		dictionary["showLockedCustomizationPanel"] = showLockedCustomizationPanel;
		return Json.Serialize(dictionary);
	}

	public void ChangeLanguage(Language iLanguage)
	{
		MonoBehaviour.print("----------- " + iLanguage.ToString().ToUpper() + "----------------");
		theLanguage = iLanguage;
		if (changedLanguageDelegate != null)
		{
			changedLanguageDelegate(theLanguage);
		}
	}

	public static void SetGameMuted(bool isMuted)
	{
		if (isMuteGame)
		{
			MonoBehaviour.print("Current = Muted ");
		}
		else
		{
			MonoBehaviour.print("Current = Unmuted ");
		}
		isMuteGame = isMuted;
		if (isMuteGame)
		{
			MonoBehaviour.print("New Current = Muted ");
		}
		else
		{
			MonoBehaviour.print("New Current = Unmuted ");
		}
		SoundManager.instance.SetSoundMute(isMuted);
	}

	public static void SetAllowNotifications(bool iEnabled)
	{
		allowNotification = iEnabled;
		if (!allowNotification)
		{
			GHTool.CancelAllLocalNotifications();
		}
	}

	public static void SetAllowEveryPlay(bool iEnabled)
	{
		allowEveryPlay = iEnabled;
		if (!allowEveryPlay)
		{
		}
	}

	public static void SetBossVoiceVolume(float iVolume)
	{
		theBossVoiceVolume = iVolume;
		if (iVolume >= 0.25f)
		{
			theBossVoiceVolume = 0.25f;
		}
	}

	public static void SetBossTalkBubble(bool iIsOn)
	{
		theBossTalkBubbleIsOn = iIsOn;
	}

	public bool CanDoBlood()
	{
		bool result = true;
		if (instance.serverVars.isInReview)
		{
			result = false;
		}
		if (playerModel.playerInfo.GetLevel() < serverVars.minLevelToShowBlood)
		{
			result = false;
		}
		return result;
	}

	private void InitEnumIDArrays()
	{
		Array values = Enum.GetValues(typeof(WeaponID));
		Array values2 = Enum.GetValues(typeof(WeaponPartID));
		Array values3 = Enum.GetValues(typeof(StageID));
		allWeaponIDs = new WeaponID[GHConst.WEAPON_ID_COUNT];
		allWeaponPartIDs = new WeaponPartID[GHConst.WEAPON_PART_ID_COUNT];
		allStageIDs = new StageID[GHConst.STAGE_ID_COUNT];
		values.CopyTo(allWeaponIDs, 0);
		values2.CopyTo(allWeaponPartIDs, 0);
		values3.CopyTo(allStageIDs, 0);
	}
}
