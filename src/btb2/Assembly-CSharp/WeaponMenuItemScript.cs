using System;
using System.Collections;
using UnityEngine;

public class WeaponMenuItemScript : MonoBehaviour
{
	public delegate void WeaponMenuItemClickedDelegate(WeaponID iWeaponID);

	public delegate void UpdateCategoryIconDelegate(WeaponCategory iWeaponCategory);

	public tk2dSprite weaponIcon;

	public tk2dSprite weaponLevelIcon;

	public SpriteText displayName;

	public tk2dSprite upgradeIcon;

	public tk2dSprite costIcon;

	public tk2dSprite canAssembleIcon;

	public GameObject newWeaponIcon;

	public SpriteText costLabel;

	public UIButton clickArea;

	public SpriteText lockedLabelPrefab;

	private SpriteText lockedLabel;

	public AudioClip clickSound;

	public GameObject upgradeIconGO;

	private Color COLOR_TRANSPARENT = new Color(1f, 1f, 1f, 0f);

	private Color COLOR_ORIGINAL = new Color(1f, 1f, 1f, 1f);

	private Color COLOR_SEMI_BLACK = new Color(0.4f, 0.4f, 0.4f, 1f);

	private Vector3 UNIQUE_WEAPON_ICON_POS = new Vector3(0.184f, 0.17f, -0.05f);

	private Vector3 COIN_ICON_POS = new Vector3(-0.187f, -0.02f, -0.05f);

	private Vector3 NEW_WEAPON_ICON_POS = new Vector3(0.184f, 0.17f, -0.06f);

	private Vector3 LOCKED_LABEL_POS = new Vector3(0f, 0f, -0.05f);

	private string COIN_ICON = "gameCoin";

	private string UPGRADE_ICON = "hudMenuWeaponMaxed";

	private string UNIQUE_WEAPON_ICON = "hudWeaponUniqueIcon";

	private WeaponID weaponID = WeaponID.None;

	private WeaponInfo info;

	private GameObject newWeaponIconGO;

	public WeaponMenuItemClickedDelegate weaponMenuItemClickedDelegate;

	public static UpdateCategoryIconDelegate updateCategoryIconDelegate;

