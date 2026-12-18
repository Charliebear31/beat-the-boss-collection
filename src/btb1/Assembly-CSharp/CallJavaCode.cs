using System.Collections;
using UnityEngine;

public class CallJavaCode : MonoBehaviour
{
	private string tapPointsLabel = string.Empty;

	private string earnedLabel = string.Empty;

	private bool hideBanner;

	private int bannerY = -9999;

	private string showOffers = "show offers";

	private string featuredApp = "show full screen ad";

	private string displayAd = "banner ad";

	private string getPoints = "get tap points";

	private string spendPoints = "spend points";

	private string awardPoints = "award points";

	private string bannerHide = "hide banner";

	private string vg = "virtual goods";

	private string vgPurchasedItems = "get purchased vg items";

	private void Start()
	{
		JavaVM.AttachCurrentThread();
		TapjoyPlugin.EnableLogging(enable: true);
		TapjoyPlugin.SetCallbackHandler("CallJavaCode");
		TapjoyPlugin.RequestTapjoyConnect("0124c67a-6b23-459b-91de-0084a3dc041e", "cyFjdtwIP16ss6c1PkwK");
		TapjoyPlugin.InitVideoAd();
		TapjoyPlugin.SetEarnedPointsNotifier();
		TapjoyPlugin.SetUserDefinedColorWithIntValue(21913);
		TapjoyPlugin.InitVirtualGoods();
	}

	public void TapPointsLoaded(string message)
	{
		MonoBehaviour.print("TapPointsLoaded: " + message);
		tapPointsLabel = "Total TapPoints: " + TapjoyPlugin.QueryTapPoints();
	}

	public void TapPointsLoadedError(string message)
	{
		MonoBehaviour.print("TapPointsLoadedError: " + message);
		tapPointsLabel = "TapPointsLoadedError: " + message;
	}

	public void TapPointsSpent(string message)
	{
		MonoBehaviour.print("TapPointsSpent: " + message);
		tapPointsLabel = "Total TapPoints: " + TapjoyPlugin.QueryTapPoints();
		earnedLabel = string.Empty;
	}

	public void TapPointsSpendError(string message)
	{
		MonoBehaviour.print("TapPointsSpendError: " + message);
		tapPointsLabel = "TapPointsSpendError: " + message;
		earnedLabel = string.Empty;
	}

	public void TapPointsAwarded(string message)
	{
		MonoBehaviour.print("TapPointsAwarded: " + message);
		tapPointsLabel = "Total TapPoints: " + TapjoyPlugin.QueryTapPoints();
		earnedLabel = string.Empty;
	}

	public void TapPointsAwardError(string message)
	{
		MonoBehaviour.print("TapPointsAwardError: " + message);
		tapPointsLabel = "TapPointsAwardError: " + message;
		earnedLabel = string.Empty;
	}

	public void CurrencyEarned(string message)
	{
		MonoBehaviour.print("CurrencyEarned: " + message);
		earnedLabel = "Just earned currency: " + message;
	}

	public void FeaturedAppLoaded(string message)
	{
		MonoBehaviour.print("FeaturedAppLoaded: " + message);
		tapPointsLabel = "FeaturedAppLoaded: " + message;
		TapjoyPlugin.ShowFeaturedAppFullScreenAd();
		earnedLabel = string.Empty;
	}

	public void FeaturedAppError(string message)
	{
		MonoBehaviour.print("FeaturedAppError: " + message);
		tapPointsLabel = "FeaturedAppError: " + message;
		earnedLabel = string.Empty;
	}

	public void DisplayAdLoaded(string message)
	{
		MonoBehaviour.print("DisplayAdLoaded: " + message);
		tapPointsLabel = "DisplayAdLoaded: " + message;
		if (!hideBanner)
		{
			TapjoyPlugin.ShowDisplayAd();
		}
	}

