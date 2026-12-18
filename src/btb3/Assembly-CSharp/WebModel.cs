using System.Collections;
using System.Collections.Generic;
using System.Text;
using MiniJSON;
using UnityEngine;

public class WebModel : MonoBehaviour
{
	public delegate void ConnectionSuccessfulDelegate(Dictionary<string, object> iResult, object iSenderID);

	public delegate void ConnectionFailedDelegate(string iErrorCode, string iErrorMessage, Dictionary<string, object> iResult, object iSenderID);

	public static string link_param_device_type = "d=";

	public static string link_param_version = "v=";

	public static string link_param_force_refresh = "r=";

	public static string ERROR_CODE_UNKNOWN = "unknown";

	public static string ERROR_CODE_NEED_TO_UPDATE = "need_update";

	public static string ERROR_CODE_REWARDS_CLAIMED = "400";

	public static string field_error_response = "_error";

	public static string field_http_code = "http_code";

	public static string field_error_message = "message";

	public static string field_receipt = "receipt";

	public static string field_product_id = "product_id";

	public static string field_verification_result = "verification_result";

	public static string field_user_id = "user_id";

	public static string field_data = "data";

	public static string field_signature = "signature";

	public static string field_testing = "testing";

	public static string field_ads_type = "ad_type";

	public static string field_reward_type = "reward_type";

	public static string field_coins = "coins";

	public static string field_diamonds = "diamonds";

	public static string field_device_id = "device_id";

	private static WebModel sharedInstance;

	public static UTF8Encoding webEncode = new UTF8Encoding();

	public ConnectionSuccessfulDelegate connectionSuccessfulDelegate;

	public ConnectionFailedDelegate connectionFailedDelegate;

	public static WebModel instance => sharedInstance;

	private void Awake()
	{
		sharedInstance = this;
	}

	private void Start()
	{
	}

	private void Update()
	{
	}

	public void SyncPlayerModel(ConnectionSuccessfulDelegate iConnectionSuccessfulHandler, ConnectionFailedDelegate iConnectionFailedHandler, object iSenderID)
	{
		if (GameModel.instance.playerModel.playerInfo.gameHiveToken == null || GameModel.instance.playerModel.playerInfo.gameHiveToken.Length < 1)
		{
			string iURL = GetBaseURL() + "resources/player";
			Hashtable syncPlayerInfoHashTable = GameModel.instance.playerModel.GetSyncPlayerInfoHashTable(iIsNewUser: true);
			OpenGHURL(iConnectionSuccessfulHandler, iConnectionFailedHandler, iURL, syncPlayerInfoHashTable, ConnectionType.POST, iSenderID);
		}
		else
		{
			string iURL2 = GetBaseURL() + "resources/player";
			Hashtable syncPlayerInfoHashTable2 = GameModel.instance.playerModel.GetSyncPlayerInfoHashTable(iIsNewUser: false);
			OpenGHURL(iConnectionSuccessfulHandler, iConnectionFailedHandler, iURL2, syncPlayerInfoHashTable2, ConnectionType.PUT, iSenderID);
		}
	}

	public void UpdateDailyFreebieCounts(ConnectionSuccessfulDelegate iConnectionSuccessfulHandler, ConnectionFailedDelegate iConnectionFailedHandler, object iSenderID)
	{
		string iURL = GetBaseURL() + "resources/daily_reward_count";
		OpenGHURL(iConnectionSuccessfulHandler, iConnectionFailedHandler, iURL, null, ConnectionType.GET, iSenderID);
	}

	public void RequestReward(string iGameHiveRewardType, ConnectionSuccessfulDelegate iConnectionSuccessfulHandler, ConnectionFailedDelegate iConnectionFailedHandler, object iSenderID)
	{
		Hashtable hashtable = new Hashtable();
		hashtable["reward_type"] = iGameHiveRewardType;
		hashtable["claim_amount"] = 1;
		string iURL = GetBaseURL() + "actions/reward/collect_daily";
		OpenGHURL(iConnectionSuccessfulHandler, iConnectionFailedHandler, iURL, hashtable, ConnectionType.POST, iSenderID);
	}

