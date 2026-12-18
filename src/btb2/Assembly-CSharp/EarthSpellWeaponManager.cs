using UnityEngine;

public class EarthSpellWeaponManager : WeaponManager
{
	protected override void LaunchWeapon(WeaponScript iWeaponScript, Vector3 iLaunchVector, float iLaunchForce, bool iTapToAutoAim)
	{
		(iWeaponScript as EarthSpellWeaponScript).doPunch();
	}
}
