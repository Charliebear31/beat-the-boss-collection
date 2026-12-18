using System;
using System.Collections;
using System.Collections.Generic;
using MiniJSON;
using UnityEngine;

public class WeaponModel : MonoBehaviour
{
	public delegate void DoneAssemblingDelegate(WeaponInfo iWeaponInfo);

	public delegate void UpdateAssembleTimerDelegate(WeaponInfo iWeaponInfo, string iTimer);

	public Dictionary<WeaponID, WeaponInfo> allWeaponInfo = new Dictionary<WeaponID, WeaponInfo>();

	public List<WeaponInfo> allAssemblingWeapons = new List<WeaponInfo>();

	public List<SpriteText> allAssemblingWeaponTimerText = new List<SpriteText>();

	public Dictionary<WeaponPartID, WeaponPartInfo> allWeaponPartInfo = new Dictionary<WeaponPartID, WeaponPartInfo>();

	private Dictionary<WeaponPartID, int> weaponPartNeedCount = new Dictionary<WeaponPartID, int>();

	public Dictionary<WeaponID, WeaponCustomizationInfo> allWeaponCustomizationInfo = new Dictionary<WeaponID, WeaponCustomizationInfo>();

	private WeaponInfo[][] weaponInfoOrder = new WeaponInfo[GHConst.WEAPON_CATEGORY_COUNT][];

	public DoneAssemblingDelegate doneAssemblingDelegate;

	public UpdateAssembleTimerDelegate updateAssembleTimerDelegate;

	private float[] fastAssembleArray = new float[6] { 3f, 30f, 60f, 180f, 300f, 600f };

	private WeaponID[] fastAssembleWeapons = new WeaponID[6];

	private float[] dropChanceArray = new float[GHConst.WEAPON_PART_ID_COUNT];

	private void Start()
	{
		StartCoroutine(CheckWeaponAssemblingTimer());
	}

	public void InitializeWeaponModel(string iJSONString)
	{
		Dictionary<string, object> dictionary = Json.Deserialize(iJSONString) as Dictionary<string, object>;
		Dictionary<string, int> iSavedWeaponLevels = new Dictionary<string, int>();
		if (dictionary != null && dictionary.ContainsKey("allWeaponLevel"))
		{
			iSavedWeaponLevels = GHTool.ConvertToIntDictionary(dictionary["allWeaponLevel"] as Dictionary<string, object>);
		}
		Dictionary<string, int> iSavedWeaponSkins = new Dictionary<string, int>();
		if (dictionary != null && dictionary.ContainsKey("allWeaponSkin"))
		{
			iSavedWeaponSkins = GHTool.ConvertToIntDictionary(dictionary["allWeaponSkin"] as Dictionary<string, object>);
		}
		Dictionary<string, int> iSavedWeaponPartCount = new Dictionary<string, int>();
		if (dictionary != null && dictionary.ContainsKey("weaponPartCount"))
		{
			iSavedWeaponPartCount = GHTool.ConvertToIntDictionary(dictionary["weaponPartCount"] as Dictionary<string, object>);
		}
		Dictionary<string, DateTime> iWeaponAssembleStartTime = new Dictionary<string, DateTime>();
		if (dictionary != null && dictionary.ContainsKey("weaponAssembleStartTime"))
		{
			iWeaponAssembleStartTime = GHTool.ConvertToTimeDictionary(dictionary["weaponAssembleStartTime"] as Dictionary<string, object>);
		}
		Dictionary<string, bool> iSavedNewWeapons = new Dictionary<string, bool>();
		if (dictionary != null && dictionary.ContainsKey("allNewWeapon"))
		{
			iSavedNewWeapons = GHTool.ConvertToBoolDictionary(dictionary["allNewWeapon"] as Dictionary<string, object>);
		}
		LoadAllWeaponInfo(iSavedWeaponLevels, iWeaponAssembleStartTime, iSavedWeaponSkins, iSavedNewWeapons);
		LoadAllWeaponPartInfo(iSavedWeaponPartCount);
		UpdateDropChanceArray();
	}

