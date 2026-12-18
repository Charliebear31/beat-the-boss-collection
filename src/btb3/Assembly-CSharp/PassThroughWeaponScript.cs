using System.Collections;
using UnityEngine;

public class PassThroughWeaponScript : WeaponScript
{
	protected bool hasCollidedBoss;

	public float hitCoolDownTime = 0.5f;

	public bool activateTriggerStay;

	public virtual void OnTriggerEnter(Collider iCollider)
	{
		if (iCollider.gameObject.tag == GHConst.TAG_BODY_PART && !hasCollidedBoss)
		{
			SendBossDamage(iCollider);
			StopCoroutine("RunHitCoolDownTimer");
			StartCoroutine(RunHitCoolDownTimer());
			DoExplosion(explosionPSOnBossPrefab[base.weaponLevelInInt], explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, iCollider.gameObject.transform.position);
			SoundManager.instance.PlaySound(collideBossSounds, base.transform.position);
		}
	}

	public virtual void OnTriggerStay(Collider iCollider)
	{
		if (activateTriggerStay && iCollider.gameObject.tag == GHConst.TAG_BODY_PART && !hasCollidedBoss)
		{
			hasCollidedBoss = true;
			SendBossDamage(iCollider);
			StopCoroutine("RunHitCoolDownTimer");
			StartCoroutine(RunHitCoolDownTimer());
			DoExplosion(explosionPSOnBossPrefab[base.weaponLevelInInt], explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, iCollider.gameObject.transform.position);
			SoundManager.instance.PlaySound(collideBossSounds, base.transform.position);
		}
	}

	protected IEnumerator RunHitCoolDownTimer()
	{
		yield return new WaitForSeconds(hitCoolDownTime);
		hasCollidedBoss = false;
	}
}
