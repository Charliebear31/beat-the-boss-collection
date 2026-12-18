using System;
using System.Collections;
using System.IO;
using UnityEngine;

public class PlayScene : MonoBehaviour
{
	private const int NUM_DOTS = 14;

	private static PlayScene sharedInstance;

	public GameObject fruitNinjaComboPrefab;

	protected GameObject comboText;

	public GameObject whitePlanePrefab;

	protected GameObject whitePlane;

	private BossHandler bossHandler;

	private WeaponManagerHandler weaponManagerHandler;

	private StageHandler stageHandler;

	private BundleHandler bundleHandler;

	private GameObject[] allTouchedGO;

	private DraggableObject[] allDraggableObjects;

	public GameObject dotPrefab;

	public bool forceStraightLineDots;

	public Transform allDotsContainer;

	private Transform[] allDots;

	private Vector2 currentDotsBeginPos;

	private bool isDraggingStageObject;

	private bool isInsertingCoins;

	public Camera mainCamera;

	public Camera HUDCamera;

	public Camera FPSCamera;

	public GameObject gameCoinPrefab;

	public GameObject gameDiamondPrefab;

	public GameObject gameHeartPrefab;

	public GameObject gameXpPrefab;

	public GameObject gameDropItemPrefab;

	private static int MAX_DROP_ITEMS = 50;

	private static int currentDropItemIndex = 0;

	private static StageDropItemScript[] allDropItems = new StageDropItemScript[MAX_DROP_ITEMS];

	public CameraScript mainCameraScript;

	private int MAX_PS = 10;

	private int currentPSCount;

	private float minPSDelta = 0.1f;

	private bool[] isPlaySceneBlockedArray;

	public bool isPlaySceneBlocked;

	public GameObject CustomBossCropper;

	public GameObject customBossLoadingScreenPrefab;

	private GameObject customBossLoadingScreenGO;

	public GameObject chestGamePrefab;

	public HUD hud;

	public bool isInSlowMotion;

	private bool isDotsDraggingFromCoins;

	public static PlayScene instance => sharedInstance;

	public ComboScript comboController { get; set; }

	public WhiteLightScript whiteLightController { get; set; }

	public void AlterTime(float multiplier, float duration)
	{
		if (isInSlowMotion)
		{
			StopCoroutine("RevertTime");
		}
		isInSlowMotion = true;
		Time.timeScale = multiplier;
		Time.fixedDeltaTime = 0.02f * Time.timeScale;
		float num = duration * Time.timeScale;
		StartCoroutine("RevertTime", num);
	}

	public void AlterTime(float multiplier, float duration, AudioClip soundStart, AudioClip soundEnd)
	{
		AlterTime(multiplier, duration);
	}

	private IEnumerator RevertTime(float iInterval)
	{
		yield return new WaitForSeconds(iInterval);
		Time.timeScale = 1f;
		Time.fixedDeltaTime = 0.02f * Time.timeScale;
		isInSlowMotion = false;
	}

	public void ZoomCameraToTransform(float iSize, float iDur, Transform iTransform)
	{
		mainCamera.GetComponent<CameraScript>().ZoomToTransform(iSize, iDur, iTransform);
	}

	protected void Awake()
	{
		sharedInstance = this;
		weaponManagerHandler = base.gameObject.GetComponent<WeaponManagerHandler>();
		bossHandler = base.gameObject.GetComponent<BossHandler>();
		stageHandler = base.gameObject.GetComponent<StageHandler>();
		bundleHandler = base.gameObject.GetComponent<BundleHandler>();
		if (weaponManagerHandler == null || stageHandler == null || bossHandler == null)
		{
			Debug.LogError("WeaponManagerHandler/BossHandler/StageHandler Component is freaking MISSING!");
		}
		allTouchedGO = new GameObject[PlaySceneController.maxFingers + 1];
		allDraggableObjects = new DraggableObject[PlaySceneController.maxFingers + 1];
		whitePlane = UnityEngine.Object.Instantiate(whitePlanePrefab) as GameObject;
		whiteLightController = whitePlane.GetComponent<WhiteLightScript>();
		comboText = UnityEngine.Object.Instantiate(fruitNinjaComboPrefab) as GameObject;
		comboController = comboText.GetComponent<ComboScript>();
		if (mainCamera != null && mainCameraScript == null)
		{
			mainCameraScript = mainCamera.GetComponent<CameraScript>();
		}
	}

