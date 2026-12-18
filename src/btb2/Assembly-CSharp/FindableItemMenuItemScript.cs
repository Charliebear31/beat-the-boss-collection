using UnityEngine;

public class FindableItemMenuItemScript : MonoBehaviour
{
	public UIButton boxBG;

	public UIButton icon;

	public UIButton rareness;

	public UIButton checkMark;

	private WeaponID weaponID = WeaponID.None;

	private WeaponPartID weaponPartID;

	public void Start()
	{
	}

	public void Update()
	{
	}

	public void InitScript(WeaponPartID iWeaponPartID)
	{
		WeaponPartInfo weaponPartInfo = GameModel.instance.GetWeaponPartInfo(iWeaponPartID);
		weaponPartID = iWeaponPartID;
		base.gameObject.name = string.Concat("findable_", weaponID, "_", weaponPartID);
		if (weaponPartInfo.hasFound)
		{
			checkMark.enabled = true;
		}
		else
		{
			checkMark.enabled = false;
		}
		if (weaponPartInfo.rareness != WeaponPartRareness.Rare && weaponPartInfo.rareness != WeaponPartRareness.Legendary)
		{
		}
	}

	public void OnClick()
	{
		MonoBehaviour.print(string.Concat("weapoinID: ", weaponID, "   part:", weaponPartID));
	}
}
