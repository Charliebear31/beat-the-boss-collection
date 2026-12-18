using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class StatsModel : MonoBehaviour
{
	public static StatsModel instance;

	public static int MAX_IAP_TRACK_COUNT = 10;

	public static int IAP_CONVERT_TYPE_COUNT = Enum.GetNames(typeof(IAPConvertType)).Length;

	public static int INCOME_TYPE_COUNT = Enum.GetNames(typeof(IncomeType)).Length;

	public int lastLoggedPlayTimeMinute;

	private string FLURRY_PARAM_CURRENT_LEVEL = "FLURRY_PARAM_CURRENT_LEVEL";

	private string FLURRY_PARAM_IAP_TYPE = "FLURRY_PARAM_IAP_TYPE";

	private string FLURRY_PARAM_CONVERSION_TYPE = "FLURRY_PARAM_CONVERSION_TYPE";

	private string FLURRY_PARAM_CONVERSION_NOTE = "FLURRY_PARAM_CONVERSION_NOTE";

	private string FLURRY_EVENT_IAP_PURCHASE = "IAP_PURCHASE";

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

	public List<string> iapConvertTypeAndNote { get; private set; }

	public float totalCoinsEarnt { get; private set; }

	public float totalDiamondsEarnt { get; private set; }

	public float totalHeartsEarnt { get; private set; }

	public float[] coinsEarntType { get; private set; }

	public float[] diamondsEarntType { get; private set; }

	public float[] heartsEarntType { get; private set; }

	private void Awake()
	{
		instance = this;
		iapConvertTypeAndNote = new List<string>();
	}

	private void Start()
	{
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
		if (iConvertNote != null && iConvertNote != string.Empty)
		{
			iapConvertTypeAndNote.Add(iIAPConvertType.ToString() + "_" + iConvertNote);
		}
		else
		{
			iapConvertTypeAndNote.Add(iIAPConvertType.ToString());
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

	public void LogFlurryIAPPurhcase(IAPItem iIAPItem, IAPConvertType iIAPConvertType, string iConvertNote)
	{
		PlayerInfo playerInfo = GameModel.instance.playerModel.playerInfo;
		Dictionary<string, string> dictionary = new Dictionary<string, string>();
		dictionary.Add(FLURRY_PARAM_CURRENT_LEVEL, playerInfo.GetLevel().ToString());
		dictionary.Add(FLURRY_PARAM_IAP_TYPE, iIAPItem.ToString());
		dictionary.Add(FLURRY_PARAM_CONVERSION_TYPE, iIAPConvertType.ToString());
		dictionary.Add(FLURRY_PARAM_CONVERSION_NOTE, iIAPConvertType.ToString() + "_" + iConvertNote);
	}

	public void TestLogFlurryEvent()
	{
		Dictionary<string, string> dictionary = new Dictionary<string, string>();
		dictionary.Add(FLURRY_PARAM_CURRENT_LEVEL, "3");
	}

	public void TestLogFlurryEvent2()
	{
	}
}
