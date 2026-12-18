using UnityEngine;

public class CactusWeaponManager : WeaponManager
{
	public AudioClip music;

	public float musicVolume = 1f;

	protected AudioSource musicAS;

	protected override void Start()
	{
		base.Start();
		theTransform.position = Vector3.zero;
	}

	protected override WeaponScript CreateWeapon(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float iLaunchForce, TouchType iTouchType)
	{
		if (currentWeaponCount == 0)
		{
			musicAS = SoundManager.instance.PlaySound(music);
		}
		if (musicAS != null)
		{
			musicAS.loop = true;
		}
		return base.CreateWeapon(iTouchedGO, iBeganPos, iEndedPos, iLaunchForce, iTouchType);
	}

	protected override void LaunchWeapon(WeaponScript iWeaponScript, Vector3 iLaunchVector, float iLaunchForce, bool iTapToAutoAim)
	{
		base.LaunchWeapon(iWeaponScript, iLaunchVector, iLaunchForce, iTapToAutoAim);
		CactusWeaponScript component = iWeaponScript.gameObject.GetComponent<CactusWeaponScript>();
		if (musicAS != null)
		{
			component.cactusMusic = musicAS;
			musicAS.volume = musicVolume;
		}
	}
}
