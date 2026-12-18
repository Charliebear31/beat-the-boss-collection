using System;
using System.Collections;
using System.Collections.Generic;
using MiniJSON;
using UnityEngine;

public class ServerHandler : MonoBehaviour
{
	public delegate void DoneLoadingServerVarsDelegate();

	public bool serverVarsLoaded;

	public bool needToDoPlayerLogin;

	private bool playerInfoUpdated;

	public DoneLoadingServerVarsDelegate doneLoadingServerVarsDelegate;

	public bool isConnectedToGHServer { get; private set; }

	public string baseGHServerURL { get; private set; }

	private void Start()
	{
	}

	private void Update()
	{
	}

	public void CheckGHServer()
	{
		CheckConnectionToGHServer();
		if (GameModel.instance.HasInternet() && !serverVarsLoaded)
		{
			LoadServerVarsFromServer();
		}
		StartCoroutine(CheckGHServerAgainSoon());
	}

	private IEnumerator CheckGHServerAgainSoon()
	{
		yield return new WaitForSeconds(60f * GameModel.instance.serverVars.serverVarsCheckWait);
		serverVarsLoaded = false;
		CheckGHServer();
	}

	public void CheckConnectionToGHServer()
	{
		StartCoroutine(CheckConnectionToGHServerEnum());
	}

	private IEnumerator CheckConnectionToGHServerEnum()
	{
		string url = baseGHServerURL + "GetServerUTCTime.php";
		bool tempIsConnected = false;
		DateTime serverTime = DateTime.MinValue;
		WWWForm form = new WWWForm();
		form.AddField("notEmpty", "notEmpty");
		WWW www = new WWW(url, form);
		yield return www;
		if (www.error == null)
		{
			if (www.text == string.Empty)
			{
				MonoBehaviour.print("No result returned. Don't do anything...(CheckConnectionToGHServerEnum)");
			}
			else if (Json.Deserialize(www.text) == null)
			{
				MonoBehaviour.print("error in parsing the www.text, Probably page missing:" + url);
			}
			else if (Json.Deserialize(www.text) is Dictionary<string, object> responseData)
			{
				DateTime.TryParse(TryGettingResponseData(responseData, "ServerTime"), out serverTime);
				tempIsConnected = true;
			}
			else
			{
				MonoBehaviour.print("GH var page not reacting - CheckConnectionToGHServer");
			}
		}
		else
		{
			Debug.LogError("WWW error:" + www.error);
		}
		isConnectedToGHServer = tempIsConnected;
		if (tempIsConnected)
		{
			SetDeviceTimeOffset(serverTime - DateTime.UtcNow);
			PlayerInfo playerInfo = GameModel.instance.playerInfo;
			playerInfo.SetLastConnectToGHServerTime(serverTime);
			if (playerInfo.needToUpdateInstalledDateTimeFromServer)
			{
				playerInfo.needToUpdateInstalledDateTimeFromServer = false;
				playerInfo.SetInstalledDateTime(GameModel.instance.GetCurrentDateTime());
			}
			GameModel.instance.adsHandler.CheckDailyReward();
		}
		else
		{
			MonoBehaviour.print("player not conencted to gh server!");
		}
	}

	public void LoadServerVarsFromServer()
	{
		StartCoroutine(LoadServerVarsEnum());
	}

	private IEnumerator LoadServerVarsEnum()
	{
		string url2 = string.Empty;
		if (GameModel.IsIPhone() || GameModel.IsIPad())
		{
			url2 = baseGHServerURL + "ServerVars/KTB2_Vars_" + GameModel.appVersion + ".php";
			MonoBehaviour.print("url:" + url2);
		}
		else if (GameModel.IsAndroid())
		{
			url2 = baseGHServerURL + "ServerVars/KTB2_Vars.php";
		}
		if (GameModel.isTestMode)
		{
			url2 = baseGHServerURL + "ServerVars/KTB2_Vars_Test.php";
		}
		DateTime timeNow = DateTime.Now;
		string text = url2;
		url2 = text + "?dummyVar=" + timeNow.Year + "_" + timeNow.Month + "_" + timeNow.Day + "_" + timeNow.Hour + "_" + timeNow.Minute + "_" + timeNow.Second;
		MonoBehaviour.print("url:" + url2);
		WWW www = new WWW(url2);
		yield return www;
		if (www.error == null)
		{
			if (www.text == string.Empty)
			{
				MonoBehaviour.print("No result returned. Don't do anything...(LoadServerVarsEnum)");
			}
			else if (Json.Deserialize(www.text) == null)
			{
				MonoBehaviour.print("GH: error in parsing the www.text, Probably page missing:" + url2);
			}
			else if (Json.Deserialize(www.text) is Dictionary<string, object> responseData)
			{
				bool.TryParse(GameModel.instance.TryGettingResponseData(responseData, "needToDoPlayerLogin"), out needToDoPlayerLogin);
				GameModel.instance.serverVars.LoadServerVarsFromServer(responseData);
				MonoBehaviour.print("Server vars loaded, latest version:" + GameModel.instance.serverVars.latestVersion);
				serverVarsLoaded = true;
				if (doneLoadingServerVarsDelegate != null)
				{
					doneLoadingServerVarsDelegate();
				}
			}
			else
			{
				MonoBehaviour.print("GH var page not reacting. - LoadServerVarsEnum");
			}
		}
		else
		{
			Debug.LogError("WWW error:" + www.error);
		}
		if (needToDoPlayerLogin && !playerInfoUpdated)
		{
			playerInfoUpdated = true;
			UpdatePlayerInfo();
		}
		GameModel.instance.iAPHandler.CheckAndStartRunningIAPPromotionTimer();
	}

