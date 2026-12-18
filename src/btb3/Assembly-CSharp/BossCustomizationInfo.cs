public class BossCustomizationInfo
{
	private BossVoiceID bossVoiceID;

	private BossBaseID bossBaseID;

	private ClothingID clothingID;

	private ShoeID shoeID;

	private HatID hatID;

	private BeardID beardID;

	private EyeID eyeID;

	private HairID hairID;

	private MouthID mouthID;

	private NoseID noseID;

	private GlassesID glassesID;

	public BossCustomizationCategory bossCustomizationCategory { get; private set; }

	public float costCoin { get; private set; }

	public float costDiamond { get; private set; }

	public int levelToUnlock { get; private set; }

	public bool isUnlocked { get; private set; }

	public bool isBought { get; private set; }

	public bool isRatedR { get; private set; }

	public bool isNew { get; private set; }

	public BossCustomizationInfo(float costCoin, float costDiamond, bool iIsBought, int levelToUnlock, bool iIsRatedR, BossVoiceID bossVoiceID, bool iIsNew)
	{
		this.costCoin = costCoin;
		this.costDiamond = costDiamond;
		bossCustomizationCategory = BossCustomizationCategory.BossVoice;
		this.bossVoiceID = bossVoiceID;
		this.levelToUnlock = levelToUnlock;
		isBought = iIsBought;
		isUnlocked = SetLockedState();
		isRatedR = iIsRatedR;
		isNew = iIsNew;
	}

	public BossCustomizationInfo(float costCoin, float costDiamond, bool iIsBought, int levelToUnlock, bool iIsRatedR, BossBaseID bossBaseID, bool iIsNew)
	{
		this.costCoin = costCoin;
		this.costDiamond = costDiamond;
		bossCustomizationCategory = BossCustomizationCategory.BossBase;
		this.bossBaseID = bossBaseID;
		this.levelToUnlock = levelToUnlock;
		isBought = iIsBought;
		isUnlocked = SetLockedState();
		isRatedR = iIsRatedR;
		isNew = iIsNew;
	}

	public BossCustomizationInfo(float costCoin, float costDiamond, bool iIsBought, int levelToUnlock, bool iIsRatedR, ClothingID clothingID, bool iIsNew)
	{
		this.costCoin = costCoin;
		this.costDiamond = costDiamond;
		bossCustomizationCategory = BossCustomizationCategory.Clothing;
		this.clothingID = clothingID;
		this.levelToUnlock = levelToUnlock;
		isBought = iIsBought;
		isUnlocked = SetLockedState();
		isRatedR = iIsRatedR;
		isNew = iIsNew;
	}

	public BossCustomizationInfo(float costCoin, float costDiamond, bool iIsBought, int levelToUnlock, bool iIsRatedR, ShoeID shoeID, bool iIsNew)
	{
		this.costCoin = costCoin;
		this.costDiamond = costDiamond;
		bossCustomizationCategory = BossCustomizationCategory.Shoe;
		this.shoeID = shoeID;
		this.levelToUnlock = levelToUnlock;
		isBought = iIsBought;
		isUnlocked = SetLockedState();
		isRatedR = iIsRatedR;
		isNew = iIsNew;
	}

	public BossCustomizationInfo(float costCoin, float costDiamond, bool iIsBought, int levelToUnlock, bool iIsRatedR, HatID hatID, bool iIsNew)
	{
		this.costCoin = costCoin;
		this.costDiamond = costDiamond;
		bossCustomizationCategory = BossCustomizationCategory.Hat;
		this.hatID = hatID;
		this.levelToUnlock = levelToUnlock;
		isBought = iIsBought;
		isUnlocked = SetLockedState();
		isRatedR = iIsRatedR;
		isNew = iIsNew;
	}

	public BossCustomizationInfo(float costCoin, float costDiamond, bool iIsBought, int levelToUnlock, bool iIsRatedR, BeardID beardID, bool iIsNew)
	{
		this.costCoin = costCoin;
		this.costDiamond = costDiamond;
		bossCustomizationCategory = BossCustomizationCategory.Beard;
		this.beardID = beardID;
		this.levelToUnlock = levelToUnlock;
		isBought = iIsBought;
		isUnlocked = SetLockedState();
		isRatedR = iIsRatedR;
		isNew = iIsNew;
	}

	public BossCustomizationInfo(float costCoin, float costDiamond, bool iIsBought, int levelToUnlock, bool iIsRatedR, EyeID eyeID, bool iIsNew)
	{
		this.costCoin = costCoin;
		this.costDiamond = costDiamond;
		bossCustomizationCategory = BossCustomizationCategory.Eye;
		this.eyeID = eyeID;
		this.levelToUnlock = levelToUnlock;
		isBought = iIsBought;
		isUnlocked = SetLockedState();
		isRatedR = iIsRatedR;
		isNew = iIsNew;
	}

	public BossCustomizationInfo(float costCoin, float costDiamond, bool iIsBought, int levelToUnlock, bool iIsRatedR, HairID hairID, bool iIsNew)
	{
		this.costCoin = costCoin;
		this.costDiamond = costDiamond;
		bossCustomizationCategory = BossCustomizationCategory.Hair;
		this.hairID = hairID;
		this.levelToUnlock = levelToUnlock;
		isBought = iIsBought;
		isUnlocked = SetLockedState();
		isRatedR = iIsRatedR;
		isNew = iIsNew;
	}

	public BossCustomizationInfo(float costCoin, float costDiamond, bool iIsBought, int levelToUnlock, bool iIsRatedR, MouthID mouthID, bool iIsNew)
	{
		this.costCoin = costCoin;
		this.costDiamond = costDiamond;
		bossCustomizationCategory = BossCustomizationCategory.Mouth;
		this.mouthID = mouthID;
		this.levelToUnlock = levelToUnlock;
		isBought = iIsBought;
		isUnlocked = SetLockedState();
		isRatedR = iIsRatedR;
		isNew = iIsNew;
	}

	public BossCustomizationInfo(float costCoin, float costDiamond, bool iIsBought, int levelToUnlock, bool iIsRatedR, NoseID noseID, bool iIsNew)
	{
		this.costCoin = costCoin;
		this.costDiamond = costDiamond;
		bossCustomizationCategory = BossCustomizationCategory.Nose;
		this.noseID = noseID;
		this.levelToUnlock = levelToUnlock;
		isBought = iIsBought;
		isUnlocked = SetLockedState();
		isRatedR = iIsRatedR;
		isNew = iIsNew;
	}

	public BossCustomizationInfo(float costCoin, float costDiamond, bool iIsBought, int levelToUnlock, bool iIsRatedR, GlassesID glassesID, bool iIsNew)
	{
		this.costCoin = costCoin;
		this.costDiamond = costDiamond;
		bossCustomizationCategory = BossCustomizationCategory.Glasses;
		this.glassesID = glassesID;
		this.levelToUnlock = levelToUnlock;
		isBought = iIsBought;
		isUnlocked = SetLockedState();
		isRatedR = iIsRatedR;
		isNew = iIsNew;
	}

	private bool SetLockedState()
	{
		if (isBought || levelToUnlock <= GameModel.instance.playerModel.playerInfo.GetLevel())
		{
			return true;
		}
		return false;
	}

	public BossVoiceID GetBossVoiceID()
	{
		if (bossCustomizationCategory == BossCustomizationCategory.BossVoice)
		{
			return bossVoiceID;
		}
		return BossVoiceID.Default;
	}

	public BossBaseID GetBossBaseID()
	{
		if (bossCustomizationCategory == BossCustomizationCategory.BossBase)
		{
			return bossBaseID;
		}
		return BossBaseID.None;
	}

	public ClothingID GetClothingID()
	{
		if (bossCustomizationCategory == BossCustomizationCategory.Clothing)
		{
			return clothingID;
		}
		return ClothingID.None;
	}

	public ShoeID GetShoeID()
	{
		if (bossCustomizationCategory == BossCustomizationCategory.Shoe)
		{
			return shoeID;
		}
		return ShoeID.None;
	}

	public HatID GetHatID()
	{
		if (bossCustomizationCategory == BossCustomizationCategory.Hat)
		{
			return hatID;
		}
		return HatID.None;
	}

	public BeardID GetBeardID()
	{
		if (bossCustomizationCategory == BossCustomizationCategory.Beard)
		{
			return beardID;
		}
		return BeardID.None;
	}

	public EyeID GetEyeID()
	{
		if (bossCustomizationCategory == BossCustomizationCategory.Eye)
		{
			return eyeID;
		}
		return EyeID.None;
	}

	public HairID GetHairID()
	{
		if (bossCustomizationCategory == BossCustomizationCategory.Hair)
		{
			return hairID;
		}
		return HairID.None;
	}

	public MouthID GetMouthID()
	{
		if (bossCustomizationCategory == BossCustomizationCategory.Mouth)
		{
			return mouthID;
		}
		return MouthID.None;
	}

	public NoseID GetNoseID()
	{
		if (bossCustomizationCategory == BossCustomizationCategory.Nose)
		{
			return noseID;
		}
		return NoseID.None;
	}

	public GlassesID GetGlassesID()
	{
		if (bossCustomizationCategory == BossCustomizationCategory.Glasses)
		{
			return glassesID;
		}
		return GlassesID.None;
	}

	public bool IsCostDiamonds()
	{
		return costDiamond > 0f;
	}

	public void UnlockCustomization()
	{
		isUnlocked = true;
	}

	public void IsNew(bool iIsNew)
	{
		isNew = iIsNew;
		switch (bossCustomizationCategory)
		{
		case BossCustomizationCategory.Beard:
			GameModel.instance.bossModel.beardNewStates[beardID] = isNew;
			break;
		case BossCustomizationCategory.BossBase:
			GameModel.instance.bossModel.bossBaseNewStates[bossBaseID] = isNew;
			break;
		case BossCustomizationCategory.Clothing:
			GameModel.instance.bossModel.clothingNewStates[clothingID] = isNew;
			break;
		case BossCustomizationCategory.Eye:
			GameModel.instance.bossModel.eyeNewStates[eyeID] = isNew;
			break;
		case BossCustomizationCategory.Glasses:
			GameModel.instance.bossModel.glassesNewStates[glassesID] = isNew;
			break;
		case BossCustomizationCategory.Hair:
			GameModel.instance.bossModel.hairNewStates[hairID] = isNew;
			break;
		case BossCustomizationCategory.Hat:
			GameModel.instance.bossModel.hatNewStates[hatID] = isNew;
			break;
		case BossCustomizationCategory.Mouth:
			GameModel.instance.bossModel.mouthNewStates[mouthID] = isNew;
			break;
		case BossCustomizationCategory.Nose:
			GameModel.instance.bossModel.noseNewStates[noseID] = isNew;
			break;
		case BossCustomizationCategory.Shoe:
			GameModel.instance.bossModel.shoeNewStates[shoeID] = isNew;
			break;
		}
	}

	public void BuyCustomization()
	{
		isBought = true;
		isNew = false;
	}

	public float GetInstantDiamondBuyCost()
	{
		return costCoin / 20f;
	}
}
