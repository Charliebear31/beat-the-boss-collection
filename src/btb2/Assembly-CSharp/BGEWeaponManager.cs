using UnityEngine;

public class BGEWeaponManager : SlashWeaponManager
{
	protected BGEWeaponScript BGEWeaponScript;

	public override void WeaponManagerAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		if (iTouchType == TouchType.OnBegan)
		{
			if (BGEWeaponScript == null)
			{
				BGEWeaponScript = CreateWeapon(iTouchedGO, iBeganPos, iEndedPos, launchForce, iTouchType) as BGEWeaponScript;
			}
			else if (BGEWeaponScript != null)
			{
				GHTool.PlaySound(BGEWeaponScript.creationSounds, iEndedPos);
				BGEWeaponScript.gameObject.transform.position = iEndedPos;
				BGEWeaponScript.flip = true;
			}
		}
		if (iTouchType == TouchType.OnMoved && BGEWeaponScript != null)
		{
			BGEWeaponScript.MoveAndLook(iTouchedGO, iBeganPos, iEndedPos);
		}
		if (iTouchType == TouchType.OnEnded && BGEWeaponScript != null)
		{
			BGEWeaponScript.gameObject.transform.position = GHConst.POS_OFF_SCREEN;
		}
	}

	protected override WeaponScript CreateWeapon(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float iLaunchForce, TouchType iTouchType)
	{
		return base.CreateWeapon(iTouchedGO, iBeganPos, iEndedPos, iLaunchForce, iTouchType) as BGEWeaponScript;
	}

	protected override void OnDestroy()
	{
		base.OnDestroy();
		if (BGEWeaponScript != null)
		{
			Object.Destroy(BGEWeaponScript.gameObject);
		}
	}
}
