using System;
using UnityEngine;

public class SeedBombWeaponManager : WeaponManager
{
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
			gameObject = ((!registerWeapon) ? UnityEngine.Object.Instantiate(weaponPrefab) : WeaponManagerHandler.InstantiateWeapon(weaponPrefab));
			if (gameObject != null)
			{
				weaponScript = gameObject.GetComponent<WeaponScript>();
				WeaponScript weaponScript2 = weaponScript;
				weaponScript2.destroyWeaponDelegate = (WeaponScript.DestroyWeaponDelegate)Delegate.Combine(weaponScript2.destroyWeaponDelegate, new WeaponScript.DestroyWeaponDelegate(DestroyWeaponHandler));
				currentWeaponCount++;
				Vector3 zero = Vector3.zero;
				Vector3 zero2 = Vector3.zero;
				BossScript boss = PlayScene.instance.GetBoss();
				Vector3 vector = Vector3.zero;
				if (boss != null)
				{
					vector = boss.head.transform.position;
				}
				float orthographicSize = PlayScene.instance.mainCamera.orthographicSize;
				float num2 = orthographicSize * PlayScene.instance.mainCamera.aspect;
				Vector3 vector2 = iEndedPos - vector;
				float num3 = vector2.x * (orthographicSize / vector2.y) + vector.x;
				if (num3 > num2)
				{
					num3 = num2;
				}
				else if (num3 < 0f - num2)
				{
					num3 = 0f - num2;
				}
				num3 = num2;
				orthographicSize *= 0.8f;
				Vector3 vector3 = new Vector3(num3, orthographicSize, 0f);
				if (vector.x > 0f)
				{
					vector3.x *= -1f;
				}
				if (PlayScene.instance.GetCurrentStageID() == StageID.Aquarium)
				{
					zero = vector - vector3;
				}
				else
				{
					zero = Vector3.right;
					if (vector.x <= 0f)
					{
						zero = Vector3.left;
					}
				}
				zero2 = vector3;
				weaponScript.InitWeaponScript(zero2, GetWeaponLevel());
				LaunchWeapon(weaponScript, zero, launchForce, tapToAutoAim);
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
		Vector3 vector = iLaunchVector;
		iWeaponScript.GetComponent<Rigidbody>().AddForce(vector.normalized * iLaunchForce, ForceMode.Acceleration);
		Quaternion rotation = Quaternion.LookRotation(iLaunchVector, new Vector3(0f, 0f, -1f));
		rotation.x = 0f;
		rotation.y = 0f;
		iWeaponScript.transform.rotation = rotation;
	}
}
