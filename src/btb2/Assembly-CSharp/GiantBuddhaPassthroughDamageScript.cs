using UnityEngine;

public class GiantBuddhaPassthroughDamageScript : PassThroughWeaponScript
{
	private static bool hasFlattenBossFlag;

	protected override void Start()
	{
		StartCoroutine("AutoDestoryGameObject");
		GHTool.PlaySound(creationSounds, base.transform.position);
		hasFlattenBossFlag = false;
	}

	public void SetWeaponLevel(int level)
	{
		base.weaponLevelInInt = level;
	}

	public override void OnTriggerEnter(Collider iCollider)
	{
		if (iCollider.gameObject.tag == GHConst.TAG_BODY_PART && !hasCollidedBoss)
		{
			SendBossDamage(iCollider);
			if (!hasFlattenBossFlag)
			{
				FlattenBoss(iCollider, 4f);
				hasFlattenBossFlag = true;
			}
			DoExplosion(explosionPSOnBossPrefab[base.weaponLevelInInt], explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, iCollider.gameObject.transform.position);
			GHTool.PlaySound(collideBossSounds, base.transform.position);
		}
		if (iCollider.gameObject.tag == GHConst.TAG_WALL)
		{
			hasFlattenBossFlag = true;
		}
	}
}