	public void DisplayAdError(string message)
	{
		MonoBehaviour.print("DisplayAdError: " + message);
		tapPointsLabel = "DisplayAdError: " + message;
	}

	public void VideoReady(string message)
	{
		MonoBehaviour.print("VideoReady: " + message);
		tapPointsLabel = "VideoReady: " + message;
	}

	public void VideoError(string message)
	{
		MonoBehaviour.print("VideoError: " + message);
		tapPointsLabel = "VideoError: " + message;
	}

	public void VideoComplete(string message)
	{
		MonoBehaviour.print("VideoComplete: " + message);
	}

	public void VirtualGoodsDownloadListener(string message)
	{
		MonoBehaviour.print("VirtualGoodsDownloadListener: " + message);
	}

	private void OnGUI()
	{
		int num = 10;
		int num2 = 50;
		int num3 = 16;
		if (Input.GetKeyDown(KeyCode.Escape))
		{
			Application.Quit();
		}
		GUI.Label(new Rect(15f, num, 450f, 20f), tapPointsLabel);
		num += 20 + num3;
		GUI.Label(new Rect(15f, num, 450f, 20f), earnedLabel);
		num += 20 + num3;
		if (GUI.Button(new Rect(15f, num, 450f, num2), showOffers))
		{
			TapjoyPlugin.ShowOffers();
		}
		num += num2 + num3;
		if (GUI.Button(new Rect(15f, num, 450f, num2), featuredApp))
		{
			TapjoyPlugin.GetFeaturedApp();
		}
		num += num2 + num3;
		if (GUI.Button(new Rect(15f, num, 450f, num2), getPoints))
		{
			TapjoyPlugin.GetTapPoints();
		}
		num += num2 + num3;
		if (GUI.Button(new Rect(15f, num, 450f, num2), spendPoints))
		{
			TapjoyPlugin.SpendTapPoints(5);
		}
		num += num2 + num3;
		if (GUI.Button(new Rect(15f, num, 450f, num2), awardPoints))
		{
			TapjoyPlugin.AwardTapPoints(5);
		}
		num += num2 + num3;
		if (GUI.Button(new Rect(15f, num, 450f, num2), vg))
		{
			TapjoyPlugin.ShowVirtualGoodsView();
		}
		num += num2 + num3;
		if (GUI.Button(new Rect(15f, num, 450f, num2), vgPurchasedItems))
		{
			ArrayList purchasedVirtualGoodsArray = TapjoyPlugin.GetPurchasedVirtualGoodsArray();
			foreach (TapjoyVirtualGood item in purchasedVirtualGoodsArray)
			{
				MonoBehaviour.print($"vgItem name:{item.name}, type:{item.type}, price:{item.price}");
				string text = "    attributes: ";
				foreach (TapjoyVirtualGoodAttribute attribute in item.attributes)
				{
					string text2 = text;
					text = text2 + "type: " + attribute.type + ", value: " + attribute.value + " ** ";
				}
				MonoBehaviour.print(text);
			}
			tapPointsLabel = string.Empty + purchasedVirtualGoodsArray.Count + " virtual goods. check log for data.";
		}
		num += num2 + num3;
		if (GUI.Button(new Rect(15f, num, 450f, num2), bannerHide))
		{
			hideBanner = true;
			TapjoyPlugin.RefreshDisplayAd(enable: false);
			TapjoyPlugin.HideDisplayAd();
		}
		num += num2 + num3;
		if (bannerY == -9999)
		{
			bannerY = num + num2 + num3;
		}
		if (GUI.Button(new Rect(15f, num, 450f, num2), displayAd))
		{
			hideBanner = false;
			MonoBehaviour.print("banner y: " + bannerY);
			TapjoyPlugin.MoveDisplayAd(0, bannerY);
			TapjoyPlugin.RefreshDisplayAd(enable: true);
			TapjoyPlugin.GetDisplayAd();
		}
		num += num2 + num3;
	}
}
