using System;
using System.Collections;
using UnityEngine;

public class HamsterWeaponScript : LWFWeaponScript
{
	public ParticleSystem hamsterAttackPS;

	public AudioClip growlSound;

	public GameObject attackCollider;

	public GameObject proximityCollider;

	public DraggableObject dragScript;

	public Collider dragCollider;

	public GameObject poopPrefab;

	protected BossScript boss;

	protected bool isMoving;

	protected int direction = 1;

	protected bool canChangeDirection = true;

	protected float maxWalkSpeed = 0.5f;

	protected bool canAttack;

	protected StageScript stage;

	protected Transform bossBody;

	protected float attackCooldown = 0.3f;

	protected AudioSource growlSoundAS;

	protected bool canGrowl = true;

	protected bool wasCloseToBoss;

	protected float growlTime = 0.8f;

	protected float growlCooldown = 6f;

	protected float hamsterLifetime = 60f;

	protected static int hamstersDragged;

	protected bool makingPoop;

	protected override void Awake()
	{
		base.Awake();
		if (lwfScript == null)
		{
			Debug.LogError("lwfScript doesn't exist!");
			DestroyWeapon();
		}
		if (attackCollider == null)
		{
			Debug.LogError("attack collider doesn't exist!");
			DestroyWeapon();
		}
		if (proximityCollider == null)
		{
			Debug.LogError("proximity collider doesn't exist!");
			DestroyWeapon();
		}
		if (attackCollider != null)
		{
			attackCollider.SetActive(value: false);
		}
		if (proximityCollider != null)
		{
			proximityCollider.SetActive(value: true);
		}
		if (hamsterAttackPS != null)
		{
			hamsterAttackPS.enableEmission = false;
		}
		if (dragScript != null)
		{
			DraggableObject draggableObject = dragScript;
			draggableObject.draggingObjectDelegate = (DraggableObject.DraggingObjectDelegate)Delegate.Combine(draggableObject.draggingObjectDelegate, new DraggableObject.DraggingObjectDelegate(DraggingObjectHandler));
		}
	}

	protected override void Start()
	{
		theTransform.rotation = Quaternion.identity;
		SetColliderActive(isActive: true);
		PlayWalkingAnimation();
		Invoke("CallJumpOffScreen", hamsterLifetime);
	}

	public void CallJumpOffScreen()
	{
		JumpOffScreen(fromGunShot: false);
	}

	public void JumpOffScreen(bool fromGunShot)
	{
		thisCollider.enabled = false;
		DraggingObjectHandler(iIsBeingDragged: false);
		if (fromGunShot)
		{
			if (!makingPoop)
			{
				ObjectiveModel.instance.AddToObjective(ObjectiveID.ObjTrivia11, 1);
				GetComponent<Rigidbody>().AddForce(new Vector3((float)direction * 20f, 250f, 0f), ForceMode.Acceleration);
				if (poopPrefab != null)
				{
					StartCoroutine(CreatePoops(5));
				}
				makingPoop = true;
				SoundManager.instance.PlaySound(growlSound, base.gameObject);
				lwfScript.PlayAnimation(WeaponLWFSprite.Animations.Anim2, loop: true);
			}
		}
		else
		{
			GetComponent<Rigidbody>().AddForce(new Vector3((float)direction * 20f, 200f, 0f), ForceMode.Acceleration);
		}
		Invoke("DestroyWeapon", 2f);
		if (dragCollider != null)
		{
			UnityEngine.Object.Destroy(dragCollider.gameObject);
		}
		UnityEngine.Object.Destroy(dragScript);
	}

	protected IEnumerator CreatePoops(int numToCreate)
	{
		for (int i = 0; i < numToCreate; i++)
		{
			PlayScene.instance.InstantiateManagedGO(poopPrefab, base.transform.position + Vector3.forward * 0.1f + Vector3.left * direction * 0.25f, Quaternion.identity);
			lwfScript.PlayAnimation(WeaponLWFSprite.Animations.Anim2, loop: true);
			yield return new WaitForSeconds(0.1f);
		}
	}

	protected override void Update()
	{
		base.Update();
		if (isMoving)
		{
			GetComponent<Rigidbody>().AddForce(Vector3.right * 1000f * direction * Time.deltaTime, ForceMode.Acceleration);
			Vector3 vector = GetComponent<Rigidbody>().velocity;
			if (Mathf.Abs(vector.x) > maxWalkSpeed)
			{
				Vector3 vector2 = vector;
				vector2.x = vector.normalized.x * maxWalkSpeed;
				vector = vector2;
			}
			GetComponent<Rigidbody>().velocity = vector;
		}
		if (lwfScript.currentAnimation != WeaponLWFSprite.Animations.Anim2 && growlSoundAS != null)
		{
			UnityEngine.Object.Destroy(growlSoundAS);
		}
	}

	protected override void OnTriggerEnter(Collider collider)
	{
	}