	protected void Start()
	{
		if (hud == null)
		{
			GameObject gameObject = GameObject.Find("HUD");
			if (gameObject != null)
			{
				hud = gameObject.GetComponent<HUD>();
			}
		}
		GHTool.PlaySound(Sound.soundButtonClick);
		if (GameModel.screenRatio == ScreenRatio.iPad)
		{
			mainCamera.orthographicSize = 1.333f;
			HUDCamera.orthographicSize = 1.333f;
			FPSCamera.orthographicSize = 1.333f;
		}
		else
		{
			mainCamera.orthographicSize = 1f;
			HUDCamera.orthographicSize = 1f;
			FPSCamera.orthographicSize = 1f;
		}
		InitDots();
		BossScript.bossDeathDelegate = (BossScript.BossDeathDelegate)Delegate.Combine(BossScript.bossDeathDelegate, new BossScript.BossDeathDelegate(BossDeathHandler));
		PlayerInfo.updateXPDelegate = (PlayerInfo.UpdateXPDelegate)Delegate.Combine(PlayerInfo.updateXPDelegate, new PlayerInfo.UpdateXPDelegate(UpdateXPHandler));
		GHPluginHandler.photoChooserSucceededEvent += GotImageAndroid;
		GHPluginHandler.cameraPhotoSucceededEvent += GotImageAndroid;
		GHPluginHandler.photoChooserFailedEvent += FailedImageAndroid;
		GHPluginHandler.cameraPhotoFailedEvent += FailedImageAndroid;
		GameModel.instance.playerInfo.InitCustomBoss();
		InitCustomBossTexture();
		isPlaySceneBlockedArray = new bool[2];
		for (int i = 0; i < isPlaySceneBlockedArray.Length; i++)
		{
			isPlaySceneBlockedArray[i] = false;
		}
	}

	protected void Update()
	{
	}

	public void ResetPlayScene()
	{
		weaponManagerHandler.ResetWeapons();
		stageHandler.ResetStage();
		bossHandler.ResetBosses(iIsRecoverHP: false);
	}

	public bool IsStageLoading()
	{
		return bundleHandler.IsStageLoading();
	}

	public bool IsStageLoadable(StageID iStageID)
	{
		return bundleHandler.IsStageLoadable(iStageID);
	}

	public bool IsStageBundled(StageID iStageID)
	{
		return bundleHandler.IsStageBundled(iStageID);
	}

	public float GetStageLoadingPercentage()
	{
		return bundleHandler.GetStageLoadingPercentage();
	}

	public void LoadDefaultStage()
	{
		stageHandler.LoadDefaultStage();
	}

	public void UnloadPlayScene()
	{
		weaponManagerHandler.ResetWeapons();
		bossHandler.MakeBossKinematic();
		stageHandler.RemoveCurrentStage();
	}

	public void PreLoadStage(StageID iStageID)
	{
		bundleHandler.InitStagePreload(iStageID);
	}

	public void RequestStageFromBundle(StageID iStageID)
	{
		bundleHandler.RequestStageFromBundle(iStageID);
	}

	public void LoadStageFromAssetBundleRequested(AssetBundleRequest BundleRequested, StageID iStageID)
	{
		stageHandler.LoadStageFromAssetBundleRequested(BundleRequested, iStageID);
	}

	public void ResetBoss(bool iIsRecoverHP)
	{
		bossHandler.ResetBosses(iIsRecoverHP);
	}

	public void ResetBossFromBeingTooFar()
	{
		bossHandler.ResetBosses(iIsRecoverHP: false);
	}

	public void UpdatePlaySceneCovers(PlaySceneCover iCover, bool iIsCoverOn)
	{
		if (isPlaySceneBlockedArray != null && (int)iCover < isPlaySceneBlockedArray.Length)
		{
			isPlaySceneBlockedArray[(int)iCover] = iIsCoverOn;
		}
		bool flag = false;
		for (int i = 0; i < isPlaySceneBlockedArray.Length; i++)
		{
			if (isPlaySceneBlockedArray[i])
			{
				MonoBehaviour.print(string.Concat((PlaySceneCover)i, " is on."));
				flag = true;
				break;
			}
		}
		if (flag && !isPlaySceneBlocked)
		{
			isPlaySceneBlocked = true;
		}
		else if (!flag && isPlaySceneBlocked)
		{
			isPlaySceneBlocked = false;
		}
	}

	public void DropCoinsOnGround(float iCoins)
	{
		DropCoinsOnGround(iCoins, Vector3.zero);
	}

	public void DropCoinsOnGround(float iCoins, Vector3 iPosition)
	{
		int num = (int)iCoins;
		if (num >= 1)
		{
			StartCoroutine(DropRewardOnGroundEnum(gameCoinPrefab, num, iPosition));
		}
	}

	public void DropDiamondsOnGround(float iDiamonds)
	{
		int num = (int)iDiamonds;
		if (num >= 1)
		{
			StartCoroutine(DropRewardOnGroundEnum(gameDiamondPrefab, num, Vector3.zero));
		}
	}

	public void DropHeartsOnGround(int iHearts)
	{
		if (iHearts >= 1)
		{
			StartCoroutine(DropRewardOnGroundEnum(gameHeartPrefab, iHearts, Vector3.zero));
		}
	}

	public void DropXPOnGround(int iXP)
	{
		if (iXP >= 1)
		{
			StartCoroutine(DropRewardOnGroundEnum(gameXpPrefab, iXP, Vector3.zero));
		}
	}

	public void DropRandomBossItem(int iCount)
	{
		StartCoroutine(DropRewardOnGroundEnum(gameDropItemPrefab, iCount, Vector3.zero));
	}

