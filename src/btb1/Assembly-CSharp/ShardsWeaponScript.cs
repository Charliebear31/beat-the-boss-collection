using System.Collections;
using UnityEngine;

public class ShardsWeaponScript : WeaponScript
{
	public int shardNumber;

	private bool canStab;

	public float DESTROY_TIME_ON_BOSS = 15f;

	private GameObject stabbedBodyPart;

	protected override void Reset()
	{
		base.Reset();
		lastForever = true;
	}

	protected override void Awake()
	{
		base.Awake();
	}

	protected override void Start()
	{
		base.Start();
		if ((double)Random.value < 0.2)
		{
			canStab = true;
		}
	}

	protected override void Update()
	{
		base.Update();
	}

	protected override void OnCollisionEnter(Collision collision)
	{
		base.OnCollisionEnter(collision);
		if (canStab && collision.gameObject.tag == "BodyPart")
		{
			StabBoss(collision);
		}
		else if (collision.gameObject.tag == "Wall")
		{
			canStab = true;
		}
	}

	public void setColor(Vector4 iColor)
	{
		tk2dSprite component = base.gameObject.GetComponent<tk2dSprite>();
		if ((bool)component)
		{
			component.color = iColor;
		}
	}

	private IEnumerator DestroyIfTooFarFromBoss()
	{
		yield return new WaitForSeconds(0.2f);
		Collider[] colliders = Physics.OverlapSphere(base.transform.position, 0.001f);
		bool needToDestroy = true;
		Collider[] array = colliders;
		foreach (Collider oneCollider in array)
		{
			if ((bool)oneCollider && oneCollider.gameObject == stabbedBodyPart)
			{
				needToDestroy = false;
			}
		}
		if (needToDestroy)
		{
			DestroyWeapon();
		}
	}

	private void StabBoss(Collision collision)
	{
		ContactPoint contactPoint = collision.contacts[0];
		Quaternion rotation = Quaternion.FromToRotation(Vector3.up, -contactPoint.normal);
		Vector3 point = contactPoint.point;
		base.rigidbody.velocity = Vector3.zero;
		tk2dSprite component = base.gameObject.GetComponent<tk2dSprite>();
		component.spriteId = component.GetSpriteIdByName("Shard" + shardNumber + "_2");
		StopAllCoroutines();
		StartCoroutine(AutoDestroyWeapon(DESTROY_TIME_ON_BOSS));
		GameController.instance.InstantiatePS(GetCurrentExplosionPrefab(), base.transform.position, Quaternion.identity);
		point.z = -0.54f;
		canStab = false;
		Object.Destroy(base.collider);
		Object.Destroy(base.rigidbody);
		base.transform.position = point;
		base.transform.rotation = rotation;
		base.transform.parent = collision.transform;
		stabbedBodyPart = collision.gameObject;
		StartCoroutine(DestroyIfTooFarFromBoss());
		new MessageAttackBoss(collision.gameObject.GetComponent<BodyPart>(), 2f, weaponType, WoundType.Cut, 0.3f, criticalMultiplier);
	}
}
