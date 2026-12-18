using System.Collections;
using UnityEngine;

public class NutcrackerWeaponManagerScript : GunWeaponManager
{
	public GameObject loadedNut;

	protected bool resetCalled;

	protected override void Start()
	{
		base.Start();
		resetCalled = false;
	}

	protected override void Update()
	{
		base.Update();
		if (TriggerRotated && loadedNut.activeInHierarchy && loadedNut != null)
		{
			loadedNut.SetActive(value: false);
		}
		else if (!TriggerRotated && !loadedNut.activeInHierarchy && loadedNut != null)
		{
			loadedNut.SetActive(value: true);
		}
	}

	public override void WeaponManagerAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		float num = coolDownClick[GetWeaponLevel()];
		float num2 = coolDownAutoFire[GetWeaponLevel()];
		bool flag = false;
		justReloaded = false;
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
		if (flag)
		{
			ammoRemain--;
			if (WeaponTrigger != null && !TriggerRotated)
			{
				WeaponTrigger.transform.Rotate(0f, 0f, (0f - flipScale) * TriggerRotation);
				TriggerRotated = true;
				StartCoroutine("resetTrigger");
			}
			WeaponScript weaponScript = CreateWeapon(iTouchedGO, theTransform.position, iEndedPos, launchForce, iTouchType);
			if (weaponScript == null)
			{
				return;
			}
			if (pumpDelay.Length > 0)
			{
				DoPump(pumpDelay[GetWeaponLevel()]);
			}
			if (kickDist.Length > 0 && kickTime.Length > 0)
			{
				DoKick(iEndedPos - theTransform.position);
			}
			if (bulletShellPrefab != null && bulletShellPopTransform != null)
			{
				PopBulletShell(bulletShellPopTransform.position);
			}
		}
		if (iTouchType == TouchType.OnEnded)
		{
			theTransform.position = GHConst.POS_OFF_SCREEN;
			if (WeaponTrigger != null && TriggerRotated)
			{
				WeaponTrigger.transform.Rotate(0f, 0f, flipScale * TriggerRotation);
				TriggerRotated = false;
			}
			weaponActive = false;
		}
	}

	protected virtual IEnumerator resetTrigger()
	{
		yield return new WaitForSeconds(coolDownAutoFire[GetWeaponLevel()] / 2f);
		if (TriggerRotated && WeaponTrigger != null)
		{
			WeaponTrigger.transform.Rotate(0f, 0f, flipScale * TriggerRotation);
			TriggerRotated = false;
			resetCalled = false;
		}
	}
}
