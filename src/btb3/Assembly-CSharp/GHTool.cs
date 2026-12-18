using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using UTNotifications;
using UnityEngine;

public static class GHTool
{
	private static Dictionary<Enum, string> enumStringCache = new Dictionary<Enum, string>();

	public static Vector3 GetWorldPos(Vector2 screenPos)
	{
		Ray ray = Camera.main.ScreenPointToRay(screenPos);
		float distance = (0f - ray.origin.z) / ray.direction.z;
		return ray.GetPoint(distance);
	}

	public static Vector3 GetScreenPos(Vector2 screenPos)
	{
		return Camera.main.ScreenToWorldPoint(screenPos);
	}

	public static string[] ParseRow(string input)
	{
		string[] array = new string[100];
		string[] array2 = input.Split(',');
		bool flag = false;
		string text = string.Empty;
		int num = 0;
		for (int i = 0; i < array2.Length; i++)
		{
			if (!flag)
			{
				if (array2[i].Equals(string.Empty))
				{
					text = string.Empty;
				}
				else if (array2[i].Substring(0, 1).Equals("\""))
				{
					if (array2[i].Substring(array2[i].Length - 1, 1) == "\"")
					{
						text = array2[i].Substring(1, array2[i].Length - 2);
					}
					else
					{
						flag = true;
						text = array2[i].Substring(1);
					}
				}
				else
				{
					text = array2[i];
				}
			}
			else if (!array2[i].Equals(string.Empty))
			{
				if (array2[i].Substring(array2[i].Length - 1, 1) == "\"")
				{
					flag = false;
					text = text + "," + array2[i].Substring(0, array2[i].Length - 1);
				}
				else
				{
					text = text + "," + array2[i];
				}
			}
			if (!flag)
			{
				array[num] = text;
				num++;
			}
		}
		return array;
	}

	public static object GetEnum(Type enumType, string value1)
	{
		if (Enum.IsDefined(enumType, value1))
		{
			return Enum.Parse(enumType, value1);
		}
		return null;
	}

	public static int CompareVersion(string iServerVersion, string iClientVersion)
	{
		string[] array = iServerVersion.Split(".".ToCharArray());
		string[] array2 = iClientVersion.Split(".".ToCharArray());
		int result = 0;
		for (int i = 0; i < array.Length; i++)
		{
			int result2 = 0;
			int.TryParse(array[i], out result2);
			int result3 = 0;
			int.TryParse(array2[i], out result3);
			if (result2 > result3)
			{
				result = -1;
				break;
			}
			if (result2 < result3)
			{
				result = 1;
				break;
			}
		}
		return result;
	}

	public static string SHA1Sum(string strToEncrypt)
	{
		UTF8Encoding uTF8Encoding = new UTF8Encoding();
		byte[] bytes = uTF8Encoding.GetBytes(strToEncrypt);
		SHA1CryptoServiceProvider sHA1CryptoServiceProvider = new SHA1CryptoServiceProvider();
		byte[] array = sHA1CryptoServiceProvider.ComputeHash(bytes);
		string text = string.Empty;
		for (int i = 0; i < array.Length; i++)
		{
			text += Convert.ToString(array[i], 16).PadLeft(2, '0');
		}
		return text.PadLeft(32, '0');
	}

	public static string ReplaceNumberInString(string iStr, int iNumber)
	{
		string empty = string.Empty;
		char[] anyOf = new char[11]
		{
			'0', '1', '2', '3', '4', '5', '6', '7', '8', '9',
			'0'
		};
		int num = iStr.IndexOfAny(anyOf);
		int startIndex = iStr.IndexOf(" ", num);
		string text = iStr.Substring(0, num);
		string text2 = iStr.Substring(startIndex);
		return text + iNumber + text2;
	}

	public static string ReplaceStringInString(string iOriginalString, string iBracketString, string iReplaceBy)
	{
		if (iOriginalString != null && iBracketString != null && iReplaceBy != null)
		{
			string empty = string.Empty;
			int num = iOriginalString.IndexOf(iBracketString);
			int startIndex = num + iBracketString.Length;
			if (num < 0)
			{
				return iOriginalString;
			}
			string text = iOriginalString.Substring(0, num);
			string text2 = iOriginalString.Substring(startIndex);
			return text + iReplaceBy + text2;
		}
		return iOriginalString;
	}

	public static string ReplaceNumberInString(string iStr)
	{
		string empty = string.Empty;
		char[] anyOf = new char[11]
		{
			'0', '1', '2', '3', '4', '5', '6', '7', '8', '9',
			'0'
		};
		int num = iStr.IndexOfAny(anyOf);
		int num2 = iStr.IndexOf(" ", num);
		string text = iStr.Substring(0, num);
		string text2 = iStr.Substring(num2);
		string text3 = iStr.Substring(num, num2 - num);
		return text + text3 + text2;
	}

