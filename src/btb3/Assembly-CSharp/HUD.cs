using System;
using System.Collections;
using UnityEngine;

public class HUD : MonoBehaviour
{
	public delegate void MainMenuStateChangedDelegate(bool iIsMenuOpen);

	private static HUD sharedInstance;

	private Vector3 WEAPON_CUSTOMIZATION_MENU_IN_POS = new Vector3(-2.46f, -0.185f, 4f);

	private Vector3 WEAPON_CUSTOMIZATION_MENU_OUT_POS = new Vector3(1.23f, -0.185f, 4f);

	private Vector3 BOSS_CUSTOMIZATION_MENU_IN_POS = new Vector3(-2.1f, -0.21f, 5f);

	private Vector3 BOSS_CUSTOMIZATION_MENU_OUT_POS = new Vector3(1.23f, -0.21f, 5f);

	private Vector3 OBJECTIVE_NEW_ICON_POS = new Vector3(-0.0031f, 0f, -0.001f);

	public PanelModel panelModel;

	public Camera hudCamera;

	public GameObject mainMenuGO;

	public GameObject weaponCustomizationMenuGO;

	public GameObject bossCustomizationMenuGO;

	public GameObject statsBarGO;

	public GameObject playerRankGO;

	public GameObject multiplierBar;

	public Narrator narrator;

	public tk2dButton openMenuButton;

	public tk2dButton closeMenuButton;

	public tk2dButton openBossCustomizationMenuButton;

	public tk2dButton openWeaponCustomizationMenuButton;

	public tk2dButton heartMenuButton;

	public tk2dButton optionButton;

	public tk2dButton objectiveButton;

	public tk2dBaseSprite objectiveCompleteIcon;

	public tk2dButton instantCrownBossButton;

	public tk2dButton freeCoinButton;

	public SpriteText freeCoinText;

	public SpriteText freeCoinAmountText;

	public SpriteText coinText;

	public SpriteText diamondText;

	public SpriteText heartText;

	public GameObject blackBoxTopGO;

	public GameObject blackBoxBottomGO;

	public GameObject prefabWeaponMenuItem;

	public GameObject prefabBossMenuItem;

	public GameObject prefabStageMenuItem;

	public GameObject prefabBossMenuItemNew;

	public GameObject prefabBossCustomizationMenuItem;

	public GameObject prefabNewBossPanel;

	public GameObject prefabWhatsNewPanel;

	private Vector3 OPTION_PANEL_IN_POS = new Vector3(0f, 0f, -29f);

	public static MainMenuStateChangedDelegate mainMenuStateChangedDelegate;

	private bool isShowingFreeCoinVideo;

	public static HUD instance => sharedInstance;

	public MainMenuScript mainMenu { get; private set; }

	public WeaponCustomizationMenuScript weaponCustomizationMenu { get; private set; }

	public BossCustomizationMenuScript bossCustomizationMenu { get; private set; }

	public static bool isMainMenuOpen { get; private set; }

	public static bool isWeaponCustomizationMenuOpen { get; private set; }

	public static bool isBossCustomizationMenuOpen { get; private set; }

	public static bool isShowingWorkshop { get; private set; }

