using System;
using System.Collections;
using UnityEngine;

public class ScytheSwordWeaponScript : HeroSwordWeaponScript
{
	public AudioClip[] thunderSounds;

	public float spinAttackDurationScyth = 0.5f;

	protected override void Start()
	{
		base.Start();
		turnPSOff();
		BossScript.bossDeathDelegate = (BossScript.BossDeathDelegate)Delegate.Combine(BossScript.bossDeathDelegate, new BossScript.BossDeathDelegate(bossDeathHandler));
		PlayScene.instance.GetBoss().PlayBossCryAction();
		PlayScene.instance.GetBoss().PlayPossessedAction();
	}

	protected override void OnDragBegin()
	{
		base.OnDragBegin();
		PlayScene.instance.GetBoss().PlayBossCryAction();
		PlayScene.instance.mainCameraScript.shakeCamera(0.115f, 0.015f);
		GHTool.PlaySound(thunderSounds, base.transform.position);
		turnPSOn();
	}

	protected override void OnDragMoved()
	{
		PlayScene.instance.whiteLightController.SetPositionBack();
		PlayScene.instance.whiteLightController.SetAlpha(0.7f, 1f, Color.black);
		if (doingSpinAttack)
		{
			return;
		}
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
		float sqrMagnitude = (base.transform.position - lastPos).sqrMagnitude;
		lastPos = base.transform.position;
		if (sqrMagnitude < maxMoveToCharge)
		{
			spinAttackChargeTimer += Time.deltaTime;
			if (spinAttackChargeTimer >= spinAttackChargeTime[base.weaponLevelInInt])
			{
				DoSpinAttackScythe();
			}
		}
		else
		{
			spinAttackChargeTimer = 0f;
		}
	}

	protected override void OnDragEnd()
	{
		IsBeingDragged = false;
		base.rigidbody.constraints = (RigidbodyConstraints)56;
		spinAttackChargeTimer = 0f;
		PlayScene.instance.whiteLightController.SetAlpha(0f, 1f, Color.gray);
		turnPSOff();
	}

	protected void DoSpinAttackScythe()
	{
		MonoBehaviour.print("Doing Spin Attack");
		doingSpinAttack = true;
		spinAttackChargeTimer = 0f;
		StartCoroutine(spinAttackEnumScythe(spinAttackDurationScyth));
	}

	protected IEnumerator spinAttackEnumScythe(float duration)
	{
		base.rigidbody.constraints = (RigidbodyConstraints)56;
		base.collider.isTrigger = true;
		for (int i = 0; i < 3; i++)
		{
			if (i % 3 == 0)
			{
				GHTool.PlaySound(spinSounds, base.transform.position);
			}
			base.rigidbody.AddTorque(Vector3.forward * 600f);
			yield return new WaitForSeconds(duration / 12f);
		}
		GHTool.RotateTo(base.gameObject, Vector3.zero, duration);
		yield return new WaitForSeconds(duration / 24f);
		doingSpinAttack = false;
		spinAttackChargeTimer = 0f;
		base.collider.isTrigger = false;
		base.rigidbody.constraints = (RigidbodyConstraints)120;
	}

	private void bossDeathHandler(bool iIsDramaticKill, BossID iBossID, WeaponID iWeaponID, BodyPart iBodyPart)
	{
		if (GameModel.IsRatedR() && weaponID == iWeaponID && doingSpinAttack)
		{
			PlayScene.instance.GetBoss().PlayGettingBuriedAnimation();
			PlayScene.instance.GetBoss().SeverBossLimb(BodyPartType.Head, doEvenIfDead: true);
			PlayScene.instance.GetBoss().SeverBossLimb(BodyPartType.Body, doEvenIfDead: true);
			PlayScene.instance.GetBoss().SeverBossLimb(BodyPartType.RightHand, doEvenIfDead: true);
			PlayScene.instance.GetBoss().SeverBossLimb(BodyPartType.LeftFoot, doEvenIfDead: true);
		}
	}
}
