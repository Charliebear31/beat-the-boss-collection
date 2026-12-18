using System;
using System.Collections;
using System.Collections.Generic;
using MiniJSON;
using UnityEngine;

public class PlayerModel : MonoBehaviour
{
	public delegate void PlayerSyncedDelegate(bool iIsFirstTime);

	public static PlayerSyncedDelegate playerSyncedDelegate;

	private bool needToSetToSaveFileHacker;

	public PlayerInfo playerInfo { get; private set; }

	public float coinEarnRate { get; private set; }

	public bool playerInfoSynced { get; private set; }

	public void InitializePlayerModel(SaveFile iSaveFile)
	{
		LoadPlayerInfo(iSaveFile);
		LoadAllRankInfo();
		SyncPlayerModel(iForceToSync: true);
		if (needToSetToSaveFileHacker)
		{
			playerInfo.setIsHacker("save_file");
		}
		playerInfoSynced = false;
	}

	protected void LoadPlayerInfo(SaveFile iSaveFile)
	{
		playerInfo = new PlayerInfo(iSaveFile.playerInfoSaveString);
		BossScript.bossDeathDelegate = (BossScript.BossDeathDelegate)Delegate.Combine(BossScript.bossDeathDelegate, new BossScript.BossDeathDelegate(BossDeathHandler));
	}

	private void LoadAllRankInfo()
	{
		string path = "Documents/RankInfo";
		TextAsset textAsset = (TextAsset)Resources.Load(path, typeof(TextAsset));
		if (textAsset == null)
		{
			Debug.LogError("Can't load RankInfo.txt");
		}
		string text = textAsset.text;
		string[] array = text.Split('\n');
		Dictionary<int, RankInfo> dictionary = new Dictionary<int, RankInfo>();
		for (int i = 1; i < array.Length; i++)
		{
			string text2 = array[i];
			if (text2.Trim() == string.Empty)
			{
				continue;
			}
			string[] array2 = GHTool.ParseRow(text2);
			if (!(array2[0].Trim() == "Level") && !(array2[0].Trim() == string.Empty))
			{
				int result = 0;
				int.TryParse(array2[0].Trim(), out result);
				string[] array3 = new string[GHConst.LANGUAGE_COUNT];
				string[] array4 = new string[GHConst.LANGUAGE_COUNT];
				array3[0] = array2[1].Trim();
				array4[0] = array2[1].Trim();
				int num = 13;
				for (int j = 1; j < GHConst.LANGUAGE_COUNT; j++)
				{
					array3[j] = array2[j + num - 1].Trim();
					array4[j] = array2[j + num - 1].Trim();
				}
				int iRewardDiamonds = 0;
				float iLevelUpCostDiamonds = float.Parse(array2[5].Trim());
				float iXpToLevelUp = float.Parse(array2[7].Trim());
				RankInfo value = new RankInfo(result, array4, array3, iRewardDiamonds, iLevelUpCostDiamonds, iXpToLevelUp);
				dictionary[result] = value;
			}
		}
		playerInfo.SetAllRankInfoByGameModel(dictionary);
	}

	public bool HasEnoughCoins(float iCoins)
	{
		return true;
	}

	public void AddCoins(float iTotalCoins, IncomeType iIncomeType)
	{
		AddCoins(iTotalCoins, 0f, iIncomeType);
	}

	public void SpendCoins(float iTotalCoins)
	{
		playerInfo.AddCoins(-1f * iTotalCoins);
		if (GameModel.updateCoinsDelegate != null)
		{
			GameModel.updateCoinsDelegate(-1f * iTotalCoins);
		}
	}