	public void InitScript(WeaponID iWeaponID, WeaponMenuItemClickedDelegate iWeaponMenuItemClickedDelegate)
	{
		weaponID = iWeaponID;
		info = GameModel.instance.GetWeaponInfo(iWeaponID);
		if (info == null)
		{
			Debug.LogWarning("Cannot find WeaponID in WeaponInfo: " + iWeaponID);
			return;
		}
		PlayerInfo playerInfo = GameModel.instance.playerInfo;
		string iNewSpriteName = "iconWeapon" + iWeaponID;
		GHTool.ChangeSprite(weaponIcon.gameObject, iNewSpriteName);
		weaponIcon.color = COLOR_ORIGINAL;
		displayName.Text = info.GetWeaponName();
		weaponLevelIcon.color = COLOR_TRANSPARENT;
		if (info.weaponUniqueness == WeaponUniqueness.Regular)
		{
			if (info.weaponLevel == WeaponLevel.Locked)
			{
				weaponIcon.color = COLOR_SEMI_BLACK;
				costIcon.color = COLOR_ORIGINAL;
				costLabel.Text = info.costCoin.ToString();
			}
			else if (info.weaponLevel == WeaponLevel.Unlocked)
			{
				weaponIcon.color = COLOR_ORIGINAL;
				costIcon.color = COLOR_TRANSPARENT;
				costLabel.Text = string.Empty;
			}
			else if (info.weaponLevel == WeaponLevel.Maxed)
			{
				ShowWeaponMaxedIcon();
			}
		}
		else if (info.weaponLevel == WeaponLevel.Locked)
		{
			if (playerInfo.level < GHConst.LEVEL_TO_UNLOCK_WORKSHOP)
			{
				AddLockedLabel();
				costIcon.transform.localPosition = new Vector3(UNIQUE_WEAPON_ICON_POS.x, UNIQUE_WEAPON_ICON_POS.y, UNIQUE_WEAPON_ICON_POS.z + 2f);
			}
			else
			{
				costIcon.transform.localPosition = UNIQUE_WEAPON_ICON_POS;
			}
			costLabel.Text = string.Empty;
			weaponIcon.color = COLOR_SEMI_BLACK;
			GHTool.ChangeSprite(costIcon.gameObject, UNIQUE_WEAPON_ICON);
		}
		else if (info.weaponLevel == WeaponLevel.Assembling)
		{
			costLabel.Text = string.Empty;
			weaponIcon.color = COLOR_SEMI_BLACK;
			GHTool.ChangeSprite(costIcon.gameObject, UNIQUE_WEAPON_ICON);
			costIcon.transform.localPosition = UNIQUE_WEAPON_ICON_POS;
		}
		else if (info.weaponLevel == WeaponLevel.Unlocked)
		{
			costLabel.Text = string.Empty;
			weaponIcon.color = COLOR_ORIGINAL;
			costIcon.color = COLOR_TRANSPARENT;
		}
		else if (info.weaponLevel == WeaponLevel.Maxed)
		{
			ShowWeaponMaxedIcon();
		}
		upgradeIcon.color = COLOR_TRANSPARENT;
		if (info.isWeaponNew)
		{
			ShowNewWeaponIcon();
		}
		canAssembleIcon.color = COLOR_TRANSPARENT;
		if (GameModel.instance.CanAssembleWeapon(weaponID) || info.weaponLevel == WeaponLevel.Assembling)
		{
			canAssembleIcon.color = COLOR_ORIGINAL;
		}
		clickArea.AddInputDelegate(WeaponMenuItemHandler);
		weaponMenuItemClickedDelegate = (WeaponMenuItemClickedDelegate)Delegate.Combine(weaponMenuItemClickedDelegate, iWeaponMenuItemClickedDelegate);
		WeaponInfo weaponInfo = info;
		weaponInfo.updatedWeaponLevelDelegate = (WeaponInfo.UpdatedWeaponLevelDelegate)Delegate.Combine(weaponInfo.updatedWeaponLevelDelegate, new WeaponInfo.UpdatedWeaponLevelDelegate(UpdatedWeaponLevelHandler));
		if (info.requiresParts)
		{
			WeaponPartID[] weaponPartsID = info.GetWeaponPartsID();
			foreach (WeaponPartID iWeaponPartID in weaponPartsID)
			{
				WeaponPartInfo weaponPartInfo = GameModel.instance.GetWeaponPartInfo(iWeaponPartID);
				weaponPartInfo.updatedWeaponPartCountDelegate = (WeaponPartInfo.UpdatedWeaponPartCountDelegate)Delegate.Combine(weaponPartInfo.updatedWeaponPartCountDelegate, new WeaponPartInfo.UpdatedWeaponPartCountDelegate(UpdatedWeaponPartCountHandler));
			}
		}
	}

	private void OnDestroy()
	{
		if (info.requiresParts)
		{
			WeaponPartID[] weaponPartsID = info.GetWeaponPartsID();
			foreach (WeaponPartID iWeaponPartID in weaponPartsID)
			{
				WeaponPartInfo weaponPartInfo = GameModel.instance.GetWeaponPartInfo(iWeaponPartID);
				weaponPartInfo.updatedWeaponPartCountDelegate = (WeaponPartInfo.UpdatedWeaponPartCountDelegate)Delegate.Remove(weaponPartInfo.updatedWeaponPartCountDelegate, new WeaponPartInfo.UpdatedWeaponPartCountDelegate(UpdatedWeaponPartCountHandler));
			}
		}
	}

	private void WeaponMenuItemHandler(ref POINTER_INFO ptr)
	{
		if (ptr.evt == POINTER_INFO.INPUT_EVENT.TAP && weaponMenuItemClickedDelegate != null)
		{
			weaponMenuItemClickedDelegate(weaponID);
		}
	}

	private void UpdatedWeaponLevelHandler(WeaponLevel iWeaponLevel)
	{
		switch (iWeaponLevel)
		{
		case WeaponLevel.Unlocked:
			PlayWeaponBoughtAnimation();
			UpdateAssemblingIcon(WeaponPartID.None);
			break;
		case WeaponLevel.Maxed:
			PlayWeaponUpgradedAnimation();
			break;
		}
	}

