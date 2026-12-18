using UnityEngine;

public class TruckBinWeaponScript : WeaponScript
{
	public float explosionCoolDownTime = 0.2f;

	private float explosionCoolDownTimer;

	public GameObject truckGO;

	protected bool hasSpawnedCoins;

	protected override void Update()
	{
		explosionCoolDownTimer -= Time.deltaTime;
	}

	protected override void OnCollisionEnter(Collision collision)
	{
		if (explosionCoolDownTimer <= 0f)
		{
			explosionCoolDownTimer = explosionCoolDownTime;
			if (truckGO.GetComponent<SpawnedTruckWeaponScirpt>().doesTruckStop && !hasSpawnedCoins && GameController.instance.currentBossRef.bossState != 0 && GameController.instance.currentBossRef.bossState != BossState.Recovering)
			{
				hasSpawnedCoins = true;
				MessageCreateCoins messageCreateCoins = new MessageCreateCoins(10f, base.gameObject.transform);
			}
			DoExplosion(explosionRadius, explosionForce, explosionUpwardMult, collision.transform.position, collision.gameObject);
			if (collision.collider.gameObject.tag == "BodyPart")
			{
				MonoBehaviour.print("sending boss damage");
				SendBossDamage(collision);
			}
		}
	}
}
