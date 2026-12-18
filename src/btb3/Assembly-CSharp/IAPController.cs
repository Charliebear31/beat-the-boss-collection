using System;
using System.Collections.Generic;
using GameAnalyticsSDK;
using MiniJSON;
using UnityEngine;
using UnityEngine.Purchasing;

public class IAPController : MonoBehaviour, IStoreListener
{
	private static IAPController sharedInstance;

	public Action IAPInitializedDelegate;

	public Action<IAPProduct, Dictionary<string, object>> IAPPurchasedDelegate;

	public Action<IAPProduct> IAPPurchaseFailedDelegate;

	private static IStoreController m_StoreController;

	private static IExtensionProvider m_StoreExtensionProvider;

	private Dictionary<string, IAPProduct> allIAPProducts = new Dictionary<string, IAPProduct>();

	public GameObject fundingPanelPrefab;

	private FundingPanelScript fundingPanelScript;

	public static IAPController instance => sharedInstance;

	public static bool IsInitialized => m_StoreController != null && m_StoreExtensionProvider != null;

	public decimal IAPSpendingInUSD { get; set; }

	private void Awake()
	{
		sharedInstance = this;
		Debug.LogError("GH: 2017: iap awake");
		InitIAP();
	}

	public void OnInitialized(IStoreController controller, IExtensionProvider extensions)
	{
		Debug.LogError("GH: IAP OnInitialized");
		m_StoreController = controller;
		m_StoreExtensionProvider = extensions;
		allIAPProducts = new Dictionary<string, IAPProduct>();
		Product[] all = controller.products.all;
		foreach (Product product in all)
		{
			allIAPProducts.Add(product.definition.id, new IAPProduct(product));
			Debug.LogError("GH: GH: 2017 GOT PRODUCT:" + product.definition.id);
		}
		if (IAPInitializedDelegate != null)
		{
			IAPInitializedDelegate();
		}
	}

	public void OnInitializeFailed(InitializationFailureReason error)
	{
		Debug.LogError("GH: IAP OnInitializeFailed InitializationFailureReason: " + error);
	}

	public PurchaseProcessingResult ProcessPurchase(PurchaseEventArgs e)
	{
		if (GameModel.isTestMode)
		{
			HUD.instance.panelModel.CreateAlertPanel("IAP ProcessPurchase", e.purchasedProduct.definition.id);
		}
		Debug.Log("GH: IAP purchased successfully, validating receipt...");
		VerifyIAPReceipt(e);
		return PurchaseProcessingResult.Pending;
	}

	public void OnPurchaseFailed(Product i, PurchaseFailureReason p)
	{
		if (GameModel.isTestMode)
		{
			HUD.instance.panelModel.CreateAlertPanel("IAP OnPurchaseFailed", i.definition.id + ". reason:" + p);
		}
		Debug.LogError($"Failed to purchase product <{i.definition.id}>: {p.ToString()}");
		if (IAPPurchaseFailedDelegate != null)
		{
			IAPPurchaseFailedDelegate(GetIAPProduct(i.definition.id));
		}
	}

	public void InitIAP()
	{
		if (IsInitialized)
		{
			return;
		}
		ConfigurationBuilder configurationBuilder = ConfigurationBuilder.Instance(StandardPurchasingModule.Instance());
		foreach (IAPItem value in Enum.GetValues(typeof(IAPItem)))
		{
			configurationBuilder.AddProduct(GetIAPIdentifier(value), ProductType.Consumable);
		}
		UnityPurchasing.Initialize(this, configurationBuilder);
	}

	public static string GetIAPIdentifier(IAPItem item)
	{
		string empty = string.Empty;
		if (GameModel.IsRatedR())
		{
			return "com.gamehivecorp.beattheboss3r." + item.ToString().ToLower();
		}
		return "com.gamehivecorp.beattheboss3." + item.ToString().ToLower();
	}

	public static string GetPackageName()
	{
		string empty = string.Empty;
		if (GameModel.isRatedR)
		{
			return "com.gamehivecorp.beattheboss3r";
		}
		return "com.gamehivecorp.beattheboss3";
	}

