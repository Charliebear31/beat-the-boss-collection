using UnityEngine;

public class DrillWeaponManager : SlashWeaponManager
{
	protected DrillWeaponScript DrillWeaponScript;

	public override void WeaponManagerAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		if (iTouchType == TouchType.OnBegan)
		{
			if (DrillWeaponScript == null)
			{
				DrillWeaponScript = CreateWeapon(iTouchedGO, iBeganPos, iEndedPos, launchForce, iTouchType) as DrillWeaponScript;
			}
			else if (DrillWeaponScript != null)
			{
				GHTool.PlaySound(DrillWeaponScript.creationSounds, iEndedPos);
				DrillWeaponScript.gameObject.transform.position = iEndedPos;
				DrillWeaponScript.flip = true;
			}
		}
		if (iTouchType == TouchType.OnMoved && DrillWeaponScript != null)
		{
			DrillWeaponScript.MoveAndLook(iTouchedGO, iBeganPos, iEndedPos);
		}
		if (iTouchType == TouchType.OnEnded && DrillWeaponScript != null)
		{
			DrillWeaponScript.gameObject.transform.position = GHConst.POS_OFF_SCREEN;
		}
	}

	protected override WeaponScript CreateWeapon(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float iLaunchForce, TouchType iTouchType)
	{
		return base.CreateWeapon(iTouchedGO, iBeganPos, iEndedPos, iLaunchForce, iTouchType) as DrillWeaponScript;
	}

	protected override void OnDestroy()
	{
		base.OnDestroy();
		if (DrillWeaponScript != null)
		{
			Object.Destroy(DrillWeaponScript.gameObject);
		}
	}
}
