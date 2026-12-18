using UnityEngine;

public class TeapotLiquidWeaponScript : WeaponScript
{
	protected override void OnCollisionEnter(Collision iCollision)
	{
		base.OnCollisionEnter(iCollision);
		DestroyWeapon();
	}

	protected virtual void OnTriggerEnter(Collider icollider)
	{
		GameObject gameObject = icollider.gameObject;
		if (gameObject.tag == "BodyPart")
		{
			if (explosionPSOnBossPrefab[base.weaponLevelInInt] != null)
			{
				DoExplosion(explosionPSOnBossPrefab[base.weaponLevelInInt], explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, icollider.transform.position);
			}
			if (gameObject.tag == "BodyPart")
			{
				GHTool.PlaySound(collideBossSounds, base.transform.position);
				SendBossDamage(gameObject.GetComponent<BodyPart>());
			}
			DestroyWeapon();
		}
	}
}
