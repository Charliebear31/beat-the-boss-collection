using UnityEngine;

public class TouchHoldWeaponManager : WeaponManager
{
	protected TouchHoldWeaponScript weapon;

	protected override void Start()
	{
		base.Start();
		if (weapon == null)
		{
			weapon = CreateWeapon(null, GHConst.POS_OFF_SCREEN, GHConst.POS_OFF_SCREEN, 0f, TouchType.OnBegan) as TouchHoldWeaponScript;
		}
	}

	protected override WeaponScript CreateWeapon(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float iLaunchForce, TouchType iTouchType)
	{
		WeaponScript weaponScript = null;
		int iWeaponLevel = GetWeaponLevel();
		GameObject gameObject = WeaponManagerHandler.InstantiateWeapon(weaponPrefab);
		if (gameObject != null)
		{
			weaponScript = gameObject.GetComponent<WeaponScript>();
		}
		if (weaponScript != null)
		{
			weaponScript.InitWeaponScript(iEndedPos, iWeaponLevel);
		}
		if (isCustomizable && weaponScript != null)
		{
			weaponScript.InitializeCustomization(currentSkin);
		}
		return weaponScript;
	}

	public override void WeaponManagerAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		switch (iTouchType)
		{
		case TouchType.OnBegan:
			if (weapon == null)
			{
				weapon = CreateWeapon(iTouchedGO, iBeganPos, iEndedPos, launchForce, iTouchType) as TouchHoldWeaponScript;
			}
			if (weapon != null)
			{
				weapon.MoveWeapon(iBeganPos, iEndedPos);
			}
			break;
		case TouchType.OnMoved:
			if (weapon != null)
			{
				weapon.MoveWeapon(iBeganPos, iEndedPos);
			}
			break;
		case TouchType.OnEnded:
			if (weapon != null)
			{
				weapon.HideWeapon(iBeganPos, iEndedPos);
			}
			break;
		}
	}

	protected override void OnDestroy()
	{
		if (weapon != null)
		{
			Object.Destroy(weapon.gameObject);
		}
		base.OnDestroy();
	}
}
