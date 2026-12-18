using UnityEngine;

public class GlowingDiscWeaponScript : WeaponScript
{
	public float minVel = 5f;

	public AudioClip bounceSound;

	public int totalBounces = 10;

	public bool beingHeld = true;

	public GameObject bouncePS;

	protected bool firstBossHit = true;

	protected int bounces;

	protected Vector3 oldPos;

	protected Rigidbody thePhysics;

	protected override void Start()
	{
		base.Start();
		thePhysics = GetComponent<Rigidbody>();
	}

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
		GameObject gameObject = null;
		PlayScene.instance.InstantiateManagedGO(bouncePS, theTransform.position, Quaternion.identity);
		if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART && !firstBossHit)
		{
			gameObject = GetExplosionPrefabOnBoss();
			SoundManager.instance.PlaySound(collideBossSounds, iCollision.transform.position);
			SendBossDamage(iCollision);
			DoExplosion(gameObject, explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, theTransform.position);
			DestroyWeapon();
		}
		else
		{
			if (bounces >= totalBounces)
			{
				gameObject = GetExplosionPrefabOnWall();
				SoundManager.instance.PlaySound(collideBossSounds, iCollision.transform.position);
				DoExplosion(gameObject, explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, theTransform.position);
				DestroyWeapon();
			}
			else
			{
				Vector3 velocity = GetComponent<Rigidbody>().velocity;
				if (iCollision.collider.name == "LeftWall" || iCollision.collider.name == "RightWall")
				{
					velocity.x *= -1f;
				}
				else if (iCollision.collider.name == "TopWall" || iCollision.collider.name == "BottomWall")
				{
					velocity.y *= -1f;
				}
				base.gameObject.GetComponent<Rigidbody>().velocity = velocity;
				SoundManager.instance.PlaySound(bounceSound, theTransform.position, 0.55f);
			}
			bounces++;
		}
		if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			firstBossHit = false;
		}
	}
}
