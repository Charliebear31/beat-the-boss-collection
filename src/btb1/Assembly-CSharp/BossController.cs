using System;
using System.Collections;
using UnityEngine;

public class BossController : MonoBehaviour
{
	private const float SLOW_UPDATE_FREQUENCY = 10f;

	public CostumeType costumeType;

	public int woundSet;

	public int woundSequenceLength = 12;

	public BossExpression bossExpression;

	public int expressionLevel;

	public bool applyGravity = true;

	public BossState bossState = BossState.Idle;

	private float MAX_HP = 150f;

	private float DEAD_HP;

	private int currentSequence;

	private int lastUpdatedDieCount;

	private float WAKE_UP_HP = 90f;

	private float DEAD_WAIT_TIME = 5f;

	private float MAX_DEAD_WAIT_TIME = 10f;

	private float deadWaitTimer;

	private float nextActionTimer;

	private float BASE_FORCE = 5f;

	private float IDLE_ACTION_DURATION = 1f;

	private float NEXT_ACTION_TIME = 5f;

	public float currentHP;

	private bool canRecover = true;

	private float HEALING_RATE = 5f;

	private bool someJointBroken;

	private bool healColourOnDeath = true;

	private bool isPlayingAction;

	private int hitCount;

	private AudioClip[] allBossSounds;

	private float MIN_SOUND_COOL_DOWN = 0.3f;

	private bool isSoundInCD;

	public GameObject bossBubble;

	private float MIN_BUBBLE_COOL_DOWN = 5f;

	private bool isBubbleInCD;

	public GameObject spawnPS;

	private float SLOW_DELTA;

	public GameObject goBoss;

	public BodyPartHead head;

	public BodyPart body;

	public BodyPart leftHand;

	public BodyPart rightHand;

	public BodyPart leftFoot;

	public BodyPart rightFoot;

	private ArrayList allBodyParts = new ArrayList();

	private ArrayList allJoints = new ArrayList();

	private int HairState;

	private int HairSequance;

	public bool hasCrown;

	public float pushDiamondReward;

	public float pushCoinReward;

	private GameObject crownGO;

	private bool bossIsDead;

	private bool isPlayingExpressionAnimatin;

	private float slowMotionDur = 5f;

	private bool isShowingDeathAds;

	public int bossID { get; private set; }

	private void Awake()
	{
		initAllSoundClips();
		GetBodyRefs();
	}

	private void Start()
	{
		GameObject original = Resources.Load("Prefabs/MISC/TalkBubble") as GameObject;
		bossBubble = UnityEngine.Object.Instantiate(original, Vector3.zero, Quaternion.identity) as GameObject;
		bossBubble.GetComponent<BubbleScript>().SetBossTransform(head.transform);
		bossBubble.collider.enabled = false;
		bossBubble.transform.parent = head.transform.parent;
		bossBubble.GetComponent<BubbleScript>().FadeOutText(0f);
		WAKE_UP_HP = MAX_HP - 5f;
		SetBossInitialValues();
		MessageController.instance.Listen("MSG_ATTACK_BOSS", this);
		MessageController.instance.Listen("MSG_BOSS_TEXT", this);
		MessageController.instance.Listen("MSG_MAKE_BOSS_DIZZY", this);
		MessageController.instance.Listen("MSG_CHANGE_BOSS_HAIR", this);
		SLOW_DELTA = 0.1f;
		StartCoroutine(SlowUpdateIEnum(10f));
		updateWoundSequence(iCanReverse: true);
		if (costumeType == CostumeType.BossVampireJoe)
		{
			if (Random.value < 0.5f)
			{
				ShowText("Trick or Treat!");
			}
			else
			{
				ShowText("Happy Halloween!");
			}
		}
	}

	public bool IsBossDead()
	{
		if (bossState == BossState.Dead || bossState == BossState.Recovering)
		{
			return true;
		}
		return false;
	}

	public void initAllSoundClips()
	{
		allBossSounds = new AudioClip[Enum.GetNames(typeof(BossSound)).Length];
		foreach (int value in Enum.GetValues(typeof(BossSound)))
		{
			AudioClip audioClip = ((!GameController.instance.IsBossMale(costumeType)) ? (Resources.Load("Audio/femaleBossSound/" + (BossSound)value) as AudioClip) : ((costumeType != CostumeType.BossOfficeJerk || (value != 5 && value != 1 && value != 2 && value != 3 && value != 4)) ? (Resources.Load("Audio/" + CostumeType.BossJoe.ToString() + "/" + (BossSound)value) as AudioClip) : (Resources.Load("Audio/bossOfficeJerk/" + (BossSound)value) as AudioClip)));
			if (audioClip == null)
			{
				Debug.LogWarning("unable to load sound:Audio/" + costumeType.ToString() + "/" + (BossSound)value);
			}
			else
			{
				allBossSounds[value] = audioClip;
			}
		}
	}

	private IEnumerator SlowUpdateIEnum(float frequency)
	{
		float timeToWait = 1f / frequency;
		while (base.gameObject.active)
		{
			SlowUpdate();
			yield return new WaitForSeconds(timeToWait);
		}
	}

	private void SlowUpdate()
	{
		if (deadWaitTimer > 0f)
		{
			deadWaitTimer -= SLOW_DELTA;
		}
		UpdateBossHP(SLOW_DELTA);
	}

	private IEnumerator PlayChewingAnimationIEnum()
	{
		for (int i = 0; i < 2; i++)
		{
			SetBossExpression(BossExpression.Mad, iForceExpressionChange: true);
			yield return new WaitForSeconds(0.1f);
			SetBossExpression(BossExpression.Normal, iForceExpressionChange: true);
			yield return new WaitForSeconds(0.3f);
			if (i == 1)
			{
				isPlayingExpressionAnimatin = false;
			}
		}
	}

	public void PlayChewingAnimation()
	{
		if (!isPlayingExpressionAnimatin)
		{
			isPlayingExpressionAnimatin = true;
			StartCoroutine(PlayChewingAnimationIEnum());
		}
	}

	public void AttachBodyPartToWall(BodyPartType iBodyPartType, bool iAttach, bool iCanRotate)
	{
		GameObject gameObject = null;
		if (iBodyPartType == BodyPartType.Head)
		{
			gameObject = head.gameObject;
		}
		if (iAttach)
		{
			if (iCanRotate)
			{
				gameObject.rigidbody.constraints = (RigidbodyConstraints)62;
			}
			else
			{
				gameObject.rigidbody.constraints = RigidbodyConstraints.FreezeAll;
			}
		}
		else
		{
			gameObject.rigidbody.constraints = (RigidbodyConstraints)56;
		}
	}

