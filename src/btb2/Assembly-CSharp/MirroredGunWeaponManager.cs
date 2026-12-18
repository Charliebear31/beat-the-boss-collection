using System;
using System.Collections;
using UnityEngine;

public class MirroredGunWeaponManager : WeaponManager
{
	public GameObject gun1;

	public GameObject gun2;

	public GameObject gun1Clip;

	public GameObject gun2Clip;

	public Transform gun1Muzzle;

	public Transform gun2Muzzle;

	public int[] ammoCount = new int[2];

	public float[] reloadTime = new float[2];

	public AudioClip reloadSound;

	protected int ammoRemain = -1;

	protected float ammoReloadTimer;

	public float clipEjectForce = 100f;

	public float clipDestroyTime = 10f;

	public GameObject[] shotPSOnBulletCreationPrefab = new GameObject[2];

	public float[] accuracyAngle = new float[2];

	private bool justReloaded;

	public float bulletShellPopForce = 200f;

	public GameObject bulletShellPrefab;

	public Transform bulletPop1;

	public Transform bulletPop2;

	public bool popBulletShellsInfrontOfGun;

	private Vector3 lastCameraPos = Vector3.zero;

	public override void InitWeaponManager(WeaponID iWeaponID)
	{
		base.InitWeaponManager(iWeaponID);
		ammoRemain = ammoCount[GetWeaponLevel()];
	}

	protected override void Update()
	{
		base.Update();
		Vector3 vector = PlayScene.instance.mainCamera.transform.position - lastCameraPos;
		lastCameraPos = PlayScene.instance.mainCamera.transform.position;
		base.transform.position += vector;
	}

