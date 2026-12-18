using UnityEngine;

public class CustomBossIconScript : MonoBehaviour
{
	public LWFSprite baseBodyLWFSprite;

	public LWFSprite baseHeadLWFSprite;

	public LWFSprite baseLeftFootLWFSprite;

	public LWFSprite baseLeftHandLWFSprite;

	public LWFSprite baseRightFootLWFSprite;

	public LWFSprite baseRightHandLWFSprite;

	public LWFSprite clothesLWFSprite;

	public LWFSprite leftHandLWFSprite;

	public LWFSprite rightHandLWFSprite;

	public LWFSprite leftFootLWFSprite;

	public LWFSprite rightFootLWFSprite;

	public LWFSprite leftShoesLWFSprite;

	public LWFSprite rightShoesLWFSprite;

	public LWFSprite beardLWFSprite;

	public LWFSprite eyeLWFSprite;

	public LWFSprite eyeBrowLWFSprite;

	public LWFSprite mouthLWFSprite;

	public LWFSprite noseLWFSprite;

	public LWFSprite hairLWFSprite;

	public LWFSprite glassesLWFSprite;

	public LWFSprite hatLWFSprite;

	public void InitScript(BossCustomizationProfile iBCP)
	{
		ShowAllBaseLWF(iBCP.bossBaseID);
		ShowClothesLWF(iBCP.clothingID);
		ShowShoesLWF(iBCP.shoeID);
		ShowBeardLWF(iBCP.beardID);
		ShowEyeLWF(iBCP.eyeID);
		ShowEyeBrowLWF(iBCP.eyeID);
		ShowGlassesLWF(iBCP.glassesID);
		ShowHairLWF(iBCP.hairID);
		ShowHatLWF(iBCP.hatID);
		ShowMouthLWF(iBCP.mouthID);
		ShowNoseLWF(iBCP.noseID);
	}

	public void ShowAllBaseLWF(BossBaseID iBaseID)
	{
		LoadBase(iBaseID, BodyPartType.Body, baseBodyLWFSprite);
		LoadBase(iBaseID, BodyPartType.Head, baseHeadLWFSprite);
		LoadBase(iBaseID, BodyPartType.LeftHand, baseLeftHandLWFSprite);
		LoadBase(iBaseID, BodyPartType.RightHand, baseRightHandLWFSprite);
		LoadBase(iBaseID, BodyPartType.LeftFoot, baseLeftFootLWFSprite);
		LoadBase(iBaseID, BodyPartType.RightFoot, baseRightFootLWFSprite);
	}

	private void LoadBase(BossBaseID baseID, BodyPartType bodyPart, LWFSprite iSprite)
	{
		Texture2D texture2D = Resources.Load(string.Concat("LWFSprites/Boss/Bodies/", baseID, "/", baseID, "_", bodyPart, string.Empty)) as Texture2D;
		if (!(texture2D == null))
		{
			iSprite.gameObject.GetComponent<Renderer>().material.mainTexture = texture2D;
		}
	}

	public void ShowClothesLWF(ClothingID iClothes)
	{
		LoadClothing(iClothes, BodyPartType.Body, clothesLWFSprite);
		LoadClothing(iClothes, BodyPartType.LeftHand, leftHandLWFSprite);
		LoadClothing(iClothes, BodyPartType.RightHand, rightHandLWFSprite);
		LoadClothing(iClothes, BodyPartType.LeftFoot, leftFootLWFSprite);
		LoadClothing(iClothes, BodyPartType.RightFoot, rightFootLWFSprite);
	}