	private void Update()
	{
		UpdateBossState(Time.deltaTime);
		if (GameController.instance.isTestMode)
		{
			if (Input.GetKeyDown("z"))
			{
				KillBoss();
			}
			else if (Input.GetKeyDown("x"))
			{
				SetBossExpression(BossExpression.Normal);
				new MessageAttackBoss(body, 120f, WeaponType.None, WoundType.Cut, 1f, 0f);
				currentHP = -4f;
			}
			else if (Input.GetKeyDown("v"))
			{
				MonoBehaviour.print("test v:");
				SetHasCrown(iHasCrown: true, 300f, 200f);
			}
			else if (Input.GetKeyDown("d"))
			{
				MonoBehaviour.print("test d: create coins");
				new MessageCreateCoins(8f);
			}
			if (Input.GetKeyDown("j"))
			{
				MonoBehaviour.print("test j: say ouch");
				PlayRandomOuch();
			}
			if (Input.GetKeyDown("k"))
			{
				MonoBehaviour.print("test k: sing");
			}
			if (Input.GetKeyDown("h"))
			{
				MonoBehaviour.print("test h: show test hint");
				ShowText(BossText.None);
			}
			if (Input.GetKeyDown("l"))
			{
				MonoBehaviour.print("test l: say mean things");
				new MessageMakeBossTalk(BossText.StartUpComment, BossSound.None, BossExpression.Mad);
			}
		}
	}

	public void BreakAllJoints()
	{
		foreach (BodyPart allBodyPart in allBodyParts)
		{
			BreakJoint(allBodyPart);
		}
	}

	public void MakeBossPuke()
	{
		if (!isPlayingExpressionAnimatin)
		{
			nextActionTimer = NEXT_ACTION_TIME;
			isPlayingExpressionAnimatin = true;
			SetBossExpression(BossExpression.Puke, iForceExpressionChange: true);
			GHUtility.PlaySound(Sound.soundPuke);
			Vector3 zero = Vector3.zero;
			zero.y -= 0.5f;
			zero.z -= 0.1f;
			GameObject original = Resources.Load("Prefabs/Particle System Prefabs/PukePS") as GameObject;
			GameObject gameObject = UnityEngine.Object.Instantiate(original, Vector3.zero, Quaternion.identity) as GameObject;
			gameObject.transform.parent = head.transform;
			gameObject.transform.localPosition = zero;
			StopCoroutine("SetExpressionBack");
			StartCoroutine("SetExpressionBack", 2f);
			MonoBehaviour.print("play gross sound and ps");
		}
	}

	public void MakeBossPuke(GameObject specialPuke)
	{
		if (!isPlayingExpressionAnimatin)
		{
			nextActionTimer = NEXT_ACTION_TIME;
			isPlayingExpressionAnimatin = true;
			SetBossExpression(BossExpression.Puke, iForceExpressionChange: true);
			GHUtility.PlaySound(Sound.soundPuke);
			Vector3 zero = Vector3.zero;
			zero.y -= 0.5f;
			zero.z -= 0.1f;
			GameObject gameObject = UnityEngine.Object.Instantiate(specialPuke, Vector3.zero, Quaternion.identity) as GameObject;
			gameObject.transform.parent = head.transform;
			gameObject.transform.localPosition = zero;
			StopCoroutine("SetExpressionBack");
			StartCoroutine("SetExpressionBack", 2f);
			MonoBehaviour.print("play gross sound and ps");
		}
	}

	public void DoDizzy()
	{
		if (!isPlayingExpressionAnimatin)
		{
			nextActionTimer = NEXT_ACTION_TIME;
			isPlayingExpressionAnimatin = true;
			Vector3 position = head.transform.position;
			position.y += 0.5f;
			position.z -= 0.5f;
			GameObject original = Resources.Load("Prefabs/Particle System Prefabs/DizzyPS2") as GameObject;
			GameObject gameObject = UnityEngine.Object.Instantiate(original, position, Quaternion.identity) as GameObject;
			FollowTransformScript component = gameObject.GetComponent<FollowTransformScript>();
			component.SetFollowTransform(head.transform);
			GHUtility.PlaySound(Sound.soundDizzy);
			SetBossExpression(BossExpression.Dizzy, iForceExpressionChange: true);
			StopCoroutine("SetExpressionBack");
			StartCoroutine("SetExpressionBack", 2.7f);
		}
	}

	public void DoQuickSurprise()
	{
		if (!isPlayingExpressionAnimatin && bossState != 0 && bossState != BossState.Recovering)
		{
			nextActionTimer = NEXT_ACTION_TIME;
			isPlayingExpressionAnimatin = true;
			SetBossExpression(BossExpression.Surprised, iForceExpressionChange: true);
			StopCoroutine("SetExpressionBack");
			StartCoroutine("SetExpressionBack", 0.4f);
		}
	}

	private void PlayRandomFart()
	{
		int num = Random.Range(0, 2);
		if (num == 1)
		{
			new MessageMakeBossTalk(BossText.Fart, BossSound.Fart1, BossExpression.Taunt);
		}
		else
		{
			new MessageMakeBossTalk(BossText.Fart, BossSound.Fart2, BossExpression.Taunt);
		}
	}

	private void PlayRandomOuch()
	{
		float value = Random.value;
		BossSound iSound = (((double)value < 0.3) ? BossSound.Ouch0 : (((double)value < 0.6) ? BossSound.Ouch1 : ((!((double)value < 0.9)) ? BossSound.Ouch3 : BossSound.Ouch2)));
		bool flag = false;
		if ((!GameController.instance.IsBossMale(costumeType)) ? GameController.instance.saveFile.doUnrealisticOuch : GameController.instance.saveFile.doUnrealisticOuchFemale)
		{
			iSound = ((!((double)value < 0.5)) ? BossSound.UnrealisticOuch1 : BossSound.UnrealisticOuch0);
		}
		PlaySoundWithExpression(BossExpression.Mad, iSound, 0.5f);
	}

	public void DoRevivePS()
	{
		if (spawnPS != null)
		{
			GameObject gameObject = UnityEngine.Object.Instantiate(spawnPS, new Vector3(body.transform.position.x, -0.7f, -0.5f), Quaternion.identity) as GameObject;
			FollowTransformScript component = gameObject.GetComponent<FollowTransformScript>();
			if (component != null)
			{
				component.SetFollowTransform(body.transform);
			}
		}
	}

