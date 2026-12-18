using UnityEngine;

public class Reward
{
	public bool isCollected;

	public RewardID rewardID = RewardID.Coins;

	private int rewardCount = 1;

	private float weightAdjustment = 1f;

	private WeaponPartID weaponPartID;

	public Reward()
	{
	}

	public Reward(RewardID iRewardID, int iCount)
	{
		rewardID = iRewardID;
		rewardCount = iCount;
	}

	public static Reward CreateReward(Reward iReward)
	{
		Reward reward = new Reward();
		reward.rewardID = iReward.rewardID;
		reward.rewardCount = iReward.GetRewardCount();
		reward.weightAdjustment = iReward.GetWeightInDiamonds();
		reward.weaponPartID = iReward.GetWeaponPartID();
		return reward;
	}

	public static Reward CreateReward(int iIndex)
	{
		if (iIndex >= 6)
		{
			Debug.LogError("Don't use CreateReward(int iIndex) to create duplicate rewards!");
		}
		Reward reward = new Reward();
		float num = ScratchCardPanelScript.DEFAULT_SLOT_VALUES[iIndex];
		float value = Random.value;
		RewardID rewardID = RewardID.Coins;
		switch (iIndex)
		{
		case 0:
			rewardID = ((value < 0.25f) ? RewardID.Coins : ((!(value < 0.5f)) ? RewardID.JoeBadge : RewardID.Diamonds));
			break;
		case 1:
		case 8:
			rewardID = ((value < 0.25f) ? RewardID.Coins : ((!(value < 0.5f)) ? RewardID.WeaponPart : RewardID.Diamonds));
			break;
		case 2:
			rewardID = ((value < 0.33f) ? RewardID.Coins : ((!(value < 0.66f)) ? RewardID.WeaponPart : RewardID.Diamonds));
			break;
		case 3:
		case 4:
			rewardID = (((double)value < 0.25) ? RewardID.Coins : ((!((double)value < 0.5)) ? RewardID.Diamonds : RewardID.Hearts));
			break;
		case 5:
			rewardID = ((value < 0.5f) ? RewardID.Coins : RewardID.Hearts);
			break;
		}
		reward.rewardID = rewardID;
		reward.weightAdjustment = ScratchCardPanelScript.DEFAULT_SLOT_VALUES[iIndex];
		switch (rewardID)
		{
		case RewardID.Coins:
			reward.rewardCount = (int)(num * GameModel.instance.serverVars.diamondToCoinRatio);
			break;
		case RewardID.Hearts:
			reward.rewardCount = (int)(num * GameModel.instance.serverVars.diamondToHeartRatio);
			break;
		case RewardID.Diamonds:
			reward.rewardCount = (int)num;
			break;
		case RewardID.WeaponPart:
			reward.rewardCount = 1;
			reward.weaponPartID = GameModel.instance.weaponModel.GetRandomDroppedWeaponPart();
			reward.weightAdjustment = GameModel.instance.weaponModel.GetWeaponPartInfo(reward.weaponPartID).GetWeaponPartDiamondCost();
			break;
		case RewardID.JoeBadge:
			reward.rewardCount = 1;
			reward.weaponPartID = WeaponPartID.JoeBadge;
			reward.weightAdjustment = GameModel.instance.serverVars.joeBadgeDiamondWeight;
			break;
		}
		return reward;
	}

	public static Reward CreateReward(RewardID iRewardID, int iCount)
	{
		Reward reward = new Reward();
		reward.rewardID = iRewardID;
		reward.rewardCount = iCount;
		return reward;
	}

	public override string ToString()
	{
		string empty = string.Empty;
		empty = ((rewardID != RewardID.WeaponPart && rewardID != RewardID.JoeBadge) ? string.Concat(rewardID, " ", rewardCount) : string.Concat(weaponPartID, string.Empty));
		return "[" + empty + ":" + GetWeightInDiamonds() + "]";
	}

	private void SetAsWeaponPart(WeaponPartID iWeaponPartID, float iWeightAdjustment)
	{
		rewardID = RewardID.WeaponPart;
		rewardCount = 1;
		weaponPartID = iWeaponPartID;
		weightAdjustment = iWeightAdjustment;
	}

	public void SetWeightAdjustment(float iWeightAdjustment)
	{
		weightAdjustment = iWeightAdjustment;
	}

	public RewardID GetRewardID()
	{
		return rewardID;
	}

	public int GetRewardCount()
	{
		return rewardCount;
	}

	public WeaponPartID GetWeaponPartID()
	{
		return weaponPartID;
	}

	public float GetWeightInDiamonds()
	{
		return weightAdjustment;
	}

	public bool Matches(Reward comp)
	{
		return GetWeightInDiamonds() == comp.GetWeightInDiamonds();
	}
}
