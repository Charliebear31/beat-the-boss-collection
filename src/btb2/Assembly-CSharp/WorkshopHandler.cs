using System;
using System.Collections;
using UnityEngine;

public class WorkshopHandler : MonoBehaviour
{
	public delegate void ClosedWorkshopDelegate();

	public GameObject workshopItemPrefab;

	public GameObject popUpPanel;

	public SpriteText panelTitle;

	public UIScrollList scrollList;

	public UIButton popUpDiamondBuyButton;

	public UIButton popUpSellButton;

	public UIButton popUpPiratePlayButton;

	public SpriteText popUpPiratePlayText;

	public tk2dSprite popUpBarWeaponPartThumbnail;

	public SpriteText popUpBarBuyPrice;

	public SpriteText popUpBarBuyText;

	public tk2dSprite popUpRarenessSprite;

	public SpriteText popUpRarenessText;

	public tk2dSprite sellSprite;

	public tk2dSprite pirateSprite;

	public SpriteText sellLabel;

	public SpriteText sellAmountLabel;

	public SpriteText popUpWeaponPartName;

	public UIButton closeButton;

	public UIButton panelClickArea;

	public UIButton smallCloseButton;

	public GameObject assembleButtonPSPrefab;

	public tk2dSprite quickBuyWeaponImage;

	public GameObject workshopAnchor;

	public GameObject frameBottom;

	public GameObject frameLeft;

	public GameObject frameRight;

	public GameObject frameCenter;

	private Vector3 WORKSHOP_POS = new Vector3(0f, 0f, 0f);

	private Vector3 FRAME_BOTTOM_POS = new Vector3(0f, -0.9588f, -0.23f);

	private Vector3 FRAME_LEFT_SCALE = new Vector3(1f, 1f, 1f);

	private Vector3 FRAME_RIGHT_SCALE = new Vector3(1f, 1f, 1f);

	private Vector3 FRAME_CENTER_SCALE = new Vector3(430f, 270f, 1f);

	private Vector3 FRAME_CENTER_POS = new Vector3(0f, -0.082f, 0.304f);

	private Vector3 POPUP_IN_POS = new Vector3(1.01f, -0.4f, -0.4f);

	private Vector3 POPUP_OUT_POS = new Vector3(1.01f, 100f, -0.4f);

	public WorkshopItemScript[] allWorkshopItems;

	private WeaponPartID currentPopUpWeaponPartID;

	private bool weaponsLoaded;

	private GameObject legendaryPartPanelPrefab;

	private bool canCloseWorkshop;

	private GameObject assembleButtonPS;

	private Vector3 popUpInPosition;

	private Vector3 popUpOutPosition;

	public static ClosedWorkshopDelegate closedWorkshopDelegate;

	private WeaponPartID[] quickBuyRequiredParts;

	private bool isPopUpPanelOpened;

	private void Start()
	{
		if (GameModel.screenRatioHUD == ScreenRatioHUD.iPad)
		{
			WORKSHOP_POS = new Vector3(0f, 0.33f, 0f);
			FRAME_BOTTOM_POS = new Vector3(0f, -1.615f, -0.225f);
			FRAME_LEFT_SCALE = new Vector3(1f, 1.427f, 1f);
			FRAME_RIGHT_SCALE = new Vector3(1f, 1.427f, 1f);
			FRAME_CENTER_SCALE = new Vector3(430f, 380f, 1f);
			FRAME_CENTER_POS = new Vector3(0f, -0.42f, 0.304f);
			POPUP_IN_POS = new Vector3(1.1535f, -1.09f, -0.4f);
			POPUP_OUT_POS = new Vector3(1.1535f, 100f, -0.4f);
		}
		else if (GameModel.screenRatioHUD == ScreenRatioHUD.iPhoneNarrow)
		{
			POPUP_IN_POS = new Vector3(0.88f, -0.42f, -0.4f);
			POPUP_OUT_POS = new Vector3(0.88f, 100f, -0.4f);
		}
		workshopAnchor.transform.localPosition = WORKSHOP_POS;
		frameBottom.transform.localPosition = FRAME_BOTTOM_POS;
		frameLeft.transform.localScale = FRAME_LEFT_SCALE;
		frameRight.transform.localScale = FRAME_RIGHT_SCALE;
		frameCenter.transform.localPosition = FRAME_CENTER_POS;
		frameCenter.transform.localScale = FRAME_CENTER_SCALE;
		SetPopUpPositions();
		ClosePopUpBar();
		LoadWorkshop();
		GameModel.changedLanguageDelegate = (GameModel.ChangedLanguageDelegate)Delegate.Combine(GameModel.changedLanguageDelegate, new GameModel.ChangedLanguageDelegate(SetLanguageHandler));
		SetLanguage(GameModel.language);
	}