	public void BreakJoint(BodyPart iBodyPart)
	{
		someJointBroken = true;
		ConfigurableJoint component = iBodyPart.gameObject.GetComponent<ConfigurableJoint>();
		if ((bool)component)
		{
			iBodyPart.gameObject.layer = 10;
			component.breakForce = 0f;
		}
	}

	public void setBossID(int iBossID)
	{
		bossID = iBossID;
		foreach (BodyPart allBodyPart in allBodyParts)
		{
			allBodyPart.parentBossID = bossID;
			allBodyPart.costumeType = costumeType;
			allBodyPart.bossController = this;
		}
	}

	private void GetBodyRefs()
	{
		allBodyParts.Add(head);
		allBodyParts.Add(body);
		allBodyParts.Add(leftHand);
		allBodyParts.Add(rightHand);
		allBodyParts.Add(leftFoot);
		allBodyParts.Add(rightFoot);
		allJoints.Add(body.transform.FindChild("headJoint").gameObject);
		allJoints.Add(body.transform.FindChild("leftFootJoint").gameObject);
		allJoints.Add(body.transform.FindChild("leftHandJoint").gameObject);
		allJoints.Add(body.transform.FindChild("rightFootJoint").gameObject);
		allJoints.Add(body.transform.FindChild("rightHandJoint").gameObject);
	}

	public void SetBossBackToOriginalPosition()
	{
		foreach (BodyPart allBodyPart in allBodyParts)
		{
			allBodyPart.transform.position = allBodyPart.originalPosition;
			allBodyPart.transform.rotation = allBodyPart.originalRotation;
			allBodyPart.rigidbody.velocity = Vector3.zero;
		}
	}

	public void SwapBodyPart(BodyPartType iBodyPartType, GameObject iBodyPartPrefab)
	{
		switch (iBodyPartType)
		{
		case BodyPartType.Head:
		{
			Vector3 position2 = head.transform.position;
			GameObject gameObject2 = UnityEngine.Object.Instantiate(iBodyPartPrefab, position2, Quaternion.identity) as GameObject;
			gameObject2.name = "head";
			gameObject2.transform.rotation = head.transform.rotation;
			gameObject2.transform.parent = head.transform.parent;
			gameObject2.gameObject.GetComponent<SpringJoint>().connectedBody = head.gameObject.GetComponent<SpringJoint>().connectedBody;
			allBodyParts.Remove(head);
			allBodyParts.Add(gameObject2.GetComponent<BodyPartHead>());
			UnityEngine.Object.Destroy(head.gameObject);
			head = gameObject2.GetComponent<BodyPartHead>();
			break;
		}
		case BodyPartType.LeftHand:
		{
			Vector3 position = head.transform.position;
			GameObject gameObject = UnityEngine.Object.Instantiate(iBodyPartPrefab, position, Quaternion.identity) as GameObject;
			gameObject.name = "leftHand";
			gameObject.transform.rotation = leftHand.transform.rotation;
			gameObject.transform.parent = leftHand.transform.parent;
			gameObject.gameObject.GetComponent<SpringJoint>().connectedBody = leftHand.gameObject.GetComponent<SpringJoint>().connectedBody;
			allBodyParts.Remove(leftHand);
			allBodyParts.Add(gameObject.GetComponent<BodyPart>());
			UnityEngine.Object.Destroy(leftHand.gameObject);
			leftHand = gameObject.GetComponent<BodyPartHead>();
			break;
		}
		}
	}

	public void updateWoundSequence(bool iCanReverse)
	{
		float num = currentHP;
		if (num < 0f)
		{
			num = 0f;
		}
		int num2 = 4;
		int num3 = woundSequenceLength / num2;
		int num4 = lastUpdatedDieCount % num3 * num2;
		int num5 = (int)((float)(num2 - 1) * (1f - num / MAX_HP)) + num4;
		if (currentSequence >= num5 && !iCanReverse)
		{
			return;
		}
		currentSequence = num5;
		foreach (BodyPart allBodyPart in allBodyParts)
		{
			allBodyPart.SetWoundSequence(currentSequence);
		}
	}

	public void SetBossExpression(BossExpression iExpression, bool iForceExpressionChange)
	{
		if ((bossState != 0 && bossState != BossState.Recovering && !isPlayingExpressionAnimatin) || iForceExpressionChange)
		{
			if (bossExpression == iExpression)
			{
				expressionLevel++;
			}
			else
			{
				bossExpression = iExpression;
				expressionLevel = 0;
			}
			if (!head.GetComponent<BodyPartHead>().SetExpression(iExpression, expressionLevel))
			{
				expressionLevel--;
			}
		}
	}

	public void SetBossExpression(BossExpression iExpression)
	{
		SetBossExpression(iExpression, iForceExpressionChange: false);
	}

	private void SetBossInitialValues()
	{
		currentHP = MAX_HP;
		lastUpdatedDieCount = GameController.instance.bossDieCount[costumeType];
		float spring = 700f;
		foreach (BodyPart allBodyPart in allBodyParts)
		{
			ConfigurableJoint component = allBodyPart.GetComponent<ConfigurableJoint>();
			if ((bool)component)
			{
				SoftJointLimit linearLimit = component.linearLimit;
				linearLimit.spring = spring;
				component.linearLimit = linearLimit;
			}
		}
		nextActionTimer = 3f;
	}

	public Vector3 GetBodyPosition()
	{
		return body.rigidbody.position;
	}

	public void WakeBossUp()
	{
		if ((double)Random.value < 0.3)
		{
			new MessageMakeBossTalk(BossText.WakeUp, BossSound.None);
		}
		currentSequence = 0;
		lastUpdatedDieCount = GameController.instance.bossDieCount[costumeType];
		if (someJointBroken)
		{
			new MessageSpawnBoss(costumeType, body.transform.position, _forceSpawn: true, _resetPosition: false);
		}
		else
		{
			SetBossExpression(BossExpression.Normal, iForceExpressionChange: true);
			bossState = BossState.Stand;
			MakeLimbsLoose(iLoose: false);
			updateWoundSequence(iCanReverse: true);
			foreach (BodyPart allBodyPart in allBodyParts)
			{
				allBodyPart.RemoveAllWounds();
			}
		}
		if (head.hairstyleChanged)
		{
			head.hairstyleChanged = false;
			head.deathsSinceHairStyleChange = 1;
		}
		else
		{
			head.deathsSinceHairStyleChange++;
			if (head.deathsSinceHairStyleChange > 3)
			{
				if (head.crazyHairGO != null)
				{
					head.GetComponent<BodyPartHead>().flyCrazyHairOut();
				}
				head.SetHairStyle(HairStyle.Normal);
			}
		}
		if (head.hairStyle == HairStyle.ShavedHair)
		{
			head.SetHairStyle(HairStyle.Normal);
		}
	}

