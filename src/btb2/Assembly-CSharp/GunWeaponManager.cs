using System;
using System.Collections;
using UnityEngine;

public class GunWeaponManager : WeaponManager
{
	public bool isGunInFrontOfBoss = true;

	public int[] ammoCount = new int[2];

	public float[] reloadTime = new float[2];

	public AudioClip reloadSound;

	public AudioClip reloadSound2;

	protected int ammoRemain = -1;

	protected float ammoReloadTimer;

	public GameObject clip;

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

	protected bool justReloaded;

	public GameObject WeaponTrigger;

	public float TriggerRotation;

	protected bool TriggerRotated;

	public float pumpDist = 0.002f;

	public float[] pumpTime = new float[2];

	public float[] pumpDelay = new float[2];

	public float[] kickDist = new float[2];

	public float[] kickTime = new float[2];

	public GameObject pump;

	protected Transform pumpT;

	protected Vector3 pumpPos;

	protected GameObject stationaryShell;

	protected Transform stationaryShellsParent;

	protected BossScript boss;

	protected bool weaponActive;

	protected float flipScale = 1f;

	protected float kickStart = -1f;

	protected Vector3 kickDir;

	protected Vector3 kickOrigin;

	protected float pumpStart = -1f;

	protected Vector3 pumpDir;

	protected Vector3 pumpOrigin;

	protected float thisPumpDelay;

	public bool followCamera;

	protected Vector3 lastCameraPos = Vector3.zero;

	protected override void Awake()
	{
		base.Awake();
		if (pump != null)
		{
			pumpT = pump.transform;
			pumpPos = pump.transform.localPosition;
		}
		weaponActive = false;
	}

	protected override void Update()
	{
		WaitAndPump();
		ExecuteKick();
		base.Update();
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
	}

