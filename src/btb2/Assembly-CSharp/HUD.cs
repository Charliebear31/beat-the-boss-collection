using System;
using System.Collections;
using UnityEngine;

public class HUD : MonoBehaviour
{
	private static bool isMenuOpen = false;

	private static bool isShowingWorkshop;

	private static Vector3 OFF_SCREEN = GHConst.POS_OFF_SCREEN;

	public static Vector3 OPEN_BUTTON_IN_POS = new Vector3(1.57f, 0.84f, 0.1f);

	public static Vector3 OPEN_BUTTON_OUT_POS = new Vector3(100.57f, 0.84f, 0.1f);

	private Vector3 MAIN_MENU_IN_POS = new Vector3(1.099f, 0f, 0f);

	private Vector3 MAIN_MENU_OUT_POS = new Vector3(4f, 0f, 0f);

	private Vector3 CLOSE_BUTTON_IN_POS = new Vector3(-0.692f, 0f, 0.5f);

	private Vector3 CLOSE_BUTTON_OUT_POS = new Vector3(-0.692f, 4f, 0.5f);

	private Vector3 CLOSE_BUTTON_SCALE = new Vector3(1f, 1f, 1f);

	private Vector3 HEART_BUTTON_IN_POS = new Vector3(-1.313f, 0.834f, -0.4f);

	private Vector3 HEART_BUTTON_OUT_POS = new Vector3(-1.313f, 1.4f, -0.4f);

	private Vector3 OPTION_BUTTON_IN_POS = new Vector3(-1.03f, 0.834f, -0.4f);

	private Vector3 OPTION_BUTTON_OUT_POS = new Vector3(-1.03f, 1.4f, -0.4f);

	private Vector3 OBJECTIVE_BUTTON_IN_POS = new Vector3(-1.6f, 0.834f, -0.4f);

	private Vector3 OBJECTIVE_EX_MARK_POS = new Vector3(-1.53f, 0.91f, -0.42f);

	private Vector3 RANDOM_WEAPON_BUTTON_IN_POS = new Vector3(-1.313f, 0.834f, -0.3f);

	private Vector3 RANDOM_WEAPON_BUTTON_OUT_POS = new Vector3(-1.313f, 1.4f, -0.3f);

	private Vector3 SWAP_WEAPON_BUTTON_IN_POS = new Vector3(-1.313f, 0.834f, -0.4f);

	private Vector3 SWAP_WEAPON_BUTTON_OUT_POS = new Vector3(-1.313f, 1.4f, -0.4f);

	private Vector3 COIN_HIDE_POS = new Vector3(1.2f, 1.4f, -0.4f);

	private Vector3 COIN_IN_POS = new Vector3(0.213f, 0.853f, -0.4f);

	private Vector3 COIN_OUT_POS = new Vector3(1.2f, 0.853f, -0.4f);

	private Vector3 DIAMOND_IN_POS = new Vector3(0.214f, 0.683f, -0.4f);

	private Vector3 DIAMOND_FLY_IN_POS = new Vector3(1.2f, 0.683f, -0.4f);

	private Vector3 DIAMOND_OUT_POS = new Vector3(3.1f, 0.683f, -0.4f);

	private Vector3 MULTIPLIER_BAR_IN_POS = new Vector3(-1.35f, 0.634f, -0.4f);

	private Vector3 MULTIPLIER_BAR_OUT_POS = new Vector3(-5.03f, 0.634f, -0.4f);

	private Vector3 IN_GAME_FREE_REWARD_BUTTON_IN_POS = new Vector3(0f, 0.86f, -0.4f);

	private Vector3 IN_GAME_FREE_REWARD_BUTTON_OUT_POS = new Vector3(0f, 2f, -0.4f);

	private Vector3 MAP_IN_POS = new Vector3(0f, 3.111f, -5f);

	private Vector3 OBJECTIVE_PANEL_IN_POS = new Vector3(0f, 0f, -2f);

	private Vector3 OBJECTIVE_PANEL_OUT_POS = OFF_SCREEN;

	private Vector3 OPTION_PANEL_IN_POS = new Vector3(0f, 0f, -3f);

	private Vector3 TAB_PANEL_IN_POS = new Vector3(0f, 0f, 0f);

	private Vector3 TAB_PANEL_OUT_POS = OFF_SCREEN;

	private Vector3 SCROLL_LIST_IN_POS = new Vector3(0f, -0.135f, 0f);

	private Vector3 SCROLL_LIST_OUT_POS = OFF_SCREEN;

	private Vector3 MAP_BUTTON_IN_POS = new Vector3(-0.875f, 0.4f, -1.2f);

	private Vector3 PLAYER_RANK_BAR_POS = new Vector3(0f, 0f, 0f);

	private Vector3 HUD_RESET_BUTTON_POS = new Vector3(-0.57f, -0.91f, -1.2f);

	private Vector3 HUD_UPGRADE_BUTTON_POS = new Vector3(0.578f, -0.91f, -1.2f);

	private Vector3 HUD_SIDE_LEFT_POS = new Vector3(-0.639f, -0.13f, -1f);

	private Vector3 HUD_SIDE_RIGHT_POS = new Vector3(0.652f, -0.13f, -1f);

	private Vector3 HUD_BOTTOM_POS = new Vector3(0.005f, -0.907f, -1f);

	private Vector3 HUD_CENTER_POS = new Vector3(0f, -0.149f, 0.5f);

	private Vector3 HUD_CENTER_SCALE = new Vector3(1f, 4f, 1f);

	private Vector3 HUD_SIDE_LEFT_SCALE = new Vector3(1f, 1f, 1f);

	private Vector3 HUD_SIDE_RIGHT_SCALE = new Vector3(1f, 1f, 1f);

	private Vector3 HUD_STATS_BAR_BG_POS = OFF_SCREEN;

	private Color COLOR_BROWN = new Color(0.4f, 0.23f, 0.15f, 1f);

	private Color COLOR_REGULAR = new Color(1f, 1f, 1f, 1f);

	private Color COLOR_INVISIBLE = new Color(1f, 1f, 1f, 0f);

	private static float MIN_COIN_ANIMATION = 4f;

	private static float TOTAL_ANIMATION_TIME = 0.2f;

	private static float DELAY_PER_INCREMENT = 0.02f;

	private static float TOTAL_INCREMENTS = TOTAL_ANIMATION_TIME / DELAY_PER_INCREMENT;

	public GameObject prefabConfirmationPanel;

	public GameObject prefabAlertPanel;

	public GameObject prefabBattleRunAdPanel;

	public GameObject prefabFundingPanel;

	public GameObject prefabCheckBoxPanel;

	public GameObject prefabDimScreen;

	public GameObject prefabMap;

	public GameObject prefabWorkshopPanel;

	public GameObject prefabPowerUpPanel;

	public GameObject prefabWeaponMenuItem;

	public GameObject prefabBossMenuItem;

	public GameObject prefabBossMenuBanner;

	public GameObject prefabLevelUpPanel;

	public GameObject prefabOptionPanel;

	public GameObject prefabStoreItemHot;

	public GameObject prefabStoreItemBoss;

	public GameObject mainMenuPanel;

	public tk2dButton openMenuButton;

	public tk2dButton closeMenuButton;

	public tk2dButton heartMenuButton;

	public tk2dButton objectiveMenuButton;

	public tk2dButton optionButton;

	public tk2dButton randomWeaponButton;

	public tk2dSprite randomWeaponIcon;

	public tk2dButton swapWeaponButton;

	public tk2dButton resetButton;

	public tk2dButton upgradeWeaponButton;

	public tk2dButton mapButton;

	public tk2dSprite mapButtonBackground;

	public GameObject hitBossBox;

	public GameObject hitBossBoxJoint;

	public GameObject hudSideLeft;

	public GameObject hudSideRight;

	public GameObject hudBottom;

	public GameObject hudCenter;

	public GameObject statsBarBG;

	public GameObject multiplierBar;

	public Transform blackBarTop;

	public Transform blackBarBottom;

	public Transform blackBarLeft;

	public Transform blackBarRight;

	public tk2dButton coinButton;

	public SpriteText coinText;

	public SpriteText diamondText;

	public SpriteText heartText;

	public tk2dButton heartBuyingButton;

	public SpriteText heartBuyingButtonHeartText;

	public SpriteText heartBuyingButtonDiamondText;

	public GameObject playerRankGO;

	public SpriteText rankText;

	public SpriteText levelText;

	public tk2dSprite XPBar;

	private HUDTab currentHUDTab;

	public tk2dButton weaponTab;

	public tk2dButton bossTab;

	public tk2dButton storeTab;

	public tk2dSprite tabButtonHighlight;

	public SpriteText weaponTabLabel;

	public SpriteText bossTabLabel;

	public SpriteText storeTabLabel;

	public GameObject weaponPanel;

	public GameObject storePanel;

	public GameObject bossPanel;

	private WeaponCategory currentWeaponCategory;

	public tk2dButton[] weaponCategoryButton = new tk2dButton[GHConst.WEAPON_CATEGORY_COUNT];

	public UIScrollList[] weaponScrollList = new UIScrollList[GHConst.WEAPON_CATEGORY_COUNT];

	private WeaponMenuItemScript[] weaponMenuItems = new WeaponMenuItemScript[GHConst.WEAPON_ID_COUNT];

	private bool isInUpgradeMode;

	private StoreCategory currentStoreCategory;

	public UIScrollList bankScrollList;

	public BankMenuItemScript[] bankMenuItems = new BankMenuItemScript[GHConst.BANK_ITEM_ID_COUNT];

	public UIScrollList bossScrollList;

	public tk2dSprite infoStageThumb;

	public SpriteText infoStageName;

	private BossMenuItemScript[] bossMenuItems = new BossMenuItemScript[GHConst.BOSS_ID_COUNT];

	public GameObject objectivePanel;

	public tk2dSprite objectiveMenuExMark;

	public GameObject[] fnKillCounters;

	private int showNextCounter;

	public tk2dButton workshopMenuButton;

	public SpriteText workshopLabel;

	private WorkshopHandler workshopHandler;

	private IAPPromotionPanelScript iAPPromotionPanel;

	public tk2dButton inGameFreeRewardButton;

	public tk2dSprite inGameFreeRewardIcon;

	public SpriteText inGameFreeRewardLabel;

	public SpriteText inGameFreeRewardAmount;

	private bool isIGFRShowing;

	public GameObject blockTouchBox;

	private GameObject bossContainer;

	public bool showingBanner;

	public GameObject bannerGO { get; private set; }

	public int KillCounter { get; private set; }

