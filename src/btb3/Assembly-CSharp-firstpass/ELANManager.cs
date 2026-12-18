using System.Collections.Generic;
using UnityEngine;

public class ELANManager
{
	private static AndroidJavaObject playerActivityContext = null;

	private static List<int> currentNotificationIDs = new List<int>();

	public static int SendNotification(string title, string message, long delay)
	{
		if (playerActivityContext == null)
		{
			AndroidJavaClass androidJavaClass = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
			playerActivityContext = androidJavaClass.GetStatic<AndroidJavaObject>("currentActivity");
		}
		AndroidJavaClass androidJavaClass2 = new AndroidJavaClass("com.CFM.ELAN.ELANManager");
		int num = (int)(Time.time * 1000f) + Random.Range(0, 1073741823);
		if (androidJavaClass2 != null)
		{
			androidJavaClass2.CallStatic("FireNotification", playerActivityContext, title, message, delay, num);
			if (delay > 0)
			{
				currentNotificationIDs.Add(num);
			}
		}
		return num;
	}

	public static void ScheduleRepeatingNotification(string title, string message, long delay, long rep)
	{
		if (playerActivityContext == null)
		{
			AndroidJavaClass androidJavaClass = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
			playerActivityContext = androidJavaClass.GetStatic<AndroidJavaObject>("currentActivity");
		}
		new AndroidJavaClass("com.CFM.ELAN.ELANManager")?.CallStatic("ScheduleRepeatingNotification", playerActivityContext, title, message, delay, rep);
	}

	public static void CancelRepeatingNotification()
	{
		if (playerActivityContext == null)
		{
			AndroidJavaClass androidJavaClass = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
			playerActivityContext = androidJavaClass.GetStatic<AndroidJavaObject>("currentActivity");
		}
		new AndroidJavaClass("com.CFM.ELAN.ELANManager")?.CallStatic("CancelRepeatingNotification", playerActivityContext);
	}

	public static void CancelAllNotifications()
	{
		if (currentNotificationIDs.Count == 0)
		{
			return;
		}
		List<int> list = new List<int>();
		list.AddRange(currentNotificationIDs);
		foreach (int item in list)
		{
			CancelLocalNotification(item);
		}
		CancelRepeatingNotification();
	}

	public static void CancelLocalNotification(int nID)
	{
		if (playerActivityContext == null)
		{
			AndroidJavaClass androidJavaClass = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
			playerActivityContext = androidJavaClass.GetStatic<AndroidJavaObject>("currentActivity");
		}
		AndroidJavaClass androidJavaClass2 = new AndroidJavaClass("com.CFM.ELAN.ELANManager");
		if (androidJavaClass2 != null)
		{
			androidJavaClass2.CallStatic("CancelNotification", playerActivityContext, nID);
			currentNotificationIDs.Remove(nID);
		}
	}
}
