using System;
using System.Collections;
using System.Collections.Generic;
using GameAnalyticsSDK;
using MiniJSON;
using UnityEngine;

public class AdsModel : MonoBehaviour
{
	public delegate void NewDailyFreebiesUpdatedDelegate();

	private static AdsModel sharedInstance;

	private bool isVungleInit;

	private bool userActivatedRewardAd;

	private bool userActivatedNonRewardAd;

	private DateTime lastAdsShownTime;

	private float bossDeathAdChance;

	private string vungleRewardedVideoID = string.Empty;

	private string vungleNonRewardedVideoID = string.Empty;

	private VideoRewardType rewardAfterVideo;

	private Dictionary<string, int> gameHiveAdsDoneCount = new Dictionary<string, int>();

	public GameObject TapjoyComPrefab;

	private DateTime lastDailyFreebiesSyncTime;

	public int dailyCheckOutGamesCount;

	public int dailyScratchCardCount;

	public int dailyInstantBattleCount;

	private int sessionKillToShowAds;

	private int sessionKillCount;

	public int lastIGFRShownKillCount;

	private bool isFlurryVideoFetched;

	private bool isTapjoyVideoFetched;

	public static NewDailyFreebiesUpdatedDelegate newDailyFreebiesUpdatedDelegate;

	private bool needToCheckNotificationOnMenuClosed;

	public Action VideoWatchedDelegate;

	public Action VideoFailedDelegate;

	private float bossDeathShowAdsPercentage = 0.3f;

	private float bossDeathShowAdsChanceForVeryCheap = 0.5f;

	private float bossDeathAdsChanceIncrement = 0.08f;

	public static AdsModel instance => sharedInstance;

	private void Awake()
	{
		sharedInstance = this;
		HUD.mainMenuStateChangedDelegate = (HUD.MainMenuStateChangedDelegate)Delegate.Combine(HUD.mainMenuStateChangedDelegate, new HUD.MainMenuStateChangedDelegate(MainMenuStateChangedHandler));
		sessionKillToShowAds = UnityEngine.Random.Range(2, 5);
		GameAnalytics.Initialize();
	}

	private void OnDestroy()
	{
		BossScript.bossDeathDelegate = (BossScript.BossDeathDelegate)Delegate.Remove(BossScript.bossDeathDelegate, new BossScript.BossDeathDelegate(BossKilledHandler));
		HUD.mainMenuStateChangedDelegate = (HUD.MainMenuStateChangedDelegate)Delegate.Remove(HUD.mainMenuStateChangedDelegate, new HUD.MainMenuStateChangedDelegate(MainMenuStateChangedHandler));
	}

	private void Start()
	{
		BossScript.bossDeathDelegate = (BossScript.BossDeathDelegate)Delegate.Combine(BossScript.bossDeathDelegate, new BossScript.BossDeathDelegate(BossKilledHandler));
		lastAdsShownTime = DateTime.MinValue;
		bossDeathAdChance = bossDeathShowAdsPercentage;
		InitVungle();
		StartCoroutine(AdsModelLoop());
		PlayerModel.playerSyncedDelegate = (PlayerModel.PlayerSyncedDelegate)Delegate.Combine(PlayerModel.playerSyncedDelegate, new PlayerModel.PlayerSyncedDelegate(PlayerSyncedHandler));
	}

	private void OnApplicationPause(bool pauseStatus)
	{
		if (pauseStatus)
		{
			Vungle.onPause();
		}
		else
		{
			Vungle.onResume();
		}
	}

