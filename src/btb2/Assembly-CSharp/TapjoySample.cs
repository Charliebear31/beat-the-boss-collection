using System.Collections.Generic;
using UnityEngine;

public class TapjoySample : MonoBehaviour, ITapjoyEvent
{
	private static string ENABLE_LOGGING_IOS = "TJC_OPTION_ENABLE_LOGGING";

	private static string ENABLE_LOGGING_ANDROID = "enable_logging";

	private string tapPointsLabel = string.Empty;

	private bool autoRefresh;

	private bool viewIsShowing;

	private bool directPlayContent;

	private bool shouldTransition;

	private TapjoyEvent diectPlayEvent;

	private TapjoyEvent sampleEvent;

	private void Start()
	{
		if (Application.platform == RuntimePlatform.Android)
		{
			AndroidJNI.AttachCurrentThread();
		}
		Dictionary<string, object> dictionary = new Dictionary<string, object>();
		if (Application.platform == RuntimePlatform.Android)
		{
			dictionary.Add(ENABLE_LOGGING_ANDROID, true);
			TapjoyPlugin.RequestTapjoyConnect("bba49f11-b87f-4c0f-9632-21aa810dd6f1", "yiQIURFEeKm0zbOggubu", dictionary);
		}
		else if (Application.platform == RuntimePlatform.IPhonePlayer)
		{
			dictionary.Add(ENABLE_LOGGING_IOS, true);
			dictionary.Add("TJC_OPTION_COLLECT_MAC_ADDRESS", "1");
			TapjoyPlugin.RequestTapjoyConnect("13b0ae6a-8516-4405-9dcf-fe4e526486b2", "XHdOwPa8de7p4aseeYP0", dictionary);
		}
		TapjoyPlugin.GetTapPoints();
		TapjoyPlugin.GetDisplayAd();
	}

	private void Awake()
	{
		Debug.Log("C#: Awaking and adding Tapjoy Events");
		TapjoyPlugin.connectCallSucceeded += HandleTapjoyConnectSuccess;
		TapjoyPlugin.connectCallFailed += HandleTapjoyConnectFailed;
		TapjoyPlugin.getTapPointsSucceeded += HandleGetTapPointsSucceeded;
		TapjoyPlugin.getTapPointsFailed += HandleGetTapPointsFailed;
		TapjoyPlugin.spendTapPointsSucceeded += HandleSpendTapPointsSucceeded;
		TapjoyPlugin.spendTapPointsFailed += HandleSpendTapPointsFailed;
		TapjoyPlugin.awardTapPointsSucceeded += HandleAwardTapPointsSucceeded;
		TapjoyPlugin.awardTapPointsFailed += HandleAwardTapPointsFailed;
		TapjoyPlugin.tapPointsEarned += HandleTapPointsEarned;
		TapjoyPlugin.getFullScreenAdSucceeded += HandleGetFullScreenAdSucceeded;
		TapjoyPlugin.getFullScreenAdFailed += HandleGetFullScreenAdFailed;
		TapjoyPlugin.getDisplayAdSucceeded += HandleGetDisplayAdSucceeded;
		TapjoyPlugin.getDisplayAdFailed += HandleGetDisplayAdFailed;
		TapjoyPlugin.videoAdStarted += HandleVideoAdStarted;
		TapjoyPlugin.videoAdFailed += HandleVideoAdFailed;
		TapjoyPlugin.videoAdCompleted += HandleVideoAdCompleted;
		TapjoyPlugin.viewOpened += HandleViewOpened;
		TapjoyPlugin.viewClosed += HandleViewClosed;
		TapjoyPlugin.showOffersFailed += HandleShowOffersFailed;
	}

	private void OnApplicationPause(bool pause)
	{
		Debug.Log("C#: Application Pause: " + pause + " expected transition: " + shouldTransition);
		if (!shouldTransition)
		{
			if (pause)
			{
				TapjoyPlugin.AppPause();
			}
			else
			{
				TapjoyPlugin.AppResume();
			}
		}
	}

