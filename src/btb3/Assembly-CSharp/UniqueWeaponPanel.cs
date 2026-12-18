using System;
using UnityEngine;

public class UniqueWeaponPanel : MonoBehaviour
{
	private Vector3 UNIQUE_WEAPON_PANEL_IN_POS = new Vector3(-1.375f, -1f, 2f);

	private Vector3 UNIQUE_WEAPON_PANEL_OUT_POS = new Vector3(1.9f, -1f, 2f);

	private float ASSEMBLER_TIMER_MAX_X_SCALE = 68f;

	public tk2dButton closeButton;

	public tk2dSprite weaponSprite;

	public SpriteText weaponNameText;

	public GameObject requirementGO;

	public GameObject assemblingBarGO;

	public tk2dButton assembleButton;

	public SpriteText assembleLabel;

	public tk2dSprite assembleBarSprite;

	public SpriteText assembleTitleText;

	public SpriteText timerText;

	public tk2dButton speedUpButton;

	public tk2dButton getItNowButton;

	public SpriteText getItNowDiamondPriceText;

	public SpriteText speedUpAssemblingDiamondPriceText;

	public SpriteText getItNowLabel;

	public SpriteText speedUpLabel;

	public SpriteText reqTitleText;

	public tk2dButton[] reqPartButton;

	public tk2dSprite[] reqPartSprites;

	public SpriteText[] reqPartNeedCounts;

	public SpriteText[] reqPartOwnCounts;

	public WeaponID weaponID { get; private set; }

	public bool isShowing { get; private set; }

	private void Awake()
	{
		timerText.Text = string.Empty;
		if (GameModel.IsIPad())
		{
			UNIQUE_WEAPON_PANEL_IN_POS = new Vector3(-1.375f, -1.23f, 2f);
			UNIQUE_WEAPON_PANEL_OUT_POS = new Vector3(1.9f, -1.23f, 2f);
		}
	}

	private void Start()
	{
		weaponID = WeaponID.None;
		closeButton.ButtonPressedEvent += CloseButtonHandler;
		assembleButton.ButtonPressedEvent += AssembleButtonHandler;
		speedUpButton.ButtonPressedEvent += SpeedUpButtonHandler;
		getItNowButton.ButtonPressedEvent += GetItNowButtonHandler;
		reqPartButton[0].ButtonPressedEvent += InventoryButtonHandler;
		reqPartButton[1].ButtonPressedEvent += InventoryButtonHandler;
		reqPartButton[2].ButtonPressedEvent += InventoryButtonHandler;
		Camera hudCamera = HUD.instance.hudCamera;
		closeButton.viewCamera = hudCamera;
		assembleButton.viewCamera = hudCamera;
		speedUpButton.viewCamera = hudCamera;
		getItNowButton.viewCamera = hudCamera;
		reqPartButton[0].viewCamera = hudCamera;
		reqPartButton[1].viewCamera = hudCamera;
		reqPartButton[2].viewCamera = hudCamera;
		WeaponPartInfo.weaponPartCountChangedDelegate = (WeaponPartInfo.WeaponPartCountChangedDelegate)Delegate.Combine(WeaponPartInfo.weaponPartCountChangedDelegate, new WeaponPartInfo.WeaponPartCountChangedDelegate(WeaponPartCountChangedHandler));
		GameModel.changedLanguageDelegate = (GameModel.ChangedLanguageDelegate)Delegate.Combine(GameModel.changedLanguageDelegate, new GameModel.ChangedLanguageDelegate(UpdateLanguage));
		isShowing = false;
	}

	private void OnDestroy()
	{
		GameModel.changedLanguageDelegate = (GameModel.ChangedLanguageDelegate)Delegate.Remove(GameModel.changedLanguageDelegate, new GameModel.ChangedLanguageDelegate(UpdateLanguage));
	}