	private void InitVungle()
	{
		string empty = string.Empty;
		string empty2 = string.Empty;
		if (GameModel.isRatedR)
		{
			empty2 = "5b3fe8f3f3ff661c61ab8e87";
			vungleRewardedVideoID = "REWARDED-6955634";
			vungleNonRewardedVideoID = "NONREWARDED-8260215";
		}
		else
		{
			empty2 = "5b3fe7c8a815851c4e3c14ee";
			vungleRewardedVideoID = "REWARDED-8057664";
			vungleNonRewardedVideoID = "NONREWARDED-1038536";
		}
		empty = empty2;
		Dictionary<string, bool> dictionary = new Dictionary<string, bool>();
		dictionary.Add(vungleNonRewardedVideoID, value: false);
		dictionary.Add(vungleRewardedVideoID, value: false);
		Dictionary<string, bool> dictionary2 = dictionary;
		string[] array = new string[dictionary2.Keys.Count];
		dictionary2.Keys.CopyTo(array, 0);
		Vungle.init(empty, array);
		Vungle.onInitializeEvent += delegate
		{
			isVungleInit = true;
			Vungle.updateConsentStatus(Vungle.Consent.Accepted);
		};
		Vungle.adPlayableEvent += delegate(string placementID, bool adPlayable)
		{
			OnVungleVideoLoaded(placementID, adPlayable);
		};
		Vungle.onAdStartedEvent += delegate
		{
		};
		Vungle.onAdFinishedEvent += delegate(string placementID, AdFinishedEventArgs args)
		{
			OnVungleVideoFinished(placementID, args);
		};
	}

	private void BossKilledHandler(bool iIsDramaticKill, WeaponID iWeaponID, BodyPart iBodyPart, bool iHadCrown)
	{
		if (!iIsDramaticKill)
		{
			Invoke("BossKilledHandlerHelper", 2f);
		}
	}

	private void BossKilledHandlerHelper()
	{
		ServerVars serverVars = GameModel.instance.serverVars;
		PlayerInfo playerInfo = GameModel.instance.playerModel.playerInfo;
		if (playerInfo.IsAVeryCheapPlayer())
		{
			if (UnityEngine.Random.value < bossDeathShowAdsChanceForVeryCheap)
			{
				lastAdsShownTime = DateTime.UtcNow;
				ShowNonRewardedVideo();
			}
		}
		else if (playerInfo.IsACheapPlayer() && (DateTime.UtcNow - lastAdsShownTime).TotalMinutes >= 1.2000000476837158)
		{
			if (UnityEngine.Random.value < bossDeathAdChance)
			{
				lastAdsShownTime = DateTime.UtcNow;
				ShowNonRewardedVideo();
				bossDeathAdChance = bossDeathShowAdsPercentage;
			}
			else
			{
				bossDeathAdChance += bossDeathAdsChanceIncrement;
			}
		}
	}

	private void OnVungleVideoLoaded(string placementID, bool adPlayable)
	{
		if (placementID == vungleNonRewardedVideoID && adPlayable && userActivatedNonRewardAd)
		{
			ShowNonRewardedVideo();
		}
		else if (placementID == vungleRewardedVideoID && adPlayable && userActivatedRewardAd)
		{
			ShowRewardedVideo(rewardAfterVideo);
		}
	}

	private void ShowNonRewardedVideo()
	{
		if (isVungleInit)
		{
			userActivatedNonRewardAd = true;
			if (!Vungle.isAdvertAvailable(vungleNonRewardedVideoID))
			{
				Vungle.loadAd(vungleNonRewardedVideoID);
				return;
			}
			Dictionary<string, object> dictionary = new Dictionary<string, object>();
			dictionary["orientation"] = true;
			Vungle.playAd(dictionary, vungleNonRewardedVideoID);
			userActivatedNonRewardAd = false;
		}
	}

	private void ShowRewardedVideo(VideoRewardType rewardType)
	{
		if (isVungleInit)
		{
			userActivatedRewardAd = true;
			Debug.LogError("C");
			rewardAfterVideo = rewardType;
			if (!Vungle.isAdvertAvailable(vungleRewardedVideoID))
			{
				StartCoroutine(DoScreenBlocker());
				Vungle.loadAd(vungleRewardedVideoID);
				return;
			}
			Dictionary<string, object> dictionary = new Dictionary<string, object>();
			dictionary["orientation"] = true;
			Vungle.playAd(dictionary, vungleRewardedVideoID);
			userActivatedRewardAd = false;
		}
	}

