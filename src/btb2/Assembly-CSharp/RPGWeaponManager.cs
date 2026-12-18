using System.Collections;
using UnityEngine;

public class RPGWeaponManager : GunWeaponManager
{
	public ParticleSystem RPGBackPS;

	public Transform backPSCreatePos;

	protected GameObject RPGBack;

	private tk2dSprite muzzleSprite;

	private bool firstShot = true;

	protected override void Start()
	{
		base.Start();
		muzzleSprite = muzzleTransform.gameObject.GetComponent<tk2dSprite>();
		Transform transform = base.gameObject.transform.FindChild("Loader");
		if (transform != null)
		{
			RPGBack = transform.gameObject;
		}
	}

	protected override void LaunchWeapon(WeaponScript iWeaponScript, Vector3 iLaunchVector, float iLaunchForce, bool iTapToAutoAim)
	{
		if (muzzleSprite != null)
		{
			muzzleSprite.renderer.enabled = false;
		}
		base.LaunchWeapon(iWeaponScript, iLaunchVector, iLaunchForce, iTapToAutoAim);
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
			Transform tempGO = base.gameObject.transform.FindChild("RPGBack");
			if (tempGO != null)
			{
				RPGBack = tempGO.gameObject;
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
		GameObject smokeGO = Object.Instantiate(RPGBackPS.gameObject, Vector3.zero, Quaternion.identity) as GameObject;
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
			Quaternion rotation = Quaternion.LookRotation(new Vector3(90f, 0f, 0f), new Vector3(0f, 0f, 1f));
			rotation.y = 0f;
			rotation.z = 0f;
			smokeGO.transform.localRotation = rotation;
			ParticleSystem smokePS = smokeGO.GetComponent<ParticleSystem>();
			smokePS.Play();
		}
		yield return new WaitForSeconds(reloadTime[GetWeaponLevel()] / 2f);
		if (muzzleSprite != null)
		{
			muzzleSprite.renderer.enabled = true;
		}
	}
}
