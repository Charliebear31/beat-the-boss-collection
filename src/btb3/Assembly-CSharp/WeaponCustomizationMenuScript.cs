using System;
using System.Collections.Generic;
using UnityEngine;

public class WeaponCustomizationMenuScript : MonoBehaviour
{
	private Vector3 APPLY_BUTTON_TEXT_POS = new Vector3(-0.288f, -0.0059f, -0.1f);

	private Vector3 SCROLL_LIST_IN_POS = new Vector3(0.25f, -0.075f, -0.3f);

	private Vector3 SCROLL_LIST_OUT_POS = new Vector3(2f, -0.07f, -0.3f);

	public Transform weaponIconTran;

	public GameObject prefabSkinMenuItem;

	public GameObject prefabSkinMenuItemNone;

	public UIScrollList[] skinScrollList = new UIScrollList[4];

	public tk2dButton[] skinCategoryButton = new tk2dButton[4];

	public GameObject[] skinCategoryButtonNewIcon = new GameObject[4];

	public tk2dButton applyButton;

	public SpriteText applyButtonText;

	public GameObject currentTabIcon;

	public SpriteText freeText;

	public SpriteText coinText;

	public tk2dSprite coinSprite;

	private SkinCategory currentSkinCategory;

	private SkinID currentSkinID;

	private WeaponID weaponIconID;

	private GameObject currentWeaponIcon;

	private WeaponCustomizationIconScript iconScript;

	public GameObject weaponNotEditableGO;

	public SpriteText weaponNotEditableText;

	private Dictionary<SkinID, SkinMenuItemScript> skinIcons = new Dictionary<SkinID, SkinMenuItemScript>();

	public tk2dButton closeButton;

	public GameObject currentItemIcon { get; private set; }

	private void Update()
	{
	}

	private void Start()
	{
		skinCategoryButton[0].ButtonPressedEvent += SkinCategory1ButtonHandler;
		skinCategoryButton[1].ButtonPressedEvent += SkinCategory2ButtonHandler;
		skinCategoryButton[2].ButtonPressedEvent += SkinCategory3ButtonHandler;
		skinCategoryButton[3].ButtonPressedEvent += SkinCategory4ButtonHandler;
		skinCategoryButton[0].viewCamera = HUD.instance.hudCamera;
		skinCategoryButton[1].viewCamera = HUD.instance.hudCamera;
		skinCategoryButton[2].viewCamera = HUD.instance.hudCamera;
		skinCategoryButton[3].viewCamera = HUD.instance.hudCamera;
		skinCategoryButtonNewIcon[0].SetActive(value: false);
		skinCategoryButtonNewIcon[1].SetActive(value: false);
		skinCategoryButtonNewIcon[2].SetActive(value: false);
		skinCategoryButtonNewIcon[3].SetActive(value: false);
		closeButton.ButtonPressedEvent += CloseButtonHandler;
		closeButton.viewCamera = HUD.instance.hudCamera;
		applyButton.ButtonPressedEvent += ApplyButtonHandler;
		applyButton.viewCamera = HUD.instance.hudCamera;
		coinText.GetComponent<Renderer>().enabled = false;
		coinSprite.GetComponent<Renderer>().enabled = false;
		freeText.GetComponent<Renderer>().enabled = false;
		weaponNotEditableGO.transform.position = GHConst.POS_OFF_SCREEN;
		FillAllScollLists();
		SelectSkinCategory(SkinCategory.Category0);
		SkinModel skinModel = GameModel.instance.skinModel;
		skinModel.skinUnlockedDelegate = (SkinModel.SkinUnlockedDelegate)Delegate.Combine(skinModel.skinUnlockedDelegate, new SkinModel.SkinUnlockedDelegate(HandleSkinUnlock));
		GameModel.changedLanguageDelegate = (GameModel.ChangedLanguageDelegate)Delegate.Combine(GameModel.changedLanguageDelegate, new GameModel.ChangedLanguageDelegate(UpdateLanguage));
		UpdateLanguage(GameModel.language);
	}

	private void HandleSkinUnlock(SkinID skinID)
	{
		SkinCategory skinCategory = GameModel.instance.skinModel.allSkinInfo[skinID].skinCategory;
		if (skinCategory != currentSkinCategory)
		{
			skinCategoryButtonNewIcon[(int)skinCategory].SetActive(value: true);
		}
		if (skinIcons.ContainsKey(skinID))
		{
			skinIcons[skinID].UnlockCustomizationIcon();
		}
	}