	public void SetBaseServerURL()
	{
		if (GameModel.IsRatedR())
		{
			if (GameModel.IsAndroid())
			{
				baseGHServerURL = "http://www.kicktheboss2.com/KTB2R/Android/";
			}
			else if (GameModel.IsIPhone() || GameModel.IsIPad())
			{
				baseGHServerURL = "http://www.kicktheboss2.com/KTB2R/IOS/";
			}
		}
		else if (GameModel.IsAndroid())
		{
			baseGHServerURL = "http://www.kicktheboss2.com/KTB2/Android/";
		}
		else if (GameModel.IsIPhone() || GameModel.IsIPad())
		{
			baseGHServerURL = "http://www.kicktheboss2.com/KTB2/IOS/";
		}
	}

	public void PromptGHID()
	{
		if (!(baseGHServerURL == string.Empty))
		{
			int num = 8;
			string gHID = GameModel.instance.playerInfo.GHID;
			if (num > gHID.Length)
			{
				num = gHID.Length;
			}
			GHTool.CreateAlertPanel(null, null, "Game Hive ID", gHID.Substring(0, num));
			string url = baseGHServerURL + "LogCustomerService.php";
			WWWForm wWWForm = new WWWForm();
			wWWForm.AddField("GHID", gHID);
			new WWW(url, wWWForm);
		}
	}

	public static string TryGettingResponseData(Dictionary<string, object> iResponse, string iKey, bool iNeedToLogError)
	{
		string result = string.Empty;
		if (iResponse == null)
		{
			Debug.LogError("Hashtable is null!");
		}
		else if (!iResponse.ContainsKey(iKey))
		{
			Debug.LogError("Dictionary does not contain:" + iKey);
		}
		else
		{
			object obj = iResponse[iKey];
			if (obj == null)
			{
				if (iNeedToLogError)
				{
					Debug.LogError("Failed to parse the json object:" + iKey);
				}
			}
			else
			{
				result = obj.ToString();
			}
		}
		return result;
	}

	public static string TryGettingResponseData(Dictionary<string, object> iResponse, string iKey)
	{
		return TryGettingResponseData(iResponse, iKey, iNeedToLogError: false);
	}

	public void SetDeviceID()
	{
		PlayerInfo playerInfo = GameModel.instance.playerInfo;
		if (GameModel.IsIPhone() || GameModel.IsIPad())
		{
			if (playerInfo.deviceID == string.Empty)
			{
				playerInfo.SetDeviceID("Editor");
			}
		}
		else if (GameModel.IsAndroid())
		{
			if (SystemInfo.deviceUniqueIdentifier != null && SystemInfo.deviceUniqueIdentifier != string.Empty)
			{
				playerInfo.SetDeviceID(SystemInfo.deviceUniqueIdentifier);
			}
			else
			{
				playerInfo.SetDeviceID("NULL_ANDROID_ID");
			}
		}
		else
		{
			playerInfo.SetDeviceID("Editor");
		}
	}

	public void UpdatePlayerInfo()
	{
		if (!(baseGHServerURL == string.Empty))
		{
			StartCoroutine(UpdatePlayerInfoEnum());
		}
	}