	private void Awake()
	{
		sharedInstance = this;
		mainMenu = mainMenuGO.GetComponent<MainMenuScript>();
		weaponCustomizationMenu = weaponCustomizationMenuGO.GetComponent<WeaponCustomizationMenuScript>();
		bossCustomizationMenu = bossCustomizationMenuGO.GetComponent<BossCustomizationMenuScript>();
		if (hudCamera == null)
		{
			GameObject gameObject = GameObject.Find("0HUDCamera");
			if (gameObject == null)
			{
				Debug.LogError("No HUD Camera!");
			}
			else
			{
				hudCamera = gameObject.GetComponent<Camera>();
			}
		}
		if (GameModel.IsIPad())
		{
			hudCamera.orthographicSize = 1.3333334f;
			MakeIPadLayout();
		}
		else if (hudCamera.aspect < 1.5f)
		{
			hudCamera.orthographicSize *= 1.5f / hudCamera.aspect;
			GHTool.MoveIn(blackBoxTopGO);
			GHTool.MoveIn(blackBoxBottomGO);
		}
		else
		{
			hudCamera.orthographicSize = 1f;
		}
		isMainMenuOpen = false;
		isWeaponCustomizationMenuOpen = false;
		isBossCustomizationMenuOpen = false;
		isShowingWorkshop = false;
		openMenuButton.ButtonPressedEvent += OpenMainMenuButtonHandler;
		closeMenuButton.ButtonPressedEvent += CloseMainMenuButtonHandler;
		openWeaponCustomizationMenuButton.ButtonPressedEvent += OpenWeaponCustomizationMenuButtonHandler;
		optionButton.ButtonPressedEvent += OptionButtonHandler;
		objectiveButton.ButtonPressedEvent += ObjectiveButtonHandler;
		heartMenuButton.ButtonPressedEvent += HeartMenuButtonHandler;
		instantCrownBossButton.ButtonPressedEvent += InstantCrownBossButtonHandler;
		freeCoinButton.ButtonPressedEvent += FreeCoinButtonHandler;
		HideInstantCrownBossButton();
		weaponCustomizationMenuGO.transform.localPosition = WEAPON_CUSTOMIZATION_MENU_OUT_POS;
		bossCustomizationMenuGO.transform.localPosition = BOSS_CUSTOMIZATION_MENU_OUT_POS;
		coinText.transform.position = GHTool.GetBakedPosition(coinText.gameObject, isIn: true);
		diamondText.transform.position = GHTool.GetBakedPosition(diamondText.gameObject, isIn: false);
	}

	private void Start()
	{
		openMenuButton.viewCamera = hudCamera;
		closeMenuButton.viewCamera = hudCamera;
		openBossCustomizationMenuButton.viewCamera = hudCamera;
		openWeaponCustomizationMenuButton.viewCamera = hudCamera;
		optionButton.viewCamera = hudCamera;
		objectiveButton.viewCamera = hudCamera;
		heartMenuButton.viewCamera = hudCamera;
		instantCrownBossButton.viewCamera = hudCamera;
		freeCoinButton.viewCamera = hudCamera;
		CloseWeaponCustomizationMenu();
		CloseBossCustomizationMenu();
		CloseMainMenu();
		mainMenu.SelectHUDTab(HUDTab.Weapon);
		GameModel.updateCoinsDelegate = (GameModel.UpdateCoinsDelegate)Delegate.Combine(GameModel.updateCoinsDelegate, new GameModel.UpdateCoinsDelegate(UpdateCoinsHandler));
		GameModel.updateDiamondsDelegate = (GameModel.UpdateDiamondsDelegate)Delegate.Combine(GameModel.updateDiamondsDelegate, new GameModel.UpdateDiamondsDelegate(UpdateDiamondsHandler));
		GameModel.updateHeartsDelegate = (GameModel.UpdateHeartsDelegate)Delegate.Combine(GameModel.updateHeartsDelegate, new GameModel.UpdateHeartsDelegate(UpdateHeartsHandler));
		PlayerInfo.updateXPDelegate = (PlayerInfo.UpdateXPDelegate)Delegate.Combine(PlayerInfo.updateXPDelegate, new PlayerInfo.UpdateXPDelegate(UpdateXPHandler));
		ObjectiveInfo.completeObjectiveDelegate = (ObjectiveInfo.CompleteObjectiveDelegate)Delegate.Combine(ObjectiveInfo.completeObjectiveDelegate, new ObjectiveInfo.CompleteObjectiveDelegate(ShowCompleteIcon));
		HideEveryplayButton();
		HideReplayButton();
		if (GameModel.instance.playerModel.playerInfo.GetLevel() >= GHConst.LEVEL_TO_UNLOCK_OBJECTIVES)
		{
			ShowObjectiveButton();
		}
		else
		{
			HideObjectiveButton();
		}
		HideCompleteIcon();
	}

	public void ShowMainMenuButton()
	{
		GHTool.MoveIn(openMenuButton.gameObject);
	}

	public void HideMainMenuButton()
	{
		GHTool.MoveOut(openMenuButton.gameObject);
	}

	private void OpenMainMenuButtonHandler(tk2dButton iButton)
	{
		SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
		OpenMainMenu();
	}

