using UnityEngine;

public class RPGWeaponScript : GrenadeWeaponScript
{
	public delegate void DestroyDroneDelegate();

	public DestroyDroneDelegate destroyDroneDelegate;

	protected override void Start()
	{
		SoundManager.instance.PlaySound(creationSounds, base.transform.position);
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		DoExplosionWithDamage(explosionRadius, explosionForce, explosionUpwardMult, base.transform.position);
	}

	protected void OnTriggerEnter(Collider iCollider)
	{
		AttackDroneWeaponScript component = iCollider.gameObject.GetComponent<AttackDroneWeaponScript>();
		if (component != null)
		{
			DoExplosionWithDamage(explosionRadius, explosionForce, explosionUpwardMult, base.transform.position);
			component.DestroyWeapon();
			if (destroyDroneDelegate != null)
			{
				destroyDroneDelegate();
			}
		}
	}
}