	private void Awake()
	{
		GHTool.InitPanels(prefabConfirmationPanel, prefabAlertPanel, prefabBattleRunAdPanel, prefabFundingPanel, base.gameObject, prefabCheckBoxPanel);
		weaponTab.ButtonPressedEvent += TabButtonHandler;
		storeTab.ButtonPressedEvent += TabButtonHandler;
		bossTab.ButtonPressedEvent += TabButtonHandler;
		weaponCategoryButton[0].ButtonPressedEvent += WeaponCategoryButtonHandler;
		weaponCategoryButton[2].ButtonPressedEvent += WeaponCategoryButtonHandler;
		weaponCategoryButton[3].ButtonPressedEvent += WeaponCategoryButtonHandler;
		weaponCategoryButton[1].ButtonPressedEvent += WeaponCategoryButtonHandler;
		weaponCategoryButton[4].ButtonPressedEvent += WeaponCategoryButtonHandler;
		coinButton.ButtonDownEvent += TouchCoinIconHandler;
		mapButton.ButtonPressedEvent += MapButtonHandler;
		mapButton.viewCamera = PlayScene.instance.HUDCamera;
		openMenuButton.ButtonPressedEvent += OpenMenuButtonHandler;
		closeMenuButton.ButtonPressedEvent += CloseMenuButtonHandler;
		heartMenuButton.ButtonPressedEvent += HeartMenuButtonHandler;
		objectiveMenuButton.ButtonPressedEvent += ObjectiveMenuButtonButtonHandler;
		optionButton.ButtonPressedEvent += OptionButtonHandler;
		randomWeaponButton.ButtonPressedEvent += RandomWeaponButtonHandler;
		swapWeaponButton.ButtonPressedEvent += SwapWeaponButtonHandler;
		upgradeWeaponButton.ButtonPressedEvent += UpgradeWeaponButtonHandler;
		resetButton.ButtonPressedEvent += ResetButtonHandler;
		heartBuyingButton.ButtonPressedEvent += HeartBuyingButtonHandler;
		workshopMenuButton.ButtonPressedEvent += WorkshopMenuButtonHandler;
		inGameFreeRewardButton.ButtonPressedEvent += InGameFreeRewardButtonHandler;
		WeaponMenuItemScript.updateCategoryIconDelegate = (WeaponMenuItemScript.UpdateCategoryIconDelegate)Delegate.Combine(WeaponMenuItemScript.updateCategoryIconDelegate, new WeaponMenuItemScript.UpdateCategoryIconDelegate(UpdateCategoryIconHandler));
		WorkshopHandler.closedWorkshopDelegate = (WorkshopHandler.ClosedWorkshopDelegate)Delegate.Combine(WorkshopHandler.closedWorkshopDelegate, new WorkshopHandler.ClosedWorkshopDelegate(ClosedWorkshopHandler));
		BossScript.bossDeathDelegate = (BossScript.BossDeathDelegate)Delegate.Combine(BossScript.bossDeathDelegate, new BossScript.BossDeathDelegate(BossDeathHandler));
		BossScript.bossWokeUpDelegate = (BossScript.BossWokeUpDelegate)Delegate.Combine(BossScript.bossWokeUpDelegate, new BossScript.BossWokeUpDelegate(BossWokeUpHandler));
		BossScript.fnKillCountDelegate = (BossScript.FNKillCountDelegate)Delegate.Combine(BossScript.fnKillCountDelegate, new BossScript.FNKillCountDelegate(ShowNextFnKillCounter));
		BossScript.fnCountDownDelegate = (BossScript.FNCountDownDelegate)Delegate.Combine(BossScript.fnCountDownDelegate, new BossScript.FNCountDownDelegate(StartFnCountDown));
		BossInfo.bossUnlockedDelegate = (BossInfo.BossUnlockedDelegate)Delegate.Combine(BossInfo.bossUnlockedDelegate, new BossInfo.BossUnlockedDelegate(BossUnlockedHandler));
		GameModel.updateDiamondsDelegate = (GameModel.UpdateDiamondsDelegate)Delegate.Combine(GameModel.updateDiamondsDelegate, new GameModel.UpdateDiamondsDelegate(UpdateDiamondsHandler2));
		GameModel.updateHeartsDelegate = (GameModel.UpdateHeartsDelegate)Delegate.Combine(GameModel.updateHeartsDelegate, new GameModel.UpdateHeartsDelegate(UpdateHeartsHandler2));
		PlayerInfo.updateXPDelegate = (PlayerInfo.UpdateXPDelegate)Delegate.Combine(PlayerInfo.updateXPDelegate, new PlayerInfo.UpdateXPDelegate(UpdateXPHandler));
		StageHandler.stageChangedDelegate = (StageHandler.StageChangedDelegate)Delegate.Combine(StageHandler.stageChangedDelegate, new StageHandler.StageChangedDelegate(StageChangedHandler));
		ObjectiveInfo.completeObjectiveDelegate = (ObjectiveInfo.CompleteObjectiveDelegate)Delegate.Combine(ObjectiveInfo.completeObjectiveDelegate, new ObjectiveInfo.CompleteObjectiveDelegate(CompleteObjectiveHandler));
		ObjectivePanelScript.newEventInObjectivePanelDelegate = (ObjectivePanelScript.NewEventInObjectivePanelDelegate)Delegate.Combine(ObjectivePanelScript.newEventInObjectivePanelDelegate, new ObjectivePanelScript.NewEventInObjectivePanelDelegate(NewEventInObjectivePanelHandler));
		ObjectivePanelScript.closedObjectivePanelDelegate = (ObjectivePanelScript.ClosedObjectivePanelDelegate)Delegate.Combine(ObjectivePanelScript.closedObjectivePanelDelegate, new ObjectivePanelScript.ClosedObjectivePanelDelegate(ClosedObjectivePanelHandler));
		ServerHandler serverHandler = GameModel.instance.serverHandler;
		serverHandler.doneLoadingServerVarsDelegate = (ServerHandler.DoneLoadingServerVarsDelegate)Delegate.Combine(serverHandler.doneLoadingServerVarsDelegate, new ServerHandler.DoneLoadingServerVarsDelegate(DoneLoadingServerVarsHandler));
		GameModel.changedLanguageDelegate = (GameModel.ChangedLanguageDelegate)Delegate.Combine(GameModel.changedLanguageDelegate, new GameModel.ChangedLanguageDelegate(ChangedLanguageHandler));
		IAPHandler.iAPPromotionStateChangeDelegate = (IAPHandler.IAPPromotionStateChangeDelegate)Delegate.Combine(IAPHandler.iAPPromotionStateChangeDelegate, new IAPHandler.IAPPromotionStateChangeDelegate(IAPPromotionStateChangeHandler));
		Narrator.unlockedWorkshopTutorialDelegate = (Narrator.UnlockedWorkshopTutorialDelegate)Delegate.Combine(Narrator.unlockedWorkshopTutorialDelegate, new Narrator.UnlockedWorkshopTutorialDelegate(UnlockedWorkshopTutorialHandler));
		SetBlackBoxPosition();
	}

	private void Start()
	{
		InitHUDPosition();
		LoadWeaponTab();
		LoadBossTab();
		LoadStoreTab();
		isInUpgradeMode = false;
		SelectHUDTab(HUDTab.Weapon);
		SelectWeaponCategory(WeaponCategory.Office);
		if (GameModel.instance.objectiveExMarkCount > 0)
		{
			ShowObjectiveCompletedCount();
		}
		else
		{
			HideObjectiveCompletedCount();
		}
		string iNewSpriteName = "iconWeapon" + PlayScene.instance.GetCurrentWeaponID();
		GHTool.ChangeSprite(randomWeaponIcon, iNewSpriteName);
		heartBuyingButtonHeartText.Text = "x" + 15;
		heartBuyingButtonDiamondText.Text = "x" + 25;
		CloseMenu();
		bool flag = false;
		if (GameModel.isTestMode)
		{
			LoadTestButtons();
		}
		if (GameModel.instance.playerInfo.level < GHConst.LEVEL_TO_UNLOCK_OBJECTIVES)
		{
			objectiveMenuButton.gameObject.GetComponent<tk2dSprite>().color = Vector4.zero;
			objectiveMenuButton.gameObject.GetComponentInChildren<tk2dSprite>().color = Vector4.zero;
			objectiveMenuButton.gameObject.collider.enabled = false;
		}
		HideAllFnKillCounter();
	}

	private void Update()
	{
	}

	private void OnDestroy()
	{
		WorkshopHandler.closedWorkshopDelegate = (WorkshopHandler.ClosedWorkshopDelegate)Delegate.Remove(WorkshopHandler.closedWorkshopDelegate, new WorkshopHandler.ClosedWorkshopDelegate(ClosedWorkshopHandler));
		BossScript.bossDeathDelegate = (BossScript.BossDeathDelegate)Delegate.Remove(BossScript.bossDeathDelegate, new BossScript.BossDeathDelegate(BossDeathHandler));
		BossScript.bossWokeUpDelegate = (BossScript.BossWokeUpDelegate)Delegate.Remove(BossScript.bossWokeUpDelegate, new BossScript.BossWokeUpDelegate(BossWokeUpHandler));
		BossScript.fnKillCountDelegate = (BossScript.FNKillCountDelegate)Delegate.Remove(BossScript.fnKillCountDelegate, new BossScript.FNKillCountDelegate(ShowNextFnKillCounter));
		BossScript.fnCountDownDelegate = (BossScript.FNCountDownDelegate)Delegate.Remove(BossScript.fnCountDownDelegate, new BossScript.FNCountDownDelegate(StartFnCountDown));
		BossInfo.bossUnlockedDelegate = (BossInfo.BossUnlockedDelegate)Delegate.Remove(BossInfo.bossUnlockedDelegate, new BossInfo.BossUnlockedDelegate(BossUnlockedHandler));
		GameModel.updateDiamondsDelegate = (GameModel.UpdateDiamondsDelegate)Delegate.Remove(GameModel.updateDiamondsDelegate, new GameModel.UpdateDiamondsDelegate(UpdateDiamondsHandler2));
		GameModel.updateHeartsDelegate = (GameModel.UpdateHeartsDelegate)Delegate.Remove(GameModel.updateHeartsDelegate, new GameModel.UpdateHeartsDelegate(UpdateHeartsHandler2));
		PlayerInfo.updateXPDelegate = (PlayerInfo.UpdateXPDelegate)Delegate.Remove(PlayerInfo.updateXPDelegate, new PlayerInfo.UpdateXPDelegate(UpdateXPHandler));
		StageHandler.stageChangedDelegate = (StageHandler.StageChangedDelegate)Delegate.Remove(StageHandler.stageChangedDelegate, new StageHandler.StageChangedDelegate(StageChangedHandler));
		ObjectiveInfo.completeObjectiveDelegate = (ObjectiveInfo.CompleteObjectiveDelegate)Delegate.Remove(ObjectiveInfo.completeObjectiveDelegate, new ObjectiveInfo.CompleteObjectiveDelegate(CompleteObjectiveHandler));
		ObjectivePanelScript.newEventInObjectivePanelDelegate = (ObjectivePanelScript.NewEventInObjectivePanelDelegate)Delegate.Remove(ObjectivePanelScript.newEventInObjectivePanelDelegate, new ObjectivePanelScript.NewEventInObjectivePanelDelegate(NewEventInObjectivePanelHandler));
		ObjectivePanelScript.closedObjectivePanelDelegate = (ObjectivePanelScript.ClosedObjectivePanelDelegate)Delegate.Remove(ObjectivePanelScript.closedObjectivePanelDelegate, new ObjectivePanelScript.ClosedObjectivePanelDelegate(ClosedObjectivePanelHandler));
		ServerHandler serverHandler = GameModel.instance.serverHandler;
		serverHandler.doneLoadingServerVarsDelegate = (ServerHandler.DoneLoadingServerVarsDelegate)Delegate.Remove(serverHandler.doneLoadingServerVarsDelegate, new ServerHandler.DoneLoadingServerVarsDelegate(DoneLoadingServerVarsHandler));
		GameModel.changedLanguageDelegate = (GameModel.ChangedLanguageDelegate)Delegate.Remove(GameModel.changedLanguageDelegate, new GameModel.ChangedLanguageDelegate(ChangedLanguageHandler));
		workshopMenuButton.ButtonPressedEvent -= WorkshopMenuButtonHandler;
		IAPHandler.iAPPromotionStateChangeDelegate = (IAPHandler.IAPPromotionStateChangeDelegate)Delegate.Remove(IAPHandler.iAPPromotionStateChangeDelegate, new IAPHandler.IAPPromotionStateChangeDelegate(IAPPromotionStateChangeHandler));
		WeaponMenuItemScript.updateCategoryIconDelegate = (WeaponMenuItemScript.UpdateCategoryIconDelegate)Delegate.Remove(WeaponMenuItemScript.updateCategoryIconDelegate, new WeaponMenuItemScript.UpdateCategoryIconDelegate(UpdateCategoryIconHandler));
	}