	public static void ShowCrashError(string iMessage)
	{
		Debug.LogError(iMessage);
	}

	public static void MoveTo(GameObject iGameObject, Vector3 iPosition, float iDuration)
	{
		MoveTo(iGameObject, iPosition, iDuration, 0f, EZAnimation.EASING_TYPE.Linear, null, null);
	}

	public static void MoveTo(GameObject iGameObject, Vector3 iPosition, float iDuration, float iDelay)
	{
		MoveTo(iGameObject, iPosition, iDuration, iDelay, EZAnimation.EASING_TYPE.Linear, null, null);
	}

	public static void MoveTo(GameObject iGameObject, Vector3 iPosition, EZAnimation.EASING_TYPE iEasing, float iDuration, float iDelay)
	{
		MoveTo(iGameObject, iPosition, iDuration, iDelay, iEasing, null, null);
	}

	public static void MoveTo(GameObject iGameObject, Vector3 iPosition, float iDuration, float iDelay, EZAnimation.EASING_TYPE iEasing, EZAnimation.CompletionDelegate iStartDel, EZAnimation.CompletionDelegate iEndDel)
	{
		StopAnimation(iGameObject);
		AnimatePosition.Do(iGameObject, EZAnimation.ANIM_MODE.To, iPosition, EZAnimation.GetInterpolator(iEasing), iDuration, iDelay, iStartDel, iEndDel);
	}

	public static void MoveBy(GameObject iGameObject, Vector3 iPosition, float iDuration)
	{
		MoveBy(iGameObject, iPosition, iDuration, 0f, EZAnimation.EASING_TYPE.Linear, null, null);
	}

	public static void MoveBy(GameObject iGameObject, Vector3 iPosition, float iDuration, float iDelay)
	{
		MoveBy(iGameObject, iPosition, iDuration, iDelay, EZAnimation.EASING_TYPE.Linear, null, null);
	}

	public static void MoveBy(GameObject iGameObject, Vector3 iPosition, float iDuration, float iDelay, EZAnimation.EASING_TYPE iEasing, EZAnimation.CompletionDelegate iStartDel, EZAnimation.CompletionDelegate iEndDel)
	{
		StopAnimation(iGameObject);
		AnimatePosition.Do(iGameObject, EZAnimation.ANIM_MODE.By, iPosition, EZAnimation.GetInterpolator(iEasing), iDuration, iDelay, iStartDel, iEndDel);
	}

	public static void Move(GameObject iGameObject, Vector3 iBegin, Vector3 iDestination, float iDuration)
	{
		Move(iGameObject, iBegin, iDestination, iDuration, 0f, EZAnimation.EASING_TYPE.Linear, null, null);
	}

	public static void Move(GameObject iGameObject, Vector3 iBegin, Vector3 iDestination, float iDuration, float iDelay)
	{
		Move(iGameObject, iBegin, iDestination, iDuration, iDelay, EZAnimation.EASING_TYPE.Linear, null, null);
	}

	public static void Move(GameObject iGameObject, Vector3 iBegin, Vector3 iDestination, float iDuration, float iDelay, EZAnimation.EASING_TYPE iEasing)
	{
		Move(iGameObject, iBegin, iDestination, iDuration, iDelay, iEasing, null, null);
	}

	public static void Move(GameObject iGameObject, Vector3 iBegin, Vector3 iDestination, float iDuration, float iDelay, EZAnimation.EASING_TYPE iEasing, EZAnimation.CompletionDelegate iStartDel, EZAnimation.CompletionDelegate iEndDel)
	{
		StopAnimation(iGameObject);
		AnimatePosition.Do(iGameObject, EZAnimation.ANIM_MODE.FromTo, iBegin, iDestination, EZAnimation.GetInterpolator(iEasing), iDuration, iDelay, iStartDel, iEndDel);
	}

	public static void MoveIn(GameObject iGameObject)
	{
		if (iGameObject == null)
		{
			Debug.LogWarning("GameObject is null in GHTool.Move()");
			return;
		}
		UILocationInfo component = iGameObject.GetComponent<UILocationInfo>();
		if (component == null)
		{
			Debug.LogError(iGameObject.name + " doesn't have UILocationInfo");
			return;
		}
		Vector3 bakedPosition = GetBakedPosition(iGameObject, isIn: true);
		if (component.animDuration == 0f)
		{
			bakedPosition.z = iGameObject.transform.position.z;
			iGameObject.transform.position = bakedPosition;
		}
		else if (component != null)
		{
			Vector3 iPosition = bakedPosition;
			if (iGameObject.transform.parent != null)
			{
				iPosition = bakedPosition - iGameObject.transform.parent.transform.position;
				iPosition.z = iGameObject.transform.localPosition.z;
			}
			MoveTo(iGameObject, iPosition, component.InAnimationType, component.animDuration, component.delay);
		}
	}