	private void Update()
	{
	}

	public void LoadWorkshop()
	{
		bool flag = false;
		if (allWorkshopItems.Length == 0)
		{
			flag = true;
			allWorkshopItems = new WorkshopItemScript[GHConst.WEAPON_ID_COUNT];
		}
		GameModel instance = GameModel.instance;
		WeaponID[] allWeaponIDs = instance.allWeaponIDs;
		int num = 0;
		for (int i = 0; i < allWeaponIDs.Length; i++)
		{
			if (allWeaponIDs[i] == WeaponID.None)
			{
				continue;
			}
			WeaponInfo weaponInfo = instance.GetWeaponInfo(allWeaponIDs[i]);
			if (weaponInfo == null || !weaponInfo.requiresParts)
			{
				continue;
			}
			if (i < allWorkshopItems.Length && allWorkshopItems[(int)allWeaponIDs[i]] != null)
			{
				WorkshopItemScript workshopItemScript = allWorkshopItems[(int)allWeaponIDs[i]];
				scrollList.AddItem(workshopItemScript.gameObject);
				workshopItemScript.InitScript(allWeaponIDs[i], AssembleButtonHandler, WeaponPartButtonHandler, WeaponBarClickedHandler, num);
				num++;
				continue;
			}
			if (!flag)
			{
				Debug.LogError("missing weapon in workshop:" + (WeaponID)i);
			}
			GameObject gameObject = UnityEngine.Object.Instantiate(workshopItemPrefab) as GameObject;
			gameObject.transform.parent = scrollList.transform;
			gameObject.transform.localPosition = new Vector3(0f, 0f, 0f);
			if (gameObject != null)
			{
				gameObject.name = string.Concat(weaponInfo.weaponID, string.Empty);
				gameObject.GetComponent<WorkshopItemScript>().InitScript(allWeaponIDs[i], AssembleButtonHandler, WeaponPartButtonHandler, WeaponBarClickedHandler, num);
				num++;
			}
			allWorkshopItems[(int)allWeaponIDs[i]] = gameObject.GetComponent<WorkshopItemScript>();
			scrollList.AddItem(gameObject);
		}
		popUpDiamondBuyButton.AddInputDelegate(BuyWeaponPartButtonHandler);
		popUpPiratePlayButton.AddInputDelegate(popUpPiratePlayButtonHandler);
		closeButton.AddInputDelegate(CloseButtonHandler);
		smallCloseButton.AddInputDelegate(SmallCloseButtonHandler);
		popUpSellButton.AddInputDelegate(popUpSellButtonHandler);
		panelClickArea.AddInputDelegate(ClosePopUpBarHandler);
		weaponsLoaded = true;
		StartCoroutine(SetCanCloseWorkshopSoon());
	}

	private IEnumerator SetCanCloseWorkshopSoon()
	{
		yield return new WaitForSeconds(1f);
		canCloseWorkshop = true;
	}

	private void SetPopUpPositions()
	{
		popUpInPosition = POPUP_IN_POS;
		popUpOutPosition = POPUP_OUT_POS;
	}

	private void popUpSellButtonHandler(ref POINTER_INFO ptr)
	{
		if (ptr.evt == POINTER_INFO.INPUT_EVENT.TAP)
		{
			WeaponPartInfo weaponPartInfo = GameModel.instance.GetWeaponPartInfo(currentPopUpWeaponPartID);
			if (weaponPartInfo.count > 1)
			{
				SellWeaponPartAction();
			}
			else if (weaponPartInfo.count > 0)
			{
				GHTool.CreateConfirmationPanel(YesButtonClicked, NoButtonClicked, NoButtonClicked, string.Empty, Localization.GetLocalizedString(67) + " " + weaponPartInfo.GetWeaponPartName() + Localization.GetLocalizedString(68));
			}
		}
	}