	private void InitHUDPosition()
	{
		float aspect = PlayScene.instance.mainCamera.aspect;
		if (GameModel.IsAndroid() && aspect <= 1.7777778f)
		{
			MAIN_MENU_IN_POS = new Vector3(aspect - 0.68f, 0f, 0f);
			OPEN_BUTTON_IN_POS = new Vector3(aspect - 0.21f, 0.86f, -0.4f);
			OPEN_BUTTON_OUT_POS = new Vector3(100f, 0.86f, -0.4f);
			CLOSE_BUTTON_IN_POS = new Vector3(aspect - 2.45f, 0f, 0.1f);
			CLOSE_BUTTON_OUT_POS = new Vector3(aspect - 2.45f, 4f, 0.1f);
			COIN_HIDE_POS = new Vector3(aspect - 1.53f, 1.4f, -0.4f);
			COIN_IN_POS = new Vector3(aspect - 1.53f, 0.853f, -0.4f);
			COIN_OUT_POS = new Vector3(aspect - 0.58f, 0.853f, -0.4f);
			DIAMOND_IN_POS = new Vector3(aspect - 1.53f, 0.683f, -0.4f);
			DIAMOND_FLY_IN_POS = new Vector3(aspect - 0.58f, 0.683f, -0.4f);
			DIAMOND_OUT_POS = new Vector3(aspect + 1f, 0.683f, -0.4f);
			HEART_BUTTON_IN_POS = new Vector3(0.46f - aspect, 0.82f, -0.4f);
			HEART_BUTTON_OUT_POS = new Vector3(0.46f - aspect, 1.4f, -0.4f);
			OPTION_BUTTON_IN_POS = new Vector3(0.75f - aspect, 0.82f, -0.4f);
			OPTION_BUTTON_OUT_POS = new Vector3(0.75f - aspect, 1.4f, -0.4f);
			OBJECTIVE_BUTTON_IN_POS = new Vector3(0.17f - aspect, 0.82f, -0.4f);
			OBJECTIVE_EX_MARK_POS = new Vector3(0.24f - aspect, 0.91f, -0.42f);
			OBJECTIVE_PANEL_OUT_POS = OFF_SCREEN;
			OPTION_PANEL_IN_POS = new Vector3(0f, 0f, -3f);
			MAP_IN_POS = new Vector3(0f, 3.111f, -5f);
			SWAP_WEAPON_BUTTON_IN_POS = new Vector3(0.46f - aspect, 0.82f, -0.4f);
			SWAP_WEAPON_BUTTON_OUT_POS = new Vector3(0.46f - aspect, 1.4f, -0.4f);
			RANDOM_WEAPON_BUTTON_IN_POS = new Vector3(0.46f - aspect, 0.82f, -0.3f);
			RANDOM_WEAPON_BUTTON_OUT_POS = new Vector3(0.46f - aspect, 1.4f, -0.3f);
			MULTIPLIER_BAR_IN_POS = new Vector3(0.43f - aspect, 0.634f, -0.4f);
			MULTIPLIER_BAR_OUT_POS = new Vector3(-3.5f - aspect, 0.634f, -0.4f);
		}
		else if (GameModel.screenRatioHUD == ScreenRatioHUD.iPhoneNarrow)
		{
			MAIN_MENU_IN_POS = new Vector3(0.827f, 0f, 0f);
			OPEN_BUTTON_IN_POS = new Vector3(1.29f, 0.86f, -0.4f);
			OPEN_BUTTON_OUT_POS = new Vector3(100.3f, 0.86f, -0.4f);
			CLOSE_BUTTON_IN_POS = new Vector3(-0.692f, 0f, 0.1f);
			CLOSE_BUTTON_OUT_POS = new Vector3(-0.692f, 4f, 0.1f);
			COIN_HIDE_POS = new Vector3(-0.041f, 1.4f, -0.4f);
			COIN_IN_POS = new Vector3(-0.041f, 0.853f, -0.4f);
			COIN_OUT_POS = new Vector3(0.922f, 0.853f, -0.4f);
			DIAMOND_IN_POS = new Vector3(-0.041f, 0.683f, -0.4f);
			DIAMOND_FLY_IN_POS = new Vector3(0.922f, 0.683f, -0.4f);
			DIAMOND_OUT_POS = new Vector3(2.8f, 0.683f, -0.4f);
			HEART_BUTTON_IN_POS = new Vector3(-1.04f, 0.82f, -0.4f);
			HEART_BUTTON_OUT_POS = new Vector3(-1.04f, 1.4f, -0.4f);
			OPTION_BUTTON_IN_POS = new Vector3(-0.75f, 0.82f, -0.4f);
			OPTION_BUTTON_OUT_POS = new Vector3(-0.75f, 1.4f, -0.4f);
			OBJECTIVE_BUTTON_IN_POS = new Vector3(-1.33f, 0.82f, -0.4f);
			OBJECTIVE_EX_MARK_POS = new Vector3(-1.262f, 0.91f, -0.42f);
			OBJECTIVE_PANEL_OUT_POS = OFF_SCREEN;
			OPTION_PANEL_IN_POS = new Vector3(0f, 0f, -3f);
			MAP_IN_POS = new Vector3(0f, 3.111f, -5f);
			SWAP_WEAPON_BUTTON_IN_POS = new Vector3(-1.04f, 0.82f, -0.4f);
			SWAP_WEAPON_BUTTON_OUT_POS = new Vector3(-1.04f, 1.4f, -0.4f);
			RANDOM_WEAPON_BUTTON_IN_POS = new Vector3(-1.04f, 0.82f, -0.3f);
			RANDOM_WEAPON_BUTTON_OUT_POS = new Vector3(-1.04f, 1.4f, -0.3f);
			MULTIPLIER_BAR_IN_POS = new Vector3(-1.07f, 0.634f, -0.4f);
			MULTIPLIER_BAR_OUT_POS = new Vector3(-5.03f, 0.634f, -0.4f);
		}
		else if (GameModel.screenRatioHUD == ScreenRatioHUD.iPad)
		{
			MAIN_MENU_IN_POS = new Vector3(1.099f, 0.099f, 0f);
			MAIN_MENU_OUT_POS = new Vector3(4f, 0f, 0.099f);
			OPEN_BUTTON_IN_POS = new Vector3(1.57f, 1.217f, -0.4f);
			OPEN_BUTTON_OUT_POS = new Vector3(1.57f, 1.217f, -0.4f);
			CLOSE_BUTTON_IN_POS = new Vector3(-0.692f, 0f, 0.5f);
			CLOSE_BUTTON_OUT_POS = new Vector3(-0.692f, 4f, 0.5f);
			HEART_BUTTON_IN_POS = new Vector3(-1.248f, 1.19f, -0.4f);
			HEART_BUTTON_OUT_POS = new Vector3(-1.248f, 1.19f, -0.4f);
			OPTION_BUTTON_IN_POS = new Vector3(-0.938f, 1.19f, -0.4f);
			OPTION_BUTTON_OUT_POS = new Vector3(-0.938f, 1.19f, -0.4f);
			OBJECTIVE_BUTTON_IN_POS = new Vector3(-1.558f, 1.19f, -0.4f);
			OBJECTIVE_EX_MARK_POS = new Vector3(-1.485f, 1.264f, -0.42f);
			RANDOM_WEAPON_BUTTON_IN_POS = new Vector3(-0.6f, 1.19f, -0.4f);
			RANDOM_WEAPON_BUTTON_OUT_POS = new Vector3(-0.6f, 1.19f, -0.4f);
			SWAP_WEAPON_BUTTON_IN_POS = new Vector3(-0.28f, 0.834f, -0.4f);
			SWAP_WEAPON_BUTTON_OUT_POS = new Vector3(-0.28f, 1.4f, -0.4f);
			COIN_HIDE_POS = new Vector3(1.182f, 1.19f, -0.4f);
			COIN_IN_POS = new Vector3(1.182f, 1.205f, -0.4f);
			COIN_OUT_POS = new Vector3(1.182f, 1.205f, -0.4f);
			DIAMOND_IN_POS = new Vector3(0.412f, 1.205f, -0.4f);
			DIAMOND_FLY_IN_POS = new Vector3(0.412f, 1.205f, -0.4f);
			DIAMOND_OUT_POS = new Vector3(0.412f, 1.205f, -0.4f);
			OBJECTIVE_PANEL_IN_POS = new Vector3(0f, 0.33f, -2f);
			OBJECTIVE_PANEL_OUT_POS = OFF_SCREEN;
			OPTION_PANEL_IN_POS = new Vector3(0f, 0f, -3f);
			TAB_PANEL_IN_POS = new Vector3(0f, 0f, 0f);
			TAB_PANEL_OUT_POS = OFF_SCREEN;
			SCROLL_LIST_IN_POS = new Vector3(0f, -0.135f, 0f);
			SCROLL_LIST_OUT_POS = OFF_SCREEN;
			MAP_IN_POS = new Vector3(0f, 2.82f, -5f);
			MULTIPLIER_BAR_IN_POS = new Vector3(-1.35f, 0.934f, -0.4f);
			MULTIPLIER_BAR_OUT_POS = new Vector3(-5.03f, 0.934f, -0.4f);
			HUD_STATS_BAR_BG_POS = new Vector3(0f, 1.258317f, -0.36f);
			MAP_BUTTON_IN_POS = new Vector3(-0.875f, 0.715f, -1.2f);
			PLAYER_RANK_BAR_POS = new Vector3(0f, -0.43f, 0f);
			HUD_RESET_BUTTON_POS = new Vector3(-0.57f, -1.34f, -1.2f);
			HUD_UPGRADE_BUTTON_POS = new Vector3(0.578f, -1.34f, -1.2f);
			HUD_SIDE_LEFT_POS = new Vector3(-0.639f, -0.346f, -1f);
			HUD_SIDE_RIGHT_POS = new Vector3(0.652f, -0.346f, -1f);
			HUD_BOTTOM_POS = new Vector3(0.005f, -1.34f, -1.01f);
			HUD_CENTER_POS = new Vector3(0f, -0.364f, 0.5f);
			HUD_CENTER_SCALE = new Vector3(1f, 1.3f, 1f);
			HUD_SIDE_LEFT_SCALE = new Vector3(1f, 1.323f, 1f);
			HUD_SIDE_RIGHT_SCALE = new Vector3(1f, 1.323f, 1f);
			CLOSE_BUTTON_SCALE = new Vector3(1f, 1.333f, 1f);
		}
		coinText.transform.localPosition = COIN_IN_POS;
		diamondText.transform.localPosition = DIAMOND_OUT_POS;
		mainMenuPanel.transform.localPosition = MAIN_MENU_IN_POS;
		openMenuButton.transform.localPosition = OPEN_BUTTON_IN_POS;
		closeMenuButton.transform.localPosition = CLOSE_BUTTON_OUT_POS;
		heartMenuButton.transform.localPosition = HEART_BUTTON_OUT_POS;
		optionButton.transform.localPosition = OPTION_BUTTON_OUT_POS;
		randomWeaponButton.transform.localPosition = RANDOM_WEAPON_BUTTON_OUT_POS;
		swapWeaponButton.transform.localPosition = SWAP_WEAPON_BUTTON_OUT_POS;
		objectiveMenuButton.transform.localPosition = OBJECTIVE_BUTTON_IN_POS;
		objectiveMenuExMark.transform.localPosition = OBJECTIVE_EX_MARK_POS;
		objectivePanel.transform.localPosition = OBJECTIVE_PANEL_OUT_POS;
		mapButton.transform.localPosition = MAP_BUTTON_IN_POS;
		closeMenuButton.transform.localScale = CLOSE_BUTTON_SCALE;
		playerRankGO.transform.localPosition = PLAYER_RANK_BAR_POS;
		resetButton.transform.localPosition = HUD_RESET_BUTTON_POS;
		upgradeWeaponButton.transform.localPosition = HUD_UPGRADE_BUTTON_POS;
		hudSideLeft.transform.localPosition = HUD_SIDE_LEFT_POS;
		hudSideRight.transform.localPosition = HUD_SIDE_RIGHT_POS;
		hudBottom.transform.localPosition = HUD_BOTTOM_POS;
		hudCenter.transform.localPosition = HUD_CENTER_POS;
		hudCenter.transform.localScale = HUD_CENTER_SCALE;
		hudSideLeft.transform.localScale = HUD_SIDE_LEFT_SCALE;
		hudSideRight.transform.localScale = HUD_SIDE_RIGHT_SCALE;
		statsBarBG.transform.localPosition = HUD_STATS_BAR_BG_POS;
		multiplierBar.transform.localPosition = MULTIPLIER_BAR_OUT_POS;
	}

	private void SetBlackBoxPosition()
	{
		if (GameModel.IsAndroid())
		{
			blackBarLeft.localPosition = new Vector3(-5.53f, 0f, 0f);
			blackBarRight.localPosition = new Vector3(5.53f, 0f, 0f);
			blackBarTop.localPosition = new Vector3(0f, 4.748f, 0f);
			blackBarBottom.localPosition = new Vector3(0f, -4.748f, 0f);
		}
	}

	private void BlockTouchForTime(float time)
	{
		if (blockTouchBox == null)
		{
			Debug.LogError("HUD Touch Blocker is null");
		}
		else
		{
			StartCoroutine(blockThenEnableTouch(time));
		}
	}

	private IEnumerator blockThenEnableTouch(float time)
	{
		blockTouchBox.collider.enabled = true;
		yield return new WaitForSeconds(time);
		blockTouchBox.collider.enabled = false;
	}

	public void BlockTouch(bool enabled)
	{
		blockTouchBox.collider.enabled = enabled;
	}

