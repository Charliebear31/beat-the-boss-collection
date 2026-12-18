using UnityEngine;

public class BodyPartHead : BodyPart
{
	public GameObject hairGO;

	public GameObject faceAccessoryGO;

	public BossBodyPartHeadLWF bossBodyPartHeadLWF;

	public bool SetExpression(BossExpression iExpression, int iExpressionLevel)
	{
		return bossBodyPartHeadLWF.SetExpression(iExpression, iExpressionLevel);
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

	public void SetBeardCustomization(BeardID beardID)
	{
		bossBodyPartHeadLWF.SetBeardCustomization(beardID);
	}

	public void SetEyeCustomization(EyeID eyeID)
	{
		bossBodyPartHeadLWF.SetEyeCustomization(eyeID);
	}

	public void SetEyeBrowCustomization(EyeID eyeBrowID)
	{
		bossBodyPartHeadLWF.SetEyeBrowCustomization(eyeBrowID);
	}

	public void SetHairCustomization(HairID hairID)
	{
		bossBodyPartHeadLWF.SetHairCustomization(hairID);
	}

	public void SetMouthCustomization(MouthID mouthID)
	{
		bossBodyPartHeadLWF.SetMouthCustomization(mouthID);
	}

	public void SetNoseCustomization(NoseID noseID)
	{
		bossBodyPartHeadLWF.SetNoseCustomization(noseID);
	}

	public void SetHatCustomization(HatID hatID)
	{
		bossBodyPartHeadLWF.SetHatCustomization(hatID);
	}

	public void SetGlassesCustomization(GlassesID glassesID)
	{
		bossBodyPartHeadLWF.SetGlassesCustomization(glassesID);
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
