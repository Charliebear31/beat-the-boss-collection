using System.Collections;
using UnityEngine;

public class ArrowWeaponScript : HomingWeaponScript
{
	public bool willAttachToBoss = true;

	public bool willAttachToWall = true;

	protected FixedJoint stabJoint;

	public bool destroyColliderAfterStabbed = true;

	protected bool hasAttached;

	protected bool hasStabbedBoss;

	protected bool canCollideWall;

	protected const float MIN_FLY_TIME_TO_STAB_WALL = 0.02f;

	protected Quaternion initialRotation;

	public bool LookRotation;

	protected override void Start()
	{
		base.Start();
		StartCoroutine(StartCanCollideTimer());
		initialRotation = theTransform.rotation;
	}

	protected override void Update()
	{
		base.Update();
		if (LookRotation && !hasAttached && base.gameObject.GetComponent<Rigidbody>().velocity != Vector3.zero)
		{
			Quaternion rotation = Quaternion.LookRotation(base.gameObject.GetComponent<Rigidbody>().velocity, new Vector3(0f, 0f, -1f));
			rotation.x = 0f;
			rotation.y = 0f;
			base.gameObject.transform.rotation = rotation;
		}
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		Transform transform = iCollision.transform;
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
			Object.Destroy(base.gameObject.GetComponent<Rigidbody>());
			if (hasStabbedBoss)
			{
				boss.AttachToBoss(base.gameObject, iCollision.gameObject);
			}
			else
			{
				theTransform.parent = iCollision.transform;
			}
			if (!LookRotation)
			{
				theTransform.rotation = initialRotation;
			}
			if (destroyColliderAfterStabbed)
			{
				base.gameObject.GetComponent<Collider>().enabled = false;
			}
		}
		base.OnCollisionEnter(iCollision);
	}

	protected IEnumerator StartCanCollideTimer()
	{
		yield return new WaitForSeconds(0.02f);
		canCollideWall = true;
	}
}
