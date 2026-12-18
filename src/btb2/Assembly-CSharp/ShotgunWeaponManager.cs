using System.Collections;
using UnityEngine;

public class ShotgunWeaponManager : GunWeaponManager
{
	public GameObject cover;

	public AudioClip reloadBulletSound;

	public AudioClip shotSound;

	private bool reloading;

	public int bulletsPerShot = 4;

	public float[] bulletReloadTime = new float[2];

	public float afterReloadWaitTime = 0.1f;

	private bool doShell = true;

	private bool didOneShell;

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
			if (boss != null)
			{
				RotateLauncher(theTransform.localPosition - boss.head.transform.position);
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
		if (ammoRemain <= 0 && !reloading)
		{
			ReloadGun();
			flag = false;
			reloading = true;
		}
		if (reloading)
		{
			flag = false;
		}
		if (flag)
		{
			ammoRemain--;
			for (int i = 0; i < bulletsPerShot; i++)
			{
				WeaponScript weaponScript = CreateWeapon(iTouchedGO, theTransform.position, iEndedPos, launchForce, iTouchType);
				if (weaponScript == null)
				{
					return;
				}
			}
			DoPump(pumpDelay[GetWeaponLevel()]);
			GHTool.PlaySound(shotSound, base.transform.position);
			DoKick(iEndedPos - theTransform.position);
		}
		if (iTouchType == TouchType.OnEnded)
		{
			theTransform.position = GHConst.POS_OFF_SCREEN;
			if (WeaponTrigger != null && TriggerRotated)
			{
				WeaponTrigger.transform.Rotate(0f, 0f, flipScale * Mathf.Abs(TriggerRotation));
				TriggerRotated = false;
			}
			weaponActive = false;
		}
	}

	protected override void ReloadGun()
	{
		StartCoroutine(waitAndReloadBullet(reloadTime[GetWeaponLevel()]));
	}

	protected IEnumerator waitAndReloadBullet(float waitSeconds)
	{
		while (ammoRemain < ammoCount[GetWeaponLevel()])
		{
			reloading = true;
			if (ammoRemain <= 0)
			{
				ammoRemain = 0;
				yield return new WaitForSeconds(waitSeconds);
			}
			GHTool.PlaySound(reloadBulletSound, base.transform.position);
			ammoRemain++;
			reloading = true;
			SetCoverDraw(idraw: false);
			StartCoroutine(closeCover(bulletReloadTime[GetWeaponLevel()] * 0.4f));
			yield return new WaitForSeconds(bulletReloadTime[GetWeaponLevel()]);
		}
		DoPump(0f);
		GHTool.PlaySound(reloadSound, base.transform.position);
		yield return new WaitForSeconds(afterReloadWaitTime);
		reloading = false;
	}

	protected IEnumerator closeCover(float waitSeconds)
	{
		yield return new WaitForSeconds(waitSeconds);
		SetCoverDraw(idraw: true);
	}

	private void SetCoverDraw(bool idraw)
	{
		if (!cover)
		{
			return;
		}
		Transform transform = cover.transform;
		if (idraw)
		{
			if (isGunInFrontOfBoss)
			{
				transform.localPosition = new Vector3(transform.localPosition.x, transform.localPosition.y, -0.55f);
			}
			else
			{
				transform.localPosition = new Vector3(transform.localPosition.x, transform.localPosition.y, -0.48999998f);
			}
		}
		else
		{
			transform.localPosition = new Vector3(transform.localPosition.x, transform.localPosition.y, 100f);
		}
	}

	protected override void WaitAndPump()
	{
		if (pumpStart < 0f)
		{
			return;
		}
		float num = pumpStart + thisPumpDelay;
		int num2 = GetWeaponLevel();
		if (Time.time <= num)
		{
			didOneShell = false;
		}
		else if (Time.time <= num + pumpTime[num2] * 0.5f)
		{
			if ((bool)cover && thisPumpDelay != 0f)
			{
				SetCoverDraw(idraw: false);
			}
			pumpT.localPosition = Animate(pumpOrigin, pumpOrigin + pumpDir, Time.time - num, pumpTime[num2] * 0.5f);
		}
		else if (Time.time <= num + pumpTime[num2])
		{
			doShell = true;
			if (thisPumpDelay == 0f)
			{
				doShell = false;
			}
			if (bulletShellPrefab != null && bulletShellPopTransform != null && doShell && !didOneShell)
			{
				PopStationaryBulletShell(bulletShellPopTransform.position);
				didOneShell = true;
			}
			pumpT.localPosition = Animate(pumpOrigin + pumpDir, pumpOrigin, Time.time - (num + pumpTime[num2] * 0.5f), pumpTime[num2] * 0.5f);
		}
		else if (Time.time > num + pumpTime[num2])
		{
			if ((bool)cover && thisPumpDelay != 0f)
			{
				SetCoverDraw(idraw: true);
			}
			if (bulletShellPrefab != null && bulletShellPopTransform != null && doShell)
			{
				PopBulletShell(bulletShellPopTransform.position);
			}
			pumpT.localPosition = pumpOrigin;
			pumpStart = -1f;
		}
	}
}