	public void AddCoins(float iTotalCoins, float iCoinsOnGround, IncomeType iIncomeType)
	{
		if (iTotalCoins < 0f)
		{
			Debug.LogError("Use SpendCoins() instead");
		}
		if ((iIncomeType != IncomeType.Ads || iIncomeType != IncomeType.IAP || iIncomeType != 0) && (bool)ObjectiveModel.instance)
		{
			ObjectiveModel.instance.AddToMoneyObjectives(iTotalCoins);
		}
		float num = iTotalCoins;
		if (iTotalCoins > 0f && iCoinsOnGround > 0f)
		{
			float num2 = iCoinsOnGround;
			if (iTotalCoins < 0f)
			{
				num = iTotalCoins;
			}
			else if (iTotalCoins < iCoinsOnGround)
			{
				num2 = iTotalCoins;
			}
			else
			{
				num = iTotalCoins - iCoinsOnGround;
			}
			if (num2 >= 1f)
			{
				PlayScene.instance.DropCoinsOnGround(num2);
			}
		}
		playerInfo.AddCoins(num);
		if (GameModel.updateCoinsDelegate != null)
		{
			GameModel.updateCoinsDelegate(num);
		}
	}

	public void AddCoinsViaWeapon(float iTotalCoins)
	{
		AddCoins(iTotalCoins * coinEarnRate * (float)playerInfo.multiplier, IncomeType.Weapon);
	}

	public void UpdateCoinsRate()
	{
		float num = 1f;
		if (playerInfo.totalWeaponsBought < GameModel.instance.serverVars.initialBoostWeaponsUnlocked)
		{
			num *= 1.5f;
		}
		coinEarnRate = num;
	}

	public void SpendDiamonds(float iTotalDiamonds)
	{
		playerInfo.AddDiamonds(-1f * iTotalDiamonds, iIsSpending: true);
		if (GameModel.updateDiamondsDelegate != null)
		{
			GameModel.updateDiamondsDelegate(playerInfo.GetDiamonds());
		}
	}

	public void AddDiamonds(float iTotalDiamonds, IncomeType iIncomeType)
	{
		AddDiamonds(iTotalDiamonds, 0f, iIncomeType);
	}

	public void AddDiamonds(float iTotalDiamonds, float iDiamondsOnGround, IncomeType iIncomeType)
	{
		if (iTotalDiamonds <= 0f)
		{
		}
		float iDiamonds = iTotalDiamonds;
		if (iDiamondsOnGround > 0f && iTotalDiamonds > 0f)
		{
			float num = iDiamondsOnGround;
			if (iTotalDiamonds < iDiamondsOnGround)
			{
				num = iTotalDiamonds;
				iDiamonds = 0f;
			}
			else
			{
				iDiamonds = iTotalDiamonds - iDiamondsOnGround;
			}
			if (num >= 1f)
			{
				PlayScene.instance.DropDiamondsOnGround(num);
			}
		}
		playerInfo.AddDiamonds(iDiamonds, iIsSpending: false);
		if (GameModel.updateDiamondsDelegate != null)
		{
			GameModel.updateDiamondsDelegate(playerInfo.GetDiamonds());
		}
	}

	public void AddXP(float iAmount)
	{
		playerInfo.AddXP(iAmount);
	}

	public void SpendHearts(int iAmount)
	{
		if (iAmount == 1)
		{
			playerInfo.DecrementRevives();
		}
		if (GameModel.updateHeartsDelegate != null)
		{
			GameModel.updateHeartsDelegate(playerInfo.GetRevives());
		}
	}

	public void BuyHeart()
	{
		if (IAPController.instance.CheckIfHaveEnoughToSpend(iIsDiamond: true, 35f, IAPConvertType.Revive, "Buy Heart button"))
		{
			SpendDiamonds(35f);
			AddHearts(15, IncomeType.None);
			SoundManager.instance.PlaySound(SoundEnum.soundPurchase);
		}
	}

	public void BuyLevelUp()
	{
		PlayerInfo playerInfo = GameModel.instance.playerModel.playerInfo;
		RankInfo rankInfo = playerInfo.GetRankInfo(playerInfo.GetLevel());
		if (rankInfo == null)
		{
			Debug.LogError("rank info is null!");
			return;
		}
		float levelUpCostDiamonds = rankInfo.levelUpCostDiamonds;
		if (IAPController.instance.CheckIfHaveEnoughToSpend(iIsDiamond: true, levelUpCostDiamonds, IAPConvertType.FastLevelUp, "Buy Level Up"))
		{
			SpendDiamonds(levelUpCostDiamonds);
			this.playerInfo.LevelUp();
			SoundManager.instance.PlaySound(SoundEnum.soundPurchase);
		}
	}

