using System.Collections;
using UnityEngine;

public class PotatoLauncherWeaponManager : GunWeaponManager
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
			GHTool.MoveTo(iPosition: RPG_BACK_POS - new Vector3(-0.095f, 0.095f, 0f), iGameObject: RPGBack, iDuration: 0.02f);
			yield return new WaitForSeconds(0.01f);
			GHTool.MoveTo(RPGBack, RPG_BACK_POS, 0.02f);
		}
		yield return new WaitForSeconds(reloadTime[GetWeaponLevel()] / 2f);
		if (muzzleSprite != null)
		{
			muzzleSprite.GetComponent<Renderer>().enabled = true;
		}
	}
}