	private void popUpPiratePlayButtonHandler(ref POINTER_INFO ptr)
	{
		if (ptr.evt == POINTER_INFO.INPUT_EVENT.TAP)
		{
			if (GameModel.instance.playerInfo.level < GHConst.LEVEL_TO_UNLOCK_CHEST_GAME)
			{
				ShowChestGameNotUnlockedMessage();
				return;
			}
			PlayScene.instance.InstantiateChestGame();
			CloseWorkshop();
		}
	}

	private void CloseButtonHandler(ref POINTER_INFO ptr)
	{
		if (ptr.evt == POINTER_INFO.INPUT_EVENT.TAP)
		{
			if (isPopUpPanelOpened)
			{
				ClosePopUpBar();
			}
			else
			{
				CloseWorkshop();
			}
		}
	}

	private void SmallCloseButtonHandler(ref POINTER_INFO ptr)
	{
		if (ptr.evt == POINTER_INFO.INPUT_EVENT.TAP)
		{
			GHTool.PlaySound(Sound.soundButtonClick);
			CloseWorkshop();
		}
	}

	private void ClosePopUpBarHandler(ref POINTER_INFO ptr)
	{
		if (ptr.evt == POINTER_INFO.INPUT_EVENT.TAP)
		{
			ClosePopUpBar();
			GHTool.PlaySound(Sound.soundButtonClick);
		}
	}

	private void BuyWeaponPartButtonHandler(ref POINTER_INFO ptr)
	{
		if (ptr.evt != POINTER_INFO.INPUT_EVENT.TAP)
		{
			return;
		}
		MonoBehaviour.print("diamond buy pressed");
		WeaponPartInfo weaponPartInfo = GameModel.instance.GetWeaponPartInfo(currentPopUpWeaponPartID);
		if (weaponPartInfo.isPirateOnly)
		{
			if (GameModel.instance.playerInfo.level >= GHConst.LEVEL_TO_UNLOCK_CHEST_GAME)
			{
				ShowLegendaryPartPanelPrefab();
				GHTool.PlaySound(Sound.soundButtonClick);
			}
			else
			{
				ShowChestGameNotUnlockedMessage();
			}
		}
		else if (GameModel.instance.playerInfo.diamonds > weaponPartInfo.costDiamond)
		{
			GameModel.instance.BuyWeaponPart(currentPopUpWeaponPartID);
			UpdatePopUpBarGUI(currentPopUpWeaponPartID);
			UpdateAllWeaponPartCount();
			GHTool.PlaySound(Sound.soundPurchase);
		}
		else
		{
			GameModel.instance.ShowNeedMoreDiamondsPanel(weaponPartInfo.costDiamond, IAPConvertType.WeaponPartBuy, currentPopUpWeaponPartID.ToString());
			GHTool.PlaySound(Sound.soundFail);
		}
	}

	private void ShowLegendaryPartPanelPrefab()
	{
		if (legendaryPartPanelPrefab == null)
		{
			legendaryPartPanelPrefab = Resources.Load("HUD/LegendaryPartPanelPrefab") as GameObject;
		}
		PanelScript component = GHTool.CreatePanel(legendaryPartPanelPrefab).GetComponent<PanelScript>();
		if (component != null)
		{
			component.yesButtonDelegate = (PanelScript.YesButtonDelegate)Delegate.Combine(component.yesButtonDelegate, new PanelScript.YesButtonDelegate(LegendaryPartPanelYesHandler));
		}
	}

	private void ShowChestGameNotUnlockedMessage()
	{
		GHTool.PlaySound(Sound.soundFail);
		GHTool.CreateAlertPanel(null, null, Localization.GetLocalizedString(69), Localization.GetLocalizedString(70) + " " + GHConst.LEVEL_TO_UNLOCK_CHEST_GAME + Localization.GetLocalizedString(71));
	}

