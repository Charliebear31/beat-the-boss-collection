using System;
using System.Collections;
using System.Collections.Generic;
using MiniJSON;
using UnityEngine;

public class InstantBattleModel : MonoBehaviour
{
	private const int BATTLE_1_HOUR_MIN = 10;

	private const int BATTLE_1_HOUR_MAX = 15;

	private const int BATTLE_2_OFFSET = 5;

	public bool battle1Done { get; private set; }

	public bool battle2Done { get; private set; }

	public int battle1Hour { get; private set; }

	public int battle2Hour { get; private set; }

	public string currentInstantBattle { get; private set; }

	private void Awake()
	{
		AdsModel.newDailyFreebiesUpdatedDelegate = (AdsModel.NewDailyFreebiesUpdatedDelegate)Delegate.Combine(AdsModel.newDailyFreebiesUpdatedDelegate, new AdsModel.NewDailyFreebiesUpdatedDelegate(NewDailyFreebiesUpdatedHandler));
		BossScript.bossDeathDelegate = (BossScript.BossDeathDelegate)Delegate.Combine(BossScript.bossDeathDelegate, new BossScript.BossDeathDelegate(BossDeathHandler));
		currentInstantBattle = "none";
	}

	private void Start()
	{
		StartCoroutine(CheckAndAddInstantBattleCrown());
	}

	private void Update()
	{
	}

	public void LoadFromJSON(string iJSONString)
	{
		if (iJSONString != null && iJSONString.Length > 0 && Json.Deserialize(iJSONString) is Dictionary<string, object> iDictionary)
		{
			battle1Hour = GHTool.GetIntFromDict("battle1Hour", iDictionary);
			battle2Hour = GHTool.GetIntFromDict("battle2Hour", iDictionary);
			battle1Done = GHTool.GetBoolFromDict("battle1Done", iDictionary);
			battle2Done = GHTool.GetBoolFromDict("battle2Done", iDictionary);
		}
	}

	public string GetJSONString()
	{
		Dictionary<string, object> dictionary = new Dictionary<string, object>();
		dictionary["battle1Hour"] = battle1Hour;
		dictionary["battle2Hour"] = battle2Hour;
		dictionary["battle1Done"] = battle1Done;
		dictionary["battle2Done"] = battle2Done;
		return Json.Serialize(dictionary);
	}

	private int GetInstantBattle1Hour(int iDayOfYear)
	{
		return iDayOfYear * 7 % 4 + 10;
	}

	private int GetInstantBattle2Hour(int iDayOfYear)
	{
		return GetInstantBattle1Hour(iDayOfYear) + 8;
	}

	private bool IsDuringBattle1Hour()
	{
		bool result = false;
		TimeSpan timeSpan = GetCurrentLocalInstantBattleDateTime().TimeOfDay - TimeSpan.FromHours(battle1Hour);
		if (timeSpan.TotalHours < 1.0 && timeSpan.TotalHours > 0.0)
		{
			result = true;
		}
		return result;
	}

	private bool IsDuringBattle2Hour()
	{
		bool result = false;
		TimeSpan timeSpan = GetCurrentLocalInstantBattleDateTime().TimeOfDay - TimeSpan.FromHours(battle2Hour);
		if (timeSpan.TotalHours < 1.0 && timeSpan.TotalHours > 0.0)
		{
			result = true;
		}
		return result;
	}

	public void AddCrownToBossByServer(float iCoinCount, float iDiamondCount)
	{
		PlayScene.instance.GetCurrentBoss().AddCrownToBoss(iCoinCount, iDiamondCount);
	}

	public void AddInstantBattleCrownToBoss(string iInstantBattleType)
	{
		if (iInstantBattleType == "instant_battle_1")
		{
			battle1Done = true;
		}
		else if (iInstantBattleType == "instant_battle_2")
		{
			battle2Done = true;
		}
		if (battle1Done && battle2Done)
		{
			PlayScene.instance.GetCurrentBoss().AddCrownToBoss(0f, GameModel.instance.serverVars.instantBattleDiamonds + GameModel.instance.serverVars.instantBattleBonusDiamonds);
		}
		else
		{
			PlayScene.instance.GetCurrentBoss().AddCrownToBoss(0f, GameModel.instance.serverVars.instantBattleDiamonds);
		}
		WebModel.instance.RequestReward("instant_battle", RequestRewardSuccessfulHander, RequestRewardFailedfulHander, iInstantBattleType);
	}

	private void RequestRewardSuccessfulHander(Dictionary<string, object> iResult, object iSenderID)
	{
		Debug.Log("GH: RequestRewardSuccessfulHander:" + Json.Serialize(iResult));
		int intFromDict = GHTool.GetIntFromDict("remaining", iResult);
		AdsModel.instance.SetDailyFreebieCountByServer("instant_battle", intFromDict);
	}

