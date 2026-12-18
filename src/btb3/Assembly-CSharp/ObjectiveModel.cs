using System;
using System.Collections;
using System.Collections.Generic;
using MiniJSON;
using UnityEngine;

public class ObjectiveModel : MonoBehaviour
{
	private static ObjectiveModel sharedInstance;

	private Dictionary<ObjectiveID, ObjectiveInfo> allObjectiveInfo = new Dictionary<ObjectiveID, ObjectiveInfo>();

	private List<ObjectiveID> orderOfObjective = new List<ObjectiveID>();

	private List<ObjectiveID> bossKillObjective = new List<ObjectiveID>();

	private List<ObjectiveID> weaponCustomizationObjective = new List<ObjectiveID>();

	private List<ObjectiveID> moneyObjective = new List<ObjectiveID>();

	private List<ObjectiveID> bossWakeUpObjective = new List<ObjectiveID>();

	private List<ObjectiveID> weaponUpgradeObjective = new List<ObjectiveID>();

	public static ObjectiveModel instance => sharedInstance;

	public ObjectiveID objectiveA { get; private set; }

	public ObjectiveID objectiveB { get; private set; }

	public ObjectiveID objectiveC { get; private set; }

	public ObjectiveID newestObjective { get; private set; }

	public int numCollectedObjective { get; private set; }

	public int savedNumObjective { get; private set; }

	public int totalNumObjective { get; private set; }

	public int prestigeModeCount { get; private set; }

	private void Awake()
	{
		sharedInstance = this;
	}

	private void Start()
	{
		PlayerInfo.updateMultiplierDelegate = (PlayerInfo.UpdateMultiplierDelegate)Delegate.Combine(PlayerInfo.updateMultiplierDelegate, new PlayerInfo.UpdateMultiplierDelegate(CheckCoinMultiObjective));
	}

