using System;
using System.Runtime.CompilerServices;
using Prime31;

public class ChartboostAndroidManager : AbstractManager
{
	[method: MethodImpl(32)]
	public static event Action<string> didCacheInterstitialEvent;

	[method: MethodImpl(32)]
	public static event Action<string> didFailToCacheInterstitialEvent;

	[method: MethodImpl(32)]
	public static event Action<string, string> didFinishInterstitialEvent;

	[method: MethodImpl(32)]
	public static event Action<string> didCacheMoreAppsEvent;

	[method: MethodImpl(32)]
	public static event Action<string> didFailToCacheMoreAppsEvent;

	[method: MethodImpl(32)]
	public static event Action<string, string> didFinishMoreAppsEvent;

	[method: MethodImpl(32)]
	public static event Action<string> didCacheRewardedVideoEvent;

	[method: MethodImpl(32)]
	public static event Action<string> didFailToLoadRewardedVideoEvent;

	[method: MethodImpl(32)]
	public static event Action<string, string> didFinishRewardedVideoEvent;

	[method: MethodImpl(32)]
	public static event Action<int> didCompleteRewardedVideoEvent;

	[method: MethodImpl(32)]
	public static event Action<string> didFailToLoadUrlEvent;

	static ChartboostAndroidManager()
	{
		AbstractManager.initialize(typeof(ChartboostAndroidManager));
	}

	public void didCacheInterstitial(string location)
	{
		if (ChartboostAndroidManager.didCacheInterstitialEvent != null)
		{
			ChartboostAndroidManager.didCacheInterstitialEvent(location);
		}
	}

	public void didFailToLoadInterstitial(string location)
	{
		if (ChartboostAndroidManager.didFailToCacheInterstitialEvent != null)
		{
			ChartboostAndroidManager.didFailToCacheInterstitialEvent(location);
		}
	}

	public void didDismissInterstitial(string location)
	{
		if (ChartboostAndroidManager.didFinishInterstitialEvent != null)
		{
			ChartboostAndroidManager.didFinishInterstitialEvent(location, "dismiss");
		}
	}

	public void didClickInterstitial(string location)
	{
		if (ChartboostAndroidManager.didFinishInterstitialEvent != null)
		{
			ChartboostAndroidManager.didFinishInterstitialEvent(location, "click");
		}
	}

	public void didCloseInterstitial(string location)
	{
		if (ChartboostAndroidManager.didFinishInterstitialEvent != null)
		{
			ChartboostAndroidManager.didFinishInterstitialEvent(location, "close");
		}
	}

	public void didCacheMoreApps(string location)
	{
		if (ChartboostAndroidManager.didCacheMoreAppsEvent != null)
		{
			ChartboostAndroidManager.didCacheMoreAppsEvent(location);
		}
	}

	public void didFailToLoadMoreApps(string location)
	{
		if (ChartboostAndroidManager.didFailToCacheMoreAppsEvent != null)
		{
			ChartboostAndroidManager.didFailToCacheMoreAppsEvent(location);
		}
	}

	public void didDismissMoreApps(string location)
	{
		if (ChartboostAndroidManager.didFinishMoreAppsEvent != null)
		{
			ChartboostAndroidManager.didFinishMoreAppsEvent(location, "dismiss");
		}
	}

	public void didCloseMoreApps(string location)
	{
		if (ChartboostAndroidManager.didFinishMoreAppsEvent != null)
		{
			ChartboostAndroidManager.didFinishMoreAppsEvent(location, "close");
		}
	}

	public void didClickMoreApps(string location)
	{
		if (ChartboostAndroidManager.didFinishMoreAppsEvent != null)
		{
			ChartboostAndroidManager.didFinishMoreAppsEvent(location, "click");
		}
	}

	public void didCacheRewardedVideo(string location)
	{
		if (ChartboostAndroidManager.didCacheRewardedVideoEvent != null)
		{
			ChartboostAndroidManager.didCacheRewardedVideoEvent(location);
		}
	}

	public void didFailToLoadRewardedVideo(string location)
	{
		if (ChartboostAndroidManager.didFailToLoadRewardedVideoEvent != null)
		{
			ChartboostAndroidManager.didFailToLoadRewardedVideoEvent(location);
		}
	}

	public void didDismissRewardedVideo(string location)
	{
		if (ChartboostAndroidManager.didFinishRewardedVideoEvent != null)
		{
			ChartboostAndroidManager.didFinishRewardedVideoEvent(location, "dismiss");
		}
	}

	public void didCloseRewardedVideo(string location)
	{
		if (ChartboostAndroidManager.didFinishRewardedVideoEvent != null)
		{
			ChartboostAndroidManager.didFinishRewardedVideoEvent(location, "close");
		}
	}

	public void didClickRewardedVideo(string location)
	{
		if (ChartboostAndroidManager.didFinishRewardedVideoEvent != null)
		{
			ChartboostAndroidManager.didFinishRewardedVideoEvent(location, "click");
		}
	}

	public void didCompleteRewardedVideo(string reward)
	{
		if (ChartboostAndroidManager.didCompleteRewardedVideoEvent != null)
		{
			ChartboostAndroidManager.didCompleteRewardedVideoEvent(int.Parse(reward));
		}
	}

	public void didFailToLoadUrl(string url)
	{
		if (ChartboostAndroidManager.didFailToLoadUrlEvent != null)
		{
			ChartboostAndroidManager.didFailToLoadUrlEvent(url);
		}
	}
}
