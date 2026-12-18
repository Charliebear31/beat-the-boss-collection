using UnityEngine;

public class SeedBombSeedWeaponScript : GrenadeWeaponScript
{
	public float rotationSpeed = 10f;

	protected void OnTriggerEnter(Collider iCollider)
	{
		DoExplosionWithDamage(explosionRadius, explosionForce, explosionUpwardMult, base.transform.position);
	}

	protected override void Update()
	{
		rotateSeed();
		base.Update();
	}

	protected virtual void rotateSeed()
	{
		Vector3 vector = base.gameObject.GetComponent<Rigidbody>().velocity.normalized * -1f;
		if (vector != Vector3.zero)
		{
			Quaternion b = Quaternion.LookRotation(vector, new Vector3(0f, 0f, 1f));
			b.x = 0f;
			b.y = 0f;
			base.gameObject.transform.rotation = Quaternion.Slerp(base.gameObject.transform.rotation, b, Time.deltaTime * rotationSpeed);
		}
	}
}
