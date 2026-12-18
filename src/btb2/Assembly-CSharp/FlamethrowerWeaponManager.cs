using UnityEngine;

public class FlamethrowerWeaponManager : GunWeaponManager
{
	public AudioRepeatScript flameSound;

	public override void WeaponManagerAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		base.WeaponManagerAction(iTouchedGO, iBeganPos, iEndedPos, iTouchType);
		if (iTouchType == TouchType.OnBegan)
		{
			flameSound.StartLoop();
		}
		if (iTouchType == TouchType.OnEnded)
		{
			flameSound.StopLoop();
		}
	}
}
