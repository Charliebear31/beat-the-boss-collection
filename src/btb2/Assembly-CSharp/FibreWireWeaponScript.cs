using System.Collections;
using UnityEngine;

public class FibreWireWeaponScript : PassThroughWeaponScript
{
	public delegate void RegisterDestroyPointHandler(int myID);

	public GameObject wireGO;

	public GameObject fakeBodyPart;

	public int myPointID;

	public RegisterDestroyPointHandler registerDestroyPointHandler;

	public void RescaleRope(GameObject targetGO)
	{
		StartCoroutine(DoRescale(targetGO));
	}

	public override void OnTriggerEnter(Collider iCollider)
	{
		if (iCollider.gameObject.tag == GHConst.TAG_BODY_PART && !hasCollidedBoss)
		{
			SendBossDamage(iCollider);
			hasCollidedBoss = true;
			StopCoroutine("RunHitCoolDownTimer");
			StartCoroutine("RunHitCoolDownTimer");
			DoExplosion(explosionPSOnBossPrefab[base.weaponLevelInInt], explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, iCollider.gameObject.transform.position);
			GHTool.PlaySound(collideBossSounds[0], base.transform.position);
			if (Random.value < 0.1f && !iCollider.gameObject.name.Contains("head") && GameModel.IsRatedR())
			{
				PlayScene.instance.GetBoss().SeverBossLimb(iCollider.gameObject);
			}
		}
	}

	public override void OnTriggerStay(Collider iCollider)
	{
		if (activateTriggerStay && iCollider.gameObject.tag == GHConst.TAG_BODY_PART && !hasCollidedBoss && iCollider.gameObject.GetComponent<BodyPart>() != null && iCollider.gameObject.GetComponent<BodyPart>().bodyPartType != 0)
		{
			hasCollidedBoss = true;
			SendBossDamage(iCollider);
			hasCollidedBoss = true;
			StopCoroutine("RunHitCoolDownTimer");
			StartCoroutine("RunHitCoolDownTimer");
			DoExplosion(explosionPSOnBossPrefab[base.weaponLevelInInt], explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, iCollider.gameObject.transform.position);
			GHTool.PlaySound(collideBossSounds, base.transform.position);
			if (Random.value < 0.1f && !iCollider.gameObject.name.Contains("head") && GameModel.IsRatedR())
			{
				PlayScene.instance.GetBoss().SeverBossLimb(iCollider.gameObject);
			}
		}
	}

	private IEnumerator DoRescale(GameObject targetGO)
	{
		yield return new WaitForSeconds(0.3f);
		Quaternion rotation = Quaternion.LookRotation(targetGO.transform.position - base.gameObject.transform.position, new Vector3(0f, 0f, -1f));
		rotation.x = 0f;
		rotation.y = 0f;
		base.transform.rotation = rotation;
		targetGO.transform.parent = base.transform;
		GHScaledRopeScript rope = wireGO.GetComponent<GHScaledRopeScript>();
		rope.EndPoint = targetGO;
		rope.RescaleRope();
		targetGO.transform.parent = null;
	}

	protected override void OnDestroy()
	{
		if (registerDestroyPointHandler != null)
		{
			registerDestroyPointHandler(myPointID);
		}
		base.OnDestroy();
	}
}
