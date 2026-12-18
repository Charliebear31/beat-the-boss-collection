public class SkinInfo
{
	public SkinID skinID { get; private set; }

	public SkinCategory skinCategory { get; private set; }

	public string skinName { get; private set; }

	public float skinCost { get; private set; }

	public int levelToUnlock { get; private set; }

	public bool isSeventeenPlus { get; private set; }

	public SkinInfo(SkinID iSkinID, SkinCategory iSkinCategory, float iCost, string[] iDisplayNames, int levelToUnlock, bool isSeventeenPlus)
	{
		skinID = iSkinID;
		skinName = iDisplayNames[0];
		skinCost = iCost;
		this.levelToUnlock = levelToUnlock;
		this.isSeventeenPlus = isSeventeenPlus;
		skinCategory = iSkinCategory;
	}

	public bool IsSkinLocked()
	{
		return GameModel.instance.playerModel.playerInfo.GetLevel() < levelToUnlock;
	}
}
