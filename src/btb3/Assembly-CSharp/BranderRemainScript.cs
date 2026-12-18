using UnityEngine;

public class BranderRemainScript : MonoBehaviour
{
	public string[] ScarImageNames = new string[3] { "BranderScarGH", "BranderScarJoe", "BranderScarMoney" };

	private tk2dSprite[] sprites;

	public float maxFadeTime = 20f;

	public float colorFadeInTime = 5f;

	private float initializeTime;

	private float currentAlpha;

	private void Update()
	{
		if (initializeTime == 0f)
		{
			return;
		}
		float num = Time.deltaTime / maxFadeTime;
		currentAlpha -= num;
		if (currentAlpha <= 0f)
		{
			Object.Destroy(base.gameObject);
		}
		Color color = sprites[0].color;
		color.a = currentAlpha;
		sprites[0].color = color;
		if (sprites.Length > 1)
		{
			float num2 = Time.time - initializeTime;
			if (num2 < colorFadeInTime)
			{
				Color white = Color.white;
				white.a = currentAlpha;
				sprites[1].GetComponent<Renderer>().material.color = Color.Lerp(Color.clear, white, num2 / colorFadeInTime);
			}
			else
			{
				color = sprites[1].GetComponent<Renderer>().material.color;
				color.a = currentAlpha;
				sprites[1].GetComponent<Renderer>().material.color = color;
			}
		}
	}

	public string InitRemain(float alpha, SkinID currentSkin)
	{
		sprites = base.gameObject.GetComponentsInChildren<tk2dSprite>();
		string text = ScarImageNames[Random.Range(0, ScarImageNames.Length)];
		sprites[0].SetSprite(text);
		currentAlpha = alpha;
		Color color = sprites[0].color;
		color.a = currentAlpha;
		sprites[0].color = color;
		if (sprites.Length > 1)
		{
			sprites[1].SetSprite(text + "_gradient");
			WeaponCustomizationSprite componentInChildren = GetComponentInChildren<WeaponCustomizationSprite>();
			componentInChildren.SetSkin(currentSkin);
			sprites[1].GetComponent<Renderer>().material.color = Color.clear;
		}
		initializeTime = Time.time;
		if ((double)alpha > 0.8)
		{
			return text;
		}
		return string.Empty;
	}
}
