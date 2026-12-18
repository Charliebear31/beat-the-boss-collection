using UnityEngine;

public class ObjectiveInfo
{
	public delegate void CompleteObjectiveDelegate(ObjectiveID iObjectiveID);

	public delegate void CollectRewardNowDelegate(ObjectiveID iObjectiveID);

	public static CompleteObjectiveDelegate completeObjectiveDelegate;

	public static CollectRewardNowDelegate collectRewardNowDelegate;

	public ObjectiveID objectiveID { get; private set; }

	public ObjectiveState objectiveState { get; private set; }

	public string[] title { get; private set; }

	public string[] description { get; private set; }

	public int rewardCoin { get; private set; }

	public int rewardDiamond { get; private set; }

	public int rewardHeart { get; private set; }

	public int rewardXP { get; private set; }

	public BossID bossFace { get; private set; }

	public int objectiveCompleteCount { get; set; }

	public ObjectiveInfo(ObjectiveID iObjectiveID, ObjectiveState iObjectiveState, string[] iTitle, string[] iDescription, int iRewardCoin, int iRewardDiamond, int iRewardHeart, int iRewardXP, BossID iBossFace, int iObjectiveCompleteCount)
	{
		objectiveID = iObjectiveID;
		objectiveState = iObjectiveState;
		title = iTitle;
		description = iDescription;
		rewardCoin = iRewardCoin;
		rewardDiamond = iRewardDiamond;
		rewardHeart = iRewardHeart;
		rewardXP = iRewardXP;
		bossFace = iBossFace;
		objectiveCompleteCount = iObjectiveCompleteCount;
	}

	public void UnlockObjective()
	{
		if (objectiveState != 0)
		{
			Debug.LogWarning("Objective Was not Locked");
		}
		objectiveState = ObjectiveState.Unlocked;
	}

	public void ShowObjective()
	{
		if (objectiveState != ObjectiveState.Unlocked)
		{
			Debug.LogWarning("Objective was Completed, Locked or already being Shown:" + objectiveID);
		}
		objectiveState = ObjectiveState.Showing;
	}

	public void CompleteObjective()
	{
		if (objectiveState != ObjectiveState.Showing)
		{
			Debug.LogWarning("Objective Was Not Being Showns");
		}
		objectiveState = ObjectiveState.Completed;
		if (completeObjectiveDelegate != null)
		{
			completeObjectiveDelegate(objectiveID);
		}
		GameModel.instance.playerInfo.IncrementObjectiveCount();
		GameModel.instance.statsHandler.LogFlurryCompleteObjective(objectiveID);
	}

	public void CollectObjectiveReward()
	{
		if (objectiveState != ObjectiveState.Collected)
		{
			Debug.LogWarning("Objective Was Not Completed");
		}
		objectiveState = ObjectiveState.Collected;
		if (collectRewardNowDelegate != null)
		{
			collectRewardNowDelegate(objectiveID);
		}
	}

	public string GetObjectiveTitle()
	{
		return title[(int)GameModel.language];
	}

	public string GetObjectiveDescription()
	{
		return description[(int)GameModel.language];
	}
}