	private void OpenMainMenu()
	{
		isMainMenuOpen = true;
		mainMenu.OpenMainMenu();
		GHTool.MoveIn(closeMenuButton.gameObject);
		GHTool.MoveOut(openMenuButton.gameObject);
		ShowEveryplayButton();
		ShowCoinText();
		ShowDiamondText();
		ShowOptionButton();
		ShowHeartButton();
		ShowMultiplierBar();
		if (mainMenuStateChangedDelegate != null)
		{
			mainMenuStateChangedDelegate(isMainMenuOpen);
		}
	}

	public void OpenMainMenuToTab(HUDTab iHudTab)
	{
		if (!isMainMenuOpen)
		{
			OpenMainMenu();
		}
		mainMenu.SelectHUDTab(iHudTab);
	}

	private void CloseMainMenuButtonHandler(tk2dButton iButton)
	{
		SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
		CloseMainMenu();
	}

	public void CloseMainMenu()
	{
		isMainMenuOpen = false;
		mainMenu.CloseMainMenu();
		GHTool.MoveIn(openMenuButton.gameObject);
		GHTool.MoveOut(closeMenuButton.gameObject);
		CloseBossCustomizationMenu();
		CloseWeaponCustomizationMenu();
		ShowMainMenuButton();
		HideCoinText();
		HideDiamondText();
		HideOptionButton();
		HideMultiplierBar();
		HideEveryplayButton();
		narrator.UnHighlightNewBossIcon();
		narrator.UnHighlightWeaponCustomizationIcon();
		narrator.UnHighlightScratchCardIcon();
		mainMenu.levelUpButton.GetComponent<StarTrailScript>().StopTrail();
		if (PlayScene.instance.GetCurrentBoss() != null && PlayScene.instance.GetCurrentBoss().IsBossDead())
		{
			ShowHeartButton();
		}
		else
		{
			HideHeartButton();
		}
		if (mainMenu.isInUpgradeMode)
		{
			mainMenu.ExitUpgradeMode();
		}
		if (mainMenuStateChangedDelegate != null)
		{
			mainMenuStateChangedDelegate(isMainMenuOpen);
		}
	}

	private void OpenWeaponCustomizationMenuButtonHandler(tk2dButton iButton)
	{
		WeaponInfo weaponInfo = GameModel.instance.GetWeaponInfo(PlayScene.instance.GetCurrentWeaponID());
		if (weaponInfo.isCustomizable)
		{
			SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
			if (isWeaponCustomizationMenuOpen)
			{
				CloseWeaponCustomizationMenu();
			}
			else
			{
				OpenWeaponCustomizationMenu();
			}
		}
		else
		{
			SoundManager.instance.PlaySound(SoundEnum.soundFail);
			PlayScene.instance.GetBoss().SetBossExpressionWithText(BossExpression.Laugh, Localization.GetLocalizedString(150), 0.4f);
		}
	}

	public void OpenWeaponCustomizationMenu()
	{
		isWeaponCustomizationMenuOpen = true;
		GameModel.instance.saveModel.SetNeedToSaveWeaponModel();
		GHTool.MoveTo(weaponCustomizationMenuGO, WEAPON_CUSTOMIZATION_MENU_IN_POS, 0.2f);
		weaponCustomizationMenu.SwitchWeaponIconTo(PlayScene.instance.GetCurrentWeaponID());
		GameModel.instance.playerModel.playerInfo.hasEditedWeapon = true;
		narrator.UnHighlightWeaponCustomizationIcon();
		openWeaponCustomizationMenuButton.gameObject.SetActive(value: false);
		HideOptionButton();
		HideObjectiveButton();
		HideHeartButton();
		HideMultiplierBar();
		HideEveryplayButton();
	}

	private void CloseWeaponCustomizationMenuButtonHandler(tk2dButton iButton)
	{
		SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
		CloseWeaponCustomizationMenu();
	}

	public void CloseWeaponCustomizationMenu()
	{
		isWeaponCustomizationMenuOpen = false;
		float num = 0.2f;
		Invoke("SetEditWeaponButtonActive", num);
		GHTool.MoveTo(weaponCustomizationMenuGO, WEAPON_CUSTOMIZATION_MENU_OUT_POS, num);
		ShowOptionButton();
		ShowObjectiveButton();
		ShowEveryplayButton();
		ShowHeartButton();
		ShowMultiplierBar();
	}

