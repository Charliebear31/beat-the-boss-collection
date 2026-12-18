using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

public class ChestGame : MonoBehaviour
{
	public delegate void CloseChestGameDelegate();

	private const int NUM_CHESTS = 9;

	private const float CAMERA_SIZE_HUD_IPAD_CHEST_GAME = 1.18f;

	private GameState gameState;

	private bool isContinueButtonVisible = true;

	private List<ChestContentInfo> allChestContents = new List<ChestContentInfo>();

	private float MOVE_CHEST_DUR = 0.5f;

	private float MOVE_CONTINUE_BUTTON_X = 2f;

	private float MOVE_CONTINUE_BUTTON_DUR = 0.5f;

	private float MOVE_CHEST_Y = 6f;

	private bool playButtonEnabled = true;

	private bool isFreePlay = true;

	private int[] chestGameReplayCost = new int[8];

	public ChestScript[] allChests = new ChestScript[9];

	public SpriteText playLabel;

	public SpriteText freePlayLabel;

	public SpriteText playButtonDiamondCount;

	public SpriteText tokenLabel;

	public tk2dSprite playButtonBackground;

	public tk2dSprite playButtonDiamondSprite;

	public SpriteText continueButtonDiamondCount;

	public SpriteText continueButtonLabel;

	public SpriteText continueButtonTimer;

	public tk2dSprite continueButtonBackground;

	public GameObject continueSpeedUpButton;

	public SpriteText coinLabel;

	public SpriteText diamondLabel;

	public SpriteText bubbleLabel;

	public tk2dButton playButton;

	public tk2dButton continueButton;

	public tk2dButton closeButton;

	public SpriteText freeTokenLabel;

	public GameObject pirateJoeGO;

	public GameObject coinDiamondGO;

	public GameObject speechBubbleGO;

	private Vector3 PIRATE_JOE_POS = new Vector3(0.89f, -0.702f, -5.96f);

	private Vector3 SPEECH_BUBBLE_POS = new Vector3(0.574f, -0.856f, 0f);

	private Vector3 COIN_DIAMOND_POS = new Vector3(-1.202f, -0.782f, 0f);

	public AudioClip buttonFlySound;

	public AudioClip itemCollectingSound;

	public AudioClip chestOpenSound;

	public AudioClip shuffleChestSound;

	public AudioClip coundDownSound;

	private int currentTemplateIndex;

	public static int TEMPLATE_COUNT = 6;

	public static int CONTINUE_COUNT = 8;

	private ChestGameTemplate[] allTempaltes = new ChestGameTemplate[TEMPLATE_COUNT];

	private float[] templateWeights;

	public static CloseChestGameDelegate closeChestGameDelegate;

	private int continueTimer;

	private bool isContinueButtonPaused;

	private bool hasRewardedFreeToken;