	private void OpenMenu()
	{
		isMenuOpen = true;
		EnableHitBox();
		GHTool.MoveTo(mainMenuPanel, MAIN_MENU_IN_POS, 0.3f, 0f, EZAnimation.EASING_TYPE.Spring, null, null);
		GHTool.MoveTo(coinText.gameObject, COIN_IN_POS, 0.3f, 0f, EZAnimation.EASING_TYPE.Spring, null, null);
		GHTool.MoveTo(diamondText.gameObject, DIAMOND_IN_POS, 0.3f, 0f, EZAnimation.EASING_TYPE.Spring, null, null);
		closeMenuButton.transform.localPosition = CLOSE_BUTTON_IN_POS;
		ShowOptionButton();
		ShowMultiplierBar();
		ShowHeartButton();
		HideRandomWeaponButton();
		HideSwapWeaponButton();
		StartPulsatingIconHelper();
		if (GameModel.instance.playerInfo.level < GHConst.LEVEL_TO_UNLOCK_MAP)
		{
			mapButton.enabled = false;
			mapButton.gameObject.GetComponent<tk2dSprite>().color = Vector4.zero;
			mapButtonBackground.color = Vector4.zero;
		}
		else
		{
			mapButton.enabled = true;
			mapButton.gameObject.GetComponent<tk2dSprite>().color = Color.white;
			mapButtonBackground.color = Color.white;
		}
		if (GameModel.instance.narrator.hasStartedWorkshopTutorial)
		{
			SelectWeaponCategory(WeaponCategory.Office);
			GameModel.instance.narrator.hasStartedWorkshopTutorial = false;
		}
		UpdateIAPPromotionPanelPos(iWithAnimation: true);
	}

	public void CloseMenu()
	{
		isMenuOpen = false;
		DisableHitBox();
		StartPulsatingIconHelper();
		GHTool.MoveTo(mainMenuPanel, MAIN_MENU_OUT_POS, 0.35f, 0f, EZAnimation.EASING_TYPE.Spring, null, null);
		GHTool.MoveTo(coinText.gameObject, COIN_OUT_POS, 0.3f, 0f, EZAnimation.EASING_TYPE.Spring, null, null);
		GHTool.MoveTo(diamondText.gameObject, DIAMOND_OUT_POS, 0.3f, 0f, EZAnimation.EASING_TYPE.Spring, null, null);
		closeMenuButton.transform.localPosition = CLOSE_BUTTON_OUT_POS;
		HideOptionButton();
		HideMultiplierBar();
		ShowRandomWeaponButton();
		ShowSwapWeaponButton();
		if (PlayScene.instance.GetCurrentBoss() != null && PlayScene.instance.GetCurrentBoss().IsBossDead())
		{
			ShowHeartButton();
		}
		else
		{
			HideHeartButton();
		}
		if (isInUpgradeMode)
		{
			ExitUpgradeMode();
		}
		UpdateIAPPromotionPanelPos(iWithAnimation: true);
		if (GameModel.instance.adsHandler != null)
		{
			if (GameModel.instance.adsHandler.needToCheckTapjoy)
			{
				GameModel.instance.adsHandler.UpdateTapjoyUserBalance();
			}
			if (GameModel.instance.adsHandler.checkFlurryCount > 0)
			{
				GameModel.instance.adsHandler.CheckFlurryRewards();
			}
		}
	}

	private void SelectHUDTab(HUDTab iHUDTab)
	{
		switch (iHUDTab)
		{
		case HUDTab.Weapon:
		{
			Vector3 localPosition3 = weaponTab.transform.localPosition;
			localPosition3.z -= 0.05f;
			tabButtonHighlight.transform.localPosition = localPosition3;
			weaponPanel.transform.localPosition = TAB_PANEL_IN_POS;
			storePanel.transform.localPosition = TAB_PANEL_OUT_POS;
			bossPanel.transform.localPosition = TAB_PANEL_OUT_POS;
			weaponTabLabel.Color = COLOR_REGULAR;
			bossTabLabel.Color = COLOR_BROWN;
			storeTabLabel.Color = COLOR_BROWN;
			break;
		}
		case HUDTab.Boss:
		{
			Vector3 localPosition2 = bossTab.transform.localPosition;
			localPosition2.z -= 0.05f;
			tabButtonHighlight.transform.localPosition = localPosition2;
			weaponPanel.transform.localPosition = TAB_PANEL_OUT_POS;
			storePanel.transform.localPosition = TAB_PANEL_OUT_POS;
			bossPanel.transform.localPosition = TAB_PANEL_IN_POS;
			weaponTabLabel.Color = COLOR_BROWN;
			bossTabLabel.Color = COLOR_REGULAR;
			storeTabLabel.Color = COLOR_BROWN;
			break;
		}
		case HUDTab.Store:
		{
			Vector3 localPosition = storeTab.transform.localPosition;
			localPosition.z -= 0.05f;
			tabButtonHighlight.transform.localPosition = localPosition;
			weaponPanel.transform.localPosition = TAB_PANEL_OUT_POS;
			storePanel.transform.localPosition = TAB_PANEL_IN_POS;
			bossPanel.transform.localPosition = TAB_PANEL_OUT_POS;
			weaponTabLabel.Color = COLOR_BROWN;
			bossTabLabel.Color = COLOR_BROWN;
			storeTabLabel.Color = COLOR_REGULAR;
			GameModel.instance.iAPHandler.StartFirstTimeIAPPromotion();
			break;
		}
		}
		currentHUDTab = iHUDTab;
		ShowOptionButton();
		ShowMultiplierBar();
		ShowHeartButton();
		UpdateIAPPromotionPanelPos(iWithAnimation: true);
	}

	private void SelectWeaponCategory(WeaponCategory iCategory)
	{
		string[] names = Enum.GetNames(typeof(WeaponCategory));
		for (int i = 0; i < names.Length; i++)
		{
			string iNewSpriteName = "hudMenuCategoryWeapon" + names[i].ToString() + "Unselected";
			GHTool.ChangeSprite(weaponCategoryButton[i].gameObject, iNewSpriteName);
			weaponScrollList[i].transform.localPosition = SCROLL_LIST_OUT_POS;
		}
		string iNewSpriteName2 = "hudMenuCategoryWeapon" + iCategory.ToString() + "Selected";
		GHTool.ChangeSprite(weaponCategoryButton[(int)iCategory].gameObject, iNewSpriteName2);
		currentWeaponCategory = iCategory;
		weaponScrollList[(int)iCategory].transform.localPosition = SCROLL_LIST_IN_POS;
	}

	private void ShowWorkshop(WeaponID iWeaponID)
	{
		GHTool.PlaySound(Sound.soundButtonClick);
		isShowingWorkshop = true;
		if (workshopHandler == null)
		{
			StartCoroutine(InstantiateWorkshop(iWeaponID));
		}
		else
		{
			workshopHandler.transform.localPosition = new Vector3(0f, 0f, -4f);
			workshopHandler.UpdateAllWeaponPartCount();
		}
		if (workshopHandler != null)
		{
			workshopHandler.ScrollToWeapon(iWeaponID);
		}
		BlockTouchForTime(0.5f);
		CloseMenu();
	}

	private IEnumerator InstantiateWorkshop(WeaponID iWeaponID)
	{
		yield return new WaitForSeconds(0.2f);
		workshopHandler = (UnityEngine.Object.Instantiate(prefabWorkshopPanel) as GameObject).GetComponent<WorkshopHandler>();
		workshopHandler.transform.parent = base.transform;
		Vector3 newPos = new Vector3(0f, 0f, -4f);
		workshopHandler.transform.localPosition = newPos;
		workshopHandler.ScrollToWeapon(iWeaponID);
	}

	public void ShowOptionButton()
	{
		GHTool.MoveTo(optionButton.gameObject, OPTION_BUTTON_IN_POS, 0.3f, 0f, EZAnimation.EASING_TYPE.Spring, null, null);
	}

	public void ShowMultiplierBar()
	{
		if (GameModel.instance.playerInfo.level >= GHConst.LEVEL_TO_BE_SHOWN_MULTIPLIER)
		{
			GHTool.MoveTo(multiplierBar, MULTIPLIER_BAR_IN_POS, 0.3f, 0f, EZAnimation.EASING_TYPE.Spring, null, null);
		}
	}

	public void ShowHeartButton()
	{
		GHTool.MoveTo(heartMenuButton.gameObject, HEART_BUTTON_IN_POS, 0.3f, 0f, EZAnimation.EASING_TYPE.Spring, null, null);
	}

	public void ShowMenuButton()
	{
		GHTool.MoveTo(openMenuButton.gameObject, OPEN_BUTTON_IN_POS, 0.3f, 0f, EZAnimation.EASING_TYPE.Spring, null, null);
	}

	public void ShowCoinText()
	{
		GHTool.MoveTo(coinText.gameObject, COIN_OUT_POS, 0.3f, 0f, EZAnimation.EASING_TYPE.Spring, null, null);
	}

	public void ShowRandomWeaponButton()
	{
		if (GameModel.instance.playerInfo.level >= GHConst.LEVEL_TO_BE_SHOWN_RANDOM_WEAPON_BUTTON)
		{
			GHTool.MoveTo(randomWeaponButton.gameObject, RANDOM_WEAPON_BUTTON_IN_POS, 0.3f, 0f, EZAnimation.EASING_TYPE.Spring, null, null);
		}
		else
		{
			randomWeaponButton.transform.localPosition = new Vector3(0f, 20f, 0f);
		}
	}

	public void NarratorUseOnlyShowRandomWeaponButton()
	{
		HideHeartButton();
		randomWeaponButton.transform.localPosition = new Vector3(RANDOM_WEAPON_BUTTON_IN_POS.x, RANDOM_WEAPON_BUTTON_IN_POS.y, HEART_BUTTON_IN_POS.z + -0.3f);
	}

	public void ShowSwapWeaponButton()
	{
		GHTool.StopAnimation(swapWeaponButton.gameObject);
		GHTool.MoveTo(swapWeaponButton.gameObject, SWAP_WEAPON_BUTTON_IN_POS, 0.3f, 0f, EZAnimation.EASING_TYPE.Spring, null, null);
	}

	public void HideOptionButton()
	{
		GHTool.StopAnimation(optionButton.gameObject);
		GHTool.MoveTo(optionButton.gameObject, OPTION_BUTTON_OUT_POS, 0.2f);
	}

	public void HideCoinText()
	{
		GHTool.StopAnimation(coinText.gameObject);
		GHTool.MoveTo(coinText.gameObject, COIN_HIDE_POS, 0.3f);
	}

	public void HideHeartButton()
	{
		GHTool.StopAnimation(heartMenuButton.gameObject);
		GHTool.MoveTo(heartMenuButton.gameObject, HEART_BUTTON_OUT_POS, 0.3f);
	}

	public void HideRandomWeaponButton()
	{
		if (GameModel.instance.playerInfo.level >= GHConst.LEVEL_TO_BE_SHOWN_RANDOM_WEAPON_BUTTON)
		{
			GHTool.StopAnimation(randomWeaponButton.gameObject);
			GHTool.MoveTo(randomWeaponButton.gameObject, RANDOM_WEAPON_BUTTON_OUT_POS, 0.3f);
		}
		else
		{
			randomWeaponButton.transform.localPosition = new Vector3(0f, 20f, 0f);
		}
	}

	public void HideMenuButton()
	{
		GHTool.StopAnimation(openMenuButton.gameObject);
		GHTool.MoveTo(openMenuButton.gameObject, OPEN_BUTTON_OUT_POS, 0.3f);
	}

	public void HideSwapWeaponButton()
	{
		GHTool.StopAnimation(swapWeaponButton.gameObject);
		GHTool.MoveTo(swapWeaponButton.gameObject, SWAP_WEAPON_BUTTON_OUT_POS, 0.3f);
	}

	private void HideMultiplierBar()
	{
		GHTool.StopAnimation(multiplierBar);
		GHTool.MoveTo(multiplierBar, MULTIPLIER_BAR_OUT_POS, 0.2f);
	}

	private void EnableHitBox()
	{
		hitBossBox.collider.enabled = true;
		Camera mainCamera = PlayScene.instance.mainCamera;
		Vector3 position = mainCamera.transform.position;
		float width = mainCamera.rect.width;
		float x = position.x + width / 2f + hitBossBox.collider.bounds.size.x / 2f + MAIN_MENU_OUT_POS.x - 1.41f;
		float y = position.y;
		hitBossBox.transform.position = new Vector3(x, y, -0.25f);
	}

	private void DisableHitBox()
	{
		hitBossBox.collider.enabled = false;
	}

