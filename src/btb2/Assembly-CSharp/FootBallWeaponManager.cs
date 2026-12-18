using System;
using UnityEngine;

public class FootBallWeaponManager : WeaponManager
{
	protected override WeaponScript CreateWeapon(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float iLaunchForce, TouchType iTouchType)
	{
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
			GameObject gameObject2 = weaponPrefab;
			gameObject = ((!registerWeapon) ? (UnityEngine.Object.Instantiate(gameObject2) as GameObject) : WeaponManagerHandler.InstantiateWeapon(gameObject2));
			if (gameObject != null)
			{
				weaponScript = gameObject.GetComponent<WeaponScript>();
				WeaponScript weaponScript2 = weaponScript;
				weaponScript2.destroyWeaponDelegate = (WeaponScript.DestroyWeaponDelegate)Delegate.Combine(weaponScript2.destroyWeaponDelegate, new WeaponScript.DestroyWeaponDelegate(DestroyWeaponHandler));
				currentWeaponCount++;
				weaponScript.InitWeaponScript(iTouchedGO, iEndedPos, (WeaponLevel)num);
				LaunchWeapon(weaponScript, iEndedPos - iBeganPos, iLaunchForce / 2f, tapToAutoAim);
				Vector3 torque = (iEndedPos - iBeganPos) * 10f;
				if (torque.sqrMagnitude < 0.001f)
				{
					Vector3 vector = new Vector3(UnityEngine.Random.Range(-3f, 3f), UnityEngine.Random.Range(-3f, 3f), UnityEngine.Random.Range(-3f, 3f));
					torque = vector;
				}
				gameObject.rigidbody.AddTorque(torque);
			}
		}
		return weaponScript;
	}
}
