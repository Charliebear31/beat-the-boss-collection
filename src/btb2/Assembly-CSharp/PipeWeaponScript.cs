using System;
using UnityEngine;

public class PipeWeaponScript : MeleeWeaponScript
{
	protected float vibrateDelay;

	protected float vibrateNum;

	protected bool waterOn;

	protected float minVelocityToVibrate = 10f;

	protected float timesToVibrate = 10f;

	public float[] vibrateForce = new float[2] { 2000f, 2000f };

	protected float timeBetweenVibration = 0.02f;

	public GameObject crankOff;

	public GameObject crankOn;

	protected float crankAngle = 90f;

	protected float numOfHits = 10f;

	protected float hitsLeft;

	protected float direction = 1f;

	protected float timerWater;

	protected float timerStayOn = 3f;

	private BossScript boss;

	protected override void Start()
	{
		base.Start();
		boss = PlayScene.instance.GetBoss();
		hitsLeft = numOfHits;
		BossScript.bossDeathDelegate = (BossScript.BossDeathDelegate)Delegate.Combine(BossScript.bossDeathDelegate, new BossScript.BossDeathDelegate(bossDeathHandler));
	}

	protected override void OnDestroy()
	{
		base.OnDestroy();
		BossScript.bossDeathDelegate = (BossScript.BossDeathDelegate)Delegate.Remove(BossScript.bossDeathDelegate, new BossScript.BossDeathDelegate(bossDeathHandler));
	}

	protected override void Update()
	{
		base.Update();
		if (vibrateDelay > 0f)
		{
			vibrateDelay -= Time.deltaTime;
		}
		if (boss != null && vibrateNum > 0f && vibrateDelay <= 0f)
		{
			boss.head.rigidbody.AddRelativeForce(vibrateForce[base.weaponLevelInInt] * (vibrateNum / timesToVibrate) * direction, 0f, 0f);
			boss.body.rigidbody.AddRelativeForce(vibrateForce[base.weaponLevelInInt] * (vibrateNum / timesToVibrate) * direction, 0f, 0f);
			vibrateNum -= 1f;
			vibrateDelay = timeBetweenVibration;
			direction *= -1f;
		}
		if (hitsLeft <= 0f && !waterOn)
		{
			if (crankOn != null && crankOff != null)
			{
				crankOff.GetComponent<tk2dSprite>().color = new Color(0f, 0f, 0f, 0f);
				crankOn.GetComponent<tk2dSprite>().color = new Color(1f, 1f, 1f, 1f);
			}
			base.gameObject.transform.Find("WaterPS").particleSystem.enableEmission = true;
			base.gameObject.GetComponent<AudioRepeatScript>().StartLoop();
			waterOn = true;
		}
		if (waterOn)
		{
			timerWater += Time.deltaTime;
		}
		if (timerWater >= timerStayOn)
		{
			hitsLeft = numOfHits;
			if (crankOn != null && crankOff != null)
			{
				crankOn.GetComponent<tk2dSprite>().color = new Color(0f, 0f, 0f, 0f);
				crankOff.GetComponent<tk2dSprite>().color = new Color(1f, 1f, 1f, 1f);
			}
			base.gameObject.transform.Find("WaterPS").particleSystem.enableEmission = false;
			base.gameObject.GetComponent<AudioRepeatScript>().StopLoop();
			waterOn = false;
			timerWater = 0f;
		}
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		base.OnCollisionEnter(iCollision);
		float sqrMagnitude = base.gameObject.rigidbody.velocity.sqrMagnitude;
		if (sqrMagnitude >= minVelocityToVibrate && boss != null && iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			hitsLeft -= 1f;
			vibrateNum = timesToVibrate;
		}
	}

	private void bossDeathHandler(bool iIsDramaticKill, BossID iBossID, WeaponID iWeaponID, BodyPart iBodyPart)
	{
		if (GameModel.IsRatedR() && base.gameObject.rigidbody.velocity.sqrMagnitude >= 50f)
		{
			PlayScene.instance.GetBoss().SeverBossLimb(BodyPartType.Head, base.gameObject.rigidbody.velocity, isRelativeForce: false);
		}
	}
}
