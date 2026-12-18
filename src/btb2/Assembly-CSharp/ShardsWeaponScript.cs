using System.Collections;
using UnityEngine;

public class ShardsWeaponScript : WeaponScript
{
	public GameObject bloodPS;

	public int shardNumber;

	public static int shardCount;

	private bool canStab;

	public float DESTROY_TIME_ON_BOSS = 15f;

	private GameObject stabbedBodyPart;

	protected virtual void Reset()
	{
	}

	protected override void Start()
	{
		base.Start();
		if ((double)Random.value < 0.2)
		{
			canStab = true;
		}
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
		Collider[] colliders = Physics.OverlapSphere(base.transform.position, 0.02f);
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
		if (weaponID == WeaponID.Molotov)
		{
			component.spriteId = component.GetSpriteIdByName("MolotovShard" + shardNumber + "_2");
		}
		else
		{
			component.spriteId = component.GetSpriteIdByName("Shard" + shardNumber + "_2");
		}
		StopAllCoroutines();
		ResetDestroyTimer(DESTROY_TIME_ON_BOSS);
		if (GameModel.IsRatedR() && Random.value > 0.5f)
		{
			GameObject gameObject = Object.Instantiate(bloodPS) as GameObject;
			gameObject.transform.position = base.gameObject.transform.position;
			gameObject.transform.parent = base.gameObject.transform;
			StartCoroutine(DestroyBlood(gameObject));
		}
		SendBossDamage(collision);
		point.z = -0.54f;
		canStab = false;
		Object.Destroy(base.collider);
		Object.Destroy(base.rigidbody);
		base.transform.position = point;
		base.transform.rotation = rotation;
		base.transform.parent = collision.transform;
		stabbedBodyPart = collision.gameObject;
		StartCoroutine(DestroyIfTooFarFromBoss());
	}

	protected IEnumerator DestroyBlood(GameObject blood)
	{
		MonoBehaviour.print("Start");
		yield return new WaitForSeconds(Random.value * 3f);
		MonoBehaviour.print("End");
		if ((bool)blood.GetComponent<ParticleSystem>())
		{
			blood.GetComponent<ParticleSystem>().loop = false;
		}
	}

	public void addToShardCount()
	{
		shardCount++;
		if (GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective47).objectiveState == ObjectiveState.Showing && shardCount >= 40)
		{
			GameModel.instance.CompleteObjective(ObjectiveID.Objective47);
		}
	}

	public override void DestroyWeapon()
	{
		shardCount--;
		base.DestroyWeapon();
	}
}
