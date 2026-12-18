using System.Collections;
using UnityEngine;

public class CrabsWeaponScript : WeaponScript
{
	public bool homingEnabled;

	public float homingForce = 100f;

	public float homingMaximumSpeed = 2f;

	public float homingRotateSpeed = 500f;

	public float hitCoolDownTime = 1f;

	public float spinCoolDown = 1f;

	public float spinAttackForce = 100f;

	public float spinAttackTorque = 50f;

	public bool spinReady = true;

	public float attackPosition = 0.3f;

	protected bool attachBossAttack;

	public float attachForce = 10f;

	public bool hermitCrab = true;

	public AudioClip[] crabSounds;

	public AudioClip[] spinSounds;

	protected BossScript boss;

	public float AnimationRate = 1f;

	public float AttackAnimationRate = 0.1f;

	public bool isAnimating = true;

	public int minframe;

	public int maxframe;

	public string spriteName = string.Empty;

	public bool isEndOfAnimation;

	public bool isLooping = true;

	private tk2dSprite mySprite;

	public int currentFrame;

	private float spriteTimer;

	protected float currentAnimationRate;

	protected bool movingRight = true;

	public GameObject customizableObject;

	public bool crabCustomizable = true;

	protected tk2dSprite customSprite;

	protected float positionZOffset = -0.54f;

	protected static int crabCount;

	protected override void Start()
	{
		base.Start();
		boss = PlayScene.instance.GetBoss();
		currentFrame = minframe;
		mySprite = GetComponent<tk2dSprite>();
		if (crabCustomizable && customizableObject != null)
		{
			customSprite = customizableObject.GetComponent<tk2dSprite>();
		}
		if (Random.value >= 0.5f)
		{
			movingRight = false;
		}
		currentAnimationRate = AnimationRate;
		crabCount = (crabCount + 1) % 10;
		Vector3 position = theTransform.position;
		positionZOffset = position.z - 0.0001f * (float)crabCount;
		position.z = positionZOffset;
		base.gameObject.transform.position = position;
	}

	public void SetFrame(int i)
	{
		if (mySprite != null)
		{
			int spriteIdByName = mySprite.GetSpriteIdByName(spriteName);
			if (i != 1)
			{
				spriteIdByName = mySprite.GetSpriteIdByName(spriteName + i);
			}
			mySprite.spriteId = spriteIdByName;
		}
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
		float num = PlayScene.instance.getStageFloorY() - theTransform.position.y;
		if (num > -0.3f)
		{
			homingEnabled = true;
		}
		else
		{
			homingEnabled = false;
		}
		if (movingRight && theTransform.localScale.x != -1f)
		{
			GHTool.ScaleBy(base.gameObject, new Vector3(-1f, 1f, 1f), 0f);
		}
		else if (!movingRight && theTransform.localScale.x != 1f)
		{
			GHTool.ScaleBy(base.gameObject, new Vector3(-1f, 1f, 1f), 0f);
		}
		if (homingEnabled && base.gameObject.GetComponent<Rigidbody>() != null && !attachBossAttack)
		{
			float num2 = homingForce * Time.deltaTime;
			Vector3 vector = new Vector3(-1f, 0f, 0f);
			if (movingRight)
			{
				vector = new Vector3(1f, 0f, 0f);
			}
			vector.y = 0f;
			base.gameObject.GetComponent<Rigidbody>().AddForce(vector.normalized * num2, ForceMode.Acceleration);
			if (base.gameObject.GetComponent<Rigidbody>().velocity != Vector3.zero)
			{
				Quaternion quaternion = Quaternion.LookRotation(base.gameObject.GetComponent<Rigidbody>().velocity, new Vector3(0f, 0f, -1f));
				quaternion.x = 0f;
				quaternion.y = 0f;
				quaternion = Quaternion.identity;
				base.gameObject.transform.rotation = Quaternion.Slerp(base.gameObject.transform.rotation, quaternion, Time.deltaTime * homingRotateSpeed);
			}
			if (base.gameObject.GetComponent<Rigidbody>().velocity.magnitude > homingMaximumSpeed)
			{
				base.gameObject.GetComponent<Rigidbody>().velocity = base.gameObject.GetComponent<Rigidbody>().velocity.normalized * homingMaximumSpeed;
			}
		}
		Vector3 vector2 = boss.head.transform.position - theTransform.position;
		if (base.gameObject.GetComponent<Rigidbody>() != null && attachBossAttack)
		{
			float num3 = homingForce * Time.deltaTime;
			float num4 = attachForce * Time.deltaTime;
			Vector3 lhs = Vector3.Cross(Vector3.back, vector2);
			if ((double)vector2.x < -0.1 && movingRight)
			{
				movingRight = false;
			}
			else if ((double)vector2.x > 0.1 && !movingRight)
			{
				movingRight = true;
			}
			else if ((double)vector2.x >= -0.1 && movingRight)
			{
				movingRight = true;
			}
			else
			{
				movingRight = false;
			}
			if (movingRight)
			{
				lhs *= -1f;
			}
			base.gameObject.GetComponent<Rigidbody>().AddForce(lhs.normalized * num3, ForceMode.Acceleration);
			base.gameObject.GetComponent<Rigidbody>().AddForce(vector2.normalized * num4, ForceMode.Acceleration);
			if (base.gameObject.GetComponent<Rigidbody>().velocity != Vector3.zero)
			{
				Quaternion identity = Quaternion.identity;
				identity = ((!movingRight) ? Quaternion.LookRotation(Vector3.Cross(lhs, Vector3.forward), Vector3.back) : Quaternion.LookRotation(Vector3.Cross(lhs, Vector3.forward), Vector3.forward));
				identity.x = 0f;
				identity.y = 0f;
				base.gameObject.transform.rotation = Quaternion.Slerp(base.gameObject.transform.rotation, identity, 1f);
			}
			if (base.gameObject.GetComponent<Rigidbody>().velocity.magnitude > homingMaximumSpeed)
			{
				base.gameObject.GetComponent<Rigidbody>().velocity = base.gameObject.GetComponent<Rigidbody>().velocity.normalized * homingMaximumSpeed;
			}
			if (vector2.sqrMagnitude >= 1f)
			{
				attachBossAttack = false;
			}
		}
		if (Mathf.Abs(vector2.x) < attackPosition && !hermitCrab && spinReady)
		{
			SpinAttack(vector2);
		}
		if (mySprite != null)
		{
			AnimateCrab(vector2);
		}
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		if (hermitCrab && iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			attachBossAttack = true;
		}
		if (!attachBossAttack && iCollision.gameObject.transform.position.y >= theTransform.position.y)
		{
			movingRight = !movingRight;
			SoundManager.instance.PlaySound(crabSounds, base.transform.position);
			if (mySprite != null)
			{
				SwitchAttackImage();
			}
		}
		if (!hasCollided && iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			StartCoroutine(HitCoolDownTimer());
			GameObject explosionPrefabOnBoss = GetExplosionPrefabOnBoss();
			SoundManager.instance.PlaySound(collideBossSounds, iCollision.transform.position);
			SendBossDamage(iCollision);
			DoExplosion(explosionPrefabOnBoss, explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, iCollision.transform.position);
			hasCollided = true;
		}
	}

