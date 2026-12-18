using System;
using System.Collections;
using UnityEngine;

public class FundingPanelScript : MonoBehaviour
{
	public delegate void CloseButtonDelegate(FundingPanelScript iPanelScript);

	public delegate void BackgroundCloseButtonDelegate(FundingPanelScript iPanelScript);

	public delegate void CheapestButtonDelegate(FundingPanelScript iPanelScript);

	public delegate void ValueButtonDelegate(FundingPanelScript iPanelScript);

	private Vector3 REGULAR_REWARD_POS = new Vector3(-0.383f, -0.0403f, -0.01f);

	private float REGULAR_REWARD_CHAR_SIZE = 0.1f;

	public UIButton closeButton;

	public UIButton cheapestButton;

	public UIButton valueButton;

	public UIButton backgroundCloseButton;

	public UIButton freeButton;

	public BuyButtonScript buyButton;

	public GameObject cheapestCoinIcon;

	public GameObject cheapestDiamondIcon;

	public SpriteText cheapestPrice;

	public SpriteText cheapestReward;

	public SpriteText cheapestBuyString;

	public SpriteText cheapestDescription;

	public GameObject valueCoinIcon;

	public GameObject valueDiamondIcon;

	public SpriteText valuePrice;

	public SpriteText valueReward;

	public SpriteText valueBuyString;

	public SpriteText valueDescription;

	public SpriteText title;

	public SpriteText description;

	public SpriteText freeDescription;

	public tk2dSprite freeCoinSprite;

	public tk2dSprite freeDiamondSprite;

	public IAPItem cheapPackage;

	public IAPItem valuePackage;

	public IAPConvertType iAPConvertType;

	public string iAPConvertNote = string.Empty;

	private bool isShowingFreePackage;

	private bool isDiamond;

	private bool canCloseYet;

	private Vector3 BONUS_REWARD_POS = new Vector3(0.431f, -0.059f, -0.1f);

	private Vector3 IAP_PROMO_IN_POS = new Vector3(1.2f, -0.156f, 0f);

	private Vector3 IAP_PROMO_OUT_POS = new Vector3(1.2f, 1.91f, 0f);

	private const float PROMO_MOVE_DUR = 0.2f;

	public UIButton iapPromoButton;

	public SpriteText iapPromoTitle;

	public SpriteText iapPromoDescription;

	public SpriteText iapPromoTimer;

	public GameObject iAPPromoPanel;

	private Vector3 BONUS_SALE_IN_POS = new Vector3(-0.326f, -0.9f, 0.119f);

	private Vector3 BONUS_SALE_OUT_POS = new Vector3(-0.326f, -0.501f, 0.119f);

	public GameObject bonusSalePanelGO;

	public SpriteText bonusSaleTitleText;

	public SpriteText bonusSaleTimerText;

	public tk2dButton bonusSaleButton;

	public SpriteText cheapestRewardBonusText;

	public SpriteText valueRewardBonusText;

	public tk2dSprite cheapestRewardBonusLineSprite;

	public tk2dSprite valueRewardBonusLineSprite;

	public CloseButtonDelegate closeButtonDelegate;

	public BackgroundCloseButtonDelegate backgroundCloseButtonDelegate;

	public CheapestButtonDelegate cheapestButtonDelegate;

	public ValueButtonDelegate valueButtonDelegate;

	private void Awake()
	{
		if (GameModel.IsIPad())
		{
			IAP_PROMO_OUT_POS = new Vector3(1.2f, 2.1f, 0f);
		}
	}

	private void Start()
	{
		iAPPromoPanel.transform.localPosition = IAP_PROMO_OUT_POS;
		GameModel.changedLanguageDelegate = (GameModel.ChangedLanguageDelegate)Delegate.Combine(GameModel.changedLanguageDelegate, new GameModel.ChangedLanguageDelegate(UpdateLanguage));
		StartCoroutine(LoadPanel());
	}

	private void OnDestroy()
	{
		GameModel.changedLanguageDelegate = (GameModel.ChangedLanguageDelegate)Delegate.Remove(GameModel.changedLanguageDelegate, new GameModel.ChangedLanguageDelegate(UpdateLanguage));
	}

