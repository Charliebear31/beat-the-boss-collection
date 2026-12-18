using System;
using System.Collections;
using UnityEngine;

public class RPGWeaponManager : GunWeaponManager
{
	public ParticleSystem RPGBackPS;

	public Transform backPSCreatePos;

	protected GameObject RPGBack;

	private tk2dSprite muzzleSprite;

	private bool firstShot = true;

	private int DroneDestroyed;

	private const int OBJECTIVE_DRONE_DESTROY_NUMBER = 5;

	private const float OBJECTIVE_DRONE_DESTROY_TIME_LIMIT = 10f;

	protected override void Start()
	{
		base.Start();
		muzzleSprite = muzzleTransform.gameObject.GetComponent<tk2dSprite>();
		Transform transform = base.gameObject.transform.Find("Loader");
		if (transform != null)
		{
			RPGBack = transform.gameObject;
		}
	}

	protected override void LaunchWeapon(WeaponScript iWeaponScript, Vector3 iLaunchVector, float iLaunchForce, bool iTapToAutoAim)
	{
		if (muzzleSprite != null)
		{
			muzzleSprite.GetComponent<Renderer>().enabled = false;
		}
		if (weaponID == WeaponID.Bazooka)
		{
			RPGWeaponScript rPGWeaponScript = (RPGWeaponScript)iWeaponScript;
			rPGWeaponScript.destroyDroneDelegate = (RPGWeaponScript.DestroyDroneDelegate)Delegate.Combine(rPGWeaponScript.destroyDroneDelegate, new RPGWeaponScript.DestroyDroneDelegate(DestroyDroneHandler));
		}
		base.LaunchWeapon(iWeaponScript, iLaunchVector, iLaunchForce, iTapToAutoAim);
	}

	private void DestroyDroneHandler()
	{
		CancelInvoke("ResetDestroyDroneTimer");
		Invoke("ResetDestroyDroneTimer", 10f);
		DroneDestroyed++;
		if (GameModel.isTestMode)
		{
			Debug.Log("DroneDestroyed: " + DroneDestroyed);
		}
		if (DroneDestroyed >= 5)
		{
			if (GameModel.isTestMode)
			{
				Debug.Log("Objective Complete: Destroy 5 drones with bazooka within 10 seconds.");
			}
			ObjectiveModel.instance.AddToObjective(ObjectiveID.ObjTrivia5, 1);
		}
	}

	private void ResetDestroyDroneTimer()
	{
		DroneDestroyed = 0;
	}

	protected override void ReloadGun()
	{
		base.ReloadGun();
		if (!firstShot)
		{
			CockRPG();
		}
		else
		{
			firstShot = false;
		}
	}

	private void CockRPG()
	{
		StartCoroutine(CockRPGHelper());
	}

	private IEnumerator CockRPGHelper()
	{
		if (RPGBack == null)
		{
			Debug.LogWarning("RPGBack is null");
			Transform transform = base.gameObject.transform.Find("RPGBack");
			if (transform != null)
			{
				RPGBack = transform.gameObject;
			}
		}
		if (RPGBack != null)
		{
			Vector3 pos = RPGBack.transform.localPosition;
			Vector3 RPG_BACK_POS = new Vector3(pos.x, pos.y, pos.z);
			GHTool.MoveTo(iPosition: RPG_BACK_POS - new Vector3(0f, -0.1f, 0f), iGameObject: RPGBack, iDuration: 0.02f);
			yield return new WaitForSeconds(0.01f);
			GHTool.MoveTo(RPGBack, RPG_BACK_POS, 0.02f);
		}
		GameObject smokeGO = UnityEngine.Object.Instantiate(RPGBackPS.gameObject, Vector3.zero, Quaternion.identity);
		if (smokeGO != null)
		{
			smokeGO.transform.parent = base.gameObject.transform;
			if ((bool)backPSCreatePos)
			{
				smokeGO.transform.localPosition = new Vector3(backPSCreatePos.localPosition.x, backPSCreatePos.localPosition.y, 1f);
			}
			else
			{
				smokeGO.transform.localPosition = new Vector3(0f, -0.48f, 1f);
			}
			smokeGO.transform.localScale = new Vector3(0.1f, 0.1f, 0.1f);
			Quaternion localRotation = Quaternion.LookRotation(new Vector3(90f, 0f, 0f), new Vector3(0f, 0f, 1f));
			localRotation.y = 0f;
			localRotation.z = 0f;
			smokeGO.transform.localRotation = localRotation;
			ParticleSystem component = smokeGO.GetComponent<ParticleSystem>();
			component.Play();
		}
		yield return new WaitForSeconds(reloadTime[GetWeaponLevel()] / 2f);
		if (muzzleSprite != null)
		{
			muzzleSprite.GetComponent<Renderer>().enabled = true;
		}
	}
}
