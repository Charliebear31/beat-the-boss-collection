using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class Objectives : MonoBehaviour
{
	private Dictionary<int, ObjRecord[]> objectives;

	public int currentObjSet { get; set; }

	private void CreateAllObjectivesInfo()
	{
		string path = "Documents/objectives";
		StringReader stringReader = null;
		TextAsset textAsset = (TextAsset)Resources.Load(path, typeof(TextAsset));
		stringReader = new StringReader(textAsset.text);
		if (stringReader == null)
		{
			Debug.Log("objectives.txt not found or not readable");
			return;
		}
		string text;
		while ((text = stringReader.ReadLine()) != null)
		{
			if (!(text.Trim() == string.Empty))
			{
				string[] array = text.Split(',');
				int key = Convert.ToInt32(array[0]);
				ObjRecord objRecord = default(ObjRecord);
				objRecord.setIndex = Convert.ToInt32(array[0]);
				objRecord.objIndex = Convert.ToInt32(array[1]);
				objRecord.description = array[2];
				objRecord.isCompleted = Convert.ToBoolean(array[3]);
				if (!objectives.ContainsKey(key))
				{
					ObjRecord[] array2 = new ObjRecord[3];
					array2[objRecord.objIndex] = objRecord;
					objectives.Add(key, array2);
				}
				else
				{
					ObjRecord[] array3 = objectives[key];
					array3[objRecord.objIndex] = objRecord;
				}
			}
		}
	}

	public ObjRecord[] getObjRecords(int objSet)
	{
		ObjRecord[] array = objectives[objSet];
		if (array == null || array.Length == 0)
		{
			MonoBehaviour.print("Does NOT contain objective set");
			return null;
		}
		return objectives[objSet];
	}

	public bool isObjSetCompleted(int objSet)
	{
		ObjRecord[] array = objectives[objSet];
		if (array == null || array.Length == 0)
		{
			MonoBehaviour.print("Does NOT contain objective set");
			return false;
		}
		ObjRecord[] array2 = array;
		for (int i = 0; i < array2.Length; i++)
		{
			ObjRecord objRecord = array2[i];
			if (!objRecord.isCompleted)
			{
				return false;
			}
		}
		return true;
	}

	public bool isObjCompleted(int objSet, int objIndex)
	{
		ObjRecord[] array = objectives[objSet];
		if (array == null || array.Length == 0 || objIndex >= array.Length)
		{
			MonoBehaviour.print("Does NOT contain objective set");
			return false;
		}
		return array[objIndex].isCompleted;
	}

	public string objDescription(int objSet, int objIndex)
	{
		ObjRecord[] array = objectives[objSet];
		if (array == null || array.Length == 0 || objIndex >= array.Length)
		{
			MonoBehaviour.print("Does NOT contain objective set");
			return string.Empty;
		}
		return array[objIndex].description;
	}

	public void UnlockObjective(int objIndex)
	{
		UnlockObjective(currentObjSet, objIndex);
	}

	public void UnlockObjective(int objSet, int objIndex)
	{
		ObjRecord[] array = objectives[objSet];
		array[objIndex].isCompleted = true;
	}
}