	private IEnumerator UpdatePlayerInfoEnum()
	{
		string url = baseGHServerURL + "PlayerLogin.php";
		if (GameModel.isTestMode)
		{
			url = baseGHServerURL + "PlayerLoginTest.php";
		}
		WWWForm form = new WWWForm();
		PlayerInfo playerInfo = GameModel.instance.playerInfo;
		StatsHandler statsHandler = GameModel.instance.statsHandler;
		form.AddField("lastStatsSubmissionTime", playerInfo.lastStatsSubmissionTime.ToString());
		form.AddField("GHID", playerInfo.GHID);
		form.AddField("deviceID", playerInfo.deviceID);
		form.AddField("deviceType", GameModel.deviceType.ToString());
		form.AddField("isRatedR", GameModel.IsRatedR().ToString());
		form.AddField("totalGameTime", playerInfo.UpdateAndGetTotalGameTime().ToString());
		form.AddField("level", playerInfo.level);
		form.AddField("totalKillCount", playerInfo.totalKillCount);
		form.AddField("objectivesCompleted", playerInfo.objectivesCompleted);
		form.AddField("stagesUnlocked", playerInfo.stagesUnlocked);
		form.AddField("totalWeaponsBought", playerInfo.totalWeaponsBought);
		form.AddField("uniqueWeaponsBought", playerInfo.uniqueWeaponsBought);
		form.AddField("totalWeaponsUpgraded", playerInfo.totalWeaponsUpgraded);
		form.AddField("uniqueWeaponsUpgraded", playerInfo.uniqueWeaponsUpgraded);
		form.AddField("coinsSpentCoinWeaponUpgrade", playerInfo.coinsSpentCoinWeaponUpgrade.ToString());
		form.AddField("coinsSpentUniqueWeaponUpgrade", playerInfo.coinsSpentUniqueWeaponUpgrade.ToString());
		form.AddField("installedDateTime", playerInfo.installedDateTime.ToString("yyyy-MM-dd HH:mm:ss"));
		form.AddField("installedVersion", playerInfo.installedVersion);
		form.AddField("appVersion", GameModel.appVersion);
		form.AddField("lastSavedVersion", playerInfo.lastSavedVersion);
		form.AddField("lastSavedDateTime", playerInfo.lastSavedDateTime.ToString("yyyy-MM-dd HH:mm:ss"));
		for (int i = 0; i < 3; i++)
		{
			form.AddField("IAP" + i, playerInfo.purchasedIAPType[i].ToString());
			form.AddField("IAP" + i + "_PlayTime", playerInfo.purchasedIAPPlayTime[i].ToString());
			form.AddField("IAP" + i + "_Level", playerInfo.purchasedIAPLevel[i]);
		}
		form.AddField("totalIAPBought", playerInfo.totalIAPBought);
		form.AddField("totalIAPSpending", playerInfo.totalIAPSpending.ToString());
		form.AddField("totalIAPSpendingInUSD", playerInfo.totalIAPSpendingInUSD.ToString());
		bool isTestUser = GameModel.isTestMode;
		if (!isTestUser)
		{
		}
		form.AddField("isTestUser", isTestUser.ToString());
		form.AddField("isJailBroken", playerInfo.isJailBroken.ToString());
		for (int j = 0; j < ChestGame.TEMPLATE_COUNT; j++)
		{
			form.AddField("chestGameTemplateDiamondSpent_" + j, statsHandler.chestGameTemplateDiamondSpent[j]);
			form.AddField("chestGameTemplatePlayCount_" + j, statsHandler.chestGameTemplatePlayCount[j]);
		}
		form.AddField("diamondsSpentTotal", (int)statsHandler.diamondsSpentTotal);
		form.AddField("diamondsSpentWeaponPartsCommon", (int)statsHandler.diamondsSpentWeaponPartsCommon);
		form.AddField("diamondsSpentWeaponPartsUnique", (int)statsHandler.diamondsSpentWeaponPartsUnique);
		form.AddField("diamondsSpentWeaponAssembleSpeedUp", (int)statsHandler.diamondsSpentWeaponAssembleSpeedUp);
		form.AddField("diamondsSpentStageBuy", (int)statsHandler.diamondsSpentStageBuy);
		form.AddField("diamondsSpentStageSpeedUp", (int)statsHandler.diamondsSpentStageSpeedUp);
		form.AddField("diamondsSpentRevive", (int)statsHandler.diamondsSpentRevive);
		form.AddField("diamondsSpentChestGamePlay", (int)statsHandler.diamondsSpentChestGamePlay);
		form.AddField("diamondsSpentBossBuy", (int)statsHandler.diamondsSpentBossBuy);
		for (int k = 0; k < ChestGame.CONTINUE_COUNT; k++)
		{
			form.AddField("diamondsSpentChestGameContinue_" + k, (int)statsHandler.diamondsSpentChestGameContinue[k]);
		}
		form.AddField("totalIAPConvert", statsHandler.totalIAPConvert);
		for (int l = 0; l < 5; l++)
		{
			form.AddField("iapConvertTypeAndNote_" + l, statsHandler.iapConvertTypeAndNote[l]);
		}
		form.AddField("totalCoinsEarnt", (int)statsHandler.totalCoinsEarnt);
		form.AddField("totalDiamondsEarnt", (int)statsHandler.totalDiamondsEarnt);
		form.AddField("totalHeartsEarnt", (int)statsHandler.totalHeartsEarnt);
		for (int m = 0; m < StatsHandler.INCOME_TYPE_COUNT; m++)
		{
			form.AddField("incomeDiamond_" + (IncomeType)m, ((int)statsHandler.diamondsEarntType[m]).ToString());
		}
		for (int n = 0; n < StatsHandler.INCOME_TYPE_COUNT; n++)
		{
			form.AddField("incomeCoin_" + (IncomeType)n, ((int)statsHandler.coinsEarntType[n]).ToString());
		}
		WWW www = new WWW(url, form);
		yield return www;
		MonoBehaviour.print(www.text);
		if (www.error != null)
		{
			yield break;
		}
		if (www.text == string.Empty)
		{
			MonoBehaviour.print("No result returned. Don't do anything...(UpdatePlayerInfoEnum)");
		}
		else if (Json.Deserialize(www.text) == null)
		{
			MonoBehaviour.print("GH:error in parsing the www.text, Probably page missing:" + url);
			MonoBehaviour.print("GH: original txt:" + www.text);
		}
		else if (Json.Deserialize(www.text) is Dictionary<string, object> responseData)
		{
			playerInfo.SetLastStatsSubmissionTime(GameModel.instance.GetCurrentDateTime());
			float pushDiamondReward = 0f;
			float pushCoinReward = 0f;
			float.TryParse(TryGettingResponseData(responseData, "DiamondRewardAmount"), out pushDiamondReward);
			float.TryParse(TryGettingResponseData(responseData, "CoinRewardAmount"), out pushCoinReward);
			int isHackerInt = 0;
			int.TryParse(TryGettingResponseData(responseData, "isHacker"), out isHackerInt);
			bool isHacker = Convert.ToBoolean(isHackerInt);
			GameModel.instance.playerInfo.setIsHacker(isHacker);
			playerInfo.SetGHID(TryGettingResponseData(responseData, "GHID"));
			if ((pushDiamondReward >= 1f || pushCoinReward > 1f) && PlayScene.instance.GetCurrentBoss() != null)
			{
				PlayScene.instance.GetCurrentBoss().AddCrownToBoss(pushCoinReward, pushDiamondReward);
			}
			MonoBehaviour.print("GH: Done updating player info");
		}
		else
		{
			MonoBehaviour.print("GH var page not reacting.- UpdatePlayerInfoEnum");
		}
	}