	protected virtual void RotateLauncher(Vector3 aimPosition)
	{
		if (aimPosition != Vector3.zero)
		{
			Quaternion rotation = Quaternion.LookRotation(aimPosition, new Vector3(0f, 0f, 1f));
			rotation.x = 0f;
			rotation.y = 0f;
			base.gameObject.transform.rotation = rotation;
			if ((bool)stationaryShell)
			{
				Transform transform = stationaryShell.transform;
				transform.rotation = rotation;
				transform.position = bulletShellPopTransform.position;
			}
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

	protected virtual void ReloadGun()
	{
		justReloaded = true;
		ammoRemain = ammoCount[GetWeaponLevel()];
		coolDownTimer = reloadTime[GetWeaponLevel()];
		if ((bool)clip)
		{
			StartCoroutine(executeReloadAnimation(reloadTime[GetWeaponLevel()]));
		}
		else
		{
			StartCoroutine(WaitAndPlayReloadSound(reloadTime[GetWeaponLevel()] / 2f));
		}
	}

	protected virtual void DoKick(Vector3 direction)
	{
		if (!(kickDist[GetWeaponLevel()] <= 0f) && !(kickTime[GetWeaponLevel()] <= 0f))
		{
			if (kickStart > 0f)
			{
				theTransform.localPosition = kickOrigin;
			}
			kickStart = Time.time;
			kickDir = direction.normalized;
			kickDir *= kickDist[GetWeaponLevel()];
			kickDir.z = 0f;
			kickOrigin = theTransform.localPosition;
		}
	}

	protected Vector3 Animate(Vector3 startPos, Vector3 endPos, float currentTime, float endTime)
	{
		return startPos + (endPos - startPos) * (currentTime / endTime);
	}

	protected virtual void ExecuteKick()
	{
		if (kickStart < 0f)
		{
			return;
		}
		int num = GetWeaponLevel();
		if (Time.time <= kickStart + kickTime[num] * 0.4f)
		{
			theTransform.localPosition = Animate(kickOrigin, kickOrigin + kickDir, Time.time - kickStart, kickTime[num] * 0.4f);
		}
		else if (Time.time <= kickStart + kickTime[num])
		{
			theTransform.localPosition = Animate(kickOrigin + kickDir, kickOrigin, Time.time - (kickStart + kickTime[num] * 0.4f), kickTime[num] * 0.6f);
		}
		else if (Time.time > kickStart + kickTime[num])
		{
			if (!weaponActive)
			{
				theTransform.position = GHConst.POS_OFF_SCREEN;
			}
			else
			{
				theTransform.localPosition = kickOrigin;
			}
			kickStart = -1f;
		}
	}

	protected virtual void DoPump(float ipumpDelay)
	{
		if ((bool)pump)
		{
			if (pumpStart > 0f)
			{
				pumpT.localPosition = pumpOrigin;
			}
			pumpStart = Time.time;
			pumpDir = new Vector3(0f, 1f, 0f) * (0f - pumpDist);
			pumpOrigin = pumpT.localPosition;
			thisPumpDelay = ipumpDelay;
		}
	}

	protected virtual void WaitAndPump()
	{
		if (pumpStart < 0f)
		{
			return;
		}
		float num = pumpStart + thisPumpDelay;
		int num2 = GetWeaponLevel();
		if (!(Time.time <= num))
		{
			if (Time.time <= num + pumpTime[num2] * 0.5f)
			{
				pumpT.localPosition = Animate(pumpOrigin, pumpOrigin + pumpDir, Time.time - num, pumpTime[num2] * 0.5f);
			}
			else if (Time.time <= num + pumpTime[num2])
			{
				pumpT.localPosition = Animate(pumpOrigin + pumpDir, pumpOrigin, Time.time - (num + pumpTime[num2] * 0.5f), pumpTime[num2] * 0.5f);
			}
			else if (Time.time > num + pumpTime[num2])
			{
				pumpT.localPosition = pumpOrigin;
				pumpStart = -1f;
			}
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
			GameObject gameObject2 = null;
			gameObject2 = shotPSOnBulletCreationPrefab[num];
			if (gameObject2 != null)
			{
				Vector3 position = muzzleTransform.position;
				position.z = -0.7f;
				Quaternion iRotation = Quaternion.LookRotation(vector, new Vector3(0f, 0f, 1f));
				iRotation.x = 0f;
				iRotation.y = 0f;
				PlayScene.instance.InstantiateManagedGO(gameObject2, position, iRotation);
			}
		}
		return weaponScript;
	}

	protected override void LaunchWeapon(WeaponScript iWeaponScript, Vector3 iLaunchVector, float iLaunchForce, bool iTapToAutoAim)
	{
		Vector3 zero = Vector3.zero;
		zero = iLaunchVector;
		iWeaponScript.rigidbody.AddForce(zero.normalized * iLaunchForce, ForceMode.Acceleration);
		Quaternion rotation = Quaternion.LookRotation(zero, new Vector3(0f, 0f, -1f));
		rotation.x = 0f;
		rotation.y = 0f;
		iWeaponScript.transform.rotation = rotation;
	}

	public GameObject PopStationaryBulletShell(Vector3 launcherPosition)
	{
		if (bulletShellPrefab == null)
		{
			return null;
		}
		if (stationaryShell != null)
		{
			PopBulletShell(launcherPosition);
		}
		Vector3 position = launcherPosition;
		if (popBulletShellsInfrontOfGun)
		{
			position.z = -0.64000005f;
		}
		else
		{
			position.z = -0.44000003f;
		}
		GameObject gameObject = WeaponManagerHandler.InstantiateWeapon(bulletShellPrefab, isPermanent: false);
		Transform transform = gameObject.transform;
		transform.position = position;
		transform.Rotate(0f, 0f, theTransform.eulerAngles.z);
		gameObject.rigidbody.useGravity = false;
		stationaryShell = gameObject;
		return gameObject;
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
		GameObject gameObject;
		if ((bool)stationaryShell)
		{
			gameObject = stationaryShell;
			Transform transform = gameObject.transform;
			transform.position = position;
			gameObject.rigidbody.useGravity = true;
			stationaryShell = null;
		}
		else
		{
			gameObject = WeaponManagerHandler.InstantiateWeapon(bulletShellPrefab, isPermanent: false);
			gameObject.transform.position = position;
			gameObject.transform.Rotate(0f, 0f, z);
		}
		gameObject.rigidbody.AddForce(vector * bulletShellPopForce * gameObject.rigidbody.mass);
		gameObject.transform.parent = theTransform;
		gameObject.rigidbody.AddRelativeForce(new Vector3(0f, -2f, 0f) * Mathf.Abs(bulletShellPopForce));
		gameObject.transform.parent = null;
		return gameObject;
	}

	protected IEnumerator WaitAndPlayReloadSound(float waitSeconds)
	{
		yield return new WaitForSeconds(waitSeconds);
		GHTool.PlaySound(reloadSound, base.transform.position);
	}

	protected IEnumerator executeReloadAnimation(float waitSeconds)
	{
		GameObject oldClip = UnityEngine.Object.Instantiate(clip) as GameObject;
		Transform clipT = clip.transform;
		Transform oldClipT = oldClip.transform;
		Vector3 originalPos = clipT.localPosition;
		clipT.position = GHConst.POS_OFF_SCREEN;
		oldClipT.parent = theTransform;
		oldClipT.localScale = clipT.localScale;
		oldClipT.localPosition = originalPos;
		oldClipT.rotation = clipT.rotation;
		yield return new WaitForSeconds(waitSeconds * 0.2f);
		if (reloadSound != null)
		{
			GHTool.PlaySound(reloadSound, theTransform.position);
		}
		oldClip.AddComponent<Rigidbody>();
		oldClip.AddComponent<CapsuleCollider>();
		oldClip.rigidbody.constraints = (RigidbodyConstraints)56;
		oldClip.collider.material.bounciness = 1f;
		oldClip.rigidbody.mass = 2f;
		destroyThisTimed script = oldClip.AddComponent<destroyThisTimed>();
		script.destroyTime = clipDestroyTime;
		oldClipT.parent = null;
		float angle = theTransform.rotation.eulerAngles.z * (float)Math.PI / 180f;
		float x = Mathf.Cos(angle) * (0f - flipScale) + UnityEngine.Random.Range(-0.2f, 0.2f);
		float y = Mathf.Sin(angle) * (0f - flipScale) + UnityEngine.Random.Range(-0.2f, 0.2f);
		Vector3 aimVector = new Vector3(x, y, 0f);
		oldClip.rigidbody.AddForce(aimVector * (0f - clipEjectForce));
		yield return new WaitForSeconds(waitSeconds * 0.5f);
		clipT.localPosition = originalPos;
		if (reloadSound2 != null)
		{
			GHTool.PlaySound(reloadSound2, theTransform.position);
		}
	}
}
