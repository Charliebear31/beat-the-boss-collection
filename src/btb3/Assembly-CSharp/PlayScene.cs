using System;
using System.Collections;
using UnityEngine;

public class PlayScene : MonoBehaviour
{
	private static PlayScene sharedInstance;

	public GameObject whitePlanePrefab;

	protected GameObject whitePlane;

	private BossHandler bossHandler;

	private WeaponManagerHandler weaponManagerHandler;

	private StageHandler stageHandler;

	private GameObject[] allTouchedGO;

	private DraggableObject[] allDraggableObjects;

	private bool isDraggingStageObject;

	public Camera mainCamera;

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

	public bool setInitExpression = true;

	public bool isInSlowMotion;

	public static PlayScene instance => sharedInstance;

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
		if (weaponManagerHandler == null || stageHandler == null || bossHandler == null)
		{
			Debug.LogError("WeaponManagerHandler/BossHandler/StageHandler Component is freaking MISSING!");
		}
		allTouchedGO = new GameObject[PlaySceneController.maxFingers + 1];
		allDraggableObjects = new DraggableObject[PlaySceneController.maxFingers + 1];
		whitePlane = UnityEngine.Object.Instantiate(whitePlanePrefab);
		whiteLightController = whitePlane.GetComponent<WhiteLightScript>();
		if (mainCamera != null && mainCameraScript == null)
		{
			mainCameraScript = mainCamera.GetComponent<CameraScript>();
		}
		if (FPSCamera == null)
		{
			GameObject gameObject = GameObject.Find("FPS Camera");
			if (gameObject == null)
			{
				Debug.LogError("No FPS Camera!");
			}
			else
			{
				FPSCamera = gameObject.GetComponent<Camera>();
			}
		}
		if (GameModel.IsIPad())
		{
			mainCamera.orthographicSize = 1.3333334f;
			FPSCamera.orthographicSize = 1.3333334f;
		}
	}

	protected void Start()
	{
		SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
		BossScript.bossDeathDelegate = (BossScript.BossDeathDelegate)Delegate.Combine(BossScript.bossDeathDelegate, new BossScript.BossDeathDelegate(BossDeathHandler));
		PlayerInfo.updateXPDelegate = (PlayerInfo.UpdateXPDelegate)Delegate.Combine(PlayerInfo.updateXPDelegate, new PlayerInfo.UpdateXPDelegate(UpdateXPHandler));
	}

	public void ResetPlayScene()
	{
		weaponManagerHandler.ResetWeapons();
		stageHandler.ResetStage();
		bossHandler.ResetBosses(iIsRecoverHP: false);
	}

	public float GetWeaponMultitouchNerfAmount()
	{
		return weaponManagerHandler.GetWeaponMultitouchNerfAmount();
	}

	public bool IsStageLoading()
	{
		return false;
	}

	public float GetStageLoadingPercentage()
	{
		return 0f;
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

	public void ResetBoss(bool iIsRecoverHP)
	{
		bossHandler.ResetBosses(iIsRecoverHP);
	}

	public void ResetBossFromBeingTooFar()
	{
		bossHandler.ResetBosses(iIsRecoverHP: false);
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

	public void DropRandomWeaponPart(int iCount)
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
				SoundManager.instance.PlaySound(SoundEnum.soundImpact14);
			}
			else if (iPrefab == gameDiamondPrefab)
			{
				SoundManager.instance.PlaySound(SoundEnum.soundImpact21);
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
			GameObject oneReward = UnityEngine.Object.Instantiate(iPrefab, newPos, Quaternion.identity);
			StageDropItemScript stageDropItemScript = oneReward.GetComponent<StageDropItemScript>();
			if (!amountSet)
			{
				amountSet = true;
				amountPerItem = stageDropItemScript.amount;
			}
			AddDropItemToArray(stageDropItemScript);
			oneReward.GetComponent<Rigidbody>().AddExplosionForce(400f * (UnityEngine.Random.value * 0.5f + 0.5f), newPos, 2f, 2f);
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

	public float GetBossMaxHP()
	{
		return bossHandler.GetDefaultMaxHP();
	}

	public BossScript GetCurrentBoss()
	{
		return bossHandler.GetCurrentBoss();
	}

	public BossScript GetBoss()
	{
		return bossHandler.GetBoss();
	}

	public BossScript SpawnBoss(Vector3 iSpawnPos)
	{
		return bossHandler.SpawnBoss(iSpawnPos);
	}

	public BossScript SpawnBoss(Vector3 iSpawnPos, bool iSetAsCurrentBoss, float iHP)
	{
		return bossHandler.SpawnBoss(iSpawnPos, iSetAsCurrentBoss, iHP);
	}

	public BossScript SwitchBoss(Vector3 iSpawnPos)
	{
		return bossHandler.SwitchBoss(iSpawnPos);
	}

	public BossScript SwitchBoss()
	{
		Vector3 iSpawnPos = Vector3.zero;
		StageScript currentStage = GetCurrentStage();
		if (currentStage != null)
		{
			iSpawnPos = GetCurrentStage().defaultSpawnPos;
		}
		return bossHandler.SwitchBoss(iSpawnPos);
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

	public void SetBossStateToDead()
	{
		bossHandler.SetBossToDead();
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
		gameModel.playerModel.playerInfo.lastSelectedStage = iStageID;
		stageHandler.SelectStage(iStageID);
		bossHandler.ResetBosses(iIsRecoverHP: false);
		if (GetCurrentStageID() == iStageID)
		{
		}
	}

	private IEnumerator WaitLoadFirstTimeStageBoss(StageID iStageID)
	{
		yield return null;
	}

	public float getStageFloorY()
	{
		return GetCurrentStage().floorY;
	}

	public float getStageRoofY()
	{
		return GetCurrentStage().roofY;
	}

	public bool IsBackWall(Vector3 iPos)
	{
		return stageHandler.IsBackWall(iPos);
	}

	public void TouchBegan(int iTouchIndex, Vector3 iCurrentPos)
	{
		GameObject gameObject = PickGameObject(new Vector2(iCurrentPos.x, iCurrentPos.y));
		allTouchedGO[iTouchIndex] = gameObject;
		Vector3 vector = mainCamera.ScreenToWorldPoint(iCurrentPos);
		if (IsTouchOnHUD(iTouchIndex))
		{
			return;
		}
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
		weaponManagerHandler.WeaponAction(iTouchIndex, gameObject, vector, vector, TouchType.OnBegan);
		for (int i = 0; i < allDropItems.Length; i++)
		{
			if (allDropItems[i] != null)
			{
				allDropItems[i].TouchBegan(vector);
			}
		}
	}

	public void TouchMoved(int iTouchIndex, Vector3 iBeganPos, Vector3 iCurrentPos)
	{
		Vector3 iBeganPos2 = mainCamera.ScreenToWorldPoint(iBeganPos);
		Vector3 iEndedPos = mainCamera.ScreenToWorldPoint(iCurrentPos);
		if (allDraggableObjects[iTouchIndex] != null)
		{
			allDraggableObjects[iTouchIndex].touchMoved(iCurrentPos);
		}
		if (!IsTouchOnHUD(iTouchIndex))
		{
			GameObject gameObject = null;
			weaponManagerHandler.WeaponAction(iTouchIndex, allTouchedGO[iTouchIndex], iBeganPos2, iEndedPos, TouchType.OnMoved);
		}
	}

	public void TouchEnded(int iTouchIndex, Vector3 iBeganPos, Vector3 iEndedPos)
	{
		GameObject gameObject = PickGameObject(new Vector2(iEndedPos.x, iEndedPos.y));
		Vector3 iBeganPos2 = mainCamera.ScreenToWorldPoint(iBeganPos);
		Vector3 vector = mainCamera.ScreenToWorldPoint(iEndedPos);
		if (IsTouchOnHUD(iTouchIndex))
		{
			return;
		}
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
		weaponManagerHandler.WeaponAction(iTouchIndex, gameObject, iBeganPos2, vector, TouchType.OnEnded);
	}

	protected bool IsPlaySceneDraggingDisabled()
	{
		return weaponManagerHandler.IsPlaySceneDraggingDisabled();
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
		Ray ray = HUD.instance.hudCamera.ScreenPointToRay(screenPos);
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
			result = UnityEngine.Object.Instantiate(iPrefab, iPosition, iRotation);
		}
		return result;
	}

	private void BossDeathHandler(bool iIsDramaticKill, WeaponID iWeaponID, BodyPart iBodyPart, bool iHadCrown)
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
