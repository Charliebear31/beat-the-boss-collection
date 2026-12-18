using UnityEngine;

public class UFOBeamWeaponScript : GrenadeWeaponScript
{
	public GameObject BeamPS;

	public GameObject BeamExplosionPS;

	protected override void Start()
	{
		base.Start();
		if (BeamPS != null)
		{
			PlayScene.instance.InstantiateManagedGO(BeamPS, base.transform.position, Quaternion.identity);
		}
		base.rigidbody.velocity = new Vector3(0f, -10f, 0f);
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		DoExplosionWithDamage(explosionRadius, explosionForce, explosionUpwardMult, base.transform.position);
	}
}
