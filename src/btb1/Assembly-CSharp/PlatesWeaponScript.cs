using UnityEngine;

public class PlatesWeaponScript : FruitWeaponScript
{
	public int subType;

	private int NUM_SHARDS = 3;

	private bool exploded;

	public bool showPSOnWall;

	private GameObject[] allShards;

	protected override void Reset()
	{
		base.Reset();
	}

	protected override void Awake()
	{
		base.Awake();
	}

	protected override void Start()
	{
		base.Start();
		if (subType == 0)
		{
			NUM_SHARDS = 4;
		}
		else if (subType == 1)
		{
			NUM_SHARDS = 5;
		}
		allShards = new GameObject[NUM_SHARDS];
		for (int i = 0; i < NUM_SHARDS; i++)
		{
			GameObject gameObject = null;
			if (weaponType == WeaponType.Plates || weaponType == WeaponType.FlamingBottle || weaponType == WeaponType.ValentineCrap)
			{
				gameObject = Resources.Load("Prefabs/Weapon Prefabs/Shard" + Random.Range(1, 5) + "Prefab") as GameObject;
			}
			else if (weaponType == WeaponType.Rock)
			{
				gameObject = Resources.Load("Prefabs/Weapon Prefabs/SmallRockPrefab") as GameObject;
			}
			if ((bool)gameObject)
			{
				GameObject gameObject2 = Object.Instantiate(gameObject, new Vector3(1000f, 1000f, 100000f), Quaternion.identity) as GameObject;
				gameObject2.active = false;
				allShards[i] = gameObject2;
				float num = 180f;
				Vector3 zero = Vector3.zero;
				zero.z = Random.Range(0f - num, num);
				gameObject2.transform.eulerAngles = zero;
				if (weaponType == WeaponType.Plates || weaponType == WeaponType.FlamingBottle || weaponType == WeaponType.ValentineCrap)
				{
					float num2 = (Random.value - 0.5f) * 0.25f;
					float num3 = (Random.value - 0.5f) * 0.25f;
					float num4 = (Random.value - 0.5f) * 0.25f;
					if (subType == 1)
					{
						gameObject2.GetComponent<ShardsWeaponScript>().setColor(new Vector4(0.36f + num2, 0.65f + num3, 0.37f + num4, 0.7f));
					}
					else if (subType == 2)
					{
						gameObject2.GetComponent<ShardsWeaponScript>().setColor(new Vector4(0.75686276f + num2, 0.7019608f + num3, 0.101960786f + num4, 0.7f));
					}
					else if (subType == 11 && Random.value < 0.3f)
					{
						gameObject2.GetComponent<ShardsWeaponScript>().setColor(new Vector4(0.827451f + num2, 19f / 85f + num2, 0.1764706f + num2, 1f));
					}
					else
					{
						gameObject2.GetComponent<ShardsWeaponScript>().setColor(new Vector4(1f - num2, 1f - num2, 1f - num2, 0.7f));
					}
				}
			}
			else
			{
				Debug.LogError("Can't find shard prefab!");
			}
		}
	}

	protected override void Update()
	{
		base.Update();
	}

	public void DoExplosion(float iRadius, float iPower, float iUpwardMult, Vector3 iPosition, bool showPS)
	{
		Vector3 iPosition2 = iPosition;
		if (destroyAnimationInFrontOfBoss)
		{
			iPosition2.z = -0.7f;
		}
		if (showPS && GetCurrentExplosionPrefab() != null)
		{
			GameController.instance.InstantiatePS(GetCurrentExplosionPrefab(), iPosition2, Quaternion.identity);
		}
		GHUtility.PlaySound(explosionSounds, iPosition);
		if (explosionForce > 1f)
		{
			Collider[] array = Physics.OverlapSphere(iPosition, iRadius);
			Collider[] array2 = array;
			foreach (Collider collider in array2)
			{
				if (!(collider == null) && collider.rigidbody != null)
				{
					collider.rigidbody.AddExplosionForce(iPower, iPosition, iRadius, iUpwardMult);
				}
			}
		}
		if (weaponType == WeaponType.Plates || weaponType == WeaponType.Rock)
		{
		}
		GameObject[] array3 = allShards;
		foreach (GameObject gameObject in array3)
		{
			gameObject.active = true;
			Vector3 position = iPosition;
			float num = 0.6f;
			position.x += (Random.value - 0.5f) * num;
			position.y += Random.value * num;
			position.z = -0.54f;
			gameObject.transform.position = position;
			gameObject.rigidbody.AddExplosionForce(100f * (Random.value * 0.5f + 0.5f), iPosition, 2.5f);
		}
	}

	protected override void OnCollisionEnter(Collision collision)
	{
		if (exploded)
		{
			return;
		}
		float sqrMagnitude = collision.relativeVelocity.sqrMagnitude;
		if (sqrMagnitude >= velocityToExplode && collision.rigidbody.mass > 2f)
		{
			exploded = true;
			GHUtility.PlaySound(collideBossSounds, base.transform.position);
			if (collision.gameObject.tag == "BodyPart")
			{
				SendBossDamage(collision);
				DoExplosion(explosionRadius, explosionForce, explosionUpwardMult, base.gameObject.transform.position, showPS: true);
			}
			else
			{
				DoExplosion(explosionRadius, explosionForce, explosionUpwardMult, base.gameObject.transform.position, showPSOnWall);
			}
			DestroyWeapon();
		}
	}

	public override void DestroyWeapon()
	{
		base.DestroyWeapon();
		if (exploded)
		{
			return;
		}
		GameObject[] array = allShards;
		foreach (GameObject gameObject in array)
		{
			if (gameObject != null)
			{
				Object.Destroy(gameObject);
			}
		}
	}
}
