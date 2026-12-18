using System;
using UnityEngine;

public class ScaryLanternWeaponManagerScript : WeaponManager
{
	public int torqueMultiplier = 50;

	protected override WeaponScript CreateWeapon(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float iLaunchForce, TouchType iTouchType)
	{
		if (iTouchedGO != null)
		{
			Debug.Log(iTouchedGO.gameObject.name);
		}
		WeaponScript weaponScript = null;
		int num = GetWeaponLevel();
		bool flag = false;
		if (currentWeaponCount < maximumCount[num] || maximumCount[num] < 0 || !maxCountPreventsCreation)
		{
			flag = true;
		}
		if (flag && maximumCount[num] > 0 && currentWeaponCount >= maximumCount[num] && !maxCountPreventsCreation && weaponPrefab.GetComponent<WeaponScript>() != null)
		{
			WeaponManagerHandler.RemoveWeaponGO(weaponID, weaponPrefab.GetComponent<WeaponScript>().destroyTime);
		}
		if (flag)
		{
			GameObject gameObject = null;
			gameObject = ((!registerWeapon) ? (UnityEngine.Object.Instantiate(weaponPrefab) as GameObject) : WeaponManagerHandler.InstantiateWeapon(weaponPrefab));
			if (gameObject != null)
			{
				weaponScript = gameObject.GetComponent<WeaponScript>();
				WeaponScript weaponScript2 = weaponScript;
				weaponScript2.destroyWeaponDelegate = (WeaponScript.DestroyWeaponDelegate)Delegate.Combine(weaponScript2.destroyWeaponDelegate, new WeaponScript.DestroyWeaponDelegate(DestroyWeaponHandler));
				currentWeaponCount++;
				Vector3 vector = iEndedPos - iBeganPos;
				Vector3 position = PlayScene.instance.mainCamera.transform.position;
				Vector3 zero = Vector3.zero;
				Vector3 zero2 = Vector3.zero;
				if (vector.magnitude > 0.03f)
				{
					zero = vector;
					zero2 = iEndedPos + zero.normalized * -3f;
				}
				else
				{
					if (tapToAutoAim)
					{
						BossScript boss = PlayScene.instance.GetBoss();
						Vector3 vector2 = (boss.head.transform.position - boss.body.transform.position) * UnityEngine.Random.value + boss.body.transform.position;
						zero = vector2 - iEndedPos;
					}
					else
					{
						zero = position - iEndedPos;
					}
					if (zero.y > 0f)
					{
						zero *= -1f;
					}
					zero2 = position + zero.normalized * -3f;
				}
				weaponScript.InitWeaponScript(zero2, GetWeaponLevel());
				LaunchWeapon(weaponScript, zero, launchForce, tapToAutoAim);
			}
		}
		return weaponScript;
	}

	protected override void LaunchWeapon(WeaponScript iWeaponScript, Vector3 iLaunchVector, float iLaunchForce, bool iTapToAutoAim)
	{
		Vector3 zero = Vector3.zero;
		zero = iLaunchVector;
		iWeaponScript.rigidbody.AddForce(zero.normalized * iLaunchForce, ForceMode.Acceleration);
		iWeaponScript.rigidbody.AddTorque(Vector3.forward * iLaunchForce * torqueMultiplier, ForceMode.Acceleration);
	}
}
