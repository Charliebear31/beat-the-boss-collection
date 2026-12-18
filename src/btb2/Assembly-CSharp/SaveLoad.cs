using System;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Formatters.Binary;
using UnityEngine;

public class SaveLoad
{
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

	public static void WriteSaveFile(string filename, object obj)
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

	public static object ReadSaveFile(string filename)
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
		Debug.Log("First time playing, no save file found");
		return null;
	}

	public static bool CheckIfRegularVerSavesExistAndroid()
	{
		bool result = false;
		if (Application.platform != RuntimePlatform.Android)
		{
			return result;
		}
		string text = "com.gamehivecorp.kicktheboss2";
		string documentPath = GetDocumentPath();
		documentPath = Directory.GetParent(documentPath).ToString();
		documentPath = Directory.GetParent(documentPath).ToString() + "/" + text;
		if (Directory.Exists(documentPath))
		{
			for (int i = 0; i < 3; i++)
			{
				string path = documentPath + "/filesKICK_THE_BOSS_2_SAVE_" + i + ".sav";
				if (File.Exists(path))
				{
					result = true;
					break;
				}
			}
		}
		return result;
	}

	public static void CopyRegularVerSaveFilesAndroid()
	{
		if (Application.platform != RuntimePlatform.Android)
		{
			return;
		}
		string text = "com.gamehivecorp.kicktheboss2";
		string documentPath = GetDocumentPath();
		documentPath = Directory.GetParent(documentPath).ToString();
		documentPath = Directory.GetParent(documentPath).ToString() + "/" + text;
		if (!Directory.Exists(documentPath))
		{
			return;
		}
		for (int i = 0; i < 3; i++)
		{
			string text2 = documentPath + "/filesKICK_THE_BOSS_2_SAVE_" + i + ".sav";
			string destFileName = GetDocumentPath() + "KICK_THE_BOSS_2_SAVE_" + i + ".sav";
			if (File.Exists(text2))
			{
				File.Copy(text2, destFileName, overwrite: true);
			}
		}
	}

	public static void UpdateRegularVerSaveFile()
	{
		SaveFile saveFile = null;
		int num = 0;
		int num2 = 0;
		for (int i = 0; i < 3; i++)
		{
			if (ReadSaveFile("KICK_THE_BOSS_2_SAVE_" + i + ".sav") is SaveFile saveFile2 && saveFile2.saveCount > num)
			{
				num2 = i;
				num = saveFile2.saveCount;
				saveFile = saveFile2;
			}
		}
		if (saveFile != null)
		{
			saveFile.promptCopyRegularSaveFiles = false;
			saveFile.weaponLevel[72] = -3;
			saveFile.weaponLevel[94] = -3;
			saveFile.weaponLevel[84] = -3;
			saveFile.weaponLevel[76] = -3;
			saveFile.weaponLevel[73] = -3;
			saveFile.weaponLevel[113] = -3;
			saveFile.lastSelectedBoss = BossID.BossJoeTeacher;
			saveFile.Save("KICK_THE_BOSS_2_SAVE_" + num2 + ".sav");
		}
	}
}