	private void UpdatedWeaponPartCountHandler(WeaponPartID iWeaponPartID)
	{
		if (canAssembleIcon == null)
		{
			return;
		}
		if (GameModel.instance.CanAssembleWeapon(weaponID) || info.weaponLevel == WeaponLevel.Assembling || info.weaponLevel == WeaponLevel.ToBeCollected)
		{
			if (canAssembleIcon.color == COLOR_TRANSPARENT)
			{
				canAssembleIcon.color = COLOR_ORIGINAL;
				if (updateCategoryIconDelegate != null)
				{
					updateCategoryIconDelegate(info.weaponCategory);
				}
			}
		}
		else if (canAssembleIcon.color == COLOR_ORIGINAL)
		{
			canAssembleIcon.color = COLOR_TRANSPARENT;
			if (updateCategoryIconDelegate != null)
			{
				updateCategoryIconDelegate(info.weaponCategory);
			}
		}
	}

	public void UpdateLanguage()
	{
		displayName.Text = string.Empty;
		FontModel fontModel = GameModel.instance.fontModel;
		fontModel.SetHUDWeaponIconFont(displayName);
		WeaponInfo weaponInfo = GameModel.instance.GetWeaponInfo(weaponID);
		if (weaponInfo == null)
		{
			return;
		}
		displayName.Text = weaponInfo.GetWeaponName();
		if (weaponInfo.weaponUniqueness != 0 && weaponInfo.weaponLevel == WeaponLevel.Locked && GameModel.instance.playerInfo.level < GHConst.LEVEL_TO_UNLOCK_WORKSHOP && lockedLabel != null)
		{
			fontModel.SetHUDUniqueWeaponLockedFont(lockedLabel);
			string localizedString = Localization.GetLocalizedString(94);
			if (GameModel.language == Language.English)
			{
				lockedLabel.Text = localizedString.ToUpper();
			}
			else
			{
				lockedLabel.Text = localizedString;
			}
		}
	}

	public void UpdateAssemblingIcon(WeaponPartID iWeaponPartID)
	{
		UpdatedWeaponPartCountHandler(iWeaponPartID);
	}

	private void AddLockedLabel()
	{
		lockedLabel = UnityEngine.Object.Instantiate(lockedLabelPrefab) as SpriteText;
		lockedLabel.transform.parent = base.transform;
		string localizedString = Localization.GetLocalizedString(94);
		if (GameModel.language == Language.English)
		{
			lockedLabel.Text = localizedString.ToUpper();
		}
		else
		{
			lockedLabel.Text = localizedString;
		}
		lockedLabel.transform.localPosition = LOCKED_LABEL_POS;
	}

	public void RemoveLockedLabel()
	{
		if (lockedLabel != null)
		{
			UnityEngine.Object.Destroy(lockedLabel);
		}
		costIcon.transform.localPosition = UNIQUE_WEAPON_ICON_POS;
	}

	public void ShowUpgradeCost()
	{
		WeaponInfo weaponInfo = GameModel.instance.GetWeaponInfo(weaponID);
		costLabel.Text = weaponInfo.costUpgrade.ToString();
		GHTool.ChangeSprite(costIcon.gameObject, COIN_ICON);
		costIcon.color = COLOR_ORIGINAL;
		costIcon.transform.localPosition = COIN_ICON_POS;
	}

	public void HideUpgradeCost()
	{
		costLabel.Text = string.Empty;
		GHTool.ChangeSprite(costIcon.gameObject, COIN_ICON);
		costIcon.color = COLOR_TRANSPARENT;
	}

	public void ShowUpgradeIcon()
	{
		upgradeIcon.color = COLOR_ORIGINAL;
	}

	public void HideUpgradeIcon()
	{
		upgradeIcon.color = COLOR_TRANSPARENT;
	}

	public void ShowWeaponMaxedIcon()
	{
		GHTool.ChangeSprite(weaponLevelIcon.gameObject, UPGRADE_ICON);
		weaponLevelIcon.color = COLOR_ORIGINAL;
		costIcon.color = COLOR_TRANSPARENT;
		costLabel.Text = string.Empty;
	}

