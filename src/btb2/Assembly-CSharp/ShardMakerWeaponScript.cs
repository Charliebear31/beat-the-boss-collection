using UnityEngine;

public class ShardMakerWeaponScript : WeaponScript
{
	public WeaponID weaponNeeded;

	public int numOfShards = 3;

	public Color shardColor = Color.white;

	public GameObject[] explosionPS = new GameObject[2];

	public float velocityToExplode = 2.5f;

	public bool showPSOnWall;

	private bool exploded;

	protected GameObject[] allShards;

	protected override void Start()
	{
		base.Start();
		allShards = new GameObject[numOfShards];
		for (int i = 0; i < numOfShards; i++)
		{
			GameObject gameObject = null;
			gameObject = ((weaponID != WeaponID.Molotov) ? (Resources.Load("Weapons/Shard" + Random.Range(1, 5) + "Prefab") as GameObject) : (Resources.Load("Weapons/MolotovShard" + Random.Range(1, 5) + "Prefab") as GameObject));
			if ((bool)gameObject)
			{
				GameObject gameObject2 = Object.Instantiate(gameObject, new Vector3(1000f, 1000f, 100000f), Quaternion.identity) as GameObject;
				if (gameObject2 != null)
				{
					gameObject2.transform.parent = PlayScene.instance.GetCurrentStage().transform;
				}
				gameObject2.active = false;
				allShards[i] = gameObject2;
				float num = 180f;
				Vector3 zero = Vector3.zero;
				zero.z = Random.Range(0f - num, num);
				gameObject2.transform.eulerAngles = zero;
				gameObject2.GetComponent<ShardsWeaponScript>().setColor(shardColor);
			}
		}
	}

	protected override void DoExplosion(GameObject iExplosionPrefab, float iForce, float iTorque, float iRadius, float iUpwardMult, Vector3 iPosition)
	{
		Vector3 position = iPosition;
		if (explosionPSInFrontOfBoss)
		{
			position.z = -0.7f;
		}
		if (iExplosionPrefab != null)
		{
			Object.Instantiate(iExplosionPrefab, position, Quaternion.identity);
		}
		GHTool.PlaySound(explosionSounds, iPosition);
		if (explosionForce > 1f)
		{
			Collider[] array = Physics.OverlapSphere(iPosition, iRadius);
			Collider[] array2 = array;
			foreach (Collider collider in array2)
			{
				if (!(collider == null) && collider.rigidbody != null)
				{
					collider.rigidbody.AddExplosionForce(iForce, iPosition, iRadius, iUpwardMult);
				}
			}
		}
		if (GameModel.instance.serverVars.isInReview || GameModel.instance.BelowLevelToHaveBlood())
		{
			return;
		}
		GameObject[] array3 = allShards;
		foreach (GameObject gameObject in array3)
		{
			if (!(gameObject == null))
			{
				gameObject.GetComponent<ShardsWeaponScript>().addToShardCount();
				gameObject.active = true;
				Vector3 position2 = iPosition;
				float num = 0.6f;
				position2.x += (Random.value - 0.5f) * num;
				position2.y += Random.value * num;
				position2.z = -0.54f;
				gameObject.transform.position = position2;
				gameObject.rigidbody.AddExplosionForce(100f * (Random.value * 0.5f + 0.5f), iPosition, 2.5f);
			}
		}
	}

	protected override void OnCollisionEnter(Collision collision)
	{
		if (!exploded)
		{
			float sqrMagnitude = collision.relativeVelocity.sqrMagnitude;
			if (collision.gameObject.tag == "BodyPart" && sqrMagnitude >= velocityToExplode / 3f)
			{
				SendBossDamage(collision);
			}
			if (sqrMagnitude >= velocityToExplode)
			{
				exploded = true;
				GHTool.PlaySound(collideBossSounds, base.transform.position);
				DoExplosion(explosionPS[base.weaponLevelInInt], explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, base.transform.position);
				DestroyWeapon();
			}
		}
		if (collision.gameObject.tag == GHConst.TAG_WALL)
		{
			GHTool.PlaySound(collideWallSounds, base.transform.position);
		}
	}

	public override void DestroyWeapon()
	{
		if (!exploded)
		{
			GameObject[] array = allShards;
			foreach (GameObject gameObject in array)
			{
				if (gameObject != null)
				{
					Object.Destroy(gameObject);
				}
			}
		}
		base.DestroyWeapon();
	}

	protected void SetIsExploded(bool e)
	{
		exploded = e;
	}
}
