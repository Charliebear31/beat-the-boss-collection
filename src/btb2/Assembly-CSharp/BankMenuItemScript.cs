using System;
using System.Collections;
using UnityEngine;

public class BankMenuItemScript : MonoBehaviour
{
	public delegate void BankMenuItemClickedDelegate(BankItemID iBankItemID);

	private const float REGULAR_REWARD_CHAR_SIZE = 0.11f;

	private const float CROSSOUT_REWARD_CHAR_SIZE = 0.076f;

	public BankItemID bankItemID = BankItemID.None;

	public SpriteText itemPrice;

	public SpriteText itemReward;

	public UIButton clickArea;

	private SpriteText bonusItemReward;

	private tk2dSprite crossoutLine;

	private GameObject hotIcon;

	private Vector3 BONUS_REWARD_POS = new Vector3(0.0628f, 0.086f, -0.05f);

	private Vector3 REGULAR_REWARD_POS = new Vector3(0.0628f, 0.031f, -0.05f);

	private Vector3 HOT_ICON_POS = new Vector3(-0.19f, -0.08f, -0.05f);

	private Color COLOR_RED = new Color(1f, 0f, 0f, 1f);

	public BankMenuItemClickedDelegate bankMenuItemClickedDelegate;

	public void InitScript(BankItemID iBankItemID, BankMenuItemClickedDelegate iBankMenuItemClickedDelegate)
	{
		GameModel instance = GameModel.instance;
		bankItemID = iBankItemID;
		itemPrice.Text = " " + iBankItemID;
		UpdatePrice();
		if (iBankItemID != BankItemID.FreeCoin && iBankItemID != 0)
		{
			itemReward.SetCharacterSize(0.1f);
			itemReward.transform.localPosition = REGULAR_REWARD_POS;
		}
		clickArea.AddInputDelegate(BankMenuItemHandler);
		bankMenuItemClickedDelegate = (BankMenuItemClickedDelegate)Delegate.Combine(bankMenuItemClickedDelegate, iBankMenuItemClickedDelegate);
	}

	public void UpdatePrice()
	{
		if (bankItemID == BankItemID.Coins1 || bankItemID == BankItemID.Coins2 || bankItemID == BankItemID.Coins3 || bankItemID == BankItemID.Coins4 || bankItemID == BankItemID.Coins5 || bankItemID == BankItemID.Coins6 || bankItemID == BankItemID.Diamonds1 || bankItemID == BankItemID.Diamonds2 || bankItemID == BankItemID.Diamonds3 || bankItemID == BankItemID.Diamonds4 || bankItemID == BankItemID.Diamonds5 || bankItemID == BankItemID.Diamonds6)
		{
			IAPItem iIAPItem = GameModel.instance.iAPHandler.ConvertBankMenuItemToIAPItem(bankItemID);
			itemPrice.Text = GameModel.instance.iAPHandler.GetIAPFormattedPrice(iIAPItem);
			itemReward.Text = GameModel.instance.iAPHandler.GetIAPRewardAmount(iIAPItem).ToString();
		}
		else if (bankItemID == BankItemID.FreeCoin)
		{
			GameModel.instance.fontModel.SetHUDStoreIconFont(itemPrice);
			itemPrice.Text = Localization.GetLocalizedString(12);
		}
		else if (bankItemID == BankItemID.FreeDiamond)
		{
			GameModel.instance.fontModel.SetHUDStoreIconFont(itemPrice);
			itemPrice.Text = Localization.GetLocalizedString(13);
		}
	}

	public void RemoveBonusAmount()
	{
		if (bankItemID == BankItemID.Coins1 || bankItemID == BankItemID.Coins2 || bankItemID == BankItemID.Coins3 || bankItemID == BankItemID.Coins4 || bankItemID == BankItemID.Coins5 || bankItemID == BankItemID.Coins6 || bankItemID == BankItemID.Diamonds1 || bankItemID == BankItemID.Diamonds2 || bankItemID == BankItemID.Diamonds3 || bankItemID == BankItemID.Diamonds4 || bankItemID == BankItemID.Diamonds5 || bankItemID == BankItemID.Diamonds6)
		{
			if (bonusItemReward != null)
			{
				UnityEngine.Object.Destroy(bonusItemReward.gameObject);
				UnityEngine.Object.Destroy(crossoutLine.gameObject);
			}
			itemReward.transform.localPosition = REGULAR_REWARD_POS;
			itemReward.SetCharacterSize(0.11f);
		}
	}

	public void AddBonusAmount()
	{
		if (bankItemID != BankItemID.Coins1 && bankItemID != BankItemID.Coins2 && bankItemID != BankItemID.Coins3 && bankItemID != BankItemID.Coins4 && bankItemID != BankItemID.Coins5 && bankItemID != BankItemID.Coins6 && bankItemID != BankItemID.Diamonds1 && bankItemID != BankItemID.Diamonds2 && bankItemID != BankItemID.Diamonds3 && bankItemID != BankItemID.Diamonds4 && bankItemID != BankItemID.Diamonds5 && bankItemID != BankItemID.Diamonds6)
		{
			return;
		}
		GameObject gameObject = Resources.Load("HUD/CrossoutLinePrefab") as GameObject;
		GameObject gameObject2 = null;
		gameObject2 = ((bankItemID != BankItemID.Diamonds1 && bankItemID != BankItemID.Diamonds2 && bankItemID != BankItemID.Diamonds3 && bankItemID != BankItemID.Diamonds4 && bankItemID != BankItemID.Diamonds5 && bankItemID != BankItemID.Diamonds6) ? (Resources.Load("HUD/IapBonusRewardCoinTextPrefab") as GameObject) : (Resources.Load("HUD/IapBonusRewardDiamondTextPrefab") as GameObject));
		if (gameObject2 != null && gameObject != null)
		{
			bonusItemReward = (UnityEngine.Object.Instantiate(gameObject2) as GameObject).GetComponent<SpriteText>();
			if (bonusItemReward != null)
			{
				IAPItem iIAPItem = GameModel.instance.iAPHandler.ConvertBankMenuItemToIAPItem(bankItemID);
				float num = GameModel.instance.iAPHandler.GetIAPRewardAmount(iIAPItem);
				float iAPPromotionMultiplier = GameModel.instance.iAPHandler.GetIAPPromotionMultiplier();
				bonusItemReward.Text = ((int)(num * iAPPromotionMultiplier)).ToString();
				bonusItemReward.SetCharacterSize(0.11f);
				bonusItemReward.transform.parent = base.transform;
				bonusItemReward.transform.localPosition = BONUS_REWARD_POS;
				itemReward.transform.localPosition = new Vector3(REGULAR_REWARD_POS.x, REGULAR_REWARD_POS.y - 0.04f, REGULAR_REWARD_POS.z);
				itemReward.SetCharacterSize(0.076f);
				crossoutLine = (UnityEngine.Object.Instantiate(gameObject) as GameObject).GetComponent<tk2dSprite>();
				crossoutLine.transform.parent = base.transform;
				crossoutLine.transform.localPosition = new Vector3(REGULAR_REWARD_POS.x, REGULAR_REWARD_POS.y - 0.04f, -0.0577f);
				crossoutLine.transform.localScale = new Vector3(itemReward.TotalWidth * 150f, 1f, 1f);
			}
		}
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
		while (HUD.IsMenuOpen())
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
			bankMenuItemClickedDelegate(bankItemID);
		}
	}
}
