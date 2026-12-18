using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MainMenuScript : MonoBehaviour
{
	private Vector3 TAB_PANEL_IN_POS = new Vector3(0f, 0f, 0f);

	private Vector3 TAB_PANEL_OUT_POS = new Vector3(5f, 10f, 0f);

	public Vector3 SCROLL_WEAPON_LIST_IN_POS = new Vector3(0f, -0.141f, 0f);

	private Vector3 SCROLL_LIST_OUT_POS = new Vector3(5f, 10f, 0f);

	private Vector3 SCROLL_BOSS_EDIT_LIST_IN_POS = new Vector3(0f, 0f, 0f);

	private Vector3 WEAPON_CATEGORY_ICON_IN_POS = new Vector3(0f, 0f, -0.015f);

	private Vector3 WEAPON_CATEGORY_ICON_OUT_POS = new Vector3(0f, 100f, 0f);

	private Color COLOR_BROWN = new Color(0.4f, 0.23f, 0.15f, 1f);

	private Color COLOR_REGULAR = new Color(0f, 0f, 0f, 1f);

	private Color COLOR_INVISIBLE = new Color(1f, 1f, 1f, 0f);

	public GameObject weaponPanel;

	public GameObject stagePanel;

	public GameObject bossPanel;

	public GameObject bossCustomizationPanel;

	public GameObject storePanel;

	public tk2dBaseSprite tabButtonHighlight;

	public tk2dButton weaponTab;

	public tk2dButton bossTab;

	public tk2dButton stageTab;

	public tk2dButton storeTab;

	public tk2dButton customizeBossTab;

	public SpriteText weaponTabLabel;

	public SpriteText stageTabLabel;

	public SpriteText bossTabLabel;

	public SpriteText storeTabLabel;

	public UIScrollList[] weaponScrollList = new UIScrollList[GHConst.WEAPON_CATEGORY_COUNT];

	public UIScrollList[] customizeBossScrollList = new UIScrollList[GHConst.CUSTOMIZE_BOSS_CATEGORY_COUNT];

	public UIScrollList bossScrollList;

	public UIScrollList stageScrollList;

	public UIScrollList bankScrollList;

	private WeaponMenuItemScript[] weaponMenuItems = new WeaponMenuItemScript[GHConst.WEAPON_ID_COUNT];

	private WeaponCategory currentWeaponCategory;

	public tk2dButton resetButton;

	public tk2dButton upgradeWeaponButton;

	public UniqueWeaponPanel uniqueWeaponPanel;

	public tk2dSprite customizeWeaponSprite;

	public tk2dBaseSprite customizeWeaponButtonBG;

	public SpriteText customizeWeaponButtonText;

	public tk2dSprite customizeWeaponNotEditableSprite;

	public tk2dButton[] weaponCategoryButton = new tk2dButton[GHConst.WEAPON_CATEGORY_COUNT];

	public tk2dSprite[] weaponCategoryNewSprite = new tk2dSprite[GHConst.WEAPON_CATEGORY_COUNT];

	public EnumWeaponCategory[] enumWeaponCategory = new EnumWeaponCategory[GHConst.WEAPON_CATEGORY_COUNT];

	private List<BossMenuItemScript> bossMenuItems;

	private int menuBossIndex;

	private GameObject currentAddBossMenuItem;

	public GameObject bossIndicator;

	public tk2dBaseSprite customizeBossButtonBG;

	public SpriteText customizeBossButtonText;

	public tk2dSprite customizeBossNotEditableSprite;

	private StageMenuItemScript[] stageMenuItems = new StageMenuItemScript[GHConst.STAGE_ID_COUNT];

	private Vector3 STORE_COIN_POS = new Vector3(-0.29f, 0f, -0.3f);

	private Vector3 STORE_DIAMOND_POS = new Vector3(0.29f, 0f, -0.3f);

	public BankMenuItemScript[] bankMenuItems = new BankMenuItemScript[GHConst.BANK_ITEM_ID_COUNT];

	public UIButton crownBossButton;

	public SpriteText instantCrownBossInfo1Text;

	public SpriteText instantCrownBossInfo2Text;

	public SpriteText noAdsText;

	public tk2dButton scratchCardButton;

	public SpriteText scratchCardLabel;

	public tk2dButton heartButton;

	public tk2dButton inventoryButton;

	public tk2dButton levelUpButton;

	public SpriteText levelUpCostText;

	public SpriteText levelUpCostLabel;

	public GameObject newIconStoreTabGO;

	public GameObject newIconScratchCardGO;

	public tk2dSprite prefabStoreRewardBonusLine;

	public SpriteText prefabStoreRewardBonusText;

	public GameObject bonusSalePanelGO;

	public SpriteText bonusSaleTitleText;

	public SpriteText bonusSaleDescriptionText;

	public SpriteText bonusSaleTimerText;

	private Vector3 BONUS_SALE_PANEL_IN_POS = new Vector3(-1.285f, -1.005f, -2f);

	private Vector3 BONUS_SALE_PANEL_OUT_POS = GHConst.POS_OFF_SCREEN;

	public GameObject bossCustomizationIndicator;

	private List<BossCustomizationMenuItemScript>[] bossCustomizationMenuItems = new List<BossCustomizationMenuItemScript>[GHConst.CUSTOMIZE_BOSS_CATEGORY_COUNT];

	public tk2dButton[] bossCustomizationCategoryButton = new tk2dButton[GHConst.CUSTOMIZE_BOSS_CATEGORY_COUNT];

	public tk2dSprite[] customizationCategoryNewSprite = new tk2dSprite[GHConst.CUSTOMIZE_BOSS_CATEGORY_COUNT];

	private BossCustomizationCategory currentBossCustomizationCategory;

	private BossCustomizationMenuItemScript selectedItem;

	private BossCustomizationMenuItemScript equippedItem;

	private BossCustomizationMenuItemScript lockedSelectedItem;

	private int lockedSelectedItemMenuID;

	public GameObject XPBarGO;

	public SpriteText rankText;

	public SpriteText levelText;

	public tk2dSprite XPBar;

	public GameObject canvasWeaponPanel;

	public GameObject frameWeaponPanelLeft;

	public GameObject frameWeaponPanelRight;

	public GameObject frameWeaponPanelBottom;

	public GameObject canvasBossPanel;

	public GameObject frameBossPanelLeft;

	public GameObject frameBossPanelRight;

	public GameObject frameBossPanelBottom;

	public GameObject canvasStagePanel;

	public GameObject frameStagePanelLeft;

	public GameObject frameStagePanelRight;

	public GameObject frameStagePanelBottom;

	public GameObject canvasStorePanel;

	public GameObject frameStorePanelLeft;

	public GameObject frameStorePanelRight;

	public GameObject frameStorePanelBottom;

	public GameObject canvasBossEditPanel;

	public GameObject frameBossEditPanelLeft;

	public GameObject frameBossEditPanelRight;

	public GameObject frameBossEditPanelBottom;

	public SpriteText testModeText;

	private GameModel gm;

	private PlayScene ps;

	private HUD hud;

	private InventoryPanelScript inventoryPanelScript;

	private bool isCustomBossTabLoaded;

	private BankMenuItemScript freeDiamondScript;

	private tk2dSprite freeDiamondsSprite;

	private tk2dSprite freeDiamondsSpriteBG;

	private bool leveledUpBefore;

	private bool isFreeDiamondPressed;

	public HUDTab currentHUDTab { get; private set; }

	public bool isInUpgradeMode { get; private set; }

	private void Awake()
	{
		bossMenuItems = new List<BossMenuItemScript>();
		for (int i = 0; i < GHConst.CUSTOMIZE_BOSS_CATEGORY_COUNT; i++)
		{
			bossCustomizationMenuItems[i] = new List<BossCustomizationMenuItemScript>();
		}
		tk2dButton[] array = bossCustomizationCategoryButton;
		foreach (tk2dButton tk2dButton2 in array)
		{
			tk2dButton2.ButtonPressedEvent += BossCustomizationCategoryButtonHandler;
		}
		WeaponManagerHandler.weaponSelectedDelegate = (WeaponManagerHandler.WeaponSelectedDelegate)Delegate.Combine(WeaponManagerHandler.weaponSelectedDelegate, new WeaponManagerHandler.WeaponSelectedDelegate(WeaponSelectedHandler));
		if (GameModel.IsIPad())
		{
			SCROLL_WEAPON_LIST_IN_POS = new Vector3(0f, -0.2555f, 0f);
			SCROLL_BOSS_EDIT_LIST_IN_POS = new Vector3(0f, -0.22f, 0f);
		}
	}

	private void Start()
	{
		gm = GameModel.instance;
		ps = PlayScene.instance;
		hud = HUD.instance;
		Camera hudCamera = HUD.instance.hudCamera;
		weaponTab.viewCamera = hudCamera;
		stageTab.viewCamera = hudCamera;
		bossTab.viewCamera = hudCamera;
		storeTab.viewCamera = hudCamera;
		customizeBossTab.viewCamera = hudCamera;
		inventoryButton.viewCamera = hudCamera;
		heartButton.viewCamera = hudCamera;
		levelUpButton.viewCamera = hudCamera;
		scratchCardButton.viewCamera = hudCamera;
		for (int i = 0; i < weaponCategoryButton.Length; i++)
		{
			weaponCategoryButton[i].viewCamera = hudCamera;
		}
		for (int j = 0; j < bossCustomizationCategoryButton.Length; j++)
		{
			bossCustomizationCategoryButton[j].viewCamera = hudCamera;
		}
		weaponTab.ButtonPressedEvent += TabButtonHandler;
		stageTab.ButtonPressedEvent += TabButtonHandler;
		bossTab.ButtonPressedEvent += TabButtonHandler;
		storeTab.ButtonPressedEvent += TabButtonHandler;
		customizeBossTab.ButtonPressedEvent += TabButtonHandler;
		weaponCategoryButton[0].ButtonPressedEvent += WeaponCategoryButtonHandler;
		weaponCategoryButton[2].ButtonPressedEvent += WeaponCategoryButtonHandler;
		weaponCategoryButton[3].ButtonPressedEvent += WeaponCategoryButtonHandler;
		weaponCategoryButton[1].ButtonPressedEvent += WeaponCategoryButtonHandler;
		weaponCategoryButton[4].ButtonPressedEvent += WeaponCategoryButtonHandler;
		upgradeWeaponButton.ButtonPressedEvent += UpgradeWeaponButtonHandler;
		resetButton.ButtonPressedEvent += ResetButtonHandler;
		heartButton.ButtonPressedEvent += HeartButtonHandler;
		inventoryButton.ButtonPressedEvent += InventoryButtonHandler;
		levelUpButton.ButtonPressedEvent += LevelUpButtonHandler;
		scratchCardButton.ButtonPressedEvent += ScratchCardButtonHandler;
		WeaponModel weaponModel = gm.weaponModel;
		weaponModel.doneAssemblingDelegate = (WeaponModel.DoneAssemblingDelegate)Delegate.Combine(weaponModel.doneAssemblingDelegate, new WeaponModel.DoneAssemblingDelegate(DoneAssemblingHandler));
		PlayerInfo.updateXPDelegate = (PlayerInfo.UpdateXPDelegate)Delegate.Combine(PlayerInfo.updateXPDelegate, new PlayerInfo.UpdateXPDelegate(UpdateXPHandler));
		BossScript.bossDeathDelegate = (BossScript.BossDeathDelegate)Delegate.Combine(BossScript.bossDeathDelegate, new BossScript.BossDeathDelegate(BossDeathHandler));
		BossScript.bossWokeUpDelegate = (BossScript.BossWokeUpDelegate)Delegate.Combine(BossScript.bossWokeUpDelegate, new BossScript.BossWokeUpDelegate(BossWokeUpHandler));
		AdsModel.newDailyFreebiesUpdatedDelegate = (AdsModel.NewDailyFreebiesUpdatedDelegate)Delegate.Combine(AdsModel.newDailyFreebiesUpdatedDelegate, new AdsModel.NewDailyFreebiesUpdatedDelegate(NewDailyFreebiesUpdatedHandler));
		GameModel.gHConnectionStateChangedDelegate = (GameModel.GHConnectionStateChangedDelegate)Delegate.Combine(GameModel.gHConnectionStateChangedDelegate, new GameModel.GHConnectionStateChangedDelegate(GHConnectionStateChangedHandler));
		GameModel.changedLanguageDelegate = (GameModel.ChangedLanguageDelegate)Delegate.Combine(GameModel.changedLanguageDelegate, new GameModel.ChangedLanguageDelegate(UpdateLanguage));
		LoadWeaponTab();
		LoadBossTab();
		LoadStageTab();
		LoadStoreTab();
		isCustomBossTabLoaded = false;
		SelectHUDTab(HUDTab.Weapon);
		isInUpgradeMode = false;
		SelectWeaponCategory(WeaponCategory.Office);
		RefreshNewIconForAllWeaponCategory();
		newIconStoreTabGO.SetActive(value: false);
		newIconScratchCardGO.SetActive(value: false);
		RefreshNewIconForFreeScratchCard();
		RefreshWeaponEditButton(PlayScene.instance.GetCurrentWeaponID());
		BossCustomizationProfile currentBossCustomizationProfile = GameModel.instance.bossModel.GetCurrentBossCustomizationProfile();
		if (currentBossCustomizationProfile != null)
		{
			RefreshBossEditButton(currentBossCustomizationProfile.bossIndex);
		}
		PlayerInfo playerInfo = GameModel.instance.playerModel.playerInfo;
		UpdateXPHandler(playerInfo.xp, playerInfo.GetRankTitle(), iHasLeveledUp: false, iHasNewRank: false);
		testModeText.Text = string.Empty;
		AdsModel instance = AdsModel.instance;
		instance.VideoWatchedDelegate = (Action)Delegate.Combine(instance.VideoWatchedDelegate, new Action(VideoWatchedHandler));
		AdsModel instance2 = AdsModel.instance;
		instance2.VideoFailedDelegate = (Action)Delegate.Combine(instance2.VideoFailedDelegate, new Action(VideoFailedHandler));
		InvokeRepeating("ActiveCountDownTimerHelper", 1f, 0.5f);
	}

	private void Update()
	{
	}

	private void OnDestroy()
	{
		GameModel.changedLanguageDelegate = (GameModel.ChangedLanguageDelegate)Delegate.Remove(GameModel.changedLanguageDelegate, new GameModel.ChangedLanguageDelegate(UpdateLanguage));
	}

	public void SelectHUDTab(HUDTab iHUDTab)
	{
		if (iHUDTab != HUDTab.CustomizeBoss && HUD.isBossCustomizationMenuOpen)
		{
			hud.CloseBossCustomizationMenu();
		}
		if (iHUDTab != 0 && HUD.isWeaponCustomizationMenuOpen)
		{
			hud.CloseWeaponCustomizationMenu();
		}
		if (iHUDTab != HUDTab.Store)
		{
			levelUpButton.gameObject.GetComponent<StarTrailScript>().StopTrail();
			HUD.instance.narrator.UnHighlightScratchCardIcon();
		}
		if (iHUDTab != HUDTab.Boss)
		{
			HUD.instance.narrator.UnHighlightNewBossIcon();
		}
		if (iHUDTab != 0)
		{
			HUD.instance.narrator.UnHighlightWeaponCustomizationIcon();
		}
		weaponPanel.transform.localPosition = TAB_PANEL_OUT_POS;
		stagePanel.transform.localPosition = TAB_PANEL_OUT_POS;
		bossPanel.transform.localPosition = TAB_PANEL_OUT_POS;
		storePanel.transform.localPosition = TAB_PANEL_OUT_POS;
		bossCustomizationPanel.transform.localPosition = TAB_PANEL_OUT_POS;
		weaponTabLabel.Color = COLOR_BROWN;
		stageTabLabel.Color = COLOR_BROWN;
		bossTabLabel.Color = COLOR_BROWN;
		storeTabLabel.Color = COLOR_BROWN;
		bonusSalePanelGO.transform.localPosition = BONUS_SALE_PANEL_OUT_POS;
		switch (iHUDTab)
		{
		case HUDTab.Weapon:
		{
			Vector3 localPosition4 = weaponTab.transform.localPosition;
			localPosition4.z -= 0.05f;
			tabButtonHighlight.transform.localPosition = localPosition4;
			weaponPanel.transform.localPosition = TAB_PANEL_IN_POS;
			weaponTabLabel.Color = COLOR_REGULAR;
			HUD.instance.narrator.CheckAndHighlightWeaponCustomizationIcon();
			break;
		}
		case HUDTab.Boss:
		{
			Vector3 localPosition3 = bossTab.transform.localPosition;
			localPosition3.z -= 0.05f;
			tabButtonHighlight.transform.localPosition = localPosition3;
			bossPanel.transform.localPosition = TAB_PANEL_IN_POS;
			bossTabLabel.Color = COLOR_REGULAR;
			if (GameModel.instance.bossModel.allUserBossCustomizations.Count == 1)
			{
				HUD.instance.narrator.HighlightNewBossIcon();
			}
			break;
		}
		case HUDTab.Stage:
		{
			Vector3 localPosition2 = stageTab.transform.localPosition;
			localPosition2.z -= 0.05f;
			tabButtonHighlight.transform.localPosition = localPosition2;
			stagePanel.transform.localPosition = TAB_PANEL_IN_POS;
			stageTabLabel.Color = COLOR_REGULAR;
			break;
		}
		case HUDTab.Store:
		{
			Vector3 localPosition = storeTab.transform.localPosition;
			localPosition.z -= 0.05f;
			tabButtonHighlight.transform.localPosition = localPosition;
			storePanel.transform.localPosition = TAB_PANEL_IN_POS;
			storeTabLabel.Color = COLOR_REGULAR;
			GameModel.instance.playerModel.SyncPlayerModel(iForceToSync: false);
			newIconStoreTabGO.SetActive(value: false);
			HUD.instance.narrator.CheckAndHighlightScratchCardIcon();
			RefreshNewIconForFreeScratchCard();
			break;
		}
		case HUDTab.CustomizeBoss:
			bossCustomizationPanel.transform.localPosition = TAB_PANEL_IN_POS;
			break;
		}
		currentHUDTab = iHUDTab;
	}

	public void OpenMainMenu()
	{
		GHTool.MoveIn(base.gameObject);
		if (currentHUDTab == HUDTab.Boss && GameModel.instance.bossModel.allUserBossCustomizations.Count == 1)
		{
			HUD.instance.narrator.HighlightNewBossIcon();
		}
		if (currentHUDTab == HUDTab.Weapon)
		{
			HUD.instance.narrator.CheckAndHighlightWeaponCustomizationIcon();
		}
		if (currentHUDTab == HUDTab.Store)
		{
			HUD.instance.narrator.CheckAndHighlightScratchCardIcon();
		}
		uniqueWeaponPanel.CloseUniqueWeaponPanel();
		if (currentHUDTab == HUDTab.Store)
		{
			GameModel.instance.playerModel.SyncPlayerModel(iForceToSync: false);
		}
	}

	public void CloseMainMenu()
	{
		GHTool.MoveOut(base.gameObject);
		uniqueWeaponPanel.CloseUniqueWeaponPanel();
		bonusSalePanelGO.transform.localPosition = BONUS_SALE_PANEL_OUT_POS;
	}

	private void TabButtonHandler(tk2dButton iButton)
	{
		EnumHUDTab component = iButton.gameObject.GetComponent<EnumHUDTab>();
		if (component != null)
		{
			if (component.hudTab == HUDTab.CustomizeBoss)
			{
				if (GameModel.instance.bossModel.currentSelectedBoss.bossIndex != 0)
				{
					if (!isCustomBossTabLoaded)
					{
						isCustomBossTabLoaded = true;
						LoadCustomizeBossTab();
						StartCoroutine(WaitToOpenCustomizationMenu(currentBossCustomizationCategory));
					}
					else
					{
						SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
						hud.OpenBossCustomizationMenu();
						SelectHUDTab(HUDTab.CustomizeBoss);
						SelectBossCustomizationCategory(currentBossCustomizationCategory, currentBossCustomizationCategory);
					}
				}
			}
			else
			{
				SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
				SelectHUDTab(component.hudTab);
			}
		}
		else
		{
			Debug.LogError("Need HUDTabScript for this button: " + iButton.name);
		}
	}

	private void LoadWeaponTab()
	{
		for (int i = 0; i < weaponScrollList.Length; i++)
		{
			WeaponCategory category = (WeaponCategory)i;
			WeaponInfo[] weaponList = gm.GetWeaponList(category);
			for (int j = 0; j < weaponList.Length; j += 2)
			{
				GameObject gameObject = new GameObject().AddComponent<UIListItemContainer>().gameObject;
				gameObject.name = "WeaponContainer" + j;
				gameObject.layer = 8;
				WeaponID weaponID = weaponList[j].weaponID;
				GameObject gameObject2 = UnityEngine.Object.Instantiate(HUD.instance.prefabWeaponMenuItem);
				WeaponMenuItemScript component = gameObject2.GetComponent<WeaponMenuItemScript>();
				component.transform.parent = gameObject.transform;
				component.InitScript(weaponID, WeaponMenuItemClickedHandler);
				gameObject2.transform.localPosition = new Vector3(-0.31f, 0f, 0f);
				weaponMenuItems[(int)weaponID] = component;
				if (j + 1 < weaponList.Length)
				{
					weaponID = weaponList[j + 1].weaponID;
					GameObject gameObject3 = UnityEngine.Object.Instantiate(HUD.instance.prefabWeaponMenuItem);
					WeaponMenuItemScript component2 = gameObject3.GetComponent<WeaponMenuItemScript>();
					component2.transform.parent = gameObject.transform;
					component2.InitScript(weaponID, WeaponMenuItemClickedHandler);
					gameObject3.transform.localPosition = new Vector3(0.31f, 0f, 0f);
					weaponMenuItems[(int)weaponID] = component2;
				}
				weaponScrollList[i].AddItem(gameObject);
			}
		}
	}

	private void WeaponMenuItemClickedHandler(WeaponID iWeaponID)
	{
		ClickWeaponAction(iWeaponID);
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
			if (!HUD.isShowingWorkshop)
			{
				uniqueWeaponPanel.OpenUniqueWeaponPanel();
			}
			break;
		case WeaponLevel.Unlocked:
			if (GameModel.instance.UpgradeWeapon(iWeaponID))
			{
				SoundManager.instance.PlaySound(SoundEnum.soundPurchase);
				PlayScene.instance.RemovePermanentWeapon(iWeaponID);
				ObjectiveModel.instance.CheckOwnedUpgradesObjectives(GameModel.instance.playerModel.playerInfo.totalWeaponsUpgraded);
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
				ExitUpgradeMode();
			}
			else
			{
				PlayScene.instance.GetCurrentBoss().PlayNeedCashAction();
			}
			break;
		case WeaponLevel.Maxed:
			PlayScene.instance.GetBoss().SetBossExpressionWithText(BossExpression.Angry, Localization.GetLocalizedString(66), 0.2f);
			break;
		}
	}

	public void SelectWeapon(WeaponID iWeaponID)
	{
		GameModel instance = GameModel.instance;
		WeaponInfo weaponInfo = instance.GetWeaponInfo(iWeaponID);
		switch (weaponInfo.weaponLevel)
		{
		case WeaponLevel.Locked:
			if (!weaponInfo.requiresParts)
			{
				if (instance.BuyCoinWeapon(iWeaponID))
				{
					SoundManager.instance.PlaySound(SoundEnum.soundPurchase);
					PlayScene.instance.SelectWeapon(iWeaponID);
					if (isInUpgradeMode)
					{
						weaponMenuItems[(int)iWeaponID].ShowUpgradeCost();
					}
					if (HUD.isWeaponCustomizationMenuOpen)
					{
						hud.weaponCustomizationMenu.SwitchWeaponIconTo(weaponInfo.weaponID);
					}
					else
					{
						PlayScene.instance.GetCurrentBoss().SayRandomBossTextWeaponBought();
					}
				}
				else
				{
					PlayScene.instance.GetCurrentBoss().PlayNeedCashAction();
				}
				uniqueWeaponPanel.CloseUniqueWeaponPanel();
			}
			else
			{
				SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
				uniqueWeaponPanel.UpdateUniqueWeaponPanel(iWeaponID);
				uniqueWeaponPanel.OpenUniqueWeaponPanel();
			}
			break;
		case WeaponLevel.Assembling:
			SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
			uniqueWeaponPanel.UpdateUniqueWeaponPanel(iWeaponID);
			uniqueWeaponPanel.OpenUniqueWeaponPanel();
			break;
		case WeaponLevel.Unlocked:
		case WeaponLevel.Maxed:
			PlayScene.instance.SelectWeapon(iWeaponID);
			SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
			if (HUD.isWeaponCustomizationMenuOpen)
			{
				hud.weaponCustomizationMenu.SwitchWeaponIconTo(weaponInfo.weaponID);
			}
			else
			{
				hud.CloseMainMenu();
			}
			break;
		}
		if (weaponInfo.isWeaponNew)
		{
			weaponInfo.ClearNewWeaponStatus();
			if (weaponMenuItems[(int)iWeaponID] != null)
			{
				weaponMenuItems[(int)iWeaponID].HideNewWeaponIcon();
			}
			RefreshNewIconForWeaponCategory(weaponInfo.weaponCategory);
			GameModel.instance.saveModel.SetNeedToSaveWeaponModel();
		}
	}

	private void WeaponCategoryButtonHandler(tk2dButton iButton)
	{
		SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
		EnumWeaponCategory component = iButton.gameObject.GetComponent<EnumWeaponCategory>();
		if (component != null)
		{
			SelectWeaponCategory(component.weaponCategory);
		}
		else
		{
			Debug.LogError("Need EnumWeaponCategory script for this button: " + iButton.name);
		}
	}

	private void SelectWeaponCategory(WeaponCategory iCategory)
	{
		string[] names = Enum.GetNames(typeof(WeaponCategory));
		for (int i = 0; i < names.Length; i++)
		{
			weaponScrollList[i].transform.localPosition = SCROLL_LIST_OUT_POS;
			enumWeaponCategory[i].onSprite.transform.localPosition = WEAPON_CATEGORY_ICON_OUT_POS;
		}
		currentWeaponCategory = iCategory;
		weaponScrollList[(int)iCategory].transform.localPosition = SCROLL_WEAPON_LIST_IN_POS;
		enumWeaponCategory[(int)iCategory].onSprite.transform.localPosition = WEAPON_CATEGORY_ICON_IN_POS;
	}

	private void UpgradeWeaponButtonHandler(tk2dButton iButton)
	{
		SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
		if (!isInUpgradeMode)
		{
			EnterUpgradeMode();
		}
		else
		{
			ExitUpgradeMode();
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
			if (GameModel.isTestMode)
			{
				MonoBehaviour.print("in upgrade mode");
			}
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
		if (HUD.isMainMenuOpen && currentHUDTab != 0)
		{
			EnterUpgradeMode();
		}
	}

	private void ResetButtonHandler(tk2dButton iButton)
	{
		SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
		PlayScene.instance.ResetPlayScene();
		hud.CloseMainMenu();
	}

	private void UpdateCategoryIconHandler(WeaponCategory iWeaponCategory)
	{
		WeaponInfo[] weaponList = GameModel.instance.GetWeaponList(iWeaponCategory);
		for (int i = 0; i < weaponList.Length && !(weaponMenuItems[(int)weaponList[i].weaponID].canAssembleIcon.color == COLOR_REGULAR); i++)
		{
		}
	}

	public void UpdateWeaponMenuIconTimer(WeaponID iWeaponID, string iTime)
	{
		weaponMenuItems[(int)iWeaponID].UpdateWeaponMenuIconTimer(iTime);
	}

	public void ShowNewIconForCategory(WeaponCategory iWeaponCategory)
	{
		weaponCategoryNewSprite[(int)iWeaponCategory].gameObject.SetActive(value: true);
	}

	private void RefreshNewIconForAllWeaponCategory()
	{
		for (int i = 0; i < GHConst.WEAPON_CATEGORY_COUNT; i++)
		{
			RefreshNewIconForWeaponCategory((WeaponCategory)i);
		}
	}

	private void RefreshNewIconForWeaponCategory(WeaponCategory iWeaponCategory)
	{
		bool flag = false;
		for (int i = 0; i < GHConst.WEAPON_ID_COUNT; i++)
		{
			WeaponInfo weaponInfo = GameModel.instance.GetWeaponInfo((WeaponID)i);
			if (weaponInfo != null && weaponInfo.isWeaponNew && iWeaponCategory == weaponInfo.weaponCategory)
			{
				flag = true;
				break;
			}
		}
		if (!flag)
		{
			weaponCategoryNewSprite[(int)iWeaponCategory].gameObject.SetActive(value: false);
		}
	}

	private void DoneAssemblingHandler(WeaponInfo iWeaponInfo)
	{
		weaponMenuItems[(int)iWeaponInfo.weaponID].RemoveTimer();
	}

	private void UpdateXPHandler(float iXP, string OldRank, bool iHasLeveledUp, bool iHasNewRank)
	{
		PlayerInfo playerInfo = GameModel.instance.playerModel.playerInfo;
		levelText.Text = playerInfo.GetLevel() + string.Empty;
		rankText.Text = playerInfo.GetRankTitle();
		float x = iXP / playerInfo.GetCurrentXPTotal() * 100f;
		XPBar.transform.localScale = new Vector3(x, 1f, 1f);
		if (iHasNewRank)
		{
		}
		if (iHasLeveledUp)
		{
			SoundManager.instance.PlaySound(SoundEnum.soundPurchase);
			RefreshLevelUpCost();
			RefreshDailyBossBattleInfo();
		}
	}

	private void WeaponSelectedHandler(WeaponID iWeaponID)
	{
		RefreshWeaponEditButton(iWeaponID);
	}

	private void RefreshWeaponEditButton(WeaponID iWeaponID)
	{
		WeaponInfo weaponInfo = GameModel.instance.GetWeaponInfo(iWeaponID);
		if (weaponInfo != null && iWeaponID != 0)
		{
			GHTool.ChangeSprite(customizeWeaponSprite, "iconWeapon" + iWeaponID);
			Color color = customizeWeaponButtonBG.color;
			Color color2 = customizeWeaponButtonText.Color;
			Color color3 = customizeWeaponButtonBG.color;
			if (weaponInfo.isCustomizable)
			{
				color.a = 1f;
				color2.a = 1f;
				color3.a = 0f;
			}
			else
			{
				color.a = 0.5f;
				color2.a = 0.8f;
				color3.a = 1f;
			}
			customizeWeaponButtonText.Color = color2;
			customizeWeaponNotEditableSprite.color = color3;
		}
	}

	private void LoadBossTab()
	{
		int count = gm.bossModel.allUserBossCustomizations.Count;
		int bossIndex = gm.bossModel.currentSelectedBoss.bossIndex;
		bool flag = false;
		for (int i = 0; i < count; i += 2)
		{
			GameObject gameObject = new GameObject().AddComponent<UIListItemContainer>().gameObject;
			gameObject.name = "BossContainer" + i;
			gameObject.layer = 8;
			GameObject gameObject2 = UnityEngine.Object.Instantiate(HUD.instance.prefabBossMenuItem);
			gameObject2.transform.parent = gameObject.transform;
			gameObject2.transform.localPosition = new Vector3(-0.3f, 0f, 0f);
			BossMenuItemScript component = gameObject2.GetComponent<BossMenuItemScript>();
			BossCustomizationProfile bossCustomizationProfile = gm.bossModel.GetBossCustomizationProfile(i);
			component.InitScript(bossCustomizationProfile, BossMenuItemClickedHandler);
			bossMenuItems.Add(component);
			if (i == bossIndex)
			{
				bossIndicator.transform.parent = gameObject2.transform;
				bossIndicator.transform.localPosition = Vector3.zero;
			}
			if (i + 1 < count)
			{
				GameObject gameObject3 = UnityEngine.Object.Instantiate(HUD.instance.prefabBossMenuItem);
				gameObject3.transform.parent = gameObject.transform;
				gameObject3.transform.localPosition = new Vector3(0.3f, 0f, 0f);
				BossMenuItemScript component2 = gameObject3.GetComponent<BossMenuItemScript>();
				BossCustomizationProfile bossCustomizationProfile2 = gm.bossModel.GetBossCustomizationProfile(i + 1);
				component2.InitScript(bossCustomizationProfile2, BossMenuItemClickedHandler);
				bossMenuItems.Add(component2);
				if (i + 1 == bossIndex)
				{
					bossIndicator.transform.parent = gameObject3.transform;
					bossIndicator.transform.localPosition = Vector3.zero;
				}
			}
			else
			{
				flag = true;
				GameObject gameObject4 = UnityEngine.Object.Instantiate(HUD.instance.prefabBossMenuItemNew);
				gameObject4.transform.parent = gameObject.transform;
				gameObject4.transform.localPosition = new Vector3(0.3f, 0f, 0f);
				BossMenuItemNewScript component3 = gameObject4.GetComponent<BossMenuItemNewScript>();
				component3.InitScript(BossMenuItemNewClickedHandler);
				component3.SetNewBossButton();
				component3.UpdateLanguage(GameModel.language);
				currentAddBossMenuItem = gameObject4;
			}
			bossScrollList.AddItem(gameObject);
		}
		if (!flag)
		{
			GameObject gameObject5 = new GameObject().AddComponent<UIListItemContainer>().gameObject;
			gameObject5.name = "BossContainer";
			gameObject5.layer = 8;
			GameObject gameObject6 = UnityEngine.Object.Instantiate(HUD.instance.prefabBossMenuItemNew);
			gameObject6.transform.parent = gameObject5.transform;
			gameObject6.transform.localPosition = new Vector3(-0.3f, 0f, 0f);
			BossMenuItemNewScript component4 = gameObject6.GetComponent<BossMenuItemNewScript>();
			component4.InitScript(BossMenuItemNewClickedHandler);
			component4.SetNewBossButton();
			component4.UpdateLanguage(GameModel.language);
			bossScrollList.AddItem(gameObject5);
			currentAddBossMenuItem = gameObject6;
		}
	}

	public void AddNewBossToMenu(BossCustomizationProfile iBCP)
	{
		bossScrollList.ClearList(destroy: true);
		bossMenuItems.Clear();
		LoadBossTab();
		ObjectiveModel.instance.CheckOwnedBossObjectives(bossMenuItems.Count);
		bossIndicator.transform.parent = bossMenuItems[bossMenuItems.Count - 1].transform;
		bossIndicator.transform.localPosition = Vector3.zero;
		gm.bossModel.SetSelectedBossCustomizationProfile(bossMenuItems.Count - 1);
		if (!isCustomBossTabLoaded)
		{
			isCustomBossTabLoaded = true;
			LoadCustomizeBossTab();
			StartCoroutine(WaitToOpenCustomizationMenu(BossCustomizationCategory.Eye));
		}
		else
		{
			hud.OpenBossCustomizationMenu();
			SelectHUDTab(HUDTab.CustomizeBoss);
			SelectBossCustomizationCategory(BossCustomizationCategory.Eye, currentBossCustomizationCategory);
		}
	}

	private void BossMenuItemClickedHandler(int iBossIndex)
	{
		ClickBossAction(iBossIndex);
	}

	private void BossMenuItemNewClickedHandler()
	{
		int count = GameModel.instance.bossModel.allUserBossCustomizations.Count;
		if (count == 1)
		{
			BossCustomizationProfile iBCP = GameModel.instance.bossModel.AddNewCustomizationProfile(selectNewProfile: false);
			AddNewBossToMenu(iBCP);
		}
		else
		{
			SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
			hud.OpenBuyBossPanel();
		}
	}

	private void ClickBossAction(int iBossIndex)
	{
		if (gm.bossModel.GetCurrentBossCustomizationProfile().bossIndex != iBossIndex)
		{
			SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
			bossIndicator.transform.parent = bossMenuItems[iBossIndex].transform;
			bossIndicator.transform.localPosition = Vector3.zero;
			gm.bossModel.SetSelectedBossCustomizationProfile(iBossIndex);
		}
		RefreshBossEditButton(iBossIndex);
		PlayScene.instance.SwitchBoss();
		hud.CloseMainMenu();
	}

	public void RefreshBossEditButton(int iBossIndex)
	{
		Color color = customizeBossButtonBG.color;
		Color color2 = customizeBossButtonText.Color;
		Color color3 = customizeBossNotEditableSprite.color;
		if (iBossIndex != 0)
		{
			color.a = 1f;
			color2.a = 1f;
			color3.a = 0f;
		}
		else
		{
			color.a = 0.5f;
			color2.a = 0.8f;
			color3.a = 1f;
		}
		customizeBossButtonText.Color = color2;
		customizeBossNotEditableSprite.color = color3;
	}

	public void UpdateScrollListBoss(BossCustomizationProfile iBCP)
	{
		bossMenuItems[iBCP.bossIndex].UpdateMenuBoss(iBCP);
	}

	private void BossDeathHandler(bool iIsDramaticKill, WeaponID iWeaponID, BodyPart iBodyPart, bool iHadCrown)
	{
		if (!iIsDramaticKill)
		{
			HUD.instance.ShowHeartButton();
		}
		else
		{
			StartCoroutine("ShowHeartButtonSoon");
		}
	}

	private void BossWokeUpHandler()
	{
		HUD.instance.HideHeartButton();
	}

	private IEnumerator ShowHeartButtonSoon()
	{
		yield return new WaitForSeconds(2.2f);
		HUD.instance.ShowHeartButton();
	}

	public void LoadStageTab()
	{
		stageScrollList.ClearList(destroy: true);
		StageInfo[] stageList = gm.stageModel.GetStageList();
		for (int i = 0; i < stageList.Length; i++)
		{
			GameObject gameObject = new GameObject().AddComponent<UIListItemContainer>().gameObject;
			gameObject.name = "StageContainer" + i;
			gameObject.layer = 8;
			StageID stageID = stageList[i].stageID;
			if (stageID != StageID.Secret || ObjectiveModel.instance.prestigeModeCount != 0)
			{
				GameObject gameObject2 = UnityEngine.Object.Instantiate(HUD.instance.prefabStageMenuItem);
				gameObject2.transform.parent = gameObject.transform;
				gameObject2.transform.localPosition = new Vector3(0f, 0f, 0f);
				StageMenuItemScript component = gameObject2.GetComponent<StageMenuItemScript>();
				component.InitScript(stageID);
				stageMenuItems[(int)stageID] = component;
				stageScrollList.AddItem(gameObject);
			}
		}
	}

	public void UpdateStageMenuIconTimer(StageID iStageID, string iTime)
	{
		stageMenuItems[(int)iStageID].UpdateStageMenuIconTimer(iTime);
	}

	protected void LoadStoreTab()
	{
		for (int i = 0; i < bankMenuItems.Length; i++)
		{
			bankMenuItems[i].InitScript((BankItemID)i, BankMenuItemClickedHandler);
			switch (bankMenuItems[i].bankItemID)
			{
			case BankItemID.FreeCoin:
			case BankItemID.Coins1:
			case BankItemID.Coins2:
			case BankItemID.Coins3:
			case BankItemID.Coins4:
			case BankItemID.Coins5:
			case BankItemID.Coins6:
				bankMenuItems[i].transform.localPosition = STORE_COIN_POS;
				break;
			default:
				bankMenuItems[i].transform.localPosition = STORE_DIAMOND_POS;
				break;
			}
			if (bankMenuItems[i].bankItemID == BankItemID.FreeDiamond)
			{
				freeDiamondScript = bankMenuItems[i];
			}
		}
		RefreshDailyBossBattleInfo();
		crownBossButton.AddInputDelegate(CrownBossButtonClickHandler);
		noAdsText.Text = Localization.GetLocalizedString(191);
		RefreshLevelUpCost();
	}

	private void RefreshLevelUpCost()
	{
		RankInfo rankInfo = GameModel.instance.playerModel.playerInfo.GetRankInfo(GameModel.instance.playerModel.playerInfo.GetLevel());
		levelUpCostText.Text = "x" + (int)rankInfo.levelUpCostDiamonds;
	}

	private void RefreshDailyBossBattleInfo()
	{
		instantCrownBossInfo1Text.Text = Localization.GetLocalizedString(158) + ":";
		if (GameModel.instance.isConnectedToGHServer)
		{
			instantCrownBossInfo2Text.Text = GameModel.instance.instantBattleModel.GetTodayInstantBattleInfo2();
		}
		else
		{
			instantCrownBossInfo2Text.Text = Localization.GetLocalizedString(46);
		}
	}

	private void CrownBossButtonClickHandler(ref POINTER_INFO ptr)
	{
		GameObject gameObject = ptr.targetObj.gameObject;
		if (ptr.evt == POINTER_INFO.INPUT_EVENT.TAP)
		{
			HUD.instance.panelModel.CreateCrownBossBattlePanel();
			SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
		}
	}

	private void BankMenuItemClickedHandler(BankItemID iBankItemID)
	{
		SelectBankItem(iBankItemID);
	}

	protected void SelectBankItem(BankItemID iBankItemID)
	{
		MonoBehaviour.print(iBankItemID);
		if (GameModel.instance.HasInternet())
		{
			if (iBankItemID == BankItemID.FreeCoin || iBankItemID == BankItemID.FreeDiamond)
			{
				MakePurchaseIAPHelper(iBankItemID);
			}
			else
			{
				MakePurchaseIAPHelper(iBankItemID);
			}
		}
	}

	private void BonusSaleYESButtonHandler(PanelScript iPanelScript)
	{
		int iBankItemID = (int)iPanelScript.parameter1;
		MakePurchaseIAPHelper((BankItemID)iBankItemID);
	}

	private void MakePurchaseIAPHelper(BankItemID iBankItemID)
	{
		switch (iBankItemID)
		{
		case BankItemID.FreeCoin:
			AdsModel.instance.DoNextFreeCoinAds();
			break;
		case BankItemID.FreeDiamond:
			FreeDiamondsButtonPressed();
			break;
		case BankItemID.Coins1:
			IAPController.instance.PurchaseIAP(IAPItem.coins1);
			break;
		case BankItemID.Diamonds1:
			IAPController.instance.PurchaseIAP(IAPItem.diamonds1);
			break;
		case BankItemID.Coins2:
			IAPController.instance.PurchaseIAP(IAPItem.coins2);
			break;
		case BankItemID.Diamonds2:
			IAPController.instance.PurchaseIAP(IAPItem.diamonds2);
			break;
		case BankItemID.Coins3:
			IAPController.instance.PurchaseIAP(IAPItem.coins3);
			break;
		case BankItemID.Diamonds3:
			IAPController.instance.PurchaseIAP(IAPItem.diamonds3);
			break;
		case BankItemID.Coins4:
			IAPController.instance.PurchaseIAP(IAPItem.coins4);
			break;
		case BankItemID.Diamonds4:
			IAPController.instance.PurchaseIAP(IAPItem.diamonds4);
			break;
		case BankItemID.Coins5:
			IAPController.instance.PurchaseIAP(IAPItem.coins5);
			break;
		case BankItemID.Diamonds5:
			IAPController.instance.PurchaseIAP(IAPItem.diamonds5);
			break;
		case BankItemID.Coins6:
			IAPController.instance.PurchaseIAP(IAPItem.coins6);
			break;
		case BankItemID.Diamonds6:
			IAPController.instance.PurchaseIAP(IAPItem.diamonds6);
			break;
		}
	}

	private void ScratchCardButtonHandler(tk2dButton iButton)
	{
		SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
		if (GameModel.instance.playerModel.playerInfo.GetLevel() >= GHConst.LEVEL_TO_UNLOCK_SCRATCH_CARD)
		{
			HUD.instance.panelModel.CreateScratchCardPanel();
			return;
		}
		PanelScript panelScript = HUD.instance.panelModel.CreateAlertPanel("Scratch Card", "Scratch Card game unlocks at level " + GHConst.LEVEL_TO_UNLOCK_SCRATCH_CARD + ".");
		panelScript.SetTitle(string.Empty);
		panelScript.SetDescription(string.Empty);
		panelScript.SetYesButtonText(string.Empty);
		FontModel fontModel = GameModel.instance.fontModel;
		fontModel.SetAlertPanelTitleFont(panelScript.title);
		fontModel.SetAlertPanelDescriptionFont(panelScript.description);
		fontModel.SetAlertPanelOkayFont(panelScript.yesButtonText);
		panelScript.SetTitle(Localization.GetLocalizedString(196));
		panelScript.SetDescription(Localization.GetLocalizedString(185));
		panelScript.SetYesButtonText(Localization.GetLocalizedString(55));
	}

	private void BuyHeartYesHandler(PanelScript iPanelScript)
	{
		GameModel.instance.playerModel.BuyHeart();
	}

	private void HeartButtonHandler(tk2dButton iButton)
	{
		SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
		PanelScript panelScript = HUD.instance.panelModel.CreateConfirmationPanel(BuyHeartYesHandler, null, null, Localization.GetLocalizedString(195), Localization.GetLocalizedString(194));
		panelScript.SetTitle(string.Empty);
		panelScript.SetDescription(string.Empty);
		panelScript.SetYesButtonText(string.Empty);
		panelScript.SetNoButtonText(string.Empty);
		FontModel fontModel = GameModel.instance.fontModel;
		fontModel.SetAlertPanelTitleFont(panelScript.title);
		fontModel.SetAlertPanelDescriptionFont(panelScript.description);
		fontModel.SetAlertPanelOkayFont(panelScript.yesButtonText);
		fontModel.SetAlertPanelCancelFont(panelScript.noButtonText);
		panelScript.SetTitle(Localization.GetLocalizedString(195));
		panelScript.SetDescription(Localization.GetLocalizedString(194));
		panelScript.SetYesButtonText(Localization.GetLocalizedString(91));
		panelScript.SetNoButtonText(Localization.GetLocalizedString(92));
	}

	private void BuyLevelUpYesHandler(PanelScript iPanelScript)
	{
		leveledUpBefore = true;
		GameModel.instance.playerModel.BuyLevelUp();
	}

	private void LevelUpButtonHandler(tk2dButton iButton)
	{
		SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
		if (GameModel.instance.playerModel.playerInfo.GetLevel() < 100)
		{
			PlayerInfo playerInfo = GameModel.instance.playerModel.playerInfo;
			RankInfo rankInfo = playerInfo.GetRankInfo(playerInfo.GetLevel());
			if (rankInfo != null)
			{
				if (leveledUpBefore)
				{
					GameModel.instance.playerModel.BuyLevelUp();
					return;
				}
				float levelUpCostDiamonds = rankInfo.levelUpCostDiamonds;
				PanelScript panelScript = HUD.instance.panelModel.CreateConfirmationPanel(BuyLevelUpYesHandler, null, null, "Level Up", "Would you like to level up now?\n [" + (int)levelUpCostDiamonds + " diamonds]");
				panelScript.SetTitle(string.Empty);
				panelScript.SetDescription(string.Empty);
				panelScript.SetYesButtonText(string.Empty);
				panelScript.SetNoButtonText(string.Empty);
				FontModel fontModel = GameModel.instance.fontModel;
				fontModel.SetAlertPanelTitleFont(panelScript.title);
				fontModel.SetAlertPanelDescriptionFont(panelScript.description);
				fontModel.SetAlertPanelOkayFont(panelScript.yesButtonText);
				fontModel.SetAlertPanelCancelFont(panelScript.noButtonText);
				panelScript.SetTitle(Localization.GetLocalizedString(154));
				panelScript.SetDescription(Localization.GetLocalizedString(193) + "\n[" + (int)levelUpCostDiamonds + " " + Localization.GetLocalizedString(9) + "]");
				panelScript.SetYesButtonText(Localization.GetLocalizedString(91));
				panelScript.SetNoButtonText(Localization.GetLocalizedString(92));
			}
		}
		else
		{
			SoundManager.instance.PlaySound(SoundEnum.soundFail);
			PlayScene.instance.GetBoss().SetBossExpressionWithText(BossExpression.Ehehe, Localization.GetLocalizedString(190), 0.3f);
		}
	}

	public void ShowInventoryPanel(WeaponPartID iWeaponPartID)
	{
		if (inventoryPanelScript == null)
		{
			inventoryPanelScript = HUD.instance.panelModel.CreateInventoryPanel(WeaponPartID.Gold);
		}
		inventoryPanelScript.gameObject.SetActive(value: true);
		inventoryPanelScript.Highlight(iWeaponPartID);
		inventoryPanelScript.UpdateLanguage(GameModel.language);
	}

	private void InventoryButtonHandler(tk2dButton iButton)
	{
		SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
		ShowInventoryPanel(WeaponPartID.JoeBadge);
	}

	private void NewDailyFreebiesUpdatedHandler()
	{
		Invoke("RefreshDailyBossBattleInfo", 3f);
		RefreshNewIconForFreeScratchCard();
	}

	private void GHConnectionStateChangedHandler(bool iIsConnected)
	{
		RefreshDailyBossBattleInfo();
	}

	public void RefreshNewIconForFreeScratchCard()
	{
		if (GameModel.instance.playerModel.playerInfo.GetLevel() >= GHConst.LEVEL_TO_UNLOCK_SCRATCH_CARD)
		{
			bool active = AdsModel.instance.HasFreeScratchCard();
			newIconStoreTabGO.SetActive(active);
			newIconScratchCardGO.SetActive(active);
		}
	}

	private void IAPSalesStateChangedHandler(bool iIsIAPSalesOn, bool iIsFirstTimeBonus)
	{
		if (iIsIAPSalesOn)
		{
			bonusSalePanelGO.transform.localPosition = BONUS_SALE_PANEL_IN_POS;
		}
		else
		{
			bonusSalePanelGO.transform.localPosition = BONUS_SALE_PANEL_OUT_POS;
		}
		SoundManager.instance.PlaySound(SoundEnum.soundNotificationLoud);
	}

	private void IAPSalesTickHandler(TimeSpan iTimeLeft)
	{
		string text = GHTool.ShowTimeSpanHoursMinutesSeconds(iTimeLeft);
		bonusSaleTimerText.Text = text;
	}

	private void LoadCustomizeBossTab()
	{
		LoadingModel.instance.ShowBusySpin();
		StartCoroutine(LoadCustomizeBossTabSoon());
	}

	private IEnumerator LoadCustomizeBossTabSoon()
	{
		yield return new WaitForSeconds(0.1f);
		for (int i = 0; i < customizeBossScrollList.Length; i++)
		{
			BossCustomizationCategory bossCustomizationCategory = (BossCustomizationCategory)i;
			BossCustomizationInfo[] bossCustomizationList = gm.bossModel.GetBossCustomizationList(bossCustomizationCategory);
			if (bossCustomizationList == null)
			{
				Debug.LogError("Boss Customization List is fucked up. Delete Save File");
				continue;
			}
			int j = 0;
			bool isRatedR = GameModel.isRatedR;
			int num = 1;
			while (j < bossCustomizationList.Length)
			{
				for (; j < bossCustomizationList.Length && bossCustomizationList[j].isRatedR; j++)
				{
					if (isRatedR)
					{
						break;
					}
				}
				GameObject gameObject = new GameObject().AddComponent<UIListItemContainer>().gameObject;
				gameObject.name = "CustomizationContainer" + j;
				gameObject.layer = 8;
				if (j < bossCustomizationList.Length)
				{
					GameObject gameObject2 = UnityEngine.Object.Instantiate(HUD.instance.prefabBossCustomizationMenuItem);
					gameObject2.transform.parent = gameObject.transform;
					gameObject2.transform.localPosition = new Vector3(-0.31f, 0f, 0f);
					BossCustomizationMenuItemScript component = gameObject2.GetComponent<BossCustomizationMenuItemScript>();
					switch (bossCustomizationCategory)
					{
					case BossCustomizationCategory.Beard:
						component.InitScriptForBeard(bossCustomizationList[j].GetBeardID(), num, BossCustomizationMenuItemClickedHandler);
						break;
					case BossCustomizationCategory.BossBase:
						component.InitScriptForBodyBase(bossCustomizationList[j].GetBossBaseID(), num, BossCustomizationMenuItemClickedHandler);
						break;
					case BossCustomizationCategory.Clothing:
						component.InitScriptForClothing(bossCustomizationList[j].GetClothingID(), num, BossCustomizationMenuItemClickedHandler);
						break;
					case BossCustomizationCategory.Eye:
						component.InitScriptForEye(bossCustomizationList[j].GetEyeID(), num, BossCustomizationMenuItemClickedHandler);
						break;
					case BossCustomizationCategory.Glasses:
						component.InitScriptForGlasses(bossCustomizationList[j].GetGlassesID(), num, BossCustomizationMenuItemClickedHandler);
						break;
					case BossCustomizationCategory.Hair:
						component.InitScriptForHair(bossCustomizationList[j].GetHairID(), num, BossCustomizationMenuItemClickedHandler);
						break;
					case BossCustomizationCategory.Hat:
						component.InitScriptForHat(bossCustomizationList[j].GetHatID(), num, BossCustomizationMenuItemClickedHandler);
						break;
					case BossCustomizationCategory.Mouth:
						component.InitScriptForMouth(bossCustomizationList[j].GetMouthID(), num, BossCustomizationMenuItemClickedHandler);
						break;
					case BossCustomizationCategory.Nose:
						component.InitScriptForNose(bossCustomizationList[j].GetNoseID(), num, BossCustomizationMenuItemClickedHandler);
						break;
					case BossCustomizationCategory.Shoe:
						component.InitScriptForShoe(bossCustomizationList[j].GetShoeID(), num, BossCustomizationMenuItemClickedHandler);
						break;
					}
					bossCustomizationMenuItems[(int)bossCustomizationCategory].Add(component);
					j++;
					num++;
				}
				for (; j < bossCustomizationList.Length && bossCustomizationList[j].isRatedR; j++)
				{
					if (isRatedR)
					{
						break;
					}
				}
				if (j < bossCustomizationList.Length)
				{
					GameObject gameObject3 = UnityEngine.Object.Instantiate(HUD.instance.prefabBossCustomizationMenuItem);
					gameObject3.transform.parent = gameObject.transform;
					gameObject3.transform.localPosition = new Vector3(0.31f, 0f, 0f);
					BossCustomizationMenuItemScript component2 = gameObject3.GetComponent<BossCustomizationMenuItemScript>();
					switch (bossCustomizationCategory)
					{
					case BossCustomizationCategory.Beard:
						component2.InitScriptForBeard(bossCustomizationList[j].GetBeardID(), num, BossCustomizationMenuItemClickedHandler);
						break;
					case BossCustomizationCategory.BossBase:
						component2.InitScriptForBodyBase(bossCustomizationList[j].GetBossBaseID(), num, BossCustomizationMenuItemClickedHandler);
						break;
					case BossCustomizationCategory.Clothing:
						component2.InitScriptForClothing(bossCustomizationList[j].GetClothingID(), num, BossCustomizationMenuItemClickedHandler);
						break;
					case BossCustomizationCategory.Eye:
						component2.InitScriptForEye(bossCustomizationList[j].GetEyeID(), num, BossCustomizationMenuItemClickedHandler);
						break;
					case BossCustomizationCategory.Glasses:
						component2.InitScriptForGlasses(bossCustomizationList[j].GetGlassesID(), num, BossCustomizationMenuItemClickedHandler);
						break;
					case BossCustomizationCategory.Hair:
						component2.InitScriptForHair(bossCustomizationList[j].GetHairID(), num, BossCustomizationMenuItemClickedHandler);
						break;
					case BossCustomizationCategory.Hat:
						component2.InitScriptForHat(bossCustomizationList[j].GetHatID(), num, BossCustomizationMenuItemClickedHandler);
						break;
					case BossCustomizationCategory.Mouth:
						component2.InitScriptForMouth(bossCustomizationList[j].GetMouthID(), num, BossCustomizationMenuItemClickedHandler);
						break;
					case BossCustomizationCategory.Nose:
						component2.InitScriptForNose(bossCustomizationList[j].GetNoseID(), num, BossCustomizationMenuItemClickedHandler);
						break;
					case BossCustomizationCategory.Shoe:
						component2.InitScriptForShoe(bossCustomizationList[j].GetShoeID(), num, BossCustomizationMenuItemClickedHandler);
						break;
					}
					bossCustomizationMenuItems[(int)bossCustomizationCategory].Add(component2);
					j++;
					num++;
				}
				if (customizeBossScrollList[i] == null)
				{
					Debug.LogError("customizeBossScrollList[" + i + "] is NULL!");
				}
				else
				{
					customizeBossScrollList[i].AddItem(gameObject);
				}
			}
		}
		yield return new WaitForSeconds(1f);
		LoadingModel.instance.StopBusySpin();
	}

	private void BossCustomizationMenuItemClickedHandler(BossCustomizationCategory iCategory, int iID)
	{
		ClickBossCustomizationAction(iCategory, iID);
	}

	public void ClickBossCustomizationAction(BossCustomizationCategory iCategory, int iID)
	{
		BossCustomizationInfo info = bossCustomizationMenuItems[(int)iCategory][iID].GetInfo();
		if (info.isUnlocked)
		{
			switch (iCategory)
			{
			case BossCustomizationCategory.Beard:
				hud.bossCustomizationMenu.bossIcon.ShowBeardLWF(info.GetBeardID());
				BossCustomizationMenuItemClick(BossCustomizationCategory.Beard, iID);
				break;
			case BossCustomizationCategory.BossBase:
				hud.bossCustomizationMenu.bossIcon.ShowAllBaseLWF(info.GetBossBaseID());
				BossCustomizationMenuItemClick(BossCustomizationCategory.BossBase, iID);
				break;
			case BossCustomizationCategory.Clothing:
				hud.bossCustomizationMenu.bossIcon.ShowClothesLWF(info.GetClothingID());
				BossCustomizationMenuItemClick(BossCustomizationCategory.Clothing, iID);
				break;
			case BossCustomizationCategory.Eye:
				hud.bossCustomizationMenu.bossIcon.ShowEyeLWF(info.GetEyeID());
				hud.bossCustomizationMenu.bossIcon.ShowEyeBrowLWF(info.GetEyeID());
				BossCustomizationMenuItemClick(BossCustomizationCategory.Eye, iID);
				break;
			case BossCustomizationCategory.Glasses:
				hud.bossCustomizationMenu.bossIcon.ShowGlassesLWF(info.GetGlassesID());
				BossCustomizationMenuItemClick(BossCustomizationCategory.Glasses, iID);
				break;
			case BossCustomizationCategory.Hair:
				hud.bossCustomizationMenu.bossIcon.ShowHairLWF(info.GetHairID());
				BossCustomizationMenuItemClick(BossCustomizationCategory.Hair, iID);
				break;
			case BossCustomizationCategory.Hat:
				hud.bossCustomizationMenu.bossIcon.ShowHatLWF(info.GetHatID());
				BossCustomizationMenuItemClick(BossCustomizationCategory.Hat, iID);
				break;
			case BossCustomizationCategory.Mouth:
				hud.bossCustomizationMenu.bossIcon.ShowMouthLWF(info.GetMouthID());
				BossCustomizationMenuItemClick(BossCustomizationCategory.Mouth, iID);
				break;
			case BossCustomizationCategory.Nose:
				hud.bossCustomizationMenu.bossIcon.ShowNoseLWF(info.GetNoseID());
				BossCustomizationMenuItemClick(BossCustomizationCategory.Nose, iID);
				break;
			case BossCustomizationCategory.Shoe:
				hud.bossCustomizationMenu.bossIcon.ShowShoesLWF(info.GetShoeID());
				BossCustomizationMenuItemClick(BossCustomizationCategory.Shoe, iID);
				break;
			}
		}
		else
		{
			lockedSelectedItem = bossCustomizationMenuItems[(int)iCategory][iID];
			lockedSelectedItemMenuID = iID;
			BossCustomizationInfo info2 = bossCustomizationMenuItems[(int)iCategory][iID].GetInfo();
			float costCoin = info2.costCoin;
			float iDiamondCost = costCoin / 20f;
			hud.OpenLockedCustomizationPanel(info2.levelToUnlock, iDiamondCost);
		}
	}

	private void BossCustomizationMenuItemClick(BossCustomizationCategory iCategory, int index)
	{
		if (selectedItem != bossCustomizationMenuItems[(int)iCategory][index])
		{
			if ((bool)selectedItem)
			{
				selectedItem.HideBuyIcon();
				hud.bossCustomizationMenu.HideBuyButton();
			}
			selectedItem = bossCustomizationMenuItems[(int)iCategory][index];
			MoveIndicatorTo(selectedItem);
			selectedItem.GetInfo().IsNew(iIsNew: false);
			selectedItem.HideNewIcon();
			SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
			if (selectedItem.GetInfo().isUnlocked)
			{
				if (selectedItem.GetInfo().isBought)
				{
					equippedItem = selectedItem;
					ApplyCustomizationChangeToCurrentBoss(selectedItem.GetInfo());
				}
				else
				{
					selectedItem.ShowBuyIcon();
					if (selectedItem.GetInfo().IsCostDiamonds())
					{
						hud.bossCustomizationMenu.ShowBuyButton(iIsCoin: false, selectedItem.GetInfo().costDiamond);
					}
					else
					{
						hud.bossCustomizationMenu.ShowBuyButton(iIsCoin: true, selectedItem.GetInfo().costCoin);
					}
				}
			}
		}
		else if (selectedItem.GetInfo().isUnlocked && !selectedItem.GetInfo().isBought)
		{
			bool iInstantDiamondBuy = false;
			BuySelectedCustomization(iInstantDiamondBuy);
		}
		GameModel.instance.UnloadUnusedAssetSoon(1f);
	}

	private void BossCustomizationCategoryButtonHandler(tk2dButton iButton)
	{
		EnumBossCustomizationCategory component = iButton.gameObject.GetComponent<EnumBossCustomizationCategory>();
		if (component != null)
		{
			if (component.category != currentBossCustomizationCategory)
			{
				SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
				SelectBossCustomizationCategory(component.category, currentBossCustomizationCategory);
			}
		}
		else
		{
			Debug.LogError("Need EnumBossCustomizationCategory script for this button: " + iButton.name);
		}
	}

	private void SelectBossCustomizationCategory(BossCustomizationCategory iToCategory, BossCustomizationCategory iFromCategory)
	{
		for (int i = 0; i < bossCustomizationCategoryButton.Length; i++)
		{
			EnumBossCustomizationCategory component = bossCustomizationCategoryButton[i].gameObject.GetComponent<EnumBossCustomizationCategory>();
			BossCustomizationCategory category = component.category;
			if (category == iToCategory)
			{
				component.TurnButtonTo(On: true);
			}
			else
			{
				component.TurnButtonTo(On: false);
			}
		}
		if (selectedItem != equippedItem)
		{
			selectedItem.HideBuyIcon();
			switch (iFromCategory)
			{
			case BossCustomizationCategory.Beard:
				hud.bossCustomizationMenu.bossIcon.ShowBeardLWF(gm.bossModel.GetCurrentBossCustomizationProfile().beardID);
				break;
			case BossCustomizationCategory.BossBase:
				hud.bossCustomizationMenu.bossIcon.ShowAllBaseLWF(gm.bossModel.GetCurrentBossCustomizationProfile().bossBaseID);
				break;
			case BossCustomizationCategory.Clothing:
				hud.bossCustomizationMenu.bossIcon.ShowClothesLWF(gm.bossModel.GetCurrentBossCustomizationProfile().clothingID);
				break;
			case BossCustomizationCategory.Eye:
				hud.bossCustomizationMenu.bossIcon.ShowEyeLWF(gm.bossModel.GetCurrentBossCustomizationProfile().eyeID);
				break;
			case BossCustomizationCategory.Glasses:
				hud.bossCustomizationMenu.bossIcon.ShowGlassesLWF(gm.bossModel.GetCurrentBossCustomizationProfile().glassesID);
				break;
			case BossCustomizationCategory.Hair:
				hud.bossCustomizationMenu.bossIcon.ShowHairLWF(gm.bossModel.GetCurrentBossCustomizationProfile().hairID);
				break;
			case BossCustomizationCategory.Hat:
				hud.bossCustomizationMenu.bossIcon.ShowHatLWF(gm.bossModel.GetCurrentBossCustomizationProfile().hatID);
				break;
			case BossCustomizationCategory.Mouth:
				hud.bossCustomizationMenu.bossIcon.ShowMouthLWF(gm.bossModel.GetCurrentBossCustomizationProfile().mouthID);
				break;
			case BossCustomizationCategory.Nose:
				hud.bossCustomizationMenu.bossIcon.ShowNoseLWF(gm.bossModel.GetCurrentBossCustomizationProfile().noseID);
				break;
			case BossCustomizationCategory.Shoe:
				hud.bossCustomizationMenu.bossIcon.ShowShoesLWF(gm.bossModel.GetCurrentBossCustomizationProfile().shoeID);
				break;
			}
		}
		int index = 0;
		int num = 0;
		switch (iToCategory)
		{
		case BossCustomizationCategory.Beard:
		{
			BeardID beardID = gm.bossModel.GetCurrentBossCustomizationProfile().beardID;
			foreach (BossCustomizationMenuItemScript item in bossCustomizationMenuItems[3])
			{
				BossCustomizationInfo info10 = item.GetInfo();
				if (info10.GetBeardID() == beardID)
				{
					index = num;
					break;
				}
				num++;
			}
			break;
		}
		case BossCustomizationCategory.BossBase:
		{
			BossBaseID bossBaseID = gm.bossModel.GetCurrentBossCustomizationProfile().bossBaseID;
			foreach (BossCustomizationMenuItemScript item2 in bossCustomizationMenuItems[0])
			{
				BossCustomizationInfo info9 = item2.GetInfo();
				if (info9.GetBossBaseID() == bossBaseID)
				{
					index = num;
					break;
				}
				num++;
			}
			break;
		}
		case BossCustomizationCategory.Clothing:
		{
			ClothingID clothingID = gm.bossModel.GetCurrentBossCustomizationProfile().clothingID;
			foreach (BossCustomizationMenuItemScript item3 in bossCustomizationMenuItems[1])
			{
				BossCustomizationInfo info8 = item3.GetInfo();
				if (info8.GetClothingID() == clothingID)
				{
					index = num;
					break;
				}
				num++;
			}
			break;
		}
		case BossCustomizationCategory.Eye:
		{
			EyeID eyeID = gm.bossModel.GetCurrentBossCustomizationProfile().eyeID;
			foreach (BossCustomizationMenuItemScript item4 in bossCustomizationMenuItems[4])
			{
				BossCustomizationInfo info7 = item4.GetInfo();
				if (info7.GetEyeID() == eyeID)
				{
					index = num;
					break;
				}
				num++;
			}
			break;
		}
		case BossCustomizationCategory.Glasses:
		{
			GlassesID glassesID = gm.bossModel.GetCurrentBossCustomizationProfile().glassesID;
			foreach (BossCustomizationMenuItemScript item5 in bossCustomizationMenuItems[5])
			{
				BossCustomizationInfo info6 = item5.GetInfo();
				if (info6.GetGlassesID() == glassesID)
				{
					index = num;
					break;
				}
				num++;
			}
			break;
		}
		case BossCustomizationCategory.Hair:
		{
			HairID hairID = gm.bossModel.GetCurrentBossCustomizationProfile().hairID;
			foreach (BossCustomizationMenuItemScript item6 in bossCustomizationMenuItems[6])
			{
				BossCustomizationInfo info5 = item6.GetInfo();
				if (info5.GetHairID() == hairID)
				{
					index = num;
					break;
				}
				num++;
			}
			break;
		}
		case BossCustomizationCategory.Hat:
		{
			HatID hatID = gm.bossModel.GetCurrentBossCustomizationProfile().hatID;
			foreach (BossCustomizationMenuItemScript item7 in bossCustomizationMenuItems[9])
			{
				BossCustomizationInfo info4 = item7.GetInfo();
				if (info4.GetHatID() == hatID)
				{
					index = num;
					break;
				}
				num++;
			}
			break;
		}
		case BossCustomizationCategory.Mouth:
		{
			MouthID mouthID = gm.bossModel.GetCurrentBossCustomizationProfile().mouthID;
			foreach (BossCustomizationMenuItemScript item8 in bossCustomizationMenuItems[7])
			{
				BossCustomizationInfo info3 = item8.GetInfo();
				if (info3.GetMouthID() == mouthID)
				{
					index = num;
					break;
				}
				num++;
			}
			break;
		}
		case BossCustomizationCategory.Nose:
		{
			NoseID noseID = gm.bossModel.GetCurrentBossCustomizationProfile().noseID;
			foreach (BossCustomizationMenuItemScript item9 in bossCustomizationMenuItems[8])
			{
				BossCustomizationInfo info2 = item9.GetInfo();
				if (info2.GetNoseID() == noseID)
				{
					index = num;
					break;
				}
				num++;
			}
			break;
		}
		case BossCustomizationCategory.Shoe:
		{
			ShoeID shoeID = gm.bossModel.GetCurrentBossCustomizationProfile().shoeID;
			foreach (BossCustomizationMenuItemScript item10 in bossCustomizationMenuItems[2])
			{
				BossCustomizationInfo info = item10.GetInfo();
				if (info.GetShoeID() == shoeID)
				{
					index = num;
					break;
				}
				num++;
			}
			break;
		}
		}
		equippedItem = bossCustomizationMenuItems[(int)iToCategory][index];
		selectedItem = equippedItem;
		MoveIndicatorTo(selectedItem);
		if ((bool)hud.bossCustomizationMenu)
		{
			hud.bossCustomizationMenu.HideBuyButton();
		}
		for (int j = 0; j < customizeBossScrollList.Length; j++)
		{
			customizeBossScrollList[j].transform.localPosition = SCROLL_LIST_OUT_POS;
		}
		currentBossCustomizationCategory = iToCategory;
		customizeBossScrollList[(int)iToCategory].transform.localPosition = SCROLL_BOSS_EDIT_LIST_IN_POS;
	}

	private void MoveIndicatorTo(BossCustomizationMenuItemScript iMenuItemScript)
	{
		Transform transform = iMenuItemScript.gameObject.transform;
		bossCustomizationIndicator.transform.parent = transform;
		bossCustomizationIndicator.transform.position = transform.position;
	}

	private void ApplyCustomizationChangeToCurrentBoss(BossCustomizationInfo iBossCustomizationInfo)
	{
		switch (iBossCustomizationInfo.bossCustomizationCategory)
		{
		case BossCustomizationCategory.Beard:
			gm.bossModel.currentSelectedBoss.UpdateBeard(iBossCustomizationInfo.GetBeardID());
			break;
		case BossCustomizationCategory.BossBase:
			gm.bossModel.currentSelectedBoss.UpdateBossBase(iBossCustomizationInfo.GetBossBaseID());
			break;
		case BossCustomizationCategory.Clothing:
			gm.bossModel.currentSelectedBoss.UpdateClothing(iBossCustomizationInfo.GetClothingID());
			break;
		case BossCustomizationCategory.Eye:
			gm.bossModel.currentSelectedBoss.UpdateEye(iBossCustomizationInfo.GetEyeID());
			break;
		case BossCustomizationCategory.Glasses:
			gm.bossModel.currentSelectedBoss.UpdateGlasses(iBossCustomizationInfo.GetGlassesID());
			break;
		case BossCustomizationCategory.Hair:
			gm.bossModel.currentSelectedBoss.UpdateHair(iBossCustomizationInfo.GetHairID());
			break;
		case BossCustomizationCategory.Hat:
			gm.bossModel.currentSelectedBoss.UpdateHat(iBossCustomizationInfo.GetHatID());
			break;
		case BossCustomizationCategory.Mouth:
			gm.bossModel.currentSelectedBoss.UpdateMouth(iBossCustomizationInfo.GetMouthID());
			break;
		case BossCustomizationCategory.Nose:
			gm.bossModel.currentSelectedBoss.UpdateNose(iBossCustomizationInfo.GetNoseID());
			break;
		case BossCustomizationCategory.Shoe:
			gm.bossModel.currentSelectedBoss.UpdateShoes(iBossCustomizationInfo.GetShoeID());
			break;
		}
	}

	public void BuySelectedCustomization(bool iInstantDiamondBuy)
	{
		BossCustomizationInfo info = selectedItem.GetInfo();
		bool iInstantDiamondBuy2 = false;
		if (gm.bossModel.PurchaseCustomization(info, iInstantDiamondBuy2))
		{
			SoundManager.instance.PlaySound(SoundEnum.soundPurchase);
			selectedItem.HideBuyIcon();
			selectedItem.HideTag();
			hud.bossCustomizationMenu.HideBuyButton();
			equippedItem = selectedItem;
			ApplyCustomizationChangeToCurrentBoss(selectedItem.GetInfo());
		}
	}

	public void BuySelectedCustomizationWithDiamond()
	{
		BossCustomizationInfo info = lockedSelectedItem.GetInfo();
		bool iInstantDiamondBuy = true;
		if (gm.bossModel.PurchaseCustomization(info, iInstantDiamondBuy))
		{
			SoundManager.instance.PlaySound(SoundEnum.soundPurchase);
			lockedSelectedItem.HideBuyIcon();
			lockedSelectedItem.HideTag();
			lockedSelectedItem.HideLockedIcon();
			hud.bossCustomizationMenu.HideBuyButton();
			equippedItem = lockedSelectedItem;
			ApplyCustomizationChangeToCurrentBoss(info);
			BossCustomizationMenuItemClick(info.bossCustomizationCategory, lockedSelectedItemMenuID);
			switch (info.bossCustomizationCategory)
			{
			case BossCustomizationCategory.Beard:
				hud.bossCustomizationMenu.bossIcon.ShowBeardLWF(info.GetBeardID());
				break;
			case BossCustomizationCategory.BossBase:
				hud.bossCustomizationMenu.bossIcon.ShowAllBaseLWF(info.GetBossBaseID());
				break;
			case BossCustomizationCategory.Clothing:
				hud.bossCustomizationMenu.bossIcon.ShowClothesLWF(info.GetClothingID());
				break;
			case BossCustomizationCategory.Eye:
				hud.bossCustomizationMenu.bossIcon.ShowEyeLWF(info.GetEyeID());
				hud.bossCustomizationMenu.bossIcon.ShowEyeBrowLWF(info.GetEyeID());
				break;
			case BossCustomizationCategory.Glasses:
				hud.bossCustomizationMenu.bossIcon.ShowGlassesLWF(info.GetGlassesID());
				break;
			case BossCustomizationCategory.Hair:
				hud.bossCustomizationMenu.bossIcon.ShowHairLWF(info.GetHairID());
				break;
			case BossCustomizationCategory.Hat:
				hud.bossCustomizationMenu.bossIcon.ShowHatLWF(info.GetHatID());
				break;
			case BossCustomizationCategory.Mouth:
				hud.bossCustomizationMenu.bossIcon.ShowMouthLWF(info.GetMouthID());
				break;
			case BossCustomizationCategory.Nose:
				hud.bossCustomizationMenu.bossIcon.ShowNoseLWF(info.GetNoseID());
				break;
			case BossCustomizationCategory.Shoe:
				hud.bossCustomizationMenu.bossIcon.ShowShoesLWF(info.GetShoeID());
				break;
			}
		}
	}

	private void CloseBossCustomizationMenuButtonHandler(tk2dButton iButton)
	{
		hud.CloseBossCustomizationMenu();
	}

	private IEnumerator WaitToOpenCustomizationMenu(BossCustomizationCategory iCategory)
	{
		yield return new WaitForSeconds(1f);
		SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
		hud.OpenBossCustomizationMenu();
		SelectHUDTab(HUDTab.CustomizeBoss);
		SelectBossCustomizationCategory(iCategory, currentBossCustomizationCategory);
	}

	public void ShowNewIconCustomizationCategory(BossCustomizationCategory iCategory)
	{
		customizationCategoryNewSprite[(int)iCategory].gameObject.SetActive(value: true);
	}

	public void CheckNewIconCustomizationCategory(BossCustomizationCategory iCategory)
	{
		switch (iCategory)
		{
		case BossCustomizationCategory.Beard:
			if (!GameModel.instance.bossModel.beardNewStates.ContainsValue(value: true))
			{
				customizationCategoryNewSprite[(int)iCategory].gameObject.SetActive(value: false);
			}
			break;
		case BossCustomizationCategory.BossBase:
			if (!GameModel.instance.bossModel.beardNewStates.ContainsValue(value: true))
			{
				customizationCategoryNewSprite[(int)iCategory].gameObject.SetActive(value: false);
			}
			break;
		case BossCustomizationCategory.Clothing:
			if (!GameModel.instance.bossModel.clothingNewStates.ContainsValue(value: true))
			{
				customizationCategoryNewSprite[(int)iCategory].gameObject.SetActive(value: false);
			}
			break;
		case BossCustomizationCategory.Eye:
			if (!GameModel.instance.bossModel.eyeNewStates.ContainsValue(value: true))
			{
				customizationCategoryNewSprite[(int)iCategory].gameObject.SetActive(value: false);
			}
			break;
		case BossCustomizationCategory.Glasses:
			if (!GameModel.instance.bossModel.glassesNewStates.ContainsValue(value: true))
			{
				customizationCategoryNewSprite[(int)iCategory].gameObject.SetActive(value: false);
			}
			break;
		case BossCustomizationCategory.Hair:
			if (!GameModel.instance.bossModel.hairNewStates.ContainsValue(value: true))
			{
				customizationCategoryNewSprite[(int)iCategory].gameObject.SetActive(value: false);
			}
			break;
		case BossCustomizationCategory.Hat:
			if (!GameModel.instance.bossModel.hatNewStates.ContainsValue(value: true))
			{
				customizationCategoryNewSprite[(int)iCategory].gameObject.SetActive(value: false);
			}
			break;
		case BossCustomizationCategory.Mouth:
			if (!GameModel.instance.bossModel.mouthNewStates.ContainsValue(value: true))
			{
				customizationCategoryNewSprite[(int)iCategory].gameObject.SetActive(value: false);
			}
			break;
		case BossCustomizationCategory.Nose:
			if (!GameModel.instance.bossModel.noseNewStates.ContainsValue(value: true))
			{
				customizationCategoryNewSprite[(int)iCategory].gameObject.SetActive(value: false);
			}
			break;
		case BossCustomizationCategory.Shoe:
			if (!GameModel.instance.bossModel.shoeNewStates.ContainsValue(value: true))
			{
				customizationCategoryNewSprite[(int)iCategory].gameObject.SetActive(value: false);
			}
			break;
		}
	}

	private void UpdateLanguage(Language iLanguage)
	{
		weaponTabLabel.Text = string.Empty;
		stageTabLabel.Text = string.Empty;
		bossTabLabel.Text = string.Empty;
		storeTabLabel.Text = string.Empty;
		customizeWeaponButtonText.Text = string.Empty;
		customizeBossButtonText.Text = string.Empty;
		rankText.Text = string.Empty;
		instantCrownBossInfo1Text.Text = string.Empty;
		instantCrownBossInfo2Text.Text = string.Empty;
		noAdsText.Text = string.Empty;
		scratchCardLabel.Text = string.Empty;
		levelUpCostLabel.Text = string.Empty;
		bankMenuItems[0].itemPrice.Text = string.Empty;
		bankMenuItems[1].itemPrice.Text = string.Empty;
		HUD.instance.freeCoinText.Text = string.Empty;
		bonusSaleTitleText.Text = string.Empty;
		bonusSaleDescriptionText.Text = string.Empty;
		FontModel fontModel = GameModel.instance.fontModel;
		fontModel.SetHUDTabFont(weaponTabLabel);
		fontModel.SetHUDTabFont(stageTabLabel);
		fontModel.SetHUDTabFont(bossTabLabel);
		fontModel.SetHUDTabFont(storeTabLabel);
		fontModel.SetHUDRankFont(rankText);
		fontModel.SetHUDEditWeaponAndBossFont(customizeWeaponButtonText);
		fontModel.SetHUDEditWeaponAndBossFont(customizeBossButtonText);
		fontModel.SetHUDCrownBossScheduleFont(instantCrownBossInfo1Text);
		fontModel.SetHUDCrownBossSchedule2Font(instantCrownBossInfo2Text);
		fontModel.SetHUDNoAdsFont(noAdsText);
		fontModel.SetHUDLevelUpFont(levelUpCostLabel);
		fontModel.SetHUDStoreIconFont(bankMenuItems[0].itemPrice);
		fontModel.SetHUDStoreIconFont(bankMenuItems[1].itemPrice);
		fontModel.SetHUDScratchCardFont(scratchCardLabel);
		fontModel.SetHUDFlurryFreeCoinFont(HUD.instance.freeCoinText);
		fontModel.SetDefaultMyraidFont(bonusSaleTitleText);
		fontModel.SetDefaultMyraidFont(bonusSaleDescriptionText);
		weaponTabLabel.Text = Localization.GetLocalizedString(101);
		bossTabLabel.Text = Localization.GetLocalizedString(102);
		stageTabLabel.Text = Localization.GetLocalizedString(155);
		storeTabLabel.Text = Localization.GetLocalizedString(103);
		customizeWeaponButtonText.Text = Localization.GetLocalizedString(141);
		customizeBossButtonText.Text = Localization.GetLocalizedString(141);
		PlayerInfo playerInfo = GameModel.instance.playerModel.playerInfo;
		rankText.Text = playerInfo.GetRankTitle();
		instantCrownBossInfo1Text.Text = Localization.GetLocalizedString(158);
		noAdsText.Text = Localization.GetLocalizedString(191);
		scratchCardLabel.Text = Localization.GetLocalizedString(153);
		levelUpCostLabel.Text = Localization.GetLocalizedString(154);
		bankMenuItems[0].itemPrice.Text = Localization.GetLocalizedString(126);
		bankMenuItems[1].itemPrice.Text = Localization.GetLocalizedString(126);
		HUD.instance.freeCoinText.Text = Localization.GetLocalizedString(126);
		bonusSaleTitleText.Text = Localization.GetLocalizedString(225);
		bonusSaleDescriptionText.Text = Localization.GetLocalizedString(221);
		if (GameModel.instance.isConnectedToGHServer)
		{
			instantCrownBossInfo2Text.Text = GameModel.instance.instantBattleModel.GetTodayInstantBattleInfo2();
		}
		else
		{
			instantCrownBossInfo2Text.Text = Localization.GetLocalizedString(46);
		}
		if (GameModel.isTestMode)
		{
			testModeText.Text = "Test: " + iLanguage;
		}
		else
		{
			testModeText.Text = string.Empty;
		}
	}

	public void FreeDiamondsButtonPressed()
	{
		SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
		AdsModel.instance.FreeDiamondButtonAction();
	}

	private void ActiveCountDownTimerHelper()
	{
		if (!GameModel.instance.isGameLoaded)
		{
			return;
		}
		PlayerInfo playerInfo = GameModel.instance.playerModel.playerInfo;
		TimeSpan timeSpan = new TimeSpan(playerInfo.freeVideoTime - DateTime.UtcNow.Ticks);
		if (playerInfo.videoCount < GameModel.instance.serverVars.videoMaxPerCycle)
		{
			freeDiamondScript.itemPrice.Text = Localization.GetLocalizedString("FREE");
		}
		else
		{
			freeDiamondScript.itemPrice.Text = timeSpan.Minutes.ToString("00") + ":" + timeSpan.Seconds.ToString("00");
			if (timeSpan.Hours > 0)
			{
				freeDiamondScript.itemPrice.Text = timeSpan.Hours.ToString("0") + timeSpan.Minutes.ToString("00") + ":" + timeSpan.Seconds.ToString("00");
			}
		}
		if (timeSpan <= TimeSpan.Zero)
		{
			playerInfo.videoCount = 0;
		}
	}

	private void VideoWatchedHandler()
	{
		PlayerInfo playerInfo = GameModel.instance.playerModel.playerInfo;
		playerInfo.videoCount++;
		if (playerInfo.videoCount == 1)
		{
			playerInfo.UpdateNextFreeVideoTime();
		}
		PlayScene.instance.DropDiamondsOnGround(GameModel.instance.serverVars.diamondsPerVideo);
		MakeVideoButtonActive();
	}

	private void VideoFailedHandler()
	{
		MakeVideoButtonActive();
	}

	private void MakeVideoButtonActive()
	{
		isFreeDiamondPressed = false;
	}
}
