using System.Collections;
using UnityEngine;

public class DragonWeaponScript : LWFWeaponScript
{
	private enum DragonState
	{
		Intro,
		Idle,
		Bit,
		Flame,
		Exit
	}

	public WeaponLWFScript lwfScript2;

	public GameObject attackCollider;

	public Transform headJoint;

	public ParticleEmitter flame;

	public GameObject fireBulletPrefab;

	public float shotCoolDown = 1f;

	public float fireLaunchForce;

	public AudioClip wingFlap;

	public AudioClip dragonRoar;

	public AudioClip groundHit;

	public AudioClip dragonFire;

	public AudioClip dragonBit;

	private float currentCoolDown;

	private bool leftWall;

	private DragonState currentState;

	private AudioSource flameSound;

	private bool isAttacking;

	private bool canDamage;

	protected override void Start()
	{
		base.Start();
		if (lwfScript == null)
		{
			Debug.LogError("lwf script is null");
			DestroyWeapon();
		}
		if ((bool)flame)
		{
			flame.emit = false;
		}
		currentCoolDown = shotCoolDown;
		float num = ((!GameModel.IsIPad()) ? 1f : 1.3333334f);
		float num2 = num * PlayScene.instance.mainCamera.aspect;
		StageScript currentStage = PlayScene.instance.GetCurrentStage();
		Vector3 position = theTransform.position;
		Vector3 position2 = position;
		GameObject rightWall;
		if (position.x >= 0f)
		{
			leftWall = false;
			rightWall = currentStage.rightWall;
			position2.x = num2;
			position2.y = 0f;
			Vector3 localScale = base.transform.localScale;
			localScale.y *= -1f;
			base.transform.localScale = localScale;
		}
		else
		{
			leftWall = true;
			rightWall = currentStage.leftWall;
			position2.x = 0f - num2;
			position2.y = 0f;
		}
		theTransform.parent = rightWall.transform;
		theTransform.position = position2;
		if (GameModel.IsIPad())
		{
			theTransform.localPosition = new Vector3(theTransform.localPosition.x, -0.3f, theTransform.localPosition.z);
		}
		StartCoroutine(PlayStartAnimationEnum());
		StartCoroutine(AutoDestroy());
	}

	protected override void Update()
	{
		if (currentCoolDown < 0f)
		{
			currentCoolDown = 0f;
		}
		else if (currentCoolDown > 0f)
		{
			currentCoolDown -= Time.deltaTime;
		}
	}

	protected IEnumerator AutoDestroy()
	{
		yield return new WaitForSeconds(destroyTime);
		PlayExitAnimation();
	}

	public void DoFlame(Vector3 iPostion)
	{
		if (headJoint == null)
		{
			return;
		}
		if (currentState == DragonState.Flame)
		{
			Vector3 vector = iPostion - headJoint.position;
			Quaternion rotation = Quaternion.LookRotation(vector, new Vector3(0f, 0f, -1f));
			rotation.x = 0f;
			rotation.y = 0f;
			Vector3 eulerAngles = rotation.eulerAngles;
			if (!leftWall)
			{
				flame.transform.rotation = rotation;
				Vector3 localScale = base.transform.localScale;
				localScale.y = 1f;
				base.transform.localScale = localScale;
				if (eulerAngles.z > 120f)
				{
					eulerAngles.z = 240f;
					rotation.eulerAngles = eulerAngles;
				}
				else if (eulerAngles.z < 75f)
				{
					eulerAngles.z = 285f;
					rotation.eulerAngles = eulerAngles;
				}
				else
				{
					eulerAngles.z = 360f - eulerAngles.z;
					rotation.eulerAngles = eulerAngles;
				}
				headJoint.transform.rotation = rotation;
				Vector3 localScale2 = base.transform.localScale;
				localScale2.y = -1f;
				base.transform.localScale = localScale2;
			}
			else
			{
				if (eulerAngles.z < 240f)
				{
					eulerAngles.z = 240f;
					rotation.eulerAngles = eulerAngles;
				}
				else if (eulerAngles.z > 285f)
				{
					eulerAngles.z = 285f;
					rotation.eulerAngles = eulerAngles;
				}
				headJoint.transform.rotation = rotation;
			}
			if (currentCoolDown <= 0f)
			{
				ShootFlameBullet(vector);
			}
		}
		else if (currentState == DragonState.Idle)
		{
			PlayFlameAnimation();
		}
	}

	public void ShootFlameBullet(Vector3 iAimDirection)
	{
		currentCoolDown = shotCoolDown;
		GameObject gameObject = Object.Instantiate(fireBulletPrefab);
		WeaponScript component = gameObject.GetComponent<WeaponScript>();
		component.InitWeaponScript(flame.gameObject.transform.position, base.weaponLevelInInt);
		Vector3 vector = iAimDirection;
		vector.z = 0f;
		gameObject.GetComponent<Rigidbody>().AddForce(vector.normalized * fireLaunchForce, ForceMode.Acceleration);
	}

