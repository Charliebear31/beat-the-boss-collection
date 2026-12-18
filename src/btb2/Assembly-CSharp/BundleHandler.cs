using System.Collections;
using UnityEngine;

public class BundleHandler : MonoBehaviour
{
	private Hashtable stageBundleURLMap = new Hashtable();

	private Hashtable stageBundlePrefabMap = new Hashtable();

	private Hashtable stageLoadedBundles = new Hashtable();

	private Hashtable stageLoadingBundles = new Hashtable();

	private Hashtable stageBundleVersionMap = new Hashtable();

	private string bundleTypeDirectory = string.Empty;

	private float stageloadPercentage;

	private bool isLoadingStage;

	public GameObject loadingWindow;

	private void Start()
	{
		InitStageBundleMaps();
		InitAssetBundleTypeDirectory();
	}

	private void Update()
	{
	}

	private void InitAssetBundleTypeDirectory()
	{
		bundleTypeDirectory = "Android/";
	}

	private void InitStageBundleMaps()
	{
	}

	public bool IsStageBundled(StageID iStageID)
	{
		return stageBundleURLMap.ContainsKey(iStageID);
	}

	public GameObject CreateLoadingScreen()
	{
		if (loadingWindow != null)
		{
			return Object.Instantiate(loadingWindow, new Vector3(0f, 0f, -11f), Quaternion.identity) as GameObject;
		}
		return null;
	}

	public void LoadingScreenFailedNotify(LoadingScreenScript iLoadingScreen)
	{
		iLoadingScreen.hasFailedToLoad = true;
	}

	public bool IsStageLoading()
	{
		return isLoadingStage;
	}

	public float GetStageLoadingPercentage()
	{
		return stageloadPercentage;
	}

	public bool IsStageLoadable(StageID iStageID)
	{
		if (IsStageBundled(iStageID))
		{
			bool flag = false;
			bool flag2 = false;
			int version = (int)stageBundleVersionMap[iStageID];
			flag = GameModel.instance.serverHandler.isConnectedToGHServer;
			flag2 = Caching.IsVersionCached((string)stageBundleURLMap[iStageID], version);
			MonoBehaviour.print("is map cached: " + flag2);
			MonoBehaviour.print("has internet: " + flag);
			if (flag || flag2)
			{
				return true;
			}
			MonoBehaviour.print("no internet and no cache available");
			GameModel.instance.serverHandler.CheckConnectionToGHServer();
			return false;
		}
		return true;
	}

	public void InitStagePreload(StageID iStageID)
	{
		if (IsStageBundled(iStageID) && IsStageLoadable(iStageID))
		{
			StartCoroutine(PreloadStageBundle(iStageID));
		}
	}

	public void RequestStageFromBundle(StageID iStageID)
	{
		isLoadingStage = true;
		if (stageLoadingBundles.ContainsKey(iStageID))
		{
			if ((bool)stageLoadingBundles[iStageID])
			{
				StartCoroutine(AysyncWaitSpawnStageFromMemory(iStageID));
			}
			else
			{
				StartCoroutine(SpawnStageFromMemory(iStageID));
			}
		}
		else if (stageLoadedBundles.ContainsKey(iStageID))
		{
			StartCoroutine(SpawnStageFromMemory(iStageID));
		}
		else
		{
			StartCoroutine(SpawnStageFromCache(iStageID));
		}
	}

	private IEnumerator PreloadStageBundle(StageID iStageID)
	{
		MonoBehaviour.print("attempting to preload bundle");
		stageLoadingBundles[iStageID] = true;
		int bundleVersion = (int)stageBundleVersionMap[iStageID];
		using WWW www = WWW.LoadFromCacheOrDownload(GHConst.Bundle_URL_Home + bundleTypeDirectory + bundleVersion + "/Stage/" + (string)stageBundleURLMap[iStageID], bundleVersion);
		yield return www;
		if (www.error != null)
		{
			MonoBehaviour.print("could not load from path");
			stageLoadingBundles.Remove(iStageID);
			www.Dispose();
			GHTool.CreateAlertPanel(Localization.GetLocalizedString(51), Localization.GetLocalizedString(133));
		}
		else
		{
			AssetBundle bundle = www.assetBundle;
			www.Dispose();
			stageLoadedBundles[iStageID] = bundle;
			stageLoadingBundles[iStageID] = false;
		}
	}

