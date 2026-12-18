using System;
using System.Collections.Generic;

public class WeaponCustomizationList
{
	public CustomizationType customizationType;

	public Type customizationTypeEnum;

	public List<SingleCustomizationInfo> customizations;

	public WeaponCustomizationList(CustomizationType customizationType, Type enumType)
	{
		this.customizationType = customizationType;
		customizationTypeEnum = enumType;
		customizations = new List<SingleCustomizationInfo>();
	}
}
