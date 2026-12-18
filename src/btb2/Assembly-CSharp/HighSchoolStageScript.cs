using System.Collections;
using UnityEngine;

public class HighSchoolStageScript : StageScript
{
	public AudioClip[] MumbleSounds;

	public HighSchoolSpeakerScript rightSpeaker;

	public HighSchoolSpeakerScript leftSpeaker;

	public GameObject rightDesk;

	public GameObject rightKey;

	public GameObject leftDesk;

	public GameObject leftJar;

	public float deltaX;

	public float deltaY;

	public float maxMumbleTime;

	public float minMumbleTime;

	protected float rndMumbleTime;

	protected float rndDiff;

	public GameObject leftSpeakerContainer;

	private Vector3 STAGE_POS = new Vector3(0f, -0.333f, 0f);

	private Vector3 RIGHT_DESK = new Vector3(1.442f, -0.81f, 0f);

	private Vector3 RIGHT_KEY = new Vector3(1.26f, -0.708f, -0.001f);

	private Vector3 LEFT_DESK = new Vector3(-1.51f, -0.7568f, 0f);

	private Vector3 LEFT_JAR = new Vector3(-1.394f, -0.4473f, -0.0001f);

	private Vector3 LEFT_SPEAKER = new Vector3(-1.102208f, 0.5376038f, 0f);

	private Vector3 RIGHT_SPEAKER = new Vector3(0.9f, 0.627f, 0f);

	protected override void Awake()
	{
		base.Awake();
	}

	protected override void Start()
	{
		base.Start();
		if (GameModel.screenRatio == ScreenRatio.iPhoneNarrow)
		{
			Vector3 position = rightDesk.transform.position;
			Vector3 position2 = rightKey.transform.position;
			Vector3 position3 = leftDesk.transform.position;
			Vector3 position4 = leftJar.transform.position;
			position.x -= deltaX;
			position2.x -= deltaX;
			position3.x += deltaX / 2f;
			position4.x += deltaX / 2f;
			rightDesk.transform.position = position;
			rightKey.transform.position = position2;
			leftDesk.transform.position = position3;
			leftJar.transform.position = position4;
			leftSpeakerContainer.transform.localPosition = LEFT_SPEAKER;
		}
		if (GameModel.screenRatio == ScreenRatio.iPad)
		{
			base.gameObject.transform.localPosition = STAGE_POS;
			rightDesk.transform.localPosition = RIGHT_DESK;
			rightKey.transform.localPosition = RIGHT_KEY;
		}
		rndDiff = maxMumbleTime - minMumbleTime;
		rndMumbleTime = Random.value * rndDiff + minMumbleTime;
		StartCoroutine(DelayMumble());
	}

	protected override void Update()
	{
		base.Update();
	}

	protected IEnumerator DelayMumble()
	{
		while (true)
		{
			yield return new WaitForSeconds(rndMumbleTime);
			if (PlayScene.instance.isPlaySceneBlocked)
			{
				continue;
			}
			if ((double)Random.value > 0.5)
			{
				if (!rightSpeaker.IsBroken())
				{
					rightSpeaker.playSoundWavePS();
				}
				else
				{
					leftSpeaker.playSoundWavePS();
				}
			}
			else
			{
				leftSpeaker.playSoundWavePS();
			}
			GHTool.PlaySound(MumbleSounds, Vector3.zero);
			rndMumbleTime = Random.value * rndDiff + minMumbleTime;
		}
	}
}
