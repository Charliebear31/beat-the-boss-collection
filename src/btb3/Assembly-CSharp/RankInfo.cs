public class RankInfo
{
	private string[] fullRankTitle;

	private string[] rankTitle;

	public int level { get; private set; }

	public int rewardDiamonds { get; private set; }

	public float levelUpCostDiamonds { get; private set; }

	public float xpToLevelUp { get; private set; }

	public RankInfo(int iLevel, string[] iFullRankTitle, string[] iRankTitle, int iRewardDiamonds, float iLevelUpCostDiamonds, float iXpToLevelUp)
	{
		level = iLevel;
		fullRankTitle = iFullRankTitle;
		rankTitle = iRankTitle;
		rewardDiamonds = iRewardDiamonds;
		levelUpCostDiamonds = iLevelUpCostDiamonds;
		xpToLevelUp = iXpToLevelUp;
	}

	public string GetFullRankTitle()
	{
		return fullRankTitle[(int)GameModel.language];
	}

	public string GetRankTitle()
	{
		return rankTitle[(int)GameModel.language];
	}
}
