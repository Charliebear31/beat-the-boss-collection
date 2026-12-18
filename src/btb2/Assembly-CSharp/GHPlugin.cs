using UnityEngine;

public class GHPlugin
{
	private static AndroidJavaObject _plugin;

	static GHPlugin()
	{
		if (Application.platform != RuntimePlatform.Android)
		{
			return;
		}
		using AndroidJavaClass androidJavaClass = new AndroidJavaClass("com.gamehivecorp.kicktheboss2.GHPlugin");
		_plugin = androidJavaClass.CallStatic<AndroidJavaObject>("init", new object[0]);
	}

	public static void GetPhotoAlbumPath()
	{
		if (Application.platform == RuntimePlatform.Android)
		{
			_plugin.CallStatic("GetPhotoAlbumPath");
		}
	}

	public static void GetCameraPhotoPath()
	{
		if (Application.platform == RuntimePlatform.Android)
		{
			_plugin.CallStatic("GetCameraPhotoPath");
		}
	}
}
