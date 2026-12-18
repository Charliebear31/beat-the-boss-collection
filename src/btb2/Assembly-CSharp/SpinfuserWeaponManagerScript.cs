using System.Collections;
using UnityEngine;

public class SpinfuserWeaponManagerScript : GunWeaponManager
{
	private WeaponScript spinningBullet;

	public AudioClip bulletCreationSound;

	public ParticleEmitter spinningPS;

	protected float spinStartTime;

	protected float minSparks;

	protected float maxSparks;

	public static float shootingTime;

	protected float startShootingTime;

	protected override void Awake()
	{
		base.Awake();
		if (spinningPS != null)
		{
			minSparks = spinningPS.minEmission;
			maxSparks = spinningPS.maxEmission;
			spinningPS.minEmission = 0f;
			spinningPS.maxEmission = 0f;
		}
	}

	protected override void RotateLauncher(Vector3 aimPosition)
	{
		base.RotateLauncher(aimPosition);
		if (aimPosition != Vector3.zero && spinningBullet != null)
		{
			Quaternion rotation = Quaternion.LookRotation(aimPosition, new Vector3(0f, 0f, 1f));
			rotation.x = 0f;
			rotation.y = 0f;
			Transform transform = spinningBullet.transform;
			transform.rotation = rotation;
			transform.position = muzzleTransform.position;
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
			shootingTime = 0f;
			startShootingTime = Time.time;
			weaponActive = true;
			Vector3 vector2 = Vector3.zero;
			if (boss != null)
			{
				vector2 = (boss.head.transform.position - iBeganPos).normalized;
			}
			Vector3 position2 = iBeganPos + vector2 * 0.3f;
			if (isGunInFrontOfBoss)
			{
				position2.z = -0.54f;
			}
			else
			{
				position2.z = -0.48f;
			}
			theTransform.position = position2;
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
			if (!(spinningBullet != null) || !(spinStartTime + 0.4f < Time.time))
			{
				break;
			}
			Vector3 vector = theTransform.position - iEndedPos;
			vector.z = 0f;
			spinningBullet.rigidbody.velocity = new Vector3(0f, 0f, 0f);
			LaunchWeapon(spinningBullet, vector, launchForce, tapToAutoAim);
			((SpinfuserWeaponScript)spinningBullet).beingHeld = false;
			spinningBullet = null;
			if (spinningPS != null)
			{
				spinningPS.minEmission = 0f;
				spinningPS.maxEmission = 0f;
			}
			else
			{
				MonoBehaviour.print("lajdlsa");
			}
			GHTool.PlaySound(bulletCreationSound, theTransform.position);
			int num3 = GetWeaponLevel();
			GameObject gameObject = null;
			gameObject = shotPSOnBulletCreationPrefab[num3];
			if (gameObject != null)
			{
				Vector3 position = muzzleTransform.position;
				position.z = -0.7f;
				Quaternion iRotation = Quaternion.LookRotation(vector, new Vector3(0f, 0f, 1f));
				iRotation.x = 0f;
				iRotation.y = 0f;
				PlayScene.instance.InstantiateManagedGO(gameObject, position, iRotation);
				if (kickDist.Length > 0 && kickTime.Length > 0)
				{
					DoKick(iEndedPos - theTransform.position);
				}
			}
			break;
		}
		case TouchType.OnEnded:
			shootingTime = 0f;
			if (spinningBullet != null)
			{
				spinningBullet.DestroyWeapon();
				spinningBullet = null;
				if (spinningPS != null)
				{
					spinningPS.minEmission = 0f;
					spinningPS.maxEmission = 0f;
				}
			}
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
			shootingTime += Time.time - startShootingTime;
			startShootingTime = Time.time;
			if ((double)shootingTime >= 10.0 && GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective60).objectiveState == ObjectiveState.Showing)
			{
				GameModel.instance.CompleteObjective(ObjectiveID.Objective60);
			}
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
			if (pumpDelay.Length > 0)
			{
				DoPump(pumpDelay[GetWeaponLevel()]);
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

	protected override WeaponScript CreateWeapon(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float iLaunchForce, TouchType iTouchType)
	{
		WeaponScript weaponScript = null;
		int num = GetWeaponLevel();
		GameObject gameObject = WeaponManagerHandler.InstantiateWeapon(weaponPrefab);
		if (gameObject != null)
		{
			weaponScript = gameObject.GetComponent<WeaponScript>();
			weaponScript.InitWeaponScript(iTouchedGO, muzzleTransform.position, (WeaponLevel)GetWeaponLevel());
			Vector3 forward = iBeganPos - iEndedPos;
			forward.z = 0f;
			Quaternion rotation = Quaternion.LookRotation(forward, new Vector3(0f, 0f, 1f));
			rotation.x = 0f;
			rotation.y = 0f;
			Transform transform = weaponScript.transform;
			transform.rotation = rotation;
			((SpinfuserWeaponScript)weaponScript).beingHeld = true;
			if (spinningPS != null)
			{
				spinningPS.minEmission = minSparks;
				spinningPS.maxEmission = maxSparks;
			}
			spinningBullet = weaponScript;
			spinStartTime = Time.time;
		}
		return weaponScript;
	}

	protected IEnumerator CheckObjective()
	{
		yield return new WaitForSeconds(10f);
	}
}
