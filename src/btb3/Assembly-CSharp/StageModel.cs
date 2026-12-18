using System;
using System.Collections;
using System.Collections.Generic;
using MiniJSON;
using UnityEngine;

public class StageModel : MonoBehaviour
{
	public delegate void DoneArrivingStageDelegate(StageInfo iStageInfo);

	public delegate void UpdateStageArrivalTimerDelegate(StageInfo iStageInfo, string iTimer);

	private Dictionary<StageID, StageInfo> allStageInfo = new Dictionary<StageID, StageInfo>();

	private List<StageInfo> allArrivingStages = new List<StageInfo>();

	public DoneArrivingStageDelegate doneArrivingStageDelegate;

	public UpdateStageArrivalTimerDelegate updateStageArrivalTimerDelegate;

	public void Start()
	{
		StartCoroutine(CheckStageArrivingTimer());
	}

	public string GetJSONString()
	{
		Dictionary<string, object> dictionary = new Dictionary<string, object>();
		Dictionary<string, object> dictionary2 = new Dictionary<string, object>();
		foreach (StageID key in allStageInfo.Keys)
		{
			dictionary[string.Concat(key, string.Empty)] = (int)allStageInfo[key].stageState;
			dictionary2[string.Concat(key, string.Empty)] = allStageInfo[key].constructionStartTime;
		}
		Dictionary<string, object> dictionary3 = new Dictionary<string, object>();
		dictionary3["allStageState"] = dictionary;
		dictionary3["allStageConstructionStartTime"] = dictionary2;
		return Json.Serialize(dictionary3);
	}

	public void Initialize(string iJSONString)
	{
		Dictionary<string, object> dictionary = Json.Deserialize(iJSONString) as Dictionary<string, object>;
		Dictionary<string, int> iSavedStageStates = new Dictionary<string, int>();
		if (dictionary != null && dictionary.ContainsKey("allStageState"))
		{
			iSavedStageStates = GHTool.ConvertToIntDictionary(dictionary["allStageState"] as Dictionary<string, object>);
		}
		Dictionary<string, DateTime> iSavedStageConstructionStartTimes = new Dictionary<string, DateTime>();
		if (dictionary != null && dictionary.ContainsKey("allStageConstructionStartTime"))
		{
			iSavedStageConstructionStartTimes = GHTool.ConvertToTimeDictionary(dictionary["allStageConstructionStartTime"] as Dictionary<string, object>);
		}
		LoadAllStageInfo(iSavedStageStates, iSavedStageConstructionStartTimes);
	}

	private void LoadAllStageInfo(Dictionary<string, int> iSavedStageStates, Dictionary<string, DateTime> iSavedStageConstructionStartTimes)
	{
		string path = "Documents/StageInfo";
		TextAsset textAsset = (TextAsset)Resources.Load(path, typeof(TextAsset));
		if (textAsset == null)
		{
			Debug.LogError("Can't load StageInfo.txt");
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
			if (array2[0].Trim() == "StageID" || array2[0].Trim() == string.Empty)
			{
				continue;
			}
			string text3 = array2[0].Trim();
			object @enum = GHTool.GetEnum(typeof(StageID), text3);
			if (@enum == null)
			{
				Debug.LogWarning(text3 + " is not found in GHConst.StageID");
				continue;
			}
			StageID stageID = (StageID)@enum;
			float iCostCoins = (float)Convert.ToDouble(array2[2]);
			float iCostSpeedUp = (float)Convert.ToDouble(array2[3]);
			double value = Convert.ToDouble(array2[4]);
			TimeSpan iConstructionDuration = TimeSpan.FromMinutes(value);
			string[] array3 = new string[GHConst.LANGUAGE_COUNT];
			int num = 5;
			array3[0] = array2[1].Trim();
			for (int j = 1; j < GHConst.LANGUAGE_COUNT; j++)
			{
				array3[j] = array2[j + num - 1].Trim();
			}
			StageState iStageState = StageState.Locked;
			if (iSavedStageStates.ContainsKey(string.Concat(stageID, string.Empty)))
			{
				iStageState = (StageState)iSavedStageStates[string.Concat(stageID, string.Empty)];
			}
			DateTime iConstructionStartTime = new DateTime(0L);
			if (iSavedStageConstructionStartTimes.ContainsKey(string.Concat(stageID, string.Empty)))
			{
				iConstructionStartTime = iSavedStageConstructionStartTimes[string.Concat(stageID, string.Empty)];
			}
			if (stageID == StageID.Office)
			{
				iStageState = StageState.Unlocked;
			}
			StageInfo stageInfo = new StageInfo(stageID, iStageState, iCostCoins, iCostSpeedUp, iConstructionStartTime, iConstructionDuration, array3);
			allStageInfo.Add(stageInfo.stageID, stageInfo);
			if (stageInfo.stageState == StageState.Constructing)
			{
				AddToArrivingStages(stageInfo);
			}
		}
	}

	public void AddToArrivingStages(StageInfo stageInfo)
	{
		allArrivingStages.Add(stageInfo);
	}

	public StageInfo GetStageInfo(StageID iStageID)
	{
		if (allStageInfo.ContainsKey(iStageID))
		{
			return allStageInfo[iStageID];
		}
		if (iStageID == StageID.None)
		{
			Debug.LogWarning("GameMode.GetStageInfo: StageID is NONE");
			return null;
		}
		Debug.LogError(string.Concat("Cannot find stage:", iStageID, " in allStageInfo."));
		return null;
	}

	public StageInfo[] GetStageList()
	{
		StageInfo[] array = new StageInfo[allStageInfo.Count];
		allStageInfo.Values.CopyTo(array, 0);
		return array;
	}

	public bool BuyStage(StageID iStageID)
	{
		StageInfo stageInfo = GetStageInfo(iStageID);
		bool flag = stageInfo.BuyStage();
		if (flag)
		{
			AddToArrivingStages(stageInfo);
		}
		return flag;
	}

	public bool SpeedUpStage(StageID iStageID)
	{
		StageInfo stageInfo = GetStageInfo(iStageID);
		bool flag = stageInfo.UnlockStageWithSpeedUp();
		if (flag && stageInfo.stageState == StageState.Unlocked && doneArrivingStageDelegate != null)
		{
			doneArrivingStageDelegate(stageInfo);
		}
		return flag;
	}

	private IEnumerator CheckStageArrivingTimer()
	{
		while (true)
		{
			CheckArrivalStatus();
			yield return new WaitForSeconds(1f);
		}
	}

	private void CheckArrivalStatus()
	{
		int count = allArrivingStages.Count;
		for (int i = 0; i < count; i++)
		{
			if (i >= allArrivingStages.Count)
			{
				continue;
			}
			StageInfo stageInfo = allArrivingStages[i];
			if (stageInfo.IsDoneArriving() || stageInfo.stageState == StageState.Unlocked)
			{
				stageInfo.UnlockAfterConstruction();
				allArrivingStages.Remove(stageInfo);
				if (doneArrivingStageDelegate != null)
				{
					doneArrivingStageDelegate(stageInfo);
				}
			}
			else
			{
				string iTime = GHTool.ShowTimeSpan(stageInfo.GetArrivingTimeLeft());
				HUD.instance.mainMenu.UpdateStageMenuIconTimer(stageInfo.stageID, iTime);
			}
		}
	}
}
