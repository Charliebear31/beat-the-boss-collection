using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Narrator : MonoBehaviour
{
	public HUD hud;

	public tk2dSlicedSprite bubbleSprite;

	public tk2dButton bubbleButton;

	public SpriteText bubbleText;

	public GameObject bubbleGO;

	public tk2dSpriteAnimator bossHeadAnimation;

	public GameObject tutorialBlockerPrefab;

	public GameObject tutorialArrowPrefab;

	public float fadeInTime = 0.2f;

	public float fadeOutTime = 0.4f;

	private float normalZ;

	private float inFrontZ;

	private float highlightZ = -24f;

	private float bottomY = -0.83f;

	public float normalY = 3.91f;

	public float narratorX = -0.218f;

	public float maxTimeMessageStay = 5f;

	private NarratorMessageID[] mesagesThatAppearBottomScreen = new NarratorMessageID[5]
	{
		NarratorMessageID.AssembleWeapon0,
		NarratorMessageID.IntroScratchCard,
		NarratorMessageID.IntroMultiplier1,
		NarratorMessageID.IntroMultiplier2,
		NarratorMessageID.IntroRevive
	};

	private List<NarratorMessageID> narratorMessages = new List<NarratorMessageID>();

	private NarratorMessageID currentMessage;

	private Queue<string> textMessages = new Queue<string>();

	private bool isShowingIcon = true;

	private Vector3 iconPosition = Vector3.zero;

	private bool isShowingBubble = true;

	private Vector3 bubblePosition = Vector3.zero;

	private float messageStayTimer;

	private bool closeImmunity;

	private float hideThisHelperTime;

	private float hideThisHelperTimer;

	private bool doHideThis;

	private GameObject highlightedObject;

	private Vector3 highlightedObjectOriginalPos = GHConst.POS_OFF_SCREEN;

	private GameObject tutorialBlocker;

	private GameObject tutorialArrow;

	private bool primeWorkshopTutorial;

	private bool highlightingNewBossIcon;

	private bool highlightingEditWeaponIcon;

	private bool hasPressedResetButton;

	private bool hasPressedOpenButton;

	private bool hasPressedScratchCardButton;

	private bool isDoingScratchTutorial;

	private bool highlightingScratchCardIcon;

	private GameObject[] dropItems;

	public bool hasStartedWorkshopTutorial;

	public bool isDoingWorkshopTutorial;

	private bool alreadyCreatedOneWater;

	private bool hasOpenedMenuMultiplier;

	private bool isDoingMultiplierTutorial;

	private void Start()
	{
		if (hud == null)
		{
			GameObject gameObject = GameObject.Find("HUD");
			if (gameObject != null)
			{
				hud = gameObject.GetComponent<HUD>();
			}
		}
		inFrontZ = -40f;
		normalZ = inFrontZ;
		if (GameModel.screenRatio == ScreenRatio.iPad)
		{
			bottomY = -1.1907f;
			normalY = 0.86f;
			narratorX = -0.495f;
			normalZ = inFrontZ;
		}
		Vector3 position = base.transform.position;
		position.z = -5f;
		base.transform.position = position;
		bubbleButton.ButtonPressedEvent += speechBubbleButtonDelegate;
		bubbleButton.viewCamera = HUD.instance.hudCamera;
		bubblePosition = bubbleGO.transform.localPosition;
		HideThis(0f);
		if (hud != null)
		{
			hud.openMenuButton.ButtonPressedEvent += hudMenuOpenedDelegate;
		}
		PlayerInfo.updateXPDelegate = (PlayerInfo.UpdateXPDelegate)Delegate.Combine(PlayerInfo.updateXPDelegate, new PlayerInfo.UpdateXPDelegate(updateXPDelegate));
		GameModel.changedLanguageDelegate = (GameModel.ChangedLanguageDelegate)Delegate.Combine(GameModel.changedLanguageDelegate, new GameModel.ChangedLanguageDelegate(ChangedLanguageHandler));
		if (!GameModel.instance.isNewGame)
		{
			clearAllMessages();
		}
	}

	private void Update()
	{
		if (isShowingBubble)
		{
			messageStayTimer += Time.deltaTime;
			if (messageStayTimer >= maxTimeMessageStay)
			{
				speechBubbleButtonDelegate(null);
			}
		}
		if (!doHideThis)
		{
			return;
		}
		hideThisHelperTimer += Time.deltaTime;
		if (hideThisHelperTimer > hideThisHelperTime)
		{
			isShowingBubble = false;
			isShowingIcon = false;
			bubbleGO.transform.localPosition = GHConst.POS_OFF_SCREEN;
			if (GameModel.isTestMode)
			{
				Debug.Log("Narrator moved offscreen");
			}
			doHideThis = false;
		}
	}

	private void speechBubbleButtonDelegate(tk2dButton iSender)
	{
		if (!closeImmunity)
		{
			narratorMessages.Remove(currentMessage);
			messageStayTimer = 0f;
			if (currentMessage != NarratorMessageID.None)
			{
				GameModel.instance.narratorModel.GetNarratorMessageInfo(currentMessage).increaseTimesSeen();
			}
			if (narratorMessages.Count > 0)
			{
				setTextToNextMessage();
			}
			else
			{
				HideThis(fadeOutTime);
			}
		}
	}

	private void hudMenuOpenedDelegate(tk2dButton iSender)
	{
		if (currentMessage != NarratorMessageID.None)
		{
			NarratorMessageInfo narratorMessageInfo = GameModel.instance.narratorModel.GetNarratorMessageInfo(currentMessage);
			if (narratorMessageInfo != null && narratorMessageInfo.narratorMessageType == NarratorMessageType.Hint)
			{
				speechBubbleButtonDelegate(null);
			}
		}
	}

	private void ChangedLanguageHandler(Language iLanguage)
	{
		SetFont();
	}

	public void PlayWeaponCollectedMessage(WeaponID weaponID)
	{
		NarratorMessageID narratorMessageID = NarratorMessageID.NotificationWeaponCollected;
		switch (UnityEngine.Random.Range(0, 3))
		{
		case 1:
			narratorMessageID = NarratorMessageID.NotificationWeaponCollected1;
			break;
		case 2:
			narratorMessageID = NarratorMessageID.NotificationWeaponCollected2;
			break;
		}
		NarratorMessageInfo narratorMessageInfo = GameModel.instance.narratorModel.GetNarratorMessageInfo(narratorMessageID);
		if (narratorMessageInfo == null)
		{
			Debug.LogWarning("Null info : " + narratorMessageID);
		}
		else if (messageAlreadyInQueue(narratorMessageID))
		{
			Debug.Log(string.Concat("Message: ", narratorMessageID, " already queueing"));
		}
		else if (narratorMessageInfo.canShow())
		{
			if (narratorMessageInfo.GetMessage() == null)
			{
				Debug.LogWarning("Null message: " + narratorMessageID);
				return;
			}
			if (narratorMessageInfo.GetMessage() == string.Empty || narratorMessageInfo.GetMessage().Trim() == string.Empty)
			{
				Debug.LogWarning("Empty message: " + narratorMessageID);
				return;
			}
			string text = narratorMessageInfo.GetMessage() + GameModel.instance.GetWeaponInfo(weaponID).GetWeaponName();
			AddMessageToQueue(narratorMessageID);
		}
		else
		{
			Debug.Log("Player has already seen: " + narratorMessageID);
		}
	}

	public void PlayMessage(NarratorMessageID messageID)
	{
		if (messageID == NarratorMessageID.None)
		{
			return;
		}
		NarratorMessageInfo narratorMessageInfo = GameModel.instance.narratorModel.GetNarratorMessageInfo(messageID);
		if (narratorMessageInfo == null)
		{
			Debug.LogWarning("Null info : " + messageID);
		}
		else if (messageAlreadyInQueue(messageID))
		{
			if (GameModel.isTestMode)
			{
				Debug.Log(string.Concat("Message: ", messageID, " already queueing"));
			}
		}
		else if (narratorMessageInfo.canShow())
		{
			if (narratorMessageInfo.GetMessage() == null)
			{
				Debug.LogError("Null message: " + messageID);
			}
			else if (narratorMessageInfo.GetMessage() == string.Empty || narratorMessageInfo.GetMessage().Trim() == string.Empty)
			{
				Debug.LogError("Empty message: " + messageID);
			}
			else
			{
				AddMessageToQueue(messageID);
			}
		}
	}

	public void PlayMessage(string text)
	{
		textMessages.Enqueue(text);
		AddMessageToQueue(NarratorMessageID.TextMessage);
	}

	public void RemoveMessage(NarratorMessageID messageID)
	{
		if (currentMessage == messageID)
		{
			speechBubbleButtonDelegate(null);
			return;
		}
		int num = -1;
		foreach (NarratorMessageID narratorMessage in narratorMessages)
		{
			if (narratorMessage == messageID)
			{
				num = narratorMessages.IndexOf(narratorMessage);
				break;
			}
		}
		if (num >= 0)
		{
			narratorMessages.RemoveAt(num);
		}
	}

	private bool messageAlreadyInQueue(NarratorMessageID messageId)
	{
		foreach (NarratorMessageID narratorMessage in narratorMessages)
		{
			if (narratorMessage != NarratorMessageID.None && narratorMessage == messageId)
			{
				return true;
			}
		}
		return false;
	}

	private void AddMessageToQueue(NarratorMessageID messageID)
	{
		bool flag = narratorMessages.Count <= 0 || !isShowingBubble;
		narratorMessages.Add(messageID);
		showSpeechBubble();
		if (flag)
		{
			setTextToNextMessage();
		}
	}

	private void setTextToNextMessage()
	{
		messageStayTimer = 0f;
		if (narratorMessages.Count <= 0)
		{
			Debug.LogError("Problem with narrator message queue");
			return;
		}
		if (narratorMessages[0] != NarratorMessageID.None)
		{
			NarratorMessageInfo narratorMessageInfo = GameModel.instance.narratorModel.GetNarratorMessageInfo(narratorMessages[0]);
			if (narratorMessageInfo != null)
			{
				if (narratorMessageInfo.narratorMessageID == NarratorMessageID.NotificationWeaponCollected || narratorMessageInfo.narratorMessageID == NarratorMessageID.NotificationWeaponCollected1 || narratorMessageInfo.narratorMessageID == NarratorMessageID.NotificationWeaponCollected2)
				{
					messageStayTimer = maxTimeMessageStay / 2f;
				}
				if (narratorMessageInfo.narratorMessageType == NarratorMessageType.Tutorial)
				{
					Vector3 position = base.transform.position;
					position.z = inFrontZ;
					base.transform.position = position;
				}
				else
				{
					Vector3 position2 = base.transform.position;
					position2.z = normalZ;
					base.transform.position = position2;
				}
				if (doesMessageAppearAtBottomOfScreen(narratorMessageInfo.narratorMessageID))
				{
					Vector3 localPosition = base.transform.localPosition;
					localPosition.y = bottomY;
					localPosition.x = narratorX;
					base.transform.localPosition = localPosition;
				}
				else if (base.transform.localPosition.y != normalY)
				{
					Vector3 localPosition2 = base.transform.localPosition;
					localPosition2.y = normalY;
					localPosition2.x = narratorX;
					base.transform.localPosition = localPosition2;
				}
			}
		}
		currentMessage = narratorMessages[0];
		string text = GameModel.instance.narratorModel.GetNarratorMessageInfo(narratorMessages[0]).GetMessage();
		if (narratorMessages[0] == NarratorMessageID.IntroMultiplier2)
		{
			string text2 = text;
			text = text2 + " " + GameModel.instance.playerModel.playerInfo.GetMultiplierAsInt() + "%.";
		}
		else if (narratorMessages[0] == NarratorMessageID.TextMessage)
		{
			text = ((textMessages.Count <= 0) ? string.Empty : textMessages.Dequeue());
		}
		StartCoroutine(SetTextsEnum(text));
	}

	private IEnumerator SetTextsEnum(string iString)
	{
		if (iString == null || !(iString != string.Empty))
		{
			yield break;
		}
		bubbleText.Text = string.Empty;
		int currentIndex = 0;
		bool doneDisplaying = false;
		bool hasDoneLineBreak = false;
		float maxCharacters = 38f;
		bubbleText.maxWidth = 1.8f;
		if (bossHeadAnimation != null)
		{
			bossHeadAnimation.Play("Talk");
		}
		bubbleText.Color = Color.white;
		while (!doneDisplaying)
		{
			bubbleText.Text = GHConst.COLOR_HEX_BROWN + iString.Substring(0, currentIndex);
			if (currentIndex == iString.Length)
			{
				doneDisplaying = true;
			}
			if (!doneDisplaying && iString.ToCharArray()[currentIndex] == '[')
			{
				int num = currentIndex;
				bool flag = false;
				while (currentIndex < iString.Length)
				{
					currentIndex++;
					if (iString.ToCharArray()[currentIndex] == ']')
					{
						flag = true;
						break;
					}
				}
				if (!flag)
				{
					currentIndex = num;
				}
			}
			currentIndex++;
			yield return new WaitForSeconds(0.015f);
		}
		bubbleText.Color = Color.white;
		if (bossHeadAnimation != null)
		{
			yield return new WaitForSeconds(0.5f);
			bossHeadAnimation.Play("Silence");
		}
	}

	private bool doesMessageAppearAtBottomOfScreen(NarratorMessageID messageID)
	{
		NarratorMessageID[] array = mesagesThatAppearBottomScreen;
		foreach (NarratorMessageID narratorMessageID in array)
		{
			if (narratorMessageID == messageID)
			{
				return true;
			}
		}
		return false;
	}

	private void showIcon()
	{
		if (!isShowingIcon)
		{
			if (GameModel.canDoFading)
			{
				StartCoroutine(showIconHelper(fadeInTime));
			}
			else
			{
				isShowingIcon = true;
			}
		}
	}

	private IEnumerator showIconHelper(float time)
	{
		yield return new WaitForSeconds(time);
		isShowingIcon = true;
	}

	private void showSpeechBubble()
	{
		if (isShowingBubble)
		{
			return;
		}
		if (!isShowingIcon)
		{
			showIcon();
		}
		bubbleGO.transform.localPosition = bubblePosition;
		if (GameModel.canDoFading)
		{
			tk2dBaseSprite[] componentsInChildren = bubbleGO.GetComponentsInChildren<tk2dBaseSprite>();
			tk2dBaseSprite[] array = componentsInChildren;
			foreach (tk2dBaseSprite tk2dBaseSprite2 in array)
			{
				GHTool.FadeTo(tk2dBaseSprite2.gameObject, 1f, fadeInTime);
			}
			GHTool.FadeText(bubbleText, 1f, fadeInTime);
			doHideThis = false;
			StartCoroutine(showBubbleHelper(fadeInTime));
		}
		else
		{
			isShowingBubble = true;
			bubbleSprite.color = Color.white;
			bubbleText.Color = Color.white;
		}
	}

	private IEnumerator showBubbleHelper(float time)
	{
		yield return new WaitForSeconds(time);
		isShowingBubble = true;
	}

	private void HideThis(float time)
	{
		if (GameModel.canDoFading)
		{
			tk2dBaseSprite[] componentsInChildren = bubbleGO.GetComponentsInChildren<tk2dBaseSprite>();
			tk2dBaseSprite[] array = componentsInChildren;
			foreach (tk2dBaseSprite tk2dBaseSprite2 in array)
			{
				GHTool.FadeTo(tk2dBaseSprite2.gameObject, 0f, time);
			}
			GHTool.FadeText(bubbleText, 0f, time);
			hideThisHelperTime = time;
			hideThisHelperTimer = 0f;
			doHideThis = true;
		}
		else
		{
			bubbleGO.transform.localPosition = GHConst.POS_OFF_SCREEN;
			isShowingBubble = false;
			isShowingIcon = false;
		}
	}

	private void HighlightObject(GameObject objectToHighlight)
	{
		HighlightObject(objectToHighlight, blockBackground: true, useArrow: true);
	}

	private void HighlightObject(GameObject objectToHighlight, bool blockBackground, bool useArrow)
	{
		HighlightObject(objectToHighlight, blockBackground, useArrow, dontChangeZ: false, Vector3.zero);
	}

	private void HighlightObject(GameObject objectToHighlight, bool blockBackground, bool useArrow, bool dontChangeZ, Vector3 additionalArrowOffset)
	{
		if (objectToHighlight == null)
		{
			Debug.LogWarning("tryign to highlight null object");
			return;
		}
		if (highlightedObject != null)
		{
			highlightedObject.transform.localPosition = highlightedObjectOriginalPos;
		}
		highlightedObject = objectToHighlight;
		highlightedObjectOriginalPos = highlightedObject.transform.localPosition;
		Vector3 position = highlightedObject.transform.position;
		if (!dontChangeZ)
		{
			position.z = highlightZ;
		}
		highlightedObject.transform.position = position;
		if (blockBackground)
		{
			if (tutorialBlocker == null && tutorialBlockerPrefab != null)
			{
				Vector3 position2 = Vector3.forward * (highlightZ + 0.5f) + Vector3.up * 3.25f;
				if (GameModel.screenRatio == ScreenRatio.iPad)
				{
					position2 = Vector3.forward * (highlightZ + 0.4f) + Vector3.up * 3.1f;
				}
				tutorialBlocker = UnityEngine.Object.Instantiate(tutorialBlockerPrefab, position2, Quaternion.identity);
			}
		}
		else if (tutorialBlocker != null)
		{
			UnityEngine.Object.Destroy(tutorialBlocker);
		}
		if (useArrow)
		{
			StartCoroutine(UseArrowSoon(additionalArrowOffset));
		}
		else if (tutorialArrow != null)
		{
			UnityEngine.Object.Destroy(tutorialArrow);
		}
	}

	private IEnumerator UseArrowSoon(Vector3 additionalArrowOffset)
	{
		UseArrowNow(additionalArrowOffset);
		yield return new WaitForSeconds(0.2f);
		UseArrowNow(additionalArrowOffset);
	}

	private void UseArrowNow(Vector3 additionalArrowOffset)
	{
		if (highlightedObject != null)
		{
			float num = 0.07f;
			float num2 = 0.05f;
			Quaternion quaternion = Quaternion.LookRotation(highlightedObject.transform.position, new Vector3(0f, 0f, -1f));
			quaternion.x = 0f;
			quaternion.y = 0f;
			Vector3 position = highlightedObject.transform.position + quaternion * (Vector3.down * num + Vector3.left * num2) + additionalArrowOffset;
			position.z = highlightZ - 0.1f;
			if (tutorialArrow == null && tutorialArrowPrefab != null)
			{
				tutorialArrow = UnityEngine.Object.Instantiate(tutorialArrowPrefab, position, quaternion);
				return;
			}
			tutorialArrow.transform.position = position;
			tutorialArrow.transform.rotation = quaternion;
		}
	}

	private void unhighlightAll()
	{
		if (highlightedObject != null)
		{
			highlightedObject.transform.localPosition = highlightedObjectOriginalPos;
			highlightedObject = null;
		}
		UnityEngine.Object.Destroy(tutorialBlocker);
		UnityEngine.Object.Destroy(tutorialArrow);
	}

	private void clearAllMessages()
	{
		narratorMessages.Clear();
		speechBubbleButtonDelegate(null);
	}

	private void updateXPDelegate(float iXP, string OldRank, bool iHasLeveledUp, bool iHasNewRank)
	{
		PlayerInfo playerInfo = GameModel.instance.playerModel.playerInfo;
		if (playerInfo == null)
		{
			return;
		}
		if (GameModel.canDoFading)
		{
			if (playerInfo.GetLevel() >= GHConst.LEVEL_TO_UNLOCK_UNIQUE_WEAPONS && !hasStartedWorkshopTutorial)
			{
				if (!primeWorkshopTutorial)
				{
					primeWorkshopTutorial = true;
				}
				else if (!iHasLeveledUp)
				{
					DoWorkshopTutorial(waitTillNextDeath: false);
				}
			}
		}
		else if (playerInfo.GetLevel() >= GHConst.LEVEL_TO_UNLOCK_UNIQUE_WEAPONS && !hasStartedWorkshopTutorial)
		{
			if (playerInfo.GetLevel() >= GHConst.LEVEL_TO_UNLOCK_UNIQUE_WEAPONS + 1)
			{
			}
			DoWorkshopTutorial(iHasLeveledUp);
		}
		if (iHasLeveledUp)
		{
			if (playerInfo.GetLevel() == GHConst.LEVEL_TO_BE_SHOWN_MULTIPLIER)
			{
				DoMultiplierTutorialSequence();
			}
			if (playerInfo.GetLevel() == GHConst.LEVEL_TO_UNLOCK_SCRATCH_CARD && AdsModel.instance.HasFreeScratchCard())
			{
				DoScratchCardTutorial();
			}
		}
	}

	public void DoIntroTutorialSequence()
	{
		StartCoroutine(introTutorialSequenceHelper());
	}

	public void DoReviveTutorial()
	{
		if (GameModel.instance.narratorModel.GetNarratorMessageInfo(NarratorMessageID.IntroRevive).canShow())
		{
			StartCoroutine(introReviveHelper());
		}
	}

	public void DoMultiplierTutorialSequence()
	{
		StartCoroutine(introMultiplierSequenceHelper());
	}

	public void HighlightNewBossIcon()
	{
		if (!isDoingMultiplierTutorial)
		{
			if (highlightingEditWeaponIcon)
			{
				UnHighlightWeaponCustomizationIcon();
			}
			if (highlightingScratchCardIcon)
			{
				UnHighlightScratchCardIcon();
			}
			GameObject gameObject = GameObject.Find("BossMenuItemNew(Clone)");
			HighlightObject(gameObject, blockBackground: false, useArrow: true, dontChangeZ: true, Vector3.down * 0.22f);
			highlightingNewBossIcon = true;
			StartCoroutine(CheckNewBossHighlightPosition(gameObject));
		}
	}

	private IEnumerator CheckNewBossHighlightPosition(GameObject icon)
	{
		yield return new WaitForSeconds(0.25f);
		if (highlightingNewBossIcon && !isDoingMultiplierTutorial)
		{
			HighlightObject(icon, blockBackground: false, useArrow: true, dontChangeZ: true, Vector3.down * 0.22f);
		}
	}

	public void UnHighlightNewBossIcon()
	{
		if (highlightingNewBossIcon)
		{
			unhighlightAll();
			highlightingNewBossIcon = false;
		}
	}

	public void CheckAndHighlightWeaponCustomizationIcon()
	{
		if (!isDoingMultiplierTutorial && GameModel.instance.weaponModel.allWeaponInfo.ContainsKey(PlayScene.instance.GetCurrentWeaponID()) && GameModel.instance.playerModel.playerInfo.GetLevel() >= GHConst.LEVEL_TO_SHOW_CUSTOMIZATION_TUTORIAL && GameModel.instance.weaponModel.allWeaponInfo[PlayScene.instance.GetCurrentWeaponID()].isCustomizable && !GameModel.instance.playerModel.playerInfo.hasEditedWeapon)
		{
			highlightingEditWeaponIcon = true;
			if (highlightingNewBossIcon)
			{
				UnHighlightNewBossIcon();
			}
			if (highlightingScratchCardIcon)
			{
				UnHighlightScratchCardIcon();
			}
			HighlightObject(HUD.instance.openWeaponCustomizationMenuButton.gameObject, blockBackground: false, useArrow: true, dontChangeZ: true, Vector3.down * 0.07f);
			StartCoroutine(CheckWeaponCustomizationHighlightPosition(HUD.instance.openWeaponCustomizationMenuButton.gameObject));
		}
	}

	public void UnHighlightWeaponCustomizationIcon()
	{
		if (highlightingEditWeaponIcon)
		{
			unhighlightAll();
			highlightingEditWeaponIcon = false;
		}
	}

	private IEnumerator CheckWeaponCustomizationHighlightPosition(GameObject icon)
	{
		yield return new WaitForSeconds(0.25f);
		if (highlightingEditWeaponIcon && !isDoingMultiplierTutorial)
		{
			HighlightObject(icon, blockBackground: false, useArrow: true, dontChangeZ: true, Vector3.down * 0.07f);
		}
	}

	public void DoWorkshopTutorial(bool waitTillNextDeath)
	{
		if (GameModel.canDoFading)
		{
			if (!hasStartedWorkshopTutorial && !isDoingWorkshopTutorial && GameModel.instance.narratorModel.GetNarratorMessageInfo(NarratorMessageID.PartsPickUp).canShow() && !GameModel.instance.weaponModel.DoesPlayerOwnUniqueWeapon())
			{
				StartCoroutine(introWorkshopHelper(waitTillNextDeath));
			}
		}
		else if (!hasStartedWorkshopTutorial && !isDoingWorkshopTutorial && GameModel.instance.narratorModel.GetNarratorMessageInfo(NarratorMessageID.PartsPickUp).canShow() && !GameModel.instance.weaponModel.DoesPlayerOwnUniqueWeapon())
		{
			StartCoroutine(introWorkshopHelper(waitTillNextDeath));
		}
	}

	private IEnumerator introTutorialSequenceHelper()
	{
		yield return new WaitForSeconds(0.5f);
		HUD.instance.openMenuButton.ButtonPressedEvent += introTutorialHudOpenButtonDelegate;
		PlayMessage(NarratorMessageID.IntroDrag);
		closeImmunity = true;
		BossScript theBoss = PlayScene.instance.GetBoss();
		while (!(theBoss == null) && !theBoss.IsBeingDragged() && !hasPressedOpenButton)
		{
			yield return null;
		}
		closeImmunity = false;
		RemoveMessage(NarratorMessageID.IntroDrag);
		HUD.instance.ShowMainMenuButton();
		for (int i = 0; i < 25; i++)
		{
			if (hasPressedOpenButton)
			{
				break;
			}
			yield return new WaitForSeconds(0.1f);
		}
		if (HUD.instance != null)
		{
			HighlightObject(hud.openMenuButton.gameObject, blockBackground: false, useArrow: true);
		}
		closeImmunity = true;
		PlayMessage(NarratorMessageID.IntroChooseThumbtack);
		while (!hasPressedOpenButton)
		{
			yield return null;
		}
		GameObject weaponlist = GameObject.Find("1WeaponListOffice");
		weaponlist.GetComponent<UIScrollList>().touchScroll = false;
		GameObject weaponcontainer = weaponlist.transform.Find("Mover").Find("WeaponContainer0").gameObject;
		tk2dSprite[] weaponIcons = weaponcontainer.GetComponentsInChildren<tk2dSprite>();
		GameObject menuItem = null;
		tk2dSprite[] array = weaponIcons;
		foreach (tk2dSprite tk2dSprite2 in array)
		{
			if (tk2dSprite2.spriteId == tk2dSprite2.GetSpriteIdByName("iconWeaponHandSlap"))
			{
				tk2dSprite2.color = Color.grey + Color.white * 0.2f;
				menuItem = tk2dSprite2.transform.parent.gameObject;
				break;
			}
		}
		if (menuItem == null)
		{
			Debug.LogError("Can't find COFFEE in menu");
			menuItem = weaponcontainer;
		}
		yield return new WaitForSeconds(0.1f);
		HighlightObject(menuItem, blockBackground: true, useArrow: true);
		do
		{
			yield return null;
		}
		while (PlayScene.instance.GetCurrentWeaponID() != WeaponID.HandSlap);
		HUD.instance.CloseMainMenu();
		weaponlist.GetComponent<UIScrollList>().touchScroll = true;
		unhighlightAll();
		closeImmunity = false;
		RemoveMessage(NarratorMessageID.IntroChooseThumbtack);
		RemoveMessage(NarratorMessageID.IntroAimWeapon);
		yield return new WaitForSeconds(12.5f);
		PlayMessage(NarratorMessageID.IntroBuyWeapon);
		Debug.Log("Intro tutorial helper complete");
	}

	private void introTutorialResetButtonDelegate(tk2dButton iSender)
	{
		hasPressedResetButton = true;
	}

	private void introTutorialHudOpenButtonDelegate(tk2dButton iSender)
	{
		unhighlightAll();
		hasPressedOpenButton = true;
		RemoveMessage(NarratorMessageID.IntroBuyWeapon);
	}

	private void DoScratchCardTutorial()
	{
		StartCoroutine(introScratchCardHelper());
	}

	private IEnumerator introScratchCardHelper()
	{
		clearAllMessages();
		PlayMessage(NarratorMessageID.IntroScratchCard);
		closeImmunity = true;
		tk2dButton scratchCardButton = HUD.instance.mainMenu.scratchCardButton;
		scratchCardButton.ButtonPressedEvent += ScratchCardButtonHelper;
		isDoingScratchTutorial = true;
		while (!hasPressedScratchCardButton)
		{
			yield return null;
		}
		scratchCardButton.ButtonPressedEvent -= ScratchCardButtonHelper;
		closeImmunity = false;
		RemoveMessage(NarratorMessageID.IntroScratchCard);
		isDoingScratchTutorial = false;
		unhighlightAll();
	}

	private void ScratchCardButtonHelper(tk2dButton scratchButton)
	{
		hasPressedScratchCardButton = true;
	}

	public void CheckAndHighlightScratchCardIcon()
	{
		if (!isDoingMultiplierTutorial && isDoingScratchTutorial)
		{
			highlightingScratchCardIcon = true;
			if (highlightingNewBossIcon)
			{
				UnHighlightNewBossIcon();
			}
			if (highlightingEditWeaponIcon)
			{
				UnHighlightWeaponCustomizationIcon();
			}
			HighlightObject(HUD.instance.mainMenu.scratchCardButton.gameObject, blockBackground: false, useArrow: true, dontChangeZ: true, Vector3.down * 0.07f);
			StartCoroutine(CheckScratchCardHighlightPosition(HUD.instance.mainMenu.scratchCardButton.gameObject));
		}
	}

	private IEnumerator CheckScratchCardHighlightPosition(GameObject icon)
	{
		yield return new WaitForSeconds(0.25f);
		if (highlightingScratchCardIcon && !isDoingMultiplierTutorial)
		{
			HighlightObject(icon, blockBackground: false, useArrow: true, dontChangeZ: true, Vector3.down * 0.07f);
		}
	}

	public void UnHighlightScratchCardIcon()
	{
		if (highlightingScratchCardIcon)
		{
			unhighlightAll();
			highlightingScratchCardIcon = false;
		}
	}

	private IEnumerator introReviveHelper()
	{
		PlayMessage(NarratorMessageID.IntroRevive);
		closeImmunity = false;
		while (currentMessage != NarratorMessageID.IntroRevive)
		{
			speechBubbleButtonDelegate(null);
		}
		closeImmunity = true;
		yield return new WaitForSeconds(0.2f);
		GameObject reviveButton = GameObject.Find("HeartMenuButton");
		HighlightObject(reviveButton, blockBackground: false, useArrow: true, dontChangeZ: true, Vector3.zero);
		while (PlayScene.instance.GetCurrentBoss().IsBossDead())
		{
			yield return new WaitForSeconds(0.5f);
		}
		unhighlightAll();
		closeImmunity = false;
		RemoveMessage(NarratorMessageID.IntroRevive);
	}

	private IEnumerator introWorkshopHelper(bool waitForNextDeath)
	{
		if (!hasStartedWorkshopTutorial)
		{
			hasStartedWorkshopTutorial = true;
			Debug.Log("Has started workshop tutorial is true: " + hasStartedWorkshopTutorial);
			yield return new WaitForSeconds(0.2f);
			if (waitForNextDeath)
			{
				while (PlayScene.instance.GetCurrentBoss().IsBossDead())
				{
					yield return null;
				}
				while (!PlayScene.instance.GetCurrentBoss().IsBossDead())
				{
					yield return null;
				}
				Debug.Log("Workshop tutorial reached adequate number of deaths to continue.");
			}
			yield return new WaitForSeconds(0.1f);
			if (!isDoingWorkshopTutorial)
			{
				isDoingWorkshopTutorial = true;
				Debug.Log("Is doing workshop tutorial is true: " + isDoingWorkshopTutorial);
				clearAllMessages();
				yield return new WaitForSeconds(0.1f);
				PlayMessage(NarratorMessageID.PartsPickUp);
				GameModel.instance.narratorModel.GetNarratorMessageInfo(NarratorMessageID.PartsPickUp).SetTimesHasShownBySaveFile(0);
				closeImmunity = true;
				Debug.Log("Cleared messages, playing PartsPickUp, decrease times seen, close immunity true");
				dropItems = new GameObject[1];
				GameObject dropItemPrefab = PlayScene.instance.gameDropItemPrefab;
				WeaponInfo knifeInfo = GameModel.instance.weaponModel.GetWeaponInfo(WeaponID.BowAndArrow);
				for (int i = 0; i < 1; i++)
				{
					if (!alreadyCreatedOneWater)
					{
						alreadyCreatedOneWater = true;
						Vector3 position = PlayScene.instance.GetBossHeadTransform().position + Quaternion.AngleAxis((i - 1) * 25, Vector3.forward) * (Vector3.up * 0.4f);
						dropItems[i] = UnityEngine.Object.Instantiate(dropItemPrefab, position, Quaternion.identity);
						StageDropItemWeaponPartScript component = dropItems[i].GetComponent<StageDropItemWeaponPartScript>();
						component.SetContents(knifeInfo.GetWeaponParts()[i]);
						component.spawnItemDelegate = (StageDropItemWeaponPartScript.SpawnItemDelegate)Delegate.Combine(component.spawnItemDelegate, new StageDropItemWeaponPartScript.SpawnItemDelegate(SpawnItemsDelegateHandler));
						dropItems[i].GetComponent<AutoDestroyObject>().enabled = false;
						PlayScene.instance.AddDropItemToArray(component);
					}
				}
				while (dropItems[0] != null)
				{
					yield return new WaitForSeconds(0.5f);
				}
				if (GameModel.instance.GetWeaponPartInfo(knifeInfo.GetWeaponParts()[1]).count < 1)
				{
					GameModel.instance.weaponModel.IncrementWeaponPart(knifeInfo.GetWeaponParts()[1]);
				}
				if (GameModel.instance.GetWeaponPartInfo(knifeInfo.GetWeaponParts()[2]).count < 1)
				{
					GameModel.instance.weaponModel.IncrementWeaponPart(knifeInfo.GetWeaponParts()[2]);
				}
				GameModel.instance.SaveGame();
				GameModel.instance.narratorModel.GetNarratorMessageInfo(NarratorMessageID.PartsPickUp).increaseTimesSeen();
				Debug.Log("Playing AssembleWeapon0 and attempting to remove PartsPickUp");
				PlayMessage(NarratorMessageID.AssembleWeapon0);
				closeImmunity = false;
				RemoveMessage(NarratorMessageID.PartsPickUp);
				closeImmunity = true;
				Debug.Log("Should now be playing AssembleWeapon0");
				GameObject workshopGO2 = null;
				do
				{
					workshopGO2 = GameObject.Find("UniqueWeaponPanel");
					yield return new WaitForSeconds(0.5f);
				}
				while (workshopGO2 == null);
				Debug.Log("Found weapon assemble panel");
				UniqueWeaponPanel panelScript = workshopGO2.GetComponent<UniqueWeaponPanel>();
				tk2dButton[] reqPartButton = panelScript.reqPartButton;
				foreach (tk2dButton tk2dButton2 in reqPartButton)
				{
					tk2dButton2.enabled = false;
				}
				panelScript.speedUpButton.enabled = false;
				panelScript.closeButton.gameObject.SetActive(value: false);
				panelScript.assembleButton.enabled = false;
				while (!panelScript.isShowing)
				{
					yield return new WaitForSeconds(0.5f);
				}
				if (panelScript.weaponID != WeaponID.BowAndArrow)
				{
					Debug.LogWarning("User didn't select Bow And Arrow, get out of this tutorial");
					closeImmunity = false;
					RemoveMessage(NarratorMessageID.AssembleWeapon0);
					tk2dButton[] reqPartButton2 = panelScript.reqPartButton;
					foreach (tk2dButton tk2dButton3 in reqPartButton2)
					{
						tk2dButton3.enabled = true;
					}
					panelScript.speedUpButton.enabled = true;
					panelScript.closeButton.gameObject.SetActive(value: true);
					panelScript.assembleButton.enabled = true;
					yield break;
				}
				yield return new WaitForSeconds(0.11f);
				HighlightObject(workshopGO2, blockBackground: true, useArrow: false);
				panelScript.assembleButton.enabled = true;
				clearAllMessages();
				PlayMessage(NarratorMessageID.AssembleWeapon1);
				closeImmunity = false;
				RemoveMessage(NarratorMessageID.AssembleWeapon0);
				closeImmunity = true;
				GameModel.instance.AddCoins(knifeInfo.costCoin, IncomeType.None);
				while (GameModel.instance.weaponModel.allWeaponInfo[WeaponID.BowAndArrow].weaponLevel != WeaponLevel.Assembling)
				{
					yield return new WaitForSeconds(0.1f);
				}
				PlayMessage(NarratorMessageID.AssembleWeapon2);
				closeImmunity = false;
				RemoveMessage(NarratorMessageID.AssembleWeapon1);
				closeImmunity = true;
				panelScript.speedUpButton.gameObject.SetActive(value: false);
				while (GameModel.instance.weaponModel.allWeaponInfo[WeaponID.BowAndArrow].weaponLevel == WeaponLevel.Assembling)
				{
					yield return new WaitForSeconds(0.1f);
				}
				closeImmunity = false;
				RemoveMessage(NarratorMessageID.AssembleWeapon1);
				unhighlightAll();
				tk2dButton[] reqPartButton3 = panelScript.reqPartButton;
				foreach (tk2dButton tk2dButton4 in reqPartButton3)
				{
					tk2dButton4.enabled = true;
				}
				panelScript.closeButton.gameObject.SetActive(value: true);
				panelScript.speedUpButton.gameObject.SetActive(value: true);
				panelScript.speedUpButton.enabled = true;
				PlayScene.instance.SelectWeapon(WeaponID.BowAndArrow);
				HUD.instance.CloseMainMenu();
			}
			else
			{
				Debug.Log("trying to do workshop when already doing");
				yield return null;
			}
		}
		else
		{
			Debug.Log("trying to do workshop when already started");
			yield return null;
		}
	}

	private void SpawnItemsDelegateHandler(GameObject original, GameObject spawner)
	{
		try
		{
			for (int i = 0; i < 1; i++)
			{
				if (dropItems[i] == original)
				{
					dropItems[i] = spawner;
					break;
				}
			}
		}
		catch
		{
			Debug.LogWarning("Workshop tutorial error");
		}
	}

	private IEnumerator introMultiplierSequenceHelper()
	{
		yield return new WaitForSeconds(1.1f);
		HUD theHUD = HUD.instance;
		if (!HUD.isMainMenuOpen)
		{
			theHUD.openMenuButton.ButtonPressedEvent += introMultiplierOpenButtonDelegate;
			while (!hasOpenedMenuMultiplier)
			{
				yield return null;
			}
			theHUD.openMenuButton.ButtonPressedEvent -= introMultiplierOpenButtonDelegate;
		}
		yield return new WaitForSeconds(0.15f);
		isDoingMultiplierTutorial = true;
		HighlightObject(theHUD.multiplierBar, blockBackground: false, useArrow: true, dontChangeZ: true, Vector3.down * 0.075f);
		PlayMessage(NarratorMessageID.IntroMultiplier1);
		PlayMessage(NarratorMessageID.IntroMultiplier2);
		while (HUD.isMainMenuOpen)
		{
			yield return new WaitForSeconds(0.25f);
		}
		unhighlightAll();
		isDoingMultiplierTutorial = false;
	}

	private void introMultiplierOpenButtonDelegate(tk2dButton iSender)
	{
		hasOpenedMenuMultiplier = true;
	}

	private void SetFont()
	{
		FontModel fontModel = GameModel.instance.fontModel;
		fontModel.SetNarratorFont(bubbleText);
	}
}
