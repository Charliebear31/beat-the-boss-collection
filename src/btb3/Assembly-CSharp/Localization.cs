using System.Collections.Generic;
using UnityEngine;

public class Localization : MonoBehaviour
{
	private static Dictionary<int, string[]> allStrings = new Dictionary<int, string[]>();

	private void Awake()
	{
		InitScript();
	}

	private void InitScript()
	{
		string path = "Documents/Localization";
		TextAsset textAsset = (TextAsset)Resources.Load(path, typeof(TextAsset));
		if (textAsset == null)
		{
			Debug.LogError("Can't load Documents/Localization.txt");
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
			if (!(array2[0].Trim() == "Key") && !(array2[0].Trim() == string.Empty))
			{
				int result = 0;
				int.TryParse(array2[0], out result);
				string[] array3 = new string[GHConst.LANGUAGE_COUNT];
				int num = 2;
				for (int j = 0; j < GHConst.LANGUAGE_COUNT; j++)
				{
					array3[j] = array2[num + j];
				}
				allStrings[result] = array3;
			}
		}
	}

	public static string GetLocalizedString(int iKey)
	{
		string result = string.Empty;
		if (allStrings.ContainsKey(iKey))
		{
			result = allStrings[iKey][(int)GameModel.language];
		}
		else
		{
			Debug.LogError(string.Concat("Localized string KEY: (", iKey, ") not found for LANGUAGE: ", GameModel.language, "!  Damn You!"));
		}
		return result;
	}

	public static string GetLocalizedString(string iString)
	{
		return iString;
	}

	public static string GetHeartString(float iCount)
	{
		if (iCount <= 1f)
		{
			return GetLocalizedString(10);
		}
		return GetLocalizedString(11);
	}

	public static string GetDiamondString(float iCount)
	{
		if (iCount <= 1f)
		{
			return GetLocalizedString(8);
		}
		return GetLocalizedString(9);
	}

	public static string GetCoinString(float iCount)
	{
		if (iCount <= 1f)
		{
			return GetLocalizedString(6);
		}
		return GetLocalizedString(7);
	}
}
