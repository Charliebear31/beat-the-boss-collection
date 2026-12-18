using System.Collections;
using UnityEngine;

public class FartWeaponScript : WeaponScript
{
	private bool hasHit = true;

	private float waitTime = 1f;

	protected override void Start()
	{
		base.Start();
		StartCoroutine(Wait());
	}

	protected IEnumerator Wait()
	{
		yield return new WaitForSeconds(waitTime);
		hasHit = false;
	}

	protected void OnTriggerStay(Collider iCollider)
	{
		if (!hasHit && iCollider.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			hasHit = true;
			BossScript currentBoss = PlayScene.instance.GetCurrentBoss();
			if ((bool)currentBoss)
			{
				SendBossDamage(currentBoss.head);
				Vector3 normalized = (currentBoss.bodyTransform.position - base.transform.position).normalized;
				currentBoss.bodyTransform.GetComponent<Rigidbody>().AddForce(normalized * explosionForce);
			}
		}
	}
}
