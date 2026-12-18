using UnityEngine;

public class MeteorChunkWeaponScript : MolotovFireScript
{
	private WeaponCustomizationSprite weaponCustomizationSprite;

	public void SetSkin(SkinID skinID)
	{
		weaponCustomizationSprite = GetComponentInChildren<WeaponCustomizationSprite>();
		if (weaponCustomizationSprite == null)
		{
			Debug.LogError("WeaponCustomizationSprite not found!!");
		}
		weaponCustomizationSprite.SetSkin(skinID);
	}
}
