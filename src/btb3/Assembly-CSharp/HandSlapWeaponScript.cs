using UnityEngine;

public class HandSlapWeaponScript : HeldLWFWeaponScript
{
	public AudioClip finishingSound;

	public AudioClip gunshotSound;

	public AudioClip poundSound;

	public GameObject bigHitPS;

	public GameObject ToothPrefab;

	public GameObject poundCollider;

	protected int[] slapsToFinish = new int[2] { 10, 8 };

	protected int slapCounter;

	protected bool didLastSlapHit;

	protected float chanceToGetTooth = 0.05f;

	protected WeaponLWFSprite.Animations lastAnimation = WeaponLWFSprite.Animations.None;

	protected override void Awake()
	{
		base.Awake();
		if (lwfScript == null)
		{
			Debug.LogError("lwfScript doesn't exist!");
			DestroyWeapon();
		}
		if (poundCollider != null)
		{
			poundCollider.SetActive(value: false);
		}
	}

	public override void StartWeapon()
	{
		isStoppingAnimation = false;
		if (lastAnimation != WeaponLWFSprite.Animations.Anim5)
		{
			RotateWeaponTowardsBoss();
		}
		if (isWeaponActive)
		{
			return;
		}
		isWeaponActive = true;
		didLastSlapHit = false;
		WeaponLWFSprite.Animations animations = WeaponLWFSprite.Animations.Anim0;
		if (slapCounter >= slapsToFinish[base.weaponLevelInInt])
		{
			slapCounter = 0;
			float value = Random.value;
			if (value < 0.25f)
			{
				animations = WeaponLWFSprite.Animations.Anim2;
				weaponInFrontOfBoss = false;
			}
			else if (value < 0.5f)
			{
				if (base.weaponLevelInInt == 1)
				{
					animations = WeaponLWFSprite.Animations.Anim3;
					weaponInFrontOfBoss = true;
				}
				else
				{
					animations = WeaponLWFSprite.Animations.Anim2;
					weaponInFrontOfBoss = false;
				}
			}
			else if (value < 0.75f)
			{
				if (base.weaponLevelInInt == 1)
				{
					animations = WeaponLWFSprite.Animations.Anim5;
					weaponInFrontOfBoss = false;
					SetColliderActive(isActive: false);
					Vector3 position = theTransform.TransformPoint(((BoxCollider)thisCollider).center);
					position.y = PlayScene.instance.getStageFloorY();
					theTransform.position = position;
					theTransform.rotation = Quaternion.Euler(0f, 0f, -90f * theTransform.localScale.x);
					if (poundCollider != null)
					{
						poundCollider.transform.position = theTransform.position + Vector3.up * 3f;
						poundCollider.SetActive(value: true);
						GHTool.MoveBy(poundCollider, Vector3.right * 3f, 0.7f);
					}
				}
				else
				{
					animations = WeaponLWFSprite.Animations.Anim6;
					weaponInFrontOfBoss = false;
				}
			}
			else
			{
				animations = WeaponLWFSprite.Animations.Anim6;
				weaponInFrontOfBoss = false;
			}
		}
		else if (lastAnimation == WeaponLWFSprite.Animations.Anim0)
		{
			animations = WeaponLWFSprite.Animations.Anim1;
			weaponInFrontOfBoss = true;
		}
		else
		{
			animations = WeaponLWFSprite.Animations.Anim0;
			weaponInFrontOfBoss = false;
		}
		lastAnimation = animations;
		lwfScript.PlayAnimation(animations, loop: false);
		SoundManager.instance.PlaySound(creationSounds, base.gameObject);
	}