	private IEnumerator SpawnStageFromCache(StageID iStageID)
	{
		isLoadingStage = true;
		while (!Caching.ready)
		{
			MonoBehaviour.print("cache not ready");
			yield return new WaitForSeconds(0.1f);
		}
		GameObject myloader = CreateLoadingScreen();
		int bundleVersion = (int)stageBundleVersionMap[iStageID];
		int lastGoodVersion = 0;
		bool failedToLoad = false;
		bool skipCorruptionCheck = false;
		switch (iStageID)
		{
		case StageID.HauntedHouse:
			lastGoodVersion = GameModel.instance.GetStageSavedVar(iStageID, StageSavedVar.PlaygroundTestPylonFlicked);
			break;
		case StageID.Garage:
			lastGoodVersion = GameModel.instance.GetStageSavedVar(iStageID, StageSavedVar.PlaygroundTestPylonFlicked);
			break;
		case StageID.Arcade:
			lastGoodVersion = GameModel.instance.GetStageSavedVar(iStageID, StageSavedVar.ArcadeLastGoodBundleVersion);
			break;
		case StageID.Spaceship:
			lastGoodVersion = GameModel.instance.GetStageSavedVar(iStageID, StageSavedVar.PlaygroundSeasawPartCollect);
			break;
		case StageID.Hallway:
			lastGoodVersion = GameModel.instance.GetStageSavedVar(iStageID, StageSavedVar.HallwayLastGoodBundleVersion);
			break;
		}
		if (lastGoodVersion < 0)
		{
			Caching.CleanCache();
		}
		else if (bundleVersion == lastGoodVersion)
		{
			skipCorruptionCheck = true;
		}
		else if (lastGoodVersion == 0 || bundleVersion > lastGoodVersion)
		{
			switch (iStageID)
			{
			case StageID.HauntedHouse:
				GameModel.instance.SetStageSavedVar(iStageID, StageSavedVar.PlaygroundTestPylonFlicked, -1);
				break;
			case StageID.Garage:
				GameModel.instance.SetStageSavedVar(iStageID, StageSavedVar.PlaygroundTestPylonFlicked, -1);
				break;
			case StageID.Arcade:
				GameModel.instance.SetStageSavedVar(iStageID, StageSavedVar.ArcadeLastGoodBundleVersion, -1);
				break;
			case StageID.Spaceship:
				GameModel.instance.SetStageSavedVar(iStageID, StageSavedVar.PlaygroundSeasawPartCollect, -1);
				break;
			case StageID.Hallway:
				GameModel.instance.SetStageSavedVar(iStageID, StageSavedVar.HallwayLastGoodBundleVersion, -1);
				break;
			}
			GameModel.instance.SaveGame();
		}
		MonoBehaviour.print(GHConst.Bundle_URL_Home + bundleTypeDirectory + bundleVersion + "/Stage/" + (string)stageBundleURLMap[iStageID]);
		using WWW www = WWW.LoadFromCacheOrDownload(GHConst.Bundle_URL_Home + bundleTypeDirectory + bundleVersion + "/Stage/" + (string)stageBundleURLMap[iStageID], bundleVersion);
		MonoBehaviour.print(Application.persistentDataPath);
		bool isInternetInterrupted = false;
		float downloadTimer = 0f;
		while (!www.isDone)
		{
			stageloadPercentage = www.progress / 2f;
			yield return new WaitForSeconds(0.1f);
			downloadTimer += 0.1f;
			if (downloadTimer > 5f)
			{
				GameModel.instance.serverHandler.CheckConnectionToGHServer();
				yield return new WaitForSeconds(1f);
				if (!GameModel.instance.serverHandler.isConnectedToGHServer)
				{
					isInternetInterrupted = true;
					break;
				}
				downloadTimer = 0f;
			}
		}
		if (www.error != null || isInternetInterrupted)
		{
			MonoBehaviour.print("could not load from path");
			if (www.error != null)
			{
				www.Dispose();
			}
			PlayScene.instance.LoadDefaultStage();
			LoadingScreenFailedNotify(myloader.GetComponent<LoadingScreenScript>());
			GHTool.CreateAlertPanel(Localization.GetLocalizedString(51), Localization.GetLocalizedString(133));
			isLoadingStage = false;
			failedToLoad = true;
		}
		else
		{
			AssetBundle bundle = www.assetBundle;
			www.Dispose();
			stageLoadedBundles[iStageID] = bundle;
			if (bundle != null)
			{
				MonoBehaviour.print("bundle retrieved, loading asset from bundle");
				AssetBundleRequest request = bundle.LoadAsync((string)stageBundlePrefabMap[iStageID], typeof(GameObject));
				while (!request.isDone)
				{
					stageloadPercentage = request.progress / 2f + 0.5f;
					yield return new WaitForSeconds(0.1f);
				}
				PlayScene.instance.LoadStageFromAssetBundleRequested(request, iStageID);
			}
			else
			{
				MonoBehaviour.print("Cannot find StagePrefab to load!");
				Debug.LogError("Cannot find StagePrefab to load!");
				PlayScene.instance.LoadDefaultStage();
				LoadingScreenFailedNotify(myloader.GetComponent<LoadingScreenScript>());
				failedToLoad = true;
			}
			isLoadingStage = false;
			MonoBehaviour.print("stage loaded");
		}
		yield return new WaitForSeconds(1f);
		stageloadPercentage = 0f;
		if (!failedToLoad)
		{
			lastGoodVersion = bundleVersion;
		}
		if (!skipCorruptionCheck)
		{
			switch (iStageID)
			{
			case StageID.HauntedHouse:
				GameModel.instance.SetStageSavedVar(iStageID, StageSavedVar.PlaygroundTestPylonFlicked, lastGoodVersion);
				break;
			case StageID.Garage:
				GameModel.instance.SetStageSavedVar(iStageID, StageSavedVar.PlaygroundTestPylonFlicked, lastGoodVersion);
				break;
			case StageID.Arcade:
				GameModel.instance.SetStageSavedVar(iStageID, StageSavedVar.ArcadeLastGoodBundleVersion, lastGoodVersion);
				break;
			case StageID.Spaceship:
				GameModel.instance.SetStageSavedVar(iStageID, StageSavedVar.PlaygroundSeasawPartCollect, lastGoodVersion);
				break;
			case StageID.Hallway:
				GameModel.instance.SetStageSavedVar(iStageID, StageSavedVar.HallwayLastGoodBundleVersion, lastGoodVersion);
				break;
			}
			GameModel.instance.SaveGame();
		}
		yield return www;
	}

