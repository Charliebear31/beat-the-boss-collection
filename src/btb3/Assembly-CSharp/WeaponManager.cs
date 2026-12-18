using System;
using System.Collections;
using UnityEngine;

public class WeaponManager : MonoBehaviour
{
	public enum Sever
	{
		none,
		contactedLimbOnly,
		allLimbs
	}

	protected Transform theTransform;

	public GameObject weaponPrefab;

	protected WeaponID weaponID;

	public bool registerWeapon = true;

	public bool disablePlaySceneDragging;

	public bool maxCountPreventsCreation;

	public int[] maximumCount = new int[2] { -1, -1 };

	protected int currentWeaponCount;

	public float[] coolDownClick = new float[2];

	public float[] coolDownAutoFire = new float[2];

	public float coolDownInitialAutoFire = 0.5f;

	public bool canAutoFire;

	public bool tapToAutoAim;

	public float launchForce = 300f;

	protected float coolDownTimer;

	protected float initialAutoFireTimer;

	protected float swipeTimer;

	protected const float MIN_DISTANCE_TO_AIM_SQUARED = 400f;

	protected const float MAX_SWIPE_TIME = 1f;

	protected const float MIN_SWIPE_SPEED = 0.1f;

	protected const float MAX_SWIPE_SPEED = 1f;

	protected const float SPEED_NORMALIZE_FACTOR = 30f;

	protected bool isAutoFiring;

	protected float DEFAULT_WEAPON_MANAGER_DESTROY_TIME = 15f;

	public Sever severLimbsOnKill;

	public float severChance = 0.1f;

	protected bool isCustomizable;

	protected SkinID currentSkin;

	protected WeaponCustomizationSprite[] weaponCustomizationSprites;

	public int currentTouchIndex { get; set; }

	protected WeaponLevel weaponLevel { get; private set; }

	protected virtual void Awake()
	{
		theTransform = base.transform;
		currentTouchIndex = WeaponManagerHandler.NO_TOUCH_INDEX;
		if (!canAutoFire)
		{
			coolDownInitialAutoFire = 9999f;
		}
	}

