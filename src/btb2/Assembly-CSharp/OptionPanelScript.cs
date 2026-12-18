using UnityEngine;

public class OptionPanelScript : MonoBehaviour
{
	private const float GHID_HOLD_TIME = 2f;

	public SpriteText panelTitle;

	public tk2dButton soundOnOffButton;

	public tk2dButton bossVoiceOnOffButton;

	public tk2dButton bossTalkBubbleOnOffButton;

	public tk2dButton rateButton;

	public tk2dButton gameHiveButton;

	public tk2dButton languageButton;

	public tk2dButton closeOptionButton;

	public tk2dButton darkScreen;

	public tk2dSprite soundOffSprite;

	public tk2dSprite bossVoiceOffSprite;

	public tk2dSprite bossTalkBubbleOffSprite;

	public SpriteText rateButtonText;

	public SpriteText rateButtonText2;

	public GameObject languagePanel;

	public tk2dButton closeLanguageButton;

	public tk2dButton flagUSAButton;

	public tk2dButton flagChinaButton;

	public tk2dButton flagHongKongButton;

	public tk2dButton flagFranceButton;

	public tk2dButton flagJapanButton;

	public tk2dButton flagKoreaButton;

	public tk2dButton flagSpainButton;

	public tk2dButton flagGermanyButton;

	public tk2dButton flagSwedenButton;

	public tk2dButton flagTurkeyButton;

	public tk2dButton flagRussiaButton;

	public tk2dButton flagDutchButton;

	public tk2dButton flagItalyButton;

	public tk2dButton flagNorwayButton;

	public tk2dButton flagDenmarkButton;

	private static Vector3 LANGUAGE_PANEL_IN_POS = new Vector3(0f, 0f, -1f);

	private static Vector3 LANGUAGE_PANEL_OUT_POS = new Vector3(0f, 0f, 100f);

	private float heldDownTimer;

	private bool isHeldDown;

	private bool isShowingGHIDPanel;

