using System;
using UnityEngine;

public class BossCustomizationMenuItemScript : MonoBehaviour
{
	public delegate void BossCustomizationMenuItemClickedDelegate(BossCustomizationCategory iCategory, int iID);

	public delegate void UpdateCategoryIconDelegate(WeaponCategory iWeaponCategory);

	public UIButton clickArea;

	public SpriteText indexText;

	public tk2dSprite customizationBase;

	public tk2dSprite customizationIcon1;

	public tk2dSprite customizationIcon2;

	public GameObject lockedGO;

	public tk2dSprite lockedCostIcon;

	public SpriteText lockedCost;

	public SpriteText lockedLevel;

	public SpriteText lockedLabel;

	public GameObject buyButtonGO;

	public SpriteText buyLabel;

	public GameObject unlockedGO;

	public GameObject unlockedTagGO;

	public SpriteText unlockedCost;

	public tk2dSprite unlockedCostIcon;

	private BossCustomizationInfo info;

	private string DIAMOND_ICON = "menuDiamondIcon";

	private string COIN_ICON = "menuCoinIcon";

	private string HEAD_BASE = "HeadBase";

	private string HEAD_HALF_BASE = "HeadHalfBase";

	private string NONE_BASE = "OptionOnOff";

	public BossCustomizationMenuItemClickedDelegate bossCustomizationMenuItemClickedDelegate;

	public static UpdateCategoryIconDelegate updateCategoryIconDelegate;

	public GameObject newIconPrefab;

	private GameObject newIconGO;

	private Vector3 NEW_ICON_POS = new Vector3(-0.15f, 0.1f, -0.5f);

	public int enumIndex { get; private set; }

	public int scrollIndex { get; private set; }

	protected void Start()
	{
		GameModel.changedLanguageDelegate = (GameModel.ChangedLanguageDelegate)Delegate.Combine(GameModel.changedLanguageDelegate, new GameModel.ChangedLanguageDelegate(UpdateLanguage));
		UpdateLanguage(GameModel.language);
	}

	public void InitScriptForBodyBase(BossBaseID iBossBase, int iScrollIndex, BossCustomizationMenuItemClickedDelegate iBossCustomizationMenuItemClickedDelegate)
	{
		enumIndex = (int)iBossBase;
		scrollIndex = iScrollIndex - 1;
		info = GameModel.instance.bossModel.allBossBaseInfo[iBossBase];
		indexText.Text = iScrollIndex + string.Empty;
		if (info.isNew)
		{
			ShowNewIcon();
		}
		if (info.IsCostDiamonds())
		{
			SetUpTag(info.isUnlocked, info.isBought, isCostDiamonds: true, info.costDiamond);
		}
		else
		{
			SetUpTag(info.isUnlocked, info.isBought, isCostDiamonds: false, info.costCoin);
		}
		GHTool.ChangeSprite(customizationBase, iBossBase.ToString());
		bossCustomizationMenuItemClickedDelegate = (BossCustomizationMenuItemClickedDelegate)Delegate.Combine(bossCustomizationMenuItemClickedDelegate, iBossCustomizationMenuItemClickedDelegate);
		clickArea.AddInputDelegate(BossCustomizationMenuItemHandler);
	}

	public void InitScriptForClothing(ClothingID iClothing, int iScrollIndex, BossCustomizationMenuItemClickedDelegate iBossCustomizationMenuItemClickedDelegate)
	{
		enumIndex = (int)iClothing;
		scrollIndex = iScrollIndex - 1;
		info = GameModel.instance.bossModel.allClothingInfo[iClothing];
		indexText.Text = iScrollIndex + string.Empty;
		if (info.isNew)
		{
			ShowNewIcon();
		}
		if (info.IsCostDiamonds())
		{
			SetUpTag(info.isUnlocked, info.isBought, isCostDiamonds: true, info.costDiamond);
		}
		else
		{
			SetUpTag(info.isUnlocked, info.isBought, isCostDiamonds: false, info.costCoin);
		}
		bossCustomizationMenuItemClickedDelegate = (BossCustomizationMenuItemClickedDelegate)Delegate.Combine(bossCustomizationMenuItemClickedDelegate, iBossCustomizationMenuItemClickedDelegate);
		clickArea.AddInputDelegate(BossCustomizationMenuItemHandler);
		customizationBase.gameObject.SetActive(value: false);
		LoadCustomizationIcon(BossCustomizationCategory.Clothing, iClothing.ToString());
	}

