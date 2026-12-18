using System;
using UnityEngine;

public class InventoryPanelScript : PanelScript
{
	public SpriteText titleText;

	public tk2dButton closeButton;

	public tk2dButton darkScreenButton;

	public tk2dSprite highlighterSprite;

	public GameObject inventoryWeaponPartGO;

	public tk2dSprite currentPartSprite;

	public SpriteText currentPartNameText;

	public SpriteText currentPartOwnCountText;

	public tk2dButton buyButton;

	public SpriteText buyDiamondPriceText;

	public SpriteText buyLabel;

	public tk2dButton sellButton;

	public SpriteText sellCoinPriceText;

	public SpriteText sellLabel;

	private InventoryWeaponPart[] inventoryWeaponPart;

	private WeaponPartID currentSelectedWeaponPartID;

	public void InitInventoryPanelScript()
	{
		inventoryWeaponPart = new InventoryWeaponPart[GHConst.WEAPON_PART_ID_COUNT];
		Camera hudCamera = HUD.instance.hudCamera;
		float num = -0.956f;
		float num2 = 0.415f;
		float num3 = 0.35f;
		float num4 = 0.33f;
		float num5 = num;
		float y = num2;
		for (int i = 1; i < GHConst.WEAPON_PART_ID_COUNT; i++)
		{
			GameObject gameObject = UnityEngine.Object.Instantiate(inventoryWeaponPartGO);
			InventoryWeaponPart component = gameObject.GetComponent<InventoryWeaponPart>();
			gameObject.transform.parent = base.transform;
			int num6 = i - 1;
			if (num6 % 5 == 0)
			{
				num5 = num;
				y = num2 - num4 * ((float)num6 / 5f);
			}
			else
			{
				num5 = num + num3 * (float)(num6 % 5);
			}
			component.transform.localPosition = new Vector3(num5, y, -0.2f);
			component.partButton.viewCamera = hudCamera;
			component.partButton.ButtonPressedEvent += PartButtonHandler;
			WeaponPartInfo weaponPartInfo = GameModel.instance.weaponModel.GetWeaponPartInfo((WeaponPartID)i);
			if (weaponPartInfo == null)
			{
				Debug.LogError("Weapon Part:" + i + " is missing!");
			}
			else
			{
				component.weaponPartID = weaponPartInfo.weaponPartID;
				component.partCountText.Text = weaponPartInfo.count + string.Empty;
				GHTool.ChangeSprite(component.partSprite, "inventory" + weaponPartInfo.weaponPartID);
			}
			inventoryWeaponPart[(int)weaponPartInfo.weaponPartID] = component;
		}
		inventoryWeaponPartGO.SetActive(value: false);
		WeaponPartInfo.weaponPartCountChangedDelegate = (WeaponPartInfo.WeaponPartCountChangedDelegate)Delegate.Combine(WeaponPartInfo.weaponPartCountChangedDelegate, new WeaponPartInfo.WeaponPartCountChangedDelegate(WeaponPartCountChangedHandler));
	}

	private new void Start()
	{
		Camera hudCamera = HUD.instance.hudCamera;
		closeButton.viewCamera = hudCamera;
		darkScreenButton.viewCamera = hudCamera;
		buyButton.viewCamera = hudCamera;
		sellButton.viewCamera = hudCamera;
		closeButton.ButtonPressedEvent += CloseButtonHandler;
		darkScreenButton.ButtonPressedEvent += CloseButtonHandler;
		buyButton.ButtonPressedEvent += BuyButtonHandler;
		sellButton.ButtonPressedEvent += SellButtonHandler;
		GameModel.changedLanguageDelegate = (GameModel.ChangedLanguageDelegate)Delegate.Combine(GameModel.changedLanguageDelegate, new GameModel.ChangedLanguageDelegate(UpdateLanguage));
		UpdateLanguage(GameModel.language);
	}

	public void Highlight(WeaponPartID iWeaponPartID)
	{
		HighlightHelper(GameModel.instance.weaponModel.GetWeaponPartInfo(iWeaponPartID));
	}

