using System;
using System.Collections;
using System.Collections.Generic;
using MiniJSON;
using UnityEngine;

public class ScratchCardControllerPanelScript : MonoBehaviour
{
	private enum TutorialType
	{
		None,
		BuyNewCard,
		BuyNewScratch
	}

	private enum CardState
	{
		CanBuyCard,
		Animating,
		ScratchingCard,
		WaitingForTimer,
		WaitingWhileBuyingIAP,
		CardDoneScratching
	}

	public GameObject scratchCardsPrefab;

	public tk2dButton nextCardButton;

	public StarTrailScript nextCardButtonTrail;

	public tk2dSprite nextCardButtonSprite;

	public tk2dButton nextCardArrowButton;

	public tk2dButton buyScratchButton;

	public StarTrailScript buyScratchButtonTrail;

	public GHSpriteText timerText;

	public GameObject timerGO;

	public GHSpriteText buyButtonText;

	public GameObject buyPriceInfo;

	public GHSpriteText buyPriceText;

	public GameObject bigCloseButton;

	public tk2dButton buyTicketScratchButton;

	public tk2dButton closeButton;

	public ScratchCardPanelScript[] scratchCards = new ScratchCardPanelScript[2];

	public SpriteText newCardText;

	private int currentScratch;

	private bool canBuyMoreScratches = true;

	private int selectedCard;

	public GameObject buyCardButtonDiamondSpriteGO;

	private const float MOVE_SCRATCH_BUTTON_IN_DELAY = 0.8f;

	private PanelScript buyTicketPanelScript;

	private CardState currentState;

	private static float CARD_X_OFFSET = 3.5f;

	private Vector3 CARD_LEFT_POS = new Vector3(-1f * CARD_X_OFFSET, 0.1f, 0f);

	private Vector3 CARD_MIDDLE_POS = new Vector3(0f, 0.1f, 0f);

	private Vector3 CARD_RIGHT_POS = new Vector3(CARD_X_OFFSET, 0.1f, 0f);

	private float BUTTON_OUT_Y = -1.38f;

	private float BUTTON_IN_Y = -0.7910416f;

	private TimeSpan buyTicketScratchButtonDownTimer = TimeSpan.FromSeconds(0.0);

	private int buyTicketScratchButtonDownCount;

	private bool buyTicketTutorialJustShown;

	private void Start()
	{
		scratchCards = new ScratchCardPanelScript[2];
		for (int i = 0; i < 2; i++)
		{
			GameObject gameObject = UnityEngine.Object.Instantiate(scratchCardsPrefab);
			scratchCards[i] = gameObject.GetComponent<ScratchCardPanelScript>();
			gameObject.name = "ScratchCardPanel" + i;
			gameObject.transform.parent = base.transform;
			if (i == 0)
			{
				gameObject.transform.localPosition = CARD_MIDDLE_POS;
			}
			else
			{
				gameObject.transform.localPosition = CARD_LEFT_POS;
			}
		}
		MoveScratchButtonIn();
		MoveButtonIn(nextCardArrowButton);
		if (nextCardButton != null)
		{
			nextCardButton.ButtonPressedEvent += NextCardButtonHandler;
		}
		if (nextCardArrowButton != null)
		{
			nextCardArrowButton.ButtonPressedEvent += NextCardButtonHandler;
		}
		if (buyScratchButton != null)
		{
			buyScratchButton.ButtonPressedEvent += BuyScratchButtonHandler;
			RefreshBuyButtonPrice();
		}
		nextCardButton.viewCamera = HUD.instance.hudCamera;
		nextCardArrowButton.viewCamera = HUD.instance.hudCamera;
		buyScratchButton.viewCamera = HUD.instance.hudCamera;
		ScratchCardPanelScript[] array = scratchCards;
		foreach (ScratchCardPanelScript scratchCardPanelScript in array)
		{
			if (scratchCardPanelScript != null)
			{
				scratchCardPanelScript.scratchCardFinishedCallback = (ScratchCardPanelScript.ScratchCardFinishedCallback)Delegate.Combine(scratchCardPanelScript.scratchCardFinishedCallback, new ScratchCardPanelScript.ScratchCardFinishedCallback(FinishedScratchCard));
			}
		}
		if (closeButton != null)
		{
			closeButton.ButtonPressedEvent += CloseButtonHandler;
			closeButton.viewCamera = HUD.instance.hudCamera;
		}
		if (buyTicketScratchButton != null)
		{
			buyTicketScratchButton.ButtonDownEvent += BuyTicketScratchButtonDownHandler;
			buyTicketScratchButton.ButtonAutoFireEvent += BuyTicketScratchButtonHeldHandler;
			buyTicketScratchButton.viewCamera = HUD.instance.hudCamera;
		}
		SetNextCardButtonEnabled(iEnable: false);
		GameModel.changedLanguageDelegate = (GameModel.ChangedLanguageDelegate)Delegate.Combine(GameModel.changedLanguageDelegate, new GameModel.ChangedLanguageDelegate(UpdateLanguage));
		UpdateLanguage(GameModel.language);
	}

