using System.Collections.Generic;
using UnityEngine;

namespace UTNotifications;

public class ManagerImpl : Manager
{
	private bool m_willHandleReceivedNotifications;

	private const float m_timeBetweenCheckingForIncomingNotifications = 0.5f;

	private float m_timeToCheckForIncomingNotifications;

	public override bool Initialize(bool willHandleReceivedNotifications, int startId = 0, bool incrementalId = false)
	{
		m_willHandleReceivedNotifications = willHandleReceivedNotifications;
		bool flag = false;
		switch (Settings.Instance.AllowUpdatingGooglePlayIfRequired)
		{
		case Settings.GooglePlayUpdatingIfRequiredMode.DISABLED:
			flag = false;
			break;
		case Settings.GooglePlayUpdatingIfRequiredMode.EVERY_INITIALIZE:
			flag = true;
			break;
		case Settings.GooglePlayUpdatingIfRequiredMode.ONCE:
			flag = PlayerPrefs.GetInt("_UT_NOTIFICATIONS_GP_UPDATING_WAS_ALLOWED", 0) == 0;
			if (flag)
			{
				PlayerPrefs.SetInt("_UT_NOTIFICATIONS_GP_UPDATING_WAS_ALLOWED", 1);
			}
			break;
		}
		try
		{
			using AndroidJavaClass androidJavaClass = new AndroidJavaClass("universal.tools.notifications.Manager");
			return androidJavaClass.CallStatic<bool>("initialize", new object[19]
			{
				Settings.Instance.PushNotificationsEnabledFirebase,
				Settings.Instance.PushNotificationsEnabledAmazon,
				Settings.Instance.FirebaseSenderID,
				willHandleReceivedNotifications,
				startId,
				incrementalId,
				(int)Settings.Instance.AndroidShowNotificationsMode,
				Settings.Instance.AndroidRestoreScheduledNotificationsAfterReboot,
				(int)Settings.Instance.AndroidNotificationsGrouping,
				Settings.Instance.AndroidShowLatestNotificationOnly,
				Settings.Instance.PushPayloadTitleFieldName,
				Settings.Instance.PushPayloadTextFieldName,
				Settings.Instance.PushPayloadUserDataParentFieldName,
				Settings.Instance.PushPayloadNotificationProfileFieldName,
				Settings.Instance.PushPayloadIdFieldName,
				Settings.Instance.PushPayloadBadgeFieldName,
				Settings.Instance.PushPayloadButtonsParentName,
				ProfilesSettingsJson(),
				flag
			});
		}
		catch (AndroidJavaException exception)
		{
			Debug.LogException(exception);
			return false;
		}
	}

	public override void PostLocalNotification(string title, string text, int id, IDictionary<string, string> userData, string notificationProfile, int badgeNumber, ICollection<Button> buttons)
	{
		try
		{
			using AndroidJavaClass androidJavaClass = new AndroidJavaClass("universal.tools.notifications.Manager");
			androidJavaClass.CallStatic("postNotification", title, text, id, ToString(ToJson(userData)), notificationProfile, badgeNumber, ToString(ToJson(buttons)));
		}
		catch (AndroidJavaException exception)
		{
			Debug.LogException(exception);
		}
	}

	public override void ScheduleNotification(int triggerInSeconds, string title, string text, int id, IDictionary<string, string> userData, string notificationProfile, int badgeNumber, ICollection<Button> buttons)
	{
		try
		{
			using AndroidJavaClass androidJavaClass = new AndroidJavaClass("universal.tools.notifications.Manager");
			androidJavaClass.CallStatic("scheduleNotification", triggerInSeconds, title, text, id, ToString(ToJson(userData)), notificationProfile, badgeNumber, ToString(ToJson(buttons)));
		}
		catch (AndroidJavaException exception)
		{
			Debug.LogException(exception);
		}
	}

	public override void ScheduleNotificationRepeating(int firstTriggerInSeconds, int intervalSeconds, string title, string text, int id, IDictionary<string, string> userData, string notificationProfile, int badgeNumber, ICollection<Button> buttons)
	{
		try
		{
			using AndroidJavaClass androidJavaClass = new AndroidJavaClass("universal.tools.notifications.Manager");
			androidJavaClass.CallStatic("scheduleNotificationRepeating", firstTriggerInSeconds, intervalSeconds, title, text, id, ToString(ToJson(userData)), notificationProfile, badgeNumber, ToString(ToJson(buttons)));
		}
		catch (AndroidJavaException exception)
		{
			Debug.LogException(exception);
		}
	}

	public override bool NotificationsEnabled()
	{
		try
		{
			using AndroidJavaClass androidJavaClass = new AndroidJavaClass("universal.tools.notifications.Manager");
			return androidJavaClass.CallStatic<bool>("notificationsEnabled", new object[0]);
		}
		catch (AndroidJavaException exception)
		{
			Debug.LogException(exception);
			return false;
		}
	}

	public override bool NotificationsAllowed()
	{
		try
		{
			using AndroidJavaClass androidJavaClass = new AndroidJavaClass("universal.tools.notifications.Manager");
			return androidJavaClass.CallStatic<bool>("notificationsAllowed", new object[0]);
		}
		catch (AndroidJavaException exception)
		{
			Debug.LogException(exception);
			return true;
		}
	}