	public void InitializeObjectiveModel(string iJSONString)
	{
		Dictionary<string, int> objectivesFromJSON = GetObjectivesFromJSON(iJSONString);
		if (objectivesFromJSON.ContainsKey("savedNumObjective"))
		{
			savedNumObjective = objectivesFromJSON["savedNumObjective"];
		}
		else
		{
			Debug.Log("CANT FIND savedNumObjective");
		}
		if (objectivesFromJSON.ContainsKey("prestigeModeCount"))
		{
			prestigeModeCount = objectivesFromJSON["prestigeModeCount"];
		}
		else
		{
			prestigeModeCount = 0;
		}
		numCollectedObjective = 0;
		int num = 0;
		string path = "Documents/ObjectiveInfo";
		TextAsset textAsset = (TextAsset)Resources.Load(path, typeof(TextAsset));
		if (textAsset == null)
		{
			Debug.LogError("Can't load ObjectiveInfo.txt");
		}
		string text = textAsset.text;
		string[] array = text.Split('\n');
		bool flag = false;
		if (!GameModel.isTestMode)
		{
			flag = false;
		}
		string text2 = "New Objective IDs\nNone,";
		for (int i = 1; i < array.Length; i++)
		{
			string text3 = array[i];
			if (text3.Trim() == string.Empty)
			{
				continue;
			}
			string[] array2 = GHTool.ParseRow(text3);
			if (array2[0].Trim() == "*" || array2[0].Trim() == string.Empty)
			{
				continue;
			}
			int result = 0;
			int.TryParse(array2[8], out result);
			if (prestigeModeCount > 0 && result == 0)
			{
				continue;
			}
			string text4 = array2[0].Trim();
			if (flag)
			{
				text2 = text2 + "\n\t" + text4 + ",";
			}
			object @enum = GHTool.GetEnum(typeof(ObjectiveID), text4);
			if (@enum == null)
			{
				Debug.LogWarning(text4 + " is not found in GHConst.ObjectiveID");
				continue;
			}
			ObjectiveID objectiveID = (ObjectiveID)@enum;
			orderOfObjective.Add(objectiveID);
			string text5 = array2[1].Trim();
			@enum = GHTool.GetEnum(typeof(ObjectiveCategory), text5);
			if (@enum == null)
			{
				Debug.LogWarning(text5 + " is not found in GHConst.ObjectiveCategory");
				continue;
			}
			ObjectiveCategory objectiveCategory = (ObjectiveCategory)@enum;
			switch (objectiveCategory)
			{
			case ObjectiveCategory.BossKill:
				bossKillObjective.Add(objectiveID);
				break;
			case ObjectiveCategory.WeaponCustomization:
				weaponCustomizationObjective.Add(objectiveID);
				break;
			case ObjectiveCategory.Money:
				moneyObjective.Add(objectiveID);
				break;
			}
			if (objectiveCategory == ObjectiveCategory.BossWakeUp)
			{
				bossWakeUpObjective.Add(objectiveID);
			}
			if (objectiveCategory == ObjectiveCategory.WeaponUpgrade)
			{
				weaponUpgradeObjective.Add(objectiveID);
			}
			int result2 = 0;
			int result3 = 0;
			int result4 = 0;
			int result5 = 0;
			int result6 = 0;
			int.TryParse(array2[2], out result2);
			int.TryParse(array2[3], out result3);
			int.TryParse(array2[4], out result4);
			int.TryParse(array2[5], out result5);
			int.TryParse(array2[7], out result6);
			int iRewardCoin = result2;
			int iRewardDiamond = result3;
			int iRewardHeart = result4;
			int iRewardXP = result5;
			int num2 = Convert.ToInt32(array2[6]);
			if (num2 > 1 && prestigeModeCount > 0)
			{
				num2 = (int)((float)num2 * (1f + 0.1f * (float)prestigeModeCount));
			}
			int iSkipDiamond = result6;
			string text6 = array2[9].Trim();
			WeaponID iWeapon = WeaponID.None;
			@enum = GHTool.GetEnum(typeof(WeaponID), text6);
			if (@enum != null)
			{
				iWeapon = (WeaponID)@enum;
			}
			else if (text6.Length > 1)
			{
				Debug.LogError("CRITICAL BUG: \"" + text6 + "\" in ObjectiveInfo.txt isn't a valid weapon id.");
			}
			string[] array3 = new string[GHConst.LANGUAGE_COUNT];
			for (int j = 0; j < GHConst.LANGUAGE_COUNT; j++)
			{
				array3[j] = array2[j * 2 + 10].Trim();
			}
			string[] array4 = new string[GHConst.LANGUAGE_COUNT];
			for (int k = 0; k < GHConst.LANGUAGE_COUNT; k++)
			{
				array4[k] = array2[k * 2 + 11].Trim();
			}
			ObjectiveState iObjectiveState = ObjectiveState.Hidden;
			int num3 = 0;
			if (objectivesFromJSON.Count == 0)
			{
				switch (num)
				{
				case 0:
					objectiveA = objectiveID;
					iObjectiveState = ObjectiveState.InProgress;
					break;
				case 1:
					objectiveB = objectiveID;
					iObjectiveState = ObjectiveState.InProgress;
					break;
				case 2:
					objectiveC = objectiveID;
					iObjectiveState = ObjectiveState.InProgress;
					break;
				}
				num++;
			}
			else if (objectivesFromJSON.ContainsKey(objectiveID.ToString()))
			{
				num3 = objectivesFromJSON[objectiveID.ToString()];
				if (num3 < num2)
				{
					iObjectiveState = ((num3 < 0) ? ObjectiveState.Hidden : ObjectiveState.InProgress);
				}
				else
				{
					num3 = num2;
					iObjectiveState = ObjectiveState.Complete;
				}
				switch (num)
				{
				case 0:
					objectiveA = objectiveID;
					break;
				case 1:
					objectiveB = objectiveID;
					break;
				case 2:
					objectiveC = objectiveID;
					break;
				}
				num++;
			}
			ObjectiveInfo objectiveInfo = new ObjectiveInfo(objectiveID, objectiveCategory, iObjectiveState, array3, array4, iRewardCoin, iRewardDiamond, iRewardHeart, iRewardXP, num3, num2, iSkipDiamond, result, iWeapon);
			allObjectiveInfo.Add(objectiveInfo.objectiveID, objectiveInfo);
		}
		if (flag)
		{
			Debug.LogError(text2);
		}
		totalNumObjective = orderOfObjective.Count;
		if (!objectivesFromJSON.ContainsKey("savedNumObjective"))
		{
			savedNumObjective = totalNumObjective;
		}
		CheckForNewObjectives();
		SetNumCollectedObjectivesAfterLoadedSaveFile();
		InitChecks();
	}