	private void StartPulsatingIconHelper()
	{
		if (bankMenuItems[9] != null)
		{
			bankMenuItems[9].StartPulsateHotIcon();
		}
		if (bankMenuItems[8] != null)
		{
			bankMenuItems[8].StartPulsateHotIcon();
		}
		if (bankMenuItems[13] != null)
		{
			bankMenuItems[13].StartPulsateHotIcon();
		}
		if (bankMenuItems[12] != null)
		{
			bankMenuItems[12].StartPulsateHotIcon();
		}
		for (int i = 0; i < weaponScrollList.Length; i++)
		{
			WeaponCategory category = (WeaponCategory)i;
			WeaponInfo[] weaponList = GameModel.instance.GetWeaponList(category);
			for (int j = 0; j < weaponList.Length; j++)
			{
				if (weaponList[j].weaponID != WeaponID.FruitNinja)
				{
					weaponMenuItems[(int)weaponList[j].weaponID].StartPulsateNewWeaponIcon();
				}
			}
		}
	}

	private void StopPulsatingIconHelper()
	{
		if (bankMenuItems[9] != null)
		{
			bankMenuItems[9].StopPulsateHotIcon();
		}
		if (bankMenuItems[8] != null)
		{
			bankMenuItems[8].StopPulsateHotIcon();
		}
		if (bankMenuItems[13] != null)
		{
			bankMenuItems[13].StopPulsateHotIcon();
		}
		if (bankMenuItems[12] != null)
		{
			bankMenuItems[12].StopPulsateHotIcon();
		}
	}

	public void CheckAndShowInGameFreeRewardButton()
	{
		if (GameModel.instance.adsHandler.IfCanDoInGameFreeReward())
		{
			ShowInGameFreeRewardButton();
		}
	}

	private void ShowInGameFreeRewardButton()
	{
		if (!isIGFRShowing)
		{
			if (GameModel.instance.adsHandler.isFlurryVideoFetched || GameModel.isTestMode)
			{
				inGameFreeRewardAmount.Text = GameModel.instance.serverVars.defaultInGameFreeRewardAmount.ToString();
				GHTool.StopAnimation(inGameFreeRewardButton.gameObject);
				GHTool.MoveTo(inGameFreeRewardButton.gameObject, IN_GAME_FREE_REWARD_BUTTON_IN_POS, 0.2f);
				isIGFRShowing = true;
				GameModel.instance.adsHandler.lastIGFRShownKillCount = GameModel.instance.sessionKillCount;
				StopCoroutine("HideInGameFreeRewardButtonSoon");
				StartCoroutine("HideInGameFreeRewardButtonSoon");
			}
			else
			{
				MonoBehaviour.print("GH: No more ads to be fetched, can't show IGFR button");
			}
		}
	}

	private IEnumerator HideInGameFreeRewardButtonSoon()
	{
		yield return new WaitForSeconds(20f);
		HideInGameFreeRewardButton();
	}

	private void HideInGameFreeRewardButton()
	{
		if (isIGFRShowing)
		{
			GHTool.StopAnimation(inGameFreeRewardButton.gameObject);
			GHTool.MoveTo(inGameFreeRewardButton.gameObject, IN_GAME_FREE_REWARD_BUTTON_OUT_POS, 0.2f);
			isIGFRShowing = false;
		}
	}

	public void ChangeRandomButtonIcon(WeaponID iWeaponID)
	{
		string iNewSpriteName = "iconWeapon" + iWeaponID;
		GHTool.ChangeSprite(randomWeaponIcon, iNewSpriteName);
	}

	private void LoadWeaponTab()
	{
		GameModel instance = GameModel.instance;
		for (int i = 0; i < weaponScrollList.Length; i++)
		{
			WeaponCategory weaponCategory = (WeaponCategory)i;
			WeaponInfo[] weaponList = instance.GetWeaponList(weaponCategory);
			for (int j = 0; j < weaponList.Length; j += 2)
			{
				GameObject gameObject = new GameObject().AddComponent<UIListItemContainer>().gameObject;
				gameObject.name = "WeaponContainer" + j;
				gameObject.layer = 8;
				if (weaponList[j].weaponID != WeaponID.FruitNinja)
				{
					WeaponID weaponID = weaponList[j].weaponID;
					GameObject gameObject2 = UnityEngine.Object.Instantiate(prefabWeaponMenuItem) as GameObject;
					WeaponMenuItemScript component = gameObject2.GetComponent<WeaponMenuItemScript>();
					component.transform.parent = gameObject.transform;
					component.InitScript(weaponID, WeaponMenuItemClickedHandler);
					gameObject2.transform.localPosition = new Vector3(-0.31f, 0f, 0f);
					weaponMenuItems[(int)weaponID] = component;
				}
				if (j + 1 < weaponList.Length && weaponList[j + 1].weaponID != WeaponID.FruitNinja)
				{
					WeaponID weaponID = weaponList[j + 1].weaponID;
					GameObject gameObject3 = UnityEngine.Object.Instantiate(prefabWeaponMenuItem) as GameObject;
					WeaponMenuItemScript component2 = gameObject3.GetComponent<WeaponMenuItemScript>();
					component2.transform.parent = gameObject.transform;
					component2.InitScript(weaponID, WeaponMenuItemClickedHandler);
					gameObject3.transform.localPosition = new Vector3(0.31f, 0f, 0f);
					weaponMenuItems[(int)weaponID] = component2;
				}
				weaponScrollList[i].AddItem(gameObject);
			}
			WeaponMenuItemScript.updateCategoryIconDelegate(weaponCategory);
		}
	}

	public void ClickWeaponAction(WeaponID iWeaponID)
	{
		if (isInUpgradeMode)
		{
			UpgradeWeapon(iWeaponID);
		}
		else
		{
			SelectWeapon(iWeaponID);
		}
	}

	public void SelectWeapon(WeaponID iWeaponID)
	{
		bool flag = false;
		GameModel instance = GameModel.instance;
		WeaponInfo weaponInfo = instance.GetWeaponInfo(iWeaponID);
		switch (weaponInfo.weaponLevel)
		{
		case WeaponLevel.Locked:
			if (!weaponInfo.requiresParts)
			{
				if (instance.BuyCoinWeapon(iWeaponID))
				{
					PlayScene.instance.SelectWeapon(iWeaponID);
					PlayScene.instance.GetCurrentBoss().SayRandomBossTextWeaponBought();
					if (isInUpgradeMode)
					{
						weaponMenuItems[(int)iWeaponID].ShowUpgradeCost();
					}
				}
				else
				{
					instance.ShowNeedMoreCoinsPanel(weaponInfo.costCoin - instance.playerInfo.coins, IAPConvertType.WeaopnBuy, iWeaponID.ToString());
					PlayScene.instance.GetCurrentBoss().PlayNeedCashAction();
					GHTool.PlaySound(Sound.soundFail);
				}
			}
			else if (GameModel.instance.playerInfo.workshopUnlocked)
			{
				if (!isShowingWorkshop)
				{
					ShowWorkshop(iWeaponID);
				}
				GHTool.PlaySound(Sound.soundButtonClick);
			}
			else
			{
				GHTool.PlaySound(Sound.soundFail);
				GHTool.CreateAlertPanel(null, null, Localization.GetLocalizedString(63), Localization.GetLocalizedString(64) + "\n" + Localization.GetLocalizedString(65) + " " + (GHConst.LEVEL_TO_UNLOCK_WORKSHOP + 1) + "!");
			}
			break;
		case WeaponLevel.Assembling:
		case WeaponLevel.ToBeCollected:
			if (!isShowingWorkshop)
			{
				ShowWorkshop(iWeaponID);
			}
			break;
		case WeaponLevel.Unlocked:
		case WeaponLevel.Maxed:
		{
			PlayScene.instance.SelectWeapon(iWeaponID);
			flag = true;
			GHTool.PlaySound(Sound.soundButtonClick);
			string iNewSpriteName = "iconWeapon" + iWeaponID;
			GHTool.ChangeSprite(randomWeaponIcon, iNewSpriteName);
			break;
		}
		}
		if (weaponInfo.isWeaponNew)
		{
			weaponInfo.ClearNewWeaponStatus();
			if (weaponMenuItems[(int)iWeaponID] != null)
			{
				weaponMenuItems[(int)iWeaponID].HideNewWeaponIcon();
			}
		}
		if (flag)
		{
			CloseMenu();
		}
	}

	public void UpgradeWeapon(WeaponID iWeaponID)
	{
		GameModel instance = GameModel.instance;
		WeaponInfo weaponInfo = instance.GetWeaponInfo(iWeaponID);
		switch (weaponInfo.weaponLevel)
		{
		case WeaponLevel.Locked:
			SelectWeapon(iWeaponID);
			break;
		case WeaponLevel.Assembling:
		case WeaponLevel.ToBeCollected:
			if (!isShowingWorkshop)
			{
				ShowWorkshop(iWeaponID);
			}
			break;
		case WeaponLevel.Unlocked:
			if (GameModel.instance.UpgradeWeapon(iWeaponID))
			{
				PlayScene.instance.RemovePermanentWeapon(iWeaponID);
				weaponMenuItems[(int)iWeaponID].PlayWeaponUpgradedAnimation();
				float value = UnityEngine.Random.value;
				if (value < 0.1f)
				{
					PlayScene.instance.GetBoss().PlayHmmAction();
				}
				else if (value < 0.2f)
				{
					PlayScene.instance.GetBoss().PlaySurpriseAction();
				}
				PlayScene.instance.SelectWeapon(iWeaponID);
				if (instance.playerInfo.level >= GHConst.LEVEL_TO_BE_SHOWN_MULTIPLIER)
				{
					instance.narrator.PlayMessage(NarratorMessageID.IntroUpgradeMoreMoney);
				}
				ExitUpgradeMode();
			}
			else
			{
				instance.ShowNeedMoreCoinsPanel(weaponInfo.costUpgrade - instance.playerInfo.coins, IAPConvertType.WeaopnUpgrade, iWeaponID.ToString());
				PlayScene.instance.GetCurrentBoss().PlayNeedCashAction();
				GHTool.PlaySound(Sound.soundFail);
			}
			break;
		case WeaponLevel.Maxed:
			PlayScene.instance.GetBoss().SetBossExpressionWithText(BossExpression.Angry, Localization.GetLocalizedString(66), 0.2f);
			break;
		}
	}

	public void EnterUpgradeMode()
	{
		bool flag = false;
		for (int i = 0; i < weaponMenuItems.Length; i++)
		{
			if (weaponMenuItems[i] == null)
			{
				continue;
			}
			WeaponInfo weaponInfo = GameModel.instance.GetWeaponInfo((WeaponID)i);
			if (weaponInfo != null)
			{
				if (weaponInfo.weaponLevel == WeaponLevel.Locked)
				{
					weaponMenuItems[i].ShowUpgradeIcon();
					flag = true;
				}
				else if (weaponInfo.weaponLevel == WeaponLevel.Unlocked)
				{
					weaponMenuItems[i].ShowUpgradeIcon();
					flag = true;
					weaponMenuItems[i].ShowUpgradeCost();
				}
			}
		}
		if (flag)
		{
			MonoBehaviour.print("in upgrade mode");
			isInUpgradeMode = true;
		}
		else
		{
			Debug.Log("Trying to enter upgrade mode but ALL weapons has been upgraded!");
		}
		if (currentHUDTab != 0)
		{
			SelectHUDTab(HUDTab.Weapon);
		}
	}

	public void ExitUpgradeMode()
	{
		for (int i = 0; i < weaponMenuItems.Length; i++)
		{
			if (weaponMenuItems[i] == null)
			{
				continue;
			}
			WeaponInfo weaponInfo = GameModel.instance.GetWeaponInfo((WeaponID)i);
			if (weaponInfo != null)
			{
				if (weaponInfo.weaponLevel == WeaponLevel.Unlocked)
				{
					weaponMenuItems[i].HideUpgradeCost();
				}
				weaponMenuItems[i].HideUpgradeIcon();
			}
		}
		isInUpgradeMode = false;
		if (IsMenuOpen() && currentHUDTab != 0)
		{
			EnterUpgradeMode();
		}
	}

