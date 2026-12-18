using UnityEngine;

public class BodyPartHead : BodyPart
{
	private const int MAX_SHAVED_HAIR_STYLE = 4;

	public tk2dSprite expressionSprite;

	public GameObject hairGO;

	public GameObject faceAccessoryGO;

	public tk2dSpriteCollectionData weaponCollectionData;

	public GameObject crazyHairGO;

	protected int shavedHairState;

	private int crazyHairState;

	private int hairHit;

	private int hairHitMax = 30;

	public bool hairstyleChanged;

	public int deathsSinceHairStyleChange;

	private bool hasCrazyAfro;

	public HairStyle hairStyle { get; private set; }

	public bool SetExpression(BossExpression iExpression, int iExpressionLevel)
	{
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
		if (costumeType == CostumeType.BossSantaJoe)
		{
			return "Expression_" + 0 + "_" + (int)iExpression + "_" + iExpressionLevel;
		}
		if (costumeType == CostumeType.BossOfficeJerk && iExpression != BossExpression.Dead && iExpression != 0)
		{
			return "Expression_" + (int)costumeType + "_4_" + iExpressionLevel;
		}
		return "Expression_" + (int)costumeType + "_" + (int)iExpression + "_" + iExpressionLevel;
	}

	public override void SetWoundSequence(int iSequence)
	{
		SetAccessorySequence(hairGO, "Hair", iSequence);
		SetAccessorySequence(faceAccessoryGO, "FaceAccessory", iSequence);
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

	public void SetHairStyle(HairStyle iHairStyle)
	{
		if (hairGO == null)
		{
			return;
		}
		hairStyle = iHairStyle;
		if (iHairStyle == HairStyle.Normal)
		{
			hairGO.renderer.enabled = true;
			if (crazyHairGO != null)
			{
				crazyHairGO.renderer.enabled = false;
			}
			shavedHairState = 0;
			hasCrazyAfro = false;
			return;
		}
		hairGO.renderer.enabled = false;
		if (crazyHairGO == null)
		{
			crazyHairGO = Object.Instantiate(Resources.Load("Prefabs/MISC/CrazyHairSprite") as GameObject) as GameObject;
			crazyHairGO.transform.parent = base.transform;
			crazyHairGO.transform.localPosition = new Vector3(0f, 0f, -0.0020000339f);
			crazyHairGO.transform.localRotation = Quaternion.identity;
		}
		crazyHairGO.renderer.enabled = true;
		string iSpriteName = null;
		switch (iHairStyle)
		{
		case HairStyle.Afro:
		{
			iSpriteName = "CrazyHair";
			int num;
			for (num = Random.Range(0, 13); num == crazyHairState; num = Random.Range(0, 13))
			{
			}
			crazyHairState = num;
			hairstyleChanged = true;
			deathsSinceHairStyleChange = 0;
			shavedHairState = 0;
			hasCrazyAfro = true;
			break;
		}
		case HairStyle.ShavedHair:
			if (shavedHairState < 4)
			{
				shavedHairState++;
			}
			crazyHairState = shavedHairState;
			iSpriteName = GetShavedNairName();
			break;
		}
		SetAccessorySequence(crazyHairGO, iSpriteName, crazyHairState);
	}

	private string GetShavedNairName()
	{
		string result = costumeType.ToString() + "HairShaved";
		if (costumeType == CostumeType.BossVampireJoe || costumeType == CostumeType.BossSantaJoe)
		{
			result = CostumeType.BossJoe.ToString() + "HairShaved";
		}
		return result;
	}

	public void SetHairStyle(GameObject iCrazyHairGO)
	{
		if (!(hairGO == null))
		{
			if (iCrazyHairGO == null)
			{
				SetHairStyle(HairStyle.Normal);
				return;
			}
			hairGO.renderer.enabled = false;
			crazyHairGO = iCrazyHairGO;
			crazyHairGO.renderer.enabled = true;
			crazyHairGO.transform.parent = base.transform;
			crazyHairGO.transform.localPosition = new Vector3(0f, 0f, -0.0020000339f);
			crazyHairGO.transform.localRotation = Quaternion.identity;
		}
	}

	public bool ShaverSetHairStyle(int iCurrentShaverLevel)
	{
		if (hairGO == null)
		{
			return false;
		}
		hairStyle = HairStyle.ShavedHair;
		hairHit += iCurrentShaverLevel + 1;
		if (hairHit >= hairHitMax && shavedHairState < iCurrentShaverLevel + 2)
		{
			Handheld.Vibrate();
			hairGO.renderer.enabled = false;
			if (crazyHairGO == null)
			{
				crazyHairGO = Object.Instantiate(Resources.Load("Prefabs/MISC/CrazyHairSprite") as GameObject) as GameObject;
				crazyHairGO.transform.parent = base.transform;
				crazyHairGO.transform.localPosition = new Vector3(0f, 0f, -0.0020000339f);
				crazyHairGO.transform.localRotation = Quaternion.identity;
			}
			else if (hasCrazyAfro)
			{
				flyCrazyHairOut();
			}
			crazyHairGO.renderer.enabled = true;
			shavedHairState++;
			crazyHairState = shavedHairState;
			string shavedNairName = (shavedNairName = GetShavedNairName());
			SetAccessorySequence(crazyHairGO, shavedNairName, shavedHairState);
			hairHit = 0;
			return true;
		}
		return false;
	}

	public void flyCrazyHairOut()
	{
		GameObject gameObject = Object.Instantiate(crazyHairGO, crazyHairGO.transform.position, crazyHairGO.transform.rotation) as GameObject;
		Vector3 vector = Vector3.up * 25f;
		vector = base.transform.rotation * vector;
		GHUtility.MoveTo(gameObject, vector, 1.5f);
		gameObject.AddComponent<AutoDestroyObject>();
		gameObject.GetComponent<AutoDestroyObject>().destroyTime = 1.5f;
		gameObject.AddComponent<AutoRotate>();
		gameObject.GetComponent<AutoRotate>().rotateSpeedZ = 1000f;
		hasCrazyAfro = false;
	}

	public bool ScissorSetHairStyle()
	{
		if (hairGO == null)
		{
			return false;
		}
		hairStyle = HairStyle.ShavedHair;
		hairHit++;
		if (hairHit >= hairHitMax)
		{
			hairGO.renderer.enabled = false;
			if (crazyHairGO == null)
			{
				crazyHairGO = Object.Instantiate(Resources.Load("Prefabs/MISC/CrazyHairSprite") as GameObject) as GameObject;
				crazyHairGO.transform.parent = base.transform;
				crazyHairGO.transform.localPosition = new Vector3(0f, 0f, -0.0020000339f);
				crazyHairGO.transform.localRotation = Quaternion.identity;
			}
			else if (hasCrazyAfro)
			{
				flyCrazyHairOut();
			}
			crazyHairGO.renderer.enabled = true;
			if (shavedHairState < 2)
			{
				shavedHairState++;
			}
			crazyHairState = shavedHairState;
			string shavedNairName = (shavedNairName = GetShavedNairName());
			SetAccessorySequence(crazyHairGO, shavedNairName, shavedHairState);
			hairHit = 0;
			return true;
		}
		return false;
	}
}