	private void OnDestroy()
	{
		GameModel.changedLanguageDelegate = (GameModel.ChangedLanguageDelegate)Delegate.Remove(GameModel.changedLanguageDelegate, new GameModel.ChangedLanguageDelegate(UpdateLanguage));
	}

	private IEnumerator MoveScratchButtonInSoon()
	{
		yield return new WaitForSeconds(0.8f);
		MoveScratchButtonIn();
	}

	private void MoveScratchButtonIn()
	{
		MoveButtonIn(buyScratchButton);
		buyScratchButtonTrail.StopTrail();
		StopCoroutine("StartBuyScratchButtonTrailSoon");
		StartCoroutine("StartBuyScratchButtonTrailSoon");
	}

	private IEnumerator StartBuyScratchButtonTrailSoon()
	{
		yield return new WaitForSeconds(4f);
		buyScratchButtonTrail.StartTrail();
	}

	private IEnumerator StartNextCardButtonTrailSoon()
	{
		yield return new WaitForSeconds(4f);
		nextCardButtonTrail.StartTrail();
	}

	private void Update()
	{
	}

	private void RefreshBuyButtonPrice()
	{
		int num = 0;
		num = GetCurrentExtraScratchPrice();
		float y = 0.045f;
		if (num <= 0)
		{
			buyCardButtonDiamondSpriteGO.SetActive(value: false);
			buyButtonText.Text = Localization.GetLocalizedString(201);
			buyButtonText.transform.localPosition = new Vector3(0f, 0.012f, -0.001f);
			buyPriceText.Text = string.Empty;
			return;
		}
		int scratchedCount = scratchCards[selectedCard].GetScratchedCount();
		buyCardButtonDiamondSpriteGO.SetActive(value: true);
		if (scratchedCount <= 0)
		{
			buyButtonText.Text = Localization.GetLocalizedString(162);
		}
		else
		{
			buyButtonText.Text = Localization.GetLocalizedString(188);
		}
		buyButtonText.transform.localPosition = new Vector3(0f, y, -0.001f);
		buyPriceText.Text = string.Empty + num;
	}

	private void CloseButtonHandler(tk2dButton iButton)
	{
		int scratchedCount = scratchCards[selectedCard].GetScratchedCount();
		int freeScratchesLeft = scratchCards[selectedCard].GetFreeScratchesLeft();
		bool isScratchingOnePad = scratchCards[selectedCard].isScratchingOnePad;
		SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
		bool flag = true;
		if (freeScratchesLeft > 0 || isScratchingOnePad)
		{
			flag = false;
		}
		if (flag)
		{
			ExitScratchCardGame();
		}
		else
		{
			PanelScript panelScript = HUD.instance.panelModel.CreateConfirmationPanel(ClosePanelYesHandler, null, null, Localization.GetLocalizedString(203), Localization.GetLocalizedString(202));
			panelScript.SetTitle(string.Empty);
			panelScript.SetDescription(string.Empty);
			panelScript.SetYesButtonText(string.Empty);
			panelScript.SetNoButtonText(string.Empty);
			FontModel fontModel = GameModel.instance.fontModel;
			fontModel.SetAlertPanelDescriptionFont(panelScript.title);
			fontModel.SetAlertPanelDescriptionFont(panelScript.description);
			fontModel.SetAlertPanelOkayFont(panelScript.yesButtonText);
			fontModel.SetAlertPanelOkayFont(panelScript.noButtonText);
			panelScript.SetTitle(Localization.GetLocalizedString(203));
			panelScript.SetDescription(Localization.GetLocalizedString(202));
			panelScript.SetYesButtonText(Localization.GetLocalizedString(91));
			panelScript.SetNoButtonText(Localization.GetLocalizedString(92));
		}
		HUD.instance.mainMenu.RefreshNewIconForFreeScratchCard();
	}

