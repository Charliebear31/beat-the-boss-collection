using System.Collections;
using UnityEngine;

public class ShurikenWeaponScript : WeaponScript
{
	protected const float MIN_FLY_TIME_TO_STAB_WALL = 0.02f;

	public bool willAttachToBoss = true;

	public bool willAttachToWall = true;

	protected FixedJoint stabJoint;

	public bool destroyColliderAfterStabbed = true;

	public bool destroyAfterExplosion = true;

	public float homingForceRandomizerMultiplier = 0.2f;

	private bool homingEnabled = true;

	public float homingForce = 100f;

	public float homingMaximumSpeed = 2f;

	public float homingRotateSpeed = 500f;

	protected BossScript boss;

	public bool bulletHoles;

	public float bulletChance = 0.3f;

	protected bool hasAttached;

	protected bool hasStabbedBoss;

	protected bool canCollideWall;

	protected Quaternion initialRotation;

	public float[] hitCooldown = new float[2] { 1f, 1f };

	protected bool isCoolingDown;

	public float pushForce = 1f;

	private GameObject explosionOnBoss;

	public float spinSpeed = 0.5f;

	protected override void Start()
	{
		base.Start();
		StartCoroutine(StartCanCollideTimer());
		isCoolingDown = false;
		homingEnabled = false;
		StartCoroutine(CollideCooldown());
		boss = PlayScene.instance.GetBoss();
		if (Random.value > 0.5f)
		{
			homingForce -= homingForce * (homingForceRandomizerMultiplier * Random.value);
		}
		else
		{
			homingForce += homingForce * (homingForceRandomizerMultiplier * Random.value);
		}
		explosionOnBoss = GetExplosionPrefabOnBoss();
		initialRotation = theTransform.rotation;
	}

	protected override void Update()
	{
		if (boss == null)
		{
			boss = PlayScene.instance.GetBoss();
		}
		if (!(boss == null) && homingEnabled && base.gameObject.rigidbody != null)
		{
			float num = homingForce * Time.deltaTime * base.gameObject.rigidbody.mass;
			Vector3 vector = boss.body.transform.position - base.transform.position;
			base.gameObject.rigidbody.AddForce(vector * vector.sqrMagnitude * num, ForceMode.Force);
			if (base.gameObject.rigidbody.velocity.magnitude > homingMaximumSpeed)
			{
				base.gameObject.rigidbody.velocity = base.gameObject.rigidbody.velocity.normalized * homingMaximumSpeed;
			}
			Vector3 angularVelocity = default(Vector3);
			angularVelocity.z = spinSpeed;
			base.rigidbody.angularVelocity = angularVelocity;
		}
	}

	protected void OnTriggerEnter(Collider iCollision)
	{
		if (isCoolingDown)
		{
			return;
		}
		Transform transform = iCollision.transform;
		if (GameModel.IsRatedR() && !PlayScene.instance.GetBoss().IsBossDead() && bulletHoles && Random.value < bulletChance)
		{
			PlayScene.instance.GetBoss().addBulletHole(iCollision.gameObject);
		}
		if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			if (!hasAttached && willAttachToBoss)
			{
				hasAttached = true;
				hasStabbedBoss = true;
			}
			if (PlayScene.instance.IsBackWall(transform.position))
			{
			}
			Vector3 vector = iCollision.gameObject.transform.position - base.transform.position;
			vector.z = 0f;
			vector = vector.normalized * 10f;
			vector *= pushForce;
			iCollision.gameObject.rigidbody.AddForce(vector);
			hasCollided = false;
			isCoolingDown = true;
			homingEnabled = false;
			StartCoroutine(CollideCooldown());
			SendBossDamage(iCollision);
			if (explosionOnBoss != null)
			{
				PlayScene.instance.InstantiateManagedGO(explosionOnBoss, base.transform.position, Quaternion.identity);
			}
		}
		else if (iCollision.gameObject.tag == GHConst.TAG_WALL || doWallExplosionOnOthers)
		{
			if (!hasAttached && willAttachToWall && canCollideWall)
			{
				hasAttached = true;
			}
		}
		else if (!hasAttached && willAttachToWall && canCollideWall)
		{
			hasAttached = true;
		}
		if (hasAttached)
		{
			Object.Destroy(base.gameObject.rigidbody);
			theTransform.parent = iCollision.transform;
			Vector3 localPosition = theTransform.localPosition;
			if (weaponInFrontOfBoss)
			{
				localPosition.z = -0.03f;
			}
			else
			{
				localPosition.z = 0.03f;
			}
			theTransform.localPosition = localPosition;
			theTransform.rotation = initialRotation;
			if (destroyColliderAfterStabbed)
			{
				base.gameObject.collider.enabled = false;
			}
		}
		if (destroyAfterExplosion)
		{
			DestroyWeapon();
		}
	}

	protected IEnumerator CollideCooldown()
	{
		yield return new WaitForSeconds(hitCooldown[base.weaponLevelInInt]);
		isCoolingDown = false;
		homingEnabled = true;
	}

	protected IEnumerator StartCanCollideTimer()
	{
		yield return new WaitForSeconds(0.02f);
		canCollideWall = true;
	}
}