	private void LoadClothing(ClothingID clothingID, BodyPartType bodyPart, LWFSprite iSprite)
	{
		if (iSprite.gameObject.GetComponent<Renderer>() == null)
		{
			return;
		}
		if (clothingID == ClothingID.None)
		{
			iSprite.gameObject.GetComponent<Renderer>().material.mainTexture = Resources.Load(string.Concat("LWFSprites/Boss/BlankTextures/", bodyPart, "/", bodyPart, "LWF_sheet")) as Texture2D;
			return;
		}
		Texture2D texture2D = Resources.Load(string.Concat("LWFSprites/Boss/Clothes/", clothingID, "/", clothingID, "_", bodyPart, "_", 0, string.Empty)) as Texture2D;
		if (texture2D == null)
		{
			iSprite.gameObject.GetComponent<Renderer>().material.mainTexture = Resources.Load(string.Concat("LWFSprites/Boss/BlankTextures/", bodyPart, "/", bodyPart, "LWF_sheet")) as Texture2D;
		}
		else
		{
			iSprite.gameObject.GetComponent<Renderer>().material.mainTexture = texture2D;
		}
	}

	public void ShowShoesLWF(ShoeID iShoe)
	{
		LoadShoe(iShoe, BodyPartType.LeftFoot, leftShoesLWFSprite);
		LoadShoe(iShoe, BodyPartType.RightFoot, rightShoesLWFSprite);
	}

	private void LoadShoe(ShoeID shoesID, BodyPartType bodyPart, LWFSprite iSprite)
	{
		if (!(iSprite.gameObject.GetComponent<Renderer>() == null))
		{
			if (shoesID == ShoeID.None)
			{
				iSprite.GetComponent<Renderer>().material.mainTexture = Resources.Load(string.Concat("LWFSprites/Boss/BlankTextures/", bodyPart, "/", bodyPart, "LWF_sheet")) as Texture2D;
			}
			else
			{
				Texture2D mainTexture = Resources.Load(string.Concat("LWFSprites/Boss/Shoes/", shoesID, "/", shoesID, "_", bodyPart, "_", 0, string.Empty)) as Texture2D;
				iSprite.gameObject.GetComponent<Renderer>().material.mainTexture = mainTexture;
			}
		}
	}

	public void ShowBeardLWF(BeardID iBeard)
	{
		LoadBeard(iBeard);
	}

	private void LoadBeard(BeardID beardID)
	{
		if (beardID == BeardID.None)
		{
			beardLWFSprite.GetComponent<Renderer>().material.mainTexture = Resources.Load("LWFSprites/Boss/BlankTextures/Beard/BeardLWF_sheet") as Texture2D;
			return;
		}
		Texture2D texture2D = Resources.Load(string.Concat("LWFSprites/Boss/Faces/Beard/", beardID, "/BeardLWF_sheet")) as Texture2D;
		if (texture2D != null)
		{
			beardLWFSprite.GetComponent<Renderer>().material.mainTexture = texture2D;
		}
	}

	public void ShowEyeLWF(EyeID iEye)
	{
		LoadEye(iEye);
	}

	private void LoadEye(EyeID eyeID)
	{
		if (eyeID == EyeID.None)
		{
			eyeLWFSprite.GetComponent<Renderer>().material.mainTexture = Resources.Load("LWFSprites/Boss/BlankTextures/Eye/EyeLWF_sheet") as Texture2D;
			return;
		}
		Texture2D texture2D = Resources.Load(string.Concat("LWFSprites/Boss/Faces/Eye/", eyeID, "/EyeLWF_sheet")) as Texture2D;
		if (texture2D != null)
		{
			eyeLWFSprite.GetComponent<Renderer>().material.mainTexture = texture2D;
		}
	}

	public void ShowEyeBrowLWF(EyeID iEyeBrow)
	{
		LoadEyeBrow(iEyeBrow);
	}

	private void LoadEyeBrow(EyeID eyeBrowID)
	{
		if (eyeBrowID == EyeID.None)
		{
			eyeBrowLWFSprite.GetComponent<Renderer>().material.mainTexture = Resources.Load("LWFSprites/Boss/BlankTextures/EyeBrow/EyeBrowLWF_sheet") as Texture2D;
			return;
		}
		Texture2D texture2D = Resources.Load(string.Concat("LWFSprites/Boss/Faces/EyeBrow/", eyeBrowID, "/EyeBrowLWF_sheet")) as Texture2D;
		if (texture2D != null)
		{
			eyeBrowLWFSprite.GetComponent<Renderer>().material.mainTexture = texture2D;
		}
	}