	private void OnDisable()
	{
		Debug.Log("C#: Disabling and removing Tapjoy Events");
		TapjoyPlugin.connectCallSucceeded -= HandleTapjoyConnectSuccess;
		TapjoyPlugin.connectCallFailed -= HandleTapjoyConnectFailed;
		TapjoyPlugin.getTapPointsSucceeded -= HandleGetTapPointsSucceeded;
		TapjoyPlugin.getTapPointsFailed -= HandleGetTapPointsFailed;
		TapjoyPlugin.spendTapPointsSucceeded -= HandleSpendTapPointsSucceeded;
		TapjoyPlugin.spendTapPointsFailed -= HandleSpendTapPointsFailed;
		TapjoyPlugin.awardTapPointsSucceeded -= HandleAwardTapPointsSucceeded;
		TapjoyPlugin.awardTapPointsFailed -= HandleAwardTapPointsFailed;
		TapjoyPlugin.tapPointsEarned -= HandleTapPointsEarned;
		TapjoyPlugin.getFullScreenAdSucceeded -= HandleGetFullScreenAdSucceeded;
		TapjoyPlugin.getFullScreenAdFailed -= HandleGetFullScreenAdFailed;
		TapjoyPlugin.getDisplayAdSucceeded -= HandleGetDisplayAdSucceeded;
		TapjoyPlugin.getDisplayAdFailed -= HandleGetDisplayAdFailed;
		TapjoyPlugin.videoAdStarted -= HandleVideoAdStarted;
		TapjoyPlugin.videoAdFailed -= HandleVideoAdFailed;
		TapjoyPlugin.videoAdCompleted -= HandleVideoAdCompleted;
		TapjoyPlugin.viewOpened -= HandleViewOpened;
		TapjoyPlugin.viewClosed -= HandleViewClosed;
		TapjoyPlugin.showOffersFailed -= HandleShowOffersFailed;
	}

	public void HandleTapjoyConnectSuccess()
	{
		Debug.Log("C#: HandleTapjoyConnectSuccess");
		diectPlayEvent = new TapjoyEvent("video_unit", this);
		diectPlayEvent.EnablePreload(preload: true);
		diectPlayEvent.Send();
	}

	public void HandleTapjoyConnectFailed()
	{
		Debug.Log("C#: HandleTapjoyConnectFailed");
	}

	private void HandleGetTapPointsSucceeded(int points)
	{
		Debug.Log("C#: HandleGetTapPointsSucceeded: " + points);
		tapPointsLabel = "Total TapPoints: " + TapjoyPlugin.QueryTapPoints();
	}

	public void HandleGetTapPointsFailed()
	{
		Debug.Log("C#: HandleGetTapPointsFailed");
	}

	public void HandleSpendTapPointsSucceeded(int points)
	{
		Debug.Log("C#: HandleSpendTapPointsSucceeded: " + points);
		tapPointsLabel = "Total TapPoints: " + TapjoyPlugin.QueryTapPoints();
	}

	public void HandleSpendTapPointsFailed()
	{
		Debug.Log("C#: HandleSpendTapPointsFailed");
	}

	public void HandleAwardTapPointsSucceeded()
	{
		Debug.Log("C#: HandleAwardTapPointsSucceeded");
		tapPointsLabel = "Total TapPoints: " + TapjoyPlugin.QueryTapPoints();
	}

	public void HandleAwardTapPointsFailed()
	{
		Debug.Log("C#: HandleAwardTapPointsFailed");
	}

	public void HandleTapPointsEarned(int points)
	{
		Debug.Log("C#: CurrencyEarned: " + points);
		tapPointsLabel = "Currency Earned: " + points;
		TapjoyPlugin.ShowDefaultEarnedCurrencyAlert();
	}

	public void HandleGetFullScreenAdSucceeded()
	{
		Debug.Log("C#: HandleGetFullScreenAdSucceeded");
		TapjoyPlugin.ShowFullScreenAd();
	}

	public void HandleGetFullScreenAdFailed()
	{
		Debug.Log("C#: HandleGetFullScreenAdFailed");
	}

	public void HandleGetDisplayAdSucceeded()
	{
		Debug.Log("C#: HandleGetDisplayAdSucceeded");
		if (!viewIsShowing)
		{
			TapjoyPlugin.ShowDisplayAd();
		}
	}

	public void HandleGetDisplayAdFailed()
	{
		Debug.Log("C#: HandleGetDisplayAdFailed");
	}

	public void HandleVideoAdStarted()
	{
		Debug.Log("C#: HandleVideoAdStarted");
	}

	public void HandleVideoAdFailed()
	{
		Debug.Log("C#: HandleVideoAdFailed");
	}

	public void HandleVideoAdCompleted()
	{
		Debug.Log("C#: HandleVideoAdCompleted");
	}

	public void HandleViewOpened(TapjoyViewType viewType)
	{
		Debug.Log("C#: HandleViewOpened");
		viewIsShowing = true;
	}

	public void HandleViewClosed(TapjoyViewType viewType)
	{
		Debug.Log("C#: HandleViewClosed");
		viewIsShowing = false;
	}

	public void HandleShowOffersFailed()
	{
		Debug.Log("C#: HandleShowOffersFailed");
	}

	public void SendEventSucceeded(TapjoyEvent tapjoyEvent, bool contentIsAvailable)
	{
		Debug.Log("C#: SendEventSucceeded, contentIsAvailable: " + contentIsAvailable + " for event: " + tapjoyEvent.GetName());
		if (tapjoyEvent.GetName() == diectPlayEvent.GetName())
		{
			directPlayContent = contentIsAvailable;
		}
	}

