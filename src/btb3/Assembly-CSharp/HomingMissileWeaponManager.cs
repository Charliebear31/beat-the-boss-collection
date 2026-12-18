using System;
using UnityEngine;

public class HomingMissileWeaponManager : WeaponManager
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
					weaponScript.InitWeaponScript(iEndedPos + Vector3.right * 0.2f * (i - 1), GetWeaponLevel());
					if (isCustomizable && weaponScript != null)
					{
						weaponScript.InitializeCustomization(currentSkin);
					}
					LaunchWeapon(weaponScript, iBeganPos - iEndedPos + Vector3.right * (i - 1), iLaunchForce, tapToAutoAim);
				}
			}
		}
		return weaponScript;
	}

	protected override void LaunchWeapon(WeaponScript iWeaponScript, Vector3 iLaunchVector, float iLaunchForce, bool iTapToAutoAim)
	{
		Vector3 zero = Vector3.zero;
		BossScript boss = PlayScene.instance.GetBoss();
		Vector3 vector = (boss.head.transform.position - boss.body.transform.position) * UnityEngine.Random.value + boss.body.transform.position;
		Vector3 position = iWeaponScript.transform.position;
		zero = position - vector + iLaunchVector;
		iWeaponScript.GetComponent<Rigidbody>().AddForce(zero.normalized * iLaunchForce, ForceMode.Acceleration);
		Quaternion rotation = Quaternion.LookRotation(zero, new Vector3(0f, 0f, -1f));
		rotation.x = 0f;
		rotation.y = 0f;
		iWeaponScript.transform.rotation = rotation;
	}
}
