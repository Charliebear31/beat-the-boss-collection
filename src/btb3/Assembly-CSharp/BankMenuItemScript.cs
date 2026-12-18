using System;
using System.Collections;
using UnityEngine;

public class BankMenuItemScript : MonoBehaviour
{
	public delegate void BankMenuItemClickedDelegate(BankItemID iBankItemID);

	public BankItemID bankItemID = BankItemID.None;

	public SpriteText itemPrice;

	public SpriteText itemReward;

	public UIButton clickArea;

	private GameObject hotIcon;

	private Vector3 HOT_ICON_POS = new Vector3(-0.19f, -0.08f, -0.05f);

	private SpriteText bonusItemRewardText;

	private tk2dSprite crossoutLineSprite;

	private Vector3 BONUS_REWARD_POS = new Vector3(-0.181f, -0.009f, -0.06f);

	private Vector3 REGULAR_REWARD_POS = new Vector3(-0.181f, -0.028f, -0.063f);

	private float REGULAR_REWARD_CHAR_SIZE = 0.085f;

	public BankMenuItemClickedDelegate bankMenuItemClickedDelegate;

	protected void Awake()
	{
		REGULAR_REWARD_POS = itemReward.transform.localPosition;
		REGULAR_REWARD_CHAR_SIZE = itemReward.characterSize;
	}

	protected void OnDestroy()
	{
	}

	public void InitScript(BankItemID iBankItemID, BankMenuItemClickedDelegate iBankMenuItemClickedDelegate)
	{
		bankItemID = iBankItemID;
		bool iUseServerPrice = false;
		UpdatePrice(iUseServerPrice);
		if (iBankItemID != BankItemID.FreeCoin && iBankItemID != 0)
		{
			itemReward.SetCharacterSize(REGULAR_REWARD_CHAR_SIZE);
			itemReward.transform.localPosition = REGULAR_REWARD_POS;
		}
		clickArea.AddInputDelegate(BankMenuItemHandler);
		bankMenuItemClickedDelegate = (BankMenuItemClickedDelegate)Delegate.Combine(bankMenuItemClickedDelegate, iBankMenuItemClickedDelegate);
		IAPController instance = IAPController.instance;
		instance.IAPInitializedDelegate = (Action)Delegate.Combine(instance.IAPInitializedDelegate, new Action(IAPLoadedHandler));
	}

	public void UpdatePrice(bool iUseServerPrice)
	{
		IAPItem iAPItem = ConvertToIAPItem(bankItemID);
		itemReward.Text = "x" + IAPController.GetIAPAmount(iAPItem);
		if (iUseServerPrice)
		{
			itemPrice.Text = IAPController.instance.GetIAPFormattedPrice(iAPItem);
		}
		else
		{
			itemPrice.Text = IAPController.GetDefaultFormattedPrice(iAPItem);
		}
		if (bankItemID == BankItemID.FreeCoin)
		{
			GameModel.instance.fontModel.SetHUDStoreIconFont(itemPrice);
			itemReward.Text = string.Empty;
			itemPrice.Text = Localization.GetLocalizedString("FREE");
			itemPrice.SetCharacterSize(0.12f);
		}
		else if (bankItemID == BankItemID.FreeDiamond)
		{
			GameModel.instance.fontModel.SetHUDStoreIconFont(itemPrice);
			itemReward.Text = string.Empty;
			itemPrice.Text = Localization.GetLocalizedString("FREE");
			itemPrice.SetCharacterSize(0.12f);
		}
	}

	public static IAPItem ConvertToIAPItem(BankItemID iBankItemID)
	{
		IAPItem result = IAPItem.coins1;
		switch (iBankItemID)
		{
		case BankItemID.Coins1:
			result = IAPItem.coins1;
			break;
		case BankItemID.Coins2:
			result = IAPItem.coins2;
			break;
		case BankItemID.Coins3:
			result = IAPItem.coins3;
			break;
		case BankItemID.Coins4:
			result = IAPItem.coins4;
			break;
		case BankItemID.Coins5:
			result = IAPItem.coins5;
			break;
		case BankItemID.Coins6:
			result = IAPItem.coins6;
			break;
		case BankItemID.Diamonds1:
			result = IAPItem.diamonds1;
			break;
		case BankItemID.Diamonds2:
			result = IAPItem.diamonds2;
			break;
		case BankItemID.Diamonds3:
			result = IAPItem.diamonds3;
			break;
		case BankItemID.Diamonds4:
			result = IAPItem.diamonds4;
			break;
		case BankItemID.Diamonds5:
			result = IAPItem.diamonds5;
			break;
		case BankItemID.Diamonds6:
			result = IAPItem.diamonds6;
			break;
		}
		return result;
	}