	public void ContentIsReady(TapjoyEvent tapjoyEvent, int status)
	{
		Debug.Log("C#: ContentIsReady for event: " + tapjoyEvent.GetName() + " with status: " + status);
	}

	public void SendEventFailed(TapjoyEvent tapjoyEvent, string error)
	{
		Debug.Log("C#: SendEventFailed for event: " + tapjoyEvent.GetName() + " with error: " + error);
	}

	public void ContentDidAppear(TapjoyEvent tapjoyEvent)
	{
		Debug.Log("C#: ContentDidAppear for event: " + tapjoyEvent.GetName());
	}

	public void ContentDidDisappear(TapjoyEvent tapjoyEvent)
	{
		Debug.Log("C#: ContentDidDisappear for event: " + tapjoyEvent.GetName());
		if (tapjoyEvent.GetName() == diectPlayEvent.GetName())
		{
			diectPlayEvent = new TapjoyEvent("video_unit", this);
			diectPlayEvent.EnablePreload(preload: true);
			diectPlayEvent.Send();
			tapPointsLabel = "Loading next direct play event.";
		}
	}

	public void DidRequestAction(TapjoyEvent tapjoyEvent, TapjoyEventRequest request)
	{
		Debug.Log("C#: DidRequestAction type:" + request.type + ", identifier:" + request.identifier + ", quantity:" + request.quantity);
		request.EventRequestCompleted();
	}

	public void ResetTapPointsLabel()
	{
		tapPointsLabel = "Updating Tap Points...";
	}

	private void OnGUI()
	{
		if (viewIsShowing)
		{
			return;
		}
		GUIStyle gUIStyle = new GUIStyle();
		gUIStyle.alignment = TextAnchor.MiddleCenter;
		gUIStyle.normal.textColor = Color.white;
		gUIStyle.wordWrap = true;
		float num = Screen.width / 2;
		float num2 = 60f;
		float num3 = 300f;
		float height = 50f;
		float num4 = 20f;
		float num5 = 100f;
		if (Input.GetKeyDown(KeyCode.Escape))
		{
			Application.Quit();
		}
		GUI.Label(new Rect(num - 200f, num5, 400f, 25f), "Tapjoy Connect Sample App", gUIStyle);
		num5 += num4 + 10f;
		if (GUI.Button(new Rect(num - num3 / 2f, num5, num3, height), "Show Offers"))
		{
			shouldTransition = true;
			TapjoyPlugin.ShowOffers();
		}
		num5 += num2;
		if (GUI.Button(new Rect(num - num3 / 2f, num5, num3, height), "Get Display Ad"))
		{
			TapjoyPlugin.GetDisplayAd();
		}
		num5 += num2;
		if (GUI.Button(new Rect(num - num3 / 2f, num5, num3, height), "Hide Display Ad"))
		{
			TapjoyPlugin.HideDisplayAd();
		}
		num5 += num2;
		if (GUI.Button(new Rect(num - num3 / 2f, num5, num3, height), "Toggle Display Ad Auto-Refresh"))
		{
			autoRefresh = !autoRefresh;
			TapjoyPlugin.EnableDisplayAdAutoRefresh(autoRefresh);
		}
		num5 += num2;
		if (GUI.Button(new Rect(num - num3 / 2f, num5, num3, height), "Show Direct Play Video Ad"))
		{
			if (directPlayContent)
			{
				if (diectPlayEvent.IsContentReady())
				{
					shouldTransition = true;
					diectPlayEvent.Show();
				}
				else
				{
					tapPointsLabel = "Direct play video not ready to show.";
				}
			}
			else
			{
				tapPointsLabel = "No direct play video to show.";
			}
		}
		num5 += num2;
		if (GUI.Button(new Rect(num - num3 / 2f, num5, num3, height), "Get Tap Points"))
		{
			TapjoyPlugin.GetTapPoints();
			ResetTapPointsLabel();
		}
		num5 += num2;
		if (GUI.Button(new Rect(num - num3 / 2f, num5, num3, height), "Spend Tap Points"))
		{
			TapjoyPlugin.SpendTapPoints(10);
			ResetTapPointsLabel();
		}
		num5 += num2;
		if (GUI.Button(new Rect(num - num3 / 2f, num5, num3, height), "Award Tap Points"))
		{
			TapjoyPlugin.AwardTapPoints(10);
			ResetTapPointsLabel();
		}
		num5 += num2;
		if (GUI.Button(new Rect(num - num3 / 2f, num5, num3, height), "Send Event"))
		{
			sampleEvent = new TapjoyEvent("test_unit", this);
			if (sampleEvent != null)
			{
				sampleEvent.EnableAutoPresent(autoPresent: true);
				shouldTransition = true;
				sampleEvent.Send();
			}
		}
		num5 += num4;
		GUI.Label(new Rect(num - 200f, num5, 400f, 150f), tapPointsLabel, gUIStyle);
	}
}
