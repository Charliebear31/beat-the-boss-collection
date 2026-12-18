using System;
using System.Collections;
using UnityEngine;

public class HeroSwordWeaponScript : SwordActionMeleeWeaponScript
{
	public tk2dSprite glowSprite;

	public float[] spinAttackChargeTime = new float[2] { 1f, 0.8f };

	protected float spinAttackChargeTimer;

	public float maxMoveToCharge = 0.5f;

	protected Vector3 lastPos = GHConst.POS_OFF_SCREEN;

	protected bool doingSpinAttack;

	public float spinAttackDuration = 1f;

	public AudioClip[] spinSounds;

	private int hitCount;

	public GameObject bloodPrefab;

	public string bloodStringName = "HeroSwordBlood";

	private int bloodLevel;

	protected override void Start()
	{
		base.Start();
		turnPSOff();
		BossScript.bossDeathDelegate = (BossScript.BossDeathDelegate)Delegate.Combine(BossScript.bossDeathDelegate, new BossScript.BossDeathDelegate(bossDeathHandler));
	}

	protected override void OnDragBegin()
	{
		base.OnDragBegin();
		turnPSOn();
	}

	protected override void OnDragMoved()
	{
		if (doingSpinAttack)
		{
			return;
		}
		if (useRotationAction)
		{
			float f = (velocity = (lastX - base.transform.position.x) / Time.deltaTime);
			if (velocity > MAX_ANGLE)
			{
				velocity = MAX_ANGLE;
			}
			else if (velocity < 0f - MAX_ANGLE)
			{
				velocity = 0f - MAX_ANGLE;
			}
			if (Mathf.Abs(f) > MIN_VELOCITY_TO_FLIP)
			{
				lastX = base.transform.position.x;
				base.transform.Rotate(new Vector3(0f, 0f, 1f), velocity);
			}
		}
		float sqrMagnitude = (base.transform.position - lastPos).sqrMagnitude;
		lastPos = base.transform.position;
		if (sqrMagnitude < maxMoveToCharge)
		{
			spinAttackChargeTimer += Time.deltaTime;
			if (glowSprite != null)
			{
				Color color = glowSprite.color;
				color.a = spinAttackChargeTimer / spinAttackChargeTime[base.weaponLevelInInt];
				glowSprite.color = color;
			}
			if (spinAttackChargeTimer >= spinAttackChargeTime[base.weaponLevelInInt])
			{
				DoSpinAttack();
			}
		}
		else
		{
			spinAttackChargeTimer = 0f;
		}
	}

	protected override void OnDragEnd()
	{
		base.OnDragEnd();
		spinAttackChargeTimer = 0f;
		GHTool.FadeTo(glowSprite.gameObject, 0f, 0.1f);
		turnPSOff();
	}

	protected void DoSpinAttack()
	{
		MonoBehaviour.print("Doing Spin Attack");
		doingSpinAttack = true;
		spinAttackChargeTimer = 0f;
		StartCoroutine(spinAttackEnum(spinAttackDuration));
	}

	protected IEnumerator spinAttackEnum(float duration)
	{
		base.rigidbody.constraints = (RigidbodyConstraints)56;
		base.collider.isTrigger = true;
		for (int i = 0; i < 12; i++)
		{
			if (i % 3 == 0)
			{
				GHTool.PlaySound(spinSounds, base.transform.position);
			}
			base.rigidbody.AddTorque(Vector3.forward * 900f);
			yield return new WaitForSeconds(duration / 12f);
		}
		GHTool.RotateTo(base.gameObject, Vector3.zero, duration / 12f);
		yield return new WaitForSeconds(duration / 12f);
		doingSpinAttack = false;
		spinAttackChargeTimer = 0f;
		base.collider.isTrigger = false;
		base.rigidbody.constraints = (RigidbodyConstraints)120;
	}

