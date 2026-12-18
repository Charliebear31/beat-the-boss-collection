using System.Collections;
using UnityEngine;

public class BeeWeaponManager : WeaponManager
{
	public bool isGunInFrontOfBoss = true;

	public int[] ammoCount = new int[2];

	public float[] reloadTime = new float[2];

	public AudioClip reloadSound;

	protected int ammoRemain = -1;

	protected float ammoReloadTimer;

	public float bulletShellPopForce = 200f;

	public GameObject bulletShellPrefab;

	public Transform muzzleTransform;

	public Transform bulletShellPopTransform;

	private float COOL_DOWN_AUTO_FIRE;

	private float COOL_DOWN_RAPID_CLICK;

	private bool autoFireOn;

	public GameObject hiveImage;

	protected override void Awake()
	{
		base.Awake();
	}

	protected override void Start()
	{
		base.Start();
		COOL_DOWN_RAPID_CLICK = coolDownClick[GetWeaponLevel()];
		COOL_DOWN_AUTO_FIRE = coolDownAutoFire[GetWeaponLevel()];
		coolDownTimer = 0f;
		initialAutoFireTimer = 0f;
	}

	protected override void Update()
	{
		base.Update();
	}

	public override void InitWeaponManager(WeaponID iWeaponID)
	{
		base.InitWeaponManager(iWeaponID);
		ammoRemain = ammoCount[GetWeaponLevel()];
	}

	private void RotateLauncher(Vector3 aimPosition)
	{
		if (aimPosition != Vector3.zero)
		{
			Quaternion rotation = Quaternion.LookRotation(aimPosition, new Vector3(0f, 0f, 1f));
			rotation.x = 0f;
			rotation.y = 0f;
			if (aimPosition.x < 0f)
			{
				base.gameObject.transform.localScale = new Vector3(1f, 1f, 1f);
			}
			else
			{
				base.gameObject.transform.localScale = new Vector3(-1f, 1f, 1f);
			}
			base.gameObject.transform.rotation = rotation;
		}
	}

	public override void WeaponManagerAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		bool flag = false;
		autoFireOn = false;
		switch (iTouchType)
		{
		case TouchType.OnBegan:
		{
			BossScript boss = PlayScene.instance.GetBoss();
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
				float num = 1f;
				if (boss.head.transform.position.x < theTransform.position.x)
				{
					num = -1f;
				}
				Vector3 localScale = theTransform.localScale;
				theTransform.localScale = new Vector3(num * Mathf.Abs(localScale.x), localScale.y, localScale.z);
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
				coolDownTimer = COOL_DOWN_AUTO_FIRE;
			}
			break;
		}
		case TouchType.OnEnded:
			if (initialAutoFireTimer <= 0f && coolDownTimer <= 0f)
			{
				coolDownTimer = COOL_DOWN_RAPID_CLICK;
			}
			break;
		}
		if (ammoRemain <= 0 && ammoCount[GetWeaponLevel()] > 0)
		{
			ReloadGun();
			flag = false;
		}
		if (flag)
		{
			ammoRemain--;
			WeaponScript weaponScript = CreateWeapon(iTouchedGO, theTransform.position, iEndedPos, launchForce, iTouchType);
			if (weaponScript == null)
			{
				return;
			}
			StopCoroutine("animateHive");
			StartCoroutine(animateHive());
			if (bulletShellPrefab != null && bulletShellPopTransform != null)
			{
				GameObject gameObject = PopBulletShell(bulletShellPopTransform.position);
			}
		}
		if (iTouchType == TouchType.OnEnded)
		{
			theTransform.position = GHConst.POS_OFF_SCREEN;
		}
	}

	protected virtual void ReloadGun()
	{
		ammoRemain = ammoCount[GetWeaponLevel()];
		coolDownTimer = reloadTime[GetWeaponLevel()];
	}

	protected override WeaponScript CreateWeapon(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float iLaunchForce, TouchType iTouchType)
	{
		WeaponScript weaponScript = null;
		GameObject gameObject = WeaponManagerHandler.InstantiateWeapon(weaponPrefab);
		if (gameObject != null)
		{
			weaponScript = gameObject.GetComponent<WeaponScript>();
			weaponScript.InitWeaponScript(iTouchedGO, muzzleTransform.position, (WeaponLevel)GetWeaponLevel());
			Vector3 iLaunchVector = iBeganPos - iEndedPos;
			iLaunchVector.z = 0f;
			LaunchWeapon(weaponScript, iLaunchVector, launchForce, tapToAutoAim);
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

	public GameObject PopBulletShell(Vector3 launcherPosition)
	{
		if (bulletShellPrefab == null)
		{
			return null;
		}
		Vector3 vector = new Vector3(Random.Range(-0.2f, 0.2f), 0.7f, 0f);
		Vector3 position = launcherPosition;
		position.z = -0.54f;
		GameObject gameObject = WeaponManagerHandler.InstantiateWeapon(bulletShellPrefab, isPermanent: false);
		gameObject.transform.position = position;
		gameObject.transform.Rotate(0f, 0f, 100f);
		gameObject.rigidbody.AddForce(vector * bulletShellPopForce * gameObject.rigidbody.mass);
		return gameObject;
	}

	public IEnumerator animateHive()
	{
		GHTool.ScaleTo(hiveImage.gameObject, new Vector3(0.95f, 0.95f, 1f), 0.1f);
		yield return new WaitForSeconds(0.1f);
		GHTool.ScaleTo(hiveImage.gameObject, new Vector3(1f, 1f, 1f), 0.1f);
	}
}