	protected void LoadBossTab()
	{
		GameModel instance = GameModel.instance;
		BossInfo[] bossInfoSorted = instance.GetBossInfoSorted();
		if (GameModel.instance.playerInfo.level >= 8 && GameModel.instance.serverVars.canDoPhoto)
		{
			bossContainer = new GameObject().AddComponent<UIListItemContainer>().gameObject;
			bossContainer.name = "BossContainer" + 99;
			bossContainer.layer = 8;
			showingBanner = true;
			bannerGO = UnityEngine.Object.Instantiate(prefabBossMenuBanner) as GameObject;
			bannerGO.transform.parent = bossContainer.transform;
			bannerGO.transform.localPosition = new Vector3(0f, 0f, 0f);
			BossMenuBannerScript component = bannerGO.GetComponent<BossMenuBannerScript>();
			component.InitScript(BossID.BossCustom, BossMenuItemClickedHandler);
			bossScrollList.AddItem(bossContainer);
		}
		for (int i = 0; i < bossInfoSorted.Length - 1; i += 2)
		{
			bossContainer = new GameObject().AddComponent<UIListItemContainer>().gameObject;
			bossContainer.name = "BossContainer" + i;
			bossContainer.layer = 8;
			if (i < bossInfoSorted.Length && bossInfoSorted[i].bossID != BossID.BossCustom)
			{
				GameObject gameObject = UnityEngine.Object.Instantiate(prefabBossMenuItem) as GameObject;
				gameObject.transform.parent = bossContainer.transform;
				gameObject.transform.localPosition = new Vector3(-0.3f, 0f, 0f);
				bossMenuItems[(int)bossInfoSorted[i].bossID] = gameObject.GetComponent<BossMenuItemScript>();
				bossMenuItems[(int)bossInfoSorted[i].bossID].InitScript(bossInfoSorted[i].bossID, BossMenuItemClickedHandler);
			}
			if (i + 1 < bossInfoSorted.Length && bossInfoSorted[i + 1].bossID != BossID.BossCustom)
			{
				GameObject gameObject2 = UnityEngine.Object.Instantiate(prefabBossMenuItem) as GameObject;
				gameObject2.transform.parent = bossContainer.transform;
				gameObject2.transform.localPosition = new Vector3(0.3f, 0f, 0f);
				bossMenuItems[(int)bossInfoSorted[i + 1].bossID] = gameObject2.GetComponent<BossMenuItemScript>();
				bossMenuItems[(int)bossInfoSorted[i + 1].bossID].InitScript(bossInfoSorted[i + 1].bossID, BossMenuItemClickedHandler);
			}
			bossScrollList.AddItem(bossContainer);
		}
		LoadHudXPInfo();
	}

	public void LoadBanner()
	{
		MonoBehaviour.print("LOAD BANNER");
		showingBanner = true;
		bossContainer = new GameObject().AddComponent<UIListItemContainer>().gameObject;
		bossContainer.name = "BossContainer" + 99;
		bossContainer.layer = 8;
		bannerGO = UnityEngine.Object.Instantiate(prefabBossMenuBanner) as GameObject;
		bannerGO.transform.parent = bossContainer.transform;
		bannerGO.transform.localPosition = new Vector3(0f, 0f, 0f);
		IUIListObject iUIListObject = bossScrollList.CreateItem(bossContainer, 0);
		bannerGO = iUIListObject.gameObject;
		UnityEngine.Object.Destroy(bossContainer);
		BossMenuBannerScript componentInChildren = iUIListObject.gameObject.GetComponentInChildren<BossMenuBannerScript>();
		if ((bool)componentInChildren)
		{
			componentInChildren.InitScript(BossID.BossCustom, BossMenuItemClickedHandler);
		}
		else
		{
			MonoBehaviour.print("BANNER SCRIPT = NULL");
		}
		MonoBehaviour.print("LOADED BANNER");
	}

	protected void SelectEditBoss()
	{
		MonoBehaviour.print("EDIT");
		BossScript boss = PlayScene.instance.GetBoss();
		if (boss != null && boss.IsBossDead())
		{
			GHTool.PlaySound(Sound.soundFail);
			boss.SetBossExpressionWithText(BossExpression.Dead, BossTextID.ReviveMeFirst, 3f);
			return;
		}
		CloseMenu();
		if (GameModel.instance.playerInfo.customBossFace != null)
		{
			StartCoroutine(PlayScene.instance.GotImageAndroidEnum(isAlreadyCropped: true));
			return;
		}
		PlayScene.instance.CreateLoadingScreen();
		GHPlugin.GetPhotoAlbumPath();
	}

	protected void SelectBossCustom()
	{
		MonoBehaviour.print("PLAY");
		BossScript currentBoss = PlayScene.instance.GetCurrentBoss();
		if (currentBoss != null && currentBoss.IsBossDead())
		{
			currentBoss.SetBossExpressionWithText(BossExpression.Dead, BossTextID.ReviveMeFirst, 3f);
		}
		if (GameModel.instance.playerInfo.customBossFace != null)
		{
			SelectBossItem(BossID.BossCustom);
		}
		else
		{
			SelectEditBoss();
		}
	}

	public void UpdateStageInfo(StageID iStageID)
	{
		GameModel instance = GameModel.instance;
		StageID currentStageID = PlayScene.instance.GetCurrentStageID();
		StageInfo stageInfo = instance.GetStageInfo(currentStageID);
		if (stageInfo != null)
		{
			infoStageName.Text = stageInfo.GetStageName();
			GHTool.ChangeSprite(infoStageThumb.gameObject, "hudStageThumb" + currentStageID);
		}
	}

	protected void SelectBossItem(BossID iBossID)
	{
		bool flag = false;
		GameModel instance = GameModel.instance;
		BossInfo bossInfo = instance.GetBossInfo(iBossID);
		switch (bossInfo.bossPurchaseState)
		{
		case BossPurchaseState.Locked:
		{
			if (instance.BuyBoss(iBossID))
			{
				if (bossMenuItems[(int)iBossID] != null)
				{
					bossMenuItems[(int)iBossID].PlayUnlockBossAnimation();
					SpawnBoss(iBossID);
				}
				break;
			}
			float iAmountNeeded = bossInfo.costCoin - instance.playerInfo.coins;
			bool flag3 = true;
			if (bossInfo.costDiamond >= 5f)
			{
				iAmountNeeded = bossInfo.costDiamond - instance.playerInfo.diamonds;
				flag3 = false;
			}
			if (flag3)
			{
				instance.ShowNeedMoreCoinsPanel(iAmountNeeded, IAPConvertType.Boss, iBossID.ToString());
			}
			else
			{
				instance.ShowNeedMoreDiamondsPanel(iAmountNeeded, IAPConvertType.Boss, iBossID.ToString());
			}
			break;
		}
		case BossPurchaseState.Unlocked:
		{
			BossScript currentBoss = PlayScene.instance.GetCurrentBoss();
			bool flag2 = true;
			if (currentBoss != null && currentBoss.IsBossDead())
			{
				flag2 = false;
			}
			if (flag2)
			{
				SpawnBoss(iBossID);
				flag = true;
			}
			else
			{
				GHTool.PlaySound(Sound.soundFail);
			}
			break;
		}
		}
		if (flag)
		{
			CloseMenu();
		}
	}

