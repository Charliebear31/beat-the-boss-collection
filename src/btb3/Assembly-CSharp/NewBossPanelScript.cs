using System;
using UnityEngine;

public class NewBossPanelScript : MonoBehaviour
{
	public tk2dButton closeBuyBossButton;

	public tk2dButton blackBuyBossButton;

	public tk2dButton coinBuyButton;

	public tk2dButton diamondBuyButton;

	public SpriteText coinPrice;

	public SpriteText diamondPrice;

	public SpriteText title;

	public SpriteText description;

	public SpriteText orText;

	private int nextBossIndex;

	private float coinCost;

	private float diamondCost;

	private void Start()
	{
		Camera hudCamera = HUD.instance.hudCamera;
		tk2dButton[] componentsInChildren = base.gameObject.GetComponentsInChildren<tk2dButton>();
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			componentsInChildren[i].viewCamera = hudCamera;
		}
		closeBuyBossButton.ButtonPressedEvent += CloseBuyBossHandler;
		blackBuyBossButton.ButtonPressedEvent += CloseBuyBossHandler;
		coinBuyButton.ButtonPressedEvent += CoinBuyBossHandler;
		diamondBuyButton.ButtonPressedEvent += DiamondBuyBossHandler;
		FigureOutPrices();
		DisplayPrices();
		GameModel.changedLanguageDelegate = (GameModel.ChangedLanguageDelegate)Delegate.Combine(GameModel.changedLanguageDelegate, new GameModel.ChangedLanguageDelegate(UpdateLanguage));
		UpdateLanguage(GameModel.language);
	}

	private void OnDestroy()
	{
		GameModel.changedLanguageDelegate = (GameModel.ChangedLanguageDelegate)Delegate.Remove(GameModel.changedLanguageDelegate, new GameModel.ChangedLanguageDelegate(UpdateLanguage));
	}

	private void FigureOutPrices()
	{
		nextBossIndex = GameModel.instance.bossModel.allUserBossCustomizations.Count;
		if (nextBossIndex == 2)
		{
			coinCost = 300f;
			diamondCost = 25f;
		}
		else
		{
			coinCost = (float)(nextBossIndex - 2) * 1000f;
			diamondCost = (float)(nextBossIndex - 2) * 25f;
		}
	}

	private void DisplayPrices()
	{
		coinPrice.Text = coinCost.ToString();
		diamondPrice.Text = diamondCost.ToString();
	}

	private void CloseBuyBossHandler(tk2dButton iButton)
	{
		SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
		UnityEngine.Object.Destroy(base.gameObject);
	}

	private void CoinBuyBossHandler(tk2dButton iButton)
	{
		bool flag = IAPController.instance.CheckIfHaveEnoughToSpend(iIsDiamond: false, coinCost, IAPConvertType.BossSlot, (GameModel.instance.bossModel.GetBossCustomizationCount() + 1).ToString());
		if (flag)
		{
			if (flag)
			{
				GameModel.instance.SpendCoins(coinCost);
			}
			SoundManager.instance.PlaySound(SoundEnum.soundPurchase);
			BossCustomizationProfile iBCP = GameModel.instance.bossModel.AddNewCustomizationProfile(selectNewProfile: false);
			HUD.instance.mainMenu.AddNewBossToMenu(iBCP);
		}
		CloseBuyBossHandler(null);
	}

	private void DiamondBuyBossHandler(tk2dButton iButton)
	{
		bool flag = IAPController.instance.CheckIfHaveEnoughToSpend(iIsDiamond: true, diamondCost, IAPConvertType.BossSlot, (GameModel.instance.bossModel.GetBossCustomizationCount() + 1).ToString());
		if (flag)
		{
			if (flag)
			{
				GameModel.instance.SpendDiamonds(diamondCost);
			}
			SoundManager.instance.PlaySound(SoundEnum.soundPurchase);
			BossCustomizationProfile iBCP = GameModel.instance.bossModel.AddNewCustomizationProfile(selectNewProfile: false);
			HUD.instance.mainMenu.AddNewBossToMenu(iBCP);
		}
		CloseBuyBossHandler(null);
	}

	private void UpdateLanguage(Language iLanguage)
	{
		title.Text = string.Empty;
		description.Text = string.Empty;
		orText.Text = string.Empty;
		FontModel fontModel = GameModel.instance.fontModel;
		fontModel.SetNewBossFont(title);
		fontModel.SetNewBossFont(description);
		fontModel.SetNewBossFont(orText);
		title.Text = Localization.GetLocalizedString(163);
		description.Text = Localization.GetLocalizedString(164);
		orText.Text = Localization.GetLocalizedString(165);
	}
}
