using System;
using System.Collections.Generic;
using MiniJSON;
using UTNotifications;
using UnityEngine;

public class NotificationModel : MonoBehaviour
{
	private static NotificationModel sharedInstance;

	public static NotificationModel instance => sharedInstance;

	private void Awake()
	{
		sharedInstance = this;
		Manager.Instance.Initialize(willHandleReceivedNotifications: false);
	}

	private void Start()
	{
		PlayerModel.playerSyncedDelegate = (PlayerModel.PlayerSyncedDelegate)Delegate.Combine(PlayerModel.playerSyncedDelegate, new PlayerModel.PlayerSyncedDelegate(PlayerSyncedHandler));
	}

	private void Update()
	{
	}

	public void Initialize()
	{
	}

	public void TestHandleMessage()
	{
		Dictionary<string, object> dictionary = new Dictionary<string, object>();
		dictionary[WebModel.field_ads_type] = "tapjoy";
		dictionary[WebModel.field_coins] = 30;
		dictionary[WebModel.field_diamonds] = 5;
		HandleMessage("reward_message", dictionary);
	}

	public void TestHandleMessage2()
	{
		Dictionary<string, object> dictionary = new Dictionary<string, object>();
		dictionary[WebModel.field_coins] = 30;
		dictionary[WebModel.field_diamonds] = 100;
		HandleMessage("crown_boss", dictionary);
	}

	private void HandleMessage(string iType, Dictionary<string, object> payload)
	{
		Debug.Log("Received " + iType + ":" + Json.Serialize(payload));
		switch (iType)
		{
		case "system_message":
		{
			SoundManager.instance.PlaySound(SoundEnum.soundNotificationLoud);
			string stringFromDict2 = GHTool.GetStringFromDict("message_title", payload);
			string stringFromDict3 = GHTool.GetStringFromDict("message_body", payload);
			HUD.instance.panelModel.CreateAlertPanel(stringFromDict2, stringFromDict3);
			break;
		}
		case "reward_message":
		{
			SoundManager.instance.PlaySound(SoundEnum.soundNotificationLoud);
			string stringFromDict = GHTool.GetStringFromDict(WebModel.field_ads_type, payload);
			int intFromDict3 = GHTool.GetIntFromDict(WebModel.field_coins, payload);
			int intFromDict4 = GHTool.GetIntFromDict(WebModel.field_diamonds, payload);
			AdsModel.instance.RewardPlayer(stringFromDict, intFromDict3, intFromDict4);
			break;
		}
		case "crown_boss":
		{
			SoundManager.instance.PlaySound(SoundEnum.soundNotificationLoud);
			int intFromDict = GHTool.GetIntFromDict(WebModel.field_coins, payload);
			int intFromDict2 = GHTool.GetIntFromDict(WebModel.field_diamonds, payload);
			GameModel.instance.instantBattleModel.AddCrownToBossByServer(intFromDict, intFromDict2);
			break;
		}
		case "shut_down_game":
			Application.Quit();
			break;
		}
	}

	public void GetUnreadNotifications()
	{
		if (GameModel.instance.playerModel.playerInfoSynced)
		{
			WebModel.instance.GetUnreadNotifications(UnreadMessageReceivedHandler, UnreadMessageReceiveFailedHandler);
		}
	}

	protected void UnreadMessageReceivedHandler(Dictionary<string, object> iResult, object iSenderID)
	{
		if (GameModel.isTestMode)
		{
			Debug.Log("GH:UnreadMessageReceivedHandler:" + Json.Serialize(iResult));
		}
		if (!iResult.ContainsKey("messages"))
		{
			return;
		}
		List<object> list = (List<object>)iResult["messages"];
		foreach (object item in list)
		{
			Dictionary<string, object> dictionary = (Dictionary<string, object>)item;
			string stringFromDict = GHTool.GetStringFromDict("type", dictionary);
			Dictionary<string, object> payload = (Dictionary<string, object>)dictionary["payload"];
			HandleMessage(stringFromDict, payload);
		}
	}

	protected void UnreadMessageReceiveFailedHandler(string iErrorCode, string iErrorMessage, Dictionary<string, object> iResult, object iSenderID)
	{
		if (GameModel.isTestMode)
		{
			Debug.LogError("GH:UnreadMessageReceiveFailedHandler(" + iErrorCode + ")" + iErrorMessage);
		}
	}

	private void PlayerSyncedHandler(bool iFirstTimeSynced)
	{
		GetUnreadNotifications();
	}
}
