using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class StatsHandler : MonoBehaviour
{
	public static int MAX_IAP_TRACK_COUNT = 10;

	public static int IAP_CONVERT_TYPE_COUNT = Enum.GetNames(typeof(IAPConvertType)).Length;

	public static int INCOME_TYPE_COUNT = Enum.GetNames(typeof(IncomeType)).Length;

	public int lastLoggedPlayTimeMinute;

	private string FLURRY_PARAM_CURRENT_LEVEL = "FLURRY_PARAM_CURRENT_LEVEL";

	private string FLURRY_PARAM_WEAPONS_BOUGHT = "FLURRY_PARAM_WEAPONS_BOUGHT";

	private string FLURRY_PARAM_STAGES_UNLOCKED = "FLURRY_PARAM_STAGES_UNLOCKED";

	private string FLURRY_PARAM_KILLS = "FLURRY_PARAM_KILLS";

	private string FLURRY_EVENT_WEAPON_USE_PREFIX = "WEAPON_USE_";

	private string FLURRY_EVENT_LEVEL_UP_PREFIX = "FLURRY_EVENT_LEVEL_UP_";

	private string FLURRY_EVENT_UNLOCK_STAGE_PREFIX = "FLURRY_EVENT_UNLOCK_STAGE";

	private string FLURRY_EVENT_COMPLETE_OBJECTIVE_PREFIX = "FLURRY_EVENT_COMPLETE_OBJECTIVE";

	private string FLURRY_EVENT_PLAY_TIME_PREFIX = "FLURRY_EVENT_PlAY_TIME";

	private string FLURRY_EVENT_KILL_COUNT_PREFIX = "FLURRY_EVENT_KILL_COUNT";

	public int[] chestGameTemplateDiamondSpent { get; private set; }

	public int[] chestGameTemplatePlayCount { get; private set; }

	public float diamondsSpentTotal { get; private set; }

	public float diamondsSpentWeaponPartsCommon { get; private set; }

	public float diamondsSpentWeaponPartsUnique { get; private set; }

	public float diamondsSpentWeaponAssembleSpeedUp { get; private set; }

	public float diamondsSpentStageBuy { get; private set; }

	public float diamondsSpentStageSpeedUp { get; private set; }

	public float diamondsSpentRevive { get; private set; }

	public float diamondsSpentChestGamePlay { get; private set; }

	public float diamondsSpentBossBuy { get; private set; }

	public float[] diamondsSpentChestGameContinue { get; private set; }

	public int totalIAPConvert { get; private set; }

	public string[] iapConvertTypeAndNote { get; private set; }

	public float totalCoinsEarnt { get; private set; }

	public float totalDiamondsEarnt { get; private set; }

	public float totalHeartsEarnt { get; private set; }

	public float[] coinsEarntType { get; private set; }

	public float[] diamondsEarntType { get; private set; }

	public float[] heartsEarntType { get; private set; }

	public void InitScript(SaveFile iSaveFile)
	{
		chestGameTemplateDiamondSpent = iSaveFile.chestGameTemplateDiamondSpent;
		chestGameTemplatePlayCount = iSaveFile.chestGameTemplatePlayCount;
		diamondsSpentTotal = iSaveFile.diamondsSpentTotal;
		diamondsSpentWeaponPartsCommon = iSaveFile.diamondsSpentWeaponPartsCommon;
		diamondsSpentWeaponPartsUnique = iSaveFile.diamondsSpentWeaponPartsUnique;
		diamondsSpentWeaponAssembleSpeedUp = iSaveFile.diamondsSpentWeaponAssembleSpeedUp;
		diamondsSpentStageBuy = iSaveFile.diamondsSpentStageBuy;
		diamondsSpentStageSpeedUp = iSaveFile.diamondsSpentStageSpeedUp;
		diamondsSpentRevive = iSaveFile.diamondsSpentRevive;
		diamondsSpentChestGamePlay = iSaveFile.diamondsSpentChestGamePlay;
		diamondsSpentBossBuy = iSaveFile.diamondsSpentBossBuy;
		diamondsSpentChestGameContinue = iSaveFile.diamondsSpentChestGameContinue;
		totalIAPConvert = iSaveFile.totalIAPConvert;
		iapConvertTypeAndNote = iSaveFile.iapConvertTypeAndNote;
		totalCoinsEarnt = iSaveFile.totalCoinsEarnt;
		totalDiamondsEarnt = iSaveFile.totalDiamondsEarnt;
		totalHeartsEarnt = iSaveFile.totalHeartsEarnt;
		coinsEarntType = iSaveFile.coinsEarntType;
		diamondsEarntType = iSaveFile.diamondsEarntType;
		heartsEarntType = iSaveFile.heartsEarntType;
		lastLoggedPlayTimeMinute = iSaveFile.lastLoggedPlayTimeMinute;
	}

	private void Start()
	{
		FlurryAndroid.onStartSession(GetFlurryKey(), initializeAds: true, enableTestAdsAndLogging: false);
	}

	private void OnApplicationQuit()
	{
	}

	private void OnApplicationPause(bool pause)
	{
		if (!pause)
		{
		}
	}

	public void IncrementChestGameTemplatePlay(int iTemplate)
	{
		chestGameTemplatePlayCount[iTemplate]++;
	}

	public void IncrementChestGameTemplateDiamondSpending(int iTemplate, int iDiamonds)
	{
		chestGameTemplateDiamondSpent[iTemplate] += iDiamonds;
	}

	public void IncrementDiamondSpentTotal(float iCount)
	{
		diamondsSpentTotal += iCount;
	}

	public void IncrementDiamondSpentWeaopnPartsCommon(float iCount)
	{
		diamondsSpentWeaponPartsCommon += iCount;
	}

	public void IncrementDiamondSpentWeaponPartsUnique(float iCount)
	{
		diamondsSpentWeaponPartsUnique += iCount;
	}

	public void IncrementDiamondSpentAssembleSpeedUp(float iCount)
	{
		diamondsSpentWeaponAssembleSpeedUp += iCount;
	}

	public void IncrementDiamondSpentStageBuy(float iCount)
	{
		diamondsSpentStageBuy += iCount;
	}

	public void IncrementDiamondSpentStageSpeedUp(float iCount)
	{
		diamondsSpentStageSpeedUp += iCount;
	}

	public void IncrementDiamondSpentRevive(float iCount)
	{
		diamondsSpentRevive += iCount;
	}

	public void IncrementDiamondSpentChestGamePlay(float iCount)
	{
		diamondsSpentChestGamePlay += iCount;
	}

	public void IncrementDiamondSpentBossBuy(float iCount)
	{
		diamondsSpentBossBuy += iCount;
	}

	public void IncrementDiamondSpentChestGameContinue(float iCount, int iContinueIndex)
	{
		if (iContinueIndex < diamondsSpentChestGameContinue.Length)
		{
			diamondsSpentChestGameContinue[iContinueIndex] += iCount;
		}
	}

	public void LogIAPConvert(IAPConvertType iIAPConvertType, string iConvertNote)
	{
		if (totalIAPConvert < iapConvertTypeAndNote.Length)
		{
			if (iConvertNote != null && iConvertNote != string.Empty)
			{
				iapConvertTypeAndNote[totalIAPConvert] = iIAPConvertType.ToString() + "_" + iConvertNote;
			}
			else
			{
				iapConvertTypeAndNote[totalIAPConvert] = iIAPConvertType.ToString();
			}
		}
		if (iIAPConvertType != 0)
		{
			totalIAPConvert++;
		}
		StopCoroutine("UpdatePlayerInfoSoon");
		StartCoroutine("UpdatePlayerInfoSoon");
	}

	private IEnumerator UpdatePlayerInfoSoon()
	{
		yield return new WaitForSeconds(2f);
		GameModel.instance.serverHandler.UpdatePlayerInfo();
	}

	public void IncrementCoinsEarnt(IncomeType iIncomeType, float iAmount)
	{
		if (iIncomeType != 0)
		{
			totalCoinsEarnt += iAmount;
		}
		coinsEarntType[(int)iIncomeType] += iAmount;
	}

	public void IncrementDiamondsEarnt(IncomeType iIncomeType, float iAmount)
	{
		if (iIncomeType != 0)
		{
			totalDiamondsEarnt += iAmount;
		}
		diamondsEarntType[(int)iIncomeType] += iAmount;
	}

	public void IncrementHeartsEarnt(IncomeType iIncomeType, float iAmount)
	{
		if (iIncomeType != 0)
		{
			totalHeartsEarnt += iAmount;
		}
		heartsEarntType[(int)iIncomeType] += iAmount;
	}

	public string GetFlurryKey()
	{
		string result = string.Empty;
		if (GameModel.IsIPhone())
		{
			result = ((!GameModel.IsRatedR()) ? "6FFDFSZ8DGJFZJMGDJKX" : "QXFQG9KGBM6DDN9J6FQX");
		}
		else if (GameModel.IsAndroid())
		{
			result = (GameModel.isAmazonAppStore ? ((!GameModel.IsRatedR()) ? "N3ND9M3B4M8VCJS6P4YX" : "5BV5PDD5XYQFF9JYGGTX") : ((!GameModel.IsRatedR()) ? "68BDTGNWFFB8TCYBR3SR" : "QC6T2XGRH6RZGBFDBPCD"));
		}
		return result;
	}

	private void LogFlurryEvent(string iEvent, bool iIsTimed)
	{
		PlayerInfo playerInfo = GameModel.instance.playerInfo;
		Dictionary<string, string> dictionary = new Dictionary<string, string>();
		dictionary.Add(FLURRY_PARAM_CURRENT_LEVEL, playerInfo.level.ToString());
		dictionary.Add(FLURRY_PARAM_WEAPONS_BOUGHT, playerInfo.totalWeaponsBought.ToString());
		dictionary.Add(FLURRY_PARAM_STAGES_UNLOCKED, playerInfo.stagesUnlocked.ToString());
		dictionary.Add(FLURRY_PARAM_KILLS, playerInfo.totalKillCount.ToString());
		FlurryAndroid.logEvent(iEvent, dictionary, iIsTimed);
	}

	public void LogFlurryLevelUp(int iLevel)
	{
		FlurryAndroid.endTimedEvent(FLURRY_EVENT_LEVEL_UP_PREFIX + (iLevel - 1));
		LogFlurryEvent(FLURRY_EVENT_LEVEL_UP_PREFIX + iLevel, iIsTimed: true);
	}

	public void LogFlurryUnlockStage(StageID iStageID)
	{
		LogFlurryEvent(FLURRY_EVENT_UNLOCK_STAGE_PREFIX + iStageID, iIsTimed: false);
	}

	public void LogFlurryCompleteObjective(ObjectiveID iObjectiveID)
	{
		LogFlurryEvent(FLURRY_EVENT_COMPLETE_OBJECTIVE_PREFIX + iObjectiveID, iIsTimed: false);
	}

	public void LogFlurryPlayTime(int iMinutes)
	{
		if (iMinutes <= 180 && (iMinutes == 3 || iMinutes == 5 || iMinutes == 10 || iMinutes == 15 || iMinutes == 30 || iMinutes == 45 || iMinutes == 60 || iMinutes == 90 || iMinutes == 120 || iMinutes == 180) && iMinutes > lastLoggedPlayTimeMinute)
		{
			lastLoggedPlayTimeMinute = iMinutes;
			LogFlurryEvent(FLURRY_EVENT_PLAY_TIME_PREFIX + iMinutes, iIsTimed: false);
		}
	}

	public void LogFlurryKillCount(int iCount)
	{
		if (iCount == 1 || iCount == 2 || iCount == 3 || iCount == 4 || iCount == 5 || iCount == 6 || iCount == 8 || iCount == 10 || iCount == 15 || iCount == 30 || iCount == 45 || iCount == 60 || iCount == 80 || iCount == 100 || iCount == 150 || iCount == 250 || iCount == 500 || iCount == 750 || iCount == 1000 || iCount == 5000)
		{
			LogFlurryEvent(FLURRY_EVENT_KILL_COUNT_PREFIX + iCount, iIsTimed: false);
		}
	}

	public void LogFlurryWeaponSelected(WeaponID iWeaponID)
	{
		LogFlurryEvent(FLURRY_EVENT_WEAPON_USE_PREFIX + iWeaponID, iIsTimed: true);
	}

	public void LogFlurryWeaponDeselected(WeaponID iWeaponID)
	{
		FlurryAndroid.endTimedEvent(FLURRY_EVENT_WEAPON_USE_PREFIX + iWeaponID);
	}
}
