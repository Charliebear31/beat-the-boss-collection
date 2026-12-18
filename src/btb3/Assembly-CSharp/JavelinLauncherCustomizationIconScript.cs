using System.Collections;
using UnityEngine;

public class JavelinLauncherCustomizationIconScript : WeaponCustomizationIconScript
{
	public float launcherHoldTime = 2f;

	public float launcherShotTime = 0.05f;

	public float launcherShotDist = 0.1f;

	public Transform launcherPSPosition;

	public GameObject javelinShotPS;

	public GameObject launcher;

	public GameObject bullet;

	public float bulletTime = 1f;

	public Transform bulletInitTrans;

	public Transform bulletEndTrans;

	protected Vector3 bulletInitPos;

	protected Vector3 bulletEndPos;

	protected bool firing;

	protected float bulletTimer;

	protected override void Start()
	{
		base.Start();
		StartCoroutine(ActivateLauncher());
		if (bullet != null)
		{
			bullet.SetActive(value: false);
		}
	}

	protected virtual IEnumerator ActivateLauncher()
	{
		while (true)
		{
			StartCoroutine(LaunchIconBullet());
			if (javelinShotPS != null && launcherPSPosition != null)
			{
				PlayScene.instance.InstantiateManagedGO(javelinShotPS, launcherPSPosition.position, Quaternion.identity);
			}
			if (launcher != null)
			{
				GHTool.MoveBy(launcher, new Vector3(0f, 0f - launcherShotDist, 0f), launcherShotTime);
			}
			yield return new WaitForSeconds(launcherShotTime);
			if (launcher != null)
			{
				GHTool.MoveBy(launcher, new Vector3(0f, launcherShotDist, 0f), launcherShotTime);
			}
			yield return new WaitForSeconds(launcherHoldTime);
		}
	}

	public virtual IEnumerator LaunchIconBullet()
	{
		Debug.Log("place1");
		if (bullet != null)
		{
			Debug.Log("place2");
			bulletTimer = 0f;
			bullet.SetActive(value: true);
			bulletInitPos = bulletInitTrans.position;
			bulletEndPos = bulletEndTrans.position;
			bullet.transform.position = bulletInitPos;
			firing = true;
			yield return new WaitForSeconds(bulletTime);
			bullet.SetActive(value: false);
			firing = false;
		}
	}

	protected virtual void Update()
	{
		if (bullet != null && firing)
		{
			bulletTimer += Time.deltaTime;
			bullet.transform.position = Vector3.Lerp(bulletInitPos, bulletEndPos, bulletTimer / bulletTime);
		}
	}
}
