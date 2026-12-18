using System.Collections;
using UnityEngine;

public class ArcadeLaserGunStageObjectScript : StageObjectScript
{
	public GameObject laserPrefab;

	public GameObject laserCreatePS;

	public GameObject laserCollidePrefab;

	protected float timer;

	protected GameObject laserCollideGO;

	protected Quaternion rotation = Quaternion.identity;

	protected Vector3 aimVector;

	public Transform muzzle;

	protected bool isShooting;

	protected bool fireCollider;

	protected override void Start()
	{
		base.Start();
		base.collider.enabled = false;
	}

	protected override void Update()
	{
		base.Update();
		if (timer > 0f)
		{
			timer -= Time.deltaTime;
		}
		if (fireCollider && timer <= 0f && laserCollidePrefab != null && muzzle != null)
		{
			laserCollideGO = PlayScene.instance.InstantiateManagedGO(laserCollidePrefab, muzzle.transform.position, Quaternion.identity);
			if (laserCollideGO != null)
			{
				laserCollideGO.rigidbody.AddForce(-aimVector * 5f, ForceMode.VelocityChange);
			}
			timer = 0.3f;
		}
	}

	protected override void ClickAction(Vector3 iBeganPos, Vector3 iCurrentPos)
	{
		if (!isShooting)
		{
			base.ClickAction(iBeganPos, iCurrentPos);
			StartCoroutine(shoot());
		}
	}

	private IEnumerator shoot()
	{
		GameObject laserGO2 = null;
		GameObject laserCreateGO = null;
		isShooting = true;
		aimVector = base.transform.position - PlayScene.instance.GetBossBodyTransform().position;
		rotation = Quaternion.LookRotation(aimVector, new Vector3(0f, 0f, 1f));
		rotation.x = 0f;
		rotation.y = 0f;
		if (rotation.eulerAngles.z >= 225f && rotation.eulerAngles.z <= 315f)
		{
			rotation.eulerAngles += new Vector3(0f, 0f, 90f);
		}
		else if (rotation.eulerAngles.z < 225f && rotation.eulerAngles.z > 90f)
		{
			rotation.eulerAngles = new Vector3(0f, 0f, -45f);
			aimVector = new Vector3(-1f, 1f, 0f);
		}
		else
		{
			rotation.eulerAngles = new Vector3(0f, 0f, 45f);
			aimVector = new Vector3(-1f, -1f, 0f);
		}
		GHTool.RotateTo(base.gameObject, rotation.eulerAngles, 1f);
		yield return new WaitForSeconds(1f);
		if (laserPrefab != null && muzzle != null)
		{
			if (laserCreatePS != null)
			{
				laserCreateGO = Object.Instantiate(laserCreatePS, muzzle.position + new Vector3(0f, 0f, -0.1f), Quaternion.identity) as GameObject;
			}
			if (laserCreateGO != null)
			{
				laserCreateGO.transform.parent = base.transform;
				Object.Destroy(laserCreateGO.GetComponent<ArcadeLaserGunBeamScript>());
			}
			laserGO2 = Object.Instantiate(laserPrefab, muzzle.position, rotation) as GameObject;
			if (laserGO2 != null)
			{
				laserGO2.transform.parent = base.transform;
				fireCollider = true;
				yield return new WaitForSeconds(3f);
				fireCollider = false;
				yield return new WaitForSeconds(0.5f);
				Object.Destroy(laserGO2);
			}
			if (laserCreateGO != null)
			{
				Object.Destroy(laserCreateGO);
			}
		}
		GHTool.RotateTo(base.gameObject, Vector3.zero, 1f);
		yield return new WaitForSeconds(1f);
		isShooting = false;
	}

	public virtual bool checkFiring()
	{
		return isShooting;
	}
}
