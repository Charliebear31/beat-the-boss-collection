using System;
using System.Collections;
using UnityEngine;

public class PlaySceneController : GHTouchableScene
{
	private const float SLOW_UPDATE_FREQUENCY = 5f;

	private const int HINT_DRAG = 0;

	private const int HINT_THUMBTACK = 1;

	private const int HINT_AIM = 2;

	private const int HINT_GARBAGE = 3;

	private const int HINT_BUY = 4;

	private const int HINT_UPGRADE = 5;

	private const int HINT_REVIVE = 6;

	private Camera HUDCamera;

	private Camera MainCamera;

	private WeaponType currentWeapon = WeaponType.None;

	private WeaponType previousWeapon = WeaponType.None;

	private WeaponController weaponController;

	private OfficeController officeController;

	public BossController bossRef;

	private GameObject halloweenOfficeDeco;

	public GameObject halloweenOfficeDecoPrefab;

	private bool needToDisplayHint = true;

	public float GRAVITY_FORCE = 39.8f;

	private int currentBossIndex = -1;

	private GHDraggableObject[] allGHDraggableObjects;

	private SpriteText hintText;

	private TextMesh hintTextTTF;

	private float SLOW_MOTION_RATE = 0.2f;

	private float SLOW_MOTION_COOL_DOWN = 0.4f;

	private float slowMotionTimer;

	private float SLOW_DELTA;

	private float ZOOM_OUT_SIZE;

	private float ZOOM_IN_SIZE;

	private bool canTouchNow;

	private float currentCameraSize;

	private float zoomSpeed;

	private bool useGravity = true;

	private bool isInitialWeaponSelect = true;

	private bool isDisplayingHint = true;

	private float coin2Amount = 10f;

	private float coin3Amount = 100f;

	private bool cameraIsOnPlayer;

	private float ZOOM_CAMERA_DUR = 0.8f;

	private bool needToMoveBlackCircle;

	private bool needToMoveSniperCircle;

	private Transform cameraFollowedPlayerTransform;

	protected override void Start()
	{
		base.Start();
		SpawnBoss(GameController.instance.saveFile.lastUsedCostume);
		hintText = (UnityEngine.Object.Instantiate(Resources.Load("Prefabs/MISC/HintTextPrefab") as GameObject, new Vector3(0f, 0.34f, 0f), Quaternion.identity) as GameObject).GetComponent<SpriteText>();
		allGHDraggableObjects = new GHDraggableObject[maxFingers + 1];
		weaponController = GameObject.Find("Controllers/PlaySceneController").GetComponent<WeaponController>();
		officeController = GameObject.Find("Controllers/PlaySceneController").GetComponent<OfficeController>();
		officeController.ChangeOffice(GameController.instance.saveFile.lastUsedOffice, iWithBrightLight: false);
		CheckForHalloweenDeco();
		if (GameController.instance.deviceType == DeviceType.iPhone)
		{
			HUDCamera = GameObject.Find("HUD Camera_IPHONE").GetComponent<Camera>();
		}
		else if (GameController.instance.deviceType == DeviceType.iPad)
		{
			HUDCamera = GameObject.Find("HUD Camera_IPAD").GetComponent<Camera>();
		}
		else if (GameController.instance.deviceType == DeviceType.Android)
		{
			HUDCamera = GameObject.Find("HUD Camera_IPHONE").GetComponent<Camera>();
		}
		float orthographicSize = 0f;
		MainCamera = Camera.main;
		if (GameController.instance.deviceType == DeviceType.iPhone)
		{
			ZOOM_OUT_SIZE = 2.680391f;
			ZOOM_IN_SIZE = 1.8f;
			orthographicSize = 2.680391f;
		}
		else if (GameController.instance.deviceType == DeviceType.iPad)
		{
			ZOOM_OUT_SIZE = 3.01f;
			ZOOM_IN_SIZE = 2.4f;
			orthographicSize = 3.01f;
		}
		else if (GameController.instance.deviceType == DeviceType.Android)
		{
			ZOOM_OUT_SIZE = 2.680391f;
			ZOOM_IN_SIZE = 1.8f;
			orthographicSize = 2.680391f;
		}
		HUDCamera.orthographicSize = orthographicSize;
		MainCamera.orthographicSize = ZOOM_OUT_SIZE;
		zoomSpeed = (ZOOM_OUT_SIZE - ZOOM_IN_SIZE) / ZOOM_CAMERA_DUR;
		SelectWeapon(GameController.instance.CurrentWeapon);
		if (officeController != null && officeController.currentOffice.GetOfficeWeaponByType(currentWeapon) != null)
		{
			SelectWeapon(WeaponType.None);
		}
		SLOW_DELTA = 0.2f;
		StartCoroutine(SlowUpdateIEnum(5f));
		MessageController.instance.Listen("MSG_SPAWN_BOSS", this);
		MessageController.instance.Listen("MSG_SELECT_WEAPON", this);
		MessageController.instance.Listen("MSG_SHOW_HINT", this);
		MessageController.instance.Listen("MSG_CREATE_COINS", this);
		MessageController.instance.Listen("MSG_CREATE_DIAMONDS", this);
		MessageController.instance.Listen("MSG_CHANGE_OFFICE", this);
		MessageController.instance.Listen("MSG_ZOOM_ON_BOSS", this);
		MessageController.instance.Listen("MSG_SNIPER_ZOOM", this);
		StartCoroutine("BeginTutorialSoon");
		StartCoroutine(ShowStartComment());
		StartCoroutine(AllowTouchingSoon());
		currentCameraSize = MainCamera.orthographicSize;
	}