	private void SetEditWeaponButtonActive()
	{
		openWeaponCustomizationMenuButton.gameObject.SetActive(value: true);
	}

	public void OpenBossCustomizationMenu()
	{
		GameModel.instance.saveModel.SetNeedToSaveBossModel();
		isBossCustomizationMenuOpen = true;
		GHTool.MoveTo(bossCustomizationMenuGO, BOSS_CUSTOMIZATION_MENU_IN_POS, 0.2f);
		HideOptionButton();
		HideObjectiveButton();
		HideEveryplayButton();
		HideHeartButton();
		HideMultiplierBar();
		Vector3 pos = new Vector3(-3f, -3f, 0f);
		PlayScene.instance.GetCurrentBoss().MoveBossTo(pos);
		PlayScene.instance.GetCurrentBoss().MakeBossKinematic(iIsKinematic: true);
		BossCustomizationProfile currentBossCustomizationProfile = GameModel.instance.bossModel.GetCurrentBossCustomizationProfile();
		if (currentBossCustomizationProfile != null)
		{
			bossCustomizationMenu.InitWhenOpen(currentBossCustomizationProfile);
		}
		else
		{
			Debug.LogError("CANT GetCurrentBossCustomizationProfile() FROM BossModel");
		}
	}

	private void CloseBossCustomizationMenuButtonHandler(tk2dButton iButton)
	{
		SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
		CloseBossCustomizationMenu();
	}

	public void CloseBossCustomizationMenu()
	{
		if (isBossCustomizationMenuOpen)
		{
			SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
			isBossCustomizationMenuOpen = false;
			if (PlayScene.instance.GetCurrentBoss() != null)
			{
				PlayScene.instance.GetCurrentBoss().MakeBossKinematic(iIsKinematic: false);
			}
			if (PlayScene.instance.GetCurrentBoss().IsBossDead())
			{
				PlayScene.instance.setInitExpression = false;
				PlayScene.instance.GetCurrentBoss().SetBossHeathTo(PlayScene.instance.GetBossMaxHP());
				PlayScene.instance.SwitchBoss();
				PlayScene.instance.SetBossStateToDead();
			}
			else
			{
				PlayScene.instance.SwitchBoss();
			}
			mainMenu.UpdateScrollListBoss(GameModel.instance.bossModel.currentSelectedBoss);
			mainMenu.SelectHUDTab(HUDTab.Boss);
			GHTool.MoveTo(bossCustomizationMenuGO, BOSS_CUSTOMIZATION_MENU_OUT_POS, 0.2f);
			ShowOptionButton();
			ShowObjectiveButton();
			ShowEveryplayButton();
			ShowHeartButton();
			ShowMultiplierBar();
			mainMenu.RefreshBossEditButton(GameModel.instance.bossModel.currentSelectedBoss.bossIndex);
		}
	}

	public Vector2 GetMenuCoinPositionInPlayScene()
	{
		Camera mainCamera = PlayScene.instance.mainCamera;
		Vector2 result = new Vector2(instance.GetCoinPosition().x + mainCamera.transform.position.x, instance.GetCoinPosition().y + mainCamera.transform.position.y);
		return result;
	}

	private Vector2 GetCoinPosition()
	{
		return coinText.transform.position - base.transform.position;
	}

	private void ShowCoinText()
	{
		GHTool.MoveIn(coinText.gameObject);
	}

	private void HideCoinText()
	{
		if (!GameModel.IsIPad())
		{
			coinText.transform.position = GHTool.GetBakedPosition(coinText.gameObject, isIn: true);
			Vector3 localPosition = coinText.transform.localPosition;
			localPosition.x += 0.95f;
			localPosition.y -= 0.02f;
			GHTool.MoveTo(coinText.gameObject, localPosition, 0.1f);
		}
	}

	private void ShowDiamondText()
	{
		if (isMainMenuOpen)
		{
			GHTool.MoveIn(diamondText.gameObject);
		}
		else if (!GameModel.IsIPad())
		{
			Vector3 bakedPosition = GHTool.GetBakedPosition(coinText.gameObject, isIn: true);
			bakedPosition.x += 0.95f;
			bakedPosition.y = diamondText.transform.localPosition.y;
			bakedPosition.z = 0f;
			GHTool.MoveTo(diamondText.gameObject, bakedPosition, EZAnimation.EASING_TYPE.Spring, 0.3f, 0f);
		}
	}