	public override void SetNotificationsEnabled(bool enabled)
	{
		try
		{
			using AndroidJavaClass androidJavaClass = new AndroidJavaClass("universal.tools.notifications.Manager");
			androidJavaClass.CallStatic("setNotificationsEnabled", enabled);
		}
		catch (AndroidJavaException exception)
		{
			Debug.LogException(exception);
		}
	}

	public override bool PushNotificationsEnabled()
	{
		try
		{
			using AndroidJavaClass androidJavaClass = new AndroidJavaClass("universal.tools.notifications.Manager");
			return androidJavaClass.CallStatic<bool>("pushNotificationsEnabled", new object[0]) && ((Settings.Instance.PushNotificationsEnabledFirebase && androidJavaClass.CallStatic<bool>("fcmProviderAvailable", new object[1] { false })) || (Settings.Instance.PushNotificationsEnabledAmazon && androidJavaClass.CallStatic<bool>("admProviderAvailable", new object[0])));
		}
		catch (AndroidJavaException exception)
		{
			Debug.LogException(exception);
			return false;
		}
	}

	public override bool SetPushNotificationsEnabled(bool enabled)
	{
		try
		{
			using AndroidJavaClass androidJavaClass = new AndroidJavaClass("universal.tools.notifications.Manager");
			androidJavaClass.CallStatic("setPushNotificationsEnabled", enabled);
			return PushNotificationsEnabled();
		}
		catch (AndroidJavaException exception)
		{
			Debug.LogException(exception);
			return false;
		}
	}

	public override void CancelNotification(int id)
	{
		try
		{
			using AndroidJavaClass androidJavaClass = new AndroidJavaClass("universal.tools.notifications.Manager");
			androidJavaClass.CallStatic("cancelNotification", id);
		}
		catch (AndroidJavaException exception)
		{
			Debug.LogException(exception);
		}
		HideNotification(id);
	}

	public override void HideNotification(int id)
	{
		try
		{
			using AndroidJavaClass androidJavaClass = new AndroidJavaClass("universal.tools.notifications.Manager");
			androidJavaClass.CallStatic("hideNotification", id);
		}
		catch (AndroidJavaException exception)
		{
			Debug.LogException(exception);
		}
	}

	public override void HideAllNotifications()
	{
		try
		{
			using AndroidJavaClass androidJavaClass = new AndroidJavaClass("universal.tools.notifications.Manager");
			androidJavaClass.CallStatic("hideAllNotifications");
		}
		catch (AndroidJavaException exception)
		{
			Debug.LogException(exception);
		}
	}

	public override void CancelAllNotifications()
	{
		try
		{
			using AndroidJavaClass androidJavaClass = new AndroidJavaClass("universal.tools.notifications.Manager");
			androidJavaClass.CallStatic("cancelAllNotifications");
		}
		catch (AndroidJavaException exception)
		{
			Debug.LogException(exception);
		}
	}

	public override int GetBadge()
	{
		try
		{
			using AndroidJavaClass androidJavaClass = new AndroidJavaClass("universal.tools.notifications.Manager");
			return androidJavaClass.CallStatic<int>("getBadge", new object[0]);
		}
		catch (AndroidJavaException exception)
		{
			Debug.LogException(exception);
			return 0;
		}
	}

	public override void SetBadge(int bandgeNumber)
	{
		try
		{
			using AndroidJavaClass androidJavaClass = new AndroidJavaClass("universal.tools.notifications.Manager");
			androidJavaClass.CallStatic("setBadge", bandgeNumber);
		}
		catch (AndroidJavaException exception)
		{
			Debug.LogException(exception);
		}
	}

	public void _OnAndroidIdReceived(string providerAndId)
	{
		JSONNode jSONNode = JSON.Parse(providerAndId);
		if (OnSendRegistrationIdHasSubscribers())
		{
			_OnSendRegistrationId(jSONNode[0], jSONNode[1]);
		}
	}

	protected void LateUpdate()
	{
		m_timeToCheckForIncomingNotifications -= Time.unscaledDeltaTime;
		if (m_timeToCheckForIncomingNotifications > 0f)
		{
			return;
		}
		m_timeToCheckForIncomingNotifications = 0.5f;
		if (OnNotificationClickedHasSubscribers())
		{
			try
			{
				using AndroidJavaClass androidJavaClass = new AndroidJavaClass("universal.tools.notifications.Manager");
				HandleClickedNotification(androidJavaClass.CallStatic<string>("getClickedNotificationPacked", new object[0]));
			}
			catch (AndroidJavaException exception)
			{
				Debug.LogException(exception);
			}
		}
		if (!m_willHandleReceivedNotifications || !OnNotificationsReceivedHasSubscribers())
		{
			return;
		}
		try
		{
			using AndroidJavaClass androidJavaClass2 = new AndroidJavaClass("universal.tools.notifications.Manager");
			HandleReceivedNotifications(androidJavaClass2.CallStatic<string>("getReceivedNotificationsPacked", new object[0]));
		}
		catch (AndroidJavaException exception2)
		{
			Debug.LogException(exception2);
		}
	}