	private void FillAllScollLists()
	{
		GameObject gameObject = new GameObject().AddComponent<UIListItemContainer>().gameObject;
		gameObject.name = "SkinContainerNone";
		gameObject.layer = 8;
		GameObject gameObject2 = UnityEngine.Object.Instantiate(prefabSkinMenuItemNone);
		gameObject2.transform.parent = gameObject.transform;
		gameObject2.transform.localPosition = new Vector3(-0f, 0f, 0f);
		SkinMenuItemScript component = gameObject2.GetComponent<SkinMenuItemScript>();
		component.InitScript(SkinID.None, SkinMenuItemClickedHandler);
		skinScrollList[0].AddItem(gameObject);
		skinIcons.Add(SkinID.None, component);
		GameModel instance = GameModel.instance;
		for (int i = 0; i < 4; i++)
		{
			SkinCategory iCategory = (SkinCategory)i;
			SkinInfo[] skinList = instance.skinModel.GetSkinList(iCategory);
			if (skinList == null)
			{
				Debug.LogError("Skin List is fucked up. Delete Save File");
				continue;
			}
			for (int j = 0; j < skinList.Length; j++)
			{
				if (!skinList[j].isSeventeenPlus || GameModel.isRatedR)
				{
					GameObject gameObject3 = new GameObject().AddComponent<UIListItemContainer>().gameObject;
					gameObject3.name = "SkinContainer" + j;
					gameObject3.layer = 8;
					GameObject gameObject4 = UnityEngine.Object.Instantiate(prefabSkinMenuItem);
					gameObject4.transform.parent = gameObject3.transform;
					gameObject4.transform.localPosition = new Vector3(-0f, 0f, 0f);
					SkinMenuItemScript component2 = gameObject4.GetComponent<SkinMenuItemScript>();
					component2.InitScript(skinList[j].skinID, SkinMenuItemClickedHandler);
					skinScrollList[i].AddItem(gameObject3);
					skinIcons.Add(skinList[j].skinID, component2);
				}
			}
		}
	}

	private void SkinMenuItemClickedHandler(SkinID iSkinID)
	{
		SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
		if (currentWeaponIcon != null && iconScript != null && (iSkinID == SkinID.None || !GameModel.instance.skinModel.allSkinInfo[iSkinID].IsSkinLocked()))
		{
			iconScript.SwitchSkin(iSkinID);
			skinIcons[currentSkinID].ToggleSelectBox(turnOn: false);
			currentSkinID = iSkinID;
			skinIcons[currentSkinID].ToggleSelectBox(turnOn: true);
			if (GameModel.instance.weaponModel.GetWeaponInfo(weaponIconID).skinID == currentSkinID)
			{
				coinText.GetComponent<Renderer>().enabled = false;
				coinSprite.GetComponent<Renderer>().enabled = false;
				freeText.GetComponent<Renderer>().enabled = false;
				DisableApplyButton();
			}
			else if (iSkinID == SkinID.None)
			{
				coinText.GetComponent<Renderer>().enabled = false;
				coinSprite.GetComponent<Renderer>().enabled = false;
				freeText.GetComponent<Renderer>().enabled = true;
				EnableApplyButtonWithFreeText();
			}
			else
			{
				coinText.GetComponent<Renderer>().enabled = true;
				coinSprite.GetComponent<Renderer>().enabled = true;
				freeText.GetComponent<Renderer>().enabled = false;
				EnableApplyButton();
				coinText.Text = string.Empty + GameModel.instance.skinModel.GetSkinInfo(currentSkinID).skinCost;
			}
		}
	}

	private void SkinCategory1ButtonHandler(tk2dButton iButton)
	{
		SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
		skinCategoryButtonNewIcon[0].SetActive(value: false);
		currentTabIcon.transform.position = new Vector3(iButton.transform.position.x, currentTabIcon.transform.position.y, iButton.transform.position.z + 0.1f);
		SelectSkinCategory(SkinCategory.Category0);
	}

	private void SkinCategory2ButtonHandler(tk2dButton iButton)
	{
		SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
		skinCategoryButtonNewIcon[1].SetActive(value: false);
		currentTabIcon.transform.position = new Vector3(iButton.transform.position.x, currentTabIcon.transform.position.y, iButton.transform.position.z + 0.1f);
		SelectSkinCategory(SkinCategory.Category1);
	}

	private void SkinCategory3ButtonHandler(tk2dButton iButton)
	{
		SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
		skinCategoryButtonNewIcon[2].SetActive(value: false);
		currentTabIcon.transform.position = new Vector3(iButton.transform.position.x, currentTabIcon.transform.position.y, iButton.transform.position.z + 0.1f);
		SelectSkinCategory(SkinCategory.Category2);
	}

