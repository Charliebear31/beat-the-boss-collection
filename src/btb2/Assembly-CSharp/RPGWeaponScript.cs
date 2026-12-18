using UnityEngine;

public class RPGWeaponScript : GrenadeWeaponScript
{
	protected override void Start()
	{
		GHTool.PlaySound(creationSounds, base.transform.position);
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		DoExplosionWithDamage(explosionRadius, explosionForce, explosionUpwardMult, base.transform.position);
	}
}
