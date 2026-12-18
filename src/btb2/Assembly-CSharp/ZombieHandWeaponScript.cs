using UnityEngine;

public class ZombieHandWeaponScript : PassThroughWeaponScript
{
	public delegate void RegisterHit();

	public RegisterHit registerHit;

	public override void OnTriggerEnter(Collider iCollider)
	{
		if (iCollider.gameObject.tag == GHConst.TAG_BODY_PART && !hasCollidedBoss)
		{
			SendBossDamage(iCollider);
			if (registerHit != null)
			{
				registerHit();
			}
			StopCoroutine("RunHitCoolDownTimer");
			StartCoroutine(RunHitCoolDownTimer());
			DoExplosion(explosionPSOnBossPrefab[base.weaponLevelInInt], explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, iCollider.gameObject.transform.position);
			GHTool.PlaySound(collideBossSounds, base.transform.position);
		}
	}
}
