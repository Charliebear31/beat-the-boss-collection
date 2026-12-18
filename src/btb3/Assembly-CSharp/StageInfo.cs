using System;
using UnityEngine;

public class StageInfo
{
	public delegate void StageStateChangedDelegate(StageID iStageID, StageState iStageState);

	public StageStateChangedDelegate stageStateChangedDelegate;

	public StageID stageID { get; private set; }

	public StageState stageState { get; private set; }

	public float costCoins { get; private set; }

	public DateTime constructionStartTime { get; private set; }

	public TimeSpan constructionDuration { get; private set; }

	public string[] title { get; private set; }

	public string[] description { get; private set; }

	public StageInfo(StageID iStageID, StageState iStageState, float iCostCoins, float iCostSpeedUp, DateTime iConstructionStartTime, TimeSpan iConstructionDuration, string[] iTitle)
	{
		stageID = iStageID;
		stageState = iStageState;
		costCoins = iCostCoins;
		constructionStartTime = iConstructionStartTime;
		constructionDuration = iConstructionDuration;
		title = iTitle;
		description = new string[GHConst.LANGUAGE_COUNT];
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

	public bool BuyStage()
	{
		bool result = false;
		if (stageState == StageState.Locked && IAPController.instance.CheckIfHaveEnoughToSpend(iIsDiamond: false, costCoins, IAPConvertType.StageCoinBuy, stageID.ToString()))
		{
			GameModel.instance.saveModel.SetNeedToSaveStageModel();
			GameModel.instance.playerModel.SpendCoins(costCoins);
			stageState = StageState.Constructing;
			constructionStartTime = GameModel.instance.GetCurrentUTCDateTime();
			result = true;
			if (stageStateChangedDelegate != null)
			{
				stageStateChangedDelegate(stageID, StageState.Constructing);
			}
		}
		return result;
	}

	public float GetCostToSpeedUp()
	{
		int num = (int)GetArrivingTimeLeft().TotalMinutes;
		return IAPController.instance.GetSpeedUpDiamondCost(num);
	}

	public bool UnlockStageWithSpeedUp()
	{
		bool result = false;
		if (stageState == StageState.Constructing && IAPController.instance.CheckIfHaveEnoughToSpend(iIsDiamond: true, GetCostToSpeedUp(), IAPConvertType.StageSpeedUp, stageID.ToString()))
		{
			GameModel.instance.playerModel.SpendDiamonds(GetCostToSpeedUp());
			result = true;
			UnlockStage();
		}
		return result;
	}

	public void UnlockAfterConstruction()
	{
		if (stageState == StageState.Constructing && IsDoneArriving())
		{
			UnlockStage();
		}
		else if (GameModel.isTestMode)
		{
			Debug.LogWarning(string.Concat("Stage:", stageID, " cannot be purchased with diamonds"));
		}
	}

	private void UnlockStage()
	{
		GameModel.instance.saveModel.SetNeedToSaveStageModel();
		stageState = StageState.Unlocked;
		if (stageStateChangedDelegate != null)
		{
			stageStateChangedDelegate(stageID, StageState.Unlocked);
		}
		GameModel.instance.playerModel.playerInfo.IncrementStageUnlockCount();
	}

	public string GetStageName()
	{
		return title[(int)GameModel.language];
	}

	public TimeSpan GetArrivingTimeLeft()
	{
		TimeSpan timeSpan = constructionDuration - (GameModel.instance.GetCurrentUTCDateTime() - constructionStartTime);
		if (timeSpan < TimeSpan.FromSeconds(0.0))
		{
			timeSpan = TimeSpan.FromSeconds(0.0);
		}
		else if (timeSpan > constructionDuration)
		{
			timeSpan = constructionDuration;
		}
		return timeSpan;
	}

	public bool IsDoneArriving()
	{
		bool result = false;
		if (GetArrivingTimeLeft().TotalSeconds <= 0.0)
		{
			result = true;
		}
		return result;
	}
}