	public static void MoveOut(GameObject iGameObject)
	{
		if (iGameObject == null)
		{
			Debug.LogWarning("GameObject is null in GHTool.Move()");
			return;
		}
		UILocationInfo component = iGameObject.GetComponent<UILocationInfo>();
		if (component == null)
		{
			Debug.LogError(iGameObject.name + " doesn't have UILocationInfo");
			return;
		}
		Vector3 bakedPosition = GetBakedPosition(iGameObject, isIn: false);
		if (component.animDuration == 0f)
		{
			bakedPosition.z = iGameObject.transform.position.z;
			iGameObject.transform.position = bakedPosition;
		}
		else if (component != null)
		{
			Vector3 iPosition = bakedPosition;
			if (iGameObject.transform.parent != null)
			{
				iPosition = bakedPosition - iGameObject.transform.parent.transform.position;
				iPosition.z = iGameObject.transform.localPosition.z;
			}
			MoveTo(iGameObject, iPosition, component.InAnimationType, component.animDuration, component.delay);
		}
	}

	public static Vector3 GetBakedPosition(GameObject iGameObject, bool isIn)
	{
		return GetBakedPosition(iGameObject, isIn, iIgoreMinAspectRatio: false);
	}

	public static Vector3 GetBakedPosition(GameObject iGameObject, bool isIn, bool iIgoreMinAspectRatio)
	{
		UILocationInfo component = iGameObject.GetComponent<UILocationInfo>();
		if (component == null)
		{
			return Vector3.zero;
		}
		Camera camera;
		if (PlayScene.instance != null)
		{
			camera = HUD.instance.hudCamera;
		}
		else
		{
			camera = GameObject.Find("0HUDCamera").GetComponent<Camera>();
			Debug.Log("camera : " + camera);
		}
		float num = camera.orthographicSize;
		float aspect = camera.aspect;
		float num2 = num * aspect;
		if (GameModel.IsIPad())
		{
			num = 1.3333334f;
		}
		else if (!iIgoreMinAspectRatio && aspect < 1.5f)
		{
			num = camera.orthographicSize * aspect / 1.5f;
		}
		Vector3 zero = Vector3.zero;
		zero = (isIn ? ((!GameModel.IsIPad()) ? component.Pos_IN : component.Pos_IN_IPAD) : ((!GameModel.IsIPad()) ? component.Pos_OUT : component.Pos_OUT_IPAD));
		zero.x *= num2;
		zero.y *= num;
		zero.x += camera.transform.position.x;
		zero.y += camera.transform.position.y;
		zero.z = iGameObject.transform.position.z;
		Collider component2 = component.gameObject.GetComponent<Collider>();
		if (component2 != null)
		{
			zero -= component2.bounds.center - component2.transform.position;
			if (component.anchor == UILocationInfo.Anchor.TopLeft)
			{
				zero.x += component2.bounds.extents.x;
				zero.y += 0f - component2.bounds.extents.y;
			}
			else if (component.anchor == UILocationInfo.Anchor.TopRight)
			{
				zero.x += 0f - component2.bounds.extents.x;
				zero.y += 0f - component2.bounds.extents.y;
			}
			else if (component.anchor == UILocationInfo.Anchor.BottomLeft)
			{
				zero.x += component2.bounds.extents.x;
				zero.y += component2.bounds.extents.y;
			}
			else if (component.anchor == UILocationInfo.Anchor.BottomRight)
			{
				zero.x += 0f - component2.bounds.extents.x;
				zero.y += component2.bounds.extents.y;
			}
			else if (component.anchor == UILocationInfo.Anchor.TopCenter)
			{
				zero.y += 0f - component2.bounds.extents.y;
			}
			else if (component.anchor == UILocationInfo.Anchor.CenterLeft)
			{
				zero.x += component2.bounds.extents.x;
			}
			else if (component.anchor == UILocationInfo.Anchor.CenterRight)
			{
				zero.x += 0f - component2.bounds.extents.x;
			}
			else if (component.anchor == UILocationInfo.Anchor.BottomCenter)
			{
				zero.y += component2.bounds.extents.y;
			}
		}
		return zero;
	}