	private void SetNumCollectedObjectivesAfterLoadedSaveFile()
	{
		numCollectedObjective = GetNextIndex();
		if (objectiveA != 0 && allObjectiveInfo[objectiveA].objectiveState != ObjectiveState.Hidden)
		{
			numCollectedObjective--;
		}
		if (objectiveB != 0 && allObjectiveInfo[objectiveB].objectiveState != ObjectiveState.Hidden)
		{
			numCollectedObjective--;
		}
		if (objectiveC != 0 && allObjectiveInfo[objectiveC].objectiveState != ObjectiveState.Hidden)
		{
			numCollectedObjective--;
		}
	}

	private void CheckForNewObjectives()
	{
		if (!allObjectiveInfo.ContainsKey(objectiveA) || allObjectiveInfo[objectiveA].currentProgress < 0)
		{
			ObjectiveID nextObjectiveID = GetNextObjectiveID();
			if (nextObjectiveID != 0)
			{
				if (objectiveA != 0 && allObjectiveInfo.ContainsKey(objectiveA))
				{
					allObjectiveInfo[objectiveA].SetProgress(0);
				}
				objectiveA = nextObjectiveID;
				StartCoroutine(StartObjectiveSoon(objectiveA));
			}
		}
		if (!allObjectiveInfo.ContainsKey(objectiveB) || allObjectiveInfo[objectiveB].currentProgress < 0)
		{
			ObjectiveID nextObjectiveID2 = GetNextObjectiveID();
			if (nextObjectiveID2 != 0)
			{
				if (objectiveB != 0 && allObjectiveInfo.ContainsKey(objectiveB))
				{
					allObjectiveInfo[objectiveB].SetProgress(0);
				}
				objectiveB = nextObjectiveID2;
				StartCoroutine(StartObjectiveSoon(objectiveB));
			}
		}
		if (allObjectiveInfo.ContainsKey(objectiveC) && allObjectiveInfo[objectiveC].currentProgress >= 0)
		{
			return;
		}
		ObjectiveID nextObjectiveID3 = GetNextObjectiveID();
		if (nextObjectiveID3 != 0)
		{
			if (objectiveC != 0 && allObjectiveInfo.ContainsKey(objectiveC))
			{
				allObjectiveInfo[objectiveC].SetProgress(0);
			}
			objectiveC = nextObjectiveID3;
			StartCoroutine(StartObjectiveSoon(objectiveC));
		}
	}

	private IEnumerator StartObjectiveSoon(ObjectiveID iObjectiveID)
	{
		yield return new WaitForSeconds(0.5f);
		if (allObjectiveInfo.ContainsKey(iObjectiveID))
		{
			allObjectiveInfo[iObjectiveID].StartObjective();
		}
	}

	public Dictionary<string, int> GetObjectivesFromJSON(string iJSONString)
	{
		Dictionary<string, object> dictionary = Json.Deserialize(iJSONString) as Dictionary<string, object>;
		Dictionary<string, int> result = new Dictionary<string, int>();
		if (dictionary != null && dictionary.ContainsKey("savedObjectives"))
		{
			result = GHTool.ConvertToIntDictionary(dictionary["savedObjectives"] as Dictionary<string, object>);
		}
		return result;
	}

	public string GetJSONObjectives()
	{
		Dictionary<string, object> dictionary = new Dictionary<string, object>();
		if (allObjectiveInfo == null || allObjectiveInfo.Count < 1)
		{
			dictionary[string.Concat(objectiveA, string.Empty)] = 0;
			dictionary[string.Concat(objectiveB, string.Empty)] = 0;
			dictionary[string.Concat(objectiveC, string.Empty)] = 0;
		}
		else
		{
			if (allObjectiveInfo.ContainsKey(objectiveA))
			{
				dictionary[objectiveA.ToString()] = allObjectiveInfo[objectiveA].currentProgress;
			}
			else
			{
				dictionary[objectiveA.ToString()] = 0;
			}
			if (allObjectiveInfo.ContainsKey(objectiveB))
			{
				dictionary[objectiveB.ToString()] = allObjectiveInfo[objectiveB].currentProgress;
			}
			else
			{
				dictionary[objectiveB.ToString()] = 0;
			}
			if (allObjectiveInfo.ContainsKey(objectiveC))
			{
				dictionary[objectiveC.ToString()] = allObjectiveInfo[objectiveC].currentProgress;
			}
			else
			{
				dictionary[objectiveC.ToString()] = 0;
			}
		}
		dictionary["savedNumObjective"] = totalNumObjective;
		dictionary["prestigeModeCount"] = prestigeModeCount;
		Dictionary<string, object> dictionary2 = new Dictionary<string, object>();
		dictionary2["savedObjectives"] = dictionary;
		return Json.Serialize(dictionary2);
	}

