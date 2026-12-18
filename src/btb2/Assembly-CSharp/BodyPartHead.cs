using UnityEngine;

public class BodyPartHead : BodyPart
{
	public GameObject hairGO;

	public GameObject faceAccessoryGO;

	public tk2dSprite expressionSprite;

	public BossExpression currentExpression;

	public bool SetExpression(BossExpression iExpression, int iExpressionLevel)
	{
		if (currentExpression == iExpression)
		{
			return false;
		}
		currentExpression = iExpression;
		bool result = false;
		string expressionByLevel = GetExpressionByLevel(iExpression, iExpressionLevel);
		int spriteIdByName = expressionSprite.GetSpriteIdByName(expressionByLevel);
		if (spriteIdByName != 0)
		{
			expressionSprite.spriteId = spriteIdByName;
			result = true;
		}
		return result;
	}

	private string GetExpressionByLevel(BossExpression iExpression, int iExpressionLevel)
	{
		return "Expression_" + iExpression.ToString() + "_" + iExpressionLevel;
	}

	public override void SetWoundSequence(int iSequence)
	{
		SetAccessorySequence(hairGO, "Hair", iSequence);
		SetAccessorySequence(faceAccessoryGO, "HeadAccessory", iSequence);
	}

	protected virtual void SetAccessorySequence(GameObject iAccessoryGO, string iSpriteName, int iSequence)
	{
		if (!(iAccessoryGO != null))
		{
			return;
		}
		tk2dSprite component = iAccessoryGO.GetComponent<tk2dSprite>();
		if (!(component != null))
		{
			return;
		}
		int spriteIdByName = component.GetSpriteIdByName(iSpriteName + iSequence);
		if (spriteIdByName != 0)
		{
			component.spriteId = spriteIdByName;
			return;
		}
		for (int num = iSequence - 1; num >= 0; num--)
		{
			spriteIdByName = component.GetSpriteIdByName(iSpriteName + num);
			if (spriteIdByName != 0)
			{
				component.spriteId = spriteIdByName;
				break;
			}
			if (bodyPartType == BodyPartType.LeftFoot)
			{
			}
		}
	}
}