	private IEnumerator ShowStartComment()
	{
		yield return new WaitForSeconds(0.5f);
		if (!GameController.instance.isSuperMode)
		{
			new MessageMakeBossTalk(BossText.StartUpComment, BossSound.None, BossExpression.Mad);
		}
	}

	private IEnumerator BeginTutorialSoon()
	{
		yield return new WaitForSeconds(5f);
		isDisplayingHint = false;
	}

	private IEnumerator AllowTouchingSoon()
	{
		yield return new WaitForSeconds(0.5f);
		canTouchNow = true;
	}

	private void testInputs()
	{
		if (Input.GetKeyDown("c"))
		{
			SpawnBoss(CostumeType.BossHeather);
		}
		if (Input.GetKeyDown("v"))
		{
			MonoBehaviour.print(DateTime.Now - DateTime.Today);
			MonoBehaviour.print("day:" + DateTime.Now.Day);
		}
		if (Input.GetKeyDown("o"))
		{
			MonoBehaviour.print("test o: test free coin task");
			GameController.instance.ShowFreeCoinsTasks(showOnlyTask: false);
		}
		if (Input.GetKeyDown("u"))
		{
			MonoBehaviour.print("test u: accept free coin task");
			GameController.instance.AcceptFreeCoinTask(iAccepted: true);
		}
		if (Input.GetKeyDown("i"))
		{
			MonoBehaviour.print("test i: reject free coin task");
			GameController.instance.AcceptFreeCoinTask(iAccepted: false);
		}
		if (Input.GetKeyDown("f"))
		{
			MonoBehaviour.print("test f: set expression angry");
			bossRef.SetBossExpression(BossExpression.Mad);
		}
		if (Input.GetKeyDown("g"))
		{
		}
		if (Input.GetKeyDown("h"))
		{
			MonoBehaviour.print("test h: hint on wall");
			ShowOneHint(3);
		}
		if (Input.GetKeyDown("s"))
		{
			GameController.instance.ghTool.PlaySlowMotion(2f);
		}
	}

	private IEnumerator SlowUpdateIEnum(float frequency)
	{
		while (base.gameObject.active)
		{
			SlowUpdate();
			yield return new WaitForSeconds(SLOW_DELTA);
		}
	}

	private void SlowUpdate()
	{
		DoTutorials();
	}

	protected override void Update()
	{
		base.Update();
		testInputs();
		UpdateCamera();
		if (GameController.instance.isTestMode)
		{
			if (Input.GetKeyDown("0"))
			{
				MonoBehaviour.print("testing 0: test crazy hair ");
				GameController.instance.currentBossRef.head.SetHairStyle(HairStyle.ShavedHair);
			}
			if (Input.GetKeyDown("1"))
			{
				MonoBehaviour.print("testing 1: selecting weapon shaver");
				SelectWeapon(WeaponType.Minigun);
			}
			else if (Input.GetKeyDown("2"))
			{
				MonoBehaviour.print("testing 2: test crazy hair");
				GameController.instance.currentBossRef.head.SetHairStyle(HairStyle.Afro);
			}
			else if (Input.GetKeyDown("3"))
			{
				MonoBehaviour.print("testing 3: get some coins");
				new MessageCreateCoins(18f);
			}
			else if (Input.GetKeyDown("4"))
			{
				MonoBehaviour.print("testing 4: make boss talk");
				new MessageMakeBossTalk(BossText.StartUpComment, BossSound.None, BossExpression.Mad, 1f);
			}
			else if (Input.GetKeyDown("7"))
			{
				MonoBehaviour.print("testing 5: post weapons");
				GameController.instance.ShowFreeCoinsTask("Do fb weapon!", FreeCoinsTaskType.postNewWeaponToFacebook);
			}
			else if (Input.GetKeyDown("6"))
			{
				MonoBehaviour.print("testing 6: show black foreground");
				GameController.instance.foregroundController.ShowDarkBackground(0.8f, 1f, 1f, 1f);
			}
		}
	}