	public void ResetObjectiveForPrestige()
	{
		prestigeModeCount++;
		numCollectedObjective = 0;
		for (int i = 0; i < orderOfObjective.Count; i++)
		{
			ObjectiveInfo objectiveInfo = allObjectiveInfo[orderOfObjective[i]];
			if (objectiveInfo.prestigeMode != 1)
			{
				orderOfObjective.RemoveAt(i);
				allObjectiveInfo.Remove(objectiveInfo.objectiveID);
				continue;
			}
			int totalProgress = objectiveInfo.totalProgress;
			totalProgress = (int)((float)totalProgress * (1f + 0.1f * (float)prestigeModeCount));
			objectiveInfo.UpdateTotalProgress(totalProgress);
			objectiveInfo.HideObjective();
			objectiveInfo.SetProgress(0);
		}
		objectiveA = orderOfObjective[0];
		allObjectiveInfo[objectiveA].StartObjective();
		objectiveB = orderOfObjective[1];
		allObjectiveInfo[objectiveB].StartObjective();
		objectiveC = orderOfObjective[2];
		allObjectiveInfo[objectiveC].StartObjective();
	}

	public bool PayToSkipObjective(ObjectiveID iObjectiveID)
	{
		ObjectiveInfo objectiveInfo = GetObjectiveInfo(iObjectiveID);
		bool flag = false;
		if (objectiveInfo.objectiveState == ObjectiveState.InProgress)
		{
			flag = IAPController.instance.CheckIfHaveEnoughToSpend(iIsDiamond: true, objectiveInfo.skipDiamond, IAPConvertType.ObjectiveSkip, iObjectiveID.ToString());
		}
		else
		{
			Debug.Log("This Objective is Not skippable at this time");
		}
		if (flag)
		{
			GameModel.instance.SpendDiamonds(objectiveInfo.skipDiamond);
		}
		return flag;
	}

	public ObjectiveID SkipObjective(ObjectiveID iObjectiveID)
	{
		numCollectedObjective++;
		ObjectiveInfo objectiveInfo = GetObjectiveInfo(iObjectiveID);
		ObjectiveID nextObjectiveID = GetNextObjectiveID();
		if (nextObjectiveID != 0)
		{
			objectiveInfo.SkipObjective(setAsLast: false);
			allObjectiveInfo[nextObjectiveID].StartObjective();
		}
		else
		{
			objectiveInfo.SkipObjective(setAsLast: true);
		}
		UpdateCurrentObjectives(objectiveInfo.objectiveID, nextObjectiveID);
		return nextObjectiveID;
	}

	public ObjectiveID CollectObjective(ObjectiveID iObjectiveID)
	{
		numCollectedObjective++;
		ObjectiveInfo objectiveInfo = GetObjectiveInfo(iObjectiveID);
		if (objectiveInfo.rewardCoin > 0)
		{
			GameModel.instance.AddCoins(objectiveInfo.rewardCoin, IncomeType.Objective);
		}
		if (objectiveInfo.rewardDiamond > 0)
		{
			GameModel.instance.AddDiamonds(objectiveInfo.rewardDiamond, IncomeType.Objective);
		}
		if (objectiveInfo.rewardHeart > 0)
		{
			GameModel.instance.AddHearts(objectiveInfo.rewardHeart, IncomeType.Objective);
		}
		if (objectiveInfo.rewardXP > 0)
		{
			GameModel.instance.AddXP(objectiveInfo.rewardXP);
		}
		ObjectiveID nextObjectiveID = GetNextObjectiveID();
		if (nextObjectiveID != 0)
		{
			objectiveInfo.CollectObjective(setAsLast: false);
			MonoBehaviour.print(nextObjectiveID);
			allObjectiveInfo[nextObjectiveID].StartObjective();
		}
		else
		{
			objectiveInfo.CollectObjective(setAsLast: true);
		}
		UpdateCurrentObjectives(objectiveInfo.objectiveID, nextObjectiveID);
		return nextObjectiveID;
	}