	private void HighlightHelper(WeaponPartInfo iWeaponPartInfo)
	{
		currentSelectedWeaponPartID = iWeaponPartInfo.weaponPartID;
		int num = inventoryWeaponPart.Length;
		if ((int)iWeaponPartInfo.weaponPartID < inventoryWeaponPart.Length)
		{
			Vector3 position = inventoryWeaponPart[(int)iWeaponPartInfo.weaponPartID].partButton.transform.position;
			position.x += 0.006f;
			highlighterSprite.transform.position = position;
			currentPartNameText.Text = iWeaponPartInfo.GetDisplayName();
			currentPartOwnCountText.Text = iWeaponPartInfo.count + string.Empty;
			GHTool.ChangeSprite(currentPartSprite, "inventory" + iWeaponPartInfo.weaponPartID);
			buyDiamondPriceText.Text = iWeaponPartInfo.GetWeaponPartDiamondCost() + string.Empty;
			sellCoinPriceText.Text = iWeaponPartInfo.sellPrice + string.Empty;
		}
	}

	private void OnDestroy()
	{
		GameModel.changedLanguageDelegate = (GameModel.ChangedLanguageDelegate)Delegate.Remove(GameModel.changedLanguageDelegate, new GameModel.ChangedLanguageDelegate(UpdateLanguage));
	}

	private void PartButtonHandler(tk2dButton iButton)
	{
		WeaponPartID weaponPartID = iButton.GetComponent<InventoryWeaponPart>().weaponPartID;
		WeaponPartInfo weaponPartInfo = GameModel.instance.weaponModel.GetWeaponPartInfo(weaponPartID);
		SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
		HighlightHelper(weaponPartInfo);
	}

	private void BuyButtonHandler(tk2dButton iButton)
	{
		if (GameModel.instance.weaponModel.BuyWeaponPart(currentSelectedWeaponPartID))
		{
			SoundManager.instance.PlaySound(SoundEnum.soundPurchase);
			inventoryWeaponPart[(int)currentSelectedWeaponPartID].partCountText.Text = GameModel.instance.weaponModel.GetWeaponPartCount(currentSelectedWeaponPartID) + string.Empty;
		}
	}

	private void SellButtonHandler(tk2dButton iButton)
	{
		WeaponPartInfo weaponPartInfo = GameModel.instance.weaponModel.GetWeaponPartInfo(currentSelectedWeaponPartID);
		if (weaponPartInfo.count > 0)
		{
			SoundManager.instance.PlaySound(SoundEnum.soundPurchase);
			GameModel.instance.weaponModel.SellWeaponPart(currentSelectedWeaponPartID);
			inventoryWeaponPart[(int)currentSelectedWeaponPartID].partCountText.Text = GameModel.instance.weaponModel.GetWeaponPartCount(currentSelectedWeaponPartID) + string.Empty;
		}
	}

	private void CloseButtonHandler(tk2dButton iButton)
	{
		SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
		base.gameObject.SetActive(value: false);
	}

	private void WeaponPartCountChangedHandler(WeaponPartID iWeaponPartID, int iCount)
	{
		inventoryWeaponPart[(int)iWeaponPartID].partCountText.Text = iCount + string.Empty;
		currentPartOwnCountText.Text = iCount + string.Empty;
	}

	public void UpdateLanguage(Language iLanguage)
	{
		titleText.Text = string.Empty;
		buyLabel.Text = string.Empty;
		sellLabel.Text = string.Empty;
		currentPartNameText.Text = string.Empty;
		FontModel fontModel = GameModel.instance.fontModel;
		fontModel.SetInventoryPanelTitleFont(titleText);
		fontModel.SetInventoryPanelBuySellFont(buyLabel);
		fontModel.SetInventoryPanelBuySellFont(sellLabel);
		fontModel.SetInventoryPanelTitleFont(currentPartNameText);
		titleText.Text = Localization.GetLocalizedString(149);
		buyLabel.Text = Localization.GetLocalizedString(192);
		sellLabel.Text = Localization.GetLocalizedString(107);
		WeaponPartInfo weaponPartInfo = GameModel.instance.weaponModel.GetWeaponPartInfo(currentSelectedWeaponPartID);
		if (weaponPartInfo != null && weaponPartInfo.weaponPartID != 0)
		{
			currentPartNameText.Text = weaponPartInfo.GetDisplayName();
		}
	}
}