	private void OnVungleVideoFinished(string placementID, AdFinishedEventArgs args)
	{
		if (placementID == vungleRewardedVideoID)
		{
			userActivatedRewardAd = false;
			if (args.IsCompletedView)
			{
				if (rewardAfterVideo == VideoRewardType.Coins)
				{
					ShowCoinRewardPanel(GameModel.instance.serverVars.freeCoinTaskRewardAmount, IncomeType.Ads);
				}
				else if (rewardAfterVideo == VideoRewardType.Diamonds)
				{
					ShowDiamondRewardPanel(GameModel.instance.serverVars.diamondsPerVideo * 2, IncomeType.Ads);
				}
			}
		}
		else if (placementID == vungleNonRewardedVideoID)
		{
			userActivatedNonRewardAd = false;
		}
		if (!Vungle.isAdvertAvailable(placementID))
		{
			Vungle.loadAd(placementID);
		}
	}

	public void ShowDiamondRewardPanel(float iDiamonds, IncomeType iIncomeType)
	{
		ShowDiamondRewardPanel(iDiamonds, Localization.GetLocalizedString(1), Localization.GetLocalizedString(2) + iDiamonds + " " + Localization.GetDiamondString(iDiamonds) + Localization.GetLocalizedString(3), iIncomeType);
	}

	public void ShowDiamondRewardPanel(float iDiamonds, string iTitle, string iDescription, IncomeType iIncomeType)
	{
		if (iIncomeType == IncomeType.IAP)
		{
			GameModel.instance.AddDiamonds(iDiamonds + (float)GHConst.DEFAULT_DIAMONDS_ON_GROUND, GHConst.DEFAULT_DIAMONDS_ON_GROUND, iIncomeType);
		}
		else
		{
			GameModel.instance.AddDiamonds(iDiamonds, 0f, iIncomeType);
		}
		GameModel.instance.SaveGame();
		HUD.instance.panelModel.CreateAlertPanel(DiamondRewardPanelOkAction, DiamondRewardPanelOkAction, iTitle, iDescription);
	}

	private void DiamondRewardPanelOkAction(PanelScript iPanelScript)
	{
		UnityEngine.Object.Destroy(iPanelScript.gameObject);
	}

	public void ShowCoinRewardPanel(float iCoins, IncomeType iIncomeType)
	{
		ShowCoinRewardPanel(iCoins, Localization.GetLocalizedString(1), Localization.GetLocalizedString(2) + iCoins + " " + Localization.GetCoinString(iCoins) + Localization.GetLocalizedString(3), iIncomeType);
	}

	public void ShowCoinRewardPanel(float iCoins, string iTitle, string iDescription, IncomeType iIncomeType)
	{
		if (iIncomeType == IncomeType.IAP)
		{
			GameModel.instance.AddCoins(iCoins + (float)GHConst.DEFAULT_COINS_ON_GROUND, GHConst.DEFAULT_COINS_ON_GROUND, iIncomeType);
		}
		else
		{
			GameModel.instance.AddCoins(iCoins, GHConst.DEFAULT_COINS_ON_GROUND, iIncomeType);
		}
		GameModel.instance.SaveGame();
		HUD.instance.panelModel.CreateAlertPanel(CoinRewardPanelOkAction, CoinRewardPanelOkAction, iTitle, iDescription);
	}

	private void CoinRewardPanelOkAction(PanelScript iPanelScript)
	{
		UnityEngine.Object.Destroy(iPanelScript.gameObject);
	}

	private IEnumerator DoScreenBlocker()
	{
		yield return new WaitForSeconds(4f);
	}

	public void FreeDiamondButtonAction()
	{
		ShowRewardedVideo(VideoRewardType.Diamonds);
	}

	public void FreeCoinButtonAction()
	{
		ShowNonRewardedVideo();
	}

	private IEnumerator AdsModelLoop()
	{
		while (true)
		{
			yield return new WaitForSeconds(3f);
			if (GameModel.instance.isConnectedToGHServer)
			{
				UpdateDailyFreebieCounts(iForced: false);
			}
		}
	}

