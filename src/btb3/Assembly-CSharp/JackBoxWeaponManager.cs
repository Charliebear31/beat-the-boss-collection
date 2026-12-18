using UnityEngine;

public class JackBoxWeaponManager : WeaponManager
{
	public AudioClip music;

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
			musicAS = SoundManager.instance.PlaySound(music, base.gameObject);
			PlayScene.instance.whiteLightController.SetPositionBack();
			PlayScene.instance.whiteLightController.SetAlpha(0.8f, 3f, Color.black);
		}
		if (musicAS != null)
		{
			musicAS.loop = true;
		}
		return base.CreateWeapon(iTouchedGO, iBeganPos, iEndedPos, iLaunchForce, iTouchType);
	}

	protected override void DestroyWeaponHandler(WeaponScript iWeaponScript)
	{
		base.DestroyWeaponHandler(iWeaponScript);
		if (currentWeaponCount == 0 && musicAS != null)
		{
			musicAS.Stop();
		}
	}

	public override void DeselectWeaponManager()
	{
		base.DeselectWeaponManager();
		PlayScene.instance.whiteLightController.SetAlpha(0f, 1f, Color.gray);
	}
}
