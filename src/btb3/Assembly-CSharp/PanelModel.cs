using System;
using System.Collections.Generic;
using UnityEngine;

public class PanelModel : MonoBehaviour
{
	public GameObject alertPanelPrefab;

	private static List<GameObject> allPanels = new List<GameObject>();

	private const int PANEL_REMOVE_THRESHOLD = 10;

	public GameObject CreatePanel(GameObject iPanelPrefab)
	{
		return CreatePanel(iPanelPrefab, Vector2.zero);
	}

	private float GetPanelLocalZ()
	{
		return -25f;
	}

	public GameObject CreatePanel(GameObject iPanelPrefab, Vector2 iPosition)
	{
		GameObject gameObject = UnityEngine.Object.Instantiate(iPanelPrefab);
		gameObject.transform.parent = HUD.instance.transform;
		gameObject.transform.localPosition = new Vector3(iPosition.x, iPosition.y, GetPanelLocalZ() - (float)allPanels.Count * 0.47f);
		allPanels.Add(gameObject);
		if (allPanels.Count > 10)
		{
			for (int num = allPanels.Count - 1; num >= 0; num--)
			{
				if (allPanels[num] == null)
				{
					allPanels.RemoveAt(num);
				}
			}
			for (int i = 0; i < allPanels.Count; i++)
			{
				Vector3 localPosition = allPanels[i].transform.localPosition;
				localPosition.z = GetPanelLocalZ() - (float)i * 0.47f;
				allPanels[i].transform.localPosition = localPosition;
			}
		}
		return gameObject;
	}

	public PanelScript CreateAlertPanel(string iTitle, string iDescription)
	{
		return CreateAlertPanel(null, null, iTitle, iDescription);
	}

	public PanelScript CreateAlertPanel(string iTitle, string iDescription, Vector2 iPanelSize)
	{
		return CreateAlertPanel(null, null, iTitle, iDescription);
	}

	public PanelScript CreateAlertPanel(PanelScript.YesButtonDelegate iYesButtonDelegate, string iTitle, string iDescription)
	{
		return CreateAlertPanel(iYesButtonDelegate, null, iTitle, iDescription);
	}

	public PanelScript CreateAlertPanel(PanelScript.YesButtonDelegate iYesButtonDelegate, PanelScript.CloseButtonDelegate iCloseButtonDelegate, string iTitle, string iDescription)
	{
		if (HUD.instance == null)
		{
			return null;
		}
		GameObject gameObject = CreatePanel(alertPanelPrefab, Vector2.zero);
		PanelScript component = gameObject.GetComponent<PanelScript>();
		component.SetTitle(iTitle);
		component.SetDescription(iDescription);
		component.yesButtonDelegate = (PanelScript.YesButtonDelegate)Delegate.Combine(component.yesButtonDelegate, iYesButtonDelegate);
		component.closeButtonDelegate = (PanelScript.CloseButtonDelegate)Delegate.Combine(component.closeButtonDelegate, iCloseButtonDelegate);
		component.HideNoButton();
		return component;
	}

	public PanelScript CreateConfirmationPanel(PanelScript.YesButtonDelegate iYesButtonDelegate, PanelScript.NoButtonDelegate iNoButtonDelegate, PanelScript.CloseButtonDelegate iCloseButtonDelegate, string iTitle, string iDescription)
	{
		if (HUD.instance == null)
		{
			return null;
		}
		GameObject gameObject = CreatePanel(alertPanelPrefab, Vector2.zero);
		PanelScript component = gameObject.GetComponent<PanelScript>();
		component.SetTitle(iTitle);
		component.SetDescription(iDescription);
		component.yesButtonDelegate = (PanelScript.YesButtonDelegate)Delegate.Combine(component.yesButtonDelegate, iYesButtonDelegate);
		component.noButtonDelegate = (PanelScript.NoButtonDelegate)Delegate.Combine(component.noButtonDelegate, iNoButtonDelegate);
		component.closeButtonDelegate = (PanelScript.CloseButtonDelegate)Delegate.Combine(component.closeButtonDelegate, iCloseButtonDelegate);
		return component;
	}

	public InventoryPanelScript CreateInventoryPanel(WeaponPartID iWeaponID)
	{
		SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
		GameObject gameObject = CreatePanel(Resources.Load("HUD/InventoryPanel") as GameObject);
		InventoryPanelScript component = gameObject.GetComponent<InventoryPanelScript>();
		component.InitInventoryPanelScript();
		component.Highlight(iWeaponID);
		return component;
	}

	public ScratchCardControllerPanelScript CreateScratchCardPanel()
	{
		GameObject gameObject = CreatePanel(Resources.Load("HUD/ScratchCardControllerPanel") as GameObject);
		return gameObject.GetComponent<ScratchCardControllerPanelScript>();
	}

	public PanelScript CreateCrownBossBattlePanel()
	{
		GameObject gameObject = CreatePanel(Resources.Load("HUD/CrownBossBattlePrefab") as GameObject);
		PanelScript component = gameObject.GetComponent<PanelScript>();
		component.SetTitle(string.Empty);
		component.SetDescription(string.Empty);
		component.SetYesButtonText(string.Empty);
		FontModel fontModel = GameModel.instance.fontModel;
		fontModel.SetCrownBossTitleFont(component.title);
		fontModel.SetCrownBossDescriptionFont(component.description);
		fontModel.SetAlertPanelOkayFont(component.yesButtonText);
		component.SetTitle(Localization.GetLocalizedString(158) + ":");
		component.SetDescription(GameModel.instance.instantBattleModel.GetTodayInstantBattleInfo());
		component.SetYesButtonText(Localization.GetLocalizedString(55));
		return component;
	}

	public GameObject CreateLevelUpPanel()
	{
		return CreatePanel(Resources.Load("HUD/LevelUpPanel") as GameObject);
	}

	public GameObject CreateLockedCustomizationPanel(int iLevel, float iDiamondCost)
	{
		GameObject gameObject = CreatePanel(Resources.Load("HUD/LockedCustomizationPanel") as GameObject);
		if (gameObject != null)
		{
			gameObject.GetComponent<LockedCustomizationPanelScript>().InitScript(iLevel, iDiamondCost);
		}
		return gameObject;
	}
}