	private void ExitScratchCardGame()
	{
		StartCoroutine(DestroyCardSoon());
	}

	private IEnumerator DestroyCardSoon()
	{
		bigCloseButton.gameObject.SetActive(value: false);
		GHTool.MoveBy(base.gameObject, new Vector3(0f, -10f, 0f), 1f);
		yield return new WaitForSeconds(2f);
		UnityEngine.Object.Destroy(base.gameObject);
		GameModel.instance.UnloadUnusedAssetSoon(0.5f);
	}

	private void ClosePanelYesHandler(PanelScript iPanelScript)
	{
		ExitScratchCardGame();
	}

	private void SetNextCardButtonEnabled(bool iEnable)
	{
		nextCardButton.enabled = iEnable;
		if (iEnable)
		{
			nextCardButtonSprite.color = new Color(1f, 1f, 1f, 1f);
			return;
		}
		float num = 0.5f;
		nextCardButtonSprite.color = new Color(num, num, num, 1f);
	}

	private void MoveButtonIn(tk2dButton iButton)
	{
		GHTool.MoveIn(iButton.gameObject);
	}

	private void MoveButtonOut(tk2dButton iButton)
	{
		GHTool.MoveOut(iButton.gameObject);
	}

	private void GetNextCard(bool iIsNextCardButton)
	{
		StartCoroutine(GetNextCardAction(iIsNextCardButton));
	}

	private IEnumerator GetNextCardAction(bool iIsNextCardButton)
	{
		yield return new WaitForSeconds(0.1f);
		if (iIsNextCardButton)
		{
			MoveButtonIn(nextCardArrowButton);
			SetNextCardButtonEnabled(iEnable: false);
			currentScratch = 0;
			RefreshBuyButtonPrice();
		}
		if (currentState != CardState.ScratchingCard && currentState != CardState.Animating)
		{
			if (currentState == CardState.WaitingForTimer)
			{
				timerGO.SetActive(value: false);
				StopCoroutine("TimerBeforeFinishScratch");
			}
			GHTool.MoveTo(scratchCards[selectedCard].gameObject, CARD_RIGHT_POS, 0.5f);
			selectedCard++;
			if (selectedCard >= scratchCards.Length)
			{
				selectedCard = 0;
			}
			scratchCards[selectedCard].SetupCard();
			GHTool.MoveTo(scratchCards[selectedCard].gameObject, CARD_MIDDLE_POS, 0.5f, 0f, EZAnimation.EASING_TYPE.Linear, null, SlideAnimationDone);
			currentState = CardState.Animating;
			RefreshBuyButtonPrice();
			MoveScratchButtonIn();
			canBuyMoreScratches = true;
		}
	}

	private void NextCardButtonHandler(tk2dButton iButton)
	{
		SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
		GetNextCard(iButton == nextCardButton);
		StopCoroutine("StartNextCardButtonTrailSoon");
		nextCardButtonTrail.StopTrail();
		Debug.Log("stopping trail");
	}

	private void SlideAnimationDone(EZAnimation iAnimation)
	{
		currentState = CardState.CanBuyCard;
		int num = selectedCard - 1;
		if (num < 0)
		{
			num = scratchCards.Length - 1;
		}
		GHTool.MoveTo(scratchCards[num].gameObject, CARD_LEFT_POS, 0f);
		RefreshBuyButtonPrice();
	}

	private IEnumerator TimerBeforeFinishScratch()
	{
		StopCoroutine("StartNextCardButtonTrailSoon");
		nextCardButtonTrail.StopTrail();
		int timeLeft = 15;
		currentState = CardState.WaitingForTimer;
		timerText.Text = ((timeLeft >= 10) ? (string.Empty + timeLeft) : ("0" + timeLeft));
		timerGO.SetActive(value: true);
		while (timeLeft >= 0)
		{
			yield return new WaitForSeconds(1f);
			timeLeft--;
			timerText.Text = ((timeLeft >= 10) ? (string.Empty + timeLeft) : ("0" + timeLeft));
			if (timeLeft < 10)
			{
				SoundManager.instance.PlaySound(SoundEnum.soundTick);
			}
		}
		StartCoroutine("StartNextCardButtonTrailSoon");
		currentState = CardState.CardDoneScratching;
		timerGO.SetActive(value: false);
		MoveButtonOut(buyScratchButton);
		if (buyTicketPanelScript != null)
		{
			buyTicketPanelScript.gameObject.SetActive(value: false);
			buyTicketTutorialJustShown = false;
		}
	}