	public void UpdateUniqueWeaponPanel(WeaponID iWeaponID)
	{
		if (iWeaponID == WeaponID.None)
		{
			return;
		}
		WeaponModel weaponModel = GameModel.instance.weaponModel;
		WeaponInfo weaponInfo = weaponModel.GetWeaponInfo(iWeaponID);
		weaponID = iWeaponID;
		weaponModel.doneAssemblingDelegate = (WeaponModel.DoneAssemblingDelegate)Delegate.Combine(weaponModel.doneAssemblingDelegate, new WeaponModel.DoneAssemblingDelegate(DoneAssemblingDelegate));
		weaponModel.updateAssembleTimerDelegate = (WeaponModel.UpdateAssembleTimerDelegate)Delegate.Combine(weaponModel.updateAssembleTimerDelegate, new WeaponModel.UpdateAssembleTimerDelegate(UpdateAssembleTimerDelegate));
		assemblingBarGO.SetActive(value: false);
		weaponNameText.Text = weaponInfo.GetWeaponName();
		GHTool.ChangeSprite(weaponSprite, "iconWeapon" + iWeaponID);
		if (weaponInfo.weaponLevel == WeaponLevel.Locked)
		{
			requirementGO.SetActive(value: true);
			WeaponPartID[] weaponParts = weaponInfo.GetWeaponParts();
			int[] weaponPartCounts = weaponInfo.GetWeaponPartCounts();
			for (int i = 0; i < 3; i++)
			{
				WeaponPartInfo weaponPartInfo = weaponModel.GetWeaponPartInfo(weaponParts[i]);
				if (weaponPartInfo != null)
				{
					GHTool.ChangeSprite(reqPartSprites[i], "inventory" + weaponPartInfo.weaponPartID);
					reqPartNeedCounts[i].Text = weaponPartCounts[i] + string.Empty;
					reqPartOwnCounts[i].Text = Localization.GetLocalizedString(157) + " " + weaponPartInfo.count;
					reqPartButton[i].gameObject.GetComponent<EnumWeaponPart>().weaponPartID = weaponPartInfo.weaponPartID;
				}
			}
			reqPartNeedCounts[3].Text = weaponInfo.costCoin + string.Empty;
			if (GameModel.instance.weaponModel.CanAssembleWeapon(iWeaponID))
			{
				speedUpButton.gameObject.SetActive(value: false);
				getItNowButton.gameObject.SetActive(value: false);
				assembleButton.gameObject.SetActive(value: true);
			}
			else
			{
				speedUpButton.gameObject.SetActive(value: false);
				getItNowButton.gameObject.SetActive(value: true);
				assembleButton.gameObject.SetActive(value: false);
				getItNowDiamondPriceText.Text = GameModel.instance.weaponModel.GetUniqueWeaponNowCost(iWeaponID).ToString();
			}
		}
		else if (weaponInfo.weaponLevel == WeaponLevel.Assembling)
		{
			TimeSpan assembleTimeLeft = weaponInfo.GetAssembleTimeLeft();
			if (!weaponInfo.IsAssemblingDone())
			{
				assemblingBarGO.SetActive(value: true);
				requirementGO.SetActive(value: false);
				speedUpButton.gameObject.SetActive(value: true);
				getItNowButton.gameObject.SetActive(value: false);
				assembleButton.gameObject.SetActive(value: false);
				speedUpAssemblingDiamondPriceText.Text = ((int)GameModel.instance.weaponModel.GetDiamondCostToSpeedUpAssemble(weaponInfo.weaponID)).ToString();
				assembleTitleText.Text = Localization.GetLocalizedString(88) + "...";
			}
		}
	}

	public void OpenUniqueWeaponPanel()
	{
		GHTool.MoveTo(base.gameObject, UNIQUE_WEAPON_PANEL_IN_POS, 0.1f);
		isShowing = true;
	}

	public void CloseUniqueWeaponPanel()
	{
		GHTool.MoveTo(base.gameObject, UNIQUE_WEAPON_PANEL_OUT_POS, 0.1f);
		isShowing = false;
	}

	private void AssembleButtonHandler(tk2dButton iButton)
	{
		SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
		if (GameModel.instance.weaponModel.CanAssembleWeapon(weaponID))
		{
			GameModel.instance.weaponModel.AssembleWeapon(weaponID);
		}
		assembleButton.gameObject.SetActive(value: false);
		getItNowButton.gameObject.SetActive(value: false);
		speedUpButton.gameObject.SetActive(value: true);
		requirementGO.SetActive(value: false);
		assemblingBarGO.SetActive(value: true);
	}

