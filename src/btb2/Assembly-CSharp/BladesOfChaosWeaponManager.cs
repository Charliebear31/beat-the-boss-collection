using System;
using System.Collections;
using UnityEngine;

public class BladesOfChaosWeaponManager : WeaponManager
{
	protected GameObject Shark;

	protected int ComboNum;

	public GameObject BladeProp;

	private GameObject LeftBlade;

	private Vector3 leftPos = Vector3.zero;

	private bool leftHide;

	private int leftHideCount;

	private int rightHideCount;

	private bool rightHide;

	private Vector3 rightPos = Vector3.zero;

	private GameObject RightBlade;

	public int BladeHitCount;

	protected double updateTime = 0.03;

	public double startUpTime = 2.0;

	protected double timestamp;

	private Camera fpscamera;

	private Camera mainCamera;

	private Vector3 lastCameraPos = Vector3.zero;

	private bool canCameraShake = true;

	protected override void Awake()
	{
		base.Awake();
		LeftBlade = UnityEngine.Object.Instantiate(BladeProp) as GameObject;
		leftPos.x = -0.8f;
		leftPos.y = -0.8f;
		leftPos.z = -0.8f;
		LeftBlade.transform.position = leftPos;
		RightBlade = UnityEngine.Object.Instantiate(BladeProp) as GameObject;
		rightPos.x = 0.8f;
		rightPos.y = -0.8f;
		rightPos.z = -0.8f;
		RightBlade.transform.position = rightPos;
		Vector3 localScale = LeftBlade.gameObject.transform.localScale;
		localScale.x = 1.5f;
		localScale.y = 1.5f;
		LeftBlade.gameObject.transform.localScale = localScale;
		LeftBlade.gameObject.transform.Rotate(0f, 0f, -30f);
		localScale = RightBlade.gameObject.transform.localScale;
		localScale.x = -1.5f;
		localScale.y = 1.5f;
		RightBlade.gameObject.transform.localScale = localScale;
		RightBlade.gameObject.transform.Rotate(0f, 0f, 30f);
		fpscamera = PlayScene.instance.FPSCamera;
		fpscamera.enabled = true;
		mainCamera = PlayScene.instance.mainCamera;
	}

	protected override void Update()
	{
	}

	protected override WeaponScript CreateWeapon(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float iLaunchForce, TouchType iTouchType)
	{
		return null;
	}

	public override void DeselectWeaponManager()
	{
		GHTool.ScaleTo(LeftBlade.gameObject, new Vector3(1E-06f, 0f, 0f), 0.3f);
		GHTool.ScaleTo(RightBlade.gameObject, new Vector3(-1E-06f, 0f, 0f), 0.3f);
		LeftBlade.GetComponent<BladesOfChaosWeaponPropScript>().TurnOffPs();
		RightBlade.GetComponent<BladesOfChaosWeaponPropScript>().TurnOffPs();
	}

	protected override void DestroyWeaponHandler(WeaponScript iWeaponScript)
	{
		iWeaponScript.destroyWeaponDelegate = (WeaponScript.DestroyWeaponDelegate)Delegate.Remove(iWeaponScript.destroyWeaponDelegate, new WeaponScript.DestroyWeaponDelegate(DestroyWeaponHandler));
		base.DestroyWeaponHandler(iWeaponScript);
	}

	protected override IEnumerator DestroyManagerSoon()
	{
		UnityEngine.Object.Destroy(LeftBlade);
		UnityEngine.Object.Destroy(RightBlade);
		return base.DestroyManagerSoon();
	}

	public override void InitWeaponManager(WeaponID iWeaponID)
	{
		base.InitWeaponManager(iWeaponID);
	}

	protected override void LaunchWeapon(WeaponScript iWeaponScript, Vector3 iLaunchVector, float iLaunchForce, bool iTapToAutoAim)
	{
	}

