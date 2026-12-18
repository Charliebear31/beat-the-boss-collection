using System;
using UnityEngine;

public class LockedCustomizationPanelScript : MonoBehaviour
{
	public tk2dButton closeButton;

	public tk2dButton blackButton;

	public tk2dButton fasterButton;

	public tk2dButton neverButton;

	public SpriteText titleText;

	public SpriteText descriptionText;

	public SpriteText fasterTest;

	public SpriteText diamondText;

	public SpriteText neverTest;

	private int levelToUnlock;

	private void Start()
	{
		Camera hudCamera = HUD.instance.hudCamera;
		tk2dButton[] componentsInChildren = base.gameObject.GetComponentsInChildren<tk2dButton>();
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			componentsInChildren[i].viewCamera = hudCamera;
		}
		closeButton.ButtonPressedEvent += CloseHandler;
		blackButton.ButtonPressedEvent += CloseHandler;
		fasterButton.ButtonPressedEvent += FasterHandler;
		neverButton.ButtonPressedEvent += NeverHandler;
		GameModel.changedLanguageDelegate = (GameModel.ChangedLanguageDelegate)Delegate.Combine(GameModel.changedLanguageDelegate, new GameModel.ChangedLanguageDelegate(UpdateLanguage));
		UpdateLanguage(GameModel.language);
	}

	private void OnDestroy()
	{
		GameModel.changedLanguageDelegate = (GameModel.ChangedLanguageDelegate)Delegate.Remove(GameModel.changedLanguageDelegate, new GameModel.ChangedLanguageDelegate(UpdateLanguage));
	}

	public void InitScript(int iLevel, float iDiamondCost)
	{
		levelToUnlock = iLevel;
		titleText.Text = Localization.GetLocalizedString(94);
		descriptionText.Text = GHTool.ReplaceStringInString(Localization.GetLocalizedString(211), "10", iLevel + string.Empty);
		fasterTest.Text = Localization.GetLocalizedString(106);
		diamondText.Text = (int)iDiamondCost + string.Empty;
	}

	private void CloseHandler(tk2dButton iButton)
	{
		SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
		UnityEngine.Object.Destroy(base.gameObject);
	}

	private void FasterHandler(tk2dButton iButton)
	{
		HUD.instance.mainMenu.BuySelectedCustomizationWithDiamond();
		CloseHandler(null);
	}

	private void NeverHandler(tk2dButton iButton)
	{
		SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
		CloseHandler(null);
	}

	private void UpdateLanguage(Language iLanguage)
	{
		titleText.Text = string.Empty;
		descriptionText.Text = string.Empty;
		fasterTest.Text = string.Empty;
		neverTest.Text = string.Empty;
		FontModel fontModel = GameModel.instance.fontModel;
		fontModel.SetNewBossFont(titleText);
		fontModel.SetNewBossFont(descriptionText);
		fontModel.SetNewBossFont(fasterTest);
		fontModel.SetNewBossFont(neverTest);
		titleText.Text = Localization.GetLocalizedString(94);
		descriptionText.Text = GHTool.ReplaceStringInString(Localization.GetLocalizedString(211), "10", levelToUnlock + string.Empty);
		fasterTest.Text = Localization.GetLocalizedString(106);
		neverTest.Text = Localization.GetLocalizedString(92);
	}
}
