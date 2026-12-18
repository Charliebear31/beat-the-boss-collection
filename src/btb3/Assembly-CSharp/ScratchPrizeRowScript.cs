using UnityEngine;

public class ScratchPrizeRowScript : MonoBehaviour
{
	public delegate void RewardForPrize(ScratchPrizeRowScript iPrizeRowScript);

	public tk2dSprite[] prizeSprites = new tk2dSprite[3];

	public tk2dSprite[] prizeBgSprites = new tk2dSprite[3];

	public tk2dSprite[] highlightSprites = new tk2dSprite[3];

	public GHSpriteText prizeAmount;

	public GHSpriteText multiplierText;

	private int highlightCount;

	private int maxHighlightCount = 3;

	public RewardForPrize rewardForPrizeCallback;

	public int Highlights => highlightCount;

	public void Start()
	{
		tk2dSprite[] array = highlightSprites;
		foreach (tk2dSprite tk2dSprite2 in array)
		{
			if (tk2dSprite2 != null)
			{
				tk2dSprite2.gameObject.SetActive(value: false);
			}
		}
		if (prizeAmount != null)
		{
			prizeAmount.gameObject.SetActive(value: false);
		}
		if (multiplierText != null)
		{
			multiplierText.gameObject.SetActive(value: false);
		}
	}

	public void SetPrizeSprites(string iSpriteName)
	{
		tk2dSprite[] array = prizeSprites;
		foreach (tk2dSprite tk2dSprite2 in array)
		{
			if (tk2dSprite2 != null)
			{
				tk2dSprite2.SetSprite(iSpriteName);
			}
		}
	}

	public void SetMaxHighlightCount(int iCount)
	{
		if (iCount <= 3)
		{
			maxHighlightCount = iCount;
			for (int num = highlightSprites.Length - 1; num >= iCount; num--)
			{
				highlightSprites[num].gameObject.SetActive(value: false);
				prizeSprites[num].gameObject.SetActive(value: false);
				prizeBgSprites[num].gameObject.SetActive(value: false);
			}
		}
	}

	public void ResetMaxHighlightCount()
	{
		for (int i = 0; i < highlightSprites.Length; i++)
		{
			highlightSprites[i].gameObject.SetActive(value: true);
			prizeSprites[i].gameObject.SetActive(value: true);
			prizeBgSprites[i].gameObject.SetActive(value: true);
		}
		if (prizeAmount != null)
		{
			prizeAmount.gameObject.SetActive(value: false);
		}
		if (multiplierText != null)
		{
			multiplierText.gameObject.SetActive(value: false);
		}
	}

	public void ClearHighlights()
	{
		highlightCount = 0;
		tk2dSprite[] array = highlightSprites;
		foreach (tk2dSprite tk2dSprite2 in array)
		{
			if (tk2dSprite2 != null)
			{
				tk2dSprite2.gameObject.SetActive(value: false);
			}
		}
	}

	public void ShowNextHighlight()
	{
		if (highlightCount < maxHighlightCount)
		{
			highlightSprites[highlightCount].gameObject.SetActive(value: true);
			highlightCount++;
			if (highlightCount == maxHighlightCount && rewardForPrizeCallback != null)
			{
				rewardForPrizeCallback(this);
			}
		}
	}

	public void SetPrizeAmount(int amount)
	{
		if (maxHighlightCount <= 1)
		{
			if (prizeAmount != null)
			{
				prizeAmount.gameObject.SetActive(value: true);
				prizeAmount.Text = string.Empty + amount;
			}
			if (multiplierText != null)
			{
				multiplierText.gameObject.SetActive(value: true);
			}
		}
	}
}
