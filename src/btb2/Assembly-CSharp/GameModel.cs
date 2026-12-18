using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

public class GameModel : MonoBehaviour
{
	public delegate void UpdateCoinsDelegate(float iCoinAmount);

	public delegate void UpdateDiamondsDelegate(float iDiamondAmount);

	public delegate void UpdateHeartsDelegate(int iHeartAmount);

	public delegate void DoneAssemblingDelegate(WeaponInfo iWeaponInfo);

	public delegate void ChangedLanguageDelegate(Language iLanguage);

	public delegate void AutoShowObjectiveDelegate(ObjectiveID iObjectiveID);

	private static GameModel sharedInstance;

	public static DeviceType deviceType = DeviceType.android;

	public static ScreenRatio screenRatio;

	public static ScreenRatioHUD screenRatioHUD;

	public GameObject prefabWhatsNewPanel;

	private static float theGameVolume;

	private static float theBossVoiceVolume;

	private static bool theBossTalkBubbleIsOn;

	private static Language theLanguage;

	public FontModel fontModel;

	public static bool isTestMode;

	public static bool isRatedR;

	public static bool isWeaponBalaceMode;

	public static bool isAmazonAppStore;

	public static string appVersion = "2.8.0";

	public static bool isSuperMode;

	public static bool needToLog;

	public static bool isPreReleaseBuild;

	public static bool canDoFading = true;

	public readonly Hint hint;

	private Dictionary<WeaponID, WeaponInfo> allWeaponInfo = new Dictionary<WeaponID, WeaponInfo>();

	private List<WeaponInfo> allAssemblingWeapons = new List<WeaponInfo>();

	private Dictionary<WeaponPartID, WeaponPartInfo> allWeaponPartInfo = new Dictionary<WeaponPartID, WeaponPartInfo>();

	private Dictionary<StageID, StageInfo> allStageInfo = new Dictionary<StageID, StageInfo>();

	private List<StageInfo> allConstructingStages = new List<StageInfo>();

	private Dictionary<BossID, BossInfo> allBossInfo = new Dictionary<BossID, BossInfo>();

	private Dictionary<string, string[]> allBossText = new Dictionary<string, string[]>();

	private Dictionary<PowerUpID, PowerUpInfo> allPowerUpInfo = new Dictionary<PowerUpID, PowerUpInfo>();

	private Dictionary<ObjectiveID, ObjectiveInfo> allObjectiveInfo = new Dictionary<ObjectiveID, ObjectiveInfo>();

	private int[] objectiveCompleteCount = new int[GHConst.OBJECTIVE_ID_COUNT];

	private int[] weaponPartNeedCount = new int[GHConst.WEAPON_PART_ID_COUNT];

	private float[] dropChanceArray = new float[GHConst.WEAPON_PART_ID_COUNT];

	private float[] dropChanceArrayRare = new float[GHConst.WEAPON_PART_ID_COUNT];

	private float[] dropChanceArrayLegendary = new float[GHConst.WEAPON_PART_ID_COUNT];

	private Dictionary<NarratorMessageID, NarratorMessageInfo> allNarratorMessageInfo = new Dictionary<NarratorMessageID, NarratorMessageInfo>();

	private int weaponSpecStartIndex;

	private bool pickStageObjective;

	private ObjectiveID[] objectiveReqNone = new ObjectiveID[11]
	{
		ObjectiveID.Objective26,
		ObjectiveID.Objective27,
		ObjectiveID.Objective25,
		ObjectiveID.Objective28,
		ObjectiveID.Objective12,
		ObjectiveID.Objective10,
		ObjectiveID.Objective4,
		ObjectiveID.Objective7,
		ObjectiveID.Objective5,
		ObjectiveID.Objective50,
		ObjectiveID.Objective51
	};

	public ObjectiveID[] objectiveReqPlayground = new ObjectiveID[10]
	{
		ObjectiveID.Objective1,
		ObjectiveID.Objective2,
		ObjectiveID.Objective29,
		ObjectiveID.Objective30,
		ObjectiveID.Objective3,
		ObjectiveID.Objective8,
		ObjectiveID.Objective31,
		ObjectiveID.Objective20,
		ObjectiveID.Objective67,
		ObjectiveID.Objective52
	};

	public ObjectiveID[] objectiveReqFastFood = new ObjectiveID[5]
	{
		ObjectiveID.Objective15,
		ObjectiveID.Objective13,
		ObjectiveID.Objective14,
		ObjectiveID.Objective19,
		ObjectiveID.Objective61
	};

	public ObjectiveID[] objectiveReqFishMarket = new ObjectiveID[3]
	{
		ObjectiveID.Objective16,
		ObjectiveID.Objective17,
		ObjectiveID.Objective53
	};

	public ObjectiveID[] objectiveReqHallway = new ObjectiveID[5]
	{
		ObjectiveID.Objective22,
		ObjectiveID.Objective23,
		ObjectiveID.Objective24,
		ObjectiveID.Objective33,
		ObjectiveID.Objective34
	};

	public ObjectiveID[] objectiveReqArcade = new ObjectiveID[5]
	{
		ObjectiveID.Objective35,
		ObjectiveID.Objective36,
		ObjectiveID.Objective37,
		ObjectiveID.Objective38,
		ObjectiveID.Objective39
	};

	public ObjectiveID[] objectiveReqHauntedHouse = new ObjectiveID[6]
	{
		ObjectiveID.Objective40,
		ObjectiveID.Objective41,
		ObjectiveID.Objective54,
		ObjectiveID.Objective57,
		ObjectiveID.Objective65,
		ObjectiveID.Objective56
	};

	private WeaponInfo[][] weaponInfoOrder = new WeaponInfo[GHConst.WEAPON_CATEGORY_COUNT][];

	private BossInfo[] bossInfoOrder = new BossInfo[GHConst.BOSS_ID_COUNT];

	public DateTime lastTimeElapsedUpdateTime;

	public int sessionKillCount;

	private bool promotionChecked;

	public static bool canShowQuitAlert = true;

	private bool promptCopyRegularSaveFiles;

	private bool DisableSaving;

	private SaveFile newSaveFile = new SaveFile();

	public ServerHandler serverHandler;

	public AdsHandler adsHandler;

	public IAPHandler iAPHandler;

	public StatsHandler statsHandler;

	public Narrator narrator;

	public static UpdateCoinsDelegate updateCoinsDelegate;

	public static UpdateDiamondsDelegate updateDiamondsDelegate;

	public static UpdateHeartsDelegate updateHeartsDelegate;

	public DoneAssemblingDelegate doneAssemblingDelegate;

	public static ChangedLanguageDelegate changedLanguageDelegate;

	public static AutoShowObjectiveDelegate autoShowObjectiveDelegate;

	private float[] fastAssembleArray = new float[6] { 3f, 30f, 60f, 180f, 300f, 600f };

	private WeaponID[] fastAssembleWeapons = new WeaponID[6]
	{
		WeaponID.None,
		WeaponID.None,
		WeaponID.None,
		WeaponID.None,
		WeaponID.None,
		WeaponID.None
	};

	public static GameModel instance => sharedInstance;

	public static float gameVolume => theGameVolume;

	public static float bossVoiceVolume => theBossVoiceVolume;

	public static bool bossTalkBubbleIsOn => theBossTalkBubbleIsOn;

	public static Language language => theLanguage;

	public PlayerInfo playerInfo { get; private set; }

	public int objectiveExMarkCount { get; private set; }

	public WeaponID[] allWeaponIDs { get; private set; }

	public WeaponPartID[] allWeaponPartIDs { get; private set; }

	public PowerUpID[] allPowerUpIDs { get; private set; }

	public StageID[] allStageIDs { get; private set; }

	public BossID[] allBossIDs { get; private set; }

	public ObjectiveID[] allObjectiveIDs { get; private set; }

	public bool isNewGame { get; private set; }

	public bool isGameLoaded { get; private set; }

	public float coinEarnRate { get; private set; }

	public ServerVars serverVars { get; private set; }

	public void addToConstructingStages(StageInfo stageInfo)
	{
		allConstructingStages.Add(stageInfo);
	}

	private void Awake()
	{
		Application.targetFrameRate = 60;
		sharedInstance = this;
		isGameLoaded = false;
		isNewGame = false;
		SetScreenRatio();
		SaveFile saveFile = GetLatestSaveFile();
		if (isTestMode)
		{
		}
		if (saveFile == null)
		{
			isNewGame = true;
			saveFile = new SaveFile();
		}
		bool flag = false;
		MonoBehaviour.print(saveFile.lastSavedVersion + " : " + appVersion);
		if (saveFile.lastSavedVersion != appVersion)
		{
			flag = true;
		}
		if (!flag)
		{
			MonoBehaviour.print("Not Updating");
		}
		if (flag)
		{
			MonoBehaviour.print("I Just Updated");
			MonoBehaviour.print("GH: Player just updated:" + saveFile.lastSavedVersion + " -> " + appVersion);
			float result = 0f;
			float.TryParse(GHTool.ConvertVersionTo2Digits(saveFile.lastSavedVersion), out result);
			result += 1E-06f;
			if ((double)result < 1.2)
			{
				MonoBehaviour.print("just updated to 1.2");
				saveFile.objectiveExMarkCount = 0;
				saveFile.isLowHealingRate = true;
				saveFile.isHacker = false;
			}
			if ((double)result < 1.3 && !isNewGame)
			{
				MonoBehaviour.print("Running the 1.3 Updates");
				saveFile.previousReceiptsStored = false;
				saveFile.isNewWeapon = new bool[GHConst.WEAPON_ID_COUNT];
				saveFile.isNewWeapon[96] = true;
				saveFile.isNewWeapon[97] = true;
				saveFile.isNewWeapon[98] = true;
				saveFile.isNewWeapon[100] = true;
				saveFile.isNewWeapon[101] = true;
				saveFile.isNewWeapon[102] = true;
				saveFile.isNewWeapon[103] = true;
				saveFile.isNewWeapon[104] = true;
				saveFile.isNewWeapon[105] = true;
				saveFile.isNewWeapon[99] = true;
				saveFile.isNewWeapon[107] = true;
				saveFile.isNewWeapon[108] = true;
				saveFile.isNewWeapon[109] = true;
				saveFile.isNewWeapon[110] = true;
				saveFile.isNewWeapon[111] = true;
				saveFile.isNewWeapon[112] = true;
				saveFile.isNewWeapon[113] = true;
				if (96 < saveFile.weaponLevel.Length - 1)
				{
					saveFile.weaponLevel[96] = -3;
				}
				if (97 < saveFile.weaponLevel.Length - 1)
				{
					saveFile.weaponLevel[97] = -3;
				}
				int[] array = new int[GHConst.OBJECTIVE_ID_COUNT];
				for (int i = 0; i < array.Length; i++)
				{
					array[i] = 0;
				}
				saveFile.objectiveCompleteCount = array;
				ObjectiveID[] array2 = new ObjectiveID[GHConst.OBJECTIVE_ID_COUNT];
				array2 = (saveFile.objectiveID = getObjectivesFromFile());
				ObjectiveState[] array3 = new ObjectiveState[GHConst.OBJECTIVE_ID_COUNT];
				for (int j = 0; j < array3.Length; j++)
				{
					array3[j] = ObjectiveState.Locked;
				}
				int num = 0;
				for (int k = 0; k < GHConst.OBJECTIVE_ID_COUNT - 1; k++)
				{
					ObjectiveID objectiveID = array2[k];
					if (objectiveID < ObjectiveID.Objective50)
					{
						array3[k] = saveFile.objectiveState[num];
						num++;
					}
				}
				saveFile.objectiveState = array3;
			}
			if ((double)result < 1.5 && !isNewGame)
			{
				saveFile.customBossName = "Name your boss!";
				saveFile.canDoPhoto = false;
				promptCopyRegularSaveFiles = false;
				int[] array4 = new int[GHConst.BOSS_ID_COUNT];
				for (int l = 0; l < GHConst.BOSS_ID_COUNT; l++)
				{
					array4[l] = 0;
				}
				for (int m = 0; m < 8; m++)
				{
					array4[m] = saveFile.bossDieCount[m];
				}
				saveFile.bossDieCount = array4;
			}
			if ((double)result < 1.7 && !isNewGame)
			{
				Debug.Log("Upgrading to 1.7");
				LockNewWeapon(WeaponID.GangGun, saveFile);
				LockNewWeapon(WeaponID.EnergySword, saveFile);
				LockNewWeapon(WeaponID.Portal, saveFile);
			}
			if ((double)result < 1.8 && !isNewGame)
			{
				saveFile.battleRunAdCount = 0;
				LockNewWeapon(WeaponID.Cub, saveFile);
				LockNewWeapon(WeaponID.Crossbow, saveFile);
				LockNewWeapon(WeaponID.SoundGun, saveFile);
			}
			if ((double)result < 1.9 && !isNewGame)
			{
				LockNewWeapon(WeaponID.NeedleGun, saveFile);
				LockNewWeapon(WeaponID.Flakcannon, saveFile);
				LockNewWeapon(WeaponID.AA12, saveFile);
				LockNewWeapon(WeaponID.GrenadeLauncher, saveFile);
				LockNewWeapon(WeaponID.NESGun, saveFile);
			}
			if ((double)result < 1.9 && !isNewGame)
			{
				Debug.Log("Upgrading to 1.9");
				if (123 < saveFile.weaponLevel.Length)
				{
					saveFile.weaponLevel[123] = -3;
					saveFile.isNewWeapon[123] = true;
				}
				if (124 < saveFile.weaponLevel.Length)
				{
					saveFile.weaponLevel[124] = -3;
					saveFile.isNewWeapon[124] = true;
				}
				if (130 < saveFile.weaponLevel.Length)
				{
					saveFile.weaponLevel[130] = -3;
					saveFile.isNewWeapon[130] = true;
				}
				if (120 < saveFile.weaponLevel.Length)
				{
					saveFile.weaponLevel[120] = -3;
					saveFile.isNewWeapon[120] = true;
				}
				if (121 < saveFile.weaponLevel.Length)
				{
					saveFile.weaponLevel[121] = -3;
					saveFile.isNewWeapon[121] = true;
				}
			}
			if ((double)result < 2.0 && !isNewGame)
			{
				Debug.Log("Upgrading to 2.0");
				if (133 < saveFile.weaponLevel.Length)
				{
					saveFile.weaponLevel[133] = -3;
					saveFile.isNewWeapon[133] = true;
				}
				if (134 < saveFile.weaponLevel.Length)
				{
					saveFile.weaponLevel[134] = -3;
					saveFile.isNewWeapon[134] = true;
				}
				if (135 < saveFile.weaponLevel.Length)
				{
					saveFile.weaponLevel[135] = -3;
					saveFile.isNewWeapon[135] = true;
				}
				if (136 < saveFile.weaponLevel.Length)
				{
					saveFile.weaponLevel[136] = -3;
					saveFile.isNewWeapon[136] = true;
				}
				if (137 < saveFile.weaponLevel.Length)
				{
					saveFile.weaponLevel[137] = -3;
					saveFile.isNewWeapon[137] = true;
				}
				if (138 < saveFile.weaponLevel.Length)
				{
					saveFile.weaponLevel[138] = -3;
					saveFile.isNewWeapon[138] = true;
				}
				if (139 < saveFile.weaponLevel.Length)
				{
					saveFile.weaponLevel[139] = -3;
					saveFile.isNewWeapon[139] = true;
				}
				if (140 < saveFile.weaponLevel.Length)
				{
					saveFile.weaponLevel[140] = -3;
					saveFile.isNewWeapon[140] = true;
				}
				if (141 < saveFile.weaponLevel.Length)
				{
					saveFile.weaponLevel[141] = -3;
					saveFile.isNewWeapon[141] = true;
				}
				if (142 < saveFile.weaponLevel.Length)
				{
					saveFile.weaponLevel[142] = -3;
					saveFile.isNewWeapon[142] = true;
				}
			}
			if ((double)result < 2.1 && !isNewGame)
			{
				Debug.Log("Upgrading to 2.1");
				saveFile.battleRunAdCount = 0;
				LockNewWeapon(WeaponID.Blizzard, saveFile);
				LockNewWeapon(WeaponID.SantaSleigh, saveFile);
				LockNewWeapon(WeaponID.Snowman, saveFile);
				LockNewWeapon(WeaponID.ChristmasTree, saveFile);
				LockNewWeapon(WeaponID.Nutcracker, saveFile);
				LockNewWeapon(WeaponID.NaughtyNice, saveFile);
				LockNewWeapon(WeaponID.Menorah, saveFile);
			}
			if ((double)result < 2.2 && !isNewGame)
			{
				Debug.Log("Upgrading to 2.2");
				saveFile.battleRunAdCount = 0;
				LockNewWeapon(WeaponID.Stickers, saveFile);
				LockNewWeapon(WeaponID.Drill, saveFile);
				LockNewWeapon(WeaponID.MK14Mod1, saveFile);
			}
			if ((double)result < 2.3 && !isNewGame)
			{
				Debug.Log("Upgrading to 2.3");
				LockNewWeapon(WeaponID.Pinata, saveFile);
				LockNewWeapon(WeaponID.F2000Tactical, saveFile);
			}
			if ((double)result < 2.4 && !isNewGame)
			{
				Debug.Log("Upgrading to 2.4");
				LockNewWeapon(WeaponID.TinySpider, saveFile);
				LockNewWeapon(WeaponID.M4CQBR, saveFile);
			}
			if ((double)result < 2.7 && !isNewGame)
			{
				Debug.Log("Upgrading to 2.7");
				LockNewWeapon(WeaponID.Pendulum, saveFile);
				LockNewWeapon(WeaponID.MK46, saveFile);
			}
			if ((double)result < 2.8 && !isNewGame)
			{
				Debug.Log("Upgrading to 2.8");
				LockNewWeapon(WeaponID.ToiletBrushLauncher, saveFile);
				LockNewWeapon(WeaponID.AmazonDrone, saveFile);
				LockNewWeapon(WeaponID.C4, saveFile);
				LockNewWeapon(WeaponID.Teapot, saveFile);
				LockNewWeapon(WeaponID.TeslaGun, saveFile);
				LockNewWeapon(WeaponID.Dumbbell, saveFile);
				LockNewWeapon(WeaponID.Flamethrower, saveFile);
				LockNewWeapon(WeaponID.DrumCymbal, saveFile);
				LockNewWeapon(WeaponID.Piano, saveFile);
				LockNewWeapon(WeaponID.WolverineClaws, saveFile);
				LockNewWeapon(WeaponID.Crow, saveFile);
			}
		}
		InitStaticVars(saveFile);
		InitServerVars(saveFile);
		InitEnumIDArrays();
		LoadAllStageInfo(saveFile);
		LoadAllWeaponInfo(saveFile);
		LoadAllWeaponPartInfo(saveFile);
		LoadAllPowerUpInfo();
		LoadAllObjectiveInfo(saveFile);
		LoadAllBossInfo(saveFile);
		LoadAllBossText();
		LoadPlayerInfo(saveFile);
		LoadAllNarratorMessageInfo(saveFile);
		LoadAllRankInfo();
		SetDropChanceArray();
		iAPHandler.InitScript(saveFile);
		statsHandler.InitScript(saveFile);
		LoadGameModelSaveFileVars(saveFile);
		fastAssembleWeapons = saveFile.fastAssembleWeapons;
		promptCopyRegularSaveFiles = saveFile.promptCopyRegularSaveFiles;
		if (flag)
		{
			playerInfo.needToPromptRate = true;
			playerInfo.ratePromtCountLeft = 3;
			StartCoroutine(PromptUpdateMessageSoon());
		}
		if (isNewGame)
		{
			LoadDefaultLanguage();
			serverHandler.SetDeviceID();
			playerInfo.SetInstalledDateTime(GetCurrentDateTime());
			playerInfo.installedVersion = appVersion;
			playerInfo.lastDailyRewardReceivedTime = GetCurrentDateTime();
			saveFile.freeCoinTaskLeft[3] = saveFile.dailyCheckOutGameFreeCoinCount;
			saveFile.freeCoinTaskLeft[4] = 10;
			saveFile.freeCoinTaskLeft[0] = 1;
			saveFile.freeCoinTaskLeft[2] = 0;
			saveFile.freeCoinTaskLeft[1] = 1;
			saveFile.freeDiamondsTaskLeft = saveFile.dailyCheckOutGameFreeDiamondCount;
			narrator.DoIntroTutroialSequence();
			if (IsRatedR())
			{
				AddHearts(5, IncomeType.None);
				AddCoins(1500f, IncomeType.None);
			}
		}
		else if (playerInfo.isFirstDayPlaying && (GetCurrentDateTime() - playerInfo.installedDateTime).Days >= 1)
		{
			playerInfo.SetIsFirstDayPlaying(iIsFirstDayPlaying: false);
		}
		serverHandler.SetBaseServerURL();
	}

