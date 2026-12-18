using System;
using System.Collections.Generic;
using System.Runtime.Serialization;
using MiniJSON;
using UnityEngine;

[Serializable]
public class SaveFile : ISerializable
{
	public string lastSavedVersion = "1.0";

	public int saveCount;

	public string masterSaveString = string.Empty;

	public string lastUsedTexture;

	public string playerInfoSaveString;

	public bool needToSaveServerVars = true;

	public string serverVarsSaveString;

	public bool needToSaveWeaponModel = true;

	public string weaponModelSaveString;

	public bool needToSaveBossModel = true;

	public string stageModelSaveString;

	public bool needToSaveStageModel = true;

	public string bossModelSaveString;

	public string adsModelSaveString;

	public string instantBattleModelSaveString;

	public string gameModelSaveString;

	public bool needToSaveNarratorModel = true;

	public string narratorModelSaveString;

	public bool needToSaveObjectiveModel = true;

	public string objectiveModelSaveString;

	public SaveFile()
	{
		lastSavedVersion = GameModel.appVersion;
	}

	public SaveFile(SerializationInfo info, StreamingContext context)
	{
		saveCount = info.GetInt32("saveCount");
		lastSavedVersion = info.GetString("lastSavedVersion");
		masterSaveString = info.GetString("masterSaveString");
		masterSaveString = GHEncryption.SimpleDecrypt(masterSaveString);
		Dictionary<string, object> dictionary = Json.Deserialize(masterSaveString) as Dictionary<string, object>;
		if (dictionary.ContainsKey("playerInfoSaveString"))
		{
			playerInfoSaveString = GHTool.GetStringFromDict("playerInfoSaveString", dictionary);
		}
		if (dictionary.ContainsKey("serverVarsSaveString"))
		{
			serverVarsSaveString = GHTool.GetStringFromDict("serverVarsSaveString", dictionary);
		}
		if (dictionary.ContainsKey("weaponModelSaveString"))
		{
			weaponModelSaveString = GHTool.GetStringFromDict("weaponModelSaveString", dictionary);
		}
		if (dictionary.ContainsKey("objectiveModelSaveString"))
		{
			objectiveModelSaveString = GHTool.GetStringFromDict("objectiveModelSaveString", dictionary);
		}
		if (dictionary.ContainsKey("bossModelSaveString"))
		{
			bossModelSaveString = GHTool.GetStringFromDict("bossModelSaveString", dictionary);
		}
		if (dictionary.ContainsKey("stageModelSaveString"))
		{
			stageModelSaveString = GHTool.GetStringFromDict("stageModelSaveString", dictionary);
		}
		if (dictionary.ContainsKey("adsModelSaveString"))
		{
			adsModelSaveString = GHTool.GetStringFromDict("adsModelSaveString", dictionary);
		}
		if (dictionary.ContainsKey("instantBattleModelSaveString"))
		{
			instantBattleModelSaveString = GHTool.GetStringFromDict("instantBattleModelSaveString", dictionary);
		}
		if (dictionary.ContainsKey("gameModelSaveString"))
		{
			gameModelSaveString = GHTool.GetStringFromDict("gameModelSaveString", dictionary);
		}
		if (dictionary.ContainsKey("narratorModelSaveString"))
		{
			narratorModelSaveString = GHTool.GetStringFromDict("narratorModelSaveString", dictionary);
		}
		if (dictionary.ContainsKey("lastUsedTexture"))
		{
			lastUsedTexture = GHTool.GetStringFromDict("lastUsedTexture", dictionary);
		}
		string value = GHTool.SHA1Sum(playerInfoSaveString);
		lastUsedTexture = GHEncryption.SimpleDecrypt(lastUsedTexture);
		if (!lastUsedTexture.Equals(value))
		{
			if (GameModel.isTestMode)
			{
				Debug.LogError("save file is bad!!! An effing save file hacker!");
				GameModel.instance.playerModel.SetIsSaveFileHacker();
			}
			saveCount = -1;
		}
	}

	public void Save()
	{
		Dictionary<string, object> dictionary = new Dictionary<string, object>();
		dictionary["playerInfoSaveString"] = playerInfoSaveString;
		dictionary["serverVarsSaveString"] = serverVarsSaveString;
		dictionary["weaponModelSaveString"] = weaponModelSaveString;
		dictionary["objectiveModelSaveString"] = objectiveModelSaveString;
		dictionary["bossModelSaveString"] = bossModelSaveString;
		dictionary["stageModelSaveString"] = stageModelSaveString;
		dictionary["adsModelSaveString"] = adsModelSaveString;
		dictionary["instantBattleModelSaveString"] = instantBattleModelSaveString;
		dictionary["gameModelSaveString"] = gameModelSaveString;
		dictionary["narratorModelSaveString"] = narratorModelSaveString;
		lastUsedTexture = GHTool.SHA1Sum(playerInfoSaveString);
		lastUsedTexture = GHEncryption.SimpleEncrypt(lastUsedTexture);
		dictionary["lastUsedTexture"] = lastUsedTexture;
		masterSaveString = Json.Serialize(dictionary);
		if (GameModel.isTestMode)
		{
			Debug.Log("masterSaveString:" + masterSaveString);
		}
		masterSaveString = GHEncryption.SimpleEncrypt(masterSaveString);
		saveCount++;
		SaveModel.WriteSaveFile(SaveModel.GetSaveFileName(saveCount % 3), this, typeof(SaveFile));
	}

	void ISerializable.GetObjectData(SerializationInfo info, StreamingContext context)
	{
		info.AddValue("saveCount", saveCount);
		info.AddValue("lastSavedVersion", GameModel.appVersion);
		info.AddValue("masterSaveString", masterSaveString);
	}
}
