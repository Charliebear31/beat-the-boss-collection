using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

public static class GHTool
{
	private const int PANEL_REMOVE_THRESHOLD = 50;

	private static List<GameObject> allPanels = new List<GameObject>();

	private static Vector3 NOTIFICATION_PANEL_POS = new Vector3(0f, 0f, -2f);

	public static GameObject confirmationPanelPrefab;

	public static GameObject alertPanelPrefab;

	public static GameObject battleRunAdPanelPrefab;

	public static GameObject fundingPanelPrefab;

	public static GameObject hud;

	public static GameObject checkBoxPanelPrefab;

	public static AudioClip[] allClips = new AudioClip[100];

	public static Vector3 RotatePointAboutOrigin(Vector3 point, Quaternion rotation)
	{
		return point;
	}

	public static void Log(string iString)
	{
		if (GameModel.needToLog)
		{
			Debug.Log(iString);
		}
	}

	public static string GetTimeSpanInString(TimeSpan iTime)
	{
		if (iTime < TimeSpan.Zero)
		{
			return "00:00:00";
		}
		StringBuilder stringBuilder = new StringBuilder();
		if (iTime.Days > 0)
		{
			if (iTime.Days > 2)
			{
				stringBuilder.Append(iTime.Days + "Days ");
			}
			else
			{
				stringBuilder.Append(iTime.Days + "Day ");
			}
		}
		if (iTime.Hours < 10)
		{
			stringBuilder.Append("0");
		}
		stringBuilder.Append(iTime.Hours + ":");
		if (iTime.Minutes < 10)
		{
			stringBuilder.Append("0");
		}
		stringBuilder.Append(iTime.Minutes + ":");
		if (iTime.Seconds < 10)
		{
			stringBuilder.Append("0");
		}
		stringBuilder.Append(iTime.Seconds);
		return stringBuilder.ToString();
	}

	public static object GetEnum(Type enumType, string value1)
	{
		if (Enum.IsDefined(enumType, value1))
		{
			return Enum.Parse(enumType, value1);
		}
		return null;
	}

	public static Vector3 GetScreenToWorldPoint(Vector3 iPosition)
	{
		return Camera.main.ScreenToWorldPoint(iPosition);
	}

	public static string GetMacAddress()
	{
		string empty = string.Empty;
		return empty.Trim();
	}

