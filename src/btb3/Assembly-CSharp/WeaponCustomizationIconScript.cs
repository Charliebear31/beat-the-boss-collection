using UnityEngine;

public class WeaponCustomizationIconScript : MonoBehaviour
{
	public WeaponID weaponID;

	protected WeaponCustomizationSprite[] weaponCustomizationSprites;

	protected virtual void Start()
	{
		WeaponCustomizationSprite component = GetComponent<WeaponCustomizationSprite>();
		WeaponCustomizationSprite[] componentsInChildren = GetComponentsInChildren<WeaponCustomizationSprite>();
		if (component == null && componentsInChildren != null && componentsInChildren.Length > 0)
		{
			weaponCustomizationSprites = componentsInChildren;
		}
		else if (component != null && (componentsInChildren == null || componentsInChildren.Length <= 0))
		{
			weaponCustomizationSprites = new WeaponCustomizationSprite[1];
			weaponCustomizationSprites[0] = component;
		}
		else
		{
			if (!(component != null) || componentsInChildren == null || componentsInChildren.Length <= 0)
			{
				Debug.LogError("Can't find customization script!");
				return;
			}
			weaponCustomizationSprites = new WeaponCustomizationSprite[componentsInChildren.Length + 1];
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				weaponCustomizationSprites[i] = componentsInChildren[i];
			}
			weaponCustomizationSprites[weaponCustomizationSprites.Length - 1] = component;
		}
		SwitchSkin(GameModel.instance.weaponModel.GetWeaponInfo(weaponID).skinID);
	}

	public virtual void SwitchSkin(SkinID iSkinID)
	{
		WeaponCustomizationSprite[] array = weaponCustomizationSprites;
		foreach (WeaponCustomizationSprite weaponCustomizationSprite in array)
		{
			weaponCustomizationSprite.SetSkin(iSkinID);
		}
	}

	public virtual void SetTextureScale(float iScale)
	{
		WeaponCustomizationSprite[] array = weaponCustomizationSprites;
		foreach (WeaponCustomizationSprite weaponCustomizationSprite in array)
		{
			weaponCustomizationSprite.SetTextureScale(iScale);
		}
	}
}