	public void Initialize(string iJSONString)
	{
		if (iJSONString == null || iJSONString.Length <= 0)
		{
			return;
		}
		Dictionary<string, object> dictionary = Json.Deserialize(iJSONString) as Dictionary<string, object>;
		gameHiveAdsDoneCount.Clear();
		if (dictionary.ContainsKey("gameHiveAdsDoneCount"))
		{
			Dictionary<string, object> dictionary2 = dictionary["gameHiveAdsDoneCount"] as Dictionary<string, object>;
			foreach (string key in dictionary2.Keys)
			{
				gameHiveAdsDoneCount[key] = int.Parse(dictionary2[key].ToString());
			}
		}
		SetDailyFreebieCountByServer("check_out_games", GHTool.GetIntFromDict("dailyCheckOutGamesCount", dictionary));
		SetDailyFreebieCountByServer("free_scratch_card", GHTool.GetIntFromDict("dailyScratchCardCount", dictionary));
		SetDailyFreebieCountByServer("instant_battle", GHTool.GetIntFromDict("dailyInstantBattleCount", dictionary));
		lastDailyFreebiesSyncTime = GHTool.GetDateTimeFromDict("lastDailyFreebiesSyncTime", dictionary);
	}

	private void UpdateFlurryUserCookie()
	{
		Dictionary<string, string> dictionary = new Dictionary<string, string>();
		string deviceID = GameModel.instance.playerModel.playerInfo.deviceID;
		if (deviceID != null && deviceID.Length > 2)
		{
			dictionary["advertising_id"] = deviceID;
		}
	}

	public void NewGameInstalled()
	{
	}

	public string GetJSONString()
	{
		Dictionary<string, object> dictionary = new Dictionary<string, object>();
		dictionary["gameHiveAdsDoneCount"] = gameHiveAdsDoneCount;
		dictionary["dailyCheckOutGamesCount"] = dailyCheckOutGamesCount;
		dictionary["dailyScratchCardCount"] = dailyScratchCardCount;
		dictionary["dailyInstantBattleCount"] = dailyInstantBattleCount;
		dictionary["lastDailyFreebiesSyncTime"] = lastDailyFreebiesSyncTime;
		return Json.Serialize(dictionary);
	}

	public void DoNextFreeCoinAds()
	{
		bool flag = false;
		if (!flag && GameHiveAdsDoneCount("like_facebook") < 1)
		{
			ShowGameHiveAds("like_facebook");
			flag = true;
		}
		if (!flag && GameHiveAdsDoneCount("follow_twitter") < 1)
		{
			ShowGameHiveAds("follow_twitter");
			flag = true;
		}
		if (!flag)
		{
			LoadingModel.instance.ShowBusySpinForDuration(1f);
			flag = true;
			instance.ShowRewardedVideo(VideoRewardType.Coins);
		}
	}

	public int GameHiveAdsDoneCount(string iGameHiveRewardType)
	{
		if (gameHiveAdsDoneCount.ContainsKey(iGameHiveRewardType))
		{
			return gameHiveAdsDoneCount[iGameHiveRewardType];
		}
		return 0;
	}

	public void SetDailyFreebieCountByServer(string iGameHiveRewradType, int iNewCount)
	{
		switch (iGameHiveRewradType)
		{
		case "check_out_games":
			dailyCheckOutGamesCount = iNewCount;
			break;
		case "instant_battle":
			dailyInstantBattleCount = iNewCount;
			break;
		case "free_scratch_card":
			dailyScratchCardCount = iNewCount;
			break;
		}
	}

