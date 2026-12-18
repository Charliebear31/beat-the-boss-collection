using UnityEngine;

public class FontModel : MonoBehaviour
{
	private TextAsset calibriFont;

	private Material calibriMaterial;

	private TextAsset cooperFont;

	private Material cooperMaterial;

	private TextAsset myriadFont;

	private Material myriadMaterial;

	private TextAsset myriadBlueFont;

	private Material myriadBlueMaterial;

	private TextAsset myriadBrownOutlineFont;

	private Material myriadBrownOutlineMaterial;

	private TextAsset freePlayFont;

	private Material freePlayMaterial;

	private TextAsset continueReplayFont;

	private Material continueReplayMaterial;

	private TextAsset heiticFont;

	private Material heiticMaterial;

	private TextAsset ninjaFont;

	private Material ninjaMaterial;

	private TextAsset koreanFont;

	private Material koreanMaterial;

	public TextAsset diamondFont;

	public Material diamondMaterial;

	public TextAsset diamondFatFont;

	public Material diamondFatMaterial;

	public TextAsset coinFont;

	public Material coinMaterial;

	public TextAsset coinFatFont;

	public Material coinFatMaterial;

	public TextAsset heartFont;

	public Material heartMaterial;

	private void Start()
	{
	}

	public TextAsset GetCalibriFont()
	{
		if (calibriFont == null)
		{
			calibriFont = Resources.Load("Font/Full/FontCalibriWhite", typeof(TextAsset)) as TextAsset;
		}
		return calibriFont;
	}

	public Material GetCalibriMaterial()
	{
		if (calibriMaterial == null)
		{
			calibriMaterial = Resources.Load("Font/Full/FontCalibriWhite", typeof(Material)) as Material;
		}
		return calibriMaterial;
	}

	public TextAsset GetCooperFont()
	{
		if (cooperFont == null)
		{
			cooperFont = Resources.Load("Font/Full/FontCooper", typeof(TextAsset)) as TextAsset;
		}
		return cooperFont;
	}

	public Material GetCooperMaterial()
	{
		if (cooperMaterial == null)
		{
			cooperMaterial = Resources.Load("Font/Full/FontCooper", typeof(Material)) as Material;
		}
		return cooperMaterial;
	}

	public TextAsset GetMyriadFont()
	{
		if (myriadFont == null)
		{
			myriadFont = Resources.Load("Font/Full/FontMyriadWhite", typeof(TextAsset)) as TextAsset;
		}
		return myriadFont;
	}

	public Material GetMyriadMaterial()
	{
		if (myriadMaterial == null)
		{
			myriadMaterial = Resources.Load("Font/Full/FontMyriadWhite", typeof(Material)) as Material;
		}
		return myriadMaterial;
	}

	public TextAsset GetMyriadBlueOutlineFont()
	{
		if (myriadBlueFont == null)
		{
			myriadBlueFont = Resources.Load("Font/Full/FontMyriadBlue", typeof(TextAsset)) as TextAsset;
		}
		return myriadBlueFont;
	}

	public Material GetMyriadBlueOutlineMaterial()
	{
		if (myriadBlueMaterial == null)
		{
			myriadBlueMaterial = Resources.Load("Font/Full/FontMyriadBlue", typeof(Material)) as Material;
		}
		return myriadBlueMaterial;
	}

	public TextAsset GetMyriadBrownOutlineFont()
	{
		if (myriadBrownOutlineFont == null)
		{
			myriadBrownOutlineFont = Resources.Load("Font/Full/FontMyriadBrownOutline", typeof(TextAsset)) as TextAsset;
		}
		return myriadBrownOutlineFont;
	}

	public Material GetMyriadBrownOutlineMaterial()
	{
		if (myriadBrownOutlineMaterial == null)
		{
			myriadBrownOutlineMaterial = Resources.Load("Font/Full/FontMyriadBrownOutline", typeof(Material)) as Material;
		}
		return myriadBrownOutlineMaterial;
	}

