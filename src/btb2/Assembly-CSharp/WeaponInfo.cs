using System;

public class WeaponInfo
{
	public delegate void UpdatedWeaponLevelDelegate(WeaponLevel iWeaponLevel);

	private string[] displayName = new string[GHConst.LANGUAGE_COUNT];

	private WeaponPartID[] weaponParts = new WeaponPartID[3];

	public UpdatedWeaponLevelDelegate updatedWeaponLevelDelegate;

	public WeaponID weaponID { get; private set; }

	public WeaponCategory weaponCategory { get; private set; }

	public float costCoin { get; private set; }

	public bool isRatedR { get; private set; }

	public float costUpgrade { get; private set; }

	public WeaponLevel weaponLevel { get; private set; }

	public bool isWeaponNew { get; private set; }

	public WeaponUniqueness weaponUniqueness { get; private set; }

	public bool requiresParts { get; private set; }

	public float assembleTime { get; private set; }

	public DateTime assembleStartTime { get; set; }

	public WeaponInfo(WeaponID iWeaponID, WeaponCategory iWeaponCategory, float iCostCoin, bool iIsRatedR, float iCostUpgrade, WeaponLevel iWeaponLevel, WeaponUniqueness iWeaponUniqueness, float iAssembleTime, string[] iDisplayName, DateTime iAssembleStartTime, bool iIsNewWeapon)
	{
		weaponID = iWeaponID;
		weaponCategory = iWeaponCategory;
		costCoin = iCostCoin;
		isRatedR = iIsRatedR;
		weaponLevel = iWeaponLevel;
		weaponUniqueness = iWeaponUniqueness;
		assembleTime = iAssembleTime;
		costUpgrade = iCostUpgrade;
		displayName = iDisplayName;
		assembleStartTime = iAssembleStartTime;
		isWeaponNew = iIsNewWeapon;
	}

	public void REMOVE_LATER_SetLevel(WeaponLevel iWeaponLevel)
	{
		weaponLevel = iWeaponLevel;
	}

	public void UnlockWeapon()
	{
		GHTool.Log("Unlocking weapon:" + weaponID);
		if (weaponLevel != WeaponLevel.Maxed)
		{
			weaponLevel = WeaponLevel.Unlocked;
			if (updatedWeaponLevelDelegate != null)
			{
				updatedWeaponLevelDelegate(weaponLevel);
			}
		}
		GameModel.instance.playerInfo.IncrementWeaponUnlock(weaponID);
		GameModel.instance.UpdateCoinsRate();
	}

	public void FinishAssembling()
	{
		if (weaponLevel == WeaponLevel.Locked || weaponLevel == WeaponLevel.Assembling)
		{
			weaponLevel = WeaponLevel.ToBeCollected;
		}
	}

	public void CollectWeapon()
	{
		UnlockWeapon();
	}

	public void StartAssembling()
	{
		weaponLevel = WeaponLevel.Assembling;
	}

	public void UpgradeWeapon()
	{
		if (weaponLevel != WeaponLevel.Maxed)
		{
			GameModel.instance.playerInfo.IncrementWeaponUpgrade(weaponID, costUpgrade);
		}
		GHTool.Log("Upgrading weapon:" + weaponID);
		weaponLevel = WeaponLevel.Maxed;
		if (updatedWeaponLevelDelegate != null)
		{
			updatedWeaponLevelDelegate(weaponLevel);
		}
	}

	public WeaponPartID[] GetWeaponPartsID()
	{
		return weaponParts;
	}

	public string GetWeaponName()
	{
		return displayName[(int)GameModel.language];
	}

	public string GetWeaponHowToGet()
	{
		GHTool.Log("return weapon how to get");
		return "weapon how to get";
	}

	public void SetWeaponParts(WeaponPartID iWeaponPart0, WeaponPartID iWeaponPart1, WeaponPartID iWeaponPart2)
	{
		weaponParts[0] = iWeaponPart0;
		weaponParts[1] = iWeaponPart1;
		weaponParts[2] = iWeaponPart2;
		if (iWeaponPart0 != 0 || iWeaponPart1 != 0 || iWeaponPart2 != 0)
		{
			requiresParts = true;
		}
	}

	public WeaponPartID[] GetWeaponParts()
	{
		return weaponParts;
	}

	public void ClearNewWeaponStatus()
	{
		isWeaponNew = false;
	}
}
