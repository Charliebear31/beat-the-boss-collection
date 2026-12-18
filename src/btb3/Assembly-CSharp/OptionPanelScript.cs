using System;
using System.Collections.Generic;
using MiniJSON;
using UnityEngine;

public class OptionPanelScript : MonoBehaviour
{
	public SpriteText panelTitle;

	public tk2dButton soundOnOffButton;

	public tk2dButton bossVoiceOnOffButton;

	public tk2dButton bossTalkBubbleOnOffButton;

	public tk2dButton rateButton;

	public tk2dButton gameHiveButton;

	public tk2dButton languageButton;

	public tk2dButton closeOptionButton;

	public tk2dButton darkScreen;

	public tk2dButton pushNotificationButton;

	public tk2dButton moreGamesButton;

	public tk2dButton deleteAccountButton;

	public tk2dSprite soundOffSprite;

	public tk2dSprite bossVoiceOffSprite;

	public tk2dSprite bossTalkBubbleOffSprite;

	public tk2dSprite pushNotificationOffSprite;

	public SpriteText rateButtonText;

	public SpriteText rateButtonText2;

	public SpriteText pushButtonText;

	public SpriteText pushButtonText2;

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

	public SpriteText versionText;

	private static Vector3 LANGUAGE_PANEL_IN_POS = new Vector3(0f, 0f, -1f);

	private static Vector3 LANGUAGE_PANEL_OUT_POS = new Vector3(0f, 0f, 100f);

	private const float GHID_HOLD_TIME = 2f;

	private float heldDownTimer;

	private bool isHeldDown;

	private bool isShowingGHIDPanel;

	public GameObject testButtonsPrefab;

	private bool isRequestingForCustomerService;