	private void LockNewWeapon(WeaponID iWeaponID, SaveFile iSaveFile)
	{
		if ((int)iWeaponID < iSaveFile.weaponLevel.Length)
		{
			iSaveFile.weaponLevel[(int)iWeaponID] = -3;
			iSaveFile.isNewWeapon[(int)iWeaponID] = true;
		}
	}

	private void Start()
	{
		UnityEngine.Object.Destroy(GameObject.Find("StagePlayground"));
		UnityEngine.Object.Destroy(GameObject.Find("StageHighSchool"));
		UnityEngine.Object.Destroy(GameObject.Find("StageFishMarket"));
		UnityEngine.Object.Destroy(GameObject.Find("StageFastFood"));
		UnityEngine.Object.Destroy(GameObject.Find("StageArcade"));
		UnityEngine.Object.Destroy(GameObject.Find("StageCandyShop"));
		UnityEngine.Object.Destroy(GameObject.Find("StageHallway"));
		UnityEngine.Object.Destroy(GameObject.Find("StageHauntedHouse"));
		UnityEngine.Object.Destroy(GameObject.Find("StageGarage"));
		UnityEngine.Object.Destroy(GameObject.Find("StageSpaceship"));
		BossScript.bossDeathDelegate = (BossScript.BossDeathDelegate)Delegate.Combine(BossScript.bossDeathDelegate, new BossScript.BossDeathDelegate(BossDeathHandler));
		LoadGame();
		StartCoroutine(StartAutoSave());
		StartCoroutine(ShowAnnouncementsSoon());
		StartCoroutine(RunSystemTimer());
		serverHandler.CheckGHServer();
		iAPHandler.VerifyBackupIAP();
		if (playerInfo.needToRewardFreeCoinTaskOnStartUp)
		{
			playerInfo.needToRewardFreeCoinTaskOnStartUp = false;
			adsHandler.RewardFreeCoinTask(playerInfo.currentFreeCoinsTaskType);
		}
		StartCoroutine(InitEtcetera());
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
			GHTool.CreateAlertPanel(null, null, "Device Info", empty);
		}
		StartCoroutine(SetLanguageSoon());
		StartCoroutine(CheckObjectivesSoon());
		StartCoroutine(CheckBannerSoon());
		if (!promptCopyRegularSaveFiles)
		{
			return;
		}
		if (playerInfo.level > 7)
		{
			promptCopyRegularSaveFiles = false;
		}
		else if (Application.platform == RuntimePlatform.Android && IsRatedR())
		{
			if (SaveLoad.CheckIfRegularVerSavesExistAndroid())
			{
				GHTool.CreateCheckBoxPanel(CopyRegularVerSaves, null, null, ToggleDoNotShowPanel, Localization.GetLocalizedString(135), Localization.GetLocalizedString(136), Localization.GetLocalizedString(137), string.Empty, string.Empty);
			}
		}
		else if (Application.platform != RuntimePlatform.IPhonePlayer || !IsRatedR())
		{
			promptCopyRegularSaveFiles = false;
		}
	}

	public static bool IsRatedR()
	{
		return isRatedR;
	}

	private void CopyRegularVerSaves(PanelScript iPanelScript)
	{
		DisableSaving = true;
		if (Application.platform == RuntimePlatform.Android)
		{
			SaveLoad.CopyRegularVerSaveFilesAndroid();
		}
		SaveLoad.UpdateRegularVerSaveFile();
		promptCopyRegularSaveFiles = false;
		PanelScript panelScript = GHTool.CreateAlertPanel(QuitGameClicked, QuitGameClicked, Localization.GetLocalizedString(138), Localization.GetLocalizedString(139));
		if (panelScript != null)
		{
			panelScript.pressButtonDestroyPanel = false;
		}
	}

	private IEnumerator PromptUpdateMessageSoon()
	{
		yield return new WaitForSeconds(2f);
		GameObject oneGO = UnityEngine.Object.Instantiate(prefabWhatsNewPanel) as GameObject;
		if (oneGO != null)
		{
			oneGO.transform.parent = PlayScene.instance.hud.transform;
			oneGO.transform.localPosition = new Vector3(0f, 0f, -3f);
			WhatsNewPanelScript whatsNewPanelScript = oneGO.GetComponent<WhatsNewPanelScript>();
			string titleStr2 = Localization.GetLocalizedString(146);
			titleStr2 = GHTool.ReplaceStringInString(titleStr2, "[Version]", appVersion);
			whatsNewPanelScript.SetTitle(titleStr2, iUpdatePosition: false);
			whatsNewPanelScript.AddNewItem(WeaponID.ToiletBrushLauncher);
			whatsNewPanelScript.AddNewItem(WeaponID.AmazonDrone);
			whatsNewPanelScript.AddNewItem(WeaponID.C4);
			whatsNewPanelScript.AddNewItem(WeaponID.Teapot);
			whatsNewPanelScript.AddNewItem(WeaponID.TeslaGun);
			whatsNewPanelScript.AddNewItem(WeaponID.Flamethrower);
			whatsNewPanelScript.AddNewItem(WeaponID.DrumCymbal);
			whatsNewPanelScript.AddNewItem(WeaponID.Piano);
			whatsNewPanelScript.AddNewItem(WeaponID.WolverineClaws);
			whatsNewPanelScript.AddNewItem(WeaponID.Crow);
			whatsNewPanelScript.SetDescription(Localization.GetLocalizedString(147) + ": " + GetStageInfo(StageID.CandyShop).GetStageName(), iUpdatePosition: false);
			whatsNewPanelScript.UpdateItemsPosition();
		}
	}

	private void ToggleDoNotShowPanel(bool iValue)
	{
		if (iValue)
		{
			promptCopyRegularSaveFiles = false;
		}
		else
		{
			promptCopyRegularSaveFiles = true;
		}
	}

	private IEnumerator SetLanguageSoon()
	{
		yield return new WaitForSeconds(0.1f);
		ChangeLanguage(language);
	}

	private IEnumerator CheckObjectivesSoon()
	{
		yield return new WaitForSeconds(0.1f);
		UnlockLvlObjective();
		CompleteLvlObjective();
	}

	private IEnumerator CheckBannerSoon()
	{
		yield return new WaitForSeconds(0.5f);
		HUD hud = null;
		GameObject tempGO = GameObject.Find("HUD");
		if (tempGO != null)
		{
			hud = tempGO.GetComponent<HUD>();
		}
		if (hud != null && !hud.showingBanner && serverVars.canDoPhoto && playerInfo.level >= 8)
		{
			hud.LoadBanner();
		}
	}

	private void Update()
	{
		if (Input.GetKeyDown(KeyCode.Escape) && IsAndroid() && canShowQuitAlert)
		{
			canShowQuitAlert = false;
			PanelScript panelScript = GHTool.CreateConfirmationPanel(QuitGameClicked, QuitGameCancelled, QuitGameCancelled, Localization.GetLocalizedString(131), Localization.GetLocalizedString(132));
			if (panelScript != null)
			{
				panelScript.pressButtonDestroyPanel = false;
			}
		}
		if (!isTestMode)
		{
			return;
		}
		if (Input.GetKeyDown("1"))
		{
			instance.BelowLevelToHaveBlood();
			return;
		}
		if (Input.GetKeyDown("2"))
		{
			MonoBehaviour.print(string.Concat("setting weapon:", PlayScene.instance.GetCurrentWeaponID(), "from level:", allWeaponInfo[PlayScene.instance.GetCurrentWeaponID()].weaponLevel, " to ", WeaponLevel.Maxed));
			REMOVE_LATER_SetWeaponLevel(PlayScene.instance.GetCurrentWeaponID(), WeaponLevel.Maxed);
			return;
		}
		if (Input.GetKeyDown("3"))
		{
			AddDiamonds(1000f, 0f, IncomeType.None);
			AddCoins(100000f, IncomeType.None);
			return;
		}
		if (Input.GetKeyDown("4"))
		{
			StartCoroutine(PromptUpdateMessageSoon());
			return;
		}
		if (Input.GetKeyDown("5"))
		{
			PlayScene.instance.SelectStage(StageID.CandyShop);
			return;
		}
		if (Input.GetKeyDown("8"))
		{
			PlayScene.instance.DropDiamondsOnGround(30f);
			return;
		}
		if (Input.GetKeyDown("9"))
		{
			AddCoins(100f, 15f, IncomeType.None);
			return;
		}
		if (Input.GetKeyDown("z"))
		{
			AddCoins(0.3f, IncomeType.None);
			return;
		}
		if (Input.GetKeyDown("x"))
		{
			PlayScene.instance.GetCurrentBoss().KillBoss(iPrintWeaponBalanceStatsIfTestMode: false);
			return;
		}
		if (Input.GetKeyDown("="))
		{
			AddCoins(33346f, IncomeType.None);
			AddDiamonds(4561f, IncomeType.None);
			AddHearts(10, IncomeType.None);
			return;
		}
		if (Input.GetKeyDown("-"))
		{
			playerInfo.SetCoins(0f);
			playerInfo.SetDiamonds(0f);
			AddCoins(1f, IncomeType.None);
			SpendCoins(1f);
			AddDiamonds(1f, IncomeType.None);
			SpendDiamonds(1f);
			return;
		}
		if (Input.GetKeyDown("m"))
		{
			PlayScene.instance.GetCurrentBoss().PlayDumbAction();
			return;
		}
		if (Input.GetKeyDown("q"))
		{
			int iWeaponID;
			WeaponInfo weaponInfo;
			do
			{
				iWeaponID = UnityEngine.Random.Range(0, GHConst.WEAPON_ID_COUNT);
				weaponInfo = GetWeaponInfo((WeaponID)iWeaponID);
			}
			while (weaponInfo == null || (weaponInfo.weaponLevel != 0 && weaponInfo.weaponLevel != WeaponLevel.Maxed));
			PlayScene.instance.SelectWeapon((WeaponID)iWeaponID);
			return;
		}
		if (Input.GetKeyDown("e"))
		{
			PlayScene.instance.GetBoss().SeverBossLimb(PlayScene.instance.GetBoss().head.gameObject, new Vector3(0f, 200f, 0f), isRelativeForce: true);
			PlayScene.instance.GetBoss().SeverBossLimb(BodyPartType.LeftFoot, new Vector3(0f, 200f, 0f), isRelativeForce: true);
			PlayScene.instance.GetBoss().SeverBossLimb(BodyPartType.RightFoot);
			PlayScene.instance.GetBoss().SeverBossLimb(BodyPartType.LeftHand);
			PlayScene.instance.GetBoss().SeverBossLimb(BodyPartType.RightHand);
			return;
		}
		if (Input.GetKeyDown("w"))
		{
			PlayScene.instance.GetBoss().RescaleBoss(0.5f);
			return;
		}
		if (Input.GetKeyDown("j"))
		{
			foreach (NarratorMessageID key in allNarratorMessageInfo.Keys)
			{
				NarratorMessageInfo narratorMessageInfo = allNarratorMessageInfo[key];
				narratorMessageInfo.increaseTimesSeen();
				narratorMessageInfo.increaseTimesSeen();
				narratorMessageInfo.increaseTimesSeen();
			}
			return;
		}
		if (Input.GetKeyDown("l"))
		{
			for (int i = 0; i < GHConst.WEAPON_ID_COUNT; i++)
			{
				GetWeaponInfo((WeaponID)i)?.REMOVE_LATER_SetLevel(WeaponLevel.Unlocked);
			}
		}
		else if (Input.GetKeyDown("p"))
		{
			narrator.DoMultiplierTutorialSequence();
		}
		else if (Input.GetKeyDown("k"))
		{
			Debug.Log("Multiplier: " + playerInfo.GetMultiplierAsInt() + "%, or " + playerInfo.multiplier + " ( level " + playerInfo.level + " upgraded " + playerInfo.totalWeaponsUpgraded + ")");
		}
		else if (Input.GetKeyDown("o"))
		{
			for (int j = 0; j < GHConst.OBJECTIVE_ID_COUNT - 1; j++)
			{
				MonoBehaviour.print(string.Concat(allObjectiveInfo[allObjectiveIDs[j]].objectiveID, ": ", allObjectiveInfo[allObjectiveIDs[j]].objectiveState));
			}
		}
	}

	private void LoadAllWeaponInfo(SaveFile iSaveFile)
	{
		string path = "Documents/WeaponInfo";
		TextAsset textAsset = (TextAsset)Resources.Load(path, typeof(TextAsset));
		if (textAsset == null)
		{
			Debug.LogError("Can't load WeaponInfo.txt");
		}
		string text = textAsset.text;
		List<WeaponInfo>[] array = new List<WeaponInfo>[GHConst.WEAPON_CATEGORY_COUNT];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = new List<WeaponInfo>();
		}
		string[] array2 = text.Split('\n');
		for (int j = 1; j < array2.Length; j++)
		{
			string text2 = array2[j];
			if (text2.Trim() == string.Empty)
			{
				continue;
			}
			string[] array3 = GHTool.ParseRow(text2);
			if (array3[0].Trim() == "WeaponType" || array3[0].Trim() == string.Empty)
			{
				continue;
			}
			string value = array3[0].Trim();
			object @enum = GetEnum(typeof(WeaponID), value);
			if (@enum == null)
			{
				continue;
			}
			WeaponID weaponID = (WeaponID)(int)@enum;
			string text3 = array3[2].Trim();
			@enum = GetEnum(typeof(WeaponCategory), text3);
			if (@enum == null)
			{
				Debug.LogWarning(text3 + " is not found in GHConst.WeaponCategory");
				continue;
			}
			WeaponCategory weaponCategory = (WeaponCategory)(int)@enum;
			WeaponUniqueness iWeaponUniqueness = (WeaponUniqueness)Convert.ToInt32(array3[6]);
			float iCostCoin = (float)Convert.ToDouble(array3[3]);
			float iCostUpgrade = (float)Convert.ToDouble(array3[4]);
			float iAssembleTime = (float)Convert.ToDouble(array3[5]);
			bool flag = Convert.ToBoolean(Convert.ToInt16(array3[7]));
			if (flag && !IsRatedR())
			{
				continue;
			}
			WeaponPartID weaponPartID = (WeaponPartID)(int)GHTool.GetEnum(typeof(WeaponPartID), array3[8]);
			WeaponPartID weaponPartID2 = (WeaponPartID)(int)GHTool.GetEnum(typeof(WeaponPartID), array3[9]);
			WeaponPartID weaponPartID3 = (WeaponPartID)(int)GHTool.GetEnum(typeof(WeaponPartID), array3[10]);
			int num = 12;
			string[] array4 = new string[GHConst.LANGUAGE_COUNT];
			array4[0] = array3[1].Trim();
			for (int k = 1; k < GHConst.LANGUAGE_COUNT; k++)
			{
				array4[k] = array3[k + num - 1].Trim();
			}
			WeaponLevel weaponLevel = WeaponLevel.Locked;
			DateTime iAssembleStartTime = new DateTime(0L);
			int num2 = (int)weaponID;
			if (num2 < iSaveFile.weaponLevel.Length - 1)
			{
				weaponLevel = (WeaponLevel)iSaveFile.weaponLevel[num2];
			}
			if (num2 < iSaveFile.weaponAssembleStartTime.Length - 1)
			{
				iAssembleStartTime = iSaveFile.weaponAssembleStartTime[num2];
			}
			bool iIsNewWeapon = true;
			if (iSaveFile.isNewWeapon == null)
			{
				iIsNewWeapon = false;
			}
			else if (num2 < iSaveFile.isNewWeapon.Length - 1)
			{
				iIsNewWeapon = iSaveFile.isNewWeapon[num2];
			}
			WeaponInfo weaponInfo = new WeaponInfo(weaponID, weaponCategory, iCostCoin, flag, iCostUpgrade, weaponLevel, iWeaponUniqueness, iAssembleTime, array4, iAssembleStartTime, iIsNewWeapon);
			weaponInfo.SetWeaponParts(weaponPartID, weaponPartID2, weaponPartID3);
			allWeaponInfo.Add(weaponID, weaponInfo);
			array[(int)weaponCategory].Add(weaponInfo);
			if (weaponLevel == WeaponLevel.Assembling)
			{
				allAssemblingWeapons.Add(weaponInfo);
			}
			if (weaponInfo.weaponLevel == WeaponLevel.Assembling || weaponInfo.weaponLevel == WeaponLevel.ToBeCollected)
			{
				StartAssemblingOneWeapon(weaponInfo, iResumeAssembling: true);
			}
			if (weaponInfo.weaponLevel == WeaponLevel.Locked)
			{
				if (weaponPartID != 0)
				{
					weaponPartNeedCount[(int)weaponPartID]++;
				}
				if (weaponPartID2 != 0)
				{
					weaponPartNeedCount[(int)weaponPartID2]++;
				}
				if (weaponPartID3 != 0)
				{
					weaponPartNeedCount[(int)weaponPartID3]++;
				}
			}
		}
		for (int l = 0; l < GHConst.WEAPON_CATEGORY_COUNT; l++)
		{
			List<WeaponInfo> list = array[l];
			weaponInfoOrder[l] = list.ToArray();
		}
	}

	public WeaponInfo[] GetWeaponList(WeaponCategory category)
	{
		return weaponInfoOrder[(int)category];
	}

	public WeaponInfo GetWeaponInfo(WeaponID iWeaponID)
	{
		if (allWeaponInfo.ContainsKey(iWeaponID))
		{
			return allWeaponInfo[iWeaponID];
		}
		if (iWeaponID == WeaponID.StageWeapon || iWeaponID == WeaponID.None || iWeaponID == WeaponID.Shards || iWeaponID == WeaponID.Coin)
		{
			return null;
		}
		Debug.LogWarning(string.Concat("Cannot find weapon: ", iWeaponID, " in allWeaponInfo. Check to make sure it is an unique weapon."));
		return null;
	}

	public bool BuyCoinWeapon(WeaponID iWeaponID)
	{
		WeaponInfo weaponInfo = GetWeaponInfo(iWeaponID);
		WeaponLevel weaponLevel = weaponInfo.weaponLevel;
		bool flag = false;
		if (weaponLevel == WeaponLevel.Locked && weaponInfo.costCoin >= 1f)
		{
			if (playerInfo.coins < weaponInfo.costCoin)
			{
				MonoBehaviour.print("not enough coins");
				flag = false;
			}
			else
			{
				flag = true;
				SpendCoins(weaponInfo.costCoin);
			}
		}
		if (flag)
		{
			weaponInfo.UnlockWeapon();
			MonoBehaviour.print(string.Concat("purchasing weapon: ", iWeaponID, " tofix:need sound"));
			if (iWeaponID == WeaponID.FoamFinger && instance.GetObjectiveInfo(ObjectiveID.Objective43).objectiveState == ObjectiveState.Locked)
			{
				instance.UnlockObjective(ObjectiveID.Objective43);
			}
			else if (iWeaponID == WeaponID.PepperSpray && instance.GetObjectiveInfo(ObjectiveID.Objective44).objectiveState == ObjectiveState.Locked)
			{
				instance.UnlockObjective(ObjectiveID.Objective44);
			}
			else if (iWeaponID == WeaponID.Crowbar && instance.GetObjectiveInfo(ObjectiveID.Objective45).objectiveState == ObjectiveState.Locked)
			{
				instance.UnlockObjective(ObjectiveID.Objective45);
			}
			else if (iWeaponID == WeaponID.Egg && instance.GetObjectiveInfo(ObjectiveID.Objective46).objectiveState == ObjectiveState.Locked)
			{
				instance.UnlockObjective(ObjectiveID.Objective46);
			}
			else if (iWeaponID == WeaponID.PopBottles && instance.GetObjectiveInfo(ObjectiveID.Objective47).objectiveState == ObjectiveState.Locked)
			{
				instance.UnlockObjective(ObjectiveID.Objective47);
			}
			else if (iWeaponID == WeaponID.ChalkBrush && instance.GetObjectiveInfo(ObjectiveID.Objective6).objectiveState == ObjectiveState.Locked)
			{
				instance.UnlockObjective(ObjectiveID.Objective6);
			}
			else if (iWeaponID == WeaponID.Landmine && instance.GetObjectiveInfo(ObjectiveID.Objective55).objectiveState == ObjectiveState.Locked)
			{
				instance.UnlockObjective(ObjectiveID.Objective55);
			}
			else if (iWeaponID == WeaponID.MingVase && instance.GetObjectiveInfo(ObjectiveID.Objective62).objectiveState == ObjectiveState.Locked)
			{
				instance.UnlockObjective(ObjectiveID.Objective62);
			}
			else if (iWeaponID == WeaponID.FootBall && instance.GetObjectiveInfo(ObjectiveID.Objective66).objectiveState == ObjectiveState.Locked)
			{
				instance.UnlockObjective(ObjectiveID.Objective66);
			}
			else if (iWeaponID == WeaponID.Balloon && instance.GetObjectiveInfo(ObjectiveID.Objective69).objectiveState == ObjectiveState.Locked)
			{
				instance.UnlockObjective(ObjectiveID.Objective69);
			}
			else if (iWeaponID == WeaponID.NemeanCestus && instance.GetObjectiveInfo(ObjectiveID.Objective68).objectiveState == ObjectiveState.Locked)
			{
				instance.UnlockObjective(ObjectiveID.Objective68);
			}
			else if (iWeaponID == WeaponID.SpinningTorch && instance.GetObjectiveInfo(ObjectiveID.Objective58).objectiveState == ObjectiveState.Locked)
			{
				instance.UnlockObjective(ObjectiveID.Objective58);
			}
		}
		return flag;
	}

	public bool UpgradeWeapon(WeaponID iWeaponID)
	{
		WeaponInfo weaponInfo = GetWeaponInfo(iWeaponID);
		WeaponLevel weaponLevel = weaponInfo.weaponLevel;
		bool flag = false;
		if (weaponLevel == WeaponLevel.Unlocked)
		{
			if (playerInfo.coins < weaponInfo.costUpgrade)
			{
				flag = false;
			}
			else
			{
				flag = true;
				SpendCoins(weaponInfo.costUpgrade);
			}
		}
		if (flag)
		{
			weaponInfo.UpgradeWeapon();
			MonoBehaviour.print("upgrading weapon: " + iWeaponID);
			if (instance.GetObjectiveInfo(ObjectiveID.Objective28).objectiveState == ObjectiveState.Showing)
			{
				instance.CompleteObjective(ObjectiveID.Objective28);
			}
		}
		return flag;
	}

	public WeaponLevel GetWeaponLevel(WeaponID iWeaponID)
	{
		return GetWeaponInfo(iWeaponID).weaponLevel;
	}

	public void REMOVE_LATER_SetWeaponLevel(WeaponID iWeaponID, WeaponLevel iWeaponLevel)
	{
		if (allWeaponInfo.ContainsKey(iWeaponID))
		{
			allWeaponInfo[iWeaponID].REMOVE_LATER_SetLevel(iWeaponLevel);
		}
	}

	private void LoadAllWeaponPartInfo(SaveFile iSaveFile)
	{
		string path = "Documents/WeaponPartInfo";
		TextAsset textAsset = (TextAsset)Resources.Load(path, typeof(TextAsset));
		if (textAsset == null)
		{
			Debug.LogError("Can't load Documents/WeaponPartInfo.txt");
		}
		string text = textAsset.text;
		string[] array = text.Split('\n');
		for (int i = 1; i < array.Length; i++)
		{
			string text2 = array[i];
			if (text2.Trim() == string.Empty)
			{
				continue;
			}
			string[] array2 = GHTool.ParseRow(text2);
			if (!(array2[0].Trim() == "WeaponPartID") && !(array2[0].Trim() == string.Empty))
			{
				string text3 = array2[0].Trim();
				WeaponPartID weaponPartID = (WeaponPartID)(int)GHTool.GetEnum(typeof(WeaponPartID), array2[0].Trim());
				int num = 7;
				string[] array3 = new string[GHConst.LANGUAGE_COUNT];
				for (int j = 0; j < GHConst.LANGUAGE_COUNT; j++)
				{
					array3[j] = array2[j + num].Trim();
				}
				float iCostDiamond = (float)Convert.ToDouble(array2[1]);
				float num2 = (float)Convert.ToDouble(array2[2]);
				bool iIsRare = false;
				if (array2[4].ToString().Trim() == "1")
				{
					iIsRare = true;
				}
				bool iIsPirateOnly = false;
				if (array2[5].ToString().Trim() == "1")
				{
					iIsPirateOnly = true;
				}
				int num3 = 0;
				bool iHasFound = false;
				int num4 = (int)weaponPartID;
				if (num4 < iSaveFile.weaponPartCount.Length)
				{
					num3 = iSaveFile.weaponPartCount[num4];
				}
				weaponPartNeedCount[num4] -= num3;
				if (num4 < iSaveFile.weaponPartHasFound.Length)
				{
					iHasFound = iSaveFile.weaponPartHasFound[num4];
				}
				WeaponPartInfo value = new WeaponPartInfo(weaponPartID, iCostDiamond, num3, iHasFound, iIsRare, iIsPirateOnly, array3);
				allWeaponPartInfo.Add(weaponPartID, value);
			}
		}
	}

	public WeaponPartInfo GetWeaponPartInfo(WeaponPartID iWeaponPartID)
	{
		if (allWeaponPartInfo.ContainsKey(iWeaponPartID))
		{
			return allWeaponPartInfo[iWeaponPartID];
		}
		if (iWeaponPartID == WeaponPartID.None)
		{
			Debug.LogWarning("GameModel.GetWeaponPartInfo: weapon part id is NONE");
			return null;
		}
		Debug.LogError(string.Concat("Cannot find weapon part:", iWeaponPartID, " in allWeaponPartInfo."));
		return null;
	}

	public WeaponPartID GetWeaponPartID(WeaponID iWeaponID, int iWeaponPartIndex)
	{
		return allWeaponInfo[iWeaponID].GetWeaponParts()[iWeaponPartIndex];
	}

	public void AddWeaponPart(WeaponPartID iWeaponPartID)
	{
		WeaponPartInfo weaponPartInfo = GetWeaponPartInfo(iWeaponPartID);
		weaponPartInfo.IncrementCount();
	}

	public bool CanAssembleWeapon(WeaponID iWeaponID)
	{
		WeaponInfo weaponInfo = GetWeaponInfo(iWeaponID);
		if (!weaponInfo.requiresParts || weaponInfo.weaponLevel != WeaponLevel.Locked)
		{
			return false;
		}
		WeaponPartID[] weaponParts = weaponInfo.GetWeaponParts();
		bool result = true;
		for (int i = 0; i < weaponParts.Length; i++)
		{
			if (weaponParts[i] != 0 && GetWeaponPartInfo(weaponParts[i]).count < 1)
			{
				result = false;
				break;
			}
		}
		return result;
	}

	public void AssembleWeapon(WeaponID iWeaponID)
	{
		WeaponInfo weaponInfo = GetWeaponInfo(iWeaponID);
		WeaponPartID[] weaponParts = weaponInfo.GetWeaponParts();
		StartAssemblingOneWeapon(weaponInfo, iResumeAssembling: false);
		for (int i = 0; i < weaponParts.Length; i++)
		{
			if (weaponParts[i] != 0)
			{
				GetWeaponPartInfo(weaponParts[i]).DecrementCount();
			}
		}
		SpendCoins(weaponInfo.costCoin);
	}

	public float[] getFastAssembleArray()
	{
		return fastAssembleArray;
	}

	public WeaponID[] getFastAssembleWeapons()
	{
		return fastAssembleWeapons;
	}

	public float getFastAssembleTime(WeaponID iWeaponID)
	{
		for (int i = 0; i < fastAssembleWeapons.Length; i++)
		{
			if (iWeaponID == fastAssembleWeapons[i])
			{
				return fastAssembleArray[i];
			}
		}
		return -1f;
	}

	public void StartAssemblingOneWeapon(WeaponInfo iWeaponInfo, bool iResumeAssembling)
	{
		if (!iResumeAssembling)
		{
			iWeaponInfo.assembleStartTime = GetCurrentDateTime();
			int totalAssembleWeaponCount = playerInfo.totalAssembleWeaponCount;
			if (totalAssembleWeaponCount < fastAssembleArray.Length)
			{
				float num = fastAssembleArray[totalAssembleWeaponCount];
				fastAssembleWeapons[totalAssembleWeaponCount] = iWeaponInfo.weaponID;
				iWeaponInfo.assembleStartTime = GetCurrentDateTime() - TimeSpan.FromSeconds(iWeaponInfo.assembleTime * 60f - num);
			}
			if (instance.GetObjectiveInfo(ObjectiveID.Objective31).objectiveState == ObjectiveState.Showing)
			{
				instance.CompleteObjective(ObjectiveID.Objective31);
			}
			instance.playerInfo.IncrementTotalAssembleWeaponCount();
		}
		iWeaponInfo.StartAssembling();
		allAssemblingWeapons.Add(iWeaponInfo);
	}

	private void CompleteAssembling(WeaponInfo iWeaponInfo)
	{
		if (!HUD.IsCurrentlyShowingWorkshop())
		{
			narrator.PlayMessage(NarratorMessageID.NotificationWeaponAssembled);
		}
		allAssemblingWeapons.Remove(iWeaponInfo);
		iWeaponInfo.FinishAssembling();
		if (doneAssemblingDelegate != null)
		{
			doneAssemblingDelegate(iWeaponInfo);
		}
	}

	public bool CollectWeapon(WeaponID iWeaponID)
	{
		bool result = false;
		bool flag = false;
		if (!serverVars.needInternetToCollectWeapon || HasInternet() || !flag)
		{
			WeaponInfo weaponInfo = GetWeaponInfo(iWeaponID);
			float num = weaponInfo.assembleTime * 60f - (float)(GetCurrentDateTime() - weaponInfo.assembleStartTime).TotalSeconds;
			if (num <= 3f)
			{
				weaponInfo.CollectWeapon();
				instance.narrator.PlayWeaponCollectedMessage(iWeaponID);
				PlayScene.instance.SelectWeapon(iWeaponID);
				result = true;
			}
		}
		else
		{
			GHTool.CreateAlertPanel(null, null, Localization.GetLocalizedString(51), Localization.GetLocalizedString(52));
		}
		return result;
	}

	private void CloseCollectWeaponNoInternetPanel()
	{
	}

	public void BuyWeaponPart(WeaponPartID iWeaponPartID)
	{
		WeaponPartInfo weaponPartInfo = GetWeaponPartInfo(iWeaponPartID);
		if (weaponPartInfo.rareness == WeaponPartRareness.Common)
		{
			instance.statsHandler.IncrementDiamondSpentWeaopnPartsCommon(weaponPartInfo.costDiamond);
		}
		else
		{
			instance.statsHandler.IncrementDiamondSpentWeaponPartsUnique(weaponPartInfo.costDiamond);
		}
		instance.SpendDiamonds(weaponPartInfo.costDiamond);
		instance.RewardPlayerWeaponPart(iWeaponPartID);
		if (instance.GetObjectiveInfo(ObjectiveID.Objective49).objectiveState == ObjectiveState.Showing)
		{
			instance.CompleteObjective(ObjectiveID.Objective49);
		}
	}

	public void SellWeaponPart(WeaponPartID iWeaponPartID)
	{
		WeaponPartInfo weaponPartInfo = allWeaponPartInfo[iWeaponPartID];
		weaponPartInfo.DecrementCount();
		AddCoins(weaponPartInfo.sellPrice, IncomeType.None);
	}

	public float GetDiamondCostToSpeedUpAssemble(float iMinutesLeft)
	{
		int num = Mathf.CeilToInt(iMinutesLeft / 15f) * 15;
		int num2 = Mathf.CeilToInt((float)num / serverVars.speedUpCostDiamondRatio);
		return num2;
	}

	public float GetDiamondCostToSpeedUpAssemble(WeaponID iWeaponID)
	{
		float iMinutesLeft = (float)(allWeaponInfo[iWeaponID].assembleStartTime - GetCurrentDateTime()).TotalMinutes + allWeaponInfo[iWeaponID].assembleTime;
		return GetDiamondCostToSpeedUpAssemble(iMinutesLeft);
	}

	public void SpeedUpAssemblingWeapon(WeaponID iWeaponID)
	{
		float iMinutesLeft = (float)(allWeaponInfo[iWeaponID].assembleStartTime - GetCurrentDateTime()).TotalMinutes + allWeaponInfo[iWeaponID].assembleTime;
		float diamondCostToSpeedUpAssemble = GetDiamondCostToSpeedUpAssemble(iMinutesLeft);
		if (diamondCostToSpeedUpAssemble < playerInfo.diamonds)
		{
			SpendDiamonds(diamondCostToSpeedUpAssemble);
			allWeaponInfo[iWeaponID].assembleStartTime = DateTime.MinValue;
			allWeaponInfo[iWeaponID].FinishAssembling();
			instance.playerInfo.IncrementWeaponsSpedUp();
			instance.statsHandler.IncrementDiamondSpentAssembleSpeedUp(diamondCostToSpeedUpAssemble);
		}
		else
		{
			ShowNeedMoreDiamondsPanel(diamondCostToSpeedUpAssemble, IAPConvertType.WeaponAssembleSpeedUp, iWeaponID.ToString());
		}
	}

	protected void LoadPlayerInfo(SaveFile iSaveFile)
	{
		playerInfo = new PlayerInfo(iSaveFile);
	}

	public bool HasEnoughCoins(float iCoins)
	{
		return playerInfo.coins > iCoins;
	}

	public void AddCoins(float iTotalCoins, IncomeType iIncomeType)
	{
		AddCoins(iTotalCoins, 0f, iIncomeType);
	}

	public void SpendCoins(float iTotalCoins)
	{
		playerInfo.AddCoins(-1f * iTotalCoins);
		if (updateCoinsDelegate != null)
		{
			updateCoinsDelegate(-1f * iTotalCoins);
		}
	}

	public void AddCoins(float iTotalCoins, float iCoinsOnGround, IncomeType iIncomeType)
	{
		if (iTotalCoins <= 0f)
		{
			Debug.LogError("Use SpendCoins() instead");
		}
		instance.statsHandler.IncrementCoinsEarnt(iIncomeType, iTotalCoins);
		float num = iTotalCoins;
		if (iTotalCoins > 0f && iCoinsOnGround > 0f)
		{
			float num2 = iCoinsOnGround;
			if (iTotalCoins < 0f)
			{
				num = iTotalCoins;
			}
			else if (iTotalCoins < iCoinsOnGround)
			{
				num2 = iTotalCoins;
			}
			else
			{
				num = iTotalCoins - iCoinsOnGround;
			}
			if (num2 >= 1f)
			{
				PlayScene.instance.DropCoinsOnGround(num2);
			}
		}
		playerInfo.AddCoins(num);
		if (updateCoinsDelegate != null)
		{
			updateCoinsDelegate(num);
		}
	}

	public void AddCoinsViaWeapon(float iTotalCoins)
	{
		AddCoins(iTotalCoins * coinEarnRate * (float)playerInfo.multiplier, IncomeType.Weapon);
	}

	public void SpendDiamonds(float iTotalDiamonds)
	{
		playerInfo.AddDiamonds(-1f * iTotalDiamonds, iIsSpending: true);
		if (updateDiamondsDelegate != null)
		{
			updateDiamondsDelegate(playerInfo.diamonds);
		}
	}

	public void AddDiamonds(float iTotalDiamonds, IncomeType iIncomeType)
	{
		AddDiamonds(iTotalDiamonds, 0f, iIncomeType);
	}

	public void AddDiamonds(float iTotalDiamonds, float iDiamondsOnGround, IncomeType iIncomeType)
	{
		if (iTotalDiamonds <= 0f)
		{
			Debug.LogError("Use SpendDiamonds() instead:" + iIncomeType);
		}
		else
		{
			instance.statsHandler.IncrementDiamondsEarnt(iIncomeType, iTotalDiamonds);
		}
		float iDiamonds = iTotalDiamonds;
		if (iDiamondsOnGround > 0f && iTotalDiamonds > 0f)
		{
			float num = iDiamondsOnGround;
			if (iTotalDiamonds < iDiamondsOnGround)
			{
				num = iTotalDiamonds;
				iDiamonds = 0f;
			}
			else
			{
				iDiamonds = iTotalDiamonds - iDiamondsOnGround;
			}
			if (num >= 1f)
			{
				PlayScene.instance.DropDiamondsOnGround(num);
			}
		}
		playerInfo.AddDiamonds(iDiamonds, iIsSpending: false);
		if (updateDiamondsDelegate != null)
		{
			updateDiamondsDelegate(playerInfo.diamonds);
		}
	}

	public void AddXP(float iAmount)
	{
		playerInfo.AddXP(iAmount);
	}

	public void SpendHearts(int iAmount)
	{
		if (iAmount == 1)
		{
			playerInfo.DecrementRevives();
		}
		if (updateHeartsDelegate != null)
		{
			updateHeartsDelegate(playerInfo.revives);
		}
	}

	public void AddHearts(int iAmount, IncomeType iIncomeType)
	{
		if (iAmount <= 0)
		{
			Debug.LogError("GH: use SpendHearts() instead");
		}
		if (iAmount > 0)
		{
			playerInfo.IncrementRevives(iAmount);
		}
		if (updateHeartsDelegate != null)
		{
			updateHeartsDelegate(playerInfo.revives);
			statsHandler.IncrementHeartsEarnt(iIncomeType, iAmount);
		}
	}

	public void IncrementDieCount(BossID iBossID)
	{
		playerInfo.IncrementBossDieCount(iBossID);
	}

	public int GetBossDieCount(BossID iBossID)
	{
		return playerInfo.GetBossDieCount(iBossID);
	}

	private void LoadAllStageInfo(SaveFile iSaveFile)
	{
		string path = "Documents/StageInfo";
		TextAsset textAsset = (TextAsset)Resources.Load(path, typeof(TextAsset));
		if (textAsset == null)
		{
			Debug.LogError("Can't load StageInfo.txt");
		}
		string text = textAsset.text;
		string[] array = text.Split('\n');
		for (int i = 1; i < array.Length; i++)
		{
			string text2 = array[i];
			if (text2.Trim() == string.Empty)
			{
				continue;
			}
			string[] array2 = GHTool.ParseRow(text2);
			if (array2[0].Trim() == "StageID" || array2[0].Trim() == string.Empty)
			{
				continue;
			}
			string text3 = array2[0].Trim();
			object @enum = GetEnum(typeof(StageID), text3);
			if (@enum == null)
			{
				Debug.LogWarning(text3 + " is not found in GHConst.StageID");
				continue;
			}
			StageID stageID = (StageID)(int)@enum;
			string text4 = array2[3].Trim();
			@enum = GetEnum(typeof(StageState), text4);
			if (@enum == null)
			{
				Debug.LogWarning(text4 + " is not found in GHConst.StageState");
			}
			StageState stageState = ((@enum != null) ? ((StageState)(int)@enum) : StageState.Locked);
			float iCostCoins = (float)Convert.ToDouble(array2[5]);
			float iCostDiamonds = (float)Convert.ToDouble(array2[6]);
			float iCostSpeedUp = (float)Convert.ToDouble(array2[7]);
			double value = Convert.ToDouble(array2[11]);
			TimeSpan iConstructionDuration = TimeSpan.FromMinutes(value);
			int iReqLevel = Convert.ToInt32(array2[4]);
			@enum = GetEnum(typeof(StageID), array2[8]);
			if (@enum == null)
			{
				Debug.LogWarning(array2[8] + " is not found in GHConst.StageID");
			}
			StageID iReqStage = ((@enum != null) ? ((StageID)(int)@enum) : StageID.None);
			List<WeaponID> list = new List<WeaponID>();
			string text5 = array2[9];
			string[] array3 = text5.Split(';');
			for (int j = 0; j < array3.Length; j++)
			{
				array3[j] = array3[j].Replace(";", string.Empty);
				@enum = GetEnum(typeof(WeaponID), array3[j]);
				if (@enum == null)
				{
					Debug.LogWarning(array3[j] + " is not found in GHConst.WeaponID");
				}
				WeaponID item = ((@enum != null) ? ((WeaponID)(int)@enum) : WeaponID.None);
				list.Add(item);
			}
			List<WeaponPartID> list2 = new List<WeaponPartID>();
			string text6 = array2[10];
			string[] array4 = text6.Split(';');
			for (int k = 0; k < array4.Length; k++)
			{
				array4[k] = array4[k].Trim().Replace(";", string.Empty);
				object enum2 = GHTool.GetEnum(typeof(WeaponPartID), array4[k]);
				if (enum2 != null)
				{
					list2.Add((WeaponPartID)(int)enum2);
				}
			}
			string[] array5 = new string[GHConst.LANGUAGE_COUNT];
			int num = 12;
			array5[0] = array2[1].Trim();
			for (int l = 1; l < GHConst.LANGUAGE_COUNT; l++)
			{
				array5[l] = array2[l + num - 1].Trim();
			}
			int[] array6 = new int[30];
			int[] stageSavedVarArray = GetStageSavedVarArray(iSaveFile, stageID);
			array6 = stageSavedVarArray;
			stageState = StageState.Unavailable;
			DateTime iConstructionStartTime = new DateTime(0L);
			int num2 = (int)stageID;
			if (num2 < iSaveFile.stageStates.Length)
			{
				stageState = iSaveFile.stageStates[num2];
			}
			if (num2 < iSaveFile.stageConstructionStartTimes.Length)
			{
				iConstructionStartTime = iSaveFile.stageConstructionStartTimes[num2];
			}
			StageInfo stageInfo = new StageInfo(stageID, stageState, iCostCoins, iCostDiamonds, iCostSpeedUp, list, iReqLevel, iReqStage, list2.ToArray(), iConstructionStartTime, iConstructionDuration, array5, array6);
			allStageInfo.Add(stageInfo.stageID, stageInfo);
			if (stageInfo.stageState == StageState.Constructing)
			{
				allConstructingStages.Add(stageInfo);
			}
		}
	}

	public int GetStageSavedVar(StageID iStageID, StageSavedVar iIndex)
	{
		return GetStageInfo(iStageID).stageSavedVars[(int)iIndex];
	}

	public void SetStageSavedVar(StageID iStageID, StageSavedVar iIndex, int iValue)
	{
		GetStageInfo(iStageID).stageSavedVars[(int)iIndex] = iValue;
	}

	private int[] GetStageSavedVarArray(SaveFile iSaveFile, StageID iStageID)
	{
		int[] result = null;
		switch (iStageID)
		{
		case StageID.Playground:
			result = iSaveFile.stage0SavedVars;
			break;
		case StageID.HighSchool:
			result = iSaveFile.stage1SavedVars;
			break;
		case StageID.Hallway:
			result = iSaveFile.stage2SavedVars;
			break;
		case StageID.Garage:
			result = iSaveFile.stage3SavedVars;
			break;
		case StageID.Arcade:
			result = iSaveFile.stage4SavedVars;
			break;
		case StageID.College:
			result = iSaveFile.stage5SavedVars;
			break;
		case StageID.FishMarket:
			result = iSaveFile.stage6SavedVars;
			break;
		case StageID.FastFood:
			result = iSaveFile.stage7SavedVars;
			break;
		case StageID.Spaceship:
			result = iSaveFile.stage8SavedVars;
			break;
		case StageID.ConcertHall:
			result = iSaveFile.stage9SavedVars;
			break;
		case StageID.HauntedHouse:
			result = iSaveFile.stage10SavedVars;
			break;
		case StageID.CandyShop:
			result = iSaveFile.stage11SavedVars;
			break;
		}
		return result;
	}

	private void SaveStageSavedVarArray(SaveFile iSaveFile, StageID iStageID, int[] iSaveArray)
	{
		switch (iStageID)
		{
		case StageID.Playground:
			iSaveFile.stage0SavedVars = iSaveArray;
			break;
		case StageID.HighSchool:
			iSaveFile.stage1SavedVars = iSaveArray;
			break;
		case StageID.Hallway:
			iSaveFile.stage2SavedVars = iSaveArray;
			break;
		case StageID.Garage:
			iSaveFile.stage3SavedVars = iSaveArray;
			break;
		case StageID.Arcade:
			iSaveFile.stage4SavedVars = iSaveArray;
			break;
		case StageID.College:
			iSaveFile.stage5SavedVars = iSaveArray;
			break;
		case StageID.FishMarket:
			iSaveFile.stage6SavedVars = iSaveArray;
			break;
		case StageID.FastFood:
			iSaveFile.stage7SavedVars = iSaveArray;
			break;
		case StageID.Spaceship:
			iSaveFile.stage8SavedVars = iSaveArray;
			break;
		case StageID.ConcertHall:
			iSaveFile.stage9SavedVars = iSaveArray;
			break;
		case StageID.HauntedHouse:
			iSaveFile.stage10SavedVars = iSaveArray;
			break;
		case StageID.CandyShop:
			iSaveFile.stage11SavedVars = iSaveArray;
			break;
		}
	}

	public StageInfo GetStageInfo(StageID iStageID)
	{
		if (allStageInfo.ContainsKey(iStageID))
		{
			return allStageInfo[iStageID];
		}
		if (iStageID == StageID.None)
		{
			Debug.LogWarning("GameMode.GetStageInfo: StageID is NONE");
			return null;
		}
		Debug.LogError(string.Concat("Cannot find stage:", iStageID, " in allStageInfo."));
		return null;
	}

	private void LoadAllBossText()
	{
		string path = "Documents/BossText";
		TextAsset textAsset = (TextAsset)Resources.Load(path, typeof(TextAsset));
		if (textAsset == null)
		{
			Debug.LogError("Can't load BossInfo.txt");
		}
		string text = textAsset.text;
		string[] array = text.Split('\n');
		int num = 3;
		BossTextID iBossText = BossTextID.None;
		int num2 = 0;
		List<string>[] array2 = new List<string>[GHConst.LANGUAGE_COUNT];
		for (int i = 0; i < GHConst.LANGUAGE_COUNT; i++)
		{
			List<string> list = new List<string>();
			array2[i] = list;
		}
		for (int j = 1; j < array.Length; j++)
		{
			string text2 = array[j];
			if (text2.Trim() == string.Empty)
			{
				continue;
			}
			string[] array3 = GHTool.ParseRow(text2);
			if (array3[0].Trim() == "TextKey" || array3[num].Trim() == string.Empty)
			{
				continue;
			}
			string text3 = array3[0];
			if (text3.Equals(string.Empty))
			{
				num2++;
			}
			else
			{
				for (int k = 0; k < GHConst.LANGUAGE_COUNT; k++)
				{
					allBossText.Add(GetBossTextKey(iBossText, (Language)k), array2[k].ToArray());
					array2[k].Clear();
				}
				object @enum = GHTool.GetEnum(typeof(BossTextID), text3);
				if (@enum == null)
				{
					Debug.LogError("can't find " + text3);
				}
				else
				{
					iBossText = (BossTextID)(int)@enum;
				}
				num2 = 0;
			}
			if (!IsRatedR() && array3[2] != string.Empty)
			{
				continue;
			}
			for (int l = 0; l < GHConst.LANGUAGE_COUNT; l++)
			{
				if (array3[l + num] != string.Empty)
				{
					array2[l].Add(array3[l + num]);
				}
			}
		}
		for (int m = 0; m < 9; m++)
		{
			allBossText.Add(GetBossTextKey(iBossText, (Language)m), array2[m].ToArray());
		}
	}

	public string GetBossTextKey(BossTextID iBossText, Language iLanguage)
	{
		return iBossText.ToString() + "_" + iLanguage;
	}

	public string GetRandomBossText(BossTextID iBossText)
	{
		string result = string.Empty;
		string bossTextKey = GetBossTextKey(iBossText, language);
		if (allBossText.ContainsKey(bossTextKey))
		{
			string[] array = allBossText[bossTextKey];
			int num = array.Length;
			if (num > 0)
			{
				result = array[UnityEngine.Random.Range(0, num)];
			}
		}
		return result;
	}

	public string GetBossText(BossTextID iBossText, int iQuoteID)
	{
		return allBossText[GetBossTextKey(iBossText, language)][iQuoteID];
	}

	private void LoadAllBossInfo(SaveFile iSaveFile)
	{
		string path = "Documents/BossInfo";
		TextAsset textAsset = (TextAsset)Resources.Load(path, typeof(TextAsset));
		if (textAsset == null)
		{
			Debug.LogError("Can't load BossInfo.txt");
		}
		string text = textAsset.text;
		string[] array = text.Split('\n');
		List<BossInfo> list = new List<BossInfo>();
		for (int i = 1; i < array.Length; i++)
		{
			string text2 = array[i];
			if (text2.Trim() == string.Empty)
			{
				continue;
			}
			string[] array2 = GHTool.ParseRow(text2);
			if (array2[0].Trim() == "BossID" || array2[0].Trim() == string.Empty)
			{
				continue;
			}
			string text3 = array2[0].Trim();
			object @enum = GetEnum(typeof(BossID), text3);
			if (@enum == null)
			{
				Debug.LogWarning(text3 + " is not found in GHConst.BossID");
				continue;
			}
			BossID bossID = (BossID)(int)@enum;
			float iCostCoin = (float)Convert.ToDouble(array2[3]);
			float iCostDiamond = (float)Convert.ToDouble(array2[4]);
			int iRequiredLevel = Convert.ToInt32(array2[5]);
			@enum = GetEnum(typeof(StageID), array2[6]);
			if (@enum == null)
			{
				Debug.LogWarning(array2[6] + " is not found in GHConst.StageID");
			}
			StageID iRequiredStage = ((@enum != null) ? ((StageID)(int)@enum) : StageID.None);
			string[] array3 = new string[GHConst.LANGUAGE_COUNT];
			int num = 7;
			array3[0] = array2[1].Trim();
			for (int j = 1; j < GHConst.LANGUAGE_COUNT; j++)
			{
				array3[j] = array2[j + num - 1].Trim();
			}
			BossPurchaseState iBossPurchaseState = BossPurchaseState.Locked;
			int num2 = (int)bossID;
			if (num2 < iSaveFile.bossPurchaseStates.Length)
			{
				iBossPurchaseState = iSaveFile.bossPurchaseStates[num2];
			}
			if (bossID == BossID.BossCustom)
			{
				iBossPurchaseState = BossPurchaseState.Unlocked;
			}
			BossInfo bossInfo = new BossInfo(bossID, iCostCoin, iCostDiamond, iRequiredLevel, iRequiredStage, iBossPurchaseState, array3);
			allBossInfo.Add(bossInfo.bossID, bossInfo);
			list.Add(bossInfo);
		}
		bossInfoOrder = list.ToArray();
	}

	public BossInfo[] GetBossInfoSorted()
	{
		return bossInfoOrder;
	}

	public BossInfo GetBossInfo(BossID iBossID)
	{
		if (allBossInfo.ContainsKey(iBossID))
		{
			return allBossInfo[iBossID];
		}
		if (iBossID == BossID.None)
		{
			Debug.LogWarning(string.Concat("Cannot find boss:", iBossID, " in allBossInfo."));
			return null;
		}
		Debug.LogWarning(string.Concat("Cannot find boss:", iBossID, " in allBossInfo."));
		return null;
	}

	public bool BuyBoss(BossID iBossID)
	{
		bool result = false;
		BossInfo bossInfo = allBossInfo[iBossID];
		MonoBehaviour.print("bossInfo in gm:" + bossInfo.bossID);
		MonoBehaviour.print("bossInfo.costDiamond:" + bossInfo.costDiamond);
		MonoBehaviour.print("bossInfo.costCoin:" + bossInfo.costCoin);
		if (bossInfo.costDiamond >= 5f)
		{
			if (playerInfo.diamonds >= bossInfo.costDiamond)
			{
				SpendDiamonds(bossInfo.costDiamond);
				result = true;
				bossInfo.UnlockBoss();
				instance.statsHandler.IncrementDiamondSpentBossBuy(bossInfo.costDiamond);
			}
		}
		else if (bossInfo.costCoin >= 5f && playerInfo.coins >= bossInfo.costCoin)
		{
			SpendCoins(bossInfo.costCoin);
			result = true;
			bossInfo.UnlockBoss();
		}
		return result;
	}

	private void LoadAllPowerUpInfo()
	{
		string path = "Documents/PowerUpInfo";
		TextAsset textAsset = (TextAsset)Resources.Load(path, typeof(TextAsset));
		if (textAsset == null)
		{
			Debug.LogError("Can't load PowerUpInfo.txt");
		}
		string text = textAsset.text;
		string[] array = text.Split('\n');
		for (int i = 1; i < array.Length; i++)
		{
			string text2 = array[i];
			if (text2.Trim() == string.Empty)
			{
				continue;
			}
			string[] array2 = GHTool.ParseRow(text2);
			if (!(array2[0].Trim() == "PowerUpID") && !(array2[0].Trim() == string.Empty))
			{
				string text3 = array2[0].Trim();
				object @enum = GetEnum(typeof(PowerUpID), text3);
				if (@enum == null)
				{
					Debug.LogWarning(text3 + " is not found in GHConst.ObjectiveID");
					continue;
				}
				PowerUpID iPowerUpID = (PowerUpID)(int)@enum;
				float iCost = (float)Convert.ToDouble(array2[3]);
				double value = Convert.ToDouble(array2[4]);
				TimeSpan iDuration = TimeSpan.FromMinutes(value);
				string[] array3 = new string[GHConst.LANGUAGE_COUNT];
				array3[0] = array2[1].Trim();
				array3[1] = array2[5].Trim();
				array3[2] = array2[7].Trim();
				array3[3] = array2[9].Trim();
				array3[8] = array2[11].Trim();
				array3[6] = array2[13].Trim();
				array3[5] = array2[15].Trim();
				array3[7] = array2[17].Trim();
				array3[4] = array2[19].Trim();
				string[] array4 = new string[GHConst.LANGUAGE_COUNT];
				array4[0] = array2[2].Trim();
				array4[1] = array2[6].Trim();
				array4[2] = array2[8].Trim();
				array4[3] = array2[10].Trim();
				array4[8] = array2[12].Trim();
				array4[6] = array2[14].Trim();
				array4[5] = array2[16].Trim();
				array4[7] = array2[18].Trim();
				array4[4] = array2[20].Trim();
				PowerUpInfo powerUpInfo = new PowerUpInfo(iPowerUpID, iCost, iIsOn: false, array3, array4, iDuration);
				allPowerUpInfo.Add(powerUpInfo.powerUpID, powerUpInfo);
			}
		}
	}

	public PowerUpInfo GetPowerUpInfo(PowerUpID iPowerUpID)
	{
		if (allPowerUpInfo.ContainsKey(iPowerUpID))
		{
			return allPowerUpInfo[iPowerUpID];
		}
		Debug.LogError(string.Concat("Cannot find power up info:", iPowerUpID, " in allPowerUpInfo."));
		return null;
	}

	public PowerUpID[] GetPowerUpActiveList()
	{
		List<PowerUpID> list = new List<PowerUpID>();
		for (int i = 0; i < allPowerUpIDs.Length; i++)
		{
			PowerUpID powerUpID = allPowerUpIDs[i];
			if (powerUpID != 0 && allPowerUpInfo.ContainsKey(powerUpID) && allPowerUpInfo[powerUpID].isOn)
			{
				list.Add(powerUpID);
			}
		}
		return list.ToArray();
	}

	public void UpdateCoinsRate()
	{
		float num = 1f;
		if (playerInfo.totalWeaponsBought < serverVars.initialBoostWeaponsUnlocked)
		{
			num *= 1.5f;
		}
		coinEarnRate = num;
	}

	private void LoadAllObjectiveInfo(SaveFile iSaveFile)
	{
		int num = 0;
		string path = "Documents/ObjectiveInfo";
		TextAsset textAsset = (TextAsset)Resources.Load(path, typeof(TextAsset));
		if (textAsset == null)
		{
			Debug.LogError("Can't load ObjectiveInfo.txt");
		}
		string text = textAsset.text;
		string[] array = text.Split('\n');
		for (int i = 1; i < array.Length; i++)
		{
			string text2 = array[i];
			if (text2.Trim() == string.Empty)
			{
				continue;
			}
			string[] array2 = GHTool.ParseRow(text2);
			if (array2[0].Trim() == "ObjectiveID" || array2[0].Trim() == string.Empty)
			{
				continue;
			}
			if (array2[0].Trim() == "Weapon Specific")
			{
				weaponSpecStartIndex = num;
				continue;
			}
			string text3 = array2[0].Trim();
			object @enum = GetEnum(typeof(ObjectiveID), text3);
			if (@enum == null)
			{
				Debug.LogWarning(text3 + " is not found in GHConst.ObjectiveID");
				continue;
			}
			ObjectiveID objectiveID = (ObjectiveID)(int)@enum;
			allObjectiveIDs[num] = objectiveID;
			string[] array3 = new string[GHConst.LANGUAGE_COUNT];
			string[] array4 = new string[GHConst.LANGUAGE_COUNT];
			int num2 = 8;
			array3[0] = array2[1];
			array4[0] = array2[2];
			for (int j = 1; j < GHConst.LANGUAGE_COUNT; j++)
			{
				array3[j] = array2[num2 + j * 2 - 2].Trim();
				array4[j] = array2[num2 + j * 2 - 1].Trim();
			}
			int iRewardCoin = Convert.ToInt32(array2[3]);
			int iRewardDiamond = Convert.ToInt32(array2[4]);
			int iRewardHeart = Convert.ToInt32(array2[5]);
			int iRewardXP = Convert.ToInt32(array2[6]);
			string value = array2[7].Trim();
			object enum2 = GetEnum(typeof(BossID), value);
			BossID iBossFace = BossID.None;
			if (enum2 != null)
			{
				iBossFace = (BossID)(int)enum2;
			}
			ObjectiveState iObjectiveState = ObjectiveState.Locked;
			int iObjectiveCompleteCount = 0;
			bool flag = false;
			int num3 = 0;
			while (!flag && num3 < iSaveFile.objectiveID.Length)
			{
				if (iSaveFile.objectiveID[num3] == objectiveID)
				{
					iObjectiveState = iSaveFile.objectiveState[num3];
					iObjectiveCompleteCount = iSaveFile.objectiveCompleteCount[num3];
					flag = true;
				}
				num3++;
			}
			if (objectiveID == ObjectiveID.Objective0)
			{
				iObjectiveState = ObjectiveState.Collected;
			}
			ObjectiveInfo objectiveInfo = new ObjectiveInfo(objectiveID, iObjectiveState, array3, array4, iRewardCoin, iRewardDiamond, iRewardHeart, iRewardXP, iBossFace, iObjectiveCompleteCount);
			allObjectiveInfo.Add(objectiveInfo.objectiveID, objectiveInfo);
			num++;
		}
		UnlockObjectives(objectiveReqNone);
	}

	public ObjectiveInfo GetObjectiveInfo(ObjectiveID iObjectiveID)
	{
		if (allObjectiveInfo.ContainsKey(iObjectiveID))
		{
			return allObjectiveInfo[iObjectiveID];
		}
		if (iObjectiveID == ObjectiveID.None)
		{
			Debug.LogWarning("Trying to get ObjectiveID.None! BAD!");
			return null;
		}
		Debug.LogError(string.Concat("Cannot find objective info:", iObjectiveID, " in allObjectiveInfo."));
		return null;
	}

	public void UnlockObjective(ObjectiveID iObjectiveID)
	{
		ObjectiveInfo objectiveInfo = GetObjectiveInfo(iObjectiveID);
		objectiveInfo.UnlockObjective();
	}

	public void ShowObjective(ObjectiveID iObjectiveID)
	{
		ObjectiveInfo objectiveInfo = GetObjectiveInfo(iObjectiveID);
		objectiveInfo.ShowObjective();
		if (iObjectiveID == ObjectiveID.Objective77 && playerInfo.level >= 8)
		{
			CompleteObjective(ObjectiveID.Objective77);
			if (instance.GetObjectiveInfo(ObjectiveID.Objective78).objectiveState == ObjectiveState.Locked)
			{
				instance.UnlockObjective(ObjectiveID.Objective78);
				if (autoShowObjectiveDelegate != null)
				{
					autoShowObjectiveDelegate(ObjectiveID.Objective78);
				}
			}
		}
		if (iObjectiveID == ObjectiveID.Objective76 && playerInfo.level >= 15)
		{
			CompleteObjective(ObjectiveID.Objective76);
		}
		if (iObjectiveID == ObjectiveID.Objective32 && playerInfo.level >= 15)
		{
			CompleteObjective(ObjectiveID.Objective32);
		}
		else if (iObjectiveID == ObjectiveID.Objective73 && playerInfo.level >= 25)
		{
			CompleteObjective(ObjectiveID.Objective73);
		}
		else if (iObjectiveID == ObjectiveID.Objective74 && playerInfo.level >= 35)
		{
			CompleteObjective(ObjectiveID.Objective74);
		}
		else if (iObjectiveID == ObjectiveID.Objective42 && playerInfo.level >= 50)
		{
			CompleteObjective(ObjectiveID.Objective42);
		}
		else if (iObjectiveID == ObjectiveID.Objective75 && playerInfo.level == 60)
		{
			CompleteObjective(ObjectiveID.Objective75);
		}
	}

	public void CompleteObjective(ObjectiveID iObjectiveID)
	{
		if (instance.playerInfo.level < GHConst.LEVEL_TO_UNLOCK_OBJECTIVES)
		{
			Debug.LogWarning(" Can't unlock objectives until level " + GHConst.LEVEL_TO_UNLOCK_OBJECTIVES + ".");
			return;
		}
		ObjectiveInfo objectiveInfo = GetObjectiveInfo(iObjectiveID);
		objectiveInfo.CompleteObjective();
	}

	public void CollectObjectiveReward(ObjectiveID iObjectiveID)
	{
		ObjectiveInfo objectiveInfo = GetObjectiveInfo(iObjectiveID);
		objectiveInfo.CollectObjectiveReward();
		if (objectiveInfo.rewardCoin > 0)
		{
			AddCoins(objectiveInfo.rewardCoin, IncomeType.Objective);
		}
		if (objectiveInfo.rewardDiamond > 0)
		{
			AddDiamonds(objectiveInfo.rewardDiamond, IncomeType.Objective);
		}
		if (objectiveInfo.rewardHeart > 0)
		{
			AddHearts(objectiveInfo.rewardHeart, IncomeType.Objective);
		}
		if (objectiveInfo.rewardXP > 0)
		{
			AddXP(objectiveInfo.rewardXP);
		}
	}

	public int GetObjectiveCompletedCount()
	{
		int num = 0;
		for (int i = 0; i < allObjectiveIDs.Length; i++)
		{
			if (allObjectiveIDs[i] != ObjectiveID.None)
			{
				ObjectiveInfo objectiveInfo = GetObjectiveInfo(allObjectiveIDs[i]);
				if (objectiveInfo != null && objectiveInfo.objectiveState == ObjectiveState.Completed)
				{
					num++;
				}
			}
		}
		return num;
	}

	public int GetObjectiveCollectedCount()
	{
		int num = 0;
		for (int i = 0; i < allObjectiveIDs.Length; i++)
		{
			if (allObjectiveIDs[i] != ObjectiveID.None)
			{
				ObjectiveInfo objectiveInfo = GetObjectiveInfo(allObjectiveIDs[i]);
				if (objectiveInfo != null && objectiveInfo.objectiveState == ObjectiveState.Collected)
				{
					num++;
				}
			}
		}
		return num;
	}

	public void UnlockObjectives(ObjectiveID[] objectiveArray)
	{
		for (int i = 0; i < objectiveArray.Length; i++)
		{
			ObjectiveInfo objectiveInfo = GetObjectiveInfo(objectiveArray[i]);
			if (objectiveInfo.objectiveState == ObjectiveState.Locked)
			{
				objectiveInfo.UnlockObjective();
			}
		}
	}

	public ObjectiveID GetNextUnlockedObjective()
	{
		ObjectiveID objectiveID = ObjectiveID.None;
		pickStageObjective = true;
		if ((double)UnityEngine.Random.value > 0.7)
		{
			pickStageObjective = false;
		}
		if (pickStageObjective)
		{
			objectiveID = UnlockedStageObjective();
			if (objectiveID != ObjectiveID.None)
			{
				return objectiveID;
			}
			objectiveID = UnlockedWeaponObjective();
		}
		else
		{
			objectiveID = UnlockedWeaponObjective();
			if (objectiveID != ObjectiveID.None)
			{
				return objectiveID;
			}
			objectiveID = UnlockedStageObjective();
		}
		if (objectiveID != ObjectiveID.None)
		{
			return objectiveID;
		}
		if (pickStageObjective)
		{
			objectiveID = UnlockNextStageObjective();
			if (objectiveID != ObjectiveID.None)
			{
				return objectiveID;
			}
			objectiveID = UnlockNextWeaponObjective();
		}
		else
		{
			objectiveID = UnlockNextWeaponObjective();
			if (objectiveID != ObjectiveID.None)
			{
				return objectiveID;
			}
			objectiveID = UnlockNextStageObjective();
		}
		if (objectiveID == ObjectiveID.None)
		{
			objectiveID = ObjectiveID.Objective0;
		}
		return objectiveID;
	}

	private ObjectiveID UnlockedStageObjective()
	{
		for (int i = 0; i < weaponSpecStartIndex; i++)
		{
			ObjectiveInfo objectiveInfo = GetObjectiveInfo(allObjectiveIDs[i]);
			if (objectiveInfo != null && objectiveInfo.objectiveState == ObjectiveState.Unlocked)
			{
				return allObjectiveIDs[i];
			}
		}
		return ObjectiveID.None;
	}

	private ObjectiveID UnlockedWeaponObjective()
	{
		for (int i = weaponSpecStartIndex; i < GHConst.OBJECTIVE_ID_COUNT - 2; i++)
		{
			ObjectiveInfo objectiveInfo = GetObjectiveInfo(allObjectiveIDs[i]);
			if (objectiveInfo != null && objectiveInfo.objectiveState == ObjectiveState.Unlocked)
			{
				return allObjectiveIDs[i];
			}
		}
		return ObjectiveID.None;
	}

	private ObjectiveID UnlockNextStageObjective()
	{
		for (int i = 0; i < weaponSpecStartIndex; i++)
		{
			ObjectiveInfo objectiveInfo = GetObjectiveInfo(allObjectiveIDs[i]);
			if (objectiveInfo != null && objectiveInfo.objectiveState == ObjectiveState.Locked)
			{
				objectiveInfo.UnlockObjective();
				return allObjectiveIDs[i];
			}
		}
		return ObjectiveID.None;
	}

	private ObjectiveID UnlockNextWeaponObjective()
	{
		for (int i = weaponSpecStartIndex; i < GHConst.OBJECTIVE_ID_COUNT - 1; i++)
		{
			ObjectiveInfo objectiveInfo = GetObjectiveInfo(allObjectiveIDs[i]);
			if (objectiveInfo != null && objectiveInfo.objectiveState == ObjectiveState.Locked)
			{
				objectiveInfo.UnlockObjective();
				return allObjectiveIDs[i];
			}
		}
		return ObjectiveID.None;
	}

	private ObjectiveID[] getObjectivesFromFile()
	{
		int num = 0;
		ObjectiveID[] array = new ObjectiveID[GHConst.OBJECTIVE_ID_COUNT];
		string path = "Documents/ObjectiveInfo";
		TextAsset textAsset = (TextAsset)Resources.Load(path, typeof(TextAsset));
		if (textAsset == null)
		{
			Debug.LogError("Can't load ObjectiveInfo.txt");
		}
		string text = textAsset.text;
		string[] array2 = text.Split('\n');
		for (int i = 1; i < array2.Length; i++)
		{
			string text2 = array2[i];
			if (text2.Trim() == string.Empty)
			{
				continue;
			}
			string[] array3 = GHTool.ParseRow(text2);
			if (array3[0].Trim() == "ObjectiveID" || array3[0].Trim() == string.Empty || array3[0].Trim() == "Weapon Specific")
			{
				continue;
			}
			string text3 = array3[0].Trim();
			object @enum = GetEnum(typeof(ObjectiveID), text3);
			if (@enum == null)
			{
				Debug.LogWarning(text3 + " is not found in GHConst.ObjectiveID");
				continue;
			}
			ObjectiveID objectiveID = (ObjectiveID)(int)@enum;
			if (num < GHConst.OBJECTIVE_ID_COUNT)
			{
				array[num] = objectiveID;
			}
			num++;
		}
		return array;
	}

	public void UnlockLvlObjective()
	{
		MonoBehaviour.print("UnlockLvlObjective()");
		if (playerInfo.level >= 5)
		{
			MonoBehaviour.print("Level is over 5");
			if ((GetObjectiveInfo(ObjectiveID.Objective77).objectiveState == ObjectiveState.Locked || GetObjectiveInfo(ObjectiveID.Objective77).objectiveState == ObjectiveState.Unlocked) && instance.serverVars.canDoPhoto)
			{
				UnlockObjective(ObjectiveID.Objective77);
				if (autoShowObjectiveDelegate != null)
				{
					autoShowObjectiveDelegate(ObjectiveID.Objective77);
				}
				else
				{
					MonoBehaviour.print("Auto NO Work");
				}
			}
		}
		if (playerInfo.level >= 8)
		{
			if (GetObjectiveInfo(ObjectiveID.Objective49).objectiveState == ObjectiveState.Locked)
			{
				UnlockObjective(ObjectiveID.Objective49);
				if (autoShowObjectiveDelegate != null)
				{
					autoShowObjectiveDelegate(ObjectiveID.Objective49);
				}
			}
			if (GetObjectiveInfo(ObjectiveID.Objective78).objectiveState == ObjectiveState.Locked && GetObjectiveInfo(ObjectiveID.Objective77).objectiveState == ObjectiveState.Collected && instance.serverVars.canDoPhoto)
			{
				UnlockObjective(ObjectiveID.Objective78);
				if (autoShowObjectiveDelegate != null)
				{
					autoShowObjectiveDelegate(ObjectiveID.Objective78);
				}
			}
		}
		if (playerInfo.level >= 10 && GetObjectiveInfo(ObjectiveID.Objective32).objectiveState == ObjectiveState.Locked)
		{
			UnlockObjective(ObjectiveID.Objective32);
		}
		if (playerInfo.level >= 12 && GetObjectiveInfo(ObjectiveID.Objective71).objectiveState == ObjectiveState.Locked)
		{
			UnlockObjective(ObjectiveID.Objective71);
			if (autoShowObjectiveDelegate != null)
			{
				autoShowObjectiveDelegate(ObjectiveID.Objective71);
			}
		}
		if (playerInfo.level >= 13 && GetObjectiveInfo(ObjectiveID.Objective76).objectiveState == ObjectiveState.Locked)
		{
			UnlockObjective(ObjectiveID.Objective76);
			if (autoShowObjectiveDelegate != null)
			{
				autoShowObjectiveDelegate(ObjectiveID.Objective76);
			}
		}
		if (playerInfo.level >= 20 && GetObjectiveInfo(ObjectiveID.Objective73).objectiveState == ObjectiveState.Locked)
		{
			UnlockObjective(ObjectiveID.Objective73);
		}
		if (playerInfo.level >= 30 && GetObjectiveInfo(ObjectiveID.Objective74).objectiveState == ObjectiveState.Locked)
		{
			UnlockObjective(ObjectiveID.Objective74);
		}
		if (playerInfo.level >= 40 && GetObjectiveInfo(ObjectiveID.Objective42).objectiveState == ObjectiveState.Locked)
		{
			UnlockObjective(ObjectiveID.Objective42);
		}
		if (playerInfo.level >= 50 && GetObjectiveInfo(ObjectiveID.Objective75).objectiveState == ObjectiveState.Locked)
		{
			UnlockObjective(ObjectiveID.Objective75);
		}
	}

	public void CompleteLvlObjective()
	{
		MonoBehaviour.print("CompleteLvlObjective()");
		if (playerInfo.level >= 8 && GetObjectiveInfo(ObjectiveID.Objective77).objectiveState == ObjectiveState.Showing)
		{
			CompleteObjective(ObjectiveID.Objective77);
			if (GetObjectiveInfo(ObjectiveID.Objective78).objectiveState == ObjectiveState.Locked)
			{
				UnlockObjective(ObjectiveID.Objective78);
				if (autoShowObjectiveDelegate != null)
				{
					autoShowObjectiveDelegate(ObjectiveID.Objective78);
				}
			}
		}
		if (playerInfo.level >= 15)
		{
			if (GetObjectiveInfo(ObjectiveID.Objective76).objectiveState == ObjectiveState.Showing)
			{
				CompleteObjective(ObjectiveID.Objective76);
				PlayScene.instance.GetCurrentBoss().fruitNinjaKillCount = 8;
				PlayScene.instance.GetCurrentBoss().CallFNDelegate(8);
				PlayScene.instance.GetCurrentBoss().canFruitNinjaKill = true;
			}
			if (GetObjectiveInfo(ObjectiveID.Objective32).objectiveState == ObjectiveState.Showing)
			{
				CompleteObjective(ObjectiveID.Objective32);
			}
		}
		if (playerInfo.level >= 25 && GetObjectiveInfo(ObjectiveID.Objective73).objectiveState == ObjectiveState.Showing)
		{
			CompleteObjective(ObjectiveID.Objective73);
		}
		if (playerInfo.level >= 35 && GetObjectiveInfo(ObjectiveID.Objective74).objectiveState == ObjectiveState.Showing)
		{
			CompleteObjective(ObjectiveID.Objective74);
		}
		if (playerInfo.level >= 50 && GetObjectiveInfo(ObjectiveID.Objective42).objectiveState == ObjectiveState.Showing)
		{
			CompleteObjective(ObjectiveID.Objective42);
		}
		if (playerInfo.level >= 60 && GetObjectiveInfo(ObjectiveID.Objective75).objectiveState == ObjectiveState.Showing)
		{
			CompleteObjective(ObjectiveID.Objective75);
		}
	}

	private void LoadAllRankInfo()
	{
		string path = "Documents/RankInfo";
		TextAsset textAsset = (TextAsset)Resources.Load(path, typeof(TextAsset));
		if (textAsset == null)
		{
			Debug.LogError("Can't load RankInfo.txt");
		}
		string text = textAsset.text;
		string[] array = text.Split('\n');
		Dictionary<int, RankInfo> dictionary = new Dictionary<int, RankInfo>();
		string[] array2 = new string[GHConst.LANGUAGE_COUNT];
		for (int i = 1; i < array.Length; i++)
		{
			string text2 = array[i];
			if (text2.Trim() == string.Empty)
			{
				continue;
			}
			string[] array3 = GHTool.ParseRow(text2);
			if (array3[0].Trim() == "Level" || array3[0].Trim() == string.Empty)
			{
				continue;
			}
			int result = 0;
			int.TryParse(array3[0].Trim(), out result);
			string[] array4 = new string[GHConst.LANGUAGE_COUNT];
			int num = 12;
			array4[0] = array3[2].Trim();
			for (int j = 1; j < GHConst.LANGUAGE_COUNT; j++)
			{
				array4[j] = array3[j * 2 + num - 1].Trim();
			}
			if (array3[1].Trim() != string.Empty)
			{
				array2[0] = array3[1].Trim();
				for (int k = 1; k < GHConst.LANGUAGE_COUNT; k++)
				{
					array2[k] = array3[k * 2 + num - 2].Trim();
				}
			}
			int iRewardDiamonds = int.Parse(array3[3].Trim());
			float iXpToLevelUp = float.Parse(array3[6].Trim());
			string[] array5 = new string[GHConst.LANGUAGE_COUNT];
			for (int l = 0; l < GHConst.LANGUAGE_COUNT; l++)
			{
				array5[l] = array2[l];
			}
			RankInfo value = new RankInfo(result, array4, array5, iRewardDiamonds, iXpToLevelUp);
			dictionary[result] = value;
		}
		playerInfo.SetAllRankInfoByGameModel(dictionary);
	}

	private void LoadAllNarratorMessageInfo(SaveFile iSaveFile)
	{
		string path = "Documents/NarratorMessagesInfo";
		TextAsset textAsset = (TextAsset)Resources.Load(path, typeof(TextAsset));
		if (textAsset == null)
		{
			Debug.LogError("Can't load NarratorMessageInfo.txt");
		}
		string text = textAsset.text;
		string[] array = text.Split('\n');
		for (int i = 1; i < array.Length; i++)
		{
			string text2 = array[i];
			if (text2.Trim() == string.Empty)
			{
				continue;
			}
			string[] array2 = GHTool.ParseRow(text2);
			if (array2[0].Trim() == "NarratorMessageID" || array2[0].Trim() == string.Empty)
			{
				continue;
			}
			string text3 = array2[0].Trim();
			object @enum = GetEnum(typeof(NarratorMessageID), text3);
			if (@enum == null)
			{
				Debug.LogWarning(text3 + " is not found in GHConst.NarratorMessageID");
				continue;
			}
			NarratorMessageID iNarratorMessageID = (NarratorMessageID)(int)@enum;
			string text4 = array2[3].Trim();
			@enum = GetEnum(typeof(NarratorMessageType), text4);
			if (@enum == null)
			{
				Debug.LogWarning(text4 + " is not found in GHConst.NarratorMessageType");
				continue;
			}
			NarratorMessageType iNarratorMessageType = (NarratorMessageType)(int)@enum;
			int iMaxTimesCanShow = (int)Convert.ToDouble(array2[2]);
			string[] array3 = new string[GHConst.LANGUAGE_COUNT];
			int num = 5;
			array3[0] = array2[1].Trim();
			for (int j = 1; j < GHConst.LANGUAGE_COUNT; j++)
			{
				array3[j] = array2[j + num - 1].Trim();
			}
			int iTimesHasShown = 0;
			NarratorMessageInfo narratorMessageInfo = new NarratorMessageInfo(array3, iNarratorMessageID, iNarratorMessageType, iMaxTimesCanShow, iTimesHasShown);
			if (!allNarratorMessageInfo.ContainsKey(narratorMessageInfo.narratorMessageID))
			{
				allNarratorMessageInfo.Add(narratorMessageInfo.narratorMessageID, narratorMessageInfo);
			}
		}
		for (int k = 0; k < iSaveFile.allNarratorMessageTimesHasShownKey.Length; k++)
		{
			NarratorMessageID key = (NarratorMessageID)iSaveFile.allNarratorMessageTimesHasShownKey[k];
			int timesHasShownBySaveFile = iSaveFile.allNarratorMessageTimesHasShownValue[k];
			allNarratorMessageInfo[key].SetTimesHasShownBySaveFile(timesHasShownBySaveFile);
		}
	}

	public NarratorMessageInfo GetNarratorMessageInfo(NarratorMessageID iNarratorMessageID)
	{
		if (allNarratorMessageInfo.ContainsKey(iNarratorMessageID))
		{
			return allNarratorMessageInfo[iNarratorMessageID];
		}
		if (iNarratorMessageID == NarratorMessageID.None)
		{
			Debug.LogWarning(string.Concat("Cannot find boss:", iNarratorMessageID, " in allNarratorMessageInfo."));
			return null;
		}
		Debug.LogError(string.Concat("Cannot find boss:", iNarratorMessageID, " in allNarratorMessageInfo."));
		return null;
	}

	public IEnumerator ShowAnnouncementsSoon()
	{
		yield return new WaitForSeconds(0.1f);
		if (!playerInfo.isFirstDayPlaying)
		{
			adsHandler.ShowPlayHavenPlacement(PlayHavenPlacement.Announcement);
			adsHandler.ShowChartboostAds(ChartboostPlacement.Announcement);
		}
		if (serverHandler.serverVarsLoaded && !appVersion.Equals(serverVars.latestVersion))
		{
			adsHandler.ShowPlayHavenPlacement(PlayHavenPlacement.UpdateAnnouncement);
			adsHandler.ShowChartboostAds(ChartboostPlacement.UpdateAnnouncement);
		}
		if (playerInfo.IsACheapPlayer() || playerInfo.IsHacker())
		{
			adsHandler.ShowPlayHavenPlacement(PlayHavenPlacement.AnnouncementAds);
			adsHandler.ShowChartboostAds(ChartboostPlacement.AnnouncementAds);
		}
	}

	public void RewardIAP(IAPItem iIAPItem)
	{
		string text = Localization.GetLocalizedString(53);
		if (iAPHandler.NeedToRewardBonusIAP())
		{
			text = text + "\n" + Localization.GetLocalizedString(110);
		}
		GHTool.PlaySound(Sound.soundPurchase);
		string localizedString = Localization.GetLocalizedString(54);
		MonoBehaviour.print("IAP purcahsed completed:" + iIAPItem);
		switch (iIAPItem)
		{
		case IAPItem.Coins1:
			adsHandler.ShowCoinRewardPanel((float)serverVars.coins1Amount * iAPHandler.GetIAPPromotionMultiplier(), text, localizedString, IncomeType.IAP);
			break;
		case IAPItem.Coins2:
			adsHandler.ShowCoinRewardPanel((float)serverVars.coins2Amount * iAPHandler.GetIAPPromotionMultiplier(), text, localizedString, IncomeType.IAP);
			break;
		case IAPItem.Coins3:
			adsHandler.ShowCoinRewardPanel((float)serverVars.coins3Amount * iAPHandler.GetIAPPromotionMultiplier(), text, localizedString, IncomeType.IAP);
			break;
		case IAPItem.Coins4:
			adsHandler.ShowCoinRewardPanel((float)serverVars.coins4Amount * iAPHandler.GetIAPPromotionMultiplier(), text, localizedString, IncomeType.IAP);
			break;
		case IAPItem.Coins5:
			adsHandler.ShowCoinRewardPanel((float)serverVars.coins5Amount * iAPHandler.GetIAPPromotionMultiplier(), text, localizedString, IncomeType.IAP);
			break;
		case IAPItem.Coins6:
			adsHandler.ShowCoinRewardPanel((float)serverVars.coins6Amount * iAPHandler.GetIAPPromotionMultiplier(), text, localizedString, IncomeType.IAP);
			break;
		case IAPItem.Diamonds1:
			adsHandler.ShowDiamondRewardPanel((float)serverVars.diamonds1Amount * iAPHandler.GetIAPPromotionMultiplier(), text, localizedString, IncomeType.IAP);
			break;
		case IAPItem.Diamonds2:
			adsHandler.ShowDiamondRewardPanel((float)serverVars.diamonds2Amount * iAPHandler.GetIAPPromotionMultiplier(), text, localizedString, IncomeType.IAP);
			break;
		case IAPItem.Diamonds3:
			adsHandler.ShowDiamondRewardPanel((float)serverVars.diamonds3Amount * iAPHandler.GetIAPPromotionMultiplier(), text, localizedString, IncomeType.IAP);
			break;
		case IAPItem.Diamonds4:
			adsHandler.ShowDiamondRewardPanel((float)serverVars.diamonds4Amount * iAPHandler.GetIAPPromotionMultiplier(), text, localizedString, IncomeType.IAP);
			break;
		case IAPItem.Diamonds5:
			adsHandler.ShowDiamondRewardPanel((float)serverVars.diamonds5Amount * iAPHandler.GetIAPPromotionMultiplier(), text, localizedString, IncomeType.IAP);
			break;
		case IAPItem.Diamonds6:
			adsHandler.ShowDiamondRewardPanel((float)serverVars.diamonds6Amount * iAPHandler.GetIAPPromotionMultiplier(), text, localizedString, IncomeType.IAP);
			break;
		}
		iAPHandler.DecrementIapPromotionCountLeft();
	}

	public string GetSaveFileName()
	{
		return "KICK_THE_BOSS_2_SAVE_" + playerInfo.saveCount % 3 + ".sav";
	}

	public void SaveGame()
	{
		if (isGameLoaded && !DisableSaving)
		{
			SaveToSaveFile();
		}
	}

	private void LoadGame()
	{
		PlayScene playScene = PlayScene.instance;
		lastTimeElapsedUpdateTime = GetCurrentDateTime();
		if (playerInfo.lastSelectedWeapon != WeaponID.FruitNinja)
		{
			playScene.SelectWeapon(playerInfo.lastSelectedWeapon);
		}
		else
		{
			playScene.SelectWeapon(WeaponID.None);
		}
		if (updateCoinsDelegate != null)
		{
			updateCoinsDelegate(playerInfo.coins);
		}
		if (updateDiamondsDelegate != null)
		{
			updateDiamondsDelegate(playerInfo.diamonds);
		}
		if (updateHeartsDelegate != null)
		{
			updateHeartsDelegate(playerInfo.revives);
		}
		isGameLoaded = true;
		playScene.SelectStage(playerInfo.lastSelectedStage);
		if (playerInfo.lastSelectedMap)
		{
		}
		UpdateCoinsRate();
	}

	private SaveFile GetLatestSaveFile()
	{
		SaveFile result = null;
		int num = 0;
		int num2 = 0;
		for (int i = 0; i < 3; i++)
		{
			if (SaveLoad.ReadSaveFile("KICK_THE_BOSS_2_SAVE_" + i + ".sav") is SaveFile saveFile && saveFile.saveCount > num)
			{
				num2 = i;
				num = saveFile.saveCount;
				result = saveFile;
			}
		}
		MonoBehaviour.print("Loading save file:KICK_THE_BOSS_2_SAVE_" + num2 + ".sav");
		return result;
	}

	public string SaveAndPrintStats()
	{
		string text = SaveToSaveFile().PrintSaveFile();
		MonoBehaviour.print(text);
		return text;
	}

	private SaveFile SaveToSaveFile()
	{
		playerInfo.saveCount++;
		newSaveFile.objectiveExMarkCount = objectiveExMarkCount;
		newSaveFile.language = theLanguage;
		newSaveFile.gameVolume = gameVolume;
		newSaveFile.bossVoiceVolume = bossVoiceVolume;
		newSaveFile.bossTalkBubbleIsOn = bossTalkBubbleIsOn;
		newSaveFile.inGameFreeRewardShowCount = playerInfo.inGameFreeRewardShowCount;
		newSaveFile.inGameFreeRewardIgnoreCount = playerInfo.inGameFreeRewardIgnoreCount;
		newSaveFile.GHID = playerInfo.GHID;
		newSaveFile.playerName = playerInfo.playerName;
		newSaveFile.deviceTimeOffset = playerInfo.deviceTimeOffset;
		newSaveFile.xp = playerInfo.xp;
		newSaveFile.level = playerInfo.level;
		newSaveFile.coins = playerInfo.coins;
		newSaveFile.diamonds = playerInfo.diamonds;
		newSaveFile.revives = playerInfo.revives;
		newSaveFile.workshopUnlocked = playerInfo.workshopUnlocked;
		newSaveFile.saveCount = playerInfo.saveCount;
		newSaveFile.needToPromptRate = playerInfo.needToPromptRate;
		newSaveFile.ratePromtCountLeft = playerInfo.ratePromtCountLeft;
		newSaveFile.bossDieCount = playerInfo.bossDieCount;
		newSaveFile.totalKillCount = playerInfo.totalKillCount;
		newSaveFile.lastSavedVersion = appVersion;
		newSaveFile.totalGameTime = playerInfo.UpdateAndGetTotalGameTime();
		newSaveFile.pirateTokens = playerInfo.pirateTokens;
		newSaveFile.freePirateContinueLeft = playerInfo.freePirateContinueLeft;
		newSaveFile.isLowHealingRate = playerInfo.isLowHealingRate;
		newSaveFile.lastPromotionCollectedDateTime = playerInfo.lastPromotionCollectedDateTime;
		newSaveFile.lastSelectedStage = playerInfo.lastSelectedStage;
		newSaveFile.lastSelectedMap = playerInfo.lastSelectedMap;
		newSaveFile.lastSelectedBoss = PlayScene.instance.GetCurrentBossID();
		newSaveFile.backupIAPProductIdentifier = playerInfo.backupIAPProductIdentifier;
		newSaveFile.backupIAPBase64EncodedTransactionReceipt = playerInfo.backupIAPBase64EncodedTransactionReceipt;
		newSaveFile.deviceID = playerInfo.deviceID;
		newSaveFile.totalIAPSpending = playerInfo.totalIAPSpending;
		newSaveFile.lastConnectToGHServerTime = playerInfo.lastConnectToGHServerTime;
		newSaveFile.lastStatsSubmissionTime = playerInfo.lastStatsSubmissionTime;
		newSaveFile.lastSavedDateTime = GetCurrentDateTime();
		newSaveFile.tapJoyComShownCount = playerInfo.tapJoyComShownCount;
		newSaveFile.pushNotificationToken = playerInfo.pushNotificationToken;
		newSaveFile.freeCoinTaskLeft = playerInfo.freeCoinTaskLeft;
		newSaveFile.currentFreeCoinsTaskType = playerInfo.currentFreeCoinsTaskType;
		newSaveFile.needToRewardFreeCoinTaskOnStartUp = playerInfo.needToRewardFreeCoinTaskOnStartUp;
		newSaveFile.freeDiamondsTaskLeft = playerInfo.freeDiamondsTaskLeft;
		newSaveFile.needToRewardFreeDiamondTaskOnStartUp = playerInfo.needToRewardFreeDiamondTaskOnStartUp;
		newSaveFile.lastDailyRewardReceivedTime = playerInfo.lastDailyRewardReceivedTime;
		newSaveFile.freePirateTokenUsedTime = playerInfo.freePirateTokenUsedTime;
		newSaveFile.isPirateTokenTimeRunning = playerInfo.isPirateTokenTimeRunning;
		newSaveFile.installedVersion = playerInfo.installedVersion;
		newSaveFile.installedDateTime = playerInfo.installedDateTime;
		newSaveFile.needToUpdateInstalledDateTimeFromServer = playerInfo.needToUpdateInstalledDateTimeFromServer;
		newSaveFile.isFirstDayPlaying = playerInfo.isFirstDayPlaying;
		newSaveFile.dropItemTimer = playerInfo.dropItemTimer;
		newSaveFile.dropItemKillCounter = playerInfo.dropItemKillCounter;
		newSaveFile.stagesUnlocked = playerInfo.stagesUnlocked;
		newSaveFile.objectivesCompleted = playerInfo.objectivesCompleted;
		newSaveFile.totalWeaponsBought = playerInfo.totalWeaponsBought;
		newSaveFile.totalWeaponsUpgraded = playerInfo.totalWeaponsUpgraded;
		newSaveFile.totalWeaponPartCollected = playerInfo.totalWeaponPartCollected;
		newSaveFile.totalAssembleWeaponCount = playerInfo.totalAssembleWeaponCount;
		newSaveFile.coinWeaponsBought = playerInfo.coinWeaponsBought;
		newSaveFile.uniqueWeaponsBought = playerInfo.uniqueWeaponsBought;
		newSaveFile.uniqueWeaponsUpgraded = playerInfo.uniqueWeaponsUpgraded;
		newSaveFile.weaponsSpedUp = playerInfo.weaponsSpedUp;
		newSaveFile.coinsSpentCoinWeaponUpgrade = playerInfo.coinsSpentCoinWeaponUpgrade;
		newSaveFile.coinsSpentUniqueWeaponUpgrade = playerInfo.coinsSpentUniqueWeaponUpgrade;
		newSaveFile.purchasedIAPType = playerInfo.purchasedIAPType;
		newSaveFile.purchasedIAPPlayTime = playerInfo.purchasedIAPPlayTime;
		newSaveFile.purchasedIAPLevel = playerInfo.purchasedIAPLevel;
		newSaveFile.totalIAPBought = playerInfo.totalIAPBought;
		newSaveFile.totalIAPSpendingInUSD = playerInfo.totalIAPSpendingInUSD;
		newSaveFile.totalIAPSpending = playerInfo.totalIAPSpending;
		newSaveFile.customBossName = playerInfo.customBossName;
		newSaveFile.battleRunAdCount = playerInfo.battleRunAdCount;
		int[] array = new int[GHConst.WEAPON_ID_COUNT];
		bool[] array2 = new bool[GHConst.WEAPON_ID_COUNT];
		DateTime[] array3 = new DateTime[GHConst.WEAPON_ID_COUNT];
		for (int i = 0; i < GHConst.WEAPON_ID_COUNT; i++)
		{
			WeaponID key = (WeaponID)i;
			if (allWeaponInfo.ContainsKey(key))
			{
				array[i] = (int)allWeaponInfo[key].weaponLevel;
				ref DateTime reference = ref array3[i];
				reference = allWeaponInfo[key].assembleStartTime;
				array2[i] = allWeaponInfo[key].isWeaponNew;
			}
		}
		newSaveFile.weaponLevel = array;
		newSaveFile.weaponAssembleStartTime = array3;
		newSaveFile.isNewWeapon = array2;
		newSaveFile.customBossCostume = playerInfo.customBossCostume;
		newSaveFile.customBossName = playerInfo.customBossName;
		BossPurchaseState[] array4 = new BossPurchaseState[GHConst.BOSS_ID_COUNT];
		for (int j = 0; j < GHConst.BOSS_ID_COUNT; j++)
		{
			BossID key2 = (BossID)j;
			if (allBossInfo.ContainsKey(key2))
			{
				array4[j] = allBossInfo[key2].bossPurchaseState;
			}
		}
		newSaveFile.bossPurchaseStates = array4;
		StageState[] array5 = new StageState[GHConst.STAGE_ID_COUNT];
		DateTime[] array6 = new DateTime[GHConst.STAGE_ID_COUNT];
		for (int k = 0; k < GHConst.STAGE_ID_COUNT; k++)
		{
			if (allStageInfo.ContainsKey((StageID)k))
			{
				SaveStageSavedVarArray(newSaveFile, (StageID)k, allStageInfo[(StageID)k].stageSavedVars);
				array5[k] = allStageInfo[(StageID)k].stageState;
				ref DateTime reference2 = ref array6[k];
				reference2 = allStageInfo[(StageID)k].constructionStartTime;
			}
		}
		newSaveFile.stageStates = array5;
		newSaveFile.stageConstructionStartTimes = array6;
		int[] array7 = new int[GHConst.WEAPON_PART_ID_COUNT];
		bool[] array8 = new bool[GHConst.WEAPON_PART_ID_COUNT];
		for (int l = 0; l < GHConst.WEAPON_PART_ID_COUNT; l++)
		{
			WeaponPartID weaponPartID = (WeaponPartID)l;
			if (weaponPartID != 0)
			{
				array7[l] = allWeaponPartInfo[weaponPartID].count;
				array8[l] = allWeaponPartInfo[weaponPartID].hasFound;
			}
		}
		newSaveFile.weaponPartCount = array7;
		newSaveFile.weaponPartHasFound = array8;
		ObjectiveState[] array9 = new ObjectiveState[GHConst.OBJECTIVE_ID_COUNT];
		ObjectiveID[] array10 = new ObjectiveID[GHConst.OBJECTIVE_ID_COUNT];
		int[] array11 = new int[GHConst.OBJECTIVE_ID_COUNT];
		for (int m = 0; m < GHConst.OBJECTIVE_ID_COUNT; m++)
		{
			ObjectiveID objectiveID = allObjectiveIDs[m];
			if (allObjectiveInfo.ContainsKey(objectiveID))
			{
				array9[m] = allObjectiveInfo[objectiveID].objectiveState;
				array11[m] = allObjectiveInfo[objectiveID].objectiveCompleteCount;
				array10[m] = objectiveID;
			}
		}
		newSaveFile.objectiveState = array9;
		newSaveFile.objectiveID = array10;
		newSaveFile.objectiveCompleteCount = array11;
		newSaveFile.lastSelectedMap = playerInfo.lastSelectedMap;
		int[] array12 = new int[GHConst.NARRATOR_MESSAGE_ID_COUNT];
		int[] array13 = new int[GHConst.NARRATOR_MESSAGE_ID_COUNT];
		int num = 0;
		foreach (NarratorMessageID key4 in allNarratorMessageInfo.Keys)
		{
			NarratorMessageID key3 = (NarratorMessageID)(array12[num] = (int)key4);
			array13[num] = allNarratorMessageInfo[key3].timesHasShown;
			num++;
		}
		newSaveFile.allNarratorMessageTimesHasShownKey = array12;
		newSaveFile.allNarratorMessageTimesHasShownValue = array13;
		newSaveFile.savedIAPPrice = iAPHandler.savedIAPPrice;
		newSaveFile.savedIAPFormattedPrice = iAPHandler.savedIAPFormattedPrice;
		newSaveFile.savedIAPCurrencySymbol = iAPHandler.savedIAPCurrencySymbol;
		newSaveFile.savedIAPCurrencyCode = iAPHandler.savedIAPCurrencyCode;
		newSaveFile.canDoFirstTimeBonus = iAPHandler.canDoFirstTimeBonus;
		newSaveFile.isDoingFirstTimeBonus = iAPHandler.isDoingFirstTimeBonus;
		newSaveFile.iapPromotionCountLeft = iAPHandler.iapPromotionCountLeft;
		Dictionary<string, int> allStoredReceipts = iAPHandler.GetAllStoredReceipts();
		string[] array14 = new string[allStoredReceipts.Count];
		int num2 = 0;
		foreach (string key5 in allStoredReceipts.Keys)
		{
			array14[num2] = key5;
			num2++;
		}
		newSaveFile.allStoredReceipts = array14;
		newSaveFile.previousReceiptsStored = iAPHandler.previousReceiptsStored;
		newSaveFile.defaultInGameFreeRewardAmount = serverVars.defaultInGameFreeRewardAmount;
		newSaveFile.showFreeDiamondButton = serverVars.showFreeDiamondButton;
		newSaveFile.canCutLimbsAndBulletHoles = serverVars.canCutLimbsAndBulletHoles;
		newSaveFile.canDoPhoto = serverVars.canDoPhoto;
		newSaveFile.bossRecoverWaitTime = serverVars.bossRecoverWaitTime;
		newSaveFile.bossRecoverWaitTimeMin = serverVars.bossRecoverWaitTimeMin;
		newSaveFile.dramaticKillChance = serverVars.dramaticKillChance;
		newSaveFile.bossDeathAdsWait = serverVars.bossDeathAdsWait;
		newSaveFile.bossKillCoins = serverVars.bossKillCoins;
		newSaveFile.bossKillDramaticCoins = serverVars.bossKillDramaticCoins;
		newSaveFile.bossGroanChance = serverVars.bossGroanChance;
		newSaveFile.bossSayMessageChance = serverVars.bossSayMessageChance;
		newSaveFile.bossRandomActionWait = serverVars.bossRandomActionWait;
		newSaveFile.bossDeathHealRate = serverVars.bossDeathHealRate;
		newSaveFile.bossFastRecoverPowerUpRate = serverVars.bossFastRecoverPowerUpRate;
		newSaveFile.bossWeaponPartDropChance = serverVars.bossWeaponPartDropChance;
		newSaveFile.freeCoinTaskRewardAmount = serverVars.freeCoinTaskRewardAmount;
		newSaveFile.defaultCoinsOnGround = serverVars.defaultCoinsOnGround;
		newSaveFile.defaultDiamondsOnGround = serverVars.defaultDiamondsOnGround;
		newSaveFile.initialBoostWeaponsUnlocked = serverVars.initialBoostWeaponsUnlocked;
		newSaveFile.initialBoostRate = serverVars.initialBoostRate;
		newSaveFile.numCoinsPerDiamondSell = serverVars.numCoinsPerDiamondSell;
		newSaveFile.chestGamePlayCost = serverVars.chestGamePlayCost;
		newSaveFile.chestGameContinueMaxTime = serverVars.chestGameContinueMaxTime;
		newSaveFile.chestGameHeartValue = serverVars.chestGameHeartValue;
		newSaveFile.chestGameDiamondValue = serverVars.chestGameDiamondValue;
		newSaveFile.chestGameCoinValue = serverVars.chestGameCoinValue;
		newSaveFile.pirateContinueCost1 = serverVars.pirateContinueCost1;
		newSaveFile.pirateContinueCost2 = serverVars.pirateContinueCost2;
		newSaveFile.pirateContinueCost3 = serverVars.pirateContinueCost3;
		newSaveFile.pirateContinueCost4 = serverVars.pirateContinueCost4;
		newSaveFile.pirateContinueCost5 = serverVars.pirateContinueCost5;
		newSaveFile.pirateContinueCost6 = serverVars.pirateContinueCost6;
		newSaveFile.pirateContinueCost7 = serverVars.pirateContinueCost7;
		newSaveFile.pirateContinueCost8 = serverVars.pirateContinueCost8;
		newSaveFile.maxDropItemTime = serverVars.maxDropItemTime;
		newSaveFile.timeDecreasedByKill = serverVars.timeDecreasedByKill;
		newSaveFile.maxDropItemKillCount = serverVars.maxDropItemKillCount;
		newSaveFile.timeToShowSpeedUpButton = serverVars.timeToShowSpeedUpButton;
		newSaveFile.secondsToRewardFreeCoinTask = serverVars.secondsToRewardFreeCoinTask;
		newSaveFile.iapPromotionStartTime = serverVars.iapPromotionStartTime;
		newSaveFile.iapPromotionDurationInHours = serverVars.iapPromotionDurationInHours;
		newSaveFile.iapPromotionPercentage = serverVars.iapPromotionPercentage;
		newSaveFile.iapPromotionMaxCount = serverVars.iapPromotionMaxCount;
		newSaveFile.firstTimeBonusPercentage = serverVars.firstTimeBonusPercentage;
		newSaveFile.levelToStartShowingAds = serverVars.levelToStartShowingAds;
		newSaveFile.levelToStartShowingGHAds = serverVars.levelToStartShowingGHAds;
		newSaveFile.bossDeathShowAdsPercentage = serverVars.bossDeathShowAdsPercentage;
		newSaveFile.bossDeathShowGHMessagePercentage = serverVars.bossDeathShowGHMessagePercentage;
		newSaveFile.dailyCheckOutGameFreeCoinCount = serverVars.dailyCheckOutGameFreeCoinCount;
		newSaveFile.enableTapjoy = serverVars.enableTapjoy;
		newSaveFile.enableKiip = serverVars.enableKiip;
		newSaveFile.enablePlayHaven = serverVars.enablePlayHaven;
		newSaveFile.enableChartboost = serverVars.enableChartboost;
		newSaveFile.enableFlurry = serverVars.enableFlurry;
		newSaveFile.bossDeathAdsTapjoyPercentage = serverVars.bossDeathAdsTapjoyPercentage;
		newSaveFile.bossDeathAdsKiipPercentage = serverVars.bossDeathAdsKiipPercentage;
		newSaveFile.bossDeathAdsPlayHavenPercentage = serverVars.bossDeathAdsPlayHavenPercentage;
		newSaveFile.bossDeathAdsChartboostPercentage = serverVars.bossDeathAdsChartboostPercentage;
		newSaveFile.bossDeathAdsFlurryPercentage = serverVars.bossDeathAdsFlurryPercentage;
		newSaveFile.freeCoinsTapjoyPercentage = serverVars.freeCoinsTapjoyPercentage;
		newSaveFile.freeCoinsKiipPercentage = serverVars.freeCoinsKiipPercentage;
		newSaveFile.freeCoinsPlayHavenPercentage = serverVars.freeCoinsPlayHavenPercentage;
		newSaveFile.freeCoinsChartboostPercentage = serverVars.freeCoinsChartboostPercentage;
		newSaveFile.freeCoinsFlurryPercentage = serverVars.freeCoinsFlurryPercentage;
		newSaveFile.freeDiamondsTapjoyPercentage = serverVars.freeDiamondsTapjoyPercentage;
		newSaveFile.freeDiamondsKiipPercentage = serverVars.freeDiamondsKiipPercentage;
		newSaveFile.freeDiamondsPlayHavenPercentage = serverVars.freeDiamondsPlayHavenPercentage;
		newSaveFile.freeDiamondsChartboostPercentage = serverVars.freeDiamondsChartboostPercentage;
		newSaveFile.freeDiamondsFlurryPercentage = serverVars.freeDiamondsFlurryPercentage;
		newSaveFile.moreGamesTapjoyPercentage = serverVars.moreGamesTapjoyPercentage;
		newSaveFile.moreGamesKiipPercentage = serverVars.moreGamesKiipPercentage;
		newSaveFile.moreGamesPlayHavenPercentage = serverVars.moreGamesPlayHavenPercentage;
		newSaveFile.moreGamesChartboostPercentage = serverVars.moreGamesChartboostPercentage;
		newSaveFile.moreGamesFlurryPercentage = serverVars.moreGamesFlurryPercentage;
		newSaveFile.coins1Amount = serverVars.coins1Amount;
		newSaveFile.coins2Amount = serverVars.coins2Amount;
		newSaveFile.coins3Amount = serverVars.coins3Amount;
		newSaveFile.coins4Amount = serverVars.coins4Amount;
		newSaveFile.coins5Amount = serverVars.coins5Amount;
		newSaveFile.coins6Amount = serverVars.coins6Amount;
		newSaveFile.diamonds1Amount = serverVars.diamonds1Amount;
		newSaveFile.diamonds2Amount = serverVars.diamonds2Amount;
		newSaveFile.diamonds3Amount = serverVars.diamonds3Amount;
		newSaveFile.diamonds4Amount = serverVars.diamonds4Amount;
		newSaveFile.diamonds5Amount = serverVars.diamonds5Amount;
		newSaveFile.diamonds6Amount = serverVars.diamonds6Amount;
		newSaveFile.showCoinPack5 = serverVars.showCoinPack5;
		newSaveFile.showCoinPack6 = serverVars.showCoinPack6;
		newSaveFile.defaultCoins1Cost = serverVars.defaultCoins1Cost;
		newSaveFile.defaultCoins2Cost = serverVars.defaultCoins2Cost;
		newSaveFile.defaultCoins3Cost = serverVars.defaultCoins3Cost;
		newSaveFile.defaultCoins4Cost = serverVars.defaultCoins4Cost;
		newSaveFile.defaultCoins5Cost = serverVars.defaultCoins5Cost;
		newSaveFile.defaultCoins6Cost = serverVars.defaultCoins6Cost;
		newSaveFile.defaultDiamonds1Cost = serverVars.defaultDiamonds1Cost;
		newSaveFile.defaultDiamonds2Cost = serverVars.defaultDiamonds2Cost;
		newSaveFile.defaultDiamonds3Cost = serverVars.defaultDiamonds3Cost;
		newSaveFile.defaultDiamonds4Cost = serverVars.defaultDiamonds4Cost;
		newSaveFile.defaultDiamonds5Cost = serverVars.defaultDiamonds5Cost;
		newSaveFile.defaultDiamonds6Cost = serverVars.defaultDiamonds6Cost;
		newSaveFile.showDiamondPack5 = serverVars.showDiamondPack5;
		newSaveFile.showDiamondPack6 = serverVars.showDiamondPack6;
		newSaveFile.latestVersion = serverVars.latestVersion;
		newSaveFile.autoSaveDuration = serverVars.autoSaveDuration;
		newSaveFile.serverVarsCheckWait = serverVars.serverVarsCheckWait;
		newSaveFile.minutesToShowAnnouncement = serverVars.minutesToShowAnnouncement;
		newSaveFile.hoursToNextFreePirateToken = serverVars.hoursToNextFreePirateToken;
		newSaveFile.needInternetToCollectWeapon = serverVars.needInternetToCollectWeapon;
		newSaveFile.speedUpCostDiamondRatio = serverVars.speedUpCostDiamondRatio;
		newSaveFile.hoursToShowNotification1 = serverVars.hoursToShowNotification1;
		newSaveFile.hoursToShowNotification2 = serverVars.hoursToShowNotification2;
		newSaveFile.isInReview = serverVars.isInReview;
		newSaveFile.minLevelToShowBlood = serverVars.minLevelToShowBlood;
		newSaveFile.iAPStatsTrackCount = serverVars.iAPStatsTrackCount;
		newSaveFile.lastSelectedWeapon = PlayScene.instance.GetCurrentWeaponID();
		newSaveFile.fastAssembleWeapons = fastAssembleWeapons;
		newSaveFile.promptCopyRegularSaveFiles = promptCopyRegularSaveFiles;
		newSaveFile.chestGameTemplateDiamondSpent = statsHandler.chestGameTemplateDiamondSpent;
		newSaveFile.chestGameTemplatePlayCount = statsHandler.chestGameTemplatePlayCount;
		newSaveFile.diamondsSpentTotal = statsHandler.diamondsSpentTotal;
		newSaveFile.diamondsSpentWeaponPartsCommon = statsHandler.diamondsSpentWeaponPartsCommon;
		newSaveFile.diamondsSpentWeaponPartsUnique = statsHandler.diamondsSpentWeaponPartsUnique;
		newSaveFile.diamondsSpentWeaponAssembleSpeedUp = statsHandler.diamondsSpentWeaponAssembleSpeedUp;
		newSaveFile.diamondsSpentStageBuy = statsHandler.diamondsSpentStageBuy;
		newSaveFile.diamondsSpentStageSpeedUp = statsHandler.diamondsSpentStageSpeedUp;
		newSaveFile.diamondsSpentRevive = statsHandler.diamondsSpentRevive;
		newSaveFile.diamondsSpentChestGamePlay = statsHandler.diamondsSpentChestGamePlay;
		newSaveFile.diamondsSpentBossBuy = statsHandler.diamondsSpentBossBuy;
		newSaveFile.diamondsSpentChestGameContinue = statsHandler.diamondsSpentChestGameContinue;
		newSaveFile.totalIAPConvert = statsHandler.totalIAPConvert;
		newSaveFile.iapConvertTypeAndNote = statsHandler.iapConvertTypeAndNote;
		newSaveFile.totalCoinsEarnt = statsHandler.totalCoinsEarnt;
		newSaveFile.totalDiamondsEarnt = statsHandler.totalDiamondsEarnt;
		newSaveFile.totalHeartsEarnt = statsHandler.totalHeartsEarnt;
		newSaveFile.coinsEarntType = statsHandler.coinsEarntType;
		newSaveFile.diamondsEarntType = statsHandler.diamondsEarntType;
		newSaveFile.heartsEarntType = statsHandler.heartsEarntType;
		newSaveFile.lastLoggedPlayTimeMinute = statsHandler.lastLoggedPlayTimeMinute;
		newSaveFile.Save();
		return newSaveFile;
	}

	private IEnumerator StartAutoSave()
	{
		while (true)
		{
			yield return new WaitForSeconds(serverVars.autoSaveDuration);
			SaveGame();
		}
	}

	private void LoadDefaultLanguage()
	{
		if (IsIPhone() || IsIPad())
		{
			string @string = PlayerPrefs.GetString("Language");
			MonoBehaviour.print("GH: playerLang:" + @string);
			Language iLanguage = Language.English;
			if (@string.Equals("zh-Hant"))
			{
				iLanguage = Language.ChineseTrad;
			}
			else if (@string.Equals("zh-Hans"))
			{
				iLanguage = Language.ChineseSimp;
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
			else if (@string.Equals("ru"))
			{
				iLanguage = Language.Russian;
			}
			else if (@string.Equals("it"))
			{
				iLanguage = Language.Italian;
			}
			else if (@string.Equals("da"))
			{
				iLanguage = Language.Danish;
			}
			else if (@string.Equals("nl"))
			{
				iLanguage = Language.Dutch;
			}
			else if (@string.Equals("tr"))
			{
				iLanguage = Language.Turkish;
			}
			else if (@string.Equals("no"))
			{
				iLanguage = Language.Norwegian;
			}
			instance.ChangeLanguage(iLanguage);
		}
		else if (IsAndroid())
		{
			SystemLanguage systemLanguage = Application.systemLanguage;
			Language iLanguage2 = Language.English;
			switch (systemLanguage)
			{
			case SystemLanguage.Chinese:
				iLanguage2 = Language.ChineseTrad;
				break;
			case SystemLanguage.Japanese:
				iLanguage2 = Language.Japanese;
				break;
			case SystemLanguage.Swedish:
				iLanguage2 = Language.Swedish;
				break;
			case SystemLanguage.French:
				iLanguage2 = Language.French;
				break;
			case SystemLanguage.German:
				iLanguage2 = Language.German;
				break;
			case SystemLanguage.Spanish:
				iLanguage2 = Language.Spanish;
				break;
			case SystemLanguage.Korean:
				iLanguage2 = Language.Korean;
				break;
			case SystemLanguage.Russian:
				iLanguage2 = Language.Russian;
				break;
			case SystemLanguage.Italian:
				iLanguage2 = Language.Italian;
				break;
			case SystemLanguage.Danish:
				iLanguage2 = Language.Danish;
				break;
			case SystemLanguage.Dutch:
				iLanguage2 = Language.Dutch;
				break;
			case SystemLanguage.Turkish:
				iLanguage2 = Language.Turkish;
				break;
			case SystemLanguage.Norwegian:
				iLanguage2 = Language.Norwegian;
				break;
			}
			instance.ChangeLanguage(iLanguage2);
		}
	}

	public void RewardPlayerWeaponPart(WeaponPartID iWeaponPartID)
	{
		allWeaponPartInfo[iWeaponPartID].IncrementCount();
		DecrementWeaponPartDropChance(iWeaponPartID);
	}

	public void RewardPlayerWeapon(WeaponID iWeaponID)
	{
		allWeaponInfo[iWeaponID].UnlockWeapon();
	}

	private void InitStaticVars(SaveFile iSaveFile)
	{
		theLanguage = iSaveFile.language;
		theGameVolume = iSaveFile.gameVolume;
		theBossVoiceVolume = iSaveFile.bossVoiceVolume;
		theBossTalkBubbleIsOn = iSaveFile.bossTalkBubbleIsOn;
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

	public static void SetGameVolume(float iVolume)
	{
		theGameVolume = iVolume;
		if (iVolume > 1f)
		{
			theGameVolume = 1f;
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

	public bool BelowLevelToHaveBlood()
	{
		bool result = true;
		int minLevelToShowBlood = serverVars.minLevelToShowBlood;
		if (instance.playerInfo.level > minLevelToShowBlood)
		{
			result = false;
		}
		return result;
	}

	private void LoadGameModelSaveFileVars(SaveFile iSaveFile)
	{
		MonoBehaviour.print("iSave file objectiveExMarkCount:" + iSaveFile.objectiveExMarkCount);
		objectiveExMarkCount = iSaveFile.objectiveExMarkCount;
	}

	public void IncrementObjectiveExMarkCount()
	{
		objectiveExMarkCount = 1;
	}

	public void DecrementObjectiveExMarkCount()
	{
		objectiveExMarkCount = 0;
	}

	public string TryGettingResponseData(Dictionary<string, object> iResponse, string iKey)
	{
		return ServerHandler.TryGettingResponseData(iResponse, iKey, iNeedToLogError: false);
	}

	private IEnumerator RunSystemTimer()
	{
		while (true)
		{
			yield return new WaitForSeconds(1f);
			if (playerInfo.isPirateTokenTimeRunning && (TimeSpan.FromHours(serverVars.hoursToNextFreePirateToken) + (playerInfo.freePirateTokenUsedTime - GetCurrentDateTime())).TotalSeconds <= 0.0 && serverHandler.isConnectedToGHServer)
			{
				MonoBehaviour.print("FREE PIRATE TOKEN AVAILABLE!");
				playerInfo.isPirateTokenTimeRunning = false;
				playerInfo.IncrementPirateTokens(1);
			}
			for (int i = 0; i < allAssemblingWeapons.Count; i++)
			{
				WeaponInfo iWeaponInfo = allAssemblingWeapons[i];
				if (iWeaponInfo != null)
				{
					float timeLeft = iWeaponInfo.assembleTime * 60f - (float)(GetCurrentDateTime() - iWeaponInfo.assembleStartTime).TotalSeconds;
					if (timeLeft <= 0f)
					{
						CompleteAssembling(iWeaponInfo);
					}
				}
			}
			for (int j = 0; j < allConstructingStages.Count; j++)
			{
				StageInfo iStageInfo = allConstructingStages[j];
				if (iStageInfo != null)
				{
					float percentDone = (float)((instance.GetCurrentDateTime() - iStageInfo.constructionStartTime).TotalSeconds / iStageInfo.constructionDuration.TotalSeconds);
					if (percentDone >= 1f && iStageInfo.stageState == StageState.Constructing)
					{
						iStageInfo.UnlockAfterConstruction();
						narrator.PlayMessage(NarratorMessageID.NotificationStageAssembled);
					}
				}
			}
			int currentPlayTimeMinute = (int)playerInfo.UpdateAndGetTotalGameTime().TotalMinutes;
			statsHandler.LogFlurryPlayTime(currentPlayTimeMinute);
		}
	}

	protected void InitServerVars(SaveFile iSaveFile)
	{
		serverVars = new ServerVars(iSaveFile);
	}

	private void InitEnumIDArrays()
	{
		Array values = Enum.GetValues(typeof(WeaponID));
		Array values2 = Enum.GetValues(typeof(WeaponPartID));
		Array values3 = Enum.GetValues(typeof(PowerUpID));
		Array values4 = Enum.GetValues(typeof(StageID));
		Array values5 = Enum.GetValues(typeof(BossID));
		Array values6 = Enum.GetValues(typeof(ObjectiveID));
		allWeaponIDs = new WeaponID[GHConst.WEAPON_ID_COUNT];
		allWeaponPartIDs = new WeaponPartID[GHConst.WEAPON_PART_ID_COUNT];
		allPowerUpIDs = new PowerUpID[GHConst.POWER_UP_ID_COUNT];
		allStageIDs = new StageID[GHConst.STAGE_ID_COUNT];
		allBossIDs = new BossID[GHConst.BOSS_ID_COUNT];
		allObjectiveIDs = new ObjectiveID[GHConst.OBJECTIVE_ID_COUNT];
		values.CopyTo(allWeaponIDs, 0);
		values2.CopyTo(allWeaponPartIDs, 0);
		values3.CopyTo(allPowerUpIDs, 0);
		values4.CopyTo(allStageIDs, 0);
		values5.CopyTo(allBossIDs, 0);
		values6.CopyTo(allObjectiveIDs, 0);
	}

	private void OnApplicationQuit()
	{
		MonoBehaviour.print("GH: application quitting!");
		SaveGame();
	}

	private void OnApplicationPause(bool pause)
	{
		if (pause)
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
			instance.statsHandler.LogFlurryWeaponSelected(PlayScene.instance.GetCurrentWeaponID());
			lastTimeElapsedUpdateTime = GetCurrentDateTime();
			serverHandler.CheckConnectionToGHServer();
			adsHandler.DoHackerAds();
		}
		if (HasInternet())
		{
			if (isGameLoaded && serverVars.enableTapjoy)
			{
				adsHandler.UpdateTapjoyUserBalance();
			}
			if (!isGameLoaded)
			{
			}
		}
	}

	private void OnEnterBackgroundAction()
	{
		if (instance != null)
		{
			instance.statsHandler.LogFlurryWeaponDeselected(PlayScene.instance.GetCurrentWeaponID());
		}
		UpdateTotalGameTime();
		SaveGame();
		if (serverVars != null)
		{
			IssueLocalNotification();
		}
	}

	private void IssueLocalNotification()
	{
		BossScript currentBoss = PlayScene.instance.GetCurrentBoss();
		if (!(currentBoss == null))
		{
		}
	}

	public void UpdateTotalGameTime()
	{
		if (playerInfo != null)
		{
			playerInfo.IncrementTotalGameTime(GetCurrentDateTime() - lastTimeElapsedUpdateTime);
			lastTimeElapsedUpdateTime = GetCurrentDateTime();
		}
	}

	public Vector2 GetMenuCoinPositionInPlayScene()
	{
		Camera mainCamera = PlayScene.instance.mainCamera;
		Vector2 result = new Vector2(HUD.GetCoinPositionInPlayScene().x + mainCamera.transform.position.x, HUD.GetCoinPositionInPlayScene().y + mainCamera.transform.position.y);
		return result;
	}

	public int GetAppStoreAppID()
	{
		int num = 0;
		if (IsRatedR())
		{
			return 574001818;
		}
		return 572534490;
	}

	public string GetAndroidAppID()
	{
		string empty = string.Empty;
		if (IsRatedR())
		{
			return "com.gamehivecorp.kicktheboss2r";
		}
		return "com.gamehivecorp.kicktheboss2";
	}

	public static string GetBattleRunLink()
	{
		string empty = string.Empty;
		if (!isAmazonAppStore)
		{
			return "market://details?id=com.gamehivecorp.beattheboss3";
		}
		return "amzn://apps/android?p=com.gamehivecorp.beattheboss3";
	}

	public int GetIPhoneBattleRunAppID()
	{
		return 572534490;
	}

	public string GetAndroidBattleRunAppID()
	{
		return "com.gamehivecorp.battlerun";
	}

	public string GetAndroidPubKey()
	{
		string empty = string.Empty;
		if (IsRatedR())
		{
			return "MIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEA3oASz67vXeW6IdVHDz+cm8yq+yOLQvjXstJ/0kyR96gbZaJottQ3LZfhDg6JcPHPg0L2wHsZf7ZJgLwr1uTieUW0Ef2sRgtiOsA8dlzOgYHkbEcdJmLtz+8J3GhGDFQERmoBVErf0UmIB8X5OIOPK/WvQgrgVWsB+eDzJMlkxyMO/A94M2MjBnTYf3+eRhkpt3bkn92AbsvEIO8DHHRdGni9pqVhg9NJQAkSmq0q1C0+j+873uGcszi43BL9KVNCIAP8j45HE/eqyGPFxKSsQ9G5xEfyZebBpp71hoyKKsJwudxY2I8CNPw4tLmNDA7ZLxox4DaEObubSKY7iwTvdwIDAQAB";
		}
		return "MIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEA3oASz67vXeW6IdVHDz+cm8yq+yOLQvjXstJ/0kyR96gbZaJottQ3LZfhDg6JcPHPg0L2wHsZf7ZJgLwr1uTieUW0Ef2sRgtiOsA8dlzOgYHkbEcdJmLtz+8J3GhGDFQERmoBVErf0UmIB8X5OIOPK/WvQgrgVWsB+eDzJMlkxyMO/A94M2MjBnTYf3+eRhkpt3bkn92AbsvEIO8DHHRdGni9pqVhg9NJQAkSmq0q1C0+j+873uGcszi43BL9KVNCIAP8j45HE/eqyGPFxKSsQ9G5xEfyZebBpp71hoyKKsJwudxY2I8CNPw4tLmNDA7ZLxox4DaEObubSKY7iwTvdwIDAQAB";
	}

	public void ShowGameHiveWebsite()
	{
		string fACEBOOK_PAGE_ADDRESS = GHConst.FACEBOOK_PAGE_ADDRESS;
		ShowWebsite(fACEBOOK_PAGE_ADDRESS);
	}

	public void ShowWebsite(string iULRString)
	{
		Application.OpenURL(iULRString);
	}

	public void QuitGameClicked(PanelScript iPanelScript)
	{
		Application.Quit();
	}

	public void QuitGameCancelled(PanelScript iPanelScript)
	{
		canShowQuitAlert = true;
		if (iPanelScript != null)
		{
			UnityEngine.Object.Destroy(iPanelScript.gameObject);
		}
	}

	private void SetScreenRatio()
	{
		float aspect = Camera.main.aspect;
		if (aspect <= 1.6f)
		{
			screenRatio = ScreenRatio.iPhoneNarrow;
		}
		else
		{
			screenRatio = ScreenRatio.iPhoneWide;
		}
		if ((double)aspect <= 1.55)
		{
			screenRatioHUD = ScreenRatioHUD.iPhoneNarrow;
		}
		else if (aspect < 1.75f)
		{
			screenRatioHUD = ScreenRatioHUD.android1_6;
		}
		else
		{
			screenRatioHUD = ScreenRatioHUD.iPhoneWide;
		}
		if (deviceType == DeviceType.iPhone && aspect < 1.4f)
		{
			screenRatio = ScreenRatio.iPad;
			screenRatioHUD = ScreenRatioHUD.iPad;
		}
	}

	public static bool IsIPhone()
	{
		return deviceType == DeviceType.iPhone;
	}

	public static bool IsIPad()
	{
		return false;
	}

	public static bool IsHudIPad()
	{
		return screenRatioHUD == ScreenRatioHUD.iPad;
	}

	public static bool IsAndroid()
	{
		return deviceType == DeviceType.android;
	}

	public static bool IsWideScreen()
	{
		return screenRatio == ScreenRatio.iPhoneWide;
	}

	public IEnumerator InitEtcetera()
	{
		yield return null;
	}

	public void RemoteRegistrationSucceeded(string deviceToken)
	{
		Debug.Log("GH remoteRegistrationSucceeded with deviceToken: " + deviceToken);
		if (playerInfo.pushNotificationToken != deviceToken)
		{
			MonoBehaviour.print("change server's device token");
			serverHandler.UpdatePlayerPushNotificationToken(deviceToken);
		}
		else
		{
			MonoBehaviour.print("token is the same as the one on server, no need to change");
		}
	}

	public void RemoteRegistrationFailed(string error)
	{
		Debug.Log("GH remoteRegistrationFailed : " + error);
	}

	public void RemoteNotificationReceived(IDictionary notification)
	{
		serverHandler.UpdatePlayerInfo();
		Debug.Log("GH: Notification:" + notification["alert"]);
	}

	public DateTime GetCurrentDateTime()
	{
		return DateTime.UtcNow + serverHandler.GetDeviceTimeOffset();
	}

	public bool HasInternet()
	{
		if (Application.internetReachability == NetworkReachability.NotReachable)
		{
			return false;
		}
		return true;
	}

	public object GetEnum(Type enumType, string value1)
	{
		if (Enum.IsDefined(enumType, value1))
		{
			return Enum.Parse(enumType, value1);
		}
		return null;
	}

	private bool DropBossDeathItem()
	{
		if (instance.GetNarratorMessageInfo(NarratorMessageID.PartsPickUp).canShow())
		{
			return false;
		}
		bool result = false;
		int num = 15;
		float num2 = 0f;
		if (playerInfo.totalWeaponPartCollected < num)
		{
			num2 = (float)(num - playerInfo.totalWeaponPartCollected) * 0.02f;
		}
		num2 += serverVars.bossWeaponPartDropChance;
		if (UnityEngine.Random.value < num2)
		{
			result = true;
			playerInfo.ResetDropItemCounters();
			PlayScene.instance.DropRandomBossItem(1);
		}
		return result;
	}

	private void SetDropChanceArray()
	{
		for (int i = 0; i < GHConst.WEAPON_PART_ID_COUNT; i++)
		{
			WeaponPartInfo weaponPartInfo = GetWeaponPartInfo((WeaponPartID)i);
			if (i != 0)
			{
				if (weaponPartNeedCount[i] < 0)
				{
					weaponPartNeedCount[i] = 0;
				}
				if (weaponPartNeedCount[i] == 0 && !weaponPartInfo.isRare)
				{
					weaponPartNeedCount[i] = 1;
				}
				dropChanceArray[i] = (float)weaponPartNeedCount[i] / weaponPartInfo.costDiamond;
				if (weaponPartInfo.rareness == WeaponPartRareness.Rare)
				{
					dropChanceArrayRare[i] = dropChanceArray[i];
				}
				else if (weaponPartInfo.rareness == WeaponPartRareness.Legendary)
				{
					dropChanceArrayLegendary[i] = dropChanceArray[i];
				}
			}
		}
		dropChanceArray = GHTool.GetIncrementalArray(dropChanceArray);
		dropChanceArrayRare = GHTool.GetIncrementalArray(dropChanceArrayRare);
		dropChanceArrayLegendary = GHTool.GetIncrementalArray(dropChanceArrayLegendary);
	}

	public void SimulateTonsWeaponPartDropping(bool isChestGame)
	{
		int[] array = new int[GHConst.WEAPON_PART_ID_COUNT];
		int num = 1000;
		for (int i = 0; i < num; i++)
		{
			if (isChestGame)
			{
				array[(int)PickChestGameWeaponPart()]++;
			}
			else
			{
				array[(int)PickBossDroppedWeaponPart()]++;
			}
		}
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append("Pick counts:\n");
		for (int j = 0; j < array.Length; j++)
		{
			stringBuilder.Append(((WeaponPartID)j).ToString() + ":" + array[j] + "\t");
		}
		MonoBehaviour.print(stringBuilder.ToString());
	}

	public void SimulateTonsWeaponPartDroppingWithRemoving(bool isChestGame)
	{
		int[] array = new int[GHConst.WEAPON_PART_ID_COUNT];
		int num = 100;
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append("picking " + num + " parts (also collecting):\n");
		for (int i = 0; i < num; i++)
		{
			WeaponPartID weaponPartID = WeaponPartID.None;
			weaponPartID = ((!isChestGame) ? PickBossDroppedWeaponPart() : PickChestGameWeaponPart());
			array[(int)weaponPartID]++;
			DecrementWeaponPartDropChance(weaponPartID);
			stringBuilder.Append(weaponPartID.ToString() + "\t");
		}
		MonoBehaviour.print(stringBuilder.ToString());
		StringBuilder stringBuilder2 = new StringBuilder();
		stringBuilder2.Append("pick counts:\n");
		for (int j = 0; j < array.Length; j++)
		{
			stringBuilder2.Append(((WeaponPartID)j).ToString() + ":" + array[j] + "\t");
		}
		MonoBehaviour.print(stringBuilder2.ToString());
	}

	private void DecrementWeaponPartDropChance(WeaponPartID iWeaponPartID)
	{
		WeaponPartInfo weaponPartInfo = GetWeaponPartInfo(iWeaponPartID);
		weaponPartNeedCount[(int)iWeaponPartID]--;
		bool flag = true;
		if (weaponPartNeedCount[(int)iWeaponPartID] <= 1 && !weaponPartInfo.isRare)
		{
			flag = false;
		}
		if (flag)
		{
			for (int i = (int)iWeaponPartID; i < dropChanceArray.Length; i++)
			{
				dropChanceArray[i] -= 1f / weaponPartInfo.costDiamond;
				if (dropChanceArray[i] < 0f)
				{
					Debug.LogError(string.Concat("error drop chance:", dropChanceArray[i], " - ", (WeaponPartID)i, ", count:", weaponPartNeedCount[i]));
				}
			}
		}
		if (weaponPartInfo.rareness == WeaponPartRareness.Rare && flag)
		{
			for (int j = (int)iWeaponPartID; j < dropChanceArrayRare.Length; j++)
			{
				dropChanceArrayRare[j] -= 1f / weaponPartInfo.costDiamond;
				if (dropChanceArrayRare[j] < 0f)
				{
					Debug.LogError(string.Concat("error drop chance:", dropChanceArrayRare[j], " - ", (WeaponPartID)j, ", count:", weaponPartNeedCount[j]));
				}
			}
		}
		if (weaponPartInfo.rareness != WeaponPartRareness.Legendary || !flag)
		{
			return;
		}
		for (int k = (int)iWeaponPartID; k < dropChanceArrayLegendary.Length; k++)
		{
			dropChanceArrayLegendary[k] -= 1f / weaponPartInfo.costDiamond;
			if (dropChanceArrayLegendary[k] < 0f)
			{
				dropChanceArrayLegendary[k] = 0f;
				Debug.LogError(string.Concat("error drop chance:", dropChanceArrayLegendary[k], " - ", (WeaponPartID)k, ", count:", weaponPartNeedCount[k]));
			}
		}
	}

	public void PrintWeaponPartNeedCount()
	{
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append("Weapon part need count:\n");
		for (int i = 0; i < dropChanceArray.Length; i++)
		{
			stringBuilder.Append(string.Concat((WeaponPartID)i, "(", weaponPartNeedCount[i], ")\t"));
		}
		MonoBehaviour.print(stringBuilder);
	}

	public void PrintDropChanceArray(bool iNormalize, bool isIncremental)
	{
		if (iNormalize)
		{
			if (isIncremental)
			{
				StringBuilder stringBuilder = new StringBuilder();
				stringBuilder.Append("Drop chance array:\n");
				float num = dropChanceArray[dropChanceArray.Length - 1];
				float[] array = new float[dropChanceArray.Length];
				for (int i = 0; i < dropChanceArray.Length; i++)
				{
					array[i] = 100f * dropChanceArray[i] / num;
				}
				for (int j = 0; j < dropChanceArray.Length; j++)
				{
					if (j == 0)
					{
						stringBuilder.Append(string.Concat((WeaponPartID)j, "(", array[j].ToString("n2"), "%)\t"));
					}
					else
					{
						stringBuilder.Append(string.Concat((WeaponPartID)j, "(", (array[j] - array[j - 1]).ToString("n2"), "%)\t"));
					}
				}
				MonoBehaviour.print(stringBuilder);
			}
			else
			{
				StringBuilder stringBuilder2 = new StringBuilder();
				float num2 = 0f;
				float[] array2 = new float[dropChanceArray.Length];
				stringBuilder2.Append("Drop chance array:\n");
				for (int k = 0; k < dropChanceArray.Length; k++)
				{
					num2 += dropChanceArray[k];
				}
				for (int l = 0; l < dropChanceArray.Length; l++)
				{
					array2[l] = 100f * dropChanceArray[l] / num2;
				}
				for (int m = 0; m < dropChanceArray.Length; m++)
				{
					stringBuilder2.Append(string.Concat((WeaponPartID)m, "(", array2[m].ToString("n2"), "%)\t"));
				}
				MonoBehaviour.print(stringBuilder2);
			}
		}
		else
		{
			StringBuilder stringBuilder3 = new StringBuilder();
			stringBuilder3.Append("Drop chance array normalized:");
			for (int n = 0; n < dropChanceArray.Length; n++)
			{
				stringBuilder3.Append(string.Concat((WeaponPartID)n, "(", dropChanceArray[n], "),"));
			}
			MonoBehaviour.print(stringBuilder3);
		}
	}

	public WeaponPartID PickBossDroppedWeaponPart()
	{
		WeaponPartID weaponPartID = WeaponPartID.None;
		int num = 0;
		while (weaponPartID == WeaponPartID.None)
		{
			weaponPartID = (WeaponPartID)GHTool.GetRandomIndexFromIncrementalArray(dropChanceArray);
			if (GetWeaponPartInfo(weaponPartID).isPirateOnly && num < 30)
			{
				weaponPartID = WeaponPartID.None;
			}
			num++;
		}
		return weaponPartID;
	}

	public WeaponPartID PickChestGameWeaponPart()
	{
		return (WeaponPartID)GHTool.GetRandomIndexFromIncrementalArray(dropChanceArray);
	}

	public WeaponPartID PickChestGameWeaponPart(WeaponPartRareness iWeaponPartRareness)
	{
		WeaponPartID weaponPartID = WeaponPartID.Wood;
		switch (iWeaponPartRareness)
		{
		case WeaponPartRareness.Legendary:
			if (dropChanceArrayLegendary[dropChanceArrayLegendary.Length - 1] <= 0f)
			{
				Debug.LogWarning("GH:No more legendary parts, picking rare part");
				return PickChestGameWeaponPart(WeaponPartRareness.Rare);
			}
			return (WeaponPartID)GHTool.GetRandomIndexFromIncrementalArray(dropChanceArrayLegendary);
		case WeaponPartRareness.Rare:
			if (dropChanceArrayRare[dropChanceArrayRare.Length - 1] <= 0f)
			{
				Debug.LogWarning("GH:No more rare parts, picking common part");
				return PickChestGameWeaponPart();
			}
			return (WeaponPartID)GHTool.GetRandomIndexFromIncrementalArray(dropChanceArrayRare);
		default:
			return PickChestGameWeaponPart();
		}
	}

	public void ShowNeedMoreCoinsPanel(float iAmountNeeded, IAPConvertType iIAPConvertType, string iConvertNote)
	{
		IAPItem iAPItem = IAPItem.Coins1;
		int num = 0;
		if (iAmountNeeded <= (float)serverVars.coins1Amount)
		{
			iAPItem = IAPItem.Coins1;
			num = serverVars.coins1Amount;
		}
		else if (iAmountNeeded <= (float)serverVars.coins2Amount)
		{
			iAPItem = IAPItem.Coins2;
			num = serverVars.coins2Amount;
		}
		else if (iAmountNeeded <= (float)serverVars.coins3Amount)
		{
			iAPItem = IAPItem.Coins3;
			num = serverVars.coins3Amount;
		}
		else if (iAmountNeeded <= (float)serverVars.coins4Amount)
		{
			iAPItem = IAPItem.Coins4;
			num = serverVars.coins4Amount;
		}
		else if (iAmountNeeded <= (float)serverVars.coins5Amount)
		{
			iAPItem = IAPItem.Coins5;
			num = serverVars.coins5Amount;
		}
		else
		{
			iAPItem = IAPItem.Coins6;
			num = serverVars.coins6Amount;
		}
		float value = UnityEngine.Random.value;
		IAPItem iAPItem2 = IAPItem.Coins4;
		if (value < 0.35f)
		{
			iAPItem2 = IAPItem.Coins5;
		}
		else if (value < 0.65f)
		{
			iAPItem2 = IAPItem.Coins6;
		}
		string iValueReward = iAPHandler.GetIAPRewardAmount(iAPItem2).ToString();
		string iDescription = string.Empty;
		if (language == Language.English || language == Language.ChineseTrad || language == Language.ChineseSimp)
		{
			iDescription = Localization.GetLocalizedString(121) + Mathf.CeilToInt(iAmountNeeded) + Localization.GetLocalizedString(59);
		}
		FundingPanelScript fundingPanelScript = null;
		fundingPanelScript = ((!instance.playerInfo.IsACheapPlayer() || !(UnityEngine.Random.value <= 0.5f)) ? GHTool.CreateFundingPanel(null, ShowNeedMoreCoinsPanelCheapAction, ShowNeedMoreCoinsPanelValueAction, Localization.GetLocalizedString(58), iDescription, "coin", Localization.GetLocalizedString(109), Localization.GetLocalizedString(60), iAPHandler.GetIAPFormattedPrice(iAPItem), num.ToString(), Localization.GetLocalizedString(61), iAPHandler.GetIAPFormattedPrice(iAPItem2), iValueReward, iAPItem, iAPItem2, ShowAds: false) : GHTool.CreateFundingPanel(null, ShowNeedMoreCoinsPanelCheapAction, ShowNeedMoreCoinsPanelCheapAction, Localization.GetLocalizedString(58), iDescription, "coin", Localization.GetLocalizedString(109), Localization.GetLocalizedString(60), iAPHandler.GetIAPFormattedPrice(iAPItem), num.ToString(), Localization.GetLocalizedString(60), iAPHandler.GetIAPFormattedPrice(iAPItem), num.ToString(), iAPItem, iAPItem, ShowAds: true));
		fundingPanelScript.iAPConvertNote = iConvertNote;
		fundingPanelScript.iAPConvertType = iIAPConvertType;
		GHTool.PlaySound(Sound.soundButtonClick);
	}

	private void ShowNeedMoreCoinsPanelCheapAction(FundingPanelScript iPanelScript)
	{
		MonoBehaviour.print("Buying cheap coin deal");
		iAPHandler.PurchaseIAP(iPanelScript.cheapPackage, iPanelScript.iAPConvertType, iPanelScript.iAPConvertNote);
	}

	private void ShowNeedMoreCoinsPanelValueAction(FundingPanelScript iPanelScript)
	{
		MonoBehaviour.print("Buying value coin deal");
		iAPHandler.PurchaseIAP(iPanelScript.valuePackage, iPanelScript.iAPConvertType, iPanelScript.iAPConvertNote);
	}

	public void ShowNeedMoreDiamondsPanel(float iAmountNeeded, IAPConvertType iIAPConvertType, string iConvertNote)
	{
		IAPItem iAPItem = IAPItem.Diamonds1;
		int num = 0;
		if (iAmountNeeded <= (float)serverVars.diamonds1Amount)
		{
			iAPItem = IAPItem.Diamonds1;
			num = serverVars.diamonds1Amount;
		}
		else if (iAmountNeeded <= (float)serverVars.diamonds2Amount)
		{
			iAPItem = IAPItem.Diamonds2;
			num = serverVars.diamonds2Amount;
		}
		else if (iAmountNeeded <= (float)serverVars.diamonds3Amount)
		{
			iAPItem = IAPItem.Diamonds3;
			num = serverVars.diamonds3Amount;
		}
		else if (iAmountNeeded <= (float)serverVars.diamonds4Amount)
		{
			iAPItem = IAPItem.Diamonds4;
			num = serverVars.diamonds4Amount;
		}
		else if (iAmountNeeded <= (float)serverVars.diamonds5Amount)
		{
			iAPItem = IAPItem.Diamonds5;
			num = serverVars.diamonds5Amount;
		}
		else
		{
			iAPItem = IAPItem.Diamonds6;
			num = serverVars.diamonds6Amount;
		}
		float value = UnityEngine.Random.value;
		IAPItem iAPItem2 = IAPItem.Diamonds4;
		if (value < 0.36f)
		{
			iAPItem2 = IAPItem.Diamonds5;
		}
		else if (value < 0.65f)
		{
			iAPItem2 = IAPItem.Diamonds6;
		}
		string iValueReward = iAPHandler.GetIAPRewardAmount(iAPItem2).ToString();
		string iDescription = string.Empty;
		if (language == Language.English || language == Language.ChineseTrad || language == Language.ChineseSimp)
		{
			iDescription = Localization.GetLocalizedString(121) + Mathf.CeilToInt(iAmountNeeded) + Localization.GetLocalizedString(59);
		}
		FundingPanelScript fundingPanelScript = null;
		fundingPanelScript = ((!instance.playerInfo.IsACheapPlayer() || !(UnityEngine.Random.value <= 0.5f)) ? GHTool.CreateFundingPanel(null, ShowNeedMoreDiamondsPanelCheapAction, ShowNeedMoreDiamondsPanelValueAction, Localization.GetLocalizedString(62), iDescription, "diamond", Localization.GetLocalizedString(109), Localization.GetLocalizedString(60), iAPHandler.GetIAPFormattedPrice(iAPItem), num.ToString(), Localization.GetLocalizedString(61), iAPHandler.GetIAPFormattedPrice(iAPItem2), iValueReward, iAPItem, iAPItem2, ShowAds: false) : GHTool.CreateFundingPanel(null, ShowNeedMoreDiamondsPanelCheapAction, ShowNeedMoreDiamondsPanelCheapAction, Localization.GetLocalizedString(62), iDescription, "diamond", Localization.GetLocalizedString(109), Localization.GetLocalizedString(60), iAPHandler.GetIAPFormattedPrice(iAPItem), num.ToString(), Localization.GetLocalizedString(60), iAPHandler.GetIAPFormattedPrice(iAPItem), num.ToString(), iAPItem, iAPItem, ShowAds: true));
		fundingPanelScript.iAPConvertType = iIAPConvertType;
		fundingPanelScript.iAPConvertNote = iConvertNote;
		GHTool.PlaySound(Sound.soundButtonClick);
	}

	private void ShowNeedMoreDiamondsPanelCheapAction(FundingPanelScript iPanelScript)
	{
		MonoBehaviour.print("Buying cheap diamond deal");
		iAPHandler.PurchaseIAP(iPanelScript.cheapPackage, iPanelScript.iAPConvertType, iPanelScript.iAPConvertNote);
	}

	private void ShowNeedMoreDiamondsPanelValueAction(FundingPanelScript iPanelScript)
	{
		MonoBehaviour.print("Buying value diamond deal");
		iAPHandler.PurchaseIAP(iPanelScript.valuePackage, iPanelScript.iAPConvertType, iPanelScript.iAPConvertNote);
	}

	private void BossDeathHandler(bool iIsDramaticKill, BossID iBossID, WeaponID iWeaponID, BodyPart iBodyPart)
	{
		UpdateTotalGameTime();
		IncrementDieCount(iBossID);
		sessionKillCount++;
		if (!iIsDramaticKill || playerInfo.IsHacker())
		{
			StartCoroutine(adsHandler.ShowBossDeathAdsEnum());
		}
		DropBossDeathItem();
		if (serverHandler.serverVarsLoaded && !promotionChecked)
		{
			ServerVars serverVars = instance.serverVars;
			DateTime dateTime = instance.GetCurrentDateTime().ToLocalTime();
			if (instance.playerInfo.lastPromotionCollectedDateTime < serverVars.promotionStartTime && serverVars.promotionStartTime < dateTime && dateTime < serverVars.promotionEndTime)
			{
				promotionChecked = true;
				StartCoroutine(RewardPromotionSoon(dateTime, serverVars.promotionEndTime, serverVars.promotionBonusCoins, serverVars.promotionBonusDiamonds, serverVars.promotionBonusHearts));
			}
		}
	}

	private IEnumerator RewardPromotionSoon(DateTime iCurrentTime, DateTime iLastDay, int iCoins, int iDiamonds, int iHearts)
	{
		yield return new WaitForSeconds(1f);
		playerInfo.SetLastPromotionCollectedDateTime(iCurrentTime);
		adsHandler.RewardPromotionPackage(iCoins, iDiamonds, iHearts, iLastDay);
	}
}