	public void ShowGameHiveAds(string iGameHiveRewardType)
	{
		switch (iGameHiveRewardType)
		{
		case "like_facebook":
		{
			string iTitle2 = "FACEBOOK";
			string text2 = Localization.GetLocalizedString(4) + GameModel.instance.serverVars.freeCoinTaskRewardAmount + " " + Localization.GetLocalizedString(7) + "?";
			if (GameModel.isAmazonAppStore)
			{
				text2 = ((GameModel.language != 0) ? (Localization.GetLocalizedString(4) + GameModel.instance.serverVars.freeCoinTaskRewardAmount + " " + Localization.GetLocalizedString(7) + "?") : ("Visit us on Facebook for " + GameModel.instance.serverVars.freeCoinTaskRewardAmount + " coins?"));
			}
			PanelScript panelScript2 = HUD.instance.panelModel.CreateAlertPanel(GameHiveAdsAcceptedHandler, GameHiveAdsRejectedHandler, iTitle2, text2);
			panelScript2.parameter1 = iGameHiveRewardType;
			panelScript2.parameter2 = GetAdsURL(iGameHiveRewardType);
			panelScript2.SetDescription(string.Empty);
			panelScript2.SetYesButtonText(string.Empty);
			FontModel fontModel2 = GameModel.instance.fontModel;
			fontModel2.SetAlertPanelDescriptionFont(panelScript2.description);
			fontModel2.SetAlertPanelOkayFont(panelScript2.yesButtonText);
			panelScript2.SetDescription(text2);
			panelScript2.SetYesButtonText(Localization.GetLocalizedString(91));
			break;
		}
		case "rate_game":
		{
			string localizedString = Localization.GetLocalizedString(26);
			string localizedString2 = Localization.GetLocalizedString(27);
			PanelScript panelScript3 = HUD.instance.panelModel.CreateAlertPanel(GameHiveAdsAcceptedHandler, GameHiveAdsRejectedHandler, localizedString, localizedString2);
			panelScript3.parameter1 = iGameHiveRewardType;
			panelScript3.parameter2 = GetAdsURL(iGameHiveRewardType);
			GameModel.instance.playerModel.playerInfo.ratePromtCountLeft--;
			panelScript3.SetTitle(string.Empty);
			panelScript3.SetDescription(string.Empty);
			panelScript3.SetYesButtonText(string.Empty);
			FontModel fontModel3 = GameModel.instance.fontModel;
			fontModel3.SetAlertPanelTitleFont(panelScript3.title);
			fontModel3.SetAlertPanelDescriptionFont(panelScript3.description);
			fontModel3.SetAlertPanelOkayFont(panelScript3.yesButtonText);
			panelScript3.SetTitle(Localization.GetLocalizedString(26));
			panelScript3.SetDescription(Localization.GetLocalizedString(27));
			panelScript3.SetYesButtonText(Localization.GetLocalizedString(91));
			break;
		}
		case "follow_twitter":
		{
			string iTitle = "Twitter";
			string text = Localization.GetLocalizedString(Localization.GetLocalizedString(5) + GameModel.instance.serverVars.freeCoinTaskRewardAmount + " " + Localization.GetLocalizedString(7) + "?");
			if (GameModel.isAmazonAppStore)
			{
				text = ((GameModel.language != 0) ? Localization.GetLocalizedString(Localization.GetLocalizedString(5) + GameModel.instance.serverVars.freeCoinTaskRewardAmount + " " + Localization.GetLocalizedString(7) + "?") : ("Check out our Twitter page for " + GameModel.instance.serverVars.freeCoinTaskRewardAmount + " coins?"));
			}
			PanelScript panelScript = HUD.instance.panelModel.CreateAlertPanel(GameHiveAdsAcceptedHandler, GameHiveAdsRejectedHandler, iTitle, text);
			panelScript.parameter1 = iGameHiveRewardType;
			panelScript.parameter2 = GetAdsURL(iGameHiveRewardType);
			panelScript.SetDescription(string.Empty);
			panelScript.SetYesButtonText(string.Empty);
			FontModel fontModel = GameModel.instance.fontModel;
			fontModel.SetAlertPanelDescriptionFont(panelScript.description);
			fontModel.SetAlertPanelOkayFont(panelScript.yesButtonText);
			panelScript.SetDescription(text);
			panelScript.SetYesButtonText(Localization.GetLocalizedString(91));
			break;
		}
		}
	}

	public void IncrementGameHiveAdsDoneCount(string iGameHiveRewardType)
	{
		if (gameHiveAdsDoneCount.ContainsKey(iGameHiveRewardType))
		{
			gameHiveAdsDoneCount[iGameHiveRewardType]++;
		}
		else
		{
			gameHiveAdsDoneCount[iGameHiveRewardType] = 1;
		}
	}

