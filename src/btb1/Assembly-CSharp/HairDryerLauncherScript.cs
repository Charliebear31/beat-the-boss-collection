using UnityEngine;

public class HairDryerLauncherScript : LauncherScript
{
	private float timeFired;

	public Color particleMiddleColour;

	public Color particleEndColour;

	private bool hasMiddleColour;

	public float colourChangeRate = 0.002f;

	public float colourChangeDelay;

	public float secondColourChangeDealy;

	public GameObject heatPrefab;

	public float timeTillHot = 1f;

	private bool hotYet;

	public float heatFadeInTime = 3f;

	protected override void Start()
	{
		base.Start();
		timeFired = 0f;
	}

	protected override void Update()
	{
		base.Update();
		timeFired += Time.deltaTime;
		if (timeFired > timeTillHot && heatPrefab != null && !hotYet)
		{
			hotYet = true;
			GameObject gameObject = Object.Instantiate(heatPrefab) as GameObject;
			gameObject.transform.parent = base.transform;
			gameObject.transform.localPosition = Vector3.zero + new Vector3(0f, 0f, -0.1f);
			gameObject.transform.localRotation = Quaternion.identity;
			gameObject.transform.localScale = new Vector3(1f, 1f, 1f);
			GameController.instance.ghTool.FadeTo(gameObject, 1f, heatFadeInTime);
		}
		if (!(timeFired > colourChangeDelay))
		{
			return;
		}
		Color[] colorAnimation = GetComponentInChildren<ParticleAnimator>().colorAnimation;
		Color color = colorAnimation[0];
		Color color2 = color;
		if (!hasMiddleColour)
		{
			if (color.r != particleMiddleColour.r)
			{
				if (Mathf.Abs(color.r - particleMiddleColour.r) <= colourChangeRate)
				{
					color2.r = particleMiddleColour.r;
				}
				else if (color.r <= particleMiddleColour.r)
				{
					color2.r += colourChangeRate;
				}
				else
				{
					color2.r -= colourChangeRate;
				}
			}
			if (color.g != particleMiddleColour.g)
			{
				if (Mathf.Abs(color.g - particleMiddleColour.g) <= colourChangeRate)
				{
					color2.g = particleMiddleColour.g;
				}
				else if (color.g <= particleMiddleColour.g)
				{
					color2.g += colourChangeRate;
				}
				else
				{
					color2.g -= colourChangeRate;
				}
			}
			if (color.b != particleMiddleColour.b)
			{
				if (Mathf.Abs(color.b - particleMiddleColour.b) <= colourChangeRate)
				{
					color2.b = particleMiddleColour.b;
				}
				else if (color.b <= particleMiddleColour.b)
				{
					color2.b += colourChangeRate;
				}
				else
				{
					color2.b -= colourChangeRate;
				}
			}
			if (color2.b == particleMiddleColour.b && color2.b == particleMiddleColour.b && color2.b == particleMiddleColour.b)
			{
				hasMiddleColour = true;
			}
		}
		else if (timeFired > colourChangeDelay + secondColourChangeDealy)
		{
			if (color.r != particleEndColour.r)
			{
				if (color.r <= particleEndColour.r)
				{
					color2.r += colourChangeRate;
				}
				else
				{
					color2.r -= colourChangeRate;
				}
			}
			if (color.g != particleEndColour.g)
			{
				if (color.g <= particleEndColour.g)
				{
					color2.g += colourChangeRate;
				}
				else
				{
					color2.g -= colourChangeRate;
				}
			}
			if (color.b != particleEndColour.b)
			{
				if (color.b <= particleEndColour.b)
				{
					color2.b += colourChangeRate;
				}
				else
				{
					color2.b -= colourChangeRate;
				}
			}
		}
		for (int i = 0; i < 5; i++)
		{
			color2.a = colorAnimation[i].a;
			colorAnimation[i] = color2;
		}
		GetComponentInChildren<ParticleAnimator>().colorAnimation = colorAnimation;
	}

	public void ChangeSprite(string iSpriteName)
	{
		tk2dSprite component = GetComponent<tk2dSprite>();
		if (component != null)
		{
			int spriteIdByName = component.GetSpriteIdByName(iSpriteName);
			if (spriteIdByName != 0)
			{
				component.spriteId = spriteIdByName;
			}
		}
	}
}
