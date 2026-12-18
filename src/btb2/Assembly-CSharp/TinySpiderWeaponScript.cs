using System.Collections;
using UnityEngine;

public class TinySpiderWeaponScript : WeaponScript
{
	public bool homingEnabled;

	public float homingForce = 100f;

	public float homingMaximumSpeed = 2f;

	public float homingRotateSpeed = 500f;

	public float hitCoolDownTime = 1f;

	public float stageFloorY;

	public float spiderFloorDistance = -0.3f;

	public Color greenColor = new Color(0.25f, 0.75f, 0.25f);

	protected bool attachBossAttack;

	protected bool detached;

	public float attachForce = 10f;

	protected int numBossParts = 6;

	protected BossScript boss;

	protected float currentAnimationRate;

	protected bool movingRight = true;

	public float attachedSpeed = 0.05f;

	public float detachTime = 10f;

	public float swarmTime = 3f;

	protected Transform bossPart;

	protected BodyPart bossBodyPart;

	protected float bossPartRadius = 0.038f;

	protected Vector3 spiderPosition = Vector3.zero;

	protected bool spacePhysics;

	private Vector3 randomPosition = Vector3.zero;

	protected override void Start()
	{
		base.Start();
		boss = PlayScene.instance.GetBoss();
		stageFloorY = PlayScene.instance.getStageFloorY();
		base.rigidbody.rotation = Quaternion.identity;
		if (PlayScene.instance.GetCurrentStageID() == StageID.Spaceship)
		{
			spacePhysics = true;
		}
		StartCoroutine(ChangeBossPart());
		StartCoroutine(DetachSpiderTimed());
	}

	protected override void Update()
	{
		if (boss == null)
		{
			PlayScene.instance.GetBoss();
		}
		if (boss == null)
		{
			return;
		}
		float num = stageFloorY - theTransform.position.y;
		if (num > spiderFloorDistance || spacePhysics)
		{
			homingEnabled = true;
		}
		else
		{
			homingEnabled = false;
		}
		Vector3 vector = bossPart.position - theTransform.position;
		if (homingEnabled && base.gameObject.rigidbody != null && !attachBossAttack)
		{
			float num2 = homingForce * Time.deltaTime;
			Vector3 zero = Vector3.zero;
			if (spacePhysics)
			{
				zero = ((!detached) ? vector : (-vector));
				zero.z = 0f;
				Debug.Log(zero);
			}
			else
			{
				if ((vector.x > 0f && !detached) || (vector.x < 0f && detached))
				{
					movingRight = true;
				}
				else
				{
					movingRight = false;
				}
				zero = ((!movingRight) ? new Vector3(-1f, 0f, 0f) : new Vector3(1f, 0f, 0f));
			}
			base.gameObject.rigidbody.AddForce(zero.normalized * num2, ForceMode.Acceleration);
			if (base.gameObject.rigidbody.velocity.magnitude > homingMaximumSpeed)
			{
				base.gameObject.rigidbody.velocity = base.gameObject.rigidbody.velocity.normalized * homingMaximumSpeed;
			}
		}
		if (base.gameObject.rigidbody != null && attachBossAttack)
		{
			DoAttachedDamage();
			MoveSpider();
			if (vector.sqrMagnitude >= 1f)
			{
				DetachSpider();
			}
		}
	}

	protected virtual void DetachSpider()
	{
		attachBossAttack = false;
		base.rigidbody.isKinematic = false;
		Collider component = base.gameObject.GetComponent<Collider>();
		if (component != null)
		{
			component.isTrigger = false;
		}
		base.transform.parent = null;
		detached = true;
		base.gameObject.layer = 18;
		base.rigidbody.rotation = Quaternion.identity;
	}

	protected virtual IEnumerator DetachSpiderTimed()
	{
		yield return new WaitForSeconds(detachTime);
		DetachSpider();
	}