	private void SkinCategory4ButtonHandler(tk2dButton iButton)
	{
		SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
		skinCategoryButtonNewIcon[3].SetActive(value: false);
		currentTabIcon.transform.position = new Vector3(iButton.transform.position.x, currentTabIcon.transform.position.y, iButton.transform.position.z + 0.1f);
		SelectSkinCategory(SkinCategory.Category3);
	}

	private void SelectSkinCategory(SkinCategory iCategory)
	{
		UIScrollList[] array = skinScrollList;
		foreach (UIScrollList uIScrollList in array)
		{
			uIScrollList.transform.localPosition = SCROLL_LIST_OUT_POS;
		}
		skinScrollList[(int)iCategory].transform.localPosition = SCROLL_LIST_IN_POS;
		currentSkinCategory = iCategory;
	}

	public void SwitchWeaponIconTo(WeaponID iWeaponID)
	{
		if (weaponIconID == iWeaponID)
		{
			return;
		}
		DestroyIcon();
		weaponIconID = iWeaponID;
		bool flag = GameModel.instance.weaponModel.allWeaponInfo[iWeaponID].isCustomizable;
		if (flag)
		{
			GameObject gameObject = Resources.Load(string.Concat("WeaponCustomizationIcons/", iWeaponID, "IconPrefab")) as GameObject;
			if (gameObject != null)
			{
				weaponNotEditableGO.transform.position = GHConst.POS_OFF_SCREEN;
				skinIcons[currentSkinID].ToggleSelectBox(turnOn: false);
				currentSkinID = GameModel.instance.weaponModel.allWeaponInfo[iWeaponID].skinID;
				skinIcons[currentSkinID].ToggleSelectBox(turnOn: true);
				DisableApplyButton();
				coinText.GetComponent<Renderer>().enabled = false;
				coinSprite.GetComponent<Renderer>().enabled = false;
				freeText.GetComponent<Renderer>().enabled = false;
				GameObject gameObject2 = UnityEngine.Object.Instantiate(gameObject);
				gameObject2.transform.parent = weaponIconTran;
				gameObject2.transform.localPosition = Vector3.zero;
				iconScript = gameObject2.GetComponent<WeaponCustomizationIconScript>();
				currentWeaponIcon = gameObject2;
			}
			else
			{
				flag = false;
			}
		}
		if (!flag)
		{
			if (currentWeaponIcon != null)
			{
				UnityEngine.Object.Destroy(currentWeaponIcon);
			}
			weaponNotEditableGO.transform.parent = weaponIconTran;
			weaponNotEditableGO.transform.localPosition = Vector3.zero;
			if (GameModel.language == Language.English)
			{
				weaponNotEditableText.Text = GameModel.instance.weaponModel.allWeaponInfo[iWeaponID].GetWeaponName() + Localization.GetLocalizedString(" is not editable");
			}
			else
			{
				weaponNotEditableText.Text = Localization.GetLocalizedString(150);
			}
			DisableApplyButton();
			coinText.GetComponent<Renderer>().enabled = false;
			coinSprite.GetComponent<Renderer>().enabled = false;
			freeText.GetComponent<Renderer>().enabled = false;
		}
	}

	private void ApplyButtonHandler(tk2dButton iButton)
	{
		SoundManager.instance.PlaySound(SoundEnum.soundPurchase);
		WeaponInfo weaponInfo = GameModel.instance.weaponModel.allWeaponInfo[weaponIconID];
		if (weaponInfo.skinID == currentSkinID)
		{
			Debug.Log(string.Concat(currentSkinID, " already applied"));
			return;
		}
		float num = ((currentSkinID != 0) ? GameModel.instance.skinModel.allSkinInfo[currentSkinID].skinCost : 0f);
		if (IAPController.instance.CheckIfHaveEnoughToSpend(iIsDiamond: false, num, IAPConvertType.Test, "skins"))
		{
			GameModel.instance.objectiveModel.AddToWeaponCustomizationObjectives();
			GameModel.instance.playerModel.SpendCoins(num);
			weaponInfo.SetSkinID(currentSkinID);
			coinText.GetComponent<Renderer>().enabled = false;
			coinSprite.GetComponent<Renderer>().enabled = false;
			freeText.GetComponent<Renderer>().enabled = false;
			DisableApplyButton();
			HUD.instance.CloseMainMenu();
		}
	}

	private void DisableApplyButton()
	{
		applyButton.enabled = false;
		applyButton.GetComponent<tk2dSlicedSprite>().color = new Color(0.3f, 0.3f, 0.3f, 0.3f);
		applyButtonText.transform.localPosition = new Vector3(0f, APPLY_BUTTON_TEXT_POS.y, APPLY_BUTTON_TEXT_POS.z);
		applyButtonText.SetAnchor(SpriteText.Anchor_Pos.Middle_Center);
		applyButtonText.Text = Localization.GetLocalizedString(176);
	}