	private void SpeedUpButtonHandler(tk2dButton iButton)
	{
		if (GameModel.instance.weaponModel.SpeedUpAssemblingWeapon(weaponID))
		{
			SoundManager.instance.PlaySound(SoundEnum.soundPurchase);
			assembleButton.gameObject.SetActive(value: false);
			getItNowButton.gameObject.SetActive(value: false);
			speedUpButton.gameObject.SetActive(value: false);
		}
		else
		{
			SoundManager.instance.PlaySound(SoundEnum.soundFail);
		}
	}

	private void GetItNowButtonHandler(tk2dButton iButton)
	{
		if (GameModel.instance.weaponModel.GetUniqueWeaponNow(weaponID))
		{
			SoundManager.instance.PlaySound(SoundEnum.soundPurchase);
			CloseUniqueWeaponPanel();
		}
		else
		{
			SoundManager.instance.PlaySound(SoundEnum.soundFail);
		}
	}

	private void CloseButtonHandler(tk2dButton iButton)
	{
		SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
		CloseUniqueWeaponPanel();
	}

	private void InventoryButtonHandler(tk2dButton iButton)
	{
		WeaponPartID weaponPartID = iButton.GetComponent<EnumWeaponPart>().weaponPartID;
		HUD.instance.mainMenu.ShowInventoryPanel(weaponPartID);
	}

	private void DoneAssemblingDelegate(WeaponInfo iWeaponInfo)
	{
		if (iWeaponInfo.weaponID == weaponID)
		{
			assembleButton.gameObject.SetActive(value: false);
			getItNowButton.gameObject.SetActive(value: false);
			speedUpButton.gameObject.SetActive(value: false);
		}
		SoundManager.instance.PlaySound(SoundEnum.soundPurchase);
		CloseUniqueWeaponPanel();
	}

	private void UpdateAssembleTimerDelegate(WeaponInfo iWeaponInfo, string iTimer)
	{
		if (iWeaponInfo.weaponID == weaponID)
		{
			if (!assemblingBarGO.activeSelf)
			{
				Debug.LogError("make self active");
				assemblingBarGO.SetActive(value: true);
			}
			float num = (float)(GameModel.instance.GetCurrentUTCDateTime() - iWeaponInfo.assembleStartTime).TotalMinutes;
			float num2 = num / iWeaponInfo.assembleTime;
			float x = num2 * ASSEMBLER_TIMER_MAX_X_SCALE;
			assembleBarSprite.scale = new Vector3(x, 1f, 1f);
			timerText.Text = iTimer;
		}
	}

	private void WeaponPartCountChangedHandler(WeaponPartID iWeaponPartID, int iCount)
	{
		if (weaponID != 0)
		{
			UpdateUniqueWeaponPanel(weaponID);
		}
	}

	private void UpdateLanguage(Language iLanguage)
	{
		weaponNameText.Text = string.Empty;
		reqTitleText.Text = string.Empty;
		getItNowLabel.Text = string.Empty;
		speedUpLabel.Text = string.Empty;
		assembleLabel.Text = string.Empty;
		assembleTitleText.Text = string.Empty;
		FontModel fontModel = GameModel.instance.fontModel;
		fontModel.SetUniqueWeaponPanelTitleFont(weaponNameText);
		fontModel.SetUniqueWeaponPanelRequirementFont(reqTitleText);
		fontModel.SetUniqueWeaponPanelSpeedUpGetItNowFont(getItNowLabel);
		fontModel.SetUniqueWeaponPanelSpeedUpGetItNowFont(speedUpLabel);
		fontModel.SetUniqueWeaponPanelSpeedUpGetItNowFont(assembleLabel);
		fontModel.SetUniqueWeaponPanelSpeedUpGetItNowFont(assembleTitleText);
		reqTitleText.Text = Localization.GetLocalizedString(95);
		getItNowLabel.Text = Localization.GetLocalizedString(160);
		speedUpLabel.Text = Localization.GetLocalizedString(78);
		assembleLabel.Text = Localization.GetLocalizedString(86);
		assembleTitleText.Text = Localization.GetLocalizedString(88) + "...";
		SpriteText[] array = reqPartOwnCounts;
		foreach (SpriteText spriteText in array)
		{
			spriteText.Text = string.Empty;
			fontModel.SetUniqueWeaponPanelOwnsFont(spriteText);
		}
		UpdateUniqueWeaponPanel(weaponID);
	}
}