	private void UpdateCamera()
	{
		Vector3 zero = Vector3.zero;
		if (cameraIsOnPlayer)
		{
			float zOOM_IN_SIZE = ZOOM_IN_SIZE;
			if (cameraFollowedPlayerTransform == null)
			{
				cameraFollowedPlayerTransform = GameController.instance.currentBossRef.head.transform;
			}
			zero = cameraFollowedPlayerTransform.position;
			zero.z = -12.32508f;
			if (currentCameraSize > zOOM_IN_SIZE)
			{
				currentCameraSize -= Time.deltaTime * zoomSpeed;
			}
			else
			{
				currentCameraSize = zOOM_IN_SIZE;
			}
			float num = 0f;
			float num2 = 0f;
			if (GameController.instance.deviceType == DeviceType.iPhone)
			{
				num = ZOOM_OUT_SIZE * (ZOOM_OUT_SIZE / currentCameraSize - 1f);
				num2 = num * 640f / 960f;
			}
			else if (GameController.instance.deviceType == DeviceType.iPad)
			{
				num = ZOOM_OUT_SIZE * (ZOOM_OUT_SIZE / currentCameraSize - 1f);
				num2 = num * 768f / 1024f;
			}
			else if (GameController.instance.deviceType == DeviceType.Android)
			{
				num = ZOOM_OUT_SIZE * (ZOOM_OUT_SIZE / currentCameraSize - 1f);
				num2 = num * 640f / 960f;
			}
			if (zero.x < 0f - num)
			{
				zero.x = 0f - num;
			}
			else if (zero.x > num)
			{
				zero.x = num;
			}
			if (zero.y < 0f - num2)
			{
				zero.y = 0f - num2;
			}
			else if (zero.y > num2)
			{
				zero.y = num2;
			}
			MainCamera.transform.position = zero;
		}
		else
		{
			float zOOM_IN_SIZE = ZOOM_OUT_SIZE;
			if (currentCameraSize < zOOM_IN_SIZE)
			{
				currentCameraSize += Time.deltaTime * zoomSpeed;
			}
			else
			{
				currentCameraSize = zOOM_IN_SIZE;
			}
		}
		MainCamera.orthographicSize = currentCameraSize;
		if (needToMoveBlackCircle)
		{
			GameObject blackCircle = GameController.instance.foregroundController.blackCircle;
			blackCircle.transform.localScale = new Vector3(currentCameraSize, currentCameraSize, currentCameraSize);
			Vector3 position = MainCamera.transform.position;
			position.z = blackCircle.transform.position.z;
			blackCircle.transform.position = position;
		}
	}

	protected override void FixedUpdate()
	{
		if (useGravity)
		{
			float y = Input.acceleration.y;
			float num = Input.acceleration.x;
			if (y > 0f)
			{
				num *= -1f;
			}
			Physics.gravity = new Vector3(num * GRAVITY_FORCE, 0f - GRAVITY_FORCE, 0f);
		}
		if (slowMotionTimer > 0f)
		{
			slowMotionTimer -= Time.fixedDeltaTime;
		}
	}

	public GameObject SpawnBoss(CostumeType iCostumeType)
	{
		return SpawnBoss(iCostumeType, GHConst.BOSS_SPAWN_POS);
	}

	private void CheckForHalloweenDeco()
	{
		bool flag = false;
		if (GameController.instance.currentBossRef != null && GameController.instance.currentBossRef.costumeType == CostumeType.BossVampireJoe && officeController != null && officeController.GetCurrentOfficeID() == Office.Joe)
		{
			flag = true;
		}
		if (flag)
		{
			if (halloweenOfficeDeco == null)
			{
				halloweenOfficeDeco = UnityEngine.Object.Instantiate(halloweenOfficeDecoPrefab, new Vector3(0f, 0f, 0.9148846f), Quaternion.identity) as GameObject;
			}
		}
		else
		{
			UnityEngine.Object.Destroy(halloweenOfficeDeco);
		}
	}