	public static void ScaleTo(GameObject iGameObject, Vector3 iScale, float iDuration)
	{
		ScaleTo(iGameObject, iScale, iDuration, 0f, EZAnimation.EASING_TYPE.Linear, null, null);
	}

	public static void ScaleTo(GameObject iGameObject, Vector3 iScale, float iDuration, EZAnimation.EASING_TYPE iEasingType)
	{
		ScaleTo(iGameObject, iScale, iDuration, 0f, iEasingType, null, null);
	}

	public static void ScaleTo(GameObject iGameObject, Vector3 iScale, float iDuration, float iDelay)
	{
		ScaleTo(iGameObject, iScale, iDuration, iDelay, EZAnimation.EASING_TYPE.Linear, null, null);
	}

	public static void ScaleTo(GameObject iGameObject, Vector3 iScale, float iDuration, float iDelay, EZAnimation.EASING_TYPE iEasing, EZAnimation.CompletionDelegate iStartDel, EZAnimation.CompletionDelegate iEndDel)
	{
		AnimateScale.Do(iGameObject, EZAnimation.ANIM_MODE.To, iScale, EZAnimation.GetInterpolator(iEasing), iDuration, iDelay, iStartDel, iEndDel);
	}

	public static void ScaleBy(GameObject iGameObject, Vector3 iScale, float iDuration)
	{
		ScaleBy(iGameObject, iScale, iDuration, 0f, EZAnimation.EASING_TYPE.Linear, null, null);
	}

	public static void ScaleBy(GameObject iGameObject, Vector3 iScale, float iDuration, float iDelay)
	{
		ScaleBy(iGameObject, iScale, iDuration, iDelay, EZAnimation.EASING_TYPE.Linear, null, null);
	}

	public static void ScaleBy(GameObject iGameObject, Vector3 iScale, float iDuration, float iDelay, EZAnimation.EASING_TYPE iEasing, EZAnimation.CompletionDelegate iStartDel, EZAnimation.CompletionDelegate iEndDel)
	{
		AnimateScale.Do(iGameObject, EZAnimation.ANIM_MODE.By, iScale, EZAnimation.GetInterpolator(iEasing), iDuration, iDelay, iStartDel, iEndDel);
	}

	public static void Scale(GameObject iGameObject, Vector3 iBegin, Vector3 iDestination, float iDuration)
	{
		Scale(iGameObject, iBegin, iDestination, iDuration, 0f, EZAnimation.EASING_TYPE.Linear, null, null);
	}

	public static void Scale(GameObject iGameObject, Vector3 iBegin, Vector3 iDestination, float iDuration, float iDelay)
	{
		Scale(iGameObject, iBegin, iDestination, iDuration, iDelay, EZAnimation.EASING_TYPE.Linear, null, null);
	}

	public static void Scale(GameObject iGameObject, Vector3 iBegin, Vector3 iDestination, float iDuration, float iDelay, EZAnimation.EASING_TYPE iEasing, EZAnimation.CompletionDelegate iStartDel, EZAnimation.CompletionDelegate iEndDel)
	{
		AnimateScale.Do(iGameObject, EZAnimation.ANIM_MODE.FromTo, iBegin, iDestination, EZAnimation.GetInterpolator(iEasing), iDuration, iDelay, iStartDel, iEndDel);
	}

	public static void RotateTo(GameObject iGameObject, Vector3 iPosition, float iDuration)
	{
		RotateTo(iGameObject, iPosition, iDuration, 0f, EZAnimation.EASING_TYPE.Linear, null, null);
	}

	public static void RotateTo(GameObject iGameObject, Vector3 iPosition, float iDuration, float iDelay)
	{
		RotateTo(iGameObject, iPosition, iDuration, iDelay, EZAnimation.EASING_TYPE.Linear, null, null);
	}

	public static void RotateTo(GameObject iGameObject, Vector3 iPosition, float iDuration, float iDelay, EZAnimation.EASING_TYPE iEasing, EZAnimation.CompletionDelegate iStartDel, EZAnimation.CompletionDelegate iEndDel)
	{
		AnimateRotation.Do(iGameObject, EZAnimation.ANIM_MODE.To, iPosition, EZAnimation.GetInterpolator(iEasing), iDuration, iDelay, iStartDel, iEndDel);
	}

	public static void RotateBy(GameObject iGameObject, Vector3 iPosition, float iDuration)
	{
		RotateBy(iGameObject, iPosition, iDuration, 0f, EZAnimation.EASING_TYPE.Linear, null, null);
	}

