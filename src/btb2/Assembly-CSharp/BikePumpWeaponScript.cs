using System.Collections;
using UnityEngine;

public class BikePumpWeaponScript : PointTowardsBossActionMeleeWeapon
{
	public float bossAttachDelay = 1f;

	public GameObject bossAttachPoint;

	private BossScript boss;

	private FixedJoint theJoint;

	private bool canAttack = true;

	protected override void Update()
	{
		base.Update();
		if (boss == null)
		{
			boss = PlayScene.instance.GetCurrentBoss();
		}
	}

	protected new void OnCollisionEnter(Collision iCollision)
	{
		if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART && !hasCollided && IsBeingDragged)
		{
			StartCoroutine("WaitAndAttachToBoss", iCollision);
			hasCollided = true;
		}
	}

	protected void OnCollisionExit(Collision iCollision)
	{
		if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART && hasCollided && IsBeingDragged)
		{
			StopCoroutine("WaitAndAttachToBoss");
			hasCollided = false;
		}
	}

	private IEnumerator WaitAndAttackBoss()
	{
		canAttack = false;
		yield return new WaitForSeconds(hitCoolDownTime);
		canAttack = true;
	}

	private IEnumerator WaitAndAttachToBoss(Collision iCollision)
	{
		yield return new WaitForSeconds(bossAttachDelay);
		if (boss != null && boss.bossState != 0)
		{
			Debug.Log("Attaching to boss");
			AttachBoss(boss.head.gameObject);
		}
	}

	public void AttachBoss(GameObject bossGO)
	{
		if (theJoint == null)
		{
			Vector3 position = bossAttachPoint.transform.position;
			position.z = bossGO.transform.position.z;
			bossGO.transform.position = position;
			Quaternion rotation = bossGO.transform.rotation;
			rotation.z = 0f;
			bossGO.transform.rotation = rotation;
			theJoint = base.gameObject.AddComponent<FixedJoint>();
			theJoint.breakForce = 3500f;
			theJoint.connectedBody = bossGO.gameObject.rigidbody;
		}
	}
}