	public override void ReselectWeaponManager()
	{
		GHTool.ScaleTo(LeftBlade.gameObject, new Vector3(1.5f, 1.5f, 0f), 0.3f);
		GHTool.ScaleTo(RightBlade.gameObject, new Vector3(-1.5f, 1.5f, 0f), 0.3f);
		LeftBlade.GetComponent<BladesOfChaosWeaponPropScript>().TurnOnPs();
		RightBlade.GetComponent<BladesOfChaosWeaponPropScript>().TurnOnPs();
		fpscamera.enabled = true;
	}

	protected override void Start()
	{
		BossScript.bossDeathDelegate = (BossScript.BossDeathDelegate)Delegate.Combine(BossScript.bossDeathDelegate, new BossScript.BossDeathDelegate(BossDeathHandler));
	}

	public override void WeaponManagerAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		bool flag = false;
		if (iTouchType == TouchType.OnBegan)
		{
			initialAutoFireTimer = coolDownInitialAutoFire;
			isAutoFiring = false;
			swipeTimer = 1f;
			flag = true;
		}
		else if (!(coolDownTimer > 0f))
		{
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
			}
		}
		if (flag)
		{
			StartCoroutine(LaunchBlade(iBeganPos));
		}
	}

	public IEnumerator LaunchBlade(Vector3 aimPosition)
	{
		Vector3 BladeStartPos = Vector3.zero;
		string pathName = string.Empty;
		float initRotation = 0f;
		float finalRotation = 90f;
		float rotationTime = 0.5f;
		bool directionBlade = true;
		bool[] arms = new bool[2] { rightHide, leftHide };
		int armUsed = 0;
		Vector3[] pathNodeList = new Vector3[2]
		{
			Vector3.zero,
			Vector3.zero
		};
		string pathName15 = string.Empty;
		bool dualBlade = false;
		Vector3 BladeStartPos3 = Vector3.zero;
		Vector3[] pathNodeList2 = new Vector3[2]
		{
			Vector3.zero,
			Vector3.zero
		};
		float initRotation2 = 0f;
		float finalRotation2 = 90f;
		float rotationTime2 = 0.5f;
		int repeats = 0;
		BossScript BS = PlayScene.instance.GetBoss();
		ComboNum = CheckCombo();
		int comboHits = 2;
		float actionTime = 1.3f;
		float hideBladeActionTime = 0.3f;
		bool willPauseHit = false;
		bool neverPauseHit = false;
		bool doTimeScale = false;
		float timeScaleMagnitude = 0.5f;
		float timeScaleDuration = 1f;
		switch (ComboNum)
		{
		case 0:
			pathName = "BladePathR_1";
			pathNodeList = GetPaths(pathName);
			pathNodeList[1].x = aimPosition.x + 0.2f;
			pathNodeList[2].x = aimPosition.x - 0.2f;
			break;
		case 1:
			pathName = "BladePathL_1";
			pathNodeList = GetPaths(pathName);
			pathNodeList[1].x = aimPosition.x - 0.2f;
			pathNodeList[2].x = aimPosition.x + 0.2f;
			finalRotation = -90f;
			directionBlade = false;
			armUsed = 1;
			break;
		case 2:
			pathName = "BladePathR_2";
			pathNodeList = GetPaths(pathName);
			pathNodeList[1].y = aimPosition.y + 0.2f;
			pathNodeList[2].y = aimPosition.y - 0.2f;
			initRotation = -20f;
			finalRotation = 0f;
			rotationTime = 0.3f;
			break;
		case 3:
			pathName = "BladePathL_2";
			pathNodeList = GetPaths(pathName);
			pathNodeList[1].y = aimPosition.y + 0.2f;
			pathNodeList[2].y = aimPosition.y - 0.2f;
			initRotation = 20f;
			finalRotation = 0f;
			directionBlade = false;
			rotationTime = 0.3f;
			armUsed = 1;
			break;
		case 4:
			pathName = "BladePathR_3";
			pathNodeList = GetPaths(pathName);
			pathNodeList[1].x = aimPosition.x;
			pathNodeList[2].x = aimPosition.x;
			initRotation = 180f;
			finalRotation = 0f;
			rotationTime = 0.3f;
			break;
		case 5:
			pathName = "BladePathL_3";
			pathNodeList = GetPaths(pathName);
			pathNodeList[1].x = aimPosition.x;
			pathNodeList[2].x = aimPosition.x;
			initRotation = -180f;
			finalRotation = 0f;
			directionBlade = false;
			rotationTime = 0.3f;
			armUsed = 1;
			break;
		case 6:
			pathName = "BladePathR_4";
			pathNodeList = GetPaths(pathName);
			pathNodeList[1].x = aimPosition.x;
			pathNodeList[2].x = aimPosition.x;
			initRotation = 0f;
			finalRotation = 180f;
			rotationTime = 0.3f;
			repeats = 1;
			actionTime = 0.7f;
			break;
		case 7:
			pathName = "BladePathL_4";
			pathNodeList = GetPaths(pathName);
			pathNodeList[1].x = aimPosition.x;
			pathNodeList[2].x = aimPosition.x;
			initRotation = 0f;
			finalRotation = -180f;
			directionBlade = false;
			rotationTime = 0.3f;
			repeats = 1;
			actionTime = 0.7f;
			armUsed = 1;
			break;
		case 8:
		{
			pathName = "BladePathL_5";
			pathNodeList = GetPaths(pathName);
			for (int l = 0; l < pathNodeList.Length; l++)
			{
				ref Vector3 reference2 = ref pathNodeList[l];
				reference2 = pathNodeList[l] + aimPosition - mainCamera.transform.position;
			}
			initRotation = 0f;
			finalRotation = 90f;
			rotationTime = 0.9f;
			actionTime = 0.9f;
			break;
		}
		case 9:
		{
			pathName = "BladePathR_5";
			pathNodeList = GetPaths(pathName);
			for (int k = 0; k < pathNodeList.Length; k++)
			{
				ref Vector3 reference = ref pathNodeList[k];
				reference = pathNodeList[k] + aimPosition - mainCamera.transform.position;
			}
			initRotation = 0f;
			finalRotation = -90f;
			directionBlade = false;
			rotationTime = 0.9f;
			armUsed = 1;
			actionTime = 0.9f;
			break;
		}
		case 10:
			dualBlade = true;
			pathName = "dualBladePathL_1";
			pathName15 = "dualBladePathR_1";
			pathNodeList = GetPaths(pathName);
			pathNodeList2 = GetPaths(pathName15);
			pathNodeList[1].x = aimPosition.x + 0.2f;
			pathNodeList[1].y = aimPosition.y - 0.2f;
			pathNodeList[2].x = aimPosition.x - 0.2f;
			pathNodeList[2].y = aimPosition.y + 0.2f;
			pathNodeList2[1].x = aimPosition.x - 0.2f;
			pathNodeList2[1].y = aimPosition.y - 0.2f;
			pathNodeList2[2].x = aimPosition.x + 0.2f;
			pathNodeList2[2].y = aimPosition.y + 0.2f;
			initRotation = 0f;
			finalRotation = 90f;
			directionBlade = false;
			rotationTime = 0.9f;
			armUsed = 1;
			initRotation2 = 0f;
			finalRotation2 = -90f;
			directionBlade = false;
			rotationTime2 = 0.9f;
			armUsed = 1;
			neverPauseHit = true;
			repeats = 2;
			break;
		case 11:
			pathName = "BladePathR_1";
			pathNodeList = GetPaths(pathName);
			pathNodeList[1].x = aimPosition.x + 0.2f;
			pathNodeList[2].x = aimPosition.x - 0.2f;
			comboHits = 5;
			willPauseHit = true;
			doTimeScale = true;
			timeScaleMagnitude = 0.6f;
			timeScaleDuration = 1f;
			break;
		case 12:
			dualBlade = true;
			pathName = "BladePathR_2";
			pathNodeList = GetPaths(pathName);
			pathNodeList[1].y = aimPosition.y + 0.2f;
			pathNodeList[2].y = aimPosition.y - 0.2f;
			initRotation = -20f;
			finalRotation = 0f;
			rotationTime = 0.3f;
			comboHits = 4;
			willPauseHit = true;
			pathName15 = "BladePathL_2";
			pathNodeList2 = GetPaths(pathName15);
			pathNodeList2[1].y = aimPosition.y + 0.2f;
			pathNodeList2[2].y = aimPosition.y - 0.2f;
			initRotation2 = 20f;
			finalRotation2 = 0f;
			directionBlade = false;
			rotationTime2 = 0.3f;
			armUsed = 1;
			break;
		}
		BladeStartPos = pathNodeList[0] - mainCamera.transform.position;
		BladeStartPos3 = pathNodeList2[0] - mainCamera.transform.position;
		bool canFire = false;
		if (!directionBlade && !arms[armUsed] && !dualBlade)
		{
			GHTool.ScaleTo(LeftBlade.gameObject, new Vector3(0f, 0f, 0f), hideBladeActionTime);
			GHTool.MoveTo(LeftBlade.gameObject, BladeStartPos, hideBladeActionTime);
			leftHide = true;
			LeftBlade.GetComponent<BladesOfChaosWeaponPropScript>().TurnOffPs();
			canFire = true;
			ComboNum++;
		}
		else if (directionBlade && !arms[armUsed] && !dualBlade)
		{
			GHTool.ScaleTo(RightBlade.gameObject, new Vector3(-1E-06f, 0f, 0f), hideBladeActionTime);
			GHTool.MoveTo(RightBlade.gameObject, BladeStartPos, hideBladeActionTime);
			rightHide = true;
			RightBlade.GetComponent<BladesOfChaosWeaponPropScript>().TurnOffPs();
			canFire = true;
			ComboNum++;
		}
		else if (!arms[0] && !arms[1] && dualBlade)
		{
			GHTool.ScaleTo(LeftBlade.gameObject, new Vector3(0f, 0f, 0f), hideBladeActionTime);
			GHTool.MoveTo(LeftBlade.gameObject, BladeStartPos, hideBladeActionTime);
			leftHide = true;
			LeftBlade.GetComponent<BladesOfChaosWeaponPropScript>().TurnOffPs();
			GHTool.ScaleTo(RightBlade.gameObject, new Vector3(-1E-06f, 0f, 0f), hideBladeActionTime);
			GHTool.MoveTo(RightBlade.gameObject, BladeStartPos3, hideBladeActionTime);
			rightHide = true;
			RightBlade.GetComponent<BladesOfChaosWeaponPropScript>().TurnOffPs();
			canFire = true;
			ComboNum++;
		}
		yield return new WaitForSeconds(hideBladeActionTime);
		if (canFire && !dualBlade)
		{
			for (int i = 0; i <= repeats; i++)
			{
				if (doTimeScale)
				{
					PlayScene.instance.AlterTime(timeScaleMagnitude, timeScaleDuration);
				}
				BladeOfChaosWeaponScript blade = (BladeOfChaosWeaponScript)base.CreateWeapon(weaponPrefab, BladeStartPos, BladeStartPos, 0f, TouchType.OnBegan);
				if ((UnityEngine.Random.Range(1, 100) < 12 || willPauseHit) && !neverPauseHit)
				{
					blade.doShinku = true;
					blade.shinkuHits = comboHits;
				}
				blade.registerBladeHit = (BladeOfChaosWeaponScript.RegisterHit)Delegate.Combine(blade.registerBladeHit, new BladeOfChaosWeaponScript.RegisterHit(RegisterBladeHitHandler));
				blade.gameObject.transform.position = BladeStartPos;
				blade.StartTrail();
				blade.dragger.gameObject.transform.position = pathNodeList[3];
				blade.dragger.gameObject.transform.parent = null;
				blade.dragger.gameObject.rigidbody.isKinematic = true;
				iTween.MoveTo(blade.gameObject, iTween.Hash("path", pathNodeList, "time", actionTime));
				Quaternion iRotation = base.transform.rotation;
				iRotation.x = 0f;
				iRotation.y = 0f;
				iRotation.z = initRotation;
				blade.gameObject.transform.rotation = iRotation;
				if (directionBlade)
				{
					Vector3 scale = blade.gameObject.transform.localScale;
					scale.x *= -1f;
					blade.gameObject.transform.localScale = scale;
				}
				GHTool.RotateTo(blade.gameObject, new Vector3(0f, 0f, finalRotation), rotationTime);
				GHTool.PlaySound(blade.creationSounds[0]);
				yield return new WaitForSeconds(actionTime - 0.1f);
			}
			if (!directionBlade)
			{
				if (leftHide)
				{
					StopCoroutine("hideLeftBlade");
					StartCoroutine("hideLeftBlade");
				}
				else
				{
					leftHideCount += 10;
				}
			}
			else if (directionBlade)
			{
				if (rightHide)
				{
					StopCoroutine("hideRightBlade");
					StartCoroutine("hideRightBlade");
				}
				else
				{
					rightHideCount += 10;
				}
			}
		}
		else
		{
			if (!canFire || !dualBlade)
			{
				yield break;
			}
			for (int j = 0; j <= repeats; j++)
			{
				if (doTimeScale)
				{
					PlayScene.instance.AlterTime(timeScaleMagnitude, timeScaleDuration);
				}
				BladeOfChaosWeaponScript blade2 = (BladeOfChaosWeaponScript)base.CreateWeapon(weaponPrefab, BladeStartPos, BladeStartPos, 0f, TouchType.OnBegan);
				blade2.registerBladeHit = (BladeOfChaosWeaponScript.RegisterHit)Delegate.Combine(blade2.registerBladeHit, new BladeOfChaosWeaponScript.RegisterHit(RegisterBladeHitHandler));
				blade2.gameObject.transform.position = BladeStartPos;
				blade2.StartTrail();
				blade2.dragger.gameObject.transform.position = pathNodeList[3];
				blade2.dragger.gameObject.transform.parent = null;
				blade2.dragger.gameObject.rigidbody.isKinematic = true;
				iTween.MoveTo(blade2.gameObject, iTween.Hash("path", pathNodeList, "time", actionTime));
				Quaternion iRotation2 = base.transform.rotation;
				iRotation2.x = 0f;
				iRotation2.y = 0f;
				iRotation2.z = initRotation;
				blade2.gameObject.transform.rotation = iRotation2;
				GHTool.RotateTo(blade2.gameObject, new Vector3(0f, 0f, finalRotation), rotationTime);
				BladeOfChaosWeaponScript bladeRight = (BladeOfChaosWeaponScript)base.CreateWeapon(weaponPrefab, BladeStartPos3, BladeStartPos3, 0f, TouchType.OnBegan);
				bladeRight.registerBladeHit = (BladeOfChaosWeaponScript.RegisterHit)Delegate.Combine(bladeRight.registerBladeHit, new BladeOfChaosWeaponScript.RegisterHit(RegisterBladeHitHandler));
				bladeRight.gameObject.transform.position = BladeStartPos;
				bladeRight.StartTrail();
				bladeRight.dragger.gameObject.transform.position = pathNodeList2[3];
				bladeRight.dragger.gameObject.transform.parent = null;
				bladeRight.dragger.gameObject.rigidbody.isKinematic = true;
				iTween.MoveTo(bladeRight.gameObject, iTween.Hash("path", pathNodeList2, "time", actionTime));
				Quaternion iRotation3 = base.transform.rotation;
				iRotation3.x = 0f;
				iRotation3.y = 0f;
				iRotation3.z = initRotation2;
				bladeRight.gameObject.transform.rotation = iRotation3;
				Vector3 scale2 = blade2.gameObject.transform.localScale;
				scale2.x *= -1f;
				blade2.gameObject.transform.localScale = scale2;
				GHTool.RotateTo(bladeRight.gameObject, new Vector3(0f, 0f, finalRotation2), rotationTime2);
				GHTool.PlaySound(blade2.creationSounds[0]);
				if ((UnityEngine.Random.Range(1, 100) < 20 || willPauseHit) && !neverPauseHit)
				{
					blade2.doShinku = true;
					blade2.shinkuHits = comboHits;
					bladeRight.doShinku = true;
					bladeRight.shinkuHits = comboHits;
					leftHideCount += comboHits;
					rightHideCount += comboHits;
				}
				yield return new WaitForSeconds(actionTime - 0.1f);
			}
			StopCoroutine("hideLeftBlade");
			StartCoroutine("hideLeftBlade");
			StopCoroutine("hideRightBlade");
			StartCoroutine("hideRightBlade");
		}
	}

	public bool RegisterBladeHitHandler()
	{
		BladeHitCount++;
		if (BladeHitCount >= ComboNum && canCameraShake)
		{
			BladeHitCount = ComboNum;
			PlayScene.instance.mainCameraScript.shakeCamera(0.115f, 0.007f);
			return true;
		}
		return false;
	}

	public int CheckCombo()
	{
		if (ComboNum > 12)
		{
			ComboNum = 0;
			BladeHitCount = 0;
		}
		if (ComboNum != 0 && ComboNum % 2 == 0)
		{
			MonoBehaviour.print("Combo :" + ComboNum + " / HitNum " + BladeHitCount);
			if (ComboNum <= BladeHitCount)
			{
				BladeHitCount = ComboNum;
				return ComboNum;
			}
			BladeHitCount = 0;
			return 0;
		}
		return ComboNum;
	}

	public IEnumerator hideLeftBlade()
	{
		while (leftHideCount > 0)
		{
			yield return new WaitForSeconds(0.1f);
			leftHideCount--;
		}
		leftHide = false;
		Vector3 tempPos = leftPos;
		tempPos.y = -2f;
		LeftBlade.transform.position = tempPos;
		GHTool.ScaleTo(LeftBlade.gameObject, new Vector3(1.5f, 1.5f, 0f), 0.2f);
		GHTool.MoveTo(LeftBlade.gameObject, leftPos, 0.2f);
		LeftBlade.GetComponent<BladesOfChaosWeaponPropScript>().TurnOnPs();
	}

	public IEnumerator hideRightBlade()
	{
		while (rightHideCount > 0)
		{
			yield return new WaitForSeconds(0.1f);
			rightHideCount--;
		}
		rightHide = false;
		Vector3 tempPos = rightPos;
		tempPos.y = -2f;
		RightBlade.transform.position = tempPos;
		GHTool.ScaleTo(RightBlade.gameObject, new Vector3(-1.5f, 1.5f, 0f), 0.2f);
		GHTool.MoveTo(RightBlade.gameObject, rightPos, 0.2f);
		RightBlade.GetComponent<BladesOfChaosWeaponPropScript>().TurnOnPs();
	}

	public Vector3[] GetPaths(string pathName)
	{
		pathName = pathName.ToLower();
		Vector3[] array = new Vector3[2]
		{
			Vector3.zero,
			Vector3.zero
		};
		if (iTweenPath.paths.ContainsKey(pathName))
		{
			array = iTweenPath.GetPath(pathName);
			for (int i = 0; i < array.Length; i++)
			{
				array[i] += mainCamera.transform.position;
			}
			return array;
		}
		return null;
	}

	private IEnumerator AutoDestroyWeapon(BladeOfChaosWeaponScript bladeweapon, float iTime)
	{
		yield return new WaitForSeconds(iTime);
		bladeweapon.DestroyWeapon();
	}

	private IEnumerator DestroyObject(GameObject gameObj, float iTime)
	{
		yield return new WaitForSeconds(iTime);
		UnityEngine.Object.Destroy(gameObj);
	}

	protected void BossDeathHandler(bool iIsDramaticKill, BossID iBossID, WeaponID iWeaponID, BodyPart iBodyPart)
	{
		MonoBehaviour.print(ComboNum);
		if (ComboNum >= 12 && GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective63).objectiveState == ObjectiveState.Showing)
		{
			GameModel.instance.CompleteObjective(ObjectiveID.Objective63);
		}
	}

	protected override void OnDestroy()
	{
		BossScript.bossDeathDelegate = (BossScript.BossDeathDelegate)Delegate.Remove(BossScript.bossDeathDelegate, new BossScript.BossDeathDelegate(BossDeathHandler));
		base.OnDestroy();
	}
}
