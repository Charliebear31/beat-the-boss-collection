using System;
using System.Collections;
using UnityEngine;

public class CannonWeaponManager : WeaponManager
{
	protected GameObject tank;

	protected float resetTouchTime = 300f;

	protected float resetTouchTimer;

	protected bool touchExpired;

	protected override void Awake()
	{
		base.Awake();
	}

	protected override WeaponScript CreateWeapon(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float iLaunchForce, TouchType iTouchType)
	{
		return null;
	}

	public override void DeselectWeaponManager()
	{
		if (tank != null)
		{
			CannonWeaponScript component = tank.GetComponent<CannonWeaponScript>();
			if (component != null)
			{
				component.moveOutOfPosition();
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
		tank = WeaponManagerHandler.InstantiateWeapon(weaponPrefab);
		tank.GetComponent<WeaponScript>().InitWeaponScript(Vector3.zero, GetWeaponLevel());
	}

	protected override void LaunchWeapon(WeaponScript iWeaponScript, Vector3 iLaunchVector, float iLaunchForce, bool iTapToAutoAim)
	{
	}

	public override void ReselectWeaponManager()
	{
		if (tank == null)
		{
			InitWeaponManager(weaponID);
		}
	}

	protected override void Update()
	{
		resetTouchTimer += Time.deltaTime;
		if (resetTouchTimer > resetTouchTime)
		{
			WeaponManagerAction(null, Vector3.zero, Vector3.zero, TouchType.OnEnded);
			touchExpired = true;
			resetTouchTimer = 0f;
			DeselectWeaponManager();
		}
	}

	public override void WeaponManagerAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		if (iTouchType == TouchType.OnBegan)
		{
			resetTouchTimer = 0f;
			touchExpired = false;
		}
		if (tank != null)
		{
			CannonWeaponScript component = tank.GetComponent<CannonWeaponScript>();
			if (component != null && !touchExpired)
			{
				component.WeaponAction(iTouchedGO, iBeganPos, iEndedPos, iTouchType);
			}
		}
		else
		{
			InitWeaponManager(weaponID);
		}
	}
}