	protected virtual void AnimateCrab(Vector3 bossCrabPosition)
	{
		if (Mathf.Abs(bossCrabPosition.x) < attackPosition && hermitCrab)
		{
			currentAnimationRate = AttackAnimationRate;
		}
		else
		{
			currentAnimationRate = AnimationRate;
		}
		if (!isAnimating)
		{
			return;
		}
		if (spriteTimer < currentAnimationRate)
		{
			spriteTimer += Time.deltaTime;
			return;
		}
		spriteTimer = 0f;
		if (currentFrame < maxframe + 1)
		{
			int spriteIdByName = mySprite.GetSpriteIdByName(spriteName + currentFrame);
			mySprite.spriteId = spriteIdByName;
			if (crabCustomizable && customSprite != null)
			{
				spriteIdByName = customSprite.GetSpriteIdByName(spriteName + currentFrame + "_gradient");
				customSprite.spriteId = spriteIdByName;
				SkinChangeHandler(weaponID, currentSkin);
			}
			currentFrame++;
		}
		else if (isLooping)
		{
			currentFrame = minframe;
			int spriteIdByName2 = mySprite.GetSpriteIdByName(spriteName + currentFrame);
			mySprite.spriteId = spriteIdByName2;
			if (crabCustomizable && customSprite != null)
			{
				spriteIdByName2 = customSprite.GetSpriteIdByName(spriteName + currentFrame + "_gradient");
				customSprite.spriteId = spriteIdByName2;
				SkinChangeHandler(weaponID, currentSkin);
			}
			currentFrame++;
		}
	}

	protected virtual void SwitchAttackImage()
	{
		if (!isAnimating)
		{
			return;
		}
		int num = maxframe + 1;
		int spriteIdByName = mySprite.GetSpriteIdByName(spriteName + num);
		if (spriteIdByName == 0)
		{
			return;
		}
		mySprite.spriteId = spriteIdByName;
		spriteTimer = 0f;
		if (crabCustomizable && customSprite != null)
		{
			spriteIdByName = customSprite.GetSpriteIdByName(spriteName + num + "_gradient");
			if (spriteIdByName != 0 && crabCustomizable)
			{
				customSprite.spriteId = spriteIdByName;
				SkinChangeHandler(weaponID, currentSkin);
			}
		}
	}

	protected virtual void SpinAttack(Vector3 attackDirection)
	{
		base.gameObject.GetComponent<Rigidbody>().AddForce(Vector3.up * spinAttackForce);
		base.gameObject.GetComponent<Rigidbody>().AddTorque(Vector3.forward * spinAttackTorque);
		spinReady = false;
		StartCoroutine(SpinAttackCoolDownTimer());
		SoundManager.instance.PlaySound(spinSounds, base.transform.position);
	}

	protected IEnumerator SpinAttackCoolDownTimer()
	{
		yield return new WaitForSeconds(spinCoolDown);
		spinReady = true;
	}

	protected IEnumerator HitCoolDownTimer()
	{
		yield return new WaitForSeconds(hitCoolDownTime);
		hasCollided = false;
	}
}