	public TextAsset GetFreePlayFont()
	{
		if (freePlayFont == null)
		{
			freePlayFont = Resources.Load("Font/Partial/FontFreePlay", typeof(TextAsset)) as TextAsset;
		}
		return freePlayFont;
	}

	public Material GetFreePlayMaterial()
	{
		if (freePlayMaterial == null)
		{
			freePlayMaterial = Resources.Load("Font/Partial/FontFreePlay", typeof(Material)) as Material;
		}
		return freePlayMaterial;
	}

	public TextAsset GetContinueReplayFont()
	{
		if (continueReplayFont == null)
		{
			continueReplayFont = Resources.Load("Font/Partial/FontContinueReplay", typeof(TextAsset)) as TextAsset;
		}
		return continueReplayFont;
	}

	public Material GetContinueReplayMaterial()
	{
		if (continueReplayMaterial == null)
		{
			continueReplayMaterial = Resources.Load("Font/Partial/FontContinueReplay", typeof(Material)) as Material;
		}
		return continueReplayMaterial;
	}

	public TextAsset GetHeiticFont()
	{
		if (heiticFont == null)
		{
			heiticFont = Resources.Load("Font/Full/STHeitic", typeof(TextAsset)) as TextAsset;
		}
		return heiticFont;
	}

	public Material GetHeiticMaterial()
	{
		if (heiticMaterial == null)
		{
			heiticMaterial = Resources.Load("Font/Full/STHeitic", typeof(Material)) as Material;
		}
		return heiticMaterial;
	}

	public TextAsset GetNinjaFont()
	{
		if (ninjaFont == null)
		{
			ninjaFont = Resources.Load("Font/Full/FruitNinja", typeof(TextAsset)) as TextAsset;
		}
		return ninjaFont;
	}

	public Material GetNinjaMaterial()
	{
		if (ninjaMaterial == null)
		{
			ninjaMaterial = Resources.Load("Font/Full/FruitNinja", typeof(Material)) as Material;
		}
		return ninjaMaterial;
	}

	public TextAsset GetKoreanFont()
	{
		if (koreanFont == null)
		{
			koreanFont = Resources.Load("Font/Full/FontKorean", typeof(TextAsset)) as TextAsset;
		}
		return koreanFont;
	}

	public Material GetKoreanMaterial()
	{
		if (koreanMaterial == null)
		{
			koreanMaterial = Resources.Load("Font/Full/FontKorean", typeof(Material)) as Material;
		}
		return koreanMaterial;
	}