	public void ShowNewWeaponIcon()
	{
		if (newWeaponIconGO == null && newWeaponIcon != null)
		{
			newWeaponIconGO = UnityEngine.Object.Instantiate(newWeaponIcon, base.transform.position, Quaternion.identity) as GameObject;
			if (newWeaponIconGO != null)
			{
				newWeaponIconGO.transform.parent = base.transform;
				newWeaponIconGO.transform.localPosition = NEW_WEAPON_ICON_POS;
			}
		}
	}

	public void HideNewWeaponIcon()
	{
		if (newWeaponIconGO != null)
		{
			UnityEngine.Object.Destroy(newWeaponIconGO);
		}
	}

	public void PlayWeaponBoughtAnimation()
	{
		WeaponInfo weaponInfo = GameModel.instance.GetWeaponInfo(weaponID);
		if (weaponInfo != null)
		{
			weaponIcon.color = COLOR_ORIGINAL;
			costIcon.color = COLOR_TRANSPARENT;
			costLabel.Text = string.Empty;
			GHTool.PlaySound(Sound.soundPurchase);
		}
	}

	public void PlayWeaponUpgradedAnimation()
	{
		HideUpgradeIcon();
		HideUpgradeCost();
		weaponLevelIcon.color = COLOR_ORIGINAL;
		GHTool.ChangeSprite(weaponLevelIcon.gameObject, UPGRADE_ICON);
		GHTool.PlaySound(Sound.soundPurchase);
		StartCoroutine(PlayUpgradeAnimation());
	}

	private IEnumerator PlayUpgradeAnimation()
	{
		if (upgradeIconGO != null)
		{
			GHTool.ScaleTo(upgradeIconGO, new Vector3(2f, 2f, 1f), 0.4f);
			GHTool.RotateBy(upgradeIconGO, new Vector3(0f, 0f, 90f), 0.2f);
			yield return new WaitForSeconds(0.2f);
			GHTool.RotateBy(upgradeIconGO, new Vector3(0f, 0f, 90f), 0.2f);
			yield return new WaitForSeconds(0.2f);
			GHTool.ScaleTo(upgradeIconGO, new Vector3(1f, 1f, 1f), 0.4f);
			GHTool.RotateBy(upgradeIconGO, new Vector3(0f, 0f, 90f), 0.2f);
			yield return new WaitForSeconds(0.2f);
			GHTool.RotateBy(upgradeIconGO, new Vector3(0f, 0f, 90f), 0.2f);
		}
		yield return null;
	}

	public void StartPulsateNewWeaponIcon()
	{
		if (newWeaponIconGO != null)
		{
			StopCoroutine("PulsateNewWeaponIcon");
			StartCoroutine("PulsateNewWeaponIcon");
		}
	}

	private IEnumerator PulsateNewWeaponIcon()
	{
		Vector3 SCALE_UP = new Vector3(1.1f, 1.1f, 1.1f);
		Vector3 SCALE_DOWN = new Vector3(0.93f, 0.93f, 0.93f);
		Vector3 SCALE_ORIGINAL = new Vector3(1f, 1f, 1f);
		float DUR_UP = 0.25f;
		float DUR_DOWN = 0.06f;
		float DUR_ORIGINAL = 0.01f;
		float WAIT_NEXT_OSCIL = 0.4f;
		int OSCIL = 3;
		while (HUD.IsMenuOpen() && newWeaponIconGO != null)
		{
			for (int i = 0; i < OSCIL; i++)
			{
				GHTool.ScaleTo(newWeaponIconGO, SCALE_UP, DUR_UP);
				yield return new WaitForSeconds(DUR_UP);
				GHTool.ScaleTo(newWeaponIconGO, SCALE_DOWN, DUR_DOWN);
				yield return new WaitForSeconds(DUR_DOWN);
				GHTool.ScaleTo(newWeaponIconGO, SCALE_ORIGINAL, DUR_ORIGINAL);
				yield return new WaitForSeconds(DUR_ORIGINAL);
			}
			yield return new WaitForSeconds(WAIT_NEXT_OSCIL);
		}
	}
}