	public void ResetRateGameCount()
	{
		if (gameHiveAdsDoneCount.ContainsKey("rate_game"))
		{
			gameHiveAdsDoneCount["rate_game"] = 0;
		}
		GameModel.instance.playerModel.playerInfo.ratePromtCountLeft = 3;
	}

	public void ShowFacebookPage()
	{
		Application.OpenURL(GetAdsURL("like_facebook"));
	}

	public void ShowGameHiveWebsite()
	{
		string url = "http://www.facebook.com/324768127571388";
		Application.OpenURL(url);
	}

	private string GetAdsURL(string iGameHiveRewardType)
	{
		string result = string.Empty;
		switch (iGameHiveRewardType)
		{
		case "like_facebook":
			result = "http://www.facebook.com/324768127571388";
			break;
		case "rate_game":
			result = GetRateGameURL();
			break;
		case "follow_twitter":
			result = "https://twitter.com/gamehive";
			break;
		}
		return result;
	}

	private void GameHiveAdsAcceptedHandler(PanelScript iPanelScript)
	{
		string text = iPanelScript.parameter1.ToString();
		string url = iPanelScript.parameter2.ToString();
		IncrementGameHiveAdsDoneCount(text);
		Application.OpenURL(url);
		if (text != "rate_game")
		{
			StartCoroutine(RewardPlayerGameHiveAdsSoon(text));
		}
	}

	private IEnumerator RewardPlayerGameHiveAdsSoon(string iAdsType)
	{
		yield return new WaitForSeconds(2f);
		RewardPlayer(iAdsType, GameModel.instance.serverVars.freeCoinTaskRewardAmount, 0f);
	}

	public void RewardPlayer(string iGameHiveRewardType, float iCoinAmount, float iDiamondsAmount)
	{
		if (!(iCoinAmount <= 0f) || !(iDiamondsAmount <= 0f))
		{
			SoundManager.instance.PlaySound(SoundEnum.soundPurchase);
			string localizedString = Localization.GetLocalizedString(168);
			string empty = string.Empty;
			empty = ((iGameHiveRewardType == "tapjoy") ? ((!(iCoinAmount > 0f) || !(iDiamondsAmount <= 0f)) ? Localization.GetLocalizedString(24) : Localization.GetLocalizedString(18)) : ((!(iGameHiveRewardType == "check_out_games")) ? Localization.GetLocalizedString(24) : Localization.GetLocalizedString(18)));
			if (iCoinAmount > 0f)
			{
				string text = empty;
				empty = text + iCoinAmount + " " + Localization.GetCoinString(iCoinAmount);
				empty = ((!(iDiamondsAmount > 0f)) ? (empty + "!") : (empty + " & "));
			}
			if (iDiamondsAmount > 0f)
			{
				string text = empty;
				empty = text + iDiamondsAmount + " " + Localization.GetDiamondString(iDiamondsAmount) + "!";
			}
			PanelScript panelScript = HUD.instance.panelModel.CreateAlertPanel(localizedString, empty);
			if (iDiamondsAmount > 0f)
			{
				GameModel.instance.playerModel.AddDiamonds(iDiamondsAmount, 5f, IncomeType.Ads);
			}
			if (iCoinAmount > 0f)
			{
				GameModel.instance.playerModel.AddCoins(iCoinAmount, 10f, IncomeType.Ads);
			}
			panelScript.SetTitle(string.Empty);
			panelScript.SetDescription(string.Empty);
			panelScript.SetYesButtonText(string.Empty);
			FontModel fontModel = GameModel.instance.fontModel;
			fontModel.SetAlertPanelTitleFont(panelScript.title);
			fontModel.SetAlertPanelDescriptionFont(panelScript.description);
			fontModel.SetAlertPanelOkayFont(panelScript.yesButtonText);
			panelScript.SetTitle(localizedString);
			panelScript.SetDescription(empty);
			panelScript.SetYesButtonText(Localization.GetLocalizedString(91));
		}
	}

	public bool HasFreeScratchCard()
	{
		if (instance.dailyScratchCardCount > 0 && GameModel.instance.isConnectedToGHServer && GameModel.instance.playerModel.playerInfoSynced)
		{
			return true;
		}
		return false;
	}

