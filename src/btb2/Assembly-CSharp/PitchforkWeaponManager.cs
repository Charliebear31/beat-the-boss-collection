using System;
using UnityEngine;

public class PitchforkWeaponManager : WeaponManager
{
	public GameObject pitchfork2Prefab;

	public GameObject pitchfork3Prefab;

	private GameObject p1;

	private GameObject p2;

	private GameObject p3;

	protected override WeaponScript CreateWeapon(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float iLaunchForce, TouchType iTouchType)
	{
		WeaponScript weaponScript = null;
		int num = GetWeaponLevel();
		bool flag = p1 == null;
		bool flag2 = !flag && p2 == null && maximumCount[num] >= 2;
		bool flag3 = !flag && !flag2 && p3 == null && maximumCount[num] >= 3;
		bool flag4 = false;
		flag4 = flag || flag2 || flag3;
		if (flag4 && currentWeaponCount >= maximumCount[num] && !maxCountPreventsCreation && weaponPrefab.GetComponent<WeaponScript>() != null)
		{
			WeaponManagerHandler.RemoveWeaponGO(weaponID, weaponPrefab.GetComponent<WeaponScript>().destroyTime);
			currentWeaponCount--;
		}
		if (flag4)
		{
			GameObject gameObject = null;
			if (flag)
			{
				gameObject = (p1 = WeaponManagerHandler.InstantiateWeapon(weaponPrefab));
			}
			else if (flag2)
			{
				gameObject = (p2 = WeaponManagerHandler.InstantiateWeapon(pitchfork2Prefab));
			}
			else if (flag3)
			{
				gameObject = (p3 = WeaponManagerHandler.InstantiateWeapon(pitchfork3Prefab));
			}
			if (gameObject != null)
			{
				weaponScript = gameObject.GetComponent<WeaponScript>();
				WeaponScript weaponScript2 = weaponScript;
				weaponScript2.destroyWeaponDelegate = (WeaponScript.DestroyWeaponDelegate)Delegate.Combine(weaponScript2.destroyWeaponDelegate, new WeaponScript.DestroyWeaponDelegate(DestroyWeaponHandler));
				currentWeaponCount++;
				weaponScript.InitWeaponScript(iTouchedGO, iEndedPos, (WeaponLevel)GetWeaponLevel());
				LaunchWeapon(weaponScript, iEndedPos - iBeganPos, iLaunchForce, tapToAutoAim);
			}
		}
		return weaponScript;
	}
}
