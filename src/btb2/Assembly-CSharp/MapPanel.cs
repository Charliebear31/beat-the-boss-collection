using System;
using UnityEngine;

public class MapPanel : MonoBehaviour
{
	public GameObject skyBG;

	public GameObject coverButton;

	public GameObject unavailablePanel;

	public GameObject lockedPanel;

	public GameObject constructionPanel;

	public SpriteText[] comingSoonTexts;

	public GameObject pirateShip;

	public bool showPirateShip = true;

	public SpriteText coinText;

	public SpriteText diamondText;

	public SpriteText rankText;

	public SpriteText levelText;

	public tk2dSprite XPBar;

	public GameObject XPPanel;

	public GameObject multiplierBar;

	private bool isMapOn;

	private bool wasFPSCameraOn;

	private Camera FPSCamera;

	public Vector3 pirateShipMoveFromPos = Vector3.zero;

	protected Vector3 pirateShipOriginalPos = new Vector3(1.33f, -0.6967f, -0.1f);

	private Vector3 originalMapPos = Vector3.zero;

	private Vector3 SKY_BG_SCALE = new Vector3(605f, 2f, 1f);

	private Vector3 COIN_POS = new Vector3(1.57f, 0.888f, -0.2f);

	private Vector3 DIAMOND_POS = new Vector3(1.57f, 0.75f, -0.2f);

	private Vector3 XP_PANEL_POS = new Vector3(-1.23f, 1.9f, -0.2f);

	public void Awake()
	{
	}

	public void Start()
	{
		SetFont();
		PlayScene.instance.UpdatePlaySceneCovers(PlaySceneCover.Map, iIsCoverOn: true);
		InitMapScreenRatio();
		FPSCamera = PlayScene.instance.FPSCamera;
		if (FPSCamera.enabled)
		{
			wasFPSCameraOn = true;
		}
		if (FPSCamera == null)
		{
			wasFPSCameraOn = false;
			FPSCamera = GameObject.Find("FPS Camera").camera;
			if (FPSCamera != null && FPSCamera.enabled)
			{
				wasFPSCameraOn = true;
				FPSCamera.enabled = false;
			}
		}
		LoadPlayerInfoToHUD();
		if (MessageController.instance != null)
		{
			MessageController.instance.Listen("MSG_UPDATE_ACTIVE_CAMERA", this);
		}
		tk2dButton[] componentsInChildren = GetComponentsInChildren<tk2dButton>();
		tk2dButton[] array = componentsInChildren;
		foreach (tk2dButton tk2dButton2 in array)
		{
			tk2dButton2.ButtonPressedEvent += SelectStageDelegate;
			tk2dButton2.viewCamera = PlayScene.instance.HUDCamera;
		}
		if (GameModel.instance.GetNarratorMessageInfo(NarratorMessageID.EnterChestGame).canShow() && GameModel.instance.playerInfo.level <= GHConst.LEVEL_TO_UNLOCK_CHEST_GAME)
		{
			showPirateShip = false;
			Debug.Log("Don't show pirate ship");
		}
		if (!showPirateShip && pirateShip != null)
		{
			pirateShip.transform.position = GHConst.POS_OFF_SCREEN;
		}
		SpriteText[] array2 = comingSoonTexts;
		foreach (SpriteText spriteText in array2)
		{
			spriteText.Text = Localization.GetLocalizedString(99);
		}
		ChestGame.closeChestGameDelegate = (ChestGame.CloseChestGameDelegate)Delegate.Combine(ChestGame.closeChestGameDelegate, new ChestGame.CloseChestGameDelegate(CloseChestGameHandler));
		if (GameModel.instance.playerInfo.level < GHConst.LEVEL_TO_BE_SHOWN_MULTIPLIER && multiplierBar != null)
		{
			multiplierBar.transform.position = GHConst.POS_OFF_SCREEN;
		}
	}