	public void RequestReward(string iGameHiveRewardType)
	{
		WebModel.instance.RequestReward(iGameHiveRewardType, RequestRewardSuccessfulHander, RequestRewardFailedfulHander, iGameHiveRewardType);
	}

	private void RequestRewardSuccessfulHander(Dictionary<string, object> iResult, object iSenderID)
	{
		Debug.Log("GH: RequestRewardSuccessfulHander:" + Json.Serialize(iResult));
		string text = iSenderID.ToString();
		int intFromDict = GHTool.GetIntFromDict("remaining", iResult);
		SetDailyFreebieCountByServer(text, intFromDict);
		if (text == "check_out_games")
		{
			RewardPlayer(text, GameModel.instance.serverVars.checkOutGameClickRewardAmount, 0f);
		}
	}

	private void RequestRewardFailedfulHander(string iErrorCode, string iErrorMessage, Dictionary<string, object> iResult, object iSenderID)
	{
		Debug.Log("GH: RequestRewardFailedfulHander(" + iErrorCode + ")" + iErrorMessage);
		if (iErrorCode == "403")
		{
			string iGameHiveRewradType = iSenderID.ToString();
			SetDailyFreebieCountByServer(iGameHiveRewradType, 0);
		}
		if (iSenderID.ToString() == "check_out_games")
		{
			PanelScript panelScript = HUD.instance.panelModel.CreateAlertPanel(string.Empty, string.Empty);
			FontModel fontModel = GameModel.instance.fontModel;
			fontModel.SetAlertPanelTitleFont(panelScript.title);
			fontModel.SetAlertPanelDescriptionFont(panelScript.description);
			fontModel.SetAlertPanelOkayFont(panelScript.yesButtonText);
			panelScript.SetTitle(Localization.GetLocalizedString(15));
			panelScript.SetDescription(Localization.GetLocalizedString(200));
			panelScript.SetYesButtonText(Localization.GetLocalizedString(91));
		}
	}

	private IEnumerator ShowGameHiveAdsAcceptedPanelSoon(bool iIsDiamonds, float iCount, string iTitle, string iDescription, float iDuration)
	{
		yield return new WaitForSeconds(iDuration);
		HUD.instance.panelModel.CreateAlertPanel(iTitle, iDescription);
	}

	private void GameHiveAdsAcceptedClosePanelHandler(bool iIsDiamonds, float iCount)
	{
		if (!iIsDiamonds)
		{
		}
	}

	private void GameHiveAdsAcceptedFailedHandler(string iErrorCode, string iErrorMessage, Dictionary<string, object> iResult, object iSenderID)
	{
		Debug.Log("GH:GameHiveAdsAcceptedFailedHandler(" + iErrorCode + ")" + iErrorMessage);
	}

	private void GameHiveAdsRejectedHandler(PanelScript iPanelScript)
	{
		Debug.Log(string.Concat(iPanelScript.parameter1, " rejected!"));
	}

	public void CheckAndShowInGameFreeReward()
	{
		PlayerInfo playerInfo = GameModel.instance.playerModel.playerInfo;
		if (playerInfo.IsACheapPlayer())
		{
			bool flag = false;
			if (GameModel.instance.serverVars.canShowBossDeathVideo && sessionKillCount - lastIGFRShownKillCount >= playerInfo.inGameFreeRewardIgnoreCount && (isFlurryVideoFetched || (GameModel.instance.serverVars.canDoTapjoyDirectPlay && isTapjoyVideoFetched)))
			{
				flag = true;
			}
			if (flag)
			{
				lastIGFRShownKillCount = sessionKillCount;
				HUD.instance.ShowFreeCoinButton();
			}
		}
	}

	public void IgnoreInGameFreeReward()
	{
		GameModel.instance.playerModel.playerInfo.inGameFreeRewardIgnoreCount++;
	}

