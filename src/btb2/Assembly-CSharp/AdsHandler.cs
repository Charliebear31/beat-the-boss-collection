using System;
using System.Collections;
using System.Collections.Generic;
using MiniJSON;
using UnityEngine;

public class AdsHandler : MonoBehaviour
{
	private bool noMoreCheckOutGamesMessageShown;

	private static bool enableKiipForAndroid;

	public int checkFlurryCount;

	public bool isFlurryVideoFetched;

	public int lastIGFRShownKillCount;

	private int sessionKillToShowAds;

	private bool rateTheGamePromptedInThisSession;

	public bool needToCheckTapjoy;

	private bool isQueryingTapjoy;

	private bool queryingTapPoints;

	private int tapjoyRewardAmount;

	private bool tapjoyInitialized;

	private bool canShowHackerAds = true;

	public GameObject AnnouncementGO;

	public GameObject AnnouncementAdsGO;

	public GameObject UpdateAnnouncementGO;

	public GameObject BossDeathGO;

	public GameObject FreeCoinGO;

	public GameObject MoreGamesGO;

	private DateTime freeCoinTaskStartTime;

	private bool tapjoyComShown;

	private bool rankUpPanleShowing;

	private void Start()
	{
		checkFlurryCount = 0;
		sessionKillToShowAds = UnityEngine.Random.Range(2, 5);
		if (GameModel.instance.serverVars.enableTapjoy)
		{
			InitTapjoy();
		}
		if (GameModel.instance.serverVars.enableChartboost)
		{
			InitChartboost();
		}
		Debug.Log("=== Init AppLovin ===");
		AppLovin.InitializeSdk();
		StartCoroutine(AdsLoop(4f));
		StartCoroutine(CheckBattleRunAd());
	}

	private void Update()
	{
	}

	private void OnEnable()
	{
		if (enableKiipForAndroid || GameModel.IsIPhone())
		{
			Kiip.sessionFailedToStartEvent += sessionFailedToStartEvent;
			Kiip.sessionStartedEvent += sessionStartedEvent;
			Kiip.onSaveMomentFailedEvent += onSaveMomentFailedEvent;
			Kiip.onSaveMomentFinishedEvent += onSaveMomentFinishedEvent;
			Kiip.onContentEvent += onContentEvent;
			Kiip.onShowNotificationEvent += onShowNotificationEvent;
			Kiip.onClickNotificationEvent += onClickNotificationEvent;
			Kiip.onDismissNotificationEvent += onDismissNotificationEvent;
			Kiip.onShowModalEvent += onShowModalEvent;
			Kiip.onDismissModalEvent += onDismissModalEvent;
			Kiip.onShowPoptartEvent += onShowPoptartEvent;
			Kiip.onDismissPoptartEvent += onDismissPoptartEvent;
		}
		Chartboost.didFinishInterstitialEvent += ChartBoostDidFinishInterstitialEvent;
		FlurryAndroidManager.adAvailableForSpaceEvent += adAvailableForSpaceEvent;
		FlurryAndroidManager.adNotAvailableForSpaceEvent += adNotAvailableForSpaceEvent;
	}

	private void OnDisable()
	{
		if (enableKiipForAndroid || GameModel.IsIPhone())
		{
			Kiip.sessionFailedToStartEvent -= sessionFailedToStartEvent;
			Kiip.sessionStartedEvent -= sessionStartedEvent;
			Kiip.onSaveMomentFailedEvent -= onSaveMomentFailedEvent;
			Kiip.onSaveMomentFinishedEvent -= onSaveMomentFinishedEvent;
			Kiip.onContentEvent -= onContentEvent;
			Kiip.onShowNotificationEvent -= onShowNotificationEvent;
			Kiip.onClickNotificationEvent -= onClickNotificationEvent;
			Kiip.onDismissNotificationEvent -= onDismissNotificationEvent;
			Kiip.onShowModalEvent -= onShowModalEvent;
			Kiip.onDismissModalEvent -= onDismissModalEvent;
			Kiip.onShowPoptartEvent -= onShowPoptartEvent;
			Kiip.onDismissPoptartEvent -= onDismissPoptartEvent;
		}
		Chartboost.didFinishInterstitialEvent -= ChartBoostDidFinishInterstitialEvent;
		FlurryAndroidManager.adAvailableForSpaceEvent -= adAvailableForSpaceEvent;
		FlurryAndroidManager.adNotAvailableForSpaceEvent -= adNotAvailableForSpaceEvent;
	}

	public void DoHackerAds()
	{
		if (canShowHackerAds && GameModel.instance.playerInfo != null && GameModel.instance.playerInfo.IsHacker())
		{
			MonoBehaviour.print("GH: showing ads because player's a hacker");
			canShowHackerAds = false;
			StopCoroutine("CanShowHackerAdsSoon");
			StartCoroutine("CanShowHackerAdsSoon");
			ServerVars serverVars = GameModel.instance.serverVars;
			float value = UnityEngine.Random.value;
			if (value < serverVars.bossDeathAdsChartboostPercentage)
			{
				ShowChartboostAds(ChartboostPlacement.FreeCoin);
			}
			else if (value < serverVars.bossDeathAdsChartboostPercentage + serverVars.bossDeathAdsPlayHavenPercentage)
			{
				AppLovin.ShowInterstitial();
			}
			else if (value < serverVars.bossDeathAdsChartboostPercentage + serverVars.bossDeathAdsPlayHavenPercentage + serverVars.bossDeathAdsFlurryPercentage)
			{
				ShowFlurryVideoAds();
			}
			else if (value < serverVars.bossDeathAdsChartboostPercentage + serverVars.bossDeathAdsPlayHavenPercentage + serverVars.bossDeathAdsFlurryPercentage + serverVars.bossDeathAdsTapjoyPercentage)
			{
				ShowTapjoyOfferWall();
			}
			else
			{
				ShowTapjoyOfferWall();
			}
		}
	}

	private IEnumerator CanShowHackerAdsSoon()
	{
		yield return new WaitForSeconds(120f);
		canShowHackerAds = true;
	}

	private IEnumerator CheckBattleRunAd()
	{
		yield return new WaitForSeconds(1f);
		if (GameModel.instance.serverVars.needToShowBattleRunAds && GameModel.instance.playerInfo.battleRunAdCount < 2)
		{
			GameModel.instance.adsHandler.PromptDownLoadBattleRun();
			GameModel.instance.playerInfo.battleRunAdCount++;
		}
	}

	public static bool IsKiipEnabledForAndroid()
	{
		return enableKiipForAndroid;
	}

