using UnityEngine;

public class GHPlugin
{
	private static AndroidJavaObject _plugin;

	static GHPlugin()
	{
	}

	public static string GetAdvertisingID()
	{
		return "Editor";
	}

	public static string GetAndroidID()
	{
		return string.Empty;
	}

	public static void ScheduleLocalAndroidNotification(int iWaitSeconds, string iTitle, string iMessage, int iNotificationId)
	{
	}
}
