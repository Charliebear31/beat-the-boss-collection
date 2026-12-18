using System;
using UnityEngine;

public class BossMenuItemNewScript : MonoBehaviour
{
	public delegate void BossMenuItemNewClickedDelegate();

	private bool isNewBossButton;

	public SpriteText displayName;

	public UIButton clickArea;

	public BossMenuItemNewClickedDelegate bossMenuItemNewClickedDelegate;

	public void InitScript(BossMenuItemNewClickedDelegate iBossMenuNewItemClickedDelegate)
	{
		string localizedString = Localization.GetLocalizedString(displayName.Text);
		displayName.Text = localizedString;
		bossMenuItemNewClickedDelegate = (BossMenuItemNewClickedDelegate)Delegate.Combine(bossMenuItemNewClickedDelegate, iBossMenuNewItemClickedDelegate);
		clickArea.AddInputDelegate(BossMenuItemNewHandler);
		GameModel.changedLanguageDelegate = (GameModel.ChangedLanguageDelegate)Delegate.Combine(GameModel.changedLanguageDelegate, new GameModel.ChangedLanguageDelegate(UpdateLanguage));
	}

	public void SetNewBossButton()
	{
		isNewBossButton = true;
	}

	private void BossMenuItemNewHandler(ref POINTER_INFO ptr)
	{
		if (ptr.evt == POINTER_INFO.INPUT_EVENT.TAP && bossMenuItemNewClickedDelegate != null)
		{
			bossMenuItemNewClickedDelegate();
		}
	}

	protected void OnDestroy()
	{
		GameModel.changedLanguageDelegate = (GameModel.ChangedLanguageDelegate)Delegate.Remove(GameModel.changedLanguageDelegate, new GameModel.ChangedLanguageDelegate(UpdateLanguage));
	}

	public void UpdateLanguage(Language iLanguage)
	{
		if (isNewBossButton)
		{
			displayName.Text = string.Empty;
			FontModel fontModel = GameModel.instance.fontModel;
			fontModel.SetHUDBossIconFont(displayName);
			displayName.Text = Localization.GetLocalizedString(163);
		}
	}
}
