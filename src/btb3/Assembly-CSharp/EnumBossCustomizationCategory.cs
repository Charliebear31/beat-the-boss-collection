using UnityEngine;

public class EnumBossCustomizationCategory : MonoBehaviour
{
	public BossCustomizationCategory category;

	public tk2dSprite spriteIcon;

	public void TurnButtonTo(bool On)
	{
		if (On)
		{
			GHTool.ChangeSprite(spriteIcon, string.Concat("menuBossCategory", category, "On"));
		}
		else
		{
			GHTool.ChangeSprite(spriteIcon, string.Concat("menuBossCategory", category, "Off"));
		}
	}
}
