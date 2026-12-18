using UnityEngine;

public class ChartboostAndroidEventListener : MonoBehaviour
{
	private void OnEnable()
	{
		ChartboostAndroidManager.didCacheInterstitialEvent += didCacheInterstitialEvent;
		ChartboostAndroidManager.didFailToCacheInterstitialEvent += didFailToLoadInterstitialEvent;
		ChartboostAndroidManager.didFinishInterstitialEvent += didFinishInterstitialEvent;
		ChartboostAndroidManager.didCacheMoreAppsEvent += didCacheMoreAppsEvent;
		ChartboostAndroidManager.didFailToCacheMoreAppsEvent += didFailToLoadMoreAppsEvent;
		ChartboostAndroidManager.didFinishMoreAppsEvent += didFinishMoreAppsEvent;
		ChartboostAndroidManager.didCacheRewardedVideoEvent += didCacheRewardedVideoEvent;
		ChartboostAndroidManager.didFailToLoadRewardedVideoEvent += didFailToLoadRewardedVideoEvent;
		ChartboostAndroidManager.didFinishRewardedVideoEvent += didFinishRewardedVideoEvent;
		ChartboostAndroidManager.didCompleteRewardedVideoEvent += didCompleteRewardedVideoEvent;
		ChartboostAndroidManager.didFailToLoadUrlEvent += didFailToLoadUrlEvent;
	}

	private void OnDisable()
	{
		ChartboostAndroidManager.didCacheInterstitialEvent -= didCacheInterstitialEvent;
		ChartboostAndroidManager.didFailToCacheInterstitialEvent -= didFailToLoadInterstitialEvent;
		ChartboostAndroidManager.didFinishInterstitialEvent -= didFinishInterstitialEvent;
		ChartboostAndroidManager.didCacheMoreAppsEvent -= didCacheMoreAppsEvent;
		ChartboostAndroidManager.didFailToCacheMoreAppsEvent -= didFailToLoadMoreAppsEvent;
		ChartboostAndroidManager.didFinishMoreAppsEvent -= didFinishMoreAppsEvent;
		ChartboostAndroidManager.didCacheRewardedVideoEvent -= didCacheRewardedVideoEvent;
		ChartboostAndroidManager.didFailToLoadRewardedVideoEvent -= didFailToLoadRewardedVideoEvent;
		ChartboostAndroidManager.didFinishRewardedVideoEvent -= didFinishRewardedVideoEvent;
		ChartboostAndroidManager.didCompleteRewardedVideoEvent -= didCompleteRewardedVideoEvent;
		ChartboostAndroidManager.didFailToLoadUrlEvent -= didFailToLoadUrlEvent;
	}

	private void didCacheInterstitialEvent(string location)
	{
		Debug.Log("didCacheInterstitialEvent: " + location);
	}

	private void didFailToLoadInterstitialEvent(string location)
	{
		Debug.Log("didFailToLoadInterstitialEvent: " + location);
	}

	private void didFinishInterstitialEvent(string location, string reason)
	{
		Debug.Log("didFinishInterstitialEvent. Location: " + location + ", reason: " + reason);
	}

	private void didCacheMoreAppsEvent(string location)
	{
		Debug.Log("didCacheMoreAppsEvent: " + location);
	}

	private void didFailToLoadMoreAppsEvent(string location)
	{
		Debug.Log("didFailToLoadMoreAppsEvent: " + location);
	}

	private void didFinishMoreAppsEvent(string location, string reason)
	{
		Debug.Log("didFinishMoreAppsEvent. Location: " + location + ", reason: " + reason);
	}

	private void didCacheRewardedVideoEvent(string location)
	{
		Debug.Log("didCacheRewardedVideoEvent: " + location);
	}

	private void didFailToLoadRewardedVideoEvent(string location)
	{
		Debug.Log("didFailToLoadRewardedVideoEvent: " + location);
	}

	private void didFinishRewardedVideoEvent(string location, string reason)
	{
		Debug.Log("didFinishRewardedVideoEvent. Location: " + location + ", reason: " + reason);
	}

	private void didCompleteRewardedVideoEvent(int reward)
	{
		Debug.Log("didCompleteRewardedVideoEvent. Reward: " + reward);
	}

	private void didFailToLoadUrlEvent(string url)
	{
		Debug.Log("didFailToLoadUrlEvent: " + url);
	}
}