	private void StartRecovering()
	{
		canRecover = true;
		if (currentHP < 100f)
		{
			currentHP = 100f;
		}
		Debug.Log("Boss starts recovering");
	}

	private void DoDramaticKill()
	{
		GameController.instance.ghTool.PlaySlowMotion(slowMotionDur, 0.2f);
		body.rigidbody.AddForce(new Vector3((Random.value - 0.5f) * 40000f, 90000f, 0f));
		GHUtility.PlaySound(Sound.soundDieAww1);
		new MessageZoomOnBoss(1f, body.transform);
	}

	private IEnumerator BringInReviveButtonSoon()
	{
		yield return new WaitForSeconds(2f);
		new MessageBringInReviveButton(isBringIn: true);
	}

	public void KillBoss()
	{
		HealEntireBossColour(1f);
		bool flag = false;
		bool flag2 = true;
		Vector3 position = head.transform.position;
		position.y += 0.8f;
		float iWait = 1f;
		if (Random.value < 0.06f || (GameController.instance.isSuperMode && Random.value < 0.01f))
		{
			flag = true;
			DoDramaticKill();
			flag2 = false;
			if (!hasCrown)
			{
				new MessageCreateCoins(35f, position);
			}
			StartCoroutine(BringInReviveButtonSoon());
			iWait = 2.5f;
		}
		else
		{
			new MessageBringInReviveButton(isBringIn: true);
			if ((double)Random.value < 0.3)
			{
				new MessageMakeBossTalk(BossText.DeadComment, BossSound.None);
			}
			if (!hasCrown)
			{
				new MessageCreateCoins(5f, position);
			}
		}
		if (hasCrown)
		{
			SetHasCrown(iHasCrown: false, 0f, 0f);
			if (pushDiamondReward > 0f)
			{
				float num = 10f;
				if (pushDiamondReward > num)
				{
					new MessageAddDiamond(pushDiamondReward - num);
				}
				new MessageCreateDiamonds(num);
			}
			if (pushCoinReward > 0f)
			{
				float num2 = 10f;
				if (pushCoinReward > num2)
				{
					new MessageAddCash(pushCoinReward - num2);
				}
				new MessageCreateCoins(num2);
			}
			pushDiamondReward = 0f;
			pushCoinReward = 0f;
		}
		MonoBehaviour.print("alreadyShowedOneBossDeadTask:" + GameController.instance.saveFile.alreadyShowedOneBossDeadTask);
		if (flag2 && !GameController.instance.saveFile.alreadyShowedOneBossDeadTask)
		{
			StartCoroutine(DoDeadFreeCoinTaskSoon(iWait));
		}
		SetBossExpression(BossExpression.Dead);
		bossState = BossState.Dead;
		deadWaitTimer = GetDeadWaitTime();
		canRecover = false;
		MakeLimbsLoose(iLoose: true);
		GameController.instance.IncrementDieCount(costumeType);
		if ((double)Random.value < 0.3 && !flag)
		{
			PlaySound(BossSound.DieAww1);
		}
		if (flag2 && GameController.instance.HasInternet() && GameController.instance.ShouldShowAds())
		{
			StartCoroutine(CheckDeathAdsSoon());
		}
		GameController instance = GameController.instance;
		instance.LogFlurryEvent("FLURRY_EVENT_BOSS_DIE");
		if (GameController.instance.saveFile.totalDieCount == 1)
		{
			instance.LogFlurryEvent("FLURRY_EVENT_BOSS_DIE_1");
		}
		else if (GameController.instance.saveFile.totalDieCount == 10)
		{
			instance.LogFlurryEvent("FLURRY_EVENT_BOSS_DIE_10");
		}
		else if (GameController.instance.saveFile.totalDieCount == 50)
		{
			instance.LogFlurryEvent("FLURRY_EVENT_BOSS_DIE_50");
		}
		else if (GameController.instance.saveFile.totalDieCount == 100)
		{
			instance.LogFlurryEvent("FLURRY_EVENT_BOSS_DIE_100");
		}
		else if (GameController.instance.saveFile.totalDieCount == 250)
		{
			instance.LogFlurryEvent("FLURRY_EVENT_BOSS_DIE_250");
		}
		else if (GameController.instance.saveFile.totalDieCount == 500)
		{
			instance.LogFlurryEvent("FLURRY_EVENT_BOSS_DIE_500");
		}
		else if (GameController.instance.saveFile.totalDieCount == 1000)
		{
			instance.LogFlurryEvent("FLURRY_EVENT_BOSS_DIE_1000");
		}
		GameController.instance.SubmitKiipMoment();
	}

	private IEnumerator CheckDeathAdsSoon()
	{
		isShowingDeathAds = true;
		SaveFile sf = GameController.instance.saveFile;
		float randomAdsFloat = Random.value;
		if (randomAdsFloat < sf.deathAdsPercentage)
		{
			yield return new WaitForSeconds(sf.deathAdsWait);
			if ((bossState != 0 && bossState != BossState.Recovering) || (!sf.deathAdsShowOnFirstDay && (GameController.instance.isFirstDayPlaying || sf.deathAdsShowOnFirstDay)))
			{
				yield break;
			}
			float randomAdsFloat2 = Random.value;
			if (!(randomAdsFloat2 < sf.deathAdsPercentageChartBoost))
			{
				if (randomAdsFloat2 < sf.deathAdsPercentageChartBoost + sf.deathAdsPercentagePlayHaven)
				{
					GameController.instance.ShowPlayHavenAd(PlayHavenPlacementType.deathAds);
				}
				else if (randomAdsFloat2 < sf.deathAdsPercentageChartBoost + sf.deathAdsPercentagePlayHaven + sf.deathAdsPercentageGameHive)
				{
					new MessageShowWeaponPack((StoreItem)sf.deathAdsGameHiveStoreItem);
				}
			}
		}
		else
		{
			isShowingDeathAds = false;
		}
	}

	private IEnumerator DoDeadFreeCoinTaskSoon(float iWait)
	{
		yield return new WaitForSeconds(iWait);
		if (isShowingDeathAds)
		{
			GameController.instance.ShowBossDeadTask(GameController.instance.bossDieCount[costumeType]);
		}
	}

	private float GetDeadWaitTime()
	{
		float dEAD_WAIT_TIME = DEAD_WAIT_TIME;
		int num = 100;
		if (lastUpdatedDieCount > num)
		{
			return MAX_DEAD_WAIT_TIME;
		}
		return DEAD_WAIT_TIME + (MAX_DEAD_WAIT_TIME - DEAD_WAIT_TIME) * (float)lastUpdatedDieCount / (float)num;
	}

