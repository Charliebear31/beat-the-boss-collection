using System;
using UnityEngine;

public class BlunderBussWeaponManagerScript : WeaponManager
{
	public WeaponScript Blunderbuss;

	protected override void Start()
	{
		base.Start();
	}

	public override void InitWeaponManager(WeaponID iWeaponID)
	{
		base.InitWeaponManager(iWeaponID);
		WeaponInfo weaponInfo = GameModel.instance.GetWeaponInfo(iWeaponID);
		if (weaponInfo != null)
		{
			weaponInfo.updatedWeaponLevelDelegate = (WeaponInfo.UpdatedWeaponLevelDelegate)Delegate.Combine(weaponInfo.updatedWeaponLevelDelegate, new WeaponInfo.UpdatedWeaponLevelDelegate(UpdatedWeaponLevelHandlerBlunderbuss));
		}
	}

	protected void UpdatedWeaponLevelHandlerBlunderbuss(WeaponLevel iWeaponLevel)
	{
		if (Blunderbuss != null)
		{
			Blunderbuss.DestroyWeapon();
		}
	}

	public override void WeaponManagerAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		if (Blunderbuss == null)
		{
			Blunderbuss = CreateWeapon(iTouchedGO, iBeganPos, iEndedPos, 0f, iTouchType);
		}
	}

	protected override void OnDestroy()
	{
		base.OnDestroy();
		WeaponInfo weaponInfo = GameModel.instance.GetWeaponInfo(weaponID);
		if (weaponInfo != null)
		{
			weaponInfo.updatedWeaponLevelDelegate = (WeaponInfo.UpdatedWeaponLevelDelegate)Delegate.Remove(weaponInfo.updatedWeaponLevelDelegate, new WeaponInfo.UpdatedWeaponLevelDelegate(UpdatedWeaponLevelHandlerBlunderbuss));
		}
	}
}
