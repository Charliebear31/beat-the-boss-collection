using UnityEngine;

public class SnowBallWeaponScript : FruitWeaponScript
{
	public static int SnowBallTotal;

	public static int GrownSnowBalls;

	public int thisSnowBallID;

	public bool destroyOnHit = true;

	public bool hasGrown;

	public int growSize;

	public int maximumGrownBallsCount = 5;

	public int[] maxSizeByLevel = new int[3] { 10, 15, 20 };

	public AudioClip bigCollisionSound;

	public GameObject largeSnowPS;

	protected override void Start()
	{
		base.Start();
		SnowBallTotal++;
		thisSnowBallID = SnowBallTotal;
	}

	protected override void OnCollisionEnter(Collision collision)
	{
		float sqrMagnitude = collision.relativeVelocity.sqrMagnitude;
		if (collision.gameObject.tag == "BodyPart" && sqrMagnitude > velocityToExplode)
		{
			SendBossSnowBallDamage(collision);
			float randomScale = 1f;
			float randomPos = 0.3f;
			if (collision.gameObject.name == "head" && bossHead != null && Random.Range(1, 100) < 30)
			{
				ShowFruitRemains(prefabFruitRemainsOnHead, bossHead.transform.position, bossHead.gameObject, randomScale, randomPos);
			}
			if (GetCurrentExplosionPrefab() != null && growSize < maxSizeByLevel[currentLevel] / 2)
			{
				Vector3 iPosition = (base.transform.position + collision.transform.position) / 2f;
				iPosition.z = -0.7f;
				DoExplosion(explosionRadius, explosionForce, explosionUpwardMult, iPosition);
				GHUtility.PlaySound(collideBossSounds, base.transform.position);
			}
			else
			{
				Vector3 position = (base.transform.position + collision.transform.position) / 2f;
				position.z = -0.7f;
				GameObject gameObject = Object.Instantiate(largeSnowPS, position, Quaternion.identity) as GameObject;
				GHUtility.PlaySound(bigCollisionSound, base.transform.position);
			}
			if (destroyOnHit)
			{
				DestroyWeapon();
			}
		}
		SnowBallWeaponScript component = collision.gameObject.GetComponent<SnowBallWeaponScript>();
		if (component != null && sqrMagnitude > velocityToExplode && component.thisSnowBallID < thisSnowBallID && (component.hasGrown || GrownSnowBalls < maximumGrownBallsCount))
		{
			GHUtility.PlaySound(bigCollisionSound, base.transform.position);
			component.growSnowBall(growSize + 1);
			Vector3 iPosition2 = (base.transform.position + collision.transform.position) / 2f;
			DoExplosion(explosionRadius, explosionForce, explosionUpwardMult, iPosition2);
			if (hasGrown)
			{
				GrownSnowBalls--;
			}
			if (destroyOnHit)
			{
				DestroyWeapon();
			}
		}
	}

	public void growSnowBall(int size)
	{
		if (!hasGrown && GrownSnowBalls >= maximumGrownBallsCount)
		{
			return;
		}
		base.gameObject.GetComponent<AutoDestroyObject>().ResetDestroyTimer();
		if (growSize < maxSizeByLevel[currentLevel] && growSize + size < maxSizeByLevel[currentLevel])
		{
			growSize += size;
			if (!hasGrown)
			{
				hasGrown = true;
				GrownSnowBalls++;
			}
			Vector3 localScale = base.gameObject.transform.localScale;
			for (int i = 0; i < size; i++)
			{
				localScale *= 1.1f;
			}
			base.gameObject.transform.localScale = localScale;
		}
		else
		{
			growSize = maxSizeByLevel[currentLevel];
		}
	}

	protected void SendBossSnowBallDamage(Collision collision)
	{
		BodyPart component = collision.gameObject.GetComponent<BodyPart>();
		if (!hasGrown)
		{
			new MessageAttackBoss(component, damage[currentLevel], weaponType, woundType, coinsPerHit[currentLevel], criticalMultiplier);
			return;
		}
		GrownSnowBalls--;
		new MessageAttackBoss(component, damage[currentLevel] * (float)growSize * 1.1f, weaponType, woundType, coinsPerHit[currentLevel] * (float)growSize * 1.1f, criticalMultiplier);
	}

	private void OnDestroy()
	{
		if (hasGrown)
		{
			GrownSnowBalls--;
		}
	}
}
