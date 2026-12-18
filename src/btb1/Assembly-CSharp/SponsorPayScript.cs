using SponsorPay;
using UnityEngine;

public class SponsorPayScript : MonoBehaviour
{
	private string appId = "6370";

	private string userId = string.Empty;

	private string securityToken = "kickthebossandroid20120731";

	private string delayForAdvertiserCallback = "0";

	private short delayValue;

	private string customCurrencyName = "Coins";

	private string unlockItemId = "TEST_ITEM_ID";

	private string unlockItemName = string.Empty;

	private string unlockItemStatusResults = "Results will appear here.";

	private SPPlugin sponsorPayPlugin;

	public bool isQuerying;

	private static readonly float ScrollBarWidth = 20f;

	private static readonly float HorizontalMargin = 8f;

	private static readonly float GuiRectWidth = 0.7f * ((float)Screen.width - 2f * HorizontalMargin - ScrollBarWidth);

	private static readonly float GuiLabelHeight = 25f;

	private static readonly float GuiTapTargetHeight = 45f;

	private static readonly float GuiRectSmallPadding = 0f;

	private static readonly float GuiRectBigPadding = 15f;

	private static readonly float HorizontalPadding = 5f;

	private static readonly float BannerHeight = 110f;

	private string coinsLabel = string.Empty;

	private string bannerStatusLabel = string.Empty;

	private Vector2 scrollPosition = Vector2.zero;

	private string unlockRequestStatusLabel = "Request Unlock Items status";

	private void Start()
	{
		userId = GameController.instance.GH_UDID;
		MonoBehaviour.print("gh user id:" + userId);
		MonoBehaviour.print("SponsorPaySDKDemo's Start invoked");
		sponsorPayPlugin = SponsorPayMonoBehaviour.PluginInstance;
		sponsorPayPlugin.OnDeltaOfCoinsReceived += OnSPDeltaOfCoinsReceived;
		sponsorPayPlugin.OnDeltaOfCoinsRequestFailed += OnSPDeltaOfCoinsRequestFailed;
		sponsorPayPlugin.OnUnlockItemsStatusReceived += OnSPUnlockItemsStatusResponseReceived;
		sponsorPayPlugin.OnUnlockItemsStatusRequestFailed += OnSPUnlockItemsRequestError;
		sponsorPayPlugin.OnOfferBannerResponseReceived += OnSPOfferBannerResponseReceived;
		sponsorPayPlugin.OnOfferBannerRequestFailed += OnSPOfferBannerRequestError;
	}

	private void OnGUI()
	{
	}

	private void sendAdvertiserCallbackNow()
	{
		sponsorPayPlugin.SendAdvertiserCallbackNow(appId);
	}

	private void sendAdvertiserCallbackWithDelay()
	{
		sponsorPayPlugin.SendAdvertiserCallbackWithDelay(appId, delayValue);
	}

	public void launchOfferWall()
	{
		sponsorPayPlugin.LaunchOfferWall(appId, userId);
	}

	private void launchInterstitial()
	{
		sponsorPayPlugin.LaunchInterstitial(appId, userId);
	}

	public void requestNewCoins()
	{
		isQuerying = true;
		if (sponsorPayPlugin != null)
		{
			sponsorPayPlugin.RequestNewCoins(appId, userId, securityToken);
		}
	}

	public void OnSPDeltaOfCoinsReceived(double deltaOfCoins, string lastTransactionId)
	{
		isQuerying = false;
		GameController.instance.ShowCoinRewardPanel((int)deltaOfCoins);
		coinsLabel = "Delta of coins: " + deltaOfCoins + ". Transaction ID: " + lastTransactionId;
	}

	public void OnSPDeltaOfCoinsRequestFailed(RequestError error)
	{
		isQuerying = false;
		coinsLabel = $"Delta of coins request failed.\nError Type: {error.Type}\nError Code: {error.Code}\nError Message: {error.Message}";
	}

	private void requestOfferBanner()
	{
		sponsorPayPlugin.RequestOfferBanner(appId, userId, customCurrencyName);
	}