	public void SyncServerVars(ConnectionSuccessfulDelegate iConnectionSuccessfulHandler, ConnectionFailedDelegate iConnectionFailedHandler)
	{
		string iURL = GetBaseURL() + "resources/server_vars";
		OpenGHURL(iConnectionSuccessfulHandler, iConnectionFailedHandler, iURL, null, ConnectionType.GET, null);
	}

	public void LogCustomerService(ConnectionSuccessfulDelegate iConnectionSuccessfulHandler, ConnectionFailedDelegate iConnectionFailedHandler)
	{
		string iURL = GetBaseURL() + "actions/request_support";
		OpenGHURL(iConnectionSuccessfulHandler, iConnectionFailedHandler, iURL, null, ConnectionType.GET, null);
	}

	public void SendNewAdvertisingID(string iNewID, ConnectionSuccessfulDelegate iConnectionSuccessfulHandler, ConnectionFailedDelegate iConnectionFailedHandler, object iSenderID)
	{
		Hashtable hashtable = new Hashtable();
		hashtable["id"] = iNewID;
		string iURL = GetBaseURL() + "advertising_id";
		OpenGHURL(iConnectionSuccessfulHandler, iConnectionFailedHandler, iURL, hashtable, ConnectionType.POST, iSenderID);
	}

	public void GetUnreadNotifications(ConnectionSuccessfulDelegate iConnectionSuccessfulHandler, ConnectionFailedDelegate iConnectionFailedHandler)
	{
		string iURL = GetBaseURL() + "resources/unread_messages";
		OpenGHURL(iConnectionSuccessfulHandler, iConnectionFailedHandler, iURL, null, ConnectionType.GET, null);
	}

	public bool CheckAndPromptNeedToConnectToGHServer()
	{
		if (GameModel.instance.isConnectedToGHServer)
		{
			return true;
		}
		HUD.instance.panelModel.CreateConfirmationPanel(CheckAndPromptNeedToConnectToGHServerYesHandler, null, null, "Connection Failed", "Would you like to reconnect?");
		return false;
	}

	private void CheckAndPromptNeedToConnectToGHServerYesHandler(PanelScript iPanelScript)
	{
		GameModel.instance.playerModel.SyncPlayerModel(iForceToSync: true);
		GameModel.instance.SyncServerTimeOffset();
	}

	private string GetUrlParamString()
	{
		return GetUrlParamString(iNeedToForceRefresh: false);
	}

	private string GetUrlParamString(bool iNeedToForceRefresh)
	{
		string text = "t=normal";
		if (GameModel.isRatedR)
		{
			text = "t=ratedr";
		}
		return "?" + link_param_device_type + GameModel.deviceType.ToString().ToLower() + "&" + link_param_version + GameModel.appVersion.ToLower() + "&" + text + "&" + link_param_force_refresh + iNeedToForceRefresh.ToString().ToLower() + "&dummy=" + Time.time;
	}

	public void GetServerTime(ConnectionSuccessfulDelegate iConnectionSuccessfulHandler, ConnectionFailedDelegate iConnectionFailedHandler)
	{
		string iURL = GetBaseURL() + "resources/server_time";
		OpenGHURL(iConnectionSuccessfulHandler, iConnectionFailedHandler, iURL, null, ConnectionType.GET, null);
	}

	public void VerifyReceiptIOS(string iRecipt, string iProductID, string iUserID, string iData, string iSignature, int iTesting, ConnectionSuccessfulDelegate iConnectionSuccessfulHandler, ConnectionFailedDelegate iConnectionFailedHandler, object iSenderID)
	{
		Hashtable hashtable = new Hashtable();
		hashtable[field_receipt] = iRecipt;
		hashtable[field_product_id] = iProductID;
		hashtable[field_user_id] = iUserID;
		hashtable[field_data] = iData;
		hashtable[field_signature] = iSignature;
		hashtable[field_testing] = iTesting;
		string iURL = GetBaseURL() + "actions/iap_verify/ios";
		OpenGHURL(iConnectionSuccessfulHandler, iConnectionFailedHandler, iURL, hashtable, ConnectionType.POST, iSenderID);
	}