	private int GetCurrentExtraScratchPrice()
	{
		int result = 0;
		int num = currentScratch;
		if (!AdsModel.instance.HasFreeScratchCard() && num >= 0 && num < GameModel.instance.serverVars.scratchCardCosts.Length)
		{
			result = GameModel.instance.serverVars.scratchCardCosts[num];
		}
		return result;
	}

	private int GetNextExtraScratchPrice()
	{
		int result = 0;
		int num = currentScratch + 1;
		if (!AdsModel.instance.HasFreeScratchCard() && num >= 0 && num < GameModel.instance.serverVars.scratchCardCosts.Length)
		{
			result = GameModel.instance.serverVars.scratchCardCosts[num];
		}
		return result;
	}

	private void BuyScratchButtonHandler(tk2dButton iButton)
	{
		if (currentState == CardState.ScratchingCard || currentState == CardState.CardDoneScratching)
		{
			return;
		}
		StopCoroutine("ShowNewCardButtonSoon");
		if ((currentState == CardState.WaitingWhileBuyingIAP || currentState == CardState.WaitingForTimer) && canBuyMoreScratches)
		{
			if (currentScratch >= 3)
			{
				if (!IAPController.instance.CheckIfHaveEnoughToSpend(iIsDiamond: true, GetCurrentExtraScratchPrice(), IAPConvertType.ScratchGameContinue, string.Empty + currentScratch))
				{
					currentState = CardState.WaitingWhileBuyingIAP;
					timerGO.SetActive(value: false);
					StopCoroutine("TimerBeforeFinishScratch");
					SetNextCardButtonEnabled(iEnable: true);
					return;
				}
				GameModel.instance.SpendDiamonds(GetCurrentExtraScratchPrice());
				ObjectiveModel.instance.AddToScratchObjectives(ObjectiveID.ObjScratchExtra1);
				ObjectiveModel.instance.AddToScratchObjectives(ObjectiveID.ObjScratchExtra2);
				ObjectiveModel.instance.AddToScratchObjectives(ObjectiveID.ObjScratchExtra3);
				ObjectiveModel.instance.AddToScratchObjectives(ObjectiveID.ObjScratchExtra4);
				ObjectiveModel.instance.AddToScratchObjectives(ObjectiveID.ObjScratchExtra5);
				SoundManager.instance.PlaySound(SoundEnum.soundPurchase);
			}
			else
			{
				SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
			}
			canBuyMoreScratches = scratchCards[selectedCard].AddScratch();
			currentScratch++;
		}
		else
		{
			if (currentState == CardState.WaitingForTimer)
			{
				return;
			}
			int currentExtraScratchPrice = GetCurrentExtraScratchPrice();
			if (currentExtraScratchPrice <= 0)
			{
				WebModel.instance.RequestReward("free_scratch_card", RequestRewardSuccessfulHander, RequestRewardFailedfulHander, "free_scratch_card");
			}
			else
			{
				if (!IAPController.instance.CheckIfHaveEnoughToSpend(iIsDiamond: true, GetCurrentExtraScratchPrice(), IAPConvertType.ScratchGamePlay, string.Empty))
				{
					return;
				}
				GameModel.instance.SpendDiamonds(GetCurrentExtraScratchPrice());
				SoundManager.instance.PlaySound(SoundEnum.soundPurchase);
				BeginNewScratchCard();
			}
		}
		DoOneScratch();
	}

