using System.Runtime.CompilerServices;
using UnityEngine;

namespace SponsorPay;

public class SPPlugin
{
	private AndroidJavaObject spAdvertiserCallback;

	private AndroidJavaObject spOfferWall;

	private AndroidJavaObject spInterstitial;

	private AndroidJavaObject spOfferBanner;

	private AndroidJavaObject spCurrency;

	private AndroidJavaObject spUnlock;

	public string AppId { get; set; }

	public string UserId { get; set; }

	public string SecurityToken { get; set; }

	public string CurrencyName { get; set; }

	private string CallbackGameObjectName { get; set; }

	private AndroidJavaObject SPAdvertiserCallback
	{
		get
		{
			if (spAdvertiserCallback == null)
			{
				spAdvertiserCallback = new AndroidJavaObject("com.sponsorpay.sdk.android.unity.SPUnityAdvertiserCallbackWrapper");
			}
			return spAdvertiserCallback;
		}
	}

	private AndroidJavaObject SPOfferWall
	{
		get
		{
			if (spOfferWall == null)
			{
				spOfferWall = new AndroidJavaObject("com.sponsorpay.sdk.android.unity.SPUnityOfferWallWrapper");
			}
			return spOfferWall;
		}
	}

	private AndroidJavaObject SPInterstitial
	{
		get
		{
			if (spInterstitial == null)
			{
				spInterstitial = new AndroidJavaObject("com.sponsorpay.sdk.android.unity.SPUnityInterstitialWrapper");
			}
			return spInterstitial;
		}
	}

	private AndroidJavaObject SPCurrency
	{
		get
		{
			if (spCurrency == null)
			{
				spCurrency = new AndroidJavaObject("com.sponsorpay.sdk.android.unity.SPUnityCurrencyWrapper");
				spCurrency.Call("setListenerObjectName", CallbackGameObjectName);
			}
			return spCurrency;
		}
	}

	private AndroidJavaObject SPOfferBanner
	{
		get
		{
			if (spOfferBanner == null)
			{
				spOfferBanner = new AndroidJavaObject("com.sponsorpay.sdk.android.unity.SPUnityOfferBannerWrapper");
				spOfferBanner.Call("setListenerObjectName", CallbackGameObjectName);
			}
			return spOfferBanner;
		}
	}

	private AndroidJavaObject SPUnlock
	{
		get
		{
			if (spUnlock == null)
			{
				spUnlock = new AndroidJavaObject("com.sponsorpay.sdk.android.unity.SPUnityUnlockWrapper");
				spUnlock.Call("setListenerObjectName", CallbackGameObjectName);
			}
			return spUnlock;
		}
	}

	public string RequestResultSuccessMessage => SPCurrency.GetStatic<string>("REQUEST_RESULT_SUCCESS");

	public string RequestResultOfferBannerAvailableMessage => SPOfferBanner.GetStatic<string>("OFFER_BANNER_AVAILABLE");

	public string RequestResultOfferBannerNotAvailableMessage => SPOfferBanner.GetStatic<string>("OFFER_BANNER_NOT_AVAILABLE");

	public string BannerPositionTop => SPOfferBanner.GetStatic<string>("BANNER_POSITION_TOP");

	public string BannerPositionBottom => SPOfferBanner.GetStatic<string>("BANNER_POSITION_BOTTOM");

	public double LastReceivedDeltaOfCoins => SPCurrency.Call<double>("getLastReceivedDeltaOfCoins", new object[0]);

	public string LastReceivedTransactionId => spCurrency.Call<string>("getLastReceivedTransactionId", new object[0]);

	public RequestError LastReceivedErrorForCurrencyStatusRequest
	{
		get
		{
			string type = SPCurrency.Call<string>("getLastErrorType", new object[0]);
			string code = SPCurrency.Call<string>("getLastErrorCode", new object[0]);
			string message = SPCurrency.Call<string>("getLastErrorMessage", new object[0]);
			return new RequestError(type, code, message);
		}
	}

	public RequestError LastReceivedErrorForUnlockStatusRequest
	{
		get
		{
			string type = SPUnlock.Call<string>("getLastErrorType", new object[0]);
			string code = SPUnlock.Call<string>("getLastErrorCode", new object[0]);
			string message = SPUnlock.Call<string>("getLastErrorMessage", new object[0]);
			return new RequestError(type, code, message);
		}
	}

	public UnlockItem[] LastReceivedUnlockItems
	{
		get
		{
			string[] array = SPUnlock.Call<string[]>("getUnlockItemIDs", new object[0]);
			int num = array.Length;
			UnlockItem[] array2 = new UnlockItem[num];
			for (int i = 0; i < num; i++)
			{
				string text = array[i];
				string name = SPUnlock.Call<string>("getNameForItem", new object[1] { text });
				bool isUnlocked = SPUnlock.Call<bool>("getUnlockStatusForItem", new object[1] { text });
				long unlockTimestamp = SPUnlock.Call<long>("getUnlockTimestampForItem", new object[1] { text });
				UnlockItem unlockItem = new UnlockItem(text, name, isUnlocked, unlockTimestamp);
				array2[i] = unlockItem;
			}
			return array2;
		}
	}

	[method: MethodImpl(32)]
	public event DeltaOfCoinsResponseReceivedHandler OnDeltaOfCoinsReceived;

