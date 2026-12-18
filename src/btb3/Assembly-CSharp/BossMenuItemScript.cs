using System;
using System.Collections;
using UnityEngine;

public class BossMenuItemScript : MonoBehaviour
{
	public delegate void BossMenuItemClickedDelegate(int iBossIndex);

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

	public SpriteText displayName;

	public UIButton clickArea;

	private int menuIndex;

	public BossMenuItemClickedDelegate bossMenuItemClickedDelegate;

	public void InitScript(BossCustomizationProfile iBCP, BossMenuItemClickedDelegate iBossMenuItemClickedDelegate)
	{
		StartCoroutine(ShowAllBaseLWF(iBCP.bossBaseID));
		StartCoroutine(ShowClothesLWF(iBCP.clothingID));
		StartCoroutine(ShowShoesLWF(iBCP.shoeID));
		StartCoroutine(ShowBeardLWF(iBCP.beardID));
		StartCoroutine(ShowEyeLWF(iBCP.eyeID));
		StartCoroutine(ShowEyeBrowLWF(iBCP.eyeID));
		StartCoroutine(ShowGlassesLWF(iBCP.glassesID));
		StartCoroutine(ShowHairLWF(iBCP.hairID));
		StartCoroutine(ShowHatLWF(iBCP.hatID));
		StartCoroutine(ShowMouthLWF(iBCP.mouthID));
		StartCoroutine(ShowNoseLWF(iBCP.noseID));
		if (displayName != null && iBCP != null && iBCP.bossName != null)
		{
			displayName.Text = iBCP.bossName;
		}
		menuIndex = iBCP.bossIndex;
		bossMenuItemClickedDelegate = (BossMenuItemClickedDelegate)Delegate.Combine(bossMenuItemClickedDelegate, iBossMenuItemClickedDelegate);
		clickArea.AddInputDelegate(BossMenuItemHandler);
	}

	public void UpdateMenuBoss(BossCustomizationProfile iBCP)
	{
		StartCoroutine(ShowAllBaseLWF(iBCP.bossBaseID));
		StartCoroutine(ShowClothesLWF(iBCP.clothingID));
		StartCoroutine(ShowShoesLWF(iBCP.shoeID));
		StartCoroutine(ShowBeardLWF(iBCP.beardID));
		StartCoroutine(ShowEyeLWF(iBCP.eyeID));
		StartCoroutine(ShowEyeBrowLWF(iBCP.eyeID));
		StartCoroutine(ShowGlassesLWF(iBCP.glassesID));
		StartCoroutine(ShowHairLWF(iBCP.hairID));
		StartCoroutine(ShowHatLWF(iBCP.hatID));
		StartCoroutine(ShowMouthLWF(iBCP.mouthID));
		StartCoroutine(ShowNoseLWF(iBCP.noseID));
		displayName.Text = iBCP.bossName;
	}

	private void BossMenuItemHandler(ref POINTER_INFO ptr)
	{
		if (ptr.evt == POINTER_INFO.INPUT_EVENT.TAP && bossMenuItemClickedDelegate != null)
		{
			bossMenuItemClickedDelegate(menuIndex);
		}
	}

