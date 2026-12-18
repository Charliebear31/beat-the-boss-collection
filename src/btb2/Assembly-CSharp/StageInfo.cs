using System;
using System.Collections.Generic;
using UnityEngine;

public class StageInfo
{
	public StageID stageID { get; private set; }

	public StageState stageState { get; private set; }

	public float costCoins { get; private set; }

	public float costDiamonds { get; private set; }

	public float costSpeedUp { get; private set; }

	public List<WeaponID> reqWeapons { get; private set; }

	public int reqLevel { get; private set; }

	public StageID reqStage { get; private set; }

	public WeaponPartID[] findableWeaponParts { get; private set; }

	public DateTime constructionStartTime { get; private set; }

	public TimeSpan constructionDuration { get; private set; }

	public string[] title { get; private set; }

	public string[] description { get; private set; }

	public int[] stageSavedVars { get; private set; }

	public StageInfo(StageID iStageID, StageState iStageState, float iCostCoins, float iCostDiamonds, float iCostSpeedUp, List<WeaponID> iReqWeapons, int iReqLevel, StageID iReqStage, WeaponPartID[] iFindableWeaponParts, DateTime iConstructionStartTime, TimeSpan iConstructionDuration, string[] iTitle, int[] iStageSavedVars)
	{
		stageID = iStageID;
		stageState = iStageState;
		costCoins = iCostCoins;
		costDiamonds = iCostDiamonds;
		costSpeedUp = iCostSpeedUp;
		reqWeapons = iReqWeapons;
		reqLevel = iReqLevel;
		reqStage = iReqStage;
		findableWeaponParts = iFindableWeaponParts;
		constructionStartTime = iConstructionStartTime;
		constructionDuration = iConstructionDuration;
		title = iTitle;
		description = new string[GHConst.LANGUAGE_COUNT];
		stageSavedVars = iStageSavedVars;
	}

	public void MakeStageAvailable()
	{
		if (stageState == StageState.Unavailable)
		{
			stageState = StageState.Locked;
		}
		else
		{
			Debug.LogWarning(string.Concat("Stage:", stageID, " is not unavailable"));
		}
	}

	public void ConstructStageWithCoins()
	{
		if (stageState == StageState.Locked)
		{
			stageState = StageState.Constructing;
			constructionStartTime = GameModel.instance.GetCurrentDateTime();
			GameModel.instance.addToConstructingStages(this);
			PlayScene.instance.PreLoadStage(stageID);
		}
		else
		{
			Debug.LogWarning(string.Concat("Stage:", stageID, " cannot be purchased with coins"));
		}
	}

	public void UnlockStageWithDiamonds()
	{
		if (stageState == StageState.Locked || stageState == StageState.Unavailable)
		{
			UnlockStage();
			PlayScene.instance.PreLoadStage(stageID);
		}
		else
		{
			Debug.LogWarning(string.Concat("Stage:", stageID, " cannot be purchased with diamonds"));
		}
	}

	public void UnlockStageWithSpeedUp()
	{
		if (stageState == StageState.Constructing)
		{
			UnlockStage();
		}
		else
		{
			Debug.LogWarning(string.Concat("Stage:", stageID, " cannot be purchased with diamonds"));
		}
	}

	public void UnlockAfterConstruction()
	{
		if (stageState == StageState.Constructing && (float)((GameModel.instance.GetCurrentDateTime() - constructionStartTime).TotalSeconds / constructionDuration.TotalSeconds) >= 1f)
		{
			UnlockStage();
		}
		else
		{
			Debug.LogWarning(string.Concat("Stage:", stageID, " cannot be purchased with diamonds"));
		}
	}

	private void UnlockStage()
	{
		stageState = StageState.Unlocked;
		GHTool.Log(string.Concat("Unlock stage:", stageID, ". Also notify whoever needs to display the animation"));
		GameModel.instance.statsHandler.LogFlurryUnlockStage(stageID);
		GameModel.instance.playerInfo.IncrementStageUnlockCount();
		GameModel.instance.SaveGame();
	}

	public string GetStageName()
	{
		return title[(int)GameModel.language];
	}

	public string GetStageDescription()
	{
		return string.Empty;
	}
}
