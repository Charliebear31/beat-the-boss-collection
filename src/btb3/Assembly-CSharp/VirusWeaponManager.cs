using System;
using UnityEngine;

public class VirusWeaponManager : WeaponManager
{
	public int[] numberOfVirus = new int[2] { 10, 20 };

	public AudioClip spawnSound;

	private const int OBJECTIVE_DODGE_WEAPON_COUNT = 20;

	private const float OBJECTIVE_DODGE_TIME = 5f;

	protected override WeaponScript CreateWeapon(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float iLaunchForce, TouchType iTouchType)
	{
		WeaponScript weaponScript = null;
		int num = numberOfVirus[GetWeaponLevel()];
		float num2 = 360f / (float)num;
		float num3 = 0f;
		for (int i = 0; i < num; i++)
		{
			GameObject gameObject = UnityEngine.Object.Instantiate(weaponPrefab);
			if (gameObject == null)
			{
				break;
			}
			weaponScript = gameObject.GetComponent<WeaponScript>();
			WeaponScript weaponScript2 = weaponScript;
			weaponScript2.destroyWeaponDelegate = (WeaponScript.DestroyWeaponDelegate)Delegate.Combine(weaponScript2.destroyWeaponDelegate, new WeaponScript.DestroyWeaponDelegate(DestroyWeaponHandler));
			weaponScript.InitWeaponScript(iEndedPos, GetWeaponLevel());
			currentWeaponCount++;
			if (weaponID == WeaponID.Virus)
			{
				VirusWeaponScript obj = (VirusWeaponScript)weaponScript;
				obj.virusHitDelegate = (VirusWeaponScript.VirusHitDelegate)Delegate.Combine(obj.virusHitDelegate, new VirusWeaponScript.VirusHitDelegate(VirusHitHandler));
			}
			Vector3 iLaunchVector = Quaternion.Euler(0f, 0f, num3) * Vector3.up;
			num3 += num2;
			LaunchWeapon(weaponScript, iLaunchVector, iLaunchForce, tapToAutoAim);
			if (isCustomizable && weaponScript != null)
			{
				weaponScript.InitializeCustomization(currentSkin);
			}
		}
		if (weaponID == WeaponID.Virus && currentWeaponCount >= 20)
		{
			Invoke("CheckWeaponCount", 5f);
		}
		SoundManager.instance.PlaySound(spawnSound);
		return weaponScript;
	}

	private void VirusHitHandler()
	{
		if (base.gameObject == null)
		{
			Debug.LogError("dennis needs to be slapped!");
			return;
		}
		CancelInvoke("CheckWeaponCount");
		if (currentWeaponCount >= 20)
		{
			Invoke("CheckWeaponCount", 5f);
		}
	}

	protected override void DestroyWeaponHandler(WeaponScript iWeaponScript)
	{
		base.DestroyWeaponHandler(iWeaponScript);
		VirusWeaponScript obj = (VirusWeaponScript)iWeaponScript;
		obj.virusHitDelegate = (VirusWeaponScript.VirusHitDelegate)Delegate.Remove(obj.virusHitDelegate, new VirusWeaponScript.VirusHitDelegate(VirusHitHandler));
		if (currentWeaponCount < 20)
		{
			CancelInvoke("CheckWeaponCount");
		}
	}

	private void CheckWeaponCount()
	{
		if (currentWeaponCount >= 20)
		{
			if (GameModel.isTestMode)
			{
				Debug.Log("Objective Complete: Spawn 20 viruses and don't let boss get hit for 5 seconds.");
			}
			ObjectiveModel.instance.AddToObjective(ObjectiveID.ObjTrivia4, 1);
		}
	}
}
