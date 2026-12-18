using System;
using UnityEngine;

public static class GHUtility
{
	public static AudioClip[] allClips = new AudioClip[100];

	public static object GetEnum(Type enumType, string value1)
	{
		if (Enum.IsDefined(enumType, value1))
		{
			return Enum.Parse(enumType, value1);
		}
		return null;
	}

	public static string EncodeWithBase64(byte[] iByte)
	{
		return Convert.ToBase64String(iByte);
	}

	public static byte[] DecodeBase64ToByte(string iString)
	{
		return Convert.FromBase64String(iString);
	}

	public static void initAllSoundClips()
	{
		foreach (int value in Enum.GetValues(typeof(Sound)))
		{
			AudioClip audioClip = Resources.Load("Audio/" + (Sound)value) as AudioClip;
			if (audioClip == null)
			{
				Debug.LogWarning("unable to load sound:" + (Sound)value);
			}
			allClips[value] = audioClip;
		}
	}

	public static Vector3 GetWorldPos(Vector2 screenPos)
	{
		Ray ray = Camera.main.ScreenPointToRay(screenPos);
		float distance = (0f - ray.origin.z) / ray.direction.z;
		return ray.GetPoint(distance);
	}

	public static GameObject AlertPanel(string iMsg)
	{
		return AlertPanel(iMsg, string.Empty);
	}

	public static GameObject AlertPanel(string iMsg, string iTitle)
	{
		FontController fontController = GameController.instance.fontController;
		GameObject original = Resources.Load("Prefabs/MISC/AlertPanel/AlertPanelPrefab") as GameObject;
		GameObject gameObject = UnityEngine.Object.Instantiate(original) as GameObject;
		if (gameObject == null)
		{
			Debug.LogError("Alert Panel prefab not found!");
			return null;
		}
		Transform transform = gameObject.transform;
		SpriteText component = transform.FindChild("Title").GetComponent<SpriteText>();
		component.SetFont(fontController.GetAlertPanelTitleFont(), fontController.GetAlertPanelTitleMaterial());
		component.SetCharacterSize(fontController.GetAlertPanelTitleFontSize());
		component.Text = iTitle;
		SpriteText component2 = transform.FindChild("Description").GetComponent<SpriteText>();
		component2.SetFont(fontController.GetAlertPanelDescriptionFont(), fontController.GetAlertPanelDescriptionMaterial());
		component2.SetCharacterSize(fontController.GetAlertPanelDescriptionFontSize());
		component2.Text = iMsg;
		if (GameController.instance.deviceType == DeviceType.iPad)
		{
			gameObject.transform.localPosition += new Vector3(0f, 1.09f, 0f);
		}
		UIButton component3 = transform.FindChild("OkayButton").GetComponent<UIButton>();
		component3.SetValueChangedDelegate(OkayButtonDelegate);
		UIButton component4 = transform.FindChild("CloseButton").GetComponent<UIButton>();
		component4.SetValueChangedDelegate(OkayButtonDelegate);
		UIButton component5 = transform.FindChild("FakeButton").GetComponent<UIButton>();
		component5.width = 10f;
		component5.height = 7f;
		GameController.alertPanelZ -= 0.2f;
		transform.localPosition = new Vector3(transform.localPosition.x, transform.localPosition.y, GameController.alertPanelZ);
		if (GameController.alertPanelZ < -14f)
		{
			GameController.alertPanelZ = -7.2f;
		}
		return gameObject;
	}

	public static GameObject AlertPanel(string iMsg, string iTitle, UIButton iButton)
	{
		UIButton[] iButtons = new UIButton[1] { iButton };
		return AlertPanel(iMsg, iTitle, iButtons);
	}

	public static GameObject AlertPanel(string iMsg, string iTitle, UIButton[] iButtons)
	{
		GameObject gameObject = AlertPanel(iMsg, iTitle);
		for (int i = 0; i < iButtons.Length; i++)
		{
			iButtons[i].transform.parent = gameObject.transform;
			iButtons[i].transform.localPosition = new Vector3(1f, 0f, -0.2f);
		}
		return gameObject;
	}