	public void VerifyReceiptAndroid(string iRecipt, string iProductID, string iUserID, string iData, string iSignature, int iTesting, ConnectionSuccessfulDelegate iConnectionSuccessfulHandler, ConnectionFailedDelegate iConnectionFailedHandler, object iSenderID)
	{
		Hashtable hashtable = new Hashtable();
		hashtable[field_receipt] = iRecipt;
		hashtable[field_product_id] = iProductID;
		hashtable[field_user_id] = iUserID;
		hashtable[field_data] = iData;
		hashtable[field_signature] = iSignature;
		hashtable[field_testing] = iTesting;
		string iURL = GetBaseURL() + "actions/iap_verify/android";
		OpenGHURL(iConnectionSuccessfulHandler, iConnectionFailedHandler, iURL, hashtable, ConnectionType.POST, iSenderID);
	}

	public void VerifyReceiptAmazon(string iRecipt, string iProductID, string iUserID, string iData, string iSignature, int iTesting, ConnectionSuccessfulDelegate iConnectionSuccessfulHandler, ConnectionFailedDelegate iConnectionFailedHandler, object iSenderID)
	{
		Hashtable hashtable = new Hashtable();
		hashtable[field_receipt] = iRecipt;
		hashtable[field_product_id] = iProductID;
		hashtable[field_user_id] = iUserID;
		hashtable[field_data] = iData;
		hashtable[field_signature] = iSignature;
		hashtable[field_testing] = iTesting;
		string iURL = GetBaseURL() + "actions/iap_verify/amazon";
		OpenGHURL(iConnectionSuccessfulHandler, iConnectionFailedHandler, iURL, hashtable, ConnectionType.POST, iSenderID);
	}

	public static string GetBaseURL()
	{
		return "http://api.beattheboss3.com/";
	}

	private void OpenGHURL(ConnectionSuccessfulDelegate iConnectionSuccessfulHandler, ConnectionFailedDelegate iConnectionFailedHandler, string iURL, Hashtable iRequestData, ConnectionType iConnectionType, object iSenderID)
	{
		OpenGHURL(iAppendUrlParam: true, iForceRefresh: false, iConnectionSuccessfulHandler, iConnectionFailedHandler, iURL, iRequestData, iConnectionType, iSenderID);
	}

	private void OpenGHURL(bool iForceRefresh, ConnectionSuccessfulDelegate iConnectionSuccessfulHandler, ConnectionFailedDelegate iConnectionFailedHandler, string iURL, Hashtable iRequestData, ConnectionType iConnectionType, object iSenderID)
	{
		OpenGHURL(iAppendUrlParam: true, iForceRefresh, iConnectionSuccessfulHandler, iConnectionFailedHandler, iURL, iRequestData, iConnectionType, iSenderID);
	}

	private void OpenGHURL(bool iAppendUrlParam, bool iForceRefresh, ConnectionSuccessfulDelegate iConnectionSuccessfulHandler, ConnectionFailedDelegate iConnectionFailedHandler, string iURL, Hashtable iRequestData, ConnectionType iConnectionType, object iSenderID)
	{
		StartCoroutine(OpenGHURLEnum(iAppendUrlParam, iForceRefresh, iConnectionSuccessfulHandler, iConnectionFailedHandler, iURL, iRequestData, iConnectionType, iSenderID));
	}

	private void OpenGHURL_Delayed(float iDelay, ConnectionSuccessfulDelegate iConnectionSuccessfulHandler, ConnectionFailedDelegate iConnectionFailedHandler, string iURL, Hashtable iRequestData, ConnectionType iConnectionType, object iSenderID)
	{
		StartCoroutine(DelayOpenGHURL(iDelay, iConnectionSuccessfulHandler, iConnectionFailedHandler, iURL, iRequestData, iConnectionType, iSenderID));
	}