	private void LegendaryPartPanelYesHandler(PanelScript iPanelScript)
	{
		if (GameModel.instance.playerInfo.level < GHConst.LEVEL_TO_UNLOCK_CHEST_GAME)
		{
			ShowChestGameNotUnlockedMessage();
		}
		else
		{
			PlayScene.instance.InstantiateChestGame();
		}
	}

	public void ScrollToWeapon(WeaponID iWeaponID)
	{
		if (weaponsLoaded)
		{
			int num = (int)iWeaponID;
			if (num < 0 || num >= allWorkshopItems.Length)
			{
				num = 0;
			}
			float num2 = 2f;
			if (allWorkshopItems[num] != null)
			{
				scrollList.ScrollToItem(allWorkshopItems[(int)iWeaponID].indexInScrollList, num2);
				allWorkshopItems[(int)iWeaponID].ShakeWeaponIcon();
				WeaponLevel weaponLevel = GameModel.instance.GetWeaponLevel(iWeaponID);
				if (weaponLevel != 0 && weaponLevel != WeaponLevel.Maxed && allWorkshopItems[(int)iWeaponID].assembleButtonScript != null)
				{
					allWorkshopItems[(int)iWeaponID].assembleButtonScript.startAnimation(num2);
				}
			}
		}
		else
		{
			StartCoroutine(ScrollToWeaponSoon(iWeaponID));
		}
	}

	private IEnumerator ScrollToWeaponSoon(WeaponID iWeaponID)
	{
		yield return new WaitForSeconds(0.1f);
		ScrollToWeapon(iWeaponID);
	}

	private void YesButtonClicked(PanelScript iPanelScript)
	{
		SellWeaponPartAction();
		UnityEngine.Object.Destroy(iPanelScript.gameObject);
	}

	private void NoButtonClicked(PanelScript iPanelScript)
	{
		UnityEngine.Object.Destroy(iPanelScript.gameObject);
	}

	private void SellWeaponPartAction()
	{
		GameModel.instance.SellWeaponPart(currentPopUpWeaponPartID);
		UpdateAllWeaponPartCount();
		UpdateSellButton();
		GHTool.PlaySound(Sound.soundPurchase);
	}

	public void UpdateAllWeaponPartCount()
	{
		for (int i = 0; i < allWorkshopItems.Length; i++)
		{
			if (allWorkshopItems[i] != null)
			{
				allWorkshopItems[i].UpdateCount();
				allWorkshopItems[i].UpdateAssembleButton();
			}
		}
	}

	private void AssembleButtonHandler(WorkshopItemScript iWorkshopItemScript)
	{
		GHTool.PlaySound(Sound.soundButtonClick);
		if (iWorkshopItemScript.weaponInfo.weaponLevel == WeaponLevel.Locked)
		{
			if (GameModel.instance.CanAssembleWeapon(iWorkshopItemScript.weaponID))
			{
				TryToAssemble(iWorkshopItemScript.weaponID);
			}
			else
			{
				ShowBuyAllPartsPanel(iWorkshopItemScript.weaponInfo);
			}
		}
		else if (iWorkshopItemScript.weaponInfo.weaponLevel == WeaponLevel.Assembling)
		{
			SpeedUpAction(iWorkshopItemScript);
		}
		else if (iWorkshopItemScript.weaponInfo.weaponLevel == WeaponLevel.ToBeCollected)
		{
			if (GameModel.instance.CollectWeapon(iWorkshopItemScript.weaponInfo.weaponID))
			{
				PlayScene.instance.GetCurrentBoss().SayRandomBossTextWeaponBought();
				iWorkshopItemScript.UpdateAssembleButton();
				CloseWorkshop();
				if (GHTool.hud != null)
				{
					HUD component = GHTool.hud.GetComponent<HUD>();
					if (component != null)
					{
						component.ChangeRandomButtonIcon(iWorkshopItemScript.weaponInfo.weaponID);
					}
				}
			}
		}
		else
		{
			MonoBehaviour.print(string.Concat("weapon level is:", iWorkshopItemScript.weaponInfo.weaponLevel, ", don't need to assemble"));
		}
		ClosePopUpBar();
	}

