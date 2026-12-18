using System;
using System.Collections.Generic;
using MiniJSON;
using UnityEngine;

public class NarratorModel : MonoBehaviour
{
	private Dictionary<NarratorMessageID, NarratorMessageInfo> allNarratorMessageInfo = new Dictionary<NarratorMessageID, NarratorMessageInfo>();

	public void Initialize(string iJSONString)
	{
		LoadAllNarratorMessageInfo(iJSONString);
	}

	private void LoadAllNarratorMessageInfo(string iJSONString)
	{
		string path = "Documents/NarratorMessagesInfo";
		TextAsset textAsset = (TextAsset)Resources.Load(path, typeof(TextAsset));
		if (textAsset == null)
		{
			Debug.LogError("Can't load NarratorMessageInfo.txt");
		}
		string text = textAsset.text;
		string[] array = text.Split('\n');
		for (int i = 1; i < array.Length; i++)
		{
			string text2 = array[i];
			if (text2.Trim() == string.Empty)
			{
				continue;
			}
			string[] array2 = GHTool.ParseRow(text2);
			if (array2[0].Trim() == "NarratorMessageID" || array2[0].Trim() == string.Empty)
			{
				continue;
			}
			string text3 = array2[0].Trim();
			object @enum = GHTool.GetEnum(typeof(NarratorMessageID), text3);
			if (@enum == null)
			{
				if (GameModel.isTestMode)
				{
					Debug.LogWarning(text3 + " is not found in GHConst.NarratorMessageID");
				}
				continue;
			}
			NarratorMessageID iNarratorMessageID = (NarratorMessageID)@enum;
			string text4 = array2[3].Trim();
			@enum = GHTool.GetEnum(typeof(NarratorMessageType), text4);
			if (@enum == null)
			{
				Debug.LogWarning(text4 + " is not found in GHConst.NarratorMessageType");
				continue;
			}
			NarratorMessageType iNarratorMessageType = (NarratorMessageType)@enum;
			int iMaxTimesCanShow = (int)Convert.ToDouble(array2[2]);
			string[] array3 = new string[GHConst.LANGUAGE_COUNT];
			int num = 5;
			array3[0] = array2[1].Trim();
			for (int j = 1; j < GHConst.LANGUAGE_COUNT; j++)
			{
				array3[j] = array2[j + num - 1].Trim();
			}
			int iTimesHasShown = 0;
			NarratorMessageInfo narratorMessageInfo = new NarratorMessageInfo(array3, iNarratorMessageID, iNarratorMessageType, iMaxTimesCanShow, iTimesHasShown);
			if (!allNarratorMessageInfo.ContainsKey(narratorMessageInfo.narratorMessageID))
			{
				allNarratorMessageInfo.Add(narratorMessageInfo.narratorMessageID, narratorMessageInfo);
			}
		}
		if (iJSONString == null || iJSONString.Length <= 0 || !(Json.Deserialize(iJSONString) is Dictionary<string, object> dictionary) || !dictionary.ContainsKey("messageShowCount"))
		{
			return;
		}
		Dictionary<string, object> dictionary2 = dictionary["messageShowCount"] as Dictionary<string, object>;
		foreach (string key in dictionary2.Keys)
		{
			int intFromDict = GHTool.GetIntFromDict(key, dictionary2);
			int result = 0;
			int.TryParse(key, out result);
			if (allNarratorMessageInfo.ContainsKey((NarratorMessageID)result))
			{
				allNarratorMessageInfo[(NarratorMessageID)result].SetTimesHasShownBySaveFile(intFromDict);
			}
		}
	}

	public string GetJSONString()
	{
		Dictionary<string, object> dictionary = new Dictionary<string, object>();
		Dictionary<string, object> dictionary2 = new Dictionary<string, object>();
		foreach (NarratorMessageID key in allNarratorMessageInfo.Keys)
		{
			int num = (int)key;
			dictionary2[num.ToString()] = allNarratorMessageInfo[key].timesHasShown;
		}
		dictionary["messageShowCount"] = dictionary2;
		return Json.Serialize(dictionary);
	}

	public NarratorMessageInfo GetNarratorMessageInfo(NarratorMessageID iNarratorMessageID)
	{
		if (allNarratorMessageInfo.ContainsKey(iNarratorMessageID))
		{
			return allNarratorMessageInfo[iNarratorMessageID];
		}
		if (iNarratorMessageID == NarratorMessageID.None)
		{
			Debug.LogWarning(string.Concat("Cannot find boss:", iNarratorMessageID, " in allNarratorMessageInfo."));
			return null;
		}
		Debug.LogError(string.Concat("Cannot find boss:", iNarratorMessageID, " in allNarratorMessageInfo."));
		return null;
	}
}
