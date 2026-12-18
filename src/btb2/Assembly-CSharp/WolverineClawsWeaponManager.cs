using UnityEngine;

public class WolverineClawsWeaponManager : SlashWeaponManager
{
	public override void WeaponManagerAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		base.WeaponManagerAction(iTouchedGO, iBeganPos, iEndedPos, iTouchType);
	}
}
