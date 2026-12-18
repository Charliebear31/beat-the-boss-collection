using System;
using UnityEngine;

public class ChristmasTreeWeaponManagerScript : WeaponManager
{
	public float torqueMultiplier = 0.1f;

	public float santaSlowdown = 1.5f;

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
			gameObject = ((!registerWeapon) ? (UnityEngine.Object.Instantiate(weaponPrefab) as GameObject) : WeaponManagerHandler.InstantiateWeapon(weaponPrefab));
			if (gameObject != null)
			{
				weaponScript = gameObject.GetComponent<WeaponScript>();
				WeaponScript weaponScript2 = weaponScript;
				weaponScript2.destroyWeaponDelegate = (WeaponScript.DestroyWeaponDelegate)Delegate.Combine(weaponScript2.destroyWeaponDelegate, new WeaponScript.DestroyWeaponDelegate(DestroyWeaponHandler));
				currentWeaponCount++;
				Vector3 zero = Vector3.zero;
				Vector3 zero2 = Vector3.zero;
				float orthographicSize = PlayScene.instance.mainCamera.orthographicSize;
				Vector3 vector = new Vector3(iEndedPos.x, 0f - orthographicSize, 0f);
				zero = Vector3.zero;
				zero2 = vector;
				weaponScript.InitWeaponScript(zero2, GetWeaponLevel());
				LaunchWeapon(weaponScript, zero, launchForce, tapToAutoAim);
			}
		}
		return weaponScript;
	}

	protected override void LaunchWeapon(WeaponScript iWeaponScript, Vector3 iLaunchVector, float iLaunchForce, bool iTapToAutoAim)
	{
	}
}