	public static IAPItem GetIAPItem(string identifier)
	{
		IAPItem result = IAPItem.coins1;
		for (int i = 0; i < GHConst.IAP_ITEM_COUNT; i++)
		{
			if (identifier == GetIAPIdentifier((IAPItem)i))
			{
				result = (IAPItem)i;
				break;
			}
		}
		return result;
	}

	public IAPProduct GetIAPProduct(IAPItem item)
	{
		return GetIAPProduct(GetIAPIdentifier(item));
	}

	public IAPProduct GetIAPProduct(string productID)
	{
		if (allIAPProducts.ContainsKey(productID))
		{
			return allIAPProducts[productID];
		}
		Debug.LogError("IAP not found: " + productID);
		return null;
	}

	public decimal GetIAPPrice(IAPItem item)
	{
		string iAPIdentifier = GetIAPIdentifier(item);
		if (allIAPProducts.ContainsKey(iAPIdentifier))
		{
			return allIAPProducts[iAPIdentifier].price;
		}
		Debug.LogError("IAP not found: " + item);
		return 0m;
	}

	public string GetFormattedPrice(IAPItem item)
	{
		string iAPIdentifier = GetIAPIdentifier(item);
		if (allIAPProducts.ContainsKey(iAPIdentifier))
		{
			return allIAPProducts[iAPIdentifier].formattedPrice;
		}
		Debug.LogError("IAP not found: " + item);
		return "0";
	}

	public void PurchaseIAP(IAPItem item)
	{
		if (!IsInitialized)
		{
			Debug.LogError("Shop not initialized yet");
			return;
		}
		string iAPIdentifier = GetIAPIdentifier(item);
		if (allIAPProducts.ContainsKey(iAPIdentifier))
		{
			Product unityIAPProduct = allIAPProducts[iAPIdentifier].unityIAPProduct;
			if (unityIAPProduct != null && unityIAPProduct.availableToPurchase)
			{
				m_StoreController.InitiatePurchase(unityIAPProduct);
			}
		}
		else
		{
			Debug.LogError("IAP item does not exist: " + item);
		}
	}

	public void SetIAPSpending(decimal amount)
	{
		IAPSpendingInUSD = amount;
	}

	private void VerifyIAPReceipt(PurchaseEventArgs args)
	{
		if (!(Json.Deserialize(args.purchasedProduct.receipt) is Dictionary<string, object> dictionary))
		{
			return;
		}
		string store = string.Empty;
		string transactionID = string.Empty;
		string receipt = string.Empty;
		string signature = string.Empty;
		if (dictionary.ContainsKey("Store"))
		{
			store = dictionary["Store"].ToString();
		}
		if (dictionary.ContainsKey("TransactionID"))
		{
			transactionID = dictionary["TransactionID"].ToString();
		}
		if (dictionary.ContainsKey("Payload"))
		{
			Dictionary<string, object> dictionary2 = Json.Deserialize(dictionary["Payload"].ToString()) as Dictionary<string, object>;
			if (dictionary2.ContainsKey("json"))
			{
				receipt = dictionary2["json"].ToString();
			}
			if (dictionary2.ContainsKey("signature"))
			{
				signature = dictionary2["signature"].ToString();
			}
		}
		Debug.LogError("args.purchasedProduct:" + args.purchasedProduct);
		ServerAPI.IAP.VerifyPurchase(store, receipt, transactionID, signature, args.purchasedProduct, OnReceiptValidation);
	}

