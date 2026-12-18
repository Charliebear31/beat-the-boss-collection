using UnityEngine;

public class PumpkinBGEWeaponManager : SlashWeaponManager
{
	protected PumpkinBGEWeaponScript PumpkinBGEWeaponScript;

	public override void WeaponManagerAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		if (iTouchType == TouchType.OnBegan)
		{
			if (PumpkinBGEWeaponScript == null)
			{
				PumpkinBGEWeaponScript = CreateWeapon(iTouchedGO, iBeganPos, iEndedPos, launchForce, iTouchType) as PumpkinBGEWeaponScript;
			}
			else if (PumpkinBGEWeaponScript != null)
			{
				GHTool.PlaySound(PumpkinBGEWeaponScript.creationSounds, iEndedPos);
				PumpkinBGEWeaponScript.gameObject.transform.position = iEndedPos;
				PumpkinBGEWeaponScript.flip = true;
			}
		}
		if (iTouchType == TouchType.OnMoved && PumpkinBGEWeaponScript != null)
		{
			PumpkinBGEWeaponScript.MoveAndLook(iTouchedGO, iBeganPos, iEndedPos);
		}
		if (iTouchType == TouchType.OnEnded && PumpkinBGEWeaponScript != null)
		{
			PumpkinBGEWeaponScript.gameObject.transform.position = GHConst.POS_OFF_SCREEN;
		}
	}

	protected override WeaponScript CreateWeapon(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float iLaunchForce, TouchType iTouchType)
	{
		return base.CreateWeapon(iTouchedGO, iBeganPos, iEndedPos, iLaunchForce, iTouchType) as PumpkinBGEWeaponScript;
	}

	protected override void OnDestroy()
	{
		base.OnDestroy();
		if (PumpkinBGEWeaponScript != null)
		{
			Object.Destroy(PumpkinBGEWeaponScript.gameObject);
		}
	}
}