	public GameObject SpawnBoss(CostumeType iCostumeType, Vector3 iPosition, bool iForceSpawn, bool iResetPosition)
	{
		GameObject gameObject = null;
		bool flag = true;
		int deathsSinceHairStyleChange = 0;
		if (bossRef != null)
		{
			if (bossRef.head.hairStyle != HairStyle.ShavedHair)
			{
				gameObject = bossRef.head.crazyHairGO;
				if (bossRef.head.hairstyleChanged)
				{
					deathsSinceHairStyleChange = 1;
				}
				else
				{
					bossRef.head.deathsSinceHairStyleChange++;
					deathsSinceHairStyleChange = bossRef.head.deathsSinceHairStyleChange;
					if (bossRef.head.deathsSinceHairStyleChange > 3)
					{
						if (bossRef.head.crazyHairGO != null)
						{
							bossRef.head.GetComponent<BodyPartHead>().flyCrazyHairOut();
						}
						gameObject = null;
					}
				}
			}
			flag = iCostumeType != bossRef.costumeType;
		}
		float num = -1f;
		bool flag2 = false;
		if (bossRef == null)
		{
			flag2 = true;
		}
		if (!iForceSpawn && !flag2)
		{
			num = bossRef.currentHP;
			if (bossRef.bossState == BossState.Dead || bossRef.bossState == BossState.Recovering)
			{
				MonoBehaviour.print("Can't switch boss while he's dead.");
				return null;
			}
		}
		Vector3 position = Vector3.zero;
		Vector3 position2 = Vector3.zero;
		Vector3 position3 = Vector3.zero;
		Vector3 position4 = Vector3.zero;
		if (!flag2 && !iResetPosition)
		{
			position = bossRef.leftHand.transform.position;
			position2 = bossRef.leftFoot.transform.position;
			position3 = bossRef.rightHand.transform.position;
			position4 = bossRef.rightFoot.transform.position;
		}
		GameObject gameObject2 = ((iCostumeType == CostumeType.BossJoe) ? (Resources.Load("Prefabs/Boss/Joe_McLovin") as GameObject) : ((iCostumeType == CostumeType.BossDavid) ? (Resources.Load("Prefabs/Boss/David_Yamamoto") as GameObject) : ((iCostumeType == CostumeType.BossDmitry) ? (Resources.Load("Prefabs/Boss/Dmitry") as GameObject) : ((iCostumeType == CostumeType.BossRosenberg) ? (Resources.Load("Prefabs/Boss/Rosenberg") as GameObject) : ((iCostumeType == CostumeType.BossAmber) ? (Resources.Load("Prefabs/Boss/Amber") as GameObject) : ((iCostumeType == CostumeType.BossJin) ? (Resources.Load("Prefabs/Boss/Jin") as GameObject) : ((iCostumeType == CostumeType.BossHeather) ? (Resources.Load("Prefabs/Boss/Heather") as GameObject) : ((iCostumeType == CostumeType.BossVampireJoe) ? (Resources.Load("Prefabs/Boss/VampireJoe") as GameObject) : ((iCostumeType == CostumeType.BossSantaJoe) ? (Resources.Load("Prefabs/Boss/SantaJoe") as GameObject) : ((iCostumeType != CostumeType.BossOfficeJerk || !GameController.instance.saveFile.isOfficeJerkAvailable) ? (Resources.Load("Prefabs/Boss/Joe_McLovin") as GameObject) : (Resources.Load("Prefabs/Boss/OfficeJerk") as GameObject)))))))))));
		if (!flag2)
		{
			UnityEngine.Object.Destroy(bossRef.gameObject);
		}
		if (gameObject2 == null)
		{
			gameObject2 = Resources.Load("Prefabs/Boss/Joe_McLovin") as GameObject;
		}
		bossRef = (UnityEngine.Object.Instantiate(gameObject2, new Vector3(iPosition.x, iPosition.y, -0.5f), Quaternion.identity) as GameObject).GetComponent<BossController>();
		if (!flag2 && !iResetPosition)
		{
			bossRef.leftHand.transform.position = position;
			bossRef.leftFoot.transform.position = position2;
			bossRef.rightHand.transform.position = position3;
			bossRef.rightFoot.transform.position = position4;
		}
		currentBossIndex++;
		bossRef.setBossID(currentBossIndex);
		GameController.instance.currentBossRef = bossRef;
		if (num != -1f)
		{
			StartCoroutine(SetBossHP(bossRef, num));
		}
		if (gameObject != null && !flag)
		{
			bossRef.head.SetHairStyle(gameObject);
			bossRef.head.hairstyleChanged = false;
			bossRef.head.deathsSinceHairStyleChange = deathsSinceHairStyleChange;
		}
		CheckForHalloweenDeco();
		return bossRef.gameObject;
	}

	public GameObject SpawnBoss(CostumeType iCostumeType, Vector3 iPosition)
	{
		return SpawnBoss(iCostumeType, new Vector3(0f, 0f, 0f), iForceSpawn: false, iResetPosition: false);
	}

	private IEnumerator SetBossHP(BossController iBossRef, float iLastBossHP)
	{
		yield return new WaitForSeconds(0.001f);
		bossRef.currentHP = iLastBossHP;
	}

	private IEnumerator ShowReviveTextSoon()
	{
		yield return new WaitForSeconds(0.2f);
		new MessageMakeBossTalk(BossText.Revived, BossSound.None, BossExpression.Laugh);
	}

	public void SelectWeapon(WeaponType iWeapon)
	{
		if (iWeapon == WeaponType.Revive)
		{
			if (bossRef.bossState == BossState.Dead || bossRef.bossState == BossState.Recovering)
			{
				bossRef.ReviveBoss();
				new MessageAddHeart(-1);
				new MessageBringInReviveButton(isBringIn: false);
				GameController.instance.saveFile.revivesUsed++;
				StartCoroutine(ShowReviveTextSoon());
			}
			else
			{
				new MessageMakeBossTalk(BossText.NotDead, BossSound.None, BossExpression.Surprised);
			}
			return;
		}
		officeController.DeselectOfficeWeapon(currentWeapon);
		if (!isInitialWeaponSelect)
		{
			officeController.CheckAndHideWeapon(iWeapon);
		}
		else
		{
			isInitialWeaponSelect = false;
		}
		weaponController.SelectWeapon(iWeapon, currentWeapon);
		if (officeController != null && officeController.currentOffice != null && officeController.currentOffice.GetOfficeWeaponByType(currentWeapon) == null)
		{
			if (currentWeapon != iWeapon)
			{
				previousWeapon = currentWeapon;
			}
		}
		else if ((!(officeController != null) || !(officeController.currentOffice != null)) && currentWeapon != iWeapon)
		{
			previousWeapon = currentWeapon;
		}
		GameController.instance.PreviousWeapon = previousWeapon;
		currentWeapon = iWeapon;
		switch (iWeapon)
		{
		case WeaponType.Paper:
			GHUtility.PlaySound(Sound.soundPaper);
			break;
		case WeaponType.Phone:
			GHUtility.PlaySound(Sound.soundPhoneRing);
			break;
		case WeaponType.Handgun:
		case WeaponType.Magnum:
			GHUtility.PlaySound(Sound.soundGunReload1);
			break;
		case WeaponType.AK47:
			GHUtility.PlaySound(Sound.soundGunReload2);
			break;
		case WeaponType.Shotgun:
			GHUtility.PlaySound(Sound.soundGunReload3);
			break;
		}
		bossRef.ResetHitCount();
		GameController.instance.CurrentWeapon = currentWeapon;
	}