	public void CallTestIAP()
	{
		Product unityIAPProduct = GetIAPProduct(IAPItem.coins1).unityIAPProduct;
		ServerAPI.IAP.VerifyPurchase("GooglePlay", "{\"orderId\":\"GPA.3318-8725-2221-76458\",\"packageName\":\"com.gamehivecorp.beattheboss3\",\"productId\":\"com.gamehivecorp.beattheboss3.diamonds1\",\"purchaseTime\":1527611263276,\"purchaseState\":0,\"developerPayload\":\"{\\\"developerPayload\\\":\\\"\\\",\\\"is_free_trial\\\":false,\\\"has_introductory_price_trial\\\":false}\",\"purchaseToken\":\"lclmcpacaofogaeolgcfdali.AO-J1Oyyuy0QOpgenrX5p3IvTXxL0G403QUYPKRL1maQQhL33ngjGeIb7X2LatbAEsVcBzol8NNB2RCAw_RuQjB26xMXtq_9FAbptT1TDNO_waPjtnIE-kXSZ0d97jMexf4VUZU6Eg9CRgH7HhryrnQTFi054tVqfsJsvdQgXdpWbBM7FrotdT8\"}", "GPA.3318-8725-2221-76458", "RRdc+nBfeoeINVAULVMotDEGB+rhaG9TNVc2SvIO9XhpXgs752+amtyLHvPKftvbxR7kmgYPZeBYqB95oCBcAi9kfAGwHdSwCXf2hhTHVS+tlTNLbiJnGh8jxo18tjW8ni4i/NeQFCgM7iUKc3n/EzruBVKeaEFVvMtu5Iwrd46srkpcrO/GnMd+EDGDg74wvwTmg/TedBb9VW7oVOPvuKDOvId96yoyjAt4c3MSSGJDLnMGv7T9bmlzpO24/tgW+8yr/w/VUV6JtqJ29nros4Dv8qqRWcpbIQekjzCaRL9FJGdnwsv4BQwV/vy77jpIqrS9O/f1rJDx/fHagjze0Q==", unityIAPProduct, OnReceiptValidation);
	}

	private void OnReceiptValidation(ServerResponse response)
	{
		Product product = response.Parcel as Product;
		IAPProduct iAPProduct = GetIAPProduct(product.definition.id);
		Debug.LogError("response:" + response.ToString());
		bool flag = false;
		if (response.IsProcessed)
		{
			m_StoreController.ConfirmPendingPurchase(product);
			if (!response.HasError)
			{
				flag = true;
			}
		}
		if (flag)
		{
			RewardIAP(iAPProduct.iapItem);
			if (IAPPurchasedDelegate != null)
			{
				IAPPurchasedDelegate(iAPProduct, response.Data);
			}
			if (Json.Deserialize(product.receipt) is Dictionary<string, object> dictionary && dictionary.ContainsKey("Payload"))
			{
				string json = dictionary["Payload"].ToString();
				string empty = string.Empty;
				if (!GameModel.isAmazonAppStore && Json.Deserialize(json) is Dictionary<string, object> dictionary2 && dictionary2.ContainsKey("json"))
				{
					json = dictionary2["json"].ToString();
					empty = dictionary2["signature"].ToString();
					GameAnalytics.NewBusinessEventGooglePlay(product.metadata.isoCurrencyCode, (int)(product.metadata.localizedPrice * 100m), "Diamonds", "Diamonds", "Bank", json, empty);
				}
			}
		}
		else
		{
			HUD.instance.panelModel.CreateAlertPanel(string.Empty, Localization.GetLocalizedString(144));
		}
	}