	public static void RotateBy(GameObject iGameObject, Vector3 iPosition, float iDuration, float iDelay)
	{
		RotateBy(iGameObject, iPosition, iDuration, iDelay, EZAnimation.EASING_TYPE.Linear, null, null);
	}

	public static void RotateBy(GameObject iGameObject, Vector3 iPosition, float iDuration, float iDelay, EZAnimation.EASING_TYPE iEasing, EZAnimation.CompletionDelegate iStartDel, EZAnimation.CompletionDelegate iEndDel)
	{
		AnimateRotation.Do(iGameObject, EZAnimation.ANIM_MODE.By, iPosition, EZAnimation.GetInterpolator(iEasing), iDuration, iDelay, iStartDel, iEndDel);
	}

	public static void Rotate(GameObject iGameObject, Vector3 iBegin, Vector3 iDestination, float iDuration)
	{
		Rotate(iGameObject, iBegin, iDestination, iDuration, 0f, EZAnimation.EASING_TYPE.Linear, null, null);
	}

	public static void Rotate(GameObject iGameObject, Vector3 iBegin, Vector3 iDestination, float iDuration, float iDelay)
	{
		Rotate(iGameObject, iBegin, iDestination, iDuration, iDelay, EZAnimation.EASING_TYPE.Linear, null, null);
	}

	public static void Rotate(GameObject iGameObject, Vector3 iBegin, Vector3 iDestination, float iDuration, float iDelay, EZAnimation.EASING_TYPE iEasing, EZAnimation.CompletionDelegate iStartDel, EZAnimation.CompletionDelegate iEndDel)
	{
		AnimateRotation.Do(iGameObject, EZAnimation.ANIM_MODE.FromTo, iBegin, iDestination, EZAnimation.GetInterpolator(iEasing), iDuration, iDelay, iStartDel, iEndDel);
	}

	public static bool GetBoolFromDict(string iKey, Dictionary<string, object> iDictionary)
	{
		if (iDictionary == null)
		{
			Debug.LogError("Dictionary data is null for " + iKey);
		}
		bool result = false;
		if (iDictionary != null && iDictionary.ContainsKey(iKey))
		{
			bool.TryParse(string.Concat(iDictionary[iKey], string.Empty), out result);
		}
		else
		{
			Debug.LogWarning("Key does not exist in Dictionary data:" + iKey);
		}
		return result;
	}

	public static int GetIntFromDict(string iKey, Dictionary<string, object> iDictionary)
	{
		if (iDictionary == null)
		{
			Debug.LogError("Dictionary data is null for " + iKey);
		}
		int result = 0;
		if (iDictionary != null && iDictionary.ContainsKey(iKey))
		{
			int.TryParse(string.Concat(iDictionary[iKey], string.Empty), out result);
		}
		else
		{
			Debug.LogWarning("Key does not exist in Dictionary data:" + iKey);
		}
		return result;
	}

	public static long GetLongFromDict(string iKey, Dictionary<string, object> iDictionary)
	{
		if (iDictionary == null)
		{
			Debug.LogError("Dictionary data is null for " + iKey);
		}
		long result = 0L;
		if (iDictionary != null && iDictionary.ContainsKey(iKey))
		{
			long.TryParse(string.Concat(iDictionary[iKey], string.Empty), out result);
		}
		else
		{
			Debug.LogWarning("Key does not exist in Dictionary data:" + iKey);
		}
		return result;
	}

	public static Dictionary<string, int> ConvertToIntDictionary(Dictionary<string, object> iDictionary)
	{
		Dictionary<string, int> dictionary = new Dictionary<string, int>();
		foreach (string key in iDictionary.Keys)
		{
			int result = 0;
			int.TryParse(string.Concat(iDictionary[key], string.Empty), out result);
			dictionary[key] = result;
		}
		return dictionary;
	}

	public static Dictionary<string, bool> ConvertToBoolDictionary(Dictionary<string, object> iDictionary)
	{
		Dictionary<string, bool> dictionary = new Dictionary<string, bool>();
		foreach (string key in iDictionary.Keys)
		{
			bool result = false;
			bool.TryParse(string.Concat(iDictionary[key], string.Empty), out result);
			dictionary[key] = result;
		}
		return dictionary;
	}

	public static Dictionary<string, DateTime> ConvertToTimeDictionary(Dictionary<string, object> iDictionary)
	{
		Dictionary<string, DateTime> dictionary = new Dictionary<string, DateTime>();
		foreach (string key in iDictionary.Keys)
		{
			DateTime result = DateTime.MinValue;
			DateTime.TryParse(string.Concat(iDictionary[key], string.Empty), out result);
			dictionary[key] = result;
		}
		return dictionary;
	}

