using System;
using System.Collections;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

public class GHTool : MonoBehaviour
{
	private const float SLOW_MOTION_SPEED = 0.3f;

	public bool isInSlowMotion;

	public string SHA1Sum(string strToEncrypt)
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

	public string CreateOpenUDID()
	{
		int num = 40;
		int num2 = 0;
		string text = string.Empty;
		int num3 = 0;
		while (num2 < num)
		{
			num3 = Random.Range(48, 123);
			if ((num3 <= 57 || num3 >= 65) && (num3 <= 90 || num3 >= 97))
			{
				text += (char)num3;
				num2++;
			}
		}
		MonoBehaviour.print("result udid is:   " + text);
		return text;
	}

	public void FadeTo(GameObject iGameObject, float iOpacity, float iDuration)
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

	public void FadeObject(GameObject iGameObject, float iOpacity, float iInDuration, float iStayDuration, float iOutDuration)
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

	public void setNewColor(tk2dBaseSprite iBaseSprite, Color iColor)
	{
		if (iBaseSprite != null)
		{
			iBaseSprite.color = iColor;
		}
	}

	public Vector3 GetWorldPos(Vector2 screenPos)
	{
		Ray ray = Camera.main.ScreenPointToRay(screenPos);
		float distance = (0f - ray.origin.z) / ray.direction.z;
		return ray.GetPoint(distance);
	}

	private IEnumerator TurnOffSlowMotion(float iDur)
	{
		yield return new WaitForSeconds(iDur);
		Time.timeScale = 1f;
		Time.fixedDeltaTime = 0.02f * Time.timeScale;
		isInSlowMotion = false;
	}

	public void PlaySlowMotion(float iDur)
	{
		PlaySlowMotion(iDur, 0.3f);
	}

	public void PlaySlowMotion(float iDur, float iSlowRate)
	{
		if (!isInSlowMotion)
		{
			isInSlowMotion = true;
			Time.timeScale = iSlowRate;
			Time.fixedDeltaTime = 0.02f * Time.timeScale;
			StopCoroutine("TurnOffSlowMotion");
			float num = iDur * Time.timeScale;
			StartCoroutine("TurnOffSlowMotion", num);
		}
	}
}