	protected IEnumerator LoadPanel()
	{
		base.transform.position += new Vector3(0f, 2f, 0f);
		GHTool.MoveBy(base.gameObject, new Vector3(0f, -2f, 0f), 0.5f, 0f, EZAnimation.EASING_TYPE.Spring, null, null);
		yield return new WaitForSeconds(0.5f);
		if (buyButton != null)
		{
			buyButton.startAnimation();
		}
		if (backgroundCloseButton != null)
		{
			backgroundCloseButton.AddInputDelegate(BackgroundCloseButtonHandler);
		}
		if (closeButton != null)
		{
			closeButton.AddInputDelegate(CloseButtonHandler);
		}
		if (cheapestButton != null)
		{
			cheapestButton.AddInputDelegate(CheapestButtonHandler);
		}
		if (valueButton != null)
		{
			valueButton.AddInputDelegate(ValueButtonHandler);
		}
		if (iapPromoButton != null)
		{
			iapPromoButton.AddInputDelegate(IapPromoButtonHandler);
		}
		if (freeButton != null)
		{
			freeButton.AddInputDelegate(FreeButtonHandler);
		}
		StartCoroutine(CanCloseSoon());
	}

	private IEnumerator CanCloseSoon()
	{
		yield return new WaitForSeconds(1.5f);
		canCloseYet = true;
	}

	public void InitPanel(bool iIsDiamond, float iAmountNeeded, IAPConvertType iIAPConvertType, string iIAPConversionNote)
	{
		SoundManager.instance.PlaySound(SoundEnum.soundFail);
		cheapPackage = IAPItem.coins1;
		IAPItem iAPItem = IAPItem.coins1;
		IAPItem iAPItem2 = IAPItem.coins6;
		isDiamond = iIsDiamond;
		if (iIsDiamond)
		{
			iAPItem = IAPItem.diamonds1;
			iAPItem2 = IAPItem.diamonds6;
		}
		for (int i = (int)iAPItem; i <= (int)iAPItem2; i++)
		{
			if (iAmountNeeded < (float)IAPController.GetIAPAmount((IAPItem)i))
			{
				cheapPackage = (IAPItem)i;
				break;
			}
		}
		float value = UnityEngine.Random.value;
		if (iIsDiamond)
		{
			valuePackage = IAPItem.diamonds4;
		}
		else
		{
			valuePackage = IAPItem.coins4;
		}
		if (value < 0.35f)
		{
			if (iIsDiamond)
			{
				valuePackage = IAPItem.diamonds5;
			}
			else
			{
				valuePackage = IAPItem.coins5;
			}
		}
		else if (value < 0.65f)
		{
			if (iIsDiamond)
			{
				valuePackage = IAPItem.diamonds6;
			}
			else
			{
				valuePackage = IAPItem.coins6;
			}
		}
		if (iIsDiamond)
		{
			SetTitle(Localization.GetLocalizedString("No Enough Diamonds"), iUpdatePosition: true);
		}
		else
		{
			SetTitle(Localization.GetLocalizedString("No Enough Coins"), iUpdatePosition: true);
		}
		SetDescription(Localization.GetLocalizedString("Need " + Mathf.CeilToInt(iAmountNeeded) + " More!"), iUpdatePosition: true);
		iAPConvertNote = iIAPConversionNote;
		iAPConvertType = iIAPConvertType;
		SetCheapestDescription(Localization.GetLocalizedString("Just Enough"));
		SetCheapestPrice(IAPController.instance.GetIAPFormattedPrice(cheapPackage));
		SetCheapestReward(IAPController.GetIAPAmount(cheapPackage) + string.Empty);
		SetValueDescription(Localization.GetLocalizedString("Best Value"));
		SetValuePrice(IAPController.instance.GetIAPFormattedPrice(valuePackage));
		SetValueReward(IAPController.GetIAPAmount(valuePackage) + string.Empty);
		SetBuy(Localization.GetLocalizedString("BUY"));
		SetIcon(iIsDiamond);
		if (GameModel.instance.playerModel.playerInfo.IsACheapPlayer())
		{
			if (iIsDiamond)
			{
				freeCoinSprite.gameObject.SetActive(value: false);
				freeDiamondSprite.gameObject.SetActive(value: true);
			}
			else
			{
				freeCoinSprite.gameObject.SetActive(value: true);
				freeDiamondSprite.gameObject.SetActive(value: false);
			}
		}
		else
		{
			freeButton.transform.parent.gameObject.SetActive(value: false);
		}
		bonusSaleButton.viewCamera = HUD.instance.hudCamera;
		bonusSaleButton.ButtonPressedEvent += BonusSalePanelButtonHandler;
		RemoveBonusSale();
		UpdateLanguage(GameModel.language);
	}

