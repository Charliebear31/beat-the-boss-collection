using System;
using UnityEngine;

public class WorkshopWeaponPartItemScript : MonoBehaviour
{
	public delegate void WorkshopWeaponPartDelegate(WeaponPartID weaponPartID);

	public WeaponPartID weaponPartID;

	public tk2dSprite icon;

	public tk2dSprite rarenessSprite;

	public SpriteText count;

	public UIButton weaponPartClickButton;

	public bool isLoaded;

	public WorkshopWeaponPartDelegate workshopWeaponPartDelegate;

	public void InitScript(WeaponPartID iWeaponPartID, WorkshopWeaponPartDelegate iWorkshopWeaponPartDelegate)
	{
		if (icon == null || rarenessSprite == null || count == null)
		{
			Debug.LogError("WeaponPartItemScript inspector variable not setup!");
			return;
		}
		if (!isLoaded)
		{
			weaponPartID = iWeaponPartID;
			WeaponPartInfo weaponPartInfo = GameModel.instance.GetWeaponPartInfo(weaponPartID);
			if (weaponPartInfo != null)
			{
				if (weaponPartInfo.rareness == WeaponPartRareness.Rare)
				{
					GHTool.ChangeSprite(rarenessSprite, "workshopWeaponPartRarenessRare");
				}
				else if (weaponPartInfo.rareness == WeaponPartRareness.Legendary)
				{
					GHTool.ChangeSprite(rarenessSprite, "workshopWeaponPartRarenessLegendary");
				}
			}
			GHTool.ChangeSprite(icon, "iconWeaponPart" + iWeaponPartID);
		}
		UpdateIconCount();
		workshopWeaponPartDelegate = (WorkshopWeaponPartDelegate)Delegate.Combine(workshopWeaponPartDelegate, iWorkshopWeaponPartDelegate);
		weaponPartClickButton.AddInputDelegate(WeaponPartClicked);
		isLoaded = true;
	}

	public void UpdateIconCount()
	{
		if (weaponPartID != 0)
		{
			WeaponPartInfo weaponPartInfo = GameModel.instance.GetWeaponPartInfo(weaponPartID);
			Color color = ((weaponPartInfo.count <= 0) ? GHConst.COLOR_DISABLED : GHConst.COLOR_REGULAR);
			icon.color = color;
			count.Text = weaponPartInfo.count.ToString();
		}
	}

	private void WeaponPartClicked(ref POINTER_INFO ptr)
	{
		if (ptr.evt == POINTER_INFO.INPUT_EVENT.TAP)
		{
			MonoBehaviour.print("weapon part clicked! (wepaon part item script)");
			if (workshopWeaponPartDelegate != null)
			{
				workshopWeaponPartDelegate(weaponPartID);
			}
		}
	}
}
