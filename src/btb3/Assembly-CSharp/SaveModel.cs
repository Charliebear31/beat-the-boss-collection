using System;
using System.Collections;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Formatters.Binary;
using UnityEngine;

public class SaveModel : MonoBehaviour
{
	public DateTime lastTimeElapsedUpdateTime;

	public bool promptCopyRegularSaveFiles;

	private const int SAVEFILE_COUNT = 3;

	private SaveFile currentSaveFile;

	private void Awake()
	{
		StartCoroutine(AutoSaveLoop());
	}

	public void SaveToSaveFile()
	{
		if (GameModel.instance.isGameLoaded)
		{
			if (currentSaveFile.needToSaveServerVars)
			{
				currentSaveFile.needToSaveServerVars = false;
				currentSaveFile.serverVarsSaveString = GameModel.instance.serverVars.GetJSONString();
			}
			if (currentSaveFile.needToSaveWeaponModel)
			{
				currentSaveFile.needToSaveWeaponModel = false;
				currentSaveFile.weaponModelSaveString = GameModel.instance.weaponModel.GetJSONString();
			}
			if (currentSaveFile.needToSaveBossModel)
			{
				currentSaveFile.needToSaveBossModel = false;
				currentSaveFile.bossModelSaveString = GameModel.instance.bossModel.GetJSONString();
			}
			if (currentSaveFile.needToSaveStageModel)
			{
				currentSaveFile.needToSaveStageModel = false;
				currentSaveFile.stageModelSaveString = GameModel.instance.stageModel.GetJSONString();
			}
			if (currentSaveFile.needToSaveObjectiveModel)
			{
				currentSaveFile.needToSaveObjectiveModel = false;
				currentSaveFile.objectiveModelSaveString = GameModel.instance.objectiveModel.GetJSONObjectives();
			}
			if (currentSaveFile.needToSaveNarratorModel)
			{
				currentSaveFile.narratorModelSaveString = GameModel.instance.narratorModel.GetJSONString();
			}
			currentSaveFile.playerInfoSaveString = GameModel.instance.playerModel.playerInfo.GetJSONString();
			currentSaveFile.adsModelSaveString = AdsModel.instance.GetJSONString();
			currentSaveFile.instantBattleModelSaveString = GameModel.instance.instantBattleModel.GetJSONString();
			currentSaveFile.gameModelSaveString = GameModel.instance.GetJSONString();
			currentSaveFile.Save();
		}
	}

	public void SetNeedToSaveServerVars()
	{
		if (currentSaveFile != null)
		{
			currentSaveFile.needToSaveServerVars = true;
		}
	}

	public void SetNeedToSaveWeaponModel()
	{
		if (currentSaveFile != null)
		{
			currentSaveFile.needToSaveWeaponModel = true;
		}
	}

	public void SetNeedToSaveBossModel()
	{
		if (currentSaveFile != null)
		{
			currentSaveFile.needToSaveBossModel = true;
		}
	}

	public void SetNeedToSaveStageModel()
	{
		if (currentSaveFile != null)
		{
			currentSaveFile.needToSaveStageModel = true;
		}
	}

	public void SetNeedToSaveObjectiveModel()
	{
		if (currentSaveFile != null)
		{
			currentSaveFile.needToSaveObjectiveModel = true;
		}
	}

	public void LoadGame()
	{
		currentSaveFile = GetLatestSaveFile();
		if (currentSaveFile == null)
		{
			Debug.Log("No Save File Found, Creating new save file as new game");
			currentSaveFile = new SaveFile();
		}
		PlayScene instance = PlayScene.instance;
		lastTimeElapsedUpdateTime = GameModel.instance.GetCurrentUTCDateTime();
		if (GameModel.updateCoinsDelegate != null)
		{
			GameModel.updateCoinsDelegate(GameModel.instance.playerModel.playerInfo.GetCoins());
		}
		if (GameModel.updateDiamondsDelegate != null)
		{
			GameModel.updateDiamondsDelegate(GameModel.instance.playerModel.playerInfo.GetDiamonds());
		}
		if (GameModel.updateHeartsDelegate != null)
		{
			GameModel.updateHeartsDelegate(GameModel.instance.playerModel.playerInfo.GetRevives());
		}
		instance.SelectStage(GameModel.instance.playerModel.playerInfo.lastSelectedStage);
		GameModel.instance.playerModel.UpdateCoinsRate();
	}