	private void HideDiamondText()
	{
		GHTool.MoveOut(diamondText.gameObject);
	}

	private void ShowDiamondTextBriefly()
	{
		StopCoroutine("ShowDiamondTextBrieflyAction");
		StartCoroutine("ShowDiamondTextBrieflyAction");
	}

	private IEnumerator ShowDiamondTextBrieflyAction()
	{
		ShowDiamondText();
		yield return new WaitForSeconds(2f);
		if (!isMainMenuOpen)
		{
			HideDiamondText();
		}
	}

	public void ShowMultiplierBar()
	{
		if (GameModel.instance.playerModel.playerInfo.GetLevel() >= GHConst.LEVEL_TO_BE_SHOWN_MULTIPLIER)
		{
			GHTool.MoveIn(multiplierBar);
		}
	}

	public void HideMultiplierBar()
	{
		GHTool.MoveOut(multiplierBar);
	}

	public void ShowHeartButton()
	{
		GHTool.MoveIn(heartMenuButton.gameObject);
	}

	public void HideHeartButton()
	{
		GHTool.MoveOut(heartMenuButton.gameObject);
	}

	private void HeartMenuButtonHandler(tk2dButton iButton)
	{
		SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
		PlayScene.instance.ReviveBoss();
	}

	private void OptionButtonHandler(tk2dButton iButton)
	{
		SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
		GameObject gameObject = panelModel.CreatePanel(Resources.Load("HUD/OptionPanel") as GameObject);
	}

	public void ShowOptionButton()
	{
		GHTool.MoveIn(optionButton.gameObject);
	}

	public void HideOptionButton()
	{
		GHTool.MoveOut(optionButton.gameObject);
	}

	public void ShowCompleteIcon(ObjectiveID iObjectiveID)
	{
		SoundManager.instance.PlaySound(SoundEnum.soundGetItem);
		if ((bool)objectiveCompleteIcon)
		{
			objectiveCompleteIcon.gameObject.transform.localPosition = OBJECTIVE_NEW_ICON_POS;
		}
	}

	public void HideCompleteIcon()
	{
		if ((bool)objectiveCompleteIcon)
		{
			objectiveCompleteIcon.gameObject.transform.localPosition = GHConst.POS_OFF_SCREEN;
		}
	}

	private void ObjectiveButtonHandler(tk2dButton iButton)
	{
		SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
		GameObject gameObject = panelModel.CreatePanel(Resources.Load("HUD/ObjectivePanel") as GameObject);
	}

	public void ShowObjectiveButton()
	{
		if (GameModel.instance.playerModel.playerInfo.GetLevel() >= GHConst.LEVEL_TO_UNLOCK_OBJECTIVES)
		{
			if (GameModel.IsIPad())
			{
				UpdateButtonPositionForIpad();
			}
			else
			{
				GHTool.MoveIn(objectiveButton.gameObject);
			}
		}
	}

	public void HideObjectiveButton()
	{
		if (GameModel.IsIPad())
		{
			UpdateButtonPositionForIpad();
		}
		else
		{
			GHTool.MoveOut(objectiveButton.gameObject);
		}
	}

	private void EveryplayButtonHandler(tk2dButton iButton)
	{
	}

	private void OpenReplay(tk2dButton iButton)
	{
	}

	public void ShowReplayButton()
	{
	}

	public void HideReplayButton()
	{
	}

	public void ShowEveryplayButton()
	{
	}

	public void HideEveryplayButton()
	{
	}

	public void OpenBuyBossPanel()
	{
		GameObject gameObject = UnityEngine.Object.Instantiate(prefabNewBossPanel);
		gameObject.transform.parent = base.gameObject.transform;
		gameObject.transform.localPosition = OPTION_PANEL_IN_POS;
	}

	public void OpenLockedCustomizationPanel(int iLevel, float iDiamondCost)
	{
		panelModel.CreateLockedCustomizationPanel(iLevel, iDiamondCost);
	}

	public void ShowInstantCrownBossButton()
	{
		GHTool.MoveIn(instantCrownBossButton.gameObject);
	}

	public void HideInstantCrownBossButton()
	{
		GHTool.MoveOut(instantCrownBossButton.gameObject);
	}