	private void CloseWorkshop()
	{
		if (canCloseWorkshop)
		{
			if (isPopUpPanelOpened)
			{
				ClosePopUpBar();
			}
			GHTool.PlaySound(Sound.soundButtonClick);
			if (closedWorkshopDelegate != null)
			{
				closedWorkshopDelegate();
			}
		}
	}

	private void DestoryWorkshopSoon(float iDur)
	{
	}

	private void ShowBuyAllPartsPanel(WeaponInfo iWeaponInfo)
	{
		quickBuyRequiredParts = new WeaponPartID[3];
		WeaponPartID[] weaponParts = iWeaponInfo.GetWeaponParts();
		int num = 0;
		for (int i = 0; i < quickBuyRequiredParts.Length; i++)
		{
			if (weaponParts[i] == WeaponPartID.None)
			{
				continue;
			}
			WeaponPartInfo weaponPartInfo = GameModel.instance.GetWeaponPartInfo(weaponParts[i]);
			if (weaponPartInfo.count < 1)
			{
				quickBuyRequiredParts[i] = weaponParts[i];
				if (weaponPartInfo.isPirateOnly)
				{
					GHTool.CreateAlertPanel(PirateShipOnlyOkAction, null, Localization.GetLocalizedString(72), Localization.GetLocalizedString(120) + iWeaponInfo.GetWeaponName() + Localization.GetLocalizedString(73));
					return;
				}
				num += (int)weaponPartInfo.costDiamond;
			}
			else
			{
				quickBuyRequiredParts[i] = WeaponPartID.None;
			}
		}
		PanelScript panelScript = null;
		panelScript = ((GameModel.language != 0) ? GHTool.CreateConfirmationPanel(QuickBuyYesAction, QuickBuyNoAction, QuickBuyNoAction, string.Empty, Localization.GetLocalizedString(75) + iWeaponInfo.GetWeaponName() + Localization.GetLocalizedString(76) + GHConst.EZ_TEXT_COLOR_DIAMOND_BLUE + " (" + num + Localization.GetDiamondString(num) + ")") : GHTool.CreateConfirmationPanel(QuickBuyYesAction, QuickBuyNoAction, QuickBuyNoAction, string.Empty, Localization.GetLocalizedString(129) + "\n" + GHConst.EZ_TEXT_COLOR_DIAMOND_BLUE + num + " " + Localization.GetDiamondString(num) + GHConst.EZ_TEXT_PANEL_DESCRIPTION + Localization.GetLocalizedString(130)));
		GHTool.ChangeSprite(quickBuyWeaponImage, "iconWeapon" + iWeaponInfo.weaponID);
		quickBuyWeaponImage.transform.parent = panelScript.transform;
		quickBuyWeaponImage.transform.localPosition = new Vector3(0f, 0.353f, -0.1f);
		panelScript.parameter1 = num;
		panelScript.parameter2 = iWeaponInfo;
	}

	private void QuickBuyYesAction(PanelScript iPanelScript)
	{
		MoveQuickBuyWeaponImageOut();
		int num = (int)iPanelScript.parameter1;
		WeaponInfo weaponInfo = (WeaponInfo)iPanelScript.parameter2;
		if (GameModel.instance.playerInfo.diamonds > (float)num)
		{
			for (int i = 0; i < quickBuyRequiredParts.Length; i++)
			{
				if (quickBuyRequiredParts[i] != 0)
				{
					GameModel.instance.BuyWeaponPart(quickBuyRequiredParts[i]);
				}
			}
			TryToAssemble(weaponInfo.weaponID);
			UpdateAllWeaponPartCount();
		}
		else
		{
			GameModel.instance.ShowNeedMoreDiamondsPanel((float)num - GameModel.instance.playerInfo.diamonds, IAPConvertType.WeaponPartBuy, "WS_QuickBuy_" + weaponInfo.weaponID);
		}
	}

	private void QuickBuyNoAction(PanelScript iPanelScript)
	{
		MoveQuickBuyWeaponImageOut();
	}

