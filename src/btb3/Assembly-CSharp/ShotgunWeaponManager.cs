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

	private bool doShell = true;

	private bool didOneShell;

	public float pumpDist = 0.002f;

	public float[] pumpTime = new float[2];

	public float[] pumpDelay = new float[2];

	public GameObject pump;

	protected Transform pumpT;

	protected Vector3 pumpPos;

	protected float pumpStart = -1f;

	protected Vector3 pumpDir;

	protected Vector3 pumpOrigin;

	protected float thisPumpDelay;

	protected override void Awake()
	{
		base.Awake();
		if (pump != null)
		{
			pumpT = pump.transform;
			pumpPos = pump.transform.localPosition;
			pumpOrigin = pumpT.localPosition;
		}
	}

	protected override void Update()
	{
		base.Update();
		if (pumpStart > 0f)
		{
			WaitAndPump();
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
			SoundManager.instance.PlaySound(shotSound, base.transform.position);
			if (recoilDist.Length > 0 && recoilTime.Length > 0)
			{
				DoRecoil(iEndedPos - theTransform.position);
			}
			if (ammoClip != null && bulletShellPrefab != null && bulletShellPopTransform != null)
			{
				PopBulletShell(bulletShellPopTransform.position);
			}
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
		if (ammoRemain < 0)
		{
			ammoRemain = 0;
		}
		if (ammoClip != null)
		{
			StartCoroutine(executeReloadAnimation(base.reloadTime[GetWeaponLevel()]));
			yield return new WaitForSeconds(base.reloadTime[GetWeaponLevel()]);
			ammoRemain = ammoCount[GetWeaponLevel()];
			reloading = false;
			yield break;
		}
		float reloadTime = bulletReloadTime[GetWeaponLevel()];
		yield return new WaitForSeconds(reloadTime);
		while (ammoRemain < ammoCount[GetWeaponLevel()])
		{
			ammoRemain++;
			SoundManager.instance.PlaySound(reloadBulletSound, base.transform.position);
			SetCoverDraw(idraw: false);
			yield return new WaitForSeconds(reloadTime * 0.5f);
			SetCoverDraw(idraw: true);
			yield return new WaitForSeconds(reloadTime * 0.5f);
		}
		DoPump(0f);
		SoundManager.instance.PlaySound(clipReloadSound, base.transform.position);
		reloading = false;
	}

	protected virtual void DoPump(float ipumpDelay)
	{
		if ((bool)pump)
		{
			pumpT.localPosition = pumpOrigin;
			pumpStart = Time.time;
			pumpDir = Vector3.down * pumpDist;
			thisPumpDelay = ipumpDelay;
		}
	}

	private void SetCoverDraw(bool idraw)
	{
		if ((bool)cover)
		{
			if (idraw)
			{
				cover.SetActive(value: true);
			}
			else
			{
				cover.SetActive(value: false);
			}
		}
	}

	protected void WaitAndPump()
	{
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
				PopBulletShell(bulletShellPopTransform.position);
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
			pumpT.localPosition = pumpOrigin;
			pumpStart = -1f;
		}
	}
}