	public static string PutColonsInMacAddress(string iMacAddress)
	{
		if (iMacAddress == null || iMacAddress == string.Empty)
		{
			return string.Empty;
		}
		StringBuilder stringBuilder = new StringBuilder();
		for (int i = 0; i < iMacAddress.Length / 2; i++)
		{
			stringBuilder.Append(iMacAddress.Substring(i * 2, 2));
			if (i < iMacAddress.Length / 2 - 1)
			{
				stringBuilder.Append(":");
			}
		}
		return stringBuilder.ToString();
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

	public static void ChangeFont(GameObject iGameObject, string iNewSpriteName, string iFontCollection)
	{
	}

	public static void ChangeSprite(GameObject iGameObject, string iNewSpriteName)
	{
		tk2dSprite component = iGameObject.GetComponent<tk2dSprite>();
		if (component != null)
		{
			int spriteIdByName = component.GetSpriteIdByName(iNewSpriteName.Trim());
			if (spriteIdByName == 0)
			{
				Debug.LogWarning(iNewSpriteName + " returns ID = 0. Therefore, sprite is not set to new sprite");
			}
			else if (component.spriteId != spriteIdByName)
			{
				component.spriteId = spriteIdByName;
			}
		}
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

	public static void InitPanels(GameObject iConfirmationPanelPrefab, GameObject iAlertPanelPrefab, GameObject iBattleRunAdPanelPrefab, GameObject iFundingPanelPrefab, GameObject iHUD, GameObject iCheckBoxPanelPrefab)
	{
		confirmationPanelPrefab = iConfirmationPanelPrefab;
		alertPanelPrefab = iAlertPanelPrefab;
		battleRunAdPanelPrefab = iBattleRunAdPanelPrefab;
		fundingPanelPrefab = iFundingPanelPrefab;
		hud = iHUD;
		checkBoxPanelPrefab = iCheckBoxPanelPrefab;
	}

	public static GameObject CreateHUDPrefab(GameObject iPrefab, Vector3 iPosition)
	{
		GameObject gameObject = UnityEngine.Object.Instantiate(iPrefab) as GameObject;
		gameObject.transform.parent = hud.transform;
		gameObject.transform.localPosition = iPosition;
		return gameObject;
	}

	public static GameObject CreateHUDPrefab(GameObject iPrefab, Vector3 iPosition, Color iColor)
	{
		GameObject gameObject = CreateHUDPrefab(iPrefab, iPosition);
		if (gameObject.GetComponent<WeaponPartItemScript>() != null)
		{
			gameObject.GetComponent<WeaponPartItemScript>().setColor(iColor);
		}
		return gameObject;
	}

	public static GameObject CreatePanel(GameObject iPanelPrefab, Vector2 iPosition)
	{
		GameObject gameObject = UnityEngine.Object.Instantiate(iPanelPrefab) as GameObject;
		gameObject.transform.parent = hud.transform;
		gameObject.transform.localPosition = new Vector3(iPosition.x, iPosition.y, -9f - (float)allPanels.Count * 0.001f);
		allPanels.Add(gameObject);
		if (allPanels.Count > 50)
		{
			for (int num = allPanels.Count - 1; num >= 0; num--)
			{
				if (allPanels[num] == null)
				{
					allPanels.RemoveAt(num);
				}
			}
			for (int i = 0; i < allPanels.Count; i++)
			{
				Vector3 localPosition = allPanels[i].transform.localPosition;
				localPosition.z = -9f - (float)i * 0.001f;
				allPanels[i].transform.localPosition = localPosition;
			}
		}
		return gameObject;
	}

	public static GameObject CreatePanel(GameObject iPanelPrefab)
	{
		return CreatePanel(iPanelPrefab, NOTIFICATION_PANEL_POS);
	}

	public static PanelScript CreateConfirmationPanel(PanelScript.YesButtonDelegate iYesButtonDelegate, PanelScript.NoButtonDelegate iNoButtonDelegate, PanelScript.CloseButtonDelegate iCloseButtonDelegate, string iTitle, string iDescription)
	{
		return CreateConfirmationPanel(iYesButtonDelegate, iNoButtonDelegate, iCloseButtonDelegate, iTitle, iDescription, null, null);
	}

	public static PanelScript CreateConfirmationPanel(PanelScript.YesButtonDelegate iYesButtonDelegate, PanelScript.NoButtonDelegate iNoButtonDelegate, PanelScript.CloseButtonDelegate iCloseButtonDelegate, string iTitle, string iDescription, string iYesButtonText, string iNoButtonText)
	{
		GameObject gameObject = CreatePanel(confirmationPanelPrefab);
		PanelScript component = gameObject.GetComponent<PanelScript>();
		component.yesButtonDelegate = (PanelScript.YesButtonDelegate)Delegate.Combine(component.yesButtonDelegate, iYesButtonDelegate);
		component.noButtonDelegate = (PanelScript.NoButtonDelegate)Delegate.Combine(component.noButtonDelegate, iNoButtonDelegate);
		component.closeButtonDelegate = (PanelScript.CloseButtonDelegate)Delegate.Combine(component.closeButtonDelegate, iCloseButtonDelegate);
		component.SetTitle(iTitle, iUpdatePosition: false);
		component.SetDescription(iDescription, iUpdatePosition: true);
		if (iYesButtonText != null && iYesButtonText != string.Empty)
		{
			component.SetYesButtonText(iYesButtonText);
		}
		else
		{
			component.SetYesButtonText(Localization.GetLocalizedString(91));
		}
		if (iNoButtonText != null && iNoButtonText != string.Empty)
		{
			component.SetNoButtonText(iNoButtonText);
		}
		else
		{
			component.SetNoButtonText(Localization.GetLocalizedString(92));
		}
		return component;
	}

	public static PanelScript CreateCheckBoxPanel(PanelScript.YesButtonDelegate iYesButtonDelegate, PanelScript.NoButtonDelegate iNoButtonDelegate, PanelScript.CloseButtonDelegate iCloseButtonDelegate, PanelScript.CheckBoxButtonDelegate iCheckBoxDelegate, string iTitle, string iDescription, string iCheckBoxDescription, string iYesButtonText, string iNoButtonText)
	{
		GameObject gameObject = CreatePanel(checkBoxPanelPrefab);
		PanelScript component = gameObject.GetComponent<PanelScript>();
		component.yesButtonDelegate = (PanelScript.YesButtonDelegate)Delegate.Combine(component.yesButtonDelegate, iYesButtonDelegate);
		component.noButtonDelegate = (PanelScript.NoButtonDelegate)Delegate.Combine(component.noButtonDelegate, iNoButtonDelegate);
		component.closeButtonDelegate = (PanelScript.CloseButtonDelegate)Delegate.Combine(component.closeButtonDelegate, iCloseButtonDelegate);
		component.checkBoxButtonDelegate = (PanelScript.CheckBoxButtonDelegate)Delegate.Combine(component.checkBoxButtonDelegate, iCheckBoxDelegate);
		component.SetTitle(iTitle, iUpdatePosition: false);
		component.SetDescription(iDescription, iUpdatePosition: true);
		component.SetCheckBoxDescription(iCheckBoxDescription, iUpdatePosition: true);
		if (iYesButtonText != null && iYesButtonText != string.Empty)
		{
			component.SetYesButtonText(iYesButtonText);
		}
		else
		{
			component.SetYesButtonText(Localization.GetLocalizedString(91));
		}
		if (iNoButtonText != null && iNoButtonText != string.Empty)
		{
			component.SetNoButtonText(iNoButtonText);
		}
		else
		{
			component.SetNoButtonText(Localization.GetLocalizedString(92));
		}
		return component;
	}

	public static PanelScript CreateAlertPanel(PanelScript.YesButtonDelegate iYesButtonDelegate, PanelScript.CloseButtonDelegate iCloseButtonDelegate, string iTitle, string iDescription)
	{
		GameObject gameObject = CreatePanel(alertPanelPrefab);
		PanelScript component = gameObject.GetComponent<PanelScript>();
		component.yesButtonDelegate = (PanelScript.YesButtonDelegate)Delegate.Combine(component.yesButtonDelegate, iYesButtonDelegate);
		component.closeButtonDelegate = (PanelScript.CloseButtonDelegate)Delegate.Combine(component.closeButtonDelegate, iCloseButtonDelegate);
		component.SetTitle(iTitle, iUpdatePosition: false);
		component.SetDescription(iDescription, iUpdatePosition: true);
		return component;
	}

	public static PanelScript CreateBattleRunAdPanel(PanelScript.YesButtonDelegate iYesButtonDelegate)
	{
		GameObject gameObject = CreatePanel(battleRunAdPanelPrefab);
		PanelScript component = gameObject.GetComponent<PanelScript>();
		component.yesButtonDelegate = (PanelScript.YesButtonDelegate)Delegate.Combine(component.yesButtonDelegate, iYesButtonDelegate);
		return component;
	}

	public static PanelScript CreateAlertPanel(string iTitle, string iDescription)
	{
		return CreateAlertPanel(null, null, iTitle, iDescription);
	}

	public static FundingPanelScript CreateFundingPanel(FundingPanelScript.CloseButtonDelegate iCloseButtonDelegate, FundingPanelScript.CheapestButtonDelegate iCheapestButtonDelegate, FundingPanelScript.ValueButtonDelegate iValueButtonDelegate, string iTitle, string iDescription, string iconType, string buy, string iCheapestDescription, string iCheapestPrice, string iCheapestReward, string iValueDescription, string iValuePrice, string iValueReward, IAPItem iCheapPackage, IAPItem iValuePackage, bool ShowAds)
	{
		GameObject gameObject = CreatePanel(fundingPanelPrefab);
		FundingPanelScript component = gameObject.GetComponent<FundingPanelScript>();
		component.closeButtonDelegate = (FundingPanelScript.CloseButtonDelegate)Delegate.Combine(component.closeButtonDelegate, iCloseButtonDelegate);
		component.cheapestButtonDelegate = (FundingPanelScript.CheapestButtonDelegate)Delegate.Combine(component.cheapestButtonDelegate, iCheapestButtonDelegate);
		component.valueButtonDelegate = (FundingPanelScript.ValueButtonDelegate)Delegate.Combine(component.valueButtonDelegate, iValueButtonDelegate);
		component.SetTitle(iTitle, iUpdatePosition: false);
		component.SetDescription(iDescription, iUpdatePosition: true);
		component.SetBuy(buy);
		component.SetIcon(iconType);
		component.SetCheapestDescription(iCheapestDescription);
		component.SetCheapestPrice(iCheapestPrice);
		component.SetCheapestReward(iCheapestReward);
		component.SetValueDescription(iValueDescription);
		component.SetValuePrice(iValuePrice);
		component.SetValueReward(iValueReward);
		component.cheapPackage = iCheapPackage;
		component.valuePackage = iValuePackage;
		if (ShowAds)
		{
			component.ShowAds(iconType);
		}
		return component;
	}

	public static GameObject CreateNotificationPanel(string iMessage)
	{
		return null;
	}

	public static GameObject CreateNotificationPanel(string iMessage, float iDelay)
	{
		return null;
	}

	public static void FadeText(SpriteText iSpriteText, float iOpacity, float iDuration)
	{
		FadeTo(iSpriteText.gameObject, iOpacity, iDuration);
	}

	public static void MoveTo(GameObject iGameObject, Vector3 iPosition, float iDuration)
	{
		MoveTo(iGameObject, iPosition, iDuration, 0f, EZAnimation.EASING_TYPE.Linear, null, null);
	}

	public static void MoveTo(GameObject iGameObject, Vector3 iPosition, float iDuration, float iDelay)
	{
		MoveTo(iGameObject, iPosition, iDuration, iDelay, EZAnimation.EASING_TYPE.Linear, null, null);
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

	public static void Move(GameObject iGameObject, Vector3 iBegin, Vector3 iDestination, float iDuration, float iDelay, EZAnimation.EASING_TYPE iEasing, EZAnimation.CompletionDelegate iStartDel, EZAnimation.CompletionDelegate iEndDel)
	{
		StopAnimation(iGameObject);
		AnimatePosition.Do(iGameObject, EZAnimation.ANIM_MODE.FromTo, iBegin, iDestination, EZAnimation.GetInterpolator(iEasing), iDuration, iDelay, iStartDel, iEndDel);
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

	public static void PlaySound(AudioClip[] iArray, Vector3 iPosition, float iVolume)
	{
		int num = iArray.Length;
		if (num > 0)
		{
			int num2 = (int)(UnityEngine.Random.value * (float)num);
			if (iArray[num2] != null)
			{
				AudioSource.PlayClipAtPoint(iArray[num2], iPosition, GameModel.gameVolume * iVolume);
			}
		}
	}

	public static void PlaySound(AudioClip[] iArray, Vector3 iPosition)
	{
		PlaySound(iArray, iPosition, 1f);
	}

	public static void PlaySound(AudioClip iAudioClip, Vector3 iPosition, float iVolume)
	{
		if (iAudioClip != null)
		{
			AudioSource.PlayClipAtPoint(iAudioClip, iPosition, GameModel.gameVolume * iVolume);
		}
	}

	public static void PlaySound(Sound iSound)
	{
		PlaySound(iSound, 1f);
	}

	public static void PlaySound(Sound iSound, float iVolume)
	{
		PlaySound(iSound, Vector3.zero, iVolume);
	}

	public static void PlaySound(Sound iSound, Vector3 iPosition, float iVolume)
	{
		if (allClips[(int)iSound] == null)
		{
			AudioClip audioClip = Resources.Load("Audio/" + iSound) as AudioClip;
			allClips[(int)iSound] = audioClip;
		}
		if (allClips[(int)iSound] != null)
		{
			AudioSource.PlayClipAtPoint(allClips[(int)iSound], iPosition, GameModel.gameVolume * iVolume);
		}
	}

	public static void PlaySound(AudioClip iAudioClip, Vector3 iPosition)
	{
		if (iAudioClip != null)
		{
			PlaySound(iAudioClip, iPosition, GameModel.gameVolume);
		}
	}

	public static void PlaySound(AudioClip iAudioClip, float iVolume)
	{
		PlaySound(iAudioClip, new Vector3(0f, 0f, 0f), iVolume);
	}

	public static void PlaySound(AudioClip iAudioClip)
	{
		PlaySound(iAudioClip, new Vector3(0f, 0f, 0f), GameModel.gameVolume);
	}

	public static int GetRandomIndexFromIncrementalArray(float[] iArray)
	{
		int result = 0;
		if (iArray != null && iArray.Length > 1)
		{
			float max = iArray[iArray.Length - 1];
			float min = 0f;
			float num = UnityEngine.Random.Range(min, max);
			for (int i = 0; i < iArray.Length; i++)
			{
				if (num < iArray[i])
				{
					result = i;
					break;
				}
			}
		}
		return result;
	}

	public static float[] GetIncrementalArray(float[] iArray)
	{
		float[] array = new float[iArray.Length];
		float num = 0f;
		for (int i = 0; i < iArray.Length; i++)
		{
			num = (array[i] = num + iArray[i]);
		}
		return array;
	}

	public static string PrintArray(float[] iArray)
	{
		StringBuilder stringBuilder = new StringBuilder();
		for (int i = 0; i < iArray.Length; i++)
		{
			stringBuilder.Append(iArray[i].ToString());
			stringBuilder.Append(",");
		}
		return stringBuilder.ToString();
	}

	public static string PrintArray(int[] iArray)
	{
		StringBuilder stringBuilder = new StringBuilder();
		for (int i = 0; i < iArray.Length; i++)
		{
			stringBuilder.Append(iArray[i].ToString());
			stringBuilder.Append(",");
		}
		return stringBuilder.ToString();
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
}