	private bool UpdateCurrentObjectives(ObjectiveID replacee, ObjectiveID replacer)
	{
		if (replacer == ObjectiveID.None)
		{
			newestObjective = ObjectiveID.None;
			return false;
		}
		if (replacee == objectiveA)
		{
			objectiveA = replacer;
			newestObjective = objectiveA;
			return true;
		}
		if (replacee == objectiveB)
		{
			objectiveB = replacer;
			newestObjective = objectiveB;
			return true;
		}
		if (replacee == objectiveC)
		{
			objectiveC = replacer;
			newestObjective = objectiveC;
			return true;
		}
		return false;
	}

	public ObjectiveInfo GetObjectiveInfo(ObjectiveID iObjectiveID)
	{
		if (allObjectiveInfo.ContainsKey(iObjectiveID))
		{
			return allObjectiveInfo[iObjectiveID];
		}
		Debug.Log("This Objective is not in allObjectiveInfo");
		return null;
	}

	private void TryAndSetProgress(ObjectiveID iObjectiveID, int iProgress)
	{
		if (allObjectiveInfo.ContainsKey(iObjectiveID) && GameModel.instance.playerModel.playerInfo.GetLevel() >= GHConst.LEVEL_TO_UNLOCK_OBJECTIVES && allObjectiveInfo[iObjectiveID].objectiveState == ObjectiveState.InProgress)
		{
			allObjectiveInfo[iObjectiveID].SetProgress(iProgress);
			GameModel.instance.saveModel.SetNeedToSaveObjectiveModel();
		}
	}

	private void TryAndAddProgress(ObjectiveID iObjectiveID, int iProgress)
	{
		if (allObjectiveInfo.ContainsKey(iObjectiveID) && GameModel.instance.playerModel.playerInfo.GetLevel() >= GHConst.LEVEL_TO_UNLOCK_OBJECTIVES && allObjectiveInfo[iObjectiveID].objectiveState == ObjectiveState.InProgress)
		{
			allObjectiveInfo[iObjectiveID].AddProgress(iProgress);
			GameModel.instance.saveModel.SetNeedToSaveObjectiveModel();
		}
	}

	private void TryAndResetProgress(ObjectiveID iObjectiveID)
	{
		if (allObjectiveInfo.ContainsKey(iObjectiveID) && allObjectiveInfo[iObjectiveID].objectiveState == ObjectiveState.InProgress)
		{
			allObjectiveInfo[iObjectiveID].SetProgress(0);
		}
	}

	private ObjectiveID GetNextObjectiveID()
	{
		ObjectiveID result = ObjectiveID.None;
		int nextIndex = GetNextIndex();
		if (nextIndex < orderOfObjective.Count)
		{
			result = orderOfObjective[nextIndex];
		}
		else
		{
			Debug.Log("There are no more Objectives");
		}
		return result;
	}

	public int GetNextIndex()
	{
		int num = orderOfObjective.IndexOf(objectiveA);
		int num2 = orderOfObjective.IndexOf(objectiveB);
		if (num2 > num)
		{
			num = num2;
		}
		num2 = orderOfObjective.IndexOf(objectiveC);
		if (num2 > num)
		{
			num = num2;
		}
		return num + 1;
	}

	public void InitChecks()
	{
		CheckLevelObjectives(GameModel.instance.playerModel.playerInfo.GetLevel());
		CheckOwnedBossObjectives(GameModel.instance.bossModel.allUserBossCustomizations.Count);
		CheckOwnedUpgradesObjectives(GameModel.instance.playerModel.playerInfo.totalWeaponsUpgraded);
		CheckCoinMultiObjective(0.0, GameModel.instance.playerModel.playerInfo.GetMultiplierAsInt());
	}

	public void CheckLevelObjectives(int currentLevel)
	{
		TryAndSetProgress(ObjectiveID.ObjLevel6, currentLevel);
		TryAndSetProgress(ObjectiveID.ObjLevel10, currentLevel);
		TryAndSetProgress(ObjectiveID.ObjLevel20, currentLevel);
		TryAndSetProgress(ObjectiveID.ObjLevel30, currentLevel);
		TryAndSetProgress(ObjectiveID.ObjLevel40, currentLevel);
		TryAndSetProgress(ObjectiveID.ObjLevel50, currentLevel);
		TryAndSetProgress(ObjectiveID.ObjLevel60, currentLevel);
	}

	public void CheckOwnedBossObjectives(int currentOwn)
	{
		TryAndSetProgress(ObjectiveID.ObjOwnBoss1, currentOwn);
		TryAndSetProgress(ObjectiveID.ObjOwnBoss2, currentOwn);
		TryAndSetProgress(ObjectiveID.ObjOwnBoss3, currentOwn);
	}