	public void KiipRewardHandler(float iAmount)
	{
		if (enableKiipForAndroid || GameModel.IsIPhone())
		{
			ShowDiamondRewardPanel(iAmount, IncomeType.Ads);
		}
	}

	public void SubmitKiipMoment()
	{
		if (enableKiipForAndroid || GameModel.IsIPhone())
		{
			Kiip.saveMoment("BOSS_KILL_" + PlayScene.instance.GetCurrentWeaponID());
		}
	}

	public static string GetKiipKey()
	{
		string result = string.Empty;
		if (GameModel.IsIPhone())
		{
			result = ((!GameModel.IsRatedR()) ? "2218bf80cfd5b41a81b1377b490af786" : "7ef10ef3a9d13e613700d4e91b3ac9f1");
		}
		else if (GameModel.IsIPad())
		{
			result = ((!GameModel.IsRatedR()) ? "64c51c595bf1a39dbc632d41e3c92e6a" : "30ecba1fbd36ea9f3673c23b9a83dc87");
		}
		else if (GameModel.IsAndroid())
		{
			result = (GameModel.isAmazonAppStore ? ((!GameModel.IsRatedR()) ? "5b225721d45d1b6ddcea4d70750b11e7" : "d94f831253f2793ff895d395674decdf") : ((!GameModel.IsRatedR()) ? "27068ec75a73a1c686489d804e079615" : "d5205fb74eb3e63d4384571fe145fb5e"));
		}
		return result;
	}

	public static string GetKiipSecret()
	{
		string result = string.Empty;
		if (GameModel.IsIPhone())
		{
			result = ((!GameModel.IsRatedR()) ? "0964f1eb8879c556f5cc7bc80f327c38" : "38c0f1bf420b51a446028b36d54ee97d");
		}
		else if (GameModel.IsIPad())
		{
			result = ((!GameModel.IsRatedR()) ? "3a953eede1432be70ac7992071f5ef8b" : "666f6364669b1348bad06fef2bd15fb5");
		}
		else if (GameModel.IsAndroid())
		{
			result = (GameModel.isAmazonAppStore ? ((!GameModel.IsRatedR()) ? "bae0c9ff2578a17981aa898336081624" : "f5bff07b816fdc0b6d015e9705ab3a58") : ((!GameModel.IsRatedR()) ? "82a4e2dedf3087db19512a04e590c1a4" : "1834a7b8674a42f6ecd1f5913c64e031"));
		}
		return result;
	}

	private void sessionFailedToStartEvent(string param)
	{
		Debug.Log("sessionFailedToStartEvent: " + param);
	}

	private void sessionStartedEvent()
	{
		Debug.Log("sessionStartedEvent");
	}

	private void onSaveMomentFailedEvent(string param)
	{
		Debug.Log("onSaveMomentFailedEvent: " + param);
	}

	private void onSaveMomentFinishedEvent()
	{
		Debug.Log("onSaveMomentFinishedEvent");
	}

	private void onContentEvent(Kiip.Content content)
	{
		Debug.Log("onContentEvent: " + content);
		GameModel.instance.adsHandler.ShowDiamondRewardPanel(content.quantity, IncomeType.Ads);
	}

	private void onSwarmEvent(string id)
	{
		Debug.Log("onSwarmEvent: " + id);
	}

	private void onShowNotificationEvent()
	{
		Debug.Log("onShowNotificationEvent");
	}

	private void onClickNotificationEvent()
	{
		Debug.Log("onClickNotificationEvent");
	}

	private void onDismissNotificationEvent()
	{
		Debug.Log("onDismissNotificationEvent");
	}

	private void onShowModalEvent()
	{
		Debug.Log("onShowModalEvent");
	}

	private void onDismissModalEvent()
	{
		Debug.Log("onDismissModalEvent");
	}

	private void onShowPoptartEvent()
	{
		Debug.Log("onShowPoptartEvent");
	}

	private void onDismissPoptartEvent()
	{
		Debug.Log("onDismissPoptartEvent");
	}

	private void InitTapjoy()
	{
		AndroidJNI.AttachCurrentThread();
		TapjoyPlugin.EnableLogging(enable: true);
		TapjoyPlugin.SetCallbackHandler("AdsHandler");
		TapjoyPlugin.RequestTapjoyConnect(GetTapjoyAppID(), GetTapjoyAppSecretKey());
		TapjoyPlugin.GetTapPoints();
		TapjoyPlugin.GetDisplayAd();
	}

	public void TapjoyDoneActionKillBoss()
	{
		TapjoyPlugin.ActionComplete(GetTapjoyActionKillBossID());
	}

	public string GetTapjoyAppID()
	{
		string result = string.Empty;
		if (GameModel.IsIPhone())
		{
			result = ((!GameModel.IsRatedR()) ? "aec55987-0c8c-4b08-b7e1-f3757f3d466a" : "94170d5e-af86-43a3-8391-76f7646bc8de");
		}
		else if (GameModel.IsIPad())
		{
			result = ((!GameModel.IsRatedR()) ? "6de16c7d-d450-4a9a-8033-7ba340c5b49b" : "396a50a8-698b-4bce-8306-c36e089c6459");
		}
		else if (GameModel.IsAndroid())
		{
			result = (GameModel.isAmazonAppStore ? ((!GameModel.IsRatedR()) ? "00e85d14-6264-4fb8-968d-7e0785c68278" : "2d0bbe27-23a9-4640-a3f0-36a8978a6b93") : ((!GameModel.IsRatedR()) ? "941266ae-1505-40d5-98eb-fa2b95cb3954" : "31d65881-0ef2-41a3-93bb-6b86fd0d6c27"));
		}
		return result;
	}

	public string GetTapjoyAppSecretKey()
	{
		string result = string.Empty;
		if (GameModel.IsIPhone())
		{
			result = ((!GameModel.IsRatedR()) ? "aNB4dryBc0XLDBp8k9TE" : "pI2MomPCrLHZSPmWzHUy");
		}
		else if (GameModel.IsIPad())
		{
			result = ((!GameModel.IsRatedR()) ? "GdecvVPSDnX0Vql1HWxB" : "lQcqge6KHKsyRqEeRwq2");
		}
		else if (GameModel.IsAndroid())
		{
			result = (GameModel.isAmazonAppStore ? ((!GameModel.IsRatedR()) ? "ZbbmR12wA9VCXpvh8jmb" : "KFo3XQCMrnuUI5fog50h") : ((!GameModel.IsRatedR()) ? "NX3pYSYSkbeCtg1EzAoe" : "3T9AAgMevKdbjb4qQiFD"));
		}
		return result;
	}

