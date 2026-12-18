using System.Collections;
using UnityEngine;

public class FadeScript : MonoBehaviour
{
	public bool startFaded;

	public bool loopFade;

	public float loopFadeDuration = 5f;

	public float fadeOutAmount;

	public float fadeInAmount = 1f;

	public float delayStart;

	public bool destroyInFadeObjectEnum = true;

	protected float fadeTimer;

	protected tk2dBaseSprite baseSprite;

	protected SpriteText baseText;

	protected bool isDelayed;

	protected bool isFadingIn;

	protected bool isFading;

	protected float fadeTime;

	protected float startOpacity;

	protected float endOpacity;

	protected float holdTime;

	protected float fadeOutTime;

	protected bool isHolding;

	public void Start()
	{
		if (delayStart != 0f)
		{
			isDelayed = true;
			StartCoroutine(DelayStart(delayStart));
		}
		baseSprite = base.gameObject.GetComponent<tk2dBaseSprite>();
		if (baseSprite != null && startFaded)
		{
			Color color = baseSprite.color;
			color.a = fadeOutAmount;
			baseSprite.color = color;
			isFadingIn = true;
		}
		baseText = base.gameObject.GetComponent<SpriteText>();
		if (baseText != null && startFaded)
		{
			Color color2 = baseText.Color;
			color2.a = fadeOutAmount;
			baseText.Color = color2;
			isFadingIn = true;
		}
	}

	private IEnumerator DelayStart(float delayTime)
	{
		yield return new WaitForSeconds(delayTime);
		isDelayed = false;
	}

	public void Update()
	{
		if (isDelayed)
		{
			return;
		}
		if (loopFade)
		{
			fadeTimer += Time.deltaTime;
			if (fadeTimer >= loopFadeDuration)
			{
				isFadingIn = !isFadingIn;
				fadeTimer = 0f;
			}
			else
			{
				if (baseSprite != null)
				{
					Color color = baseSprite.color;
					if (isFadingIn)
					{
						color.a = fadeOutAmount + (fadeInAmount - fadeOutAmount) * (fadeTimer / loopFadeDuration);
					}
					else
					{
						color.a = fadeOutAmount + (fadeInAmount - fadeOutAmount) * ((loopFadeDuration - fadeTimer) / loopFadeDuration);
					}
					baseSprite.color = color;
				}
				if (baseText != null)
				{
					Color color2 = baseText.Color;
					if (isFadingIn)
					{
						color2.a = fadeOutAmount + (fadeInAmount - fadeOutAmount) * (fadeTimer / loopFadeDuration);
					}
					else
					{
						color2.a = fadeOutAmount + (fadeInAmount - fadeOutAmount) * ((loopFadeDuration - fadeTimer) / loopFadeDuration);
					}
					baseText.Color = color2;
				}
			}
		}
		if (isFading)
		{
			fadeTimer += Time.deltaTime;
			if (fadeTimer > fadeTime)
			{
				isFading = false;
				fadeTimer = 0f;
				if (baseSprite != null)
				{
					Color color3 = baseSprite.color;
					color3.a = endOpacity;
					baseSprite.color = color3;
				}
				if (baseText != null)
				{
					Color color4 = baseText.Color;
					color4.a = endOpacity;
					baseText.Color = color4;
				}
				if (destroyInFadeObjectEnum)
				{
					Object.Destroy(this);
				}
				else
				{
					isHolding = true;
					fadeTime = holdTime;
				}
			}
			else
			{
				if (baseSprite != null)
				{
					Color color5 = baseSprite.color;
					color5.a = startOpacity + (endOpacity - startOpacity) * (fadeTimer / fadeTime);
					baseSprite.color = color5;
				}
				if (baseText != null)
				{
					Color color6 = baseText.Color;
					color6.a = startOpacity + (endOpacity - startOpacity) * (fadeTimer / fadeTime);
					baseText.Color = color6;
				}
			}
		}
		if (isHolding)
		{
			fadeTimer += Time.deltaTime;
			if (fadeTimer >= fadeTime)
			{
				isHolding = false;
				fadeTimer = 0f;
				fadeTime = fadeOutTime;
				destroyInFadeObjectEnum = true;
				float num = startOpacity;
				startOpacity = endOpacity;
				endOpacity = num;
				isFading = true;
			}
		}
	}

	public void FadeObject(float iOpacity, float iDuration)
	{
		fadeTime = iDuration;
		fadeTimer = 0f;
		if (baseSprite == null)
		{
			baseSprite = base.gameObject.GetComponent<tk2dBaseSprite>();
		}
		if (baseSprite != null)
		{
			startOpacity = baseSprite.color.a;
		}
		if (baseText == null)
		{
			baseText = base.gameObject.GetComponent<SpriteText>();
		}
		if (baseText != null)
		{
			startOpacity = baseText.Color.a;
		}
		endOpacity = iOpacity;
		isFading = true;
	}

	public void FadeObject(float iOriginalOpacity, float iOpacity, float iInDuration, float iStayDuration, float iOutDuration)
	{
		destroyInFadeObjectEnum = false;
		fadeTime = iInDuration;
		fadeTimer = 0f;
		startOpacity = iOriginalOpacity;
		endOpacity = iOpacity;
		if (baseSprite == null)
		{
			baseSprite = base.gameObject.GetComponent<tk2dBaseSprite>();
		}
		if (baseText == null)
		{
			baseText = base.gameObject.GetComponent<SpriteText>();
		}
		isFading = true;
	}

	public void FadeObject(float iOpacity, float iInDuration, float iStayDuration, float iOutDuration)
	{
		FadeObject(0f, iOpacity, iInDuration, iStayDuration, iOutDuration);
	}

	private void SetNewColor(tk2dBaseSprite iBaseSprite, Color iColor)
	{
		if (iBaseSprite != null)
		{
			iBaseSprite.color = iColor;
		}
	}

	private void SetNewColor(tk2dTextMesh iBaseText, Color iColor)
	{
		if (iBaseText != null)
		{
			iBaseText.color = iColor;
			iBaseText.Commit();
		}
	}
}
