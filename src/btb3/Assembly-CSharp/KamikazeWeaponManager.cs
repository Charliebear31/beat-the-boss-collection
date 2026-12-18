using System;
using UnityEngine;

public class KamikazeWeaponManager : WeaponManager
{
	public float torqueMultiplier = 0.1f;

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
				Vector3 zero = Vector3.zero;
				Vector3 zero2 = Vector3.zero;
				float num2 = PlayScene.instance.mainCamera.orthographicSize * 1.5f;
				float x = num2 * PlayScene.instance.mainCamera.aspect;
				Vector3 vector = new Vector3(x, num2, 0f);
				if (iEndedPos.x > 0f)
				{
					vector.x *= -1f;
				}
				zero = iEndedPos - vector;
				zero2 = vector;
				weaponScript.InitWeaponScript(zero2, GetWeaponLevel());
				LaunchWeapon(weaponScript, zero, launchForce, tapToAutoAim);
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
		Vector3 zero = Vector3.zero;
		zero = iLaunchVector;
		if (zero.x > 0f)
		{
			GHTool.ScaleBy(iWeaponScript.gameObject, new Vector3(-1f, 1f, 1f), 0f);
		}
		if (GetWeaponLevel() == 1 && (double)UnityEngine.Random.value < 0.25)
		{
			KamikazeWeaponScript component = iWeaponScript.gameObject.GetComponent<KamikazeWeaponScript>();
			component.sendHamster();
			iLaunchForce /= 1.5f;
		}
		iWeaponScript.GetComponent<Rigidbody>().AddForce(zero.normalized * iLaunchForce, ForceMode.Acceleration);
		iWeaponScript.GetComponent<Rigidbody>().AddTorque(Vector3.forward * iLaunchForce * torqueMultiplier, ForceMode.Acceleration);
		Quaternion rotation = Quaternion.LookRotation(iLaunchVector, new Vector3(0f, 0f, -1f));
		rotation.x = 0f;
		rotation.y = 0f;
		iWeaponScript.transform.rotation = rotation;
	}
}