	private void Start()
	{
		Camera hUDCamera = PlayScene.instance.HUDCamera;
		tk2dButton[] componentsInChildren = base.gameObject.GetComponentsInChildren<tk2dButton>();
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			componentsInChildren[i].viewCamera = hUDCamera;
		}
		soundOnOffButton.ButtonPressedEvent += SoundOnOffHandler;
		bossVoiceOnOffButton.ButtonPressedEvent += BossVoiceOnOffHandler;
		bossTalkBubbleOnOffButton.ButtonPressedEvent += BossTalkBubbleOnOffHandler;
		rateButton.ButtonPressedEvent += RateButtonHandler;
		gameHiveButton.ButtonPressedEvent += GameHiveButtonHandler;
		gameHiveButton.ButtonDownEvent += GameHiveButtonDownHandler;
		gameHiveButton.ButtonUpEvent += GameHiveButtonUpHandler;
		languageButton.ButtonPressedEvent += LanguageButtonHandler;
		closeOptionButton.ButtonPressedEvent += CloseOptionButtonHandler;
		closeLanguageButton.ButtonPressedEvent += CloseLanguageButtonHandler;
		darkScreen.ButtonPressedEvent += CloseOptionDarkScreenHandler;
		flagUSAButton.ButtonPressedEvent += FlagButtonHandler;
		flagChinaButton.ButtonPressedEvent += FlagButtonHandler;
		flagHongKongButton.ButtonPressedEvent += FlagButtonHandler;
		flagFranceButton.ButtonPressedEvent += FlagButtonHandler;
		flagJapanButton.ButtonPressedEvent += FlagButtonHandler;
		flagKoreaButton.ButtonPressedEvent += FlagButtonHandler;
		flagSpainButton.ButtonPressedEvent += FlagButtonHandler;
		flagGermanyButton.ButtonPressedEvent += FlagButtonHandler;
		flagSwedenButton.ButtonPressedEvent += FlagButtonHandler;
		flagTurkeyButton.ButtonPressedEvent += FlagButtonHandler;
		flagRussiaButton.ButtonPressedEvent += FlagButtonHandler;
		flagDenmarkButton.ButtonPressedEvent += FlagButtonHandler;
		flagNorwayButton.ButtonPressedEvent += FlagButtonHandler;
		flagItalyButton.ButtonPressedEvent += FlagButtonHandler;
		flagDutchButton.ButtonPressedEvent += FlagButtonHandler;
		UpdateLanguage();
		if (GameModel.gameVolume >= 1f)
		{
			soundOffSprite.color = GHConst.COLOR_HIDDEN;
		}
		else
		{
			soundOffSprite.color = GHConst.COLOR_REGULAR;
		}
		if (GameModel.bossVoiceVolume >= 0.25f)
		{
			bossVoiceOffSprite.color = GHConst.COLOR_HIDDEN;
		}
		else
		{
			bossVoiceOffSprite.color = GHConst.COLOR_REGULAR;
		}
		if (GameModel.bossTalkBubbleIsOn)
		{
			bossTalkBubbleOffSprite.color = GHConst.COLOR_HIDDEN;
		}
		else
		{
			bossTalkBubbleOffSprite.color = GHConst.COLOR_REGULAR;
		}
		languagePanel.transform.localPosition = LANGUAGE_PANEL_OUT_POS;
	}

	private void Update()
	{
		if (isHeldDown)
		{
			if (heldDownTimer > 0f)
			{
				heldDownTimer -= Time.deltaTime;
				return;
			}
			GameModel.instance.serverHandler.PromptGHID();
			isHeldDown = false;
			isShowingGHIDPanel = true;
		}
	}

	private void SoundOnOffHandler(tk2dButton iButton)
	{
		float gameVolume = GameModel.gameVolume;
		if (gameVolume >= 1f)
		{
			GameModel.SetGameVolume(0f);
			soundOffSprite.color = GHConst.COLOR_REGULAR;
		}
		else
		{
			GameModel.SetGameVolume(1f);
			soundOffSprite.color = GHConst.COLOR_HIDDEN;
		}
		GHTool.PlaySound(Sound.soundButtonClick);
	}

	private void BossVoiceOnOffHandler(tk2dButton iButton)
	{
		float bossVoiceVolume = GameModel.bossVoiceVolume;
		if (bossVoiceVolume >= 0.25f)
		{
			GameModel.SetBossVoiceVolume(0f);
			bossVoiceOffSprite.color = GHConst.COLOR_REGULAR;
		}
		else
		{
			GameModel.SetBossVoiceVolume(0.25f);
			bossVoiceOffSprite.color = GHConst.COLOR_HIDDEN;
		}
		GHTool.PlaySound(Sound.soundButtonClick);
	}

	private void BossTalkBubbleOnOffHandler(tk2dButton iButton)
	{
		if (GameModel.bossTalkBubbleIsOn)
		{
			GameModel.SetBossTalkBubble(iIsOn: false);
			bossTalkBubbleOffSprite.color = GHConst.COLOR_REGULAR;
		}
		else
		{
			GameModel.SetBossTalkBubble(iIsOn: true);
			bossTalkBubbleOffSprite.color = GHConst.COLOR_HIDDEN;
		}
		GHTool.PlaySound(Sound.soundButtonClick);
	}

	private void RateButtonHandler(tk2dButton iButton)
	{
		GHTool.PlaySound(Sound.soundButtonClick);
		GameModel.instance.adsHandler.PromptRateGamePanel();
	}

	private void GameHiveButtonHandler(tk2dButton iButton)
	{
		if (!isShowingGHIDPanel)
		{
			GHTool.PlaySound(Sound.soundButtonClick);
			GameModel.instance.ShowGameHiveWebsite();
		}
	}

	private void GameHiveButtonDownHandler(tk2dButton iButton)
	{
		isShowingGHIDPanel = false;
		isHeldDown = true;
		heldDownTimer = 2f;
	}

	private void GameHiveButtonUpHandler(tk2dButton iButton)
	{
		isHeldDown = false;
		heldDownTimer = -1f;
	}

	private void CloseOptionButtonHandler(tk2dButton iButton)
	{
		GHTool.PlaySound(Sound.soundButtonClick);
		Object.Destroy(base.gameObject);
	}

	private void CloseOptionDarkScreenHandler(tk2dButton iButton)
	{
		Object.Destroy(base.gameObject);
	}

	private void LanguageButtonHandler(tk2dButton iButton)
	{
		GHTool.PlaySound(Sound.soundButtonClick);
		languagePanel.transform.localPosition = LANGUAGE_PANEL_IN_POS;
	}

	private void CloseLanguageButtonHandler(tk2dButton iButton)
	{
		languagePanel.transform.localPosition = LANGUAGE_PANEL_OUT_POS;
		GHTool.PlaySound(Sound.soundButtonClick);
	}

	private void FlagButtonHandler(tk2dButton iButton)
	{
		EnumLanguage component = iButton.GetComponent<EnumLanguage>();
		GameModel.instance.ChangeLanguage(component.language);
		CloseOptionButtonHandler(null);
	}

	private void UpdateLanguage()
	{
		panelTitle.Text = string.Empty;
		rateButtonText.Text = string.Empty;
		rateButtonText2.Text = string.Empty;
		FontModel fontModel = GameModel.instance.fontModel;
		fontModel.SetOptionPanelTitleFont(panelTitle);
		fontModel.SetOptionPanelRateTextFont(rateButtonText);
		fontModel.SetOptionPanelRateTextFont(rateButtonText2);
		panelTitle.Text = Localization.GetLocalizedString(111);
		rateButtonText.Text = Localization.GetLocalizedString(128);
		rateButtonText2.Text = Localization.GetLocalizedString(128);
	}
}