	public void OnSPOfferBannerResponseReceived(bool isOfferBannerAvailable)
	{
		MonoBehaviour.print("OnSPOfferBannerResponseReceived: " + isOfferBannerAvailable);
		if (isOfferBannerAvailable)
		{
			bannerStatusLabel = "Banner available";
			sponsorPayPlugin.ShowLastReceivedOfferBanner(sponsorPayPlugin.BannerPositionBottom);
		}
		else
		{
			bannerStatusLabel = "Banner not available";
			sponsorPayPlugin.RemoveOfferBannerFromScreen();
		}
	}

	public void OnSPOfferBannerRequestError(RequestError error)
	{
		bannerStatusLabel = "Banner request failed: " + error.ToString();
		sponsorPayPlugin.RemoveOfferBannerFromScreen();
	}

	private void launchUnlockOfferWall()
	{
		sponsorPayPlugin.LaunchSPUnlockOfferWall(appId, userId, unlockItemId, unlockItemName);
	}

	private void requestUnlockItemsStatus()
	{
		sponsorPayPlugin.RequestSPUnlockItemsStatus(appId, userId, securityToken);
	}

	public void OnSPUnlockItemsStatusResponseReceived(UnlockItem[] unlockItems)
	{
		unlockRequestStatusLabel = "Request Unlock Items status";
		unlockItemStatusResults = $"Unlock Items status response received, Item count: {unlockItems.Length}\n---------------\n";
		foreach (UnlockItem unlockItem in unlockItems)
		{
			unlockItemStatusResults += $"\nItem ID: [{unlockItem.Id}] Name: [{unlockItem.Name}] Unlocked: [{unlockItem.IsUnlocked}] Timestamp: [{unlockItem.UnlockTimestamp}]\n";
		}
	}

	public void OnSPUnlockItemsRequestError(RequestError error)
	{
		unlockRequestStatusLabel = "Request Unlock Items status";
		unlockItemStatusResults = $"Unlock Items request error\n---------------\nError Type: {error.Type}\nError Code: {error.Code}\nError Message: {error.Message}\n";
	}