	public void CheckCoinMultiObjective(double currentMulti, int currentIntMulti)
	{
		TryAndSetProgress(ObjectiveID.ObjMulti1, currentIntMulti);
		TryAndSetProgress(ObjectiveID.ObjMulti2, currentIntMulti);
		TryAndSetProgress(ObjectiveID.ObjMulti3, currentIntMulti);
		TryAndSetProgress(ObjectiveID.ObjMulti4, currentIntMulti);
		TryAndSetProgress(ObjectiveID.ObjMulti5, currentIntMulti);
	}

	public void CheckOwnedUpgradesObjectives(int currentNumUpgrades)
	{
		TryAndSetProgress(ObjectiveID.ObjOwnWeapon1, currentNumUpgrades);
		TryAndSetProgress(ObjectiveID.ObjOwnWeapon2, currentNumUpgrades);
		TryAndSetProgress(ObjectiveID.ObjOwnWeapon3, currentNumUpgrades);
		TryAndSetProgress(ObjectiveID.ObjOwnWeapon4, currentNumUpgrades);
		TryAndSetProgress(ObjectiveID.ObjOwnWeapon5, currentNumUpgrades);
	}

	public void AddToBossKillObjectives()
	{
		foreach (ObjectiveID item in bossKillObjective)
		{
			TryAndAddProgress(item, 1);
		}
	}

	public void AddToWeaponCustomizationObjectives()
	{
		foreach (ObjectiveID item in weaponCustomizationObjective)
		{
			TryAndAddProgress(item, 1);
		}
	}

	public void AddToMoneyObjectives(float iAmount)
	{
		if (iAmount <= 0f)
		{
			return;
		}
		foreach (ObjectiveID item in moneyObjective)
		{
			TryAndAddProgress(item, (int)iAmount);
		}
	}

	public void AddToBossWakeUpObjectives()
	{
		foreach (ObjectiveID item in bossWakeUpObjective)
		{
			TryAndAddProgress(item, 1);
		}
	}

	public void AddToWeaponUpgradeObjectives()
	{
		foreach (ObjectiveID item in weaponUpgradeObjective)
		{
			TryAndAddProgress(item, 1);
		}
	}

	public void AddToScratchObjectives(ObjectiveID iID)
	{
		TryAndAddProgress(iID, 1);
	}

	public void AddToCrownObjectives(ObjectiveID iID)
	{
		TryAndAddProgress(iID, 1);
	}

	public void AddToDamageObjective(ObjectiveID iID, int iProgress)
	{
		TryAndAddProgress(iID, iProgress);
	}

	public void AddToTutorialObjective(ObjectiveID iID, int iProgress)
	{
		TryAndAddProgress(iID, iProgress);
	}

	public void AddToBossCustomizationObjective(ObjectiveID iID, int iProgress)
	{
		TryAndAddProgress(iID, iProgress);
	}

	public void AddToObjective(ObjectiveID iID, int iProgress)
	{
		TryAndAddProgress(iID, iProgress);
	}

