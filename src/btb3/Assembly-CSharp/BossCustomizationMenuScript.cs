using System;
using System.Collections;
using UnityEngine;

public class BossCustomizationMenuScript : MonoBehaviour
{
	public tk2dButton buyButton;

	public tk2dButton voiceButton;

	public tk2dButton closeButton;

	public tk2dSprite buyIcon;

	public SpriteText buyText;

	public SpriteText costText;

	public CustomBossIconScript bossIcon;

	public InputField inputField;

	public SpriteText nameText;

	public GameObject lockedTag;

	public SpriteText lockedText;

	private bool playingAnim;

	private BossCustomizationProfile currentBCP;

	private SpriteText voiceText;

	private BossVoiceID currentVoice;

	private string DIAMOND_ICON = "menuDiamondIcon";

	private string COIN_ICON = "menuCoinIcon";

	private GameModel gm;

	private HUD hud;

	private void Start()
	{
		gm = GameModel.instance;
		hud = HUD.instance;
		voiceButton.ButtonPressedEvent += VoiceButtonHandler;
		voiceText = voiceButton.GetComponentInChildren<SpriteText>();
		buyButton.ButtonPressedEvent += BuyButtonHandler;
		closeButton.ButtonPressedEvent += CloseButtonHandler;
		InputField obj = inputField;
		obj.inputFieldOnDoneDelegate = (InputField.InputFieldOnDoneDelegate)Delegate.Combine(obj.inputFieldOnDoneDelegate, new InputField.InputFieldOnDoneDelegate(DoneNameChange));
		voiceButton.viewCamera = hud.hudCamera;
		buyButton.viewCamera = hud.hudCamera;
		closeButton.viewCamera = hud.hudCamera;
		HideBuyButton();
		lockedTag.SetActive(value: false);
		GameModel.changedLanguageDelegate = (GameModel.ChangedLanguageDelegate)Delegate.Combine(GameModel.changedLanguageDelegate, new GameModel.ChangedLanguageDelegate(UpdateLanguage));
	}

	public void InitWhenOpen(BossCustomizationProfile iBCP)
	{
		currentBCP = iBCP;
		bossIcon.InitScript(currentBCP);
		currentVoice = currentBCP.bossVoiceID;
		voiceText.Text = (int)(currentVoice + 1) + string.Empty;
		nameText.Text = currentBCP.bossName;
	}

	public void DoneNameChange(bool canceled)
	{
		if (!canceled)
		{
			currentBCP.UpdateName(nameText.Text);
		}
	}

	private void VoiceButtonHandler(tk2dButton iButton)
	{
		if (currentVoice == (BossVoiceID)(GHConst.BOSS_VOICE_COUNT - 1))
		{
			currentVoice = BossVoiceID.Default;
		}
		else
		{
			int num = (int)(currentVoice + 1);
			currentVoice = (BossVoiceID)num;
		}
		string text = string.Concat(currentVoice, "VoiceClip");
		MonoBehaviour.print(text);
		object @enum = GHTool.GetEnum(typeof(SoundEnum), text);
		if (@enum != null)
		{
			SoundEnum iAudioEnum = (SoundEnum)@enum;
			SoundManager.instance.PlaySound(iAudioEnum);
		}
		currentBCP.bossVoiceID = currentVoice;
		voiceText.Text = (int)(currentVoice + 1) + string.Empty;
	}

	private void BuyButtonHandler(tk2dButton iButton)
	{
		bool iInstantDiamondBuy = false;
		hud.mainMenu.BuySelectedCustomization(iInstantDiamondBuy);
	}

	private void CloseButtonHandler(tk2dButton iButton)
	{
		hud.CloseBossCustomizationMenu();
	}

	public void ShowBuyButton(bool iIsCoin, float iCost)
	{
		buyButton.gameObject.SetActive(value: true);
		if (iIsCoin)
		{
			GHTool.ChangeSprite(buyIcon, COIN_ICON);
		}
		else
		{
			GHTool.ChangeSprite(buyIcon, DIAMOND_ICON);
		}
		costText.Text = iCost.ToString();
	}

	public void HideBuyButton()
	{
		buyButton.gameObject.SetActive(value: false);
	}

	public void PlayLockedAnim()
	{
		if (!playingAnim)
		{
			playingAnim = true;
			StartCoroutine(PlayLockedAnimEnum());
		}
	}

	private IEnumerator PlayLockedAnimEnum()
	{
		lockedTag.SetActive(value: true);
		lockedTag.transform.localScale = Vector3.one * 0.1f;
		GHTool.ScaleTo(lockedTag, Vector3.one * 1.5f, 0.25f);
		yield return new WaitForSeconds(0.25f);
		GHTool.ScaleTo(lockedTag, Vector3.one * 0.1f, 1f);
		yield return new WaitForSeconds(1f);
		lockedTag.SetActive(value: false);
		playingAnim = false;
	}

	private void OnDestroy()
	{
		GameModel.changedLanguageDelegate = (GameModel.ChangedLanguageDelegate)Delegate.Remove(GameModel.changedLanguageDelegate, new GameModel.ChangedLanguageDelegate(UpdateLanguage));
	}

	private void UpdateLanguage(Language iLanguage)
	{
		buyText.Text = string.Empty;
		lockedText.Text = string.Empty;
		nameText.Text = string.Empty;
		FontModel fontModel = GameModel.instance.fontModel;
		fontModel.SetBossCustomizationBuyFont(buyText);
		fontModel.SetBossCustomizationLockedFont(lockedText);
		fontModel.SetBossCustomizationNameFont(nameText);
		buyText.Text = Localization.GetLocalizedString(192);
		lockedText.Text = Localization.GetLocalizedString(94);
		if (currentBCP != null)
		{
			nameText.Text = currentBCP.bossName;
		}
	}
}
