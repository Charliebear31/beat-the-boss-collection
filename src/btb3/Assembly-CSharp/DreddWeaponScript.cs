using System.Collections;
using UnityEngine;

public class DreddWeaponScript : GunWeaponScript
{
	public GameObject nextBullet;

	public GameObject explosion;

	public float launchForce;

	public float breakOffTime = 0.5f;

	protected override void Start()
	{
		base.Start();
		hasCollided = false;
		StartCoroutine(BreakOff());
	}

	protected void OnCollisionStay(Collision iCollision)
	{
		if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			hasCollided = true;
		}
		else if (iCollision.gameObject.tag == GHConst.TAG_WALL)
		{
			hasCollided = true;
		}
		if (hasCollided)
		{
			Object.Destroy(base.gameObject);
		}
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		if (hasCollided)
		{
			return;
		}
		GameObject gameObject = null;
		if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			hasCollided = true;
			gameObject = GetExplosionPrefabOnBoss();
			SendBossDamage(iCollision);
			if ((bool)iCollision.gameObject.GetComponent<Rigidbody>())
			{
				iCollision.gameObject.GetComponent<Rigidbody>().AddExplosionForce(explosionForce, theTransform.position, explosionRadius, explosionUpwardMult);
			}
		}
		else if (iCollision.gameObject.tag == GHConst.TAG_WALL)
		{
			hasCollided = true;
			gameObject = GetExplosionPrefabOnWall();
		}
		if (gameObject != null)
		{
			Vector3 position = theTransform.position;
			if (explosionPSInFrontOfBoss)
			{
				position.z = -0.7f;
			}
			PlayScene.instance.InstantiateManagedGO(gameObject, position, Quaternion.identity);
		}
		if (hasCollided)
		{
			Object.Destroy(base.gameObject);
		}
	}

	private IEnumerator BreakOff()
	{
		while (base.gameObject.activeInHierarchy)
		{
			yield return new WaitForSeconds(breakOffTime);
			Vector3 direction3 = GetComponent<Rigidbody>().velocity;
			direction3.z = 0f;
			Vector3 position = base.transform.position;
			GetComponent<Rigidbody>().AddForce(direction3.normalized * launchForce, ForceMode.Acceleration);
			direction3 = Quaternion.Euler(0f, 0f, 15f) * direction3;
			CreateNewBullet(position, direction3);
			direction3 = Quaternion.Euler(0f, 0f, -30f) * direction3;
			CreateNewBullet(position, direction3);
		}
	}

	private void CreateNewBullet(Vector3 iPosition, Vector3 iLaunchVector)
	{
		if (nextBullet != null)
		{
			GameObject gameObject = null;
			gameObject = Object.Instantiate(nextBullet, iPosition, base.transform.rotation);
			gameObject.GetComponent<Rigidbody>().AddForce(iLaunchVector.normalized * launchForce, ForceMode.Acceleration);
		}
	}
}
