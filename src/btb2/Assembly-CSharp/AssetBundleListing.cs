using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class AssetBundleListing : ScriptableObject
{
	public bool gatherDependencies = true;

	public bool compressed = true;

	public List<AssetBundleEntry> assets;

	public List<Object> GetListingForPlatform(string platform)
	{
		return assets.ConvertAll(delegate(AssetBundleEntry x)
		{
			Object assetForPlatform = x.GetAssetForPlatform(platform);
			return (!assetForPlatform) ? x.GetAssetForPlatform("Default") : assetForPlatform;
		}).ToList();
	}
}