	public void InitScriptForShoe(ShoeID iShoe, int iScrollIndex, BossCustomizationMenuItemClickedDelegate iBossCustomizationMenuItemClickedDelegate)
	{
		enumIndex = (int)iShoe;
		scrollIndex = iScrollIndex - 1;
		info = GameModel.instance.bossModel.allShoeInfo[iShoe];
		indexText.Text = iScrollIndex + string.Empty;
		if (info.isNew)
		{
			ShowNewIcon();
		}
		if (info.IsCostDiamonds())
		{
			SetUpTag(info.isUnlocked, info.isBought, isCostDiamonds: true, info.costDiamond);
		}
		else
		{
			SetUpTag(info.isUnlocked, info.isBought, isCostDiamonds: false, info.costCoin);
		}
		bossCustomizationMenuItemClickedDelegate = (BossCustomizationMenuItemClickedDelegate)Delegate.Combine(bossCustomizationMenuItemClickedDelegate, iBossCustomizationMenuItemClickedDelegate);
		clickArea.AddInputDelegate(BossCustomizationMenuItemHandler);
		customizationBase.gameObject.SetActive(value: false);
		LoadCustomizationIcon(BossCustomizationCategory.Shoe, iShoe.ToString());
	}

	public void InitScriptForBeard(BeardID iBeard, int iScrollIndex, BossCustomizationMenuItemClickedDelegate iBossCustomizationMenuItemClickedDelegate)
	{
		enumIndex = (int)iBeard;
		scrollIndex = iScrollIndex - 1;
		info = GameModel.instance.bossModel.allBeardInfo[iBeard];
		indexText.Text = iScrollIndex + string.Empty;
		if (info.isNew)
		{
			ShowNewIcon();
		}
		if (info.IsCostDiamonds())
		{
			SetUpTag(info.isUnlocked, info.isBought, isCostDiamonds: true, info.costDiamond);
		}
		else
		{
			SetUpTag(info.isUnlocked, info.isBought, isCostDiamonds: false, info.costCoin);
		}
		GHTool.ChangeSprite(customizationBase, HEAD_HALF_BASE);
		LoadCustomizationIcon(BossCustomizationCategory.Beard, iBeard.ToString());
		bossCustomizationMenuItemClickedDelegate = (BossCustomizationMenuItemClickedDelegate)Delegate.Combine(bossCustomizationMenuItemClickedDelegate, iBossCustomizationMenuItemClickedDelegate);
		clickArea.AddInputDelegate(BossCustomizationMenuItemHandler);
	}

	public void InitScriptForEye(EyeID iEye, int iScrollIndex, BossCustomizationMenuItemClickedDelegate iBossCustomizationMenuItemClickedDelegate)
	{
		enumIndex = (int)iEye;
		scrollIndex = iScrollIndex - 1;
		info = GameModel.instance.bossModel.allEyeInfo[iEye];
		indexText.Text = iScrollIndex + string.Empty;
		if (info.isNew)
		{
			ShowNewIcon();
		}
		if (info.IsCostDiamonds())
		{
			SetUpTag(info.isUnlocked, info.isBought, isCostDiamonds: true, info.costDiamond);
		}
		else
		{
			SetUpTag(info.isUnlocked, info.isBought, isCostDiamonds: false, info.costCoin);
		}
		GHTool.ChangeSprite(customizationBase, HEAD_BASE);
		LoadCustomizationIcon(BossCustomizationCategory.Eye, iEye.ToString());
		bossCustomizationMenuItemClickedDelegate = (BossCustomizationMenuItemClickedDelegate)Delegate.Combine(bossCustomizationMenuItemClickedDelegate, iBossCustomizationMenuItemClickedDelegate);
		clickArea.AddInputDelegate(BossCustomizationMenuItemHandler);
	}