	private void BeginNewScratchCard()
	{
		ObjectiveModel.instance.AddToScratchObjectives(ObjectiveID.ObjScratch1);
		ObjectiveModel.instance.AddToScratchObjectives(ObjectiveID.ObjScratch2);
		ObjectiveModel.instance.AddToScratchObjectives(ObjectiveID.ObjScratch3);
		ObjectiveModel.instance.AddToScratchObjectives(ObjectiveID.ObjScratch4);
		ObjectiveModel.instance.AddToScratchObjectives(ObjectiveID.ObjScratch5);
		scratchCards[selectedCard].StartScratching();
		currentScratch = 1;
		GameModel.instance.playerModel.playerInfo.IncrementScratchCardDoneCount();
		if (scratchCards[selectedCard].isHighChanceCard)
		{
			GameModel.instance.playerModel.playerInfo.IncrementScratchCardHighChanceCount();
		}
	}

	private void DoOneScratch()
	{
		currentState = CardState.ScratchingCard;
		timerGO.SetActive(value: false);
		MoveButtonOut(buyScratchButton);
		SetNextCardButtonEnabled(iEnable: false);
		MoveButtonOut(nextCardArrowButton);
		ResetBuyTicketTutorial();
		StopCoroutine("TimerBeforeFinishScratch");
	}

	private void RequestRewardSuccessfulHander(Dictionary<string, object> iResult, object iSenderID)
	{
		Debug.Log("GH: RequestRewardSuccessfulHander:" + Json.Serialize(iResult));
		int intFromDict = GHTool.GetIntFromDict("remaining", iResult);
		BeginNewScratchCard();
		DoOneScratch();
		SoundManager.instance.PlaySound(SoundEnum.soundPurchase);
		AdsModel.instance.SetDailyFreebieCountByServer("free_scratch_card", intFromDict);
	}

	private void RequestRewardFailedfulHander(string iErrorCode, string iErrorMessage, Dictionary<string, object> iResult, object iSenderID)
	{
		Debug.Log("GH: IAP RequestRewardFailedfulHander(" + iErrorCode + ")" + iErrorMessage);
	}

	private void BuyTicketScratchButtonDownHandler(tk2dButton iButton)
	{
		if (GetCurrentBuyTicketTutorialType() != 0 && !buyTicketTutorialJustShown)
		{
			buyTicketScratchButtonDownCount++;
		}
	}

	private void BuyTicketScratchButtonHeldHandler(tk2dButton iButton)
	{
		if (GetCurrentBuyTicketTutorialType() != 0)
		{
			if (!buyTicketTutorialJustShown)
			{
				buyTicketScratchButtonDownTimer += TimeSpan.FromSeconds(Time.deltaTime);
			}
			if ((buyTicketScratchButtonDownTimer.TotalSeconds > 0.6000000238418579 || buyTicketScratchButtonDownCount > 3) && !buyTicketTutorialJustShown)
			{
				AskToBuyTicket();
				ResetBuyTicketTutorial();
			}
		}
	}

	private void ResetBuyTicketTutorial()
	{
		buyTicketScratchButtonDownTimer = TimeSpan.FromSeconds(0.0);
		buyTicketScratchButtonDownCount = 0;
	}

	private void AskToBuyTicket()
	{
		TutorialType currentBuyTicketTutorialType = GetCurrentBuyTicketTutorialType();
		buyTicketTutorialJustShown = true;
		if (buyTicketPanelScript == null)
		{
			buyTicketPanelScript = HUD.instance.panelModel.CreateConfirmationPanel(BuyTicketPanelScriptYesHandler, BuyTicketPanelScriptNoHandler, BuyTicketPanelScriptNoHandler, string.Empty, string.Empty);
			buyTicketPanelScript.pressButtonDestroyPanel = false;
			buyTicketPanelScript.bigCloseButtonNeedToDestroyPanel = false;
		}
		buyTicketPanelScript.SetTitle(string.Empty);
		buyTicketPanelScript.SetDescription(string.Empty);
		buyTicketPanelScript.SetYesButtonText(string.Empty);
		buyTicketPanelScript.SetNoButtonText(string.Empty);
		FontModel fontModel = GameModel.instance.fontModel;
		fontModel.SetAlertPanelTitleFont(buyTicketPanelScript.title);
		fontModel.SetAlertPanelDescriptionFont(buyTicketPanelScript.description);
		fontModel.SetAlertPanelOkayFont(buyTicketPanelScript.yesButtonText);
		fontModel.SetAlertPanelCancelFont(buyTicketPanelScript.noButtonText);
		buyTicketPanelScript.SetYesButtonText(Localization.GetLocalizedString(91));
		buyTicketPanelScript.SetNoButtonText(Localization.GetLocalizedString(92));
		string localizedString = Localization.GetLocalizedString("needBelowScript");
		if (currentBuyTicketTutorialType == TutorialType.BuyNewScratch)
		{
			int currentExtraScratchPrice = GetCurrentExtraScratchPrice();
			if (scratchCards[selectedCard].GetScratchedCount() <= 0)
			{
				if (currentExtraScratchPrice > 0)
				{
					localizedString = Localization.GetLocalizedString(208);
					localizedString = GHTool.ReplaceNumberInString(localizedString, GetCurrentExtraScratchPrice());
				}
				else
				{
					localizedString = Localization.GetLocalizedString(204);
				}
			}
			else if (currentExtraScratchPrice > 0)
			{
				localizedString = Localization.GetLocalizedString(207);
				localizedString = GHTool.ReplaceNumberInString(localizedString, GetCurrentExtraScratchPrice());
			}
			else
			{
				localizedString = Localization.GetLocalizedString(205);
			}
		}
		else
		{
			localizedString = Localization.GetLocalizedString(206);
		}
		buyTicketPanelScript.SetDescription(localizedString);
		buyTicketPanelScript.gameObject.SetActive(value: true);
		buyTicketPanelScript.parameter1 = currentBuyTicketTutorialType;
	}

