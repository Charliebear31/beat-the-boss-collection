using System;
using UnityEngine;

public class FistMissileWeaponManager : WeaponManager
{
	private const int OBJECTIVE_DODGE_WEAPON_COUNT = 5;

	private const float OBJECTIVE_DODGE_TIME = 5f;

	protected override WeaponScript CreateWeapon(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float iLaunchForce, TouchType iTouchType)
	{
		WeaponScript weaponScript = base.CreateWeapon(iTouchedGO, iBeganPos, iEndedPos, iLaunchForce, iTouchType);
		if (weaponScript != null && weaponID == WeaponID.FistMissile)
		{
			FistMissileWeaponScript obj = (FistMissileWeaponScript)weaponScript;
			obj.missileHitDelegate = (FistMissileWeaponScript.MissileHitDelegate)Delegate.Combine(obj.missileHitDelegate, new FistMissileWeaponScript.MissileHitDelegate(MissileHitHandler));
		}
		if (currentWeaponCount >= 5)
		{
			Invoke("CheckWeaponCount", 5f);
		}
		return weaponScript;
	}

	private void MissileHitHandler()
	{
		CancelInvoke("CheckWeaponCount");
		if (currentWeaponCount >= 5)
		{
			Invoke("CheckWeaponCount", 5f);
		}
	}

	protected override void DestroyWeaponHandler(WeaponScript iWeaponScript)
	{
		base.DestroyWeaponHandler(iWeaponScript);
		FistMissileWeaponScript obj = (FistMissileWeaponScript)iWeaponScript;
		obj.missileHitDelegate = (FistMissileWeaponScript.MissileHitDelegate)Delegate.Remove(obj.missileHitDelegate, new FistMissileWeaponScript.MissileHitDelegate(MissileHitHandler));
		if (currentWeaponCount < 5)
		{
			CancelInvoke("CheckWeaponCount");
		}
	}

	private void CheckWeaponCount()
	{
		if (currentWeaponCount >= 5)
		{
			if (GameModel.isTestMode)
			{
				Debug.Log("Objective Complete: Spawn at least 5 fist missiles and don't let boss get hit for 5 seconds.");
			}
			ObjectiveModel.instance.AddToObjective(ObjectiveID.ObjTrivia1, 1);
		}
	}
}
