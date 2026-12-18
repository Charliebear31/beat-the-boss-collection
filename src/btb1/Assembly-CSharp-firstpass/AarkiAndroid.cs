using System.Collections.Generic;
using UnityEngine;

public class AarkiAndroid
{
	private static AndroidJavaObject _plugin;

	static AarkiAndroid()
	{
		if (Application.platform != RuntimePlatform.Android)
		{
			return;
		}
		using AndroidJavaClass androidJavaClass = new AndroidJavaClass("com.prime31.AarkiPlugin");
		_plugin = androidJavaClass.CallStatic<AndroidJavaObject>("instance", new object[0]);
	}

	public static void showOfferWall(string placementId)
	{
		showOfferWall(placementId, null);
	}

	public static void showOfferWall(string placementId, Dictionary<string, string> options)
	{
		if (Application.platform == RuntimePlatform.Android)
		{
			string text = ((options != null) ? options.toJson() : string.Empty);
			_plugin.Call("showOfferWall", placementId, text);
		}
	}

	public static void setUserId(string userId)
	{
		if (Application.platform == RuntimePlatform.Android)
		{
			_plugin.Call("setUserId", userId);
		}
	}
}