	protected virtual void Start()
	{
		BossScript.bossDeathDelegate = (BossScript.BossDeathDelegate)Delegate.Combine(BossScript.bossDeathDelegate, new BossScript.BossDeathDelegate(bossDeathHandler));
		WeaponInfo weaponInfo = GameModel.instance.weaponModel.GetWeaponInfo(weaponID);
		isCustomizable = weaponInfo.isCustomizable;
		if (!isCustomizable)
		{
			return;
		}
		currentSkin = weaponInfo.skinID;
		weaponInfo.updatedWeaponSkinDelegate = (WeaponInfo.UpdatedWeaponSkinDelegate)Delegate.Combine(weaponInfo.updatedWeaponSkinDelegate, new WeaponInfo.UpdatedWeaponSkinDelegate(SkinChangeHandler));
		WeaponCustomizationSprite component = GetComponent<WeaponCustomizationSprite>();
		WeaponCustomizationSprite[] componentsInChildren = GetComponentsInChildren<WeaponCustomizationSprite>();
		if (component == null && componentsInChildren != null && componentsInChildren.Length > 0)
		{
			weaponCustomizationSprites = componentsInChildren;
		}
		else if (component != null && (componentsInChildren == null || componentsInChildren.Length <= 0))
		{
			weaponCustomizationSprites = new WeaponCustomizationSprite[1];
			weaponCustomizationSprites[0] = component;
		}
		else
		{
			if (!(component != null) || componentsInChildren == null || componentsInChildren.Length <= 0)
			{
				return;
			}
			weaponCustomizationSprites = new WeaponCustomizationSprite[componentsInChildren.Length + 1];
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				weaponCustomizationSprites[i] = componentsInChildren[i];
			}
			weaponCustomizationSprites[weaponCustomizationSprites.Length - 1] = component;
		}
		WeaponCustomizationSprite[] array = weaponCustomizationSprites;
		foreach (WeaponCustomizationSprite weaponCustomizationSprite in array)
		{
			weaponCustomizationSprite.SetSkin(currentSkin);
		}
	}

	protected virtual void Update()
	{
		float deltaTime = Time.deltaTime;
		if (coolDownTimer >= 0f)
		{
			coolDownTimer -= deltaTime;
		}
		if (initialAutoFireTimer >= 0f)
		{
			initialAutoFireTimer -= deltaTime;
		}
		if (swipeTimer >= 0f)
		{
			swipeTimer -= deltaTime;
		}
	}

	protected virtual void OnDestroy()
	{
		BossScript.bossDeathDelegate = (BossScript.BossDeathDelegate)Delegate.Remove(BossScript.bossDeathDelegate, new BossScript.BossDeathDelegate(bossDeathHandler));
		if (isCustomizable)
		{
			WeaponInfo weaponInfo = GameModel.instance.weaponModel.GetWeaponInfo(weaponID);
			weaponInfo.updatedWeaponSkinDelegate = (WeaponInfo.UpdatedWeaponSkinDelegate)Delegate.Remove(weaponInfo.updatedWeaponSkinDelegate, new WeaponInfo.UpdatedWeaponSkinDelegate(SkinChangeHandler));
		}
	}

	protected int GetWeaponLevel()
	{
		if (weaponLevel == WeaponLevel.Maxed)
		{
			return 1;
		}
		return 0;
	}

	public virtual void InitWeaponManager(WeaponID iWeaponID)
	{
		weaponID = iWeaponID;
		WeaponInfo weaponInfo = GameModel.instance.GetWeaponInfo(iWeaponID);
		if (weaponInfo == null && iWeaponID != 0 && iWeaponID != WeaponID.StageWeapon)
		{
			Debug.LogError("Can't find Weapon info for weapon Manager");
			return;
		}
		if (weaponInfo != null)
		{
			weaponInfo.updatedWeaponLevelDelegate = (WeaponInfo.UpdatedWeaponLevelDelegate)Delegate.Combine(weaponInfo.updatedWeaponLevelDelegate, new WeaponInfo.UpdatedWeaponLevelDelegate(UpdatedWeaponLevelHandler));
		}
		weaponLevel = weaponInfo.weaponLevel;
		theTransform.position = GHConst.POS_OFF_SCREEN;
	}

	public void CheckBottleHack()
	{
		StopCoroutine("CheckBottleHackAction");
		StartCoroutine("CheckBottleHackAction");
	}

	private IEnumerator CheckBottleHackAction()
	{
		yield return new WaitForSeconds(300f);
		if (currentTouchIndex != WeaponManagerHandler.NO_TOUCH_INDEX)
		{
			currentTouchIndex = WeaponManagerHandler.HACK_TOUCH_INDEX;
			WeaponManagerAction(null, Vector3.zero, Vector3.zero, TouchType.OnEnded);
		}
	}

	public virtual void WeaponManagerAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		float sqrMagnitude = (iEndedPos - iBeganPos).sqrMagnitude;
		if (iTouchType == TouchType.OnBegan)
		{
			initialAutoFireTimer = coolDownInitialAutoFire;
			isAutoFiring = false;
			swipeTimer = 1f;
		}
		else
		{
			if (coolDownTimer > 0f)
			{
				return;
			}
			bool flag = false;
			switch (iTouchType)
			{
			case TouchType.OnMoved:
				if (initialAutoFireTimer < 0f && canAutoFire)
				{
					flag = true;
					isAutoFiring = true;
					coolDownTimer = coolDownAutoFire[GetWeaponLevel()];
				}
				break;
			case TouchType.OnEnded:
				if (swipeTimer > 0f)
				{
					if (sqrMagnitude > 400f)
					{
						flag = true;
						coolDownTimer = coolDownClick[GetWeaponLevel()];
					}
					else if (coolDownTimer <= 0f && !isAutoFiring)
					{
						flag = true;
						coolDownTimer = coolDownClick[GetWeaponLevel()];
					}
				}
				break;
			}
			if (flag)
			{
				float num = sqrMagnitude / Mathf.Pow(1f - swipeTimer, 2f);
				num /= 30f;
				float iLaunchForce = launchForce;
				if (tapToAutoAim)
				{
					iLaunchForce = launchForce;
				}
				else if (num < 0.1f)
				{
					iLaunchForce = launchForce * 0.1f;
				}
				else if (num < 1f)
				{
					iLaunchForce = launchForce * num;
				}
				CreateWeapon(iTouchedGO, iBeganPos, iEndedPos, iLaunchForce, iTouchType);
			}
		}
	}

	protected virtual WeaponScript CreateWeapon(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float iLaunchForce, TouchType iTouchType)
	{
		WeaponScript weaponScript = null;
		int num = GetWeaponLevel();
		bool flag = false;
		if (currentWeaponCount < maximumCount[num] || maximumCount[num] < 0 || !maxCountPreventsCreation)
		{
			flag = true;
		}
		if (flag && maximumCount[num] > 0 && currentWeaponCount >= maximumCount[num] && !maxCountPreventsCreation && weaponPrefab.GetComponent<WeaponScript>() != null)
		{
			WeaponManagerHandler.RemoveWeaponGO(weaponID, weaponPrefab.GetComponent<WeaponScript>().destroyTime);
		}
		if (flag)
		{
			GameObject gameObject = null;
			gameObject = ((!registerWeapon) ? UnityEngine.Object.Instantiate(weaponPrefab) : WeaponManagerHandler.InstantiateWeapon(weaponPrefab));
			if (gameObject != null)
			{
				weaponScript = gameObject.GetComponent<WeaponScript>();
				WeaponScript weaponScript2 = weaponScript;
				weaponScript2.destroyWeaponDelegate = (WeaponScript.DestroyWeaponDelegate)Delegate.Combine(weaponScript2.destroyWeaponDelegate, new WeaponScript.DestroyWeaponDelegate(DestroyWeaponHandler));
				currentWeaponCount++;
				weaponScript.InitWeaponScript(iEndedPos, GetWeaponLevel());
				if (weaponScript != null && weaponScript.GetComponent<Rigidbody>() != null)
				{
					LaunchWeapon(weaponScript, iEndedPos - iBeganPos, iLaunchForce, tapToAutoAim);
				}
			}
		}
		if (isCustomizable && weaponScript != null)
		{
			weaponScript.InitializeCustomization(currentSkin);
		}
		return weaponScript;
	}

	protected virtual void LaunchWeapon(WeaponScript iWeaponScript, Vector3 iLaunchVector, float iLaunchForce, bool iTapToAutoAim)
	{
		Vector3 forward = Vector3.zero;
		if (iLaunchVector.sqrMagnitude > 0.001f)
		{
			forward = iLaunchVector;
		}
		else if (iTapToAutoAim)
		{
			BossScript boss = PlayScene.instance.GetBoss();
			if (boss == null)
			{
				return;
			}
			Vector3 vector = (boss.head.transform.position - boss.body.transform.position) * UnityEngine.Random.value + boss.body.transform.position;
			Vector3 position = iWeaponScript.transform.position;
			forward = vector - position;
		}
		else if (iLaunchVector.sqrMagnitude < 0.001f)
		{
			float num = -0.3f;
			float num2 = 0.3f;
			float x = (num - num2) * UnityEngine.Random.value + num2;
			forward = new Vector3(x, 1f, 0f);
			DraggableObject component = iWeaponScript.GetComponent<DraggableObject>();
			if (component != null)
			{
				component.isDraggable = false;
				StartCoroutine(WaitAndEnableDragger(component));
			}
		}
		iWeaponScript.GetComponent<Rigidbody>().AddForce(forward.normalized * iLaunchForce, ForceMode.Acceleration);
		Quaternion rotation = Quaternion.LookRotation(forward, new Vector3(0f, 0f, -1f));
		rotation.x = 0f;
		rotation.y = 0f;
		iWeaponScript.transform.rotation = rotation;
	}

	protected IEnumerator WaitAndEnableDragger(DraggableObject iDraggableObject)
	{
		yield return new WaitForSeconds(0.5f);
		iDraggableObject.isDraggable = true;
	}

	public virtual void DeselectWeaponManager()
	{
		StopCoroutine("DestroyManagerSoon");
		StartCoroutine("DestroyManagerSoon");
	}

	protected virtual IEnumerator DestroyManagerSoon()
	{
		yield return new WaitForSeconds(DEFAULT_WEAPON_MANAGER_DESTROY_TIME);
		if (base.gameObject != null)
		{
			CheckAndDestroyWeaponManager();
		}
	}

	protected virtual void CheckAndDestroyWeaponManager()
	{
		if (currentWeaponCount > 0 || PlayScene.instance.GetCurrentWeaponID() == weaponID)
		{
			return;
		}
		try
		{
			if (this != null && base.gameObject != null)
			{
				UnityEngine.Object.Destroy(base.gameObject);
				if (GameModel.IsLowEndDevice())
				{
					GameModel.instance.UnloadUnusedAssetSoon(1f);
				}
			}
		}
		catch
		{
			Debug.LogWarning("Caught strange weapon manager error");
		}
	}

	public virtual void ReselectWeaponManager()
	{
		MonoBehaviour.print("Reselected : " + weaponID);
	}

	public int GetWeaponCount()
	{
		return currentWeaponCount;
	}

	public WeaponID GetWeaponID()
	{
		return weaponID;
	}

	protected virtual void DestroyWeaponHandler(WeaponScript iWeaponScript)
	{
		iWeaponScript.destroyWeaponDelegate = (WeaponScript.DestroyWeaponDelegate)Delegate.Remove(iWeaponScript.destroyWeaponDelegate, new WeaponScript.DestroyWeaponDelegate(DestroyWeaponHandler));
		currentWeaponCount--;
		DestroyManagerSoon();
	}

	private void UpdatedWeaponLevelHandler(WeaponLevel iWeaponLevel)
	{
		weaponLevel = iWeaponLevel;
		if (GameModel.isTestMode)
		{
			MonoBehaviour.print("UPGRADED to:" + iWeaponLevel);
		}
	}

	protected virtual void bossDeathHandler(bool iIsDramaticKill, WeaponID iWeaponID, BodyPart iBodyPart, bool iHadCrown)
	{
		if (iWeaponID == weaponID && GameModel.IsRatedR())
		{
			if (severLimbsOnKill == Sever.contactedLimbOnly && UnityEngine.Random.value < severChance)
			{
				PlayScene.instance.GetBoss().SeverBossLimb(iBodyPart.gameObject, doEvenIfDead: true);
			}
			else if (severLimbsOnKill == Sever.allLimbs && UnityEngine.Random.value < severChance)
			{
				BossScript boss = PlayScene.instance.GetBoss();
				boss.SeverBossLimb(BodyPartType.Head, doEvenIfDead: true);
				boss.SeverBossLimb(BodyPartType.LeftFoot, doEvenIfDead: true);
				boss.SeverBossLimb(BodyPartType.RightFoot, doEvenIfDead: true);
				boss.SeverBossLimb(BodyPartType.LeftHand, doEvenIfDead: true);
				boss.SeverBossLimb(BodyPartType.RightHand, doEvenIfDead: true);
			}
		}
	}

	protected virtual void SkinChangeHandler(WeaponID wepID, SkinID sknID)
	{
		if (weaponID != wepID)
		{
			Debug.LogWarning("Mismatched weapon id");
			return;
		}
		currentSkin = sknID;
		if (weaponCustomizationSprites != null)
		{
			WeaponCustomizationSprite[] array = weaponCustomizationSprites;
			foreach (WeaponCustomizationSprite weaponCustomizationSprite in array)
			{
				weaponCustomizationSprite.SetSkin(currentSkin);
			}
		}
	}
}