	public void AddToWeaponKillObjective(WeaponID iID, int iProgress)
	{
		switch (iID)
		{
		case WeaponID.PotatoLauncher:
			TryAndAddProgress(ObjectiveID.ObjEasyWeapon1, iProgress);
			break;
		case WeaponID.BowAndArrow:
			TryAndAddProgress(ObjectiveID.ObjEasyWeapon2, iProgress);
			break;
		case WeaponID.HandSlap:
			TryAndAddProgress(ObjectiveID.ObjEasyWeapon3, iProgress);
			break;
		case WeaponID.Shovel:
			TryAndAddProgress(ObjectiveID.ObjEasyWeapon4, iProgress);
			break;
		case WeaponID.ForceLightning:
			TryAndAddProgress(ObjectiveID.ObjEasyWeapon5, iProgress);
			break;
		case WeaponID.AUG:
			TryAndAddProgress(ObjectiveID.ObjEasyWeapon6, iProgress);
			break;
		case WeaponID.Coffee:
			TryAndAddProgress(ObjectiveID.ObjEasyWeapon7, iProgress);
			break;
		case WeaponID.Molotov:
			TryAndAddProgress(ObjectiveID.ObjEasyWeapon8, iProgress);
			break;
		case WeaponID.ThrowingSai:
			TryAndAddProgress(ObjectiveID.ObjEasyWeapon9, iProgress);
			break;
		case WeaponID.SqueakyHammer:
			TryAndAddProgress(ObjectiveID.ObjEasyWeapon10, iProgress);
			break;
		case WeaponID.Blowfish:
			TryAndAddProgress(ObjectiveID.ObjEasyWeapon11, iProgress);
			break;
		case WeaponID.AK74U:
			TryAndAddProgress(ObjectiveID.ObjEasyWeapon12, iProgress);
			break;
		case WeaponID.Dessert:
			TryAndAddProgress(ObjectiveID.ObjEasyWeapon13, iProgress);
			break;
		case WeaponID.StickyBomb:
			TryAndAddProgress(ObjectiveID.ObjEasyWeapon14, iProgress);
			break;
		case WeaponID.ForeignFood:
			TryAndAddProgress(ObjectiveID.ObjEasyWeapon15, iProgress);
			break;
		case WeaponID.Toothpick:
			TryAndAddProgress(ObjectiveID.ObjEasyWeapon16, iProgress);
			break;
		case WeaponID.HomingMissile:
			TryAndAddProgress(ObjectiveID.ObjEasyWeapon17, iProgress);
			break;
		case WeaponID.TennisRacket:
			TryAndAddProgress(ObjectiveID.ObjEasyWeapon18, iProgress);
			break;
		case WeaponID.WoodenCrate:
			TryAndAddProgress(ObjectiveID.ObjEasyWeapon19, iProgress);
			break;
		case WeaponID.TimeBomb:
			TryAndAddProgress(ObjectiveID.ObjEasyWeapon20, iProgress);
			break;
		case WeaponID.Slingshot:
			TryAndAddProgress(ObjectiveID.ObjEasyWeapon21, iProgress);
			break;
		case WeaponID.SardineGun:
			TryAndAddProgress(ObjectiveID.ObjEasyWeapon22, iProgress);
			break;
		case WeaponID.SnowballGun:
			TryAndAddProgress(ObjectiveID.ObjEasyWeapon23, iProgress);
			break;
		case WeaponID.F2000:
			TryAndAddProgress(ObjectiveID.ObjEasyWeapon24, iProgress);
			break;
		case WeaponID.M4A1SOPMOD:
			TryAndAddProgress(ObjectiveID.ObjEasyWeapon25, iProgress);
			break;
		case WeaponID.HK417:
			TryAndAddProgress(ObjectiveID.ObjEasyWeapon26, iProgress);
			break;
		case WeaponID.Grenade:
			TryAndAddProgress(ObjectiveID.ObjEasyWeapon27, iProgress);
			break;
		case WeaponID.M16A2:
			TryAndAddProgress(ObjectiveID.ObjEasyWeapon28, iProgress);
			break;
		case WeaponID.Virus:
			TryAndAddProgress(ObjectiveID.ObjEasyWeapon29, iProgress);
			break;
		case WeaponID.Lightning:
			TryAndAddProgress(ObjectiveID.ObjEasyWeapon30, iProgress);
			break;
		case WeaponID.Crabs:
			TryAndAddProgress(ObjectiveID.ObjEasyWeapon31, iProgress);
			break;
		case WeaponID.FlyingBird:
			TryAndAddProgress(ObjectiveID.ObjEasyWeapon32, iProgress);
			break;
		case WeaponID.Landmine:
			TryAndAddProgress(ObjectiveID.ObjEasyWeapon33, iProgress);
			break;
		case WeaponID.PopcornGrenade:
			TryAndAddProgress(ObjectiveID.ObjEasyWeapon34, iProgress);
			break;
		case WeaponID.TeslaCoil:
			TryAndAddProgress(ObjectiveID.ObjEasyWeapon35, iProgress);
			break;
		case WeaponID.TaserGun:
			TryAndAddProgress(ObjectiveID.ObjEasyWeapon36, iProgress);
			break;
		case WeaponID.ElectricGrenade:
			TryAndAddProgress(ObjectiveID.ObjEasyWeapon37, iProgress);
			break;
		case WeaponID.Fireworks:
			TryAndAddProgress(ObjectiveID.ObjEasyWeapon38, iProgress);
			break;
		case WeaponID.Rocket:
			TryAndAddProgress(ObjectiveID.ObjEasyWeapon39, iProgress);
			break;
		case WeaponID.Snake:
			TryAndAddProgress(ObjectiveID.ObjEasyWeapon40, iProgress);
			break;
		case WeaponID.RatExplosive:
			TryAndAddProgress(ObjectiveID.ObjEasyWeapon41, iProgress);
			break;
		case WeaponID.LanceSword:
			TryAndAddProgress(ObjectiveID.ObjEasyWeapon42, iProgress);
			break;
		case WeaponID.Whip:
			TryAndAddProgress(ObjectiveID.ObjEasyWeapon43, iProgress);
			break;
		case WeaponID.Tommy:
			TryAndAddProgress(ObjectiveID.ObjEasyWeapon44, iProgress);
			break;
		case WeaponID.AttackDrone:
			TryAndAddProgress(ObjectiveID.ObjEasyWeapon45, iProgress);
			break;
		case WeaponID.Meteor:
			TryAndAddProgress(ObjectiveID.ObjEasyWeapon46, iProgress);
			break;
		case WeaponID.GlowingDisc:
			TryAndAddProgress(ObjectiveID.ObjEasyWeapon47, iProgress);
			break;
		case WeaponID.SpikyGlove:
			TryAndAddProgress(ObjectiveID.ObjEasyWeapon48, iProgress);
			break;
		case WeaponID.MP5:
			TryAndAddProgress(ObjectiveID.ObjEasyWeapon49, iProgress);
			break;
		case WeaponID.P90:
			TryAndAddProgress(ObjectiveID.ObjEasyWeapon50, iProgress);
			break;
		case WeaponID.Hamster:
			TryAndAddProgress(ObjectiveID.ObjEasyWeapon51, iProgress);
			break;
		case WeaponID.SamuraiSword:
			TryAndAddProgress(ObjectiveID.ObjEasyWeapon52, iProgress);
			break;
		case WeaponID.SpinningBlade:
			TryAndAddProgress(ObjectiveID.ObjEasyWeapon53, iProgress);
			break;
		case WeaponID.FlameThrowerGun:
			TryAndAddProgress(ObjectiveID.ObjEasyWeapon54, iProgress);
			break;
		case WeaponID.Bazooka:
			TryAndAddProgress(ObjectiveID.ObjEasyWeapon55, iProgress);
			break;
		case WeaponID.JackBox:
			TryAndAddProgress(ObjectiveID.ObjEasyWeapon56, iProgress);
			break;
		case WeaponID.Nuclear:
			TryAndAddProgress(ObjectiveID.ObjEasyWeapon57, iProgress);
			break;
		}
	}