	private IEnumerator DropRewardOnGroundEnum(GameObject iPrefab, int iAmount, Vector3 iPosition)
	{
		float amountStillNeed = iAmount;
		float amountPerItem = 1f;
		bool amountSet = false;
		BossScript currentBoss = GetCurrentBoss();
		Transform bossTransform = null;
		if (currentBoss != null)
		{
			bossTransform = currentBoss.head.transform;
		}
		while (amountStillNeed > 0f)
		{
			if (iPrefab == gameCoinPrefab)
			{
				GHTool.PlaySound(Sound.soundImpact14);
			}
			else if (iPrefab == gameDiamondPrefab)
			{
				GHTool.PlaySound(Sound.soundImpact21);
			}
			Vector3 newPos = new Vector3(0f, 0f, -0.54f);
			if (bossTransform != null)
			{
				newPos = bossTransform.position;
			}
			if (iPosition != Vector3.zero)
			{
				newPos = iPosition;
			}
			newPos.y += 0.2f;
			newPos.z = -0.54f;
			GameObject oneReward = UnityEngine.Object.Instantiate(iPrefab, newPos, Quaternion.identity) as GameObject;
			StageDropItemScript stageDropItemScript = oneReward.GetComponent<StageDropItemScript>();
			if (!amountSet)
			{
				amountSet = true;
				amountPerItem = stageDropItemScript.amount;
			}
			AddDropItemToArray(stageDropItemScript);
			oneReward.rigidbody.AddExplosionForce(400f * (UnityEngine.Random.value * 0.5f + 0.5f), newPos, 2f, 2f);
			amountStillNeed -= amountPerItem;
			yield return new WaitForSeconds(0.1f);
		}
		yield return new WaitForSeconds(0.1f);
	}

	public void AddDropItemToArray(StageDropItemScript iStageDropItemScript)
	{
		if (allDropItems[currentDropItemIndex] != null)
		{
			allDropItems[currentDropItemIndex].CollectNow();
		}
		allDropItems[currentDropItemIndex] = iStageDropItemScript;
		currentDropItemIndex++;
		currentDropItemIndex %= allDropItems.Length;
	}

	public void StartDraggingDots(Vector2 iStartPos, bool iIsDotsDraggingFromCoins)
	{
		isDotsDraggingFromCoins = iIsDotsDraggingFromCoins;
		currentDotsBeginPos = iStartPos;
		Vector3 localPosition = new Vector3(0f, 0f, -3.2f);
		allDotsContainer.localPosition = localPosition;
		isDraggingStageObject = true;
		UpdateDotsPosition(iStartPos, iStartPos, iForcedStraightLine: true);
	}

	public void StopDraggingDots()
	{
		allDotsContainer.localPosition = GHConst.OUT_OF_SCREEN_POS;
		isDraggingStageObject = false;
		isDotsDraggingFromCoins = false;
	}

	private void InitDots()
	{
		allDots = new Transform[14];
		float num = 0.3f;
		for (int i = 0; i < 14; i++)
		{
			GameObject gameObject = UnityEngine.Object.Instantiate(dotPrefab) as GameObject;
			allDots[i] = gameObject.transform;
			allDots[i].localPosition = Vector3.zero;
			allDots[i].parent = allDotsContainer;
			float num2 = num + (1f - num) / 13f * (float)i;
			allDots[i].localScale = new Vector3(num2, num2, 1f);
		}
		StopDraggingDots();
	}

	private void UpdateDotsPosition(Vector2 iBeginPos2, Vector2 iEndPos, bool iForcedStraightLine)
	{
		Vector2 vector = iBeginPos2;
		bool flag = iForcedStraightLine;
		if (isDotsDraggingFromCoins)
		{
			vector = GameModel.instance.GetMenuCoinPositionInPlayScene();
			flag = true;
		}
		Vector2 vector2 = vector;
		Vector2 vector3 = iEndPos - vector;
		if (flag)
		{
			float x = vector3.x / 13f;
			float y = vector3.y / 13f;
			for (int i = 0; i < 14; i++)
			{
				allDots[i].localPosition = vector2;
				vector2 += new Vector2(x, y);
			}
			return;
		}
		Vector2 vector4 = default(Vector2);
		vector4.x = (vector.x + iEndPos.x) / 2f;
		vector4.y = vector.y;
		if (iEndPos.y > vector.y)
		{
			vector4.y = iEndPos.y;
		}
		vector4.y += Mathf.Abs(vector3.x) * 0.5f;
		for (int j = 0; j < 14; j++)
		{
			float num = (float)j / 13f;
			vector2.x = (1f - num) * (1f - num) * vector.x + 2f * (1f - num) * num * vector4.x + num * num * iEndPos.x;
			vector2.y = (1f - num) * (1f - num) * vector.y + 2f * (1f - num) * num * vector4.y + num * num * iEndPos.y;
			allDots[j].localPosition = vector2;
		}
	}

	public BossScript GetCurrentBoss()
	{
		return bossHandler.GetCurrentBoss();
	}

	public BossID GetCurrentBossID()
	{
		BossID result = BossID.BossJoeTeacher;
		BossScript currentBoss = GetCurrentBoss();
		if (currentBoss != null)
		{
			result = currentBoss.bossID;
		}
		return result;
	}

	public BossScript GetBoss()
	{
		return bossHandler.GetBoss();
	}

	public BossScript SpawnBoss(BossID iBossID, Vector3 iSpawnPos)
	{
		return bossHandler.SpawnBoss(iBossID, iSpawnPos);
	}

