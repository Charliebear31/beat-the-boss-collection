using System;
using System.Collections;
using UnityEngine;

public class FundingPanelScript : MonoBehaviour
{
	public delegate void CloseButtonDelegate(FundingPanelScript iPanelScript);

	public delegate void BackgroundCloseButtonDelegate(FundingPanelScript iPanelScript);

	public delegate void CheapestButtonDelegate(FundingPanelScript iPanelScript);

	public delegate void ValueButtonDelegate(FundingPanelScript iPanelScript);

	public delegate void FreeCoinButtonDelegate(FundingPanelScript iPanelScript);

	public delegate void FreeDiamondButtonDelegate(FundingPanelScript iPanelScript);

	private const float PROMO_MOVE_DUR = 0.2f;

	public UIButton closeButton;

	public UIButton cheapestButton;

	public UIButton valueButton;

	public UIButton backgroundCloseButton;

	public UIButton freeCoinButton;

	public UIButton freeDiamondButton;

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

	public SpriteText freeCoinButtonDescription;

	public SpriteText freeDiamondButtonDescription;

	public IAPItem cheapPackage;

	public IAPItem valuePackage;

	public IAPConvertType iAPConvertType;

	public string iAPConvertNote = string.Empty;

	private FontModel fontModel;

	private Vector3 BONUS_REWARD_POS = new Vector3(0.431f, -0.059f, -0.1f);

	private Vector3 IAP_PROMO_IN_POS = new Vector3(1.2f, -0.156f, 0f);

	private Vector3 IAP_PROMO_OUT_POS = new Vector3(1.2f, 1.91f, 0f);

	public UIButton iapPromoButton;

	public SpriteText iapPromoTitle;

	public SpriteText iapPromoDescription;

	public SpriteText iapPromoTimer;

	public GameObject iAPPromoPanel;

	public CloseButtonDelegate closeButtonDelegate;

	public BackgroundCloseButtonDelegate backgroundCloseButtonDelegate;

	public CheapestButtonDelegate cheapestButtonDelegate;

	public ValueButtonDelegate valueButtonDelegate;

	public FreeCoinButtonDelegate freeCoinButtonDelegate;

	public FreeDiamondButtonDelegate freeDiamondButtonDelegate;

	private void Awake()
	{
		if (GameModel.IsHudIPad())
		{
			IAP_PROMO_OUT_POS = new Vector3(1.2f, 2.1f, 0f);
		}
	}

	private void Start()
	{
		iAPPromoPanel.transform.localPosition = IAP_PROMO_OUT_POS;
		SetFont();
		StartCoroutine(initPanel());
	}

