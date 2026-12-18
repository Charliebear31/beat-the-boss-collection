using System;

public class SingleCustomizationInfo
{
	public Type customizationTypeEnum;

	public object customization;

	public int costCoins;

	public int costDiamonds;

	public string[] name;

	public SingleCustomizationInfo(Type customizationTypeEnum, object customization, int costCoins, int costDiamonds, string[] name)
	{
		this.customizationTypeEnum = customizationTypeEnum;
		this.customization = customization;
		this.costCoins = costCoins;
		this.costDiamonds = costDiamonds;
		this.name = name;
	}
}