	private void CreateStoreBonusSale()
	{
		RemoveStoreBonusSale();
		bonusItemRewardText = UnityEngine.Object.Instantiate(HUD.instance.mainMenu.prefabStoreRewardBonusText);
		crossoutLineSprite = UnityEngine.Object.Instantiate(HUD.instance.mainMenu.prefabStoreRewardBonusLine);
		bonusItemRewardText.transform.parent = base.transform;
		crossoutLineSprite.transform.parent = base.transform;
		IAPItem iIAPItem = ConvertToIAPItem(bankItemID);
		bonusItemRewardText.Text = "x" + IAPController.GetIAPAmount(iIAPItem);
		bonusItemRewardText.transform.localPosition = BONUS_REWARD_POS;
		if (bankItemID == BankItemID.Diamonds1 || bankItemID == BankItemID.Diamonds2 || bankItemID == BankItemID.Diamonds3 || bankItemID == BankItemID.Diamonds4 || bankItemID == BankItemID.Diamonds5 || bankItemID == BankItemID.Diamonds6)
		{
			FontModel fontModel = GameModel.instance.fontModel;
			bonusItemRewardText.SetFont(fontModel.GetDiamondStoreFont(), fontModel.GetDiamondStoreMaterial());
		}
		itemReward.SetCharacterSize(0.06f);
		itemReward.transform.localPosition = new Vector3(REGULAR_REWARD_POS.x, REGULAR_REWARD_POS.y - 0.05f, REGULAR_REWARD_POS.z);
		Vector3 scale = crossoutLineSprite.scale;
		scale.x = 160f * itemReward.TotalWidth;
		crossoutLineSprite.scale = scale;
		crossoutLineSprite.transform.localPosition = new Vector3(-0.1815f, -0.089f, -0.1f);
	}

	private void RemoveStoreBonusSale()
	{
		if (bankItemID == BankItemID.Coins1 || bankItemID == BankItemID.Coins2 || bankItemID == BankItemID.Coins3 || bankItemID == BankItemID.Coins4 || bankItemID == BankItemID.Coins5 || bankItemID == BankItemID.Coins6 || bankItemID == BankItemID.Diamonds1 || bankItemID == BankItemID.Diamonds2 || bankItemID == BankItemID.Diamonds3 || bankItemID == BankItemID.Diamonds4 || bankItemID == BankItemID.Diamonds5 || bankItemID == BankItemID.Diamonds6)
		{
			if (bonusItemRewardText != null)
			{
				UnityEngine.Object.Destroy(bonusItemRewardText.gameObject);
			}
			if (crossoutLineSprite != null)
			{
				UnityEngine.Object.Destroy(crossoutLineSprite.gameObject);
			}
			itemReward.transform.localPosition = REGULAR_REWARD_POS;
			itemReward.SetCharacterSize(REGULAR_REWARD_CHAR_SIZE);
		}
	}

	public void AddBonusAmount()
	{
	}

	public void AddHotIcon(GameObject iHotIcon)
	{
		if (iHotIcon != null)
		{
			hotIcon = iHotIcon;
			hotIcon.transform.parent = base.transform;
			hotIcon.transform.localPosition = HOT_ICON_POS;
		}
	}

	public void StartPulsateHotIcon()
	{
		StopCoroutine("PulsateHotIconHelper");
		StartCoroutine("PulsateHotIconHelper");
	}

	public void StopPulsateHotIcon()
	{
		StopCoroutine("PulsateHotIconHelper");
	}

	private IEnumerator PulsateHotIconHelper()
	{
		Vector3 SCALE_UP = new Vector3(1.1f, 1.1f, 1.1f);
		Vector3 SCALE_DOWN = new Vector3(0.93f, 0.93f, 0.93f);
		Vector3 SCALE_ORIGINAL = new Vector3(1f, 1f, 1f);
		float DUR_UP = 0.25f;
		float DUR_DOWN = 0.06f;
		float DUR_ORIGINAL = 0.01f;
		float WAIT_NEXT_OSCIL = 0.4f;
		int OSCIL = 3;
		while (HUD.isMainMenuOpen)
		{
			if (hotIcon != null)
			{
				for (int i = 0; i < OSCIL; i++)
				{
					GHTool.ScaleTo(hotIcon, SCALE_UP, DUR_UP);
					yield return new WaitForSeconds(DUR_UP);
					GHTool.ScaleTo(hotIcon, SCALE_DOWN, DUR_DOWN);
					yield return new WaitForSeconds(DUR_DOWN);
					GHTool.ScaleTo(hotIcon, SCALE_ORIGINAL, DUR_ORIGINAL);
					yield return new WaitForSeconds(DUR_ORIGINAL);
				}
				yield return new WaitForSeconds(WAIT_NEXT_OSCIL);
			}
		}
	}

	private void BankMenuItemHandler(ref POINTER_INFO ptr)
	{
		GameObject gameObject = ptr.targetObj.gameObject;
		if (ptr.evt == POINTER_INFO.INPUT_EVENT.TAP && bankMenuItemClickedDelegate != null)
		{
			SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
			if (GameModel.instance.HasInternet())
			{
				bankMenuItemClickedDelegate(bankItemID);
			}
			else if (GameModel.language == Language.English)
			{
				HUD.instance.panelModel.CreateAlertPanel(Localization.GetLocalizedString(46), "Internet is requred for this action.");
			}
			else
			{
				HUD.instance.panelModel.CreateAlertPanel(Localization.GetLocalizedString(46), string.Empty);
			}
		}
	}

	private void IAPLoadedHandler()
	{
		UpdatePrice(iUseServerPrice: true);
	}

	private void IAPSalesStateChangedHandler(bool iIsIAPSalesOn, bool iIsFirstTimeBonus)
	{
		if (bankItemID != BankItemID.None && bankItemID != BankItemID.FreeCoin && bankItemID != 0 && !iIsIAPSalesOn && !iIsFirstTimeBonus)
		{
			RemoveStoreBonusSale();
		}
	}
}
