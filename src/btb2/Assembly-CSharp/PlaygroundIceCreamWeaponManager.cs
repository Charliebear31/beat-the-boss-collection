using System;

public class PlaygroundIceCreamWeaponManager : BananaWeaponManager
{
	protected override void DestroyWeaponHandler(WeaponScript iWeaponScript)
	{
		iWeaponScript.destroyWeaponDelegate = (WeaponScript.DestroyWeaponDelegate)Delegate.Remove(iWeaponScript.destroyWeaponDelegate, new WeaponScript.DestroyWeaponDelegate(DestroyWeaponHandler));
		currentWeaponCount--;
	}
}