	private void drawTestUI()
	{
		float num = 5f;
		float horizontalMargin = HorizontalMargin;
		scrollPosition = GUI.BeginScrollView(new Rect(0f, 0f, Screen.width, (float)Screen.height - BannerHeight), viewRect: new Rect(0f, 0f, (float)Screen.width - ScrollBarWidth, 1200f), scrollPosition: scrollPosition, alwaysShowHorizontal: false, alwaysShowVertical: true);
		GUI.Label(new Rect(horizontalMargin, num, GuiRectWidth, GuiLabelHeight), "App ID: (leave empty to use the App ID defined in the manifest)");
		num += GuiLabelHeight + GuiRectSmallPadding;
		appId = GUI.TextField(new Rect(horizontalMargin, num, GuiRectWidth, GuiTapTargetHeight), appId);
		num += GuiTapTargetHeight + GuiRectBigPadding;
		GUI.Label(new Rect(horizontalMargin, num, GuiRectWidth, GuiLabelHeight), "User ID: ");
		num += GuiLabelHeight + GuiRectSmallPadding;
		userId = GUI.TextField(new Rect(horizontalMargin, num, GuiRectWidth, GuiTapTargetHeight), userId);
		num += GuiTapTargetHeight + GuiRectBigPadding;
		GUI.Label(new Rect(horizontalMargin, num, GuiRectWidth, GuiLabelHeight), "Security Token: ");
		num += GuiLabelHeight + GuiRectSmallPadding;
		securityToken = GUI.TextField(new Rect(horizontalMargin, num, GuiRectWidth, GuiTapTargetHeight), securityToken);
		num += GuiTapTargetHeight + GuiRectBigPadding;
		if (GUI.Button(new Rect(horizontalMargin, num, GuiRectWidth, GuiTapTargetHeight), "Send advertiser callback now"))
		{
			sendAdvertiserCallbackNow();
		}
		num += GuiTapTargetHeight + GuiRectBigPadding;
		float num2 = 300f;
		GUI.Label(new Rect(horizontalMargin, num, GuiRectWidth, GuiLabelHeight), "Delay for advertiser callback (in minutes): ");
		horizontalMargin += num2 + HorizontalPadding;
		delayValue = 0;
		if (!short.TryParse(delayForAdvertiserCallback, out delayValue))
		{
			delayForAdvertiserCallback = "[invalid value entered]";
		}
		delayForAdvertiserCallback = GUI.TextField(new Rect(horizontalMargin, num, GuiRectWidth - horizontalMargin, GuiTapTargetHeight), delayForAdvertiserCallback);
		horizontalMargin = HorizontalMargin;
		num += GuiTapTargetHeight + GuiRectBigPadding;
		if (GUI.Button(new Rect(horizontalMargin, num, GuiRectWidth, GuiTapTargetHeight), "Send advertiser callback with delay of " + delayValue + " minutes"))
		{
			sendAdvertiserCallbackWithDelay();
		}
		num += GuiTapTargetHeight + GuiRectBigPadding;
		float num3 = GuiRectWidth / 3f - HorizontalPadding;
		if (GUI.Button(new Rect(horizontalMargin, num, num3, GuiTapTargetHeight), "Launch OfferWall"))
		{
			launchOfferWall();
		}
		horizontalMargin += num3 + HorizontalPadding;
		if (GUI.Button(new Rect(horizontalMargin, num, num3, GuiTapTargetHeight), "Launch Interstitial"))
		{
			launchInterstitial();
		}
		horizontalMargin += num3 + HorizontalPadding;
		if (GUI.Button(new Rect(horizontalMargin, num, num3, GuiTapTargetHeight), "Get delta of coins"))
		{
			coinsLabel = "Waiting for response from VCS...";
			requestNewCoins();
		}
		horizontalMargin = HorizontalMargin;
		num += GuiTapTargetHeight + GuiRectSmallPadding;
		float num4 = GuiLabelHeight * 3f;
		GUI.Label(new Rect(horizontalMargin, num, GuiRectWidth, num4), coinsLabel);
		num += num4 + GuiRectBigPadding;
		GUI.Label(new Rect(horizontalMargin, num, GuiRectWidth, GuiLabelHeight), "Custom currency name: (leave empty to use default)");
		num += GuiLabelHeight + GuiRectSmallPadding;
		customCurrencyName = GUI.TextField(new Rect(horizontalMargin, num, GuiRectWidth, GuiTapTargetHeight), customCurrencyName);
		num += GuiTapTargetHeight + GuiRectBigPadding;
		if (GUI.Button(new Rect(horizontalMargin, num, GuiRectWidth, GuiTapTargetHeight), "Request and show Offer Banner"))
		{
			bannerStatusLabel = "Waiting for banner...";
			requestOfferBanner();
		}
		num += GuiTapTargetHeight + GuiRectSmallPadding;
		GUI.Label(new Rect(horizontalMargin, num, GuiRectWidth, GuiLabelHeight * 3f), bannerStatusLabel);
		num += GuiLabelHeight * 3f + GuiRectSmallPadding;
		GUI.Label(new Rect(horizontalMargin, num, num3, GuiLabelHeight), "Item ID:");
		horizontalMargin += num3 + HorizontalPadding;
		GUI.Label(new Rect(horizontalMargin, num, num3, GuiLabelHeight), "Item Name:");
		horizontalMargin = HorizontalMargin;
		num += GuiLabelHeight + GuiRectSmallPadding;
		unlockItemId = GUI.TextField(new Rect(horizontalMargin, num, num3, GuiTapTargetHeight), unlockItemId);
		horizontalMargin += num3 + HorizontalPadding;
		unlockItemName = GUI.TextField(new Rect(horizontalMargin, num, num3, GuiTapTargetHeight), unlockItemName);
		horizontalMargin += num3 + HorizontalPadding;
		if (GUI.Button(new Rect(horizontalMargin, num, num3, GuiTapTargetHeight), "Launch Unlock OW"))
		{
			launchUnlockOfferWall();
		}
		horizontalMargin = HorizontalMargin;
		num += GuiTapTargetHeight + GuiRectBigPadding;
		if (GUI.Button(new Rect(horizontalMargin, num, GuiRectWidth, GuiTapTargetHeight), unlockRequestStatusLabel))
		{
			unlockRequestStatusLabel = "Waiting for unlock status request response...";
			requestUnlockItemsStatus();
		}
		num += GuiTapTargetHeight + GuiRectBigPadding;
		GUI.Label(new Rect(horizontalMargin, num, GuiRectWidth, GuiLabelHeight), "Unlock Items status response:");
		num += GuiLabelHeight + GuiRectSmallPadding;
		unlockItemStatusResults = GUI.TextArea(new Rect(horizontalMargin, num, GuiRectWidth, 350f), unlockItemStatusResults);
		GUI.EndScrollView();
	}
}
