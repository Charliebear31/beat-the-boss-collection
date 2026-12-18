using System;
using System.Collections;
using UnityEngine;

public class IAPPromotionPanelScript : MonoBehaviour
{
	public SpriteText titleText;

	public SpriteText descriptionText;

	public SpriteText actQuickText;

	public SpriteText timerText;

	private bool isShowing = true;

	public tk2dSprite darkBackground;

	private bool soundPlayed;

	private float MOVE_DUR = 0.2f;

	private Vector3 IAP_PROMO_PANEL_IN_POS = new Vector3(-0.377f, 0.198f, -1.5f);

	private Vector3 IAP_PROMO_PANEL_OUT_POS = new Vector3(-0.377f, 2.8f, -1.5f);

	private void OnDestroy()
	{
		GameModel.changedLanguageDelegate = (GameModel.ChangedLanguageDelegate)Delegate.Remove(GameModel.changedLanguageDelegate, new GameModel.ChangedLanguageDelegate(ChangedLanguageHandler));
	}

	private void Start()
	{
		if (GameModel.screenRatioHUD == ScreenRatioHUD.iPhoneNarrow)
		{
			IAP_PROMO_PANEL_IN_POS = new Vector3(-0.642f, 0.09f, -1.5f);
			IAP_PROMO_PANEL_OUT_POS = new Vector3(-0.642f, 2.8f, -1.5f);
		}
		else if (GameModel.screenRatioHUD == ScreenRatioHUD.android1_6)
		{
			IAP_PROMO_PANEL_IN_POS = new Vector3(-0.47f, 0.198f, -1.5f);
			IAP_PROMO_PANEL_OUT_POS = new Vector3(-0.47f, 2.8f, -1.5f);
		}
		GameModel.changedLanguageDelegate = (GameModel.ChangedLanguageDelegate)Delegate.Combine(GameModel.changedLanguageDelegate, new GameModel.ChangedLanguageDelegate(ChangedLanguageHandler));
		if (GameModel.instance.iAPHandler.iapPromotionTimeLeft.TotalSeconds > 0.0)
		{
			SetFonts();
			StartCoroutine(StartTimer());
		}
		if (!isShowing)
		{
			ShowPanel(iShow: false, iWithAnimation: false);
		}
	}

	public void ShowPanel(bool iShow, bool iWithAnimation)
	{
		if (iShow)
		{
			if (!isShowing)
			{
				darkBackground.color = new Color(0f, 0f, 0f, 0.5f);
				if (iWithAnimation)
				{
					GHTool.MoveTo(base.gameObject, IAP_PROMO_PANEL_IN_POS, MOVE_DUR);
				}
				else
				{
					base.transform.localPosition = IAP_PROMO_PANEL_IN_POS;
				}
				if (!soundPlayed)
				{
					soundPlayed = true;
					GHTool.PlaySound(Sound.soundGetItem);
				}
			}
		}
		else if (isShowing)
		{
			darkBackground.color = new Color(0f, 0f, 0f, 0f);
			if (iWithAnimation)
			{
				GHTool.MoveTo(base.gameObject, IAP_PROMO_PANEL_OUT_POS, MOVE_DUR);
			}
			else
			{
				base.transform.localPosition = IAP_PROMO_PANEL_OUT_POS;
			}
		}
		isShowing = iShow;
	}

	private IEnumerator StartTimer()
	{
		while (true)
		{
			TimeSpan timeLeft = GameModel.instance.iAPHandler.iapPromotionTimeLeft;
			timerText.Text = GHTool.GetTimeSpanInString(timeLeft);
			yield return new WaitForSeconds(1f);
		}
	}

	private void SetFonts()
	{
		titleText.Text = string.Empty;
		actQuickText.Text = string.Empty;
		FontModel fontModel = GameModel.instance.fontModel;
		fontModel.SetPromoPanelTitleFont(titleText);
		fontModel.SetPromoPanelDescriptionFont(descriptionText);
		fontModel.SetPromoPanelActQuickTextFont(actQuickText);
		fontModel.SetPromoPanelTimerFont(timerText);
		titleText.Text = GameModel.instance.serverVars.iapPromotionPercentage * 100f + "% " + Localization.GetLocalizedString(112);
		if (GameModel.instance.iAPHandler.isDoingFirstTimeBonus)
		{
			descriptionText.Text = Localization.GetLocalizedString(114);
		}
		else
		{
			descriptionText.Text = Localization.GetLocalizedString(115);
		}
		actQuickText.Text = Localization.GetLocalizedString(113);
	}

	private void ChangedLanguageHandler(Language ilangugae)
	{
		SetFonts();
	}
}
