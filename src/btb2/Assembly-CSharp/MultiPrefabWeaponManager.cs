using System;
using UnityEngine;

public class MultiPrefabWeaponManager : WeaponManager
{
	public GameObject[] weaponPrefabs;

	public bool randomWeapon = true;

	protected int currentIndex;

	protected override void Start()
	{
		base.Start();
		MonoBehaviour.print("MultiPrefabWeaponManager started");
	}

	protected override WeaponScript CreateWeapon(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float iLaunchForce, TouchType iTouchType)
	{
		GameObject prefab = GetPrefab();
		WeaponScript weaponScript = null;
		int num = GetWeaponLevel();
		bool flag = false;
		if (currentWeaponCount < maximumCount[num] || !maxCountPreventsCreation)
		{
			flag = true;
		}
		MonoBehaviour.print("multimanager current count:" + currentWeaponCount);
		if (flag && currentWeaponCount >= maximumCount[num] && !maxCountPreventsCreation && prefab.GetComponent<WeaponScript>() != null)
		{
			WeaponManagerHandler.RemoveWeaponGO(weaponID, prefab.GetComponent<WeaponScript>().destroyTime);
			currentWeaponCount--;
		}
		if (flag)
		{
			GameObject gameObject = WeaponManagerHandler.InstantiateWeapon(prefab);
			if (gameObject != null)
			{
				gameObject.name = prefab.name;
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

	protected virtual GameObject GetPrefab()
	{
		GameObject gameObject = null;
		if (randomWeapon)
		{
			gameObject = weaponPrefabs[UnityEngine.Random.Range(0, weaponPrefabs.Length)];
		}
		else
		{
			gameObject = weaponPrefabs[currentIndex];
			currentIndex++;
			currentIndex %= weaponPrefabs.Length;
		}
		return gameObject;
	}
}