	private void MakeLimbsLoose(bool iLoose)
	{
		float limit = 180f;
		if (!iLoose)
		{
			limit = 40f;
		}
		if ((bool)leftHand.GetComponent<ConfigurableJoint>())
		{
			SoftJointLimit angularZLimit = leftHand.GetComponent<ConfigurableJoint>().angularZLimit;
			angularZLimit.limit = limit;
			leftHand.GetComponent<ConfigurableJoint>().angularZLimit = angularZLimit;
			leftHand.collider.enabled = !iLoose;
			rightHand.collider.enabled = !iLoose;
			rightHand.GetComponent<ConfigurableJoint>().angularZLimit = angularZLimit;
		}
	}

	private void UpdateBossHP(float iDelta)
	{
		if (canRecover)
		{
			if (currentHP < MAX_HP)
			{
				currentHP += HEALING_RATE * iDelta;
			}
			if (currentHP > MAX_HP)
			{
				currentHP = MAX_HP;
			}
		}
		if (bossState == BossState.Recovering)
		{
		}
		restoreColourToBossHead();
	}

	private void restoreColourToBossHead()
	{
		Color color = head.GetComponent<tk2dBaseSprite>().color;
		if (color != Color.white)
		{
			if (color.b < 1f)
			{
				color.b += 0.004f;
			}
			if (color.g < 1f)
			{
				color.g += 0.004f;
			}
			if (color.r < 1f)
			{
				color.r += 0.004f;
			}
			if (color.a < 1f)
			{
				color.a += 0.004f;
			}
		}
		head.GetComponent<tk2dBaseSprite>().color = color;
	}

	public void HealBoss()
	{
		deadWaitTimer = 0f;
		currentHP = MAX_HP;
	}

	public void ReviveBoss()
	{
		GameController.instance.ShowBrightLight(0.9f, 0.01f, 0.01f, 0.5f);
		GHUtility.PlaySound(Sound.soundRevive1);
		DoRevivePS();
		new MessageSpawnBoss(costumeType, body.transform.position, _forceSpawn: true, _resetPosition: false);
	}

	public void UpdateBossState(float iDelta)
	{
		if (bossState == BossState.Recovering)
		{
			if (currentHP > WAKE_UP_HP)
			{
				WakeBossUp();
				new MessageBringInReviveButton(isBringIn: false);
			}
			else
			{
				SetBossExpression(BossExpression.Dead, iForceExpressionChange: true);
			}
		}
		else if (bossState == BossState.Dead)
		{
			SetBossExpression(BossExpression.Dead, iForceExpressionChange: true);
			if (deadWaitTimer <= 0f)
			{
				StartRecovering();
				bossState = BossState.Recovering;
			}
		}
		else if (currentHP <= DEAD_HP)
		{
			KillBoss();
		}
		else if (!isBeingDragged())
		{
			standUp(iDelta);
			if (nextActionTimer > 0f)
			{
				nextActionTimer -= iDelta;
			}
			else if (bossState == BossState.Stand)
			{
				doNextRandomAction();
			}
		}
		else
		{
			nextActionTimer = NEXT_ACTION_TIME;
		}
	}

	public Vector3 GetHeadPosition()
	{
		return head.rigidbody.position;
	}

	public void ApplyWoundPrefab(WoundType iWoundType, GameObject iBodyPart)
	{
	}

	public void ResetHitCount()
	{
		hitCount = 0;
	}

	private bool isBeingDragged()
	{
		bool result = false;
		foreach (BodyPart allBodyPart in allBodyParts)
		{
			if (allBodyPart.gameObject.GetComponent<GHDraggableObject>().isBeingDragged)
			{
				result = true;
			}
		}
		return result;
	}

	public void doAnimation(BossState iState)
	{
	}

	private void doNextRandomAction()
	{
		float value = Random.value;
		if ((double)value <= 0.43)
		{
			performMovement(BossState.JumpRight);
		}
		else if (value <= 0.87f)
		{
			performMovement(BossState.JumpLeft);
		}
		else if (value <= 0.9f)
		{
			if (Random.value < 0.1f)
			{
				PlaySoundWithExpression(BossExpression.Mad, BossSound.DamnYou);
			}
			else
			{
				PlayRandomFart();
			}
		}
		nextActionTimer = NEXT_ACTION_TIME;
	}

	public void PlaySoundWithExpression(BossExpression iExpression, BossSound iSound, float iDur)
	{
		SetBossExpression(iExpression);
		PlaySound(iSound);
		StopCoroutine("SetExpressionBack");
		StartCoroutine("SetExpressionBack", iDur);
	}

	public void PlaySoundWithExpression(BossExpression iExpression, BossSound iSound)
	{
		PlaySoundWithExpression(iExpression, iSound, allBossSounds[(int)iSound].length);
	}

	private IEnumerator SetExpressionBack(object iDur)
	{
		yield return new WaitForSeconds((float)iDur);
		isPlayingExpressionAnimatin = false;
		if (bossState == BossState.Dead || bossState == BossState.Recovering)
		{
			SetBossExpression(BossExpression.Dead, iForceExpressionChange: true);
		}
		else
		{
			SetBossExpression(BossExpression.Normal);
		}
	}

	public void ShowTextWithExpression(BossExpression iExpression, BossText iBossText, float iDur)
	{
		SetBossExpression(iExpression);
		ShowText(iBossText);
		StopCoroutine("SetExpressionBack");
		StartCoroutine("SetExpressionBack", iDur);
	}

	private void standUp(float iDelta)
	{
		if (bossState == BossState.Stand)
		{
			float num = 1800f * iDelta * BASE_FORCE;
			float num2 = 0.7f;
			float num3 = 0.3f;
			head.rigidbody.AddForce(0f, num * num2, 0f, ForceMode.Force);
			body.rigidbody.AddForce(0f, num * num3, 0f, ForceMode.Force);
		}
	}

	private void performMovement(BossState iBossState)
	{
		switch (iBossState)
		{
		case BossState.Idle:
			nextActionTimer = IDLE_ACTION_DURATION;
			break;
		case BossState.Stand:
			if (iBossState != BossState.Stand)
			{
				float y2 = 600f * BASE_FORCE;
				head.rigidbody.AddForce(0f, y2, 0f, ForceMode.Force);
				body.rigidbody.AddForce(0f, y2, 0f, ForceMode.Force);
			}
			break;
		case BossState.JumpLeft:
		case BossState.JumpRight:
		{
			float num = 250f * BASE_FORCE;
			float y = 600f * BASE_FORCE;
			if (iBossState == BossState.JumpLeft)
			{
				num *= -1f;
			}
			head.rigidbody.AddForce(0f, y, 0f, ForceMode.Force);
			body.rigidbody.AddForce(num, y, 0f, ForceMode.Force);
			break;
		}
		}
	}

