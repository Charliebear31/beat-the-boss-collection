using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[Serializable]
public class AssetBundleEntry
{
	public string name = string.Empty;

	public List<PlatformAssetPair> platformToAsset = new List<PlatformAssetPair>();

	public void Add(UnityEngine.Object obj, string platform)
	{
		if (name == string.Empty)
		{
			name = obj.name;
		}
		PlatformAssetPair platformAssetPair = platformToAsset.FirstOrDefault((PlatformAssetPair x) => x.platform == platform);
		if (platformAssetPair == null)
		{
			platformAssetPair = new PlatformAssetPair();
			platformToAsset.Add(platformAssetPair);
		}
		platformAssetPair.platform = platform;
		platformAssetPair.asset = obj;
	}

	public UnityEngine.Object GetAssetForPlatform(string platform)
	{
		if (platformToAsset == null)
		{
			platformToAsset = new List<PlatformAssetPair>();
		}
		return platformToAsset.FirstOrDefault((PlatformAssetPair x) => x.platform == platform)?.asset;
	}
}
