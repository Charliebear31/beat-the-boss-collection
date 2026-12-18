using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class StageOfficeScript : StageScript
{
	public StageObjectLWFScript[] workers;

	public StageObjectLWFScript planeSender;

	public StageObjectLWFScript planeReceiver;

	public StageObjectLWFScript paperThrower;

	public GameObject introJoePrefab;

	public GameObject introWorkerPrefab;

	public GameObject tapToStartButtonPrefab;

	public AudioClip[] introSoundClips;

	private GameObject tapToStartButtonGO;

	public float glassDelayTime = 3f;

	public AudioClip glassHitSound;

	protected Dictionary<StageObjectLWFScript, int> repeatAnimationCount;

	protected StageObjectLWFScript introJoe;

	protected StageObjectLWFScript introWorker;

	protected override void Awake()
	{
		base.Awake();
		BossScript.bossDeathDelegate = (BossScript.BossDeathDelegate)Delegate.Combine(BossScript.bossDeathDelegate, new BossScript.BossDeathDelegate(BossDeathHandler));
		repeatAnimationCount = new Dictionary<StageObjectLWFScript, int>();
		StageObjectLWFScript[] array = workers;
		foreach (StageObjectLWFScript stageObjectLWFScript in array)
		{
			stageObjectLWFScript.RegisterAnimationCompleteDelegate(AnimationCompleteHandler);
			repeatAnimationCount[stageObjectLWFScript] = 0;
			StartCoroutine("PlayIdleAction", stageObjectLWFScript);
		}
	}

	protected override void Start()
	{
		base.Start();
		if (GameModel.instance.isNewGame && !BossScript.alreadyPlayedIntro && !GameModel.IsLowEndDevice() && !GameModel.isTestMode)
		{
			tapToStartButtonGO = UnityEngine.Object.Instantiate(tapToStartButtonPrefab);
			tapToStartButtonGO.transform.parent = HUD.instance.transform;
			tapToStartButtonGO.transform.localPosition = new Vector3(0f, 0f, -50f);
			tk2dButton component = tapToStartButtonGO.GetComponent<tk2dButton>();
			component.viewCamera = HUD.instance.hudCamera;
			component.ButtonPressedEvent += TapToStartButtonHandler;
			SpriteText component2 = tapToStartButtonGO.GetComponent<SpriteText>();
			if (component2 != null)
			{
				component2.Text = string.Empty;
				GameModel.instance.fontModel.SetIntroFont(component2);
				component2.Text = Localization.GetLocalizedString(197);
			}
			PlayScene.instance.GetBoss().body.GetComponent<Rigidbody>().isKinematic = true;
			PlayScene.instance.GetBoss().MoveBossTo(Vector3.forward * 10f + Vector3.up * 5f);
		}
	}

	private void TapToStartButtonHandler(tk2dButton iButton)
	{
		tapToStartButtonGO.transform.localPosition = new Vector3(1000f, 1000f, 1000f);
		UnityEngine.Object.Destroy(tapToStartButtonGO);
		StartCoroutine(PlayIntroScene());
	}

	protected IEnumerator PlayIntroScene()
	{
		if (!(introJoePrefab == null) && !(introWorkerPrefab == null))
		{
			Vector3 instantiatePOS = Vector3.up * (bottomWall.transform.position.y + bottomWall.GetComponent<Collider>().bounds.extents.y + 0.2f);
			instantiatePOS.z = -0.5f;
			GameObject joeGO = UnityEngine.Object.Instantiate(introJoePrefab, instantiatePOS + Vector3.left * 0.3f, Quaternion.identity);
			GameObject workerGo = UnityEngine.Object.Instantiate(introWorkerPrefab, instantiatePOS + Vector3.right * 0.3f, Quaternion.identity);
			if (joeGO != null && workerGo != null)
			{
				introJoe = joeGO.GetComponent<StageObjectLWFScript>();
				introWorker = workerGo.GetComponent<StageObjectLWFScript>();
			}
			if (introJoe != null && introWorker != null)
			{
				introJoe.RegisterAnimationCompleteDelegate(IntroAnimationCompleteHandler);
				introWorker.RegisterAnimationCompleteDelegate(IntroAnimationCompleteHandler);
			}
			HUD.instance.HideMainMenuButton();
			if (GameModel.IsIPad())
			{
				HUD.instance.openMenuButton.transform.localPosition = GHConst.POS_OFF_SCREEN;
			}
			PlayScene.instance.whiteLightController.SetPositionFront();
			PlayScene.instance.whiteLightController.SetAlpha(1f, Color.white);
			PlayScene.instance.whiteLightController.SetAlpha(0f, 4f, Color.white);
			yield return new WaitForSeconds(2f);
			SoundManager.instance.PlaySound(introSoundClips[0], Vector3.zero);
		}
	}

	protected void IntroAnimationCompleteHandler(GameObject gameObject, StageObjectLWFSprite.Animations currentAnimation)
	{
		StageObjectLWFSprite.Animations animations = StageObjectLWFSprite.Animations.None;
		switch (currentAnimation)
		{
		case StageObjectLWFSprite.Animations.Anim0:
			animations = StageObjectLWFSprite.Animations.Anim1;
			break;
		case StageObjectLWFSprite.Animations.Anim1:
			animations = StageObjectLWFSprite.Animations.Anim2;
			break;
		case StageObjectLWFSprite.Animations.Anim2:
			animations = StageObjectLWFSprite.Animations.Anim3;
			break;
		case StageObjectLWFSprite.Animations.Anim3:
			animations = StageObjectLWFSprite.Animations.Anim4;
			break;
		case StageObjectLWFSprite.Animations.Anim4:
			animations = StageObjectLWFSprite.Animations.Anim5;
			break;
		case StageObjectLWFSprite.Animations.Anim5:
			PlayScene.instance.GetBoss().MoveBossTo(introJoe.transform.position + Vector3.right * 0.35f);
			PlayScene.instance.GetBoss().body.GetComponent<Rigidbody>().isKinematic = false;
			PlayScene.instance.GetBoss().PlayLaughLongAction();
			UnityEngine.Object.Destroy(introJoe.gameObject);
			UnityEngine.Object.Destroy(introWorker.gameObject);
			HUD.instance.narrator.DoIntroTutorialSequence();
			BossScript.alreadyPlayedIntro = true;
			return;
		}
		if (gameObject == introJoe.gameObject)
		{
			introJoe.PlayAnimation(animations, loop: false);
			SoundManager.instance.PlaySound(SoundEnum.soundPunch1);
			if (animations == StageObjectLWFSprite.Animations.Anim1)
			{
				SoundManager.instance.PlaySound(introSoundClips[1], Vector3.zero);
			}
			if (animations == StageObjectLWFSprite.Animations.Anim2)
			{
				SoundManager.instance.PlaySound(introSoundClips[2], Vector3.zero);
			}
			if (animations == StageObjectLWFSprite.Animations.Anim3)
			{
				SoundManager.instance.PlaySound(introSoundClips[3], Vector3.zero);
			}
			if (animations == StageObjectLWFSprite.Animations.Anim4)
			{
				SoundManager.instance.PlaySound(introSoundClips[4], Vector3.zero);
			}
			if (animations == StageObjectLWFSprite.Animations.Anim5)
			{
				SoundManager.instance.PlaySound(introSoundClips[5], Vector3.zero);
			}
		}
		else
		{
			introWorker.PlayAnimation(animations, loop: false);
		}
	}

	protected void BossDeathHandler(bool iIsDramaticKill, WeaponID iWeaponID, BodyPart iBodyPart, bool iHadCrown)
	{
		StopAllCoroutines();
		StageObjectLWFScript[] array = workers;
		foreach (StageObjectLWFScript stageObjectLWFScript in array)
		{
			PlayBossDeathReaction(stageObjectLWFScript, StageObjectLWFSprite.Animations.Anim0);
			StartCoroutine("PlayIdleAction", stageObjectLWFScript);
		}
	}

	protected void AnimationCompleteHandler(GameObject gameObject, StageObjectLWFSprite.Animations currentAnimation)
	{
		StageObjectLWFScript stageObjectLWFScript = null;
		StageObjectLWFScript[] array = workers;
		foreach (StageObjectLWFScript stageObjectLWFScript2 in array)
		{
			if (gameObject == stageObjectLWFScript2.gameObject)
			{
				stageObjectLWFScript = stageObjectLWFScript2;
				break;
			}
		}
		if (stageObjectLWFScript != null)
		{
			repeatAnimationCount[stageObjectLWFScript]--;
			if (repeatAnimationCount[stageObjectLWFScript] > 0)
			{
				PlayBossDeathReaction(stageObjectLWFScript, currentAnimation);
			}
			else if (currentAnimation == StageObjectLWFSprite.Animations.Anim6 && planeReceiver != null)
			{
				planeReceiver.PlayAnimation(StageObjectLWFSprite.Animations.Anim7, loop: false);
				stageObjectLWFScript.PlayAnimation(StageObjectLWFSprite.Animations.Anim0, loop: true);
			}
			else if (currentAnimation != 0)
			{
				stageObjectLWFScript.PlayAnimation(StageObjectLWFSprite.Animations.Anim0, loop: true);
			}
		}
	}

	protected void PlayBossDeathReaction(StageObjectLWFScript worker, StageObjectLWFSprite.Animations reactionAnimation)
	{
		if (worker == null)
		{
			return;
		}
		StageObjectLWFSprite.Animations animations = reactionAnimation;
		if (animations == StageObjectLWFSprite.Animations.Anim0)
		{
			float value = UnityEngine.Random.value;
			if (value < 0.33f)
			{
				animations = StageObjectLWFSprite.Animations.Anim1;
				repeatAnimationCount[worker] = 1;
			}
			else if (value < 0.66f)
			{
				animations = StageObjectLWFSprite.Animations.Anim2;
				repeatAnimationCount[worker] = 1;
			}
			else
			{
				animations = StageObjectLWFSprite.Animations.Anim3;
				repeatAnimationCount[worker] = 1;
			}
		}
		worker.PlayAnimation(animations, loop: false);
	}

	protected IEnumerator PlayIdleAction(StageObjectLWFScript worker)
	{
		while (base.gameObject.activeSelf)
		{
			yield return new WaitForSeconds(UnityEngine.Random.Range(20f, 60f));
			if (worker.currentAnimation == StageObjectLWFSprite.Animations.Anim0)
			{
				float value = UnityEngine.Random.value;
				StageObjectLWFSprite.Animations animation;
				if (value < 0.5f)
				{
					animation = StageObjectLWFSprite.Animations.Anim4;
					repeatAnimationCount[worker] = 1;
				}
				else
				{
					animation = StageObjectLWFSprite.Animations.Anim5;
					repeatAnimationCount[worker] = 1;
				}
				if (worker == planeSender && UnityEngine.Random.value < 0.2f)
				{
					animation = StageObjectLWFSprite.Animations.Anim6;
				}
				worker.PlayAnimation(animation, loop: false);
			}
		}
	}

	protected virtual IEnumerator PlayGlassHitSound(float delayTime)
	{
		yield return new WaitForSeconds(delayTime);
		SoundManager.instance.PlaySound(glassHitSound);
	}

	protected void OnDestroy()
	{
		BossScript.bossDeathDelegate = (BossScript.BossDeathDelegate)Delegate.Remove(BossScript.bossDeathDelegate, new BossScript.BossDeathDelegate(BossDeathHandler));
	}
}