	public void AddHearts(int iAmount, IncomeType iIncomeType)
	{
		if (iAmount <= 0)
		{
			Debug.LogError("GH: use SpendHearts() instead");
		}
		if (iAmount > 0)
		{
			playerInfo.IncrementRevives(iAmount);
		}
		if (GameModel.updateHeartsDelegate != null)
		{
			GameModel.updateHeartsDelegate(playerInfo.GetRevives());
		}
	}

	public void SetIsSaveFileHacker()
	{
		needToSetToSaveFileHacker = true;
	}

	public Hashtable GetSyncPlayerInfoHashTable(bool iIsNewUser)
	{
		Hashtable hashtable = new Hashtable();
		hashtable["is_test_user"] = GameModel.isTestMode;
		hashtable["level"] = playerInfo.GetLevel();
		hashtable["game_minutes"] = (int)playerInfo.totalGameTime.TotalMinutes;
		hashtable["kill_count"] = playerInfo.totalKillCount;
		hashtable["num_coin_weapons"] = playerInfo.coinWeaponsBought;
		hashtable["num_unique_weapons"] = playerInfo.uniqueWeaponsBought;
		if (iIsNewUser)
		{
			hashtable["device_id"] = playerInfo.deviceID;
			hashtable["time_offset"] = GameModel.instance.playerModel.playerInfo.initialTimeOffset;
		}
		else if (playerInfo.IsHacker())
		{
			hashtable["hacker_type"] = playerInfo.hackerType;
		}
		return hashtable;
	}

	public void SyncPlayerModel(bool iForceToSync)
	{
		bool flag = false;
		if (iForceToSync)
		{
			flag = true;
		}
		else
		{
			if ((GameModel.instance.GetCurrentUTCDateTime() - GameModel.instance.playerModel.playerInfo.lastSyncTime).TotalMinutes >= (double)GameModel.instance.serverVars.syncPlayerModelWait)
			{
				flag = true;
			}
			if (!playerInfoSynced)
			{
				flag = true;
			}
		}
		if (flag)
		{
			WebModel.instance.SyncPlayerModel(SyncPlayerModelSuccessfulHander, SyncPlayerModelFailedfulHander, null);
		}
	}

	private void SyncPlayerModelSuccessfulHander(Dictionary<string, object> iResult, object iSenderID)
	{
		playerInfo.lastSyncTime = GameModel.instance.GetCurrentUTCDateTime();
		if (GameModel.isTestMode)
		{
			Debug.Log("GH: SyncPlayerModelSuccessfulHander:" + Json.Serialize(iResult));
		}
		if (iResult.ContainsKey("auth_token"))
		{
			playerInfo.gameHiveToken = GHTool.GetStringFromDict("auth_token", iResult);
		}
		playerInfoSynced = true;
		GameModel.instance.SetIsConnectedToGHServer(iIsConnected: true);
		StopCoroutine("SyncPLayerModelSoon");
		StartCoroutine("SyncPLayerModelSoon");
		if (playerSyncedDelegate != null)
		{
			playerSyncedDelegate(!playerInfoSynced);
		}
	}

	private void SyncPlayerModelFailedfulHander(string iErrorCode, string iErrorMessage, Dictionary<string, object> iResult, object iSenderID)
	{
		Debug.LogError("GH: SyncPlayerModelFailedfulHander(" + iErrorCode + ")" + iErrorMessage);
		StopCoroutine("SyncPLayerModelSoon");
		StartCoroutine("SyncPLayerModelSoon");
	}

	private IEnumerator SyncPLayerModelSoon()
	{
		yield return new WaitForSeconds(GameModel.instance.serverVars.syncPlayerModelWait * 60);
		SyncPlayerModel(iForceToSync: false);
	}

	private void BossDeathHandler(bool iIsDramaticKill, WeaponID iWeaponID, BodyPart iBodyPart, bool iHadCrown)
	{
		playerInfo.IncrementTotalKillCount();
	}
}