	public string GetJSONString()
	{
		Dictionary<string, object> dictionary = new Dictionary<string, object>();
		Dictionary<string, object> dictionary2 = new Dictionary<string, object>();
		Dictionary<string, object> dictionary3 = new Dictionary<string, object>();
		Dictionary<string, object> dictionary4 = new Dictionary<string, object>();
		foreach (WeaponID key in allWeaponInfo.Keys)
		{
			dictionary[string.Concat(key, string.Empty)] = (int)allWeaponInfo[key].weaponLevel;
			dictionary3[string.Concat(key, string.Empty)] = (int)allWeaponInfo[key].skinID;
			dictionary2[string.Concat(key, string.Empty)] = allWeaponInfo[key].assembleStartTime;
			dictionary4[string.Concat(key, string.Empty)] = allWeaponInfo[key].isWeaponNew;
		}
		Dictionary<string, object> dictionary5 = new Dictionary<string, object>();
		foreach (WeaponPartID key2 in allWeaponPartInfo.Keys)
		{
			dictionary5[string.Concat(key2, string.Empty)] = allWeaponPartInfo[key2].count;
		}
		Dictionary<string, object> dictionary6 = new Dictionary<string, object>();
		dictionary6["allWeaponLevel"] = dictionary;
		dictionary6["allWeaponSkin"] = dictionary3;
		dictionary6["weaponAssembleStartTime"] = dictionary2;
		dictionary6["weaponPartCount"] = dictionary5;
		dictionary6["allNewWeapon"] = dictionary4;
		return Json.Serialize(dictionary6);
	}

