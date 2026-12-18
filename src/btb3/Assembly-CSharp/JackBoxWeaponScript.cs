using System.Collections;
using UnityEngine;

public class JackBoxWeaponScript : LWFWeaponScript
{
	public GameObject sideCollider;

	public GameObject topCollider;

	public AudioClip destroySound;

	protected float timeToOpen = 5f;

	protected float yMax = 0.5f;

	protected WeaponLWFSprite.Animations currentAnimation;

	protected int timesBeforeDestroy = 3;

	protected int timesPlayed;

	protected override void Awake()
	{
		base.Awake();
		if (sideCollider != null)
		{
			sideCollider.SetActive(value: false);
		}
		if (topCollider != null)
		{
			topCollider.SetActive(value: false);
		}
	}

	protected override void Start()
	{
		SetColliderActive(isActive: true);
		theTransform.rotation = Quaternion.identity;
		currentAnimation = WeaponLWFSprite.Animations.Anim0;
		Transform bossBodyTransform = PlayScene.instance.GetBossBodyTransform();
		if (bossBodyTransform != null && bossBodyTransform.position.x - theTransform.position.x > 0f)
		{
			theTransform.localScale = new Vector3(-1f, 1f, 1f);
		}
		StopCoroutine("OpenBox");
		StartCoroutine("OpenBox");
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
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
				collider.GetComponent<Rigidbody>().AddForce((collider.transform.position - theTransform.position) * 400f, ForceMode.Acceleration);
			}
		}
	}

	protected override void WeaponActiveHandler(bool isActive)
	{
		if (!isActive)
		{
			alreadyHit = false;
		}
		if (currentAnimation == WeaponLWFSprite.Animations.Anim1 && sideCollider != null)
		{
			sideCollider.SetActive(isActive);
		}
		else if (currentAnimation == WeaponLWFSprite.Animations.Anim2 && topCollider != null)
		{
			topCollider.SetActive(isActive);
		}
	}

	protected override void AnimationCompleteHandler(int startFrame, int endFrame)
	{
		if (lwfScript != null)
		{
			lwfScript.PlayAnimation(WeaponLWFSprite.Animations.Anim0, loop: true);
		}
		if (currentAnimation == WeaponLWFSprite.Animations.Anim1 || currentAnimation == WeaponLWFSprite.Animations.Anim2)
		{
			timesPlayed++;
			if (timesPlayed >= timesBeforeDestroy)
			{
				StartCoroutine(AutoDestoryGameObject());
				SoundManager.instance.PlaySound(destroySound, theTransform.position);
			}
			else
			{
				StopCoroutine("OpenBox");
				StartCoroutine("OpenBox");
			}
		}
	}

	protected IEnumerator OpenBox()
	{
		yield return new WaitForSeconds(timeToOpen * Random.Range(0.5f, 1.5f));
		Transform bossT = PlayScene.instance.GetBossBodyTransform();
		if (bossT != null && bossT.position.y - theTransform.position.y > yMax)
		{
			currentAnimation = WeaponLWFSprite.Animations.Anim2;
		}
		else
		{
			currentAnimation = WeaponLWFSprite.Animations.Anim1;
		}
		if (lwfScript != null)
		{
			lwfScript.PlayAnimation(currentAnimation, loop: false);
		}
		AudioSource sound = SoundManager.instance.PlaySound(creationSounds, base.gameObject);
		if (sound != null)
		{
			sound.pitch *= Random.Range(0.7f, 1.3f);
		}
	}

	public void DoAttack(Collider collider)
	{
		OnTriggerEnter(collider);
	}
}
