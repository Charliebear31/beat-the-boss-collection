using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BossScript : MonoBehaviour
{
	public delegate void FNKillCountDelegate(int killCounter);

	public delegate void FNCountDownDelegate(float countDownTime);

	public delegate void HoppingLandedDelegate(BodyPart iBodyPart);

	public delegate void BossDeathDelegate(bool iIsDramaticKill, BossID iBossID, WeaponID iWeaponID, BodyPart iBodyPart);

	public delegate void BossWokeUpDelegate(BossID iBossID);

	private const float HEAD_STAND_UP_FORCE = 800f;

	private const float BODY_STAND_UP_FORCE = 450f;

	private const float SLOW_UPDATE_FREQUENCY = 10f;

	private float MAX_HP = 200f;

	private float DEAD_HP;

	private float BASE_FORCE = 100f;

	private float IDLE_ACTION_DURATION = 1f;

	private bool isOuchInCoolDown;

	private float OUCH_COOL_DOWN_DUR = 0.5f;

	public static float DEFAULT_EXPRESSION_DUR = 8f;

	private float DEFAULT_LIMB_REATTACH_TIME = 7f;

	public BossID bossID;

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

	private float defaultHealRate = 1f;

	private float currentHealRate = 1f;

	private float damageCount;

	private GameObject bossBubble;

	private AudioClip[] allBossSounds;

	private bool isBubbleInCD;

	private float SLOW_DELTA;

	public bool hasCrown;

	public float pushDiamondReward;

	public float pushCoinReward;

	private GameObject crownGO;

	public int fruitNinjaKillCount;

	public static FNKillCountDelegate fnKillCountDelegate;

	public static FNCountDownDelegate fnCountDownDelegate;

	public bool canFruitNinjaKill;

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

	private List<GameObject> bossZits = new List<GameObject>();

	private List<GameObject> bossBulletHoles = new List<GameObject>();

	protected bool healColourOnDeath;

	private bool newTestRound = true;

	private DateTime startTestTime = DateTime.Now;

	private float testDamageDone;

	private float testCoinEarnt;

	private WeaponID lastAttackedBossWeaponID = WeaponID.None;

	private BodyPart lastAttackedBossBodyPart;

	protected Color[] freezeWoundColor = new Color[3]
	{
		new Color(0.85f, 1f, 1f, 1f),
		new Color(0.75f, 1f, 1f, 1f),
		new Color(0.6f, 1f, 1f, 1f)
	};

	protected int freezeWoundLevel;

	protected float freezeWoundTimer;

	protected float freezeWoundResetTime = 5f;

	protected int iceBlockLevel;

	protected GameObject iceBlockGO;

	public static BossDeathDelegate bossDeathDelegate;

	public static BossWokeUpDelegate bossWokeUpDelegate;

	private WeaponID[] killStreak = new WeaponID[5];

	private bool stillElectrifying;

	private bool areLimbsFrozen;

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

	public GameObject psFatFoodExplodePrefab { get; set; }

	public GameObject psExplodePrefab { get; set; }

	public GameObject bossGutsPrefab { get; set; }

	public GameObject psTearsPrefab { get; set; }

	public GameObject bossZitPrefab { get; set; }

	public GameObject bossBulletHolePrefab { get; set; }

	public GameObject bossElectrifiedHeadPrefab { get; set; }

	public GameObject bossElectrifiedBodyPrefab { get; set; }

	public GameObject bossElectrifiedRightHandPrefab { get; set; }

	public GameObject bossElectrifiedRightFootPrefab { get; set; }

	public GameObject limbSeveredPS { get; set; }

	public GameObject limbSeveredPSSmall { get; set; }

	public GameObject limbSeveredPSLimb { get; set; }

	public GameObject iceBlockPrefab { get; set; }

	public AudioClip fruitNinjaExplosion { get; set; }

	public bool isFruitNinjaKill { get; private set; }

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
		HUD hUD = null;
		GameObject gameObject = GameObject.Find("HUD");
		if (gameObject != null)
		{
			hUD = gameObject.GetComponent<HUD>();
		}
		if (hUD != null)
		{
			fruitNinjaKillCount = hUD.KillCounter;
			if (fruitNinjaKillCount >= 8)
			{
				canFruitNinjaKill = true;
			}
			else
			{
				canFruitNinjaKill = false;
			}
		}
		else
		{
			fruitNinjaKillCount = 0;
			canFruitNinjaKill = false;
		}
	}

	private void Update()
	{
		UpdateBossState(Time.deltaTime);
	}

	private IEnumerator SlowUpdate(float iDelta)
	{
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
		bossBubble = UnityEngine.Object.Instantiate(bubblePrefab, Vector3.zero, Quaternion.identity) as GameObject;
		bossBubble.GetComponent<BubbleScript>().SetBossTransform(head.transform);
		bossBubble.collider.enabled = false;
		bossBubble.GetComponent<BubbleScript>().FadeOutText(0f);
	}

	protected virtual void OnDestroy()
	{
		UnityEngine.Object.Destroy(bossBubble);
	}

	public void InitScriptWithHP(float iHP)
	{
		bossState = BossState.Stand;
		nextRandomActionWait = GameModel.instance.serverVars.bossRandomActionWait;
		actionTimer = nextRandomActionWait;
		isPlayingAction = false;
		currentHP = iHP;
		lastUpdatedDieCount = GameModel.instance.GetBossDieCount(bossID);
		currentHealRate = defaultHealRate;
		allBodyParts = new BodyPart[GHConst.BODY_PART_TYPE_COUNT];
		allBodyParts[0] = head;
		allBodyParts[1] = body;
		allBodyParts[2] = leftHand;
		allBodyParts[3] = rightHand;
		allBodyParts[4] = leftFoot;
		allBodyParts[5] = rightFoot;
		MemorizeJoinLocations();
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
			return;
		}
		if (canFruitNinjaKill && !isFruitNinjaKill && currentHP > DEAD_HP && currentHP <= DEAD_HP + 30f)
		{
			currentHP = 200f;
			fruitNinjaKillCount = -1;
			canFruitNinjaKill = false;
			isFruitNinjaKill = true;
			DoFruitNinjaKill();
		}
		if (currentHP <= DEAD_HP)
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

	public void MakeBossKinematic(bool iIsKinematic)
	{
		head.rigidbody.isKinematic = iIsKinematic;
		body.rigidbody.isKinematic = iIsKinematic;
		leftFoot.rigidbody.isKinematic = iIsKinematic;
		rightFoot.rigidbody.isKinematic = iIsKinematic;
		leftHand.rigidbody.isKinematic = iIsKinematic;
		rightHand.rigidbody.isKinematic = iIsKinematic;
	}

	public void MoveBossTo(Vector3 pos)
	{
		Vector3 position = pos;
		position.z += head.transform.position.z - body.transform.position.z;
		head.transform.position = position;
		position = pos;
		position.z += leftFoot.transform.position.z - body.transform.position.z;
		leftFoot.transform.position = position;
		position = pos;
		position.z += rightFoot.transform.position.z - body.transform.position.z;
		rightFoot.transform.position = position;
		position = pos;
		position.z += leftHand.transform.position.z - body.transform.position.z;
		leftHand.transform.position = position;
		position = pos;
		position.z += rightHand.transform.position.z - body.transform.position.z;
		rightHand.transform.position = position;
		body.transform.position = pos;
	}

	public void SetBossVelocityTo(Vector3 vel)
	{
		head.rigidbody.velocity = vel;
		body.rigidbody.velocity = vel;
		rightFoot.rigidbody.velocity = vel;
		rightHand.rigidbody.velocity = vel;
		leftFoot.rigidbody.velocity = vel;
		leftHand.rigidbody.velocity = vel;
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
		body.transform.Find("headJoint").gameObject.AddComponent<FixedJoint>().connectedBody = body.rigidbody;
		body.transform.Find("leftHandJoint").gameObject.AddComponent<FixedJoint>().connectedBody = body.rigidbody;
		body.transform.Find("rightHandJoint").gameObject.AddComponent<FixedJoint>().connectedBody = body.rigidbody;
		body.transform.Find("leftFootJoint").gameObject.AddComponent<FixedJoint>().connectedBody = body.rigidbody;
		body.transform.Find("rightFootJoint").gameObject.AddComponent<FixedJoint>().connectedBody = body.rigidbody;
		leftHand.GetComponent<ConfigurableJoint>().connectedBody = body.transform.Find("leftHandJoint").rigidbody;
		rightHand.GetComponent<ConfigurableJoint>().connectedBody = body.transform.Find("rightHandJoint").rigidbody;
		head.GetComponent<ConfigurableJoint>().connectedBody = body.transform.Find("headJoint").rigidbody;
		leftFoot.GetComponent<ConfigurableJoint>().connectedBody = body.transform.Find("leftFootJoint").rigidbody;
		rightFoot.GetComponent<ConfigurableJoint>().connectedBody = body.transform.Find("rightFootJoint").rigidbody;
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
		if (bossState == BossState.Dead)
		{
		}
		if (bossState == BossState.Dead || bossState == BossState.Recovering)
		{
			return;
		}
		if (iWeaponID != WeaponID.None && iWeaponID != 0)
		{
			lastAttackedBossBodyPart = iBodyPart;
			lastAttackedBossWeaponID = iWeaponID;
		}
		LastAttack = iWeaponID;
		if (GameModel.instance.playerInfo.isLowHealingRate)
		{
			currentHP -= iDamageAmount * 0.8f;
		}
		else
		{
			currentHP -= iDamageAmount;
		}
		GameModel.instance.AddCoinsViaWeapon(iCoinPerHit);
		PlayScene.instance.DropCoinsOnGround(iDropCoinsOnGround);
		UpdateWoundSequence(iCanReverse: false);
		actionTimer = nextRandomActionWait;
		damageCount += iDamageAmount;
		ApplyWound(iDamageAmount, iWoundID, iWeaponID, iBodyPart, iCanSetExpression);
		if (GameModel.isTestMode)
		{
		}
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

	public virtual void WakeUpBoss(bool iIsRevived)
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
		lastUpdatedDieCount = GameModel.instance.GetBossDieCount(bossID);
		if (someJointBroken)
		{
			PlayScene.instance.SwitchBoss(bossID, body.transform.position);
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
			bossWokeUpDelegate(bossID);
		}
		UpdateHealRate();
	}

	private float GetCurrentWakeUpTime()
	{
		float num = GameModel.instance.playerInfo.level;
		float num2 = 15f;
		float num3 = 25f;
		if (num < num2)
		{
			num = num2;
		}
		else if (num > num3)
		{
			num = num3;
		}
		return num;
	}

	public void KillBoss()
	{
		KillBoss(iPrintWeaponBalanceStatsIfTestMode: true);
	}

	public void CallFNDelegate(int count)
	{
		fnKillCountDelegate(count);
	}

	public virtual void KillBoss(bool iPrintWeaponBalanceStatsIfTestMode)
	{
		currentHP = 0f;
		if (GameModel.instance.playerInfo.level >= 15)
		{
			fruitNinjaKillCount++;
			MonoBehaviour.print("fruitNinjaKillCount" + fruitNinjaKillCount);
			fnKillCountDelegate(fruitNinjaKillCount);
			if (fruitNinjaKillCount == 8)
			{
				canFruitNinjaKill = true;
			}
		}
		bool flag = false;
		if (GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective26).objectiveState == ObjectiveState.Showing)
		{
			GameModel.instance.CompleteObjective(ObjectiveID.Objective26);
		}
		if (GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective33).objectiveState == ObjectiveState.Showing && LastAttack == WeaponID.WaterGun)
		{
			GameModel.instance.CompleteObjective(ObjectiveID.Objective33);
		}
		if (GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective70).objectiveState == ObjectiveState.Showing)
		{
			for (int i = 0; i < killStreak.Length; i++)
			{
				if (killStreak[i] == WeaponID.StageWeapon)
				{
					killStreak[i] = LastAttack;
					if (i == 4)
					{
						GameModel.instance.CompleteObjective(ObjectiveID.Objective70);
					}
					break;
				}
				if (LastAttack == killStreak[i])
				{
					break;
				}
			}
		}
		GameModel.instance.adsHandler.TapjoyDoneActionKillBoss();
		if (!isFruitNinjaKill && UnityEngine.Random.value < GameModel.instance.serverVars.dramaticKillChance)
		{
			flag = true;
			PlayScene.instance.mainCameraScript.SetBoarderImage("whiteBorder");
			DoDramaticKill();
			if (!hasCrown)
			{
				PlayScene.instance.DropCoinsOnGround(GameModel.instance.serverVars.bossKillDramaticCoins);
			}
		}
		else
		{
			if (UnityEngine.Random.value < GameModel.instance.serverVars.bossGroanChance)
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
			if (!hasCrown)
			{
				PlayScene.instance.DropCoinsOnGround(GameModel.instance.serverVars.bossKillCoins);
			}
		}
		if (hasCrown)
		{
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
		GameModel.instance.AddXP(25f);
		SetBossExpression(BossExpression.Dead);
		bossState = BossState.Dead;
		canRecover = false;
		StopCoroutine("StartRecoveringSoon");
		StartCoroutine("StartRecoveringSoon");
		MakeLimbsLoose(iLoose: true);
		if (bossDeathDelegate != null)
		{
			bossDeathDelegate(flag || isFruitNinjaKill, bossID, lastAttackedBossWeaponID, lastAttackedBossBodyPart);
		}
		GameModel.instance.narrator.DoReviveTutorial();
		if (healColourOnDeath)
		{
			HealEntireBossColour(1.2f);
		}
		UpdateHealRate();
		if (GameModel.isWeaponBalaceMode)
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
			leftHand.collider.enabled = !iLoose;
			rightHand.collider.enabled = !iLoose;
			rightHand.GetComponent<ConfigurableJoint>().angularZLimit = angularZLimit;
		}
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
		if (GameModel.instance.playerInfo.isLowHealingRate)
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
		case WoundID.Cut:
		case WoundID.Burn:
		case WoundID.Shocked:
		case WoundID.Swollen:
		case WoundID.Bruise:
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
				if (iWoundID == WoundID.Freeze && iceBlockGO == null && freezeWoundColor != null && freezeWoundColor.Length > freezeWoundLevel)
				{
					changeEntireBossColour(freezeWoundColor[freezeWoundLevel], 1f, dontHealColourUntilNextDeath: true);
					freezeWoundLevel++;
				}
			}
			if (iWoundID == WoundID.Freeze && iceBlockGO == null)
			{
				if (freezeWoundTimer == 0f)
				{
					freezeWoundTimer = Time.time;
					StartCoroutine(FreezeWoundReset());
				}
				else
				{
					freezeWoundTimer = Time.time;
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
		case WoundID.Tickle:
			if (damageCount > 80f)
			{
				PlayLaughLongAction();
				ResetHitCount();
			}
			else if (UnityEngine.Random.value < 0.5f)
			{
				PlayLaughShort0Action();
			}
			else
			{
				PlayLaughShort1Action();
			}
			break;
		case WoundID.Bandage:
			if (iBodyPart != null && damageCount > 40f)
			{
				damageCount = 0f;
				BodyPart[] array = allBodyParts;
				foreach (BodyPart bodyPart in array)
				{
					if (decapitatedBody[(int)bodyPart.bodyPartType] != 1)
					{
						bodyPart.ApplyWound(iWoundID);
					}
					if (decapitatedBody[(int)bodyPart.bodyPartType] != 1)
					{
						flag = true;
					}
				}
			}
			if ((double)UnityEngine.Random.value < 0.7)
			{
				PlayRandomOuch(iCanSetExpression);
			}
			break;
		case WoundID.IceBlock:
			if (iceBlockGO == null)
			{
				iceBlockLevel = 0;
			}
			if (iceBlockPrefab != null && damageCount > 50f)
			{
				damageCount = 0f;
				if (iceBlockLevel == 0)
				{
					StartCoroutine(IceBlockLevelUp());
					leftFoot.GetComponent<ConfigurableJoint>().angularZMotion = ConfigurableJointMotion.Locked;
					rightFoot.GetComponent<ConfigurableJoint>().angularZMotion = ConfigurableJointMotion.Locked;
				}
				else if (iceBlockLevel == 1 && iceBlockGO != null)
				{
					StartCoroutine(IceBlockLevelUp());
					leftHand.GetComponent<ConfigurableJoint>().angularZMotion = ConfigurableJointMotion.Locked;
					rightHand.GetComponent<ConfigurableJoint>().angularZMotion = ConfigurableJointMotion.Locked;
				}
				else if (iceBlockLevel == 2 && iceBlockGO != null)
				{
					StartCoroutine(IceBlockLevelUp());
					head.GetComponent<ConfigurableJoint>().angularZMotion = ConfigurableJointMotion.Locked;
				}
				if (freezeWoundColor != null && freezeWoundColor.Length > iceBlockLevel)
				{
					changeEntireBossColour(freezeWoundColor[iceBlockLevel], 1f, dontHealColourUntilNextDeath: true);
				}
			}
			if (iceBlockLevel <= 2 && UnityEngine.Random.value < 0.5f)
			{
				PlayRandomOuch();
			}
			break;
		}
	}

	protected IEnumerator IceBlockLevelUp()
	{
		GameObject tempIceBlockGo = UnityEngine.Object.Instantiate(iceBlockPrefab, body.transform.position, Quaternion.identity) as GameObject;
		if (tempIceBlockGo != null)
		{
			tempIceBlockGo.GetComponent<tk2dSprite>().spriteId = tempIceBlockGo.GetComponent<tk2dSprite>().GetSpriteIdByName("Wound_IceBlock_" + iceBlockLevel);
			tempIceBlockGo.transform.parent = body.transform;
			tempIceBlockGo.transform.localPosition = new Vector3(0f, 0f, -0.1f - (float)iceBlockLevel * 0.01f);
			tempIceBlockGo.transform.localRotation = Quaternion.identity;
			tempIceBlockGo.GetComponent<tk2dSprite>().color = new Color(1f, 1f, 1f, 0f);
			GHTool.FadeTo(tempIceBlockGo, 1f, 1f);
		}
		yield return new WaitForSeconds(1f);
		if (iceBlockGO != null)
		{
			UnityEngine.Object.Destroy(iceBlockGO);
		}
		iceBlockGO = tempIceBlockGo;
		iceBlockLevel++;
		IceBlockDetonatableScript.iceBlockLevel = iceBlockLevel;
	}

	protected IEnumerator FreezeWoundReset()
	{
		do
		{
			yield return new WaitForSeconds(1f);
		}
		while (!(Time.time - freezeWoundResetTime > freezeWoundTimer) && !IsBossDead());
		changeEntireBossColour(Color.white, 0.5f, dontHealColourUntilNextDeath: true);
		freezeWoundLevel = 0;
		freezeWoundTimer = 0f;
	}

	public void ResetHitCount()
	{
		damageCount = 0f;
	}

	protected void DoDramaticKill()
	{
		StartCoroutine(DoDramaticKillEnum());
	}

	protected void DoFruitNinjaKill()
	{
		StartCoroutine(DoFruitNinjaKillEnum());
	}

	protected IEnumerator DoDramaticKillEnum()
	{
		GHTool.PlaySound(Sound.soundDramaticKill, base.transform.position, GameModel.bossVoiceVolume);
		PlayScene.instance.AlterTime(0.3f, 5f);
		PlayScene.instance.mainCameraScript.ZoomToTransform(0.5f, 1f, headTransform);
		yield return new WaitForSeconds(0.005f);
		body.rigidbody.AddForce(new Vector3((UnityEngine.Random.value - 0.5f) * 12000f, 24000f, 0f));
	}

	protected IEnumerator DoFruitNinjaKillEnum()
	{
		fnCountDownDelegate(4.6f);
		float chance = UnityEngine.Random.value;
		BossExpression newExpression = BossExpression.Sad;
		if (chance < 0.2f)
		{
			newExpression = BossExpression.Surprised;
		}
		else if (chance < 0.4f)
		{
			newExpression = BossExpression.Taunt;
		}
		else if (chance < 0.6f)
		{
			newExpression = BossExpression.Dizzy;
		}
		else if (chance < 0.8f)
		{
			newExpression = BossExpression.Ehehe;
		}
		SetBossExpression(newExpression, iForceExpressionChange: true, 1f);
		if (HUD.IsMenuOpen())
		{
			GHTool.hud.GetComponent<HUD>().CloseMenu();
		}
		GHTool.hud.GetComponent<HUD>().HideHeartButton();
		GHTool.hud.GetComponent<HUD>().HideRandomWeaponButton();
		GHTool.hud.GetComponent<HUD>().HideMenuButton();
		GHTool.hud.GetComponent<HUD>().HideCoinText();
		WeaponID oldWeapon = PlayScene.instance.GetCurrentWeaponID();
		PlayScene.instance.SelectWeapon(WeaponID.None);
		for (int iTouchIndex2 = 0; iTouchIndex2 <= 6; iTouchIndex2++)
		{
			PlayScene.instance.TouchEnded(iTouchIndex2, Vector3.zero, Vector3.zero);
		}
		PlayScene.instance.SelectWeapon(WeaponID.FruitNinja);
		GHTool.PlaySound(Sound.soundDramaticKill, base.transform.position, GameModel.bossVoiceVolume);
		PlayScene.instance.AlterTime(0.25f, 10f);
		Rigidbody[] bossParts = GetComponentsInChildren<Rigidbody>();
		for (int j = 0; j < bossParts.Length; j++)
		{
			bossParts[j].useGravity = false;
		}
		Vector3 centerHead = head.originalPosition;
		Vector3 centerBody = body.originalPosition;
		Vector3 centerLeftHand = leftHand.originalPosition;
		Vector3 centerRightHand = rightHand.originalPosition;
		Vector3 centerRightFoot = rightFoot.originalPosition;
		Vector3 centerLeftFoot = leftFoot.originalPosition;
		centerHead.z = head.gameObject.transform.localPosition.z;
		centerBody.z = body.gameObject.transform.localPosition.z;
		centerLeftHand.z = leftHand.gameObject.transform.localPosition.z;
		centerRightHand.z = rightHand.gameObject.transform.localPosition.z;
		centerRightFoot.z = rightFoot.gameObject.transform.localPosition.z;
		centerLeftFoot.z = leftFoot.gameObject.transform.localPosition.z;
		GHTool.MoveTo(head.gameObject, centerHead, 1.5f);
		GHTool.MoveTo(body.gameObject, centerBody, 1.5f);
		GHTool.MoveTo(leftHand.gameObject, centerLeftHand, 1.5f);
		GHTool.MoveTo(rightHand.gameObject, centerRightHand, 1.5f);
		GHTool.MoveTo(rightFoot.gameObject, centerRightFoot, 1.5f);
		GHTool.MoveTo(leftFoot.gameObject, centerLeftFoot, 1.5f);
		PlayScene.instance.mainCameraScript.SetBoarderImage("bloodBorder");
		PlayScene.instance.mainCameraScript.SetBorderColor(Color.white);
		PlayScene.instance.mainCameraScript.ZoomToTransform(0.6f, 0.4f, 3.5f, 0.5f, bodyTransform, iShowBorder: false, Color.white);
		yield return new WaitForSeconds(0.3f);
		SpringJoint hj2 = new SpringJoint();
		hj2 = body.gameObject.AddComponent<SpringJoint>();
		hj2.axis = Vector3.forward;
		hj2.spring = 425f;
		if (UnityEngine.Random.value > 0.5f)
		{
			body.rigidbody.AddTorque(0f, 0f, 5000f);
		}
		else
		{
			body.rigidbody.AddTorque(0f, 0f, -5000f);
		}
		PlayScene.instance.comboController.ShowText();
		yield return new WaitForSeconds(4.2f);
		PlayScene.instance.comboController.ShowFinalScore();
		for (int iTouchIndex = 0; iTouchIndex <= 6; iTouchIndex++)
		{
			PlayScene.instance.TouchEnded(iTouchIndex, Vector3.zero, Vector3.zero);
		}
		if (psFatFoodExplodePrefab != null && PlayScene.instance.comboController.GetComboCount() >= 75)
		{
			Vector3 dizzyPos = body.transform.position;
			dizzyPos.z -= 0.1f;
			UnityEngine.Object.Instantiate(psFatFoodExplodePrefab, dizzyPos, Quaternion.identity);
			PlayHideBossAndCreateGutsAction();
			GHTool.PlaySound(fruitNinjaExplosion, base.transform.position);
		}
		for (int i = 0; i < bossParts.Length; i++)
		{
			if (bossParts[i] != null)
			{
				bossParts[i].useGravity = true;
			}
		}
		hj2.breakForce = 0.01f;
		PlayScene.instance.SelectWeapon(WeaponID.None);
		PlayScene.instance.SelectWeapon(oldWeapon);
		PlayScene.instance.mainCameraScript.FadeBorderOut(1f);
		PlayScene.instance.mainCameraScript.SetBoarderImage("whiteBorder");
		isFruitNinjaKill = false;
		GHTool.hud.GetComponent<HUD>().ShowRandomWeaponButton();
		GHTool.hud.GetComponent<HUD>().ShowMenuButton();
		GHTool.hud.GetComponent<HUD>().ShowCoinText();
		GHTool.hud.GetComponent<HUD>().ShowHeartButton();
		KillBoss();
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
				SetBossExpressionWithSound(BossExpression.Angry, bossSound);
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
		return GameModel.instance.GetRandomBossText(iBossText);
	}

	public void SayRandomBossTextMadComment()
	{
		float value = UnityEngine.Random.value;
		BossTextID iBossText = BossTextID.MadComment;
		if (value < 0.5f)
		{
			StageID currentStageID = PlayScene.instance.GetCurrentStageID();
			object @enum = GHTool.GetEnum(typeof(BossTextID), currentStageID.ToString());
			if (@enum == null)
			{
				Debug.LogError("can't find " + currentStageID);
			}
			else
			{
				iBossText = (BossTextID)(int)@enum;
			}
		}
		BossExpression bossExpression = BossExpression.Angry;
		if (value < 0.1f)
		{
			bossExpression = BossExpression.Rage;
		}
		SetBossExpressionWithText(BossExpression.Angry, iBossText, DEFAULT_EXPRESSION_DUR);
	}

	public void SayRandomBossTextStartUp()
	{
		float value = UnityEngine.Random.value;
		BossTextID iBossText = BossTextID.StartUpComment;
		if (GameModel.language == Language.English && value < 0.25f)
		{
			StageID currentStageID = PlayScene.instance.GetCurrentStageID();
			object @enum = GHTool.GetEnum(typeof(BossTextID), currentStageID.ToString());
			if (@enum == null)
			{
				Debug.LogError("can't find " + currentStageID);
			}
			else
			{
				iBossText = (BossTextID)(int)@enum;
			}
		}
		if (bossID == BossID.BossCustom)
		{
			SetBossExpressionWithText(BossExpression.Angry, GameModel.instance.playerInfo.customBossName, DEFAULT_EXPRESSION_DUR);
		}
		else
		{
			SetBossExpressionWithText(BossExpression.Angry, iBossText, DEFAULT_EXPRESSION_DUR);
		}
	}

	public void SayCurrentRank(bool iSayLevledUp)
	{
		if (iSayLevledUp)
		{
			if (GameModel.language == Language.English)
			{
				ShowText(Localization.GetLocalizedString(28) + "\n" + Localization.GetLocalizedString(29) + "\n[#fa0d0d]" + GameModel.instance.playerInfo.GetFullRankTitle() + GHConst.EZ_TEXT_BOSS_TEXT + Localization.GetLocalizedString(119));
			}
		}
		else if (GameModel.language == Language.English)
		{
			ShowText(Localization.GetLocalizedString(30) + "\n[#fa0d0d]" + GameModel.instance.playerInfo.GetFullRankTitle() + GHConst.EZ_TEXT_BOSS_TEXT + Localization.GetLocalizedString(119));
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
			Debug.LogWarning("GH: boss trying to show an empty string");
		}
		else
		{
			if (GameModel.isPreReleaseBuild)
			{
				return;
			}
			if (bossBubble != null && !isBossDrasticEffect && !isFruitNinjaKill)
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

	private AudioClip GetOneSound(BossSound iBossSound)
	{
		AudioClip audioClip = allBossSounds[(int)iBossSound];
		if (audioClip == null)
		{
			audioClip = LoadOneSound(iBossSound);
		}
		return audioClip;
	}

	public bool DoUnrealisticSound()
	{
		return false;
	}

	public void PlaySound(BossSound iBossSound)
	{
		AudioClip audioClip = ((!DoUnrealisticSound()) ? GetOneSound(iBossSound) : GetOneSound(ConvertToUnRealistic(iBossSound)));
		if (audioClip != null)
		{
			GHTool.PlaySound(audioClip, PlayScene.instance.mainCamera.transform.position, GameModel.bossVoiceVolume);
		}
	}

	public BossSound ConvertToUnRealistic(BossSound iBossSound)
	{
		BossSound result = iBossSound;
		object @enum = GHTool.GetEnum(typeof(BossSound), iBossSound.ToString() + "_Unreal");
		if (@enum != null)
		{
			result = (BossSound)(int)@enum;
		}
		return result;
	}

	private AudioClip LoadOneSound(BossSound iBossSound)
	{
		AudioClip audioClip = Resources.Load("Audio/BossCommonSound/sound" + iBossSound) as AudioClip;
		if (audioClip == null)
		{
			string text = "BossJoe";
			if (bossID == BossID.BossCustom && GameModel.instance.playerInfo.customBossCostume == BossID.BossElla)
			{
				text = "BossElla";
			}
			else if (bossID == BossID.BossMoHoodie || bossID == BossID.BossMoArcade)
			{
				text = "BossMo";
			}
			else if (bossID == BossID.BossElla)
			{
				text = "BossElla";
			}
			audioClip = Resources.Load("Audio/" + text + "/sound" + iBossSound) as AudioClip;
		}
		if (audioClip == null && iBossSound != 0)
		{
			string text2 = "BossJoe";
			Debug.LogWarning("unable to load sound:Audio/" + text2 + "/sound" + iBossSound);
			audioClip = Resources.Load("Audio/" + text2 + "/sound" + iBossSound) as AudioClip;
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

	public virtual void SetBossExpression(BossExpression iExpression, bool iForceExpressionChange, float iResumeOriginalTime)
	{
		if ((bossState != 0 && bossState != BossState.Recovering && !isPlayingAction) || iForceExpressionChange)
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
		if (isPlayingAction || bossState == BossState.Dead || bossState == BossState.Recovering || isBossDrasticEffect || PlayScene.instance.isPlaySceneBlocked)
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
		if (GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective45).objectiveState == ObjectiveState.Showing)
		{
			GameModel.instance.CompleteObjective(ObjectiveID.Objective45);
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
			head.rigidbody.AddForce(0f, 800f * iDelta, 0f, ForceMode.Acceleration);
			body.rigidbody.AddForce(0f, 450f * iDelta, 0f, ForceMode.Acceleration);
		}
	}

	public void PlayWakeUpJumpAction()
	{
		head.rigidbody.AddForce(0f, 520f, 0f, ForceMode.Acceleration);
		body.rigidbody.AddForce(0f, 280f, 0f, ForceMode.Acceleration);
		actionTimer = nextRandomActionWait + 2f;
	}

	public void PlayJumpAction(bool iIsLeft)
	{
		float num = 125f;
		float y = UnityEngine.Random.Range(230, 300);
		if (iIsLeft)
		{
			num *= -1f;
		}
		head.rigidbody.AddForce(0f, y, 0f, ForceMode.Acceleration);
		body.rigidbody.AddForce(num, y, 0f, ForceMode.Acceleration);
		actionTimer = nextRandomActionWait + 2f;
	}

	public void PlayDance1Action()
	{
		StartCoroutine(PlayDance1ActionEnum());
		actionTimer = nextRandomActionWait + 2.5f;
	}

	private IEnumerator PlayDance1ActionEnum()
	{
		float xForce = 125f;
		float upForce = 110f;
		for (int i = 0; i < 5; i++)
		{
			xForce *= -1f;
			leftFoot.rigidbody.AddForce(xForce / 3f, upForce, 0f, ForceMode.Acceleration);
			rightFoot.rigidbody.AddForce(xForce / 3f, upForce, 0f, ForceMode.Acceleration);
			body.rigidbody.AddForce(xForce, upForce, 0f, ForceMode.Acceleration);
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
			leftFoot.gameObject.rigidbody.constraints = (RigidbodyConstraints)120;
			leftHand.gameObject.rigidbody.constraints = (RigidbodyConstraints)120;
			rightFoot.gameObject.rigidbody.constraints = (RigidbodyConstraints)120;
			rightHand.gameObject.rigidbody.constraints = (RigidbodyConstraints)120;
			StartCoroutine(PlayBossKickInTheNutsActionEnum(duration));
		}
	}

	private IEnumerator PlayBossKickInTheNutsActionEnum(float duration)
	{
		yield return new WaitForSeconds(duration);
		leftHand.gameObject.transform.localPosition = leftHand.gameObject.transform.localPosition + Vector3.back * -0.1f;
		rightHand.gameObject.transform.localPosition = rightHand.gameObject.transform.localPosition + Vector3.back * -0.1f;
		leftFoot.gameObject.rigidbody.constraints = (RigidbodyConstraints)56;
		leftHand.gameObject.rigidbody.constraints = (RigidbodyConstraints)56;
		rightFoot.gameObject.rigidbody.constraints = (RigidbodyConstraints)56;
		rightHand.gameObject.rigidbody.constraints = (RigidbodyConstraints)56;
	}

	public void KnockOutOfBoss(GameObject item)
	{
		GameObject gameObject = UnityEngine.Object.Instantiate(item) as GameObject;
		Vector3 position = head.transform.position;
		position.y += 0.18f;
		position.z = -0.54f;
		gameObject.transform.position = position;
		Vector3 vector = new Vector3(UnityEngine.Random.Range(-0.001f, 0.001f), UnityEngine.Random.Range(0f, 0.001f), 0f);
		gameObject.rigidbody.AddForce(vector * gameObject.rigidbody.mass, ForceMode.Acceleration);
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
		float originalBodyMass = body.rigidbody.mass;
		for (int i = 0; (float)i < numKicks; i++)
		{
			leftFoot.rigidbody.AddRelativeForce(forceLeft, ForceMode.Acceleration);
			yield return new WaitForSeconds(kickInterval);
			leftFoot.rigidbody.AddRelativeForce(forceLeft, ForceMode.Acceleration);
			yield return new WaitForSeconds(kickInterval);
			isPlayingAction = false;
			PlayHandFlappingAction(4);
			rightFoot.rigidbody.AddRelativeForce(forceRight, ForceMode.Acceleration);
			yield return new WaitForSeconds(kickInterval);
			rightFoot.rigidbody.AddRelativeForce(forceRight, ForceMode.Acceleration);
			yield return new WaitForSeconds(kickInterval);
		}
		body.rigidbody.mass = originalBodyMass;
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
		float originalBodyMass = body.rigidbody.mass;
		float originalHeadMass = head.rigidbody.mass;
		SetBossExpression(BossExpression.Taunt, iForceExpressionChange: true, expressionDur);
		if (UnityEngine.Random.value < 0.4f)
		{
			PlaySound(BossSound.Sputter);
		}
		body.rigidbody.mass = 50f;
		for (int i = 0; (float)i < numKicks; i++)
		{
			leftFoot.rigidbody.AddRelativeForce(forceLeft, ForceMode.Acceleration);
			yield return new WaitForSeconds(kickInterval);
			leftFoot.rigidbody.AddRelativeForce(forceLeft, ForceMode.Acceleration);
			yield return new WaitForSeconds(kickInterval);
			body.rigidbody.AddForce(forceUp, ForceMode.Acceleration);
			if (i >= 1)
			{
				leftHand.rigidbody.AddRelativeForce(0f, 100f, 0f, ForceMode.Acceleration);
				yield return new WaitForSeconds(kickInterval / 2f);
				rightHand.rigidbody.AddRelativeForce(0f, 100f, 0f, ForceMode.Acceleration);
			}
			rightFoot.rigidbody.AddRelativeForce(forceRight, ForceMode.Acceleration);
			yield return new WaitForSeconds(kickInterval);
			rightFoot.rigidbody.AddRelativeForce(forceRight, ForceMode.Acceleration);
			yield return new WaitForSeconds(kickInterval);
			body.rigidbody.AddForce(forceUp, ForceMode.Acceleration);
		}
		head.rigidbody.mass = originalHeadMass;
		body.rigidbody.mass = originalBodyMass;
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
		for (int i = 0; i < iNumberOfChews; i++)
		{
			if (!IsBossDead())
			{
				SetBossExpression(BossExpression.Angry, iForceExpressionChange: true);
				if (i < maxChewSoundCount)
				{
					PlaySound(BossSound.Eating);
				}
				yield return new WaitForSeconds(0.1f);
				SetBossExpression(BossExpression.Normal, iForceExpressionChange: true);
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
				zero.z -= 0.1f;
				GameObject gameObject = UnityEngine.Object.Instantiate(psPukePrefab, zero, Quaternion.identity) as GameObject;
				gameObject.transform.parent = head.transform;
				gameObject.transform.localPosition = zero;
			}
			SetBossExpression(BossExpression.Puke, iForceExpressionChange: true, 2f);
			PlaySound(BossSound.Puke);
		}
	}

	public void PlayDizzyAction()
	{
		if (!isPlayingAction && bossState != 0 && bossState != BossState.Recovering)
		{
			isPlayingAction = true;
			if (psDizzyPrefab != null)
			{
				Vector3 position = head.transform.position;
				position.y += 0.5f;
				position.z -= 0.5f;
				GameObject gameObject = UnityEngine.Object.Instantiate(psDizzyPrefab, position, Quaternion.identity) as GameObject;
				FollowTransformScript component = gameObject.GetComponent<FollowTransformScript>();
				component.SetFollowTransform(head.transform);
			}
			SetBossExpressionWithSound(BossExpression.Dizzy, BossSound.Dizzy, 2.8f);
		}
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
		SetBossExpressionWithTextAndSound(BossExpression.Laugh, BossTextID.NeedMoreCash, BossSound.ShortLaugh1, 0.3f);
	}

	public void PlayOuchAction()
	{
		if (!isPlayingAction && bossState != 0 && bossState != BossState.Recovering)
		{
			isPlayingAction = true;
			float value = UnityEngine.Random.value;
			BossSound iSound = ((value < 0.3f) ? BossSound.Ouch0 : ((value < 0.6f) ? BossSound.Ouch1 : ((!(value < 0.9f)) ? BossSound.Ouch3 : BossSound.Ouch2)));
			SetBossExpressionWithSound(BossExpression.Angry, iSound, 0.5f);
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
		GHTool.PlaySound(Sound.soundRevive1, GameModel.bossVoiceVolume);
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
			GameObject gameObject = UnityEngine.Object.Instantiate(psSpawnPrefab, position, Quaternion.identity) as GameObject;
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
		GHTool.SetNewColor(head.GetComponent<tk2dBaseSprite>(), color2);
	}

	public void PlayHopAction(Vector3 iHopForce)
	{
		if (!isPlayingAction && bossState != 0 && bossState != BossState.Recovering)
		{
			actionTimer = nextRandomActionWait;
			isPlayingAction = true;
			isHopping = true;
			head.rigidbody.AddRelativeForce(iHopForce, ForceMode.Acceleration);
			body.rigidbody.AddRelativeForce(iHopForce, ForceMode.Acceleration);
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

	public void PlayFruitNinjaAction()
	{
		if (isFruitNinjaKill || (!isPlayingAction && bossState != 0 && bossState != BossState.Recovering && !isBossDrasticEffect))
		{
			actionTimer = nextRandomActionWait;
			isPlayingAction = true;
			StopCoroutine("PlayFruitNinjaActionEnum");
			StartCoroutine("PlayFruitNinjaActionEnum");
		}
	}

	public void PlayTwitchingAction()
	{
		if (isFruitNinjaKill || (!isPlayingAction && bossState != 0 && bossState != BossState.Recovering && !isBossDrasticEffect))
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
		float originalFootMass = leftFoot.rigidbody.mass;
		float randNum = UnityEngine.Random.value;
		BossSound randomSound = ((randNum < 0.3f) ? BossSound.Ouch0 : ((randNum < 0.6f) ? BossSound.Ouch1 : ((!(randNum < 0.9f)) ? BossSound.Ouch3 : BossSound.Ouch2)));
		if (UnityEngine.Random.value > 0.6f)
		{
			SetBossExpressionWithSound(BossExpression.Rage, randomSound, 0.5f, iForced: true);
		}
		for (int i = 0; (float)i < numTwitches; i++)
		{
			head.rigidbody.AddRelativeForce(flapForceUp, ForceMode.Acceleration);
			body.rigidbody.AddRelativeForce(flapForceUp, ForceMode.Acceleration);
			leftHand.rigidbody.AddRelativeForce(flapForceDown, ForceMode.Acceleration);
			rightHand.rigidbody.AddRelativeForce(flapForceDown, ForceMode.Acceleration);
			yield return new WaitForSeconds(twitchDur);
			head.rigidbody.AddRelativeForce(flapForceDown, ForceMode.Acceleration);
			body.rigidbody.AddRelativeForce(flapForceDown, ForceMode.Acceleration);
			leftHand.rigidbody.AddRelativeForce(flapForceUp, ForceMode.Acceleration);
			rightHand.rigidbody.AddRelativeForce(flapForceUp, ForceMode.Acceleration);
			yield return new WaitForSeconds(twitchDur);
		}
		leftFoot.rigidbody.mass = originalFootMass;
		rightFoot.rigidbody.mass = originalFootMass;
		isPlayingAction = false;
	}

	private IEnumerator PlayTwitchingActionEnum()
	{
		Vector3 flapForceUp = new Vector3(30f, 90f, 0f);
		Vector3 flapForceDown = new Vector3(-30f, -110f, 0f);
		float twitchDur = 0.05f;
		float numTwitches = 12f;
		float expressionDur = twitchDur * 2f * numTwitches;
		float originalFootMass = leftFoot.rigidbody.mass;
		SetBossExpression(BossExpression.Dizzy, iForceExpressionChange: true, expressionDur);
		for (int i = 0; (float)i < numTwitches; i++)
		{
			head.rigidbody.AddRelativeForce(flapForceUp, ForceMode.Acceleration);
			body.rigidbody.AddRelativeForce(flapForceUp, ForceMode.Acceleration);
			leftHand.rigidbody.AddRelativeForce(flapForceDown, ForceMode.Acceleration);
			rightHand.rigidbody.AddRelativeForce(flapForceDown, ForceMode.Acceleration);
			yield return new WaitForSeconds(twitchDur);
			head.rigidbody.AddRelativeForce(flapForceDown, ForceMode.Acceleration);
			body.rigidbody.AddRelativeForce(flapForceDown, ForceMode.Acceleration);
			leftHand.rigidbody.AddRelativeForce(flapForceUp, ForceMode.Acceleration);
			rightHand.rigidbody.AddRelativeForce(flapForceUp, ForceMode.Acceleration);
			yield return new WaitForSeconds(twitchDur);
		}
		leftFoot.rigidbody.mass = originalFootMass;
		rightFoot.rigidbody.mass = originalFootMass;
		isPlayingAction = false;
	}

	public void StopElectrifiedAction()
	{
		stillElectrifying = false;
	}

	public void PlayElectrifiedAction(bool iPlayUntilStopped)
	{
		if (!isPlayingAction && bossState != 0 && bossState != BossState.Recovering)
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
		tk2dSprite headElectrified = (UnityEngine.Object.Instantiate(bossElectrifiedHeadPrefab) as GameObject).GetComponent<tk2dSprite>();
		tk2dSprite bodyElectrified = (UnityEngine.Object.Instantiate(bossElectrifiedBodyPrefab) as GameObject).GetComponent<tk2dSprite>();
		tk2dSprite leftHandElectrified = (UnityEngine.Object.Instantiate(bossElectrifiedRightHandPrefab) as GameObject).GetComponent<tk2dSprite>();
		tk2dSprite rightHandElectrified = (UnityEngine.Object.Instantiate(bossElectrifiedRightHandPrefab) as GameObject).GetComponent<tk2dSprite>();
		tk2dSprite leftFootElectrified = (UnityEngine.Object.Instantiate(bossElectrifiedRightFootPrefab) as GameObject).GetComponent<tk2dSprite>();
		tk2dSprite rightFootElectrified = (UnityEngine.Object.Instantiate(bossElectrifiedRightFootPrefab) as GameObject).GetComponent<tk2dSprite>();
		tk2dSprite[] allElectrifiedSprite = new tk2dSprite[6] { headElectrified, bodyElectrified, leftHandElectrified, rightHandElectrified, leftFootElectrified, rightFootElectrified };
		headElectrified.transform.parent = head.transform;
		bodyElectrified.transform.parent = body.transform;
		leftHandElectrified.transform.parent = leftHand.transform;
		rightHandElectrified.transform.parent = rightHand.transform;
		leftFootElectrified.transform.parent = leftFoot.transform;
		rightFootElectrified.transform.parent = rightFoot.transform;
		foreach (tk2dSprite onePart in allElectrifiedSprite)
		{
			onePart.transform.localPosition = new Vector3(0f, 0f, -0.54f - onePart.transform.parent.position.z);
			if (onePart == leftHandElectrified || onePart == leftFootElectrified)
			{
				onePart.transform.localScale = new Vector3(-1f, 1f, 1f);
			}
			onePart.transform.localRotation = Quaternion.identity;
		}
		StartCoroutine(BlinkElectrifiedPartsEnum(allElectrifiedSprite));
		Vector3 flapForceUp = new Vector3(30f, 90f, 0f);
		Vector3 flapForceDown = new Vector3(-30f, -110f, 0f);
		float twitchDur = 0.07f;
		float numTwitches = 12f;
		float expressionDur = twitchDur * 2f * numTwitches;
		float originalFootMass = leftFoot.rigidbody.mass;
		SetBossExpression(BossExpression.Dizzy, iForceExpressionChange: true, expressionDur);
		for (int i = 0; (float)i < numTwitches || stillElectrifying; i++)
		{
			head.rigidbody.AddRelativeForce(flapForceUp, ForceMode.Acceleration);
			body.rigidbody.AddRelativeForce(flapForceUp, ForceMode.Acceleration);
			leftHand.rigidbody.AddRelativeForce(flapForceDown, ForceMode.Acceleration);
			rightHand.rigidbody.AddRelativeForce(flapForceDown, ForceMode.Acceleration);
			yield return new WaitForSeconds(twitchDur);
			head.rigidbody.AddRelativeForce(flapForceDown, ForceMode.Acceleration);
			body.rigidbody.AddRelativeForce(flapForceDown, ForceMode.Acceleration);
			leftHand.rigidbody.AddRelativeForce(flapForceUp, ForceMode.Acceleration);
			rightHand.rigidbody.AddRelativeForce(flapForceUp, ForceMode.Acceleration);
			yield return new WaitForSeconds(twitchDur);
		}
		leftFoot.rigidbody.mass = originalFootMass;
		rightFoot.rigidbody.mass = originalFootMass;
		isPlayingAction = false;
	}

	private IEnumerator BlinkElectrifiedPartsEnum(tk2dSprite[] iAllElectrifiedSprite)
	{
		int numBlinks = 8;
		float stayIn = 0.14f;
		float stayOut = 0.09f;
		for (int i = 0; i < numBlinks || stillElectrifying; i++)
		{
			yield return new WaitForSeconds(stayIn);
			for (int l = 0; l < iAllElectrifiedSprite.Length; l++)
			{
				iAllElectrifiedSprite[l].color = new Color(1f, 1f, 1f, 0.1f);
			}
			yield return new WaitForSeconds(stayOut);
			for (int k = 0; k < iAllElectrifiedSprite.Length; k++)
			{
				iAllElectrifiedSprite[k].color = new Color(1f, 1f, 1f, 1f);
			}
		}
		for (int j = 0; j < iAllElectrifiedSprite.Length; j++)
		{
			UnityEngine.Object.Destroy(iAllElectrifiedSprite[j].gameObject);
		}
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
		float originalFootMass = leftFoot.rigidbody.mass;
		SetBossExpressionWithSound(BossExpression.Laugh, BossSound.ShortLaugh0, expressionDur);
		BodyPart handBodyPart = rightHand;
		if (iIsLeftHand)
		{
			handBodyPart = leftHand;
		}
		handBodyPart.rigidbody.useGravity = false;
		handBodyPart.collider.enabled = false;
		leftFoot.rigidbody.mass = 100f;
		rightFoot.rigidbody.mass = 100f;
		for (int i = 0; (float)i < numWaves; i++)
		{
			handBodyPart.rigidbody.AddRelativeForce(flapForceUp, ForceMode.Acceleration);
			yield return new WaitForSeconds(waveDur);
			handBodyPart.rigidbody.AddRelativeForce(flapForceDown, ForceMode.Acceleration);
			yield return new WaitForSeconds(waveDur);
		}
		handBodyPart.rigidbody.useGravity = true;
		handBodyPart.collider.enabled = true;
		leftFoot.rigidbody.mass = originalFootMass;
		rightFoot.rigidbody.mass = originalFootMass;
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
		leftHand.rigidbody.useGravity = false;
		rightHand.rigidbody.useGravity = false;
		leftHand.collider.enabled = false;
		rightHand.collider.enabled = false;
		for (int i = 0; (float)i < numFlaps; i++)
		{
			leftHand.rigidbody.AddRelativeForce(flapForceUp, ForceMode.Acceleration);
			rightHand.rigidbody.AddRelativeForce(flapForceUp, ForceMode.Acceleration);
			yield return new WaitForSeconds(flapDur);
			leftHand.rigidbody.AddRelativeForce(flapForceDown, ForceMode.Acceleration);
			rightHand.rigidbody.AddRelativeForce(flapForceDown, ForceMode.Acceleration);
			yield return new WaitForSeconds(flapDur);
		}
		leftHand.rigidbody.useGravity = true;
		rightHand.rigidbody.useGravity = true;
		leftHand.collider.enabled = true;
		rightHand.collider.enabled = true;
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
		leftHand.rigidbody.useGravity = false;
		rightHand.rigidbody.useGravity = false;
		leftHand.collider.enabled = false;
		for (int i = 0; (float)i < numFlaps; i++)
		{
			leftHand.rigidbody.AddRelativeForce(flapForceUp, ForceMode.Acceleration);
			rightHand.rigidbody.AddRelativeForce(flapForceUp, ForceMode.Acceleration);
			yield return new WaitForSeconds(flapDur);
			leftHand.rigidbody.AddRelativeForce(flapForceDown, ForceMode.Acceleration);
			rightHand.rigidbody.AddRelativeForce(flapForceDown, ForceMode.Acceleration);
			yield return new WaitForSeconds(flapDur);
		}
		leftHand.rigidbody.useGravity = true;
		rightHand.rigidbody.useGravity = true;
		leftHand.collider.enabled = true;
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
		GHTool.ScaleTo(body.gameObject, Vector3.one * 2.8f, 2f);
		yield return new WaitForSeconds(1.95f);
		if (psFatFoodExplodePrefab != null)
		{
			Vector3 dizzyPos = Vector3.zero;
			dizzyPos.z -= 0.1f;
			GameObject explodePS = UnityEngine.Object.Instantiate(psFatFoodExplodePrefab, dizzyPos, Quaternion.identity) as GameObject;
			explodePS.transform.parent = body.transform;
			explodePS.transform.localPosition = dizzyPos;
		}
		canChangeBodySize = true;
		FatHitCount = 1;
		currentFatHitCount = 1;
		fatHitCountBeyondMax = 1;
		KillBoss();
		PlayHideBossAndCreateGutsAction();
	}

	public void PlayHideBossAndCreateGutsAction()
	{
		StartCoroutine(HideBossHelper(3f));
	}

	protected IEnumerator HideBossHelper(float hideTime)
	{
		tk2dSprite[] sprites2 = GetComponentsInChildren<tk2dSprite>();
		tk2dSprite[] array = sprites2;
		foreach (tk2dSprite sprite2 in array)
		{
			GHTool.FadeTo(sprite2.gameObject, 0f, 0.02f);
		}
		if (bossGutsPrefab != null && GameModel.IsRatedR())
		{
			UnityEngine.Object.Instantiate(bossGutsPrefab, body.gameObject.transform.position, Quaternion.AngleAxis(UnityEngine.Random.value * 360f, Vector3.forward));
		}
		GameObject CustomFaceGO = GameObject.Find("CustomFace");
		if (bossID == BossID.BossCustom && CustomFaceGO != null)
		{
			CustomFaceGO.SetActive(value: false);
		}
		yield return new WaitForSeconds(hideTime);
		if (bossID == BossID.BossCustom && CustomFaceGO != null)
		{
			CustomFaceGO.SetActive(value: true);
		}
		sprites2 = GetComponentsInChildren<tk2dSprite>();
		tk2dSprite[] array2 = sprites2;
		foreach (tk2dSprite sprite in array2)
		{
			GHTool.FadeTo(sprite.gameObject, 1f, 0.1f);
		}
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
				GameObject gameObject = UnityEngine.Object.Instantiate(psTearsPrefab, head.transform.position + Vector3.back * 0.01f, head.transform.rotation) as GameObject;
				gameObject.transform.parent = head.transform;
			}
			if (GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective44).objectiveState == ObjectiveState.Showing)
			{
				GameModel.instance.CompleteObjective(ObjectiveID.Objective44);
			}
		}
	}

	public void PlayBossTurnsIntoMonsterAction(GameObject prefabToAttachToHead)
	{
		changeEntireBossColour(new Color(0.395f, 0.68f, 0.47f, 1f), 0.1f, dontHealColourUntilNextDeath: true);
		GameObject gameObject = null;
		if (prefabToAttachToHead != null)
		{
			gameObject = UnityEngine.Object.Instantiate(prefabToAttachToHead, head.gameObject.transform.position + Vector3.forward * 0.01f, head.gameObject.transform.rotation) as GameObject;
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
				GameObject gameObject = UnityEngine.Object.Instantiate(psTearsPrefab, head.transform.position + Vector3.back * 0.01f, head.transform.rotation) as GameObject;
				gameObject.transform.parent = head.transform;
			}
			if (!areLimbsFrozen)
			{
				areLimbsFrozen = true;
				leftHand.gameObject.transform.localRotation = Quaternion.AngleAxis(300f + body.gameObject.transform.localRotation.eulerAngles.z, Vector3.forward);
				rightHand.gameObject.transform.localRotation = Quaternion.AngleAxis(60f + body.gameObject.transform.localRotation.eulerAngles.z, Vector3.forward);
				leftHand.gameObject.transform.localPosition = leftHand.gameObject.transform.localPosition + Vector3.back * 0.1f;
				rightHand.gameObject.transform.localPosition = rightHand.gameObject.transform.localPosition + Vector3.back * 0.1f;
				leftHand.gameObject.rigidbody.constraints = (RigidbodyConstraints)120;
				rightHand.gameObject.rigidbody.constraints = (RigidbodyConstraints)120;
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
		leftHand.gameObject.rigidbody.constraints = (RigidbodyConstraints)56;
		rightHand.gameObject.rigidbody.constraints = (RigidbodyConstraints)56;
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
		if (psExplodePrefab != null)
		{
			Vector3 dizzyPos = Vector3.zero;
			dizzyPos.z -= 0.1f;
			GameObject explodePS = UnityEngine.Object.Instantiate(psExplodePrefab, dizzyPos, Quaternion.identity) as GameObject;
			explodePS.transform.parent = head.transform;
			explodePS.transform.localPosition = dizzyPos;
		}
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
		hasCrown = true;
		pushCoinReward += iCoins;
		pushDiamondReward += iDiamonds;
		MonoBehaviour.print("adding crown to boss!");
		HealBoss();
		PlayReviveAction();
		crownGO = UnityEngine.Object.Instantiate(Resources.Load("MISC/CrownPrefab")) as GameObject;
		crownGO.transform.parent = head.transform;
		crownGO.transform.rotation = head.transform.rotation;
		crownGO.transform.localPosition = new Vector3(0f, 0f, -0.00999999f);
		StartCoroutine(ShowCrownText());
	}

	private IEnumerator ShowCrownText()
	{
		yield return new WaitForSeconds(0.1f);
		ShowText("Crowned Boss is in the house!");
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
	}

	private IEnumerator KillCrownGOSoon()
	{
		yield return new WaitForSeconds(1f);
		UnityEngine.Object.Destroy(crownGO);
	}

	public void FlattenBoss(float iTime)
	{
		if (bossState != BossState.Flatten && bossState != 0 && !isBossDrasticEffect && bossState != BossState.Recovering && leftFoot.transform.position.y < -0.6f)
		{
			StartCoroutine(Flatten(iTime));
			isBossDrasticEffect = true;
		}
	}

	private IEnumerator Flatten(float iTime)
	{
		for (int i = 0; i < allBodyParts.Length; i++)
		{
			BodyPart iPart = allBodyParts[i];
			Rigidbody iRigidbody = iPart.gameObject.GetComponent<Rigidbody>();
			iRigidbody.isKinematic = true;
		}
		base.gameObject.transform.RotateAround(leftFoot.transform.position, new Vector3(1f, 0f, 0f), 80f);
		bossState = BossState.Flatten;
		StartCoroutine(Unflatten(iTime));
		yield return new WaitForSeconds(0.5f);
	}

	private IEnumerator Unflatten(float iTime)
	{
		yield return new WaitForSeconds(iTime);
		base.gameObject.transform.RotateAround(leftFoot.transform.position, new Vector3(1f, 0f, 0f), -80f);
		base.transform.position = new Vector3(0f, 0f, -0.5f);
		for (int i = 0; i < allBodyParts.Length; i++)
		{
			BodyPart iPart = allBodyParts[i];
			Rigidbody iRigidbody = iPart.gameObject.GetComponent<Rigidbody>();
			iRigidbody.isKinematic = false;
		}
		if (bossState != 0 && bossState != BossState.Recovering)
		{
			bossState = BossState.Stand;
		}
		if (UnityEngine.Random.Range(0, 100) < 50)
		{
			PlayJumpAction(iIsLeft: true);
		}
		else
		{
			PlayJumpAction(iIsLeft: true);
		}
		isBossDrasticEffect = false;
		yield return new WaitForSeconds(0.5f);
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
		if (!GameModel.instance.serverVars.canCutLimbsAndBulletHoles)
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
		if (!GameModel.instance.serverVars.canCutLimbsAndBulletHoles)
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
		tk2dSprite partGraphic = iPart.gameObject.GetComponent<BodyPart>().GetBodyPartSprite();
		int savedSpriteID = partGraphic.spriteId;
		int ispriteID = partGraphic.GetSpriteIdByName("DefaultNone");
		partGraphic.spriteId = ispriteID;
		CapsuleCollider partCollider = partGO.GetComponent<CapsuleCollider>();
		partCollider.isTrigger = true;
		iPart.gameObject.renderer.enabled = false;
		yield return new WaitForSeconds(iTime);
		isBossDrasticEffect = false;
		partGraphic.spriteId = savedSpriteID;
		partCollider.isTrigger = false;
		iPart.gameObject.renderer.enabled = true;
		decapitatedBody[partID] = 0;
		yield return new WaitForSeconds(0.2f);
	}

	public void DecapitateHead(float iTime)
	{
		if (!GameModel.instance.serverVars.canCutLimbsAndBulletHoles)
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
		if (GameModel.instance.serverVars.canCutLimbsAndBulletHoles)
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
		if (isFruitNinjaKill || !GameModel.instance.serverVars.canCutLimbsAndBulletHoles)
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
		configurableJoint.gameObject.collider.enabled = true;
		if (gameObject != null && gameObject.rigidbody != null)
		{
			if (isRelativeForce)
			{
				gameObject.rigidbody.AddRelativeForce(iForce, ForceMode.Acceleration);
			}
			else
			{
				gameObject.rigidbody.AddForce(iForce, ForceMode.Acceleration);
			}
		}
		limbSevered[num] = true;
		Quaternion rotation = Quaternion.Euler(0f, 0f, (float)(90 * num2) + body.transform.eulerAngles.z);
		Quaternion rotation2 = Quaternion.Euler(0f, 0f, (float)(90 * num2) + gameObject.transform.eulerAngles.z);
		if (num == 0 && limbSeveredPS != null)
		{
			limbSeveredPSGO[num] = UnityEngine.Object.Instantiate(limbSeveredPS, transform.position + new Vector3(0f, 0f, 0.01f), rotation) as GameObject;
		}
		else if (limbSeveredPSSmall != null)
		{
			limbSeveredPSGO[num] = UnityEngine.Object.Instantiate(limbSeveredPSSmall, transform.position + new Vector3(0f, 0f, 0.01f), rotation) as GameObject;
		}
		if (limbSeveredPSLimb != null)
		{
			limbSeveredPSLimbGO[num] = UnityEngine.Object.Instantiate(limbSeveredPSLimb, transform.position + new Vector3(0f, 0f, 0.01f), rotation2) as GameObject;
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
			GHTool.PlaySound(Sound.soundBoneBreak1, ipos, 1f);
		}
		else
		{
			GHTool.PlaySound(Sound.soundBoneBreak2, ipos, 1f);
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
		if (isFruitNinjaKill)
		{
			return;
		}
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
		body.rigidbody.isKinematic = true;
		yield return new WaitForSeconds(0.2f);
		body.rigidbody.isKinematic = false;
		yield return null;
	}

	public void MakeBossFat()
	{
		MakeBossFat(10);
	}

	public void MakeBossFat(int fatFactor)
	{
		int num = (int)(1f / PercentageFatChangePerHit);
		FatHitCount += fatFactor;
		if (FatHitCount > num)
		{
			FatHitCount = num;
		}
		if (!isFat)
		{
			isFat = true;
			StartCoroutine(GrowFat());
		}
		if (FatHitCount - fatFactor == 0)
		{
			StartCoroutine(DecreaseTotalFatOverTime());
		}
	}

	public void MakeBossFat(int fatFactor, float growthRate, float reductionDelay, float reductionRate)
	{
		int num = (int)(1f / PercentageFatChangePerHit);
		FatHitCount += fatFactor;
		if (FatHitCount > num)
		{
			FatHitCount = num;
		}
		StartCoroutine(CustomBodySizeChange(growthRate, reductionDelay, reductionRate));
	}

	protected IEnumerator CustomBodySizeChange(float growthRate, float reductionDelay, float reductionRate)
	{
		if (!isFat)
		{
			isFat = true;
			StartCoroutine(GrowFat(growthRate));
			if (reductionDelay > 0f)
			{
				yield return new WaitForSeconds(reductionDelay);
				StartCoroutine(DecreaseTotalFatOverTime(reductionRate));
			}
		}
	}

	public void MemorizeJoinLocations()
	{
		for (int i = 0; i < allBodyPartJoints.Length; i++)
		{
			ref Vector3 reference = ref bodyPartLocations[i];
			reference = allBodyPartJoints[i].transform.localPosition;
			Quaternion localRotation = allBodyPartJoints[i].transform.localRotation;
			bodyPartRotations[i] = localRotation;
		}
	}

	public void RevertBossBodySize()
	{
		Vector3 localScale = body.gameObject.transform.localScale;
		localScale.x = 1f;
		localScale.y = 1f;
		localScale.z = 1f;
		body.gameObject.transform.localScale = localScale;
		for (int i = 0; i < bodyPartLocations.Length; i++)
		{
			Vector3 localPosition = bodyPartLocations[i];
			UnityEngine.Object.Destroy(allBodyPartJoints[i].GetComponent<FixedJoint>());
			FixedJoint fixedJoint = allBodyPartJoints[i].AddComponent<FixedJoint>();
			allBodyPartJoints[i].gameObject.transform.localPosition = localPosition;
			Quaternion localRotation = bodyPartRotations[i];
			allBodyPartJoints[i].gameObject.transform.localRotation = localRotation;
			fixedJoint.connectedBody = body.gameObject.GetComponent<Rigidbody>();
		}
		for (int j = 0; j < allBodyParts.Length; j++)
		{
			if (j != 1)
			{
				Vector3 localScale2 = allBodyParts[j].gameObject.transform.localScale;
				localScale2.x = 1f;
				localScale2.y = 1f;
				localScale2.z = 1f;
				allBodyParts[j].gameObject.transform.localScale = localScale2;
			}
		}
	}

	public void AdjustBossBodyFatness(float iPercentage)
	{
		if (!(iPercentage < 0f) && !(iPercentage > 1f))
		{
			Vector3 localScale = fatBossBodyScale - Vector3.one;
			localScale *= iPercentage;
			localScale += Vector3.one;
			body.gameObject.transform.localScale = localScale;
			Vector3 scale = fatBossHeadScale - Vector3.one;
			scale *= iPercentage;
			scale += Vector3.one;
			head.GetBodyPartSprite().scale = scale;
			head.hairGO.GetComponent<tk2dSprite>().scale = scale;
			if (head.faceAccessoryGO != null && head.faceAccessoryGO.GetComponent<tk2dSprite>() != null)
			{
				head.faceAccessoryGO.GetComponent<tk2dSprite>().scale = scale;
			}
			Vector3 localScale2 = fatBossFootScale - Vector3.one;
			localScale2 *= iPercentage;
			localScale2 += Vector3.one;
			leftFoot.gameObject.transform.localScale = localScale2;
			rightFoot.gameObject.transform.localScale = localScale2;
			FixedJoint fixedJoint = null;
			Vector3 localPosition = bodyPartLocations[3];
			localPosition.x -= moveFeetApartDistance * iPercentage;
			UnityEngine.Object.Destroy(allBodyPartJoints[3].GetComponent<FixedJoint>());
			fixedJoint = allBodyPartJoints[3].AddComponent<FixedJoint>();
			allBodyPartJoints[3].gameObject.transform.localPosition = localPosition;
			fixedJoint.connectedBody = body.gameObject.GetComponent<Rigidbody>();
			Vector3 localPosition2 = bodyPartLocations[4];
			localPosition2.x += moveFeetApartDistance * iPercentage;
			UnityEngine.Object.Destroy(allBodyPartJoints[4].GetComponent<FixedJoint>());
			fixedJoint = allBodyPartJoints[4].AddComponent<FixedJoint>();
			allBodyPartJoints[4].gameObject.transform.localPosition = localPosition2;
			fixedJoint.connectedBody = body.gameObject.GetComponent<Rigidbody>();
			Vector3 localScale3 = fatBossHandScale - Vector3.one;
			localScale3 *= iPercentage;
			localScale3 += Vector3.one;
			leftHand.gameObject.transform.localScale = localScale3;
			rightHand.gameObject.transform.localScale = localScale3;
			Vector3 localPosition3 = bodyPartLocations[1];
			localPosition3.x -= moveHandsApartDistance * iPercentage;
			UnityEngine.Object.Destroy(allBodyPartJoints[1].GetComponent<FixedJoint>());
			fixedJoint = allBodyPartJoints[1].AddComponent<FixedJoint>();
			allBodyPartJoints[1].gameObject.transform.localPosition = localPosition3;
			fixedJoint.connectedBody = body.gameObject.GetComponent<Rigidbody>();
			Vector3 localPosition4 = bodyPartLocations[2];
			localPosition4.x += moveHandsApartDistance * iPercentage;
			UnityEngine.Object.Destroy(allBodyPartJoints[2].GetComponent<FixedJoint>());
			fixedJoint = allBodyPartJoints[2].AddComponent<FixedJoint>();
			allBodyPartJoints[2].gameObject.transform.localPosition = localPosition4;
			fixedJoint.connectedBody = body.gameObject.GetComponent<Rigidbody>();
		}
	}

	protected IEnumerator GrowFat()
	{
		while (isFat)
		{
			yield return new WaitForSeconds(BodyFatChangeRate);
			if (canChangeBodySize)
			{
				if (FatHitCount > currentFatHitCount)
				{
					currentFatHitCount++;
				}
				else
				{
					currentFatHitCount--;
				}
				AdjustBossBodyFatness((float)currentFatHitCount * PercentageFatChangePerHit);
				if (currentFatHitCount <= 0)
				{
					isFat = false;
				}
			}
		}
	}

	protected IEnumerator GrowFat(float changeRate)
	{
		while (isFat)
		{
			yield return new WaitForSeconds(changeRate);
			if (FatHitCount > currentFatHitCount)
			{
				currentFatHitCount++;
			}
			else
			{
				currentFatHitCount--;
			}
			AdjustBossBodyFatness((float)currentFatHitCount * PercentageFatChangePerHit);
			if (currentFatHitCount <= 0)
			{
				isFat = false;
			}
		}
	}

	protected IEnumerator DecreaseTotalFatOverTime()
	{
		while (FatHitCount > 0)
		{
			yield return new WaitForSeconds(FatMetaboliseRate);
			if (FatHitCount > 0)
			{
				FatHitCount--;
			}
			if (FatHitCount <= 0)
			{
				RevertBossBodySize();
			}
		}
	}

	protected IEnumerator DecreaseTotalFatOverTime(float changeRate)
	{
		while (FatHitCount > 0)
		{
			yield return new WaitForSeconds(changeRate);
			if (FatHitCount > 0)
			{
				FatHitCount--;
			}
			if (FatHitCount <= 0)
			{
				RevertBossBodySize();
			}
		}
	}

	public void MakeBossFatWithChanceToPukeAndExplode(int fatFactor)
	{
		int num = (int)(1f / PercentageFatChangePerHit);
		fatHitCountBeyondMax += ((fatFactor + FatHitCount - num > 0) ? (fatFactor + FatHitCount - num) : 0);
		if (fatHitCountBeyondMax - (fatFactor + FatHitCount - num) <= 0 && fatFactor + FatHitCount - num > 0)
		{
			StartCoroutine(DecreaseTotalFatOverTime());
		}
		MonoBehaviour.print("Fat beyond max:" + fatHitCountBeyondMax);
		if (((fatHitCountBeyondMax >= 40 && fatHitCountBeyondMax <= 60) || (fatHitCountBeyondMax >= 90 && fatHitCountBeyondMax <= 110) || (fatHitCountBeyondMax >= 140 && fatHitCountBeyondMax <= 160) || (fatHitCountBeyondMax >= 190 && fatHitCountBeyondMax <= 210)) && !bossPukingBecauseFat)
		{
			bossPukingBecauseFat = true;
			StartCoroutine(MakeBossPukeBecauseFat());
		}
		if (fatHitCountBeyondMax > 250)
		{
			MonoBehaviour.print("boss food explode");
			PlayFatFoodExplosionAction();
			if (GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective14).objectiveState == ObjectiveState.Showing)
			{
				GameModel.instance.CompleteObjective(ObjectiveID.Objective14);
			}
		}
		MakeBossFat(fatFactor);
	}

	private IEnumerator MakeBossPukeBecauseFat()
	{
		PlayPukingAction();
		yield return new WaitForSeconds(2f);
		bossPukingBecauseFat = false;
		fatHitCountBeyondMax -= 20;
		FatHitCount -= 20;
	}

	private IEnumerator DecreaseBeyondMaxFatOverTime()
	{
		while (fatHitCountBeyondMax > 0)
		{
			yield return new WaitForSeconds(FatMetaboliseRate);
			fatHitCountBeyondMax--;
		}
	}

	public void addZits()
	{
		int num = UnityEngine.Random.Range(1, 100);
		if ((num < 40 && bossZits.Count < 10) || bossZits.Count < 1)
		{
			bossZits.Add(createZit());
		}
		else if (num < 77)
		{
			int index = UnityEngine.Random.Range(0, bossZits.Count);
			bossZits[index].GetComponent<BossZitWeaponScript>().GrowZit();
		}
	}

	public GameObject createZit()
	{
		GameObject gameObject = null;
		gameObject = UnityEngine.Object.Instantiate(bossZitPrefab) as GameObject;
		gameObject.GetComponent<BossZitWeaponScript>().zitID = bossZits.Count;
		BossZitWeaponScript component = gameObject.GetComponent<BossZitWeaponScript>();
		component.removeZit = (BossZitWeaponScript.RemoveZit)Delegate.Combine(component.removeZit, new BossZitWeaponScript.RemoveZit(RemoveZitHandler));
		bool flag = true;
		Vector3 localScale = gameObject.transform.localScale;
		if (UnityEngine.Random.Range(1, 10) > 5)
		{
			localScale.x *= -1f;
		}
		float num = UnityEngine.Random.Range(0.2f, 0.5f);
		localScale.x *= num;
		localScale.y *= num;
		gameObject.transform.localScale = localScale;
		while (flag)
		{
			Vector3 position = head.gameObject.transform.position;
			position.x += UnityEngine.Random.Range(-0.17f, 0.17f);
			position.y += UnityEngine.Random.Range(-0.17f, 0.01f);
			position.z += -0.03f;
			gameObject.transform.position = position;
			if (GHTool.CheckMaxRange(gameObject, head.gameObject, 0.17000000178813934))
			{
				flag = false;
			}
		}
		if (gameObject.transform.position.x < head.gameObject.transform.position.x)
		{
			gameObject.GetComponent<BossZitWeaponScript>().isLeft = true;
		}
		else
		{
			gameObject.GetComponent<BossZitWeaponScript>().isLeft = false;
		}
		gameObject.GetComponent<BossZitWeaponScript>().boss = this;
		gameObject.transform.parent = head.gameObject.transform;
		if (gameObject != null)
		{
			MonoBehaviour.print("zit created!");
		}
		return gameObject;
	}

	public void RemoveZitHandler(int zitID)
	{
		bossZits.RemoveAt(zitID);
		for (int i = 0; i < bossZits.Count; i++)
		{
			bossZits[i].gameObject.GetComponent<BossZitWeaponScript>().zitID = i;
		}
	}

	public void addBulletHole(GameObject bodyPart)
	{
		if (GameModel.instance.serverVars.canCutLimbsAndBulletHoles)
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
		if (!GameModel.instance.serverVars.canCutLimbsAndBulletHoles)
		{
			return null;
		}
		GameObject gameObject = null;
		gameObject = UnityEngine.Object.Instantiate(bossBulletHolePrefab) as GameObject;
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
				position.z += -0.03f;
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
				position2.z += -0.006f;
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
			else if (testCoinEarnt > 90f)
			{
				text = "([#fd3130]Too much[#FFFFFF])";
				flag2 = true;
			}
			if (num < 4.0)
			{
				text3 = "([#fd3130]Too little[#FFFFFF])";
			}
			else if (num > 6.0)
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
			if (num < 6.8)
			{
				text3 = "([#fd3130]Too little[#FFFFFF])";
			}
			else if (num > 8.9)
			{
				text3 = "([#fd3130]Too much[#FFFFFF])";
			}
		}
		if (totalSeconds < 13.0)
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
			GHTool.CreateAlertPanel(null, null, "Damage Stats", string.Concat("Weapon Level: ", weaponLevel, "\nTime: [#000000]", totalSeconds.ToString("#.#"), "[#FFFFFF]s ", text2, "\nCoins: [#000000]", testCoinEarnt, "[#FFFFFF] ", text, "\nCoins/Sec: [#000000]", ((double)testCoinEarnt / totalSeconds).ToString("#.#"), "[#FFFFFF]", text3, "\nTotal Damage: ", testDamageDone, "\n"));
		}
	}
}
