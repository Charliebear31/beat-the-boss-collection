using System.Collections;
using UnityEngine;

public class KimchiWeaponScript : FruitWeaponScript
{
	public bool destroyOnHit = true;

	public GameObject floorKimchi;

	public int kimchiEatingMax = 9;

	private static int kimchiEatcount;

	public GameObject kimchiPukePS;

	public Color kimchiColor = new Color(1f, 1f, 1f, 1f);

	protected override void Start()
	{
		base.Start();
		float num = Random.Range(0.5f, 1f);
		Vector3 localScale = base.gameObject.transform.localScale;
		localScale *= num;
		base.gameObject.transform.localScale = localScale;
	}

	protected override void OnCollisionEnter(Collision collision)
	{
		float sqrMagnitude = collision.relativeVelocity.sqrMagnitude;
		DoExplosion(explosionRadius, explosionForce, explosionUpwardMult, base.gameObject.transform.position);
		GHUtility.PlaySound(collideWallSounds, base.transform.position);
		if (collision.gameObject.tag == "BodyPart" && sqrMagnitude > velocityToExplode)
		{
			SendBossDamage(collision);
			float randomScale = 1f;
			float randomPos = 0.3f;
			if (collision.gameObject.name == "head" && !GameController.instance.currentBossRef.IsBossDead())
			{
				if (bossHead != null && Random.Range(1, 100) < 50)
				{
					ShowFruitRemains(prefabFruitRemainsOnHead, bossHead.transform.position, bossHead.gameObject, randomScale, randomPos);
				}
				else
				{
					kimchiEatcount++;
					if (kimchiEatcount >= kimchiEatingMax)
					{
						GameController.instance.currentBossRef.changeEntireBossColour(kimchiColor, 0.5f, dontHealColourUntilNextDeath: false, autoHealColor: true, 1f);
						GameController.instance.currentBossRef.MakeBossPuke(kimchiPukePS);
						kimchiEatcount = 0;
					}
					else
					{
						StopCoroutine("AnimateKimchiReaction");
						StartCoroutine("AnimateKimchiReaction");
					}
				}
			}
			if (GetCurrentExplosionPrefab() != null)
			{
				Vector3 vector = (base.transform.position + collision.transform.position) / 2f;
				vector.z = -0.7f;
			}
			if (destroyOnHit)
			{
				DestroyWeapon();
			}
		}
		if (collision.gameObject.name == "Bottom Wall")
		{
			Vector3 position = base.gameObject.transform.position;
			position.y -= 0.3f;
			GameObject gameObject = Object.Instantiate(floorKimchi, position, Quaternion.identity) as GameObject;
			if (Random.Range(1, 100) < 50)
			{
				Vector3 localScale = gameObject.transform.localScale;
				localScale.x *= -1f;
				gameObject.transform.localScale = localScale;
			}
			if (destroyOnHit)
			{
				DestroyWeapon();
			}
		}
	}

	private IEnumerator AnimateKimchiReaction()
	{
		GameController.instance.currentBossRef.PlayHappyChewingAction(3);
		GameController.instance.currentBossRef.changeEntireBossColour(kimchiColor, 0.5f, dontHealColourUntilNextDeath: false, autoHealColor: true, 1f);
		yield return new WaitForSeconds(1f);
	}
}
