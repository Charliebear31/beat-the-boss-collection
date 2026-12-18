using UnityEngine;

public class DragonWeaponManager : WeaponManager
{
	protected DragonWeaponScript dragonWeaponScript;

	public override void WeaponManagerAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		switch (iTouchType)
		{
		case TouchType.OnBegan:
			if (dragonWeaponScript == null)
			{
				dragonWeaponScript = CreateWeapon(iTouchedGO, iBeganPos, iEndedPos, launchForce, iTouchType) as DragonWeaponScript;
			}
			break;
		case TouchType.OnMoved:
			if (dragonWeaponScript != null)
			{
				dragonWeaponScript.DoFlame(iEndedPos);
			}
			break;
		case TouchType.OnEnded:
			if (dragonWeaponScript != null)
			{
				dragonWeaponScript.DoneFlame();
			}
			break;
		}
	}
}