	public WeaponType GetCurrentWeapon()
	{
		return currentWeapon;
	}

	private IEnumerator HideHint(object iDur)
	{
		yield return new WaitForSeconds((float)iDur);
		if (GameController.instance.playerLanguage == Language.English)
		{
			FadeTextAlpha.Do(dest: new Color(hintText.Color.r, hintText.Color.g, hintText.Color.b, 0f), txt: hintText, mode: EZAnimation.ANIM_MODE.To, interp: EZAnimation.GetInterpolator(EZAnimation.EASING_TYPE.Linear), dur: 1f, delay: 0f, startDel: null, del: null);
		}
		yield return new WaitForSeconds(3f);
		isDisplayingHint = false;
	}

	private bool ShowOneHint(string iText, float iDur)
	{
		if (isDisplayingHint)
		{
			return false;
		}
		isDisplayingHint = true;
		Color dest = new Color(hintText.Color.r, hintText.Color.g, hintText.Color.b, 1f);
		FadeTextAlpha.Do(hintText, EZAnimation.ANIM_MODE.To, dest, EZAnimation.GetInterpolator(EZAnimation.EASING_TYPE.Linear), 1f, 0f, null, null);
		FontController fontController = GameController.instance.fontController;
		hintText.SetFont(fontController.GetHintFont(), fontController.GetHintMaterial());
		hintText.SetCharacterSize(fontController.GetHintFontSize());
		hintText.Text = iText;
		StopCoroutine("HideHint");
		StartCoroutine("HideHint", iDur);
		return true;
	}

	private bool ShowOneHint(int hintIndex)
	{
		return ShowOneHint(GameController.instance.GetHint(hintIndex), 7f);
	}

	private void DoTutorials()
	{
		if (isDisplayingHint)
		{
			return;
		}
		GameController instance = GameController.instance;
		if (instance.IsInTutorialSequence())
		{
			if (instance.GetTutorialCount(TutorialType.IntroDrag) < 1)
			{
				instance.IncrementTutorialCount(TutorialType.IntroDrag);
				ShowOneHint(0);
			}
			else if (instance.GetTutorialCount(TutorialType.IntroChooseThumbtack) < 1)
			{
				ShowOneHint(1);
			}
			else if (instance.GetTutorialCount(TutorialType.IntroAimWeapon) < 1)
			{
				instance.IncrementTutorialCount(TutorialType.IntroAimWeapon);
				ShowOneHint(2);
			}
			else if (instance.GetTutorialCount(TutorialType.IntroGarbage) < 1)
			{
				ShowOneHint(3);
			}
			else if (instance.GetTutorialCount(TutorialType.IntroBuyWeapon) < 1)
			{
				instance.IncrementTutorialCount(TutorialType.IntroBuyWeapon);
				ShowOneHint(4);
			}
		}
		else if (bossRef.bossState == BossState.Dead || bossRef.bossState == BossState.Recovering)
		{
			if (instance.GetTutorialCount(TutorialType.IntroRevive) < 1 && ShowOneHint(6))
			{
				instance.IncrementTutorialCount(TutorialType.IntroRevive);
			}
		}
		else if (instance.GetTutorialCount(TutorialType.IntroUpgrade) < 1 && instance.Coins > 1000f && ShowOneHint(5))
		{
			instance.IncrementTutorialCount(TutorialType.IntroUpgrade);
		}
	}