	public void ResetObjectiveProgress(ObjectiveID iID)
	{
		TryAndResetProgress(iID);
	}

	public void PrintAllObjectives()
	{
		MonoBehaviour.print("Print Objectives:");
		foreach (ObjectiveID key in allObjectiveInfo.Keys)
		{
			MonoBehaviour.print(string.Concat("ID: ", key, "--- Category: ", allObjectiveInfo[key].objectiveCategory, "--- State: ", allObjectiveInfo[key].objectiveState, "--- Progress: ", allObjectiveInfo[key].currentProgress));
		}
	}

	public void PrintAllCurrentObjectives()
	{
		if (allObjectiveInfo.ContainsKey(objectiveA))
		{
			Debug.Log(string.Concat(objectiveA, ":", allObjectiveInfo[objectiveA].currentProgress));
		}
		else
		{
			Debug.Log(string.Concat(objectiveA, " is removed from all obj info"));
		}
		if (allObjectiveInfo.ContainsKey(objectiveB))
		{
			Debug.Log(string.Concat(objectiveB, ":", allObjectiveInfo[objectiveB].currentProgress));
		}
		else
		{
			Debug.Log(string.Concat(objectiveB, " is removed from all obj info"));
		}
		if (allObjectiveInfo.ContainsKey(objectiveC))
		{
			Debug.Log(string.Concat(objectiveC, ":", allObjectiveInfo[objectiveC].currentProgress));
		}
		else
		{
			Debug.Log(string.Concat(objectiveC, " is removed from all obj info"));
		}
	}

	public void ActivateObjective(ObjectiveID iID)
	{
		if (iID != 0)
		{
			objectiveA = iID;
			allObjectiveInfo[objectiveA].SetProgress(0);
			allObjectiveInfo[objectiveA].StartObjective();
			Debug.Log("Replaced objective");
		}
	}
}
