using UnityEngine;

public class ClawWeaponManager : SlashWeaponManager
{
	private static GameObject weaponClaw;

	public float[] audioGapByLevel;

	public override void WeaponManagerAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		switch (iTouchType)
		{
		case TouchType.OnBegan:
		{
			if (slashWeaponScript == null)
			{
				slashWeaponScript = CreateWeapon(iTouchedGO, iBeganPos, iEndedPos, launchForce, iTouchType) as SlashWeaponScript;
			}
			else if (slashWeaponScript != null)
			{
				GHTool.PlaySound(slashWeaponScript.creationSounds, iEndedPos);
				slashWeaponScript.gameObject.transform.position = iEndedPos;
			}
			AudioRepeatScript component2 = base.gameObject.GetComponent<AudioRepeatScript>();
			component2.repeateGap = audioGapByLevel[GetWeaponLevel()];
			component2.StartLoop();
			break;
		}
		case TouchType.OnMoved:
			if (slashWeaponScript != null)
			{
				slashWeaponScript.DoSlash(iTouchedGO, iBeganPos, iEndedPos);
			}
			break;
		case TouchType.OnEnded:
		{
			if (slashWeaponScript != null)
			{
				slashWeaponScript.gameObject.transform.position = GHConst.POS_OFF_SCREEN;
			}
			AudioRepeatScript component = base.gameObject.GetComponent<AudioRepeatScript>();
			component.StopLoop();
			break;
		}
		}
	}
}