	protected override void OnTriggerEnter(Collider collider)
	{
		if (alreadyHit || !(collider.gameObject.tag == GHConst.TAG_BODY_PART))
		{
			return;
		}
		alreadyHit = true;
		didLastSlapHit = true;
		GameObject gameObject = null;
		float num = 1f;
		if (lwfScript.currentAnimation == WeaponLWFSprite.Animations.Anim2)
		{
			num = 4f;
			SoundManager.instance.PlaySound(finishingSound, collider.gameObject);
			gameObject = bigHitPS;
			PlayScene.instance.GetBoss().PlayDizzyAction();
			ObjectiveModel.instance.AddToObjective(ObjectiveID.ObjTrivia17, 1);
		}
		else if (lwfScript.currentAnimation == WeaponLWFSprite.Animations.Anim3)
		{
			num = 4f;
			SoundManager.instance.PlaySound(finishingSound, collider.gameObject);
			gameObject = bigHitPS;
			PlayScene.instance.GetBoss().PlaySurpriseAction();
		}
		else if (lwfScript.currentAnimation == WeaponLWFSprite.Animations.Anim5)
		{
			num = 4f;
			SoundManager.instance.PlaySound(finishingSound, collider.gameObject);
			gameObject = bigHitPS;
			PlayScene.instance.GetBoss().PlayDizzyAction();
		}
		else if (lwfScript.currentAnimation == WeaponLWFSprite.Animations.Anim6)
		{
			num = 4f;
			SoundManager.instance.PlaySound(finishingSound, collider.gameObject);
			gameObject = bigHitPS;
			PlayScene.instance.GetBoss().PlayBossCryAction();
			ObjectiveModel.instance.AddToObjective(ObjectiveID.ObjTrivia18, 1);
		}
		else
		{
			SoundManager.instance.PlaySound(collideBossSounds, collider.gameObject);
			gameObject = GetExplosionPrefabOnBoss();
			slapCounter++;
		}
		float num2 = damage[base.weaponLevelInInt];
		float num3 = coinsPerHit[base.weaponLevelInInt];
		damage[base.weaponLevelInInt] *= num;
		coinsPerHit[base.weaponLevelInInt] *= num;
		SendBossDamage(collider);
		DoExplosion(gameObject, explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, collider.transform.position);
		damage[base.weaponLevelInInt] = num2;
		coinsPerHit[base.weaponLevelInInt] = num3;
		Vector3 force = (collider.transform.position - base.transform.position).normalized * explosionForce * num;
		if (collider.GetComponent<Rigidbody>() != null)
		{
			collider.GetComponent<Rigidbody>().AddForce(force, ForceMode.Acceleration);
		}
		if (GameModel.isRatedR && boss != null && !boss.IsBossDead() && ToothPrefab != null && Random.value < chanceToGetTooth * num)
		{
			boss.PlayOuchAction();
			GameObject gameObject2 = PlayScene.instance.InstantiateManagedGO(ToothPrefab, PlayScene.instance.GetBossHeadTransform().position, Quaternion.identity);
			if (gameObject2 != null)
			{
				gameObject2.GetComponent<Rigidbody>().AddForce(force, ForceMode.Acceleration);
			}
		}
	}

	public override void MoveWeapon(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float lerpTime)
	{
		if (lastAnimation != WeaponLWFSprite.Animations.Anim5)
		{
			base.MoveWeapon(iTouchedGO, iBeganPos, iEndedPos, lerpTime);
			RotateWeaponTowardsBoss();
		}
	}

	protected void RotateWeaponTowardsBoss()
	{
		if (boss == null)
		{
			boss = PlayScene.instance.GetBoss();
		}
		if (boss != null)
		{
			Vector3 forward = theTransform.position - boss.head.transform.position;
			Quaternion rotation = Quaternion.LookRotation(forward, Vector3.forward);
			rotation.x = 0f;
			rotation.y = 0f;
			theTransform.rotation = rotation;
			if (rotation.eulerAngles.z > 180f)
			{
				theTransform.localScale = Vector3.one;
			}
			else
			{
				theTransform.localScale = new Vector3(-1f, 1f, 1f);
			}
		}
	}

	protected override void WeaponActiveHandler(bool isActive)
	{
		base.WeaponActiveHandler(isActive);
		if (isActive)
		{
			weaponInFrontOfBoss = !weaponInFrontOfBoss;
			Vector3 position = theTransform.position;
			position.z = ((!weaponInFrontOfBoss) ? (-0.48f) : (-0.54f));
			theTransform.position = position;
		}
		if (isActive && lastAnimation == WeaponLWFSprite.Animations.Anim3)
		{
			OnTriggerEnter(PlayScene.instance.GetBossHeadTransform().GetComponent<Collider>());
			SoundManager.instance.PlaySound(gunshotSound, base.gameObject);
		}
		if (lastAnimation == WeaponLWFSprite.Animations.Anim5)
		{
			if (isActive)
			{
				SoundManager.instance.PlaySound(poundSound, base.gameObject);
				PlayScene.instance.mainCameraScript.shakeCamera(0.2f, 0.025f);
			}
			else if (poundCollider != null)
			{
				poundCollider.SetActive(value: false);
			}
		}
	}

	protected override void AnimationCompleteHandler(int startFrame, int endFrame)
	{
		if (!didLastSlapHit)
		{
			slapCounter = 0;
		}
		base.AnimationCompleteHandler(startFrame, endFrame);
	}
}