	private void EnableApplyButton()
	{
		applyButton.enabled = true;
		applyButton.GetComponent<tk2dSlicedSprite>().color = Color.white;
		applyButtonText.transform.localPosition = APPLY_BUTTON_TEXT_POS;
		applyButtonText.SetAnchor(SpriteText.Anchor_Pos.Middle_Left);
		applyButtonText.Text = Localization.GetLocalizedString(151);
	}

	private void EnableApplyButtonWithFreeText()
	{
		applyButton.enabled = true;
		applyButton.GetComponent<tk2dSlicedSprite>().color = Color.white;
		applyButtonText.Text = Localization.GetLocalizedString(string.Empty);
	}

	private void DestroyIcon()
	{
		if (iconScript != null)
		{
			iconScript = null;
		}
		if (currentWeaponIcon != null)
		{
			UnityEngine.Object.Destroy(currentWeaponIcon);
		}
	}

	private void CloseButtonHandler(tk2dButton iButton)
	{
		SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
		FontModel fontModel = GameModel.instance.fontModel;
		if (currentSkinID != 0)
		{
			WeaponInfo weaponInfo = GameModel.instance.weaponModel.GetWeaponInfo(weaponIconID);
			int num = (int)GameModel.instance.skinModel.GetSkinInfo(currentSkinID).skinCost;
			bool flag = GameModel.instance.playerModel.HasEnoughCoins(num);
			if (weaponInfo.isCustomizable && weaponInfo.skinID != currentSkinID && flag)
			{
				PanelScript panelScript = HUD.instance.panelModel.CreateConfirmationPanel(ConfirmApplyTextureYesHandler, ConfirmApplyTextureNoHandler, ConfirmApplyTextureNoHandler, string.Empty, string.Empty);
				fontModel.SetDefaultMyraidFont(panelScript.title);
				fontModel.SetDefaultMyraidFont(panelScript.description);
				fontModel.SetDefaultMyraidFont(panelScript.yesButtonText);
				fontModel.SetDefaultMyraidFont(panelScript.noButtonText);
				string description = Localization.GetLocalizedString(237) + "  [" + num + " " + Localization.GetLocalizedString(7) + "]";
				panelScript.SetDescription(description);
				panelScript.SetTitle(Localization.GetLocalizedString(236));
				panelScript.SetYesButtonText(Localization.GetLocalizedString(91));
				panelScript.SetNoButtonText(Localization.GetLocalizedString(92));
			}
			else
			{
				HUD.instance.CloseMainMenu();
			}
		}
		else
		{
			HUD.instance.CloseMainMenu();
		}
	}

	private void ConfirmApplyTextureYesHandler(PanelScript iPanelScript)
	{
		ApplyButtonHandler(null);
		HUD.instance.CloseMainMenu();
	}

	private void ConfirmApplyTextureNoHandler(PanelScript iPanelScript)
	{
		SkinMenuItemClickedHandler(GameModel.instance.weaponModel.GetWeaponInfo(weaponIconID).skinID);
		SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
		HUD.instance.CloseMainMenu();
	}

	private void OnDestroy()
	{
		GameModel.changedLanguageDelegate = (GameModel.ChangedLanguageDelegate)Delegate.Remove(GameModel.changedLanguageDelegate, new GameModel.ChangedLanguageDelegate(UpdateLanguage));
	}

	private void UpdateLanguage(Language iLanguage)
	{
		applyButtonText.Text = string.Empty;
		freeText.Text = string.Empty;
		weaponNotEditableText.Text = string.Empty;
		FontModel fontModel = GameModel.instance.fontModel;
		fontModel.SetWeaponCustomizationPaintFont(applyButtonText);
		fontModel.SetWeaponCustomizationFREEFont(freeText);
		fontModel.SetWeaponCustomizationWeaponNotEditableFont(weaponNotEditableText);
		freeText.Text = Localization.GetLocalizedString(126);
		weaponNotEditableText.Text = Localization.GetLocalizedString(150);
		WeaponInfo weaponInfo = GameModel.instance.weaponModel.GetWeaponInfo(weaponIconID);
		if (weaponInfo != null && weaponInfo.weaponID != 0)
		{
			if (weaponInfo.skinID == currentSkinID)
			{
				applyButtonText.Text = Localization.GetLocalizedString(176);
			}
			else
			{
				applyButtonText.Text = Localization.GetLocalizedString(151);
			}
		}
	}
}