	private IEnumerator DelayOpenGHURL(float iDelay, ConnectionSuccessfulDelegate iConnectionSuccessfulHandler, ConnectionFailedDelegate iConnectionFailedHandler, string iURL, Hashtable iRequestData, ConnectionType iConnectionType, object iSenderID)
	{
		yield return new WaitForSeconds(iDelay);
		OpenGHURL(iConnectionSuccessfulHandler, iConnectionFailedHandler, iURL, iRequestData, iConnectionType, iSenderID);
	}

	private IEnumerator OpenGHURLEnum(bool iAppendUrlParam, bool iNeedToForceRefresh, ConnectionSuccessfulDelegate iConnectionSuccessfulHandler, ConnectionFailedDelegate iConnectionFailedHandler, string iURL, Hashtable iRequestData, ConnectionType iConnectionType, object iSenderID)
	{
		string newURL = iURL;
		if (iAppendUrlParam)
		{
			newURL += GetUrlParamString(iNeedToForceRefresh);
		}
		bool connectionFailed2 = false;
		string errorMessage = "No Error Message";
		string errorCode = ERROR_CODE_UNKNOWN;
		Dictionary<string, object> responseData = null;
		if (GameModel.isTestMode)
		{
		}
		Hashtable headers = new Hashtable { { "Content-Type", "application/json" } };
		string auth_token = string.Empty;
		if (GameModel.instance.playerModel != null && GameModel.instance.playerModel.playerInfo != null)
		{
			auth_token = GameModel.instance.playerModel.playerInfo.gameHiveToken;
		}
		if (auth_token != null && auth_token.Length > 1)
		{
			headers.Add("Authorization", "token " + auth_token);
		}
		headers.Add("X-HTTP-Method-Override", iConnectionType.ToString());
		headers.Add("Accept", "application/vnd.gamehive.battlerun-v" + GameModel.appVersion + "+json");
		string JSONdata = string.Empty;
		if (iRequestData != null)
		{
			JSONdata = Json.Serialize(iRequestData);
		}
		byte[] rawData = new byte[1];
		if (iRequestData != null)
		{
			rawData = webEncode.GetBytes(JSONdata);
		}
		WWW www = new WWW(newURL, rawData, headers);
		yield return www;
		if (www.error == null)
		{
			if (GameModel.isTestMode)
			{
				MonoBehaviour.print(newURL + " returns:" + www.text);
			}
			if (www.text == string.Empty)
			{
				connectionFailed2 = true;
				errorMessage = "www.text is empty";
			}
			else
			{
				responseData = Json.Deserialize(www.text) as Dictionary<string, object>;
				if (responseData == null)
				{
					connectionFailed2 = true;
					errorMessage = "www.text cannot be parsed";
				}
				else
				{
					connectionFailed2 = false;
				}
			}
		}
		else
		{
			MonoBehaviour.print("Server Call Failed:" + www.error + "(" + newURL + ")");
			connectionFailed2 = true;
			errorCode = www.error;
			errorMessage = www.error;
		}
		if (!connectionFailed2 && responseData.ContainsKey(field_error_response))
		{
			Dictionary<string, object> iDictionary = responseData[field_error_response] as Dictionary<string, object>;
			errorCode = GHTool.GetStringFromDict(field_http_code, iDictionary);
			errorMessage = GHTool.GetStringFromDict(field_error_message, iDictionary);
			connectionFailed2 = true;
		}
		if (connectionFailed2)
		{
			if (iConnectionFailedHandler != null)
			{
				if (errorCode.Equals(ERROR_CODE_NEED_TO_UPDATE))
				{
					string stringFromDict = GHTool.GetStringFromDict("latest_version", responseData);
					Debug.LogError("prompt to ask player to update game to:" + stringFromDict);
				}
				else
				{
					iConnectionFailedHandler(errorCode, errorMessage, null, iSenderID);
				}
			}
		}
		else
		{
			iConnectionSuccessfulHandler?.Invoke(responseData, iSenderID);
		}
		www.Dispose();
	}
}