	private void BuyTicketPanelScriptYesHandler(PanelScript iPanelScript)
	{
		buyTicketPanelScript.gameObject.SetActive(value: false);
		StartCoroutine(SetCanShowBuyTicketTutorialToTrueSoon());
		switch ((TutorialType)iPanelScript.parameter1)
		{
		case TutorialType.BuyNewCard:
			NextCardButtonHandler(nextCardButton);
			break;
		case TutorialType.BuyNewScratch:
			BuyScratchButtonHandler(buyScratchButton);
			break;
		}
	}

	private void BuyTicketPanelScriptNoHandler(PanelScript iPanelScript)
	{
		buyTicketPanelScript.gameObject.SetActive(value: false);
		StartCoroutine(SetCanShowBuyTicketTutorialToTrueSoon());
	}

	private IEnumerator SetCanShowBuyTicketTutorialToTrueSoon()
	{
		yield return new WaitForSeconds(2f);
		buyTicketTutorialJustShown = false;
	}

	private TutorialType GetCurrentBuyTicketTutorialType()
	{
		TutorialType result = TutorialType.None;
		int freeScratchesLeft = scratchCards[selectedCard].GetFreeScratchesLeft();
		bool isScratchingOnePad = scratchCards[selectedCard].isScratchingOnePad;
		if (freeScratchesLeft <= 0 && !isScratchingOnePad)
		{
			result = ((currentState == CardState.CardDoneScratching) ? TutorialType.BuyNewCard : TutorialType.BuyNewScratch);
		}
		return result;
	}

	private void FinishedScratchCard(ScratchCardPanelScript iScratchCard)
	{
		currentState = CardState.CardDoneScratching;
		RefreshBuyButtonPrice();
		if (currentScratch >= 3)
		{
			StartCoroutine("ShowNewCardButtonSoon");
		}
		if (currentScratch < 3)
		{
			canBuyMoreScratches = scratchCards[selectedCard].AddScratch();
			currentScratch++;
		}
		else if (canBuyMoreScratches)
		{
			StartCoroutine(MoveScratchButtonInSoon());
			StartCoroutine("TimerBeforeFinishScratch");
		}
		else
		{
			StartCoroutine("StartNextCardButtonTrailSoon");
		}
	}

	private IEnumerator ShowNewCardButtonSoon()
	{
		yield return new WaitForSeconds(3.8f);
		SetNextCardButtonEnabled(iEnable: true);
	}

	private void UpdateLanguage(Language iLanguage)
	{
		buyButtonText.Text = string.Empty;
		newCardText.Text = string.Empty;
		FontModel fontModel = GameModel.instance.fontModel;
		fontModel.SetHUDStageBuyTicketFont(buyButtonText);
		fontModel.SetHUDStageBuyTicketFont(newCardText);
		newCardText.Text = Localization.GetLocalizedString(212);
		RefreshBuyButtonPrice();
	}
}
