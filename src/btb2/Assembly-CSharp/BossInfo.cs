public class BossInfo
{
	public delegate void BossUnlockedDelegate(BossID iBossID);

	public static BossUnlockedDelegate bossUnlockedDelegate;

	public BossID bossID { get; private set; }

	public float costCoin { get; private set; }

	public float costDiamond { get; private set; }

	public int reqLevel { get; private set; }

	public StageID reqStage { get; private set; }

	public BossPurchaseState bossPurchaseState { get; private set; }

	public string[] title { get; private set; }

	public string[] description { get; private set; }

	public BossInfo(BossID iBossID, float iCostCoin, float iCostDiamond, int iRequiredLevel, StageID iRequiredStage, BossPurchaseState iBossPurchaseState, string[] iTitle)
	{
		bossID = iBossID;
		costCoin = iCostCoin;
		costDiamond = iCostDiamond;
		reqLevel = iRequiredLevel;
		reqStage = iRequiredStage;
		bossPurchaseState = iBossPurchaseState;
		title = iTitle;
		description = new string[GHConst.LANGUAGE_COUNT];
	}

	public string GetBossName()
	{
		return title[(int)GameModel.language];
	}

	public string GetBossDescription()
	{
		GHTool.Log("Boss description");
		return description[(int)GameModel.language];
	}

	public void UnlockBoss()
	{
		bossPurchaseState = BossPurchaseState.Unlocked;
		if (bossUnlockedDelegate != null)
		{
			bossUnlockedDelegate(bossID);
		}
	}
}