	public BossScript SpawnBoss(BossID iBossID, Vector3 iSpawnPos, bool iSetAsCurrentBoss, float iHP)
	{
		return bossHandler.SpawnBoss(iBossID, iSpawnPos, iSetAsCurrentBoss, iHP);
	}

	public BossScript SwitchBoss(BossID iBossID, Vector3 iSpawnPos)
	{
		return bossHandler.SwitchBoss(iBossID, iSpawnPos);
	}

	public BossScript SwitchBoss(BossID iBossID)
	{
		Vector3 iSpawnPos = Vector3.zero;
		StageScript currentStage = GetCurrentStage();
		if (currentStage != null)
		{
			iSpawnPos = GetCurrentStage().defaultSpawnPos;
		}
		return bossHandler.SwitchBoss(iBossID, iSpawnPos);
	}

	public void RemoveBoss(BossScript iBossScript)
	{
		bossHandler.RemoveBoss(iBossScript);
	}

	public void RemoveBoss(BossScript iBossScript, bool destroyBoss)
	{
		bossHandler.RemoveBoss(iBossScript, destroyBoss);
	}

	public void ReviveBoss()
	{
		bossHandler.ReviveBoss();
	}

	public Transform GetBossHeadTransform()
	{
		if (GetCurrentBoss() == null)
		{
			return null;
		}
		return GetCurrentBoss().headTransform;
	}

	public Transform GetBossBodyTransform()
	{
		if (GetCurrentBoss() == null)
		{
			return null;
		}
		return GetCurrentBoss().bodyTransform;
	}

	public Transform GetBossLeftHandTransform()
	{
		if (GetCurrentBoss() == null)
		{
			return null;
		}
		return GetCurrentBoss().leftHandTransform;
	}

	public Transform GetBossRightHandTransform()
	{
		if (GetCurrentBoss() == null)
		{
			return null;
		}
		return GetCurrentBoss().rightHandTransform;
	}

	public Transform GetBossLeftFootTransform()
	{
		if (GetCurrentBoss() == null)
		{
			return null;
		}
		return GetCurrentBoss().leftFootTransform;
	}

	public Transform GetBossRightFootTransform()
	{
		if (GetCurrentBoss() == null)
		{
			return null;
		}
		return GetCurrentBoss().rightFootTransform;
	}

	public void InitCustomBossTexture()
	{
		MonoBehaviour.print("INIT CUSTOM TEXTURE");
		if (GameModel.instance.playerInfo.customBossFace != null)
		{
			int customBossFaceSize = GameModel.instance.playerInfo.customBossFaceSize;
			Texture2D texture2D = new Texture2D(customBossFaceSize, customBossFaceSize, TextureFormat.RGBA32, mipmap: false);
			texture2D = GameModel.instance.playerInfo.customBossFace;
			texture2D = MaskFaceTexture(texture2D);
			GameModel.instance.playerInfo.SetCustomFace(texture2D);
			RefreshTexture();
		}
		else if (File.Exists(GameModel.instance.playerInfo.CUSTOM_FACE_PATH))
		{
			StartCoroutine(ConvertPathToTexture(GameModel.instance.playerInfo.CUSTOM_FACE_PATH, init: true));
		}
		else
		{
			MonoBehaviour.print("NO TEXTURE OR SAVE FILE");
		}
	}

	private void GotImageAndroid(string location)
	{
		StartCoroutine(ConvertPathToTextureEnum(location));
	}

	private IEnumerator ConvertPathToTextureEnum(string location)
	{
		yield return StartCoroutine(ConvertPathToTexture(location));
		StartCoroutine(GotImageAndroidEnum(isAlreadyCropped: false));
	}

	public IEnumerator GotImageAndroidEnum(bool isAlreadyCropped)
	{
		DestroyLoadingScreen();
		if (GameModel.instance.playerInfo.customBossFace != null)
		{
			Texture2D maskedTexture2 = GameModel.instance.playerInfo.customBossFace;
			yield return StartCoroutine(CropTextureEnum(maskedTexture2, isAlreadyCropped));
			SaveCroppedImage(maskedTexture2);
			maskedTexture2 = MaskFaceTexture(maskedTexture2);
			GameModel.instance.playerInfo.SetCustomFace(maskedTexture2);
			RefreshTexture();
			if (!GetBoss().IsBossDead())
			{
				instance.SwitchBoss(BossID.BossCustom);
			}
		}
	}

	private void FailedImageAndroid()
	{
		DestroyLoadingScreen();
		StartCoroutine(FailedImageAndroidEnum());
	}

	public IEnumerator FailedImageAndroidEnum()
	{
		bool isAlreadyCropped2 = false;
		if (GameModel.instance.playerInfo.customBossFace != null)
		{
			isAlreadyCropped2 = ((GameModel.instance.playerInfo.customBossFace.width == 256 && GameModel.instance.playerInfo.customBossFace.height == 256) ? true : false);
			yield return StartCoroutine(GotImageAndroidEnum(isAlreadyCropped2));
		}
	}

	private void ResaveCustomFaceFrom(string location)
	{
		if (File.Exists(location))
		{
			string cUSTOM_FACE_PATH_UNCROP = GameModel.instance.playerInfo.CUSTOM_FACE_PATH_UNCROP;
			if (File.Exists(cUSTOM_FACE_PATH_UNCROP))
			{
				File.Delete(cUSTOM_FACE_PATH_UNCROP);
			}
			File.Move(location, cUSTOM_FACE_PATH_UNCROP);
		}
		else
		{
			MonoBehaviour.print("GOT IMAGE " + location);
		}
	}

