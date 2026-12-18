using System.Collections;
using UnityEngine;

public class LandmineWeaponScript : FruitWeaponScript
{
	private bool canExplode;

	private bool triggered;

	public AudioClip beebeepSound;

	protected override void Start()
	{
		base.Start();
		StartCoroutine(AutoCanExplode());
	}

	protected override void OnCollisionEnter(Collision collision)
	{
		float sqrMagnitude = collision.relativeVelocity.sqrMagnitude;
		if (sqrMagnitude >= velocityToExplode)
		{
			if (collision.gameObject.tag == "BodyPart" && canExplode && !triggered)
			{
				triggered = true;
				GHUtility.PlaySound(beebeepSound, base.transform.position);
				StartCoroutine(ExplodeSoon(collision));
			}
			else if (collision.gameObject.tag == "Wall")
			{
				GHUtility.PlaySound(collideWallSounds, base.transform.position);
				canExplode = true;
			}
		}
	}

	private IEnumerator AutoCanExplode()
	{
		yield return new WaitForSeconds(1f);
		if (!canExplode)
		{
			canExplode = true;
		}
	}

	public virtual void DoExplosion(float iRadius, float iPower, float iUpwardMult, Vector3 iPosition, Collision collision)
	{
		Vector3 position = iPosition;
		if (destroyAnimationInFrontOfBoss)
		{
			position.z = -0.7f;
		}
		if (GetCurrentExplosionPrefab() != null)
		{
			Object.Instantiate(GetCurrentExplosionPrefab(), position, Quaternion.identity);
		}
		GHUtility.PlaySound(explosionSounds[0]);
		Collider[] array = Physics.OverlapSphere(iPosition, iRadius);
		bool flag = false;
		Collider[] array2 = array;
		foreach (Collider collider in array2)
		{
			if (!collider)
			{
				continue;
			}
			if ((bool)collider.rigidbody)
			{
				collider.rigidbody.AddExplosionForce(iPower, iPosition, iRadius, iUpwardMult);
				if (!flag && collider.tag == "BodyPart")
				{
					SendBossDamage(collision);
					flag = true;
				}
			}
			DetonateObject(collider.gameObject);
		}
	}

	private IEnumerator ExplodeSoon(Collision collision)
	{
		yield return new WaitForSeconds(1.1f);
		GHUtility.PlaySound(collideBossSounds, base.transform.position);
		if (GetCurrentExplosionPrefab() != null)
		{
			Vector3 explosionPos = base.transform.position;
			explosionPos.z = -0.7f;
			DoExplosion(explosionRadius, explosionForce, explosionUpwardMult, explosionPos, collision);
		}
		DestroyWeapon();
	}

	public override void DestroyWeapon(bool autoDestoried)
	{
		if (!triggered && autoDestoried)
		{
			Vector3 position = base.gameObject.transform.position;
			if (destroyAnimationInFrontOfBoss)
			{
				position.z = -0.54f;
			}
			Object.Instantiate(GetCurrentExplosionPrefab(), position, Quaternion.identity);
			GHUtility.PlaySound(explosionSounds, base.transform.position);
		}
		Object.Destroy(base.gameObject);
	}
}
