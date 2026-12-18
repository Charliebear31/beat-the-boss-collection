using Prime31;
using UnityEngine;

public class ChartboostUIManager : MonoBehaviourGUI
{
	private void OnGUI()
	{
		beginColumn();
		if (GUILayout.Button("Init"))
		{
			ChartboostAndroid.init("4f7b433509b6025804000002", "dd2d41b69ac01b80f443f5b6cf06096d457f82bd");
		}
		if (GUILayout.Button("Use Activities for Adverts"))
		{
			ChartboostAndroid.setImpressionsUseActivities(impressionsUseActivities: true);
		}
		if (GUILayout.Button("Cache Interstitial"))
		{
			ChartboostAndroid.cacheInterstitial("ItemStore");
		}
		if (GUILayout.Button("Is Interstitial Cached?"))
		{
			Debug.Log("is cached: " + ChartboostAndroid.hasCachedInterstitial("ItemStore"));
		}
		if (GUILayout.Button("Show Interstitial"))
		{
			ChartboostAndroid.showInterstitial("ItemStore");
		}
		if (GUILayout.Button("Cache More Apps"))
		{
			ChartboostAndroid.cacheMoreApps("Startup");
		}
		if (GUILayout.Button("Has Cached More Apps"))
		{
			Debug.Log("has cached more apps: " + ChartboostAndroid.hasCachedMoreApps("Startup"));
		}
		if (GUILayout.Button("Show More Apps"))
		{
			ChartboostAndroid.showMoreApps("Startup");
		}
		endColumn(hasSecondColumn: true);
		if (GUILayout.Button("Cache Rewarded Video"))
		{
			ChartboostAndroid.cacheRewardedVideo("VideoSpot");
		}
		if (GUILayout.Button("Has Cached Rewarded Video"))
		{
			Debug.Log("has cached rewarded video: " + ChartboostAndroid.hasCachedRewardedVideo("VideoSpot"));
		}
		if (GUILayout.Button("Show Rewarded Video"))
		{
			ChartboostAndroid.showRewardedVideo("VideoSpot");
		}
		endColumn();
	}
}
