using System;
using System.Collections;
using UnityEngine;

public class GunWeaponManager : WeaponManager
{
	public bool isGunInFrontOfBoss = true;

	public int[] ammoCount = new int[2];

	public float[] reloadTime = new float[2];

	public AudioClip clipEjectSound;

	public AudioClip clipReloadSound;

	protected int ammoRemain = -1;

	protected float ammoReloadTimer;

	public GameObject ammoClip;

	public float clipEjectForce = 100f;

	public float clipDestroyTime = 10f;

	public GameObject[] shotPSOnBulletCreationPrefab = new GameObject[2];

	public float bulletShellPopForce = 200f;

	public GameObject bulletShellPrefab;

	public Transform muzzleTransform;

	public Transform bulletShellPopTransform;

	public float[] accuracyAngle = new float[2];

	public bool allowManualFiring;

	public bool popBulletShellsInfrontOfGun;

	public GameObject WeaponTrigger;

	public float TriggerRotation;

	protected bool TriggerRotated;

	protected BossScript boss;

	protected bool weaponActive;

	protected float flipScale = 1f;

	public float[] recoilDist = new float[2];

	public float[] recoilTime = new float[2];

	protected float recoilStart = -1f;

	protected Vector3 recoilDir;

	protected Vector3 recoilOrigin;

	protected float recoilTimer;

	public bool followCamera;

	protected Vector3 lastCameraPos = Vector3.zero;

	protected override void Update()
	{
		base.Update();
		if (recoilStart > 0f)
		{
			ExecuteRecoil();
		}
		if (followCamera)
		{
			Vector3 vector = PlayScene.instance.mainCamera.transform.position - lastCameraPos;
			lastCameraPos = PlayScene.instance.mainCamera.transform.position;
			base.transform.position += vector;
		}
	}

