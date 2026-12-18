using System;
using System.Collections.Generic;
using UnityEngine;

public class WeaponCustomizationInfo
{
	private List<WeaponCustomizationList> customizations;

	public WeaponID weaponID { get; private set; }

	public WeaponCustomizationInfo(WeaponID weaponID)
	{
		this.weaponID = weaponID;
		customizations = new List<WeaponCustomizationList>();
	}

	public void AddCustomization(CustomizationType customizationType, Type enumType, object customization, int costCoins, int costDiamonds, string[] name)
	{
		WeaponCustomizationList weaponCustomizationList = null;
		bool flag = false;
		foreach (WeaponCustomizationList customization2 in customizations)
		{
			if (customization2.customizationType == customizationType)
			{
				weaponCustomizationList = customization2;
				flag = true;
				break;
			}
		}
		if (!flag)
		{
			weaponCustomizationList = new WeaponCustomizationList(customizationType, enumType);
			customizations.Add(weaponCustomizationList);
		}
		SingleCustomizationInfo item = new SingleCustomizationInfo(enumType, customization, costCoins, costDiamonds, name);
		weaponCustomizationList.customizations.Add(item);
	}

	public WeaponCustomizationList GetWeaponCustomizationList(CustomizationType customizationType)
	{
		foreach (WeaponCustomizationList customization in customizations)
		{
			if (customization.customizationType == customizationType)
			{
				return customization;
			}
		}
		return null;
	}

	public SingleCustomizationInfo GetSingleCustomizationInfo(CustomizationType customizationType, Type type, object customization)
	{
		WeaponCustomizationList weaponCustomizationList = null;
		bool flag = false;
		foreach (WeaponCustomizationList customization2 in customizations)
		{
			if (customization2.customizationType == customizationType)
			{
				weaponCustomizationList = customization2;
				flag = true;
				break;
			}
		}
		if (!flag)
		{
			Debug.Log("Couldn't find list of type " + customizationType);
			return null;
		}
		foreach (SingleCustomizationInfo customization3 in weaponCustomizationList.customizations)
		{
			if (customization3.customization == customization)
			{
				return customization3;
			}
		}
		Debug.Log("Couldn't find customization of type ");
		return null;
	}
}
