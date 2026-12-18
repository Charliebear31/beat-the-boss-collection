using UnityEngine;

public class WhatsNewContainerScript : MonoBehaviour
{
	public SpriteText displayNameText;

	public tk2dSprite weaponSprite;

	public void InitWhatsNewContainer(WeaponID iWeaponID)
	{
		WeaponInfo weaponInfo = GameModel.instance.weaponModel.GetWeaponInfo(iWeaponID);
		string iNewSpriteName = "iconWeapon" + iWeaponID;
		GHTool.ChangeSprite(weaponSprite.gameObject, iNewSpriteName);
		displayNameText.Text = weaponInfo.GetWeaponName();
	}
}