	private IEnumerator SpawnStageFromMemory(StageID iStageID)
	{
		PlaySceneController.SetTouchEnabled(iEnable: false);
		if (stageLoadedBundles[iStageID] != null)
		{
			MonoBehaviour.print("bundle retrieved, loading asset from bundle");
			AssetBundle memoryBundle = stageLoadedBundles[iStageID] as AssetBundle;
			AssetBundleRequest request = memoryBundle.LoadAsync((string)stageBundlePrefabMap[iStageID], typeof(GameObject));
			while (!request.isDone)
			{
				yield return new WaitForSeconds(0.1f);
			}
			PlayScene.instance.LoadStageFromAssetBundleRequested(request, iStageID);
		}
		else
		{
			MonoBehaviour.print("Cannot find StagePrefab to load!");
			Debug.LogError("Cannot find StagePrefab to load!");
		}
		isLoadingStage = false;
		stageloadPercentage = 0f;
		yield return new WaitForSeconds(0.2f);
		PlaySceneController.SetTouchEnabled(iEnable: true);
	}

	private IEnumerator AysyncWaitSpawnStageFromMemory(StageID iStageID)
	{
		GameObject myloader = CreateLoadingScreen();
		bool hasFailed = false;
		float downloadTimer = 0f;
		while ((bool)stageLoadingBundles[iStageID] && !hasFailed)
		{
			if (!stageLoadingBundles.Contains(iStageID))
			{
				hasFailed = true;
			}
			yield return new WaitForSeconds(0.5f);
			downloadTimer += 0.5f;
			if (downloadTimer > 5f)
			{
				GameModel.instance.serverHandler.CheckConnectionToGHServer();
				yield return new WaitForSeconds(1f);
				if (!GameModel.instance.serverHandler.isConnectedToGHServer)
				{
					hasFailed = true;
					break;
				}
				downloadTimer = 0f;
			}
		}
		if (hasFailed)
		{
			PlayScene.instance.LoadDefaultStage();
			LoadingScreenFailedNotify(myloader.GetComponent<LoadingScreenScript>());
			GHTool.CreateAlertPanel(Localization.GetLocalizedString(51), Localization.GetLocalizedString(133));
		}
		else if (stageLoadedBundles[iStageID] != null)
		{
			MonoBehaviour.print("bundle retrieved, loading asset from bundle");
			AssetBundle memoryBundle = stageLoadedBundles[iStageID] as AssetBundle;
			AssetBundleRequest request = memoryBundle.LoadAsync((string)stageBundlePrefabMap[iStageID], typeof(GameObject));
			while (!request.isDone)
			{
				stageloadPercentage = request.progress;
				yield return new WaitForSeconds(0.1f);
			}
			PlayScene.instance.LoadStageFromAssetBundleRequested(request, iStageID);
		}
		else
		{
			MonoBehaviour.print("Cannot find StagePrefab to load!");
			Debug.LogError("Cannot find StagePrefab to load!");
			PlayScene.instance.LoadDefaultStage();
			LoadingScreenFailedNotify(myloader.GetComponent<LoadingScreenScript>());
		}
		isLoadingStage = false;
		stageloadPercentage = 0f;
	}
}