	public void InitScriptForGlasses(GlassesID iGlasses, int iScrollIndex, BossCustomizationMenuItemClickedDelegate iBossCustomizationMenuItemClickedDelegate)
	{
		enumIndex = (int)iGlasses;
		scrollIndex = iScrollIndex - 1;
		info = GameModel.instance.bossModel.allGlassesInfo[iGlasses];
		indexText.Text = iScrollIndex + string.Empty;
		if (info.isNew)
		{
			ShowNewIcon();
		}
		if (info.IsCostDiamonds())
		{
			SetUpTag(info.isUnlocked, info.isBought, isCostDiamonds: true, info.costDiamond);
		}
		else
		{
			SetUpTag(info.isUnlocked, info.isBought, isCostDiamonds: false, info.costCoin);
		}
		GHTool.ChangeSprite(customizationBase, HEAD_BASE);
		LoadCustomizationIcon(BossCustomizationCategory.Glasses, iGlasses.ToString());
		bossCustomizationMenuItemClickedDelegate = (BossCustomizationMenuItemClickedDelegate)Delegate.Combine(bossCustomizationMenuItemClickedDelegate, iBossCustomizationMenuItemClickedDelegate);
		clickArea.AddInputDelegate(BossCustomizationMenuItemHandler);
	}

	public void InitScriptForHair(HairID iHair, int iScrollIndex, BossCustomizationMenuItemClickedDelegate iBossCustomizationMenuItemClickedDelegate)
	{
		enumIndex = (int)iHair;
		scrollIndex = iScrollIndex - 1;
		info = GameModel.instance.bossModel.allHairInfo[iHair];
		indexText.Text = iScrollIndex + string.Empty;
		if (info.isNew)
		{
			ShowNewIcon();
		}
		if (info.IsCostDiamonds())
		{
			SetUpTag(info.isUnlocked, info.isBought, isCostDiamonds: true, info.costDiamond);
		}
		else
		{
			SetUpTag(info.isUnlocked, info.isBought, isCostDiamonds: false, info.costCoin);
		}
		GHTool.ChangeSprite(customizationBase, HEAD_BASE);
		LoadCustomizationIcon(BossCustomizationCategory.Hair, iHair.ToString());
		bossCustomizationMenuItemClickedDelegate = (BossCustomizationMenuItemClickedDelegate)Delegate.Combine(bossCustomizationMenuItemClickedDelegate, iBossCustomizationMenuItemClickedDelegate);
		clickArea.AddInputDelegate(BossCustomizationMenuItemHandler);
	}

	public void InitScriptForMouth(MouthID iMouth, int iScrollIndex, BossCustomizationMenuItemClickedDelegate iBossCustomizationMenuItemClickedDelegate)
	{
		enumIndex = (int)iMouth;
		scrollIndex = iScrollIndex - 1;
		info = GameModel.instance.bossModel.allMouthInfo[iMouth];
		indexText.Text = iScrollIndex + string.Empty;
		if (info.isNew)
		{
			ShowNewIcon();
		}
		if (info.IsCostDiamonds())
		{
			SetUpTag(info.isUnlocked, info.isBought, isCostDiamonds: true, info.costDiamond);
		}
		else
		{
			SetUpTag(info.isUnlocked, info.isBought, isCostDiamonds: false, info.costCoin);
		}
		GHTool.ChangeSprite(customizationBase, HEAD_BASE);
		LoadCustomizationIcon(BossCustomizationCategory.Mouth, iMouth.ToString());
		bossCustomizationMenuItemClickedDelegate = (BossCustomizationMenuItemClickedDelegate)Delegate.Combine(bossCustomizationMenuItemClickedDelegate, iBossCustomizationMenuItemClickedDelegate);
		clickArea.AddInputDelegate(BossCustomizationMenuItemHandler);
	}

