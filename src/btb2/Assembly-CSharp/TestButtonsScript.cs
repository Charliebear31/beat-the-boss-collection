using UnityEngine;

public class TestButtonsScript : MonoBehaviour
{
	public UIButton testButton1;

	public UIButton testButton2;

	public UIButton testButton3;

	public UIButton testButton4;

	public UIButton testButton5;

	public UIButton testButton6;

	public UIButton testButton7;

	public UIButton testButton8;

	public SpriteText displayText;

	public GameObject textScrollList;

	public GameObject textScrollListBackground;

	private void Start()
	{
		SetButtonText(testButton1, "Add coins");
		testButton1.AddInputDelegate(Button1Action);
		SetButtonText(testButton2, "Add Diamonds (500)");
		testButton2.AddInputDelegate(Button2Action);
		SetButtonText(testButton3, "Clear coins and diamonds");
		testButton3.AddInputDelegate(Button3Action);
		SetButtonText(testButton4, "Kill Boss");
		testButton4.AddInputDelegate(Button4Action);
		SetButtonText(testButton5, "kiip");
		testButton5.AddInputDelegate(Button5Action);
		SetButtonText(testButton6, "Legendary Parts");
		testButton6.AddInputDelegate(Button6Action);
		SetButtonText(testButton7, "show screen ratio");
		testButton7.AddInputDelegate(Button7Action);
		SetButtonText(testButton8, "show save");
		testButton8.AddInputDelegate(Button8Action);
		ShowTextBoard(iShow: false);
	}

	private void ShowTextBoard(bool iShow)
	{
		if (iShow)
		{
			textScrollList.transform.localPosition = new Vector3(0.5767423f, -0.7694418f, -5f);
			textScrollListBackground.transform.localPosition = new Vector3(0.5767423f, -0.7694418f, -5f);
		}
		else
		{
			textScrollList.transform.localPosition = new Vector3(999999f, 9999999f, 9999999f);
			textScrollListBackground.transform.localPosition = new Vector3(999999f, 9999999f, 9999999f);
		}
	}

	public void SetDisplayText(string iText)
	{
		displayText.Text = iText;
	}

	public void AppendDisplayText(string iText)
	{
		displayText.Text += iText;
	}

	private void Button1Action(ref POINTER_INFO ptr)
	{
		if (ptr.evt == POINTER_INFO.INPUT_EVENT.TAP)
		{
			GameModel.instance.AddCoins(5000f, IncomeType.None);
		}
	}

	private void Button2Action(ref POINTER_INFO ptr)
	{
		if (ptr.evt == POINTER_INFO.INPUT_EVENT.TAP)
		{
			GameModel.instance.AddDiamonds(500f, IncomeType.None);
		}
	}

	private void Button3Action(ref POINTER_INFO ptr)
	{
		if (ptr.evt == POINTER_INFO.INPUT_EVENT.TAP)
		{
			GameModel.instance.SpendCoins(GameModel.instance.playerInfo.coins);
			GameModel.instance.SpendDiamonds(GameModel.instance.playerInfo.diamonds);
		}
	}

	private void Button4Action(ref POINTER_INFO ptr)
	{
		if (ptr.evt == POINTER_INFO.INPUT_EVENT.TAP)
		{
			PlayScene.instance.GetCurrentBoss().KillBoss(iPrintWeaponBalanceStatsIfTestMode: false);
		}
	}

	private void Button5Action(ref POINTER_INFO ptr)
	{
		if (ptr.evt == POINTER_INFO.INPUT_EVENT.TAP)
		{
			GameModel.instance.adsHandler.SubmitKiipMoment();
		}
	}

	private void Button6Action(ref POINTER_INFO ptr)
	{
		if (ptr.evt == POINTER_INFO.INPUT_EVENT.TAP)
		{
			GameModel.instance.BuyWeaponPart(WeaponPartID.TheFinger);
			GameModel.instance.BuyWeaponPart(WeaponPartID.Bombshell);
			GameModel.instance.BuyWeaponPart(WeaponPartID.Buzzsaw);
			GameModel.instance.BuyWeaponPart(WeaponPartID.ChaosAlloy);
			GameModel.instance.BuyWeaponPart(WeaponPartID.Truck);
			GameModel.instance.BuyWeaponPart(WeaponPartID.JoeBadge);
			GameModel.instance.BuyWeaponPart(WeaponPartID.BlunderbussHammer);
			GameModel.instance.AddDiamonds(10000f, IncomeType.None);
		}
	}

	private void Button7Action(ref POINTER_INFO ptr)
	{
		if (ptr.evt == POINTER_INFO.INPUT_EVENT.TAP)
		{
			GHTool.CreateAlertPanel("aspect ratio", PlayScene.instance.mainCamera.aspect + "," + PlayScene.instance.mainCamera.rect.width);
		}
	}

	private void Button8Action(ref POINTER_INFO ptr)
	{
		if (ptr.evt == POINTER_INFO.INPUT_EVENT.TAP)
		{
			ShowTextBoard(iShow: true);
			SetDisplayText(GameModel.instance.SaveAndPrintStats());
		}
	}

	private void Update()
	{
	}

	private void SetButtonText(UIButton iButton, string iLabel)
	{
		iButton.gameObject.GetComponentInChildren<SpriteText>().Text = iLabel;
	}
}