	public void PlaySound(BossSound iBossSound)
	{
		PlaySound(iBossSound, MIN_SOUND_COOL_DOWN);
	}

	public void PlaySound(BossSound iBossSound, float iSoundCD)
	{
		AudioClip audioClip = allBossSounds[(int)iBossSound];
		if ((bool)audioClip)
		{
			isSoundInCD = true;
			GHUtility.PlaySound(audioClip, GameController.instance.BossVoice);
			StartCoroutine(doneSoundCD(iSoundCD));
		}
	}

	private IEnumerator doneSoundCD(float iSoundCD)
	{
		yield return new WaitForSeconds(iSoundCD);
		isSoundInCD = false;
	}

	public void ShowText(BossText iBossText)
	{
		if (!iBossText.Equals(BossText.None))
		{
			string randomBossText = GameController.instance.GetRandomBossText(iBossText);
			if (randomBossText != null)
			{
				ShowText(randomBossText);
			}
		}
	}

	public void ShowText(string iText)
	{
		if (bossBubble != null)
		{
			bossBubble.GetComponent<BubbleScript>().SetText(iText);
			Vector3 position = head.transform.position;
			position.y += 0.5f;
			position.z = -2f;
			bossBubble.transform.position = position;
			bossBubble.GetComponent<BubbleScript>().FadeInText();
			isBubbleInCD = true;
			StopCoroutine("doneShowingText");
			StartCoroutine("doneShowingText");
		}
		else
		{
			MonoBehaviour.print("can't display:" + iText + " because no bubble text");
		}
	}

	private IEnumerator doneShowingText()
	{
		float FADE_TIME = 0.3f;
		yield return new WaitForSeconds(GHConst.BUBBLE_FADE_TIME);
		bossBubble.GetComponent<BubbleScript>().FadeOutText(FADE_TIME);
		yield return new WaitForSeconds(FADE_TIME + 0.2f);
		isBubbleInCD = false;
	}

	public void PlayChewingAction(int iNumberOfChews)
	{
		if (!isPlayingAction && bossState != 0 && bossState != BossState.Recovering)
		{
			isPlayingAction = true;
			StopCoroutine("PlayChewingActionEnum");
			StartCoroutine("PlayChewingActionEnum", iNumberOfChews);
		}
	}

	private IEnumerator PlayChewingActionEnum(int iNumberOfChews)
	{
		for (int i = 0; i < iNumberOfChews; i++)
		{
			if (!IsBossDead())
			{
				SetBossExpression(BossExpression.Mad);
				yield return new WaitForSeconds(0.1f);
				SetBossExpression(BossExpression.Normal);
				yield return new WaitForSeconds(0.3f);
				if (i == iNumberOfChews - 2)
				{
					isPlayingAction = false;
				}
			}
		}
	}

	public void PlayHappyChewingAction(int iNumberOfChews)
	{
		if (!isPlayingAction && bossState != 0 && bossState != BossState.Recovering)
		{
			isPlayingAction = true;
			StopCoroutine("PlayHappyChewingActionEnum");
			StartCoroutine("PlayHappyChewingActionEnum", iNumberOfChews);
		}
	}

	private IEnumerator PlayHappyChewingActionEnum(int iNumberOfChews)
	{
		for (int i = 0; i < iNumberOfChews; i++)
		{
			if (!IsBossDead())
			{
				SetBossExpression(BossExpression.Laugh);
				yield return new WaitForSeconds(0.1f);
				SetBossExpression(BossExpression.Normal);
				yield return new WaitForSeconds(0.3f);
				if (i == iNumberOfChews - 2)
				{
					isPlayingAction = false;
				}
			}
		}
	}

	public void changeBossColour(Color newColour, float changeTime)
	{
		StopCoroutine("changeEntireBossColourHelper");
		StopCoroutine("changeBossColourHelper");
		StartCoroutine(changeBossColourHelper(newColour, changeTime));
	}

	public void changeBossColour(Color newColour, float changeTime, bool dontHealColourUntilNextDeath)
	{
		healColourOnDeath = dontHealColourUntilNextDeath;
		StopCoroutine("changeEntireBossColourHelper");
		StopCoroutine("changeBossColourHelper");
		StartCoroutine(changeBossColourHelper(newColour, changeTime));
	}

	public void changeEntireBossColour(Color newColour, float changeTime, bool dontHealColourUntilNextDeath)
	{
		healColourOnDeath = dontHealColourUntilNextDeath;
		StopCoroutine("changeEntireBossColourHelper");
		StopCoroutine("changeBossColourHelper");
		StartCoroutine(changeEntireBossColourHelper(newColour, changeTime, autoHealcolor: false, 0f));
	}

	public void changeEntireBossColour(Color newColour, float changeTime, bool dontHealColourUntilNextDeath, bool autoHealColor, float autoHealTime)
	{
		healColourOnDeath = dontHealColourUntilNextDeath;
		StopCoroutine("changeEntireBossColourHelper");
		StopCoroutine("changeBossColourHelper");
		StartCoroutine(changeEntireBossColourHelper(newColour, changeTime, autoHealColor, autoHealTime));
	}

	protected IEnumerator changeBossColourHelper(Color newColour, float changeTime)
	{
		float goodWaitTime = 0.05f;
		int changeIterations = (int)(changeTime / goodWaitTime);
		Vector4 colourDifference = head.GetBodyPartSprite().color - newColour;
		colourDifference *= 1f / (float)changeIterations;
		for (int i = 0; i < changeIterations; i++)
		{
			Color oldColour = head.GetBodyPartSprite().color;
			oldColour.r -= colourDifference.x;
			oldColour.g -= colourDifference.y;
			oldColour.b -= colourDifference.z;
			oldColour.a -= colourDifference.w;
			head.GetBodyPartSprite().color = oldColour;
			yield return new WaitForSeconds(goodWaitTime);
		}
	}