	private void LoadAllWeaponInfo(Dictionary<string, int> iSavedWeaponLevels, Dictionary<string, DateTime> iWeaponAssembleStartTime, Dictionary<string, int> iSavedWeaponSkins, Dictionary<string, bool> iSavedNewWeapons)
	{
		string path = "Documents/WeaponInfo";
		TextAsset textAsset = (TextAsset)Resources.Load(path, typeof(TextAsset));
		if (textAsset == null)
		{
			Debug.LogError("Can't load WeaponInfo.txt");
		}
		string text = textAsset.text;
		List<WeaponInfo>[] array = new List<WeaponInfo>[GHConst.WEAPON_CATEGORY_COUNT];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = new List<WeaponInfo>();
		}
		string[] array2 = text.Split('\n');
		for (int j = 1; j < array2.Length; j++)
		{
			string text2 = array2[j];
			if (text2.Trim() == string.Empty)
			{
				continue;
			}
			string[] array3 = GHTool.ParseRow(text2);
			if (array3[0].Trim() == "WeaponType" || array3[0].Trim() == string.Empty)
			{
				continue;
			}
			string text3 = array3[0].Trim();
			object @enum = GHTool.GetEnum(typeof(WeaponID), text3);
			if (@enum == null)
			{
				if (text3.Length > 1)
				{
					Debug.LogError("CRITICAL BUG NEEDS TO BE FIXED:" + text3 + " in WeaponInfo.txt isn't a valid weapon id.");
				}
				continue;
			}
			WeaponID weaponID = (WeaponID)@enum;
			string text4 = array3[2].Trim();
			@enum = GHTool.GetEnum(typeof(WeaponCategory), text4);
			if (@enum == null)
			{
				Debug.LogWarning(text4 + " is not found in GHConst.WeaponCategory");
				continue;
			}
			WeaponCategory weaponCategory = (WeaponCategory)@enum;
			float iCostCoin = (float)Convert.ToDouble(array3[3]);
			float iCostUpgrade = (float)Convert.ToDouble(array3[4]);
			float iAssembleTime = (float)Convert.ToDouble(array3[5]);
			bool flag = Convert.ToBoolean(Convert.ToInt16(array3[6]));
			bool flag2 = false;
			bool iIsCustomizable = false;
			if (Convert.ToInt16(array3[7]) == 1)
			{
				iIsCustomizable = true;
			}
			if (!flag || GameModel.IsRatedR())
			{
				WeaponPartID weaponPartID = (WeaponPartID)GHTool.GetEnum(typeof(WeaponPartID), array3[8]);
				WeaponPartID weaponPartID2 = (WeaponPartID)GHTool.GetEnum(typeof(WeaponPartID), array3[9]);
				WeaponPartID weaponPartID3 = (WeaponPartID)GHTool.GetEnum(typeof(WeaponPartID), array3[10]);
				int num = Convert.ToInt32(array3[11]);
				int num2 = Convert.ToInt32(array3[12]);
				int num3 = Convert.ToInt32(array3[13]);
				int num4 = 14;
				string[] array4 = new string[GHConst.LANGUAGE_COUNT];
				array4[0] = array3[1].Trim();
				for (int k = 1; k < GHConst.LANGUAGE_COUNT; k++)
				{
					array4[k] = array3[k + num4].Trim();
				}
				WeaponLevel iWeaponLevel = WeaponLevel.Locked;
				SkinID iSkinID = SkinID.None;
				DateTime iAssembleStartTime = new DateTime(0L);
				bool iIsNewWeapon = false;
				if (iSavedWeaponLevels != null && iSavedWeaponLevels.ContainsKey(string.Concat(weaponID, string.Empty)))
				{
					iWeaponLevel = (WeaponLevel)iSavedWeaponLevels[string.Concat(weaponID, string.Empty)];
				}
				if (iSavedWeaponSkins != null && iSavedWeaponSkins.ContainsKey(string.Concat(weaponID, string.Empty)))
				{
					iSkinID = (SkinID)iSavedWeaponSkins[string.Concat(weaponID, string.Empty)];
				}
				if (iWeaponAssembleStartTime != null && iWeaponAssembleStartTime.ContainsKey(string.Concat(weaponID, string.Empty)))
				{
					iAssembleStartTime = iWeaponAssembleStartTime[string.Concat(weaponID, string.Empty)];
				}
				if (iSavedNewWeapons != null && iSavedNewWeapons.ContainsKey(string.Concat(weaponID, string.Empty)))
				{
					iIsNewWeapon = iSavedNewWeapons[string.Concat(weaponID, string.Empty)];
				}
				WeaponInfo weaponInfo = new WeaponInfo(weaponID, weaponCategory, iCostCoin, flag, iCostUpgrade, iWeaponLevel, iAssembleTime, array4, iAssembleStartTime, iIsNewWeapon, iIsCustomizable, iSkinID);
				weaponInfo.SetWeaponParts(weaponPartID, weaponPartID2, weaponPartID3, num, num2, num3);
				if (allWeaponInfo.ContainsKey(weaponID))
				{
					Debug.LogError(string.Concat(weaponID, " already exists!"));
				}
				allWeaponInfo.Add(weaponID, weaponInfo);
				array[(int)weaponCategory].Add(weaponInfo);
				if (weaponInfo.weaponLevel == WeaponLevel.Assembling)
				{
					StartAssemblingOneWeapon(weaponInfo, iResumeAssembling: true);
				}
				if (weaponInfo.weaponLevel == WeaponLevel.Locked)
				{
					IncrementWeaponPartNeedCount(weaponPartID, num);
					IncrementWeaponPartNeedCount(weaponPartID2, num2);
					IncrementWeaponPartNeedCount(weaponPartID3, num3);
				}
			}
		}
		for (int l = 0; l < GHConst.WEAPON_CATEGORY_COUNT; l++)
		{
			List<WeaponInfo> list = array[l];
			weaponInfoOrder[l] = list.ToArray();
		}
	}

	private void LoadAllWeaponPartInfo(Dictionary<string, int> iSavedWeaponPartCount)
	{
		string path = "Documents/WeaponPartInfo";
		TextAsset textAsset = (TextAsset)Resources.Load(path, typeof(TextAsset));
		if (textAsset == null)
		{
			Debug.LogError("Can't load Documents/WeaponPartInfo.txt");
		}
		string text = textAsset.text;
		string[] array = text.Split('\n');
		for (int i = 1; i < array.Length; i++)
		{
			string text2 = array[i];
			if (text2.Trim() == string.Empty)
			{
				continue;
			}
			string[] array2 = GHTool.ParseRow(text2);
			if (!(array2[0].Trim() == "WeaponPartID") && !(array2[0].Trim() == string.Empty))
			{
				WeaponPartID weaponPartID = (WeaponPartID)GHTool.GetEnum(typeof(WeaponPartID), array2[0].Trim());
				int num = 4;
				string[] array3 = new string[GHConst.LANGUAGE_COUNT];
				for (int j = 0; j < GHConst.LANGUAGE_COUNT; j++)
				{
					array3[j] = array2[j + num].Trim();
				}
				float iCostDiamond = (float)Convert.ToDouble(array2[1]);
				float iSellPrice = (float)Convert.ToDouble(array2[2]);
				int num2 = 0;
				if (iSavedWeaponPartCount != null && iSavedWeaponPartCount.ContainsKey(string.Concat(weaponPartID, string.Empty)))
				{
					num2 = iSavedWeaponPartCount[string.Concat(weaponPartID, string.Empty)];
				}
				IncrementWeaponPartNeedCount(weaponPartID, -num2);
				WeaponPartInfo value = new WeaponPartInfo(weaponPartID, iCostDiamond, iSellPrice, array3, num2);
				allWeaponPartInfo.Add(weaponPartID, value);
			}
		}
	}

	public WeaponInfo[] GetWeaponList(WeaponCategory category)
	{
		return weaponInfoOrder[(int)category];
	}

	public WeaponInfo GetWeaponInfo(WeaponID iWeaponID)
	{
		if (allWeaponInfo.ContainsKey(iWeaponID))
		{
			return allWeaponInfo[iWeaponID];
		}
		if (GameModel.isTestMode)
		{
			Debug.LogWarning(string.Concat("Cannot find weapon: ", iWeaponID, " in allWeaponInfo. Check to make sure it is an unique weapon."));
		}
		return null;
	}

	public bool BuyCoinWeapon(WeaponID iWeaponID)
	{
		WeaponInfo weaponInfo = GetWeaponInfo(iWeaponID);
		WeaponLevel weaponLevel = weaponInfo.weaponLevel;
		bool flag = false;
		if (weaponLevel == WeaponLevel.Locked && weaponInfo.costCoin >= 10f)
		{
			flag = IAPController.instance.CheckIfHaveEnoughToSpend(iIsDiamond: false, weaponInfo.costCoin, IAPConvertType.CoinWeaponBuy, iWeaponID.ToString());
			if (!flag)
			{
				if (GameModel.isTestMode)
				{
					MonoBehaviour.print("not enough coins");
				}
			}
			else
			{
				GameModel.instance.SpendCoins(weaponInfo.costCoin);
			}
		}
		if (flag)
		{
			weaponInfo.UnlockWeapon();
		}
		return flag;
	}

	public bool UpgradeWeapon(WeaponID iWeaponID)
	{
		WeaponInfo weaponInfo = GetWeaponInfo(iWeaponID);
		WeaponLevel weaponLevel = weaponInfo.weaponLevel;
		bool flag = false;
		if (weaponLevel == WeaponLevel.Unlocked)
		{
			flag = IAPController.instance.CheckIfHaveEnoughToSpend(iIsDiamond: false, weaponInfo.costUpgrade, IAPConvertType.WeaopnUpgrade, iWeaponID.ToString());
			if (flag)
			{
				GameModel.instance.SpendCoins(weaponInfo.costUpgrade);
			}
		}
		if (flag)
		{
			ObjectiveModel.instance.AddToWeaponUpgradeObjectives();
			weaponInfo.UpgradeWeapon();
			if (GameModel.isTestMode)
			{
				MonoBehaviour.print("upgrading weapon: " + iWeaponID);
			}
		}
		return flag;
	}

	public WeaponLevel GetWeaponLevel(WeaponID iWeaponID)
	{
		return GetWeaponInfo(iWeaponID).weaponLevel;
	}

	public void REMOVE_LATER_SetWeaponLevel(WeaponID iWeaponID, WeaponLevel iWeaponLevel)
	{
		if (allWeaponInfo.ContainsKey(iWeaponID))
		{
			allWeaponInfo[iWeaponID].REMOVE_LATER_SetLevel(iWeaponLevel);
		}
	}

	public int GetWeaponPartCount(WeaponPartID iWeaponPartID)
	{
		int result = 0;
		if (allWeaponPartInfo.ContainsKey(iWeaponPartID))
		{
			result = allWeaponPartInfo[iWeaponPartID].count;
		}
		return result;
	}

	public WeaponPartInfo GetWeaponPartInfo(WeaponPartID iWeaponPartID)
	{
		if (allWeaponPartInfo.ContainsKey(iWeaponPartID))
		{
			return allWeaponPartInfo[iWeaponPartID];
		}
		if (iWeaponPartID == WeaponPartID.None)
		{
			Debug.LogWarning("GameModel.GetWeaponPartInfo: weapon part id is NONE");
			return null;
		}
		Debug.LogError(string.Concat("Cannot find weapon part:", iWeaponPartID, " in allWeaponPartInfo."));
		return null;
	}

	public WeaponPartID GetWeaponPartID(WeaponID iWeaponID, int iWeaponPartIndex)
	{
		return allWeaponInfo[iWeaponID].GetWeaponParts()[iWeaponPartIndex];
	}

	public void UpdateWeaponPartCountByOffset(WeaponPartID iWeaponPartID, int iCount)
	{
		WeaponPartInfo weaponPartInfo = GetWeaponPartInfo(iWeaponPartID);
		weaponPartInfo.UpdateCountByOffset(iCount);
		IncrementWeaponPartNeedCount(iWeaponPartID, -iCount);
		UpdateDropChanceArraySoon();
		GameModel.instance.saveModel.SetNeedToSaveWeaponModel();
	}

	public void IncrementWeaponPart(WeaponPartID iWeaponPartID)
	{
		UpdateWeaponPartCountByOffset(iWeaponPartID, 1);
	}

	private IEnumerator CheckWeaponAssemblingTimer()
	{
		while (true)
		{
			CheckAssemblingStatus();
			yield return new WaitForSeconds(1f);
		}
	}

	private void CheckAssemblingStatus()
	{
		int count = allAssemblingWeapons.Count;
		for (int i = 0; i < count; i++)
		{
			if (i >= allAssemblingWeapons.Count)
			{
				continue;
			}
			WeaponInfo weaponInfo = allAssemblingWeapons[i];
			if (weaponInfo.IsAssemblingDone() || weaponInfo.weaponLevel == WeaponLevel.Unlocked)
			{
				Debug.Log(string.Concat("GH: ", weaponInfo.weaponID, " is done assembling. Setting state to ToBeCollected"));
				weaponInfo.FinishAssembling();
				allAssemblingWeapons.Remove(weaponInfo);
				if (doneAssemblingDelegate != null)
				{
					doneAssemblingDelegate(weaponInfo);
				}
				continue;
			}
			string text = GHTool.ShowTimeSpan(weaponInfo.GetAssembleTimeLeft());
			if (i < allAssemblingWeaponTimerText.Count)
			{
				allAssemblingWeaponTimerText[i].Text = text;
			}
			if (updateAssembleTimerDelegate != null)
			{
				updateAssembleTimerDelegate(weaponInfo, text);
			}
			HUD.instance.mainMenu.UpdateWeaponMenuIconTimer(weaponInfo.weaponID, text);
		}
	}

	public TimeSpan GetAssembleTime(WeaponID iWeaponID)
	{
		WeaponInfo weaponInfo = GetWeaponInfo(iWeaponID);
		TimeSpan result = TimeSpan.FromMinutes(weaponInfo.assembleTime);
		int totalAssembleWeaponCount = GameModel.instance.playerModel.playerInfo.totalAssembleWeaponCount;
		Debug.LogError("totalAssembleWeaponCount:" + totalAssembleWeaponCount);
		if (totalAssembleWeaponCount < fastAssembleArray.Length)
		{
			result = TimeSpan.FromSeconds(fastAssembleArray[totalAssembleWeaponCount]);
		}
		return result;
	}

	public bool CanAssembleWeapon(WeaponID iWeaponID)
	{
		WeaponInfo weaponInfo = GetWeaponInfo(iWeaponID);
		if (!weaponInfo.requiresParts || weaponInfo.weaponLevel != 0)
		{
			return false;
		}
		WeaponPartID[] weaponParts = weaponInfo.GetWeaponParts();
		int[] weaponPartCounts = weaponInfo.GetWeaponPartCounts();
		bool result = true;
		for (int i = 0; i < weaponParts.Length; i++)
		{
			if (weaponParts[i] != 0 && GetWeaponPartInfo(weaponParts[i]).count < weaponPartCounts[i])
			{
				result = false;
				break;
			}
		}
		if (weaponInfo.costCoin > GameModel.instance.playerModel.playerInfo.GetCoins())
		{
			result = false;
		}
		return result;
	}

	public int GetUniqueWeaponNowCost(WeaponID iWeaponID)
	{
		WeaponInfo weaponInfo = GetWeaponInfo(iWeaponID);
		WeaponPartID[] weaponParts = weaponInfo.GetWeaponParts();
		int[] weaponPartCounts = weaponInfo.GetWeaponPartCounts();
		float num = 0f;
		for (int i = 0; i < weaponParts.Length; i++)
		{
			if (weaponParts[i] != 0)
			{
				WeaponPartInfo weaponPartInfo = GetWeaponPartInfo(weaponParts[i]);
				if (weaponPartInfo.count < weaponPartCounts[i])
				{
					num += (float)(weaponPartCounts[i] - GetWeaponPartInfo(weaponParts[i]).count) * weaponPartInfo.GetWeaponPartDiamondCost();
				}
			}
		}
		num += GetDiamondCostToSpeedUpAssemble(iWeaponID) * GameModel.instance.serverVars.getUniqueWeaponNowSpeedUpCostRatio;
		int num2 = Mathf.CeilToInt(weaponInfo.costCoin - GameModel.instance.playerModel.playerInfo.GetCoins());
		if (num2 > 0)
		{
			num += (float)Mathf.CeilToInt((float)num2 / GameModel.instance.serverVars.diamondToCoinRatio);
		}
		return (int)num;
	}

	public bool GetUniqueWeaponNow(WeaponID iWeaponID)
	{
		if (GameModel.isTestMode)
		{
			Debug.Log("Getting unique weapon now:" + iWeaponID);
		}
		bool result = false;
		int uniqueWeaponNowCost = GetUniqueWeaponNowCost(iWeaponID);
		if (IAPController.instance.CheckIfHaveEnoughToSpend(iIsDiamond: true, uniqueWeaponNowCost, IAPConvertType.UniqueWeaponBuy, string.Concat(iWeaponID, string.Empty)))
		{
			WeaponInfo weaponInfo = GetWeaponInfo(iWeaponID);
			WeaponPartID[] weaponParts = weaponInfo.GetWeaponParts();
			int[] weaponPartCounts = weaponInfo.GetWeaponPartCounts();
			for (int i = 0; i < weaponParts.Length; i++)
			{
				if (weaponParts[i] != 0)
				{
					WeaponPartInfo weaponPartInfo = GetWeaponPartInfo(weaponParts[i]);
					int num = weaponPartCounts[i];
					if (weaponPartInfo.count < num)
					{
						num = weaponPartCounts[i] - GetWeaponPartInfo(weaponParts[i]).count;
					}
					UpdateWeaponPartCountByOffset(weaponParts[i], num);
					UpdateWeaponPartCountByOffset(weaponParts[i], -1 * GetWeaponPartInfo(weaponParts[i]).count);
				}
			}
			int num2 = Mathf.CeilToInt(weaponInfo.costCoin - GameModel.instance.playerModel.playerInfo.GetCoins());
			float iTotalCoins = weaponInfo.costCoin;
			if (num2 > 0)
			{
				iTotalCoins = GameModel.instance.playerModel.playerInfo.GetCoins();
			}
			GameModel.instance.playerModel.SpendCoins(iTotalCoins);
			GameModel.instance.playerModel.SpendDiamonds(uniqueWeaponNowCost);
			CollectWeaponNow(iWeaponID);
			result = true;
		}
		return result;
	}

	public void AssembleWeapon(WeaponID iWeaponID)
	{
		if (!CanAssembleWeapon(iWeaponID))
		{
			return;
		}
		WeaponInfo weaponInfo = GetWeaponInfo(iWeaponID);
		if (!IAPController.instance.CheckIfHaveEnoughToSpend(iIsDiamond: false, weaponInfo.costCoin, IAPConvertType.WeaponAssemble, iWeaponID.ToString()))
		{
			return;
		}
		WeaponPartID[] weaponParts = weaponInfo.GetWeaponParts();
		int[] weaponPartCounts = weaponInfo.GetWeaponPartCounts();
		StartAssemblingOneWeapon(weaponInfo, iResumeAssembling: false);
		for (int i = 0; i < weaponParts.Length; i++)
		{
			if (weaponParts[i] != 0)
			{
				GetWeaponPartInfo(weaponParts[i]).UpdateCountByOffset(-weaponPartCounts[i]);
			}
		}
		GameModel.instance.SpendCoins(weaponInfo.costCoin);
	}

	public float[] getFastAssembleArray()
	{
		return fastAssembleArray;
	}

	public WeaponID[] getFastAssembleWeapons()
	{
		return fastAssembleWeapons;
	}

	public void StartAssemblingOneWeapon(WeaponInfo iWeaponInfo, bool iResumeAssembling)
	{
		if (!iResumeAssembling)
		{
			GameModel.instance.saveModel.SetNeedToSaveWeaponModel();
			iWeaponInfo.assembleStartTime = GameModel.instance.GetCurrentUTCDateTime();
			int totalAssembleWeaponCount = GameModel.instance.playerModel.playerInfo.totalAssembleWeaponCount;
			if (totalAssembleWeaponCount < fastAssembleArray.Length)
			{
				float num = fastAssembleArray[totalAssembleWeaponCount];
				Debug.Log("totalAssembleWeaponCount:" + totalAssembleWeaponCount + " is less than " + fastAssembleArray.Length + ". Setting assemble time to be:" + num + " sec.");
				fastAssembleWeapons[totalAssembleWeaponCount] = iWeaponInfo.weaponID;
				iWeaponInfo.assembleStartTime = GameModel.instance.GetCurrentUTCDateTime() - TimeSpan.FromSeconds(iWeaponInfo.assembleTime * 60f - num);
			}
			GameModel.instance.playerModel.playerInfo.IncrementTotalAssembleWeaponCount();
		}
		iWeaponInfo.StartAssembling();
		allAssemblingWeapons.Add(iWeaponInfo);
	}

	private void CollectWeaponNow(WeaponID iWeaponID)
	{
		GetWeaponInfo(iWeaponID).CollectWeapon();
		PlayScene.instance.SelectWeapon(iWeaponID);
	}

	public bool CollectWeapon(WeaponID iWeaponID)
	{
		bool result = false;
		if (0 == 0)
		{
			WeaponInfo weaponInfo = GetWeaponInfo(iWeaponID);
			float num = weaponInfo.assembleTime * 60f - (float)(GameModel.instance.GetCurrentUTCDateTime() - weaponInfo.assembleStartTime).TotalSeconds;
			if (num <= 3f)
			{
				CollectWeaponNow(iWeaponID);
				result = true;
			}
		}
		return result;
	}

	private void CloseCollectWeaponNoInternetPanel()
	{
	}

	public bool BuyWeaponPart(WeaponPartID iWeaponPartID)
	{
		bool result = false;
		if (GameModel.isTestMode)
		{
			Debug.Log("Buying weapon part:" + iWeaponPartID);
		}
		WeaponPartInfo weaponPartInfo = GetWeaponPartInfo(iWeaponPartID);
		float diamonds = GameModel.instance.playerModel.playerInfo.GetDiamonds();
		float weaponPartDiamondCost = weaponPartInfo.GetWeaponPartDiamondCost();
		if (IAPController.instance.CheckIfHaveEnoughToSpend(iIsDiamond: true, weaponPartDiamondCost, IAPConvertType.WeaponPartBuy, iWeaponPartID.ToString()))
		{
			GameModel.instance.playerModel.SpendDiamonds(weaponPartDiamondCost);
			weaponPartInfo.UpdateCountByOffset(1);
			result = true;
		}
		return result;
	}

	public void SellWeaponPart(WeaponPartID iWeaponPartID)
	{
		WeaponPartInfo weaponPartInfo = GetWeaponPartInfo(iWeaponPartID);
		if (weaponPartInfo.count > 0)
		{
			weaponPartInfo.UpdateCountByOffset(-1);
			GameModel.instance.playerModel.AddCoins(weaponPartInfo.sellPrice, IncomeType.SellWeaponPart);
		}
	}

	public float GetDiamondCostToSpeedUpAssemble(WeaponID iWeaponID)
	{
		float num = -1f;
		int totalAssembleWeaponCount = GameModel.instance.playerModel.playerInfo.totalAssembleWeaponCount;
		num = ((totalAssembleWeaponCount >= fastAssembleArray.Length) ? ((float)(allWeaponInfo[iWeaponID].assembleStartTime - GameModel.instance.GetCurrentUTCDateTime()).TotalMinutes + allWeaponInfo[iWeaponID].assembleTime) : fastAssembleArray[totalAssembleWeaponCount]);
		if (num > allWeaponInfo[iWeaponID].assembleTime || num < 0f)
		{
			num = allWeaponInfo[iWeaponID].assembleTime;
		}
		return IAPController.instance.GetSpeedUpDiamondCost(num);
	}

	public bool SpeedUpAssemblingWeapon(WeaponID iWeaponID)
	{
		bool result = false;
		float diamondCostToSpeedUpAssemble = GetDiamondCostToSpeedUpAssemble(iWeaponID);
		if (IAPController.instance.CheckIfHaveEnoughToSpend(iIsDiamond: true, diamondCostToSpeedUpAssemble, IAPConvertType.StageSpeedUp, iWeaponID.ToString()))
		{
			GameModel.instance.playerModel.SpendDiamonds(diamondCostToSpeedUpAssemble);
			allWeaponInfo[iWeaponID].assembleStartTime = DateTime.MinValue;
			allWeaponInfo[iWeaponID].FinishAssembling();
			result = true;
			GameModel.instance.playerModel.playerInfo.IncrementWeaponsSpedUp();
		}
		return result;
	}

	public bool DoesPlayerOwnUniqueWeapon()
	{
		foreach (KeyValuePair<WeaponID, WeaponInfo> item in allWeaponInfo)
		{
			if (item.Value.isWeaponUnique && (item.Value.weaponLevel == WeaponLevel.Assembling || item.Value.weaponLevel == WeaponLevel.Maxed || item.Value.weaponLevel == WeaponLevel.Unlocked))
			{
				return true;
			}
		}
		return false;
	}

	public float GetCurrentBossWeaponDropChance()
	{
		float bossWeaponPartDropChance = GameModel.instance.serverVars.bossWeaponPartDropChance;
		float bossWeaponPartDropChanceMax = GameModel.instance.serverVars.bossWeaponPartDropChanceMax;
		float num = bossWeaponPartDropChanceMax - (float)GameModel.instance.playerModel.playerInfo.totalWeaponPartCollected * 0.005f;
		if (num < bossWeaponPartDropChance)
		{
			num = bossWeaponPartDropChance;
		}
		return num;
	}

	private void IncrementWeaponPartNeedCount(WeaponPartID iWeaponPartID, int iOffset)
	{
		if (iWeaponPartID != 0)
		{
			if (weaponPartNeedCount.ContainsKey(iWeaponPartID))
			{
				weaponPartNeedCount[iWeaponPartID] += iOffset;
			}
			else
			{
				weaponPartNeedCount[iWeaponPartID] = iOffset;
			}
			if (weaponPartNeedCount[iWeaponPartID] < 1)
			{
				weaponPartNeedCount[iWeaponPartID] = 1;
			}
		}
	}

	private void UpdateDropChanceArray()
	{
		float num = 0f;
		foreach (WeaponPartID key in weaponPartNeedCount.Keys)
		{
			if (key != 0)
			{
				dropChanceArray[(int)key] = (float)weaponPartNeedCount[key] / allWeaponPartInfo[key].GetWeaponPartDiamondCost();
				num += dropChanceArray[(int)key];
			}
		}
		if (num <= 0f)
		{
			foreach (WeaponPartID key2 in weaponPartNeedCount.Keys)
			{
				if (key2 != 0)
				{
					dropChanceArray[(int)key2] = 1f / allWeaponPartInfo[key2].GetWeaponPartDiamondCost();
					num += dropChanceArray[(int)key2];
				}
			}
		}
		float num2 = 0f;
		for (int i = 0; i < dropChanceArray.Length; i++)
		{
			float num3 = dropChanceArray[i] / num;
			dropChanceArray[i] = num2 + num3;
			num2 = dropChanceArray[i];
		}
	}

	private void UpdateDropChanceArraySoon()
	{
		StopCoroutine("UpdateDropChanceArraySoonAction");
		StartCoroutine("UpdateDropChanceArraySoonAction");
	}

	private IEnumerator UpdateDropChanceArraySoonAction()
	{
		yield return new WaitForSeconds(2f);
		UpdateDropChanceArray();
	}

	public WeaponPartID GetRandomDroppedWeaponPart()
	{
		WeaponPartID result = WeaponPartID.Wood;
		float num = UnityEngine.Random.Range(0f, 1f);
		for (int i = 1; i < dropChanceArray.Length; i++)
		{
			if (num < dropChanceArray[i])
			{
				result = (WeaponPartID)i;
				break;
			}
		}
		return result;
	}
}
