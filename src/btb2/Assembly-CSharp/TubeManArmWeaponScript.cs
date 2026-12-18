using System.Collections;
using UnityEngine;

public class TubeManArmWeaponScript : WeaponScript
{
	public float cooldownAfterHit = 0.5f;

	public float pushForce = 50f;

	private bool hitCooldown;

	protected void OnTriggerEnter(Collider iCollision)
	{
		if (!hitCooldown && iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			Vector3 force = iCollision.gameObject.transform.position - base.transform.position;
			force.Normalize();
			force *= pushForce;
			iCollision.gameObject.rigidbody.AddForce(force);
			SendBossDamage(iCollision);
			StartCoroutine(HitCooldown());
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
