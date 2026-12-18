using System;
using System.Runtime.CompilerServices;
using Prime31;

public class Chartboost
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

	static Chartboost()
	{
		ChartboostAndroidManager.didCacheInterstitialEvent += delegate(string location)
		{
			Chartboost.didCacheInterstitialEvent.fire(location);
		};
		ChartboostAndroidManager.didFailToCacheInterstitialEvent += delegate(string location)
		{
			Chartboost.didFailToCacheInterstitialEvent.fire(location);
		};
		ChartboostAndroidManager.didFinishInterstitialEvent += delegate(string location, string reason)
		{
			Chartboost.didFinishInterstitialEvent.fire(location, reason);
		};
		ChartboostAndroidManager.didCacheMoreAppsEvent += delegate(string location)
		{
			Chartboost.didCacheMoreAppsEvent.fire(location);
		};
		ChartboostAndroidManager.didFailToCacheMoreAppsEvent += delegate(string location)
		{
			Chartboost.didFailToCacheMoreAppsEvent.fire(location);
		};
		ChartboostAndroidManager.didFinishMoreAppsEvent += delegate(string location, string reason)
		{
			Chartboost.didFinishMoreAppsEvent.fire(location, reason);
		};
	}

	public static void init(string androidAppId, string androidAppSignature, string iosAppId, string iosAppSignature, bool shouldRequestInterstitialsInFirstSession = true)
	{
		ChartboostAndroid.init(androidAppId, androidAppSignature, shouldRequestInterstitialsInFirstSession);
	}

	public static void cacheInterstitial(string location = "None")
	{
		ChartboostAndroid.cacheInterstitial(location);
	}

	public static bool hasCachedInterstitial(string location)
	{
		return ChartboostAndroid.hasCachedInterstitial(location);
	}

	public static void showInterstitial(string location)
	{
		ChartboostAndroid.showInterstitial(location);
	}

	public static void cacheMoreApps(string location)
	{
		ChartboostAndroid.cacheMoreApps(location);
	}

	public static bool hasCachedMoreApps(string location)
	{
		return ChartboostAndroid.hasCachedMoreApps(location);
	}

	public static void showMoreApps(string location)
	{
		ChartboostAndroid.showMoreApps(location);
	}
}