	protected void OnTriggerStay(Collider collider)
	{
		if (collider.GetComponent<GunWeaponScript>() != null)
		{
			JumpOffScreen(fromGunShot: true);
		}
		if (collider.tag != GHConst.TAG_BODY_PART)
		{
			return;
		}
		if (canAttack)
		{
			if (!alreadyHit)
			{
				alreadyHit = true;
				if (hamstersDragged <= 0)
				{
					hamstersDragged = 1;
				}
				else if (hamstersDragged > 3)
				{
					hamstersDragged = 3;
				}
				float num = 1f / (float)hamstersDragged + (float)(hamstersDragged - 1) * 0.05f;
				SendBossDamage(collider, num, num, iCanSetExpression: true);
				DoExplosion(null, explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, collider.transform.position);
				if (collider.GetComponent<Rigidbody>() != null)
				{
					collider.GetComponent<Rigidbody>().AddForce(Vector3.right * direction * explosionForce, ForceMode.Acceleration);
				}
				SoundManager.instance.PlaySound(collideBossSounds, collider.transform.position);
				Invoke("ResetAlreadyHit", attackCooldown);
			}
		}
		else
		{
			if (!canGrowl)
			{
				return;
			}
			if (lwfScript.currentAnimation == WeaponLWFSprite.Animations.Anim0 || lwfScript.currentAnimation == WeaponLWFSprite.Animations.Anim1)
			{
				lwfScript.PlayAnimation(WeaponLWFSprite.Animations.Anim2, loop: true);
				isMoving = false;
				wasCloseToBoss = true;
				CancelInvoke("DisableGrowling");
				CancelInvoke("EnableGrowling");
				Invoke("DisableGrowling", growlTime);
				Invoke("EnableGrowling", growlTime + growlCooldown);
				if (growlSoundAS == null)
				{
					growlSoundAS = SoundManager.instance.PlaySound(growlSound, base.gameObject);
					if (growlSoundAS != null)
					{
						growlSoundAS.loop = true;
					}
				}
			}
			if (bossBody == null)
			{
				bossBody = PlayScene.instance.GetBossBodyTransform();
			}
			if (bossBody != null)
			{
				float num2 = bossBody.position.x - theTransform.position.x;
				if (num2 > 0f && direction == -1)
				{
					direction *= -1;
					theTransform.localScale = new Vector3(-1f, 1f, 1f);
				}
				else if (num2 < 0f && direction == 1)
				{
					direction *= -1;
					theTransform.localScale = Vector3.one;
				}
			}
			CancelInvoke("ResetAfterGrowl");
		}
	}

	protected void EnableGrowling()
	{
		canGrowl = true;
	}

	protected void DisableGrowling()
	{
		canGrowl = false;
		if (lwfScript.currentAnimation != WeaponLWFSprite.Animations.Anim3)
		{
			PlayWalkingAnimation();
		}
	}

	protected void OnTriggerExit(Collider collider)
	{
		if (collider.tag == GHConst.TAG_BODY_PART && !canAttack)
		{
			CancelInvoke("ResetAfterGrowl");
			Invoke("ResetAfterGrowl", 1f);
		}
	}

	protected void ResetAfterGrowl()
	{
		if (lwfScript.currentAnimation == WeaponLWFSprite.Animations.Anim2)
		{
			PlayWalkingAnimation();
		}
	}

	protected void ResetAlreadyHit()
	{
		alreadyHit = false;
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
	}

	protected void OnCollisionStay(Collision iCollision)
	{
		if (!(iCollision.gameObject.tag == GHConst.TAG_WALL) || !canChangeDirection || lwfScript.currentAnimation != 0)
		{
			return;
		}
		if (stage == null)
		{
			stage = PlayScene.instance.GetCurrentStage();
		}
		if (iCollision.gameObject == stage.leftWall || iCollision.gameObject == stage.rightWall)
		{
			if (iCollision.gameObject == stage.leftWall)
			{
				direction = 1;
			}
			else
			{
				direction = -1;
			}
			canChangeDirection = false;
			theTransform.localScale = new Vector3(-direction, 1f, 1f);
			Invoke("ResetCanChangeDirection", 1f);
		}
	}

	protected void ResetCanChangeDirection()
	{
		canChangeDirection = true;
	}

	protected void DraggingObjectHandler(bool iIsBeingDragged)
	{
		if (iIsBeingDragged)
		{
			hamstersDragged++;
			attackCollider.SetActive(value: true);
			proximityCollider.SetActive(value: false);
			isMoving = false;
			canAttack = true;
			lwfScript.PlayAnimation(WeaponLWFSprite.Animations.Anim3, loop: true);
			InvokeRepeating("PlayAttackSound", 0f, attackCooldown);
			if (hamsterAttackPS != null)
			{
				hamsterAttackPS.enableEmission = true;
			}
		}
		else
		{
			hamstersDragged--;
			attackCollider.SetActive(value: false);
			proximityCollider.SetActive(value: true);
			canAttack = false;
			PlayWalkingAnimation();
			CancelInvoke("PlayAttackSound");
			if (hamsterAttackPS != null)
			{
				hamsterAttackPS.enableEmission = false;
			}
		}
	}

	protected void PlayAttackSound()
	{
		SoundManager.instance.PlaySound(creationSounds, base.gameObject);
	}

	protected override void WeaponActiveHandler(bool isActive)
	{
		attackCollider.SetActive(isActive);
	}

	protected override void AnimationCompleteHandler(int startFrame, int endFrame)
	{
		PlayWalkingAnimation();
	}

	protected void PlayWalkingAnimation()
	{
		lwfScript.PlayAnimation(WeaponLWFSprite.Animations.Anim0, loop: true);
		if (wasCloseToBoss)
		{
			direction *= -1;
		}
		else
		{
			direction = 1 - UnityEngine.Random.Range(0, 2) * 2;
		}
		wasCloseToBoss = false;
		theTransform.localScale = new Vector3(-direction, 1f, 1f);
		isMoving = true;
		CancelInvoke("PlayIdleAnimation");
		Invoke("PlayIdleAnimation", UnityEngine.Random.Range(1f, 3f));
	}

	protected void PlayIdleAnimation()
	{
		if (lwfScript.currentAnimation == WeaponLWFSprite.Animations.Anim0)
		{
			lwfScript.PlayAnimation(WeaponLWFSprite.Animations.Anim1, loop: false);
			isMoving = false;
		}
	}
}