	private void SaveCroppedImage(Texture2D tex)
	{
		byte[] bytes = tex.EncodeToPNG();
		File.WriteAllBytes(GameModel.instance.playerInfo.CUSTOM_FACE_PATH, bytes);
	}

	private Texture2D MaskFaceTexture(Texture2D tex)
	{
		int customBossFaceSize = GameModel.instance.playerInfo.customBossFaceSize;
		Texture2D texture2D = Resources.Load("Boss/BossCustomMask") as Texture2D;
		Texture2D texture2D2 = new Texture2D(customBossFaceSize, customBossFaceSize, TextureFormat.RGBA32, mipmap: false);
		Color[] array = new Color[customBossFaceSize * customBossFaceSize];
		for (int i = 0; i < customBossFaceSize; i++)
		{
			for (int j = 0; j < customBossFaceSize; j++)
			{
				int num = i * customBossFaceSize + j;
				array[num].r = tex.GetPixel(j, i).r;
				array[num].g = tex.GetPixel(j, i).g;
				array[num].b = tex.GetPixel(j, i).b;
				array[num].a = 1f;
				if (texture2D.GetPixel(j, i) == Color.black)
				{
					array[num].a = 0f;
				}
			}
		}
		texture2D2.SetPixels(0, 0, customBossFaceSize, customBossFaceSize, array);
		texture2D2.Apply();
		return texture2D2;
	}

	public IEnumerator CropTextureEnum(Texture2D texture, bool isCroppedImage)
	{
		GameObject cropperGO = null;
		if (CustomBossCropper != null)
		{
			cropperGO = UnityEngine.Object.Instantiate(CustomBossCropper, GHConst.POS_OFF_SCREEN, CustomBossCropper.transform.rotation) as GameObject;
		}
		if (cropperGO != null && cropperGO.GetComponent<CustomBossImageCropperScript>() != null)
		{
			cropperGO.transform.parent = instance.HUDCamera.transform;
			cropperGO.transform.localPosition = new Vector3(0f, 0f, -10f);
			cropperGO.GetComponent<CustomBossImageCropperScript>().SetTexture(texture, isCroppedImage);
			yield return StartCoroutine(cropperGO.GetComponent<CustomBossImageCropperScript>().WaitForCrop());
			if (cropperGO != null)
			{
				UnityEngine.Object.Destroy(cropperGO);
			}
		}
		yield return null;
	}

	private IEnumerator ConvertPathToTexture(string path)
	{
		yield return StartCoroutine(ConvertPathToTexture(path, init: false));
	}

	private IEnumerator ConvertPathToTexture(string path, bool init)
	{
		MonoBehaviour.print("CONVERT PATH TO TEXTURE");
		WWW www = new WWW("file://" + path);
		yield return www;
		if (www.error != null)
		{
			MonoBehaviour.print("ERROR : " + www.error);
			yield break;
		}
		Texture2D tempTexture = www.texture;
		int width = tempTexture.width;
		int height = tempTexture.height;
		Texture2D loadedTexture2 = new Texture2D(width, height, TextureFormat.RGBA32, mipmap: false);
		www.LoadImageIntoTexture(loadedTexture2);
		www.Dispose();
		UnityEngine.Object.Destroy(tempTexture);
		if (init)
		{
			loadedTexture2 = MaskFaceTexture(loadedTexture2);
			GameModel.instance.playerInfo.SetCustomFace(loadedTexture2);
			RefreshTexture();
		}
		else
		{
			GameModel.instance.playerInfo.SetCustomFace(loadedTexture2);
		}
	}

