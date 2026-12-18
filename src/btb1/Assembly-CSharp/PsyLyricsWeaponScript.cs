using UnityEngine;

public class PsyLyricsWeaponScript : ArrowWeaponScript
{
	public GameObject TextObject;

	public string[] allText = new string[9] { "Eh", "Sexy", "Lady", "Eeeeh", "Op", "Op", "Gangam Style!", "Eh eh eh Eeeh", "Op op op" };

	public string[] allTextKorean;

	public float chanceToTickle = 0.33f;

	protected override void Awake()
	{
		base.Awake();
	}

	protected override void Start()
	{
		base.Start();
		base.gameObject.transform.localScale = Vector3.zero;
		GHUtility.ScaleTo(base.gameObject, Vector3.one, 0.5f);
		if (Random.value < chanceToTickle)
		{
			woundType = WoundType.Tickle;
		}
	}

	public void setRandomText()
	{
		if (Random.value < 0.5f)
		{
			int max = allText.Length;
			if (currentLevel == 0)
			{
				max = allText.Length / 2;
			}
			else if (currentLevel >= 1)
			{
				max = allText.Length;
			}
			int num = Random.Range(0, max);
			TextObject.GetComponent<SpriteText>().Text = allText[num];
			return;
		}
		int max2 = allTextKorean.Length;
		if (currentLevel == 0)
		{
			max2 = allTextKorean.Length / 2;
		}
		else if (currentLevel >= 1)
		{
			max2 = allTextKorean.Length;
		}
		int num2 = Random.Range(0, max2);
		TextObject.GetComponent<SpriteText>().SetFont(GameController.instance.fontController.koreanFont, GameController.instance.fontController.koreanMaterial);
		TextObject.GetComponent<SpriteText>().Text = allTextKorean[num2];
	}
}