	public override void InitWeaponManager(WeaponID iWeaponID)
	{
		base.InitWeaponManager(iWeaponID);
		ammoRemain = ammoCount[GetWeaponLevel()];
		WeaponInfo weaponInfo = GameModel.instance.GetWeaponInfo(iWeaponID);
		if (weaponInfo != null)
		{
			weaponInfo.updatedWeaponLevelDelegate = (WeaponInfo.UpdatedWeaponLevelDelegate)Delegate.Combine(weaponInfo.updatedWeaponLevelDelegate, new WeaponInfo.UpdatedWeaponLevelDelegate(UpgradeGunHandler));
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

	protected virtual void RotateLauncher(Vector3 aimPosition)
	{
		if (aimPosition != Vector3.zero)
		{
			Quaternion rotation = Quaternion.LookRotation(aimPosition, Vector3.forward);
			rotation.x = 0f;
			rotation.y = 0f;
			base.gameObject.transform.rotation = rotation;
		}
	}

	protected override WeaponScript CreateWeapon(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float iLaunchForce, TouchType iTouchType)
	{
		WeaponScript weaponScript = null;
		int num = GetWeaponLevel();
		bool flag = false;
		if (currentWeaponCount < maximumCount[num] || maximumCount[num] < 0 || !maxCountPreventsCreation)
		{
			flag = true;
		}
		if (flag && maximumCount[num] > 0 && currentWeaponCount >= maximumCount[num] && !maxCountPreventsCreation && weaponPrefab.GetComponent<WeaponScript>() != null)
		{
			WeaponManagerHandler.RemoveWeaponGO(weaponID, weaponPrefab.GetComponent<WeaponScript>().destroyTime);
		}
		if (flag)
		{
			GameObject gameObject = WeaponManagerHandler.InstantiateWeapon(weaponPrefab);
			if (gameObject != null)
			{
				weaponScript = gameObject.GetComponent<WeaponScript>();
				WeaponScript weaponScript2 = weaponScript;
				weaponScript2.destroyWeaponDelegate = (WeaponScript.DestroyWeaponDelegate)Delegate.Combine(weaponScript2.destroyWeaponDelegate, new WeaponScript.DestroyWeaponDelegate(DestroyWeaponHandler));
				currentWeaponCount++;
				weaponScript.InitWeaponScript(muzzleTransform.position, GetWeaponLevel());
				Vector3 vector = iBeganPos - iEndedPos;
				vector.z = 0f;
				if (accuracyAngle[num] == 0f)
				{
					LaunchWeapon(weaponScript, vector, iLaunchForce, tapToAutoAim);
				}
				else
				{
					float z = UnityEngine.Random.Range((0f - accuracyAngle[num]) * 0.5f, accuracyAngle[num] * 0.5f);
					vector = Quaternion.Euler(0f, 0f, z) * vector;
					LaunchWeapon(weaponScript, vector, iLaunchForce, tapToAutoAim);
				}
				GameObject gameObject2 = shotPSOnBulletCreationPrefab[num];
				if (gameObject2 != null)
				{
					Vector3 position = muzzleTransform.position;
					position.z = -0.7f;
					Quaternion iRotation = Quaternion.LookRotation(vector, Vector3.forward);
					iRotation.x = 0f;
					iRotation.y = 0f;
					PlayScene.instance.InstantiateManagedGO(gameObject2, position, iRotation);
				}
			}
		}
		if (isCustomizable && weaponScript != null)
		{
			weaponScript.InitializeCustomization(currentSkin);
		}
		return weaponScript;
	}

	protected override void LaunchWeapon(WeaponScript iWeaponScript, Vector3 iLaunchVector, float iLaunchForce, bool iTapToAutoAim)
	{
		if (!(iWeaponScript == null) && !(iWeaponScript.GetComponent<Rigidbody>() == null))
		{
			iWeaponScript.GetComponent<Rigidbody>().AddForce(iLaunchVector.normalized * iLaunchForce, ForceMode.Acceleration);
			Quaternion rotation = Quaternion.LookRotation(iLaunchVector, Vector3.back);
			rotation.x = 0f;
			rotation.y = 0f;
			iWeaponScript.transform.rotation = rotation;
		}
	}

	protected virtual void ReloadGun()
	{
		ammoRemain = ammoCount[GetWeaponLevel()];
		coolDownTimer = reloadTime[GetWeaponLevel()];
		if ((bool)ammoClip)
		{
			StartCoroutine(executeReloadAnimation(reloadTime[GetWeaponLevel()]));
		}
		else
		{
			StartCoroutine(WaitAndPlayReloadSound(reloadTime[GetWeaponLevel()] / 2f));
		}
	}

	protected virtual void DoRecoil(Vector3 direction)
	{
		if (!(recoilDist[GetWeaponLevel()] <= 0f) && !(recoilTime[GetWeaponLevel()] <= 0f))
		{
			theTransform.localPosition = recoilOrigin;
			recoilStart = Time.time;
			recoilDir = direction.normalized;
			recoilDir *= recoilDist[GetWeaponLevel()];
			recoilDir.z = 0f;
		}
	}

	protected virtual void ExecuteRecoil()
	{
		int num = GetWeaponLevel();
		if (Time.time <= recoilStart + recoilTime[num] * 0.2f)
		{
			theTransform.localPosition = Animate(recoilOrigin, recoilOrigin + recoilDir, Time.time - recoilStart, recoilTime[num] * 0.1f);
		}
		else if (Time.time <= recoilStart + recoilTime[num])
		{
			theTransform.localPosition = Animate(recoilOrigin + recoilDir, recoilOrigin, Time.time - (recoilStart + recoilTime[num] * 0.1f), recoilTime[num] * 0.9f);
		}
		else if (Time.time > recoilStart + recoilTime[num])
		{
			if (!weaponActive)
			{
				theTransform.position = GHConst.POS_OFF_SCREEN;
			}
			else
			{
				theTransform.localPosition = recoilOrigin;
			}
			recoilStart = -1f;
		}
	}

	protected Vector3 Animate(Vector3 startPos, Vector3 endPos, float currentTime, float endTime)
	{
		return startPos + (endPos - startPos) * (currentTime / endTime);
	}

	public GameObject PopBulletShell(Vector3 launcherPosition)
	{
		if (bulletShellPrefab == null)
		{
			return null;
		}
		float z = theTransform.rotation.eulerAngles.z;
		float f = z * (float)Math.PI / 180f;
		float x = Mathf.Cos(f) * (0f - flipScale) + UnityEngine.Random.Range(-0.2f, 0.2f);
		float y = Mathf.Sin(f) * (0f - flipScale) + UnityEngine.Random.Range(-0.2f, 0.2f);
		Vector3 vector = new Vector3(x, y, 0f);
		Vector3 position = launcherPosition;
		if (popBulletShellsInfrontOfGun)
		{
			position.z = -0.541f;
		}
		else
		{
			position.z = -0.53900003f;
		}
		GameObject gameObject = WeaponManagerHandler.InstantiateWeapon(bulletShellPrefab, isPermanent: false);
		gameObject.transform.position = position;
		gameObject.transform.Rotate(0f, 0f, z);
		gameObject.GetComponent<Rigidbody>().AddForce(vector * bulletShellPopForce * gameObject.GetComponent<Rigidbody>().mass);
		gameObject.transform.parent = theTransform;
		gameObject.GetComponent<Rigidbody>().AddRelativeForce(new Vector3(0f, -2f, 0f) * Mathf.Abs(bulletShellPopForce));
		gameObject.transform.parent = null;
		return gameObject;
	}

	protected IEnumerator WaitAndPlayReloadSound(float waitSeconds)
	{
		yield return new WaitForSeconds(waitSeconds);
		SoundManager.instance.PlaySound(clipReloadSound, base.transform.position);
	}

	protected IEnumerator executeReloadAnimation(float waitSeconds)
	{
		GameObject oldClip = UnityEngine.Object.Instantiate(ammoClip);
		Transform clipT = ammoClip.transform;
		Transform oldClipT = oldClip.transform;
		Vector3 originalPos = clipT.localPosition;
		clipT.position = GHConst.POS_OFF_SCREEN;
		oldClipT.parent = theTransform;
		oldClipT.localScale = clipT.localScale;
		oldClipT.localPosition = originalPos;
		oldClipT.rotation = clipT.rotation;
		WeaponCustomizationSprite sprite = oldClip.GetComponent<WeaponCustomizationSprite>();
		if (sprite != null)
		{
			sprite.SetSkin(currentSkin);
		}
		WeaponCustomizationSprite[] sprites = oldClip.GetComponentsInChildren<WeaponCustomizationSprite>();
		WeaponCustomizationSprite[] array = sprites;
		foreach (WeaponCustomizationSprite weaponCustomizationSprite in array)
		{
			weaponCustomizationSprite.SetSkin(currentSkin);
		}
		yield return new WaitForSeconds(waitSeconds * 0.2f);
		if (clipEjectSound != null)
		{
			SoundManager.instance.PlaySound(clipEjectSound, theTransform.position);
		}
		oldClip.AddComponent<Rigidbody>();
		oldClip.AddComponent<CapsuleCollider>();
		oldClip.AddComponent<SoundOnImpact>();
		oldClip.GetComponent<Rigidbody>().constraints = (RigidbodyConstraints)56;
		oldClip.GetComponent<Collider>().material.bounciness = 1f;
		oldClip.GetComponent<Rigidbody>().mass = 2f;
		AutoDestroyObject script = oldClip.AddComponent<AutoDestroyObject>();
		script.destroyTime = clipDestroyTime;
		oldClipT.parent = null;
		float angle = theTransform.rotation.eulerAngles.z * (float)Math.PI / 180f;
		float x = Mathf.Cos(angle) * (0f - flipScale) + UnityEngine.Random.Range(-0.2f, 0.2f);
		float y = Mathf.Sin(angle) * (0f - flipScale) + UnityEngine.Random.Range(-0.2f, 0.2f);
		Vector3 aimVector = new Vector3(x, y, 0f);
		oldClip.GetComponent<Rigidbody>().AddForce(aimVector * (0f - clipEjectForce));
		yield return new WaitForSeconds(waitSeconds * 0.5f);
		clipT.localPosition = originalPos;
		if (clipReloadSound != null)
		{
			SoundManager.instance.PlaySound(clipReloadSound, theTransform.position);
		}
	}

	protected void UpgradeGunHandler(WeaponLevel iWeaponLevel)
	{
		ammoRemain = ammoCount[GetWeaponLevel()];
	}
}
