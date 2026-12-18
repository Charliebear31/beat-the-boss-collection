using UnityEngine;

public class TestButtonsScript : MonoBehaviour
{
	public tk2dButton button1;

	public SpriteText button1Text;

	public tk2dButton button2;

	public SpriteText button2Text;

	public tk2dButton button3;

	public SpriteText button3Text;

	public tk2dButton button4;

	public SpriteText button4Text;

	public tk2dButton button5;

	public SpriteText button5Text;

	public tk2dButton button6;

	public SpriteText button6Text;

	public tk2dButton button7;

	public SpriteText button7Text;

	public tk2dButton button8;

	public SpriteText button8Text;

	public tk2dButton button9;

	public SpriteText button9Text;

	public tk2dButton button10;

	public SpriteText button10Text;

	public tk2dButton button11;

	public SpriteText button11Text;

	public tk2dButton button12;

	public SpriteText button12Text;

	public tk2dButton button13;

	public SpriteText button13Text;

	public tk2dButton button14;

	public SpriteText button14Text;

	public tk2dButton button15;

	public SpriteText button15Text;

	public tk2dButton button16;

	public SpriteText button16Text;

	public tk2dButton button17;

	public SpriteText button17Text;

	private void Start()
	{
		SetUpButtons();
		button1.ButtonPressedEvent += Button1Handler;
		button1Text.Text = "Heyzap Institial";
		button2.ButtonPressedEvent += Button2Handler;
		button2Text.Text = "Heyzap Video";
		button3.ButtonPressedEvent += Button3Handler;
		button3Text.Text = "tapjoy direct play";
		button4.ButtonPressedEvent += Button4Handler;
		button4Text.Text = "chartboost ads";
		button5.ButtonPressedEvent += Button5Handler;
		button5Text.Text = "fetch flurry ads";
		button6.ButtonPressedEvent += Button6Handler;
		button6Text.Text = "IDFA";
		button7.ButtonPressedEvent += Button7Handler;
		button7Text.Text = "kill boss";
		button8.ButtonPressedEvent += Button8Handler;
		button8Text.Text = "Test IAP";
		button9.ButtonPressedEvent += Button9Handler;
		button9Text.Text = "Test Kiip";
		button10.ButtonPressedEvent += Button10Handler;
		button10Text.Text = "Get Rich";
		button11.ButtonPressedEvent += Button11Handler;
		button11Text.Text = "flurry test ads";
		button12.ButtonPressedEvent += Button12Handler;
		button12Text.Text = "quit game";
		button13.ButtonPressedEvent += Button13Handler;
		button13Text.Text = "test short noticaiton";
		button14.ButtonPressedEvent += Button14Handler;
		button14Text.Text = "Player Info";
		button15.ButtonPressedEvent += Button15Handler;
		button15Text.Text = "Test Local Notification";
	}

	private void Update()
	{
	}

	private void SetUpButtons()
	{
		button1.viewCamera = HUD.instance.hudCamera;
		button2.viewCamera = HUD.instance.hudCamera;
		button3.viewCamera = HUD.instance.hudCamera;
		button4.viewCamera = HUD.instance.hudCamera;
		button5.viewCamera = HUD.instance.hudCamera;
		button6.viewCamera = HUD.instance.hudCamera;
		button7.viewCamera = HUD.instance.hudCamera;
		button8.viewCamera = HUD.instance.hudCamera;
		button9.viewCamera = HUD.instance.hudCamera;
		button10.viewCamera = HUD.instance.hudCamera;
		button11.viewCamera = HUD.instance.hudCamera;
		button12.viewCamera = HUD.instance.hudCamera;
		button13.viewCamera = HUD.instance.hudCamera;
		button14.viewCamera = HUD.instance.hudCamera;
		button15.viewCamera = HUD.instance.hudCamera;
	}

	private void Button1Handler(tk2dButton iSource)
	{
	}

	private void Button2Handler(tk2dButton iSource)
	{
	}

	private void Button3Handler(tk2dButton iSource)
	{
	}

	private void Button4Handler(tk2dButton iSource)
	{
	}

	private void Button5Handler(tk2dButton iSource)
	{
	}

	private void Button6Handler(tk2dButton iSource)
	{
	}

	private void Button7Handler(tk2dButton iSource)
	{
		PlayScene.instance.GetCurrentBoss().KillBoss(iPrintWeaponBalanceStatsIfTestMode: false);
	}

	private void Button8Handler(tk2dButton iSource)
	{
	}

	private void Button9Handler(tk2dButton iSource)
	{
	}

	private void Button10Handler(tk2dButton iSource)
	{
		HUD.instance.panelModel.CreateAlertPanel(string.Empty, "Now I'm rich!");
		GameModel.instance.playerModel.AddCoins(100000f, IncomeType.Tester);
		GameModel.instance.playerModel.AddDiamonds(100000f, IncomeType.Tester);
	}

	private void Button11Handler(tk2dButton iSource)
	{
	}

	private void Button12Handler(tk2dButton iSource)
	{
		Application.Quit();
	}

	private void Button13Handler(tk2dButton iSource)
	{
	}

	private void Button14Handler(tk2dButton iSource)
	{
		string empty = string.Empty;
		string text = empty;
		empty = string.Concat(text, "device ID:", GameModel.instance.playerModel.playerInfo.deviceID, ", GH token:", GameModel.instance.playerModel.playerInfo.gameHiveToken, ", current local time:", GameModel.instance.GetCurrentLocalDateTime(), ", isConnectedToGHServer:", GameModel.instance.isConnectedToGHServer, ", playerModelSynced:", GameModel.instance.playerModel.playerInfoSynced, ", crown battle count:", AdsModel.instance.dailyInstantBattleCount, ", is Cheap:", GameModel.instance.playerModel.playerInfo.IsACheapPlayer(), ", default lan:", Application.systemLanguage.ToString());
		HUD.instance.panelModel.CreateAlertPanel("player info", empty);
	}

	private void Button15Handler(tk2dButton iSource)
	{
		double totalSeconds = (GameModel.instance.playerModel.playerInfo.iapSalesEndTime - GameModel.instance.GetCurrentUTCDateTime()).TotalSeconds;
		HUD.instance.panelModel.CreateAlertPanel("time left", totalSeconds.ToString());
		totalSeconds = 10.0;
		string iText = Localization.GetLocalizedString(222);
		if (GameModel.language != 0)
		{
			iText = Localization.GetLocalizedString(221) + "2:59:59.";
		}
		string localizedString = Localization.GetLocalizedString(223);
		GHTool.DoLocalNotification((int)totalSeconds, iText, localizedString, 6);
	}

	private void Button16Handler(tk2dButton iSource)
	{
		GameModel.instance.playerModel.AddCoins(50000f, IncomeType.None);
	}

	private void Button17Handler(tk2dButton iSource)
	{
		GameModel.instance.playerModel.AddDiamonds(50000f, IncomeType.None);
	}

	private void Button18Handler(tk2dButton iSource)
	{
	}
}
