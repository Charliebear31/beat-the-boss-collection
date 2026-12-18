using System;
using System.Collections;
using UnityEngine;

public class VikingSwordWeaponScript : HeroSwordWeaponScript
{
	private bool canStab = true;

	public AudioClip[] heartBeatSounds;

	public AudioClip[] axeThrowSounds;

	public AudioClip[] axehitSounds;

	public bool homingEnabled;

	public float homingForce = 100f;

	public float homingMaximumSpeed = 20f;

	public float homingRotateSpeed = 500f;

	protected BossScript boss;

	protected Transform bossTran;

	protected Transform hammerTran;

	protected float deltaHomingForce;

	private int hitCount1;

	private int VikingbloodLevel;

	protected override void Start()
	{
		boss = PlayScene.instance.GetBoss();
		base.Start();
		turnPSOff();
		BossScript.bossDeathDelegate = (BossScript.BossDeathDelegate)Delegate.Combine(BossScript.bossDeathDelegate, new BossScript.BossDeathDelegate(bossDeathHandler));
		bossTran = PlayScene.instance.GetBossBodyTransform();
		hammerTran = base.gameObject.rigidbody.transform;
		deltaHomingForce = homingForce * base.rigidbody.mass * 8f;
	}

	protected override void OnDragBegin()
	{
		PlayScene.instance.GetBoss().PlaySurpriseAction();
		GHTool.PlaySound(heartBeatSounds, base.transform.position);
		base.OnDragBegin();
		turnPSOn();
	}

	protected override void OnDragMoved()
	{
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
		lastPos = base.transform.position;
	}

	protected override void OnDragEnd()
	{
		GHTool.PlaySound(axeThrowSounds, base.transform.position);
		base.rigidbody.velocity = Vector3.zero;
		base.rigidbody.AddForce((bossTran.position - hammerTran.position).normalized * deltaHomingForce, ForceMode.Force);
		base.rigidbody.AddTorque(Vector3.forward * 1500f);
		IsBeingDragged = false;
		base.rigidbody.constraints = (RigidbodyConstraints)56;
		turnPSOff();
	}

	protected override void OnCollisionEnter(Collision collision)
	{
		if (hasCollidedBoss)
		{
			return;
		}
		bool flag = false;
		float sqrMagnitude = collision.relativeVelocity.sqrMagnitude;
		if (!(sqrMagnitude >= hitBossVelocitySquare))
		{
			return;
		}
		ContactPoint[] contacts = collision.contacts;
		foreach (ContactPoint contactPoint in contacts)
		{
			if (contactPoint.thisCollider.name == "Blade")
			{
				flag = true;
			}
		}
		if (!(collision.gameObject.tag == "BodyPart"))
		{
			return;
		}
		if (canStab && flag)
		{
			FixedJoint fixedJoint = base.gameObject.AddComponent<FixedJoint>();
			fixedJoint.breakForce = 100f;
			fixedJoint.connectedBody = collision.rigidbody;
			canStab = false;
			StartCoroutine(RemoveJointSoon(fixedJoint));
			StartCoroutine(CanStabAgainSoon());
		}
		hasCollidedBoss = true;
		StopCoroutine("RunHitCoolDownTimer");
		StartCoroutine("RunHitCoolDownTimer");
		GHTool.PlaySound(axehitSounds, base.transform.position);
		PlayScene.instance.mainCameraScript.shakeCamera(0.115f, 0.015f);
		if (GameModel.IsRatedR() && !PlayScene.instance.GetBoss().IsBossDead())
		{
			PlayScene.instance.mainCameraScript.AddScreenBlood();
		}
		bool flag2 = true;
		Vector3 zero = Vector3.zero;
		ContactPoint[] contacts2 = collision.contacts;
		for (int j = 0; j < contacts2.Length; j++)
		{
			ContactPoint contactPoint2 = contacts2[j];
			if (contactPoint2.thisCollider.name == "NoCut")
			{
				flag2 = false;
			}
			else
			{
				zero = contactPoint2.point;
			}
		}
		if (flag2)
		{
			SendBossMeleeDamage(collision, dragScript.isBeingDragged);
			GHTool.PlaySound(axehitSounds, base.transform.position);
			DoExplosion(explosionPSOnBossPrefab[base.weaponLevelInInt], explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, collision.transform.position);
			hitCount1++;
			int num = (int)(UnityEngine.Random.value * 100f);
			if (hitCount1 == 3)
			{
				AddBlood();
				hitCount1 = 0;
			}
			else if (hitCount1 == 2 && num < 30)
			{
				AddBlood();
			}
			else if (hitCount1 == 1 && num < 10)
			{
				AddBlood();
			}
		}
	}

	protected override void AddBlood()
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
			VikingbloodLevel = 0;
		}
		else
		{
			gameObject = transform.gameObject;
			VikingbloodLevel++;
		}
		tk2dSprite component = gameObject.GetComponent<tk2dSprite>();
		int num = 0;
		if (VikingbloodLevel >= 3)
		{
			num = component.GetSpriteIdByName(bloodStringName + "3");
		}
		else if (VikingbloodLevel == 2)
		{
			num = component.GetSpriteIdByName(bloodStringName + "2");
		}
		else if (VikingbloodLevel <= 1)
		{
			num = component.GetSpriteIdByName(bloodStringName + "1");
		}
		if (num != 0)
		{
			component.spriteId = num;
		}
		AutoDestroyObject component2 = gameObject.GetComponent<AutoDestroyObject>();
		component2.ResetDestroyTimer();
	}

	private void bossDeathHandler(bool iIsDramaticKill, BossID iBossID, WeaponID iWeaponID, BodyPart iBodyPart)
	{
		if (GameModel.IsRatedR() && weaponID == iWeaponID)
		{
			PlayScene.instance.GetBoss().SeverBossLimb(BodyPartType.Head, doEvenIfDead: true);
		}
	}

	private IEnumerator RemoveJointSoon(FixedJoint iJoint)
	{
		yield return new WaitForSeconds(5f);
		if (iJoint != null)
		{
			UnityEngine.Object.Destroy(iJoint);
		}
	}

	private IEnumerator CanStabAgainSoon()
	{
		yield return new WaitForSeconds(1f);
		canStab = true;
	}
}
