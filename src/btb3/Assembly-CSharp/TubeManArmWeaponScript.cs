using System.Collections;
using UnityEngine;

public class TubeManArmWeaponScript : WeaponScript
{
	public float cooldownAfterHit = 0.5f;

	public float pushForce = 50f;

	private BossScript boss;

	protected bool hitCooldown;

	protected override void Start()
	{
		base.Start();
		boss = PlayScene.instance.GetBoss();
	}

	protected void OnTriggerEnter(Collider iCollision)
	{
		if (!hitCooldown)
		{
			if (boss == null)
			{
				boss = PlayScene.instance.GetBoss();
			}
			if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
			{
				Vector3 force = iCollision.gameObject.transform.position - base.transform.position;
				force.Normalize();
				force *= pushForce;
				iCollision.gameObject.GetComponent<Rigidbody>().AddForce(force);
				SendBossDamage(iCollision);
				boss.PlayOuchAction();
				StartCoroutine(HitCooldown());
			}
		}
	}

	protected void OnTriggerStay(Collider iCollision)
	{
		OnTriggerEnter(iCollision);
	}

	private IEnumerator HitCooldown()
	{
		hitCooldown = true;
		yield return new WaitForSeconds(cooldownAfterHit);
		hitCooldown = false;
	}
}
