using System;
using UnityEngine;

public class FireballWeaponManager : WeaponManager
{
	protected GameObject currentObj;

	protected bool holding;

	public GameObject clusterObj;

	public override void WeaponManagerAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		if (iTouchType == TouchType.OnBegan && !holding)
		{
			holding = true;
			CreateWeapon(iTouchedGO, iBeganPos, iEndedPos, 0f, iTouchType);
			if (currentObj != null && currentObj.GetComponent<FireballCluster>() != null)
			{
				currentObj.GetComponent<FireballCluster>().setCharge(mode: true);
			}
		}
		if (iTouchType == TouchType.OnEnded)
		{
			holding = false;
			if (currentObj != null && currentObj.GetComponent<FireballCluster>() != null)
			{
				currentObj.GetComponent<FireballCluster>().setCharge(mode: false);
			}
			if (currentWeaponCount == maximumCount[GetWeaponLevel()])
			{
				currentObj = null;
			}
		}
	}

	protected override WeaponScript CreateWeapon(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float iLaunchForce, TouchType iTouchType)
	{
		WeaponScript weaponScript = null;
		int num = GetWeaponLevel();
		bool flag = false;
		if (currentWeaponCount < maximumCount[num] || !maxCountPreventsCreation)
		{
			flag = true;
		}
		if (flag && currentWeaponCount >= maximumCount[num] && !maxCountPreventsCreation && weaponPrefab.GetComponent<WeaponScript>() != null)
		{
			WeaponManagerHandler.RemoveWeaponGO(weaponID, weaponPrefab.GetComponent<WeaponScript>().destroyTime);
			currentWeaponCount--;
		}
		if (flag)
		{
			GameObject gameObject = null;
			gameObject = ((!registerWeapon) ? (UnityEngine.Object.Instantiate(clusterObj) as GameObject) : WeaponManagerHandler.InstantiateWeapon(weaponPrefab));
			if (gameObject != null)
			{
				currentObj = gameObject;
				weaponScript = gameObject.GetComponent<WeaponScript>();
				WeaponScript weaponScript2 = weaponScript;
				weaponScript2.destroyWeaponDelegate = (WeaponScript.DestroyWeaponDelegate)Delegate.Combine(weaponScript2.destroyWeaponDelegate, new WeaponScript.DestroyWeaponDelegate(DestroyWeaponHandler));
				currentWeaponCount++;
				weaponScript.InitWeaponScript(iTouchedGO, iEndedPos, (WeaponLevel)GetWeaponLevel());
			}
		}
		return weaponScript;
	}
}