	private void InstantCrownBossButtonHandler(tk2dButton iButton)
	{
		GameModel.instance.instantBattleModel.InstantBattleAccepted();
		HideInstantCrownBossButton();
	}

	public void ShowFreeCoinButton()
	{
		freeCoinAmountText.Text = GameModel.instance.serverVars.checkOutVideoReward + string.Empty;
		isShowingFreeCoinVideo = true;
		GHTool.MoveIn(freeCoinButton.gameObject);
	}

	public void HideAndIgnoreFreeCoinButton()
	{
		if (isShowingFreeCoinVideo)
		{
			AdsModel.instance.IgnoreInGameFreeReward();
		}
		HideFreeCoinButton();
	}

	private void HideFreeCoinButton()
	{
		isShowingFreeCoinVideo = false;
		GHTool.MoveOut(freeCoinButton.gameObject);
	}

	private void FreeCoinButtonHandler(tk2dButton iButton)
	{
		SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
		AdsModel.instance.FreeCoinButtonAction();
		Debug.LogError("S");
	}

	private void MakeIPadLayout()
	{
		mainMenu.canvasWeaponPanel.gameObject.transform.localScale = new Vector3(1f, 1.3f, 1f);
		mainMenu.frameWeaponPanelLeft.transform.localScale = new Vector3(1f, 1.3f, 1f);
		mainMenu.frameWeaponPanelRight.transform.localScale = new Vector3(1f, 1.3f, 1f);
		Vector3 localPosition = mainMenu.frameWeaponPanelBottom.transform.localPosition;
		mainMenu.frameWeaponPanelBottom.transform.localPosition = new Vector3(localPosition.x, -1.287f, localPosition.z);
		UIScrollList[] weaponScrollList = mainMenu.weaponScrollList;
		foreach (UIScrollList uIScrollList in weaponScrollList)
		{
			uIScrollList.viewableArea = new Vector2(uIScrollList.viewableArea.x, 1.87f);
		}
		mainMenu.SCROLL_WEAPON_LIST_IN_POS += new Vector3(0f, -0.1f, 0f);
		mainMenu.resetButton.transform.localPosition = new Vector3(mainMenu.resetButton.transform.localPosition.x, -1.32f, mainMenu.resetButton.transform.localPosition.z);
		mainMenu.upgradeWeaponButton.transform.localPosition = new Vector3(mainMenu.upgradeWeaponButton.transform.localPosition.x, -1.32f, mainMenu.upgradeWeaponButton.transform.localPosition.z);
		mainMenu.XPBarGO.transform.localPosition = new Vector3(mainMenu.XPBarGO.transform.localPosition.x, -0.423f, mainMenu.XPBarGO.transform.localPosition.z);
		mainMenu.canvasBossPanel.gameObject.transform.localScale = new Vector3(1f, 1.3f, 1f);
		mainMenu.frameBossPanelLeft.transform.localScale = new Vector3(1f, 1.26f, 1f);
		mainMenu.frameBossPanelRight.transform.localScale = new Vector3(1f, 1.26f, 1f);
		localPosition = mainMenu.frameBossPanelBottom.transform.localPosition;
		mainMenu.frameBossPanelBottom.transform.localPosition = new Vector3(localPosition.x, -1.287f, localPosition.z);
		mainMenu.bossScrollList.viewableArea = new Vector2(mainMenu.bossScrollList.viewableArea.x, 2.1f);
		mainMenu.bossScrollList.transform.localPosition = new Vector3(mainMenu.bossScrollList.transform.localPosition.x, -0.2555f, mainMenu.bossScrollList.transform.localPosition.z);
		mainMenu.canvasStagePanel.gameObject.transform.localScale = new Vector3(1f, 1.3f, 1f);
		mainMenu.frameStagePanelLeft.transform.localScale = new Vector3(1f, 1.26f, 1f);
		mainMenu.frameStagePanelRight.transform.localScale = new Vector3(1f, 1.26f, 1f);
		localPosition = mainMenu.frameStagePanelBottom.transform.localPosition;
		mainMenu.frameStagePanelBottom.transform.localPosition = new Vector3(localPosition.x, -1.287f, localPosition.z);
		mainMenu.stageScrollList.viewableArea = new Vector2(mainMenu.stageScrollList.viewableArea.x, 2.1f);
		mainMenu.stageScrollList.transform.localPosition = new Vector3(mainMenu.stageScrollList.transform.localPosition.x, -0.2555f, mainMenu.stageScrollList.transform.localPosition.z);
		mainMenu.canvasStorePanel.gameObject.transform.localScale = new Vector3(1f, 1.3f, 1f);
		mainMenu.frameStorePanelLeft.transform.localScale = new Vector3(1f, 1.3f, 1f);
		mainMenu.frameStorePanelRight.transform.localScale = new Vector3(1f, 1.3f, 1f);
		localPosition = mainMenu.frameStorePanelBottom.transform.localPosition;
		mainMenu.frameStorePanelBottom.transform.localPosition = new Vector3(localPosition.x, -1.287f, localPosition.z);
		mainMenu.bankScrollList.viewableArea = new Vector2(mainMenu.bankScrollList.viewableArea.x, 1.87f);
		mainMenu.bankScrollList.transform.localPosition = new Vector3(mainMenu.bankScrollList.transform.localPosition.x, -0.358f, mainMenu.bankScrollList.transform.localPosition.z);
		mainMenu.canvasBossEditPanel.gameObject.transform.localScale = new Vector3(1f, 1.3f, 1f);
		mainMenu.frameBossEditPanelLeft.transform.localScale = new Vector3(1f, 1.3f, 1f);
		mainMenu.frameBossEditPanelRight.transform.localScale = new Vector3(1f, 1.3f, 1f);
		localPosition = mainMenu.frameBossEditPanelBottom.transform.localPosition;
		mainMenu.frameBossEditPanelBottom.transform.localPosition = new Vector3(localPosition.x, -1.287f, localPosition.z);
		UIScrollList[] customizeBossScrollList = mainMenu.customizeBossScrollList;
		foreach (UIScrollList uIScrollList2 in customizeBossScrollList)
		{
			uIScrollList2.viewableArea = new Vector2(uIScrollList2.viewableArea.x, 1.75f);
			uIScrollList2.transform.localPosition = new Vector3(uIScrollList2.transform.localPosition.x, -0.22f, uIScrollList2.transform.localPosition.z);
		}
		WEAPON_CUSTOMIZATION_MENU_IN_POS = new Vector3(-2.46f, -0.45f, 4f);
		WEAPON_CUSTOMIZATION_MENU_OUT_POS = new Vector3(1.23f, -0.45f, 4f);
		BOSS_CUSTOMIZATION_MENU_IN_POS = new Vector3(-2.1f, -0.47f, 5f);
		BOSS_CUSTOMIZATION_MENU_OUT_POS = new Vector3(1.23f, -0.47f, 5f);
		statsBarGO.transform.localPosition = new Vector3(statsBarGO.transform.localPosition.x, statsBarGO.transform.localPosition.y, mainMenuGO.transform.localPosition.z - 5f);
	}