	private static void OkayButtonDelegate(IUIObject obj)
	{
		UnityEngine.Object.DestroyObject(obj.transform.parent.gameObject);
	}

	public static void PlaySound(AudioClip[] iArray, Vector3 iPosition, float iVolume)
	{
		int num = iArray.Length;
		if (num > 0)
		{
			int num2 = (int)(Random.value * (float)num);
			if (iArray[num2] != null)
			{
				AudioSource.PlayClipAtPoint(iArray[num2], iPosition, GameController.instance.Volume * iVolume);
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
			AudioSource.PlayClipAtPoint(iAudioClip, iPosition, GameController.instance.Volume * iVolume);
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
		if (allClips[(int)iSound] != null)
		{
			AudioSource.PlayClipAtPoint(allClips[(int)iSound], iPosition, GameController.instance.Volume * iVolume);
		}
	}

	public static void PlaySound(AudioClip iAudioClip, Vector3 iPosition)
	{
		if (iAudioClip != null)
		{
			AudioSource.PlayClipAtPoint(iAudioClip, iPosition, GameController.instance.Volume);
		}
	}

	public static void PlaySound(AudioClip iAudioClip, float iVolume)
	{
		PlaySound(iAudioClip, new Vector3(0f, 0f, 0f), iVolume);
	}

	public static void PlaySound(AudioClip iAudioClip)
	{
		PlaySound(iAudioClip, new Vector3(0f, 0f, 0f), GameController.instance.Volume);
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
		AnimatePosition.Do(iGameObject, EZAnimation.ANIM_MODE.FromTo, iBegin, iDestination, EZAnimation.GetInterpolator(iEasing), iDuration, iDelay, iStartDel, iEndDel);
	}

	public static void ScaleTo(GameObject iGameObject, Vector3 iPosition, float iDuration)
	{
		ScaleTo(iGameObject, iPosition, iDuration, 0f, EZAnimation.EASING_TYPE.Linear, null, null);
	}

	public static void ScaleTo(GameObject iGameObject, Vector3 iPosition, float iDuration, float iDelay)
	{
		ScaleTo(iGameObject, iPosition, iDuration, iDelay, EZAnimation.EASING_TYPE.Linear, null, null);
	}

	public static void ScaleTo(GameObject iGameObject, Vector3 iPosition, float iDuration, float iDelay, EZAnimation.EASING_TYPE iEasing, EZAnimation.CompletionDelegate iStartDel, EZAnimation.CompletionDelegate iEndDel)
	{
		AnimateScale.Do(iGameObject, EZAnimation.ANIM_MODE.To, iPosition, EZAnimation.GetInterpolator(iEasing), iDuration, iDelay, iStartDel, iEndDel);
	}

	public static void ScaleBy(GameObject iGameObject, Vector3 iPosition, float iDuration)
	{
		ScaleBy(iGameObject, iPosition, iDuration, 0f, EZAnimation.EASING_TYPE.Linear, null, null);
	}

	public static void ScaleBy(GameObject iGameObject, Vector3 iPosition, float iDuration, float iDelay)
	{
		ScaleBy(iGameObject, iPosition, iDuration, iDelay, EZAnimation.EASING_TYPE.Linear, null, null);
	}

	public static void ScaleBy(GameObject iGameObject, Vector3 iPosition, float iDuration, float iDelay, EZAnimation.EASING_TYPE iEasing, EZAnimation.CompletionDelegate iStartDel, EZAnimation.CompletionDelegate iEndDel)
	{
		AnimateScale.Do(iGameObject, EZAnimation.ANIM_MODE.By, iPosition, EZAnimation.GetInterpolator(iEasing), iDuration, iDelay, iStartDel, iEndDel);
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
}
