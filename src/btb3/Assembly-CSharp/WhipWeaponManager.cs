using UnityEngine;

public class WhipWeaponManager : WeaponManager
{
	protected WhipWeaponScript whipWeaponScript;

	protected BossScript boss;

	protected override void Start()
	{
		base.Start();
		if (whipWeaponScript == null)
		{
			whipWeaponScript = CreateWeapon(null, GHConst.POS_OFF_SCREEN, GHConst.POS_OFF_SCREEN, 0f, TouchType.OnBegan) as WhipWeaponScript;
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
			weaponScript.InitWeaponScript(GHConst.POS_OFF_SCREEN, iWeaponLevel);
		}
		return weaponScript;
	}

	public override void WeaponManagerAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		switch (iTouchType)
		{
		case TouchType.OnBegan:
			if (whipWeaponScript == null)
			{
				whipWeaponScript = CreateWeapon(iTouchedGO, iBeganPos, iEndedPos, launchForce, iTouchType) as WhipWeaponScript;
			}
			if (whipWeaponScript != null)
			{
				whipWeaponScript.MoveWeapon(iTouchedGO, iBeganPos, iEndedPos, 0f);
				whipWeaponScript.StartWhip();
			}
			break;
		case TouchType.OnMoved:
			if (whipWeaponScript != null)
			{
				whipWeaponScript.MoveWeapon(iTouchedGO, iBeganPos, iEndedPos, 0.5f);
			}
			break;
		case TouchType.OnEnded:
			if (whipWeaponScript != null)
			{
				whipWeaponScript.StopWhip();
			}
			break;
		}
	}

	protected override void OnDestroy()
	{
		if (whipWeaponScript != null)
		{
			Object.Destroy(whipWeaponScript.gameObject);
		}
		base.OnDestroy();
	}
}