	private void MoveQuickBuyWeaponImageOut()
	{
		quickBuyWeaponImage.transform.parent = base.transform;
		quickBuyWeaponImage.transform.position = GHConst.OUT_OF_SCREEN_POS;
	}

	private void TryToAssemble(WeaponID iWeaponID)
	{
		WeaponInfo weaponInfo = GameModel.instance.GetWeaponInfo(iWeaponID);
		if (GameModel.instance.playerInfo.coins < weaponInfo.costCoin)
		{
			GameModel.instance.ShowNeedMoreCoinsPanel(weaponInfo.costCoin - GameModel.instance.playerInfo.coins, IAPConvertType.WeaponAssemble, iWeaponID.ToString());
			return;
		}
		GameModel.instance.AssembleWeapon(iWeaponID);
		allWorkshopItems[(int)iWeaponID].FlyCoinAway();
		StartCoroutine(ShowAssembling(allWorkshopItems[(int)iWeaponID]));
		allWorkshopItems[(int)iWeaponID].UpdateAssembleButton();
		GHTool.PlaySound(Sound.soundPurchase);
		UpdateAllWeaponPartCount();
	}

	private IEnumerator ShowAssembling(WorkshopItemScript iWorkshopItemScript)
	{
		iWorkshopItemScript.needToShowAssembling = true;
		yield return new WaitForSeconds(iWorkshopItemScript.showAssemblingDur);
		iWorkshopItemScript.needToShowAssembling = false;
		iWorkshopItemScript.UpdateAssembleButton();
	}

	private void PirateShipOnlyOkAction(PanelScript iPanelScript)
	{
		if (GameModel.instance.playerInfo.level >= GHConst.LEVEL_TO_UNLOCK_CHEST_GAME)
		{
			PlayScene.instance.InstantiateChestGame();
			CloseWorkshop();
		}
		else
		{
			ShowChestGameNotUnlockedMessage();
		}
	}

	private void WeaponBarClickedHandler(WorkshopItemScript iWorkshopItemScript)
	{
		ClosePopUpBar();
	}

	private void WeaponPartButtonHandler(WeaponPartID weaponPartID)
	{
		OpenPopUpBar(weaponPartID);
	}

	private void SpeedUpAction(WorkshopItemScript iWorkshopItemScript)
	{
		int num = (int)GameModel.instance.GetDiamondCostToSpeedUpAssemble(iWorkshopItemScript.weaponID);
		MonoBehaviour.print("speedup pressed:" + iWorkshopItemScript.weaponID);
		PanelScript panelScript = GHTool.CreateConfirmationPanel(SpeedUpYesHanlder, null, null, Localization.GetLocalizedString(78), Localization.GetLocalizedString(79) + num + " " + Localization.GetDiamondString(num) + Localization.GetLocalizedString(80));
		panelScript.parameter1 = iWorkshopItemScript;
	}

	private void SpeedUpYesHanlder(PanelScript iPanelScript)
	{
		WorkshopItemScript workshopItemScript = (WorkshopItemScript)iPanelScript.parameter1;
		GameModel.instance.SpeedUpAssemblingWeapon(workshopItemScript.weaponID);
		workshopItemScript.UpdateAssembleButton();
		GHTool.PlaySound(Sound.soundPurchase);
	}

	public void OpenPopUpBar(WeaponPartID iWeaponPartID)
	{
		isPopUpPanelOpened = true;
		MonoBehaviour.print("opening popup bar for:" + iWeaponPartID);
		UpdatePopUpBarGUI(iWeaponPartID);
		popUpPanel.transform.localPosition = popUpInPosition;
		GHTool.PlaySound(Sound.soundButtonClick);
	}

	public void ClosePopUpBar()
	{
		GHTool.PlaySound(Sound.soundButtonClick);
		isPopUpPanelOpened = false;
		popUpPanel.transform.localPosition = popUpOutPosition;
	}

	private void SpeedUpWithDiamonds()
	{
	}

	public void SelectPopUpBarWeaponPartDelegate(GameObject iSender)
	{
		if (iSender == null)
		{
			Debug.LogError("SelectWeaponPartDelegate.iSender is NULL");
			return;
		}
		WorkshopWeaponPartItemScript component = iSender.GetComponent<WorkshopWeaponPartItemScript>();
		if (component == null)
		{
			Debug.LogError("SelectWeaponPartDelegate.iSender's GameObject doesn't contain the WeaponPartItemScript component!");
		}
		else
		{
			UpdatePopUpBarGUI(component.weaponPartID);
		}
	}

