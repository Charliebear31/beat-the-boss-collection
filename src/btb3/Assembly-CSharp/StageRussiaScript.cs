using System;
using System.Collections;
using UnityEngine;

public class StageRussiaScript : StageScript
{
	private Vector3 BEAR_LEFT_POS = new Vector3(-3f, 0f, -0.3f);

	private Vector3 BEAR_RIGHT_POS = new Vector3(1.8f, 0f, -0.3f);

	private Vector3 BEAR_GATE_POS = new Vector3(-2.252f, 0f, -0.3f);

	public AudioClip bearTetrisSound;

	private AudioSource bearAudioSource;

	public StageObjectLWFScript lwfBear;

	private bool isBearAnimating;

	private Vector3 SMALL_BEAR_LEFT_POS = new Vector3(-0.9463f, -0.0694f, 0.4322f);

	private Vector3 SMALL_BEAR_RIGHT_POS = new Vector3(0.0131f, -0.0694f, 0.4322f);

	private Vector3 SMALL_BEAR_RIGHT_DELTA = new Vector3(-0.6545f, 0f, 0f);

	private Vector3 SMALL_BEAR_SCALE;

	public StageObjectLWFScript lwfSmallBear;

	private bool isSmallBearAnimating;

	private bool isSmallBearLeft;

	private float SMALL_BEAR_TIME = 12f;

	private float smallBearTimer;

	private float SNOW_AMOUNT = 50f;

	private float SNOW_ON_TIME = 120f;

	public ParticleSystem snowPS;

	private float snowOnTimer;

	private bool snowOn;

	public tk2dSprite joeFaceSprite;

	public BackgroundNPCLWFScript[] NPCs;

	protected override void Awake()
	{
		base.Awake();
		int num = UnityEngine.Random.Range(1, 5);
		int num2 = UnityEngine.Random.Range(1, 5);
		if (num == num2)
		{
			num2 = num switch
			{
				1 => 3, 
				2 => 1, 
				3 => 4, 
				_ => 2, 
			};
		}
		if (GameModel.IsLowEndDevice())
		{
			NPCs[0].gameObject.SetActive(value: false);
			NPCs[1].gameObject.SetActive(value: false);
			return;
		}
		if (NPCs[0] != null)
		{
			NPCs[0].lwfSprite.animationTextureFolder = "LWFSprites/Stage/Russia/Russian" + num + "/";
		}
		if (NPCs[1] != null)
		{
			NPCs[1].lwfSprite.animationTextureFolder = "LWFSprites/Stage/Russia/Russian" + num2 + "/";
		}
	}

	protected override void Start()
	{
		base.Start();
		BossScript.bossDeathDelegate = (BossScript.BossDeathDelegate)Delegate.Combine(BossScript.bossDeathDelegate, new BossScript.BossDeathDelegate(BossDeathHandler));
		lwfBear.RegisterAnimationCompleteDelegate(BearAnimationCompleteHandler);
		lwfBear.transform.localPosition = BEAR_LEFT_POS;
		lwfSmallBear.RegisterAnimationCompleteDelegate(SmallBearAnimationCompleteHandler);
		lwfSmallBear.transform.localPosition = SMALL_BEAR_LEFT_POS;
		isSmallBearLeft = true;
		SMALL_BEAR_SCALE = new Vector3(0.0006f, 0.0006f, 1E-05f);
		smallBearTimer = SMALL_BEAR_TIME;
		snowOnTimer = SNOW_ON_TIME;
		snowOn = true;
		float value = UnityEngine.Random.value;
		string iNewSpriteName = "_DefaultNone";
		if (value < 0.2f)
		{
			iNewSpriteName = "joeFace1";
		}
		else if (value < 0.4f)
		{
			iNewSpriteName = "joeFace2";
		}
		GHTool.ChangeSprite(joeFaceSprite, iNewSpriteName);
	}

	protected override void Update()
	{
		base.Update();
		if (GameModel.IsLowEndDevice())
		{
			return;
		}
		if (snowOnTimer > 0f)
		{
			snowOnTimer -= Time.deltaTime;
		}
		else
		{
			snowOn = false;
			snowPS.emissionRate = 0f;
		}
		if (smallBearTimer > 0f)
		{
			smallBearTimer -= Time.deltaTime;
			return;
		}
		smallBearTimer = SMALL_BEAR_TIME;
		if (UnityEngine.Random.value < 0.2f && !isSmallBearAnimating)
		{
			StopCoroutine("MoveSmallBear");
			StartCoroutine("MoveSmallBear", UnityEngine.Random.Range(7.1f, 12f));
		}
	}

	protected void BearAnimationCompleteHandler(GameObject gameObject, StageObjectLWFSprite.Animations currentAnimation)
	{
	}

	protected void SmallBearAnimationCompleteHandler(GameObject gameObject, StageObjectLWFSprite.Animations currentAnimation)
	{
	}

