using System.Collections;
using UnityEngine;

public class SpearWeaponScript : WeaponScript
{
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

	protected const float MIN_FLY_TIME_TO_STAB_WALL = 0.02f;

	protected Quaternion initialRotation;

	public GameObject ropeAnchor;

	private Vector3 initialAnchorPos;

	private LineRenderer lineRenderer;

	public GameObject[] ropeSegments;

	protected override void Start()
	{
		base.Start();
		StartCoroutine(StartCanCollideTimer());
		boss = PlayScene.instance.GetBoss();
		initialRotation = theTransform.rotation;
		lineRenderer = GetComponent<LineRenderer>();
		if (ropeAnchor != null)
		{
			Debug.Log("Position: " + initialAnchorPos.ToString());
			initialAnchorPos = ropeAnchor.transform.position;
		}
	}

	protected override void Update()
	{
		base.Update();
		if (ropeAnchor != null)
		{
			ropeAnchor.GetComponent<Rigidbody>().position = base.gameObject.transform.position;
			ropeAnchor.gameObject.transform.position = base.gameObject.transform.position;
		}
		if (lineRenderer != null)
		{
			int num = 0;
			GameObject[] array = ropeSegments;
			foreach (GameObject gameObject in array)
			{
				Vector3 position = gameObject.gameObject.transform.position;
				lineRenderer.SetPosition(num, position);
				num++;
			}
		}
	}

	protected virtual void FixedUpdate()
	{
		if (ropeAnchor != null)
		{
			ropeAnchor.GetComponent<Rigidbody>().position = base.gameObject.transform.position;
			ropeAnchor.gameObject.transform.position = base.gameObject.transform.position;
		}
		if (boss == null)
		{
			PlayScene.instance.GetBoss();
		}
		if (!(boss == null) && homingEnabled && base.gameObject.GetComponent<Rigidbody>() != null)
		{
			float num = homingForce * Time.deltaTime * base.gameObject.GetComponent<Rigidbody>().mass;
			base.gameObject.GetComponent<Rigidbody>().AddForce((boss.body.transform.position - base.gameObject.transform.position).normalized * num, ForceMode.Force);
			if (base.gameObject.GetComponent<Rigidbody>().velocity != Vector3.zero)
			{
				Quaternion b = Quaternion.LookRotation(base.gameObject.GetComponent<Rigidbody>().velocity, new Vector3(0f, 0f, -1f));
				b.x = 0f;
				b.y = 0f;
				base.gameObject.transform.rotation = Quaternion.Slerp(base.gameObject.transform.rotation, b, Time.deltaTime * homingRotateSpeed);
			}
			if (base.gameObject.GetComponent<Rigidbody>().velocity.magnitude > homingMaximumSpeed)
			{
				base.gameObject.GetComponent<Rigidbody>().velocity = base.gameObject.GetComponent<Rigidbody>().velocity.normalized * homingMaximumSpeed;
			}
		}
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		Transform transform = iCollision.transform;
		base.OnCollisionEnter(iCollision);
		if (!GameModel.IsRatedR() || PlayScene.instance.GetBoss().IsBossDead() || !bulletHoles || Random.value < bulletChance)
		{
		}
		if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			if (!hasAttached && willAttachToBoss)
			{
				Debug.Log("Hit boss");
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
				Debug.Log("Hit wall");
				hasAttached = true;
			}
		}
		else if (!hasAttached && willAttachToWall && canCollideWall)
		{
			hasAttached = true;
		}
		if (hasAttached)
		{
			base.gameObject.GetComponent<Rigidbody>().isKinematic = true;
			if (hasStabbedBoss)
			{
				Debug.Log("Hit boss 2");
				boss.AttachToBoss(base.gameObject, iCollision.gameObject);
			}
			else
			{
				theTransform.parent = iCollision.transform;
			}
			Vector3 localPosition = theTransform.localPosition;
			if (weaponInFrontOfBoss)
			{
				localPosition.z = -0.54f;
			}
			else
			{
				localPosition.z = -0.48f;
			}
			theTransform.localPosition = localPosition;
			theTransform.rotation = initialRotation;
			if (destroyColliderAfterStabbed)
			{
				base.gameObject.GetComponent<Collider>().enabled = false;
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