	private void RewardIAP(IAPItem iIAPItem)
	{
		bool flag = false;
		double totalSeconds = (GameModel.instance.playerModel.playerInfo.iapSalesEndTime - GameModel.instance.GetCurrentUTCDateTime()).TotalSeconds;
		SoundManager.instance.PlaySound(SoundEnum.soundPurchase);
		string localizedString = Localization.GetLocalizedString(53);
		string text = Localization.GetLocalizedString(54);
		if (flag)
		{
			text = text + " " + Localization.GetLocalizedString(110);
		}
		PanelScript panelScript = HUD.instance.panelModel.CreateAlertPanel(localizedString, text);
		if (GameModel.isTestMode)
		{
			Debug.Log("GH:IAP purcahsed completed:" + iIAPItem);
		}
		panelScript.SetTitle(string.Empty);
		panelScript.SetDescription(string.Empty);
		panelScript.SetYesButtonText(string.Empty);
		FontModel fontModel = GameModel.instance.fontModel;
		fontModel.SetAlertPanelTitleFont(panelScript.title);
		fontModel.SetAlertPanelDescriptionFont(panelScript.description);
		fontModel.SetAlertPanelOkayFont(panelScript.yesButtonText);
		panelScript.SetTitle(localizedString);
		panelScript.SetDescription(text);
		panelScript.SetYesButtonText(Localization.GetLocalizedString(55));
		float num = GetIAPAmount(iIAPItem);
		if (flag)
		{
			num *= 1.5f;
		}
		if (IsIAPDiamond(iIAPItem))
		{
			GameModel.instance.playerModel.AddDiamonds(num, IncomeType.IAP);
			PlayScene.instance.DropDiamondsOnGround(5f);
			PlayScene.instance.DropCoinsOnGround(5f);
		}
		else
		{
			GameModel.instance.playerModel.AddCoins(num, IncomeType.IAP);
			PlayScene.instance.DropCoinsOnGround(10f);
		}
		if (fundingPanelScript != null)
		{
			UnityEngine.Object.Destroy(fundingPanelScript.gameObject);
		}
		GameModel.instance.SaveGame();
	}

	public static bool IsIAPDiamond(IAPItem iIAPItem)
	{
		bool result = false;
		if (iIAPItem == IAPItem.diamonds1 || iIAPItem == IAPItem.diamonds2 || iIAPItem == IAPItem.diamonds3 || iIAPItem == IAPItem.diamonds4 || iIAPItem == IAPItem.diamonds5 || iIAPItem == IAPItem.diamonds6)
		{
			result = true;
		}
		return result;
	}

	public string GetIAPFormattedPrice(IAPItem iAPItem)
	{
		return GetIAPProduct(iAPItem).formattedPrice;
	}

	public static int GetIAPAmount(IAPItem iIAPItem)
	{
		return GameModel.instance.serverVars.IAPAmount[(int)iIAPItem];
	}

	public IAPItem GetValueItem(bool isCoins, int needAmount)
	{
		float value = UnityEngine.Random.value;
		if (isCoins)
		{
			if (value < 0.25f && needAmount < GetIAPAmount(IAPItem.coins4))
			{
				return IAPItem.coins4;
			}
			if (value < 0.55f && needAmount < GetIAPAmount(IAPItem.coins5))
			{
				return IAPItem.coins5;
			}
			return IAPItem.coins6;
		}
		if (value < 0.25f && needAmount < GetIAPAmount(IAPItem.diamonds4))
		{
			return IAPItem.diamonds4;
		}
		if (value < 0.55f && needAmount < GetIAPAmount(IAPItem.diamonds5))
		{
			return IAPItem.diamonds5;
		}
		return IAPItem.diamonds6;
	}

	public IAPItem GetCheapItem(bool isCoins, int needAmount)
	{
		if (isCoins)
		{
			if (needAmount < GetIAPAmount(IAPItem.coins1))
			{
				return IAPItem.coins1;
			}
			if (needAmount < GetIAPAmount(IAPItem.coins2))
			{
				return IAPItem.coins2;
			}
			if (needAmount < GetIAPAmount(IAPItem.coins3))
			{
				return IAPItem.coins3;
			}
			if (needAmount < GetIAPAmount(IAPItem.coins4))
			{
				return IAPItem.coins4;
			}
			if (needAmount < GetIAPAmount(IAPItem.coins5))
			{
				return IAPItem.coins5;
			}
			return IAPItem.coins6;
		}
		if (needAmount < GetIAPAmount(IAPItem.diamonds1))
		{
			return IAPItem.diamonds1;
		}
		if (needAmount < GetIAPAmount(IAPItem.diamonds2))
		{
			return IAPItem.diamonds2;
		}
		if (needAmount < GetIAPAmount(IAPItem.diamonds3))
		{
			return IAPItem.diamonds3;
		}
		if (needAmount < GetIAPAmount(IAPItem.diamonds4))
		{
			return IAPItem.diamonds4;
		}
		if (needAmount < GetIAPAmount(IAPItem.diamonds5))
		{
			return IAPItem.diamonds5;
		}
		return IAPItem.diamonds6;
	}

