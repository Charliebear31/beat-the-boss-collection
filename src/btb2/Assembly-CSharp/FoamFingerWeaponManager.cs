using UnityEngine;

public class FoamFingerWeaponManager : SlashWeaponManager
{
	public override void WeaponManagerAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		base.WeaponManagerAction(iTouchedGO, iBeganPos, iEndedPos, iTouchType);
		if (iTouchType == TouchType.OnBegan && slashWeaponScript != null)
		{
			(slashWeaponScript as FoamFingerWeaponScript).changeColour();
		}
	}
}