	private string GetTapjoyActionKillBossID()
	{
		string result = null;
		if (GameModel.IsIPhone())
		{
			result = ((!GameModel.IsRatedR()) ? "596804f5-1bd2-4bae-bd2e-38b13e28e2b0" : "ff60645a-cb5e-48ac-b2f1-a29ebe30c4f1");
		}
		else if (GameModel.IsIPad())
		{
			result = ((!GameModel.IsRatedR()) ? "04678c61-332d-4843-b89e-394688d49252" : "ec0f4d2e-ced6-444d-ba81-78daa97ed0cb");
		}
		else if (GameModel.IsAndroid())
		{
			result = ((!GameModel.IsRatedR()) ? "394bd9b2-6287-4e57-9512-d2b90644c0e2" : "9045e467-7214-495f-845a-cea168af0a41");
		}
		return result;
	}

	public string GetTapjoyEarnLink()
	{
		string result = string.Empty;
		if (GameModel.IsIPhone())
		{
			result = ((!GameModel.IsRatedR()) ? "https://www.tapjoy.com/earn?eid=8f47c244bc2bae9ff130322ddb6cc8a0a44fbdad34fd723668166a9b37c8cd99cbfedba4818ad4971fddfc05bad679ef&referrer=gamehive_kicktheboss2" : "https://www.tapjoy.com/earn?eid=82bf5a45b52f644398517244a80092a9655c2f59fc6543b10933aac7ee4005cdbc111c4c07194dd81a0233a8693912f4&referrer=gamehive_kicktheboss2R");
		}
		else if (GameModel.IsIPad())
		{
			result = ((!GameModel.IsRatedR()) ? "https://www.tapjoy.com/earn?eid=ee52d64a01bdad283ced3afff731c25a01fd4d7247af93d1645de23da9bb4d2a3d2e6c23813fb9d87015eb8ba86ec083&referrer=gamehive_kicktheboss2HD" : "https://www.tapjoy.com/earn?eid=c7acc58f446e2cffc580be5d48aee9d9879559c4a3b848b9d3827db7d86f42a73374e7654c89703bb59418cf564e5e6e&referrer=gamehive_kicktheboss2RHD");
		}
		else if (GameModel.IsAndroid())
		{
			result = (GameModel.isAmazonAppStore ? ((!GameModel.IsRatedR()) ? "https://www.tapjoy.com/earn?eid=240ec7cb012c0d00ac7e4b027c6c6517392ddf4e845563ee1afb07611babe87eefdd2e40e0f475672f2c836a82868a50&referrer=gamehive_kicktheboss2android" : "https://www.tapjoy.com/earn?eid=3b083f86dff629044bc5aad84c9b0921a1f959314419bc25e198227eeb42ed86d92e2b66db4e4e3a7ade9180452bc235&referrer=gamehive_kicktheboss2Randroid") : ((!GameModel.IsRatedR()) ? "https://www.tapjoy.com/earn?eid=240ec7cb012c0d00ac7e4b027c6c6517392ddf4e845563ee1afb07611babe87eefdd2e40e0f475672f2c836a82868a50&referrer=gamehive_kicktheboss2android" : "https://www.tapjoy.com/earn?eid=3b083f86dff629044bc5aad84c9b0921a1f959314419bc25e198227eeb42ed86d92e2b66db4e4e3a7ade9180452bc235&referrer=gamehive_kicktheboss2Randroid"));
		}
		return result;
	}

	public void UpdateTapjoyUserBalance()
	{
		TapjoyPlugin.GetTapPoints();
	}

	public void ShowTapjoyOfferWall()
	{
		TapjoyPlugin.ShowOffers();
		needToCheckTapjoy = true;
	}

	public void PlayHavenContentUpdateAction(int requestId, string badge)
	{
		MonoBehaviour.print("GH: AdsHandler - playhaven received new content:" + requestId + ", " + badge);
	}

	public void ShowPlayHavenPlacement(PlayHavenPlacement iPlayHavenPlacement)
	{
	}

	public void TapPointsLoaded(string message)
	{
		MonoBehaviour.print("GH: got loaded:" + message);
		int result = 0;
		int.TryParse(message, out result);
		tapjoyRewardAmount = result;
		if (tapjoyRewardAmount > 0)
		{
			TapjoyPlugin.SpendTapPoints(tapjoyRewardAmount);
		}
	}

	public void TapPointsSpent(string message)
	{
		int result = 0;
		int.TryParse(message, out result);
		MonoBehaviour.print("GH: HandleSpendTapPointsSucceeded: " + result);
		MonoBehaviour.print("GH: Showing tapjoy diamond reward panel:" + tapjoyRewardAmount);
		ShowDiamondRewardPanel(tapjoyRewardAmount, IncomeType.Ads);
	}

	private void InitChartboost()
	{
		MonoBehaviour.print("initing chartboost:" + GetChartboostAppID() + ", " + GetChartboostAppSignature());
		Chartboost.init(GetChartboostAppID(), GetChartboostAppSignature(), GetChartboostAppID(), GetChartboostAppSignature());
	}

	public void ShowChartboostAds(ChartboostPlacement iChartboostPlacement)
	{
		string location = GHConst.CHARTBOOST_UNKNOWN;
		switch (iChartboostPlacement)
		{
		case ChartboostPlacement.BossDeath:
			location = GHConst.CHARTBOOST_BOSS_DEATH;
			break;
		case ChartboostPlacement.FreeCoin:
			location = GHConst.CHARTBOOST_FREE_COIN;
			break;
		case ChartboostPlacement.FreeDiamond:
			location = GHConst.CHARTBOOST_FREE_DIAMOND;
			break;
		case ChartboostPlacement.MoreGames:
			location = GHConst.CHARTBOOST_MORE_GAMES;
			break;
		case ChartboostPlacement.Announcement:
			location = GHConst.CHARTBOOST_ANNOUNCEMENT;
			break;
		case ChartboostPlacement.UpdateAnnouncement:
			location = GHConst.CHARTBOOST_UPDATE_ANNOUNCEMENT;
			break;
		case ChartboostPlacement.AnnouncementAds:
			location = GHConst.CHARTBOOST_ANNOUNCEMENT_ADS;
			break;
		}
		Chartboost.showInterstitial(location);
	}