	private void Start()
	{
		Camera hudCamera = HUD.instance.hudCamera;
		tk2dButton[] componentsInChildren = base.gameObject.GetComponentsInChildren<tk2dButton>();
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			componentsInChildren[i].viewCamera = hudCamera;
		}
		soundOnOffButton.ButtonPressedEvent += SoundOnOffHandler;
		bossVoiceOnOffButton.ButtonPressedEvent += BossVoiceOnOffHandler;
		bossTalkBubbleOnOffButton.ButtonPressedEvent += BossTalkBubbleOnOffHandler;
		rateButton.ButtonPressedEvent += RateButtonHandler;
		gameHiveButton.ButtonPressedEvent += GameHiveButtonHandler;
		gameHiveButton.ButtonDownEvent += GameHiveButtonDownHandler;
		gameHiveButton.ButtonUpEvent += GameHiveButtonUpHandler;
		languageButton.ButtonPressedEvent += LanguageButtonHandler;
		pushNotificationButton.ButtonPressedEvent += PushNotificationButtonHandler;
		moreGamesButton.ButtonPressedEvent += MoreGamesButtonHandler;
		deleteAccountButton.ButtonPressedEvent += DeleteAccountButtonHandler;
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
		GameModel.changedLanguageDelegate = (GameModel.ChangedLanguageDelegate)Delegate.Combine(GameModel.changedLanguageDelegate, new GameModel.ChangedLanguageDelegate(UpdateLanguage));
		languagePanel.transform.localPosition = new Vector3(languagePanel.transform.localPosition.x, languagePanel.transform.localPosition.y, 11f);
		UpdateLanguage(GameModel.language);
		if (!GameModel.gameMuted)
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
		if (GameModel.allowNotification)
		{
			pushNotificationOffSprite.color = GHConst.COLOR_HIDDEN;
		}
		else
		{
			pushNotificationOffSprite.color = GHConst.COLOR_REGULAR;
		}
		languagePanel.transform.localPosition = LANGUAGE_PANEL_OUT_POS;
		if (versionText != null)
		{
			if (GameModel.isRatedR)
			{
				versionText.Text = "v" + GameModel.appVersion + "(R)";
			}
			else
			{
				versionText.Text = "v" + GameModel.appVersion;
			}
		}
		if (GameModel.isTestMode)
		{
			GameObject gameObject = UnityEngine.Object.Instantiate(testButtonsPrefab);
			gameObject.transform.parent = base.transform;
			gameObject.transform.localPosition = Vector3.zero;
		}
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
			RequestForCustomerService();
			isHeldDown = false;
			isShowingGHIDPanel = true;
		}
	}

	private void RequestForCustomerService()
	{
		if (!isRequestingForCustomerService)
		{
			isRequestingForCustomerService = true;
			WebModel.instance.LogCustomerService(LogCustomerServiceSuccessfulHander, LogCustomerServiceFailedfulHander);
		}
	}

	private void LogCustomerServiceSuccessfulHander(Dictionary<string, object> iResult, object iSenderID)
	{
		Debug.Log("GH: RequestRewardSuccessfulHander:" + Json.Serialize(iResult));
		string stringFromDict = GHTool.GetStringFromDict("support_code", iResult);
		if (stringFromDict.Length > 1)
		{
			PanelScript panelScript = HUD.instance.panelModel.CreateAlertPanel("GHID", stringFromDict);
			panelScript.SetTitleAlignCenter();
			panelScript.SetDescriptionAlignCenter();
		}
		isRequestingForCustomerService = false;
	}

	private void LogCustomerServiceFailedfulHander(string iErrorCode, string iErrorMessage, Dictionary<string, object> iResult, object iSenderID)
	{
		Debug.Log("GH: RequestRewardFailedfulHander(" + iErrorCode + ")" + iErrorMessage);
		isRequestingForCustomerService = false;
	}

	private void SoundOnOffHandler(tk2dButton iButton)
	{
		if (!GameModel.gameMuted)
		{
			GameModel.SetGameMuted(isMuted: true);
			soundOffSprite.color = GHConst.COLOR_REGULAR;
		}
		else
		{
			GameModel.SetGameMuted(isMuted: false);
			soundOffSprite.color = GHConst.COLOR_HIDDEN;
		}
		SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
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
		SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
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
		SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
	}

	private void RateButtonHandler(tk2dButton iButton)
	{
		Application.OpenURL(AdsModel.instance.GetRateGameURL());
		SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
	}

	private void GameHiveButtonHandler(tk2dButton iButton)
	{
		if (!isShowingGHIDPanel)
		{
			AdsModel.instance.ShowGameHiveWebsite();
			SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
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
		SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
		UnityEngine.Object.Destroy(base.gameObject);
	}

	private void CloseOptionDarkScreenHandler(tk2dButton iButton)
	{
		SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
		UnityEngine.Object.Destroy(base.gameObject);
	}

	private void LanguageButtonHandler(tk2dButton iButton)
	{
		SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
		languagePanel.transform.localPosition = LANGUAGE_PANEL_IN_POS;
	}

	private void PushNotificationButtonHandler(tk2dButton iButton)
	{
		if (GameModel.allowNotification)
		{
			GameModel.SetAllowNotifications(iEnabled: false);
			pushNotificationOffSprite.color = GHConst.COLOR_REGULAR;
		}
		else
		{
			GameModel.SetAllowNotifications(iEnabled: true);
			pushNotificationOffSprite.color = GHConst.COLOR_HIDDEN;
		}
		SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
	}

	private void MoreGamesButtonHandler(tk2dButton iButton)
	{
		SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
		AdsModel.instance.OpenMoreGamesLink();
	}

	private void CloseLanguageButtonHandler(tk2dButton iButton)
	{
		SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
		languagePanel.transform.localPosition = LANGUAGE_PANEL_OUT_POS;
	}

	private void FlagButtonHandler(tk2dButton iButton)
	{
		SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
		EnumLanguage component = iButton.GetComponent<EnumLanguage>();
		GameModel.instance.ChangeLanguage(component.language);
		CloseOptionButtonHandler(null);
	}

	private void DeleteAccountButtonHandler(tk2dButton iButton)
	{
		SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
		string iDescription = "Are you sure you want to delete this account permanently? You cannot undo this action.";
		string desc2 = "Please email us at [#ce905d]accountdeletionboss3@gamehive.com[#852a2a] with the following information to delete your account.\n\nAD ID: [#ce905d]\n" + GHTool.GetAdvertisingID();
		HUD.instance.panelModel.CreateConfirmationPanel(delegate
		{
			HUD.instance.panelModel.CreateAlertPanel("Delete Account", desc2);
		}, null, null, "Delete Account", iDescription);
	}

	private void OnDestroy()
	{
		GameModel.changedLanguageDelegate = (GameModel.ChangedLanguageDelegate)Delegate.Remove(GameModel.changedLanguageDelegate, new GameModel.ChangedLanguageDelegate(UpdateLanguage));
	}

	private void UpdateLanguage(Language iLanguage)
	{
		panelTitle.Text = string.Empty;
		rateButtonText.Text = string.Empty;
		rateButtonText2.Text = string.Empty;
		pushButtonText.Text = string.Empty;
		pushButtonText2.Text = string.Empty;
		FontModel fontModel = GameModel.instance.fontModel;
		fontModel.SetOptionPanelTitleFont(panelTitle);
		fontModel.SetOptionPanelRateTextFont(rateButtonText);
		fontModel.SetOptionPanelRateTextFont(rateButtonText2);
		fontModel.SetOptionPanelPushNotificationTextFont(pushButtonText2);
		panelTitle.Text = Localization.GetLocalizedString(111);
		rateButtonText.Text = Localization.GetLocalizedString(128);
		rateButtonText2.Text = Localization.GetLocalizedString(128);
		pushButtonText2.Text = Localization.GetLocalizedString(159);
		if (GameModel.language == Language.English)
		{
			pushButtonText.Text = "PUSH";
		}
	}
}