	private IEnumerator ShowAllBaseLWF(BossBaseID iBaseID)
	{
		do
		{
			yield return null;
		}
		while (!baseBodyLWFSprite.IsInitialized());
		LoadBase(iBaseID, BodyPartType.Body, baseBodyLWFSprite);
		do
		{
			yield return null;
		}
		while (!baseHeadLWFSprite.IsInitialized());
		LoadBase(iBaseID, BodyPartType.Head, baseHeadLWFSprite);
		do
		{
			yield return null;
		}
		while (!baseLeftHandLWFSprite.IsInitialized());
		LoadBase(iBaseID, BodyPartType.LeftHand, baseLeftHandLWFSprite);
		do
		{
			yield return null;
		}
		while (!baseRightHandLWFSprite.IsInitialized());
		LoadBase(iBaseID, BodyPartType.RightHand, baseRightHandLWFSprite);
		do
		{
			yield return null;
		}
		while (!baseLeftFootLWFSprite.IsInitialized());
		LoadBase(iBaseID, BodyPartType.LeftFoot, baseLeftFootLWFSprite);
		do
		{
			yield return null;
		}
		while (!baseRightFootLWFSprite.IsInitialized());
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

	private IEnumerator ShowClothesLWF(ClothingID iClothes)
	{
		do
		{
			yield return null;
		}
		while (!clothesLWFSprite.IsInitialized());
		LoadClothing(iClothes, BodyPartType.Body, clothesLWFSprite);
		do
		{
			yield return null;
		}
		while (!leftHandLWFSprite.IsInitialized());
		LoadClothing(iClothes, BodyPartType.LeftHand, leftHandLWFSprite);
		do
		{
			yield return null;
		}
		while (!rightHandLWFSprite.IsInitialized());
		LoadClothing(iClothes, BodyPartType.RightHand, rightHandLWFSprite);
		do
		{
			yield return null;
		}
		while (!leftFootLWFSprite.IsInitialized());
		LoadClothing(iClothes, BodyPartType.LeftFoot, leftFootLWFSprite);
		do
		{
			yield return null;
		}
		while (!rightFootLWFSprite.IsInitialized());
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

	private IEnumerator ShowShoesLWF(ShoeID iShoe)
	{
		do
		{
			yield return null;
		}
		while (!leftShoesLWFSprite.IsInitialized());
		LoadShoe(iShoe, BodyPartType.LeftFoot, leftShoesLWFSprite);
		do
		{
			yield return null;
		}
		while (!rightShoesLWFSprite.IsInitialized());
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

	private IEnumerator ShowBeardLWF(BeardID iBeard)
	{
		do
		{
			yield return null;
		}
		while (!beardLWFSprite.IsInitialized());
		LoadBeard(iBeard);
	}

	public void LoadBeard(BeardID beardID)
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

	private IEnumerator ShowEyeLWF(EyeID iEye)
	{
		do
		{
			yield return null;
		}
		while (!eyeLWFSprite.IsInitialized());
		LoadEye(iEye);
	}

	public void LoadEye(EyeID eyeID)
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

	private IEnumerator ShowEyeBrowLWF(EyeID iEyeBrow)
	{
		do
		{
			yield return null;
		}
		while (!eyeBrowLWFSprite.IsInitialized());
		LoadEyeBrow(iEyeBrow);
	}

	public void LoadEyeBrow(EyeID eyeBrowID)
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

	private IEnumerator ShowHairLWF(HairID iHair)
	{
		do
		{
			yield return null;
		}
		while (!hairLWFSprite.IsInitialized());
		LoadHair(iHair);
	}

	public void LoadHair(HairID hairID)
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

	private IEnumerator ShowMouthLWF(MouthID iMouth)
	{
		do
		{
			yield return null;
		}
		while (!mouthLWFSprite.IsInitialized());
		LoadMouth(iMouth);
	}

	public void LoadMouth(MouthID mouthID)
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

	private IEnumerator ShowNoseLWF(NoseID iNose)
	{
		do
		{
			yield return null;
		}
		while (!noseLWFSprite.IsInitialized());
		LoadNose(iNose);
	}

	public void LoadNose(NoseID noseID)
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

	private IEnumerator ShowHatLWF(HatID iHat)
	{
		do
		{
			yield return null;
		}
		while (!hatLWFSprite.IsInitialized());
		LoadHat(iHat);
	}

	public void LoadHat(HatID hatID)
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

	private IEnumerator ShowGlassesLWF(GlassesID iGlasses)
	{
		do
		{
			yield return null;
		}
		while (!glassesLWFSprite.IsInitialized());
		LoadGlasses(iGlasses);
	}

	public void LoadGlasses(GlassesID glassesID)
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