	protected IEnumerator changeEntireBossColourHelper(Color newColour, float changeTime, bool autoHealcolor, float autoHealTime)
	{
		float goodWaitTime = 0.05f;
		int changeIterations = (int)(changeTime / goodWaitTime);
		tk2dSprite[] allSprites = new tk2dSprite[6]
		{
			head.GetBodyPartSprite(),
			body.GetBodyPartSprite(),
			leftFoot.GetBodyPartSprite(),
			rightFoot.GetBodyPartSprite(),
			leftHand.GetBodyPartSprite(),
			rightHand.GetBodyPartSprite()
		};
		Vector4[] colourDifference = new Vector4[allSprites.Length];
		for (int j = 0; j < allSprites.Length; j++)
		{
			ref Vector4 reference = ref colourDifference[j];
			reference = allSprites[j].color - newColour;
			colourDifference[j] *= 1f / (float)changeIterations;
		}
		for (int k = 0; k < changeIterations; k++)
		{
			for (int i = 0; i < allSprites.Length; i++)
			{
				Color oldColour = allSprites[i].color;
				oldColour.r -= colourDifference[i].x;
				oldColour.g -= colourDifference[i].y;
				oldColour.b -= colourDifference[i].z;
				oldColour.a -= colourDifference[i].w;
				allSprites[i].color = oldColour;
			}
			yield return new WaitForSeconds(goodWaitTime);
		}
		yield return new WaitForSeconds(0.01f);
		if (autoHealcolor)
		{
			HealEntireBossColour(autoHealTime);
		}
	}

	public void changeBossColourTowards(Color newColour, float percentageToIncrement)
	{
		Vector4 vector = Color.white - newColour;
		vector *= percentageToIncrement;
		Color color = head.GetBodyPartSprite().color;
		if (color.r - vector.x < newColour.r)
		{
			color.r = newColour.r;
		}
		else
		{
			color.r -= vector.x;
		}
		if (color.g - vector.y < newColour.g)
		{
			color.g = newColour.g;
		}
		else
		{
			color.g -= vector.y;
		}
		if (color.b - vector.z < newColour.b)
		{
			color.b = newColour.b;
		}
		else
		{
			color.b -= vector.z;
		}
		if (color.a - vector.w < newColour.a)
		{
			color.a = newColour.a;
		}
		else
		{
			color.a -= vector.w;
		}
		head.GetBodyPartSprite().color = color;
	}

	private void HealBossColour(float iDelta)
	{
		if (healColourOnDeath)
		{
			return;
		}
		float num = 0.03f * iDelta;
		if (!(head.GetBodyPartSprite().color == Color.white))
		{
			Color color = head.GetBodyPartSprite().color;
			color.r += num;
			color.g += num;
			color.b += num;
			color.a += num;
			if (color.a > 1f)
			{
				color.a = 1f;
			}
			if (color.r > 1f)
			{
				color.r = 1f;
			}
			if (color.g > 1f)
			{
				color.g = 1f;
			}
			if (color.b > 1f)
			{
				color.b = 1f;
			}
			head.GetBodyPartSprite().color = color;
		}
	}

	public void HealEntireBossColour(float time)
	{
		StopCoroutine("changeEntireBossColourHelper");
		StopCoroutine("changeBossColourHelper");
		changeEntireBossColour(Color.white, time, dontHealColourUntilNextDeath: false);
	}

	private void _MakeBossDizzy(MessageMakeBossDizzy msg)
	{
		DoDizzy();
	}

	private void _MakeBossTalk(MessageMakeBossTalk msg)
	{
		if (isPlayingExpressionAnimatin)
		{
			return;
		}
		if (GameController.instance.MessageOn && (bossID == msg.bossID || (msg.bossID == -1 && bossID == GameController.instance.currentBossRef.bossID)))
		{
			float iDur = msg.expressionDur;
			if (!msg.bossSound.Equals(BossSound.None))
			{
				if (msg.expressionDur == -1f)
				{
					iDur = allBossSounds[(int)msg.bossSound].length;
				}
				PlaySound(msg.bossSound);
			}
			if (msg.hasExpression)
			{
				ShowTextWithExpression(msg.bossExpression, msg.bossText, iDur);
			}
			else
			{
				ShowText(msg.bossText);
			}
		}
		nextActionTimer = NEXT_ACTION_TIME;
	}

	private void _AttackBoss(MessageAttackBoss msg)
	{
		if (bossState != 0 && bossState != BossState.Recovering)
		{
			currentHP -= msg.damgeAmount;
			float num = GameController.instance.CurrentCoinsMultiplier();
			float num2 = msg.coinPerHit * num;
			if (msg.criticalMultiplier > 1f)
			{
				new MessageCreateCoins(num2 * msg.criticalMultiplier, msg.bodyPart.transform.position);
			}
			else
			{
				new MessageAddCash(num2);
			}
			if (GameController.instance.isTestMode)
			{
				MonoBehaviour.print("Current HP: " + currentHP + "  cash: " + num2);
			}
			if (false)
			{
				GameObject original = Resources.Load("Prefabs/MISC/ScoreFontPrefab") as GameObject;
				GameObject gameObject = UnityEngine.Object.Instantiate(original, Vector3.zero, Quaternion.identity) as GameObject;
				GameObject gameObject2 = gameObject.transform.FindChild("ScoreFont").gameObject;
				SpriteText component = gameObject2.GetComponent<SpriteText>();
				tk2dTextMesh component2 = gameObject2.GetComponent<tk2dTextMesh>();
				component.Text = string.Empty + (int)num2;
				component2.text = string.Empty + num2;
				component2.Commit();
				Vector3 position = head.transform.position;
				position.z = -0.54f;
				gameObject2.transform.position = position;
			}
			leftFoot.rigidbody.isKinematic = false;
			rightFoot.rigidbody.isKinematic = false;
			updateWoundSequence(iCanReverse: false);
			nextActionTimer = NEXT_ACTION_TIME;
			hitCount++;
			ApplyWound(msg);
		}
	}

	private void _ChangeBossHair(MessageChangeBossHair msg)
	{
		ApplyHairChange(msg.hairType, msg.sequenceVariable);
	}

	private void ApplyHairChange(int hairtype, int variable)
	{
		MonoBehaviour.print("ApplyHairChange called");
	}

	public void SetHasCrown(bool iHasCrown, float iPushDiamondReward, float iPushCoinReward)
	{
		if (iPushDiamondReward > 0f)
		{
			pushDiamondReward += iPushDiamondReward;
		}
		if (iPushCoinReward > 0f)
		{
			pushCoinReward += iPushCoinReward;
		}
		if (iHasCrown && !hasCrown)
		{
			HealBoss();
			DoRevivePS();
			GHUtility.PlaySound(Sound.soundRevive1);
			crownGO = UnityEngine.Object.Instantiate(Resources.Load("Prefabs/Boss/DiamondCrownPrefab")) as GameObject;
			crownGO.transform.parent = head.transform;
			crownGO.transform.rotation = head.transform.rotation;
			crownGO.transform.localPosition = new Vector3(0f, 0.83f, -0.00999999f);
			StartCoroutine(ShowCrownText());
		}
		else if (!iHasCrown && hasCrown && crownGO != null)
		{
			crownGO.transform.parent = null;
			Vector3 vector = Vector3.up * 20f;
			vector = crownGO.transform.rotation * vector;
			GHUtility.MoveTo(crownGO, vector, 3.5f);
			StartCoroutine(KillCrownGOSoon());
		}
		hasCrown = iHasCrown;
	}

