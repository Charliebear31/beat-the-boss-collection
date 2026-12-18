public class ChestContentInfo
{
	public WeaponPartID weaponPartID;

	public bool isPicked;

	public RewardType rewardType { get; private set; }

	public int count { get; private set; }

	public float chestValue { get; private set; }

	public ChestContentInfo()
	{
		rewardType = RewardType.Empty;
		count = 0;
	}

	public void SetChestContent(RewardType iRewardType, int iCount)
	{
		rewardType = iRewardType;
		count = iCount;
		switch (iRewardType)
		{
		case RewardType.Coins:
			chestValue = (float)iCount * GameModel.instance.serverVars.chestGameCoinValue;
			break;
		case RewardType.Diamonds:
			chestValue = (float)iCount * GameModel.instance.serverVars.chestGameDiamondValue;
			break;
		case RewardType.Heart:
			chestValue = (float)iCount * GameModel.instance.serverVars.chestGameHeartValue;
			break;
		}
	}

	public void SetChestContent(RewardType iRewardType, WeaponPartID iWeaponPartID)
	{
		rewardType = iRewardType;
		if (iRewardType == RewardType.WeaponPart)
		{
			weaponPartID = iWeaponPartID;
			chestValue = GameModel.instance.GetWeaponPartInfo(iWeaponPartID).costDiamond;
		}
	}

	public void SetChestContentAsEmpty()
	{
		rewardType = RewardType.Empty;
	}

	public override string ToString()
	{
		string result = string.Empty;
		if (rewardType == RewardType.Coins)
		{
			result = count + " " + Localization.GetCoinString(count);
		}
		else if (rewardType == RewardType.Diamonds)
		{
			result = count + " " + Localization.GetDiamondString(count);
		}
		else if (rewardType == RewardType.Heart)
		{
			result = count + " " + Localization.GetHeartString(count);
		}
		else if (rewardType == RewardType.WeaponPart)
		{
			result = GameModel.instance.GetWeaponPartInfo(weaponPartID).GetWeaponPartName();
		}
		else if (rewardType == RewardType.Empty)
		{
			result = string.Empty;
		}
		return result;
	}
}