	public static string GetDefaultIAPTitle(IAPItem iIAPItem)
	{
		string result = string.Empty;
		switch (iIAPItem)
		{
		case IAPItem.coins1:
		case IAPItem.coins2:
		case IAPItem.coins3:
		case IAPItem.coins4:
		case IAPItem.coins5:
		case IAPItem.coins6:
			result = GetIAPAmount(iIAPItem) + " " + Localization.GetLocalizedString(7);
			break;
		case IAPItem.diamonds1:
		case IAPItem.diamonds2:
		case IAPItem.diamonds3:
		case IAPItem.diamonds4:
		case IAPItem.diamonds5:
		case IAPItem.diamonds6:
			result = GetIAPAmount(iIAPItem) + " " + Localization.GetLocalizedString(9);
			break;
		}
		return result;
	}

	public static string GetDefaultFormattedPrice(IAPItem iIAPItem)
	{
		return "$" + GetDefaultIAPPriceInUSD(iIAPItem);
	}

	public static float GetDefaultIAPPriceInUSD(IAPItem iIAPItem)
	{
		float result = 0f;
		switch (iIAPItem)
		{
		case IAPItem.coins1:
			result = 1.99f;
			break;
		case IAPItem.coins2:
			result = 4.99f;
			break;
		case IAPItem.coins3:
			result = 9.99f;
			break;
		case IAPItem.coins4:
			result = 24.99f;
			break;
		case IAPItem.coins5:
			result = 49.99f;
			break;
		case IAPItem.coins6:
			result = 99.99f;
			break;
		case IAPItem.diamonds1:
			result = 1.99f;
			break;
		case IAPItem.diamonds2:
			result = 4.99f;
			break;
		case IAPItem.diamonds3:
			result = 9.99f;
			break;
		case IAPItem.diamonds4:
			result = 24.99f;
			break;
		case IAPItem.diamonds5:
			result = 49.99f;
			break;
		case IAPItem.diamonds6:
			result = 99.99f;
			break;
		}
		return result;
	}

	public bool CheckIfHaveEnoughToSpend(bool iIsDiamond, float iAmountNeeded, IAPConvertType iIAPConvertType, string iConverstionNote)
	{
		bool flag = false;
		float iAmountNeeded2 = 0f;
		if (iIsDiamond)
		{
			if (GameModel.instance.playerModel.playerInfo.GetDiamonds() >= iAmountNeeded)
			{
				flag = true;
			}
			else
			{
				iAmountNeeded2 = iAmountNeeded - GameModel.instance.playerModel.playerInfo.GetDiamonds();
			}
		}
		else if (GameModel.instance.playerModel.playerInfo.GetCoins() >= iAmountNeeded)
		{
			flag = true;
		}
		else
		{
			iAmountNeeded2 = iAmountNeeded - GameModel.instance.playerModel.playerInfo.GetCoins();
		}
		if (!flag)
		{
			if (fundingPanelScript != null)
			{
				UnityEngine.Object.Destroy(fundingPanelScript.gameObject);
			}
			GameObject iPanelPrefab = Resources.Load("HUD/FundingPanelPrefab") as GameObject;
			fundingPanelScript = HUD.instance.panelModel.CreatePanel(iPanelPrefab).GetComponent<FundingPanelScript>();
			fundingPanelScript.InitPanel(iIsDiamond, iAmountNeeded2, iIAPConvertType, iConverstionNote);
		}
		return flag;
	}

	public float GetSpeedUpDiamondCost(float iMinutesLeft)
	{
		int num = Mathf.CeilToInt(iMinutesLeft / 15f) * 15;
		int num2 = Mathf.CeilToInt((float)num * GameModel.instance.serverVars.speedUpCostDiamondRatio);
		return num2;
	}
}
