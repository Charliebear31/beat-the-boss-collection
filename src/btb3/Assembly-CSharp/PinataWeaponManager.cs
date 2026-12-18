using System;
using UnityEngine;

public class PinataWeaponManager : WeaponManager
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
			gameObject = ((!registerWeapon) ? UnityEngine.Object.Instantiate(weaponPrefab) : WeaponManagerHandler.InstantiateWeapon(weaponPrefab));
			if (gameObject != null)
			{
				weaponScript = gameObject.GetComponent<WeaponScript>();
				WeaponScript weaponScript2 = weaponScript;
				weaponScript2.destroyWeaponDelegate = (WeaponScript.DestroyWeaponDelegate)Delegate.Combine(weaponScript2.destroyWeaponDelegate, new WeaponScript.DestroyWeaponDelegate(DestroyWeaponHandler));
				currentWeaponCount++;
				Vector3 iWeaponPosition = iBeganPos + (iEndedPos - iBeganPos) / 2f;
				iWeaponPosition.y = PlayScene.instance.getStageRoofY() - 0.4f;
				weaponScript.InitWeaponScript(iWeaponPosition, GetWeaponLevel());
				if (weaponScript != null && weaponScript.GetComponent<Rigidbody>() != null)
				{
					Vector3 iLaunchVector = iEndedPos - iBeganPos;
					LaunchWeapon(weaponScript, iLaunchVector, iLaunchForce, tapToAutoAim);
				}
			}
		}
		if (isCustomizable && weaponScript != null)
		{
			weaponScript.InitializeCustomization(currentSkin);
		}
		return weaponScript;
	}

	protected override void LaunchWeapon(WeaponScript iWeaponScript, Vector3 iLaunchVector, float iLaunchForce, bool iTapToAutoAim)
	{
		Vector3 vector = Vector3.zero;
		if (iLaunchVector.sqrMagnitude > 0.001f)
		{
			vector = iLaunchVector;
		}
		else if (iTapToAutoAim)
		{
			BossScript boss = PlayScene.instance.GetBoss();
			if (boss == null)
			{
				return;
			}
			Vector3 vector2 = (boss.head.transform.position - boss.body.transform.position) * UnityEngine.Random.value + boss.body.transform.position;
			Vector3 position = iWeaponScript.transform.position;
			vector = vector2 - position;
		}
		else if (iLaunchVector.sqrMagnitude < 0.001f)
		{
			float num = -0.3f;
			float num2 = 0.3f;
			float x = (num - num2) * UnityEngine.Random.value + num2;
			vector = new Vector3(x, 1f, 0f);
			DraggableObject component = iWeaponScript.GetComponent<DraggableObject>();
			if (component != null)
			{
				component.isDraggable = false;
				StartCoroutine(WaitAndEnableDragger(component));
			}
		}
		iWeaponScript.GetComponent<Rigidbody>().AddForce(vector.normalized * iLaunchForce, ForceMode.Acceleration);
	}
}
