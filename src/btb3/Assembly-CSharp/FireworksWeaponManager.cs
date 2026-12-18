using System;
using System.Collections.Generic;
using UnityEngine;

public class FireworksWeaponManager : WeaponManager
{
	private HashSet<string> FireworksUsed = new HashSet<string>();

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
				FireworksWeaponScript obj = (FireworksWeaponScript)weaponScript;
				obj.fireworksExploded = (FireworksWeaponScript.FireworksExploded)Delegate.Combine(obj.fireworksExploded, new FireworksWeaponScript.FireworksExploded(AddFireworksUsed));
				Vector3 vector = iEndedPos - iBeganPos;
				Vector3 position = PlayScene.instance.mainCamera.transform.position;
				Vector3 zero = Vector3.zero;
				Vector3 zero2 = Vector3.zero;
				if (vector.magnitude > 0.03f)
				{
					zero = vector;
				}
				else
				{
					Vector3 zero3 = Vector3.zero;
					if (tapToAutoAim)
					{
						BossScript boss = PlayScene.instance.GetBoss();
						zero3 = (boss.head.transform.position - boss.body.transform.position) * UnityEngine.Random.value + boss.body.transform.position;
					}
					else
					{
						zero3 = position;
					}
					zero = zero3 - iEndedPos;
				}
				Vector3 vector2 = zero.normalized * -0.2f;
				Bounds bounds = new Bounds(PlayScene.instance.mainCamera.transform.position, new Vector3(3f, 2f, 2f));
				for (zero2 = iEndedPos; bounds.Contains(zero2); zero2 += vector2)
				{
				}
				weaponScript.InitWeaponScript(zero2, GetWeaponLevel());
				if (isCustomizable)
				{
					weaponScript.InitializeCustomization(currentSkin);
				}
				LaunchWeapon(weaponScript, zero, launchForce, tapToAutoAim);
			}
		}
		return weaponScript;
	}

	private void AddFireworksUsed(string name)
	{
		FireworksUsed.Add(name);
		if (FireworksUsed.Count >= 4)
		{
			if (GameModel.isTestMode)
			{
				Debug.Log("All fireworks seen.");
			}
			ObjectiveModel.instance.AddToObjective(ObjectiveID.ObjTrivia22, 1);
		}
	}
}