	public string GetChartboostAppID()
	{
		string result = string.Empty;
		if (GameModel.IsIPhone())
		{
			result = ((!GameModel.IsRatedR()) ? "5082d33a17ba47312800003a" : "50a0687e16ba47ef69000000");
		}
		else if (GameModel.IsAndroid())
		{
			result = (GameModel.isAmazonAppStore ? ((!GameModel.IsRatedR()) ? "518d249816ba47442f000001" : "518d251617ba47ee3a000006") : ((!GameModel.IsRatedR()) ? "5082d35217ba47492d00002b" : "50a0691217ba47752f00000e"));
		}
		return result;
	}

	public string GetChartboostAppSignature()
	{
		string result = string.Empty;
		if (GameModel.IsIPhone())
		{
			result = ((!GameModel.IsRatedR()) ? "f32e9aea7697a81a9038f3392d42209779362c5b" : "939c886f093eab3f4fa026388de6352b984f6318");
		}
		else if (GameModel.IsAndroid())
		{
			result = (GameModel.isAmazonAppStore ? ((!GameModel.IsRatedR()) ? "a43690f409f9cbe8c7e346b133d93e459cf984e0" : "2a22aac03ec317ba3b82362b61844c2f56da7e5a") : ((!GameModel.IsRatedR()) ? "d8626ece4e17928b4a41942541c276eedafce1db" : "bbf0a9b7b16016c883b8c05427c5d0836d9f4e09"));
		}
		return result;
	}

	private void ChartBoostDidFinishInterstitialEvent(string param, string param2)
	{
		if (param == "click")
		{
			RewardFreeCoinForCheckingOutGames();
		}
		Debug.Log("GH: Chartboost didFinishInterstitialEvent: " + param);
	}

	private void ChartBoostDidFinishMoreAppsEvent(string param)
	{
		Debug.Log("didFinishMoreAppsEvent: " + param);
	}

	private void ChartBoostDidFailToLoadMoreAppsEvent()
	{
		Debug.Log("didFailToLoadMoreAppsEvent");
	}

	private void ChartBoostDidFailToLoadInterstitialEvent()
	{
		Debug.Log("didFailToLoadInterstitialEvent");
	}

