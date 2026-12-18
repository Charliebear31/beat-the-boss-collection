using System.Collections;
using UnityEngine;

public class DrillWeaponScript : SlashWeaponScript
{
	public float jointChance = 0.25f;

	public float jointBreakForce = 250f;

	public float hitCoolDownTime = 0.5f;

	public GameObject drillJointPos1;

	public GameObject drillJointPos2;

	public int maxJointHit = 4;

	public GameObject detachExplosionPrefab;

	public float detachExplosionForce = 50f;

	public float detachExplosionTorque = 1300f;

	public float detachExplosionRadius = 1.5f;

	public float detachExplosionUpwardMult = 5f;

	protected Vector3 initJointPos;

	protected int jointHitCount;

	protected FixedJoint drillJoint;

	public float drillMoveTime = 0.2f;

	public GameObject drillBitBody;

	public Transform drillBitPos1;

	public Transform drillBitPos2;

	public float startSoundDelay = 1f;

	public float upgradeScale = 1.5f;

	public float drillHeadSqrMagnitude = 0.04f;

	public static bool flip = true;

	protected BossScript boss;

	protected Transform bossHead;

	protected bool flipped;

	protected override void Start()
	{
		base.Start();
		bossHead = PlayScene.instance.GetBossHeadTransform();
		if (drillBitPos1 == null)
		{
			drillBitPos1 = theTransform;
		}
		else
		{
			initJointPos = drillJointPos1.transform.localPosition;
		}
		if (drillBitPos2 == null)
		{
			drillBitPos2 = theTransform;
		}
		if (base.weaponLevelInInt > 0)
		{
			theTransform.localScale = new Vector3(upgradeScale, upgradeScale, 1f);
		}
		StartCoroutine("PlayStartSound");
	}

	protected virtual IEnumerator PlayStartSound()
	{
		yield return new WaitForSeconds(startSoundDelay);
		GHTool.PlaySound(creationSounds, base.transform.position);
		Debug.Log("starting");
	}

	protected override void Update()
	{
		base.Update();
		if (bossHead == null || boss == null)
		{
			boss = PlayScene.instance.GetBoss();
			if (boss != null)
			{
				bossHead = boss.head.transform;
			}
		}
	}

	public void MoveAndLook(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos)
	{
		if (bossHead == null)
		{
			return;
		}
		Vector3 forward = bossHead.position - theTransform.position;
		if (flip)
		{
			base.transform.rotation = Quaternion.identity;
			flipped = false;
			if (forward.x > 0f)
			{
				flipped = true;
			}
			flip = false;
			Vector3 localScale = theTransform.localScale;
			if (flipped)
			{
				if (localScale.x > 0f)
				{
					localScale.x *= -1f;
				}
			}
			else if (localScale.x < 0f)
			{
				localScale.x *= -1f;
			}
			theTransform.localScale = localScale;
		}
		if (forward.sqrMagnitude > drillHeadSqrMagnitude)
		{
			Quaternion rotation = Quaternion.LookRotation(forward, new Vector3(0f, 0f, -1f));
			rotation.x = 0f;
			rotation.y = 0f;
			base.transform.rotation = rotation;
		}
		Vector3 to = iEndedPos;
		to.x += forward.normalized.x * 0.21f;
		to.y += forward.normalized.y * 0.21f;
		to.z = -0.48f;
		base.gameObject.transform.position = Vector3.Lerp(base.gameObject.transform.position, to, 0.5f);
	}

	protected override void OnTriggerEnter(Collider iCollider)
	{
		GameObject gameObject = null;
		if (iCollider.gameObject.tag == GHConst.TAG_BODY_PART && !hasCollided)
		{
			StartCoroutine("ResetCollisionTimer");
			gameObject = GetExplosionPrefabOnBoss();
			SendBossDamage(iCollider);
			if (Random.value <= jointChance && iCollider.gameObject.name == "head")
			{
				FixedJoint fixedJoint = drillJointPos1.AddComponent<FixedJoint>();
				fixedJoint.breakForce = jointBreakForce;
				fixedJoint.connectedBody = iCollider.rigidbody;
				GHTool.MoveTo(drillJointPos1, drillJointPos2.transform.localPosition, hitCoolDownTime * (float)maxJointHit);
				drillJoint = fixedJoint;
			}
		}
		if (gameObject != null && drillJoint != null)
		{
			DoExplosion(gameObject, explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, drillJoint.transform.position);
		}
	}

	protected virtual IEnumerator ResetCollisionTimer()
	{
		hasCollided = true;
		yield return new WaitForSeconds(hitCoolDownTime);
		if (drillJoint == null)
		{
			hasCollided = false;
			yield break;
		}
		BodyPart attachedPart = drillJoint.connectedBody.GetComponent<BodyPart>();
		if (attachedPart != null)
		{
			StartCoroutine("ResetCollisionTimer");
			GameObject explosionPrefab = GetExplosionPrefabOnBoss();
			SendBossDamage(attachedPart);
			if (explosionPrefab != null && drillJoint != null)
			{
				DoExplosion(explosionPrefab, explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, drillJoint.transform.position);
			}
		}
		if (++jointHitCount == maxJointHit)
		{
			jointHitCount = 0;
			Object.Destroy(drillJoint);
			if (detachExplosionPrefab != null)
			{
				DoExplosion(detachExplosionPrefab, detachExplosionForce, detachExplosionTorque, detachExplosionRadius, detachExplosionUpwardMult, drillJointPos2.transform.position);
			}
			drillJointPos1.transform.localPosition = initJointPos;
		}
	}
}