	private void CloseButtonHandler(ref POINTER_INFO ptr)
	{
		if (ptr.evt == POINTER_INFO.INPUT_EVENT.TAP)
		{
			if (closeButtonDelegate != null)
			{
				closeButtonDelegate(this);
			}
			SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
			if (base.gameObject != null && canCloseYet)
			{
				UnityEngine.Object.Destroy(base.gameObject);
			}
		}
	}

	private void BackgroundCloseButtonHandler(ref POINTER_INFO ptr)
	{
		if (ptr.evt == POINTER_INFO.INPUT_EVENT.TAP)
		{
			if (backgroundCloseButtonDelegate != null)
			{
				backgroundCloseButtonDelegate(this);
			}
			UnityEngine.Object.Destroy(base.gameObject);
		}
	}

	private void CheapestButtonHandler(ref POINTER_INFO ptr)
	{
		if (ptr.evt == POINTER_INFO.INPUT_EVENT.TAP)
		{
			SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
			IAPController.instance.PurchaseIAP(cheapPackage);
		}
	}

	private void ValueButtonHandler(ref POINTER_INFO ptr)
	{
		if (ptr.evt == POINTER_INFO.INPUT_EVENT.TAP)
		{
			SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
			IAPController.instance.PurchaseIAP(valuePackage);
		}
	}

	private void FreeButtonHandler(ref POINTER_INFO ptr)
	{
		if (ptr.evt == POINTER_INFO.INPUT_EVENT.TAP)
		{
			SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
			if (isDiamond)
			{
				HUD.instance.mainMenu.FreeDiamondsButtonPressed();
			}
			else
			{
				AdsModel.instance.DoNextFreeCoinAds();
			}
		}
	}

	public void SetTitle(string iString, bool iUpdatePosition)
	{
		title.Text = iString;
	}

	public void SetDescription(string iDescription, bool iUpdatePosition)
	{
		description.Text = iDescription;
	}

	public void SetBuy(string iText)
	{
		cheapestBuyString.Text = iText;
		valueBuyString.Text = iText;
	}

	public void SetIcon(bool iIsDiamond)
	{
		FontModel fontModel = GameModel.instance.fontModel;
		if (iIsDiamond)
		{
			if (cheapestDiamondIcon != null)
			{
				cheapestDiamondIcon.transform.localPosition += new Vector3(0f, 0f, -0.02f);
			}
			if (valueDiamondIcon != null)
			{
				valueDiamondIcon.transform.localPosition += new Vector3(0f, 0f, -0.02f);
			}
			if (cheapestReward != null)
			{
				cheapestReward.SetFont(fontModel.diamondFont, fontModel.diamondMaterial);
			}
			if (valueReward != null)
			{
				valueReward.SetFont(fontModel.diamondFont, fontModel.diamondMaterial);
			}
		}
		else
		{
			if (cheapestCoinIcon != null)
			{
				cheapestCoinIcon.transform.localPosition += new Vector3(0f, 0f, -0.02f);
			}
			if (valueCoinIcon != null)
			{
				valueCoinIcon.transform.localPosition += new Vector3(0f, 0f, -0.02f);
			}
			if (cheapestReward != null)
			{
				cheapestReward.SetFont(fontModel.coinFont, fontModel.coinMaterial);
			}
			if (valueReward != null)
			{
				valueReward.SetFont(fontModel.coinFont, fontModel.coinMaterial);
			}
		}
	}

	private void SetCheapestDescription(string iText)
	{
		cheapestDescription.Text = iText;
	}

