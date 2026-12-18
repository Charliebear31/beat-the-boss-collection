using System;
using UnityEngine;

public class StageMenuItemScript : MonoBehaviour
{
	public tk2dSprite stageIcon;

	public SpriteText displayName;

	public SpriteText arrivalTimer;

	public UIButton clickArea;

	public GameObject buyGO;

	public UIButton buyButtonClickArea;

	public tk2dSprite buyPriceIconSprite;

	public SpriteText buyPriceText;

	public SpriteText buyText;

	private StageID stageID = StageID.None;

	private StageInfo info;

	public void InitScript(StageID iStageID)
	{
		stageID = iStageID;
		info = GameModel.instance.stageModel.GetStageInfo(iStageID);
		if (info == null)
		{
			Debug.LogWarning("Cannot find SkinID in StageInfo: " + iStageID);
			return;
		}
		GameModel.changedLanguageDelegate = (GameModel.ChangedLanguageDelegate)Delegate.Combine(GameModel.changedLanguageDelegate, new GameModel.ChangedLanguageDelegate(UpdateLanguage));
		GHTool.ChangeSprite(stageIcon, "menuStageThumb" + stageID);
		displayName.Text = info.GetStageName();
		UpdateStageStateUI(info.stageState);
		clickArea.AddInputDelegate(StageMenuItemHandler);
		buyButtonClickArea.AddInputDelegate(StageMenuBuyButtonClickAreaHandler);
		StageInfo stageInfo = info;
		stageInfo.stageStateChangedDelegate = (StageInfo.StageStateChangedDelegate)Delegate.Combine(stageInfo.stageStateChangedDelegate, new StageInfo.StageStateChangedDelegate(StageStateChangedHandler));
	}

	private void UpdateStageStateUI(StageState iStageState)
	{
		StageInfo stageInfo = GameModel.instance.GetStageInfo(stageID);
		if (stageInfo.stageState == StageState.Unavailable)
		{
			arrivalTimer.Text = string.Empty;
			buyGO.SetActive(value: false);
		}
		else if (stageInfo.stageState == StageState.Locked)
		{
			buyGO.SetActive(value: true);
			buyText.Text = Localization.GetLocalizedString(162);
			buyPriceText.Text = stageInfo.costCoins + string.Empty;
			buyPriceText.SetFont(GameModel.instance.fontModel.coinFont, GameModel.instance.fontModel.coinMaterial);
			GHTool.ChangeSprite(buyPriceIconSprite, "menuCoinIcon");
			arrivalTimer.Text = string.Empty;
		}
		else if (stageInfo.stageState == StageState.Constructing)
		{
			buyGO.SetActive(value: true);
			buyText.Text = Localization.GetLocalizedString(78);
			buyPriceText.Text = stageInfo.GetCostToSpeedUp() + string.Empty;
			buyPriceText.SetFont(GameModel.instance.fontModel.diamondFont, GameModel.instance.fontModel.diamondMaterial);
			GHTool.ChangeSprite(buyPriceIconSprite, "menuDiamondIcon");
		}
		else if (stageInfo.stageState == StageState.Unlocked)
		{
			buyGO.SetActive(value: false);
			arrivalTimer.Text = string.Empty;
		}
	}

	public void UpdateStageMenuIconTimer(string iTimer)
	{
		StageInfo stageInfo = GameModel.instance.GetStageInfo(stageID);
		arrivalTimer.Text = Localization.GetLocalizedString(156) + " " + iTimer;
		buyPriceText.Text = stageInfo.GetCostToSpeedUp() + string.Empty;
	}

	private void StageMenuItemHandler(ref POINTER_INFO ptr)
	{
		if (ptr.evt != POINTER_INFO.INPUT_EVENT.TAP)
		{
			return;
		}
		if (GameModel.isTestMode)
		{
			MonoBehaviour.print("Loading stage: " + stageID);
		}
		PlayScene instance = PlayScene.instance;
		StageInfo stageInfo = GameModel.instance.stageModel.GetStageInfo(stageID);
		if (stageInfo == null)
		{
			Debug.LogError("Load default office stage");
			instance.LoadDefaultStage();
			return;
		}
		switch (stageInfo.stageState)
		{
		case StageState.Unavailable:
			Debug.LogWarning("Stage Unavailable!");
			break;
		case StageState.Locked:
			instance.GetCurrentBoss().SetBossExpressionWithTextAndSound(BossExpression.DumbDumb, Localization.GetLocalizedString(147), BossSound.ShortLaugh1, 0.7f);
			break;
		case StageState.Constructing:
			instance.GetCurrentBoss().SetBossExpressionWithTextAndSound(BossExpression.DumbDumb, Localization.GetLocalizedString(148), BossSound.ShortLaugh1, 0.7f);
			break;
		case StageState.Unlocked:
			SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
			instance.SelectStage(stageID);
			HUD.instance.CloseMainMenu();
			break;
		}
	}

	private void StageMenuBuyButtonClickAreaHandler(ref POINTER_INFO ptr)
	{
		if (ptr.evt != POINTER_INFO.INPUT_EVENT.TAP)
		{
			return;
		}
		StageInfo stageInfo = GameModel.instance.stageModel.GetStageInfo(stageID);
		if (stageInfo == null)
		{
			Debug.LogError("Load default office stage");
			PlayScene.instance.LoadDefaultStage();
			return;
		}
		switch (stageInfo.stageState)
		{
		case StageState.Unavailable:
			Debug.LogWarning("Stage Unavailable!");
			break;
		case StageState.Locked:
			if (GameModel.instance.BuyStage(stageID))
			{
				SoundManager.instance.PlaySound(SoundEnum.soundPurchase);
			}
			else
			{
				SoundManager.instance.PlaySound(SoundEnum.soundFail);
			}
			break;
		case StageState.Constructing:
			if (GameModel.instance.SpeedUpStage(stageID))
			{
				SoundManager.instance.PlaySound(SoundEnum.soundPurchase);
			}
			else
			{
				SoundManager.instance.PlaySound(SoundEnum.soundFail);
			}
			break;
		case StageState.Unlocked:
			Debug.LogError("This button should not have shown up!");
			break;
		}
	}

	private void StageStateChangedHandler(StageID iStageID, StageState iStageState)
	{
		if (iStageID == stageID)
		{
			UpdateStageStateUI(iStageState);
		}
	}

	private void OnDestroy()
	{
		GameModel.changedLanguageDelegate = (GameModel.ChangedLanguageDelegate)Delegate.Remove(GameModel.changedLanguageDelegate, new GameModel.ChangedLanguageDelegate(UpdateLanguage));
	}

	private void UpdateLanguage(Language iLanguage)
	{
		displayName.Text = string.Empty;
		buyText.Text = string.Empty;
		FontModel fontModel = GameModel.instance.fontModel;
		fontModel.SetHUDStageNameFont(displayName);
		fontModel.SetHUDStageBuyTicketFont(buyText);
		fontModel.SetHUDStageArrivingFont(arrivalTimer);
		StageInfo stageInfo = GameModel.instance.GetStageInfo(stageID);
		displayName.Text = stageInfo.GetStageName();
		if (stageInfo.stageState == StageState.Locked)
		{
			buyText.Text = Localization.GetLocalizedString(162);
		}
		else if (stageInfo.stageState == StageState.Constructing)
		{
			buyText.Text = Localization.GetLocalizedString(78);
		}
	}
}
