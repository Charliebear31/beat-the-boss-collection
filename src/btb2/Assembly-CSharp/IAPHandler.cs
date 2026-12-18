using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class IAPHandler : MonoBehaviour
{
	public delegate void IAPPromotionStateChangeDelegate(bool iIsOn);

	private const int AMZ_MAX_ATTEMPTS = 10;

	public float[] savedIAPPrice = new float[GHConst.IAP_ITEM_COUNT];

	public string[] savedIAPFormattedPrice = new string[GHConst.IAP_ITEM_COUNT];

	private bool connectedToStore;

	private IAPConvertType lastIAPConvertType;

	private string lastConvertNote = string.Empty;

	private bool isVerifyingReceipt;

	private bool forceRewarded;

	public bool canDoFirstTimeBonus;

	public bool isDoingFirstTimeBonus;

	public bool previousReceiptsStored;

	public static int MAX_IAP_COUNT = 50;

	private Dictionary<string, int> allStoredReceipts = new Dictionary<string, int>();

	private string[] allServerReceipts;

	private string[] allServerReceiptsIAPIdentifiers;

	private Dictionary<string, string> receiptToProductIdentifierTable = new Dictionary<string, string>();

	private string[] allIAPNames = new string[Enum.GetValues(typeof(IAPItem)).Length];

	private List<string> amazonIAPAvailable = new List<string>();

	private bool isProductListReceived;

	private string amzUserIdentity = string.Empty;

	private int amzVerifyUserAttempts;

	private bool amzSDKAvailable;

	private bool amzWaitingForUserIdResponse;

	private AmazonItem amzItemWaitingToPurchase;

	public static IAPPromotionStateChangeDelegate iAPPromotionStateChangeDelegate;

	public string savedIAPCurrencySymbol { get; set; }

	public string savedIAPCurrencyCode { get; set; }

	public int iapPromotionCountLeft { get; set; }

	public TimeSpan iapPromotionTimeLeft { get; private set; }

	private void Start()
	{
		for (int i = 0; i < allIAPNames.Length; i++)
		{
			allIAPNames[i] = GetIAPName((IAPItem)i);
		}
		if (!GameModel.isAmazonAppStore)
		{
			GoogleIAB.init(GameModel.instance.GetAndroidPubKey());
		}
		else
		{
			StartCoroutine(AmazonIAPInit());
		}
	}

	private void OnEnable()
	{
		if (!GameModel.isAmazonAppStore)
		{
			GoogleIABManager.billingSupportedEvent += billingSupportedEvent;
			GoogleIABManager.billingNotSupportedEvent += billingNotSupportedEvent;
			GoogleIABManager.queryInventorySucceededEvent += queryInventorySucceededEvent;
			GoogleIABManager.queryInventoryFailedEvent += queryInventoryFailedEvent;
			GoogleIABManager.purchaseCompleteAwaitingVerificationEvent += purchaseCompleteAwaitingVerificationEvent;
			GoogleIABManager.purchaseSucceededEvent += purchaseSucceededEvent;
			GoogleIABManager.purchaseFailedEvent += purchaseFailedEvent;
			GoogleIABManager.consumePurchaseSucceededEvent += consumePurchaseSucceededEvent;
			GoogleIABManager.consumePurchaseFailedEvent += consumePurchaseFailedEvent;
		}
		else
		{
			AmazonIAPManager.itemDataRequestFailedEvent += itemDataRequestFailedEventAmazon;
			AmazonIAPManager.itemDataRequestFinishedEvent += itemDataRequestFinishedEventAmazon;
			AmazonIAPManager.purchaseFailedEvent += purchaseFailedEventAmazon;
			AmazonIAPManager.purchaseSuccessfulEvent += purchaseSuccessfulEventAmazon;
			AmazonIAPManager.purchaseUpdatesRequestFailedEvent += purchaseUpdatesRequestFailedEventAmazon;
			AmazonIAPManager.purchaseUpdatesRequestSuccessfulEvent += purchaseUpdatesRequestSuccessfulEventAmazon;
			AmazonIAPManager.onSdkAvailableEvent += onSdkAvailableEventAmazon;
			AmazonIAPManager.onGetUserIdResponseEvent += onGetUserIdResponseEventAmazon;
		}
	}

	private void OnDisable()
	{
		if (!GameModel.isAmazonAppStore)
		{
			GoogleIABManager.billingSupportedEvent -= billingSupportedEvent;
			GoogleIABManager.billingNotSupportedEvent -= billingNotSupportedEvent;
			GoogleIABManager.queryInventorySucceededEvent -= queryInventorySucceededEvent;
			GoogleIABManager.queryInventoryFailedEvent -= queryInventoryFailedEvent;
			GoogleIABManager.purchaseCompleteAwaitingVerificationEvent += purchaseCompleteAwaitingVerificationEvent;
			GoogleIABManager.purchaseSucceededEvent -= purchaseSucceededEvent;
			GoogleIABManager.purchaseFailedEvent -= purchaseFailedEvent;
			GoogleIABManager.consumePurchaseSucceededEvent -= consumePurchaseSucceededEvent;
			GoogleIABManager.consumePurchaseFailedEvent -= consumePurchaseFailedEvent;
		}
		else
		{
			AmazonIAPManager.itemDataRequestFailedEvent -= itemDataRequestFailedEventAmazon;
			AmazonIAPManager.itemDataRequestFinishedEvent -= itemDataRequestFinishedEventAmazon;
			AmazonIAPManager.purchaseFailedEvent -= purchaseFailedEventAmazon;
			AmazonIAPManager.purchaseSuccessfulEvent -= purchaseSuccessfulEventAmazon;
			AmazonIAPManager.purchaseUpdatesRequestFailedEvent -= purchaseUpdatesRequestFailedEventAmazon;
			AmazonIAPManager.purchaseUpdatesRequestSuccessfulEvent -= purchaseUpdatesRequestSuccessfulEventAmazon;
			AmazonIAPManager.onSdkAvailableEvent -= onSdkAvailableEventAmazon;
			AmazonIAPManager.onGetUserIdResponseEvent -= onGetUserIdResponseEventAmazon;
		}
	}

	private void OnApplicationPause(bool pause)
	{
		if (!pause)
		{
		}
	}

	public void InitScript(SaveFile iSaveFile)
	{
		if (!connectedToStore)
		{
			for (int i = 0; i < iSaveFile.savedIAPPrice.Length; i++)
			{
				savedIAPPrice[i] = iSaveFile.savedIAPPrice[i];
				savedIAPFormattedPrice[i] = iSaveFile.savedIAPFormattedPrice[i];
			}
			savedIAPCurrencySymbol = iSaveFile.savedIAPCurrencySymbol;
			savedIAPCurrencyCode = iSaveFile.savedIAPCurrencyCode;
		}
		canDoFirstTimeBonus = iSaveFile.canDoFirstTimeBonus;
		isDoingFirstTimeBonus = iSaveFile.isDoingFirstTimeBonus;
		if (IsIAPPromotionOn())
		{
			iapPromotionCountLeft = iSaveFile.iapPromotionCountLeft;
		}
		else
		{
			iapPromotionCountLeft = GameModel.instance.serverVars.iapPromotionMaxCount;
		}
		if (iSaveFile.allStoredReceipts != null)
		{
			for (int j = 0; j < iSaveFile.allStoredReceipts.Length; j++)
			{
				allStoredReceipts[iSaveFile.allStoredReceipts[j]] = 1;
			}
		}
		previousReceiptsStored = iSaveFile.previousReceiptsStored;
	}

	public Dictionary<string, int> GetAllStoredReceipts()
	{
		return allStoredReceipts;
	}

	public string PurchaseIAP(IAPItem iIAPItem, IAPConvertType iIAPConvertType, string iConvertNote)
	{
		lastIAPConvertType = iIAPConvertType;
		lastConvertNote = iConvertNote;
		if (false)
		{
			GameModel.instance.statsHandler.LogIAPConvert(lastIAPConvertType, lastConvertNote);
			GameModel.instance.RewardIAP(iIAPItem);
			GameModel.instance.playerInfo.IncrementIAPBought(iIAPItem, GetIAPPrice(iIAPItem));
			return "BUYING IN TEST MODE: iIAPItem";
		}
		string empty = string.Empty;
		if (!GameModel.isAmazonAppStore)
		{
			GoogleIAB.purchaseProduct(GetIAPName(iIAPItem), GameModel.instance.playerInfo.GHID);
		}
		else
		{
			bool flag = false;
			string iAPName = GetIAPName(iIAPItem);
			foreach (string item in amazonIAPAvailable)
			{
				if (item.Equals(iAPName))
				{
					Debug.Log("GH: Amazon SKU available! Making purchase request for " + iAPName);
					flag = true;
					break;
				}
			}
			if (flag && amzUserIdentity != null && !amzUserIdentity.Equals(string.Empty))
			{
				AmazonIAP.initiatePurchaseRequest(GetIAPName(iIAPItem));
			}
			else
			{
				Debug.Log("GH: Amazon SKU not available or user ID missing - [SKU:" + iAPName + "] User: " + amzUserIdentity);
			}
		}
		Debug.Log("GH: purchasing:" + GetIAPName(iIAPItem));
		return empty;
	}

	private void RestoreReceipts(List<GooglePurchase> purchases)
	{
		Debug.Log("GH: restoring receipts");
		int num = 0;
		allServerReceipts = new string[purchases.Count];
		foreach (GooglePurchase purchase in purchases)
		{
			Debug.Log("GH: purchase (" + num + "):" + purchase.ToString());
			allServerReceipts[num] = purchase.orderId;
			num++;
		}
		if (allServerReceipts == null)
		{
			return;
		}
		for (int i = 0; i < allServerReceipts.Length; i++)
		{
			if (!allStoredReceipts.ContainsKey(allServerReceipts[i]))
			{
				lastIAPConvertType = IAPConvertType.Restore;
				Debug.Log("GH: restoring android iap:" + allServerReceipts[i]);
				Debug.Log("GH: restoring android id:" + purchases[i].productId);
				IAPPurchaseApproved(purchases[i].productId, allServerReceipts[i]);
			}
			else
			{
				Debug.Log("GH: don't restore iap:" + allServerReceipts[i] + ", already rewarded");
			}
		}
	}

	private void StorePreviousReceipts(List<GooglePurchase> purchases)
	{
		Debug.Log("GH: storing receipts");
		int num = 0;
		allServerReceipts = new string[purchases.Count];
		foreach (GooglePurchase purchase in purchases)
		{
			Debug.Log("GH: purchase (" + num + "):" + purchase.ToString());
			allServerReceipts[num] = purchase.orderId;
			num++;
		}
		if (allServerReceipts != null)
		{
			for (int i = 0; i < allServerReceipts.Length; i++)
			{
				allStoredReceipts[allServerReceipts[i]] = 1;
			}
		}
		previousReceiptsStored = true;
	}

	public void StartFirstTimeIAPPromotion()
	{
		if (canDoFirstTimeBonus && GameModel.instance.playerInfo.level >= GHConst.LEVEL_TO_SHOW_FIRST_TIME_PURCHASE)
		{
			isDoingFirstTimeBonus = true;
			canDoFirstTimeBonus = false;
			GameModel.instance.serverVars.iapPromotionStartTime = GameModel.instance.GetCurrentDateTime();
			GameModel.instance.serverVars.iapPromotionPercentage = GameModel.instance.serverVars.firstTimeBonusPercentage;
			CheckAndStartRunningIAPPromotionTimer();
		}
	}

	public void CheckAndStartRunningIAPPromotionTimer()
	{
		if (!(iapPromotionTimeLeft.TotalSeconds > 0.0))
		{
			if (GetIAPPromotionTimeLeft().TotalSeconds > 0.0 && iapPromotionCountLeft > 0)
			{
				StartCoroutine(IAPPromotionTimer());
			}
			else
			{
				isDoingFirstTimeBonus = false;
			}
		}
	}

	public bool IsIAPPromotionOn()
	{
		bool result = false;
		if (GetIAPPromotionTimeLeft().TotalSeconds > 0.0)
		{
			result = true;
		}
		return result;
	}

	public float GetIAPPromotionMultiplier()
	{
		float num = 1f;
		if (NeedToRewardBonusIAP())
		{
			num += GameModel.instance.serverVars.iapPromotionPercentage;
		}
		return num;
	}

	public void DecrementIapPromotionCountLeft()
	{
		iapPromotionCountLeft--;
		if (iapPromotionCountLeft < 0)
		{
			iapPromotionCountLeft = 0;
		}
		MonoBehaviour.print("iapPromotionCountLeft:" + iapPromotionCountLeft);
	}

	public bool NeedToRewardBonusIAP()
	{
		return iapPromotionCountLeft > 0 && IsIAPPromotionOn();
	}

	private TimeSpan GetIAPPromotionTimeLeft()
	{
		GameModel instance = GameModel.instance;
		TimeSpan result = TimeSpan.FromSeconds(0.0);
		if (instance.GetCurrentDateTime() > instance.serverVars.iapPromotionStartTime)
		{
			result = instance.serverVars.iapPromotionStartTime - instance.GetCurrentDateTime() + TimeSpan.FromHours(GameModel.instance.serverVars.iapPromotionDurationInHours);
		}
		return result;
	}

	private IEnumerator IAPPromotionTimer()
	{
		bool timerOn = true;
		if (iAPPromotionStateChangeDelegate != null)
		{
			iAPPromotionStateChangeDelegate(iIsOn: true);
		}
		while (timerOn)
		{
			iapPromotionTimeLeft = GetIAPPromotionTimeLeft();
			if (iapPromotionTimeLeft.TotalSeconds <= 0.0 || iapPromotionCountLeft <= 0)
			{
				timerOn = false;
				isDoingFirstTimeBonus = false;
				if (iAPPromotionStateChangeDelegate != null)
				{
					iAPPromotionStateChangeDelegate(iIsOn: false);
				}
			}
			yield return new WaitForSeconds(1f);
		}
	}

	public string GetIAPName(IAPItem iIAPItem)
	{
		if (GameModel.IsIPhone() || GameModel.IsIPad())
		{
			if (GameModel.IsRatedR())
			{
				return "com.gamehivecorp.kicktheboss2R." + iIAPItem;
			}
			return "com.gamehivecorp.kicktheboss2." + iIAPItem;
		}
		if (GameModel.IsAndroid())
		{
			if (GameModel.IsRatedR() && GameModel.isAmazonAppStore)
			{
				return "com.gamehivecorp.kicktheboss2Randroid." + iIAPItem.ToString().ToLower();
			}
			return "com.gamehivecorp.kicktheboss2android." + iIAPItem.ToString().ToLower();
		}
		Debug.LogError("Invalid device type at IAPHandler");
		return string.Empty;
	}

	public float GetIAPPrice(IAPItem iIAPItem)
	{
		return savedIAPPrice[(int)iIAPItem];
	}

	public string GetIAPFormattedPrice(IAPItem iIAPItem)
	{
		return savedIAPFormattedPrice[(int)iIAPItem];
	}

	public int GetIAPRewardAmount(IAPItem iIAPItem)
	{
		int result = 0;
		ServerVars serverVars = GameModel.instance.serverVars;
		switch (iIAPItem)
		{
		case IAPItem.Coins1:
			result = serverVars.coins1Amount;
			break;
		case IAPItem.Coins2:
			result = serverVars.coins2Amount;
			break;
		case IAPItem.Coins3:
			result = serverVars.coins3Amount;
			break;
		case IAPItem.Coins4:
			result = serverVars.coins4Amount;
			break;
		case IAPItem.Coins5:
			result = serverVars.coins5Amount;
			break;
		case IAPItem.Coins6:
			result = serverVars.coins6Amount;
			break;
		case IAPItem.Diamonds1:
			result = serverVars.diamonds1Amount;
			break;
		case IAPItem.Diamonds2:
			result = serverVars.diamonds2Amount;
			break;
		case IAPItem.Diamonds3:
			result = serverVars.diamonds3Amount;
			break;
		case IAPItem.Diamonds4:
			result = serverVars.diamonds4Amount;
			break;
		case IAPItem.Diamonds5:
			result = serverVars.diamonds5Amount;
			break;
		case IAPItem.Diamonds6:
			result = serverVars.diamonds6Amount;
			break;
		}
		return result;
	}

	public float GetIAPCostInUSD(IAPItem iIAPItem)
	{
		float result = 0f;
		switch (iIAPItem)
		{
		case IAPItem.Coins1:
			result = GameModel.instance.serverVars.defaultCoins1Cost;
			break;
		case IAPItem.Coins2:
			result = GameModel.instance.serverVars.defaultCoins2Cost;
			break;
		case IAPItem.Coins3:
			result = GameModel.instance.serverVars.defaultCoins3Cost;
			break;
		case IAPItem.Coins4:
			result = GameModel.instance.serverVars.defaultCoins4Cost;
			break;
		case IAPItem.Coins5:
			result = GameModel.instance.serverVars.defaultCoins5Cost;
			break;
		case IAPItem.Coins6:
			result = GameModel.instance.serverVars.defaultCoins6Cost;
			break;
		case IAPItem.Diamonds1:
			result = GameModel.instance.serverVars.defaultDiamonds1Cost;
			break;
		case IAPItem.Diamonds2:
			result = GameModel.instance.serverVars.defaultDiamonds2Cost;
			break;
		case IAPItem.Diamonds3:
			result = GameModel.instance.serverVars.defaultDiamonds3Cost;
			break;
		case IAPItem.Diamonds4:
			result = GameModel.instance.serverVars.defaultDiamonds4Cost;
			break;
		case IAPItem.Diamonds5:
			result = GameModel.instance.serverVars.defaultDiamonds5Cost;
			break;
		case IAPItem.Diamonds6:
			result = GameModel.instance.serverVars.defaultDiamonds6Cost;
			break;
		}
		return result;
	}

	private void IAPPurchaseApproved(string iProductIdentifier, string iIAPReceipt)
	{
		MonoBehaviour.print("GH: test purchase approved");
		GoogleIAB.consumeProduct(iProductIdentifier);
		ClearBackupIAP();
		canDoFirstTimeBonus = false;
		isDoingFirstTimeBonus = false;
		bool flag = false;
		for (int i = 0; i < GHConst.IAP_ITEM_COUNT; i++)
		{
			if (iProductIdentifier == GetIAPName((IAPItem)i))
			{
				GameModel.instance.statsHandler.LogIAPConvert(lastIAPConvertType, lastConvertNote);
				GameModel.instance.RewardIAP((IAPItem)i);
				GameModel.instance.playerInfo.IncrementIAPBought((IAPItem)i, GetIAPPrice((IAPItem)i));
				flag = true;
				break;
			}
		}
		if (!flag)
		{
			Debug.LogError("GH: " + iProductIdentifier + "is not a valid iap");
		}
		SaveIAPReceipt(iIAPReceipt);
	}

	private void SaveIAPReceipt(string iIAPReceipt)
	{
		allStoredReceipts[iIAPReceipt] = 1;
	}

	public IAPItem ConvertBankMenuItemToIAPItem(BankItemID iBankItemID)
	{
		IAPItem result = IAPItem.Coins1;
		object @enum = GHTool.GetEnum(typeof(IAPItem), iBankItemID.ToString());
		if (@enum != null)
		{
			result = (IAPItem)(int)@enum;
		}
		return result;
	}

	private void SaveBackupIAP(string iProductIdentifier, string iBase64EncodedTransactionReceipt)
	{
		GameModel.instance.playerInfo.backupIAPProductIdentifier = iProductIdentifier;
		GameModel.instance.playerInfo.backupIAPBase64EncodedTransactionReceipt = iBase64EncodedTransactionReceipt;
	}

	private void ClearBackupIAP()
	{
		GameModel.instance.playerInfo.backupIAPProductIdentifier = string.Empty;
		GameModel.instance.playerInfo.backupIAPBase64EncodedTransactionReceipt = string.Empty;
	}

	public void VerifyBackupIAP()
	{
		Debug.Log("GH: tofix - if restoring works then take out verify backupIAP altogether");
	}

	private IEnumerator RewardIfWWWTimeOut(object iIAPReceipt)
	{
		yield return new WaitForSeconds(20f);
		if (isVerifyingReceipt)
		{
			forceRewarded = true;
			isVerifyingReceipt = false;
			IAPPurchaseApproved(receiptToProductIdentifierTable[(string)iIAPReceipt], (string)iIAPReceipt);
			MonoBehaviour.print("GH: forced to reward iap by 20-sec force rewarding");
		}
	}

	private void VerifyIAPReceipt(string iData, string iSignature)
	{
		Debug.Log("GH: iData:" + iData);
		Debug.Log("GH: isignature:" + iSignature);
		SaveBackupIAP(iData, iSignature);
		Hashtable hashtable = MiniJSONOld.jsonDecode(iData) as Hashtable;
		Debug.Log("GH:====Printing ordersHasTable====");
		foreach (string key in hashtable.Keys)
		{
			Debug.Log("GH:" + key + ":" + hashtable[key].ToString());
		}
		Debug.Log("GH:===========");
		string text2 = hashtable["orderId"].ToString();
		string text3 = hashtable["productId"].ToString();
		Debug.Log("GH: verifying:" + text3 + "\n order id:" + text2);
		StartCoroutine(CheckIAPReceiptEnumAndroid(iData, iSignature, text3, text2));
	}

	private IEnumerator CheckIAPReceiptEnumAndroid(string iData, string iSignature, string iProductID, string iOrderID)
	{
		receiptToProductIdentifierTable[iOrderID] = iProductID;
		if (allStoredReceipts.ContainsKey(iOrderID))
		{
			Debug.Log("GH: Receipt has been redeemed before:" + iOrderID);
			yield break;
		}
		bool needToReward = false;
		if (GameModel.instance.serverHandler.baseGHServerURL == string.Empty || !GameModel.instance.serverHandler.isConnectedToGHServer)
		{
			needToReward = true;
		}
		else
		{
			isVerifyingReceipt = true;
			forceRewarded = false;
			string url = GameModel.instance.serverHandler.baseGHServerURL + "android_verify_iap_prime31.php";
			MonoBehaviour.print("GH: url:" + url);
			WWWForm form = new WWWForm();
			if (iData == null)
			{
				MonoBehaviour.print("GH: missing IAP data");
			}
			else
			{
				form.AddField("GHID", GameModel.instance.playerInfo.GHID);
				form.AddField("receiptData", iData);
				form.AddField("productID", iProductID);
				form.AddField("orderID", iOrderID);
				form.AddField("receiptSignature", iSignature);
				form.AddField("isRatedR", GameModel.IsRatedR().ToString());
				WWW www = new WWW(url, form);
				yield return www;
				bool completeIAP = true;
				isVerifyingReceipt = false;
				if (www.error == null)
				{
					MonoBehaviour.print("error == null");
					if (www.text == string.Empty)
					{
						MonoBehaviour.print("GH: No result on iap check is returned. Still approving...");
					}
					else if (MiniJSONOld.jsonDecode(www.text) == null)
					{
						MonoBehaviour.print("GH: error in parsing the www.text, Probably page missing:" + url);
					}
					else
					{
						MonoBehaviour.print("GH: getting hashtable:" + www.text);
						Hashtable responseData = MiniJSONOld.jsonDecode(www.text) as Hashtable;
						MonoBehaviour.print("GH: Verifying IAP:" + responseData["iapProduct"].ToString());
						MonoBehaviour.print("GH: Verify Log:" + responseData["iapLog"].ToString());
						MonoBehaviour.print("GH Log:" + responseData["ghLog"].ToString());
						if (responseData != null)
						{
							if (responseData["verificationResult"].ToString() == "0")
							{
								MonoBehaviour.print("GH: Purchase is done through IAP hack!");
								completeIAP = false;
							}
							else
							{
								MonoBehaviour.print("GH: passed IAP verification!");
							}
						}
						else
						{
							MonoBehaviour.print("GH: IAP verification page not reacting");
						}
					}
				}
				else
				{
					MonoBehaviour.print("GH: Can't connect to gh webAPI server. Error:" + www.error);
				}
				if (completeIAP && !forceRewarded)
				{
					needToReward = true;
				}
			}
		}
		ClearBackupIAP();
		if (needToReward)
		{
			IAPPurchaseApproved(iProductID, iOrderID);
		}
	}

	private void billingSupportedEvent()
	{
		Debug.Log("GH:billingSupportedEvent");
		GoogleIAB.queryInventory(allIAPNames);
		GoogleIAB.setAutoVerifySignatures(shouldVerify: false);
	}

	private void billingNotSupportedEvent(string error)
	{
		Debug.Log("GH:billingNotSupportedEvent: " + error);
	}

	private void queryInventorySucceededEvent(List<GooglePurchase> purchases, List<GoogleSkuInfo> skus)
	{
		Debug.Log("GH:queryInventorySucceededEvent");
		if (previousReceiptsStored)
		{
			RestoreReceipts(purchases);
		}
		else
		{
			StorePreviousReceipts(purchases);
		}
	}

	private void queryInventoryFailedEvent(string error)
	{
		Debug.Log("GH:queryInventoryFailedEvent: " + error);
	}

	private void purchaseCompleteAwaitingVerificationEvent(string purchaseData, string signature)
	{
		Debug.Log("GH:purchaseCompleteAwaitingVerificationEvent. purchaseData: " + purchaseData + ", signature: " + signature);
		VerifyIAPReceipt(purchaseData, signature);
	}

	private void purchaseSucceededEvent(GooglePurchase purchase)
	{
		Debug.Log("GH:purchaseSucceededEvent: " + purchase);
	}

	private void purchaseFailedEvent(string error)
	{
		Debug.Log("GH:purchaseFailedEvent: " + error);
	}

	private void consumePurchaseSucceededEvent(GooglePurchase purchase)
	{
		Debug.Log("GH:=========consumePurchaseSucceededEvent: " + purchase);
	}

	private void consumePurchaseFailedEvent(string error)
	{
		Debug.Log("GH:=========consumePurchaseFailedEvent: " + error);
	}

	private IEnumerator RefreshAmazonUserId()
	{
		amzUserIdentity = null;
		amzWaitingForUserIdResponse = true;
		AmazonIAP.initiateGetUserIdRequest();
		while (amzWaitingForUserIdResponse && amzVerifyUserAttempts < 10)
		{
			Debug.Log("GH: Amazon User ID: Waiting for response from Amazon (" + (amzVerifyUserAttempts + 1) + ")");
			amzVerifyUserAttempts++;
			yield return new WaitForSeconds(0.2f);
		}
		amzVerifyUserAttempts = 0;
	}

	private void VerifyAmazonIAP(AmazonReceipt receipt)
	{
		Debug.Log("GH: Verifying Amazon IAP Receipt...");
		StartCoroutine(CheckIAPReceiptEnumAmazon(receipt));
	}

	private IEnumerator CheckIAPReceiptEnumAmazon(AmazonReceipt receipt)
	{
		receiptToProductIdentifierTable[receipt.token] = receipt.sku;
		if (!GameModel.isTestMode && allStoredReceipts.ContainsKey(receipt.token))
		{
			Debug.Log("GH: Amazon verify: Attempting to use already consumed receipt");
			yield break;
		}
		bool needToReward = false;
		if (GameModel.instance.serverHandler.baseGHServerURL == string.Empty || !GameModel.instance.serverHandler.isConnectedToGHServer)
		{
			needToReward = true;
		}
		else
		{
			isVerifyingReceipt = true;
			forceRewarded = false;
			string url = GameModel.instance.serverHandler.baseGHServerURL + "amazon_verify_iap_rvs.php";
			MonoBehaviour.print("GH: Amazon verify url: " + url);
			WWWForm form = new WWWForm();
			if (receipt.token == null)
			{
				Debug.Log("GH: Amazon verify: Missing token from receipt");
			}
			else if (amzUserIdentity == null || amzUserIdentity.Equals(string.Empty))
			{
				Debug.Log("GH: Amazon verify: Missing Amazon user identity");
			}
			else
			{
				string encodedToken = WWW.EscapeURL(receipt.token.Replace("\n", string.Empty)).Replace("+", "%20");
				string encodedUserId = WWW.EscapeURL(amzUserIdentity).Replace("+", "%20");
				form.AddField("GHID", GameModel.instance.playerInfo.GHID);
				form.AddField("sku", receipt.sku);
				form.AddField("token", encodedToken);
				form.AddField("type", receipt.type);
				form.AddField("userId", encodedUserId);
				form.AddField("isRatedR", GameModel.IsRatedR().ToString());
				WWW www = new WWW(url, form);
				yield return www;
				bool completeIAP = true;
				isVerifyingReceipt = false;
				if (www.error == null)
				{
					if (www.text == string.Empty)
					{
						Debug.Log("GH: Amazon verify: No result from verification");
					}
					else if (MiniJSONOld.jsonDecode(www.text) is Hashtable responseData)
					{
						Debug.Log("GH:==========AMAZON: response: " + www.text);
						if (responseData["verificationResult"].ToString() == "0")
						{
							Debug.Log("GH: Amazon verify: Hack in IAP!");
							completeIAP = false;
						}
						else
						{
							Debug.Log("GH: Amazon verify: Verification passed! Rewarding player");
						}
					}
				}
				else
				{
					Debug.Log("GH: Amazon verify: Cannot connect to GH server. Error: " + www.error);
				}
				if (completeIAP && !forceRewarded)
				{
					needToReward = true;
				}
			}
		}
		ClearBackupIAP();
		if (needToReward)
		{
			IAPPurchaseApproved(receipt.sku, receipt.token);
		}
	}

	private void itemDataRequestFailedEventAmazon()
	{
		Debug.Log("GH:==========itemDataRequestFailedEvent");
		string localizedString = Localization.GetLocalizedString(103);
		string localizedString2 = Localization.GetLocalizedString(144);
		GHTool.CreateAlertPanel(null, null, localizedString, localizedString2);
	}

	private void itemDataRequestFinishedEventAmazon(List<string> unavailableSKUs, List<AmazonItem> availableSKUs)
	{
		Debug.Log("GH:==========itemDataRequestFinishedEventAmazon");
		Debug.Log("GH: available SKU count: " + availableSKUs.Count);
		foreach (AmazonItem availableSKU in availableSKUs)
		{
			amazonIAPAvailable.Add(availableSKU.sku);
		}
	}

	private void purchaseFailedEventAmazon(string reason)
	{
		Debug.Log("GH:==========purchaseFailedEventAmazon: " + reason);
	}

	private void purchaseSuccessfulEventAmazon(AmazonReceipt receipt)
	{
		Debug.Log("GH:==========purchaseSuccessfulEventAmazon: " + receipt);
		VerifyAmazonIAP(receipt);
	}

	private void purchaseUpdatesRequestFailedEventAmazon()
	{
		Debug.Log("GH:==========purchaseUpdatesRequestFailedEventAmazon");
	}

	private void purchaseUpdatesRequestSuccessfulEventAmazon(List<string> revokedSKUs, List<AmazonReceipt> receipts)
	{
		Debug.Log("GH:==========purchaseUpdatesRequestSuccessfulEventAmazon: Receipts available - " + receipts.Count);
	}

	private void onSdkAvailableEventAmazon(bool available)
	{
		Debug.Log("GH:==========AMAZON DEBUG MODE!?!?!?!: " + available);
		amzSDKAvailable = available;
	}

	private void onGetUserIdResponseEventAmazon(string userId)
	{
		Debug.Log("GH:==========onGetUserIdResponseEventAmazon: " + userId);
		amzUserIdentity = userId;
		amzWaitingForUserIdResponse = false;
	}

	private IEnumerator WaitThenPurchase()
	{
		yield return new WaitForSeconds(0.2f);
		Debug.Log("GH: amzUserIdentity = " + amzUserIdentity);
		Debug.Log("GH: amzWaitingForUserIdResponse = " + amzWaitingForUserIdResponse);
		if (amzSDKAvailable)
		{
			if (!amzWaitingForUserIdResponse && amzUserIdentity != null && !amzUserIdentity.Equals(string.Empty))
			{
				Debug.Log("GH: Amazon IAP: Purchasing " + amzItemWaitingToPurchase.sku + " for " + amzUserIdentity);
				AmazonIAP.initiatePurchaseRequest(amzItemWaitingToPurchase.sku);
			}
			else
			{
				string title = Localization.GetLocalizedString(103);
				string message = Localization.GetLocalizedString(144);
				GHTool.CreateAlertPanel(null, null, title, message);
			}
		}
	}

	private IEnumerator AmazonIAPInit()
	{
		yield return new WaitForSeconds(1f);
		Debug.Log("GH: Getting all Amazon SKU information...");
		AmazonIAP.initiateItemDataRequest(allIAPNames);
	}
}