	public void InitScriptForNose(NoseID iNose, int iScrollIndex, BossCustomizationMenuItemClickedDelegate iBossCustomizationMenuItemClickedDelegate)
	{
		enumIndex = (int)iNose;
		scrollIndex = iScrollIndex - 1;
		info = GameModel.instance.bossModel.allNoseInfo[iNose];
		indexText.Text = iScrollIndex + string.Empty;
		if (info.isNew)
		{
			ShowNewIcon();
		}
		if (info.IsCostDiamonds())
		{
			SetUpTag(info.isUnlocked, info.isBought, isCostDiamonds: true, info.costDiamond);
		}
		else
		{
			SetUpTag(info.isUnlocked, info.isBought, isCostDiamonds: false, info.costCoin);
		}
		GHTool.ChangeSprite(customizationBase, HEAD_BASE);
		LoadCustomizationIcon(BossCustomizationCategory.Nose, iNose.ToString());
		bossCustomizationMenuItemClickedDelegate = (BossCustomizationMenuItemClickedDelegate)Delegate.Combine(bossCustomizationMenuItemClickedDelegate, iBossCustomizationMenuItemClickedDelegate);
		clickArea.AddInputDelegate(BossCustomizationMenuItemHandler);
	}

	public void InitScriptForHat(HatID iHat, int iScrollIndex, BossCustomizationMenuItemClickedDelegate iBossCustomizationMenuItemClickedDelegate)
	{
		enumIndex = (int)iHat;
		scrollIndex = iScrollIndex - 1;
		info = GameModel.instance.bossModel.allHatInfo[iHat];
		indexText.Text = iScrollIndex + string.Empty;
		if (info.isNew)
		{
			ShowNewIcon();
		}
		if (info.IsCostDiamonds())
		{
			SetUpTag(info.isUnlocked, info.isBought, isCostDiamonds: true, info.costDiamond);
		}
		else
		{
			SetUpTag(info.isUnlocked, info.isBought, isCostDiamonds: false, info.costCoin);
		}
		bossCustomizationMenuItemClickedDelegate = (BossCustomizationMenuItemClickedDelegate)Delegate.Combine(bossCustomizationMenuItemClickedDelegate, iBossCustomizationMenuItemClickedDelegate);
		clickArea.AddInputDelegate(BossCustomizationMenuItemHandler);
		customizationBase.gameObject.SetActive(value: false);
		LoadCustomizationIcon(BossCustomizationCategory.Hat, iHat.ToString());
	}

	public BossCustomizationInfo GetInfo()
	{
		return info;
	}

	private void BossCustomizationMenuItemHandler(ref POINTER_INFO ptr)
	{
		if (ptr.evt == POINTER_INFO.INPUT_EVENT.TAP && bossCustomizationMenuItemClickedDelegate != null)
		{
			bossCustomizationMenuItemClickedDelegate(info.bossCustomizationCategory, scrollIndex);
		}
	}

	private void SetUpTag(bool isUnlocked, bool isBought, bool isCostDiamonds, float cost)
	{
		if (!isUnlocked)
		{
			PlayerInfo.updateXPDelegate = (PlayerInfo.UpdateXPDelegate)Delegate.Combine(PlayerInfo.updateXPDelegate, new PlayerInfo.UpdateXPDelegate(UnlockByXP));
			unlockedGO.SetActive(value: false);
			lockedGO.SetActive(value: true);
			lockedCost.Text = cost + string.Empty;
			lockedLevel.Text = info.levelToUnlock + string.Empty;
			if (isCostDiamonds)
			{
				GHTool.ChangeSprite(lockedCostIcon, DIAMOND_ICON);
			}
			else
			{
				GHTool.ChangeSprite(lockedCostIcon, COIN_ICON);
			}
			return;
		}
		unlockedGO.SetActive(value: true);
		lockedGO.SetActive(value: false);
		HideBuyIcon();
		if (!isBought)
		{
			if (isCostDiamonds)
			{
				GHTool.ChangeSprite(unlockedCostIcon, DIAMOND_ICON);
			}
			else
			{
				GHTool.ChangeSprite(unlockedCostIcon, COIN_ICON);
			}
			unlockedCost.Text = cost + string.Empty;
		}
		else
		{
			HideTag();
		}
	}

	public void HideBuyIcon()
	{
		buyButtonGO.SetActive(value: false);
	}

	public void ShowBuyIcon()
	{
		buyButtonGO.SetActive(value: true);
	}