	protected void SetFont()
	{
		FontModel fontModel = GameModel.instance.fontModel;
		fontModel.SetHUDRankFont(rankText);
		PlayerInfo playerInfo = GameModel.instance.playerInfo;
		rankText.Text = playerInfo.GetRankTitle();
		SpriteText[] array = comingSoonTexts;
		foreach (SpriteText mapComingSoonLabelFont in array)
		{
			fontModel.SetMapComingSoonLabelFont(mapComingSoonLabelFont);
		}
		SetAsianRankText();
	}

	private void SetAsianRankText()
	{
		if (GameModel.language == Language.ChineseSimp || GameModel.language == Language.ChineseTrad || GameModel.language == Language.Korean || GameModel.language == Language.Japanese)
		{
			rankText.Text = "[#794922]" + rankText.text;
			rankText.SetCharacterSize(0.08f);
		}
	}

	public void Update()
	{
	}

	private void InitMapScreenRatio()
	{
		ScreenRatioHUD screenRatioHUD = GameModel.screenRatioHUD;
		float aspect = PlayScene.instance.mainCamera.aspect;
		if (GameModel.IsAndroid() && aspect <= 1.7777778f)
		{
			SKY_BG_SCALE = new Vector3(605f, 2f, 1f);
			COIN_POS = new Vector3(aspect - 0.22f, 0.888f, -0.2f);
			DIAMOND_POS = new Vector3(aspect - 0.22f, 0.75f, -0.2f);
			XP_PANEL_POS = new Vector3(0.53f - aspect, 1.85f, -0.2f);
		}
		else
		{
			switch (screenRatioHUD)
			{
			case ScreenRatioHUD.iPhoneNarrow:
				SKY_BG_SCALE = new Vector3(605f, 2f, 1f);
				COIN_POS = new Vector3(1.29f, 0.888f, -0.2f);
				DIAMOND_POS = new Vector3(1.29f, 0.75f, -0.2f);
				XP_PANEL_POS = new Vector3(-0.98f, 1.85f, -0.2f);
				break;
			case ScreenRatioHUD.iPad:
				SKY_BG_SCALE = new Vector3(605f, 3.14f, 1f);
				COIN_POS = new Vector3(1.57f, 1.49f, -0.2f);
				DIAMOND_POS = new Vector3(1.57f, 1.352f, -0.2f);
				XP_PANEL_POS = new Vector3(-1.23f, 2.472f, -0.2f);
				break;
			}
		}
		skyBG.transform.localScale = SKY_BG_SCALE;
		coinText.transform.localPosition = COIN_POS;
		diamondText.transform.localPosition = DIAMOND_POS;
		XPPanel.transform.localPosition = XP_PANEL_POS;
	}

	private void LoadPlayerInfoToHUD()
	{
		PlayerInfo playerInfo = GameModel.instance.playerInfo;
		coinText.Text = ((int)playerInfo.coins).ToString();
		diamondText.Text = ((int)playerInfo.diamonds).ToString();
		levelText.Text = playerInfo.level.ToString();
		rankText.Text = playerInfo.GetRankTitle();
		SetAsianRankText();
		float xPBar = playerInfo.xp / playerInfo.GetCurrentXPTotal();
		SetXPBar(xPBar);
	}

	private void SetEnabled(bool iEnabled)
	{
		coverButton.collider.enabled = !iEnabled;
		isMapOn = iEnabled;
	}

	private void UpdateActiveCamera(ActiveCamera iActiveCamera)
	{
		if (iActiveCamera == ActiveCamera.Map)
		{
			SetEnabled(iEnabled: true);
		}
		else
		{
			SetEnabled(iEnabled: false);
		}
	}

	private void SetXPBar(float percentage)
	{
		Vector3 one = Vector3.one;
		one.x = percentage;
		XPBar.scale = one;
	}

	public void SelectStageDelegate(tk2dButton iSenderButton)
	{
		GHTool.PlaySound(Sound.soundButtonClick);
		SelectStageDelegate(iSenderButton.gameObject);
	}

