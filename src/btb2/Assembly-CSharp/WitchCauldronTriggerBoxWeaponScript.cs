using System.Collections;
using UnityEngine;

public class WitchCauldronTriggerBoxWeaponScript : PassThroughWeaponScript
{
	private int HitCount;

	public bool canAttack;

	public AudioClip[] WitchSounds;

	public AudioClip Bubbles;

	protected override void Start()
	{
		base.Start();
		GHTool.PlaySound(WitchSounds, base.transform.position);
		GHTool.PlaySound(Bubbles, base.transform.position);
	}

	public override void OnTriggerEnter(Collider iCollider)
	{
		if (iCollider.gameObject.tag == GHConst.TAG_BODY_PART && canAttack)
		{
			canAttack = false;
			StartCoroutine(DelayNextAttack());
			DoExplosion(explosionPSOnBossPrefab[base.weaponLevelInInt], explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, iCollider.gameObject.transform.position);
			GHTool.PlaySound(collideBossSounds, base.transform.position);
		}
	}

	protected IEnumerator DelayNextAttack()
	{
		yield return new WaitForSeconds(0.5f);
		canAttack = true;
	}

	public override void OnTriggerStay(Collider iCollider)
	{
		if (activateTriggerStay && iCollider.gameObject.tag == GHConst.TAG_BODY_PART && !hasCollidedBoss)
		{
			hasCollidedBoss = true;
			SendBossDamage(iCollider);
			StartCoroutine(RunHitCoolDownTimer());
			DoExplosion(explosionPSOnBossPrefab[base.weaponLevelInInt], explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, iCollider.gameObject.transform.position);
			GHTool.PlaySound(collideBossSounds, base.transform.position);
			HitCount++;
		}
	}
}
