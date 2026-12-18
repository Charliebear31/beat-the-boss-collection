using System;
using System.Collections.Generic;
using UnityEngine;

public class SkinModel : MonoBehaviour
{
	public delegate void SkinUnlockedDelegate(SkinID skinID);

	public Dictionary<SkinID, SkinInfo> allSkinInfo = new Dictionary<SkinID, SkinInfo>();

	private SkinInfo[][] skinInfoOrder = new SkinInfo[4][];

	public SkinUnlockedDelegate skinUnlockedDelegate;

	public void Initialize(SaveFile iSaveFile)
	{
		LoadAllSkinInfo();
		PlayerInfo.updateXPDelegate = (PlayerInfo.UpdateXPDelegate)Delegate.Combine(PlayerInfo.updateXPDelegate, new PlayerInfo.UpdateXPDelegate(HandlePlayerXPChange));
	}

	public SkinInfo[] GetSkinInfos()
	{
		SkinInfo[] array = new SkinInfo[allSkinInfo.Count];
		int num = 0;
		foreach (KeyValuePair<SkinID, SkinInfo> item in allSkinInfo)
		{
			array[num] = item.Value;
			num++;
		}
		return array;
	}

	public SkinInfo GetSkinInfo(SkinID iSkinID)
	{
		return allSkinInfo[iSkinID];
	}

	public SkinInfo[] GetSkinList(SkinCategory iCategory)
	{
		return skinInfoOrder[(int)iCategory];
	}

	protected void HandlePlayerXPChange(float iXP, string OldRank, bool iHasLeveledUp, bool iHasNewRank)
	{
		if (!iHasLeveledUp)
		{
			return;
		}
		foreach (KeyValuePair<SkinID, SkinInfo> item in allSkinInfo)
		{
			if (item.Value.levelToUnlock == GameModel.instance.playerModel.playerInfo.GetLevel() && skinUnlockedDelegate != null)
			{
				skinUnlockedDelegate(item.Value.skinID);
			}
		}
	}

	private void LoadAllSkinInfo()
	{
		string path = "Documents/SkinInfo";
		TextAsset textAsset = (TextAsset)Resources.Load(path, typeof(TextAsset));
		if (textAsset == null)
		{
			Debug.LogError("Can't load WeaponInfo.txt");
		}
		string text = textAsset.text;
		string[] array = text.Split('\n');
		List<SkinInfo>[] array2 = new List<SkinInfo>[4];
		for (int i = 0; i < array2.Length; i++)
		{
			array2[i] = new List<SkinInfo>();
		}
		for (int j = 1; j < array.Length; j++)
		{
			string text2 = array[j];
			if (text2.Trim() == string.Empty)
			{
				continue;
			}
			string[] array3 = GHTool.ParseRow(text2);
			if (array3[0].Trim() == "*" || array3[0].Trim() == string.Empty)
			{
				continue;
			}
			string value = array3[0].Trim();
			object @enum = GHTool.GetEnum(typeof(SkinID), value);
			if (@enum == null)
			{
				continue;
			}
			SkinID skinID = (SkinID)@enum;
			string value2 = array3[1].Trim();
			@enum = GHTool.GetEnum(typeof(SkinCategory), value2);
			if (@enum != null)
			{
				SkinCategory skinCategory = (SkinCategory)@enum;
				float iCost = (float)Convert.ToDouble(array3[2]);
				int levelToUnlock = Convert.ToInt32(array3[3]);
				bool flag = Convert.ToBoolean(Convert.ToInt16(array3[4]));
				if (flag)
				{
					Debug.Log(string.Concat(skinID, " is seventeen plus"));
				}
				int num = 5;
				string[] array4 = new string[GHConst.LANGUAGE_COUNT];
				array4[0] = array3[num].Trim();
				for (int k = 1; k < GHConst.LANGUAGE_COUNT; k++)
				{
					array4[k] = array3[k + num].Trim();
				}
				SkinInfo skinInfo = new SkinInfo(skinID, skinCategory, iCost, array4, levelToUnlock, flag);
				allSkinInfo.Add(skinID, skinInfo);
				array2[(int)skinCategory].Add(skinInfo);
			}
		}
		for (int l = 0; l < 4; l++)
		{
			List<SkinInfo> list = array2[l];
			skinInfoOrder[l] = list.ToArray();
		}
	}

	public void PrintAllSkins()
	{
		foreach (KeyValuePair<SkinID, SkinInfo> item in allSkinInfo)
		{
			MonoBehaviour.print(string.Concat(item.Key, ": ", item.Value.skinName, " --- ", item.Value.skinCategory, " --- ", item.Value.skinCost));
		}
	}
}
