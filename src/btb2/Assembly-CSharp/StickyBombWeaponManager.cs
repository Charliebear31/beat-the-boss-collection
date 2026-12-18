using System;
using UnityEngine;

public class StickyBombWeaponManager : WeaponManager
{
	protected override WeaponScript CreateWeapon(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float iLaunchForce, TouchType iTouchType)
	{
		WeaponScript weaponScript = null;
		int num = GetWeaponLevel();
		int num2 = 0;
		bool flag = false;
		if (currentWeaponCount < maximumCount[num] || !maxCountPreventsCreation)
		{
			flag = true;
		}
		num2 = maximumCount[num] - currentWeaponCount;
		if (num2 > 3)
		{
			num2 = 3;
		}
		if (flag && currentWeaponCount >= maximumCount[num] && !maxCountPreventsCreation && weaponPrefab.GetComponent<WeaponScript>() != null)
		{
			WeaponManagerHandler.RemoveWeaponGO(weaponID, weaponPrefab.GetComponent<WeaponScript>().destroyTime);
			currentWeaponCount--;
		}
		if (flag)
		{
			for (int i = 0; i < num2; i++)
			{
				GameObject gameObject = WeaponManagerHandler.InstantiateWeapon(weaponPrefab);
				if (gameObject != null)
				{
					weaponScript = gameObject.GetComponent<WeaponScript>();
					WeaponScript weaponScript2 = weaponScript;
					weaponScript2.destroyWeaponDelegate = (WeaponScript.DestroyWeaponDelegate)Delegate.Combine(weaponScript2.destroyWeaponDelegate, new WeaponScript.DestroyWeaponDelegate(DestroyWeaponHandler));
					currentWeaponCount++;
					weaponScript.InitWeaponScript(iTouchedGO, iEndedPos + Vector3.right * 0.2f * (i - 1), (WeaponLevel)GetWeaponLevel());
					LaunchWeapon(weaponScript, Quaternion.AngleAxis(-25f * (float)(i - 1), Vector3.forward) * (iEndedPos - iBeganPos).normalized, iLaunchForce, tapToAutoAim);
				}
			}
		}
		return weaponScript;
	}

	protected override void LaunchWeapon(WeaponScript iWeaponScript, Vector3 iLaunchVector, float iLaunchForce, bool iTapToAutoAim)
	{
		Vector3 forward = iLaunchVector;
		iWeaponScript.rigidbody.AddForce(forward.normalized * iLaunchForce, ForceMode.Acceleration);
		Quaternion rotation = Quaternion.LookRotation(forward, new Vector3(0f, 0f, -1f));
		rotation.x = 0f;
		rotation.y = 0f;
		iWeaponScript.transform.rotation = rotation;
	}
}
