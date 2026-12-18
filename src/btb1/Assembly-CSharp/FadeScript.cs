using System.Collections;
using UnityEngine;

public class FadeScript : MonoBehaviour
{
	private bool destroyInFadeObjectEnum = true;

	public void FadeObject(float iOpacity, float iDuration)
	{
		StartCoroutine(FadeObjectEnum(iOpacity, iDuration));
	}

	private IEnumerator FadeObjectEnum(float iOpacity, float iDuration)
	{
		tk2dBaseSprite iBaseSprite = base.gameObject.GetComponent<tk2dBaseSprite>();
		if (iBaseSprite != null)
		{
			float timer = 0f;
			float timeToWait = Time.deltaTime;
			float updateFreq = 1f / timeToWait;
			float opacityIncrement = (iOpacity - iBaseSprite.color.a) / (iDuration * updateFreq);
			Color newColor = iBaseSprite.color;
			while (timer <= iDuration)
			{
				yield return new WaitForSeconds(timeToWait);
				timer += timeToWait;
				newColor.a += opacityIncrement;
				if (newColor.a > 1f)
				{
					newColor.a = 1f;
				}
				else if (newColor.a < 0f)
				{
					newColor.a = 0f;
				}
				SetNewColor(iBaseSprite, newColor);
			}
			yield return new WaitForSeconds(timeToWait);
			newColor.a = iOpacity;
			SetNewColor(iBaseSprite, newColor);
		}
		if (destroyInFadeObjectEnum)
		{
			Object.Destroy(this);
		}
	}

	private void SetNewColor(tk2dBaseSprite iBaseSprite, Color iColor)
	{
		if (iBaseSprite != null)
		{
			iBaseSprite.color = iColor;
		}
	}

	private IEnumerator FadeObjectEnum(float iOriginalOpacity, float iOpacity, float iInDuration, float iStayDuration, float iOutDuration)
	{
		destroyInFadeObjectEnum = false;
		StartCoroutine(FadeObjectEnum(iOpacity, iInDuration));
		yield return new WaitForSeconds(iInDuration + iStayDuration);
		StartCoroutine(FadeObjectEnum(iOriginalOpacity, iOutDuration));
		yield return new WaitForSeconds(iOutDuration + 1f);
		Object.Destroy(this);
	}

	public void FadeObject(float iOriginalOpacity, float iOpacity, float iInDuration, float iStayDuration, float iOutDuration)
	{
		StartCoroutine(FadeObjectEnum(iOriginalOpacity, iOpacity, iInDuration, iStayDuration, iOutDuration));
	}

	public void FadeObject(float iOpacity, float iInDuration, float iStayDuration, float iOutDuration)
	{
		StartCoroutine(FadeObjectEnum(0f, iOpacity, iInDuration, iStayDuration, iOutDuration));
	}
}
