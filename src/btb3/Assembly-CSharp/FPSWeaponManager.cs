using System;
using System.Collections;
using UnityEngine;

public class FPSWeaponManager : WeaponManager
{
	public float moveToSpeed = 0.1f;

	public float rotateToSpeed = 0.1f;

	public GameObject[] shotPSOnBulletCreationPrefab = new GameObject[2];

	public Transform muzzleTransform;

	public Vector3 initialPosition = GHConst.POS_OFF_SCREEN;

	public Vector3 initialPositionIpad = GHConst.POS_OFF_SCREEN;

	public FPSWeaponMovementType movement;

	public bool trackMovement;

	protected Camera maincamera;

	protected Camera fpscamera;

	protected override void Start()
	{
		base.Start();
		base.transform.position = GetInitialPosition();
		fpscamera = PlayScene.instance.FPSCamera;
		fpscamera.enabled = true;
		maincamera = PlayScene.instance.mainCamera;
	}

	public override void WeaponManagerAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		base.WeaponManagerAction(iTouchedGO, iBeganPos, iEndedPos, iTouchType);
		iEndedPos -= maincamera.transform.position;
		if (movement == FPSWeaponMovementType.rotateFromCenter)
		{
			Vector3 forward = iEndedPos - base.transform.position;
			Quaternion quaternion = Quaternion.LookRotation(forward, new Vector3(0f, 0f, -1f));
			quaternion.x = 0f;
			quaternion.y = 0f;
			GHTool.RotateTo(base.gameObject, quaternion.eulerAngles, rotateToSpeed);
		}
		else if (movement == FPSWeaponMovementType.slideAcrossScreen)
		{
			float num = iEndedPos.x * -1f;
			Vector3 position = base.transform.position;
			position.x = num;
			float y = GetInitialPosition().y + num * num * 0.002f * ((!(base.transform.rotation.eulerAngles.z <= 180f)) ? (360f - base.transform.rotation.eulerAngles.z) : base.transform.rotation.eulerAngles.z);
			position.y = y;
			GHTool.MoveTo(base.gameObject, position, moveToSpeed);
			Vector3 forward2 = iEndedPos - base.transform.position;
			Quaternion quaternion2 = Quaternion.LookRotation(forward2, new Vector3(0f, 0f, -1f));
			quaternion2.x = 0f;
			quaternion2.y = 0f;
			GHTool.RotateTo(base.gameObject, quaternion2.eulerAngles, rotateToSpeed);
		}
		else if (movement == FPSWeaponMovementType.slideAcrossScreenInverted)
		{
			float num2 = iEndedPos.x * 0.6f;
			Vector3 position2 = base.transform.position;
			position2.x = num2;
			float y2 = GetInitialPosition().y + num2 * num2 * 0.002f * ((!(base.transform.rotation.eulerAngles.z <= 180f)) ? (360f - base.transform.rotation.eulerAngles.z) : base.transform.rotation.eulerAngles.z);
			position2.y = y2;
			GHTool.MoveTo(base.gameObject, position2, moveToSpeed);
			Vector3 forward3 = iEndedPos - base.transform.position;
			Quaternion quaternion3 = Quaternion.LookRotation(forward3, new Vector3(0f, 0f, -1f));
			quaternion3.x = 0f;
			quaternion3.y = 0f;
			GHTool.RotateTo(base.gameObject, quaternion3.eulerAngles, rotateToSpeed);
		}
	}

	protected override WeaponScript CreateWeapon(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float iLaunchForce, TouchType iTouchType)
	{
		WeaponScript weaponScript = null;
		int num = GetWeaponLevel();
		bool flag = false;
		if (currentWeaponCount < maximumCount[num] || !maxCountPreventsCreation)
		{
			flag = true;
		}
		if (flag && iTouchedGO != null && iTouchType == TouchType.OnMoved)
		{
			flag = false;
		}
		if (flag && currentWeaponCount >= maximumCount[num] && !maxCountPreventsCreation && weaponPrefab.GetComponent<WeaponScript>() != null)
		{
			WeaponManagerHandler.RemoveWeaponGO(weaponID, weaponPrefab.GetComponent<WeaponScript>().destroyTime);
			currentWeaponCount--;
		}
		if (flag)
		{
			GameObject gameObject = WeaponManagerHandler.InstantiateWeapon(weaponPrefab);
			if (gameObject != null)
			{
				weaponScript = gameObject.GetComponent<WeaponScript>();
				WeaponScript weaponScript2 = weaponScript;
				weaponScript2.destroyWeaponDelegate = (WeaponScript.DestroyWeaponDelegate)Delegate.Combine(weaponScript2.destroyWeaponDelegate, new WeaponScript.DestroyWeaponDelegate(DestroyWeaponHandler));
				currentWeaponCount++;
				weaponScript.InitWeaponScript(iEndedPos, GetWeaponLevel());
				LaunchWeapon(weaponScript, iEndedPos, iLaunchForce, tapToAutoAim);
			}
			GameObject gameObject2 = null;
			gameObject2 = shotPSOnBulletCreationPrefab[GetWeaponLevel()];
			if (gameObject2 != null)
			{
				Vector3 position = muzzleTransform.position;
				position.z = -0.7f;
				Quaternion iRotation = ((movement != FPSWeaponMovementType.slideAcrossScreenInverted) ? Quaternion.LookRotation(muzzleTransform.position, new Vector3(0f, 0f, 1f)) : muzzleTransform.rotation);
				iRotation.x = 0f;
				iRotation.y = 0f;
				PlayScene.instance.InstantiateManagedGO(gameObject2, position, iRotation);
			}
		}
		if (isCustomizable && weaponScript != null)
		{
			weaponScript.InitializeCustomization(currentSkin);
		}
		return weaponScript;
	}

	protected override void LaunchWeapon(WeaponScript iWeaponScript, Vector3 iLaunchVector, float iLaunchForce, bool iTapToAutoAim)
	{
		GameObject gameObject = PlayScene.instance.PickGameObject(PlayScene.instance.mainCamera.WorldToScreenPoint(iLaunchVector));
		if (gameObject != null)
		{
			Debug.Log("FPS Attack: " + gameObject.name);
		}
		if (iWeaponScript.gameObject.GetComponent<FPSWeaponScript>() != null)
		{
			iWeaponScript.gameObject.GetComponent<FPSWeaponScript>().AttackOnObject(gameObject);
		}
		if (muzzleTransform != null && fpscamera != null)
		{
			iWeaponScript.transform.position = PlayScene.instance.mainCamera.ScreenToWorldPoint(fpscamera.WorldToScreenPoint(muzzleTransform.position));
		}
	}

	public override void ReselectWeaponManager()
	{
		base.ReselectWeaponManager();
		fpscamera.enabled = true;
		theTransform.position = GetInitialPosition();
	}

	protected Vector3 GetInitialPosition()
	{
		if (GameModel.IsIPad())
		{
			return initialPositionIpad;
		}
		return initialPosition;
	}

	protected override IEnumerator DestroyManagerSoon()
	{
		yield return new WaitForSeconds(0.001f);
		if (PlayScene.instance.GetCurrentWeaponID() != weaponID)
		{
			theTransform.position = GHConst.POS_OFF_SCREEN;
		}
		yield return new WaitForSeconds(DEFAULT_WEAPON_MANAGER_DESTROY_TIME);
		if (base.gameObject != null)
		{
			CheckAndDestroyWeaponManager();
		}
	}

	protected override void DestroyWeaponHandler(WeaponScript iWeaponScript)
	{
		iWeaponScript.destroyWeaponDelegate = (WeaponScript.DestroyWeaponDelegate)Delegate.Remove(iWeaponScript.destroyWeaponDelegate, new WeaponScript.DestroyWeaponDelegate(DestroyWeaponHandler));
		base.DestroyWeaponHandler(iWeaponScript);
		CheckAndDestroyWeaponManager();
	}
}