	public static string GetSaveFileName(int iIndex)
	{
		return "BEAT_THE_BOSS_3_SAVE_" + iIndex + ".adat";
	}

	public SaveFile GetLatestSaveFile()
	{
		if (currentSaveFile == null)
		{
			int num = 0;
			int iIndex = 0;
			for (int i = 0; i < 3; i++)
			{
				if (ReadSaveFile(GetSaveFileName(i), typeof(SaveFile)) is SaveFile saveFile && saveFile.saveCount > num)
				{
					iIndex = i;
					num = saveFile.saveCount;
					currentSaveFile = saveFile;
				}
			}
			if (currentSaveFile == null)
			{
				if (GameModel.isTestMode)
				{
					MonoBehaviour.print("No save file founded, creating a new master save file. It's a new game! ");
				}
			}
			else if (GameModel.isTestMode)
			{
				MonoBehaviour.print("Loading save file:" + GetSaveFileName(iIndex) + ", save count:" + currentSaveFile.saveCount);
			}
		}
		return currentSaveFile;
	}

	public string SaveAndPrintStats()
	{
		return string.Empty;
	}

	public static string GetDocumentPath()
	{
		string result = string.Empty;
		if (Application.platform == RuntimePlatform.Android)
		{
			string persistentDataPath = Application.persistentDataPath;
			result = persistentDataPath.Replace(".apk", "/Documents/");
			result = result.Replace("app", string.Empty);
		}
		else if (Application.platform == RuntimePlatform.IPhonePlayer)
		{
			result = Application.persistentDataPath.Substring(0, Application.persistentDataPath.Length - 5);
			result = result.Substring(0, result.LastIndexOf('/')) + "/Documents/";
		}
		else if (Application.isEditor)
		{
			result = string.Empty;
		}
		return result;
	}

	public static void WriteSaveFile(string filename, object obj, Type iFileType)
	{
		string path = GetDocumentPath() + filename;
		FileStream fileStream = new FileStream(path, FileMode.Create);
		BinaryFormatter binaryFormatter = new BinaryFormatter();
		try
		{
			binaryFormatter.Serialize(fileStream, obj);
		}
		catch (SerializationException ex)
		{
			Debug.LogError("GH: Failed to serialize. Reason: " + ex.Message);
		}
		finally
		{
			fileStream.Close();
		}
	}

	public static object ReadSaveFile(string filename, Type iFileType)
	{
		string path = GetDocumentPath() + filename;
		if (File.Exists(path))
		{
			Stream stream = File.Open(path, FileMode.Open, FileAccess.Read);
			BinaryFormatter binaryFormatter = new BinaryFormatter();
			object result = null;
			try
			{
				result = binaryFormatter.Deserialize(stream);
			}
			catch (Exception ex)
			{
				Debug.LogError("GH:Failed to deserialize. Reason: " + ex.Message);
			}
			finally
			{
				stream.Close();
			}
			return result;
		}
		return null;
	}

	public void LoadDefaultLanguage()
	{
		SystemLanguage systemLanguage = Application.systemLanguage;
		Language iLanguage = Language.English;
		switch (systemLanguage)
		{
		case SystemLanguage.Chinese:
			iLanguage = Language.ChineseSimp;
			break;
		case SystemLanguage.Japanese:
			iLanguage = Language.Japanese;
			break;
		case SystemLanguage.Swedish:
			iLanguage = Language.Swedish;
			break;
		case SystemLanguage.French:
			iLanguage = Language.French;
			break;
		case SystemLanguage.German:
			iLanguage = Language.German;
			break;
		case SystemLanguage.Spanish:
			iLanguage = Language.Spanish;
			break;
		case SystemLanguage.Korean:
			iLanguage = Language.Korean;
			break;
		case SystemLanguage.Russian:
			iLanguage = Language.Russian;
			break;
		case SystemLanguage.Italian:
			iLanguage = Language.Italian;
			break;
		case SystemLanguage.Danish:
			iLanguage = Language.Danish;
			break;
		case SystemLanguage.Dutch:
			iLanguage = Language.Dutch;
			break;
		case SystemLanguage.Turkish:
			iLanguage = Language.Turkish;
			break;
		case SystemLanguage.Norwegian:
			iLanguage = Language.Norwegian;
			break;
		}
		GameModel.instance.ChangeLanguage(iLanguage);
	}

	private IEnumerator AutoSaveLoop()
	{
		while (true)
		{
			yield return new WaitForSeconds(120f);
			GameModel.instance.SaveGame();
		}
	}
}
