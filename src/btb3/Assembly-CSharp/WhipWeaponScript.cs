using System;
using System.Collections;
using UnityEngine;

public class WhipWeaponScript : WeaponScript
{
	public GenericLWFScript lwfScript;

	public Vector2 dragOffset = new Vector2(0f, 0f);

	public AudioClip whipSound;

	public float[] autofireCooldown = new float[2] { 0.5f, 0.25f };

	protected BossScript boss;

	protected Collider thisCollider;

	protected LWFSprite lwfSprite;

	protected int startUpFrame = 6;

	protected int activeFrame = 3;

	protected bool alreadyHit;

	protected bool isWeaponActive;

	protected bool isStoppingAnimation;

	protected override void Start()
	{
		base.Start();
		isWeaponActive = false;
		isStoppingAnimation = false;
		alreadyHit = false;
		boss = PlayScene.instance.GetBoss();
		thisCollider = GetComponent<Collider>();
		if (thisCollider != null)
		{
			thisCollider.enabled = false;
		}
		if (lwfScript != null && lwfScript.lwfSprite != null)
		{
			lwfSprite = lwfScript.lwfSprite;
			LWFSprite lWFSprite = lwfSprite;
			lWFSprite.animationCompleteDelegate = (LWFSprite.LWFAnimationCompleteDelegate)Delegate.Combine(lWFSprite.animationCompleteDelegate, new LWFSprite.LWFAnimationCompleteDelegate(AnimationCompleteHandler));
		}
	}

	protected override void Update()
	{
		base.Update();
		if (lwfSprite != null)
		{
			if (lwfSprite.currentFrame < startUpFrame || lwfSprite.currentFrame > startUpFrame + activeFrame)
			{
				thisCollider.enabled = false;
				alreadyHit = false;
			}
			else if (!alreadyHit)
			{
				thisCollider.enabled = true;
			}
		}
	}

	protected virtual void OnTriggerEnter(Collider collider)
	{
		if (!alreadyHit && collider.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			SoundManager.instance.PlaySound(collideBossSounds, collider.transform.position);
			GameObject explosionPrefabOnBoss = GetExplosionPrefabOnBoss();
			SendBossDamage(collider);
			DoExplosion(explosionPrefabOnBoss, explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, collider.transform.position);
			if (collider.GetComponent<Rigidbody>() != null)
			{
				collider.GetComponent<Rigidbody>().AddForce((collider.transform.position - theTransform.position) * 400f, ForceMode.Acceleration);
			}
			alreadyHit = true;
		}
	}

	public virtual void MoveWeapon(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float lerpTime)
	{
		Vector3 vector = iEndedPos;
		vector.x += dragOffset.x;
		vector.y += dragOffset.y;
		vector.z = ((!weaponInFrontOfBoss) ? (-0.48f) : (-0.54f));
		if (lerpTime <= 0f)
		{
			theTransform.position = vector;
		}
		else
		{
			theTransform.position = Vector3.Lerp(theTransform.position, vector, lerpTime);
		}
	}

	public virtual void StartWhip()
	{
		isStoppingAnimation = false;
		if (!isWeaponActive)
		{
			isWeaponActive = true;
			lwfScript.PlayAnimation();
			SoundManager.instance.PlaySound(whipSound, base.transform.position);
		}
		if (boss == null)
		{
			boss = PlayScene.instance.GetBoss();
		}
		if (boss != null)
		{
			Vector3 forward = theTransform.position - boss.body.transform.position;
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
				theTransform.localScale = new Vector3(1f, -1f, 1f);
			}
			theTransform.Rotate(0f, 0f, 90f);
		}
	}

	public virtual void StopWhip()
	{
		isStoppingAnimation = true;
	}

	protected void AnimationCompleteHandler(int startFrame, int endFrame)
	{
		if (isStoppingAnimation)
		{
			base.transform.position = GHConst.POS_OFF_SCREEN;
			lwfScript.StopAnimation();
			isWeaponActive = false;
			isStoppingAnimation = false;
		}
		else
		{
			StopCoroutine("DoCooldown");
			StartCoroutine("DoCooldown", autofireCooldown[base.weaponLevelInInt]);
		}
	}

	private IEnumerator DoCooldown(float time)
	{
		yield return new WaitForSeconds(time);
		isWeaponActive = false;
		if (!isStoppingAnimation)
		{
			StartWhip();
		}
	}
}
