using UnityEngine;

public class FlakcannonWeaponManagerScript : GunWeaponManager
{
	public int[] bulletsPerShot = new int[2];

	public float muzzleSpread = 0.05f;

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
			int num3 = bulletsPerShot[GetWeaponLevel()];
			Vector3 offset = new Vector3(0f - muzzleSpread, 0f, 0f);
			for (int i = 0; i < num3; i++)
			{
				WeaponScript weaponScript = CreateWeapon(iTouchedGO, theTransform.position, iEndedPos, launchForce, iTouchType, offset);
				offset.x += muzzleSpread / (float)num3;
				if (weaponScript == null)
				{
					return;
				}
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
				WeaponTrigger.transform.Rotate(0f, 0f, flipScale * Mathf.Abs(TriggerRotation));
				TriggerRotated = false;
			}
			weaponActive = false;
		}
	}

	protected WeaponScript CreateWeapon(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float iLaunchForce, TouchType iTouchType, Vector3 offset)
	{
		WeaponScript weaponScript = null;
		int num = GetWeaponLevel();
		GameObject gameObject = WeaponManagerHandler.InstantiateWeapon(weaponPrefab);
		if (gameObject != null)
		{
			weaponScript = gameObject.GetComponent<WeaponScript>();
			Quaternion quaternion = Quaternion.Euler(0f, 0f, muzzleTransform.rotation.eulerAngles.z);
			Vector3 vector = quaternion * offset;
			weaponScript.InitWeaponScript(iTouchedGO, muzzleTransform.position + vector, (WeaponLevel)GetWeaponLevel());
			Vector3 vector2 = iBeganPos - iEndedPos;
			vector2.z = 0f;
			if (accuracyAngle[num] == 0f)
			{
				LaunchWeapon(weaponScript, vector2, iLaunchForce, tapToAutoAim);
			}
			else
			{
				float z = Random.Range((0f - accuracyAngle[num]) * 0.5f, accuracyAngle[num] * 0.5f);
				vector2 = Quaternion.Euler(0f, 0f, z) * vector2;
				LaunchWeapon(weaponScript, vector2, iLaunchForce, tapToAutoAim);
			}
			GameObject gameObject2 = null;
			gameObject2 = shotPSOnBulletCreationPrefab[num];
			if (gameObject2 != null)
			{
				Vector3 position = muzzleTransform.position;
				position.z = -0.7f;
				Quaternion iRotation = Quaternion.LookRotation(vector2, new Vector3(0f, 0f, 1f));
				iRotation.x = 0f;
				iRotation.y = 0f;
				PlayScene.instance.InstantiateManagedGO(gameObject2, position, iRotation);
			}
		}
		return weaponScript;
	}
}
