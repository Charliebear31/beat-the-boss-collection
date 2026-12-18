using UnityEngine;

public class CustomGunWeaponManager : GunWeaponManager
{
	public GameObject shaderGO;

	private Texture texture;

	private Material mat;

	private new SkinID currentSkin;

	protected override void Start()
	{
		mat = shaderGO.GetComponent<Renderer>().material;
		currentSkin = GameModel.instance.weaponModel.allWeaponInfo[weaponID].skinID;
		texture = GHTool.GetSkinFrom(currentSkin);
		mat.SetTexture("_MainTex2", texture);
		base.Start();
	}

	public override void WeaponManagerAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		base.WeaponManagerAction(iTouchedGO, iBeganPos, iEndedPos, iTouchType);
		SkinID skinID = GameModel.instance.GetWeaponInfo(weaponID).skinID;
		if (skinID != currentSkin)
		{
			UpdateSkin(skinID);
		}
	}

	public void UpdateSkin(SkinID iSkin)
	{
		currentSkin = iSkin;
		texture = GHTool.GetSkinFrom(iSkin);
		mat.SetTexture("_MainTex2", texture);
		GameModel.instance.weaponModel.allWeaponInfo[weaponID].SetSkinID(iSkin);
	}
}