	[method: MethodImpl(32)]
	public event ErrorHandler OnDeltaOfCoinsRequestFailed;

	[method: MethodImpl(32)]
	public event UnlockItemsStatusResponseReceivedHandler OnUnlockItemsStatusReceived;

	[method: MethodImpl(32)]
	public event ErrorHandler OnUnlockItemsStatusRequestFailed;

	[method: MethodImpl(32)]
	public event OfferBannerResponseReceivedHandler OnOfferBannerResponseReceived;

	[method: MethodImpl(32)]
	public event ErrorHandler OnOfferBannerRequestFailed;

	public SPPlugin(string gameObjectName)
	{
		AndroidJNI.AttachCurrentThread();
		CallbackGameObjectName = gameObjectName;
	}

	public void SendAdvertiserCallbackNow(string appId)
	{
		if (appId == null)
		{
			appId = AppId;
		}
		SPAdvertiserCallback.Call("sendAdvertiserCallbackNow", appId);
	}

	public void SendAdvertiserCallbackWithDelay(string appId, int delayMin)
	{
		if (appId == null)
		{
			appId = AppId;
		}
		SPAdvertiserCallback.Call("sendAdvertiserCallbackWithDelay", appId, delayMin);
	}

	public void LaunchOfferWall(string appId, string userId)
	{
		if (appId == null)
		{
			appId = AppId;
		}
		if (userId == null)
		{
			userId = UserId;
		}
		SPOfferWall.Call("launchOfferWall", appId, userId);
	}

	public void LaunchInterstitial(string appId, string userId)
	{
		if (appId == null)
		{
			appId = AppId;
		}
		if (userId == null)
		{
			userId = UserId;
		}
		SPInterstitial.Call("launchSPInterstitial", appId, userId);
	}

	public void RequestNewCoins(string appId, string userId, string securityToken)
	{
		if (appId == null)
		{
			appId = AppId;
		}
		if (userId == null)
		{
			userId = UserId;
		}
		if (securityToken == null)
		{
			securityToken = SecurityToken;
		}
		SPCurrency.Call("requestNewCoins", appId, userId, securityToken);
	}

	public void LaunchSPUnlockOfferWall(string appId, string userId, string unlockItemId, string unlockItemName)
	{
		if (appId == null)
		{
			appId = AppId;
		}
		if (userId == null)
		{
			userId = UserId;
		}
		SPUnlock.Call("launchUnlockOfferWall", appId, userId, unlockItemId, unlockItemName);
	}

	public void RequestSPUnlockItemsStatus(string appId, string userId, string securityToken)
	{
		if (appId == null)
		{
			appId = AppId;
		}
		if (userId == null)
		{
			userId = UserId;
		}
		if (securityToken == null)
		{
			securityToken = SecurityToken;
		}
		SPUnlock.Call("requestItemsStatus", appId, userId, securityToken);
	}

	public void RequestOfferBanner(string appId, string userId, string currencyName)
	{
		if (appId == null)
		{
			appId = AppId;
		}
		if (userId == null)
		{
			userId = UserId;
		}
		if (currencyName == null)
		{
			currencyName = CurrencyName;
		}
		SPOfferBanner.Call("requestOfferBanner", appId, userId, currencyName);
	}

	public bool DoesMessageSignalSuccess(string message)
	{
		return message.Equals(RequestResultSuccessMessage);
	}

	public bool DoesMessageSignalOfferBannerAvailable(string message)
	{
		return message.Equals(RequestResultOfferBannerAvailableMessage);
	}

	public bool DoesMessageSignalOfferBannerNotAvailable(string message)
	{
		return message.Equals(RequestResultOfferBannerNotAvailableMessage);
	}

	public void ShowLastReceivedOfferBanner(string position)
	{
		SPOfferBanner.Call("showLastReceivedOfferBanner", position);
	}

	public void RemoveOfferBannerFromScreen()
	{
		SPOfferBanner.Call("removeOfferBanner");
	}

	public void HandleCurrencyDeltaOfCoinsMessageFromSDK(string message)
	{
		if (DoesMessageSignalSuccess(message))
		{
			this.OnDeltaOfCoinsReceived(LastReceivedDeltaOfCoins, LastReceivedTransactionId);
		}
		else
		{
			this.OnDeltaOfCoinsRequestFailed(LastReceivedErrorForCurrencyStatusRequest);
		}
	}

	public void HandleUnlockItemsStatusMessageFromSDK(string message)
	{
		if (DoesMessageSignalSuccess(message))
		{
			this.OnUnlockItemsStatusReceived(LastReceivedUnlockItems);
		}
		else
		{
			this.OnUnlockItemsStatusRequestFailed(LastReceivedErrorForUnlockStatusRequest);
		}
	}

	public void HandleOfferBannerMessageFromSDK(string message)
	{
		if (DoesMessageSignalOfferBannerAvailable(message))
		{
			this.OnOfferBannerResponseReceived(isOfferBannerAvailable: true);
		}
		else if (DoesMessageSignalOfferBannerNotAvailable(message))
		{
			this.OnOfferBannerResponseReceived(isOfferBannerAvailable: false);
		}
		else
		{
			this.OnOfferBannerRequestFailed(new RequestError("--", "--", message));
		}
	}
}
