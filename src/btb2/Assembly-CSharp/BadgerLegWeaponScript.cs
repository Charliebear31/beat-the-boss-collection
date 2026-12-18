using System.Collections;
using UnityEngine;

public class BadgerLegWeaponScript : WeaponScript
{
	public float scratchCooldown = 0.5f;

	private GameObject explosionPrefab;

	protected new void Start()
	{
		base.Start();
		explosionPrefab = GetExplosionPrefabOnBoss();
	}

	protected void OnTriggerEnter(Collider iCollision)
	{
		if (!hasCollided && iCollision.tag == GHConst.TAG_BODY_PART)
		{
			SendBossDamage(iCollision);
			hasCollided = true;
			StartCoroutine(ScratchCooldownTimer());
			if (explosionPrefab != null)
			{
				DoExplosion(explosionPrefab, explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, iCollision.transform.position);
			}
		}
	}

	protected void OnTriggerStay(Collider iCollision)
	{
		OnTriggerEnter(iCollision);
	}

	private IEnumerator ScratchCooldownTimer()
	{
		yield return new WaitForSeconds(scratchCooldown);
		hasCollided = false;
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
	}

	public void ResetCollision()
	{
		hasCollided = false;
	}
}