	public static List<int> ConvertToIntList(List<object> iList)
	{
		List<int> list = new List<int>();
		for (int i = 0; i < iList.Count; i++)
		{
			int result = 0;
			int.TryParse(string.Concat(iList[i], string.Empty), out result);
			list.Add(result);
		}
		return list;
	}

	public static List<bool> ConvertToBoolList(List<object> iList)
	{
		List<bool> list = new List<bool>();
		for (int i = 0; i < iList.Count; i++)
		{
			bool result = false;
			bool.TryParse(string.Concat(iList[i], string.Empty), out result);
			list.Add(result);
		}
		return list;
	}

	public static float GetFloatFromDict(string iKey, Dictionary<string, object> iDictionary)
	{
		if (iDictionary == null)
		{
			Debug.LogError("Dictionary data is null for " + iKey);
		}
		float result = 0f;
		if (iDictionary != null && iDictionary.ContainsKey(iKey))
		{
			float.TryParse(string.Concat(iDictionary[iKey], string.Empty), out result);
		}
		else
		{
			Debug.LogWarning("Key does not exist in Dictionary data:" + iKey);
		}
		return result;
	}

	public static DateTime GetDateTimeFromDict(string iKey, Dictionary<string, object> iDictionary)
	{
		if (iDictionary == null)
		{
			Debug.LogError("Dictionary data is null for " + iKey);
		}
		DateTime result = DateTime.MinValue;
		if (iDictionary != null && iDictionary.ContainsKey(iKey))
		{
			DateTime.TryParse(string.Concat(iDictionary[iKey], string.Empty), out result);
		}
		else
		{
			Debug.LogWarning("Key does not exist in Dictionary data:" + iKey);
		}
		return result;
	}

	public static string GetStringFromDict(string iKey, Dictionary<string, object> iDictionary, bool iShowWarning)
	{
		if (iDictionary == null)
		{
			Debug.LogError("Dictionary data is null for " + iKey);
		}
		string result = string.Empty;
		if (iDictionary != null && iDictionary.ContainsKey(iKey))
		{
			result = string.Concat(iDictionary[iKey], string.Empty);
		}
		else if (iShowWarning)
		{
			Debug.LogWarning("Key does not exist in Dictionary data:" + iKey);
		}
		return result;
	}

	public static string GetStringFromDict(string iKey, Dictionary<string, object> iDictionary)
	{
		return GetStringFromDict(iKey, iDictionary, iShowWarning: true);
	}

	public static string ShowTimeSpan(TimeSpan iTimeSpan)
	{
		if (iTimeSpan.Days > 0)
		{
			return $"{iTimeSpan.Days}d {iTimeSpan.Hours:00}:{iTimeSpan.Minutes:00}:{iTimeSpan.Seconds:00}";
		}
		return $"{iTimeSpan.Hours:00}:{iTimeSpan.Minutes:00}:{iTimeSpan.Seconds:00}";
	}

	public static string ShowTimeSpanHoursMinutesSeconds(TimeSpan iTimeSpan)
	{
		return $"{(int)iTimeSpan.TotalHours:00}:{iTimeSpan.Minutes:00}:{iTimeSpan.Seconds:00}";
	}

	public static string ShowTimeSpanHoursMinutes(TimeSpan iTimeSpan)
	{
		return $"{(int)iTimeSpan.TotalHours:00}:{iTimeSpan.Minutes:00}";
	}

	public static string ShowTimeSpanHoursMinutesAMPM(TimeSpan iTimeSpan)
	{
		bool flag = false;
		int num = iTimeSpan.Hours;
		if (num >= 12)
		{
			flag = true;
		}
		if (num >= 13)
		{
			num -= 12;
		}
		string text = $"{num:00}:{iTimeSpan.Minutes:00}";
		if (flag)
		{
			return text + "pm";
		}
		return text + "am";
	}

	public static void CancelAllLocalNotifications()
	{
	}

	public static void DoLocalNotification(int iWaitSecond, string iText, string iAction, int iNotificationId)
	{
		Manager.Instance.ScheduleNotification(iWaitSecond, iText, iAction, iNotificationId);
		Manager.Instance.ScheduleNotification(iWaitSecond, iText, iAction, iNotificationId);
	}

	public static void Shake(GameObject iGameObject, Vector3 iMagnitude, float iOscillation, float iDuration, float iDelay)
	{
		ShakeRotation.Do(iGameObject, iMagnitude, iOscillation, iDuration, iDelay, null, null);
	}

