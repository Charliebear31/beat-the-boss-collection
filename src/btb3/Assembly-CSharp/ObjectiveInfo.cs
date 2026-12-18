public class ObjectiveInfo
{
	public delegate void CompleteObjectiveDelegate(ObjectiveID iObjectiveID);

	public static CompleteObjectiveDelegate completeObjectiveDelegate;

	public ObjectiveID objectiveID { get; private set; }

	public ObjectiveCategory objectiveCategory { get; private set; }

	public ObjectiveState objectiveState { get; private set; }

	public WeaponID weapon { get; private set; }

	public string[] title { get; private set; }

	public string[] description { get; private set; }

	public int rewardCoin { get; private set; }

	public int rewardDiamond { get; private set; }

	public int rewardHeart { get; private set; }

	public int rewardXP { get; private set; }

	public int currentProgress { get; private set; }

	public int totalProgress { get; private set; }

	public int skipDiamond { get; private set; }

	public int prestigeMode { get; private set; }

	public ObjectiveInfo(ObjectiveID iObjectiveID, ObjectiveCategory iObjectiveCategory, ObjectiveState iObjectiveState, string[] iTitle, string[] iDescription, int iRewardCoin, int iRewardDiamond, int iRewardHeart, int iRewardXP, int iCurrentProgress, int iTotalProgress, int iSkipDiamond, int iPrestigeMode, WeaponID iWeapon)
	{
		objectiveID = iObjectiveID;
		objectiveCategory = iObjectiveCategory;
		objectiveState = iObjectiveState;
		weapon = iWeapon;
		title = iTitle;
		description = iDescription;
		rewardCoin = iRewardCoin;
		rewardDiamond = iRewardDiamond;
		rewardHeart = iRewardHeart;
		rewardXP = iRewardXP;
		currentProgress = iCurrentProgress;
		totalProgress = iTotalProgress;
		skipDiamond = iSkipDiamond;
		prestigeMode = iPrestigeMode;
	}

	public void HideObjective()
	{
		SetObjectiveState(ObjectiveState.Hidden);
	}

	public void StartObjective()
	{
		SetObjectiveState(ObjectiveState.InProgress);
		ObjectiveModel.instance.InitChecks();
	}

	public void SkipObjective(bool setAsLast)
	{
		SetObjectiveState(ObjectiveState.Hidden);
		if (setAsLast)
		{
			SetProgress(-1);
		}
	}

	public void CompleteObjective()
	{
		SetObjectiveState(ObjectiveState.Complete);
		if (completeObjectiveDelegate != null)
		{
			completeObjectiveDelegate(objectiveID);
		}
	}

	public void CollectObjective(bool setAsLast)
	{
		SetObjectiveState(ObjectiveState.Hidden);
		if (setAsLast)
		{
			SetProgress(-1);
		}
	}

	private void SetObjectiveState(ObjectiveState iState)
	{
		objectiveState = iState;
	}

	public void AddProgress(int amount)
	{
		currentProgress += amount;
		if (currentProgress >= totalProgress)
		{
			currentProgress = totalProgress;
			CompleteObjective();
		}
	}

	public void SetProgress(int amount)
	{
		currentProgress = amount;
		if (currentProgress >= totalProgress)
		{
			currentProgress = totalProgress;
			CompleteObjective();
		}
	}

	public void UpdateTotalProgress(int newTotal)
	{
		totalProgress = newTotal;
	}

	public string GetCurrentTitle()
	{
		return title[(int)GameModel.language];
	}

	public string GetCurrentDescription()
	{
		return description[(int)GameModel.language];
	}
}