	protected void OnApplicationPause(bool paused)
	{
		try
		{
			using AndroidJavaClass androidJavaClass = new AndroidJavaClass("universal.tools.notifications.Manager");
			androidJavaClass.CallStatic("setBackgroundMode", paused);
		}
		catch (AndroidJavaException exception)
		{
			Debug.LogException(exception);
		}
	}

	private static JSONArray ToJson(ICollection<Button> buttons)
	{
		if (buttons == null || buttons.Count == 0)
		{
			return null;
		}
		JSONArray jSONArray = new JSONArray();
		foreach (Button button in buttons)
		{
			JSONClass jSONClass = new JSONClass();
			jSONClass.Add("title", button.title);
			JSONNode jSONNode = ToJson(button.userData);
			if (jSONNode != null)
			{
				jSONClass.Add("userData", jSONNode);
			}
			jSONArray.Add(jSONClass);
		}
		return jSONArray;
	}

	private static JSONNode ToJson(IDictionary<string, string> userData)
	{
		if (userData == null || userData.Count == 0)
		{
			return null;
		}
		JSONClass jSONClass = new JSONClass();
		foreach (KeyValuePair<string, string> userDatum in userData)
		{
			jSONClass.Add(userDatum.Key, new JSONData(userDatum.Value));
		}
		return jSONClass;
	}

	private void HandleClickedNotification(string receivedNotificationPacked)
	{
		if (!string.IsNullOrEmpty(receivedNotificationPacked))
		{
			_OnNotificationClicked(ParseReceivedNotification(JSON.Parse(receivedNotificationPacked)));
		}
	}

	private void HandleReceivedNotifications(string receivedNotificationsPacked)
	{
		if (string.IsNullOrEmpty(receivedNotificationsPacked) || receivedNotificationsPacked == "[]")
		{
			return;
		}
		List<ReceivedNotification> list = new List<ReceivedNotification>();
		JSONNode jSONNode = JSON.Parse(receivedNotificationsPacked);
		for (int i = 0; i < jSONNode.Count; i++)
		{
			JSONNode json = jSONNode[i];
			ReceivedNotification receivedNotification = ParseReceivedNotification(json);
			bool flag = false;
			for (int j = 0; j < list.Count; j++)
			{
				if (list[j].id == receivedNotification.id)
				{
					list[j] = receivedNotification;
					flag = true;
					break;
				}
			}
			if (!flag)
			{
				list.Add(receivedNotification);
			}
		}
		_OnNotificationsReceived(list);
	}

	private static ReceivedNotification ParseReceivedNotification(JSONNode json)
	{
		string value = json["title"].Value;
		string value2 = json["text"].Value;
		int asInt = json["id"].AsInt;
		string value3 = json["notificationProfile"].Value;
		int asInt2 = json["badgeNumber"].AsInt;
		JSONNode jSONNode = json["userData"];
		if (!(json["buttonIndex"] is JSONLazyCreator) && !(json["buttons"] is JSONLazyCreator))
		{
			JSONArray asArray = json["buttons"].AsArray;
			int asInt3 = json["buttonIndex"].AsInt;
			if (asArray != null && asInt3 >= 0 && asInt3 < asArray.Count)
			{
				jSONNode = asArray[asInt3]["userData"];
			}
		}
		Dictionary<string, string> dictionary;
		if (jSONNode != null && jSONNode.Count > 0)
		{
			dictionary = new Dictionary<string, string>();
			foreach (KeyValuePair<string, JSONNode> item in (JSONClass)jSONNode)
			{
				dictionary.Add(item.Key, item.Value.Value);
			}
		}
		else
		{
			dictionary = null;
		}
		return new ReceivedNotification(value, value2, asInt, dictionary, value3, asInt2);
	}

	private static string ProfilesSettingsJson()
	{
		JSONArray jSONArray = new JSONArray();
		foreach (Settings.NotificationProfile notificationProfile in Settings.Instance.NotificationProfiles)
		{
			JSONClass jSONClass = new JSONClass();
			jSONClass.Add("id", new JSONData((!(notificationProfile.profileName != "default")) ? "__default_profile" : notificationProfile.profileName));
			jSONClass.Add("name", string.IsNullOrEmpty(notificationProfile.androidChannelName) ? notificationProfile.profileName : notificationProfile.androidChannelName);
			jSONClass.Add("description", notificationProfile.androidChannelDescription ?? string.Empty);
			jSONClass.Add("high_priority", new JSONData(notificationProfile.androidHighPriority));
			if (notificationProfile.androidIconBGColorSpecified)
			{
				Color32 color = notificationProfile.androidIconBGColor;
				int aData = (color.a << 24) | (color.r << 16) | (color.g << 8) | color.b;
				jSONClass.Add("small_icon_bg_color", new JSONData(aData));
			}
			jSONArray.Add(jSONClass);
		}
		return jSONArray.ToString();
	}

	private static string ToString(object o)
	{
		return o?.ToString();
	}
}