	private void RefreshTexture()
	{
		MonoBehaviour.print(" REFRESH ");
		if (GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective78).objectiveState == ObjectiveState.Showing)
		{
			GameModel.instance.CompleteObjective(ObjectiveID.Objective78);
		}
		if (GetCurrentBossID() == BossID.BossCustom && (bool)GetCurrentBoss().gameObject.GetComponentInChildren<BossCustomFaceScript>())
		{
			GetCurrentBoss().gameObject.GetComponentInChildren<BossCustomFaceScript>().RefreshFaceTexture();
		}
		if ((bool)hud && (bool)hud.bannerGO)
		{
			if ((bool)hud.bannerGO.GetComponent<BossMenuBannerScript>())
			{
				hud.bannerGO.GetComponent<BossMenuBannerScript>().RefreshFaceImage();
			}
			if ((bool)hud.bannerGO.GetComponentInChildren<BossMenuBannerScript>())
			{
				hud.bannerGO.GetComponentInChildren<BossMenuBannerScript>().RefreshFaceImage();
			}
		}
	}

	public void CreateLoadingScreen()
	{
		if (customBossLoadingScreenGO == null && customBossLoadingScreenPrefab != null)
		{
			customBossLoadingScreenGO = UnityEngine.Object.Instantiate(customBossLoadingScreenPrefab, GHConst.POS_OFF_SCREEN, Quaternion.identity) as GameObject;
			if (customBossLoadingScreenGO != null)
			{
				customBossLoadingScreenGO.transform.parent = instance.HUDCamera.transform;
				customBossLoadingScreenGO.transform.localPosition = new Vector3(0f, 0f, -1f);
			}
		}
	}

	public void DestroyLoadingScreen()
	{
		if (customBossLoadingScreenGO != null)
		{
			UnityEngine.Object.Destroy(customBossLoadingScreenGO);
		}
	}

	public WeaponID GetCurrentWeaponID()
	{
		return weaponManagerHandler.GetCurrentWeaponID();
	}

	public void ResetWeapons()
	{
		weaponManagerHandler.ResetWeapons();
	}

	public void DeselectWeapon(WeaponID iWeaponID)
	{
		weaponManagerHandler.DeselectWeapon(iWeaponID);
	}

	public void SelectWeapon(WeaponID iWeaponID)
	{
		weaponManagerHandler.SelectWeapon(iWeaponID);
	}

	public void CreateWeapon(WeaponID iWeaponID)
	{
	}

	public void RemovePermanentWeapon(WeaponID iWeaponID)
	{
		weaponManagerHandler.RemovePermanentWeapon(iWeaponID);
	}

	public void SwapPreviousWeapon()
	{
		weaponManagerHandler.SwapPreviousWeapon();
	}

	public StageID GetCurrentStageID()
	{
		return stageHandler.GetCurrentStageID();
	}

	public StageScript GetCurrentStage()
	{
		return stageHandler.GetCurrentStage();
	}

	public void SelectStage(StageID iStageID)
	{
		GameModel gameModel = GameModel.instance;
		gameModel.playerInfo.lastSelectedMap = false;
		gameModel.playerInfo.lastSelectedStage = iStageID;
		StageSavedVar iIndex = StageSavedVar.PlaygroundFirstTimeEntered;
		int num = 0;
		int iValue = 1;
		stageHandler.SelectStage(iStageID);
		mainCamera.transform.position = new Vector3(0f, 0f, 0f);
		int stageSavedVar = gameModel.GetStageSavedVar(iStageID, iIndex);
		if (stageSavedVar == num)
		{
			Debug.Log("GH: Entering Stage First Time");
			switch (iStageID)
			{
			case StageID.Playground:
				GameModel.instance.UnlockObjectives(GameModel.instance.objectiveReqPlayground);
				break;
			case StageID.FastFood:
				GameModel.instance.UnlockObjectives(GameModel.instance.objectiveReqFastFood);
				break;
			case StageID.FishMarket:
				GameModel.instance.UnlockObjectives(GameModel.instance.objectiveReqFishMarket);
				break;
			case StageID.Arcade:
				GameModel.instance.UnlockObjectives(GameModel.instance.objectiveReqArcade);
				break;
			case StageID.Hallway:
				GameModel.instance.UnlockObjectives(GameModel.instance.objectiveReqHallway);
				break;
			case StageID.HauntedHouse:
				GameModel.instance.UnlockObjectives(GameModel.instance.objectiveReqHauntedHouse);
				break;
			}
			if (bundleHandler.IsStageBundled(iStageID))
			{
				StartCoroutine(WaitLoadFirstTimeStageBoss(iStageID));
			}
			else
			{
				BossID bossID = BossID.None;
				BossID[] allBossIDs = gameModel.allBossIDs;
				for (int i = 0; i < allBossIDs.Length; i++)
				{
					BossInfo bossInfo = gameModel.GetBossInfo(allBossIDs[i]);
					if (bossInfo != null && bossInfo.reqStage == iStageID)
					{
						bossID = bossInfo.bossID;
					}
				}
				if (bossID != BossID.None)
				{
					bossHandler.RemoveAllBosses();
					SwitchBoss(bossID);
					gameModel.GetBossInfo(bossID).UnlockBoss();
				}
				else
				{
					Debug.LogWarning("GH: No BoSS is associated with this stage");
					bossHandler.RemoveAllBosses();
					bossHandler.SpawnBoss(GameModel.instance.playerInfo.lastSelectedBoss, stageHandler.GetCurrentStage().defaultSpawnPos);
				}
			}
			gameModel.SetStageSavedVar(iStageID, iIndex, iValue);
		}
		else
		{
			bossHandler.ResetBosses(iIsRecoverHP: false);
		}
	}

	private IEnumerator WaitLoadFirstTimeStageBoss(StageID iStageID)
	{
		GameModel gm = GameModel.instance;
		BossID bossIDToSpawn = BossID.None;
		BossID[] bossIDs = gm.allBossIDs;
		for (int i = 0; i < bossIDs.Length; i++)
		{
			BossInfo bossInfo = gm.GetBossInfo(bossIDs[i]);
			if (bossInfo != null && bossInfo.reqStage == iStageID)
			{
				bossIDToSpawn = bossInfo.bossID;
			}
		}
		bossHandler.RemoveAllBosses();
		if (bundleHandler.IsStageLoadable(iStageID))
		{
			MonoBehaviour.print("waiting for stage load to complete!!!!!!!!!!!");
			while (IsStageLoading())
			{
				yield return new WaitForSeconds(0.2f);
			}
		}
		if (bossIDToSpawn != BossID.None)
		{
			SwitchBoss(bossIDToSpawn);
			gm.GetBossInfo(bossIDToSpawn).UnlockBoss();
		}
		else
		{
			Debug.LogWarning("GH: No BoSS is associated with this stage");
			bossHandler.SpawnBoss(GameModel.instance.playerInfo.lastSelectedBoss, stageHandler.GetCurrentStage().defaultSpawnPos);
		}
	}

	public float getStageFloorY()
	{
		return GetCurrentStage().floorY;
	}

	public float getStageRoofY()
	{
		return GetCurrentStage().roofY;
	}

	public void InstantiateChestGame()
	{
		if (chestGamePrefab != null)
		{
			GameObject gameObject = GHTool.CreatePanel(chestGamePrefab);
			gameObject.transform.localPosition = new Vector3(0f, 0f, -6f);
		}
		else
		{
			Debug.LogError("No chest game prefab to laod.");
		}
	}

	public bool IsBackWall(Vector3 iPos)
	{
		return stageHandler.IsBackWall(iPos);
	}

	public void TouchBegan(int iTouchIndex, Vector3 iCurrentPos)
	{
		GameObject gameObject = PickGameObject(new Vector2(iCurrentPos.x, iCurrentPos.y));
		if (bossHandler.GetCurrentBoss() != null && bossHandler.GetCurrentBoss().isFruitNinjaKill)
		{
			gameObject = null;
		}
		allTouchedGO[iTouchIndex] = gameObject;
		Vector3 vector = mainCamera.ScreenToWorldPoint(iCurrentPos);
		if (!IsTouchOnHUD(iTouchIndex))
		{
			if (IsObjectDraggable(gameObject))
			{
				DraggableObject component = gameObject.GetComponent<DraggableObject>();
				if (!component.isBeingDragged)
				{
					if (allDraggableObjects[iTouchIndex] != null)
					{
						allDraggableObjects[iTouchIndex].destryoDragger();
					}
					component.touchBegan(iCurrentPos);
					allDraggableObjects[iTouchIndex] = component;
				}
			}
			if (gameObject != null)
			{
				StageObjectScript component2 = gameObject.GetComponent<StageObjectScript>();
				if (component2 != null)
				{
					component2.TouchAction(gameObject, vector, vector, TouchType.OnBegan);
				}
			}
			weaponManagerHandler.WeaponAction(gameObject, vector, vector, TouchType.OnBegan);
			for (int i = 0; i < allDropItems.Length; i++)
			{
				if (allDropItems[i] != null)
				{
					allDropItems[i].TouchBegan(vector);
				}
			}
		}
		else if (gameObject != null)
		{
			CustomBossButtonScript component3 = gameObject.GetComponent<CustomBossButtonScript>();
			if (component3 != null)
			{
				component3.TouchAction(gameObject, iTouchIndex, vector, vector, TouchType.OnBegan);
			}
		}
	}

	public void TouchMoved(int iTouchIndex, Vector3 iBeganPos, Vector3 iCurrentPos)
	{
		Vector3 iBeganPos2 = mainCamera.ScreenToWorldPoint(iBeganPos);
		Vector3 vector = mainCamera.ScreenToWorldPoint(iCurrentPos);
		if (allDraggableObjects[iTouchIndex] != null)
		{
			allDraggableObjects[iTouchIndex].touchMoved(iCurrentPos);
		}
		if (!IsTouchOnHUD(iTouchIndex))
		{
			GameObject gameObject = null;
			weaponManagerHandler.WeaponAction(allTouchedGO[iTouchIndex], iBeganPos2, vector, TouchType.OnMoved);
		}
		if (isDraggingStageObject)
		{
			UpdateDotsPosition(currentDotsBeginPos, GetWorldPos(iCurrentPos), forceStraightLineDots);
		}
		CustomBossButtonScript customBossButtonScript = null;
		if (allTouchedGO[iTouchIndex] != null)
		{
			customBossButtonScript = allTouchedGO[iTouchIndex].GetComponent<CustomBossButtonScript>();
		}
		if (customBossButtonScript != null)
		{
			customBossButtonScript.TouchAction(allTouchedGO[iTouchIndex], iTouchIndex, iBeganPos2, vector, TouchType.OnMoved);
		}
	}

	public void TouchEnded(int iTouchIndex, Vector3 iBeganPos, Vector3 iEndedPos)
	{
		GameObject gameObject = PickGameObject(new Vector2(iEndedPos.x, iEndedPos.y));
		Vector3 iBeganPos2 = mainCamera.ScreenToWorldPoint(iBeganPos);
		Vector3 vector = mainCamera.ScreenToWorldPoint(iEndedPos);
		if (!IsTouchOnHUD(iTouchIndex))
		{
			DraggableObject draggableObject = allDraggableObjects[iTouchIndex];
			if (allDraggableObjects[iTouchIndex] != null)
			{
				if (gameObject != draggableObject.gameObject)
				{
				}
				allDraggableObjects[iTouchIndex].touchEnded(iEndedPos);
				allDraggableObjects[iTouchIndex] = null;
			}
			if (allTouchedGO[iTouchIndex] != null)
			{
				StageObjectScript component = allTouchedGO[iTouchIndex].GetComponent<StageObjectScript>();
				if (component != null)
				{
					component.TouchAction(gameObject, iBeganPos2, vector, TouchType.OnEnded);
				}
			}
			weaponManagerHandler.WeaponAction(gameObject, iBeganPos2, vector, TouchType.OnEnded);
		}
		else
		{
			if (isInsertingCoins)
			{
				isInsertingCoins = false;
				if (gameObject != null)
				{
					InsertCoinScript component2 = gameObject.GetComponent<InsertCoinScript>();
					if (component2 != null)
					{
						component2.InsertCoinAction();
						MonoBehaviour.print("Inserting coin into: " + component2.gameObject);
					}
				}
			}
			if (gameObject != null)
			{
				CustomBossButtonScript component3 = gameObject.GetComponent<CustomBossButtonScript>();
				if (component3 != null)
				{
					component3.TouchAction(gameObject, iTouchIndex, iBeganPos2, vector, TouchType.OnEnded);
				}
			}
		}
		instance.StopDraggingDots();
	}

	protected bool IsPlaySceneDraggingDisabled()
	{
		return weaponManagerHandler.IsPlaySceneDraggingDisabled();
	}

	public void InsertCoin()
	{
		isInsertingCoins = true;
	}

	public void swapDraggableObject(DraggableObject oldObject, DraggableObject newObject)
	{
		for (int i = 0; i < allDraggableObjects.Length; i++)
		{
			if (allDraggableObjects[i] == oldObject)
			{
				allDraggableObjects[i] = newObject;
				MonoBehaviour.print("success");
				break;
			}
		}
	}

	private bool IsObjectDraggable(GameObject iObject)
	{
		if (iObject == null)
		{
			return false;
		}
		bool result = false;
		DraggableObject draggableObject = iObject.GetComponent("DraggableObject") as DraggableObject;
		if ((bool)draggableObject && draggableObject.isDraggable)
		{
			result = true;
		}
		return result;
	}

	public bool IsTouchOnHUD(int iTouchIndex)
	{
		GameObject gameObject = allTouchedGO[iTouchIndex];
		if (gameObject != null && gameObject.layer == 8)
		{
			return true;
		}
		return false;
	}

	public GameObject PickGameObject(Vector2 screenPos)
	{
		Ray ray = HUDCamera.ScreenPointToRay(screenPos);
		if (Physics.Raycast(ray, out var hitInfo, float.PositiveInfinity))
		{
			GameObject gameObject = hitInfo.collider.gameObject;
			if (gameObject != null && gameObject.layer == 8)
			{
				return gameObject;
			}
		}
		Ray ray2 = mainCamera.ScreenPointToRay(screenPos);
		LayerMask layerMask = 1024;
		if (Physics.Raycast(ray2, out var hitInfo2, float.PositiveInfinity, ~(int)layerMask))
		{
			GameObject gameObject2 = hitInfo2.collider.gameObject;
			WeaponScript component = gameObject2.GetComponent<WeaponScript>();
			if (component != null)
			{
				return gameObject2;
			}
			DraggableObject component2 = gameObject2.GetComponent<DraggableObject>();
			if (component2 != null)
			{
				return gameObject2;
			}
			StageObjectScript component3 = gameObject2.GetComponent<StageObjectScript>();
			if (component3 != null)
			{
				return gameObject2;
			}
		}
		return null;
	}

	public Vector3 GetWorldPos(Vector2 screenPos)
	{
		Ray ray = mainCamera.ScreenPointToRay(screenPos);
		float distance = (0f - ray.origin.z) / ray.direction.z;
		return ray.GetPoint(distance);
	}

	public Vector3 GetWeaponPositionByClick(Vector3 iClickPosition)
	{
		Vector3 result = mainCamera.ScreenToWorldPoint(new Vector3(iClickPosition.x, iClickPosition.y, 0f));
		result.z = -0.48f;
		return result;
	}

	protected void RemoveTouchedGO(int iIndex)
	{
		allTouchedGO[iIndex] = null;
		for (int i = iIndex + 1; i < PlaySceneController.maxFingers + 1; i++)
		{
			if (allTouchedGO[i] != null)
			{
				allTouchedGO[i - 1] = allTouchedGO[i];
			}
		}
	}

	private IEnumerator DecrementPSCount()
	{
		yield return new WaitForSeconds(minPSDelta);
		currentPSCount--;
	}

	public GameObject InstantiateManagedGO(GameObject iPrefab, Vector3 iPosition, Quaternion iRotation)
	{
		GameObject result = null;
		if (iPrefab == null)
		{
			return null;
		}
		if (currentPSCount < MAX_PS)
		{
			currentPSCount++;
			StartCoroutine(DecrementPSCount());
			result = UnityEngine.Object.Instantiate(iPrefab, iPosition, iRotation) as GameObject;
		}
		return result;
	}

	private void BossDeathHandler(bool iIsDramaticKill, BossID iBossID, WeaponID iWeaponID, BodyPart iBodyPart)
	{
	}

	protected void UpdateXPHandler(float iXP, string OldRank, bool iHasLeveledUp, bool iHasNewRank)
	{
		if (iHasLeveledUp)
		{
		}
		if (!iHasNewRank)
		{
		}
	}
}
