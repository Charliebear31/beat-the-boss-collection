public class WeaponPartInfo
{
	public delegate void WeaponPartCountChangedDelegate(WeaponPartID iWeaponPartID, int iCount);

	private float costDiamond;

	private string[] displayName;

	public static WeaponPartCountChangedDelegate weaponPartCountChangedDelegate;

	public WeaponPartID weaponPartID { get; private set; }

	public float sellPrice { get; private set; }

	public int count { get; private set; }

	public float dropChance { get; private set; }

	public WeaponPartInfo(WeaponPartID iWeaponPartID, float iCostDiamond, float iSellPrice, string[] iName, int count)
	{
		weaponPartID = iWeaponPartID;
		costDiamond = iCostDiamond;
		sellPrice = iSellPrice;
		displayName = iName;
		this.count = count;
	}

	public float GetWeaponPartDiamondWeight()
	{
		if (weaponPartID == WeaponPartID.JoeBadge)
		{
			return GameModel.instance.serverVars.joeBadgeDiamondCost;
		}
		return costDiamond;
	}

	public float GetWeaponPartDiamondCost()
	{
		if (weaponPartID == WeaponPartID.JoeBadge)
		{
			return GameModel.instance.serverVars.joeBadgeDiamondCost;
		}
		return costDiamond;
	}

	public void UpdateCountByOffset(int iOffset)
	{
		count += iOffset;
		if (weaponPartCountChangedDelegate != null)
		{
			weaponPartCountChangedDelegate(weaponPartID, count);
		}
		if (iOffset > 0)
		{
			for (int i = 0; i < iOffset; i++)
			{
				GameModel.instance.playerModel.playerInfo.IncrementTotalWeaponPartCollected();
			}
		}
	}

	public void SetDropChance(float iDropChance)
	{
		dropChance = iDropChance;
	}

	public string GetDisplayName()
	{
		return displayName[(int)GameModel.language];
	}
}
