using System;
using System.Collections;
using UnityEngine;

public class BackgroundNPCLWFScript : StageObjectLWFScript
{
	public StageObjectLWFSprite.Animations idleAnimation;

	public StageObjectLWFSprite.Animations reactionAnimation = StageObjectLWFSprite.Animations.Anim1;

	public bool randomizePlayTimes;

	protected void Start()
	{
		BossScript.bossDeathDelegate = (BossScript.BossDeathDelegate)Delegate.Combine(BossScript.bossDeathDelegate, new BossScript.BossDeathDelegate(BossDeathHandler));
		RegisterAnimationCompleteDelegate(AnimationCompleteHandler);
		if (randomizePlayTimes)
		{
			StartCoroutine(PlayAnimationSoon(idleAnimation, looping: true));
		}
		else
		{
			PlayAnimation(idleAnimation, loop: true);
		}
	}

	protected IEnumerator PlayAnimationSoon(StageObjectLWFSprite.Animations animation, bool looping)
	{
		yield return new WaitForSeconds(UnityEngine.Random.Range(0.1f, 1f));
		PlayAnimation(animation, looping);
	}

	protected void OnDestroy()
	{
		BossScript.bossDeathDelegate = (BossScript.BossDeathDelegate)Delegate.Remove(BossScript.bossDeathDelegate, new BossScript.BossDeathDelegate(BossDeathHandler));
	}

	protected void BossDeathHandler(bool iIsDramaticKill, WeaponID iWeaponID, BodyPart iBodyPart, bool iHadCrown)
	{
		if (randomizePlayTimes)
		{
			StartCoroutine(PlayAnimationSoon(reactionAnimation, looping: false));
		}
		else
		{
			PlayAnimation(reactionAnimation, loop: false);
		}
	}

	protected void AnimationCompleteHandler(GameObject gameObject, StageObjectLWFSprite.Animations currentAnimation)
	{
		if (currentAnimation == reactionAnimation)
		{
			PlayAnimation(idleAnimation, loop: true);
		}
	}
}