	public void UpdateDailyFreebieCounts(bool iForced)
	{
		bool flag = iForced;
		if (!flag && lastDailyFreebiesSyncTime.Day != GameModel.instance.GetCurrentLocalDateTime().Day && GameModel.instance.GetCurrentLocalDateTime().TimeOfDay > TimeSpan.FromMinutes(1.0))
		{
			flag = true;
		}
		if (flag && GameModel.instance.playerModel.playerInfoSynced)
		{
			WebModel.instance.UpdateDailyFreebieCounts(UpdateDailyFreebieCountsSuccessfulHander, UpdateDailyFreebieCountsFailedfulHander, null);
		}
	}

	private void UpdateDailyFreebieCountsSuccessfulHander(Dictionary<string, object> iResult, object iSenderID)
	{
		if (GameModel.isTestMode)
		{
			Debug.Log("GH: UpdateDailyFreebieCountsSuccessfulHander:" + Json.Serialize(iResult));
		}
		dailyCheckOutGamesCount = GHTool.GetIntFromDict("check_out_games", iResult);
		dailyScratchCardCount = GHTool.GetIntFromDict("free_scratch_card", iResult);
		dailyInstantBattleCount = GHTool.GetIntFromDict("instant_battle", iResult);
		if (lastDailyFreebiesSyncTime.Day != GameModel.instance.GetCurrentLocalDateTime().Day && newDailyFreebiesUpdatedDelegate != null)
		{
			newDailyFreebiesUpdatedDelegate();
		}
		lastDailyFreebiesSyncTime = GameModel.instance.GetCurrentLocalDateTime();
	}

	private void UpdateDailyFreebieCountsFailedfulHander(string iErrorCode, string iErrorMessage, Dictionary<string, object> iResult, object iSenderID)
	{
		Debug.LogError("GH: UpdateDailyFreebieCountsFailedfulHander(" + iErrorCode + ")" + iErrorMessage);
	}

	public string GetAndroidPubKey()
	{
		return string.Empty;
	}

	public string GetAndroidAppID()
	{
		if (GameModel.isRatedR)
		{
			return "com.gamehivecorp.beattheboss3r";
		}
		return "com.gamehivecorp.beattheboss3";
	}

	public string GetAppleID()
	{
		if (GameModel.isRatedR)
		{
			return "735752897";
		}
		return "735747885";
	}

	public void OpenMoreGamesLink()
	{
		string url = string.Empty;
		if (GameModel.deviceType == DeviceType.iOS)
		{
			url = "itms://itunes.com/apps/gamehivecorp";
		}
		else if (GameModel.deviceType == DeviceType.android)
		{
			url = (GameModel.isAmazonAppStore ? "amzn://apps/android?s=gamehivecorp" : "market://search?q=gamehivecorp");
		}
		Application.OpenURL(url);
	}

	public string GetRateGameURL()
	{
		string result = string.Empty;
		if (GameModel.deviceType == DeviceType.iOS)
		{
			string appleID = GetAppleID();
			result = "itms-apps://itunes.apple.com/WebObjects/MZStore.woa/wa/viewContentsUserReviews?id=" + appleID + "&pageNumber=0&sortOrdering=1&type=Purple+Software&mt=8";
		}
		else if (GameModel.deviceType == DeviceType.android)
		{
			string androidAppID = GetAndroidAppID();
			result = (GameModel.isAmazonAppStore ? ("amzn://apps/android?p=" + androidAppID) : ("market://details?id=" + androidAppID));
		}
		return result;
	}

	public void OpenAppInAppStore()
	{
		string empty = string.Empty;
		string androidAppID = GetAndroidAppID();
		empty = "market://details?id=" + androidAppID;
		Application.OpenURL(empty);
	}

	private void PlayerSyncedHandler(bool iFirstTimeSynced)
	{
		UpdateDailyFreebieCounts(iForced: true);
	}

	private void MainMenuStateChangedHandler(bool iIsMainMenuOpen)
	{
		if (needToCheckNotificationOnMenuClosed)
		{
			Debug.Log("GH: Checking Ads Rewards...");
			needToCheckNotificationOnMenuClosed = false;
			StartCoroutine(CheckNotificationSoon());
		}
	}

	private IEnumerator CheckNotificationSoon()
	{
		yield return new WaitForSeconds(3f);
		NotificationModel.instance.GetUnreadNotifications();
	}
}