	public override void WeaponManagerAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		float num = coolDownClick[GetWeaponLevel()];
		float num2 = coolDownAutoFire[GetWeaponLevel()];
		bool flag = false;
		justReloaded = false;
		switch (iTouchType)
		{
		case TouchType.OnBegan:
			base.transform.position = Vector3.zero + Vector3.forward * -0.54f + PlayScene.instance.mainCamera.transform.position;
			break;
		case TouchType.OnEnded:
			base.transform.position = GHConst.POS_OFF_SCREEN;
			break;
		default:
		{
			Vector3 position = base.transform.position;
			position.y = (0f - iEndedPos.y) / 2f;
			base.transform.position = position;
			rotateGuns(iEndedPos);
			if (initialAutoFireTimer <= 0f && coolDownTimer <= 0f)
			{
				flag = true;
				coolDownTimer = num2;
			}
			break;
		}
		}
		if (ammoRemain <= 0)
		{
			ReloadGun();
			flag = false;
		}
		if (flag)
		{
			ammoRemain--;
			StartCoroutine(CreateWeapon(iTouchedGO, Vector3.zero, iEndedPos, launchForce, iTouchType));
			RecoilGuns();
		}
	}

	protected void RecoilGuns()
	{
		StartCoroutine(RecoilGunsHelper(0.1f));
	}

	protected IEnumerator RecoilGunsHelper(float time)
	{
		float recoilAmount = 0.2f;
		GHTool.MoveBy(gun1, gun1.transform.rotation * (recoilAmount * Vector3.down), time / 2f);
		yield return new WaitForSeconds(time / 2f);
		GHTool.MoveBy(gun1, -(gun1.transform.rotation * (recoilAmount * Vector3.down)), time / 2f);
		yield return new WaitForSeconds(time / 2f);
		yield return new WaitForSeconds(coolDownAutoFire[GetWeaponLevel()] / 2f);
		GHTool.MoveBy(gun2, gun2.transform.rotation * (recoilAmount * Vector3.down), time / 2f);
		yield return new WaitForSeconds(time / 2f);
		GHTool.MoveBy(gun2, -(gun2.transform.rotation * (recoilAmount * Vector3.down)), time / 2f);
		yield return new WaitForSeconds(time / 2f);
	}

	public GameObject PopBulletShell(Transform launchTrans)
	{
		if (bulletShellPrefab == null)
		{
			return null;
		}
		float z = launchTrans.rotation.eulerAngles.z;
		float f = z * (float)Math.PI / 180f;
		float x = Mathf.Cos(f) * launchTrans.lossyScale.x + UnityEngine.Random.Range(-0.2f, 0.2f);
		float y = Mathf.Sin(f) * launchTrans.lossyScale.x + UnityEngine.Random.Range(-0.2f, 0.2f);
		Vector3 vector = new Vector3(x, y, 0f);
		Vector3 position = launchTrans.position;
		if (popBulletShellsInfrontOfGun)
		{
			position.z = -0.64000005f;
		}
		else
		{
			position.z = -0.44000003f;
		}
		GameObject gameObject = WeaponManagerHandler.InstantiateWeapon(bulletShellPrefab, isPermanent: false);
		gameObject.transform.position = position;
		gameObject.transform.Rotate(0f, 0f, z);
		gameObject.rigidbody.AddForce(vector * bulletShellPopForce * gameObject.rigidbody.mass);
		gameObject.transform.parent = theTransform;
		gameObject.rigidbody.AddRelativeForce(new Vector3(0f, -2f, 0f) * Mathf.Abs(bulletShellPopForce));
		gameObject.transform.parent = null;
		return gameObject;
	}

	protected virtual void ReloadGun()
	{
		justReloaded = true;
		ammoRemain = ammoCount[GetWeaponLevel()];
		coolDownTimer = reloadTime[GetWeaponLevel()];
		StartCoroutine(WaitAndPlayReloadSound(reloadTime[GetWeaponLevel()] / 2f));
	}

	protected IEnumerator WaitAndPlayReloadSound(float waitSeconds)
	{
		GameObject oldClip1 = UnityEngine.Object.Instantiate(gun1Clip) as GameObject;
		Transform clipT1 = gun1Clip.transform;
		Transform oldClipT1 = oldClip1.transform;
		Vector3 originalPos1 = clipT1.localPosition;
		clipT1.position = GHConst.POS_OFF_SCREEN;
		oldClipT1.parent = gun1.transform;
		oldClipT1.localScale = clipT1.localScale;
		oldClipT1.localPosition = originalPos1;
		oldClipT1.rotation = clipT1.rotation;
		yield return new WaitForSeconds(waitSeconds * 0.2f);
		oldClip1.AddComponent<Rigidbody>();
		oldClip1.AddComponent<BoxCollider>();
		oldClip1.rigidbody.constraints = (RigidbodyConstraints)56;
		destroyThisTimed script1 = oldClip1.AddComponent<destroyThisTimed>();
		script1.destroyTime = clipDestroyTime;
		oldClipT1.parent = null;
		float angle1 = gun1.transform.rotation.eulerAngles.z * (float)Math.PI / 180f;
		float x1 = Mathf.Cos(angle1) * gun1.transform.localScale.x + UnityEngine.Random.Range(-0.2f, 0.2f);
		float y1 = Mathf.Sin(angle1) * gun1.transform.localScale.x + UnityEngine.Random.Range(-0.2f, 0.2f);
		Vector3 aimVector1 = new Vector3(x1, y1, 0f);
		oldClip1.rigidbody.AddForce(aimVector1 * (0f - clipEjectForce));
		yield return new WaitForSeconds(coolDownAutoFire[GetWeaponLevel()] / 2f);
		GameObject oldClip2 = UnityEngine.Object.Instantiate(gun2Clip) as GameObject;
		Transform clipT2 = gun2Clip.transform;
		Transform oldClipT2 = oldClip2.transform;
		Vector3 originalPos2 = clipT2.localPosition;
		clipT2.position = GHConst.POS_OFF_SCREEN;
		oldClipT2.parent = gun2.transform;
		oldClipT2.localScale = clipT2.localScale;
		oldClipT2.localPosition = originalPos2;
		oldClipT2.rotation = clipT2.rotation;
		GHTool.PlaySound(reloadSound, gun1.transform.position);
		yield return new WaitForSeconds(waitSeconds * 0.2f);
		oldClip2.AddComponent<Rigidbody>();
		oldClip2.AddComponent<BoxCollider>();
		oldClip2.rigidbody.constraints = (RigidbodyConstraints)56;
		destroyThisTimed script2 = oldClip2.AddComponent<destroyThisTimed>();
		script2.destroyTime = clipDestroyTime;
		oldClipT2.parent = null;
		float angle2 = gun2.transform.rotation.eulerAngles.z * (float)Math.PI / 180f;
		float x2 = Mathf.Cos(angle2) * gun2.transform.localScale.x + UnityEngine.Random.Range(-0.2f, 0.2f);
		float y2 = Mathf.Sin(angle2) * gun2.transform.localScale.x + UnityEngine.Random.Range(-0.2f, 0.2f);
		Vector3 aimVector2 = new Vector3(x2, y2, 0f);
		oldClip2.rigidbody.AddForce(aimVector2 * (0f - clipEjectForce));
		yield return new WaitForSeconds(waitSeconds * 0.5f);
		clipT1.localPosition = originalPos1;
		clipT2.localPosition = originalPos2;
		GHTool.PlaySound(reloadSound, gun2.transform.position);
	}

	protected new IEnumerator CreateWeapon(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float iLaunchForce, TouchType iTouchType)
	{
		WeaponScript result3 = null;
		int weaponLevelInInt = GetWeaponLevel();
		GameObject resultGO2 = WeaponManagerHandler.InstantiateWeapon(weaponPrefab);
		if (resultGO2 != null)
		{
			result3 = resultGO2.GetComponent<WeaponScript>();
			result3.InitWeaponScript(iTouchedGO, gun1Muzzle.position, (WeaponLevel)GetWeaponLevel());
			Vector3 launchVector4 = iEndedPos - gun1Muzzle.position;
			launchVector4.z = 0f;
			if (accuracyAngle[weaponLevelInInt] == 0f)
			{
				LaunchWeapon(result3, launchVector4, iLaunchForce, tapToAutoAim);
			}
			else
			{
				float randomRotation2 = UnityEngine.Random.Range((0f - accuracyAngle[weaponLevelInInt]) * 0.5f, accuracyAngle[weaponLevelInInt] * 0.5f);
				launchVector4 = Quaternion.Euler(0f, 0f, randomRotation2) * launchVector4;
				LaunchWeapon(result3, launchVector4, iLaunchForce, tapToAutoAim);
			}
			GameObject shotPSPrefab4 = null;
			shotPSPrefab4 = shotPSOnBulletCreationPrefab[weaponLevelInInt];
			if (shotPSPrefab4 != null)
			{
				Vector3 animationPos2 = gun1Muzzle.position;
				animationPos2.z = -0.7f;
				Quaternion rotation2 = gun1Muzzle.rotation;
				rotation2.x = 0f;
				rotation2.y = 0f;
				PlayScene.instance.InstantiateManagedGO(shotPSPrefab4, animationPos2, rotation2);
			}
			if (bulletShellPrefab != null && bulletPop1 != null)
			{
				PopBulletShell(bulletPop1);
			}
		}
		yield return new WaitForSeconds(coolDownAutoFire[weaponLevelInInt] / 2f);
		resultGO2 = WeaponManagerHandler.InstantiateWeapon(weaponPrefab);
		if (resultGO2 != null)
		{
			result3 = resultGO2.GetComponent<WeaponScript>();
			result3.InitWeaponScript(iTouchedGO, gun2Muzzle.position, (WeaponLevel)GetWeaponLevel());
			Vector3 launchVector2 = gun2Muzzle.position + gun2.transform.rotation * Vector3.up - gun2Muzzle.position;
			launchVector2.z = 0f;
			if (accuracyAngle[weaponLevelInInt] == 0f)
			{
				LaunchWeapon(result3, launchVector2, iLaunchForce, tapToAutoAim);
			}
			else
			{
				float randomRotation = UnityEngine.Random.Range((0f - accuracyAngle[weaponLevelInInt]) * 0.5f, accuracyAngle[weaponLevelInInt] * 0.5f);
				launchVector2 = Quaternion.Euler(0f, 0f, randomRotation) * launchVector2;
				LaunchWeapon(result3, launchVector2, iLaunchForce, tapToAutoAim);
			}
			GameObject shotPSPrefab2 = null;
			shotPSPrefab2 = shotPSOnBulletCreationPrefab[weaponLevelInInt];
			if (shotPSPrefab2 != null)
			{
				Vector3 animationPos = gun2Muzzle.position;
				animationPos.z = -0.7f;
				Quaternion rotation = gun2Muzzle.rotation;
				rotation.x = 0f;
				rotation.y = 0f;
				PlayScene.instance.InstantiateManagedGO(shotPSPrefab2, animationPos, rotation);
			}
			if (bulletShellPrefab != null && bulletPop2 != null)
			{
				PopBulletShell(bulletPop2);
			}
		}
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

	protected virtual void rotateGuns(Vector3 lookAt)
	{
		Vector3 forward = gun1.transform.position - lookAt;
		Quaternion rotation = Quaternion.LookRotation(forward, new Vector3(0f, 0f, 1f));
		rotation.x = 0f;
		rotation.y = 0f;
		gun1.transform.rotation = rotation;
		rotation.z = 0f - rotation.z;
		gun2.transform.rotation = rotation;
	}
}
