using System;
using System.Collections;
using UnityEngine;

public class GiantBuddhaWeaponManager : WeaponManager
{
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
			GameObject gameObject = WeaponManagerHandler.InstantiateWeapon(weaponPrefab);
			if (gameObject != null)
			{
				weaponScript = gameObject.GetComponent<WeaponScript>();
				WeaponScript weaponScript2 = weaponScript;
				weaponScript2.destroyWeaponDelegate = (WeaponScript.DestroyWeaponDelegate)Delegate.Combine(weaponScript2.destroyWeaponDelegate, new WeaponScript.DestroyWeaponDelegate(DestroyWeaponHandler));
				currentWeaponCount++;
				Vector3 iWeaponPosition = iEndedPos;
				iWeaponPosition.y = 2f;
				weaponScript.InitWeaponScript(iTouchedGO, iWeaponPosition, (WeaponLevel)GetWeaponLevel());
				StartCoroutine(dropIn(gameObject));
			}
		}
		return weaponScript;
	}

	private IEnumerator dropIn(GameObject GO)
	{
		GO.GetComponent<Collider>().isTrigger = true;
		if (PlayScene.instance.GetCurrentStageID() == StageID.Spaceship && GO.rigidbody != null)
		{
			GO.rigidbody.velocity = new Vector3(0f, -4f, 0f);
		}
		yield return new WaitForSeconds(0.6f);
		GO.GetComponent<Collider>().isTrigger = false;
	}
}