	private void UpdatePopUpBarGUI(WeaponPartID iWeaponPartID)
	{
		currentPopUpWeaponPartID = iWeaponPartID;
		WeaponPartInfo weaponPartInfo = GameModel.instance.GetWeaponPartInfo(iWeaponPartID);
		if (weaponPartInfo == null)
		{
			Debug.LogWarning("Pop up bar GUI didn't get updated because the WeaponInfo is not found.");
			return;
		}
		GHTool.ChangeSprite(popUpBarWeaponPartThumbnail, "iconWeaponPart" + currentPopUpWeaponPartID);
		MonoBehaviour.print("spirte name:iconWeaponPart" + currentPopUpWeaponPartID);
		popUpWeaponPartName.Text = weaponPartInfo.GetWeaponPartName();
		if (weaponPartInfo != null)
		{
			MonoBehaviour.print("info.rareness:" + weaponPartInfo.rareness);
			if (weaponPartInfo.rareness == WeaponPartRareness.Rare)
			{
				GHTool.ChangeSprite(popUpRarenessSprite, "workshopWeaponPartRarenessRare");
				popUpRarenessText.Text = Localization.GetLocalizedString(81);
			}
			else if (weaponPartInfo.rareness == WeaponPartRareness.Legendary || weaponPartInfo.isPirateOnly)
			{
				GHTool.ChangeSprite(popUpRarenessSprite, "workshopWeaponPartRarenessLegendary");
				popUpRarenessText.Text = Localization.GetLocalizedString(82);
			}
			else
			{
				popUpRarenessText.Text = Localization.GetLocalizedString(83);
			}
		}
		if (weaponPartInfo.isPirateOnly)
		{
			popUpBarBuyPrice.Text = "?";
		}
		else
		{
			popUpBarBuyPrice.Text = string.Empty + (int)weaponPartInfo.costDiamond;
		}
		UpdateSellButton();
	}

	private void UpdateSellButton()
	{
		WeaponPartInfo weaponPartInfo = GameModel.instance.GetWeaponPartInfo(currentPopUpWeaponPartID);
		Color color = ((weaponPartInfo.count <= 0) ? GHConst.COLOR_DISABLED : GHConst.COLOR_REGULAR);
		sellSprite.color = color;
		sellLabel.color = color;
		sellAmountLabel.color = color;
		sellAmountLabel.Text = string.Empty + (int)weaponPartInfo.sellPrice;
	}

	private void OnDestroy()
	{
		GameModel.changedLanguageDelegate = (GameModel.ChangedLanguageDelegate)Delegate.Remove(GameModel.changedLanguageDelegate, new GameModel.ChangedLanguageDelegate(SetLanguageHandler));
	}

	private void SetLanguageHandler(Language iLanguage)
	{
		SetLanguage(iLanguage);
	}

	private void SetLanguage(Language iLanguage)
	{
		SetFonts();
		popUpBarBuyText.Text = Localization.GetLocalizedString(106);
		sellLabel.Text = Localization.GetLocalizedString(107);
		popUpPiratePlayText.Text = Localization.GetLocalizedString(34);
		panelTitle.Text = Localization.GetLocalizedString(125);
	}

	private void SetFonts()
	{
		FontModel fontModel = GameModel.instance.fontModel;
		MonoBehaviour.print("Langage --- " + GameModel.language);
		fontModel.SetWorkshopPanelTitleFont(panelTitle);
		fontModel.SetWorkshopPopupBuyFont(popUpBarBuyText);
		fontModel.SetWorkshopPopupRarenessFont(popUpRarenessText);
		fontModel.SetWorkshopPopupSellFont(sellLabel);
		fontModel.SetWorkshopPopupWeaponPartNameFont(popUpWeaponPartName);
		fontModel.SetWorkshopPopupChestGamePlayFont(popUpPiratePlayText);
	}
}
