using UnityEngine;

public class MultiRocketWeaponManager : WeaponManager
{
	protected override void LaunchWeapon(WeaponScript iWeaponScript, Vector3 iLaunchVector, float iLaunchForce, bool iTapToAutoAim)
	{
	}

	public override void WeaponManagerAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		WeaponScript weaponScript = CreateWeapon(iTouchedGO, iBeganPos, iEndedPos, 0f, iTouchType);
		if (weaponScript != null)
		{
			weaponScript.gameObject.transform.position = GHConst.POS_OFF_SCREEN;
		}
	}
}