	public void HideTag()
	{
		unlockedTagGO.SetActive(value: false);
	}

	public void HideLockedIcon()
	{
		lockedGO.SetActive(value: false);
	}

	private void UnlockByXP(float iXP, string iOldRank, bool iHasLeveledUp, bool iHasNewRank)
	{
		if (iHasLeveledUp && GameModel.instance.playerModel.playerInfo.GetLevel() >= info.levelToUnlock)
		{
			info.UnlockCustomization();
			info.IsNew(iIsNew: true);
			ShowNewIcon();
			if (info.IsCostDiamonds())
			{
				SetUpTag(info.isUnlocked, info.isBought, isCostDiamonds: true, info.costDiamond);
			}
			else
			{
				SetUpTag(info.isUnlocked, info.isBought, isCostDiamonds: false, info.costCoin);
			}
			PlayerInfo.updateXPDelegate = (PlayerInfo.UpdateXPDelegate)Delegate.Remove(PlayerInfo.updateXPDelegate, new PlayerInfo.UpdateXPDelegate(UnlockByXP));
		}
	}

	public void ShowNewIcon()
	{
		if (newIconGO == null && newIconPrefab != null)
		{
			newIconGO = UnityEngine.Object.Instantiate(newIconPrefab, base.transform.position, Quaternion.identity);
			if (newIconGO != null)
			{
				newIconGO.transform.parent = base.transform;
				newIconGO.transform.localPosition = NEW_ICON_POS;
				HUD.instance.mainMenu.ShowNewIconCustomizationCategory(info.bossCustomizationCategory);
			}
		}
	}

	public void HideNewIcon()
	{
		if (newIconGO != null)
		{
			UnityEngine.Object.Destroy(newIconGO);
		}
		HUD.instance.mainMenu.CheckNewIconCustomizationCategory(info.bossCustomizationCategory);
	}

	private void LoadCustomizationIcon(BossCustomizationCategory iBossCustomizationCategory, string iCustomizationIDAsString)
	{
		if (iCustomizationIDAsString == "None")
		{
			customizationIcon1.SetSprite(NONE_BASE);
			return;
		}
		customizationIcon1.SetSprite(iBossCustomizationCategory.ToString() + "_" + iCustomizationIDAsString);
		Vector3 localPosition = new Vector3(0f, 0f, -0.005f);
		float num = 1f;
		if (iBossCustomizationCategory == BossCustomizationCategory.Beard)
		{
			localPosition = new Vector3(0f, 0.0914f, -0.005f);
		}
		else
		{
			switch (iBossCustomizationCategory)
			{
			case BossCustomizationCategory.Beard:
				localPosition = new Vector3(0f, 0.024f, -0.005f);
				break;
			case BossCustomizationCategory.Mouth:
				localPosition = new Vector3(0f, -0.02f, -0.005f);
				num = 0.7f;
				break;
			case BossCustomizationCategory.Hat:
				num = 0.7f;
				localPosition = new Vector3(-0.021f, 0.0283f, -0.005f);
				break;
			case BossCustomizationCategory.Clothing:
				localPosition = new Vector3(0.028f, -0.028f, -0.005f);
				break;
			}
		}
		customizationIcon1.transform.localPosition = localPosition;
		customizationIcon1.transform.localScale = new Vector3(num, num, 1f);
	}

	private void OnDestroy()
	{
		GameModel.changedLanguageDelegate = (GameModel.ChangedLanguageDelegate)Delegate.Remove(GameModel.changedLanguageDelegate, new GameModel.ChangedLanguageDelegate(UpdateLanguage));
	}

	private void UpdateLanguage(Language iLanguage)
	{
		buyLabel.Text = string.Empty;
		lockedLabel.Text = string.Empty;
		FontModel fontModel = GameModel.instance.fontModel;
		fontModel.SetBossCustomizationBuyFont(buyLabel);
		fontModel.SetBossCustomizationLockedFont(lockedLabel);
		buyLabel.Text = Localization.GetLocalizedString(192);
		lockedLabel.Text = Localization.GetLocalizedString(94);
	}
}