	protected override void touchBegan(int touchIndex, Vector3 touchPosition)
	{
		if (!canTouchNow || GameController.instance.ghTool.isInSlowMotion)
		{
			return;
		}
		GameObject gameObject = ScanHUDTouched(touchPosition);
		if (gameObject != null)
		{
			GameController.instance.hud.TouchBegan(touchIndex, touchPosition, gameObject);
			return;
		}
		bool isDragging = false;
		GameObject gameObject2 = PickObject(MainCamera, touchPosition);
		if (gameObject2 != null && !weaponPreventsDragging())
		{
			OfficeWeaponScript component = gameObject2.GetComponent<OfficeWeaponScript>();
			if (component != null)
			{
				component.OfficeWeaponAction();
				SelectWeapon(component.weaponType);
				return;
			}
		}
		if (isObjectDraggable(gameObject2) && !weaponPreventsDragging())
		{
			isDragging = true;
			GHDraggableObject gHDraggableObject = gameObject2.GetComponent("GHDraggableObject") as GHDraggableObject;
			if (!gHDraggableObject.isBeingDragged)
			{
				if (allGHDraggableObjects[touchIndex] != null)
				{
					allGHDraggableObjects[touchIndex].destryoDragger();
				}
				gHDraggableObject.touchBegan(touchPosition);
				allGHDraggableObjects[touchIndex] = gHDraggableObject;
			}
		}
		WeaponType iWeapon = currentWeapon;
		Vector3 iTouchBeganPosition = touchBeganPositions[touchIndex];
		Vector3 bodyPosition = bossRef.GetBodyPosition();
		Vector3 headPosition = bossRef.GetHeadPosition();
		TouchType iTouchType = TouchType.OnBegan;
		bool isTouchingBoss = false;
		BodyPart touchedBoss = null;
		if (allGHDraggableObjects[touchIndex] != null && allGHDraggableObjects[touchIndex].tag == "BodyPart")
		{
			isTouchingBoss = true;
			if (gameObject2 != null)
			{
				touchedBoss = gameObject2.GetComponent<BodyPart>();
			}
			weaponController.WeaponAction(iWeapon, iTouchBeganPosition, touchPosition, bodyPosition, headPosition, iTouchType, isTouchingBoss, touchedBoss, isDragging);
		}
		else
		{
			weaponController.WeaponAction(iWeapon, iTouchBeganPosition, touchPosition, bodyPosition, headPosition, iTouchType, isTouchingBoss, touchedBoss, isDragging);
		}
	}

	protected bool weaponPreventsDragging()
	{
		if (currentWeapon == WeaponType.PaintballGun || currentWeapon == WeaponType.BoxingGlove || currentWeapon == WeaponType.SniperRifle)
		{
			return true;
		}
		return false;
	}

	protected override void touchMoved(int touchIndex, Vector3 touchPosition)
	{
		if (canTouchNow && !GameController.instance.ghTool.isInSlowMotion)
		{
			bool isDragging = false;
			if (allGHDraggableObjects[touchIndex] != null)
			{
				allGHDraggableObjects[touchIndex].touchMoved(touchPosition);
				isDragging = true;
			}
			GameObject gameObject = ScanHUDTouched(touchPosition);
			if (gameObject != null)
			{
				GameController.instance.hud.TouchMoved(touchIndex, touchPosition, gameObject);
			}
			else if (allGHDraggableObjects[touchIndex] != null && allGHDraggableObjects[touchIndex].tag == "BodyPart")
			{
				weaponController.WeaponAction(currentWeapon, touchBeganPositions[touchIndex], touchPosition, bossRef.GetBodyPosition(), bossRef.GetHeadPosition(), TouchType.OnMoved, isTouchingBoss: true, allGHDraggableObjects[touchIndex].gameObject.GetComponent<BodyPart>(), isDragging);
			}
			else
			{
				weaponController.WeaponAction(currentWeapon, touchBeganPositions[touchIndex], touchPosition, bossRef.GetBodyPosition(), bossRef.GetHeadPosition(), TouchType.OnMoved, isTouchingBoss: false, null, isDragging);
			}
		}
	}

	protected override void touchEnded(int touchIndex, Vector3 touchPosition)
	{
		if (!canTouchNow)
		{
			return;
		}
		GameObject gameObject = ScanHUDTouched(touchPosition);
		if (gameObject != null)
		{
			GameController.instance.hud.TouchEnded(touchIndex, touchPosition, gameObject);
			for (int i = 0; i < maxFingers + 1; i++)
			{
				weaponController.WeaponDragEndedOnMenuButton(currentWeapon);
				if (allGHDraggableObjects[i] != null)
				{
					allGHDraggableObjects[i].touchEnded(touchPosition);
					allGHDraggableObjects[i] = null;
				}
			}
			return;
		}
		bool isDragging = false;
		if (allGHDraggableObjects[touchIndex] != null)
		{
			isDragging = true;
		}
		if (allGHDraggableObjects[touchIndex] != null && allGHDraggableObjects[touchIndex].tag == "BodyPart")
		{
			weaponController.WeaponAction(currentWeapon, touchBeganPositions[touchIndex], touchPosition, bossRef.GetBodyPosition(), bossRef.GetHeadPosition(), TouchType.OnEnded, isTouchingBoss: true, allGHDraggableObjects[touchIndex].gameObject.GetComponent<BodyPart>(), isDragging);
		}
		else
		{
			weaponController.WeaponAction(currentWeapon, touchBeganPositions[touchIndex], touchPosition, bossRef.GetBodyPosition(), bossRef.GetHeadPosition(), TouchType.OnEnded, isTouchingBoss: false, null, isDragging);
		}
		if (allGHDraggableObjects[touchIndex] != null)
		{
			allGHDraggableObjects[touchIndex].touchEnded(touchPosition);
			RemoveObjectFromArray(touchIndex);
		}
	}

