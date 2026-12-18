using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BossScript : MonoBehaviour
{
	public delegate void HoppingLandedDelegate(BodyPart iBodyPart);

	public delegate void BossDeathDelegate(bool iIsDramaticKill, WeaponID iWeaponID, BodyPart iBodyPart, bool iHadCrown);

	public delegate void BossWokeUpDelegate();

	protected struct ChangeColorParam
	{
		public Color newColor;

		public float changeTime;

		public bool changeEntireBody;

		public float initialWait;

		public ChangeColorParam(Color newColor, float changeTime, bool changeEntireBody, float initialWait)
		{
			this.newColor = newColor;
			this.changeTime = changeTime;
			this.changeEntireBody = changeEntireBody;
			this.initialWait = initialWait;
		}
	}

	private float DEFAULT_MAX_HP = 200f;

	private float MAX_HP = 200f;

	private float DEAD_HP;

	private float BASE_FORCE = 100f;

	private float IDLE_ACTION_DURATION = 1f;

	private const float HEAD_STAND_UP_FORCE = 800f;

	private const float BODY_STAND_UP_FORCE = 450f;

	private bool isOuchInCoolDown;

	private float OUCH_COOL_DOWN_DUR = 0.5f;

	public static float DEFAULT_EXPRESSION_DUR = 8f;

	private float DEFAULT_LIMB_REATTACH_TIME = 7f;

	private const float bossRecoverWaitTime = 25f;

	private const float bossRecoverWaitTimeMin = 15f;

	private const float dramaticKillChance = 0.06f;

	private const float bossDeathAdsWait = 1f;

	private const float bossKillCoins = 8f;

	private const float bossKillDramaticCoins = 15f;

	private const float bossGroanChance = 0.3f;

	private const float bossSayMessageChance = 0.6f;

	private const float bossRandomActionWait = 5f;

	private const float bossDefaultHealRate = 1f;

	private const float bossDeathHealRate = 10f;

	private const float bossFastRecoverPowerUpRate = 60f;

	private const float boosDefaultHP = 200f;

	private const int maxLevelCap = 99;

	public BossExpression startUpExpression;

	private int woundSequenceLength = 12;

	private int currentSequence;

	private int lastUpdatedDieCount;

	private bool canRecover = true;

	private bool someJointBroken;

	private bool isBeingDragged;

	public BodyPartHead head;

	public BodyPart body;

	public BodyPart leftHand;

	public BodyPart rightHand;

	public BodyPart leftFoot;

	public BodyPart rightFoot;

	private BodyPart[] allBodyParts;

	public GameObject[] allBodyPartJoints;

	private BossExpression currentExpression;

	private int expressionLevel;

	private float nextRandomActionWait;

	private float actionTimer;

	public bool isBossDrasticEffect;

	private static bool canBossStand = true;

	public static bool alreadyPlayedIntro;

	private float defaultHealRate = 1f;

	private float currentHealRate = 1f;

	private float damageCount;

	private GameObject bossBubble;

	private AudioClip[] allBossSounds;

	private bool isBubbleInCD;

	private const float SLOW_UPDATE_FREQUENCY = 10f;

	private float SLOW_DELTA;

	public bool hasCrown;

	public float pushDiamondReward;

	public float pushCoinReward;

	private GameObject crownGO;

	public HoppingLandedDelegate hoppingLandedDelegate;

	public int[] decapitatedBody = new int[6];

	private bool limbsSevered;

	private bool[] limbSevered = new bool[5];

	private GameObject[] limbSeveredPSGO = new GameObject[5];

	private GameObject[] limbSeveredPSLimbGO = new GameObject[5];

	public float BodyFatChangeRate = 0.1f;

	public float FatMetaboliseRate = 0.5f;

	public float PercentageFatChangePerHit = 0.01f;

	private Vector3[] bodyPartLocations = new Vector3[5];

	private Quaternion[] bodyPartRotations = new Quaternion[5];

	private int FatHitCount;

	private int currentFatHitCount;

	private bool isFat;

	private int fatHitCountBeyondMax;

	private bool bossPukingBecauseFat;

	private bool canChangeBodySize = true;

	public Vector3 fatBossBodyScale = new Vector3(2f, 1.7f, 1f);

	public Vector3 fatBossFootScale = new Vector3(1.5f, 1f, 1f);

	public Vector3 fatBossHandScale = new Vector3(1f, 1.3f, 1f);

	public Vector3 fatBossHeadScale = new Vector3(1.2f, 1.1f, 1f);

	public float moveFeetApartDistance = 0.001f;

	public float moveHandsApartDistance = 0.001f;

	protected List<GameObject> bossAttachedGOList;

	private List<GameObject> bossBulletHoles = new List<GameObject>();

	protected bool healColourOnDeath;

	private bool newTestRound = true;

	private DateTime startTestTime = DateTime.Now;

	private float testDamageDone;

	private float testCoinEarnt;

	private WeaponID lastAttackedBossWeaponID;

	private BodyPart lastAttackedBossBodyPart;

	protected int stoneBossLevel;

	protected GameObject stoneBossGO;

	public static BossDeathDelegate bossDeathDelegate;

	public static BossWokeUpDelegate bossWokeUpDelegate;

	protected bool changingColor;

	private WeaponID[] killStreak = new WeaponID[5];

	public bool unrealisticSound = true;

	private bool stillElectrifying;

	private bool stillDancing;

	private bool areLimbsFrozen;

	public BossVoiceID bossVoiceID { get; private set; }

	public BossState bossState { get; private set; }

	public Transform headTransform { get; set; }

	public Transform bodyTransform { get; set; }

	public Transform leftHandTransform { get; set; }

	public Transform rightHandTransform { get; set; }

	public Transform leftFootTransform { get; set; }

	public Transform rightFootTransform { get; set; }

	public bool isPlayingAction { get; private set; }

	public float currentHP { get; private set; }

	public GameObject bubblePrefab { get; set; }

	public GameObject psDizzyPrefab { get; set; }

	public GameObject psPukePrefab { get; set; }

	public GameObject psSpawnPrefab { get; set; }

	public GameObject psTearsPrefab { get; set; }

	public GameObject bossBulletHolePrefab { get; set; }

	public GameObject bossElectrifiedHeadPrefab { get; set; }

	public GameObject bossElectrifiedBodyPrefab { get; set; }

	public GameObject bossElectrifiedRightHandPrefab { get; set; }

	public GameObject bossElectrifiedRightFootPrefab { get; set; }

	public GameObject stoneBossPrefab { get; set; }

	public GameObject limbSeveredPS { get; set; }

	public GameObject limbSeveredPSSmall { get; set; }

	public GameObject limbSeveredPSLimb { get; set; }

	public bool isHopping { get; private set; }

	public WeaponID LastAttack { get; private set; }

	private void Awake()
	{
		InitSound();
		headTransform = head.transform;
		bodyTransform = body.transform;
		leftHandTransform = leftHand.transform;
		rightHandTransform = rightHand.transform;
		leftFootTransform = leftFoot.transform;
		rightFootTransform = rightFoot.transform;
		bossAttachedGOList = new List<GameObject>();
	}

	private void Start()
	{
		InitExpressionAndBubble();
		UpdateWoundSequence(iCanReverse: true);
		SLOW_DELTA = 0.1f;
		StartCoroutine(SlowUpdate(SLOW_DELTA));
		lastAttackedBossBodyPart = head;
	}

	private void Update()
	{
		UpdateBossState(Time.deltaTime);
	}

	private IEnumerator SlowUpdate(float iDelta)
	{
		yield return null;
		while (true)
		{
			if (actionTimer > 0f)
			{
				actionTimer -= iDelta;
			}
			if (canRecover)
			{
				HealBoss(iDelta);
				HealBossColour(iDelta);
			}
			yield return new WaitForSeconds(iDelta);
		}
	}

	private void InitExpressionAndBubble()
	{
		SetBossExpression(startUpExpression, iForceExpressionChange: true, 3f);
		bossBubble = UnityEngine.Object.Instantiate(bubblePrefab, Vector3.zero, Quaternion.identity);
		bossBubble.GetComponent<BubbleScript>().SetBossTransform(head.transform);
		bossBubble.GetComponent<BubbleScript>().FadeOutText(0f);
	}

	private void OnDestroy()
	{
		UnityEngine.Object.Destroy(bossBubble);
	}

	public void InitScriptWithHP(float iHP)
	{
		bossState = BossState.Stand;
		nextRandomActionWait = 1f;
		actionTimer = nextRandomActionWait;
		if (GameModel.instance.isNewGame && !alreadyPlayedIntro)
		{
			actionTimer = 60f;
		}
		isPlayingAction = false;
		currentHP = iHP;
		currentHealRate = defaultHealRate;
		allBodyParts = new BodyPart[GHConst.BODY_PART_TYPE_COUNT];
		allBodyParts[0] = head;
		allBodyParts[1] = body;
		allBodyParts[2] = leftHand;
		allBodyParts[3] = rightHand;
		allBodyParts[4] = leftFoot;
		allBodyParts[5] = rightFoot;
		if (iHP <= 0f)
		{
			KillBossNoReward();
			return;
		}
		StopCoroutine("SayRandomBossTextStartUpSoon");
		StartCoroutine("SayRandomBossTextStartUpSoon");
	}

	private IEnumerator SayRandomBossTextStartUpSoon()
	{
		yield return new WaitForSeconds(0.5f);
		SayRandomBossTextStartUp();
	}

	protected void SetBossBackToOriginalPosition()
	{
	}

	protected void UpdateBossState(float iDelta)
	{
		if (bossState == BossState.Recovering)
		{
			if (currentHP >= MAX_HP)
			{
				WakeUpBoss(iIsRevived: false);
			}
		}
		else if (currentHP <= DEAD_HP)
		{
			if (bossState != 0)
			{
				KillBoss();
			}
		}
		else if (!isBeingDragged)
		{
			PlayStandUpAction(iDelta);
			if (actionTimer <= 0f)
			{
				PlayNextRandomAction();
			}
		}
		else
		{
			actionTimer = nextRandomActionWait;
		}
	}

	public bool IsBeingDragged()
	{
		return isBeingDragged;
	}

	public void SetBeingDragged(bool iIsBeingDragged)
	{
		isBeingDragged = iIsBeingDragged;
	}

	public void LockBoss(bool fixBodyPartRotationPosition)
	{
		isBossDrasticEffect = true;
		if (fixBodyPartRotationPosition)
		{
			head.transform.rotation = Quaternion.identity;
			body.transform.rotation = Quaternion.identity;
			body.transform.localPosition = Vector3.zero;
			head.transform.localPosition = new Vector3(0f, 0.3242876f, head.transform.localPosition.z);
			rightFoot.transform.localPosition = new Vector3(0.075f, -0.13f, rightFoot.transform.localPosition.z);
			leftFoot.transform.localPosition = new Vector3(-0.075f, -0.13f, leftFoot.transform.localPosition.z);
			rightHand.transform.localPosition = new Vector3(0.177f, 0.101f, rightHand.transform.localPosition.z);
			leftHand.transform.localPosition = new Vector3(-0.177f, 0.101f, leftHand.transform.localPosition.z);
			rightFoot.transform.rotation = Quaternion.identity;
			leftFoot.transform.rotation = Quaternion.identity;
			rightHand.transform.rotation = Quaternion.identity;
			leftHand.transform.rotation = Quaternion.identity;
		}
		Rigidbody[] componentsInChildren = base.gameObject.GetComponentsInChildren<Rigidbody>();
		Rigidbody[] array = componentsInChildren;
		foreach (Rigidbody rigidbody in array)
		{
			rigidbody.isKinematic = true;
		}
	}

	public void UnlockBoss()
	{
		Rigidbody[] componentsInChildren = base.gameObject.GetComponentsInChildren<Rigidbody>();
		Rigidbody[] array = componentsInChildren;
		foreach (Rigidbody rigidbody in array)
		{
			rigidbody.isKinematic = false;
		}
		isBossDrasticEffect = false;
	}

	public void SetCollidersTrigger(bool flag)
	{
		if (head != null && head.gameObject.GetComponent<Collider>() != null)
		{
			head.gameObject.GetComponent<Collider>().isTrigger = flag;
		}
		if (body != null && body.gameObject.GetComponent<Collider>() != null)
		{
			body.gameObject.GetComponent<Collider>().isTrigger = flag;
		}
		if (rightFoot != null && rightFoot.gameObject.GetComponent<Collider>() != null)
		{
			rightFoot.gameObject.GetComponent<Collider>().isTrigger = flag;
		}
		if (leftFoot != null && leftFoot.gameObject.GetComponent<Collider>() != null)
		{
			leftFoot.gameObject.GetComponent<Collider>().isTrigger = flag;
		}
		if (rightHand != null && rightHand.gameObject.GetComponent<Collider>() != null)
		{
			rightHand.gameObject.GetComponent<Collider>().isTrigger = flag;
		}
		if (leftHand != null && leftHand.gameObject.GetComponent<Collider>() != null)
		{
			leftHand.gameObject.GetComponent<Collider>().isTrigger = flag;
		}
	}

	public void changeBossColour(Color newColour, float changeTime)
	{
		StartCoroutine(changeBossColourHelper(newColour, changeTime));
	}

	public void changeBossColour(Color newColour, float changeTime, bool dontHealColourUntilNextDeath)
	{
		healColourOnDeath = dontHealColourUntilNextDeath;
		StartCoroutine(changeBossColourHelper(newColour, changeTime));
	}

	public void changeEntireBossColour(Color newColour, float changeTime, bool dontHealColourUntilNextDeath)
	{
		healColourOnDeath = dontHealColourUntilNextDeath;
		StartCoroutine(changeEntireBossColourHelper(newColour, changeTime, autoHealcolor: false, 0f));
	}

	public void changeEntireBossColour(Color newColour, float changeTime, bool dontHealColourUntilNextDeath, bool autoHealColor, float autoHealTime)
	{
		healColourOnDeath = dontHealColourUntilNextDeath;
		StartCoroutine(changeEntireBossColourHelper(newColour, changeTime, autoHealColor, autoHealTime));
	}

	protected IEnumerator changeBossColourHelper(Color newColour, float changeTime)
	{
		float goodWaitTime = 0.05f;
		int changeIterations = (int)(changeTime / goodWaitTime);
		Vector4 colourDifference = head.GetBodyPartColour() - newColour;
		colourDifference *= 1f / (float)changeIterations;
		for (int i = 0; i < changeIterations; i++)
		{
			Color oldColour = head.GetBodyPartColour();
			oldColour.r -= colourDifference.x;
			oldColour.g -= colourDifference.y;
			oldColour.b -= colourDifference.z;
			oldColour.a -= colourDifference.w;
			head.SetBodyPartColour(oldColour);
			yield return new WaitForSeconds(goodWaitTime);
		}
	}

	protected IEnumerator changeEntireBossColourHelper(Color newColour, float changeTime, bool autoHealcolor, float autoHealTime)
	{
		float goodWaitTime = 0.05f;
		int changeIterations = (int)(changeTime / goodWaitTime);
		BodyPart[] allSprites = new BodyPart[6] { head, body, leftFoot, rightFoot, leftHand, rightHand };
		Vector4[] colourDifference = new Vector4[allSprites.Length];
		for (int j = 0; j < allSprites.Length; j++)
		{
			ref Vector4 reference = ref colourDifference[j];
			reference = allSprites[j].GetBodyPartColour() - newColour;
			colourDifference[j] *= 1f / (float)changeIterations;
		}
		for (int i = 0; i < changeIterations; i++)
		{
			for (int k = 0; k < allSprites.Length; k++)
			{
				Color bodyPartColour = allSprites[k].GetBodyPartColour();
				bodyPartColour.r -= colourDifference[k].x;
				bodyPartColour.g -= colourDifference[k].y;
				bodyPartColour.b -= colourDifference[k].z;
				bodyPartColour.a -= colourDifference[k].w;
				allSprites[k].SetBodyPartColour(bodyPartColour);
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
		Color bodyPartColour = head.GetBodyPartColour();
		if (bodyPartColour.r - vector.x < newColour.r)
		{
			bodyPartColour.r = newColour.r;
		}
		else
		{
			bodyPartColour.r -= vector.x;
		}
		if (bodyPartColour.g - vector.y < newColour.g)
		{
			bodyPartColour.g = newColour.g;
		}
		else
		{
			bodyPartColour.g -= vector.y;
		}
		if (bodyPartColour.b - vector.z < newColour.b)
		{
			bodyPartColour.b = newColour.b;
		}
		else
		{
			bodyPartColour.b -= vector.z;
		}
		if (bodyPartColour.a - vector.w < newColour.a)
		{
			bodyPartColour.a = newColour.a;
		}
		else
		{
			bodyPartColour.a -= vector.w;
		}
		head.SetBodyPartColour(bodyPartColour);
	}

	private void HealBossColour(float iDelta)
	{
		if (healColourOnDeath)
		{
			return;
		}
		float num = 0.03f * iDelta;
		BodyPart[] array = new BodyPart[6] { head, body, leftFoot, rightFoot, leftHand, rightHand };
		for (int i = 0; i < array.Length; i++)
		{
			if (!(array[i].GetBodyPartColour() == Color.white))
			{
				Color bodyPartColour = array[i].GetBodyPartColour();
				bodyPartColour.r += num;
				bodyPartColour.g += num;
				bodyPartColour.b += num;
				bodyPartColour.a += num;
				if (bodyPartColour.a > 1f)
				{
					bodyPartColour.a = 1f;
				}
				if (bodyPartColour.r > 1f)
				{
					bodyPartColour.r = 1f;
				}
				if (bodyPartColour.g > 1f)
				{
					bodyPartColour.g = 1f;
				}
				if (bodyPartColour.b > 1f)
				{
					bodyPartColour.b = 1f;
				}
				array[i].SetBodyPartColour(bodyPartColour);
			}
		}
	}

	public void HealEntireBossColour(float time)
	{
		StopCoroutine("changeEntireBossColourHelper");
		StopCoroutine("changeBossColourHelper");
		changeEntireBossColour(Color.white, time, dontHealColourUntilNextDeath: false);
	}

	public void ChangeBossColour_New(Color newColor, float changeTime = 0f, float duration = 3f, bool noAutoHeal = false, bool changeEntireBody = false)
	{
		if (changingColor)
		{
			StopCoroutine("ChangeBossColourHelper_New");
		}
		StartCoroutine("ChangeBossColourHelper_New", new ChangeColorParam(newColor, changeTime, changeEntireBody, 0f));
		if (!noAutoHeal)
		{
			StartCoroutine("ChangeBossColourHelper_New", new ChangeColorParam(Color.white, changeTime, changeEntireBody, changeTime + duration));
		}
	}

	protected IEnumerator ChangeBossColourHelper_New(ChangeColorParam param)
	{
		yield return new WaitForSeconds(param.initialWait);
		changingColor = true;
		float interval = 0.05f;
		int changeIterations = Mathf.FloorToInt(param.changeTime / interval);
		int bodyPartToChange = ((!param.changeEntireBody) ? 1 : 6);
		Color oldColor = allBodyParts[0].GetBodyPartColour();
		for (int i = 0; i < changeIterations; i++)
		{
			Color currentColor = Color.Lerp(oldColor, param.newColor, (float)i / (float)changeIterations);
			for (int j = 0; j < bodyPartToChange; j++)
			{
				allBodyParts[j].SetBodyPartColour(currentColor);
			}
			yield return new WaitForSeconds(interval);
		}
		for (int k = 0; k < bodyPartToChange; k++)
		{
			allBodyParts[k].SetBodyPartColour(param.newColor);
		}
		if (param.newColor == Color.white)
		{
			changingColor = false;
		}
	}

	public void MakeBossKinematic(bool iIsKinematic)
	{
		head.GetComponent<Rigidbody>().isKinematic = iIsKinematic;
		body.GetComponent<Rigidbody>().isKinematic = iIsKinematic;
		leftFoot.GetComponent<Rigidbody>().isKinematic = iIsKinematic;
		rightFoot.GetComponent<Rigidbody>().isKinematic = iIsKinematic;
		leftHand.GetComponent<Rigidbody>().isKinematic = iIsKinematic;
		rightHand.GetComponent<Rigidbody>().isKinematic = iIsKinematic;
	}

	public void MoveBossTo(Vector3 pos)
	{
		head.transform.position = pos + (head.transform.position - body.transform.position);
		leftHand.transform.position = pos + (leftHand.transform.position - body.transform.position);
		rightHand.transform.position = pos + (rightHand.transform.position - body.transform.position);
		leftFoot.transform.position = pos + (leftFoot.transform.position - body.transform.position);
		rightFoot.transform.position = pos + (rightFoot.transform.position - body.transform.position);
		body.transform.position = pos;
	}

	public void SetBossVelocityTo(Vector3 vel)
	{
		head.GetComponent<Rigidbody>().velocity = vel;
		body.GetComponent<Rigidbody>().velocity = vel;
		rightFoot.GetComponent<Rigidbody>().velocity = vel;
		rightHand.GetComponent<Rigidbody>().velocity = vel;
		leftFoot.GetComponent<Rigidbody>().velocity = vel;
		leftHand.GetComponent<Rigidbody>().velocity = vel;
	}

	public void RescaleBoss(float newScale)
	{
		Vector3 position = body.transform.position;
		UnityEngine.Object.Destroy(body.transform.Find("headJoint").GetComponent<FixedJoint>());
		UnityEngine.Object.Destroy(body.transform.Find("leftHandJoint").GetComponent<FixedJoint>());
		UnityEngine.Object.Destroy(body.transform.Find("rightHandJoint").GetComponent<FixedJoint>());
		UnityEngine.Object.Destroy(body.transform.Find("leftFootJoint").GetComponent<FixedJoint>());
		UnityEngine.Object.Destroy(body.transform.Find("rightFootJoint").GetComponent<FixedJoint>());
		leftHand.GetComponent<ConfigurableJoint>().connectedBody = null;
		rightHand.GetComponent<ConfigurableJoint>().connectedBody = null;
		head.GetComponent<ConfigurableJoint>().connectedBody = null;
		leftFoot.GetComponent<ConfigurableJoint>().connectedBody = null;
		rightFoot.GetComponent<ConfigurableJoint>().connectedBody = null;
		base.transform.localScale = Vector3.one;
		head.transform.position = head.originalPosition;
		body.transform.position = body.originalPosition;
		leftHand.transform.position = leftHand.originalPosition;
		rightHand.transform.position = rightHand.originalPosition;
		leftFoot.transform.position = leftFoot.originalPosition;
		rightFoot.transform.position = rightFoot.originalPosition;
		head.transform.rotation = head.originalRotation;
		body.transform.rotation = body.originalRotation;
		leftHand.transform.rotation = leftHand.originalRotation;
		rightHand.transform.rotation = rightHand.originalRotation;
		leftFoot.transform.rotation = leftFoot.originalRotation;
		rightFoot.transform.rotation = rightFoot.originalRotation;
		base.transform.localScale = new Vector3(newScale, newScale, newScale);
		body.transform.Find("headJoint").gameObject.AddComponent<FixedJoint>().connectedBody = body.GetComponent<Rigidbody>();
		body.transform.Find("leftHandJoint").gameObject.AddComponent<FixedJoint>().connectedBody = body.GetComponent<Rigidbody>();
		body.transform.Find("rightHandJoint").gameObject.AddComponent<FixedJoint>().connectedBody = body.GetComponent<Rigidbody>();
		body.transform.Find("leftFootJoint").gameObject.AddComponent<FixedJoint>().connectedBody = body.GetComponent<Rigidbody>();
		body.transform.Find("rightFootJoint").gameObject.AddComponent<FixedJoint>().connectedBody = body.GetComponent<Rigidbody>();
		leftHand.GetComponent<ConfigurableJoint>().connectedBody = body.transform.Find("leftHandJoint").GetComponent<Rigidbody>();
		rightHand.GetComponent<ConfigurableJoint>().connectedBody = body.transform.Find("rightHandJoint").GetComponent<Rigidbody>();
		head.GetComponent<ConfigurableJoint>().connectedBody = body.transform.Find("headJoint").GetComponent<Rigidbody>();
		leftFoot.GetComponent<ConfigurableJoint>().connectedBody = body.transform.Find("leftFootJoint").GetComponent<Rigidbody>();
		rightFoot.GetComponent<ConfigurableJoint>().connectedBody = body.transform.Find("rightFootJoint").GetComponent<Rigidbody>();
		head.transform.position = new Vector3(position.x, position.y, head.transform.position.z);
		body.transform.position = new Vector3(position.x, position.y, body.transform.position.z);
		leftHand.transform.position = new Vector3(position.x, position.y, leftHand.transform.position.z);
		rightHand.transform.position = new Vector3(position.x, position.y, rightHand.transform.position.z);
		leftFoot.transform.position = new Vector3(position.x, position.y, leftFoot.transform.position.z);
		rightFoot.transform.position = new Vector3(position.x, position.y, rightFoot.transform.position.z);
	}

	public static void SetBossStandable(bool canStand)
	{
		canBossStand = canStand;
	}

	public void AttachToBoss(GameObject gameObject, GameObject bodyPart)
	{
		if (gameObject != null && bodyPart != null)
		{
			if (bodyPart.tag == GHConst.TAG_BODY_PART)
			{
				bossAttachedGOList.Add(gameObject);
				gameObject.transform.parent = bodyPart.transform;
			}
			else
			{
				Debug.LogWarning("Tried to attach an object to a non-body part");
			}
		}
	}

	public void DetachFromBoss(GameObject gameObject)
	{
		if (gameObject != null)
		{
			bossAttachedGOList.Remove(gameObject);
			gameObject.transform.parent = null;
		}
	}

	public void DestroyAllAttachmentsToBoss()
	{
		for (int num = bossAttachedGOList.Count - 1; num >= 0; num--)
		{
			UnityEngine.Object.Destroy(bossAttachedGOList[num]);
		}
		bossAttachedGOList.Clear();
	}

	public void AttackBoss(float iDamageAmount, float iCoinPerHit, WoundID iWoundID, WeaponID iWeaponID, BodyPart iBodyPart, float iDropCoinsOnGround)
	{
		AttackBoss(iDamageAmount, iCoinPerHit, iWoundID, iWeaponID, iBodyPart, iDropCoinsOnGround, iCanSetExpression: true);
	}

	public void AttackBoss(float iDamageAmount, float iCoinPerHit, WoundID iWoundID, WeaponID iWeaponID, BodyPart iBodyPart, bool iCanSetExpression)
	{
		AttackBoss(iDamageAmount, iCoinPerHit, iWoundID, iWeaponID, iBodyPart, 0f, iCanSetExpression);
	}

	public void AttackBoss(float iDamageAmount, float iCoinPerHit, WoundID iWoundID, WeaponID iWeaponID, BodyPart iBodyPart, float iDropCoinsOnGround, bool iCanSetExpression)
	{
		float weaponMultitouchNerfAmount = PlayScene.instance.GetWeaponMultitouchNerfAmount();
		if (bossState == BossState.Dead)
		{
		}
		if (bossState == BossState.Dead || bossState == BossState.Recovering)
		{
			return;
		}
		if (iWeaponID != 0 && iWeaponID != WeaponID.StageWeapon)
		{
			lastAttackedBossBodyPart = iBodyPart;
			lastAttackedBossWeaponID = iWeaponID;
		}
		if (iWeaponID != 0 && iWeaponID != WeaponID.StageWeapon)
		{
			LastAttack = iWeaponID;
		}
		if (GameModel.instance.playerModel.playerInfo.IsLowHealingRate())
		{
			currentHP -= iDamageAmount * 0.8f * weaponMultitouchNerfAmount;
		}
		else
		{
			currentHP -= iDamageAmount * weaponMultitouchNerfAmount;
		}
		GameModel.instance.AddCoinsViaWeapon(iCoinPerHit * weaponMultitouchNerfAmount);
		PlayScene.instance.DropCoinsOnGround(iDropCoinsOnGround);
		UpdateWoundSequence(iCanReverse: false);
		actionTimer = nextRandomActionWait;
		damageCount += iDamageAmount * weaponMultitouchNerfAmount;
		ApplyWound(iDamageAmount * weaponMultitouchNerfAmount, iWoundID, iWeaponID, iBodyPart, iCanSetExpression);
		if (GameModel.isTestMode)
		{
			if (newTestRound)
			{
				StartRecording();
			}
			testCoinEarnt += iCoinPerHit;
			testDamageDone += iDamageAmount;
		}
	}

	public void AttackBoss(float iDamageAmount, float iCoinPerHit, WoundID iWoundID, WeaponID iWeaponID, BodyPart iBodyPart)
	{
		AttackBoss(iDamageAmount, iCoinPerHit, iWoundID, iWeaponID, iBodyPart, 0f);
	}

	public bool IsBossDead()
	{
		return bossState == BossState.Dead || bossState == BossState.Recovering;
	}

	public void WakeUpBoss(bool iIsRevived)
	{
		canRecover = true;
		if (limbsSevered)
		{
			AttachBossLimbs();
		}
		if (UnityEngine.Random.value < 0.2f)
		{
			if (iIsRevived)
			{
				ShowText(GetBossTextString(BossTextID.WakeUp));
			}
			else
			{
				ShowText(GetBossTextString(BossTextID.Revived));
			}
		}
		currentSequence = 0;
		if (someJointBroken)
		{
			PlayScene.instance.SwitchBoss(body.transform.position);
			PlayScene.instance.SpawnBoss(body.transform.position);
		}
		else
		{
			SetBossExpression(BossExpression.Normal, iForceExpressionChange: true);
			bossState = BossState.Stand;
			MakeLimbsLoose(iLoose: false);
			UpdateWoundSequence(iCanReverse: true);
			BodyPart[] array = allBodyParts;
			foreach (BodyPart bodyPart in array)
			{
				bodyPart.RemoveAllWounds();
			}
		}
		PlayWakeUpJumpAction();
		if (bossWokeUpDelegate != null)
		{
			bossWokeUpDelegate();
		}
		UpdateHealRate();
		HUD.instance.HideAndIgnoreFreeCoinButton();
	}

	public static float GetWakeUpTime(int iLevel)
	{
		float num = 15f;
		float num2 = 25f;
		float num3 = 0.5f;
		int num4 = 10;
		float num5 = num;
		num5 += (float)(iLevel - num4) * num3;
		if (num5 < num)
		{
			num5 = num;
		}
		else if (num5 > num2)
		{
			num5 = num2;
		}
		return num5;
	}

	private float GetCurrentWakeUpTime()
	{
		return GetWakeUpTime(GameModel.instance.playerModel.playerInfo.GetLevel());
	}

	public void KillBoss()
	{
		KillBoss(iPrintWeaponBalanceStatsIfTestMode: true);
	}

	public void SetToDead()
	{
		currentHP = 0f;
		bossState = BossState.Dead;
		StartCoroutine(SetInitExpressionEnum());
		canRecover = false;
		StopCoroutine("StartRecoveringSoon");
		StartCoroutine("StartRecoveringSoon");
		MakeLimbsLoose(iLoose: true);
		if (healColourOnDeath)
		{
			HealEntireBossColour(1.2f);
		}
		UpdateHealRate();
	}

	private IEnumerator SetInitExpressionEnum()
	{
		yield return new WaitForSeconds(0.1f);
		SetBossExpression(BossExpression.Dead, iForceExpressionChange: true, -1f);
		yield return new WaitForSeconds(1f);
		PlayScene.instance.setInitExpression = true;
	}

	public void KillBossNoReward()
	{
		SetBossExpression(BossExpression.Dead, iForceExpressionChange: true);
		SetBossExpression(BossExpression.Dead);
		bossState = BossState.Dead;
		canRecover = false;
		StopCoroutine("StartRecoveringSoon");
		StartCoroutine("StartRecoveringSoon");
		MakeLimbsLoose(iLoose: true);
	}

	public void KillBoss(bool iPrintWeaponBalanceStatsIfTestMode)
	{
		ObjectiveModel.instance.AddToObjective(ObjectiveID.ObjBossKill1, 1);
		ObjectiveModel.instance.AddToBossKillObjectives();
		ObjectiveModel.instance.AddToWeaponKillObjective(PlayScene.instance.GetCurrentWeaponID(), 1);
		if (hasCrown)
		{
			ObjectiveModel.instance.AddToCrownObjectives(ObjectiveID.ObjCrownBoss1);
			ObjectiveModel.instance.AddToCrownObjectives(ObjectiveID.ObjCrownBoss2);
			ObjectiveModel.instance.AddToCrownObjectives(ObjectiveID.ObjCrownBoss3);
			ObjectiveModel.instance.AddToCrownObjectives(ObjectiveID.ObjCrownBoss4);
			ObjectiveModel.instance.AddToCrownObjectives(ObjectiveID.ObjCrownBoss5);
		}
		currentHP = 0f;
		bool iIsDramaticKill = false;
		if (UnityEngine.Random.value < 0.06f && GameModel.instance.playerModel.playerInfo.GetLevel() > GHConst.LEVEL_TO_UNLOCK_UNIQUE_WEAPONS)
		{
			iIsDramaticKill = true;
			PlayScene.instance.mainCameraScript.SetBoarderImage("whiteBorder");
			DoDramaticKill();
			if (!hasCrown)
			{
				PlayScene.instance.DropCoinsOnGround(15f);
			}
		}
		else
		{
			if (UnityEngine.Random.value < 0.3f)
			{
				PlaySound(BossSound.DieAww1);
			}
			SetBossExpression(BossExpression.Dead, iForceExpressionChange: true);
			if (UnityEngine.Random.value < 0.5f)
			{
				if (UnityEngine.Random.value < 0.5f)
				{
					ShowText(GetBossTextString(BossTextID.DeadComment));
				}
				else
				{
					ShowText(GetBossTextString(BossTextID.MadComment));
				}
			}
		}
		bool iHadCrown = false;
		if (hasCrown)
		{
			iHadCrown = true;
			if (pushDiamondReward > 0f)
			{
				GameModel.instance.AddDiamonds(pushDiamondReward, GameModel.instance.serverVars.defaultDiamondsOnGround, IncomeType.Crown);
			}
			if (pushCoinReward > 0f)
			{
				GameModel.instance.AddCoins(pushCoinReward, GameModel.instance.serverVars.defaultCoinsOnGround, IncomeType.Crown);
			}
			RemoveCrownFromBoss();
		}
		else if (GameModel.instance.playerModel.playerInfo.GetLevel() > GHConst.LEVEL_TO_UNLOCK_UNIQUE_WEAPONS)
		{
			float value = UnityEngine.Random.value;
			if (value < GameModel.instance.weaponModel.GetCurrentBossWeaponDropChance())
			{
				PlayScene.instance.DropRandomWeaponPart(1);
			}
		}
		GameModel.instance.AddXP(25f);
		SetBossExpression(BossExpression.Dead);
		bossState = BossState.Dead;
		canRecover = false;
		StopCoroutine("StartRecoveringSoon");
		StartCoroutine("StartRecoveringSoon");
		MakeLimbsLoose(iLoose: true);
		if (bossDeathDelegate != null)
		{
			bossDeathDelegate(iIsDramaticKill, lastAttackedBossWeaponID, lastAttackedBossBodyPart, iHadCrown);
		}
		HUD.instance.narrator.DoReviveTutorial();
		if (healColourOnDeath)
		{
			HealEntireBossColour(1.2f);
		}
		UpdateHealRate();
		if (GameModel.isWeaponBalanceMode)
		{
			if (iPrintWeaponBalanceStatsIfTestMode)
			{
				PrintTestRecords();
			}
			else
			{
				newTestRound = true;
			}
		}
	}

	protected IEnumerator StartRecoveringSoon()
	{
		yield return new WaitForSeconds(GetCurrentWakeUpTime());
		if (bossState == BossState.Dead)
		{
			bossState = BossState.Recovering;
			currentHP = MAX_HP;
		}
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
			leftHand.GetComponent<Collider>().enabled = !iLoose;
			rightHand.GetComponent<Collider>().enabled = !iLoose;
			rightHand.GetComponent<ConfigurableJoint>().angularZLimit = angularZLimit;
		}
	}

	public void SetBossHeathTo(float iHP)
	{
		currentHP = iHP;
	}

	private void HealBoss(float iDelta)
	{
		if (currentHP < MAX_HP)
		{
			currentHP += currentHealRate * iDelta;
		}
		else
		{
			currentHP = MAX_HP;
		}
	}

	public void UpdateHealRate()
	{
		float num = defaultHealRate;
		if (GameModel.instance.playerModel.playerInfo.IsLowHealingRate())
		{
			num = 1f;
		}
		currentHealRate = num;
	}

	private void HealBoss()
	{
		currentHP = MAX_HP;
	}

	public void ReviveBoss()
	{
		HealBoss();
		WakeUpBoss(iIsRevived: true);
		PlayReviveAction();
	}

	public void ApplyWound(float iDamageAmount, WoundID iWoundID, WeaponID iWeaponID, BodyPart iBodyPart, bool iCanSetExpression)
	{
		ApplyWound(iDamageAmount, iWoundID, iWeaponID, iBodyPart, iCanSetExpression, iDoRecursive: true);
	}

	public void ApplyWound(float iDamageAmount, WoundID iWoundID, WeaponID iWeaponID, BodyPart iBodyPart, bool iCanSetExpression, bool iDoRecursive)
	{
		bool flag = false;
		float num = 0.5f;
		switch (iWoundID)
		{
		case WoundID.Bruise:
		case WoundID.Cut:
		case WoundID.Burn:
		case WoundID.Swollen:
		case WoundID.Shocked:
		case WoundID.Freeze:
			if (iBodyPart != null && damageCount > 40f)
			{
				damageCount = 0f;
				if (decapitatedBody[(int)iBodyPart.bodyPartType] != 1)
				{
					iBodyPart.ApplyWound(iWoundID);
				}
				if (decapitatedBody[(int)iBodyPart.bodyPartType] != 1)
				{
					flag = true;
				}
				if (iDoRecursive)
				{
					if (iBodyPart.bodyPartType != 0 && UnityEngine.Random.value <= num)
					{
						if (decapitatedBody[(int)head.bodyPartType] != 1)
						{
							head.ApplyWound(iWoundID);
						}
						if (decapitatedBody[(int)head.bodyPartType] != 1)
						{
							flag = true;
						}
					}
					if (iBodyPart.bodyPartType != BodyPartType.RightFoot && UnityEngine.Random.value <= num)
					{
						if (decapitatedBody[(int)rightFoot.bodyPartType] != 1)
						{
							rightFoot.ApplyWound(iWoundID);
						}
						if (decapitatedBody[(int)rightFoot.bodyPartType] != 1)
						{
							flag = true;
						}
					}
					if (iBodyPart.bodyPartType != BodyPartType.RightHand && UnityEngine.Random.value <= num)
					{
						if (decapitatedBody[(int)rightHand.bodyPartType] != 1)
						{
							rightHand.ApplyWound(iWoundID);
						}
						if (decapitatedBody[(int)rightHand.bodyPartType] != 1)
						{
							flag = true;
						}
					}
					if (iBodyPart.bodyPartType != BodyPartType.LeftFoot && UnityEngine.Random.value <= num)
					{
						if (decapitatedBody[(int)leftFoot.bodyPartType] != 1)
						{
							leftFoot.ApplyWound(iWoundID);
						}
						if (decapitatedBody[(int)rightHand.bodyPartType] != 1)
						{
							flag = true;
						}
					}
					if (iBodyPart.bodyPartType != BodyPartType.LeftHand && UnityEngine.Random.value <= num)
					{
						if (decapitatedBody[(int)leftHand.bodyPartType] != 1)
						{
							leftHand.ApplyWound(iWoundID);
						}
						if (decapitatedBody[(int)leftHand.bodyPartType] != 1)
						{
							flag = true;
						}
					}
					if (iBodyPart.bodyPartType != BodyPartType.Body && UnityEngine.Random.value <= num)
					{
						if (decapitatedBody[(int)body.bodyPartType] != 1)
						{
							body.ApplyWound(iWoundID);
						}
						if (decapitatedBody[(int)body.bodyPartType] != 1)
						{
							flag = true;
						}
					}
				}
			}
			if ((double)UnityEngine.Random.value < 0.7)
			{
				PlayRandomOuch(iCanSetExpression);
			}
			break;
		case WoundID.NoWound:
			if ((double)UnityEngine.Random.value < 0.7)
			{
				PlayRandomOuch();
			}
			break;
		case WoundID.Stone:
			if (stoneBossGO == null)
			{
				stoneBossLevel = 0;
			}
			if (stoneBossPrefab != null && damageCount > 50f)
			{
				damageCount = 0f;
				if (stoneBossLevel == 0)
				{
					StartCoroutine(StoneBossLevelUp());
					leftFoot.GetComponent<ConfigurableJoint>().angularZMotion = ConfigurableJointMotion.Locked;
					rightFoot.GetComponent<ConfigurableJoint>().angularZMotion = ConfigurableJointMotion.Locked;
				}
				else if (stoneBossLevel == 1 && stoneBossGO != null)
				{
					StartCoroutine(StoneBossLevelUp());
					leftHand.GetComponent<ConfigurableJoint>().angularZMotion = ConfigurableJointMotion.Locked;
					rightHand.GetComponent<ConfigurableJoint>().angularZMotion = ConfigurableJointMotion.Locked;
				}
				else if (stoneBossLevel == 2 && stoneBossGO != null)
				{
					StartCoroutine(StoneBossLevelUp());
					head.GetComponent<ConfigurableJoint>().angularZMotion = ConfigurableJointMotion.Locked;
				}
			}
			if (stoneBossLevel <= 2 && UnityEngine.Random.value < 0.5f)
			{
				PlayRandomOuch();
			}
			break;
		}
	}

	protected IEnumerator StoneBossLevelUp()
	{
		GameObject tempStoneBossGO = UnityEngine.Object.Instantiate(stoneBossPrefab, body.transform.position, Quaternion.identity);
		if (tempStoneBossGO != null)
		{
			tempStoneBossGO.GetComponent<tk2dSprite>().spriteId = tempStoneBossGO.GetComponent<tk2dSprite>().GetSpriteIdByName("Wound_Stone_" + stoneBossLevel);
			tempStoneBossGO.transform.parent = body.transform;
			tempStoneBossGO.transform.localPosition = new Vector3(0f, 0f, -0.1f);
			tempStoneBossGO.transform.localRotation = Quaternion.identity;
			tempStoneBossGO.GetComponent<tk2dSprite>().color = new Color(1f, 1f, 1f, 0f);
			GHTool.FadeTo(tempStoneBossGO, 1f, 1f);
		}
		yield return new WaitForSeconds(1f);
		if (stoneBossGO != null)
		{
			UnityEngine.Object.Destroy(stoneBossGO);
		}
		stoneBossGO = tempStoneBossGO;
		stoneBossLevel++;
	}

	public void ResetHitCount()
	{
		damageCount = 0f;
	}

	protected void DoDramaticKill()
	{
		StartCoroutine(DoDramaticKillEnum());
	}

	protected IEnumerator DoDramaticKillEnum()
	{
		SoundManager.instance.PlaySound(SoundEnum.soundDramaticKill, base.transform.position, GameModel.bossVoiceVolume);
		PlayScene.instance.AlterTime(0.3f, 5f);
		PlayScene.instance.mainCameraScript.ZoomToTransform(0.5f, 1f, headTransform);
		yield return new WaitForSeconds(0.005f);
		body.GetComponent<Rigidbody>().AddForce(new Vector3((UnityEngine.Random.value - 0.5f) * 12000f, 24000f, 0f));
	}

	private IEnumerator SetOuchCoolDown(float iCoolDownDur)
	{
		yield return new WaitForSeconds(iCoolDownDur);
		isOuchInCoolDown = false;
	}

	private void PlayRandomOuch()
	{
		PlayRandomOuch(iCanSetExpression: true);
	}

	private void PlayRandomOuch(bool iCanSetExpression)
	{
		if (!isOuchInCoolDown)
		{
			isOuchInCoolDown = true;
			StartCoroutine(SetOuchCoolDown(OUCH_COOL_DOWN_DUR));
			float value = UnityEngine.Random.value;
			BossSound bossSound = (((double)value < 0.3) ? BossSound.Ouch0 : (((double)value < 0.6) ? BossSound.Ouch1 : ((!((double)value < 0.9)) ? BossSound.Ouch3 : BossSound.Ouch2)));
			if (iCanSetExpression)
			{
				SetBossExpressionWithSound(BossExpression.Ouch, bossSound);
			}
			else
			{
				PlaySound(bossSound);
			}
		}
	}

	protected void UpdateWoundSequence(bool iCanReverse)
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
		if (currentSequence <= num5 || iCanReverse)
		{
			currentSequence = num5;
			BodyPart[] array = allBodyParts;
			foreach (BodyPart bodyPart in array)
			{
				bodyPart.SetWoundSequence(currentSequence);
			}
		}
	}

	public void DestroyBoss()
	{
		UnityEngine.Object.Destroy(base.gameObject);
	}

	public string GetBossTextString(BossTextID iBossText)
	{
		return GameModel.instance.bossModel.GetRandomBossText(iBossText);
	}

	public void SayRandomBossTextMadComment()
	{
		float value = UnityEngine.Random.value;
		BossTextID iBossText = BossTextID.MadComment;
		if (value < 0.5f)
		{
			StageID currentStageID = PlayScene.instance.GetCurrentStageID();
			object @enum = GHTool.GetEnum(typeof(StageID), currentStageID.ToString());
			if (@enum == null)
			{
				Debug.LogError("can't find " + currentStageID);
			}
			else
			{
				iBossText = (BossTextID)@enum;
			}
		}
		BossExpression iExpression = BossExpression.Angry;
		if (value < 0.1f)
		{
			iExpression = BossExpression.Rage;
		}
		SetBossExpressionWithText(iExpression, iBossText, DEFAULT_EXPRESSION_DUR);
	}

	public void SayRandomBossTextStartUp()
	{
		float value = UnityEngine.Random.value;
		BossTextID iBossText = BossTextID.StartUpComment;
		SetBossExpressionWithText(BossExpression.Angry, iBossText, DEFAULT_EXPRESSION_DUR);
	}

	public void SayCurrentRank(bool iSayLevledUp)
	{
		if (iSayLevledUp)
		{
			if (GameModel.language == Language.English)
			{
				ShowText(Localization.GetLocalizedString(28) + "\n" + Localization.GetLocalizedString(29) + "\n[#fa0d0d]" + GameModel.instance.playerModel.playerInfo.GetFullRankTitle() + GHConst.EZ_TEXT_BOSS_TEXT + Localization.GetLocalizedString(119));
			}
		}
		else if (GameModel.language == Language.English)
		{
			ShowText(Localization.GetLocalizedString(30) + "\n[#fa0d0d]" + GameModel.instance.playerModel.playerInfo.GetFullRankTitle() + GHConst.EZ_TEXT_BOSS_TEXT + Localization.GetLocalizedString(119));
		}
	}

	public void SayRandomBossTextWeaponBought()
	{
		float value = UnityEngine.Random.value;
		BossTextID iBossText = BossTextID.OhNo;
		BossExpression iExpression = BossExpression.Sad;
		if (value < 0.1f)
		{
			iExpression = BossExpression.Rage;
		}
		if (bossState == BossState.Dead || bossState == BossState.Recovering)
		{
			iExpression = BossExpression.Dead;
		}
		SetBossExpressionWithText(iExpression, iBossText, DEFAULT_EXPRESSION_DUR);
	}

	public void ShowText(string iString)
	{
		if (iString == null || iString == string.Empty)
		{
			if (GameModel.isTestMode)
			{
				Debug.LogWarning("GH: boss trying to show an empty string");
			}
		}
		else
		{
			if (GameModel.isPreReleaseBuild)
			{
				return;
			}
			if (bossBubble != null && !isBossDrasticEffect)
			{
				bossBubble.GetComponent<BubbleScript>().SetText(GHConst.EZ_TEXT_BOSS_TEXT + iString);
				Vector3 position = head.transform.position;
				position.y += 0.38f;
				position.z = -2f;
				bossBubble.transform.position = position;
				if (GameModel.bossTalkBubbleIsOn)
				{
					bossBubble.GetComponent<BubbleScript>().FadeInText();
				}
				isBubbleInCD = true;
				StopCoroutine("DoneShowingText");
				StartCoroutine("DoneShowingText");
			}
			else
			{
				MonoBehaviour.print("can't display:" + iString + " because no bubble text");
			}
		}
	}

	private IEnumerator DoneShowingText()
	{
		float FADE_TIME = 0.3f;
		yield return new WaitForSeconds(DEFAULT_EXPRESSION_DUR);
		bossBubble.GetComponent<BubbleScript>().FadeOutText(FADE_TIME);
		yield return new WaitForSeconds(FADE_TIME + 0.2f);
		isBubbleInCD = false;
	}

	public void HideText()
	{
	}

	private void InitSound()
	{
		allBossSounds = new AudioClip[Enum.GetNames(typeof(BossSound)).Length];
	}

	public void SetBossVoice(BossVoiceID bossVoiceID)
	{
		if (this.bossVoiceID != bossVoiceID)
		{
			this.bossVoiceID = bossVoiceID;
			InitSound();
		}
	}

	private AudioClip GetOneSound(BossSound iBossSound)
	{
		AudioClip audioClip = allBossSounds[(int)iBossSound];
		if (audioClip == null)
		{
			audioClip = LoadOneSound(iBossSound);
		}
		return audioClip;
	}

	public void PlaySound(BossSound iBossSound)
	{
		AudioClip audioClip = ((!GameModel.instance.CanDoBlood()) ? null : GetOneSound(iBossSound));
		if (audioClip != null)
		{
			SoundManager.instance.PlaySound(audioClip, head.transform.position, GameModel.bossVoiceVolume);
		}
	}

	public BossSound ConvertToUnRealistic(BossSound iBossSound)
	{
		BossSound result = iBossSound;
		object @enum = GHTool.GetEnum(typeof(BossSound), iBossSound.ToString() + "_Unreal");
		if (@enum != null)
		{
			result = (BossSound)@enum;
		}
		return result;
	}

	private AudioClip LoadOneSound(BossSound iBossSound)
	{
		AudioClip audioClip = Resources.Load("Audio/BossSound/Common/sound" + iBossSound) as AudioClip;
		if (audioClip == null)
		{
			string text = bossVoiceID.ToString();
			audioClip = Resources.Load("Audio/BossSound/" + text + "/sound" + iBossSound) as AudioClip;
		}
		if (audioClip == null && iBossSound != 0)
		{
			string text2 = "Default";
			audioClip = Resources.Load("Audio/BossSound/" + text2 + "/sound" + iBossSound) as AudioClip;
		}
		if (audioClip == null)
		{
			Debug.LogError(string.Concat(iBossSound, " for ", bossVoiceID, " is still null"));
		}
		allBossSounds[(int)iBossSound] = audioClip;
		return audioClip;
	}

	public void SetBossExpressionWithSound(BossExpression iExpression, BossSound iSound, float iDur)
	{
		SetBossExpression(iExpression, iForceExpressionChange: true, iDur);
		PlaySound(iSound);
	}

	public void SetBossExpressionWithSound(BossExpression iExpression, BossSound iSound, float iDur, bool iForced)
	{
		SetBossExpression(iExpression, iForced, iDur);
		PlaySound(iSound);
	}

	public void SetBossExpressionWithSound(BossExpression iExpression, BossSound iSound)
	{
		SetBossExpressionWithSound(iExpression, iSound, GetOneSound(iSound).length);
	}

	public void SetBossExpressionWithText(BossExpression iExpression, string iBossText, float iDur)
	{
		SetBossExpression(iExpression, iForceExpressionChange: true, iDur);
		ShowText(iBossText);
	}

	public void SetBossExpressionWithText(BossExpression iExpression, BossTextID iBossText, float iDur)
	{
		string bossTextString = GetBossTextString(iBossText);
		SetBossExpressionWithText(iExpression, bossTextString, iDur);
	}

	public void SetBossExpressionWithTextAndSound(BossExpression iExpression, string iBossText, BossSound iSound, float iDur)
	{
		SetBossExpression(iExpression, iForceExpressionChange: true, iDur);
		ShowText(iBossText);
		PlaySound(iSound);
	}

	public void SetBossExpressionWithTextAndSound(BossExpression iExpression, BossTextID iBossText, BossSound iSound, float iDur)
	{
		string bossTextString = GetBossTextString(iBossText);
		SetBossExpressionWithTextAndSound(iExpression, bossTextString, iSound, iDur);
	}

	public void SetBossExpression(BossExpression iExpression, bool iForceExpressionChange)
	{
		SetBossExpression(iExpression, iForceExpressionChange, -1f);
	}

	public void SetBossExpression(BossExpression iExpression)
	{
		SetBossExpression(iExpression, iForceExpressionChange: false, -1f);
	}

	public void SetBossExpression(BossExpression iExpression, bool iForceExpressionChange, float iResumeOriginalTime)
	{
		if ((PlayScene.instance.setInitExpression || iExpression == BossExpression.Dead) && ((bossState != 0 && bossState != BossState.Recovering && !isPlayingAction) || iForceExpressionChange))
		{
			if (currentExpression == iExpression)
			{
				expressionLevel++;
			}
			else
			{
				currentExpression = iExpression;
				expressionLevel = 0;
			}
			if (!head.GetComponent<BodyPartHead>().SetExpression(iExpression, expressionLevel))
			{
				expressionLevel--;
			}
			if (iResumeOriginalTime > 0f)
			{
				StopCoroutine("SetExpressionBackEnum");
				StartCoroutine("SetExpressionBackEnum", iResumeOriginalTime);
			}
		}
	}

	private void SetExpressionBack()
	{
		if (bossState == BossState.Dead || bossState == BossState.Recovering)
		{
			SetBossExpression(BossExpression.Dead, iForceExpressionChange: true);
		}
		else
		{
			SetBossExpression(BossExpression.Normal);
		}
	}

	private IEnumerator SetExpressionBackEnum(object iDur)
	{
		yield return new WaitForSeconds((float)iDur);
		isPlayingAction = false;
		if (bossState == BossState.Dead || bossState == BossState.Recovering)
		{
			SetBossExpression(BossExpression.Dead, iForceExpressionChange: true);
		}
		else
		{
			SetBossExpression(BossExpression.Normal);
		}
	}

	public void PlayNextRandomAction()
	{
		if (isPlayingAction || bossState == BossState.Dead || bossState == BossState.Recovering || isBossDrasticEffect)
		{
			return;
		}
		float value = UnityEngine.Random.value;
		if (value < 0.3f)
		{
			PlayJumpAction(iIsLeft: true);
		}
		else if (value < 0.6f)
		{
			PlayJumpAction(iIsLeft: false);
		}
		else if (value < 0.63f)
		{
			PlayDance1Action();
		}
		else if (value < 0.66f)
		{
			PlayDance2Action();
		}
		else if (value < 0.69f)
		{
			PlayDance3Action();
		}
		else if (value < 0.7f)
		{
			PlayWaveHandAction(iIsLeftHand: false);
		}
		else if (value < 0.715f)
		{
			PlayWaveHandAction(iIsLeftHand: true);
		}
		else if (value < 0.73f)
		{
			PlayFlyAction();
		}
		else if (value < 0.75f)
		{
			PlayHandFlappingAction(UnityEngine.Random.Range(4, 6));
		}
		else if (value < 0.76f)
		{
			PlaySurpriseAction();
		}
		else if (value < 0.77f)
		{
			SetBossExpression(BossExpression.Happy, iForceExpressionChange: false, 1.5f);
			PlaySound(BossSound.ShortLaugh0);
		}
		else if (value < 0.78f)
		{
			PlayWhackedAction();
		}
		else if (value < 0.79f)
		{
			PlayFartingAction();
			if (UnityEngine.Random.value < 0.6f)
			{
				SetBossExpressionWithText(BossExpression.Surprised, BossTextID.Fart, 5f);
			}
		}
		else if (value < 0.84f)
		{
			SayRandomBossTextMadComment();
		}
		actionTimer += 2f;
	}

	public void PlayHypnotisedAction(float iDuration)
	{
		if (!IsBossDead() && !isBossDrasticEffect)
		{
			MakeLimbsLoose(iLoose: true);
			SetBossExpression(BossExpression.Dizzy, iForceExpressionChange: true, iDuration);
			StartCoroutine(HypnotisedAction(iDuration));
		}
	}

	public IEnumerator HypnotisedAction(float iDuration)
	{
		yield return new WaitForSeconds(iDuration);
		MakeLimbsLoose(iLoose: false);
	}

	public void PlayStandUpAction(float iDelta)
	{
		if (bossState == BossState.Stand && !limbsSevered && canBossStand)
		{
			head.GetComponent<Rigidbody>().AddForce(0f, 800f * iDelta, 0f, ForceMode.Acceleration);
			body.GetComponent<Rigidbody>().AddForce(0f, 450f * iDelta, 0f, ForceMode.Acceleration);
		}
	}

	public void PlayWakeUpJumpAction()
	{
		head.GetComponent<Rigidbody>().AddForce(0f, 350f, 0f, ForceMode.Acceleration);
		body.GetComponent<Rigidbody>().AddForce(0f, 200f, 0f, ForceMode.Acceleration);
		actionTimer = nextRandomActionWait + 2f;
	}

	public void PlayJumpAction(bool iIsLeft)
	{
		if (bossState != 0 && bossState != BossState.Recovering)
		{
			float num = 125f;
			float y = UnityEngine.Random.Range(150, 250);
			if (iIsLeft)
			{
				num *= -1f;
			}
			head.GetComponent<Rigidbody>().AddForce(0f, y, 0f, ForceMode.Acceleration);
			body.GetComponent<Rigidbody>().AddForce(num, y, 0f, ForceMode.Acceleration);
			actionTimer = nextRandomActionWait + 2f;
		}
	}

	public void PlayDance1Action()
	{
		if (!isPlayingAction && bossState != 0 && bossState != BossState.Recovering)
		{
			StartCoroutine(PlayDance1ActionEnum());
			actionTimer = nextRandomActionWait + 2.5f;
		}
	}

	private IEnumerator PlayDance1ActionEnum()
	{
		float xForce = 125f;
		float upForce = 110f;
		for (int i = 0; i < 5; i++)
		{
			xForce *= -1f;
			leftFoot.GetComponent<Rigidbody>().AddForce(xForce / 3f, upForce, 0f, ForceMode.Acceleration);
			rightFoot.GetComponent<Rigidbody>().AddForce(xForce / 3f, upForce, 0f, ForceMode.Acceleration);
			body.GetComponent<Rigidbody>().AddForce(xForce, upForce, 0f, ForceMode.Acceleration);
			yield return new WaitForSeconds(0.55f);
		}
	}

	public void PlayBossKickInTheNutsAction(float duration)
	{
		if (!IsBossDead() && !isBossDrasticEffect)
		{
			SetBossExpression(BossExpression.Surprised, iForceExpressionChange: true, duration);
			leftFoot.gameObject.transform.localRotation = Quaternion.AngleAxis(330f + body.gameObject.transform.localRotation.eulerAngles.z, Vector3.forward);
			leftHand.gameObject.transform.localRotation = Quaternion.AngleAxis(139f + body.gameObject.transform.localRotation.eulerAngles.z, Vector3.forward);
			rightFoot.gameObject.transform.localRotation = Quaternion.AngleAxis(52f + body.gameObject.transform.localRotation.eulerAngles.z, Vector3.forward);
			rightHand.gameObject.transform.localRotation = Quaternion.AngleAxis(231f + body.gameObject.transform.localRotation.eulerAngles.z, Vector3.forward);
			leftHand.gameObject.transform.localPosition = leftHand.gameObject.transform.localPosition + Vector3.back * 0.1f;
			rightHand.gameObject.transform.localPosition = rightHand.gameObject.transform.localPosition + Vector3.back * 0.1f;
			leftFoot.gameObject.GetComponent<Rigidbody>().constraints = (RigidbodyConstraints)120;
			leftHand.gameObject.GetComponent<Rigidbody>().constraints = (RigidbodyConstraints)120;
			rightFoot.gameObject.GetComponent<Rigidbody>().constraints = (RigidbodyConstraints)120;
			rightHand.gameObject.GetComponent<Rigidbody>().constraints = (RigidbodyConstraints)120;
			StartCoroutine(PlayBossKickInTheNutsActionEnum(duration));
		}
	}

	private IEnumerator PlayBossKickInTheNutsActionEnum(float duration)
	{
		yield return new WaitForSeconds(duration);
		leftHand.gameObject.transform.localPosition = leftHand.gameObject.transform.localPosition + Vector3.back * -0.1f;
		rightHand.gameObject.transform.localPosition = rightHand.gameObject.transform.localPosition + Vector3.back * -0.1f;
		leftFoot.gameObject.GetComponent<Rigidbody>().constraints = (RigidbodyConstraints)56;
		leftHand.gameObject.GetComponent<Rigidbody>().constraints = (RigidbodyConstraints)56;
		rightFoot.gameObject.GetComponent<Rigidbody>().constraints = (RigidbodyConstraints)56;
		rightHand.gameObject.GetComponent<Rigidbody>().constraints = (RigidbodyConstraints)56;
	}

	public void KnockOutOfBoss(GameObject item)
	{
		GameObject gameObject = UnityEngine.Object.Instantiate(item);
		Vector3 position = head.transform.position;
		position.y += 0.18f;
		position.z = -0.54f;
		gameObject.transform.position = position;
		Vector3 vector = new Vector3(UnityEngine.Random.Range(-0.001f, 0.001f), UnityEngine.Random.Range(0f, 0.001f), 0f);
		gameObject.GetComponent<Rigidbody>().AddForce(vector * gameObject.GetComponent<Rigidbody>().mass, ForceMode.Acceleration);
	}

	public void PlayDance2Action()
	{
		if (!isPlayingAction && bossState != 0 && bossState != BossState.Recovering)
		{
			PlayHandFlappingAction(4);
			actionTimer = nextRandomActionWait + 5f;
			isPlayingAction = true;
			StopCoroutine("PlayDance2ActionEnum");
			StartCoroutine("PlayDance2ActionEnum");
		}
	}

	private IEnumerator PlayDance2ActionEnum()
	{
		Vector3 forceLeft = new Vector3(-300f, 100f, 0f);
		Vector3 forceRight = new Vector3(300f, 100f, 0f);
		float kickInterval = 0.4f;
		float numKicks = 2f;
		float expressionDur = kickInterval * 2f * numKicks;
		float originalBodyMass = body.GetComponent<Rigidbody>().mass;
		for (int i = 0; (float)i < numKicks; i++)
		{
			leftFoot.GetComponent<Rigidbody>().AddRelativeForce(forceLeft, ForceMode.Acceleration);
			yield return new WaitForSeconds(kickInterval);
			leftFoot.GetComponent<Rigidbody>().AddRelativeForce(forceLeft, ForceMode.Acceleration);
			yield return new WaitForSeconds(kickInterval);
			isPlayingAction = false;
			PlayHandFlappingAction(4);
			rightFoot.GetComponent<Rigidbody>().AddRelativeForce(forceRight, ForceMode.Acceleration);
			yield return new WaitForSeconds(kickInterval);
			rightFoot.GetComponent<Rigidbody>().AddRelativeForce(forceRight, ForceMode.Acceleration);
			yield return new WaitForSeconds(kickInterval);
		}
		body.GetComponent<Rigidbody>().mass = originalBodyMass;
		isPlayingAction = false;
	}

	public void PlayDance3Action()
	{
		if (!isPlayingAction && bossState != 0 && bossState != BossState.Recovering)
		{
			actionTimer = nextRandomActionWait + 8f;
			isPlayingAction = true;
			StopCoroutine("PlayDance3ActionEnum");
			StartCoroutine("PlayDance3ActionEnum");
		}
	}

	private IEnumerator PlayDance3ActionEnum()
	{
		Vector3 forceLeft = new Vector3(-100f, 500f, 0f);
		Vector3 forceRight = new Vector3(100f, 500f, 0f);
		Vector3 forceUp = new Vector3(0f, 20f, 0f);
		float kickInterval = 0.6f;
		float numKicks = 3f;
		float expressionDur = kickInterval * 2f * numKicks;
		float originalBodyMass = body.GetComponent<Rigidbody>().mass;
		float originalHeadMass = head.GetComponent<Rigidbody>().mass;
		SetBossExpression(BossExpression.Taunt, iForceExpressionChange: true, expressionDur);
		if (UnityEngine.Random.value < 0.4f)
		{
			PlaySound(BossSound.Sputter);
		}
		body.GetComponent<Rigidbody>().mass = 50f;
		for (int i = 0; (float)i < numKicks; i++)
		{
			leftFoot.GetComponent<Rigidbody>().AddRelativeForce(forceLeft, ForceMode.Acceleration);
			yield return new WaitForSeconds(kickInterval);
			leftFoot.GetComponent<Rigidbody>().AddRelativeForce(forceLeft, ForceMode.Acceleration);
			yield return new WaitForSeconds(kickInterval);
			body.GetComponent<Rigidbody>().AddForce(forceUp, ForceMode.Acceleration);
			if (i >= 1)
			{
				leftHand.GetComponent<Rigidbody>().AddRelativeForce(0f, 100f, 0f, ForceMode.Acceleration);
				yield return new WaitForSeconds(kickInterval / 2f);
				rightHand.GetComponent<Rigidbody>().AddRelativeForce(0f, 100f, 0f, ForceMode.Acceleration);
			}
			rightFoot.GetComponent<Rigidbody>().AddRelativeForce(forceRight, ForceMode.Acceleration);
			yield return new WaitForSeconds(kickInterval);
			rightFoot.GetComponent<Rigidbody>().AddRelativeForce(forceRight, ForceMode.Acceleration);
			yield return new WaitForSeconds(kickInterval);
			body.GetComponent<Rigidbody>().AddForce(forceUp, ForceMode.Acceleration);
		}
		head.GetComponent<Rigidbody>().mass = originalHeadMass;
		body.GetComponent<Rigidbody>().mass = originalBodyMass;
		isPlayingAction = false;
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
		int maxChewSoundCount = 2;
		SetBossExpression(BossExpression.Chew, iForceExpressionChange: true);
		for (int i = 0; i < iNumberOfChews; i++)
		{
			if (!IsBossDead())
			{
				if (i < maxChewSoundCount)
				{
					PlaySound(BossSound.Eating);
				}
				yield return new WaitForSeconds(0.1f);
				yield return new WaitForSeconds(0.3f);
				if (i == iNumberOfChews - 2)
				{
					isPlayingAction = false;
				}
			}
		}
		SetExpressionBack();
	}

	public void PlaySandInEyesAction()
	{
		if (!isPlayingAction && bossState != 0 && bossState != BossState.Recovering)
		{
			if (UnityEngine.Random.value < 0.5f)
			{
				PlayRandomOuch();
				isPlayingAction = true;
				StopCoroutine("PlaySandInEyesActionEnum");
				StartCoroutine("PlaySandInEyesActionEnum");
			}
			else
			{
				PlayRandomOuch();
				PlayBossCryAction();
			}
		}
	}

	private IEnumerator PlaySandInEyesActionEnum()
	{
		SetBossExpression(BossExpression.Dead, iForceExpressionChange: true);
		yield return new WaitForSeconds(1f);
		SetBossExpression(BossExpression.Normal, iForceExpressionChange: true);
		isPlayingAction = false;
	}

	public void PlayGettingBuriedAnimation()
	{
		StartCoroutine(GettingBuriedAnimation());
	}

	private IEnumerator GettingBuriedAnimation()
	{
		SetBossExpression(BossExpression.Sad, iForceExpressionChange: true);
		GHTool.RotateBy(leftHand.gameObject, new Vector3(0f, 0f, -45f), 0.5f);
		GHTool.RotateBy(rightHand.gameObject, new Vector3(0f, 0f, 45f), 0.5f);
		yield return new WaitForSeconds(0.5f);
		GHTool.RotateBy(leftHand.gameObject, new Vector3(0f, 0f, 45f), 0.5f);
		GHTool.RotateBy(rightHand.gameObject, new Vector3(0f, 0f, -45f), 0.5f);
		yield return new WaitForSeconds(0.5f);
		GHTool.RotateBy(leftHand.gameObject, new Vector3(0f, 0f, -45f), 0.5f);
		GHTool.RotateBy(rightHand.gameObject, new Vector3(0f, 0f, 45f), 0.5f);
	}

	public void PlayPukingAction()
	{
		if (!isPlayingAction && bossState != 0 && bossState != BossState.Recovering)
		{
			actionTimer = nextRandomActionWait;
			isPlayingAction = true;
			if (psPukePrefab != null)
			{
				Vector3 zero = Vector3.zero;
				zero.y -= 0.21f;
				GameObject gameObject = UnityEngine.Object.Instantiate(psPukePrefab, zero, Quaternion.identity);
				AttachToBoss(gameObject, headTransform.gameObject);
				gameObject.transform.localPosition = zero + Vector3.forward * -0.7f;
			}
			SetBossExpression(BossExpression.Puke, iForceExpressionChange: true, 2f);
			PlaySound(BossSound.Puke);
		}
	}

	public void PlayDizzyAction()
	{
		if (isPlayingAction || bossState == BossState.Dead || bossState == BossState.Recovering)
		{
			return;
		}
		isPlayingAction = true;
		if (psDizzyPrefab != null)
		{
			Vector3 position = head.transform.position;
			position.y += 0.5f;
			position.z = -0.7f;
			GameObject gameObject = UnityEngine.Object.Instantiate(psDizzyPrefab, position, Quaternion.identity);
			FollowTransformScript component = gameObject.GetComponent<FollowTransformScript>();
			if (component != null)
			{
				component.SetFollowTransform(headTransform);
			}
		}
		SetBossExpressionWithSound(BossExpression.Dizzy, BossSound.Dizzy, 2.8f);
	}

	public void PlayFartingAction()
	{
		if (!isPlayingAction && bossState != 0 && bossState != BossState.Recovering)
		{
			isPlayingAction = true;
			int num = UnityEngine.Random.Range(0, 2);
			if (num == 1)
			{
				SetBossExpression(BossExpression.Taunt, iForceExpressionChange: true, 1.5f);
				PlaySound(BossSound.Fart1);
			}
			else
			{
				SetBossExpression(BossExpression.Surprised, iForceExpressionChange: true, 1.5f);
				PlaySound(BossSound.Fart2);
			}
		}
	}

	public void PlayNeedCashAction()
	{
	}

	public void PlayOuchAction()
	{
		if (!isPlayingAction && bossState != 0 && bossState != BossState.Recovering)
		{
			isPlayingAction = true;
			float value = UnityEngine.Random.value;
			BossSound iSound = ((value < 0.3f) ? BossSound.Ouch0 : ((value < 0.6f) ? BossSound.Ouch1 : ((!(value < 0.9f)) ? BossSound.Ouch3 : BossSound.Ouch2)));
			SetBossExpressionWithSound(BossExpression.Ouch, iSound, 0.5f);
		}
	}

	public void PlayLaughShort0Action()
	{
		if (!isPlayingAction && bossState != 0 && bossState != BossState.Recovering)
		{
			isPlayingAction = true;
			SetBossExpressionWithSound(BossExpression.Laugh, BossSound.ShortLaugh0, 0.5f);
		}
	}

	public void PlayLaughShort1Action()
	{
		if (!isPlayingAction && bossState != 0 && bossState != BossState.Recovering)
		{
			isPlayingAction = true;
			SetBossExpressionWithSound(BossExpression.Laugh, BossSound.ShortLaugh1, 0.5f);
		}
	}

	public void PlayLaughLongAction()
	{
		if (!isPlayingAction && bossState != 0 && bossState != BossState.Recovering)
		{
			isPlayingAction = true;
			SetBossExpressionWithSound(BossExpression.Laugh, BossSound.LongLaugh, 1f);
		}
	}

	public void PlayReviveAction()
	{
		SoundManager.instance.PlaySound(SoundEnum.soundRevive1, Vector3.zero, GameModel.bossVoiceVolume);
		if (isPlayingAction || bossState == BossState.Dead || bossState == BossState.Recovering)
		{
			return;
		}
		actionTimer = nextRandomActionWait;
		if (psSpawnPrefab != null)
		{
			Vector3 position = body.transform.position;
			position.y += 0.3f;
			position.z -= 0.5f;
			GameObject gameObject = UnityEngine.Object.Instantiate(psSpawnPrefab, position, Quaternion.identity);
			FollowTransformScript component = gameObject.GetComponent<FollowTransformScript>();
			if (component != null)
			{
				component.SetFollowTransform(body.transform);
			}
		}
	}

	public void PlaySurpriseAction()
	{
		if (!isPlayingAction && bossState != 0 && bossState != BossState.Recovering)
		{
			isPlayingAction = true;
			SetBossExpressionWithSound(BossExpression.Surprised, BossSound.Ah, 0.9f);
		}
	}

	public void PlayColorChangeAction(Color iColor)
	{
		Color color = iColor;
		float num = 0.1f;
		Color color2 = head.GetComponent<tk2dBaseSprite>().color;
		if (color2.r > color.r)
		{
			color2.r -= num;
		}
		if (color2.b > color.b)
		{
			color2.b -= num;
		}
		if (color2.g > color.g)
		{
			color2.g -= num;
		}
		if (color2.a > color.a)
		{
			color2.a -= num;
		}
		head.SetBodyPartColour(color2);
	}

	public void PlayHopAction(Vector3 iHopForce)
	{
		if (!isPlayingAction && bossState != 0 && bossState != BossState.Recovering)
		{
			actionTimer = nextRandomActionWait;
			isPlayingAction = true;
			isHopping = true;
			head.GetComponent<Rigidbody>().AddRelativeForce(iHopForce, ForceMode.Acceleration);
			body.GetComponent<Rigidbody>().AddRelativeForce(iHopForce, ForceMode.Acceleration);
		}
	}

	public void HoppingLanded(BodyPart iBodyPart)
	{
		isHopping = false;
		isPlayingAction = false;
		if (hoppingLandedDelegate != null)
		{
			hoppingLandedDelegate(iBodyPart);
		}
	}

	public void PlayTwitchingAction()
	{
		if (bossState != 0 && bossState != BossState.Recovering)
		{
			actionTimer = nextRandomActionWait;
			isPlayingAction = true;
			StopCoroutine("PlayTwitchingActionEnum");
			StartCoroutine("PlayTwitchingActionEnum");
		}
	}

	private IEnumerator PlayFruitNinjaActionEnum()
	{
		Vector3 flapForceUp = new Vector3(30f, 90f, 0f);
		Vector3 flapForceDown = new Vector3(-30f, -110f, 0f);
		float twitchDur = 0.05f;
		float numTwitches = 12f;
		float originalFootMass = leftFoot.GetComponent<Rigidbody>().mass;
		float randNum = UnityEngine.Random.value;
		BossSound randomSound = ((randNum < 0.3f) ? BossSound.Ouch0 : ((randNum < 0.6f) ? BossSound.Ouch1 : ((!(randNum < 0.9f)) ? BossSound.Ouch3 : BossSound.Ouch2)));
		if (UnityEngine.Random.value > 0.6f)
		{
			SetBossExpressionWithSound(BossExpression.Rage, randomSound, 0.5f, iForced: true);
		}
		for (int i = 0; (float)i < numTwitches; i++)
		{
			head.GetComponent<Rigidbody>().AddRelativeForce(flapForceUp, ForceMode.Acceleration);
			body.GetComponent<Rigidbody>().AddRelativeForce(flapForceUp, ForceMode.Acceleration);
			leftHand.GetComponent<Rigidbody>().AddRelativeForce(flapForceDown, ForceMode.Acceleration);
			rightHand.GetComponent<Rigidbody>().AddRelativeForce(flapForceDown, ForceMode.Acceleration);
			yield return new WaitForSeconds(twitchDur);
			head.GetComponent<Rigidbody>().AddRelativeForce(flapForceDown, ForceMode.Acceleration);
			body.GetComponent<Rigidbody>().AddRelativeForce(flapForceDown, ForceMode.Acceleration);
			leftHand.GetComponent<Rigidbody>().AddRelativeForce(flapForceUp, ForceMode.Acceleration);
			rightHand.GetComponent<Rigidbody>().AddRelativeForce(flapForceUp, ForceMode.Acceleration);
			yield return new WaitForSeconds(twitchDur);
		}
		leftFoot.GetComponent<Rigidbody>().mass = originalFootMass;
		rightFoot.GetComponent<Rigidbody>().mass = originalFootMass;
		isPlayingAction = false;
	}

	private IEnumerator PlayTwitchingActionEnum()
	{
		Vector3 flapForceUp = new Vector3(30f, 90f, 0f);
		Vector3 flapForceDown = new Vector3(-30f, -110f, 0f);
		float twitchDur = 0.05f;
		float numTwitches = 12f;
		float expressionDur = twitchDur * 2f * numTwitches;
		float originalFootMass = leftFoot.GetComponent<Rigidbody>().mass;
		SetBossExpression(BossExpression.Dizzy, iForceExpressionChange: true, expressionDur);
		leftFoot.GetComponent<Rigidbody>().mass = 40f;
		rightFoot.GetComponent<Rigidbody>().mass = 40f;
		for (int i = 0; (float)i < numTwitches; i++)
		{
			head.GetComponent<Rigidbody>().AddRelativeForce(flapForceUp, ForceMode.Acceleration);
			body.GetComponent<Rigidbody>().AddRelativeForce(flapForceUp, ForceMode.Acceleration);
			leftHand.GetComponent<Rigidbody>().AddRelativeForce(flapForceDown, ForceMode.Acceleration);
			rightHand.GetComponent<Rigidbody>().AddRelativeForce(flapForceDown, ForceMode.Acceleration);
			yield return new WaitForSeconds(twitchDur);
			head.GetComponent<Rigidbody>().AddRelativeForce(flapForceDown, ForceMode.Acceleration);
			body.GetComponent<Rigidbody>().AddRelativeForce(flapForceDown, ForceMode.Acceleration);
			leftHand.GetComponent<Rigidbody>().AddRelativeForce(flapForceUp, ForceMode.Acceleration);
			rightHand.GetComponent<Rigidbody>().AddRelativeForce(flapForceUp, ForceMode.Acceleration);
			yield return new WaitForSeconds(twitchDur);
		}
		leftFoot.GetComponent<Rigidbody>().mass = originalFootMass;
		rightFoot.GetComponent<Rigidbody>().mass = originalFootMass;
		isPlayingAction = false;
	}

	public void StopElectrifiedAction()
	{
		stillElectrifying = false;
		actionTimer = nextRandomActionWait;
	}

	public void PlayElectrifiedAction()
	{
		PlayElectrifiedAction(iPlayUntilStopped: false);
	}

	public void PlayElectrifiedAction(float duration)
	{
		CancelInvoke("StopElectrifiedAction");
		PlayElectrifiedAction(iPlayUntilStopped: true);
		Invoke("StopElectrifiedAction", duration);
	}

	public void PlayElectrifiedAction(bool iPlayUntilStopped)
	{
		if (bossState != 0 && bossState != BossState.Recovering)
		{
			if (iPlayUntilStopped)
			{
				stillElectrifying = true;
			}
			actionTimer = nextRandomActionWait;
			isPlayingAction = true;
			StopCoroutine("PlayElectrifiedActionEnum");
			StartCoroutine("PlayElectrifiedActionEnum");
		}
	}

	private IEnumerator PlayElectrifiedActionEnum()
	{
		tk2dSprite headElectrified = UnityEngine.Object.Instantiate(bossElectrifiedHeadPrefab).GetComponent<tk2dSprite>();
		tk2dSprite bodyElectrified = UnityEngine.Object.Instantiate(bossElectrifiedBodyPrefab).GetComponent<tk2dSprite>();
		tk2dSprite leftHandElectrified = UnityEngine.Object.Instantiate(bossElectrifiedRightHandPrefab).GetComponent<tk2dSprite>();
		tk2dSprite rightHandElectrified = UnityEngine.Object.Instantiate(bossElectrifiedRightHandPrefab).GetComponent<tk2dSprite>();
		tk2dSprite leftFootElectrified = UnityEngine.Object.Instantiate(bossElectrifiedRightFootPrefab).GetComponent<tk2dSprite>();
		tk2dSprite rightFootElectrified = UnityEngine.Object.Instantiate(bossElectrifiedRightFootPrefab).GetComponent<tk2dSprite>();
		tk2dSprite[] allElectrifiedSprite = new tk2dSprite[6] { headElectrified, bodyElectrified, leftHandElectrified, rightHandElectrified, leftFootElectrified, rightFootElectrified };
		AttachToBoss(headElectrified.gameObject, head.gameObject);
		AttachToBoss(bodyElectrified.gameObject, body.gameObject);
		AttachToBoss(leftHandElectrified.gameObject, leftHand.gameObject);
		AttachToBoss(rightHandElectrified.gameObject, rightHand.gameObject);
		AttachToBoss(leftFootElectrified.gameObject, leftFoot.gameObject);
		AttachToBoss(rightFootElectrified.gameObject, rightFoot.gameObject);
		foreach (tk2dSprite tk2dSprite2 in allElectrifiedSprite)
		{
			tk2dSprite2.transform.localPosition = new Vector3(0f, 0f, -1f);
			if (tk2dSprite2 == leftHandElectrified || tk2dSprite2 == leftFootElectrified)
			{
				tk2dSprite2.transform.localScale = new Vector3(-1f, 1f, 1f);
			}
			tk2dSprite2.transform.localRotation = Quaternion.identity;
		}
		StartCoroutine(BlinkElectrifiedPartsEnum(allElectrifiedSprite));
		Vector3 flapForceUp = new Vector3(30f, 90f, 0f);
		Vector3 flapForceDown = new Vector3(-30f, -110f, 0f);
		float twitchDur = 0.07f;
		float numTwitches = 3f;
		float expressionDur = twitchDur * 2f * numTwitches;
		float originalFootMass = leftFoot.GetComponent<Rigidbody>().mass;
		SetBossExpression(BossExpression.Dizzy, iForceExpressionChange: true, expressionDur);
		for (int i = 0; (float)i < numTwitches || stillElectrifying; i++)
		{
			head.GetComponent<Rigidbody>().AddRelativeForce(flapForceUp, ForceMode.Acceleration);
			body.GetComponent<Rigidbody>().AddRelativeForce(flapForceUp, ForceMode.Acceleration);
			leftHand.GetComponent<Rigidbody>().AddRelativeForce(flapForceDown, ForceMode.Acceleration);
			rightHand.GetComponent<Rigidbody>().AddRelativeForce(flapForceDown, ForceMode.Acceleration);
			yield return new WaitForSeconds(twitchDur);
			head.GetComponent<Rigidbody>().AddRelativeForce(flapForceDown, ForceMode.Acceleration);
			body.GetComponent<Rigidbody>().AddRelativeForce(flapForceDown, ForceMode.Acceleration);
			leftHand.GetComponent<Rigidbody>().AddRelativeForce(flapForceUp, ForceMode.Acceleration);
			rightHand.GetComponent<Rigidbody>().AddRelativeForce(flapForceUp, ForceMode.Acceleration);
			yield return new WaitForSeconds(twitchDur);
		}
		leftFoot.GetComponent<Rigidbody>().mass = originalFootMass;
		rightFoot.GetComponent<Rigidbody>().mass = originalFootMass;
		isPlayingAction = false;
	}

	private IEnumerator BlinkElectrifiedPartsEnum(tk2dSprite[] iAllElectrifiedSprite)
	{
		int numBlinks = 2;
		float stayIn = 0.14f;
		float stayOut = 0.09f;
		for (int i = 0; i < numBlinks || stillElectrifying; i++)
		{
			yield return new WaitForSeconds(stayIn);
			for (int j = 0; j < iAllElectrifiedSprite.Length; j++)
			{
				iAllElectrifiedSprite[j].color = new Color(1f, 1f, 1f, 0.1f);
			}
			yield return new WaitForSeconds(stayOut);
			for (int k = 0; k < iAllElectrifiedSprite.Length; k++)
			{
				iAllElectrifiedSprite[k].color = new Color(1f, 1f, 1f, 1f);
			}
		}
		for (int l = 0; l < iAllElectrifiedSprite.Length; l++)
		{
			UnityEngine.Object.Destroy(iAllElectrifiedSprite[l].gameObject);
		}
	}

	public void StopDancingAction()
	{
		stillDancing = false;
		actionTimer = nextRandomActionWait;
	}

	public void PlayDancingAction()
	{
		PlayDancingAction(iPlayUntilStopped: false);
	}

	public void PlayDancingAction(float duration)
	{
		CancelInvoke("StopDancingAction");
		PlayDancingAction(iPlayUntilStopped: true);
		Invoke("StopDancingAction", duration);
	}

	public void PlayDancingAction(bool iPlayUntilStopped)
	{
		if (bossState != 0 && bossState != BossState.Recovering)
		{
			if (iPlayUntilStopped)
			{
				stillDancing = true;
			}
			actionTimer = nextRandomActionWait;
			isPlayingAction = true;
			StopCoroutine("PlayDancingActionEnum");
			StartCoroutine("PlayDancingActionEnum");
		}
	}

	private IEnumerator PlayDancingActionEnum()
	{
		Vector3 flapForceUp = new Vector3(30f, 90f, 0f);
		Vector3 flapForceDown = new Vector3(-30f, -110f, 0f);
		float twitchDur = 0.07f;
		float numTwitches = 3f;
		float expressionDur = twitchDur * 2f * numTwitches;
		float originalFootMass = leftFoot.GetComponent<Rigidbody>().mass;
		SetBossExpression(BossExpression.Dizzy, iForceExpressionChange: true, expressionDur);
		for (int i = 0; (float)i < numTwitches || stillElectrifying; i++)
		{
			head.GetComponent<Rigidbody>().AddRelativeForce(flapForceUp, ForceMode.Acceleration);
			body.GetComponent<Rigidbody>().AddRelativeForce(flapForceUp, ForceMode.Acceleration);
			leftHand.GetComponent<Rigidbody>().AddRelativeForce(flapForceDown, ForceMode.Acceleration);
			rightHand.GetComponent<Rigidbody>().AddRelativeForce(flapForceDown, ForceMode.Acceleration);
			yield return new WaitForSeconds(twitchDur);
			head.GetComponent<Rigidbody>().AddRelativeForce(flapForceDown, ForceMode.Acceleration);
			body.GetComponent<Rigidbody>().AddRelativeForce(flapForceDown, ForceMode.Acceleration);
			leftHand.GetComponent<Rigidbody>().AddRelativeForce(flapForceUp, ForceMode.Acceleration);
			rightHand.GetComponent<Rigidbody>().AddRelativeForce(flapForceUp, ForceMode.Acceleration);
			yield return new WaitForSeconds(twitchDur);
		}
		leftFoot.GetComponent<Rigidbody>().mass = originalFootMass;
		rightFoot.GetComponent<Rigidbody>().mass = originalFootMass;
		isPlayingAction = false;
	}

	public void PlayWaveHandAction(bool iIsLeftHand)
	{
		if (!isPlayingAction && bossState != 0 && bossState != BossState.Recovering && isBossDrasticEffect)
		{
			actionTimer = nextRandomActionWait;
			isPlayingAction = true;
			StopCoroutine("PlayWaveHandActionEnum");
			StartCoroutine("PlayWaveHandActionEnum", iIsLeftHand);
		}
	}

	private IEnumerator PlayWaveHandActionEnum(bool iIsLeftHand)
	{
		Vector3 flapForceUp = new Vector3(0f, 100f, 0f);
		Vector3 flapForceDown = new Vector3(0f, -100f, 0f);
		float waveDur = 0.18f;
		float numWaves = 3f;
		float expressionDur = waveDur * 2f * numWaves;
		float originalFootMass = leftFoot.GetComponent<Rigidbody>().mass;
		SetBossExpressionWithSound(BossExpression.Laugh, BossSound.ShortLaugh0, expressionDur);
		BodyPart handBodyPart = rightHand;
		if (iIsLeftHand)
		{
			handBodyPart = leftHand;
		}
		handBodyPart.GetComponent<Rigidbody>().useGravity = false;
		handBodyPart.GetComponent<Collider>().enabled = false;
		leftFoot.GetComponent<Rigidbody>().mass = 100f;
		rightFoot.GetComponent<Rigidbody>().mass = 100f;
		for (int i = 0; (float)i < numWaves; i++)
		{
			handBodyPart.GetComponent<Rigidbody>().AddRelativeForce(flapForceUp, ForceMode.Acceleration);
			yield return new WaitForSeconds(waveDur);
			handBodyPart.GetComponent<Rigidbody>().AddRelativeForce(flapForceDown, ForceMode.Acceleration);
			yield return new WaitForSeconds(waveDur);
		}
		handBodyPart.GetComponent<Rigidbody>().useGravity = true;
		handBodyPart.GetComponent<Collider>().enabled = true;
		leftFoot.GetComponent<Rigidbody>().mass = originalFootMass;
		rightFoot.GetComponent<Rigidbody>().mass = originalFootMass;
		isPlayingAction = false;
	}

	public void PlayHandFlappingAction()
	{
		PlayHandFlappingAction(5);
	}

	public void PlayHandFlappingAction(int iNumberFlaps)
	{
		if (!isPlayingAction && bossState != 0 && bossState != BossState.Recovering && isBossDrasticEffect)
		{
			actionTimer = nextRandomActionWait;
			isPlayingAction = true;
			StopCoroutine("PlayHandFlappingActionEnum");
			StartCoroutine("PlayHandFlappingActionEnum", iNumberFlaps);
		}
	}

	public void PlayStopHandFlappingAction()
	{
		StopCoroutine("PlayHandFlappingActionEnum");
	}

	private IEnumerator PlayHandFlappingActionEnum(int iNumberFlaps)
	{
		Vector3 flapForceUp = new Vector3(0f, 100f, 0f);
		Vector3 flapForceDown = new Vector3(0f, -100f, 0f);
		float flapDur = 0.18f;
		float numFlaps = iNumberFlaps;
		float expressionDur = flapDur * 2f * numFlaps;
		if (iNumberFlaps <= 0)
		{
			numFlaps = 0f;
			expressionDur = 2f;
		}
		SetBossExpressionWithSound(BossExpression.Laugh, BossSound.ShortLaugh0, expressionDur);
		leftHand.GetComponent<Rigidbody>().useGravity = false;
		rightHand.GetComponent<Rigidbody>().useGravity = false;
		leftHand.GetComponent<Collider>().enabled = false;
		rightHand.GetComponent<Collider>().enabled = false;
		for (int i = 0; (float)i < numFlaps; i++)
		{
			leftHand.GetComponent<Rigidbody>().AddRelativeForce(flapForceUp, ForceMode.Acceleration);
			rightHand.GetComponent<Rigidbody>().AddRelativeForce(flapForceUp, ForceMode.Acceleration);
			yield return new WaitForSeconds(flapDur);
			leftHand.GetComponent<Rigidbody>().AddRelativeForce(flapForceDown, ForceMode.Acceleration);
			rightHand.GetComponent<Rigidbody>().AddRelativeForce(flapForceDown, ForceMode.Acceleration);
			yield return new WaitForSeconds(flapDur);
		}
		leftHand.GetComponent<Rigidbody>().useGravity = true;
		rightHand.GetComponent<Rigidbody>().useGravity = true;
		leftHand.GetComponent<Collider>().enabled = true;
		rightHand.GetComponent<Collider>().enabled = true;
		isPlayingAction = false;
	}

	public void PlayFlyAction()
	{
		if (!isPlayingAction && bossState != 0 && bossState != BossState.Recovering && isBossDrasticEffect)
		{
			actionTimer = nextRandomActionWait;
			isPlayingAction = true;
			StopCoroutine("PlayFlyActionEnum");
			StartCoroutine("PlayFlyActionEnum");
		}
	}

	public void PlayStopFlyAction()
	{
		StopCoroutine("PlayFlyActionEnum");
	}

	private IEnumerator PlayFlyActionEnum()
	{
		Vector3 flapForceUp = new Vector3(0f, 200f, 0f);
		Vector3 flapForceDown = new Vector3(0f, -100f, 0f);
		float flapDur = 0.1f;
		float numFlaps = 10f;
		float expressionDur = flapDur * 2f * numFlaps;
		SetBossExpressionWithSound(BossExpression.Puke, BossSound.LongLaugh, expressionDur);
		leftHand.GetComponent<Rigidbody>().useGravity = false;
		rightHand.GetComponent<Rigidbody>().useGravity = false;
		leftHand.GetComponent<Collider>().enabled = false;
		for (int i = 0; (float)i < numFlaps; i++)
		{
			leftHand.GetComponent<Rigidbody>().AddRelativeForce(flapForceUp, ForceMode.Acceleration);
			rightHand.GetComponent<Rigidbody>().AddRelativeForce(flapForceUp, ForceMode.Acceleration);
			yield return new WaitForSeconds(flapDur);
			leftHand.GetComponent<Rigidbody>().AddRelativeForce(flapForceDown, ForceMode.Acceleration);
			rightHand.GetComponent<Rigidbody>().AddRelativeForce(flapForceDown, ForceMode.Acceleration);
			yield return new WaitForSeconds(flapDur);
		}
		leftHand.GetComponent<Rigidbody>().useGravity = true;
		rightHand.GetComponent<Rigidbody>().useGravity = true;
		leftHand.GetComponent<Collider>().enabled = true;
		isPlayingAction = false;
	}

	public void PlayFatFoodExplosionAction()
	{
		if (!isPlayingAction && bossState != 0 && bossState != BossState.Recovering)
		{
			actionTimer = 2f;
			isPlayingAction = true;
			SetBossExpression(BossExpression.Sad, iForceExpressionChange: true, 2f);
			canChangeBodySize = false;
			StopCoroutine("FatFoodExplosionHelper");
			StartCoroutine("FatFoodExplosionHelper");
		}
	}

	protected IEnumerator FatFoodExplosionHelper()
	{
		yield return new WaitForSeconds(1.95f);
	}

	public void PlayHideBossAndCreateGutsAction()
	{
		StartCoroutine(HideBossHelper(3f));
	}

	protected IEnumerator HideBossHelper(float hideTime)
	{
		yield return new WaitForSeconds(hideTime);
	}

	public void PlayBossCryAction()
	{
		if (!isPlayingAction && bossState != 0 && bossState != BossState.Recovering)
		{
			actionTimer = 2f;
			isPlayingAction = true;
			SetBossExpression(BossExpression.Puke, iForceExpressionChange: true, 2f);
			if (psTearsPrefab != null)
			{
				GameObject gameObject = UnityEngine.Object.Instantiate(psTearsPrefab, head.transform.position + Vector3.forward * -0.7f, head.transform.rotation);
				AttachToBoss(gameObject, head.gameObject);
			}
		}
	}

	public void PlayBossTurnsIntoMonsterAction(GameObject prefabToAttachToHead)
	{
		changeEntireBossColour(new Color(0.395f, 0.68f, 0.47f, 1f), 0.1f, dontHealColourUntilNextDeath: true);
		GameObject gameObject = null;
		if (prefabToAttachToHead != null)
		{
			gameObject = UnityEngine.Object.Instantiate(prefabToAttachToHead, head.gameObject.transform.position + Vector3.forward * 0.01f, head.gameObject.transform.rotation);
			gameObject.transform.localScale = base.transform.localScale;
			gameObject.transform.parent = head.gameObject.transform;
		}
		leftHand.gameObject.transform.localScale = Vector3.one * 1.7f;
		rightHand.gameObject.transform.localScale = Vector3.one * 1.7f;
		StartCoroutine(PlayBossTurnsIntoMonsterActionHelper(gameObject));
	}

	protected IEnumerator PlayBossTurnsIntoMonsterActionHelper(GameObject attachedToHeadObject)
	{
		while (bossState != 0 && bossState != BossState.Recovering)
		{
			yield return new WaitForSeconds(0.3f);
		}
		GHTool.ScaleTo(leftHand.gameObject, Vector3.one, 1f);
		GHTool.ScaleTo(rightHand.gameObject, Vector3.one, 1f);
		UnityEngine.Object.Destroy(attachedToHeadObject);
	}

	public void PlayDazzledAction()
	{
		if (!IsBossDead() && !isBossDrasticEffect)
		{
			SetBossExpression(BossExpression.Dazzled, iForceExpressionChange: true, 2f);
			PlaySound(BossSound.ShortLaugh0);
		}
	}

	public void PlayHmmAction()
	{
		if (!IsBossDead() && !isBossDrasticEffect)
		{
			SetBossExpression(BossExpression.Hmm, iForceExpressionChange: true, 1f);
		}
	}

	public void PlayPossessedAction()
	{
		if (!IsBossDead() && !isBossDrasticEffect)
		{
			StopCoroutine("PlayTwitchingActionEnum");
			StartCoroutine("PlayTwitchingActionEnum");
			SetBossExpression(BossExpression.Possessed, iForceExpressionChange: true, 2f);
			if (UnityEngine.Random.value < 0.5f)
			{
				PlaySound(BossSound.Possessed);
			}
			else
			{
				PlaySound(BossSound.Whacked);
			}
		}
	}

	public void PlayDumbAction()
	{
		if (!IsBossDead() && !isBossDrasticEffect)
		{
			SetBossExpression(BossExpression.DumbDumb, iForceExpressionChange: true, 1.2f);
			PlaySound(BossSound.Sputter);
		}
	}

	public void PlayWhackedAction()
	{
		if (!IsBossDead() && !isBossDrasticEffect)
		{
			SetBossExpression(BossExpression.Ehehe, iForceExpressionChange: true, 1.2f);
			PlaySound(BossSound.Whacked);
		}
	}

	public void PlaySoundAttackAction()
	{
		if (bossState != 0 && bossState != BossState.Recovering)
		{
			actionTimer = 2f;
			isPlayingAction = true;
			Color newColour = new Color(1f, 0.5f, 0.5f, 1f);
			PlayScene.instance.GetBoss().changeEntireBossColour(newColour, 0.5f, dontHealColourUntilNextDeath: true);
			SetBossExpression(BossExpression.Puke, iForceExpressionChange: true, actionTimer);
			if (psTearsPrefab != null)
			{
				GameObject gameObject = UnityEngine.Object.Instantiate(psTearsPrefab, head.transform.position + Vector3.back * 0.01f, head.transform.rotation);
				gameObject.transform.parent = head.transform;
			}
			if (!areLimbsFrozen)
			{
				areLimbsFrozen = true;
				leftHand.gameObject.transform.localRotation = Quaternion.AngleAxis(300f + body.gameObject.transform.localRotation.eulerAngles.z, Vector3.forward);
				rightHand.gameObject.transform.localRotation = Quaternion.AngleAxis(60f + body.gameObject.transform.localRotation.eulerAngles.z, Vector3.forward);
				leftHand.gameObject.transform.localPosition = leftHand.gameObject.transform.localPosition + Vector3.back * 0.1f;
				rightHand.gameObject.transform.localPosition = rightHand.gameObject.transform.localPosition + Vector3.back * 0.1f;
				leftHand.gameObject.GetComponent<Rigidbody>().constraints = (RigidbodyConstraints)120;
				rightHand.gameObject.GetComponent<Rigidbody>().constraints = (RigidbodyConstraints)120;
			}
			StopCoroutine("PlaySoundAttackActionEnum");
			StartCoroutine("PlaySoundAttackActionEnum", actionTimer);
		}
	}

	private IEnumerator PlaySoundAttackActionEnum(float duration)
	{
		yield return new WaitForSeconds(duration);
		PlayScene.instance.GetBoss().changeEntireBossColour(Vector4.one, 3f, dontHealColourUntilNextDeath: true);
		leftHand.gameObject.transform.localPosition = leftHand.gameObject.transform.localPosition + Vector3.back * -0.1f;
		rightHand.gameObject.transform.localPosition = rightHand.gameObject.transform.localPosition + Vector3.back * -0.1f;
		leftHand.gameObject.GetComponent<Rigidbody>().constraints = (RigidbodyConstraints)56;
		rightHand.gameObject.GetComponent<Rigidbody>().constraints = (RigidbodyConstraints)56;
		areLimbsFrozen = false;
	}

	public void HeadExplode()
	{
		if (!IsBossDead())
		{
			StartCoroutine(HeadExplodeEnum());
		}
	}

	public IEnumerator HeadExplodeEnum()
	{
		GHTool.ScaleTo(head.gameObject, Vector3.one * 1.5f, 2f);
		yield return new WaitForSeconds(1.95f);
		tk2dSprite[] children = head.GetComponentsInChildren<tk2dSprite>();
		for (int i = 0; i < children.Length; i++)
		{
			GHTool.FadeTo(children[i].gameObject, 0f, 0.1f);
		}
		GHTool.ScaleTo(head.gameObject, Vector3.one, 0.1f);
		yield return new WaitForSeconds(2f);
		for (int j = 0; j < children.Length; j++)
		{
			GHTool.FadeTo(children[j].gameObject, 1f, 0.1f);
		}
	}

	public void AddCrownToBoss(float iCoins, float iDiamonds)
	{
		pushCoinReward += iCoins;
		pushDiamondReward += iDiamonds;
		if (!hasCrown)
		{
			hasCrown = true;
			MAX_HP = GameModel.instance.serverVars.instantBattleHP;
			ReviveBoss();
			crownGO = UnityEngine.Object.Instantiate(Resources.Load("Misc/CrownPrefab")) as GameObject;
			crownGO.transform.parent = head.transform;
			crownGO.transform.rotation = head.transform.rotation;
			crownGO.transform.localPosition = new Vector3(0f, 0f, -0.01f);
			StartCoroutine(ShowCrownText());
		}
	}

	private IEnumerator ShowCrownText()
	{
		yield return new WaitForSeconds(0.1f);
		ShowText(Localization.GetLocalizedString(214));
		if (!isPlayingAction)
		{
			isPlayingAction = true;
			StopCoroutine("EndAnimationSoon");
			StartCoroutine("EndAnimationSoon");
		}
	}

	private IEnumerator EndAnimationSoon()
	{
		yield return new WaitForSeconds(1f);
		isPlayingAction = false;
	}

	protected void RemoveCrownFromBoss()
	{
		hasCrown = false;
		pushCoinReward = 0f;
		pushDiamondReward = 0f;
		if (crownGO != null)
		{
			crownGO.transform.parent = null;
			Vector3 vector = Vector3.up * 10f;
			vector = crownGO.transform.rotation * vector;
			GHTool.MoveTo(crownGO, vector, 3.5f);
			StartCoroutine(KillCrownGOSoon());
		}
		MAX_HP = DEFAULT_MAX_HP;
	}

	private IEnumerator KillCrownGOSoon()
	{
		yield return new WaitForSeconds(1f);
		UnityEngine.Object.Destroy(crownGO);
	}

	public bool IsLimbSevered(BodyPartType iBodyPartType)
	{
		bool result = false;
		if ((int)iBodyPartType < limbSevered.Length)
		{
			result = limbSevered[(int)iBodyPartType];
		}
		return result;
	}

	public int DecapitateBoss(float iTime)
	{
		if (!GameModel.instance.CanDoBlood())
		{
			return 0;
		}
		if (!isBossDrasticEffect)
		{
			bool flag = false;
			int num = 1;
			while (!flag)
			{
				num = UnityEngine.Random.Range(0, allBodyParts.Length);
				if (num > 1)
				{
					flag = true;
				}
			}
			if (flag && decapitatedBody[num] != 1)
			{
				decapitatedBody[num] = 1;
				StartCoroutine(Decapitate(iTime, allBodyParts[num], num));
				return num;
			}
		}
		return 0;
	}

	public int DecapitateBoss(float iTime, BodyPartType iBodyPartID)
	{
		if (!GameModel.instance.CanDoBlood())
		{
			return 0;
		}
		if (iBodyPartID > BodyPartType.Body && decapitatedBody[(int)iBodyPartID] != 1 && !isBossDrasticEffect)
		{
			decapitatedBody[(int)iBodyPartID] = 1;
			StartCoroutine(Decapitate(iTime, allBodyParts[(int)iBodyPartID], (int)iBodyPartID));
			return (int)iBodyPartID;
		}
		return 0;
	}

	private IEnumerator Decapitate(float iTime, BodyPart iPart, int partID)
	{
		isBossDrasticEffect = true;
		GameObject partGO = iPart.gameObject;
		CapsuleCollider partCollider = partGO.GetComponent<CapsuleCollider>();
		partCollider.isTrigger = true;
		iPart.gameObject.GetComponent<Renderer>().enabled = false;
		yield return new WaitForSeconds(iTime);
		isBossDrasticEffect = false;
		partCollider.isTrigger = false;
		iPart.gameObject.GetComponent<Renderer>().enabled = true;
		decapitatedBody[partID] = 0;
		yield return new WaitForSeconds(0.2f);
	}

	public void DecapitateHead(float iTime)
	{
		if (!GameModel.instance.CanDoBlood())
		{
			return;
		}
		for (int i = 1; i < allBodyParts.Length; i++)
		{
			if (decapitatedBody[i] != 1)
			{
				decapitatedBody[i] = 1;
				StartCoroutine(Decapitate(iTime, allBodyParts[i], i));
			}
		}
	}

	public void SeverBossHeadOffScreen(float duration)
	{
		isBossDrasticEffect = true;
		SeverBossLimb(BodyPartType.Head);
		StopCoroutine("RepopHead");
		StartCoroutine(RepopHead(duration));
	}

	private IEnumerator RepopHead(float duration)
	{
		yield return new WaitForSeconds(duration);
		isBossDrasticEffect = false;
		AttachBossLimbs();
	}

	public void SeverBossLimb(BodyPartType bodyType)
	{
		SeverBossLimb(bodyType, doEvenIfDead: false);
	}

	public void SeverBossLimb(BodyPartType bodyType, bool doEvenIfDead)
	{
		SeverBossLimb(bodyType, Vector3.zero, isRelativeForce: false, doEvenIfDead);
	}

	public void SeverBossLimb(GameObject limbGO)
	{
		SeverBossLimb(limbGO, doEvenIfDead: false);
	}

	public void SeverBossLimb(GameObject limbGO, bool doEvenIfDead)
	{
		SeverBossLimb(limbGO, Vector3.zero, isRelativeForce: false, doEvenIfDead);
	}

	public void SeverBossLimb(GameObject limbGO, Vector3 iForce, bool isRelativeForce)
	{
		SeverBossLimb(limbGO, iForce, isRelativeForce, doEvenIfDead: false);
	}

	public void SeverBossLimb(GameObject limbGO, Vector3 iForce, bool isRelativeForce, bool doEvenIfDead)
	{
		if (GameModel.instance.CanDoBlood())
		{
			BodyPartType bodyType = BodyPartType.Body;
			if (limbGO == PlayScene.instance.GetCurrentBoss().head.gameObject)
			{
				bodyType = BodyPartType.Head;
			}
			else if (limbGO == PlayScene.instance.GetCurrentBoss().leftHand.gameObject)
			{
				bodyType = BodyPartType.LeftHand;
			}
			else if (limbGO == PlayScene.instance.GetCurrentBoss().rightHand.gameObject)
			{
				bodyType = BodyPartType.RightHand;
			}
			else if (limbGO == PlayScene.instance.GetCurrentBoss().leftFoot.gameObject)
			{
				bodyType = BodyPartType.LeftFoot;
			}
			else if (limbGO == PlayScene.instance.GetCurrentBoss().rightFoot.gameObject)
			{
				bodyType = BodyPartType.RightFoot;
			}
			SeverBossLimb(bodyType, iForce, isRelativeForce, doEvenIfDead);
		}
	}

	public void SeverBossLimb(BodyPartType bodyType, Vector3 iForce, bool isRelativeForce)
	{
		SeverBossLimb(bodyType, iForce, isRelativeForce, doEvenIfDead: false);
	}

	public void SeverBossLimb(BodyPartType bodyType, Vector3 iForce, bool isRelativeForce, bool doEvenIfDead)
	{
		SeverBossLimb(bodyType, iForce, isRelativeForce, doEvenIfDead, DEFAULT_LIMB_REATTACH_TIME + UnityEngine.Random.Range(-2f, 2f));
	}

	public void SeverBossLimb(BodyPartType bodyType, Vector3 iForce, bool isRelativeForce, bool doEvenIfDead, float timeToReattach)
	{
		if (!GameModel.instance.CanDoBlood())
		{
			return;
		}
		if (IsBossDead() && !doEvenIfDead)
		{
			Debug.LogWarning("don't sever limbs if dead, change deevenifdead to true in method call");
			return;
		}
		int num = 0;
		int num2 = 0;
		ConfigurableJoint configurableJoint = null;
		Transform transform = null;
		GameObject gameObject = null;
		bool flag = false;
		limbsSevered = true;
		isBossDrasticEffect = true;
		switch (bodyType)
		{
		case BodyPartType.Head:
			if (limbSevered[0])
			{
				flag = true;
			}
			else if (head != null)
			{
				configurableJoint = head.GetComponent<ConfigurableJoint>();
				transform = body.transform.Find("headJoint").transform;
				gameObject = head.gameObject;
				num = 0;
				num2 = 0;
			}
			break;
		case BodyPartType.LeftHand:
			if (limbSevered[1])
			{
				flag = true;
			}
			else if (leftHand != null)
			{
				configurableJoint = leftHand.GetComponent<ConfigurableJoint>();
				transform = body.transform.Find("leftHandJoint").transform;
				gameObject = leftHand.gameObject;
				num = 1;
				num2 = 1;
			}
			break;
		case BodyPartType.RightHand:
			if (limbSevered[2])
			{
				flag = true;
			}
			else if (rightHand != null)
			{
				configurableJoint = rightHand.GetComponent<ConfigurableJoint>();
				transform = body.transform.Find("rightHandJoint").transform;
				gameObject = rightHand.gameObject;
				num = 2;
				num2 = 3;
			}
			break;
		case BodyPartType.LeftFoot:
			if (limbSevered[3])
			{
				flag = true;
			}
			else if (leftFoot != null)
			{
				configurableJoint = leftFoot.GetComponent<ConfigurableJoint>();
				transform = body.transform.Find("leftFootJoint").transform;
				gameObject = leftFoot.gameObject;
				num = 3;
				num2 = 2;
			}
			break;
		case BodyPartType.RightFoot:
			if (limbSevered[4])
			{
				flag = true;
			}
			else if (rightFoot != null)
			{
				configurableJoint = rightFoot.GetComponent<ConfigurableJoint>();
				transform = body.transform.Find("rightFootJoint").transform;
				gameObject = rightFoot.gameObject;
				num = 4;
				num2 = 2;
			}
			break;
		}
		if (!flag && gameObject != null)
		{
			StartCoroutine(PlayBoneBreakSoundDelayed(0.18f, gameObject.gameObject.transform.position));
		}
		if (flag || !(configurableJoint != null))
		{
			return;
		}
		configurableJoint.xMotion = ConfigurableJointMotion.Free;
		configurableJoint.yMotion = ConfigurableJointMotion.Free;
		configurableJoint.angularZMotion = ConfigurableJointMotion.Free;
		configurableJoint.gameObject.GetComponent<Collider>().enabled = true;
		if (gameObject != null && gameObject.GetComponent<Rigidbody>() != null)
		{
			if (isRelativeForce)
			{
				gameObject.GetComponent<Rigidbody>().AddRelativeForce(iForce, ForceMode.Acceleration);
			}
			else
			{
				gameObject.GetComponent<Rigidbody>().AddForce(iForce, ForceMode.Acceleration);
			}
		}
		limbSevered[num] = true;
		Quaternion rotation = Quaternion.Euler(0f, 0f, (float)(90 * num2) + body.transform.eulerAngles.z);
		Quaternion rotation2 = Quaternion.Euler(0f, 0f, (float)(90 * num2) + gameObject.transform.eulerAngles.z);
		if (num == 0 && limbSeveredPS != null)
		{
			limbSeveredPSGO[num] = UnityEngine.Object.Instantiate(limbSeveredPS, transform.position + new Vector3(0f, 0f, 0.01f), rotation);
		}
		else if (limbSeveredPSSmall != null)
		{
			limbSeveredPSGO[num] = UnityEngine.Object.Instantiate(limbSeveredPSSmall, transform.position + new Vector3(0f, 0f, 0.01f), rotation);
		}
		if (limbSeveredPSLimb != null)
		{
			limbSeveredPSLimbGO[num] = UnityEngine.Object.Instantiate(limbSeveredPSLimb, transform.position + new Vector3(0f, 0f, 0.01f), rotation2);
		}
		if (limbSeveredPSGO[num] != null)
		{
			limbSeveredPSGO[num].transform.Rotate(new Vector3(270f, 0f, 0f));
			limbSeveredPSGO[num].transform.parent = transform;
		}
		if (limbSeveredPSLimbGO[num] != null)
		{
			limbSeveredPSLimbGO[num].transform.Rotate(new Vector3(90f, 0f, 0f));
			limbSeveredPSLimbGO[num].transform.parent = gameObject.transform;
		}
		if (timeToReattach > 0f)
		{
			StartCoroutine(TimedReattachLimb(gameObject.GetComponent<BodyPart>(), timeToReattach));
		}
	}

	private IEnumerator TimedReattachLimb(BodyPart iBodyPart, float time)
	{
		yield return new WaitForSeconds(time);
		AttachBossLimbs(iBodyPart);
	}

	private IEnumerator PlayBoneBreakSoundDelayed(float delay, Vector3 ipos)
	{
		yield return new WaitForSeconds(delay);
		if (UnityEngine.Random.value < 0.5f)
		{
			SoundManager.instance.PlaySound(SoundEnum.soundBoneBreak1, ipos);
		}
		else
		{
			SoundManager.instance.PlaySound(SoundEnum.soundBoneBreak1, ipos);
		}
	}

	public void DelayAttachBossLimbs(float delay)
	{
		StopCoroutine("DelayedAttachBossLimbs");
		StartCoroutine(DelayedAttachBossLimbs(delay));
	}

	private IEnumerator DelayedAttachBossLimbs(float delay)
	{
		yield return new WaitForSeconds(delay);
		AttachBossLimbs();
	}

	public void AttachBossLimbs(BodyPart iBodyPart)
	{
		int num = -1;
		if (iBodyPart.bodyPartType == BodyPartType.Head)
		{
			num = 0;
		}
		else if (iBodyPart.bodyPartType == BodyPartType.LeftHand)
		{
			num = 1;
		}
		else if (iBodyPart.bodyPartType == BodyPartType.RightHand)
		{
			num = 2;
		}
		else if (iBodyPart.bodyPartType == BodyPartType.LeftFoot)
		{
			num = 3;
		}
		else if (iBodyPart.bodyPartType == BodyPartType.RightFoot)
		{
			num = 4;
		}
		if (num < 0 || num > 4 || !limbSevered[num])
		{
			return;
		}
		StartCoroutine(makeBodyKinematic());
		iBodyPart.gameObject.GetComponent<ConfigurableJoint>().xMotion = ConfigurableJointMotion.Locked;
		iBodyPart.gameObject.GetComponent<ConfigurableJoint>().yMotion = ConfigurableJointMotion.Locked;
		iBodyPart.gameObject.GetComponent<ConfigurableJoint>().angularZMotion = ConfigurableJointMotion.Limited;
		if (limbSeveredPSGO[num] != null)
		{
			UnityEngine.Object.Destroy(limbSeveredPSGO[num]);
		}
		if (limbSeveredPSLimbGO[num] != null)
		{
			UnityEngine.Object.Destroy(limbSeveredPSLimbGO[num]);
		}
		limbSevered[num] = false;
		limbsSevered = false;
		isBossDrasticEffect = false;
		for (int i = 0; i < 5; i++)
		{
			if (limbSevered[i])
			{
				limbsSevered = true;
				isBossDrasticEffect = true;
				break;
			}
		}
	}

	public void AttachBossLimbs()
	{
		if (!limbsSevered)
		{
			return;
		}
		isBossDrasticEffect = false;
		StartCoroutine(makeBodyKinematic());
		for (int i = 0; i < 5; i++)
		{
			if (limbSevered[i])
			{
				GameObject gameObject = null;
				switch (i)
				{
				case 0:
					gameObject = head.gameObject;
					break;
				case 1:
					gameObject = leftHand.gameObject;
					break;
				case 2:
					gameObject = rightHand.gameObject;
					break;
				case 3:
					gameObject = leftFoot.gameObject;
					break;
				case 4:
					gameObject = rightFoot.gameObject;
					break;
				}
				if (gameObject != null)
				{
					gameObject.GetComponent<ConfigurableJoint>().xMotion = ConfigurableJointMotion.Locked;
					gameObject.GetComponent<ConfigurableJoint>().yMotion = ConfigurableJointMotion.Locked;
					gameObject.GetComponent<ConfigurableJoint>().angularZMotion = ConfigurableJointMotion.Limited;
				}
				if (limbSeveredPSGO[i] != null)
				{
					UnityEngine.Object.Destroy(limbSeveredPSGO[i]);
				}
				if (limbSeveredPSLimbGO[i] != null)
				{
					UnityEngine.Object.Destroy(limbSeveredPSLimbGO[i]);
				}
				limbSevered[i] = false;
			}
		}
		limbsSevered = false;
	}

	protected IEnumerator makeBodyKinematic()
	{
		body.GetComponent<Rigidbody>().isKinematic = true;
		yield return new WaitForSeconds(0.2f);
		body.GetComponent<Rigidbody>().isKinematic = false;
		yield return null;
	}

	public void addBulletHole(GameObject bodyPart)
	{
		if (GameModel.instance.CanDoBlood())
		{
			int num = UnityEngine.Random.Range(1, 100);
			if ((num < 40 && bossBulletHoles.Count < 15) || bossBulletHoles.Count < 1)
			{
				bossBulletHoles.Add(createBulletHole(bodyPart));
			}
		}
	}

	public GameObject createBulletHole(GameObject bodyPart)
	{
		if (!GameModel.instance.CanDoBlood())
		{
			return null;
		}
		GameObject gameObject = null;
		gameObject = UnityEngine.Object.Instantiate(bossBulletHolePrefab);
		gameObject.GetComponent<BulletHoleWeaponScript>().bulletHoleID = bossBulletHoles.Count;
		BulletHoleWeaponScript component = gameObject.GetComponent<BulletHoleWeaponScript>();
		component.removeBulletHole = (BulletHoleWeaponScript.RemoveBulletHole)Delegate.Combine(component.removeBulletHole, new BulletHoleWeaponScript.RemoveBulletHole(RemoveBulletHoleHandler));
		Vector3 localScale = gameObject.transform.localScale;
		float num = UnityEngine.Random.Range(0.2f, 0.5f);
		localScale.x *= num;
		localScale.y *= num;
		gameObject.transform.localScale = localScale;
		bool flag = true;
		while (flag)
		{
			if (bodyPart.name == "head")
			{
				Vector3 position = head.gameObject.transform.position;
				position.x += UnityEngine.Random.Range(-0.17f, 0.17f);
				position.y += UnityEngine.Random.Range(-0.17f, 0.17f);
				position.z = -0.51026f;
				gameObject.transform.position = position;
				if (GHTool.CheckMaxRange(gameObject, head.gameObject, 0.009999999776482582))
				{
					flag = false;
					gameObject.transform.parent = head.gameObject.transform;
				}
			}
			if (bodyPart.name != "head")
			{
				Vector3 position2 = body.gameObject.transform.position;
				position2.x += UnityEngine.Random.Range(-0.12f, 0.12f);
				position2.y += UnityEngine.Random.Range(-0.1f, 0.1f);
				position2.z = -0.51026f;
				gameObject.transform.position = position2;
				if (GHTool.CheckMaxRange(gameObject, body.gameObject, 0.009999999776482582))
				{
					flag = false;
					gameObject.transform.parent = body.gameObject.transform;
				}
			}
		}
		return gameObject;
	}

	public void RemoveBulletHoleHandler(int bulletHoleID)
	{
		bossBulletHoles.RemoveAt(bulletHoleID);
		for (int i = 0; i < bossBulletHoles.Count; i++)
		{
			bossBulletHoles[i].gameObject.GetComponent<BulletHoleWeaponScript>().bulletHoleID = i;
		}
	}

	private void StartRecording()
	{
		newTestRound = false;
		startTestTime = DateTime.Now;
		testDamageDone = 0f;
		testCoinEarnt = 0f;
	}

	private void PrintTestRecords()
	{
		newTestRound = true;
		double totalSeconds = (DateTime.Now - startTestTime).TotalSeconds;
		string text = "(Good)";
		string text2 = "(Good)";
		bool flag = true;
		bool flag2 = false;
		double num = (double)testCoinEarnt / totalSeconds;
		string text3 = "(Good)";
		WeaponLevel weaponLevel = GameModel.instance.GetWeaponInfo(PlayScene.instance.GetCurrentWeaponID()).weaponLevel;
		if (weaponLevel == WeaponLevel.Unlocked)
		{
			if (testCoinEarnt < 50f)
			{
				text = "([#fd3130]Too little[#FFFFFF])";
				flag2 = true;
			}
			else if (testCoinEarnt > 100f)
			{
				text = "([#fd3130]Too much[#FFFFFF])";
				flag2 = true;
			}
			if (num < 3.5)
			{
				text3 = "([#fd3130]Too little[#FFFFFF])";
			}
			else if (num > 6.5)
			{
				text3 = "([#fd3130]Too much[#FFFFFF])";
			}
		}
		else
		{
			if (testCoinEarnt < 100f)
			{
				text = "([#fd3130]Too little[#FFFFFF])";
				flag2 = true;
			}
			else if (testCoinEarnt > 150f)
			{
				text = "([#fd3130]Too much[#FFFFFF])";
				flag2 = true;
			}
			if (num < 6.800000190734863)
			{
				text3 = "([#fd3130]Too little[#FFFFFF])";
			}
			else if (num > 8.899999618530273)
			{
				text3 = "([#fd3130]Too much[#FFFFFF])";
			}
		}
		if (totalSeconds < 10.0)
		{
			text2 = "([#fd3130]Too Fast[#FFFFFF])";
			flag2 = true;
		}
		else if (totalSeconds > 20.0)
		{
			text2 = "([#fd3130]Too Long[#FFFFFF])";
			flag2 = true;
		}
		if (totalSeconds < 60.0 && (!flag || (flag && flag2)))
		{
			HUD.instance.panelModel.CreateAlertPanel(null, null, "Damage Stats", string.Concat("Weapon Level: [#000000]", weaponLevel, "[#FFFFFF] \nTime: [#000000]", totalSeconds.ToString("#.#"), "[#FFFFFF]s ", text2, "\nCoins: [#000000]", testCoinEarnt, "[#FFFFFF] ", text, "\nCoins/Sec: [#000000]", ((double)testCoinEarnt / totalSeconds).ToString("#.#"), "[#FFFFFF]", text3, "\nTotal Damage: ", testDamageDone, "\n"));
		}
	}
}