	public static void StopAnimation(GameObject iGameObject)
	{
		StopAnimation(iGameObject, iEnd: false);
	}

	public static void StopAnimation(GameObject iGameObject, bool iEnd)
	{
		EZAnimator.instance.Stop(iGameObject, iEnd);
	}

	public static void SetNewColor(tk2dBaseSprite iBaseSprite, Color iColor)
	{
		if (iBaseSprite != null)
		{
			iBaseSprite.color = iColor;
		}
	}

	public static void ChangeSprite(GameObject iGameObject, string iNewSpriteName)
	{
		if (iGameObject == null)
		{
			return;
		}
		tk2dSprite component = iGameObject.GetComponent<tk2dSprite>();
		if (!(component != null))
		{
			return;
		}
		int spriteIdByName = component.GetSpriteIdByName(iNewSpriteName.Trim());
		if (spriteIdByName == 0)
		{
			if (false)
			{
				Debug.LogWarning(iNewSpriteName + " returns ID = 0. Therefore, sprite is not set to new sprite");
			}
		}
		else if (component.spriteId != spriteIdByName)
		{
			component.spriteId = spriteIdByName;
		}
	}

	public static void ChangeSprite(tk2dBaseSprite iSprite, string iNewSpriteName)
	{
		if (iSprite != null)
		{
			int spriteIdByName = iSprite.GetSpriteIdByName(iNewSpriteName);
			if (spriteIdByName == 0)
			{
				Debug.LogWarning(iNewSpriteName + " returns ID = 0. Therefore, sprite is not set to new sprite");
			}
			else if (iSprite.spriteId != spriteIdByName)
			{
				iSprite.spriteId = spriteIdByName;
			}
		}
	}

	public static void SwitchImageTo(GameObject prefab, string name)
	{
		tk2dSprite component = prefab.GetComponent<tk2dSprite>();
		if (component != null && name != null && name.Trim() != string.Empty)
		{
			int spriteIdByName = component.GetSpriteIdByName(name);
			if (spriteIdByName == 0)
			{
				Debug.LogWarning(name + " returns ID = 0. Therefore, sprite is not set to new sprite");
			}
			else if (spriteIdByName != component.spriteId)
			{
				component.spriteId = spriteIdByName;
			}
		}
	}

	public static void FadeTo(GameObject iGameObject, float iOpacity, float iDuration)
	{
		if (!(iGameObject == null))
		{
			FadeScript component = iGameObject.GetComponent<FadeScript>();
			if (component != null)
			{
				UnityEngine.Object.Destroy(component);
			}
			component = iGameObject.AddComponent<FadeScript>();
			component.FadeObject(iOpacity, iDuration);
		}
	}

	public static void FadeObject(GameObject iGameObject, float iOpacity, float iInDuration, float iStayDuration, float iOutDuration)
	{
		if (!(iGameObject == null))
		{
			FadeScript component = iGameObject.GetComponent<FadeScript>();
			if (component != null)
			{
				UnityEngine.Object.Destroy(component);
			}
			component = iGameObject.AddComponent<FadeScript>();
			component.FadeObject(iOpacity, iInDuration, iStayDuration, iOutDuration);
		}
	}

	public static void FadeText(SpriteText iSpriteText, float iOpacity, float iDuration)
	{
		FadeTo(iSpriteText.gameObject, iOpacity, iDuration);
	}

	public static void DestroyIfTooFar(GameObject iGO, Collider iParentCollider, DestroyIfTooFarFromParentScript.DestroyIfTooFarDelegate iDestroyIfTooFarHandler, bool iDestroyAutomatically)
	{
		DestroyIfTooFarFromParentScript destroyIfTooFarFromParentScript = iGO.AddComponent<DestroyIfTooFarFromParentScript>();
		destroyIfTooFarFromParentScript.InitScript(iParentCollider, iDestroyIfTooFarHandler, iDestroyAutomatically);
	}

	public static bool CheckMaxRange(GameObject Object1, GameObject Object2, double maxDistance)
	{
		return CheckRange(Object1, Object2, maxDistance, 999.0);
	}

	public static bool CheckMinRange(GameObject Object1, GameObject Object2, double minDistance)
	{
		return CheckRange(Object1, Object2, 0.0, minDistance);
	}

	public static bool CheckRange(GameObject Object1, GameObject Object2, double minDistance, double MaxDistance)
	{
		double num = Object1.gameObject.transform.position.x - Object2.gameObject.transform.position.x;
		double num2 = Object1.gameObject.transform.position.y - Object2.gameObject.transform.position.y;
		if (num * num + num2 * num2 > minDistance * minDistance && num * num + num2 * num2 < MaxDistance * MaxDistance)
		{
			return true;
		}
		return false;
	}