	protected virtual void RemoveObjectFromArray(int iIndex)
	{
		allGHDraggableObjects[iIndex] = null;
		for (int i = iIndex + 1; i < maxFingers + 1; i++)
		{
			if (allGHDraggableObjects[i] != null)
			{
				allGHDraggableObjects[i - 1] = allGHDraggableObjects[i];
			}
		}
	}

	protected override void touchStationary(int touchIndex, Vector3 touchPosition)
	{
		if (canTouchNow && !GameController.instance.ghTool.isInSlowMotion)
		{
			bool isDragging = false;
			if (allGHDraggableObjects[touchIndex] != null)
			{
				isDragging = true;
			}
			GameObject gameObject = ScanHUDTouched(touchPosition);
			if (gameObject != null)
			{
				GameController.instance.hud.TouchStationary(touchIndex, touchPosition, gameObject);
			}
			else if (allGHDraggableObjects[touchIndex] != null && allGHDraggableObjects[touchIndex].tag == "BodyPart")
			{
				weaponController.WeaponAction(currentWeapon, touchBeganPositions[touchIndex], touchPosition, bossRef.GetBodyPosition(), bossRef.GetHeadPosition(), TouchType.OnStationary, isTouchingBoss: true, allGHDraggableObjects[touchIndex].gameObject.GetComponent<BodyPart>(), isDragging);
			}
			else
			{
				weaponController.WeaponAction(currentWeapon, touchBeganPositions[touchIndex], touchPosition, bossRef.GetBodyPosition(), bossRef.GetHeadPosition(), TouchType.OnStationary, isTouchingBoss: false, null, isDragging);
			}
		}
	}

	private void _SpawnBoss(MessageSpawnBoss msg)
	{
		SpawnBoss(msg.costumeType, msg.spawnPosition, msg.forceSpawn, msg.resetPosition);
	}

	private void _SelectWeapon(MessageSelectWeapon msg)
	{
		SelectWeapon(msg.weaponType);
	}

	private void _ChangeOffice(MessageChangeOffice msg)
	{
		if (officeController.currentOffice.GetOfficeWeaponByType(currentWeapon) != null)
		{
			SelectWeapon(WeaponType.None);
		}
		officeController.ChangeOffice(msg.storeItem);
		CheckForHalloweenDeco();
	}

	private void _ShowHint(MessageShowHint msg)
	{
		if (msg.hintID == -1)
		{
			if (ShowOneHint(msg.hintString, 7f) && msg.tutorialType != TutorialType.None)
			{
				GameController.instance.IncrementTutorialCount(msg.tutorialType);
			}
		}
		else if (ShowOneHint(msg.hintID) && msg.tutorialType != TutorialType.None)
		{
			GameController.instance.IncrementTutorialCount(msg.tutorialType);
		}
	}

	private IEnumerator CreateCoinsIEnum(MessageCreateCoins msg)
	{
		float coinAmountStillNeed = msg.coinAmount;
		GameObject coin1Prefab = Resources.Load("Prefabs/Weapon Prefabs/Coin1") as GameObject;
		GameObject coin2Prefab = Resources.Load("Prefabs/Weapon Prefabs/Coin2") as GameObject;
		GameObject coin3Prefab = Resources.Load("Prefabs/Weapon Prefabs/Coin3") as GameObject;
		int currentCoinCount = 0;
		while (coinAmountStillNeed > 0f)
		{
			GameObject randomPrefab2 = null;
			randomPrefab2 = ((currentCoinCount < 6) ? coin1Prefab : ((coinAmountStillNeed > coin3Amount) ? coin3Prefab : ((!(coinAmountStillNeed > coin2Amount)) ? coin1Prefab : coin2Prefab)));
			currentCoinCount++;
			CoinScript coinScript = randomPrefab2.GetComponent<CoinScript>();
			GHUtility.PlaySound(Sound.soundImpact16);
			Vector3 newPos = msg.position;
			if (msg.fromTransform == null)
			{
				if (bossRef != null)
				{
					newPos = bossRef.head.transform.position;
				}
			}
			else
			{
				newPos = msg.fromTransform.position;
			}
			newPos.y += 0.8f;
			newPos.z = -0.7f;
			GameObject oneCoin = UnityEngine.Object.Instantiate(randomPrefab2, newPos, Quaternion.identity) as GameObject;
			oneCoin.rigidbody.AddExplosionForce(400f * (Random.value * 0.5f + 0.5f), newPos, 2f, 2f);
			coinAmountStillNeed -= coinScript.coinAmount;
			yield return new WaitForSeconds(0.1f);
		}
	}

	private void _CreateCoins(MessageCreateCoins msg)
	{
		StartCoroutine(CreateCoinsIEnum(msg));
	}

