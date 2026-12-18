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
		if (Application.isEditor)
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
			throw;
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
			catch (SerializationException ex)
			{
				Debug.Log("Failed to deserialize. Reason: " + ex.Message);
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
}