	private void RequestRewardFailedfulHander(string iErrorCode, string iErrorMessage, Dictionary<string, object> iResult, object iSenderID)
	{
		Debug.Log("GH: IAP RequestRewardFailedfulHander(" + iErrorCode + ")" + iErrorMessage);
		Debug.LogError("need to get error code");
		if (iErrorCode == WebModel.ERROR_CODE_REWARDS_CLAIMED)
		{
			string text = iSenderID.ToString();
			if (text == "instant_battle_1")
			{
				battle1Done = true;
			}
			else if (text == "instant_battle_2")
			{
				battle2Done = true;
			}
		}
	}

	public void TestForceDoInstantBattle(string iInstantBattleType)
	{
		currentInstantBattle = iInstantBattleType;
		if (iInstantBattleType == "instant_battle_1")
		{
			battle1Done = true;
		}
		else if (iInstantBattleType == "instant_battle_2")
		{
			battle2Done = true;
		}
		if (battle1Done && battle2Done)
		{
			PlayScene.instance.GetCurrentBoss().AddCrownToBoss(0f, GameModel.instance.serverVars.instantBattleDiamonds + GameModel.instance.serverVars.instantBattleBonusDiamonds);
		}
		else
		{
			PlayScene.instance.GetCurrentBoss().AddCrownToBoss(0f, GameModel.instance.serverVars.instantBattleDiamonds);
		}
	}

	private IEnumerator CheckAndAddInstantBattleCrown()
	{
		while (true)
		{
			if (GameModel.isTestMode)
			{
				yield return new WaitForSeconds(1f);
			}
			else
			{
				yield return new WaitForSeconds(10f);
			}
			if (!GameModel.instance.isConnectedToGHServer)
			{
				continue;
			}
			if (currentInstantBattle == "none")
			{
				if (IsDuringBattle1Hour() && !battle1Done && AdsModel.instance.dailyInstantBattleCount > 0)
				{
					currentInstantBattle = "instant_battle_1";
				}
				else if (IsDuringBattle2Hour() && !battle2Done && AdsModel.instance.dailyInstantBattleCount > 0)
				{
					currentInstantBattle = "instant_battle_2";
				}
				if (currentInstantBattle != "none" && GameModel.instance.playerModel.playerInfo.GetLevel() >= GHConst.LEVEL_TO_UNLOCK_CROWN_BOSS)
				{
					HUD.instance.ShowInstantCrownBossButton();
				}
			}
			else if (!IsDuringBattle1Hour() && !IsDuringBattle2Hour())
			{
				HUD.instance.HideInstantCrownBossButton();
				currentInstantBattle = "none";
			}
		}
	}

	public void InstantBattleAccepted()
	{
		if (currentInstantBattle == "instant_battle_1" || currentInstantBattle == "instant_battle_2")
		{
			AddInstantBattleCrownToBoss(currentInstantBattle);
		}
	}

	public string GetTodayInstantBattleInfo()
	{
		string empty = string.Empty;
		int num = 5;
		int dayOfYear = GetCurrentLocalInstantBattleDateTime().DayOfYear;
		string text = GHTool.ShowTimeSpanHoursMinutesAMPM(TimeSpan.FromHours(GetInstantBattle1Hour(dayOfYear))) + " - " + GHTool.ShowTimeSpanHoursMinutesAMPM(TimeSpan.FromHours(GetInstantBattle1Hour(dayOfYear) + 1));
		string text2 = GHTool.ShowTimeSpanHoursMinutesAMPM(TimeSpan.FromHours(GetInstantBattle2Hour(dayOfYear))) + " - " + GHTool.ShowTimeSpanHoursMinutesAMPM(TimeSpan.FromHours(GetInstantBattle2Hour(dayOfYear) + 1));
		return text + " (" + num + " " + Localization.GetDiamondString(num) + ")\n" + text2 + " (" + num + " " + Localization.GetDiamondString(num) + ")\n" + Localization.GetLocalizedString(232);
	}

	public string GetTodayInstantBattleInfo2()
	{
		string empty = string.Empty;
		int dayOfYear = GetCurrentLocalInstantBattleDateTime().DayOfYear;
		empty = GHTool.ShowTimeSpanHoursMinutesAMPM(TimeSpan.FromHours(GetInstantBattle1Hour(dayOfYear))) + " - " + GHTool.ShowTimeSpanHoursMinutesAMPM(TimeSpan.FromHours(GetInstantBattle1Hour(dayOfYear) + 1)) + "\n " + GHTool.ShowTimeSpanHoursMinutesAMPM(TimeSpan.FromHours(GetInstantBattle2Hour(dayOfYear))) + " - " + GHTool.ShowTimeSpanHoursMinutesAMPM(TimeSpan.FromHours(GetInstantBattle2Hour(dayOfYear) + 1));
		int level = GameModel.instance.playerModel.playerInfo.GetLevel();
		if (level < GHConst.LEVEL_TO_UNLOCK_CROWN_BOSS)
		{
			empty = "\n" + Localization.GetLocalizedString(184);
		}
		return empty;
	}