	private IEnumerator CreateDiamondsIEnum(MessageCreateDiamonds msg)
	{
		float amountStillNeed = msg.diamondAmount;
		GameObject diamondPrefab = Resources.Load("Prefabs/Weapon Prefabs/DiamondPrefab") as GameObject;
		while (amountStillNeed > 0f)
		{
			DiamondScript diamondScript = diamondPrefab.GetComponent<DiamondScript>();
			GHUtility.PlaySound(Sound.soundImpact21);
			Vector3 newPos = msg.position;
			if (msg.fromTransform == null)
			{
				if (bossRef != null)
				{
					newPos = bossRef.head.transform.position;
				}
			}
			else
			{
				newPos = msg.fromTransform.position;
			}
			newPos.y += 0.8f;
			newPos.z = -0.7f;
			GameObject oneCoin = UnityEngine.Object.Instantiate(diamondPrefab, newPos, Quaternion.identity) as GameObject;
			oneCoin.rigidbody.AddExplosionForce(400f * (Random.value * 0.5f + 0.5f), newPos, 2f, 2f);
			amountStillNeed -= diamondScript.coinAmount;
			yield return new WaitForSeconds(0.1f);
		}
	}

	private void _CreateDiamonds(MessageCreateDiamonds msg)
	{
		StartCoroutine(CreateDiamondsIEnum(msg));
	}

	public void SetCameraFollowPlayer(bool iFollow, Transform iTransform)
	{
		cameraIsOnPlayer = iFollow;
		if (!iFollow)
		{
			Vector3 zero = Vector3.zero;
			zero.z = -12.32508f;
			GHUtility.MoveTo(MainCamera.gameObject, zero, ZOOM_CAMERA_DUR);
			GameController.instance.FadeBlackCircle(0f, ZOOM_CAMERA_DUR);
			StopCoroutine("StopBlackCircle");
			StartCoroutine("StopBlackCircle");
		}
		else
		{
			cameraFollowedPlayerTransform = iTransform;
			needToMoveBlackCircle = true;
			GameController.instance.FadeBlackCircle(0.8f, ZOOM_CAMERA_DUR);
		}
	}

	private IEnumerator StopBlackCircle()
	{
		yield return new WaitForSeconds(ZOOM_CAMERA_DUR);
		needToMoveBlackCircle = false;
	}

	public void _ZoomOnBoss(MessageZoomOnBoss msg)
	{
		if (!needToMoveSniperCircle)
		{
			SetCameraFollowPlayer(iFollow: true, msg.followTransform);
			StopCoroutine("StopFollowing");
			StartCoroutine("StopFollowing", msg.duration);
		}
	}

	private IEnumerator StopFollowing(float iDuration)
	{
		yield return new WaitForSeconds(iDuration);
		SetCameraFollowPlayer(iFollow: false, null);
	}

	public void _SniperZoom(MessageSniperZoom msg)
	{
		if (msg.zoomIn)
		{
			MonoBehaviour.print("Sniper Rifle Zoom In!");
		}
		else
		{
			MonoBehaviour.print("Sniper Rifle Zoom Out!");
		}
		SetCameraFollowSniper(msg.zoomIn, msg.followTransform);
	}

	public void SetCameraFollowSniper(bool iFollow, Transform iTransform)
	{
		cameraIsOnPlayer = iFollow;
		if (!iFollow)
		{
			Vector3 zero = Vector3.zero;
			zero.z = -12.32508f;
			GHUtility.MoveTo(MainCamera.gameObject, zero, ZOOM_CAMERA_DUR);
			useGravity = true;
			needToMoveSniperCircle = false;
		}
		else
		{
			cameraFollowedPlayerTransform = iTransform;
			useGravity = false;
			needToMoveSniperCircle = true;
		}
	}

	private bool isObjectDraggable(GameObject iObject)
	{
		if (iObject == null)
		{
			return false;
		}
		bool result = false;
		GHDraggableObject gHDraggableObject = iObject.GetComponent("GHDraggableObject") as GHDraggableObject;
		if ((bool)gHDraggableObject && gHDraggableObject.isDraggable)
		{
			result = true;
		}
		return result;
	}

	public Vector3 GetWorldPos(Vector2 screenPos)
	{
		Ray ray = MainCamera.ScreenPointToRay(screenPos);
		float distance = (0f - ray.origin.z) / ray.direction.z;
		return ray.GetPoint(distance);
	}

	public static GameObject PickObject(Camera iCamera, Vector2 screenPos)
	{
		Ray ray = iCamera.ScreenPointToRay(screenPos);
		LayerMask layerMask = 524288;
		if (Physics.Raycast(ray, out var hitInfo, float.PositiveInfinity, ~(int)layerMask))
		{
			GameObject gameObject = hitInfo.collider.gameObject;
			GHDraggableObject component = gameObject.GetComponent<GHDraggableObject>();
			OfficeWeaponScript component2 = gameObject.GetComponent<OfficeWeaponScript>();
			if (component != null)
			{
				return gameObject;
			}
			if (component2 != null)
			{
				return gameObject;
			}
			if (gameObject.layer == 8)
			{
				return gameObject;
			}
		}
		return null;
	}

	private GameObject ScanHUDTouched(Vector3 touchedPos)
	{
		GameObject result = null;
		GameObject gameObject = PickObject(HUDCamera, touchedPos);
		if (gameObject != null && gameObject.layer == 8)
		{
			result = gameObject;
		}
		return result;
	}
}
