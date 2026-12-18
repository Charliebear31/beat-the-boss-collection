using System;
using UnityEngine;

public class EggWeaponManager : WeaponManager
{
	public GameObject rottenEggPrefab;

	public float[] chanceRottenEgg = new float[2] { 0.05f, 0.1f };

	public GameObject bloodEggPrefab;

	public float[] chanceBloodEgg = new float[2] { 0.05f, 0.1f };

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
			if (GameModel.IsRatedR())
			{
				if (rottenEggPrefab != null && UnityEngine.Random.value < chanceRottenEgg[num])
				{
					gameObject2 = rottenEggPrefab;
				}
				else if (bloodEggPrefab != null && UnityEngine.Random.value < chanceBloodEgg[num])
				{
					gameObject2 = bloodEggPrefab;
				}
			}
			gameObject = ((!registerWeapon) ? (UnityEngine.Object.Instantiate(gameObject2) as GameObject) : WeaponManagerHandler.InstantiateWeapon(gameObject2));
			if (gameObject != null)
			{
				weaponScript = gameObject.GetComponent<WeaponScript>();
				WeaponScript weaponScript2 = weaponScript;
				weaponScript2.destroyWeaponDelegate = (WeaponScript.DestroyWeaponDelegate)Delegate.Combine(weaponScript2.destroyWeaponDelegate, new WeaponScript.DestroyWeaponDelegate(DestroyWeaponHandler));
				currentWeaponCount++;
				weaponScript.InitWeaponScript(iTouchedGO, iEndedPos, (WeaponLevel)num);
				LaunchWeapon(weaponScript, iEndedPos - iBeganPos, iLaunchForce, tapToAutoAim);
			}
		}
		return weaponScript;
	}
}