	private void Start()
	{
		if (GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective71).objectiveState == ObjectiveState.Showing)
		{
			GameModel.instance.CompleteObjective(ObjectiveID.Objective71);
		}
		SetFont();
		PlayScene.instance.UpdatePlaySceneCovers(PlaySceneCover.ChestGame, iIsCoverOn: true);
		InitChestGameScreenRatio();
		InitTemplates();
		ServerVars serverVars = GameModel.instance.serverVars;
		chestGameReplayCost[0] = serverVars.pirateContinueCost1;
		chestGameReplayCost[1] = serverVars.pirateContinueCost2;
		chestGameReplayCost[2] = serverVars.pirateContinueCost3;
		chestGameReplayCost[3] = serverVars.pirateContinueCost4;
		chestGameReplayCost[4] = serverVars.pirateContinueCost5;
		chestGameReplayCost[5] = serverVars.pirateContinueCost6;
		chestGameReplayCost[6] = serverVars.pirateContinueCost7;
		chestGameReplayCost[7] = serverVars.pirateContinueCost8;
		for (int i = 0; i < 9; i++)
		{
			allChests[i].chestIndex = i;
			ChestScript obj = allChests[i];
			obj.chestTouchedDelegate = (ChestScript.ChestTouchedDelegate)Delegate.Combine(obj.chestTouchedDelegate, new ChestScript.ChestTouchedDelegate(ChestTouchedDelegate));
		}
		playButton.ButtonPressedEvent += PlayButtontk2dDelegate;
		continueButton.ButtonPressedEvent += ContinueButtontk2dDelegate;
		closeButton.ButtonPressedEvent += CloseButtonTK2DDelegate;
		MoveChests(iMoveIn: false, 0f);
		ShowContinueButton(iShow: false, 0f);
		playButtonDiamondCount.Text = "x" + GameModel.instance.serverVars.chestGamePlayCost;
		ResetGame();
		StartCoroutine(StartFreeTokenTimer());
		tk2dButton[] componentsInChildren = GetComponentsInChildren<tk2dButton>();
		tk2dButton[] array = componentsInChildren;
		foreach (tk2dButton tk2dButton2 in array)
		{
			tk2dButton2.viewCamera = PlayScene.instance.HUDCamera;
		}
	}

	private void InitChestGameScreenRatio()
	{
		ScreenRatioHUD screenRatioHUD = GameModel.screenRatioHUD;
		switch (screenRatioHUD)
		{
		case ScreenRatioHUD.iPad:
			PIRATE_JOE_POS = new Vector3(0.89f, -0.886f, -5.96f);
			SPEECH_BUBBLE_POS = new Vector3(0.574f, -0.975f, 0f);
			COIN_DIAMOND_POS = new Vector3(-0.932f, -0.782f, 0f);
			PlayScene.instance.HUDCamera.orthographicSize = 1.18f;
			MonoBehaviour.print("----------Setting HUD camera size to 1.333----------");
			break;
		default:
			if (screenRatioHUD != ScreenRatioHUD.iPad)
			{
			}
			break;
		case ScreenRatioHUD.iPhoneNarrow:
			break;
		}
		pirateJoeGO.transform.localPosition = PIRATE_JOE_POS;
		speechBubbleGO.transform.localPosition = SPEECH_BUBBLE_POS;
		coinDiamondGO.transform.localPosition = COIN_DIAMOND_POS;
	}

	private void InitTemplates()
	{
		templateWeights = new float[6] { 1f, 1f, 1f, 1f, 1f, 1f };
		templateWeights = GHTool.GetIncrementalArray(templateWeights);
		for (int i = 0; i < TEMPLATE_COUNT; i++)
		{
			int[] iHeartChests;
			int[] iCoinChests;
			int[] iDiamondChests;
			WeaponPartRareness[] iWeaponPartChests;
			switch (i)
			{
			case 0:
				iHeartChests = new int[2] { 2, 3 };
				iCoinChests = new int[3] { 130, 250, 400 };
				iDiamondChests = new int[2] { 20, 150 };
				iWeaponPartChests = new WeaponPartRareness[2];
				break;
			case 1:
				iHeartChests = new int[2] { 3, 5 };
				iCoinChests = new int[3] { 125, 380, 500 };
				iDiamondChests = new int[2] { 15, 50 };
				iWeaponPartChests = new WeaponPartRareness[2];
				break;
			case 2:
				iHeartChests = new int[2] { 2, 3 };
				iCoinChests = new int[3] { 125, 250, 340 };
				iDiamondChests = new int[2] { 20, 100 };
				iWeaponPartChests = new WeaponPartRareness[2]
				{
					WeaponPartRareness.Common,
					WeaponPartRareness.Rare
				};
				break;
			case 3:
				iHeartChests = new int[2] { 3, 5 };
				iCoinChests = new int[3] { 125, 250, 320 };
				iDiamondChests = new int[2] { 15, 50 };
				iWeaponPartChests = new WeaponPartRareness[2]
				{
					WeaponPartRareness.Common,
					WeaponPartRareness.Rare
				};
				break;
			case 4:
				iHeartChests = new int[2] { 2, 3 };
				iCoinChests = new int[3] { 125, 250, 340 };
				iDiamondChests = new int[2] { 40, 110 };
				iWeaponPartChests = new WeaponPartRareness[2]
				{
					WeaponPartRareness.Common,
					WeaponPartRareness.Legendary
				};
				break;
			case 5:
				iHeartChests = new int[2] { 3, 5 };
				iCoinChests = new int[3] { 120, 400, 500 };
				iDiamondChests = new int[2] { 15, 75 };
				iWeaponPartChests = new WeaponPartRareness[2];
				break;
			default:
				Debug.LogError("Unexpected chest game template number:" + i);
				iHeartChests = new int[2] { 2, 3 };
				iCoinChests = new int[3] { 130, 250, 400 };
				iDiamondChests = new int[2] { 20, 150 };
				iWeaponPartChests = new WeaponPartRareness[2];
				break;
			}
			ChestGameTemplate chestGameTemplate = new ChestGameTemplate(i, iHeartChests, iCoinChests, iDiamondChests, iWeaponPartChests);
			allTempaltes[i] = chestGameTemplate;
		}
	}

	private ChestContentInfo PickRandomChestInfo()
	{
		float[] array = new float[allChestContents.Count];
		ChestContentInfo chestContentInfo = null;
		float num = 0f;
		for (int i = 0; i < allChestContents.Count; i++)
		{
			if (!allChestContents[i].isPicked)
			{
				num += 1f / allChestContents[i].chestValue;
			}
			array[i] = num;
		}
		if (num <= 0f)
		{
			Debug.LogError("Shouldn't pick any more no chest left!");
		}
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append("Printing all chest weights:\n");
		for (int j = 0; j < allChestContents.Count; j++)
		{
			if (j == 0)
			{
				stringBuilder.Append(allChestContents[j].ToString() + "(" + array[j] + ")\t");
			}
			else
			{
				stringBuilder.Append(allChestContents[j].ToString() + "(" + (array[j] - array[j - 1]) + ")\t");
			}
		}
		if (GameModel.isTestMode)
		{
			MonoBehaviour.print(stringBuilder);
		}
		int randomIndexFromIncrementalArray = GHTool.GetRandomIndexFromIncrementalArray(array);
		if (GameModel.isTestMode)
		{
			MonoBehaviour.print("Picked:" + randomIndexFromIncrementalArray + "(" + allChestContents[randomIndexFromIncrementalArray].ToString() + ")");
		}
		return allChestContents[randomIndexFromIncrementalArray];
	}

	private void BeginGame()
	{
		ShowPlayButton(iShow: false, MOVE_CONTINUE_BUTTON_DUR);
		gameState = GameState.ChestPicking;
		MoveChests(iMoveIn: true, MOVE_CHEST_DUR);
		PirateSays(Localization.GetLocalizedString(31));
		UpdatePlayButton();
	}

	private void ResetGame()
	{
		ShowPlayButton(iShow: true, MOVE_CONTINUE_BUTTON_DUR);
		gameState = GameState.PressPlayToBegin;
		MoveChests(iMoveIn: false, MOVE_CHEST_DUR);
		ResetAllChests();
		PirateSays(Localization.GetLocalizedString(32) + "\n" + Localization.GetLocalizedString(33) + GHConst.EZ_TEXT_COLOR_RED + Localization.GetLocalizedString(34) + GHConst.EZ_TEXT_PIRATE_TEXT + Localization.GetLocalizedString(35));
		CreateChestContents();
		DistributeChestContents();
		UpdatePlayButton();
	}

	private void ResetAllChests()
	{
		for (int i = 0; i < 9; i++)
		{
			allChests[i].ResetChest();
		}
	}

	private void DistributeChestContents()
	{
		int num = 0;
		for (int i = 0; i < 9; i++)
		{
			if (!allChests[i].isPicked)
			{
				allChests[i].SetChestContentInfo(allChestContents[num]);
				num++;
			}
		}
	}

	private void CreateChestContents()
	{
		allChestContents.Clear();
		currentTemplateIndex = GHTool.GetRandomIndexFromIncrementalArray(templateWeights);
		MonoBehaviour.print("using templateIndex:" + currentTemplateIndex);
		ChestGameTemplate chestGameTemplate = allTempaltes[currentTemplateIndex];
		for (int i = 0; i < chestGameTemplate.coinChests.Length; i++)
		{
			if (allChestContents.Count >= 9)
			{
				break;
			}
			ChestContentInfo chestContentInfo = new ChestContentInfo();
			chestContentInfo.SetChestContent(RewardType.Coins, chestGameTemplate.coinChests[i]);
			allChestContents.Add(chestContentInfo);
		}
		for (int j = 0; j < chestGameTemplate.heartChests.Length; j++)
		{
			if (allChestContents.Count >= 9)
			{
				break;
			}
			ChestContentInfo chestContentInfo2 = new ChestContentInfo();
			chestContentInfo2.SetChestContent(RewardType.Heart, chestGameTemplate.heartChests[j]);
			allChestContents.Add(chestContentInfo2);
		}
		for (int k = 0; k < chestGameTemplate.diamondChests.Length; k++)
		{
			if (allChestContents.Count >= 9)
			{
				break;
			}
			ChestContentInfo chestContentInfo3 = new ChestContentInfo();
			chestContentInfo3.SetChestContent(RewardType.Diamonds, chestGameTemplate.diamondChests[k]);
			allChestContents.Add(chestContentInfo3);
		}
		for (int l = 0; l < chestGameTemplate.weaponPartChests.Length; l++)
		{
			if (allChestContents.Count >= 9)
			{
				break;
			}
			ChestContentInfo chestContentInfo4 = new ChestContentInfo();
			WeaponPartRareness iWeaponPartRareness = chestGameTemplate.weaponPartChests[l];
			chestContentInfo4.SetChestContent(RewardType.WeaponPart, GameModel.instance.PickChestGameWeaponPart(iWeaponPartRareness));
			allChestContents.Add(chestContentInfo4);
		}
		RandomizeChestContents();
	}

	private void RandomizeChestContents()
	{
		int count = allChestContents.Count;
		for (int i = 0; i < allChestContents.Count; i++)
		{
			int index = UnityEngine.Random.Range(0, count);
			ChestContentInfo value = allChestContents[0];
			allChestContents[0] = allChestContents[index];
			allChestContents[index] = value;
		}
	}

	private void UpdatePlayButton()
	{
		int pirateTokens = GameModel.instance.playerInfo.pirateTokens;
		if (pirateTokens > 0)
		{
			if (playButtonEnabled)
			{
				tokenLabel.Color = GHConst.COLOR_REGULAR;
				freePlayLabel.Color = GHConst.COLOR_REGULAR;
				playButtonBackground.color = GHConst.COLOR_REGULAR;
			}
			else
			{
				tokenLabel.Color = GHConst.COLOR_DISABLED;
				freePlayLabel.Color = GHConst.COLOR_DISABLED;
				playButtonBackground.color = GHConst.COLOR_DISABLED;
			}
			playLabel.Color = GHConst.COLOR_HIDDEN;
			playButtonDiamondCount.Color = GHConst.COLOR_HIDDEN;
			UpdatePirateTokensLabel();
			return;
		}
		if (playButtonEnabled)
		{
			playLabel.Color = GHConst.COLOR_REGULAR;
			playButtonDiamondCount.Color = GHConst.COLOR_REGULAR;
			playButtonDiamondSprite.color = GHConst.COLOR_REGULAR;
			playButtonBackground.color = GHConst.COLOR_REGULAR;
		}
		else
		{
			playLabel.color = GHConst.COLOR_DISABLED;
			playButtonDiamondCount.Color = GHConst.COLOR_DISABLED;
			playButtonDiamondSprite.color = GHConst.COLOR_DISABLED;
			playButtonBackground.color = GHConst.COLOR_DISABLED;
		}
		tokenLabel.Color = GHConst.COLOR_HIDDEN;
		freePlayLabel.Color = GHConst.COLOR_HIDDEN;
	}

	private int GetContinueDiamondCost()
	{
		int num = 0;
		int num2 = 9 - allChestContents.Count - 1;
		if (num2 < 0 || num2 >= chestGameReplayCost.Length)
		{
			return chestGameReplayCost[0];
		}
		return chestGameReplayCost[num2];
	}

	private IEnumerator PlayFlyButtonSoundSoon()
	{
		yield return new WaitForSeconds(0.1f);
		GHTool.PlaySound(buttonFlySound);
	}

	private void ShowContinueButton(bool iShow, float iDuration)
	{
		if (iShow)
		{
			StartCoroutine(PlayFlyButtonSoundSoon());
			if (!isContinueButtonVisible)
			{
				MonoBehaviour.print("showing continue button");
				continueSpeedUpButton.collider.enabled = true;
				if (GameModel.instance.playerInfo.freePirateContinueLeft > 0)
				{
					continueButtonLabel.Text = Localization.GetLocalizedString(36);
					continueButtonDiamondCount.Text = string.Empty;
				}
				else
				{
					continueButtonDiamondCount.Text = "x" + GetContinueDiamondCost();
					continueButtonLabel.Text = Localization.GetLocalizedString(37);
				}
				continueButtonDiamondCount.Color = GHConst.COLOR_REGULAR;
				continueButtonLabel.Color = GHConst.COLOR_REGULAR;
				continueButtonTimer.Color = GHConst.COLOR_REGULAR;
				continueButtonBackground.color = GHConst.COLOR_REGULAR;
				GHTool.MoveBy(continueButton.gameObject, new Vector3(0f - MOVE_CONTINUE_BUTTON_X, 0f, 0f), iDuration, 0f, EZAnimation.EASING_TYPE.BounceOut, null, null);
				StartCoroutine("StartContinueButtonTimer");
			}
		}
		else if (isContinueButtonVisible)
		{
			MonoBehaviour.print("hiding continue button");
			continueSpeedUpButton.collider.enabled = false;
			continueButtonDiamondCount.Color = GHConst.COLOR_DISABLED;
			continueButtonLabel.Color = GHConst.COLOR_DISABLED;
			continueButtonTimer.Color = GHConst.COLOR_DISABLED;
			continueButtonBackground.color = GHConst.COLOR_DISABLED;
			GHTool.MoveBy(continueButton.gameObject, new Vector3(MOVE_CONTINUE_BUTTON_X, 0f, 0f), iDuration, 0f, EZAnimation.EASING_TYPE.BounceOut, null, null);
		}
		isContinueButtonVisible = iShow;
	}

	private void TickContinueButton()
	{
		if (!isContinueButtonPaused)
		{
			if (continueTimer > 0)
			{
				GHTool.PlaySound(coundDownSound, 0.5f);
			}
			continueTimer--;
			if (continueTimer < 0)
			{
				continueTimer = 0;
			}
		}
		continueButtonTimer.Text = continueTimer.ToString();
	}

	private IEnumerator StartContinueButtonTimer()
	{
		continueTimer = GameModel.instance.serverVars.chestGameContinueMaxTime;
		continueButtonTimer.Text = continueTimer.ToString();
		yield return new WaitForSeconds(1.5f);
		while (continueTimer > 0)
		{
			TickContinueButton();
			yield return new WaitForSeconds(1f);
		}
		GHTool.PlaySound(Sound.soundFail);
		PirateSays(Localization.GetLocalizedString(38));
		yield return new WaitForSeconds(0.5f);
		ShowContinueButton(iShow: false, MOVE_CONTINUE_BUTTON_DUR);
		yield return new WaitForSeconds(1.5f);
		ResetGame();
		MoveChests(iMoveIn: false, MOVE_CHEST_DUR);
	}

	private void MoveChests(bool iMoveIn, float iDur)
	{
		for (int i = 0; i < 9; i++)
		{
			ChestScript chestScript = allChests[i];
			if (chestScript.isOpened)
			{
				continue;
			}
			if (!iMoveIn)
			{
				Vector3 originalPosition = chestScript.originalPosition;
				originalPosition.y += MOVE_CHEST_Y;
				if (iDur > 0.01f)
				{
					GHTool.MoveTo(chestScript.gameObject, originalPosition, iDur, 0f, EZAnimation.EASING_TYPE.BounceOut, null, null);
				}
				else
				{
					chestScript.transform.position = originalPosition;
				}
			}
			else
			{
				Vector3 originalPosition2 = chestScript.originalPosition;
				if (iDur > 0.01f)
				{
					GHTool.MoveTo(chestScript.gameObject, originalPosition2, iDur, 0f, EZAnimation.EASING_TYPE.BounceIn, null, null);
				}
				else
				{
					chestScript.transform.position = originalPosition2;
				}
			}
		}
	}

	private void OpenAllChests()
	{
		for (int i = 0; i < 9; i++)
		{
			if (!allChests[i].isPicked)
			{
				allChests[i].OpenChest();
			}
		}
	}

	private void CloseAllChests()
	{
		for (int i = 0; i < 9; i++)
		{
			if (!allChests[i].isPicked)
			{
				allChests[i].CloseChest();
			}
		}
	}

	private void UpdatePirateTokensLabel()
	{
		tokenLabel.Text = "x" + GameModel.instance.playerInfo.pirateTokens;
	}

	private void PlayButtontk2dDelegate(tk2dButton iSender)
	{
		if (!playButtonEnabled)
		{
			return;
		}
		GHTool.PlaySound(Sound.soundButtonClick);
		if (gameState == GameState.ContinueCountDown)
		{
			ShowContinueButton(iShow: false, MOVE_CONTINUE_BUTTON_DUR);
			ResetGame();
			MoveChests(iMoveIn: false, MOVE_CHEST_DUR);
			StopCoroutine("StartContinueButtonTimer");
		}
		else if (gameState == GameState.PressPlayToBegin)
		{
			bool flag = false;
			if (GameModel.instance.playerInfo.pirateTokens > 0)
			{
				GameModel.instance.playerInfo.DecrementPirateTokens();
				UpdatePirateTokensLabel();
				flag = true;
				isFreePlay = true;
			}
			else if (GameModel.instance.playerInfo.diamonds < (float)GameModel.instance.serverVars.chestGamePlayCost)
			{
				GameModel.instance.ShowNeedMoreDiamondsPanel((float)GameModel.instance.serverVars.chestGamePlayCost - GameModel.instance.playerInfo.diamonds, IAPConvertType.ChestGamePlay, string.Empty);
			}
			else
			{
				GameModel.instance.SpendDiamonds(GameModel.instance.serverVars.chestGamePlayCost);
				isFreePlay = false;
				flag = true;
				GameModel.instance.statsHandler.IncrementDiamondSpentChestGamePlay(GameModel.instance.serverVars.chestGamePlayCost);
			}
			if (flag)
			{
				BeginGame();
				GameModel.instance.statsHandler.IncrementChestGameTemplatePlay(currentTemplateIndex);
			}
		}
	}

	private void ContinueButtontk2dDelegate(tk2dButton iSender)
	{
		GHTool.PlaySound(Sound.soundButtonClick);
		if (gameState != GameState.ContinueCountDown)
		{
			return;
		}
		int num = 0;
		if (GameModel.instance.playerInfo.freePirateContinueLeft >= 1)
		{
			GameModel.instance.playerInfo.DecrementFreePirateContinueLeft();
		}
		else
		{
			num = GetContinueDiamondCost();
		}
		if (GameModel.instance.playerInfo.diamonds >= (float)num)
		{
			if (num == 0)
			{
				isFreePlay = true;
			}
			else
			{
				isFreePlay = false;
			}
			GameModel.instance.SpendDiamonds(num);
			int iContinueIndex = 9 - allChestContents.Count - 1;
			GameModel.instance.statsHandler.IncrementChestGameTemplateDiamondSpending(currentTemplateIndex, num);
			GameModel.instance.statsHandler.IncrementDiamondSpentChestGameContinue(num, iContinueIndex);
			StopCoroutine("StartContinueButtonTimer");
			PirateSays(Localization.GetLocalizedString(39));
			if (gameState != GameState.Shuffling)
			{
				StartCoroutine(ShuffleChests());
			}
			gameState = GameState.Shuffling;
			ShowContinueButton(iShow: false, MOVE_CONTINUE_BUTTON_DUR);
		}
		else
		{
			isContinueButtonPaused = true;
			GameModel.instance.ShowNeedMoreDiamondsPanel((float)num - GameModel.instance.playerInfo.diamonds, IAPConvertType.ChestGameContinue, currentTemplateIndex.ToString());
		}
	}

	private void ContinueSpeedUpButtonDelegate()
	{
		SpeedUpContinueButton();
	}

	private void SpeedUpContinueButton()
	{
		if (gameState == GameState.ContinueCountDown)
		{
			isContinueButtonPaused = false;
			TickContinueButton();
		}
	}

	private IEnumerator ShuffleChests()
	{
		CloseAllChests();
		yield return new WaitForSeconds(1f);
		float totalChestTime2 = MOVE_CHEST_DUR;
		int iterations6 = 10;
		List<int> validIndexList = new List<int>();
		for (int m = 0; m < 9; m++)
		{
			if (!allChests[m].isOpened)
			{
				validIndexList.Add(m);
			}
		}
		int[] validIndices = validIndexList.ToArray();
		if (validIndices.Length > 1)
		{
			iterations6 = 1 + validIndices.Length;
			totalChestTime2 *= (float)validIndices.Length / 9f;
			for (int l = 0; l < iterations6; l++)
			{
				int chestIndex4 = 0;
				ChestScript chestToSwap2;
				do
				{
					chestIndex4 = validIndices[UnityEngine.Random.Range(0, validIndices.Length)];
					chestToSwap2 = allChests[chestIndex4];
				}
				while (chestToSwap2.isOpened);
				int chestSwapIndex4 = 4;
				do
				{
					chestSwapIndex4 = validIndices[UnityEngine.Random.Range(0, validIndices.Length)];
				}
				while (chestSwapIndex4 == chestIndex4);
				GHTool.MoveTo(allChests[chestIndex4].gameObject, allChests[chestSwapIndex4].originalPosition, totalChestTime2);
				if (!allChests[chestSwapIndex4].isOpened)
				{
					GHTool.MoveTo(allChests[chestSwapIndex4].gameObject, allChests[chestIndex4].originalPosition, totalChestTime2);
				}
				Vector3 tempPos2 = allChests[chestIndex4].originalPosition;
				allChests[chestIndex4].originalPosition = allChests[chestSwapIndex4].originalPosition;
				allChests[chestSwapIndex4].originalPosition = tempPos2;
				allChests[chestIndex4] = allChests[chestSwapIndex4];
				allChests[chestSwapIndex4] = chestToSwap2;
				GHTool.PlaySound(shuffleChestSound);
				yield return new WaitForSeconds(totalChestTime2);
				totalChestTime2 *= 0.9f;
			}
			float moveChestTime2 = MOVE_CHEST_DUR * 0.5f;
			iterations6 = 5;
			iterations6 = (1 + validIndices.Length) / 2;
			moveChestTime2 *= (float)validIndices.Length / 9f;
			for (int n = 0; n < iterations6; n++)
			{
				for (int k = 0; k < allChests.Length; k++)
				{
					int moveToChest = validIndices[UnityEngine.Random.Range(0, validIndices.Length)];
					if (!allChests[k].isOpened)
					{
						GHTool.MoveTo(allChests[k].gameObject, allChests[moveToChest].originalPosition, moveChestTime2);
					}
				}
				GHTool.PlaySound(shuffleChestSound);
				yield return new WaitForSeconds(moveChestTime2);
				for (int j = 0; j < allChests.Length; j++)
				{
					if (!allChests[j].isOpened)
					{
						GHTool.MoveTo(allChests[j].gameObject, allChests[j].originalPosition, moveChestTime2);
					}
				}
				GHTool.PlaySound(shuffleChestSound);
				yield return new WaitForSeconds(moveChestTime2);
				moveChestTime2 *= 0.8f;
			}
			iterations6 = 9;
			iterations6 = validIndices.Length / 2;
			for (int i = 0; i < iterations6; i++)
			{
				int chestIndex2 = 0;
				ChestScript chestToSwap;
				do
				{
					chestIndex2 = validIndices[UnityEngine.Random.Range(0, validIndices.Length)];
					chestToSwap = allChests[chestIndex2];
				}
				while (chestToSwap.isOpened);
				int chestSwapIndex2 = 4;
				do
				{
					chestSwapIndex2 = validIndices[UnityEngine.Random.Range(0, validIndices.Length)];
				}
				while (chestSwapIndex2 == chestIndex2);
				GHTool.MoveTo(allChests[chestIndex2].gameObject, allChests[chestSwapIndex2].originalPosition, totalChestTime2);
				if (!allChests[chestSwapIndex2].isOpened)
				{
					GHTool.MoveTo(allChests[chestSwapIndex2].gameObject, allChests[chestIndex2].originalPosition, totalChestTime2);
				}
				Vector3 tempPos = allChests[chestIndex2].originalPosition;
				allChests[chestIndex2].originalPosition = allChests[chestSwapIndex2].originalPosition;
				allChests[chestSwapIndex2].originalPosition = tempPos;
				allChests[chestIndex2] = allChests[chestSwapIndex2];
				allChests[chestSwapIndex2] = chestToSwap;
				GHTool.PlaySound(shuffleChestSound);
				yield return new WaitForSeconds(totalChestTime2);
				totalChestTime2 *= 0.98f;
			}
		}
		BeginGame();
	}

	private void CloseButtonTK2DDelegate(tk2dButton iSender)
	{
		GHTool.PlaySound(Sound.soundButtonClick);
		Debug.Log("Chest Game close button pressed");
		if (gameState == GameState.ChestPicking || gameState == GameState.ItemRevealing || gameState == GameState.ItemCollecting || gameState == GameState.ItemCollected || gameState == GameState.Shuffling)
		{
			PirateSays(Localization.GetLocalizedString(134));
			return;
		}
		if (closeChestGameDelegate != null)
		{
			closeChestGameDelegate();
		}
		GameModel.instance.narrator.PlayMessage(NarratorMessageID.FreePlayMessage);
		UnityEngine.Object.Destroy(base.gameObject);
	}

	protected virtual void OnDestroy()
	{
		PlayScene.instance.UpdatePlaySceneCovers(PlaySceneCover.ChestGame, iIsCoverOn: false);
		if (GameModel.screenRatioHUD == ScreenRatioHUD.iPad)
		{
			PlayScene.instance.HUDCamera.orthographicSize = 1.333f;
			MonoBehaviour.print("----------Setting HUD camera size to 1.333----------");
		}
	}

	private void ChestTouchedDelegate(ChestScript iChestScript)
	{
		if (gameState == GameState.ChestPicking)
		{
			gameState = GameState.ItemRevealing;
			float iJumpDur = 0.25f;
			ChestContentInfo chestContentInfo = PickRandomChestInfo();
			iChestScript.SetChestContentInfo(chestContentInfo);
			iChestScript.PickChest(iJumpDur);
			allChestContents.Remove(iChestScript.chestContentInfo);
			StartCoroutine(ShowOpenChestBubbleText(iChestScript, iJumpDur));
			GHTool.PlaySound(Sound.soundButtonClick);
		}
		else if (gameState == GameState.ItemCollecting && iChestScript.isPicked)
		{
			gameState = GameState.ItemCollected;
			StartCoroutine(CollectItem(iChestScript));
			GHTool.PlaySound(Sound.soundGetItem);
		}
	}

	private IEnumerator CollectItem(ChestScript iChestScript)
	{
		GHTool.MoveBy(iChestScript.gameObject, new Vector3(0f, MOVE_CHEST_Y, 0f), 2f);
		if (allChestContents.Count > 0)
		{
			PirateSays(Localization.GetLocalizedString(40) + " " + Localization.GetLocalizedString(41));
		}
		else
		{
			PirateSays(Localization.GetLocalizedString(40));
		}
		if (allChestContents.Count > 0)
		{
			RandomizeChestContents();
			DistributeChestContents();
			yield return new WaitForSeconds(1.5f);
			OpenAllChests();
			gameState = GameState.ContinueCountDown;
			ShowContinueButton(iShow: true, MOVE_CONTINUE_BUTTON_DUR);
			yield return new WaitForSeconds(2.5f);
			if (gameState == GameState.ContinueCountDown)
			{
				PirateSays(Localization.GetLocalizedString(42));
			}
		}
		else
		{
			yield return new WaitForSeconds(1.5f);
			PirateSays(Localization.GetLocalizedString(43));
			ResetGame();
		}
	}

	private void ShowPlayButton(bool iShow, float iDuration)
	{
		if (iShow)
		{
			if (!playButtonEnabled)
			{
				StartCoroutine(PlayFlyButtonSoundSoon());
				GHTool.MoveBy(playButton.gameObject, new Vector3(0f - MOVE_CONTINUE_BUTTON_X, 0f, 0f), iDuration, 0f, EZAnimation.EASING_TYPE.BounceOut, null, null);
			}
		}
		else if (playButtonEnabled)
		{
			GHTool.MoveBy(playButton.gameObject, new Vector3(MOVE_CONTINUE_BUTTON_X, 0f, 0f), iDuration, 0f, EZAnimation.EASING_TYPE.BounceOut, null, null);
		}
		playButtonEnabled = iShow;
		UpdatePlayButton();
	}

	private IEnumerator ShowOpenChestBubbleText(ChestScript iChestScript, float iJumpDur)
	{
		yield return new WaitForSeconds(iJumpDur * 3f);
		RewardChest(iChestScript.chestContentInfo);
		PirateSays(Localization.GetLocalizedString(44) + " " + GHConst.EZ_TEXT_COLOR_RED + iChestScript.chestContentInfo.ToString() + GHConst.EZ_TEXT_PIRATE_TEXT + " " + Localization.GetLocalizedString(45) + ".");
		UpdatePlayButton();
		gameState = GameState.ItemCollecting;
		yield return new WaitForSeconds(0.2f);
		GHTool.PlaySound(chestOpenSound);
	}

	private void RewardChest(ChestContentInfo iChestContentInfo)
	{
		RewardType rewardType = iChestContentInfo.rewardType;
		switch (rewardType)
		{
		case RewardType.Coins:
			if (isFreePlay)
			{
				GameModel.instance.AddCoins(iChestContentInfo.count, IncomeType.ChestGameFreePlay);
			}
			else
			{
				GameModel.instance.AddCoins(iChestContentInfo.count, IncomeType.ChestGamePaidPlay);
			}
			break;
		case RewardType.Diamonds:
			if (isFreePlay)
			{
				GameModel.instance.AddDiamonds(iChestContentInfo.count, IncomeType.ChestGameFreePlay);
			}
			else
			{
				GameModel.instance.AddDiamonds(iChestContentInfo.count, IncomeType.ChestGamePaidPlay);
			}
			break;
		case RewardType.WeaponPart:
			GameModel.instance.RewardPlayerWeaponPart(iChestContentInfo.weaponPartID);
			break;
		case RewardType.Heart:
			if (isFreePlay)
			{
				GameModel.instance.AddHearts(iChestContentInfo.count, IncomeType.ChestGameFreePlay);
			}
			else
			{
				GameModel.instance.AddHearts(iChestContentInfo.count, IncomeType.ChestGamePaidPlay);
			}
			break;
		default:
			Debug.LogError(string.Concat("GH: The reward type:", rewardType, " is not handled!"));
			break;
		}
	}

	private IEnumerator StartFreeTokenTimer()
	{
		while (true)
		{
			yield return new WaitForSeconds(1f);
			if (GameModel.instance.playerInfo.pirateTokens == 0)
			{
				hasRewardedFreeToken = false;
				UpdateFreeTokenTimerLabel();
			}
			else if (!hasRewardedFreeToken)
			{
				CheckAndRewardedFreeToken();
			}
		}
	}

	private void UpdateFreeTokenTimerLabel()
	{
		if (GameModel.instance.playerInfo.pirateTokens == 0)
		{
			TimeSpan iTime = TimeSpan.FromHours(GameModel.instance.serverVars.hoursToNextFreePirateToken) + (GameModel.instance.playerInfo.freePirateTokenUsedTime - GameModel.instance.GetCurrentDateTime());
			if (iTime.TotalSeconds <= 0.0)
			{
				if (GameModel.instance.serverHandler.isConnectedToGHServer)
				{
					freeTokenLabel.Text = string.Empty;
				}
				else
				{
					freeTokenLabel.Text = Localization.GetLocalizedString(46);
				}
			}
			else
			{
				freeTokenLabel.Text = Localization.GetLocalizedString(47) + "\n" + GHTool.GetTimeSpanInString(iTime);
			}
		}
		else
		{
			freeTokenLabel.Text = string.Empty;
		}
	}

	private void CheckAndRewardedFreeToken()
	{
		if (GameModel.instance.serverHandler.isConnectedToGHServer)
		{
			hasRewardedFreeToken = true;
			UpdatePlayButton();
		}
	}

	private void PirateSays(string iString)
	{
		StartCoroutine(PirateSaysEnum(iString));
	}

	private IEnumerator PirateSaysEnum(string iString)
	{
		bubbleLabel.Text = string.Empty;
		int currentIndex = 0;
		bool doneDisplaying = false;
		while (!doneDisplaying)
		{
			bubbleLabel.Text = GHConst.EZ_TEXT_PIRATE_TEXT + iString.Substring(0, currentIndex);
			if (currentIndex == iString.Length)
			{
				doneDisplaying = true;
			}
			currentIndex++;
			yield return new WaitForSeconds(0.01f);
		}
	}

	private void SetFont()
	{
		FontModel fontModel = GameModel.instance.fontModel;
		fontModel.SetChestGameSpeechBubbleFont(bubbleLabel);
		fontModel.SetChestGamePlayButtonFont(playLabel);
		fontModel.SetChestGamePlayButtonFont(freePlayLabel);
		fontModel.SetChestGameContinueReplayButtonFont(continueButtonLabel);
		fontModel.SetChestGameFreeTokenLabelFont(freeTokenLabel);
		playLabel.Text = Localization.GetLocalizedString(34);
		freePlayLabel.Text = Localization.GetLocalizedString(126) + "\n" + Localization.GetLocalizedString(127);
		UpdatePlayButton();
	}
}
