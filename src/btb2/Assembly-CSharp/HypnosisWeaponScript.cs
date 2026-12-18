using UnityEngine;

public class HypnosisWeaponScript : PassThroughWeaponScript
{
	public float hypnotisedDuration = 6f;

	public new virtual void OnTriggerEnter(Collider iCollider)
	{
		if (iCollider.gameObject.tag == GHConst.TAG_BODY_PART && !hasCollidedBoss)
		{
			SendBossDamage(iCollider);
			hasCollidedBoss = true;
			BossScript boss = PlayScene.instance.GetBoss();
			boss.PlayHypnotisedAction(hypnotisedDuration);
			boss.PlaySound(BossSound.Ouch3);
			StopCoroutine("RunHitCoolDownTimer");
			StartCoroutine(RunHitCoolDownTimer());
			Vector3 position = iCollider.gameObject.transform.position;
			DoExplosion(explosionPSOnBossPrefab[base.weaponLevelInInt], explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, position);
			GHTool.PlaySound(collideBossSounds, base.transform.position);
		}
	}
}
