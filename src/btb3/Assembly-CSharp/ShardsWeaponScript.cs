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
		foreach (Collider collider in array)
		{
			if ((bool)collider && collider.gameObject == stabbedBodyPart)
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
		GetComponent<Rigidbody>().velocity = Vector3.zero;
		tk2dSprite component = base.gameObject.GetComponent<tk2dSprite>();
		component.spriteId = component.GetSpriteIdByName("Shard" + shardNumber + "_2");
		StopAllCoroutines();
		ResetDestroyTimer(DESTROY_TIME_ON_BOSS);
		if (GameModel.IsRatedR() && Random.value > 0.5f)
		{
			GameObject gameObject = Object.Instantiate(bloodPS);
			gameObject.transform.position = base.gameObject.transform.position;
			gameObject.transform.parent = base.gameObject.transform;
			StartCoroutine(DestroyBlood(gameObject));
		}
		SendBossDamage(collision);
		point.z = -0.54f;
		canStab = false;
		Object.Destroy(GetComponent<Collider>());
		Object.Destroy(GetComponent<Rigidbody>());
		base.transform.position = point;
		base.transform.rotation = rotation;
		BossScript currentBoss = PlayScene.instance.GetCurrentBoss();
		if (currentBoss != null)
		{
			currentBoss.AttachToBoss(base.gameObject, collision.gameObject);
		}
		stabbedBodyPart = collision.gameObject;
		StartCoroutine(DestroyIfTooFarFromBoss());
	}

	protected IEnumerator DestroyBlood(GameObject blood)
	{
		yield return new WaitForSeconds(Random.value * 3f);
		if ((bool)blood.GetComponent<ParticleSystem>())
		{
			blood.GetComponent<ParticleSystem>().loop = false;
		}
	}

	public void addToShardCount()
	{
		shardCount++;
	}

	public override void DestroyWeapon()
	{
		shardCount--;
		base.DestroyWeapon();
	}
}