	private void SetCheapestPrice(string iText)
	{
		cheapestPrice.Text = iText;
	}

	private void SetCheapestReward(string iText)
	{
		cheapestReward.Text = iText;
	}

	private void SetValueDescription(string iText)
	{
		valueDescription.Text = iText;
	}

	private void SetValuePrice(string iText)
	{
		valuePrice.Text = iText;
	}

	private void SetValueReward(string iText)
	{
		valueReward.Text = iText;
	}

	private IEnumerator StartTimer()
	{
		yield return null;
	}

	private void IapPromoButtonHandler(ref POINTER_INFO ptr)
	{
	}

	private void IAPSalesStateChangedHandler(bool iIsIAPSalesOn, bool iIsFirstTimeBonus)
	{
		if (!iIsIAPSalesOn)
		{
			GHTool.MoveTo(bonusSalePanelGO, BONUS_SALE_OUT_POS, 0.3f);
			RemoveBonusSale();
		}
	}

	private void IAPSalesTickHandler(TimeSpan iTimeLeft)
	{
		string text = GHTool.ShowTimeSpanHoursMinutesSeconds(iTimeLeft);
		bonusSaleTimerText.Text = text;
	}

	private void BonusSalePanelButtonHandler(tk2dButton iButton)
	{
		if (base.gameObject != null)
		{
			UnityEngine.Object.Destroy(base.gameObject);
			if (closeButtonDelegate != null)
			{
				closeButtonDelegate(this);
			}
		}
		HUD.instance.OpenMainMenuToTab(HUDTab.Store);
	}

	private void RemoveBonusSale()
	{
		GHTool.MoveTo(bonusSalePanelGO, BONUS_SALE_OUT_POS, 0.3f);
		cheapestRewardBonusLineSprite.transform.localPosition = GHConst.POS_OFF_SCREEN;
		valueRewardBonusLineSprite.transform.localPosition = GHConst.POS_OFF_SCREEN;
		cheapestRewardBonusText.transform.localPosition = GHConst.POS_OFF_SCREEN;
		valueRewardBonusText.transform.localPosition = GHConst.POS_OFF_SCREEN;
		cheapestReward.SetCharacterSize(REGULAR_REWARD_CHAR_SIZE);
		cheapestReward.transform.localPosition = REGULAR_REWARD_POS;
		valueReward.SetCharacterSize(REGULAR_REWARD_CHAR_SIZE);
		valueReward.transform.localPosition = REGULAR_REWARD_POS;
	}

	private void UpdateLanguage(Language iLanguage)
	{
		title.Text = string.Empty;
		description.Text = string.Empty;
		cheapestBuyString.Text = string.Empty;
		cheapestDescription.Text = string.Empty;
		valueBuyString.Text = string.Empty;
		valueDescription.Text = string.Empty;
		freeDescription.Text = string.Empty;
		bonusSaleTitleText.Text = string.Empty;
		FontModel fontModel = GameModel.instance.fontModel;
		fontModel.SetAlertPanelTitleFont(title);
		fontModel.SetAlertPanelDescriptionFont(description);
		fontModel.SetFundingPanelBuyButtonFont(cheapestBuyString);
		fontModel.SetFundingPanelCheapestBuyDescriptionFont(cheapestDescription);
		fontModel.SetFundingPanelBuyButtonFont(valueBuyString);
		fontModel.SetFundingPanelValueBuyDescriptionFont(valueDescription);
		fontModel.SetFundingPanelFreeFont(freeDescription);
		fontModel.SetDefaultMyraidFont(bonusSaleTitleText);
		if (isDiamond)
		{
			title.Text = Localization.GetLocalizedString(62);
		}
		else
		{
			title.Text = Localization.GetLocalizedString(58);
		}
		cheapestBuyString.Text = Localization.GetLocalizedString(192);
		cheapestDescription.Text = Localization.GetLocalizedString(60);
		valueBuyString.Text = Localization.GetLocalizedString(192);
		valueDescription.Text = Localization.GetLocalizedString(61);
		freeDescription.Text = Localization.GetLocalizedString(126);
		bonusSaleTitleText.Text = Localization.GetLocalizedString(224);
	}
}
