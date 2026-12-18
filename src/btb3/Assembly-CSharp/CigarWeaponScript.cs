public class CigarWeaponScript : BranderWeaponScript
{
	public override void InitializeCustomization(SkinID skinID)
	{
		base.InitializeCustomization(skinID);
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
				return;
			}
			weaponCustomizationSprites = new WeaponCustomizationSprite[componentsInChildren.Length + 1];
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				weaponCustomizationSprites[i] = componentsInChildren[i];
			}
			weaponCustomizationSprites[weaponCustomizationSprites.Length - 1] = component;
		}
		WeaponCustomizationSprite[] array = weaponCustomizationSprites;
		foreach (WeaponCustomizationSprite weaponCustomizationSprite in array)
		{
			weaponCustomizationSprite.SetSkin(currentSkin);
		}
	}

	protected override void SkinChangeHandler(WeaponID wepID, SkinID sknID)
	{
		base.SkinChangeHandler(wepID, sknID);
		WeaponCustomizationSprite[] array = weaponCustomizationSprites;
		foreach (WeaponCustomizationSprite weaponCustomizationSprite in array)
		{
			weaponCustomizationSprite.SetSkin(currentSkin);
		}
	}
}
