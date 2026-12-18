using System.Collections;
using UnityEngine;

public class ArrowWeaponScript : WeaponScript
{
	protected const float MIN_FLY_TIME_TO_STAB_WALL = 0.02f;

	public bool willAttachToBoss = true;

	public bool willAttachToWall = true;

	protected FixedJoint stabJoint;

	public bool destroyColliderAfterStabbed = true;

	public bool destroyAfterExplosion = true;

	public bool homingEnabled;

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

	protected override void Start()
	{
		base.Start();
		StartCoroutine(StartCanCollideTimer());
		boss = PlayScene.instance.GetBoss();
		initialRotation = theTransform.rotation;
	}

	protected override void Update()
	{
		if (boss == null)
		{
			PlayScene.instance.GetBoss();
		}
		if (!(boss == null) && homingEnabled && base.gameObject.rigidbody != null)
		{
			float num = homingForce * Time.deltaTime * base.gameObject.rigidbody.mass;
			base.gameObject.rigidbody.AddForce((boss.body.transform.position - base.gameObject.transform.position).normalized * num, ForceMode.Force);
			if (base.gameObject.rigidbody.velocity != Vector3.zero)
			{
				Quaternion to = Quaternion.LookRotation(base.gameObject.rigidbody.velocity, new Vector3(0f, 0f, -1f));
				to.x = 0f;
				to.y = 0f;
				base.gameObject.transform.rotation = Quaternion.Slerp(base.gameObject.transform.rotation, to, Time.deltaTime * homingRotateSpeed);
			}
			if (base.gameObject.rigidbody.velocity.magnitude > homingMaximumSpeed)
			{
				base.gameObject.rigidbody.velocity = base.gameObject.rigidbody.velocity.normalized * homingMaximumSpeed;
			}
		}
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		Transform transform = iCollision.transform;
		base.OnCollisionEnter(iCollision);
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
			if (!PlayScene.instance.IsBackWall(transform.position))
			{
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
			if (!homingEnabled)
			{
				theTransform.rotation = initialRotation;
			}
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

	protected IEnumerator StartCanCollideTimer()
	{
		yield return new WaitForSeconds(0.02f);
		canCollideWall = true;
	}
}
