using System.Collections;
using UnityEngine;

public class LanceSwordWeaponScript : SwordActionMeleeWeaponScript
{
	public tk2dSprite glowSprite;

	public float[] spinAttackChargeTime = new float[2] { 1f, 0.8f };

	public float maxMoveToCharge = 0.5f;

	public AudioClip[] spinSounds;

	public float spinAttackDuration = 1f;

	public float attackTime = 0.5f;

	public Collider handleCollider;

	public float swordForcePush;

	protected Vector3 lastPos = GHConst.POS_OFF_SCREEN;

	protected bool doingSpinAttack;

	protected float spinAttackChargeTimer;

	protected BossScript boss;

	private bool attackFromRight = true;

	protected bool attached;

	protected float breakForce = 50f;

	private BossScript BS;

	protected float[] severHeadChance = new float[2] { 0.5f, 0.6f };

	protected HingeJoint joint;

	protected bool isHolding;

	public AudioClip[] Trumpet;

	protected override void Start()
	{
		base.Start();
		turnPSOff();
		if (Trumpet != null)
		{
			SoundManager.instance.PlaySound(Trumpet, base.transform.position);
		}
		boss = PlayScene.instance.GetCurrentBoss();
		BS = PlayScene.instance.GetBoss();
	}

	protected override void Update()
	{
		base.Update();
		if (IsBeingDragged)
		{
			Quaternion identity = Quaternion.identity;
			if (boss == null)
			{
				boss = PlayScene.instance.GetCurrentBoss();
			}
			identity = Quaternion.LookRotation(base.transform.localPosition - boss.head.transform.position, new Vector3(0f, 0f, 1f));
			identity.x = 0f;
			identity.y = 0f;
			base.gameObject.transform.rotation = identity;
		}
	}

	protected void DoSpinAttack()
	{
		if (boss == null)
		{
			boss = PlayScene.instance.GetCurrentBoss();
		}
		if (base.transform.position.x > boss.body.transform.position.x)
		{
			attackFromRight = true;
		}
		else
		{
			attackFromRight = false;
		}
		doingSpinAttack = true;
		spinAttackChargeTimer = 0f;
		StartCoroutine(SwordAttackEnum());
	}

	protected void FixTweenerLocations()
	{
		string empty = string.Empty;
		empty = ((!attackFromRight) ? "attackPathLeft" : "attackPathRight");
		Vector3[] path = iTweenPath.GetPath(empty);
		Vector3 zero = Vector3.zero;
		if (boss == null)
		{
			boss = PlayScene.instance.GetCurrentBoss();
		}
		zero = path[8] - boss.body.transform.position;
		zero.z = 0f;
		float z = base.transform.position.z;
		for (int i = 0; i < path.Length; i++)
		{
			ref Vector3 reference = ref path[i];
			reference = path[i] - zero;
			path[i].z = z;
			iTweenPath.paths[empty.ToLower()].nodes[i] = path[i];
		}
	}

	protected void ITweenSword()
	{
		string empty = string.Empty;
		empty = ((!attackFromRight) ? "attackPathLeft" : "attackPathRight");
		wallCollider.isTrigger = true;
		handleCollider.isTrigger = true;
		iTween.MoveTo(base.gameObject, iTween.Hash("path", iTweenPath.GetPath(empty), "time", attackTime, "easetype", iTween.EaseType.linear));
	}

	protected IEnumerator SwordAttackEnum()
	{
		if (spinSounds != null)
		{
			SoundManager.instance.PlaySound(spinSounds, base.transform.position);
		}
		Vector3 aimVec2 = (boss.head.transform.position - base.transform.position).normalized;
		GetComponent<Rigidbody>().AddForce(aimVec2 * swordForcePush, ForceMode.Impulse);
		yield return new WaitForSeconds(spinAttackDuration / 3f);
		if (spinSounds != null)
		{
			SoundManager.instance.PlaySound(spinSounds, base.transform.position);
		}
		aimVec2 = (boss.head.transform.position - base.transform.position).normalized;
		GetComponent<Rigidbody>().AddForce(aimVec2 * swordForcePush, ForceMode.Impulse);
		yield return new WaitForSeconds(spinAttackDuration / 3f);
		if (spinSounds != null)
		{
			SoundManager.instance.PlaySound(spinSounds, base.transform.position);
		}
		aimVec2 = (boss.head.transform.position - base.transform.position).normalized;
		GetComponent<Rigidbody>().AddForce(aimVec2 * swordForcePush, ForceMode.Impulse);
		yield return new WaitForSeconds(spinAttackDuration / 3f);
		doingSpinAttack = false;
		spinAttackChargeTimer = 0f;
	}

	protected override void OnDestroy()
	{
		base.OnDestroy();
	}

	protected virtual void OnTriggerEnter(Collider iCollider)
	{
		if (!GetComponent<Collider>().isTrigger)
		{
			return;
		}
		GameObject gameObject = null;
		if (!hasCollidedBoss && iCollider.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			gameObject = explosionPSOnBossPrefab[base.weaponLevelInInt];
			SendBossDamage(iCollider.gameObject.GetComponent<BodyPart>());
			DoExplosion(gameObject, explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, theTransform.position);
			if (collideBossSounds != null)
			{
				SoundManager.instance.PlaySound(collideBossSounds, base.transform.position);
			}
		}
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		if (!attached)
		{
			base.OnCollisionEnter(iCollision);
			if (!doingSpinAttack && isHolding && iCollision.gameObject.name == "head" && !PlayScene.instance.GetBoss().IsBossDead())
			{
				attached = true;
				joint = base.gameObject.AddComponent<HingeJoint>();
				joint.connectedBody = iCollision.gameObject.GetComponent<Rigidbody>();
				joint.breakForce = breakForce;
				StartCoroutine(CanAttachAgainSoon());
				if (iCollision.gameObject.name == "head" && Random.value < severHeadChance[base.weaponLevelInInt])
				{
					GameModel.IsRatedR();
				}
				else
					_ = 0;
			}
		}
	}

	private IEnumerator CanAttachAgainSoon()
	{
		yield return new WaitForSeconds(1.2f);
		attached = false;
	}

	private IEnumerator DropHead(HingeJoint joint)
	{
		yield return new WaitForSeconds(1f);
		if (joint != null)
		{
			joint.breakForce = 0f;
			if (BS != null)
			{
				BS.AttachBossLimbs();
			}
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

	protected void turnPSOff()
	{
		ParticleSystem[] componentsInChildren = GetComponentsInChildren<ParticleSystem>();
		ParticleSystem[] array = componentsInChildren;
		foreach (ParticleSystem particleSystem in array)
		{
			particleSystem.enableEmission = false;
		}
	}

	protected override void OnDragEnd()
	{
		isHolding = false;
		base.OnDragEnd();
		spinAttackChargeTimer = 0f;
		turnPSOff();
	}

	protected override void OnDragBegin()
	{
		isHolding = true;
		base.OnDragBegin();
		turnPSOn();
	}

	protected override void OnDragMoved()
	{
		if (doingSpinAttack || attached)
		{
			return;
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
}