	public void SetHUDTabFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Japanese:
			textAsset = GetHeiticFont();
			material = GetHeiticMaterial();
			break;
		default:
			textAsset = GetCalibriFont();
			material = GetCalibriMaterial();
			break;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
		}
	}

	public void SetHUDWorkshopButtonLabelFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Japanese:
			textAsset = GetHeiticFont();
			material = GetHeiticMaterial();
			break;
		default:
			textAsset = GetCalibriFont();
			material = GetCalibriMaterial();
			break;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
		}
	}

	public void SetHUDRankFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Japanese:
			textAsset = GetHeiticFont();
			material = GetHeiticMaterial();
			break;
		default:
			textAsset = GetMyriadBrownOutlineFont();
			material = GetMyriadBrownOutlineMaterial();
			break;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
		}
	}

	public void SetHUDStageNameFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Japanese:
			textAsset = GetHeiticFont();
			material = GetHeiticMaterial();
			break;
		default:
			textAsset = GetMyriadFont();
			material = GetMyriadMaterial();
			break;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
		}
	}

	public void SetHUDWeaponIconFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Japanese:
			textAsset = GetHeiticFont();
			material = GetHeiticMaterial();
			break;
		default:
			textAsset = GetCalibriFont();
			material = GetCalibriMaterial();
			break;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
		}
	}

	public void SetHUDBossIconFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Japanese:
			textAsset = GetHeiticFont();
			material = GetHeiticMaterial();
			break;
		default:
			textAsset = GetCalibriFont();
			material = GetCalibriMaterial();
			break;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
		}
	}

	public void SetHUDStoreIconFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Japanese:
			textAsset = GetHeiticFont();
			material = GetHeiticMaterial();
			break;
		default:
			textAsset = GetMyriadFont();
			material = GetMyriadMaterial();
			break;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
		}
	}

	public void SetHUDUniqueWeaponLockedFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		float characterSize = 0.075f;
		float characterSpacing = 0.8f;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			characterSpacing = 1f;
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Japanese:
			textAsset = GetHeiticFont();
			material = GetHeiticMaterial();
			characterSpacing = 1f;
			break;
		default:
			textAsset = GetMyriadBrownOutlineFont();
			material = GetMyriadBrownOutlineMaterial();
			break;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
			iText.SetCharacterSize(characterSize);
			iText.CharacterSpacing = characterSpacing;
		}
	}

	public void SetHUDMultiplierDescriptionFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		float characterSize = 0.07f;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Japanese:
			textAsset = GetHeiticFont();
			material = GetHeiticMaterial();
			break;
		default:
			textAsset = GetMyriadBlueOutlineFont();
			material = GetMyriadBlueOutlineMaterial();
			break;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
			iText.SetCharacterSize(characterSize);
		}
	}

	public void SetHUDInGameFreeRewardButtonFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		float characterSize = 0.14f;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Japanese:
			textAsset = GetHeiticFont();
			material = GetHeiticMaterial();
			characterSize = 0.09f;
			break;
		default:
			textAsset = GetCalibriFont();
			material = GetCalibriMaterial();
			break;
		}
		if (language == Language.ChineseTrad || language == Language.ChineseSimp || language == Language.Japanese || language == Language.Korean || language != 0)
		{
			characterSize = 0.09f;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
			iText.SetCharacterSize(characterSize);
		}
	}

	public void SetBossTalkBubbleFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		float characterSize = 0.065f;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Japanese:
			textAsset = GetHeiticFont();
			material = GetHeiticMaterial();
			break;
		case Language.Russian:
		case Language.Turkish:
			textAsset = GetCalibriFont();
			material = GetCalibriMaterial();
			characterSize = 0.07f;
			break;
		default:
			textAsset = GetCooperFont();
			material = GetCooperMaterial();
			break;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
			iText.SetCharacterSize(characterSize);
		}
	}

	public void SetLoadingTextFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		float characterSize = 0.12f;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Japanese:
			textAsset = GetHeiticFont();
			material = GetHeiticMaterial();
			break;
		case Language.Russian:
		case Language.Turkish:
			textAsset = GetCalibriFont();
			material = GetCalibriMaterial();
			characterSize = 0.12f;
			break;
		default:
			textAsset = GetMyriadFont();
			material = GetMyriadMaterial();
			break;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
			iText.SetCharacterSize(characterSize);
		}
	}

	public void SetObjectivePanelTitleFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Japanese:
			textAsset = GetHeiticFont();
			material = GetHeiticMaterial();
			break;
		default:
			textAsset = GetMyriadFont();
			material = GetMyriadMaterial();
			break;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
		}
	}

	public void SetObjectiveItemTitleFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Japanese:
			textAsset = GetHeiticFont();
			material = GetHeiticMaterial();
			break;
		default:
			textAsset = GetMyriadFont();
			material = GetMyriadMaterial();
			break;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
		}
	}

	public void SetObjectiveItemDescriptionFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Japanese:
			textAsset = GetHeiticFont();
			material = GetHeiticMaterial();
			break;
		default:
			textAsset = GetMyriadFont();
			material = GetMyriadMaterial();
			break;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
		}
	}

	public void SetObjectiveItemCollectNowFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		float characterSize = 0.07f;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Japanese:
			textAsset = GetHeiticFont();
			material = GetHeiticMaterial();
			break;
		default:
			textAsset = GetMyriadFont();
			material = GetMyriadMaterial();
			break;
		}
		switch (language)
		{
		case Language.German:
		case Language.French:
			characterSize = 0.064f;
			break;
		case Language.Dutch:
			characterSize = 0.06f;
			break;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
			iText.SetCharacterSize(characterSize);
		}
	}

	public void SetOptionPanelTitleFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Japanese:
			textAsset = GetHeiticFont();
			material = GetHeiticMaterial();
			break;
		default:
			textAsset = GetMyriadFont();
			material = GetMyriadMaterial();
			break;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
		}
	}

	public void SetOptionPanelRateTextFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		float characterSize = 0.15f;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Japanese:
			textAsset = GetHeiticFont();
			material = GetHeiticMaterial();
			break;
		default:
			textAsset = GetCalibriFont();
			material = GetCalibriMaterial();
			break;
		}
		switch (language)
		{
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Japanese:
		case Language.Korean:
			characterSize = 0.09f;
			break;
		default:
			characterSize = 0.11f;
			break;
		case Language.English:
			break;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
			iText.SetCharacterSize(characterSize);
		}
	}

	public void SetWorkshopPanelTitleFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Japanese:
			textAsset = GetHeiticFont();
			material = GetHeiticMaterial();
			break;
		default:
			textAsset = GetMyriadFont();
			material = GetMyriadMaterial();
			break;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
		}
	}

	public void SetWorkshopPopupBuyFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Japanese:
			textAsset = GetHeiticFont();
			material = GetHeiticMaterial();
			break;
		default:
			textAsset = GetMyriadFont();
			material = GetMyriadMaterial();
			break;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
		}
	}

	public void SetWorkshopPopupSellFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Japanese:
			textAsset = GetHeiticFont();
			material = GetHeiticMaterial();
			break;
		default:
			textAsset = GetMyriadFont();
			material = GetMyriadMaterial();
			break;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
		}
	}

	public void SetWorkshopPopupRarenessFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Japanese:
			textAsset = GetHeiticFont();
			material = GetHeiticMaterial();
			break;
		default:
			textAsset = GetCalibriFont();
			material = GetCalibriMaterial();
			break;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
		}
	}

	public void SetWorkshopPopupWeaponPartNameFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Japanese:
			textAsset = GetHeiticFont();
			material = GetHeiticMaterial();
			break;
		default:
			textAsset = GetCalibriFont();
			material = GetCalibriMaterial();
			break;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
		}
	}

	public void SetWorkshopPopupChestGamePlayFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Japanese:
			textAsset = GetHeiticFont();
			material = GetHeiticMaterial();
			break;
		default:
			textAsset = GetCalibriFont();
			material = GetCalibriMaterial();
			break;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
		}
	}

	public void SetWorkshopItemWeaponNameFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Japanese:
			textAsset = GetHeiticFont();
			material = GetHeiticMaterial();
			break;
		default:
			textAsset = GetMyriadFont();
			material = GetMyriadMaterial();
			break;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
		}
	}

	public void SetWorkshopItemAssembleLabelFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		float characterSize = 0.09f;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Japanese:
			textAsset = GetHeiticFont();
			material = GetHeiticMaterial();
			break;
		default:
			textAsset = GetMyriadFont();
			material = GetMyriadMaterial();
			break;
		}
		if (language == Language.German)
		{
			characterSize = 0.072f;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
			iText.SetCharacterSize(characterSize);
		}
	}

	public void SetWorkshopItemGotItLabelFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Japanese:
			textAsset = GetHeiticFont();
			material = GetHeiticMaterial();
			break;
		default:
			textAsset = GetCooperFont();
			material = GetCooperMaterial();
			break;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
		}
	}

	public void SetNarratorFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Japanese:
			textAsset = GetHeiticFont();
			material = GetHeiticMaterial();
			break;
		default:
			textAsset = GetCalibriFont();
			material = GetCalibriMaterial();
			break;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
		}
	}

	public void SetChestGameSpeechBubbleFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Japanese:
			textAsset = GetHeiticFont();
			material = GetHeiticMaterial();
			break;
		default:
			textAsset = GetMyriadFont();
			material = GetMyriadMaterial();
			break;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
		}
	}

	public void SetChestGamePlayButtonFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Japanese:
			textAsset = GetHeiticFont();
			material = GetHeiticMaterial();
			iText.SetLineSpacing(1f);
			break;
		case Language.English:
			textAsset = GetFreePlayFont();
			material = GetFreePlayMaterial();
			break;
		default:
			textAsset = GetMyriadFont();
			material = GetMyriadMaterial();
			break;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
		}
	}

	public void SetChestGameContinueReplayButtonFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		float characterSpacing = 0.8f;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			characterSpacing = 1f;
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Japanese:
			textAsset = GetHeiticFont();
			material = GetHeiticMaterial();
			characterSpacing = 1f;
			break;
		case Language.English:
			textAsset = GetContinueReplayFont();
			material = GetContinueReplayMaterial();
			break;
		default:
			textAsset = GetMyriadFont();
			material = GetMyriadMaterial();
			characterSpacing = 0.93f;
			break;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
			iText.CharacterSpacing = characterSpacing;
		}
	}

	public void SetChestGameFreeTokenLabelFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Japanese:
			textAsset = GetHeiticFont();
			material = GetHeiticMaterial();
			break;
		default:
			textAsset = GetMyriadFont();
			material = GetMyriadMaterial();
			break;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
		}
	}

	public void SetMapComingSoonLabelFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Japanese:
			textAsset = GetHeiticFont();
			material = GetHeiticMaterial();
			break;
		default:
			textAsset = GetMyriadFont();
			material = GetMyriadMaterial();
			break;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
		}
	}

	public void SetMapSpeedUpFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Japanese:
			textAsset = GetHeiticFont();
			material = GetHeiticMaterial();
			break;
		default:
			textAsset = GetMyriadBlueOutlineFont();
			material = GetMyriadBlueOutlineMaterial();
			break;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
		}
	}

	public void SetMapBuyNowFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		float characterSize = 0.09f;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Japanese:
			textAsset = GetHeiticFont();
			material = GetHeiticMaterial();
			break;
		default:
			textAsset = GetMyriadBlueOutlineFont();
			material = GetMyriadBlueOutlineMaterial();
			break;
		}
		if (language == Language.Italian || language == Language.Turkish)
		{
			characterSize = 0.08f;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
			iText.SetCharacterSize(characterSize);
		}
	}

	public void SetMapBuildNowFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		float characterSize = 0.09f;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Japanese:
			textAsset = GetHeiticFont();
			material = GetHeiticMaterial();
			break;
		default:
			textAsset = GetMyriadBlueOutlineFont();
			material = GetMyriadBlueOutlineMaterial();
			break;
		}
		if (language == Language.Italian)
		{
			characterSize = 0.08f;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
			iText.SetCharacterSize(characterSize);
		}
	}

	public void SetMapLockedLabelFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Japanese:
			textAsset = GetHeiticFont();
			material = GetHeiticMaterial();
			break;
		default:
			textAsset = GetMyriadFont();
			material = GetMyriadMaterial();
			break;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
		}
	}

	public void SetMapRequirementLevelFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		float characterSize = 0.08f;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Japanese:
			textAsset = GetHeiticFont();
			material = GetHeiticMaterial();
			break;
		default:
			textAsset = GetMyriadFont();
			material = GetMyriadMaterial();
			break;
		}
		switch (language)
		{
		case Language.Italian:
		case Language.Turkish:
			characterSize = 0.064f;
			break;
		case Language.French:
			characterSize = 0.06f;
			break;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
			iText.SetCharacterSize(characterSize);
		}
	}

	public void SetMapRequirementsLabelFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Japanese:
			textAsset = GetHeiticFont();
			material = GetHeiticMaterial();
			break;
		default:
			textAsset = GetMyriadFont();
			material = GetMyriadMaterial();
			break;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
		}
	}

	public void SetMapStageNameFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Japanese:
			textAsset = GetHeiticFont();
			material = GetHeiticMaterial();
			break;
		default:
			textAsset = GetMyriadBlueOutlineFont();
			material = GetMyriadBlueOutlineMaterial();
			break;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
		}
	}

	public void SetMapPulsateBuildNowFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		float characterSize = 0.062f;
		float lineSpacing = 0.8f;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Japanese:
			textAsset = GetHeiticFont();
			material = GetHeiticMaterial();
			break;
		default:
			textAsset = GetMyriadBlueOutlineFont();
			material = GetMyriadBlueOutlineMaterial();
			break;
		}
		if (language == Language.Italian || language == Language.French || language == Language.Russian || language == Language.Dutch || language == Language.Spanish || language == Language.Turkish)
		{
			characterSize = 0.07f;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
			iText.SetCharacterSize(characterSize);
			iText.SetLineSpacing(lineSpacing);
		}
	}

	public void SetAlertPanelTitleFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Japanese:
			textAsset = GetHeiticFont();
			material = GetHeiticMaterial();
			break;
		default:
			textAsset = GetMyriadFont();
			material = GetMyriadMaterial();
			break;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
		}
	}

	public void SetAlertPanelDescriptionFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		float lineSpacing = 0.9f;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			lineSpacing = 1.2f;
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Japanese:
			textAsset = GetHeiticFont();
			material = GetHeiticMaterial();
			lineSpacing = 1.2f;
			break;
		default:
			textAsset = GetMyriadFont();
			material = GetMyriadMaterial();
			break;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
			iText.SetLineSpacing(lineSpacing);
		}
	}

	public void SetAlertPanelOkayFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Japanese:
			textAsset = GetHeiticFont();
			material = GetHeiticMaterial();
			break;
		default:
			textAsset = GetCalibriFont();
			material = GetCalibriMaterial();
			break;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
		}
	}

	public void SetAlertPanelCancelFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Japanese:
			textAsset = GetHeiticFont();
			material = GetHeiticMaterial();
			break;
		default:
			textAsset = GetCalibriFont();
			material = GetCalibriMaterial();
			break;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
		}
	}

	public void SetFundingPanelBuyButtonFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		float characterSize = 0.2f;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Japanese:
			textAsset = GetHeiticFont();
			material = GetHeiticMaterial();
			break;
		default:
			textAsset = GetMyriadFont();
			material = GetMyriadMaterial();
			break;
		}
		switch (language)
		{
		case Language.German:
		case Language.Dutch:
			characterSize = 0.13f;
			break;
		case Language.French:
		case Language.Swedish:
		case Language.Spanish:
		case Language.Russian:
		case Language.Italian:
		case Language.Danish:
		case Language.Turkish:
		case Language.Norwegian:
			characterSize = 0.11f;
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Korean:
			characterSize = 0.11f;
			break;
		case Language.Japanese:
			characterSize = 0.09f;
			break;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
			iText.SetCharacterSize(characterSize);
		}
	}

	public void SetFundingPanelCheapestBuyDescriptionFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		float characterSize = 0.12f;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Japanese:
			textAsset = GetHeiticFont();
			material = GetHeiticMaterial();
			break;
		default:
			textAsset = GetMyriadFont();
			material = GetMyriadMaterial();
			break;
		}
		if (language == Language.German || language == Language.Dutch || language == Language.Danish || language == Language.Italian || language == Language.Spanish || language == Language.Norwegian || language == Language.Russian || language == Language.Swedish || language == Language.French || language == Language.Turkish)
		{
			characterSize = 0.09f;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
			iText.SetCharacterSize(characterSize);
		}
	}

	public void SetFundingPanelValueBuyDescriptionFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		float characterSize = 0.12f;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Japanese:
			textAsset = GetHeiticFont();
			material = GetHeiticMaterial();
			break;
		default:
			textAsset = GetMyriadFont();
			material = GetMyriadMaterial();
			break;
		}
		if (language == Language.German || language == Language.Dutch || language == Language.Danish || language == Language.Italian || language == Language.Spanish || language == Language.Norwegian || language == Language.Russian || language == Language.Swedish || language == Language.French || language == Language.Turkish)
		{
			characterSize = 0.085f;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
			iText.SetCharacterSize(characterSize);
		}
	}

	public void SetLevelUpPanelRankFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Japanese:
			textAsset = GetHeiticFont();
			material = GetHeiticMaterial();
			break;
		default:
			textAsset = GetCalibriFont();
			material = GetCalibriMaterial();
			break;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
		}
	}

	public void SetLevelUpPanelCongratulationFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Japanese:
			textAsset = GetHeiticFont();
			material = GetHeiticMaterial();
			break;
		default:
			textAsset = GetMyriadBlueOutlineFont();
			material = GetMyriadBlueOutlineMaterial();
			break;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
		}
	}

	public void SetLevelUpPanelBonusLabelFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Japanese:
			textAsset = GetHeiticFont();
			material = GetHeiticMaterial();
			break;
		default:
			textAsset = GetMyriadFont();
			material = GetMyriadMaterial();
			break;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
		}
	}

	public void SetPromoPanelTitleFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Japanese:
			textAsset = GetHeiticFont();
			material = GetHeiticMaterial();
			break;
		default:
			textAsset = GetMyriadFont();
			material = GetMyriadMaterial();
			break;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
		}
	}

	public void SetPromoPanelDescriptionFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		float characterSize = 0.11f;
		float lineSpacing = 0.9f;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			lineSpacing = 1f;
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Japanese:
			textAsset = GetHeiticFont();
			material = GetHeiticMaterial();
			lineSpacing = 1.2f;
			break;
		default:
			textAsset = GetMyriadFont();
			material = GetMyriadMaterial();
			break;
		}
		switch (language)
		{
		case Language.German:
		case Language.French:
		case Language.Swedish:
		case Language.Spanish:
		case Language.Russian:
		case Language.Turkish:
			characterSize = 0.1f;
			break;
		case Language.Japanese:
			characterSize = 0.09f;
			break;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
			iText.SetCharacterSize(characterSize);
			iText.SetLineSpacing(lineSpacing);
		}
	}

	public void SetPromoPanelActQuickTextFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		float characterSize = 0.085f;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Japanese:
			textAsset = GetHeiticFont();
			material = GetHeiticMaterial();
			break;
		default:
			textAsset = GetMyriadFont();
			material = GetMyriadMaterial();
			break;
		}
		if (language == Language.Japanese || language == Language.German || language == Language.French || language == Language.Russian || language == Language.Spanish || language == Language.Turkish || language == Language.Swedish)
		{
			characterSize = 0.06f;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
			iText.SetCharacterSize(characterSize);
		}
	}

	public void SetPromoPanelTimerFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Japanese:
			textAsset = GetHeiticFont();
			material = GetHeiticMaterial();
			break;
		default:
			textAsset = GetMyriadFont();
			material = GetMyriadMaterial();
			break;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
		}
	}

	public void SetNinjaKillFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		float characterSize = 0.2f;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Japanese:
			textAsset = GetHeiticFont();
			material = GetHeiticMaterial();
			break;
		case Language.Russian:
		case Language.Turkish:
			textAsset = GetCalibriFont();
			material = GetCalibriMaterial();
			characterSize = 0.07f;
			break;
		default:
			textAsset = GetNinjaFont();
			material = GetNinjaMaterial();
			break;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
			iText.SetCharacterSize(characterSize);
		}
	}

	public void SetCustomBossBannerFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		float characterSize = 0.07f;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Japanese:
			textAsset = GetHeiticFont();
			material = GetHeiticMaterial();
			break;
		default:
			textAsset = GetCalibriFont();
			material = GetCalibriMaterial();
			break;
		}
		if (language == Language.German)
		{
			characterSize = 0.05f;
		}
		if (language == Language.Russian)
		{
			characterSize = 0.05f;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
			iText.SetCharacterSize(characterSize);
		}
	}
}