	private void SpawnBoss(BossID iBossID)
	{
		if (iBossID == BossID.BossCustom && GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective78).objectiveState == ObjectiveState.Showing)
		{
			GameModel.instance.CompleteObjective(ObjectiveID.Objective78);
		}
		PlayScene.instance.SwitchBoss(iBossID);
		GHTool.PlaySound(Sound.soundButtonClick);
	}

	protected void SelectBankItem(BankItemID iBankItemID)
	{
		MonoBehaviour.print("Bank Item Selected:" + iBankItemID);
		GameObject gameObject = UnityEngine.Object.Instantiate(prefabDimScreen) as GameObject;
		gameObject.transform.parent = base.transform;
		gameObject.transform.localPosition = new Vector3(0f, 0f, -1.4f);
		if (!GameModel.instance.HasInternet())
		{
			GHTool.CreateAlertPanel(Localization.GetLocalizedString(51), Localization.GetLocalizedString(105));
			return;
		}
		switch (iBankItemID)
		{
		case BankItemID.FreeCoin:
			GameModel.instance.adsHandler.FreeCoinButtonAction();
			break;
		case BankItemID.FreeDiamond:
			GameModel.instance.adsHandler.FreeDiamondButtonAction();
			break;
		case BankItemID.Coins1:
			GameModel.instance.iAPHandler.PurchaseIAP(IAPItem.Coins1, IAPConvertType.Bank, string.Empty);
			break;
		case BankItemID.Diamonds1:
			GameModel.instance.iAPHandler.PurchaseIAP(IAPItem.Diamonds1, IAPConvertType.Bank, string.Empty);
			break;
		case BankItemID.Coins2:
			GameModel.instance.iAPHandler.PurchaseIAP(IAPItem.Coins2, IAPConvertType.Bank, string.Empty);
			break;
		case BankItemID.Diamonds2:
			GameModel.instance.iAPHandler.PurchaseIAP(IAPItem.Diamonds2, IAPConvertType.Bank, string.Empty);
			break;
		case BankItemID.Coins3:
			GameModel.instance.iAPHandler.PurchaseIAP(IAPItem.Coins3, IAPConvertType.Bank, string.Empty);
			break;
		case BankItemID.Diamonds3:
			GameModel.instance.iAPHandler.PurchaseIAP(IAPItem.Diamonds3, IAPConvertType.Bank, string.Empty);
			break;
		case BankItemID.Coins4:
			GameModel.instance.iAPHandler.PurchaseIAP(IAPItem.Coins4, IAPConvertType.Bank, string.Empty);
			break;
		case BankItemID.Diamonds4:
			GameModel.instance.iAPHandler.PurchaseIAP(IAPItem.Diamonds4, IAPConvertType.Bank, string.Empty);
			break;
		case BankItemID.Coins5:
			GameModel.instance.iAPHandler.PurchaseIAP(IAPItem.Coins5, IAPConvertType.Bank, string.Empty);
			break;
		case BankItemID.Diamonds5:
			GameModel.instance.iAPHandler.PurchaseIAP(IAPItem.Diamonds5, IAPConvertType.Bank, string.Empty);
			break;
		case BankItemID.Coins6:
			GameModel.instance.iAPHandler.PurchaseIAP(IAPItem.Coins6, IAPConvertType.Bank, string.Empty);
			break;
		case BankItemID.Diamonds6:
			GameModel.instance.iAPHandler.PurchaseIAP(IAPItem.Diamonds6, IAPConvertType.Bank, string.Empty);
			break;
		}
	}

	protected void LoadStoreTab()
	{
		for (int i = 0; i < bankMenuItems.Length; i++)
		{
			bankMenuItems[i].InitScript((BankItemID)i, BankMenuItemClickedHandler);
		}
		GameObject iHotIcon = UnityEngine.Object.Instantiate(prefabStoreItemHot) as GameObject;
		GameObject iHotIcon2 = UnityEngine.Object.Instantiate(prefabStoreItemHot) as GameObject;
		if (bankMenuItems[9] != null)
		{
			bankMenuItems[9].AddHotIcon(iHotIcon);
		}
		if (bankMenuItems[8] != null)
		{
			bankMenuItems[8].AddHotIcon(iHotIcon2);
		}
		GameObject iHotIcon3 = UnityEngine.Object.Instantiate(prefabStoreItemBoss) as GameObject;
		GameObject iHotIcon4 = UnityEngine.Object.Instantiate(prefabStoreItemBoss) as GameObject;
		bankMenuItems[13].AddHotIcon(iHotIcon3);
		bankMenuItems[12].AddHotIcon(iHotIcon4);
	}

	private void ShowObjectivePanel()
	{
		objectivePanel.transform.localPosition = OBJECTIVE_PANEL_IN_POS;
	}

	private void ShowObjectiveCompletedCount()
	{
		StartCoroutine(RotateObjectiveButton());
		objectiveMenuExMark.color = GHConst.COLOR_REGULAR;
		GameModel.instance.IncrementObjectiveExMarkCount();
	}

	private void HideObjectiveCompletedCount()
	{
		objectiveMenuExMark.color = GHConst.COLOR_HIDDEN;
		GameModel.instance.DecrementObjectiveExMarkCount();
	}

	private IEnumerator RotateObjectiveButton()
	{
		float DUR = 0.8f;
		GHTool.RotateTo(objectiveMenuButton.gameObject, new Vector3(0f, 0f, 179f), DUR);
		yield return new WaitForSeconds(DUR + 0.5f);
		GHTool.RotateTo(objectiveMenuButton.gameObject, new Vector3(0f, 0f, 0f), DUR);
	}

	private void HideAllFnKillCounter()
	{
		StopCoroutine("PlayFnKillCounterAnim");
		objectiveMenuButton.gameObject.transform.localScale = Vector3.one;
		for (int i = 0; i < fnKillCounters.Length; i++)
		{
			Color color = fnKillCounters[i].GetComponent<tk2dSprite>().color;
			color.a = 0f;
			fnKillCounters[i].GetComponent<tk2dSprite>().color = color;
		}
	}

	private void ShowNextFnKillCounter(int iKillCounter)
	{
		KillCounter = iKillCounter;
		if (KillCounter > 8)
		{
			return;
		}
		if (KillCounter == 0)
		{
			HideAllFnKillCounter();
			return;
		}
		Color color = fnKillCounters[KillCounter - 1].GetComponent<tk2dSprite>().color;
		color.a = 1f;
		fnKillCounters[KillCounter - 1].GetComponent<tk2dSprite>().color = color;
		if (KillCounter == 8)
		{
			StartCoroutine("PlayFnKillCounterAnim");
		}
	}

	private void StartFnCountDown(float countDownTime)
	{
		StartCoroutine("PlayFnCountDownAnim", countDownTime);
	}

	private void TurnOnAll()
	{
		for (int i = 0; i < fnKillCounters.Length; i++)
		{
			Color color = fnKillCounters[i].GetComponent<tk2dSprite>().color;
			color.a = 1f;
			fnKillCounters[i].GetComponent<tk2dSprite>().color = color;
		}
	}

	private IEnumerator PlayFnCountDownAnim(float countDownTime)
	{
		StopCoroutine("PlayFnKillCounterAnim");
		TurnOnAll();
		for (int i = 0; i < fnKillCounters.Length; i++)
		{
			yield return new WaitForSeconds(countDownTime / (float)fnKillCounters.Length);
			Color alphaZero = fnKillCounters[i].GetComponent<tk2dSprite>().color;
			alphaZero.a = 0f;
			fnKillCounters[i].GetComponent<tk2dSprite>().color = alphaZero;
		}
	}

	private IEnumerator PlayFnKillCounterAnim()
	{
		Vector3 SCALE_UP = Vector3.one * 1.2f;
		Vector3 SCALE_DOWN = Vector3.one * 1.1f;
		Vector3 SCALE_ORIGINAL = Vector3.one;
		float DUR_UP = 0.1f;
		float DUR_DOWN = 0.1f;
		float DUR_ORIGINAL = 0.3f;
		int counter = 0;
		TurnOnAll();
		while (true)
		{
			GHTool.ScaleTo(objectiveMenuButton.gameObject, SCALE_UP, DUR_UP);
			yield return new WaitForSeconds(DUR_UP);
			GHTool.ScaleTo(objectiveMenuButton.gameObject, SCALE_DOWN, DUR_DOWN);
			yield return new WaitForSeconds(DUR_DOWN);
			counter = (counter + 1) % 2;
			if (counter == 0)
			{
				GHTool.ScaleTo(objectiveMenuButton.gameObject, SCALE_ORIGINAL, DUR_ORIGINAL);
				yield return new WaitForSeconds(DUR_ORIGINAL);
			}
			else
			{
				GHTool.ScaleTo(objectiveMenuButton.gameObject, SCALE_ORIGINAL, DUR_DOWN);
				yield return new WaitForSeconds(DUR_DOWN);
			}
		}
	}

	public void _LoadMap(GameObject iSender)
	{
		LoadMap(iSender);
	}

	private IEnumerator LoadMap(GameObject iSender)
	{
		PlayScene.instance.UnloadPlayScene();
		CloseMenu();
		GHTool.Log("loading map...");
		Debug.Log("Loading complete");
		GameModel.instance.playerInfo.lastSelectedMap = true;
		GameObject mapGO = UnityEngine.Object.Instantiate(prefabMap) as GameObject;
		mapGO.transform.parent = base.transform;
		Vector3 newPos = new Vector3(0f, 0f, -3f);
		if (GameModel.IsHudIPad())
		{
			newPos = new Vector3(0f, -0.34f, -3f);
		}
		mapGO.transform.localPosition = newPos;
		yield return new WaitForSeconds(0f);
	}

	public void ReviveBoss()
	{
		BossScript currentBoss = PlayScene.instance.GetCurrentBoss();
		if (currentBoss == null)
		{
			Debug.LogWarning("Boss is NULL when trying to revive. Maybe he is just being recreated");
		}
		else if (currentBoss != null && currentBoss.IsBossDead())
		{
			if (GameModel.instance.playerInfo.revives > 0)
			{
				MonoBehaviour.print("GH: HUD reviving boss");
				currentBoss.ReviveBoss();
				GameModel.instance.SpendHearts(1);
				if (GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective27).objectiveState == ObjectiveState.Showing)
				{
					GameModel.instance.CompleteObjective(ObjectiveID.Objective27);
				}
			}
		}
		else
		{
			currentBoss.SetBossExpressionWithText(BossExpression.Surprised, BossTextID.NotDead, 0.3f);
		}
	}

	public static bool IsMenuOpen()
	{
		return isMenuOpen;
	}

	public void OpenMenuToTab(HUDTab iHudTab)
	{
		if (!isMenuOpen)
		{
			OpenMenu();
		}
		SelectHUDTab(iHudTab);
	}

	public static Vector2 GetCoinPositionInPlayScene()
	{
		return GameModel.screenRatioHUD switch
		{
			ScreenRatioHUD.iPad => new Vector2(1.3f, 1.31f), 
			ScreenRatioHUD.iPhoneNarrow => new Vector2(1f, 0.85f), 
			_ => new Vector2(PlayScene.instance.mainCamera.aspect - 0.5f, 0.86f), 
		};
	}

	private void LoadTestButtons()
	{
		GameObject gameObject = UnityEngine.Object.Instantiate(Resources.Load("MISC/TestButtonsPrefab")) as GameObject;
		gameObject.transform.parent = mapButton.transform;
		gameObject.transform.localPosition = new Vector3(-0.36f, -0.55f, -1f);
	}

	public void ShowObjectiveButton()
	{
		objectiveMenuButton.gameObject.GetComponent<tk2dSprite>().color = Color.white;
		objectiveMenuButton.gameObject.collider.enabled = true;
	}

	public void ShowMapButton()
	{
		mapButton.enabled = true;
		mapButton.gameObject.GetComponent<tk2dSprite>().color = Color.white;
		mapButtonBackground.color = Color.white;
	}

	public static bool IsCurrentlyShowingWorkshop()
	{
		return isShowingWorkshop;
	}

	private void TabButtonHandler(tk2dButton iButton)
	{
		EnumHUDTab component = iButton.gameObject.GetComponent<EnumHUDTab>();
		if (component != null)
		{
			GHTool.PlaySound(Sound.soundButtonClick);
			SelectHUDTab(component.hudTab);
		}
		else
		{
			Debug.LogError("Need HUDTabScript for this button: " + iButton.name);
		}
	}

	private void WeaponCategoryButtonHandler(tk2dButton iButton)
	{
		EnumWeaponCategory component = iButton.gameObject.GetComponent<EnumWeaponCategory>();
		if (component != null)
		{
			GHTool.PlaySound(Sound.soundButtonClick);
			SelectWeaponCategory(component.weaponCategory);
		}
		else
		{
			Debug.LogError("Need EnumWeaponCategory script for this button: " + iButton.name);
		}
	}

	private void MapButtonHandler(tk2dButton iButton)
	{
		GHTool.PlaySound(Sound.soundButtonClick);
		StartCoroutine(LoadMap(base.gameObject));
	}

	private void OpenMenuButtonHandler(tk2dButton iButton)
	{
		if (!PlayScene.instance.GetCurrentBoss().isFruitNinjaKill)
		{
			GHTool.PlaySound(Sound.soundButtonClick);
			OpenMenu();
		}
	}

	private void CloseMenuButtonHandler(tk2dButton iButton)
	{
		GHTool.PlaySound(Sound.soundButtonClick);
		CloseMenu();
	}

	private void HeartMenuButtonHandler(tk2dButton iButton)
	{
		GHTool.PlaySound(Sound.soundButtonClick);
		ReviveBoss();
	}

	private void ObjectiveMenuButtonButtonHandler(tk2dButton iButton)
	{
		if (!PlayScene.instance.GetCurrentBoss().isFruitNinjaKill)
		{
			GHTool.PlaySound(Sound.soundButtonClick);
			ShowObjectivePanel();
		}
	}

	private void OptionButtonHandler(tk2dButton iButton)
	{
		GameObject gameObject = UnityEngine.Object.Instantiate(prefabOptionPanel) as GameObject;
		gameObject.transform.parent = base.gameObject.transform;
		gameObject.transform.localPosition = OPTION_PANEL_IN_POS;
		GHTool.PlaySound(Sound.soundButtonClick);
	}

	private void RandomWeaponButtonHandler(tk2dButton iButton)
	{
		GHTool.PlaySound(Sound.soundButtonClick);
		GameModel instance = GameModel.instance;
		for (int i = 0; i < GHConst.WEAPON_ID_COUNT; i++)
		{
			int iWeaponID = UnityEngine.Random.Range(0, GHConst.WEAPON_ID_COUNT);
			WeaponInfo weaponInfo = instance.GetWeaponInfo((WeaponID)iWeaponID);
			if (weaponInfo != null && (weaponInfo.weaponLevel == WeaponLevel.Unlocked || weaponInfo.weaponLevel == WeaponLevel.Maxed))
			{
				SelectWeapon((WeaponID)iWeaponID);
				break;
			}
		}
	}

	private void SwapWeaponButtonHandler(tk2dButton iButton)
	{
		GHTool.PlaySound(Sound.soundButtonClick);
		PlayScene.instance.SwapPreviousWeapon();
	}

	private void ResetButtonHandler(tk2dButton iButton)
	{
		PlayScene.instance.ResetPlayScene();
		GHTool.PlaySound(Sound.soundButtonClick);
		CloseMenu();
		if (GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective25).objectiveState == ObjectiveState.Showing)
		{
			GameModel.instance.CompleteObjective(ObjectiveID.Objective25);
		}
	}

	private void WorkshopMenuButtonHandler(tk2dButton iButton)
	{
		GHTool.PlaySound(Sound.soundButtonClick);
		if (GameModel.instance.playerInfo.workshopUnlocked)
		{
			if (!isShowingWorkshop)
			{
				ShowWorkshop(WeaponID.None);
			}
			return;
		}
		GHTool.CreateAlertPanel(null, null, Localization.GetLocalizedString(63), Localization.GetLocalizedString(64) + "\n" + Localization.GetLocalizedString(65) + " " + (GHConst.LEVEL_TO_UNLOCK_WORKSHOP + 1) + "!");
	}

	private void InGameFreeRewardButtonHandler(tk2dButton iButton)
	{
		GameModel.instance.adsHandler.DoInGameFreeReward();
		HideInGameFreeRewardButton();
		GameModel.instance.playerInfo.inGameFreeRewardIgnoreCount = 0;
	}

	private void TouchCoinIconHandler(tk2dButton iButton)
	{
		PlayScene.instance.StartDraggingDots(GameModel.instance.GetMenuCoinPositionInPlayScene(), iIsDotsDraggingFromCoins: true);
		PlayScene.instance.InsertCoin();
	}

	private void DoneLoadingServerVarsHandler()
	{
		for (int i = 0; i < bankMenuItems.Length; i++)
		{
			bankMenuItems[i].UpdatePrice();
		}
		ServerVars serverVars = GameModel.instance.serverVars;
		if (!serverVars.showCoinPack5 && bankMenuItems[11] != null)
		{
			UnityEngine.Object.Destroy(bankMenuItems[11].gameObject);
		}
		if (!serverVars.showDiamondPack5 && bankMenuItems[10] != null)
		{
			UnityEngine.Object.Destroy(bankMenuItems[10].gameObject);
		}
		if (!serverVars.showCoinPack6 && bankMenuItems[13] != null)
		{
			UnityEngine.Object.Destroy(bankMenuItems[13].gameObject);
		}
		if (!serverVars.showDiamondPack6 && bankMenuItems[12] != null)
		{
			UnityEngine.Object.Destroy(bankMenuItems[12].gameObject);
		}
		if (!serverVars.showFreeDiamondButton && bankMenuItems[0] != null)
		{
			UnityEngine.Object.Destroy(bankMenuItems[0].gameObject);
		}
	}

	private void UpgradeWeaponButtonHandler(tk2dButton iButton)
	{
		if (!isInUpgradeMode)
		{
			EnterUpgradeMode();
		}
		else
		{
			ExitUpgradeMode();
		}
		GHTool.PlaySound(Sound.soundButtonClick);
	}

	private void WeaponMenuItemClickedHandler(WeaponID iWeaponID)
	{
		ClickWeaponAction(iWeaponID);
	}

	private void UpdateCategoryIconHandler(WeaponCategory iWeaponCategory)
	{
		WeaponInfo[] weaponList = GameModel.instance.GetWeaponList(iWeaponCategory);
		weaponCategoryButton[(int)iWeaponCategory].GetComponent<EnumWeaponCategory>().AssembleIcon.color = COLOR_INVISIBLE;
		for (int i = 0; i < weaponList.Length; i++)
		{
			if (weaponList[i].weaponID != WeaponID.FruitNinja && weaponMenuItems[(int)weaponList[i].weaponID].canAssembleIcon.color == COLOR_REGULAR)
			{
				weaponCategoryButton[(int)iWeaponCategory].GetComponent<EnumWeaponCategory>().AssembleIcon.color = COLOR_REGULAR;
				break;
			}
		}
	}

	private void BossDeathHandler(bool iIsDramaticKill, BossID iBossID, WeaponID iWeaponID, BodyPart iBodyPart)
	{
		ShowHeartButton();
		CheckAndShowInGameFreeRewardButton();
	}

	private void BossMenuItemClickedHandler(BossID iBossID)
	{
		if (GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective78).objectiveState == ObjectiveState.Showing)
		{
			GameModel.instance.CompleteObjective(ObjectiveID.Objective78);
		}
		switch (iBossID)
		{
		case BossID.BossEdit:
			SelectEditBoss();
			break;
		case BossID.BossCustom:
			SelectBossCustom();
			break;
		default:
			SelectBossItem(iBossID);
			break;
		}
	}

	private void BossWokeUpHandler(BossID iBossID)
	{
		HideHeartButton();
		if (isIGFRShowing)
		{
			GameModel.instance.playerInfo.inGameFreeRewardIgnoreCount++;
			HideInGameFreeRewardButton();
		}
	}

	private void BossUnlockedHandler(BossID iBossID)
	{
		MonoBehaviour.print("unlock the boss " + iBossID);
		if ((int)iBossID < bossMenuItems.Length && bossMenuItems[(int)iBossID] != null)
		{
			bossMenuItems[(int)iBossID].UnlockBossMenuIcon();
		}
	}

	private void BankMenuItemClickedHandler(BankItemID iBankItemID)
	{
		SelectBankItem(iBankItemID);
	}

	private void UpdateDiamondsHandler2(float iDiamonds)
	{
		if (!isMenuOpen && GameModel.instance.isGameLoaded)
		{
			GHTool.MoveTo(diamondText.gameObject, DIAMOND_FLY_IN_POS, 0.1f);
			StopCoroutine("WaitAndFlyOutDiamond");
			StartCoroutine("WaitAndFlyOutDiamond");
		}
	}

	private IEnumerator WaitAndFlyOutDiamond()
	{
		yield return new WaitForSeconds(2f);
		if (!isMenuOpen)
		{
			GHTool.MoveTo(diamondText.gameObject, DIAMOND_OUT_POS, 0.3f);
		}
	}

	private void UpdateHeartsHandler2(int iHearts)
	{
		if (!isMenuOpen)
		{
			GHTool.MoveTo(heartMenuButton.gameObject, HEART_BUTTON_IN_POS, 0.1f);
			StopCoroutine("WaitAndFlyOutHeart");
			StartCoroutine("WaitAndFlyOutHeart");
		}
	}

	private IEnumerator WaitAndFlyOutHeart()
	{
		yield return new WaitForSeconds(2f);
		if (!isMenuOpen)
		{
			GHTool.MoveTo(heartMenuButton.gameObject, HEART_BUTTON_OUT_POS, 0.3f);
		}
	}

	private void UpdateXPHandler(float iXP, string oldRank, bool iHasLeveledUp, bool iHasNewRank)
	{
		PlayerInfo playerInfo = GameModel.instance.playerInfo;
		levelText.Text = playerInfo.level.ToString();
		rankText.Text = playerInfo.GetRankTitle();
		float x = iXP / playerInfo.GetCurrentXPTotal() * 100f;
		XPBar.transform.localScale = new Vector3(x, 1f, 1f);
		if (iHasNewRank)
		{
			GameObject gameObject = GHTool.CreatePanel(iPosition: new Vector3(0f, 0f, 0.975f), iPanelPrefab: prefabLevelUpPanel);
			PanelScript component = gameObject.GetComponent<PanelScript>();
			component.closeButtonDelegate = (PanelScript.CloseButtonDelegate)Delegate.Combine(component.closeButtonDelegate, new PanelScript.CloseButtonDelegate(LevelUpOkayDelegate));
			component.yesButtonDelegate = (PanelScript.YesButtonDelegate)Delegate.Combine(component.yesButtonDelegate, new PanelScript.YesButtonDelegate(LevelUpOkayDelegate));
			component.noButtonDelegate = (PanelScript.NoButtonDelegate)Delegate.Combine(component.noButtonDelegate, new PanelScript.NoButtonDelegate(LevelUpOkayDelegate));
			component.backgroundCloseButtonDelegate = (PanelScript.BackgroundCloseButtonDelegate)Delegate.Combine(component.backgroundCloseButtonDelegate, new PanelScript.BackgroundCloseButtonDelegate(LevelUpOkayDelegate));
			LevelUpPanelScript component2 = gameObject.GetComponent<LevelUpPanelScript>();
			component2.InitLevelUpPanel(playerInfo.level);
		}
		else if (iHasLeveledUp)
		{
			BossScript currentBoss = PlayScene.instance.GetCurrentBoss();
			if (currentBoss != null)
			{
				GHTool.PlaySound(Sound.soundGetItem);
				currentBoss.SayCurrentRank(iSayLevledUp: true);
			}
		}
	}

	private void LevelUpOkayDelegate(PanelScript iPanelScript)
	{
		PlayScene.instance.GetCurrentBoss().SayCurrentRank(iSayLevledUp: false);
	}

	private void LoadHudXPInfo()
	{
		PlayerInfo playerInfo = GameModel.instance.playerInfo;
		levelText.Text = playerInfo.level.ToString();
		rankText.Text = playerInfo.GetRankTitle();
		float x = playerInfo.xp / playerInfo.GetCurrentXPTotal() * 100f;
		XPBar.transform.localScale = new Vector3(x, 1f, 1f);
	}

	private void HeartBuyingButtonHandler(tk2dButton iButton)
	{
		if (GameModel.instance.playerInfo.diamonds > 25f)
		{
			if (PlayScene.instance.GetCurrentBoss() != null)
			{
				PlayScene.instance.GetCurrentBoss().SetBossExpressionWithText(BossExpression.Laugh, BossTextID.BuyHeart, 6f);
			}
			GameModel.instance.AddHearts(15, IncomeType.IAP);
			GameModel.instance.SpendDiamonds(25f);
			GHTool.PlaySound(Sound.soundPurchase);
			GameModel.instance.statsHandler.IncrementDiamondSpentRevive(25f);
		}
		else
		{
			GameModel.instance.ShowNeedMoreDiamondsPanel(25f, IAPConvertType.Revive, 15.ToString());
		}
	}

	private void StageChangedHandler(StageID iStageID)
	{
		UpdateStageInfo(iStageID);
	}

	private void CompleteObjectiveHandler(ObjectiveID iObjectiveID)
	{
		GHTool.PlaySound(Sound.soundGetItem);
		ShowObjectiveCompletedCount();
	}

	private void NewEventInObjectivePanelHandler(ObjectiveID iObjectiveID)
	{
		ShowObjectiveCompletedCount();
	}

	private void ClosedObjectivePanelHandler()
	{
		HideObjectiveCompletedCount();
	}

	private void IAPPromotionStateChangeHandler(bool iIsOn)
	{
		if (iIsOn)
		{
			if (!(iAPPromotionPanel == null))
			{
				return;
			}
			GameObject gameObject = Resources.Load("HUD/IAPPromoPanelPrefab") as GameObject;
			if (gameObject != null)
			{
				GameObject gameObject2 = UnityEngine.Object.Instantiate(gameObject) as GameObject;
				gameObject2.transform.parent = base.transform;
				iAPPromotionPanel = gameObject2.GetComponent<IAPPromotionPanelScript>();
				UpdateIAPPromotionPanelPos(iWithAnimation: false);
			}
			for (int i = 0; i < bankMenuItems.Length; i++)
			{
				if (!(bankMenuItems[i] == null))
				{
					bankMenuItems[i].AddBonusAmount();
				}
			}
		}
		else
		{
			if (!(iAPPromotionPanel != null))
			{
				return;
			}
			StartCoroutine(FlyIAPPromoThenDestroy());
			for (int j = 0; j < bankMenuItems.Length; j++)
			{
				if (!(bankMenuItems[j] == null))
				{
					bankMenuItems[j].RemoveBonusAmount();
				}
			}
		}
	}

	private void UpdateIAPPromotionPanelPos(bool iWithAnimation)
	{
		if (iAPPromotionPanel != null)
		{
			if (currentHUDTab == HUDTab.Store && isMenuOpen)
			{
				iAPPromotionPanel.ShowPanel(iShow: true, iWithAnimation);
			}
			else
			{
				iAPPromotionPanel.ShowPanel(iShow: false, iWithAnimation);
			}
		}
	}

	private IEnumerator FlyIAPPromoThenDestroy()
	{
		iAPPromotionPanel.ShowPanel(iShow: false, iWithAnimation: true);
		yield return new WaitForSeconds(2f);
		UnityEngine.Object.Destroy(iAPPromotionPanel.gameObject);
	}

	private void ClosedWorkshopHandler()
	{
		isShowingWorkshop = false;
		workshopHandler.transform.position = GHConst.OUT_OF_SCREEN_POS;
	}

	private void UnlockedWorkshopTutorialHandler()
	{
		WeaponID[] allWeaponIDs = GameModel.instance.allWeaponIDs;
		PlayerInfo playerInfo = GameModel.instance.playerInfo;
		WeaponInfo weaponInfo = null;
		for (int i = 0; i < allWeaponIDs.Length; i++)
		{
			weaponInfo = GameModel.instance.GetWeaponInfo(allWeaponIDs[i]);
			if (weaponInfo != null && weaponInfo.requiresParts && playerInfo.level >= GHConst.LEVEL_TO_UNLOCK_WORKSHOP)
			{
				weaponMenuItems[(int)allWeaponIDs[i]].RemoveLockedLabel();
				MonoBehaviour.print("weapon :" + weaponMenuItems[(int)allWeaponIDs[i]].name);
			}
		}
	}

	private void ChangedLanguageHandler(Language iLanguage)
	{
		SetFont(iLanguage);
	}

	private void SetFont(Language iLanguage)
	{
		weaponTabLabel.Text = string.Empty;
		bossTabLabel.Text = string.Empty;
		storeTabLabel.Text = string.Empty;
		workshopLabel.Text = string.Empty;
		rankText.Text = string.Empty;
		infoStageName.Text = string.Empty;
		inGameFreeRewardLabel.Text = string.Empty;
		FontModel fontModel = GameModel.instance.fontModel;
		fontModel.SetHUDRankFont(rankText);
		fontModel.SetHUDStageNameFont(infoStageName);
		fontModel.SetHUDTabFont(weaponTabLabel);
		fontModel.SetHUDTabFont(bossTabLabel);
		fontModel.SetHUDTabFont(storeTabLabel);
		fontModel.SetHUDWorkshopButtonLabelFont(workshopLabel);
		fontModel.SetHUDInGameFreeRewardButtonFont(inGameFreeRewardLabel);
		weaponTabLabel.Text = Localization.GetLocalizedString(101).ToUpper();
		bossTabLabel.Text = Localization.GetLocalizedString(102).ToUpper();
		storeTabLabel.Text = Localization.GetLocalizedString(103).ToUpper();
		workshopLabel.Text = Localization.GetLocalizedString(125);
		rankText.Text = GameModel.instance.playerInfo.GetRankTitle();
		inGameFreeRewardLabel.Text = Localization.GetLocalizedString(126);
		StageInfo stageInfo = GameModel.instance.GetStageInfo(PlayScene.instance.GetCurrentStageID());
		if (stageInfo != null)
		{
			infoStageName.Text = stageInfo.GetStageName();
		}
		for (int i = 0; i < weaponMenuItems.Length; i++)
		{
			if (!(weaponMenuItems[i] == null))
			{
				weaponMenuItems[i].UpdateLanguage();
			}
		}
		for (int j = 0; j < bankMenuItems.Length; j++)
		{
			if (!(bankMenuItems[j] == null))
			{
				bankMenuItems[j].UpdatePrice();
			}
		}
		for (int k = 0; k < bossMenuItems.Length; k++)
		{
			if (!(bossMenuItems[k] == null))
			{
				bossMenuItems[k].UpdateLanguage();
			}
		}
		if (workshopHandler != null)
		{
			UnityEngine.Object.Destroy(workshopHandler.gameObject);
		}
	}
}
