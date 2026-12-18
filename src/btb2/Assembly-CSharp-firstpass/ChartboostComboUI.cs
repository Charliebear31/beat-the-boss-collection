using Prime31;
using UnityEngine;

public class ChartboostComboUI : MonoBehaviourGUI
{
	private void OnGUI()
	{
		beginColumn();
		if (GUILayout.Button("Init"))
		{
			Chartboost.init("4f7b433509b6025804000002", "dd2d41b69ac01b80f443f5b6cf06096d457f82bd", "4eed78896d9619a066000096", "c885a2a0615a1c5acb6c6f207dea3a38972bf0ec");
		}
		if (GUILayout.Button("Cache Interstitial"))
		{
			Chartboost.cacheInterstitial("Startup");
		}
		if (GUILayout.Button("Is Interstitial Cached?"))
		{
			Debug.Log("is cached: " + Chartboost.hasCachedInterstitial("Startup"));
		}
		if (GUILayout.Button("Show Interstitial"))
		{
			Chartboost.showInterstitial("Startup");
		}
		if (GUILayout.Button("Cache More Apps"))
		{
			Chartboost.cacheMoreApps("MoApps");
		}
		if (GUILayout.Button("Has Cached More Apps"))
		{
			Debug.Log("has cached more apps: " + Chartboost.hasCachedMoreApps("Startup"));
		}
		if (GUILayout.Button("Show More Apps"))
		{
			Chartboost.showMoreApps("MoApps");
		}
		endColumn();
	}

	private void OnEnable()
	{
		Chartboost.didCacheInterstitialEvent += didCacheInterstitialEvent;
		Chartboost.didFailToCacheInterstitialEvent += didFailToCacheInterstitialEvent;
		Chartboost.didFinishInterstitialEvent += didFinishInterstitialEvent;
		Chartboost.didCacheMoreAppsEvent += didCacheMoreAppsEvent;
		Chartboost.didFailToCacheMoreAppsEvent += didFailToCacheMoreAppsEvent;
		Chartboost.didFinishMoreAppsEvent += didFinishMoreAppsEvent;
	}

	private void OnDisable()
	{
		Chartboost.didCacheInterstitialEvent -= didCacheInterstitialEvent;
		Chartboost.didFailToCacheInterstitialEvent -= didFailToCacheInterstitialEvent;
		Chartboost.didFinishInterstitialEvent -= didFinishInterstitialEvent;
		Chartboost.didCacheMoreAppsEvent -= didCacheMoreAppsEvent;
		Chartboost.didFailToCacheMoreAppsEvent -= didFailToCacheMoreAppsEvent;
		Chartboost.didFinishMoreAppsEvent -= didFinishMoreAppsEvent;
	}

	private void didCacheInterstitialEvent(string location)
	{
		Debug.Log("didCacheInterstitialEvent: " + location);
	}

	private void didFailToCacheInterstitialEvent(string location)
	{
		Debug.Log("didFailToCacheInterstitialEvent: " + location);
	}

	private void didFinishInterstitialEvent(string location, string reason)
	{
		Debug.Log("didFinishInterstitialEvent. Location: " + location + ", reason: " + reason);
	}

	private void didCacheMoreAppsEvent(string location)
	{
		Debug.Log("didCacheMoreAppsEvent: " + location);
	}

	private void didFailToCacheMoreAppsEvent(string location)
	{
		Debug.Log("didFailToCacheMoreAppsEvent: " + location);
	}

	private void didFinishMoreAppsEvent(string location, string reason)
	{
		Debug.Log("didFinishMoreAppsEvent. Location: " + location + ", reason: " + reason);
	}
}