	protected virtual void OnTriggerEnter(Collider iCollider)
	{
		if (!base.collider.isTrigger)
		{
			return;
		}
		GameObject gameObject = null;
		if (!hasCollidedBoss && iCollider.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			gameObject = explosionPSOnBossPrefab[base.weaponLevelInInt];
			SendBossDamage(iCollider.gameObject.GetComponent<BodyPart>());
			DoExplosion(gameObject, explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, theTransform.position);
			GHTool.PlaySound(collideBossSounds, base.transform.position);
			hitCount++;
			int num = (int)(UnityEngine.Random.value * 100f);
			if (hitCount == 10)
			{
				AddBlood();
				hitCount = 0;
			}
			else if (hitCount == 6 && num < 30)
			{
				AddBlood();
			}
			else if (hitCount == 3 && num < 10)
			{
				AddBlood();
			}
		}
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		if (!hasCollidedBoss && iCollision.gameObject.tag == GHConst.TAG_BODY_PART && base.gameObject.rigidbody.velocity.sqrMagnitude >= hitBossVelocitySquare)
		{
			hitCount++;
			int num = (int)(UnityEngine.Random.value * 100f);
			if (hitCount == 10)
			{
				AddBlood();
				hitCount = 0;
			}
			else if (hitCount == 6 && num < 30)
			{
				AddBlood();
			}
			else if (hitCount == 3 && num < 10)
			{
				AddBlood();
			}
		}
		base.OnCollisionEnter(iCollision);
	}

	protected virtual void AddBlood()
	{
		if (bloodPrefab != null)
		{
			Transform transform = base.gameObject.transform.FindChild("Blood");
			MonoBehaviour.print("transform blood: " + transform);
			GameObject gameObject;
			if (transform == null)
			{
				gameObject = UnityEngine.Object.Instantiate(bloodPrefab) as GameObject;
				gameObject.name = "Blood";
				gameObject.transform.parent = base.gameObject.transform;
				gameObject.transform.localPosition = Vector3.back * 0.01f;
				gameObject.transform.localRotation = Quaternion.identity;
				gameObject.transform.localScale = new Vector3(1f, 1f, 1f);
				bloodLevel = 0;
			}
			else
			{
				gameObject = transform.gameObject;
				bloodLevel++;
			}
			tk2dSprite component = gameObject.GetComponent<tk2dSprite>();
			int num = 0;
			if (bloodLevel >= 2)
			{
				num = component.GetSpriteIdByName(bloodStringName + "1");
			}
			else if (bloodLevel <= 1)
			{
				num = component.GetSpriteIdByName(bloodStringName + "0");
			}
			if (num != 0)
			{
				component.spriteId = num;
			}
			AutoDestroyObject component2 = gameObject.GetComponent<AutoDestroyObject>();
			component2.ResetDestroyTimer();
		}
	}

	protected void turnPSOff()
	{
		ParticleSystem[] componentsInChildren = GetComponentsInChildren<ParticleSystem>();
		ParticleSystem[] array = componentsInChildren;
		foreach (ParticleSystem particleSystem in array)
		{
			particleSystem.enableEmission = false;
		}
	}

	protected void turnPSOn()
	{
		ParticleSystem[] componentsInChildren = GetComponentsInChildren<ParticleSystem>();
		ParticleSystem[] array = componentsInChildren;
		foreach (ParticleSystem particleSystem in array)
		{
			particleSystem.enableEmission = true;
		}
	}

	protected override void OnDestroy()
	{
		BossScript.bossDeathDelegate = (BossScript.BossDeathDelegate)Delegate.Remove(BossScript.bossDeathDelegate, new BossScript.BossDeathDelegate(bossDeathHandler));
		base.OnDestroy();
	}

	private void bossDeathHandler(bool iIsDramaticKill, BossID iBossID, WeaponID iWeaponID, BodyPart iBodyPart)
	{
		if (GameModel.IsRatedR() && weaponID == iWeaponID && doingSpinAttack)
		{
			PlayScene.instance.GetBoss().SeverBossLimb(BodyPartType.Head, doEvenIfDead: true);
		}
	}
}