	private IEnumerator ShowCrownText()
	{
		yield return new WaitForSeconds(0.1f);
		ShowText("Crowned Boss is in the house!");
		if (!isPlayingExpressionAnimatin)
		{
			isPlayingExpressionAnimatin = true;
			StopCoroutine("EndEnimationSoon");
			StartCoroutine("EndEnimationSoon");
		}
	}

	private IEnumerator EndEnimationSoon()
	{
		yield return new WaitForSeconds(1f);
		isPlayingExpressionAnimatin = false;
	}

	private IEnumerator KillCrownGOSoon()
	{
		yield return new WaitForSeconds(1f);
		UnityEngine.Object.Destroy(crownGO);
	}

	private void PutBandageOnBoss(BodyPart iBodyPart)
	{
		if (iBodyPart.bodyPartType == BodyPartType.Body)
		{
			if (currentSequence >= 8)
			{
				iBodyPart.ApplyWound(woundSet, WoundType.Bandage, 12f);
			}
		}
		else
		{
			iBodyPart.ApplyWound(woundSet, WoundType.Bandage, 12f);
		}
	}

	private void ApplyWound(MessageAttackBoss msg)
	{
		bool flag = false;
		if (msg.woundType == WoundType.Bruise || msg.woundType == WoundType.Cut || msg.woundType == WoundType.Burn || msg.woundType == WoundType.Swollen || msg.woundType == WoundType.Bandage || msg.woundType == WoundType.Shocked)
		{
			int num = (int)(Random.value * 100f);
			if (msg.weaponType == WeaponType.GasTank)
			{
				head.ApplyWound(woundSet, msg.woundType);
				body.ApplyWound(woundSet, msg.woundType);
				leftHand.ApplyWound(woundSet, msg.woundType);
				rightHand.ApplyWound(woundSet, msg.woundType);
				leftFoot.ApplyWound(woundSet, msg.woundType);
				rightFoot.ApplyWound(woundSet, msg.woundType);
				MonoBehaviour.print("wound gas tank");
				flag = true;
			}
			else if (msg.weaponType == WeaponType.Grenade && num < 40)
			{
				head.ApplyWound(woundSet, msg.woundType);
				body.ApplyWound(woundSet, msg.woundType);
				leftHand.ApplyWound(woundSet, msg.woundType);
				rightHand.ApplyWound(woundSet, msg.woundType);
				leftFoot.ApplyWound(woundSet, msg.woundType);
				rightFoot.ApplyWound(woundSet, msg.woundType);
				MonoBehaviour.print("wound bruise grenade");
				flag = true;
			}
			else if (hitCount > 6)
			{
				head.ApplyWound(woundSet, msg.woundType);
				body.ApplyWound(woundSet, msg.woundType);
				leftHand.ApplyWound(woundSet, msg.woundType);
				rightHand.ApplyWound(woundSet, msg.woundType);
				leftFoot.ApplyWound(woundSet, msg.woundType);
				rightFoot.ApplyWound(woundSet, msg.woundType);
				ResetHitCount();
				flag = true;
			}
			else if (hitCount >= 4 && num < 40)
			{
				head.ApplyWound(woundSet, msg.woundType);
				msg.bodyPart.ApplyWound(woundSet, msg.woundType);
				flag = true;
			}
			else if (hitCount >= 2 && num < 20)
			{
				msg.bodyPart.ApplyWound(woundSet, msg.woundType);
				flag = true;
			}
			else if (num < 7)
			{
				msg.bodyPart.ApplyWound(woundSet, msg.woundType);
				flag = true;
			}
			if ((double)Random.value < 0.7)
			{
				PlayRandomOuch();
			}
		}
		else if (msg.woundType == WoundType.Gross)
		{
			BossSound bossSound = BossSound.None;
			float value = Random.value;
			if (hitCount > 8)
			{
				new MessageCreateCoins(10f);
				MakeBossPuke();
				ResetHitCount();
			}
			else
			{
				PlaySoundWithExpression(BossExpression.Mad, BossSound.None, 0.5f);
			}
		}
		else if (msg.woundType == WoundType.Tickle)
		{
			if (hitCount > 8)
			{
				new MessageCreateCoins(10f);
				PlaySoundWithExpression(BossExpression.Laugh, BossSound.LongLaugh, 1f);
				ResetHitCount();
			}
			else if (Random.value < 0.5f)
			{
				PlaySoundWithExpression(BossExpression.Laugh, BossSound.ShortLaugh0, 0.5f);
			}
			else
			{
				PlaySoundWithExpression(BossExpression.Laugh, BossSound.ShortLaugh1, 0.5f);
			}
		}
		else if (msg.woundType == WoundType.Scared)
		{
			PlayScaredSound();
		}
		else if (msg.woundType == WoundType.None && (double)Random.value < 0.7)
		{
			PlayRandomOuch();
		}
	}

	public int GetNumBodyPartsBeingDragged()
	{
		int num = 0;
		foreach (BodyPart allBodyPart in allBodyParts)
		{
			if (allBodyPart.isBeingDragged())
			{
				num++;
			}
		}
		return num;
	}

	private GameObject GetWoundPrefab(int iWoundSet, WoundType iWoundType, int iWoundLevel, BodyPartType iBodyPartType)
	{
		GameObject gameObject = null;
		return Resources.Load("Prefabs/Random Wounds/Wound_" + iWoundSet + "_" + (int)iWoundType + "_" + iWoundLevel + "_" + (int)iBodyPartType) as GameObject;
	}

	public void MakeBossLaugh(bool iIsShort)
	{
		if (iIsShort)
		{
			PlaySoundWithExpression(BossExpression.Laugh, BossSound.ShortLaugh0, 0.5f);
		}
		else
		{
			PlaySoundWithExpression(BossExpression.Laugh, BossSound.LongLaugh, 1f);
		}
	}

	public void PlayScaredSound()
	{
		PlaySoundWithExpression(BossExpression.Dead, BossSound.Ah, 0.7f);
	}
}