	protected virtual void AttachSpider()
	{
		Collider component = base.gameObject.GetComponent<Collider>();
		if (component != null)
		{
			component.isTrigger = true;
		}
		attachBossAttack = true;
		base.rigidbody.isKinematic = true;
		base.transform.parent = bossPart.transform;
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART && !detached)
		{
			AttachSpider();
		}
		if (!hasCollided && iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			StartCoroutine(HitCoolDownTimer());
			GameObject explosionPrefabOnBoss = GetExplosionPrefabOnBoss();
			GHTool.PlaySound(collideBossSounds, iCollision.transform.position);
			SendBossDamage(iCollision);
			DoExplosion(explosionPrefabOnBoss, explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, theTransform.position);
			hasCollided = true;
			if (!boss.IsBossDead())
			{
				PlayScene.instance.GetBoss().changeBossColourTowards(greenColor, 0.01f);
			}
		}
	}

	protected virtual void DoAttachedDamage()
	{
		if (!hasCollided && attachBossAttack)
		{
			StartCoroutine(HitCoolDownTimer());
			GameObject explosionPrefabOnBoss = GetExplosionPrefabOnBoss();
			GHTool.PlaySound(collideBossSounds, theTransform.position);
			if (bossBodyPart != null)
			{
				SendBossDamage(bossBodyPart);
			}
			DoExplosion(explosionPrefabOnBoss, explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, theTransform.position);
			hasCollided = true;
			if (!boss.IsBossDead())
			{
				PlayScene.instance.GetBoss().changeBossColourTowards(greenColor, 0.01f);
			}
		}
	}

	protected IEnumerator HitCoolDownTimer()
	{
		yield return new WaitForSeconds(hitCoolDownTime);
		hasCollided = false;
	}

	protected virtual void MoveSpider()
	{
		if (bossPart != null)
		{
			if (bossPart != theTransform.parent)
			{
				theTransform.parent = bossPart;
			}
			spiderPosition = theTransform.localPosition;
			if (Mathf.Abs((spiderPosition - randomPosition).sqrMagnitude) < bossPartRadius / 100f)
			{
				randomPosition = Random.insideUnitCircle * bossPartRadius;
			}
			randomPosition.z = -0.54f;
			spiderPosition = Vector3.Slerp(spiderPosition, randomPosition, Time.deltaTime * attachedSpeed);
			theTransform.localPosition = spiderPosition;
		}
	}

	protected IEnumerator ChangeBossPart()
	{
		BossScript boss = PlayScene.instance.GetBoss();
		if (boss != null)
		{
			while (true)
			{
				float randomBossPart = Random.value;
				if (randomBossPart < 0.4f)
				{
					bossPart = boss.head.transform;
				}
				else if (randomBossPart < 0.6f)
				{
					bossPart = boss.body.transform;
				}
				else if (randomBossPart < 0.7f)
				{
					bossPart = boss.leftHand.transform;
				}
				else if (randomBossPart < 0.8f)
				{
					bossPart = boss.rightHand.transform;
				}
				else if (randomBossPart < 0.9f)
				{
					bossPart = boss.leftFoot.transform;
				}
				else
				{
					bossPart = boss.rightFoot.transform;
				}
				if (bossPart != null)
				{
					if (randomBossPart < 0.4f)
					{
						SphereCollider bossPartCollider = bossPart.GetComponent<SphereCollider>();
						if (bossPartCollider != null)
						{
							bossPartRadius = bossPartCollider.radius;
						}
					}
					else if (randomBossPart < 0.4f)
					{
						CapsuleCollider bossPartCollider2 = bossPart.GetComponent<CapsuleCollider>();
						if (bossPartCollider2 != null)
						{
							bossPartRadius = bossPartCollider2.radius;
						}
					}
					bossBodyPart = bossPart.gameObject.GetComponent<BodyPart>();
				}
				yield return new WaitForSeconds(swarmTime);
			}
		}
		yield return new WaitForSeconds(swarmTime);
	}
}