	public void ShowHairLWF(HairID iHair)
	{
		LoadHair(iHair);
	}

	private void LoadHair(HairID hairID)
	{
		if (hairID == HairID.None)
		{
			hairLWFSprite.GetComponent<Renderer>().material.mainTexture = Resources.Load("LWFSprites/Boss/BlankTextures/Hair/HairLWF_sheet") as Texture2D;
			return;
		}
		Texture2D texture2D = Resources.Load(string.Concat("LWFSprites/Boss/Faces/Hair/", hairID, "/HairLWF_sheet")) as Texture2D;
		if (texture2D != null)
		{
			hairLWFSprite.GetComponent<Renderer>().material.mainTexture = texture2D;
		}
	}

	public void ShowMouthLWF(MouthID iMouth)
	{
		LoadMouth(iMouth);
	}

	private void LoadMouth(MouthID mouthID)
	{
		if (mouthID == MouthID.None)
		{
			mouthLWFSprite.GetComponent<Renderer>().material.mainTexture = Resources.Load("LWFSprites/Boss/BlankTextures/Mouth/MouthLWF_sheet") as Texture2D;
			return;
		}
		Texture2D texture2D = Resources.Load(string.Concat("LWFSprites/Boss/Faces/Mouth/", mouthID, "/MouthLWF_sheet")) as Texture2D;
		if (texture2D != null)
		{
			mouthLWFSprite.GetComponent<Renderer>().material.mainTexture = texture2D;
		}
	}

	public void ShowNoseLWF(NoseID iNose)
	{
		LoadNose(iNose);
	}

	private void LoadNose(NoseID noseID)
	{
		if (noseID == NoseID.None)
		{
			noseLWFSprite.GetComponent<Renderer>().material.mainTexture = Resources.Load("LWFSprites/Boss/BlankTextures/Nose/NoseLWF_sheet") as Texture2D;
			return;
		}
		Texture2D texture2D = Resources.Load(string.Concat("LWFSprites/Boss/Faces/Nose/", noseID, "/NoseLWF_sheet")) as Texture2D;
		if (texture2D != null)
		{
			noseLWFSprite.GetComponent<Renderer>().material.mainTexture = texture2D;
		}
	}

	public void ShowHatLWF(HatID iHat)
	{
		LoadHat(iHat);
	}

	private void LoadHat(HatID hatID)
	{
		if (hatID == HatID.None)
		{
			hatLWFSprite.GetComponent<Renderer>().material.mainTexture = Resources.Load("LWFSprites/Boss/BlankTextures/Hat/HatLWF_sheet") as Texture2D;
			return;
		}
		Texture2D texture2D = Resources.Load(string.Concat("LWFSprites/Boss/Faces/Hat/", hatID, "/HatLWF_sheet")) as Texture2D;
		if (texture2D != null)
		{
			hatLWFSprite.GetComponent<Renderer>().material.mainTexture = texture2D;
		}
	}

	public void ShowGlassesLWF(GlassesID iGlasses)
	{
		LoadGlasses(iGlasses);
	}

	private void LoadGlasses(GlassesID glassesID)
	{
		if (glassesID == GlassesID.None)
		{
			glassesLWFSprite.GetComponent<Renderer>().material.mainTexture = Resources.Load("LWFSprites/Boss/BlankTextures/Glasses/GlassesLWF_sheet") as Texture2D;
			return;
		}
		Texture2D texture2D = Resources.Load(string.Concat("LWFSprites/Boss/Faces/Glasses/", glassesID, "/GlassesLWF_sheet")) as Texture2D;
		if (texture2D != null)
		{
			glassesLWFSprite.GetComponent<Renderer>().material.mainTexture = texture2D;
		}
	}
}
