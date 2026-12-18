using UnityEngine;

public class NailGunWeaponManager : GunWeaponManager
{
	public tk2dSprite[] MagFrame;

	private int frame;

	private int NailFoot;

	private const int OBJECTIVE_NAIL_FOOT = 50;

	protected override void Start()
	{
		base.Start();
		MagFrame[1].GetComponent<Renderer>().enabled = true;
	}

	protected override WeaponScript CreateWeapon(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float iLaunchForce, TouchType iTouchType)
	{
		MagFrame[frame].GetComponent<Renderer>().enabled = false;
		frame ^= 1;
		if (ammoRemain > 0)
		{
			MagFrame[frame].GetComponent<Renderer>().enabled = true;
		}
		return base.CreateWeapon(iTouchedGO, iBeganPos, iEndedPos, iLaunchForce, iTouchType) as NailGunWeaponScript;
	}

	protected override void ReloadGun()
	{
		base.ReloadGun();
		Invoke("EnableMagFrame", reloadTime[GetWeaponLevel()] / 2f);
	}

	private void EnableMagFrame()
	{
		MagFrame[frame].GetComponent<Renderer>().enabled = true;
	}
}