	public void DoneFlame()
	{
		if (currentState == DragonState.Flame)
		{
			if ((bool)flame)
			{
				flame.emit = false;
			}
			StopFireLoop();
			headJoint.localRotation = Quaternion.identity;
			PlayIdleAnimation();
		}
	}

	private IEnumerator LoopFireSoundEnum()
	{
		while (true)
		{
			yield return new WaitForSeconds(dragonFire.length - 0.05f);
			flameSound = SoundManager.instance.PlaySound(dragonFire, base.gameObject);
		}
	}

	private void StopFireLoop()
	{
		if (flameSound != null)
		{
			flameSound.Stop();
		}
		StopCoroutine("LoopFireSoundEnum");
	}

	public void DoBit(Collider iCollider)
	{
		if (base.weaponLevelInInt > 0 && currentState == DragonState.Idle)
		{
			PlayBitAnimation();
			StartCoroutine(PlayBitSound());
		}
	}

	private IEnumerator PlayBitSound()
	{
		yield return new WaitForSeconds(0.1f);
		isAttacking = true;
		canDamage = true;
		yield return new WaitForSeconds(0.1f);
		SoundManager.instance.PlaySound(dragonBit);
		yield return new WaitForSeconds(0.1f);
		isAttacking = false;
	}

	protected void OnTriggerStay(Collider collider)
	{
		if (isAttacking && canDamage && collider.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			canDamage = false;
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
		if (endFrame == 26)
		{
			PlayIdleAnimation();
		}
		if (endFrame == 89)
		{
			PlayIdleAnimation();
		}
	}

	protected void PlayIdleAnimation()
	{
		currentState = DragonState.Idle;
		lwfScript.PlayAnimation(WeaponLWFSprite.Animations.Anim1, loop: true);
		lwfScript2.PlayAnimation(WeaponLWFSprite.Animations.Anim1, loop: true);
	}

	protected void PlayBitAnimation()
	{
		currentState = DragonState.Bit;
		lwfScript.PlayAnimation(WeaponLWFSprite.Animations.Anim2, loop: false);
		lwfScript2.PlayAnimation(WeaponLWFSprite.Animations.Anim2, loop: false);
	}

	protected void PlayFlameAnimation()
	{
		currentState = DragonState.Flame;
		lwfScript.PlayAnimation(WeaponLWFSprite.Animations.Anim3, loop: true);
		lwfScript2.PlayAnimation(WeaponLWFSprite.Animations.Anim3, loop: true);
		if ((bool)flame)
		{
			flame.emit = true;
		}
		flameSound = SoundManager.instance.PlaySound(dragonFire, base.gameObject);
		StartCoroutine("LoopFireSoundEnum");
	}

	protected void PlayExitAnimation()
	{
		StartCoroutine(PlayExitAnimationEnum());
	}

	private IEnumerator PlayStartAnimationEnum()
	{
		SoundManager.instance.PlaySound(wingFlap);
		yield return new WaitForSeconds(0.9f);
		SoundManager.instance.PlaySound(wingFlap);
		yield return new WaitForSeconds(0.9f);
		SoundManager.instance.PlaySound(wingFlap);
		yield return new WaitForSeconds(0.3f);
		SoundManager.instance.PlaySound(dragonRoar);
		yield return new WaitForSeconds(1.3f);
		currentState = DragonState.Intro;
		lwfScript.PlayAnimation(WeaponLWFSprite.Animations.Anim0, loop: false);
		lwfScript2.PlayAnimation(WeaponLWFSprite.Animations.Anim0, loop: false);
		yield return new WaitForSeconds(0.5f);
		PlayScene.instance.mainCameraScript.shakeCamera(0.15f, 0.001f);
		SoundManager.instance.PlaySound(groundHit);
	}

	protected IEnumerator PlayExitAnimationEnum()
	{
		if ((bool)flame)
		{
			flame.emit = false;
		}
		StopFireLoop();
		currentState = DragonState.Exit;
		lwfScript.PlayAnimation(WeaponLWFSprite.Animations.Anim1, loop: true);
		lwfScript2.PlayAnimation(WeaponLWFSprite.Animations.Anim1, loop: true);
		yield return new WaitForSeconds(1f);
		lwfScript.PlayAnimation(WeaponLWFSprite.Animations.Anim4, loop: false);
		lwfScript2.PlayAnimation(WeaponLWFSprite.Animations.Anim4, loop: false);
		yield return new WaitForSeconds(0.6f);
		GHTool.MoveBy(base.gameObject, Vector3.up, 0.5f);
		yield return new WaitForSeconds(0.2f);
		SoundManager.instance.PlaySound(wingFlap);
		yield return new WaitForSeconds(0.8f);
		DestroyWeapon();
	}
}
