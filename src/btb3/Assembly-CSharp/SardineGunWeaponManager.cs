using System.Collections;
using UnityEngine;

public class SardineGunWeaponManager : GunWeaponManager
{
	public ParticleSystem RPGBackPS;

	public Transform backPSCreatePos;

	protected GameObject RPGBack;

	private tk2dSprite muzzleSprite;

	public GameObject Muzzle;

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
		if (Muzzle != null)
		{
			float value = Random.value;
			if (value < 0.33f)
			{
				GHTool.SwitchImageTo(Muzzle, "Sardine_flap1");
			}
			else if (value < 0.66f)
			{
				GHTool.SwitchImageTo(Muzzle, "Sardine_flap2");
			}
			else
			{
				GHTool.SwitchImageTo(Muzzle, "Sardine");
			}
		}
	}

	public override void WeaponManagerAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		float num = coolDownClick[GetWeaponLevel()];
		float num2 = coolDownAutoFire[GetWeaponLevel()];
		bool flag = false;
		if (!boss)
		{
			boss = PlayScene.instance.GetBoss();
		}
		switch (iTouchType)
		{
		case TouchType.OnBegan:
		{
			weaponActive = true;
			Vector3 vector = Vector3.zero;
			if (boss != null)
			{
				vector = (boss.head.transform.position - iBeganPos).normalized;
			}
			Vector3 position = iBeganPos + vector * 0.3f;
			if (isGunInFrontOfBoss)
			{
				position.z = -0.54f;
			}
			else
			{
				position.z = -0.48f;
			}
			theTransform.position = position;
			recoilOrigin = theTransform.localPosition;
			if (boss != null)
			{
				RotateLauncher(theTransform.position - boss.head.transform.position);
				flipScale = 1f;
				if (boss.head.transform.position.x < theTransform.position.x)
				{
					flipScale = -1f;
				}
				Vector3 localScale = theTransform.localScale;
				theTransform.localScale = new Vector3(flipScale * Mathf.Abs(localScale.x), localScale.y, localScale.z);
			}
			initialAutoFireTimer = coolDownInitialAutoFire;
			break;
		}
		case TouchType.OnMoved:
		{
			Vector3 aimPosition = iEndedPos - theTransform.position;
			RotateLauncher(aimPosition);
			if (initialAutoFireTimer <= 0f && coolDownTimer <= 0f)
			{
				flag = true;
				coolDownTimer = num2;
			}
			break;
		}
		case TouchType.OnEnded:
			if (allowManualFiring && coolDownTimer <= 0f)
			{
				flag = true;
				coolDownTimer = num;
			}
			break;
		}
		if (ammoRemain <= 0)
		{
			ReloadGun();
			flag = false;
			if (WeaponTrigger != null && TriggerRotated)
			{
				WeaponTrigger.transform.Rotate(0f, 0f, flipScale * Mathf.Abs(TriggerRotation));
				TriggerRotated = false;
			}
		}
		if (flag)
		{
			ammoRemain--;
			if (WeaponTrigger != null && !TriggerRotated)
			{
				WeaponTrigger.transform.Rotate(0f, 0f, (0f - flipScale) * Mathf.Abs(TriggerRotation));
				TriggerRotated = true;
			}
			WeaponScript weaponScript = CreateWeapon(iTouchedGO, theTransform.position, iEndedPos, launchForce, iTouchType);
			if (weaponScript == null)
			{
				return;
			}
			if (recoilDist.Length > 0 && recoilTime.Length > 0)
			{
				DoRecoil(iEndedPos - theTransform.position);
			}
			if (bulletShellPrefab != null && bulletShellPopTransform != null)
			{
				PopBulletShell(bulletShellPopTransform.position);
			}
		}
		if (iTouchType == TouchType.OnEnded)
		{
			recoilStart = -1f;
			theTransform.position = GHConst.POS_OFF_SCREEN;
			if (WeaponTrigger != null && TriggerRotated)
			{
				WeaponTrigger.transform.Rotate(0f, 0f, flipScale * Mathf.Abs(TriggerRotation));
				TriggerRotated = false;
			}
			weaponActive = false;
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
			GHTool.MoveTo(iPosition: RPG_BACK_POS - new Vector3(0f, -0.1f, 0f), iGameObject: RPGBack, iDuration: 0.02f);
			yield return new WaitForSeconds(0.01f);
			GHTool.MoveTo(RPGBack, RPG_BACK_POS, 0.02f);
		}
		yield return new WaitForSeconds(reloadTime[GetWeaponLevel()] / 25f);
		if (muzzleSprite != null)
		{
			muzzleSprite.GetComponent<Renderer>().enabled = true;
		}
		for (int countTmp = 0; countTmp != 10; countTmp++)
		{
			yield return new WaitForSeconds(0.1f);
			GHTool.SwitchImageTo(Muzzle, "Sardine_flap1");
			yield return new WaitForSeconds(0.1f);
			GHTool.SwitchImageTo(Muzzle, "Sardine_flap2");
		}
	}
}