	public void UpdatePlayerLastRatedVersion()
	{
		if (!(baseGHServerURL == string.Empty))
		{
			string url = baseGHServerURL + "UpdateLastRatedVersion.php";
			WWWForm wWWForm = new WWWForm();
			PlayerInfo playerInfo = GameModel.instance.playerInfo;
			wWWForm.AddField("GHID", playerInfo.GHID);
			wWWForm.AddField("appVersion", GameModel.appVersion);
			new WWW(url, wWWForm);
		}
	}

	public void UpdatePlayerPushNotificationToken(string iPushNotificationToekn)
	{
		PlayerInfo playerInfo = GameModel.instance.playerInfo;
		MonoBehaviour.print("GH: Done updating push notification token:" + playerInfo.pushNotificationToken + "->" + iPushNotificationToekn);
		playerInfo.SetPushNotificationToken(iPushNotificationToekn);
		if (!(baseGHServerURL == string.Empty))
		{
			string url = baseGHServerURL + "UpdateToken.php";
			WWWForm wWWForm = new WWWForm();
			wWWForm.AddField("GHID", playerInfo.GHID);
			wWWForm.AddField("deviceToken", iPushNotificationToekn);
			new WWW(url, wWWForm);
		}
	}

	public TimeSpan GetDeviceTimeOffset()
	{
		return GameModel.instance.playerInfo?.deviceTimeOffset ?? TimeSpan.Zero;
	}

	private void SetDeviceTimeOffset(TimeSpan iTimeSpan)
	{
		GameModel.instance.UpdateTotalGameTime();
		GameModel.instance.playerInfo.UpdateDeviceTimeOffset(iTimeSpan);
		GameModel.instance.lastTimeElapsedUpdateTime = GameModel.instance.GetCurrentDateTime();
	}
}
