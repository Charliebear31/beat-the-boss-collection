using System.Collections.Generic;

public class BossCustomizationProfile
{
	public BossBaseID bossBaseID { get; set; }

	public BossVoiceID bossVoiceID { get; set; }

	public ClothingID clothingID { get; set; }

	public ShoeID shoeID { get; set; }

	public BeardID beardID { get; set; }

	public EyeID eyeID { get; set; }

	public HairID hairID { get; set; }

	public MouthID mouthID { get; set; }

	public NoseID noseID { get; set; }

	public HatID hatID { get; set; }

	public GlassesID glassesID { get; set; }

	public string bossName { get; private set; }

	public int bossIndex { get; private set; }

	public BossCustomizationProfile(Dictionary<string, object> iSavedDictionary)
	{
		bossBaseID = (BossBaseID)GHTool.GetIntFromDict("bossBaseID", iSavedDictionary);
		bossVoiceID = (BossVoiceID)GHTool.GetIntFromDict("bossVoiceID", iSavedDictionary);
		clothingID = (ClothingID)GHTool.GetIntFromDict("clothingID", iSavedDictionary);
		shoeID = (ShoeID)GHTool.GetIntFromDict("shoeID", iSavedDictionary);
		beardID = (BeardID)GHTool.GetIntFromDict("beardID", iSavedDictionary);
		eyeID = (EyeID)GHTool.GetIntFromDict("eyeID", iSavedDictionary);
		hairID = (HairID)GHTool.GetIntFromDict("hairID", iSavedDictionary);
		mouthID = (MouthID)GHTool.GetIntFromDict("mouthID", iSavedDictionary);
		noseID = (NoseID)GHTool.GetIntFromDict("noseID", iSavedDictionary);
		hatID = (HatID)GHTool.GetIntFromDict("hatID", iSavedDictionary);
		glassesID = (GlassesID)GHTool.GetIntFromDict("glassesID", iSavedDictionary);
		bossName = iSavedDictionary["bossName"].ToString();
		bossIndex = GHTool.GetIntFromDict("bossIndex", iSavedDictionary);
	}

	public BossCustomizationProfile(bool iJoe)
	{
		bossVoiceID = BossVoiceID.Default;
		bossIndex = 0;
		if (iJoe)
		{
			bossBaseID = BossBaseID.JoeBase;
			hatID = HatID.None;
			glassesID = GlassesID.None;
			clothingID = ClothingID.JoeSuit;
			shoeID = ShoeID.JoeShoes;
			eyeID = EyeID.JoeEye;
			mouthID = MouthID.JoeMouth;
			noseID = NoseID.None;
			hairID = HairID.JoeHair;
			beardID = BeardID.JoeBeard;
			bossName = "Joe";
		}
		else
		{
			bossBaseID = BossBaseID.JoeBase;
			hatID = HatID.None;
			glassesID = GlassesID.None;
			clothingID = ClothingID.BlackSuit;
			shoeID = ShoeID.JoeShoes;
			eyeID = EyeID.Eye2;
			noseID = NoseID.None;
			mouthID = MouthID.JoeMouth;
			hairID = HairID.JoesDad;
			beardID = BeardID.None;
			string localizedString = Localization.GetLocalizedString(161);
			bossName = localizedString;
		}
	}

	public BossCustomizationProfile(BossBaseID bossBaseID, BossVoiceID bossVoiceID, ClothingID clothingID, ShoeID shoeID, BeardID beardID, EyeID eyeID, HairID hairID, MouthID mouthID, NoseID noseID, HatID hatID, GlassesID glassesID, string bossName, int iBossIndex)
	{
		this.bossBaseID = bossBaseID;
		this.bossVoiceID = bossVoiceID;
		this.clothingID = clothingID;
		this.shoeID = shoeID;
		this.beardID = beardID;
		this.eyeID = eyeID;
		this.hairID = hairID;
		this.mouthID = mouthID;
		this.noseID = noseID;
		this.hatID = hatID;
		this.glassesID = glassesID;
		this.bossName = bossName;
		bossIndex = iBossIndex;
	}

	public Dictionary<string, object> GetSaveDictionary()
	{
		Dictionary<string, object> dictionary = new Dictionary<string, object>();
		dictionary["bossBaseID"] = (int)bossBaseID;
		dictionary["bossVoiceID"] = (int)bossVoiceID;
		dictionary["clothingID"] = (int)clothingID;
		dictionary["shoeID"] = (int)shoeID;
		dictionary["beardID"] = (int)beardID;
		dictionary["eyeID"] = (int)eyeID;
		dictionary["hairID"] = (int)hairID;
		dictionary["mouthID"] = (int)mouthID;
		dictionary["noseID"] = (int)noseID;
		dictionary["hatID"] = (int)hatID;
		dictionary["glassesID"] = (int)glassesID;
		dictionary["bossName"] = bossName;
		dictionary["bossIndex"] = bossIndex;
		return dictionary;
	}

	public void UpdateIndex(int index)
	{
		bossIndex = index;
	}

	public void UpdateName(string iName)
	{
		bossName = iName;
	}

	public void UpdateVoice(BossVoiceID iVoice)
	{
		bossVoiceID = iVoice;
	}

	public void UpdateBossBase(BossBaseID iBossBase)
	{
		bossBaseID = iBossBase;
	}

	public void UpdateClothing(ClothingID iClothing)
	{
		clothingID = iClothing;
	}

	public void UpdateShoes(ShoeID iShoes)
	{
		shoeID = iShoes;
	}

	public void UpdateBeard(BeardID iBeard)
	{
		beardID = iBeard;
	}

	public void UpdateEye(EyeID iEye)
	{
		eyeID = iEye;
	}

	public void UpdateHair(HairID iHair)
	{
		hairID = iHair;
	}

	public void UpdateMouth(MouthID iMouth)
	{
		mouthID = iMouth;
	}

	public void UpdateNose(NoseID iNose)
	{
		noseID = iNose;
	}

	public void UpdateHat(HatID iHat)
	{
		hatID = iHat;
	}

	public void UpdateGlasses(GlassesID iGlasses)
	{
		glassesID = iGlasses;
	}
}
