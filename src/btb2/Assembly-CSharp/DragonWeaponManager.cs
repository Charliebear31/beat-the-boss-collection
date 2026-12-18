using System;
using System.Collections;
using UnityEngine;

public class DragonWeaponManager : WeaponManager
{
	protected GameObject dragon;

	protected float resetTouchTime = 300f;

	protected float resetTouchTimer;

	protected bool touchExpired;

	protected override WeaponScript CreateWeapon(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float iLaunchForce, TouchType iTouchType)
	{
		return null;
	}

	public override void DeselectWeaponManager()
	{
		if (dragon != null)
		{
			DragonScript component = dragon.GetComponent<DragonScript>();
			if (!(component != null))
			{
			}
		}
	}

	protected override void DestroyWeaponHandler(WeaponScript iWeaponScript)
	{
		iWeaponScript.destroyWeaponDelegate = (WeaponScript.DestroyWeaponDelegate)Delegate.Remove(iWeaponScript.destroyWeaponDelegate, new WeaponScript.DestroyWeaponDelegate(DestroyWeaponHandler));
	}

	protected override IEnumerator DestroyManagerSoon()
	{
		return base.DestroyManagerSoon();
	}

	public override void InitWeaponManager(WeaponID iWeaponID)
	{
		base.InitWeaponManager(iWeaponID);
		dragon = WeaponManagerHandler.InstantiateWeapon(weaponPrefab);
		dragon.GetComponent<WeaponScript>().InitWeaponScript(Vector3.zero, GetWeaponLevel());
	}

	protected override void LaunchWeapon(WeaponScript iWeaponScript, Vector3 iLaunchVector, float iLaunchForce, bool iTapToAutoAim)
	{
	}

	public override void ReselectWeaponManager()
	{
		if (dragon == null)
		{
			InitWeaponManager(weaponID);
		}
	}

	protected override void Update()
	{
	}

	public override void WeaponManagerAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		if (dragon != null)
		{
			DragonScript component = dragon.GetComponent<DragonScript>();
			if (component != null)
			{
				component.WeaponAction(iTouchedGO, iBeganPos, iEndedPos, iTouchType);
			}
		}
		else
		{
			MonoBehaviour.print("Dragon = NULL");
			dragon = WeaponManagerHandler.InstantiateWeapon(weaponPrefab);
			dragon.GetComponent<WeaponScript>().InitWeaponScript(Vector3.zero, GetWeaponLevel());
		}
	}
}
