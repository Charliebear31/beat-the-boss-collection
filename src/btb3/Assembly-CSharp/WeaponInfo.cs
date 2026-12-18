using System;

public class WeaponInfo
{
	public delegate void UpdatedWeaponLevelDelegate(WeaponLevel iWeaponLevel);

	public delegate void UpdatedWeaponSkinDelegate(WeaponID weaponID, SkinID newSkin);

	private string[] displayName = new string[GHConst.LANGUAGE_COUNT];

	private WeaponPartID[] weaponParts = new WeaponPartID[3];

	private int[] weaponPartsCount = new int[3];

	public UpdatedWeaponLevelDelegate updatedWeaponLevelDelegate;

	public UpdatedWeaponSkinDelegate updatedWeaponSkinDelegate;

	public WeaponID weaponID { get; private set; }

	public WeaponCategory weaponCategory { get; private set; }

	public float costCoin { get; private set; }

	public bool isRatedR { get; private set; }

	public float costUpgrade { get; private set; }

	public WeaponLevel weaponLevel { get; private set; }

	public bool isWeaponNew { get; private set; }

	public bool isWeaponUnique { get; private set; }

	public bool requiresParts { get; private set; }

	public float assembleTime { get; private set; }

	public bool isCustomizable { get; private set; }

	public SkinID skinID { get; private set; }

	public DateTime assembleStartTime { get; set; }

	public WeaponInfo(WeaponID iWeaponID, WeaponCategory iWeaponCategory, float iCostCoin, bool iIsRatedR, float iCostUpgrade, WeaponLevel iWeaponLevel, float iAssembleTime, string[] iDisplayName, DateTime iAssembleStartTime, bool iIsNewWeapon, bool iIsCustomizable, SkinID iSkinID)
	{
		weaponID = iWeaponID;
		weaponCategory = iWeaponCategory;
		costCoin = iCostCoin;
		isRatedR = iIsRatedR;
		weaponLevel = iWeaponLevel;
		assembleTime = iAssembleTime;
		costUpgrade = iCostUpgrade;
		displayName = iDisplayName;
		assembleStartTime = iAssembleStartTime;
		isWeaponNew = iIsNewWeapon;
		isCustomizable = iIsCustomizable;
		skinID = iSkinID;
	}

	public void REMOVE_LATER_SetLevel(WeaponLevel iWeaponLevel)
	{
		weaponLevel = iWeaponLevel;
	}

	public void UnlockWeapon()
	{
		if (weaponLevel != WeaponLevel.Maxed)
		{
			weaponLevel = WeaponLevel.Unlocked;
			isWeaponNew = true;
			if (updatedWeaponLevelDelegate != null)
			{
				updatedWeaponLevelDelegate(weaponLevel);
			}
			GameModel.instance.saveModel.SetNeedToSaveWeaponModel();
		}
		GameModel.instance.playerModel.playerInfo.IncrementWeaponUnlock(weaponID);
		GameModel.instance.playerModel.UpdateCoinsRate();
	}

	public void FinishAssembling()
	{
		if (weaponLevel == WeaponLevel.Locked || weaponLevel == WeaponLevel.Assembling)
		{
			CollectWeapon();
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
			GameModel.instance.playerModel.playerInfo.IncrementWeaponUpgrade(weaponID, costUpgrade);
		}
		weaponLevel = WeaponLevel.Maxed;
		if (updatedWeaponLevelDelegate != null)
		{
			updatedWeaponLevelDelegate(weaponLevel);
		}
		GameModel.instance.saveModel.SetNeedToSaveWeaponModel();
	}

	public WeaponPartID[] GetWeaponPartsID()
	{
		return weaponParts;
	}

	public int[] GetWeaponPartCounts()
	{
		return weaponPartsCount;
	}

	public string GetWeaponName()
	{
		return displayName[(int)GameModel.language];
	}

	public string GetWeaponEnglishName()
	{
		return displayName[0];
	}

	public string GetWeaponHowToGet()
	{
		return "weapon how to get";
	}

	public void SetWeaponParts(WeaponPartID iWeaponPart0, WeaponPartID iWeaponPart1, WeaponPartID iWeaponPart2, int weaponPart0Count, int weaponPart1Count, int weaponPart2Count)
	{
		weaponParts[0] = iWeaponPart0;
		weaponParts[1] = iWeaponPart1;
		weaponParts[2] = iWeaponPart2;
		weaponPartsCount[0] = weaponPart0Count;
		weaponPartsCount[1] = weaponPart1Count;
		weaponPartsCount[2] = weaponPart2Count;
		if (iWeaponPart0 != 0 || iWeaponPart1 != 0 || iWeaponPart2 != 0)
		{
			requiresParts = true;
			isWeaponUnique = true;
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

	public void SetSkinID(SkinID iSkinID)
	{
		skinID = iSkinID;
		if (updatedWeaponSkinDelegate != null)
		{
			updatedWeaponSkinDelegate(weaponID, skinID);
		}
	}

	public override string ToString()
	{
		string text = string.Concat(weaponID, ": Level(", weaponLevel, "), assembleTime(", assembleTime, "), costUpgrade(", costUpgrade, "), displayName(", displayName, "), assembleStartTime(", assembleStartTime, "), skinID(", skinID, ")");
		if (weaponParts.Length > 0)
		{
			string text2 = text;
			text = string.Concat(text2, ", weaponParts(", weaponParts[0], ":", weaponPartsCount[0], ",", weaponParts[1], ":", weaponPartsCount[1], ",", weaponParts[2], ":", weaponPartsCount[2]);
		}
		return text;
	}

	public TimeSpan GetAssembleTimeLeft()
	{
		TimeSpan timeSpan = TimeSpan.FromMinutes(assembleTime) - (GameModel.instance.GetCurrentUTCDateTime() - assembleStartTime);
		if (timeSpan < TimeSpan.FromSeconds(0.0))
		{
			timeSpan = TimeSpan.FromSeconds(0.0);
		}
		else if (timeSpan.TotalMinutes > (double)assembleTime)
		{
			timeSpan = TimeSpan.FromMinutes(assembleTime);
		}
		return timeSpan;
	}

	public float GetAssembleTimeLeftInFloat()
	{
		return 0.5f;
	}

	public bool IsAssemblingDone()
	{
		bool result = false;
		if (GetAssembleTimeLeft().TotalSeconds <= 0.0)
		{
			result = true;
		}
		return result;
	}
}
