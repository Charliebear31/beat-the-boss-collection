using System;
using UnityEngine;

[Serializable]
public class tk2dGenericIndexItem
{
	public string assetGUID;

	public string dataGUID;

	public bool managed;

	public string AssetName => "unknown";

	public tk2dGenericIndexItem(string guid)
	{
		assetGUID = guid;
	}

	public T GetAsset<T>() where T : UnityEngine.Object
	{
		return (T)null;
	}

	public T GetData<T>() where T : UnityEngine.Object
	{
		return (T)null;
	}
}
