using System;
using UnityEngine;

public class ShurikenWeaponManagerScript : ClawWeaponManager
{
	public GameObject prefabToSpawn;

	private Vector3 iLastPos;

	public override void WeaponManagerAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		switch (iTouchType)
		{
		case TouchType.OnBegan:
		{
			if (slashWeaponScript == null)
			{
				slashWeaponScript = CreateWeapon(iTouchedGO, iBeganPos, iEndedPos, launchForce, iTouchType) as ShurikenSlashWeaponScript;
			}
			else if (slashWeaponScript != null)
			{
				GHTool.PlaySound(slashWeaponScript.creationSounds, iEndedPos);
				slashWeaponScript.gameObject.transform.position = iEndedPos;
			}
			AudioRepeatScript component2 = base.gameObject.GetComponent<AudioRepeatScript>();
			component2.repeateGap = audioGapByLevel[GetWeaponLevel()];
			component2.StartLoop();
			break;
		}
		case TouchType.OnMoved:
		{
			iLastPos = iEndedPos;
			Vector3 to = iEndedPos;
			to.x += slashWeaponScript.dragOffset.x;
			to.y += slashWeaponScript.dragOffset.y;
			to.z = ((!slashWeaponScript.weaponInFrontOfBoss) ? (-0.48f) : (-0.54f));
			slashWeaponScript.gameObject.transform.position = Vector3.Lerp(slashWeaponScript.gameObject.transform.position, to, 0.5f);
			break;
		}
		case TouchType.OnEnded:
		{
			if (slashWeaponScript != null)
			{
				slashWeaponScript.gameObject.transform.position = GHConst.POS_OFF_SCREEN;
			}
			AudioRepeatScript component = base.gameObject.GetComponent<AudioRepeatScript>();
			component.StopLoop();
			if (iTouchedGO == null || iTouchedGO.tag == null || !(iTouchedGO.tag == GHConst.TAG_BODY_PART))
			{
				SpawnShuriken(iTouchedGO, iLastPos, iEndedPos, launchForce, iTouchType);
			}
			break;
		}
		}
	}

	protected WeaponScript SpawnShuriken(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float iLaunchForce, TouchType iTouchType)
	{
		WeaponScript weaponScript = null;
		int num = GetWeaponLevel();
		if (prefabToSpawn != null)
		{
			bool flag = false;
			if (currentWeaponCount < maximumCount[num] || maximumCount[num] < 0 || !maxCountPreventsCreation)
			{
				flag = true;
			}
			if (flag && maximumCount[num] > 0 && currentWeaponCount >= maximumCount[num] && !maxCountPreventsCreation && weaponPrefab.GetComponent<WeaponScript>() != null)
			{
				WeaponManagerHandler.RemoveWeaponGO(weaponID, prefabToSpawn.GetComponent<WeaponScript>().destroyTime);
			}
			if (flag)
			{
				GameObject gameObject = null;
				gameObject = ((!registerWeapon) ? (UnityEngine.Object.Instantiate(prefabToSpawn) as GameObject) : WeaponManagerHandler.InstantiateWeapon(prefabToSpawn));
				if (gameObject != null)
				{
					weaponScript = gameObject.GetComponent<WeaponScript>();
					WeaponScript weaponScript2 = weaponScript;
					weaponScript2.destroyWeaponDelegate = (WeaponScript.DestroyWeaponDelegate)Delegate.Combine(weaponScript2.destroyWeaponDelegate, new WeaponScript.DestroyWeaponDelegate(DestroyWeaponHandler));
					currentWeaponCount++;
					weaponScript.InitWeaponScript(iTouchedGO, iEndedPos, (WeaponLevel)num);
					LaunchWeapon(weaponScript, iEndedPos - iBeganPos, iLaunchForce, iTapToAutoAim: true);
				}
			}
		}
		return weaponScript;
	}
}
