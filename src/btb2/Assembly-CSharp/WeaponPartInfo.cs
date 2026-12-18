public class WeaponPartInfo
{
	public delegate void UpdatedWeaponPartCountDelegate(WeaponPartID iWeaponPartID);

	private string[] displayName = new string[GHConst.LANGUAGE_COUNT];

	public UpdatedWeaponPartCountDelegate updatedWeaponPartCountDelegate;

	public WeaponPartID weaponPartID { get; private set; }

	public float costDiamond { get; private set; }

	public float sellPrice { get; private set; }

	public int count { get; private set; }

	public bool hasFound { get; private set; }

	public WeaponPartRareness rareness { get; private set; }

	public bool isRare { get; private set; }

	public bool isPirateOnly { get; private set; }

	public bool canDropByBoss { get; private set; }

	public WeaponPartInfo(WeaponPartID iWeaponPartID, float iCostDiamond, int iCount, bool iHasFound, bool iIsRare, bool iIsPirateOnly, string[] iDisplayName)
	{
		weaponPartID = iWeaponPartID;
		costDiamond = iCostDiamond;
		count = iCount;
		hasFound = iHasFound;
		sellPrice = iCostDiamond * (float)GameModel.instance.serverVars.numCoinsPerDiamondSell;
		isRare = iIsRare;
		isPirateOnly = iIsPirateOnly;
		SetRareness();
		displayName = iDisplayName;
	}

	private void SetRareness()
	{
		rareness = WeaponPartRareness.Common;
		if (isRare)
		{
			rareness = WeaponPartRareness.Rare;
		}
		if (isPirateOnly)
		{
			rareness = WeaponPartRareness.Legendary;
		}
		if (!isPirateOnly)
		{
			canDropByBoss = true;
		}
		else
		{
			canDropByBoss = false;
		}
	}

	public void IncrementCount()
	{
		count++;
		GameModel.instance.playerInfo.IncrementTotalWeaponPartCollected();
		if (updatedWeaponPartCountDelegate != null)
		{
			updatedWeaponPartCountDelegate(weaponPartID);
		}
		GameModel.instance.SaveGame();
	}

	public void DecrementCount()
	{
		count--;
		if (updatedWeaponPartCountDelegate != null)
		{
			updatedWeaponPartCountDelegate(weaponPartID);
		}
	}

	public void MakeWeaponPartFound()
	{
		hasFound = true;
	}

	public string GetWeaponPartName()
	{
		return displayName[(int)GameModel.language];
	}
}
