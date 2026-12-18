using System;
using UnityEngine;

public class LightningWeaponManager : WeaponManager
{
	public AudioClip[] stormSound;

	public override void InitWeaponManager(WeaponID iWeaponID)
	{
		base.InitWeaponManager(iWeaponID);
		ReselectWeaponManager();
	}

	public override void ReselectWeaponManager()
	{
		base.ReselectWeaponManager();
		PlayScene.instance.whiteLightController.SetPositionBack();
		PlayScene.instance.whiteLightController.SetAlpha(0.7f, 1f, Color.black);
		SoundManager.instance.PlaySound(stormSound, base.gameObject.transform.position);
	}

	public override void DeselectWeaponManager()
	{
		base.DeselectWeaponManager();
		PlayScene.instance.whiteLightController.SetAlpha(0f, 1f, Color.gray);
	}

	protected override WeaponScript CreateWeapon(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float iLaunchForce, TouchType iTouchType)
	{
		if (iTouchedGO != null)
		{
			Debug.Log(iTouchedGO.gameObject.name);
		}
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
				Vector3 vector = iEndedPos - iBeganPos;
				Vector3 position = PlayScene.instance.mainCamera.transform.position;
				Vector3 zero = Vector3.zero;
				Vector3 zero2 = Vector3.zero;
				float num2 = PlayScene.instance.mainCamera.orthographicSize * 1.5f;
				float num3 = num2 * PlayScene.instance.mainCamera.aspect;
				Vector3 vector2 = new Vector3(iEndedPos.x, num2, 0f);
				zero = iEndedPos - vector2;
				zero2 = vector2;
				weaponScript.InitWeaponScript(zero2, GetWeaponLevel());
				LaunchWeapon(weaponScript, zero, launchForce, tapToAutoAim);
			}
		}
		return weaponScript;
	}

	protected override void LaunchWeapon(WeaponScript iWeaponScript, Vector3 iLaunchVector, float iLaunchForce, bool iTapToAutoAim)
	{
		base.LaunchWeapon(iWeaponScript, iLaunchVector, iLaunchForce, iTapToAutoAim);
		Vector3 zero = Vector3.zero;
		zero = iLaunchVector;
		iWeaponScript.GetComponent<Rigidbody>().AddForce(zero.normalized * iLaunchForce, ForceMode.Acceleration);
	}
}
