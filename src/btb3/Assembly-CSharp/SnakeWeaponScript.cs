using System.Collections;
using UnityEngine;

public class SnakeWeaponScript : LWFWeaponScript
{
	public GameObject attackCollider;

	protected bool isAttacking;

	protected int attackTimes = 10;

	protected int attackCounter;

	protected float minVariance = -0.3f;

	protected float maxVariance = 0.3f;

	protected BossScript boss;

	protected bool needSpecialCase;

	protected float maxRotation;

	protected float minRotation;

	protected override void Awake()
	{
		base.Awake();
		if (attackCollider != null)
		{
			attackCollider.SetActive(value: false);
		}
	}

	protected override void Start()
	{
		base.Start();
		if (lwfScript == null)
		{
			Debug.LogError("lwf script is null");
			DestroyWeapon();
		}
		float num = ((!GameModel.IsIPad()) ? 1f : 1.3333334f);
		float num2 = num * PlayScene.instance.mainCamera.aspect;
		StageScript currentStage = PlayScene.instance.GetCurrentStage();
		Vector3 position = theTransform.position;
		Vector3 position2 = position;
		needSpecialCase = false;
		GameObject gameObject;
		if (num - Mathf.Abs(position.y) <= num2 - Mathf.Abs(position.x))
		{
			if (position.y >= 0f)
			{
				gameObject = currentStage.topWall;
				position2.x += Random.Range(minVariance, maxVariance);
				position2.y = num;
				minRotation = 150f;
				maxRotation = 210f;
			}
			else
			{
				gameObject = currentStage.bottomWall;
				position2.x += Random.Range(minVariance, maxVariance);
				position2.y = 0f - num;
				minRotation = 330f;
				maxRotation = 390f;
				needSpecialCase = true;
			}
		}
		else if (position.x >= 0f)
		{
			gameObject = currentStage.rightWall;
			position2.x = num2;
			position2.y += Random.Range(minVariance, maxVariance);
			minRotation = 60f;
			maxRotation = 120f;
		}
		else
		{
			gameObject = currentStage.leftWall;
			position2.x = 0f - num2;
			position2.y += Random.Range(minVariance, maxVariance);
			minRotation = 240f;
			maxRotation = 300f;
		}
		if (GameModel.IsIPad() && gameObject == currentStage.topWall)
		{
			position2.y -= 0.3f;
		}
		theTransform.parent = gameObject.transform;
		theTransform.position = position2;
		BossScript bossScript = PlayScene.instance.GetBoss();
		if (bossScript != null)
		{
			Vector3 forward = theTransform.position - bossScript.body.transform.position;
			Quaternion rotation = Quaternion.LookRotation(forward, Vector3.forward);
			rotation.x = 0f;
			rotation.y = 0f;
			theTransform.rotation = rotation;
		}
		if (theTransform.eulerAngles.z > 180f)
		{
			theTransform.localScale = Vector3.one;
		}
		else
		{
			theTransform.localScale = new Vector3(-1f, 1f, 1f);
		}
		Vector3 eulerAngles = theTransform.eulerAngles;
		if (!needSpecialCase)
		{
			if (theTransform.eulerAngles.z > maxRotation)
			{
				eulerAngles.z = maxRotation;
			}
			else if (theTransform.eulerAngles.z < minRotation)
			{
				eulerAngles.z = minRotation;
			}
		}
		theTransform.eulerAngles = eulerAngles;
		lwfScript.PlayAnimation(WeaponLWFSprite.Animations.Anim0, loop: false);
		StartCoroutine(AutoDestroy(destroyTime));
		InvokeRepeating("playIdleSound", 0f, 3f);
	}

	public void DoAttack(Collider collider, bool instant)
	{
		if (!isAttacking && attackCounter < attackTimes)
		{
			isAttacking = true;
			attackCounter++;
			if (attackCollider != null)
			{
				attackCollider.SetActive(value: false);
			}
			Invoke("PlayAttackAnimation", (!instant) ? Random.Range(0f, 0.5f) : 0f);
		}
	}

	protected void PlayAttackAnimation()
	{
		lwfScript.PlayAnimation(WeaponLWFSprite.Animations.Anim2, loop: false);
	}

	protected override void OnTriggerEnter(Collider collider)
	{
		if (!alreadyHit && collider.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			alreadyHit = true;
			SendBossDamage(collider);
			DoExplosion(GetExplosionPrefabOnBoss(), explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, collider.transform.position);
			SoundManager.instance.PlaySound(collideBossSounds, collider.gameObject);
			if (collider.GetComponent<Rigidbody>() != null)
			{
				collider.GetComponent<Rigidbody>().AddForce((collider.transform.position - theTransform.position) * 200f, ForceMode.Acceleration);
			}
		}
	}

	protected override void AnimationCompleteHandler(int startFrame, int endFrame)
	{
		if (lwfScript.currentAnimation == WeaponLWFSprite.Animations.Anim0 || lwfScript.currentAnimation == WeaponLWFSprite.Animations.Anim2)
		{
			if (attackCounter >= attackTimes)
			{
				lwfScript.PlayAnimation(WeaponLWFSprite.Animations.Anim3, loop: false);
				return;
			}
			isAttacking = false;
			lwfScript.PlayAnimation(WeaponLWFSprite.Animations.Anim1, loop: true);
			if (attackCollider != null)
			{
				attackCollider.SetActive(value: true);
			}
		}
		else if (lwfScript.currentAnimation == WeaponLWFSprite.Animations.Anim3)
		{
			DestroyWeapon();
		}
	}

	private IEnumerator AutoDestroy(float time)
	{
		yield return new WaitForSeconds(time);
		if (!isAttacking)
		{
			lwfScript.PlayAnimation(WeaponLWFSprite.Animations.Anim3, loop: false);
		}
		else
		{
			attackCounter = attackTimes;
		}
	}

	protected void rotateTowardsBoss()
	{
		if (boss == null)
		{
			boss = PlayScene.instance.GetBoss();
		}
		if (boss != null)
		{
			Vector3 forward = theTransform.position - boss.body.transform.position;
			Quaternion quaternion = Quaternion.LookRotation(forward, Vector3.forward);
			quaternion.x = 0f;
			quaternion.y = 0f;
			if (quaternion.eulerAngles.z > maxRotation)
			{
				quaternion.z = maxRotation;
			}
			else if (quaternion.eulerAngles.z < minRotation)
			{
				quaternion.z = minRotation;
			}
			GHTool.RotateTo(base.gameObject, quaternion.eulerAngles, 3f);
		}
	}

	protected void playIdleSound()
	{
		if (!isAttacking)
		{
			SoundManager.instance.PlaySound(creationSounds, base.gameObject);
		}
	}

	public IEnumerator DestroyFoodSoon(GameObject foodGO)
	{
		yield return new WaitForSeconds(0.3f);
		if (foodGO != null)
		{
			FoodWeaponScript component = foodGO.GetComponent<FoodWeaponScript>();
			if (component != null)
			{
				component.DestroyWeapon();
			}
		}
	}
}
