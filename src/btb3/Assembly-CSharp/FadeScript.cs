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

	protected LWFSprite baseLWFSprite;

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
		baseLWFSprite = base.gameObject.GetComponent<LWFSprite>();
		if (baseLWFSprite != null && startFaded)
		{
			Color color3 = baseLWFSprite.GetComponent<Renderer>().material.color;
			color3.a = fadeOutAmount;
			baseLWFSprite.GetComponent<Renderer>().material.color = color3;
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
				if (baseLWFSprite != null)
				{
					Color color3 = baseLWFSprite.GetComponent<Renderer>().material.color;
					if (isFadingIn)
					{
						color3.a = fadeOutAmount + (fadeInAmount - fadeOutAmount) * (fadeTimer / loopFadeDuration);
					}
					else
					{
						color3.a = fadeOutAmount + (fadeInAmount - fadeOutAmount) * ((loopFadeDuration - fadeTimer) / loopFadeDuration);
					}
					baseLWFSprite.GetComponent<Renderer>().material.color = color3;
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
					Color color4 = baseSprite.color;
					color4.a = endOpacity;
					baseSprite.color = color4;
				}
				if (baseText != null)
				{
					Color color5 = baseText.Color;
					color5.a = endOpacity;
					baseText.Color = color5;
				}
				if (baseLWFSprite != null)
				{
					Color color6 = baseLWFSprite.GetComponent<Renderer>().material.color;
					color6.a = endOpacity;
					baseLWFSprite.GetComponent<Renderer>().material.color = color6;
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
					Color color7 = baseSprite.color;
					color7.a = startOpacity + (endOpacity - startOpacity) * (fadeTimer / fadeTime);
					baseSprite.color = color7;
				}
				if (baseText != null)
				{
					Color color8 = baseText.Color;
					color8.a = startOpacity + (endOpacity - startOpacity) * (fadeTimer / fadeTime);
					baseText.Color = color8;
				}
				if (baseLWFSprite != null)
				{
					Color color9 = baseLWFSprite.GetComponent<Renderer>().material.color;
					color9.a = startOpacity + (endOpacity - startOpacity) * (fadeTimer / fadeTime);
					baseLWFSprite.GetComponent<Renderer>().material.color = color9;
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
		if (baseLWFSprite == null)
		{
			baseLWFSprite = base.gameObject.GetComponent<LWFSprite>();
		}
		if (baseLWFSprite != null)
		{
			startOpacity = baseLWFSprite.GetComponent<Renderer>().material.color.a;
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
		if (baseLWFSprite == null)
		{
			baseLWFSprite = base.gameObject.GetComponent<LWFSprite>();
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

	private void SetNewColor(LWFSprite iBaseLWFSprite, Color iColor)
	{
		if (iBaseLWFSprite != null)
		{
			baseLWFSprite.GetComponent<Renderer>().material.color = iColor;
		}
	}
}
