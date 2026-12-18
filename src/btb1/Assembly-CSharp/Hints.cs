using System;
using System.IO;
using UnityEngine;

public class Hints : MonoBehaviour
{
	private HintsRecord[] hints;

	private int hintCount;

	public int currentHintSet { get; set; }

	private void CreateAllHintsInfo()
	{
		hints = new HintsRecord[999];
		string path = "Documents/hints";
		StringReader stringReader = null;
		TextAsset textAsset = (TextAsset)Resources.Load(path, typeof(TextAsset));
		stringReader = new StringReader(textAsset.text);
		if (stringReader == null)
		{
			Debug.Log("hints.txt not found or not readable");
			return;
		}
		string text;
		while ((text = stringReader.ReadLine()) != null)
		{
			if (!(text.Trim() == string.Empty))
			{
				string[] array = text.Split(',');
				MonoBehaviour.print("hi");
				HintsRecord hintsRecord = new HintsRecord();
				hintsRecord.hintIndex = Convert.ToInt32(array[0]);
				hints[hintCount] = hintsRecord;
				hintCount++;
			}
		}
	}

	public string getHintDescription()
	{
		return hints[0].hintDescription[0];
	}
}
