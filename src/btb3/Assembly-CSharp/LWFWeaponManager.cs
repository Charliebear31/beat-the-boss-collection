using UnityEngine;

public class LWFWeaponManager : WeaponManager
{
	protected HeldLWFWeaponScript lwfWeaponScript;

	protected override void Start()
	{
		base.Start();
		if (lwfWeaponScript == null)
		{
			lwfWeaponScript = CreateWeapon(null, GHConst.POS_OFF_SCREEN, GHConst.POS_OFF_SCREEN, 0f, TouchType.OnBegan) as HeldLWFWeaponScript;
		}
		currentWeaponCount--;
	}

	public override void WeaponManagerAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		switch (iTouchType)
		{
		case TouchType.OnBegan:
			if (lwfWeaponScript == null)
			{
				lwfWeaponScript = CreateWeapon(iTouchedGO, iBeganPos, iEndedPos, launchForce, iTouchType) as HeldLWFWeaponScript;
			}
			if (lwfWeaponScript != null)
			{
				lwfWeaponScript.MoveWeapon(iTouchedGO, iBeganPos, iEndedPos, 0f);
				lwfWeaponScript.StartWeapon();
			}
			break;
		case TouchType.OnMoved:
			if (lwfWeaponScript != null)
			{
				lwfWeaponScript.MoveWeapon(iTouchedGO, iBeganPos, iEndedPos, 0.5f);
			}
			break;
		case TouchType.OnEnded:
			if (lwfWeaponScript != null)
			{
				lwfWeaponScript.StopWeapon();
			}
			break;
		}
	}

	protected override void OnDestroy()
	{
		if (lwfWeaponScript != null)
		{
			Object.Destroy(lwfWeaponScript.gameObject);
		}
		base.OnDestroy();
	}
}