	public void CheckDailyReward()
	{
		PlayerInfo playerInfo = GameModel.instance.playerInfo;
		if (!playerInfo.isFirstDayPlaying)
		{
			bool flag = false;
			int days = (GameModel.instance.GetCurrentDateTime().Date - playerInfo.lastDailyRewardReceivedTime.Date).Days;
			if (days > 0)
			{
				flag = true;
			}
			else if (days < 0)
			{
				Debug.LogError("last player reward was in future, error handling...");
				playerInfo.lastDailyRewardReceivedTime = GameModel.instance.GetCurrentDateTime();
			}
			if (flag)
			{
				MonoBehaviour.print("new day! Time to reward player");
				playerInfo.lastDailyRewardReceivedTime = GameModel.instance.GetCurrentDateTime();
				ResetDailyFreeCoinAndDiamondAdsCount();
				playerInfo.freePirateContinueLeft = 1;
			}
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
			GameModel.instance.AddDiamonds(iDiamonds + 8f, 8f, iIncomeType);
		}
		else
		{
			GameModel.instance.AddDiamonds(iDiamonds, 8f, iIncomeType);
		}
		GameModel.instance.SaveGame();
		GHTool.CreateAlertPanel(DiamondRewardPanelOkAction, DiamondRewardPanelOkAction, iTitle, iDescription);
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
			GameModel.instance.AddCoins(iCoins + 15f, 15f, iIncomeType);
		}
		else
		{
			GameModel.instance.AddCoins(iCoins, 15f, iIncomeType);
		}
		GameModel.instance.SaveGame();
		GHTool.CreateAlertPanel(CoinRewardPanelOkAction, CoinRewardPanelOkAction, iTitle, iDescription);
	}

	private void CoinRewardPanelOkAction(PanelScript iPanelScript)
	{
		UnityEngine.Object.Destroy(iPanelScript.gameObject);
	}

	public void FreeCoinButtonAction()
	{
		PlayerInfo playerInfo = GameModel.instance.playerInfo;
		ServerVars serverVars = GameModel.instance.serverVars;
		bool flag = false;
		bool flag2 = false;
		string iDescription = string.Empty;
		if (playerInfo.currentFreeCoinsTaskType == FreeCoinsTaskType.facebook && playerInfo.freeCoinTaskLeft[(int)playerInfo.currentFreeCoinsTaskType] >= 1)
		{
			iDescription = Localization.GetLocalizedString(4) + serverVars.freeCoinTaskRewardAmount + " " + Localization.GetCoinString(serverVars.freeCoinTaskRewardAmount) + Localization.GetLocalizedString(117);
			flag = true;
		}
		else if (playerInfo.currentFreeCoinsTaskType == FreeCoinsTaskType.twitter && playerInfo.freeCoinTaskLeft[(int)playerInfo.currentFreeCoinsTaskType] >= 1)
		{
			iDescription = Localization.GetLocalizedString(5) + serverVars.freeCoinTaskRewardAmount + " " + Localization.GetCoinString(serverVars.freeCoinTaskRewardAmount) + Localization.GetLocalizedString(118);
			flag = true;
		}
		else if (playerInfo.currentFreeCoinsTaskType == FreeCoinsTaskType.ghWebsite && playerInfo.freeCoinTaskLeft[(int)playerInfo.currentFreeCoinsTaskType] >= 1)
		{
			iDescription = "Check out our webiste for " + serverVars.freeCoinTaskRewardAmount + " coins!";
			flag = true;
		}
		else if (playerInfo.currentFreeCoinsTaskType == FreeCoinsTaskType.checkOutGames)
		{
			flag2 = true;
		}
		if (flag)
		{
			GHTool.CreateConfirmationPanel(FreeCoinPanelYesButtonHandler, FreeCoinPanelNoButtonHandler, null, Localization.GetLocalizedString(12), iDescription, "OKAY", Localization.GetLocalizedString(14));
		}
		else if (flag2)
		{
			IncrementFreeCoinTask();
			ShowFreeCoinAds();
		}
		else
		{
			GetNextFreeCoinTask();
		}
	}

	private void IncrementFreeCoinTask()
	{
		PlayerInfo playerInfo = GameModel.instance.playerInfo;
		int num = (int)(playerInfo.currentFreeCoinsTaskType + 1);
		num %= GHConst.FREE_COINT_TASK_TYPE_COUNT;
		playerInfo.currentFreeCoinsTaskType = (FreeCoinsTaskType)num;
	}

	private void GetNextFreeCoinTask()
	{
		IncrementFreeCoinTask();
		FreeCoinButtonAction();
	}

	private void FreeCoinPanelYesButtonHandler(PanelScript iPanelScript)
	{
		PlayerInfo playerInfo = GameModel.instance.playerInfo;
		string url = GHConst.FACEBOOK_PAGE_ADDRESS;
		if (playerInfo.currentFreeCoinsTaskType == FreeCoinsTaskType.facebook)
		{
			url = GHConst.FACEBOOK_PAGE_ADDRESS;
		}
		else if (playerInfo.currentFreeCoinsTaskType == FreeCoinsTaskType.ghWebsite)
		{
			url = "http://www.gamehive.com";
		}
		else if (playerInfo.currentFreeCoinsTaskType == FreeCoinsTaskType.twitter)
		{
			url = "http://twitter.com/gamehive";
		}
		playerInfo.needToRewardFreeCoinTaskOnStartUp = true;
		GameModel.instance.SaveGame();
		StartCoroutine(CheckIfNeedToRewardFreeCoinTaskEnum());
		Application.OpenURL(url);
	}

	private IEnumerator CheckIfNeedToRewardFreeCoinTaskEnum()
	{
		PlayerInfo playerInfo = GameModel.instance.playerInfo;
		ServerVars serverVars = GameModel.instance.serverVars;
		freeCoinTaskStartTime = DateTime.Now;
		yield return new WaitForSeconds(1f);
		playerInfo.needToRewardFreeCoinTaskOnStartUp = false;
		double timeTaken = (DateTime.Now - freeCoinTaskStartTime).TotalSeconds;
		MonoBehaviour.print("timeTaken:" + timeTaken + ", need:" + serverVars.secondsToRewardFreeCoinTask);
		if (timeTaken > (double)serverVars.secondsToRewardFreeCoinTask)
		{
			MonoBehaviour.print("current task:" + playerInfo.currentFreeCoinsTaskType);
			RewardFreeCoinTask(playerInfo.currentFreeCoinsTaskType);
		}
	}

	public void RewardFreeDiamondForCheckingOutGames()
	{
		PlayerInfo playerInfo = GameModel.instance.playerInfo;
		int freeDiamondsTaskLeft = playerInfo.freeDiamondsTaskLeft;
		MonoBehaviour.print("checkOutGamesFreeDiamondRewardsLeft:" + freeDiamondsTaskLeft);
		if (freeDiamondsTaskLeft <= 0)
		{
			if (!noMoreCheckOutGamesMessageShown)
			{
				noMoreCheckOutGamesMessageShown = true;
				StartCoroutine(ShowNoMoreCheckOutGamesMessageEnum(iIsDiamond: true));
			}
		}
		else
		{
			playerInfo.freeDiamondsTaskLeft--;
			StopCoroutine("RewardFreeDiamondsForCheckingOutGamesEnum");
			StartCoroutine("RewardFreeDiamondsForCheckingOutGamesEnum");
		}
	}

	public void RewardFreeCoinForCheckingOutGames()
	{
		PlayerInfo playerInfo = GameModel.instance.playerInfo;
		int num = playerInfo.freeCoinTaskLeft[3];
		MonoBehaviour.print("checkOutGamesFreeCoinRewardsLeft:" + num);
		if (num <= 0)
		{
			if (!noMoreCheckOutGamesMessageShown)
			{
				noMoreCheckOutGamesMessageShown = true;
				StartCoroutine(ShowNoMoreCheckOutGamesMessageEnum(iIsDiamond: false));
			}
		}
		else
		{
			StopCoroutine("RewardFreeCoinForCheckingOutGamesEnum");
			StartCoroutine("RewardFreeCoinForCheckingOutGamesEnum");
		}
	}

	private IEnumerator ShowNoMoreCheckOutGamesMessageEnum(bool iIsDiamond)
	{
		yield return new WaitForSeconds(4f);
		if (iIsDiamond)
		{
			GHTool.CreateAlertPanel(null, null, Localization.GetLocalizedString(15), Localization.GetLocalizedString(17));
		}
		else
		{
			GHTool.CreateAlertPanel(null, null, Localization.GetLocalizedString(15), Localization.GetLocalizedString(16));
		}
	}

	private IEnumerator RewardFreeDiamondsForCheckingOutGamesEnum()
	{
		yield return new WaitForSeconds(4f);
		ServerVars serverVars = GameModel.instance.serverVars;
		GHTool.CreateAlertPanel(iDescription: Localization.GetLocalizedString(18) + "\n" + serverVars.freeDiamondTaskRewardAmount + " " + Localization.GetDiamondString(serverVars.freeDiamondTaskRewardAmount) + "!", iYesButtonDelegate: FreeDiamondsRewardOkayButton, iCloseButtonDelegate: null, iTitle: Localization.GetLocalizedString(1));
	}

	private void FreeDiamondsRewardOkayButton(PanelScript iPanelScript)
	{
		ServerVars serverVars = GameModel.instance.serverVars;
		GameModel.instance.AddDiamonds(serverVars.freeDiamondTaskRewardAmount, 8f, IncomeType.Ads);
	}

	private IEnumerator RewardFreeCoinForCheckingOutGamesEnum()
	{
		yield return new WaitForSeconds(4f);
		RewardFreeCoinTask(FreeCoinsTaskType.checkOutGames);
	}

	public void RewardPromotionPackage(int iCoins, int iDiamonds, int iHearts, DateTime iTime)
	{
		int num = Mathf.FloorToInt((float)(iTime - GameModel.instance.GetCurrentDateTime().ToLocalTime()).TotalDays);
		string empty = string.Empty;
		empty = ((num > 1) ? (Localization.GetLocalizedString(20) + "\n(" + Localization.GetLocalizedString(22) + " " + num + " " + Localization.GetLocalizedString(23) + ")") : (Localization.GetLocalizedString(20) + "\n(" + Localization.GetLocalizedString(21) + ")"));
		string text = string.Empty;
		if (iCoins > 0)
		{
			string text2 = text;
			text = text2 + string.Empty + iCoins + " " + Localization.GetCoinString(iCoins);
		}
		if (iDiamonds > 0)
		{
			string text2 = text;
			text = text2 + ", " + iDiamonds + " " + Localization.GetDiamondString(iDiamonds);
		}
		if (iHearts > 0)
		{
			string text2 = text;
			text = text2 + ",\n and " + iHearts + " " + Localization.GetHeartString(iHearts) + "!!\n";
		}
		text += "\n[#fd3130]Tell your friends now!";
		PanelScript panelScript = GHTool.CreateAlertPanel(RewardPromotionPackageOkayButton, RewardPromotionPackageOkayButton, empty, text);
		panelScript.parameter1 = iCoins;
		panelScript.parameter2 = iDiamonds;
		panelScript.parameter3 = iHearts;
	}

	private void RewardPromotionPackageOkayButton(PanelScript iPanelScript)
	{
		int num = (int)iPanelScript.parameter1;
		int num2 = (int)iPanelScript.parameter2;
		int num3 = (int)iPanelScript.parameter3;
		if (num > 0)
		{
			GameModel.instance.AddCoins(num, 5f, IncomeType.Crown);
		}
		if (num2 > 0)
		{
			GameModel.instance.AddDiamonds(num2, 5f, IncomeType.Crown);
		}
		if (num3 > 0)
		{
			GameModel.instance.AddHearts(num3, IncomeType.Crown);
		}
	}

	public void RewardFreeCoinTask(FreeCoinsTaskType iFreeCoinsTaskType)
	{
		PlayerInfo playerInfo = GameModel.instance.playerInfo;
		ServerVars serverVars = GameModel.instance.serverVars;
		playerInfo.freeCoinTaskLeft[(int)iFreeCoinsTaskType]--;
		if (iFreeCoinsTaskType == FreeCoinsTaskType.facebook || iFreeCoinsTaskType == FreeCoinsTaskType.twitter || iFreeCoinsTaskType == FreeCoinsTaskType.checkOutGames || iFreeCoinsTaskType == FreeCoinsTaskType.checkOutVideos || iFreeCoinsTaskType == FreeCoinsTaskType.ghWebsite)
		{
			string iDescription = Localization.GetLocalizedString(2) + " " + serverVars.freeCoinTaskRewardAmount + " " + Localization.GetCoinString(serverVars.freeCoinTaskRewardAmount) + "!";
			if (iFreeCoinsTaskType == FreeCoinsTaskType.checkOutGames)
			{
				iDescription = Localization.GetLocalizedString(18) + " " + serverVars.freeCoinTaskRewardAmount + " " + Localization.GetCoinString(serverVars.freeCoinTaskRewardAmount) + "!";
			}
			GHTool.CreateAlertPanel(FreeCoinTaskOkayButton, FreeCoinTaskOkayButton, Localization.GetLocalizedString(1), iDescription);
		}
	}

	private void FreeCoinTaskOkayButton(PanelScript iPanelScript)
	{
		ServerVars serverVars = GameModel.instance.serverVars;
		GameModel.instance.AddCoins(serverVars.freeCoinTaskRewardAmount, 15f, IncomeType.Ads);
	}

	private void FreeCoinPanelNoButtonHandler(PanelScript iPanelScript)
	{
		GetNextFreeCoinTask();
	}

	public void FreeDiamondButtonAction()
	{
		if (GameModel.IsIPhone() || GameModel.IsIPad())
		{
			if (tapjoyComShown)
			{
				ShowFreeDiamondAds();
				return;
			}
			tapjoyComShown = true;
			MonoBehaviour.print("tapjoy.com panel");
			PanelScript component = GHTool.CreatePanel(Resources.Load("HUD/TapjoyComPanelPrefab") as GameObject).GetComponent<PanelScript>();
			component.yesButtonDelegate = (PanelScript.YesButtonDelegate)Delegate.Combine(component.yesButtonDelegate, new PanelScript.YesButtonDelegate(TapjoyComPanelYesAction));
			component.SetDescription(Localization.GetLocalizedString(25), iUpdatePosition: false);
		}
		else if (GameModel.IsAndroid())
		{
			MonoBehaviour.print("showing offerall");
			ShowFreeDiamondAds();
		}
	}

	private void TapjoyComPanelYesAction(PanelScript iPanelScript)
	{
		AdsHandler adsHandler = GameModel.instance.adsHandler;
		PlayerInfo playerInfo = GameModel.instance.playerInfo;
		playerInfo.tapJoyComShownCount--;
		Application.OpenURL(adsHandler.GetTapjoyEarnLink());
		MonoBehaviour.print("showing tapjoy.com:" + playerInfo.tapJoyComShownCount);
	}

	private void ResetDailyFreeCoinAndDiamondAdsCount()
	{
		PlayerInfo playerInfo = GameModel.instance.playerInfo;
		ServerVars serverVars = GameModel.instance.serverVars;
		playerInfo.freeCoinTaskLeft[3] = serverVars.dailyCheckOutGameFreeCoinCount;
		playerInfo.freeDiamondsTaskLeft = serverVars.dailyCheckOutGameFreeDiamondCount;
		playerInfo.inGameFreeRewardShowCount = 0;
	}

	public void NotifyLevelUpPanelShowing()
	{
		StartCoroutine(rankUpPanleShowingEnum());
	}

	private IEnumerator rankUpPanleShowingEnum()
	{
		rankUpPanleShowing = true;
		yield return new WaitForSeconds(5f);
		rankUpPanleShowing = false;
	}

	public IEnumerator ShowBossDeathAdsEnum()
	{
		ServerVars serverVars = GameModel.instance.serverVars;
		yield return new WaitForSeconds(serverVars.bossDeathAdsWait);
		if (rankUpPanleShowing)
		{
			yield break;
		}
		PlayerInfo playerInfo = GameModel.instance.playerInfo;
		bool messageShown2 = false;
		bool needToShowAds = false;
		bool needToShowKiip = false;
		MonoBehaviour.print("GameModel.instance.sessionKillCount:" + GameModel.instance.sessionKillCount);
		if (GameModel.instance.sessionKillCount < sessionKillToShowAds)
		{
			if (playerInfo.IsACheapPlayer())
			{
				needToShowKiip = true;
			}
			needToShowAds = false;
		}
		else if (GameModel.instance.sessionKillCount == sessionKillToShowAds)
		{
			needToShowAds = true;
		}
		else
		{
			float r = UnityEngine.Random.value;
			MonoBehaviour.print("many session kills: " + r + "  serverVars.bossDeathShowGHMessagePercentage:" + serverVars.bossDeathShowGHMessagePercentage);
			if (r < serverVars.bossDeathShowGHMessagePercentage)
			{
				MonoBehaviour.print("random value show ads");
				needToShowAds = true;
			}
			else if (UnityEngine.Random.value < serverVars.bossDeathShowGHMessagePercentage && playerInfo.IsACheapPlayer())
			{
				needToShowKiip = true;
			}
		}
		if (playerInfo.IsHacker())
		{
			needToShowAds = true;
		}
		if (needToShowAds)
		{
			if (playerInfo.needToPromptRate && playerInfo.ratePromtCountLeft > 0 && !rateTheGamePromptedInThisSession && playerInfo.level >= GHConst.LEVEL_TO_BE_SHOWN_RATE_PANEL)
			{
				rateTheGamePromptedInThisSession = true;
				playerInfo.ratePromtCountLeft--;
				PromptRateGamePanel();
				messageShown2 = true;
			}
			MonoBehaviour.print("GameModel.instance.playerInfo.IsACheapPlayer():" + GameModel.instance.playerInfo.IsACheapPlayer());
			MonoBehaviour.print("messageShown:" + messageShown2);
			if (GameModel.instance.playerInfo.IsACheapPlayer() && !messageShown2)
			{
				messageShown2 = true;
				ShowBossDeathAds();
				MonoBehaviour.print("GH: SHOWING BOSS DEATH ADS");
			}
			if (playerInfo.IsHacker())
			{
				DoHackerAds();
				MonoBehaviour.print("GH: SHOWING hacker ADS");
			}
		}
		if (needToShowKiip)
		{
			SubmitKiipMoment();
		}
	}

	private IEnumerator AdsLoop(float iDuration)
	{
		while (true)
		{
			yield return new WaitForSeconds(iDuration);
			if ((GameModel.instance.playerInfo.IsACheapPlayer() || GameModel.isTestMode) && !isFlurryVideoFetched)
			{
				FlurryAndroid.fetchAdsForSpace(GetFlurryAdsLocationString(), FlurryAdPlacement.FullScreen);
				FlurryAndroid.checkIfAdIsAvailable(GetFlurryAdsLocationString(), FlurryAdPlacement.FullScreen, 10L);
			}
		}
	}

	private void ShowBossDeathAds()
	{
		if (GameModel.instance.playerInfo.totalIAPBought <= 0)
		{
			ServerVars serverVars = GameModel.instance.serverVars;
			float value = UnityEngine.Random.value;
			if (value < serverVars.bossDeathAdsChartboostPercentage)
			{
				ShowChartboostAds(ChartboostPlacement.BossDeath);
			}
			else if (value < serverVars.bossDeathAdsChartboostPercentage + serverVars.bossDeathAdsPlayHavenPercentage)
			{
				AppLovin.ShowInterstitial();
			}
			else if (value < serverVars.bossDeathAdsChartboostPercentage + serverVars.bossDeathAdsPlayHavenPercentage + serverVars.bossDeathAdsFlurryPercentage)
			{
				ShowFlurryVideoAds();
			}
			else if (value < serverVars.bossDeathAdsChartboostPercentage + serverVars.bossDeathAdsPlayHavenPercentage + serverVars.bossDeathAdsFlurryPercentage + serverVars.bossDeathAdsTapjoyPercentage)
			{
				ShowTapjoyOfferWall();
			}
			else
			{
				ShowTapjoyOfferWall();
			}
		}
	}

	private void ShowFreeCoinAds()
	{
		ServerVars serverVars = GameModel.instance.serverVars;
		float value = UnityEngine.Random.value;
		if (value < serverVars.freeCoinsChartboostPercentage)
		{
			ShowChartboostAds(ChartboostPlacement.FreeCoin);
		}
		else if (value < serverVars.freeCoinsChartboostPercentage + serverVars.freeCoinsPlayHavenPercentage)
		{
			ShowPlayHavenPlacement(PlayHavenPlacement.FreeCoin);
		}
		else if (value < serverVars.freeCoinsChartboostPercentage + serverVars.freeCoinsPlayHavenPercentage + serverVars.freeCoinsFlurryPercentage)
		{
			ShowFlurryVideoAds();
		}
		else if (value < serverVars.freeCoinsChartboostPercentage + serverVars.freeCoinsPlayHavenPercentage + serverVars.freeCoinsFlurryPercentage + serverVars.freeCoinsTapjoyPercentage)
		{
			ShowTapjoyOfferWall();
		}
		else
		{
			ShowTapjoyOfferWall();
		}
	}

	private void ShowFreeDiamondAds()
	{
		ServerVars serverVars = GameModel.instance.serverVars;
		float value = UnityEngine.Random.value;
		if (value < serverVars.freeDiamondsChartboostPercentage)
		{
			ShowChartboostAds(ChartboostPlacement.FreeDiamond);
		}
		else if (value < serverVars.freeDiamondsChartboostPercentage + serverVars.freeDiamondsPlayHavenPercentage)
		{
			ShowPlayHavenPlacement(PlayHavenPlacement.FreeCoin);
		}
		else if (value < serverVars.freeDiamondsChartboostPercentage + serverVars.freeDiamondsPlayHavenPercentage + serverVars.freeDiamondsFlurryPercentage)
		{
			ShowFlurryVideoAds();
		}
		else if (value < serverVars.freeDiamondsChartboostPercentage + serverVars.freeDiamondsPlayHavenPercentage + serverVars.freeDiamondsFlurryPercentage + serverVars.freeDiamondsTapjoyPercentage)
		{
			ShowTapjoyOfferWall();
		}
		else
		{
			ShowTapjoyOfferWall();
		}
	}

	public void PromptRateGamePanel()
	{
		GHTool.CreateAlertPanel(RateGamePanelOkButtonHandler, null, Localization.GetLocalizedString(26), Localization.GetLocalizedString(27));
	}

	public void PromptDownLoadBattleRun()
	{
		GHTool.CreateBattleRunAdPanel(DownloadBattleRunHandler);
	}

	private void RateGamePanelOkButtonHandler(PanelScript iPanelScript)
	{
		PlayerInfo playerInfo = GameModel.instance.playerInfo;
		ServerHandler serverHandler = GameModel.instance.serverHandler;
		playerInfo.needToPromptRate = false;
		GameModel.instance.SaveGame();
		serverHandler.UpdatePlayerLastRatedVersion();
		string url = string.Empty;
		if (GameModel.IsIPhone() || GameModel.IsIPad())
		{
			int appStoreAppID = GameModel.instance.GetAppStoreAppID();
			url = "http://itunes.apple.com/WebObjects/MZStore.woa/wa/viewContentsUserReviews?id=" + appStoreAppID + "&pageNumber=0&sortOrdering=1&type=Purple+Software&mt=8";
		}
		else if (GameModel.IsAndroid())
		{
			string androidAppID = GameModel.instance.GetAndroidAppID();
			url = (GameModel.isAmazonAppStore ? ("http://www.amazon.com/gp/mas/dl/android?p=" + androidAppID) : ("market://details?id=" + androidAppID));
		}
		Application.OpenURL(url);
	}

	private void DownloadBattleRunHandler(PanelScript iPanelScript)
	{
		string battleRunLink = GameModel.GetBattleRunLink();
		Application.OpenURL(battleRunLink);
	}

	public static string GetFlurryAdsLocationString()
	{
		string result = "DEFAULT_KTB2_Ads";
		if (GameModel.IsIPhone())
		{
			result = ((!GameModel.IsRatedR()) ? "KTB2_Ads" : "KTB2R_Ads");
		}
		else if (GameModel.IsAndroid())
		{
			result = ((!GameModel.IsRatedR()) ? "KTB2Android_Ads" : "KTB2RAndroid_Ads");
		}
		return result;
	}

	public void ShowFlurryVideoAds()
	{
		FlurryAndroid.displayAd(GetFlurryAdsLocationString(), FlurryAdPlacement.FullScreen, 10L);
		checkFlurryCount = 2;
	}

	public void CheckFlurryRewards()
	{
		StartCoroutine(CheckFlurryRewardsEnum());
		checkFlurryCount--;
		if (checkFlurryCount < 0)
		{
			checkFlurryCount = 0;
		}
	}

	public string GetFlurryAppBundleCode()
	{
		string result = string.Empty;
		if (GameModel.IsIPhone())
		{
			result = ((!GameModel.IsRatedR()) ? "KTB2" : "KTB2R");
		}
		else if (GameModel.IsAndroid())
		{
			result = ((!GameModel.IsRatedR()) ? "KTB2Android" : "KTB2RAndroid");
		}
		return result;
	}

	private IEnumerator CheckFlurryRewardsEnum()
	{
		string sha1Mac = string.Empty;
		string androidImei = GHTool.SHA1Sum(SystemInfo.deviceUniqueIdentifier);
		string url = GameModel.instance.serverHandler.baseGHServerURL + "FlurryGetRewards.php";
		Debug.Log("GH: url:" + url);
		WWWForm form = new WWWForm();
		form.AddField("sha1Mac", sha1Mac);
		form.AddField("imei", androidImei);
		form.AddField("appBundle", GetFlurryAppBundleCode());
		form.AddField("needToClear", 1);
		WWW www = new WWW(url, form);
		yield return www;
		if (www.error == null)
		{
			if (www.text == string.Empty)
			{
				MonoBehaviour.print("No result returned. Don't do anything...(CheckGHServerRewardsEnum)");
				yield break;
			}
			if (Json.Deserialize(www.text) == null)
			{
				MonoBehaviour.print("error in parsing the www.text, Probably page missing:" + url);
				yield break;
			}
			MonoBehaviour.print(www.text);
			if (Json.Deserialize(www.text) is Dictionary<string, object> responseData)
			{
				float adsRewardCoins = 0f;
				float adsRewardDiamonds = 0f;
				float.TryParse(ServerHandler.TryGettingResponseData(responseData, "adsRewardCoins"), out adsRewardCoins);
				float.TryParse(ServerHandler.TryGettingResponseData(responseData, "adsRewardDiamonds"), out adsRewardDiamonds);
				MonoBehaviour.print("adsRewardCoins:" + adsRewardCoins);
				MonoBehaviour.print("adsRewardDiamonds:" + adsRewardDiamonds);
				MonoBehaviour.print("log:" + ServerHandler.TryGettingResponseData(responseData, "returnLog"));
				if (adsRewardCoins > 0f)
				{
					ShowCoinRewardPanel(adsRewardCoins, IncomeType.Ads);
				}
				if (adsRewardDiamonds > 0f)
				{
					ShowDiamondRewardPanel(adsRewardDiamonds, IncomeType.Ads);
				}
			}
			else
			{
				MonoBehaviour.print("GH var page not reacting. - CheckFlurryRewardsEnum");
			}
		}
		else
		{
			Debug.LogError("WWW error:" + www.error);
		}
	}

	private void adAvailableForSpaceEvent(string adSpace)
	{
		Debug.Log("GH: adAvailableForSpaceEvent: " + adSpace);
		isFlurryVideoFetched = true;
	}

	private void adNotAvailableForSpaceEvent(string adSpace)
	{
		Debug.Log("GH: adNotAvailableForSpaceEvent: " + adSpace);
		isFlurryVideoFetched = false;
	}

	public void DoInGameFreeReward()
	{
		GameModel.instance.playerInfo.inGameFreeRewardShowCount++;
		GameModel.instance.adsHandler.ShowFlurryVideoAds();
		StartCoroutine(CheckFlurryRewardSoon());
		GameModel.instance.adsHandler.checkFlurryCount = 2;
	}

	private IEnumerator CheckFlurryRewardSoon()
	{
		yield return new WaitForSeconds(30f);
		MonoBehaviour.print("checking flrry_1");
		GameModel.instance.adsHandler.CheckFlurryRewards();
		yield return new WaitForSeconds(50f);
		MonoBehaviour.print("checking flrry_2");
		GameModel.instance.adsHandler.CheckFlurryRewards();
	}

	public bool IfCanDoInGameFreeReward()
	{
		if (GameModel.IsAndroid())
		{
			return false;
		}
		PlayerInfo playerInfo = GameModel.instance.playerInfo;
		if (GameModel.isTestMode)
		{
			MonoBehaviour.print("session kill count:" + GameModel.instance.sessionKillCount + ", lastIGFRShownKillCount:" + lastIGFRShownKillCount + ", playerInfo.inGameFreeRewardIgnoreCount:" + playerInfo.inGameFreeRewardIgnoreCount + ", playerInfo.inGameFreeRewardShowCount:" + playerInfo.inGameFreeRewardShowCount);
		}
		bool result = false;
		if (playerInfo.level > GHConst.LEVEL_TO_BE_SHOWN_ADS)
		{
			if (GameModel.instance.sessionKillCount - lastIGFRShownKillCount >= playerInfo.inGameFreeRewardIgnoreCount)
			{
				if (playerInfo.inGameFreeRewardShowCount < GameModel.instance.serverVars.dailyCheckOutGameFreeCoinCount)
				{
					result = true;
				}
				else
				{
					MonoBehaviour.print("GH:daily max prevents flurry");
				}
			}
			else
			{
				MonoBehaviour.print("GH:ignore count prevents flurry");
			}
		}
		return result;
	}
}
