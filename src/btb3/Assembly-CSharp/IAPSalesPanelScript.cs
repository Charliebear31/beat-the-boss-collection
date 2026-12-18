public class IAPSalesPanelScript : PanelScript
{
	protected override void Start()
	{
		base.Start();
		SetLocalization();
	}

	protected void SetLocalization()
	{
		SetTitle(Localization.GetLocalizedString(112));
		SetDescription(GHConst.EZ_TEXT_WHITE + GHTool.ReplaceStringInString(Localization.GetLocalizedString(226), "[50%]", "50%"));
		FontModel fontModel = GameModel.instance.fontModel;
		fontModel.SetAlertPanelOkayFont(yesButtonText);
		SetYesButtonText(Localization.GetLocalizedString(55));
	}

	protected override void YesButtonHandler(tk2dButton iButton)
	{
		HUD.instance.OpenMainMenuToTab(HUDTab.Store);
		base.YesButtonHandler(iButton);
	}
}
