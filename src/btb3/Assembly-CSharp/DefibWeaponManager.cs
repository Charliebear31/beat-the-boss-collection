using System;
using UnityEngine;

public class DefibWeaponManager : WeaponManager
{
	protected override WeaponScript CreateWeapon(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float iLaunchForce, TouchType iTouchType)
	{
		int iWeaponLevel = GetWeaponLevel();
		Vector3 position = PlayScene.instance.mainCamera.transform.position;
		GameObject gameObject = UnityEngine.Object.Instantiate(weaponPrefab);
		WeaponScript component = gameObject.GetComponent<WeaponScript>();
		component.destroyWeaponDelegate = (WeaponScript.DestroyWeaponDelegate)Delegate.Combine(component.destroyWeaponDelegate, new WeaponScript.DestroyWeaponDelegate(DestroyWeaponHandler));
		if (isCustomizable)
		{
			component.InitializeCustomization(currentSkin);
		}
		Vector3 iWeaponPosition = new Vector3(position.x, position.y - 1.75f, -0.54f);
		component.InitWeaponScript(iWeaponPosition, iWeaponLevel);
		LaunchWeapon(component, Vector3.zero, 0f, tapToAutoAim);
		return component;
	}
}