	protected void BossDeathHandler(bool iIsDramaticKill, WeaponID iWeaponID, BodyPart iBodyPart, bool iHadCrown)
	{
		if (GameModel.IsLowEndDevice())
		{
			return;
		}
		if (!isBearAnimating && !iIsDramaticKill)
		{
			StopCoroutine("MoveBear1");
			StopCoroutine("MoveBear2");
			float value = UnityEngine.Random.value;
			if (value < 0.15f)
			{
				StartCoroutine("MoveBear1");
			}
			else if (value < 0.3f)
			{
				StartCoroutine("MoveBear2");
			}
		}
		float value2 = UnityEngine.Random.value;
		if (value2 < 0.7f)
		{
			snowPS.emissionRate = SNOW_AMOUNT;
			snowOnTimer = UnityEngine.Random.Range(SNOW_ON_TIME, SNOW_ON_TIME + 20f);
		}
	}

	protected IEnumerator MoveBear1()
	{
		if (base.gameObject.activeSelf)
		{
			isBearAnimating = true;
			bearAudioSource = SoundManager.instance.PlayMusic(bearTetrisSound, MusicChannel.None, 1f, iLoopable: true, null);
			float MOVE_DUR = 6f;
			float WAIT_DUR = 1.4f;
			lwfBear.transform.localPosition = BEAR_LEFT_POS;
			GHTool.MoveTo(lwfBear.gameObject, new Vector3(-0.8f, BEAR_LEFT_POS.y, BEAR_LEFT_POS.z), MOVE_DUR);
			yield return new WaitForSeconds(MOVE_DUR + WAIT_DUR);
			GHTool.MoveTo(lwfBear.gameObject, BEAR_RIGHT_POS, MOVE_DUR);
			yield return new WaitForSeconds(MOVE_DUR);
			StartCoroutine(FadeSound(bearAudioSource));
			isBearAnimating = false;
		}
	}

	protected IEnumerator MoveBear2()
	{
		if (base.gameObject.activeSelf)
		{
			isBearAnimating = true;
			bearAudioSource = SoundManager.instance.PlayMusic(bearTetrisSound, MusicChannel.None, 1f, iLoopable: true, null);
			float MOVE_DUR1 = 2f;
			float WAIT_DUR1 = 1f;
			float MOVE_DUR2 = 4f;
			float WAIT_DUR2 = 2f;
			float MOVE_DUR3 = 8f;
			Vector3 SCALE = lwfBear.transform.localScale;
			lwfBear.transform.localPosition = BEAR_LEFT_POS;
			GHTool.MoveTo(lwfBear.gameObject, BEAR_GATE_POS, MOVE_DUR1);
			yield return new WaitForSeconds(MOVE_DUR1 + WAIT_DUR1);
			lwfBear.transform.localPosition = BEAR_GATE_POS;
			Vector3 GATE2 = BEAR_GATE_POS;
			GATE2.x += 1f;
			GHTool.MoveTo(lwfBear.gameObject, GATE2, MOVE_DUR2);
			yield return new WaitForSeconds(MOVE_DUR2 + WAIT_DUR2);
			lwfBear.transform.localScale = new Vector3(0f - SCALE.x, SCALE.y, SCALE.z);
			lwfBear.transform.localPosition += new Vector3(1.375f, 0f, 0f);
			GHTool.MoveTo(lwfBear.gameObject, BEAR_LEFT_POS, MOVE_DUR3);
			yield return new WaitForSeconds(MOVE_DUR3 / 2f);
			StartCoroutine(FadeSound(bearAudioSource));
			yield return new WaitForSeconds(MOVE_DUR3 / 2f);
			lwfBear.transform.localScale = new Vector3(SCALE.x, SCALE.y, SCALE.z);
			isBearAnimating = false;
		}
	}

	protected IEnumerator MoveSmallBear(float iDuration)
	{
		isSmallBearAnimating = true;
		Vector3 startPos = SMALL_BEAR_LEFT_POS;
		Vector3 endPos = SMALL_BEAR_RIGHT_POS;
		Vector3 SCALE = new Vector3(SMALL_BEAR_SCALE.x, SMALL_BEAR_SCALE.y, SMALL_BEAR_SCALE.z);
		if (!isSmallBearLeft)
		{
			startPos = SMALL_BEAR_RIGHT_POS - SMALL_BEAR_RIGHT_DELTA;
			endPos = SMALL_BEAR_LEFT_POS - SMALL_BEAR_RIGHT_DELTA;
			SCALE = new Vector3(0f - SCALE.x, SCALE.y, SCALE.z);
			isSmallBearLeft = true;
		}
		else
		{
			isSmallBearLeft = false;
		}
		lwfSmallBear.transform.localScale = SCALE;
		lwfSmallBear.transform.localPosition = startPos;
		GHTool.MoveTo(lwfSmallBear.gameObject, endPos, iDuration);
		yield return new WaitForSeconds(iDuration + 0.05f);
		isSmallBearAnimating = false;
	}

	private IEnumerator FadeSound(AudioSource iAudioSource)
	{
		for (int i = 0; i < 10; i++)
		{
			if (iAudioSource != null)
			{
				iAudioSource.volume *= 0.8f;
				yield return new WaitForSeconds(0.1f);
			}
		}
		if (iAudioSource != null)
		{
			iAudioSource.Stop();
		}
	}

	protected void OnDestroy()
	{
		if (bearAudioSource != null)
		{
			bearAudioSource.Stop();
		}
		BossScript.bossDeathDelegate = (BossScript.BossDeathDelegate)Delegate.Remove(BossScript.bossDeathDelegate, new BossScript.BossDeathDelegate(BossDeathHandler));
	}
}
