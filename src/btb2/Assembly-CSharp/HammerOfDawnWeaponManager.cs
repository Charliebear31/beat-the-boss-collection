using UnityEngine;

public class HammerOfDawnWeaponManager : WeaponManager
{
	public int[] ammoCount = new int[2];

	public float[] reloadTime = new float[2];

	public AudioClip reloadSound;

	protected int ammoRemain = -1;

	public Color[] colours;

	protected bool lockedOn;

	protected bool weaponActive;

	public AudioClip[] chargingSounds;

	protected override void Start()
	{
		ammoRemain = ammoCount[GetWeaponLevel()];
		weaponActive = true;
		base.Start();
	}

	public override void WeaponManagerAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		if (ammoRemain <= 0)
		{
			ReloadGun();
		}
		else if (coolDownTimer <= 0f)
		{
			lockedOn = true;
			ammoRemain--;
			base.WeaponManagerAction(iTouchedGO, iBeganPos, iEndedPos, iTouchType);
		}
		if (initialAutoFireTimer > 0f && isAutoFiring)
		{
			GHTool.PlaySound(chargingSounds, base.transform.position);
		}
		if (iTouchType == TouchType.OnEnded)
		{
			lockedOn = false;
		}
	}

	public override void InitWeaponManager(WeaponID iWeaponID)
	{
		base.InitWeaponManager(iWeaponID);
		ammoRemain = ammoCount[GetWeaponLevel()];
	}

	protected virtual void ReloadGun()
	{
		ammoRemain = ammoCount[GetWeaponLevel()];
		coolDownTimer = reloadTime[GetWeaponLevel()];
	}

	public override void DeselectWeaponManager()
	{
		weaponActive = false;
		base.DeselectWeaponManager();
	}

	protected override WeaponScript CreateWeapon(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float iLaunchForce, TouchType iTouchType)
	{
		weaponActive = true;
		return base.CreateWeapon(iTouchedGO, iBeganPos, iEndedPos, iLaunchForce, iTouchType);
	}
}