	private void UpdateCoinsHandler(float iCoins)
	{
	}

	private void UpdateDiamondsHandler(float iDiamonds)
	{
		ShowDiamondTextBriefly();
	}

	private void UpdateHeartsHandler(int iRevives)
	{
	}

	private void UpdateXPHandler(float iXP, string oldRank, bool iHasLeveledUp, bool iHasNewRank)
	{
		if (iHasNewRank && GameModel.instance.playerModel.playerInfo.GetLevel() >= GHConst.LEVEL_TO_SHOW_LEVEL_UP_PANEL)
		{
			instance.panelModel.CreateLevelUpPanel();
		}
		if (iHasLeveledUp)
		{
			UpdateButtonPositionForIpad();
		}
	}

	private void UpdateButtonPositionForIpad()
	{
		if (GameModel.IsIPad())
		{
			if (GameModel.instance.playerModel.playerInfo.GetLevel() >= GHConst.LEVEL_TO_UNLOCK_OBJECTIVES)
			{
				GHTool.MoveIn(objectiveButton.gameObject);
				return;
			}
			Vector3 localPosition = objectiveButton.transform.localPosition;
			localPosition.x = 3000f;
			localPosition.y = 3000f;
			objectiveButton.transform.localPosition = localPosition;
		}
	}
}
