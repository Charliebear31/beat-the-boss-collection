using UnityEngine;

public class GibberishWeaponScript : ArrowWeaponScript
{
	public GameObject TextObject;

	protected override void Awake()
	{
		base.Awake();
		tk2dSprite component = GetComponent<tk2dSprite>();
		if (Random.Range(0, 100) > 20)
		{
			int spriteIdByName = component.GetSpriteIdByName("Annoyingwife_font" + 1);
			component.spriteId = spriteIdByName;
			GetComponent<GHSpriteAnimationScript>().currentFrame = 1;
		}
		if (Random.Range(0, 100) > 40)
		{
			int spriteIdByName2 = component.GetSpriteIdByName("Annoyingwife_font" + 2);
			component.spriteId = spriteIdByName2;
			GetComponent<GHSpriteAnimationScript>().currentFrame = 2;
		}
		if (Random.Range(0, 100) > 60)
		{
			int spriteIdByName3 = component.GetSpriteIdByName("Annoyingwife_font" + 3);
			component.spriteId = spriteIdByName3;
			GetComponent<GHSpriteAnimationScript>().currentFrame = 3;
		}
		if (Random.Range(0, 100) > 80)
		{
			int spriteIdByName4 = component.GetSpriteIdByName("Annoyingwife_font" + 4);
			component.spriteId = spriteIdByName4;
			GetComponent<GHSpriteAnimationScript>().currentFrame = 4;
		}
		if (Random.Range(0, 100) > 90)
		{
			int spriteIdByName5 = component.GetSpriteIdByName("Annoyingwife_font" + 5);
			component.spriteId = spriteIdByName5;
			GetComponent<GHSpriteAnimationScript>().currentFrame = 5;
		}
	}

	public void setRandomText()
	{
		string[] array = new string[15]
		{
			"Stupid", "You're dead", "Ugly", "Dumb", "Failure", "Fat", "Artard", "Dork", "Bald", "Go to hell",
			"Slow", "Turtle", "&@#$ You", "@$$", "..."
		};
		int max = array.Length;
		if (currentLevel == 0)
		{
			max = 5;
		}
		else if (currentLevel >= 1)
		{
			max = 10;
		}
		int num = Random.Range(0, max);
		TextObject.GetComponent<SpriteText>().Text = array[num];
	}
}
