using System;
using System.Collections;
using UnityEngine;

public class JavelinLauncherWeaponManager : WeaponManager
{
	public Vector3 initialPosition = new Vector3(1.2f, -0.8f, -5f);

	public Vector3 initialPositionIpad = new Vector3(1.2f, -1.1f, -5f);

	public float explosionGap = 0.3f;

	public Camera scopeCamera;

	public GameObject scope;

	public GameObject launcher;

	public GameObject javelinBulletPrefab;

	public GameObject javelinShotPS;

	public AudioClip soundLauncherFire;

	public Transform bulletPosition;

	public Transform launcherPSPosition;

	public float launcherHoldTime = 0.2f;

	public float launcherShotDist = 0.1f;

	public float launcherShotTime = 0.05f;

	public float postExplosionTime = 0.2f;

	public Vector3 relaunchPos = Vector3.zero;

	public float relaunchTime = 0.1f;

	public Vector3 midPos = Vector3.zero;

	public float midTime = 0.2f;

	public float holdTime = 1f;

	public float endScale = 0.5f;

	public AudioClip[] bulletSound;

	protected int bombCount;

	protected BossScript boss;

	private bool exploding;

	protected override void Start()
	{
		base.Start();
		boss = PlayScene.instance.GetBoss();
		Vector3 position = GetInitialPosition();
		base.transform.position = position;
		if (bulletPosition != null)
		{
			relaunchPos.z = bulletPosition.position.z;
			midPos.z = bulletPosition.position.z;
			relaunchPos.x = bulletPosition.position.x;
			midPos.x = bulletPosition.position.x;
		}
		else
		{
			relaunchPos.z = -0.54f;
			midPos.z = -0.54f;
		}
	}

	protected override void Update()
	{
		base.Update();
		if (boss == null)
		{
			boss = PlayScene.instance.GetBoss();
		}
		if (scopeCamera != null && boss != null && !exploding)
		{
			scopeCamera.transform.position = boss.head.transform.position;
		}
	}

	protected override WeaponScript CreateWeapon(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float iLaunchForce, TouchType iTouchType)
	{
		WeaponScript weaponScript = base.CreateWeapon(iTouchedGO, iBeganPos, iEndedPos, iLaunchForce, iTouchType);
		if (weaponScript != null && scopeCamera != null)
		{
			scopeCamera.transform.position = iEndedPos;
		}
		return weaponScript;
	}

	protected override void LaunchWeapon(WeaponScript iWeaponScript, Vector3 iLaunchVector, float iLaunchForce, bool iTapToAutoAim)
	{
		iWeaponScript.destroyWeaponDelegate = (WeaponScript.DestroyWeaponDelegate)Delegate.Combine(iWeaponScript.destroyWeaponDelegate, new WeaponScript.DestroyWeaponDelegate(RemoveBombFromSet));
		StartCoroutine(LaunchBomb((C4WeaponScript)iWeaponScript));
		StartCoroutine(ActivateLauncher());
		exploding = true;
		bombCount++;
	}

	private void RemoveBombFromSet(WeaponScript iWeaponScript)
	{
		if (--bombCount <= 0)
		{
			StartCoroutine(ResetCamera());
		}
	}

	protected virtual IEnumerator ResetCamera()
	{
		yield return new WaitForSeconds(postExplosionTime);
		if (bombCount == 0)
		{
			exploding = false;
		}
	}

	protected virtual IEnumerator LaunchBomb(C4WeaponScript bomb)
	{
		yield return new WaitForSeconds(launcherHoldTime);
		GameObject javelinBullet = UnityEngine.Object.Instantiate(javelinBulletPrefab);
		if (javelinBullet != null)
		{
			JavelinLauncherBulletScript component = javelinBullet.GetComponent<JavelinLauncherBulletScript>();
			if (component != null)
			{
				Vector3 position = bomb.transform.position;
				position.z = bulletPosition.position.z;
				component.InitializeCustomization(currentSkin);
				StartCoroutine(component.LaunchBullet(bulletPosition.position, relaunchPos, midPos, position, relaunchTime, midTime, holdTime, explosionGap - relaunchTime - midTime - holdTime, endScale, bomb));
			}
		}
	}

	protected virtual IEnumerator ActivateLauncher()
	{
		yield return new WaitForSeconds(launcherHoldTime);
		SoundManager.instance.PlaySound(soundLauncherFire);
		if (javelinShotPS != null && launcherPSPosition != null)
		{
			PlayScene.instance.InstantiateManagedGO(javelinShotPS, launcherPSPosition.position, Quaternion.identity);
		}
		if (launcher != null)
		{
			GHTool.MoveBy(launcher, new Vector3(0f, 0f - launcherShotDist, 0f), launcherShotTime);
		}
		yield return new WaitForSeconds(0.05f);
		if (launcher != null)
		{
			GHTool.MoveBy(launcher, new Vector3(0f, launcherShotDist, 0f), 0.05f);
		}
	}

	protected override IEnumerator DestroyManagerSoon()
	{
		yield return new WaitForSeconds(0.001f);
		if (PlayScene.instance.GetCurrentWeaponID() != weaponID)
		{
			theTransform.position = GHConst.POS_OFF_SCREEN;
		}
		yield return new WaitForSeconds(DEFAULT_WEAPON_MANAGER_DESTROY_TIME);
		if (base.gameObject != null)
		{
			CheckAndDestroyWeaponManager();
		}
	}

	protected Vector3 GetInitialPosition()
	{
		if (GameModel.IsIPad())
		{
			return initialPositionIpad;
		}
		return initialPosition;
	}
}