	public void SelectStageDelegate(GameObject iSender)
	{
		MapStageScript component = iSender.GetComponent<MapStageScript>();
		if (component == null)
		{
			Debug.LogWarning("Stage does not contain MapStageScript");
			return;
		}
		StageID stageID = component.stageID;
		if (stageID == StageID.None)
		{
			if (iSender == pirateShip)
			{
				Debug.Log("Instantiating chest game.");
				originalMapPos = base.transform.position;
				base.transform.position = GHConst.POS_OFF_SCREEN;
				PlayScene.instance.InstantiateChestGame();
			}
			else
			{
				Debug.LogWarning("Stage ID not found!");
			}
		}
		else
		{
			SelectStage(stageID, iSender.GetComponent<MapStageScript>());
		}
	}

	private void SelectStage(StageID iStageID, MapStageScript callingButton)
	{
		StageInfo stageInfo = GameModel.instance.GetStageInfo(iStageID);
		if (stageInfo == null)
		{
			Debug.LogWarning(string.Concat("SelectStage: ", iStageID, " not found!"));
			return;
		}
		StageState stageState = stageInfo.stageState;
		GameObject gameObject = base.gameObject.transform.parent.gameObject;
		GameObject gameObject2 = null;
		switch (stageState)
		{
		case StageState.Unavailable:
			gameObject2 = UnityEngine.Object.Instantiate(unavailablePanel) as GameObject;
			gameObject2.transform.parent = base.transform;
			gameObject2.transform.localPosition = Vector3.zero + Vector3.back * 1.7f;
			gameObject2.GetComponent<MapStagePanelScript>().InitializePanel(iStageID, callingButton);
			break;
		case StageState.Constructing:
			gameObject2 = UnityEngine.Object.Instantiate(constructionPanel) as GameObject;
			gameObject2.transform.parent = base.transform;
			gameObject2.transform.localPosition = Vector3.zero + Vector3.back * 1.7f;
			gameObject2.GetComponent<MapStagePanelScript>().InitializePanel(iStageID, callingButton);
			break;
		case StageState.Locked:
			gameObject2 = UnityEngine.Object.Instantiate(lockedPanel) as GameObject;
			gameObject2.transform.parent = base.transform;
			gameObject2.transform.localPosition = Vector3.zero + Vector3.back * 1.7f;
			gameObject2.GetComponent<MapStagePanelScript>().InitializePanel(iStageID, callingButton);
			break;
		case StageState.Unlocked:
			if (PlayScene.instance.IsStageLoadable(iStageID))
			{
				MonoBehaviour.print("is loadable map: " + PlayScene.instance.IsStageLoadable(iStageID));
				new MessageUpdateActiveCamera(ActiveCamera.PlayScene);
				MonoBehaviour.print("---Entering Stage-----:" + iStageID);
				PlayScene.instance.SelectStage(iStageID);
				DestroyMap();
			}
			else
			{
				GHTool.CreateAlertPanel(Localization.GetLocalizedString(51), Localization.GetLocalizedString(133));
			}
			break;
		}
		if (GameModel.screenRatioHUD == ScreenRatioHUD.iPad && gameObject2 != null)
		{
			Vector3 localPosition = gameObject2.transform.localPosition;
			localPosition.y = 0.3f;
			gameObject2.transform.localPosition = localPosition;
		}
	}

	private void DestroyMap()
	{
		if (wasFPSCameraOn && FPSCamera != null)
		{
			FPSCamera.enabled = true;
		}
		ChestGame.closeChestGameDelegate = (ChestGame.CloseChestGameDelegate)Delegate.Remove(ChestGame.closeChestGameDelegate, new ChestGame.CloseChestGameDelegate(CloseChestGameHandler));
		UnityEngine.Object.Destroy(base.transform.parent.parent.gameObject);
		PlayScene.instance.UpdatePlaySceneCovers(PlaySceneCover.Map, iIsCoverOn: false);
	}

	public void MovePirateShipIn(float time)
	{
		if (!(pirateShip == null))
		{
			pirateShip.transform.localPosition = pirateShipMoveFromPos;
			GHTool.MoveBy(pirateShip, pirateShipOriginalPos - pirateShipMoveFromPos, time);
		}
	}

	private void _UpdateActiveCamera(MessageUpdateActiveCamera msg)
	{
		UpdateActiveCamera(msg.activeCamera);
	}

	private void CloseChestGameHandler()
	{
		base.transform.position = originalMapPos;
	}
}