	public static bool CheckRange(Vector3 Object1, Vector3 Object2, double minDistance, double MaxDistance)
	{
		double num = Object1.x - Object2.x;
		double num2 = Object1.y - Object2.y;
		if (num * num + num2 * num2 > minDistance * minDistance && num * num + num2 * num2 < MaxDistance * MaxDistance)
		{
			return true;
		}
		return false;
	}

	public static string ConvertVersionTo2Digits(string iVersion)
	{
		string[] array = iVersion.Split('.');
		string result = iVersion;
		Debug.LogError("newString length:" + array.Length);
		if (array.Length >= 2)
		{
			result = array[0] + "." + array[1];
		}
		return result;
	}

	public static GameObject CreateHUDPrefab(GameObject iPrefab, Vector3 iPosition)
	{
		GameObject gameObject = UnityEngine.Object.Instantiate(iPrefab);
		gameObject.transform.parent = HUD.instance.transform;
		gameObject.transform.localPosition = iPosition;
		return gameObject;
	}

	public static Texture GetSkinFrom(SkinID iWeaponSkin)
	{
		if (iWeaponSkin == SkinID.None)
		{
			return null;
		}
		Texture texture = Resources.Load("Skins/" + iWeaponSkin) as Texture;
		if (!texture)
		{
			Debug.LogError("Could not find Skin");
		}
		return texture;
	}

	public static T GetValueOrDefault<T>(string key, Dictionary<string, object> iDictionary, T valueIfNotFound = default(T))
	{
		if (iDictionary == null || !iDictionary.TryGetValue(key, out var value) || !TryConvert<T>(value, out var converted))
		{
			return valueIfNotFound;
		}
		return converted;
	}

	public static T GetValueOrEmpty<T>(string key, Dictionary<string, object> iDictionary) where T : new()
	{
		if (iDictionary == null || !iDictionary.TryGetValue(key, out var value) || value == null || !TryConvert<T>(value, out var converted))
		{
			return new T();
		}
		return converted;
	}

	public static bool TryConvert<T>(object obj, out T converted)
	{
		try
		{
			if (obj is T)
			{
				converted = (T)obj;
			}
			else if (typeof(T).IsEnum)
			{
				converted = (T)Enum.Parse(typeof(T), obj.ToString());
			}
			else
			{
				converted = (T)Convert.ChangeType(obj, typeof(T));
			}
		}
		catch (Exception)
		{
			converted = default(T);
			return false;
		}
		return true;
	}

	public static List<float> GetListOfFloats(List<object> list)
	{
		List<float> list2 = new List<float>();
		for (int i = 0; i < list.Count; i++)
		{
			list2.Add(float.Parse(list[i].ToString()));
		}
		return list2;
	}

	public static List<int> GetListOfInts(List<object> list)
	{
		List<int> list2 = new List<int>();
		for (int i = 0; i < list.Count; i++)
		{
			list2.Add(int.Parse(list[i].ToString()));
		}
		return list2;
	}

	public static List<T> GetListOfEnums<T>(List<object> list)
	{
		List<T> list2 = new List<T>();
		for (int i = 0; i < list.Count; i++)
		{
			list2.Add(GetEnum<T>(list[i].ToString()));
		}
		return list2;
	}

	public static string GetEnumString(object value)
	{
		if (value.GetType().IsEnum)
		{
			return GetEnumString((Enum)value);
		}
		Debug.LogError(string.Concat("<", value, "> is not an enum."));
		return value.ToString();
	}

	public static string GetEnumString(Enum value)
	{
		if (enumStringCache.ContainsKey(value))
		{
			return enumStringCache[value];
		}
		string name = Enum.GetName(value.GetType(), value);
		enumStringCache[value] = name;
		return name;
	}

	public static T GetEnum<T>(string value)
	{
		try
		{
			return (T)Enum.Parse(typeof(T), value);
		}
		catch (Exception)
		{
			Debug.LogError("Failed to convert <" + value + "> to " + typeof(T));
		}
		return default(T);
	}

	public static List<string> ConvertListObjectToListString(List<object> list)
	{
		List<string> list2 = new List<string>();
		for (int i = 0; i < list.Count; i++)
		{
			list2.Add(list[i].ToString());
		}
		return list2;
	}

	public static string GetAdvertisingID()
	{
		string result = string.Empty;
		Application.RequestAdvertisingIdentifierAsync(delegate(string advertisingId, bool trackingEnabled, string errorMsg)
		{
			result = advertisingId;
		});
		return result;
	}
}
