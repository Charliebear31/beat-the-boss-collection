using UnityEngine;

public class SandWormWeaponManager : WeaponManager
{
	protected override void LaunchWeapon(WeaponScript iWeaponScript, Vector3 iLaunchVector, float iLaunchForce, bool iTapToAutoAim)
	{
		(iWeaponScript as SandWormWeaponScript).doPunch();
	}
}
