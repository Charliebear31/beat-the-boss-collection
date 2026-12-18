using System.Collections;
using UnityEngine;

public class HeldLWFWeaponScript : LWFWeaponScript
{
	public Vector2 dragOffset = new Vector2(0f, 0f);

	public bool canAutoFire = true;

	public float[] autofireCooldown = new float[2] { 0.5f, 0.25f };

	protected BossScript boss;

	protected bool isWeaponActive;

	protected bool isStoppingAnimation;

	protected override void Awake()
	{
		base.Awake();
		isWeaponActive = false;
		isStoppingAnimation = false;
	}

	public virtual void StartWeapon()
	{
		isStoppingAnimation = false;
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
				theTransform.localScale = new Vector3(-1f, 1f, 1f);
			}
		}
		if (!isWeaponActive)
		{
			isWeaponActive = true;
			if (lwfScript != null)
			{
				lwfScript.PlayAnimation(lwfScript.defaultAnimation, lwfScript.looped);
			}
			SoundManager.instance.PlaySound(creationSounds, base.gameObject);
		}
	}

	public virtual void MoveWeapon(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float lerpTime)
	{
		Vector3 vector = iEndedPos;
		vector += (Vector3)dragOffset;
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

	public virtual void StopWeapon()
	{
		isStoppingAnimation = true;
	}

	protected override void AnimationCompleteHandler(int startFrame, int endFrame)
	{
		isWeaponActive = false;
		if (isStoppingAnimation || !canAutoFire)
		{
			base.transform.position = GHConst.POS_OFF_SCREEN;
			isStoppingAnimation = false;
		}
		else if (autofireCooldown[base.weaponLevelInInt] > 0f)
		{
			lwfScript.StopAnimation();
			StopCoroutine("DoCooldown");
			StartCoroutine("DoCooldown", autofireCooldown[base.weaponLevelInInt]);
		}
		else
		{
			StartWeapon();
		}
	}

	protected virtual IEnumerator DoCooldown(float time)
	{
		yield return new WaitForSeconds(time);
		if (!isStoppingAnimation)
		{
			StartWeapon();
		}
	}
}
