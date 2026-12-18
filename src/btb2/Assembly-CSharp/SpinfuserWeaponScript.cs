using UnityEngine;

public class SpinfuserWeaponScript : GunWeaponScript
{
	public float minVel = 5f;

	public AudioClip bounceSound;

	public int totalBounces = 10;

	public bool beingHeld = true;

	protected bool firstBossHit = true;

	protected int bounces;

	protected Vector3 oldPos;

	protected override void Update()
	{
		base.Update();
		thePhysics.rotation = Quaternion.FromToRotation(new Vector3(0f, 1f, 0f), new Vector3(thePhysics.velocity.x, thePhysics.velocity.y, 0f));
		if (thePhysics.velocity.magnitude < minVel)
		{
			Vector3 velocity = thePhysics.velocity;
			velocity.Normalize();
			velocity *= minVel;
			thePhysics.velocity = velocity;
		}
		oldPos = theTransform.position;
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		if (beingHeld)
		{
			return;
		}
		GameObject gameObject = null;
		if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART && !firstBossHit)
		{
			gameObject = GetExplosionPrefabOnBoss();
			GHTool.PlaySound(collideBossSounds, iCollision.transform.position);
			SendBossDamage(iCollision);
			SpinfuserWeaponManagerScript.shootingTime = 0f;
			DoExplosion(gameObject, explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, theTransform.position);
			DestroyWeapon();
		}
		else
		{
			if (bounces >= totalBounces)
			{
				gameObject = GetExplosionPrefabOnWall();
				GHTool.PlaySound(collideBossSounds, iCollision.transform.position);
				DoExplosion(gameObject, explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, theTransform.position);
				DestroyWeapon();
			}
			else
			{
				GHTool.PlaySound(bounceSound, theTransform.position, 0.55f);
			}
			bounces++;
		}
		if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			firstBossHit = false;
		}
		if (destroyOnCollision)
		{
			DestroyWeapon();
		}
	}
}
