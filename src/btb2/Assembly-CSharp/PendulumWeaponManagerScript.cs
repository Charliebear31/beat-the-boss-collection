using System;
using UnityEngine;

public class PendulumWeaponManagerScript : WeaponManager
{
	protected bool swingingRight = true;

	protected override void Start()
	{
		if (UnityEngine.Random.value <= 0.5f)
		{
			swingingRight = false;
		}
		else
		{
			swingingRight = true;
		}
		base.Start();
	}

	protected override WeaponScript CreateWeapon(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float iLaunchForce, TouchType iTouchType)
	{
		PendulumWeaponScript pendulumWeaponScript = null;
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
				pendulumWeaponScript = gameObject.GetComponent<PendulumWeaponScript>();
				PendulumWeaponScript pendulumWeaponScript2 = pendulumWeaponScript;
				pendulumWeaponScript2.destroyWeaponDelegate = (WeaponScript.DestroyWeaponDelegate)Delegate.Combine(pendulumWeaponScript2.destroyWeaponDelegate, new WeaponScript.DestroyWeaponDelegate(DestroyWeaponHandler));
				currentWeaponCount++;
				Vector3 zero = Vector3.zero;
				float orthographicSize = PlayScene.instance.mainCamera.orthographicSize;
				Vector3 vector = new Vector3(PlayScene.instance.mainCamera.transform.position.x, (0f - orthographicSize) / 2f, 0f);
				zero = vector;
				pendulumWeaponScript.InitWeaponScript(zero, GetWeaponLevel());
				swingingRight = !swingingRight;
				pendulumWeaponScript.SetSwingRight(swingingRight);
			}
		}
		return pendulumWeaponScript;
	}
}
