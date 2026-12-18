using System.Collections;
using UnityEngine;

public class GrappleChainsawHookScript : PassThroughWeaponScript
{
	public bool isActive;

	public GameObject DragTo;

	private FixedJoint theJoint;

	public int pullForce = 5000;

	public float grappleTime = 2f;

	public override void OnTriggerEnter(Collider iCollider)
	{
		if (isActive && iCollider.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			SendBossDamage(iCollider);
			DoExplosion(explosionPSOnBossPrefab[base.weaponLevelInInt], explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, iCollider.gameObject.transform.position);
			GHTool.PlaySound(collideBossSounds, base.transform.position);
			if (!(theJoint != null))
			{
				theJoint = base.gameObject.AddComponent<FixedJoint>();
				theJoint.breakForce = 3500f;
				theJoint.connectedBody = iCollider.gameObject.rigidbody;
				StartCoroutine(BreakGrapple());
			}
		}
	}

	public void EndGrapple()
	{
		if (theJoint != null)
		{
			FixedJoint fixedJoint = theJoint;
			fixedJoint.connectedBody = null;
			theJoint = null;
			Object.DestroyObject(fixedJoint);
		}
	}

	private IEnumerator BreakGrapple()
	{
		yield return new WaitForSeconds(grappleTime);
		EndGrapple();
	}
}