	public void NewDailyFreebiesUpdatedHandler()
	{
		Debug.Log("GH: Got new instant battle time!");
		if (AdsModel.instance.dailyInstantBattleCount >= 1)
		{
			battle2Done = false;
		}
		if (AdsModel.instance.dailyInstantBattleCount >= 2)
		{
			battle1Done = false;
		}
		battle1Hour = GetInstantBattle1Hour(GetCurrentLocalInstantBattleDateTime().DayOfYear);
		battle2Hour = GetInstantBattle2Hour(GetCurrentLocalInstantBattleDateTime().DayOfYear);
	}

	public void SetLocalNotifications()
	{
		if (GameModel.instance.playerModel.playerInfo.GetLevel() < GHConst.LEVEL_TO_UNLOCK_CROWN_BOSS)
		{
			return;
		}
		int num = 3;
		int[] array = new int[num];
		int[] array2 = new int[3] { 0, 1, 7 };
		int hour = GetCurrentLocalInstantBattleDateTime().Hour;
		int instantBattle1Hour = GetInstantBattle1Hour(GetCurrentLocalInstantBattleDateTime().DayOfYear);
		int instantBattle2Hour = GetInstantBattle2Hour(GetCurrentLocalInstantBattleDateTime().DayOfYear);
		if (hour < instantBattle1Hour)
		{
			array[0] = instantBattle1Hour;
		}
		else if (hour < instantBattle2Hour)
		{
			array[0] = instantBattle2Hour;
		}
		else
		{
			array[0] = -1;
		}
		array[1] = GetInstantBattle1Hour(GetCurrentLocalInstantBattleDateTime().DayOfYear + array2[1]);
		array[2] = GetInstantBattle1Hour(GetCurrentLocalInstantBattleDateTime().DayOfYear + array2[2]);
		for (int i = 0; i < num; i++)
		{
			if (array[i] >= 0)
			{
				TimeSpan timeSpan = TimeSpan.FromDays(array2[i]) - GetCurrentLocalInstantBattleDateTime().TimeOfDay + TimeSpan.FromHours(array[i]);
				string iText = Localization.GetLocalizedString(158) + ": " + GHTool.ShowTimeSpanHoursMinutesAMPM(TimeSpan.FromHours(array[i])) + "-" + GHTool.ShowTimeSpanHoursMinutesAMPM(TimeSpan.FromHours(array[i] + 1)) + ".";
				string localizedString = Localization.GetLocalizedString(169);
				GHTool.DoLocalNotification((int)timeSpan.TotalSeconds, iText, localizedString, i);
			}
		}
	}

	private void BossDeathHandler(bool iIsDramaticKill, WeaponID iWeaponID, BodyPart iBodyPart, bool iHadCrown)
	{
		if (!iHadCrown)
		{
			return;
		}
		Debug.Log("BossDeathHandler in InstantBattle. currentInstantBattle:" + currentInstantBattle + ", battle1Done:" + battle1Done + ", battle2Done:" + battle2Done);
		string text = string.Empty;
		if (currentInstantBattle == "instant_battle_1")
		{
			HUD.instance.narrator.PlayMessage(NarratorMessageID.InstantBattle1);
			int dayOfYear = GetCurrentLocalInstantBattleDateTime().DayOfYear;
			text = Localization.GetLocalizedString(177) + Localization.GetLocalizedString(178);
			text = GHTool.ReplaceStringInString(text, "(number)", GameModel.instance.serverVars.instantBattleDiamonds + string.Empty);
			text = GHTool.ReplaceStringInString(text, "(nouns)", Localization.GetDiamondString(10f));
			text = GHTool.ReplaceStringInString(text, "(time)", GHTool.ShowTimeSpanHoursMinutesAMPM(TimeSpan.FromHours(GetInstantBattle2Hour(dayOfYear))));
		}
		else if (currentInstantBattle == "instant_battle_2")
		{
			if (battle1Done)
			{
				text = Localization.GetLocalizedString(179) + " " + Localization.GetLocalizedString(177);
				text = GHTool.ReplaceStringInString(text, "(number)", GameModel.instance.serverVars.instantBattleDiamonds + string.Empty);
				text = GHTool.ReplaceStringInString(text, "(nouns)", Localization.GetDiamondString(10f));
			}
			else
			{
				text = Localization.GetLocalizedString(1) + ". " + Localization.GetLocalizedString(177);
				text = GHTool.ReplaceStringInString(text, "(number)", GameModel.instance.serverVars.instantBattleDiamonds + string.Empty);
				text = GHTool.ReplaceStringInString(text, "(nouns)", Localization.GetDiamondString(10f));
			}
		}
		HUD.instance.narrator.PlayMessage(text);
		currentInstantBattle = "none";
	}

	private DateTime GetCurrentLocalInstantBattleDateTime()
	{
		return DateTime.Now;
	}
}
