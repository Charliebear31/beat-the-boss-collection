using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Narrator : MonoBehaviour
{
	public delegate void UnlockedWorkshopTutorialDelegate();

	public HUD hud;

	public tk2dSlicedSprite bubbleSprite;

	public tk2dButton bubbleButton;

	public SpriteText bubbleText;

	public tk2dSprite iconSprite;

	public tk2dButton iconButton;

	public GameObject bubbleGO;

	public GameObject iconGO;

	public SpriteAnimationScript bossHeadAnimation;

	public GameObject tutorialBlockerPrefab;

	public GameObject tutorialArrowPrefab;

	public float fadeInTime = 0.2f;

	public float fadeOutTime = 0.4f;

	public float normalZ = 1.2f;

	public float inFrontZ;

	public float bottomY = -1.2f;

	public float normalY = 3.91f;

	public float narratorX = -0.218f;

	public float maxTimeMessageStay = 5f;

	public NarratorMessageID[] mesagesThatAppearBottomScreen;

	protected List<NarratorMessage> narratorMessages = new List<NarratorMessage>();

	protected NarratorMessage currentMessage;

	protected bool isShowingIcon = true;

	protected Vector3 iconPosition = Vector3.zero;

	protected bool isShowingBubble = true;

	protected Vector3 bubblePosition = Vector3.zero;

	protected float messageStayTimer;

	protected bool closeImmunity;

	protected float hideThisHelperTime;

	protected float hideThisHelperTimer;

	protected bool doHideThis;

	protected bool hasShownRandomWeaponButtonHint;

	public static UnlockedWorkshopTutorialDelegate unlockedWorkshopTutorialDelegate;

	private bool primeWorkshopTutorial;

	private GameObject highlightedObject;

	private Vector3 highlightedObjectOriginalPos = GHConst.POS_OFF_SCREEN;

	private GameObject tutorialBlocker;

	private GameObject tutorialArrow;

	protected bool hasPressedResetButton;

	protected bool hasPressedOpenButton;

	private bool hasOpenedMenu;

	private bool hasOpenedMap;

	private bool hasClickedStage;

	private bool hasClickedBuildNow;

	private GameObject[] dropItems;

	public bool hasStartedWorkshopTutorial;

	public bool isDoingWorkshopTutorial;

	private bool alreadyCreatedOneWater;

	private bool hasPressedObjectiveButton;

	private bool hasOpenedMenuMultiplier;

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
		inFrontZ = -7f + base.transform.parent.position.z;
		normalZ = inFrontZ;
		if (GameModel.screenRatio == ScreenRatio.iPad)
		{
			bottomY = -1.1907f;
			normalY = 0.86f;
			narratorX = -0.495f;
			normalZ = inFrontZ;
		}
		Vector3 position = base.transform.position;
		position.z = -10f;
		base.transform.position = position;
		bubbleButton.ButtonPressedEvent += speechBubbleButtonDelegate;
		bubbleButton.viewCamera = PlayScene.instance.HUDCamera;
		iconButton.ButtonPressedEvent += iconButtonDelegate;
		iconButton.viewCamera = PlayScene.instance.HUDCamera;
		bubblePosition = bubbleGO.transform.localPosition;
		iconPosition = iconGO.transform.localPosition;
		HideThis(0f);
		if (hud != null)
		{
			hud.openMenuButton.ButtonPressedEvent += hudMenuOpenedDelegate;
		}
		PlayerInfo.updateXPDelegate = (PlayerInfo.UpdateXPDelegate)Delegate.Combine(PlayerInfo.updateXPDelegate, new PlayerInfo.UpdateXPDelegate(updateXPDelegate));
		GameModel.changedLanguageDelegate = (GameModel.ChangedLanguageDelegate)Delegate.Combine(GameModel.changedLanguageDelegate, new GameModel.ChangedLanguageDelegate(ChangedLanguageHandler));
		if (GameModel.instance.playerInfo.level >= GHConst.LEVEL_TO_BE_SHOWN_RANDOM_WEAPON_BUTTON)
		{
			hasShownRandomWeaponButtonHint = true;
		}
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
		if (doHideThis)
		{
			hideThisHelperTimer += Time.deltaTime;
			if (hideThisHelperTimer > hideThisHelperTime)
			{
				isShowingBubble = false;
				isShowingIcon = false;
				bubbleGO.transform.localPosition = GHConst.POS_OFF_SCREEN;
				iconGO.transform.localPosition = GHConst.POS_OFF_SCREEN;
				Debug.Log("Narrator moved offscreen");
				doHideThis = false;
			}
		}
	}

	protected void speechBubbleButtonDelegate(tk2dButton iSender)
	{
		if (!closeImmunity)
		{
			narratorMessages.Remove(currentMessage);
			messageStayTimer = 0f;
			if (currentMessage.messageID != NarratorMessageID.None)
			{
				GameModel.instance.GetNarratorMessageInfo(currentMessage.messageID).increaseTimesSeen();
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

	protected void iconButtonDelegate(tk2dButton iSender)
	{
		showSpeechBubble();
		setTextToNextMessage();
	}

	protected void hudMenuOpenedDelegate(tk2dButton iSender)
	{
		if (currentMessage.messageID != NarratorMessageID.None)
		{
			NarratorMessageInfo narratorMessageInfo = GameModel.instance.GetNarratorMessageInfo(currentMessage.messageID);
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

	public void PlayMessage(string message, bool showAutomatically)
	{
		if (message == string.Empty || message.Trim() == string.Empty)
		{
			Debug.LogWarning("empty message");
		}
		else
		{
			AddMessageToQueue(message, showAutomatically, NarratorMessageID.None);
		}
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
		NarratorMessageInfo narratorMessageInfo = GameModel.instance.GetNarratorMessageInfo(narratorMessageID);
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
			bool showAutomatically = false;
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
			string message = narratorMessageInfo.GetMessage() + GameModel.instance.GetWeaponInfo(weaponID).GetWeaponName();
			AddMessageToQueue(message, showAutomatically, narratorMessageID);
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
		NarratorMessageInfo narratorMessageInfo = GameModel.instance.GetNarratorMessageInfo(messageID);
		if (narratorMessageInfo == null)
		{
			Debug.LogWarning("Null info : " + messageID);
		}
		else if (messageAlreadyInQueue(messageID))
		{
			Debug.Log(string.Concat("Message: ", messageID, " already queueing"));
		}
		else if (narratorMessageInfo.canShow())
		{
			bool showAutomatically = false;
			if (narratorMessageInfo.narratorMessageType == NarratorMessageType.Tutorial || narratorMessageInfo.narratorMessageType == NarratorMessageType.Hint)
			{
				showAutomatically = true;
			}
			if (narratorMessageInfo.GetMessage() == null)
			{
				Debug.LogWarning("Null message: " + messageID);
			}
			else if (narratorMessageInfo.GetMessage() == string.Empty || narratorMessageInfo.GetMessage().Trim() == string.Empty)
			{
				Debug.LogWarning("Empty message: " + messageID);
			}
			else
			{
				AddMessageToQueue(narratorMessageInfo.GetMessage(), showAutomatically, messageID);
			}
		}
	}

	public void RemoveMessage(NarratorMessageID messageID)
	{
		if (currentMessage.messageID == messageID)
		{
			speechBubbleButtonDelegate(null);
			return;
		}
		int num = -1;
		foreach (NarratorMessage narratorMessage in narratorMessages)
		{
			if (narratorMessage.messageID == messageID)
			{
				num = narratorMessages.IndexOf(narratorMessage);
				break;
			}
		}
		if (num >= 0)
		{
			narratorMessages.RemoveAt(num);
			Debug.Log(string.Concat("Removed ", messageID, " from queue"));
		}
		else
		{
			Debug.Log(string.Concat("Couldn't find ", messageID, " in queue"));
		}
	}

	protected bool messageAlreadyInQueue(NarratorMessageID messageId)
	{
		foreach (NarratorMessage narratorMessage in narratorMessages)
		{
			if (narratorMessage.messageID != NarratorMessageID.None && narratorMessage.messageID == messageId)
			{
				return true;
			}
		}
		return false;
	}

	protected void AddMessageToQueue(string message, bool showAutomatically, NarratorMessageID messageID)
	{
		NarratorMessage item = default(NarratorMessage);
		item.message = message;
		item.priority = NarratorMessagePriority.LowPriority;
		item.messageID = messageID;
		bool flag = narratorMessages.Count <= 0 || !isShowingBubble;
		if (showAutomatically)
		{
			item.priority = NarratorMessagePriority.HighPriority;
			if (narratorMessages.Count > 0)
			{
				bool flag2 = false;
				for (int i = 0; i < narratorMessages.Count; i++)
				{
					if (narratorMessages[i].priority != NarratorMessagePriority.HighPriority)
					{
						narratorMessages.Insert(i, item);
						showSpeechBubble();
						flag2 = true;
						break;
					}
				}
				if (!flag2)
				{
					narratorMessages.Add(item);
					showSpeechBubble();
				}
			}
			else
			{
				narratorMessages.Add(item);
				showSpeechBubble();
			}
		}
		else
		{
			narratorMessages.Add(item);
			showSpeechBubble();
		}
		if (flag)
		{
			setTextToNextMessage();
		}
		else if (GameModel.instance.GetNarratorMessageInfo(currentMessage.messageID).narratorMessageType != 0 && GameModel.instance.GetNarratorMessageInfo(currentMessage.messageID).narratorMessageType != NarratorMessageType.Hint)
		{
			speechBubbleButtonDelegate(null);
		}
	}

	protected void setTextToNextMessage()
	{
		messageStayTimer = 0f;
		if (narratorMessages.Count <= 0)
		{
			Debug.LogError("Problem with narrator message queue");
			return;
		}
		if (narratorMessages[0].messageID != NarratorMessageID.None)
		{
			NarratorMessageInfo narratorMessageInfo = GameModel.instance.GetNarratorMessageInfo(narratorMessages[0].messageID);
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
		if (narratorMessages[0].message == string.Empty)
		{
			Debug.LogError("message is empty:" + narratorMessages[0].messageID);
		}
		StartCoroutine(SetTextsEnum(narratorMessages[0].message));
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
			bossHeadAnimation.isAnimating = true;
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
				int orignalCurrentIndex = currentIndex;
				bool foundCLoseBracket = false;
				while (currentIndex < iString.Length)
				{
					currentIndex++;
					if (iString.ToCharArray()[currentIndex] == ']')
					{
						foundCLoseBracket = true;
						break;
					}
				}
				if (!foundCLoseBracket)
				{
					currentIndex = orignalCurrentIndex;
				}
			}
			currentIndex++;
			yield return new WaitForSeconds(0.015f);
		}
		bubbleText.Color = Color.white;
		if (bossHeadAnimation != null)
		{
			yield return new WaitForSeconds(0.5f);
			bossHeadAnimation.isAnimating = false;
		}
	}

	protected bool doesMessageAppearAtBottomOfScreen(NarratorMessageID messageID)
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

	protected void showIcon()
	{
		if (!isShowingIcon)
		{
			iconGO.transform.localPosition = iconPosition;
			if (GameModel.canDoFading)
			{
				GHTool.FadeTo(iconSprite.gameObject, 1f, fadeInTime);
				StartCoroutine(showIconHelper(fadeInTime));
			}
			else
			{
				isShowingIcon = true;
			}
		}
	}

	protected IEnumerator showIconHelper(float time)
	{
		yield return new WaitForSeconds(time);
		isShowingIcon = true;
	}

	protected void showSpeechBubble()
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

	protected IEnumerator showBubbleHelper(float time)
	{
		yield return new WaitForSeconds(time);
		isShowingBubble = true;
	}

	protected void HideThis(float time)
	{
		if (GameModel.canDoFading)
		{
			tk2dBaseSprite[] componentsInChildren = bubbleGO.GetComponentsInChildren<tk2dBaseSprite>();
			tk2dBaseSprite[] array = componentsInChildren;
			foreach (tk2dBaseSprite tk2dBaseSprite2 in array)
			{
				GHTool.FadeTo(tk2dBaseSprite2.gameObject, 0f, time);
			}
			GHTool.FadeTo(iconSprite.gameObject, 0f, time);
			GHTool.FadeText(bubbleText, 0f, time);
			hideThisHelperTime = time;
			hideThisHelperTimer = 0f;
			doHideThis = true;
		}
		else
		{
			bubbleGO.transform.localPosition = GHConst.POS_OFF_SCREEN;
			iconGO.transform.localPosition = GHConst.POS_OFF_SCREEN;
			isShowingBubble = false;
			isShowingIcon = false;
		}
	}

	protected void updateXPDelegate(float iXP, string OldRank, bool iHasLeveledUp, bool iHasNewRank)
	{
		PlayerInfo playerInfo = GameModel.instance.playerInfo;
		if (playerInfo == null)
		{
			return;
		}
		if (GameModel.canDoFading)
		{
			if (playerInfo.level >= GHConst.LEVEL_TO_UNLOCK_WORKSHOP && !hasStartedWorkshopTutorial)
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
		else if (playerInfo.level >= GHConst.LEVEL_TO_UNLOCK_WORKSHOP && !hasStartedWorkshopTutorial)
		{
			if (playerInfo.level >= GHConst.LEVEL_TO_UNLOCK_WORKSHOP + 1)
			{
				playerInfo.workshopUnlocked = true;
			}
			DoWorkshopTutorial(iHasLeveledUp);
		}
		if (!hasShownRandomWeaponButtonHint && GameModel.instance.playerInfo.level >= GHConst.LEVEL_TO_BE_SHOWN_RANDOM_WEAPON_BUTTON)
		{
			DoRandomWeaponButton();
		}
		if (playerInfo.level == GHConst.LEVEL_TO_UNLOCK_CHEST_GAME)
		{
			DoChestGameTutorialSequence();
		}
		if (iHasLeveledUp)
		{
			if (playerInfo.level == GHConst.LEVEL_TO_UNLOCK_MAP)
			{
				DoUnlockPlaygroundTutorialSequence();
			}
			if (playerInfo.level >= GHConst.LEVEL_TO_UNLOCK_OBJECTIVES)
			{
				DoObjectiveTutorial();
			}
			if (playerInfo.level == GHConst.LEVEL_TO_BE_SHOWN_MULTIPLIER)
			{
				DoMultiplierTutorialSequence();
			}
		}
	}

	public void DoIntroTutroialSequence()
	{
		StartCoroutine(introTutorialSequenceHelper());
	}

	public void DoUnlockPlaygroundTutorialSequence()
	{
		if ((GameModel.instance.GetStageInfo(StageID.Playground).stageState == StageState.Constructing) | (GameModel.instance.GetStageInfo(StageID.Playground).stageState == StageState.Unlocked))
		{
			Debug.Log("Player has already unlocked playground, no point in doing it again");
		}
		else if (hud == null)
		{
			Debug.LogWarning("Gamemodel hud reference null, can not do this tutorial without hud reference!");
		}
		else
		{
			StartCoroutine(introUnlockPlaygroundSequenceHelper());
		}
	}

	public void DoMultiplierTutorialSequence()
	{
		if (hud == null)
		{
			Debug.LogWarning("Gamemodel hud reference null, can not do this tutorial without hud reference!");
		}
		else
		{
			StartCoroutine(introMultiplierSequenceHelper());
		}
	}

	public void DoChestGameTutorialSequence()
	{
		if (GameModel.instance.GetNarratorMessageInfo(NarratorMessageID.EnterChestGame).canShow())
		{
			StartCoroutine(intoChestGameSequenceHelper());
		}
	}

	public void DoWorkshopTutorial(bool waitTillNextDeath)
	{
		if (GameModel.canDoFading)
		{
			if (!hasStartedWorkshopTutorial && !isDoingWorkshopTutorial && GameModel.instance.GetNarratorMessageInfo(NarratorMessageID.PartsPickUp).canShow())
			{
				StartCoroutine(introWorkshopHelper(waitTillNextDeath));
			}
		}
		else if (!hasStartedWorkshopTutorial && !isDoingWorkshopTutorial && GameModel.instance.GetNarratorMessageInfo(NarratorMessageID.PartsPickUp).canShow())
		{
			StartCoroutine(introWorkshopHelper(waitTillNextDeath));
		}
	}

	public void DoReviveTutorial()
	{
		if (GameModel.instance.GetNarratorMessageInfo(NarratorMessageID.IntroRevive).canShow())
		{
			StartCoroutine(introReviveHelper());
		}
	}

	public void DoObjectiveTutorial()
	{
		if (GameModel.instance.GetNarratorMessageInfo(NarratorMessageID.IntroObjective).canShow())
		{
			StartCoroutine(introObjectiveHelper());
		}
	}

	protected void HighlightObject(GameObject objectToHighlight)
	{
		HighlightObject(objectToHighlight, blockBackground: true, useArrow: true);
	}

	protected void HighlightObject(GameObject objectToHighlight, bool blockBackground, bool useArrow)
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
		position.z = inFrontZ;
		highlightedObject.transform.position = position;
		if (blockBackground)
		{
			if (tutorialBlocker == null && tutorialBlockerPrefab != null)
			{
				Vector3 position2 = Vector3.forward * (inFrontZ + 0.3f) + Vector3.up * 3.25f;
				if (GameModel.screenRatio == ScreenRatio.iPad)
				{
					position2 = Vector3.forward * (inFrontZ + 0.2f) + Vector3.up * 3.1f;
				}
				tutorialBlocker = UnityEngine.Object.Instantiate(tutorialBlockerPrefab, position2, Quaternion.identity) as GameObject;
			}
		}
		else if (tutorialBlocker != null)
		{
			UnityEngine.Object.Destroy(tutorialBlocker);
		}
		if (useArrow)
		{
			StartCoroutine(UseArrowSoon());
		}
		else if (tutorialArrow != null)
		{
			UnityEngine.Object.Destroy(tutorialArrow);
		}
	}

	protected IEnumerator UseArrowSoon()
	{
		UseArrowNow();
		yield return new WaitForSeconds(0.2f);
		UseArrowNow();
	}

	protected void UseArrowNow()
	{
		if (highlightedObject != null)
		{
			float num = 0.1f;
			Quaternion quaternion = Quaternion.LookRotation(highlightedObject.transform.position, new Vector3(0f, 0f, -1f));
			quaternion.x = 0f;
			quaternion.y = 0f;
			Vector3 position = highlightedObject.transform.position + quaternion * (Vector3.down * num);
			position.z = inFrontZ - 0.1f;
			if (tutorialArrow == null && tutorialArrowPrefab != null)
			{
				tutorialArrow = UnityEngine.Object.Instantiate(tutorialArrowPrefab, position, quaternion) as GameObject;
				return;
			}
			tutorialArrow.transform.position = position;
			tutorialArrow.transform.rotation = quaternion;
		}
	}

	protected void unhighlightAll()
	{
		if (highlightedObject != null)
		{
			highlightedObject.transform.localPosition = highlightedObjectOriginalPos;
			highlightedObject = null;
		}
		UnityEngine.Object.Destroy(tutorialBlocker);
		UnityEngine.Object.Destroy(tutorialArrow);
	}

	protected void clearAllMessages()
	{
		narratorMessages.Clear();
		speechBubbleButtonDelegate(null);
	}

	protected IEnumerator introTutorialSequenceHelper()
	{
		yield return new WaitForSeconds(0.5f);
		hud.openMenuButton.ButtonPressedEvent += introTutorialHudOpenButtonDelegate;
		PlayMessage(NarratorMessageID.IntroDrag);
		closeImmunity = true;
		BossScript theBoss = PlayScene.instance.GetBoss();
		while (!(theBoss == null) && !theBoss.IsBeingDragged() && !hasPressedOpenButton)
		{
			yield return new WaitForSeconds(0.1f);
		}
		closeImmunity = false;
		RemoveMessage(NarratorMessageID.IntroDrag);
		for (int i = 0; i < 25; i++)
		{
			if (hasPressedOpenButton)
			{
				break;
			}
			yield return new WaitForSeconds(0.1f);
		}
		if (hud != null)
		{
			HighlightObject(hud.openMenuButton.gameObject, blockBackground: false, useArrow: true);
		}
		closeImmunity = true;
		PlayMessage(NarratorMessageID.IntroChooseThumbtack);
		while (!hasPressedOpenButton)
		{
			yield return new WaitForSeconds(0.1f);
		}
		GameObject weaponlist = GameObject.Find("WeaponListOffice");
		weaponlist.GetComponent<UIScrollList>().touchScroll = false;
		GameObject weaponcontainer = weaponlist.transform.FindChild("Mover").FindChild("WeaponContainer0").gameObject;
		tk2dSprite[] weaponIcons = weaponcontainer.GetComponentsInChildren<tk2dSprite>();
		GameObject menuItem = null;
		tk2dSprite[] array = weaponIcons;
		foreach (tk2dSprite sprite in array)
		{
			if (sprite.spriteId == sprite.GetSpriteIdByName("iconWeaponBGE"))
			{
				sprite.color = Color.grey + Color.white * 0.2f;
				menuItem = sprite.transform.parent.gameObject;
				break;
			}
		}
		if (menuItem == null)
		{
			Debug.LogError("Can't find BGE in menu");
			menuItem = weaponcontainer;
		}
		yield return new WaitForSeconds(0.1f);
		HighlightObject(menuItem, blockBackground: true, useArrow: true);
		do
		{
			yield return new WaitForSeconds(0.1f);
		}
		while (PlayScene.instance.GetCurrentWeaponID() != WeaponID.BGE);
		weaponlist.GetComponent<UIScrollList>().touchScroll = true;
		unhighlightAll();
		closeImmunity = false;
		PlayMessage(NarratorMessageID.IntroTutorialAimWeapon);
		RemoveMessage(NarratorMessageID.IntroChooseThumbtack);
		RemoveMessage(NarratorMessageID.IntroAimWeapon);
		yield return new WaitForSeconds(12.5f);
		PlayMessage(NarratorMessageID.IntroBuyWeapon);
		Debug.Log("Intro tutorial helper complete");
	}

	protected void introTutorialResetButtonDelegate(tk2dButton iSender)
	{
		hasPressedResetButton = true;
	}

	protected void introTutorialHudOpenButtonDelegate(tk2dButton iSender)
	{
		unhighlightAll();
		hasPressedOpenButton = true;
		RemoveMessage(NarratorMessageID.IntroBuyWeapon);
	}

	protected IEnumerator introUnlockPlaygroundSequenceHelper()
	{
		if (hud == null)
		{
			Debug.LogError("HUD null");
		}
		yield return new WaitForSeconds(1.1f);
		HUD theHUD = hud;
		PlayMessage(NarratorMessageID.IntroMap);
		closeImmunity = true;
		HighlightObject(theHUD.openMenuButton.gameObject, blockBackground: false, useArrow: true);
		if (!HUD.IsMenuOpen())
		{
			theHUD.openMenuButton.ButtonPressedEvent += introTutorialMapOpenButtonDelegate;
			while (!hasOpenedMenu)
			{
				yield return new WaitForSeconds(0.1f);
			}
		}
		yield return new WaitForSeconds(0.15f);
		theHUD.ShowMapButton();
		HighlightObject(theHUD.mapButton.gameObject);
		theHUD.mapButton.ButtonPressedEvent += introTutorialMapMapButtonDelegate;
		while (!hasOpenedMap)
		{
			yield return new WaitForSeconds(0.1f);
		}
		PlayMessage(NarratorMessageID.IntroMapBuy);
		closeImmunity = false;
		RemoveMessage(NarratorMessageID.IntroMap);
		closeImmunity = true;
		yield return new WaitForSeconds(0.1f);
		GameObject stagePlaygroundGO = GameObject.Find("StagePlayground");
		if (stagePlaygroundGO == null)
		{
			Debug.LogError("Can't find playground!");
		}
		HighlightObject(stagePlaygroundGO);
		stagePlaygroundGO.GetComponent<tk2dButton>().ButtonPressedEvent += introTutorialMapStageButtonDelegate;
		stagePlaygroundGO.GetComponentInChildren<tk2dSprite>().color = Color.gray + Color.white * 0.2f;
		while (!hasClickedStage)
		{
			yield return new WaitForSeconds(0.1f);
		}
		PlayMessage(NarratorMessageID.IntroMapBuild);
		closeImmunity = false;
		RemoveMessage(NarratorMessageID.IntroMapBuy);
		closeImmunity = true;
		GameModel.instance.AddCoins(GameModel.instance.GetStageInfo(StageID.Playground).costCoins, IncomeType.None);
		GameObject buildNowButtonGO = GameObject.Find("Build Now Button");
		if (buildNowButtonGO == null)
		{
			Debug.LogError("Can't find build Now Button");
		}
		HighlightObject(buildNowButtonGO);
		buildNowButtonGO.GetComponent<tk2dButton>().ButtonPressedEvent += introTutorialMapBuildStageButtonDelegate;
		while (!hasClickedBuildNow)
		{
			yield return new WaitForSeconds(0.1f);
		}
		unhighlightAll();
		closeImmunity = false;
		RemoveMessage(NarratorMessageID.IntroMapBuild);
		MapStageScript playgroundMapStage = stagePlaygroundGO.GetComponent<MapStageScript>();
		while (playgroundMapStage.getIsConstructing())
		{
			yield return new WaitForSeconds(0.1f);
		}
		PlayMessage(NarratorMessageID.IntroEnterPlayground);
	}

	protected void introTutorialMapOpenButtonDelegate(tk2dButton iSender)
	{
		hasOpenedMenu = true;
	}

	protected void introTutorialMapMapButtonDelegate(tk2dButton iSender)
	{
		hasOpenedMap = true;
	}

	protected void introTutorialMapStageButtonDelegate(tk2dButton iSender)
	{
		RemoveMessage(NarratorMessageID.IntroEnterPlayground);
		hasClickedStage = true;
	}

	protected void introTutorialMapBuildStageButtonDelegate(tk2dButton iSender)
	{
		hasClickedBuildNow = true;
	}

	protected IEnumerator intoChestGameSequenceHelper()
	{
		PlayMessage(NarratorMessageID.PirateShip);
		hasOpenedMap = false;
		hud.mapButton.ButtonPressedEvent += pirateSequenceMapButtonDelegate;
		while (!hasOpenedMap)
		{
			yield return new WaitForSeconds(0.1f);
		}
		yield return new WaitForSeconds(0.1f);
		PlayMessage(NarratorMessageID.EnterChestGame);
		RemoveMessage(NarratorMessageID.PirateShip);
		GameObject theMapPanelGO = GameObject.Find("Map Panel");
		if (theMapPanelGO == null)
		{
			Debug.LogError("Couldn't find map panel");
		}
		theMapPanelGO.GetComponent<MapPanel>().MovePirateShipIn(3f);
		theMapPanelGO.GetComponent<MapPanel>().pirateShip.GetComponent<tk2dButton>().ButtonPressedEvent += pirateSequencePirateShipButtonDelegate;
	}

	protected void pirateSequenceMapButtonDelegate(tk2dButton iSender)
	{
		hasOpenedMap = true;
	}

	protected void pirateSequencePirateShipButtonDelegate(tk2dButton iSender)
	{
		RemoveMessage(NarratorMessageID.EnterChestGame);
	}

	protected IEnumerator introWorkshopHelper(bool waitForNextDeath)
	{
		if (GameModel.canDoFading)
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
						yield return new WaitForSeconds(0.2f);
					}
					while (!PlayScene.instance.GetCurrentBoss().IsBossDead())
					{
						yield return new WaitForSeconds(0.2f);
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
					GameModel.instance.GetNarratorMessageInfo(NarratorMessageID.PartsPickUp).SetTimesHasShownBySaveFile(0);
					closeImmunity = true;
					Debug.Log("Cleared messages, playing PartsPickUp, decrease times seen, close immunity true");
					dropItems = new GameObject[1];
					GameObject dropItemPrefab2 = PlayScene.instance.gameDropItemPrefab;
					WeaponInfo knifeInfo2 = GameModel.instance.GetWeaponInfo(WeaponID.WaterGun);
					for (int i = 0; i < 1; i++)
					{
						if (!alreadyCreatedOneWater)
						{
							alreadyCreatedOneWater = true;
							Vector3 posToInstantiate = PlayScene.instance.GetBossHeadTransform().position + Quaternion.AngleAxis((i - 1) * 25, Vector3.forward) * (Vector3.up * 0.4f);
							dropItems[i] = UnityEngine.Object.Instantiate(dropItemPrefab2, posToInstantiate, Quaternion.identity) as GameObject;
							StageDropItemWeaponPartScript oneDropItemScript = dropItems[i].GetComponent<StageDropItemWeaponPartScript>();
							oneDropItemScript.SetContents(knifeInfo2.GetWeaponParts()[i]);
							oneDropItemScript.spawnItemDelegate = (StageDropItemWeaponPartScript.SpawnItemDelegate)Delegate.Combine(oneDropItemScript.spawnItemDelegate, new StageDropItemWeaponPartScript.SpawnItemDelegate(SpawnItemsDelegateHandler));
							dropItems[i].GetComponent<AutoDestroyObject>().enabled = false;
							PlayScene.instance.AddDropItemToArray(oneDropItemScript);
						}
					}
					while (dropItems[0] != null)
					{
						yield return new WaitForSeconds(0.5f);
					}
					if (GameModel.instance.GetWeaponPartInfo(knifeInfo2.GetWeaponParts()[1]).count < 1)
					{
						GameModel.instance.AddWeaponPart(knifeInfo2.GetWeaponParts()[1]);
					}
					if (GameModel.instance.GetWeaponPartInfo(knifeInfo2.GetWeaponParts()[2]).count < 1)
					{
						GameModel.instance.AddWeaponPart(knifeInfo2.GetWeaponParts()[2]);
					}
					if (unlockedWorkshopTutorialDelegate != null)
					{
						unlockedWorkshopTutorialDelegate();
					}
					GameModel.instance.playerInfo.workshopUnlocked = true;
					GameModel.instance.SaveGame();
					GameModel.instance.GetNarratorMessageInfo(NarratorMessageID.PartsPickUp).increaseTimesSeen();
					Debug.Log("Playing AssembleWeapon0 and attempting to remove PartsPickUp");
					PlayMessage(NarratorMessageID.AssembleWeapon0);
					closeImmunity = false;
					RemoveMessage(NarratorMessageID.PartsPickUp);
					closeImmunity = true;
					Debug.Log("Should now be playing AssembleWeapon0");
					GameObject workshopGO2 = null;
					do
					{
						workshopGO2 = GameObject.Find("WorkshopPrefab(Clone)");
						yield return new WaitForSeconds(0.5f);
					}
					while (workshopGO2 == null);
					workshopGO2.GetComponent<WorkshopHandler>().ScrollToWeapon(WeaponID.WaterGun);
					PlayMessage(NarratorMessageID.AssembleWeapon1);
					closeImmunity = false;
					RemoveMessage(NarratorMessageID.AssembleWeapon0);
					closeImmunity = true;
					GameObject knifeObject = GameObject.Find("WaterGun");
					HighlightObject(knifeObject, blockBackground: true, useArrow: false);
					WorkshopItemScript knifeItemScript = knifeObject.GetComponent<WorkshopItemScript>();
					knifeObject.transform.parent.parent.gameObject.GetComponent<UIScrollList>().touchScroll = false;
					GameModel.instance.AddCoins(knifeInfo2.costCoin, IncomeType.None);
					while (knifeItemScript.weaponInfo.weaponLevel != WeaponLevel.Assembling)
					{
						yield return new WaitForSeconds(0.1f);
					}
					PlayMessage(NarratorMessageID.AssembleWeapon2);
					closeImmunity = false;
					RemoveMessage(NarratorMessageID.AssembleWeapon1);
					closeImmunity = true;
					knifeItemScript.assembleButton.gameObject.collider.enabled = false;
					while (knifeItemScript.weaponInfo.weaponLevel != WeaponLevel.ToBeCollected)
					{
						yield return new WaitForSeconds(0.1f);
						knifeItemScript.assembleButton.gameObject.collider.enabled = false;
					}
					knifeItemScript.assembleButton.gameObject.collider.enabled = true;
					PlayMessage(NarratorMessageID.AssembleWeapon3);
					closeImmunity = false;
					RemoveMessage(NarratorMessageID.AssembleWeapon2);
					closeImmunity = true;
					while (knifeItemScript.weaponInfo.weaponLevel != 0)
					{
						yield return new WaitForSeconds(0.1f);
					}
					closeImmunity = false;
					RemoveMessage(NarratorMessageID.AssembleWeapon3);
					unhighlightAll();
					knifeObject.transform.parent.parent.gameObject.GetComponent<UIScrollList>().touchScroll = true;
				}
				else
				{
					Debug.Log("trying to do workshop when already doing");
					yield return new WaitForSeconds(0.1f);
				}
			}
			else
			{
				Debug.Log("trying to do workshop when already started");
				yield return new WaitForSeconds(0.1f);
			}
		}
		else if (!hasStartedWorkshopTutorial)
		{
			hasStartedWorkshopTutorial = true;
			yield return new WaitForSeconds(0.2f);
			if (waitForNextDeath)
			{
				while (PlayScene.instance.GetCurrentBoss().IsBossDead())
				{
					yield return new WaitForSeconds(0.2f);
				}
				while (!PlayScene.instance.GetCurrentBoss().IsBossDead())
				{
					yield return new WaitForSeconds(0.2f);
				}
			}
			yield return new WaitForSeconds(0.1f);
			if (!isDoingWorkshopTutorial)
			{
				isDoingWorkshopTutorial = true;
				clearAllMessages();
				Debug.Log("Playing parts pick up and settign down");
				PlayMessage(NarratorMessageID.PartsPickUp);
				GameModel.instance.GetNarratorMessageInfo(NarratorMessageID.PartsPickUp).SetTimesHasShownBySaveFile(0);
				closeImmunity = true;
				dropItems = new GameObject[1];
				GameObject dropItemPrefab = PlayScene.instance.gameDropItemPrefab;
				WeaponInfo knifeInfo = GameModel.instance.GetWeaponInfo(WeaponID.WaterGun);
				for (int j = 0; j < 1; j++)
				{
					if (!alreadyCreatedOneWater)
					{
						alreadyCreatedOneWater = true;
						Vector3 posToInstantiate2 = PlayScene.instance.GetBossHeadTransform().position + Quaternion.AngleAxis((j - 1) * 25, Vector3.forward) * (Vector3.up * 0.4f);
						dropItems[j] = UnityEngine.Object.Instantiate(dropItemPrefab, posToInstantiate2, Quaternion.identity) as GameObject;
						StageDropItemWeaponPartScript oneDropItemScript2 = dropItems[j].GetComponent<StageDropItemWeaponPartScript>();
						oneDropItemScript2.SetContents(knifeInfo.GetWeaponParts()[j]);
						oneDropItemScript2.spawnItemDelegate = (StageDropItemWeaponPartScript.SpawnItemDelegate)Delegate.Combine(oneDropItemScript2.spawnItemDelegate, new StageDropItemWeaponPartScript.SpawnItemDelegate(SpawnItemsDelegateHandler));
						dropItems[j].GetComponent<AutoDestroyObject>().enabled = false;
						PlayScene.instance.AddDropItemToArray(oneDropItemScript2);
					}
				}
				while (dropItems[0] != null)
				{
					yield return new WaitForSeconds(0.5f);
				}
				if (GameModel.instance.GetWeaponPartInfo(knifeInfo.GetWeaponParts()[1]).count < 1)
				{
					GameModel.instance.AddWeaponPart(knifeInfo.GetWeaponParts()[1]);
				}
				if (GameModel.instance.GetWeaponPartInfo(knifeInfo.GetWeaponParts()[2]).count < 1)
				{
					GameModel.instance.AddWeaponPart(knifeInfo.GetWeaponParts()[2]);
				}
				if (unlockedWorkshopTutorialDelegate != null)
				{
					unlockedWorkshopTutorialDelegate();
				}
				GameModel.instance.playerInfo.workshopUnlocked = true;
				GameModel.instance.SaveGame();
				GameModel.instance.GetNarratorMessageInfo(NarratorMessageID.PartsPickUp).increaseTimesSeen();
				Debug.Log("playing assemble 0 message");
				PlayMessage(NarratorMessageID.AssembleWeapon0);
				closeImmunity = false;
				RemoveMessage(NarratorMessageID.PartsPickUp);
				Debug.Log("removed pick up mesage");
				closeImmunity = true;
				GameObject workshopGO4 = null;
				do
				{
					workshopGO4 = GameObject.Find("WorkshopPrefab(Clone)");
					yield return new WaitForSeconds(0.5f);
				}
				while (workshopGO4 == null);
				workshopGO4.GetComponent<WorkshopHandler>().ScrollToWeapon(WeaponID.WaterGun);
				PlayMessage(NarratorMessageID.AssembleWeapon1);
				closeImmunity = false;
				RemoveMessage(NarratorMessageID.AssembleWeapon0);
				closeImmunity = true;
				GameObject knifeObject2 = GameObject.Find("WaterGun");
				HighlightObject(knifeObject2, blockBackground: true, useArrow: false);
				WorkshopItemScript knifeItemScript2 = knifeObject2.GetComponent<WorkshopItemScript>();
				knifeObject2.transform.parent.parent.gameObject.GetComponent<UIScrollList>().touchScroll = false;
				GameModel.instance.AddCoins(knifeInfo.costCoin, IncomeType.None);
				while (knifeItemScript2.weaponInfo.weaponLevel != WeaponLevel.Assembling)
				{
					yield return new WaitForSeconds(0.1f);
				}
				PlayMessage(NarratorMessageID.AssembleWeapon2);
				closeImmunity = false;
				RemoveMessage(NarratorMessageID.AssembleWeapon1);
				closeImmunity = true;
				knifeItemScript2.assembleButton.gameObject.collider.enabled = false;
				while (knifeItemScript2.weaponInfo.weaponLevel != WeaponLevel.ToBeCollected)
				{
					yield return new WaitForSeconds(0.1f);
					knifeItemScript2.assembleButton.gameObject.collider.enabled = false;
				}
				knifeItemScript2.assembleButton.gameObject.collider.enabled = true;
				PlayMessage(NarratorMessageID.AssembleWeapon3);
				closeImmunity = false;
				RemoveMessage(NarratorMessageID.AssembleWeapon2);
				closeImmunity = true;
				while (knifeItemScript2.weaponInfo.weaponLevel != 0)
				{
					yield return new WaitForSeconds(0.1f);
				}
				closeImmunity = false;
				RemoveMessage(NarratorMessageID.AssembleWeapon3);
				unhighlightAll();
				knifeObject2.transform.parent.parent.gameObject.GetComponent<UIScrollList>().touchScroll = true;
			}
			else
			{
				Debug.Log("trying to do workshop when already doing");
				yield return new WaitForSeconds(0.1f);
			}
		}
		else
		{
			Debug.Log("trying to do workshop when already started");
			yield return new WaitForSeconds(0.1f);
		}
	}

	protected void SpawnItemsDelegateHandler(GameObject original, GameObject spawner)
	{
		try
		{
			for (int i = 0; i < 1; i++)
			{
				if (dropItems[i] == original)
				{
					dropItems[i] = spawner;
					Debug.Log("Reassigned " + i);
					break;
				}
			}
		}
		catch
		{
			Debug.LogWarning("Workshop tutorial error");
		}
	}

	protected IEnumerator introReviveHelper()
	{
		PlayMessage(NarratorMessageID.IntroRevive);
		closeImmunity = false;
		while (currentMessage.messageID != NarratorMessageID.IntroRevive)
		{
			speechBubbleButtonDelegate(null);
		}
		closeImmunity = true;
		yield return new WaitForSeconds(0.2f);
		GameObject reviveButton = GameObject.Find("HeartMenuButton");
		HighlightObject(reviveButton, blockBackground: false, useArrow: true);
		while (PlayScene.instance.GetCurrentBoss().IsBossDead())
		{
			yield return new WaitForSeconds(0.5f);
		}
		unhighlightAll();
		closeImmunity = false;
		RemoveMessage(NarratorMessageID.IntroRevive);
	}

	protected IEnumerator introObjectiveHelper()
	{
		clearAllMessages();
		PlayMessage(NarratorMessageID.IntroObjective);
		hud.ShowObjectiveButton();
		closeImmunity = true;
		yield return new WaitForSeconds(0.2f);
		tk2dButton objectiveButton = hud.objectiveMenuButton;
		objectiveButton.ButtonPressedEvent += ObjectiveButtonPressDelegate;
		GameObject objectiveButtonGO = objectiveButton.gameObject;
		HighlightObject(objectiveButtonGO, blockBackground: false, useArrow: true);
		while (!hasPressedObjectiveButton)
		{
			yield return new WaitForSeconds(0.5f);
		}
		unhighlightAll();
		closeImmunity = false;
		RemoveMessage(NarratorMessageID.IntroObjective);
	}

	public void ObjectiveButtonPressDelegate(tk2dButton iSender)
	{
		hasPressedObjectiveButton = true;
	}

	private void DoRandomWeaponButton()
	{
		hasShownRandomWeaponButtonHint = true;
		HighlightObject(hud.randomWeaponButton.gameObject, blockBackground: false, useArrow: true);
		PlayMessage(NarratorMessageID.IntroRandomButton);
		hud.NarratorUseOnlyShowRandomWeaponButton();
		StartCoroutine(DoRandomWeaponButtonHelper());
	}

	private IEnumerator DoRandomWeaponButtonHelper()
	{
		yield return new WaitForSeconds(0.6f);
		PlayScene.instance.ReviveBoss();
		yield return new WaitForSeconds(3f);
		clearAllMessages();
		UnityEngine.Object.Destroy(tutorialArrow);
	}

	protected IEnumerator introMultiplierSequenceHelper()
	{
		if (hud == null)
		{
			Debug.LogError("HUD null");
		}
		yield return new WaitForSeconds(1.1f);
		HUD theHUD = hud;
		if (!HUD.IsMenuOpen())
		{
			theHUD.openMenuButton.ButtonPressedEvent += introMultiplierOpenButtonDelegate;
			while (!hasOpenedMenuMultiplier)
			{
				yield return new WaitForSeconds(0.1f);
			}
			theHUD.openMenuButton.ButtonPressedEvent -= introMultiplierOpenButtonDelegate;
		}
		yield return new WaitForSeconds(0.15f);
		HighlightObject(theHUD.multiplierBar, blockBackground: false, useArrow: true);
		PlayMessage(NarratorMessageID.IntroMultiplier1);
		PlayMessage(GameModel.instance.GetNarratorMessageInfo(NarratorMessageID.IntroMultiplier2).GetMessage() + " " + GameModel.instance.playerInfo.GetMultiplierAsInt() + "%.", showAutomatically: true);
		while (HUD.IsMenuOpen())
		{
			yield return new WaitForSeconds(0.25f);
		}
		unhighlightAll();
	}

	protected void introMultiplierOpenButtonDelegate(tk2dButton iSender)
	{
		hasOpenedMenuMultiplier = true;
	}

	private void SetFont()
	{
		FontModel fontModel = GameModel.instance.fontModel;
		fontModel.SetNarratorFont(bubbleText);
	}
}
