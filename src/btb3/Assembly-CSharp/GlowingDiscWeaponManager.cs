using UnityEngine;

public class GlowingDiscWeaponManager : MultiPrefabWeaponManager
{
	public override void InitWeaponManager(WeaponID iWeaponID)
	{
		base.InitWeaponManager(iWeaponID);
		ReselectWeaponManager();
	}

	public override void ReselectWeaponManager()
	{
		base.ReselectWeaponManager();
		PlayScene.instance.whiteLightController.SetPositionBack();
		PlayScene.instance.whiteLightController.SetAlpha(0.7f, 1f, Color.black);
	}

	public override void DeselectWeaponManager()
	{
		base.DeselectWeaponManager();
		PlayScene.instance.whiteLightController.SetAlpha(0f, 1f, Color.gray);
	}
}