	protected IEnumerator initPanel()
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
		if (freeCoinButton != null)
		{
			freeCoinButton.AddInputDelegate(FreeCoinButtonHandler);
		}
		if (freeDiamondButton != null)
		{
			freeDiamondButton.AddInputDelegate(FreeDiamondButtonHandler);
		}
		GameModel.instance.iAPHandler.StartFirstTimeIAPPromotion();
		if (GameModel.instance.iAPHandler.NeedToRewardBonusIAP())
		{
			GHTool.PlaySound(Sound.soundImpact16);
			AddIAPPromoPanel();
		}
		yield return null;
	}

	private void SetFont()
	{
		FontModel fontModel = GameModel.instance.fontModel;
		fontModel.SetAlertPanelTitleFont(title);
		fontModel.SetAlertPanelDescriptionFont(description);
		fontModel.SetFundingPanelBuyButtonFont(cheapestBuyString);
		fontModel.SetFundingPanelCheapestBuyDescriptionFont(cheapestDescription);
		fontModel.SetFundingPanelBuyButtonFont(valueBuyString);
		fontModel.SetFundingPanelValueBuyDescriptionFont(valueDescription);
		fontModel.SetAlertPanelTitleFont(iapPromoTitle);
		fontModel.SetAlertPanelDescriptionFont(iapPromoDescription);
	}

	private void CloseButtonHandler(ref POINTER_INFO ptr)
	{
		if (ptr.evt == POINTER_INFO.INPUT_EVENT.TAP)
		{
			if (closeButtonDelegate != null)
			{
				closeButtonDelegate(this);
			}
			GHTool.PlaySound(Sound.soundButtonClick);
			UnityEngine.Object.Destroy(base.gameObject);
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
			GHTool.PlaySound(Sound.soundButtonClick);
			if (cheapestButtonDelegate != null)
			{
				cheapestButtonDelegate(this);
			}
			UnityEngine.Object.Destroy(base.gameObject);
		}
	}

	private void ValueButtonHandler(ref POINTER_INFO ptr)
	{
		if (ptr.evt == POINTER_INFO.INPUT_EVENT.TAP)
		{
			GHTool.PlaySound(Sound.soundButtonClick);
			if (valueButtonDelegate != null)
			{
				valueButtonDelegate(this);
			}
			UnityEngine.Object.Destroy(base.gameObject);
		}
	}

	private void FreeCoinButtonHandler(ref POINTER_INFO ptr)
	{
		if (ptr.evt == POINTER_INFO.INPUT_EVENT.TAP)
		{
			GHTool.PlaySound(Sound.soundButtonClick);
			if (freeCoinButtonDelegate != null)
			{
				freeCoinButtonDelegate(this);
			}
			GameModel.instance.adsHandler.FreeCoinButtonAction();
			UnityEngine.Object.Destroy(base.gameObject);
		}
	}

	private void FreeDiamondButtonHandler(ref POINTER_INFO ptr)
	{
		if (ptr.evt == POINTER_INFO.INPUT_EVENT.TAP)
		{
			GHTool.PlaySound(Sound.soundButtonClick);
			if (freeDiamondButtonDelegate != null)
			{
				freeDiamondButtonDelegate(this);
			}
			GameModel.instance.adsHandler.FreeDiamondButtonAction();
			UnityEngine.Object.Destroy(base.gameObject);
		}
	}

	public void SetTitle(string iString, bool iUpdatePosition)
	{
		title.text = iString;
	}

	public void SetDescription(string iDescription, bool iUpdatePosition)
	{
		description.text = iDescription;
	}

	public void SetBuy(string iText)
	{
		cheapestBuyString.text = iText;
		valueBuyString.text = iText;
	}

	public void ShowAds(string iconType)
	{
		base.transform.Find("CheapDeal").localPosition += new Vector3(0f, 0f, 2f);
		if (iconType == "coin" && freeCoinButton != null)
		{
			freeCoinButton.gameObject.transform.parent.localPosition += new Vector3(0f, 0f, -2f);
			GameModel.instance.fontModel.SetHUDStoreIconFont(freeCoinButtonDescription);
			freeCoinButtonDescription.Text = Localization.GetLocalizedString(12);
		}
		else if (iconType == "diamond" && freeDiamondButton != null)
		{
			freeDiamondButton.gameObject.transform.parent.localPosition += new Vector3(0f, 0f, -2f);
			GameModel.instance.fontModel.SetHUDStoreIconFont(freeDiamondButtonDescription);
			freeDiamondButtonDescription.Text = Localization.GetLocalizedString(13);
		}
	}

	public void SetIcon(string iconType)
	{
		fontModel = GameModel.instance.fontModel;
		if (iconType == "coin")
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
				cheapestReward.SetFont(fontModel.coinFatFont, fontModel.coinFatMaterial);
			}
			if (valueReward != null)
			{
				valueReward.SetFont(fontModel.coinFatFont, fontModel.coinFatMaterial);
			}
		}
		else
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
				cheapestReward.SetFont(fontModel.diamondFatFont, fontModel.diamondFatMaterial);
			}
			if (valueReward != null)
			{
				valueReward.SetFont(fontModel.diamondFatFont, fontModel.diamondFatMaterial);
			}
		}
	}

	public void SetCheapestDescription(string iText)
	{
		cheapestDescription.text = iText;
	}

	public void SetCheapestPrice(string iText)
	{
		cheapestPrice.text = iText;
	}

	public void SetCheapestReward(string iText)
	{
		cheapestReward.text = iText;
	}

	public void SetValueDescription(string iText)
	{
		valueDescription.text = iText;
	}

	public void SetValuePrice(string iText)
	{
		valuePrice.text = iText;
	}

	public void SetValueReward(string iText)
	{
		valueReward.text = iText;
	}

	public void AddIAPPromoPanel()
	{
		GHTool.MoveTo(iAPPromoPanel, IAP_PROMO_IN_POS, 0.2f);
		iapPromoTitle.Text = GameModel.instance.serverVars.iapPromotionPercentage * 100f + "% " + Localization.GetLocalizedString(112);
		iapPromoDescription.Text = Localization.GetLocalizedString(122) + "!\n" + Localization.GetLocalizedString(116);
		StartCoroutine(StartTimer());
		for (int i = 0; i < 2; i++)
		{
			GameObject gameObject = null;
			IAPItem iIAPItem = IAPItem.Coins6;
			switch (i)
			{
			case 0:
				gameObject = valueReward.gameObject;
				iIAPItem = valuePackage;
				break;
			case 1:
				gameObject = cheapestReward.gameObject;
				iIAPItem = cheapPackage;
				break;
			}
			GameObject gameObject2 = Resources.Load("MISC/IapBonusRewardTextPrefab") as GameObject;
			if (gameObject2 != null)
			{
				SpriteText component = (UnityEngine.Object.Instantiate(gameObject2) as GameObject).GetComponent<SpriteText>();
				if (component != null)
				{
					component.Text = "+" + (float)GameModel.instance.iAPHandler.GetIAPRewardAmount(iIAPItem) * (GameModel.instance.iAPHandler.GetIAPPromotionMultiplier() - 1f);
					component.transform.parent = gameObject.transform;
					component.transform.localPosition = BONUS_REWARD_POS;
				}
			}
		}
	}

	private IEnumerator StartTimer()
	{
		while (true)
		{
			TimeSpan timeLeft = GameModel.instance.iAPHandler.iapPromotionTimeLeft;
			iapPromoTimer.Text = GHTool.GetTimeSpanInString(timeLeft);
			yield return new WaitForSeconds(1f);
		}
	}

	private void IapPromoButtonHandler(ref POINTER_INFO ptr)
	{
		if (ptr.evt == POINTER_INFO.INPUT_EVENT.TAP)
		{
			GHTool.PlaySound(Sound.soundButtonClick);
			HUD component = GameObject.Find("HUD").GetComponent<HUD>();
			if (component != null)
			{
				component.OpenMenuToTab(HUDTab.Store);
			}
			UnityEngine.Object.Destroy(base.gameObject);
		}
	}
}
