using UnityEngine;

public class FontModel : MonoBehaviour
{
	private TextAsset calibriFont;

	private Material calibriMaterial;

	private TextAsset cooperFont;

	private Material cooperMaterial;

	private TextAsset myriadFont;

	private Material myriadMaterial;

	private TextAsset cooperYellowGreenFont;

	private Material cooperYellowGreenMaterial;

	private TextAsset myriadBrownOutlineFont;

	private Material myriadBrownOutlineMaterial;

	private TextAsset heiticFont;

	private Material heiticMaterial;

	private TextAsset koreanFont;

	private Material koreanMaterial;

	private TextAsset diamondStoreFont;

	private Material diamondStoreMaterial;

	public TextAsset diamondFont;

	public Material diamondMaterial;

	public TextAsset coinFont;

	public Material coinMaterial;

	public TextAsset heartFont;

	public Material heartMaterial;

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

	public TextAsset GetCooperYellowGreenFont()
	{
		if (cooperYellowGreenFont == null)
		{
			cooperYellowGreenFont = Resources.Load("Font/Full/FontCooperYellowGreen", typeof(TextAsset)) as TextAsset;
		}
		return cooperYellowGreenFont;
	}

	public Material GetCooperYellowGreenMaterial()
	{
		if (cooperYellowGreenMaterial == null)
		{
			cooperYellowGreenMaterial = Resources.Load("Font/Full/FontCooperYellowGreen", typeof(Material)) as Material;
		}
		return cooperYellowGreenMaterial;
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

	public TextAsset GetDiamondStoreFont()
	{
		if (diamondStoreFont == null)
		{
			diamondStoreFont = Resources.Load("Font/Partial/FontStoreBlueDiamond", typeof(TextAsset)) as TextAsset;
		}
		return diamondStoreFont;
	}

	public Material GetDiamondStoreMaterial()
	{
		if (diamondStoreMaterial == null)
		{
			diamondStoreMaterial = Resources.Load("Font/Partial/FontStoreBlueDiamond", typeof(Material)) as Material;
		}
		return diamondStoreMaterial;
	}

	public void SetDefaultMyraidFont(SpriteText iText)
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

	public void SetObjectiveSkipButtonFont(SpriteText iText)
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
			characterSize = 0.065f;
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Japanese:
			textAsset = GetHeiticFont();
			material = GetHeiticMaterial();
			characterSize = 0.075f;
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
		case Language.Norwegian:
			characterSize = 0.045f;
			break;
		case Language.Danish:
			characterSize = 0.075f;
			break;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
			iText.SetCharacterSize(characterSize);
		}
	}

	public void SetObjectiveDescriptionFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		float lineSpacing = 1f;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			lineSpacing = 0.85f;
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
			iText.SetLineSpacing(lineSpacing);
		}
	}

	public void SetObjectiveSecretStageFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		float characterSize = 0.045f;
		float characterSpacing = 3.8f;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			characterSize = 0.045f;
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Japanese:
			textAsset = GetHeiticFont();
			material = GetHeiticMaterial();
			characterSize = 0.045f;
			break;
		default:
			textAsset = GetMyriadFont();
			material = GetMyriadMaterial();
			break;
		}
		switch (language)
		{
		case Language.German:
			characterSpacing = 2.3f;
			break;
		case Language.French:
			characterSpacing = 2.5f;
			break;
		case Language.Swedish:
			characterSpacing = 2.6f;
			break;
		case Language.Spanish:
			characterSpacing = 2.8f;
			break;
		case Language.Russian:
			characterSpacing = 2.8f;
			break;
		case Language.Italian:
			characterSpacing = 2.8f;
			break;
		case Language.Danish:
			characterSpacing = 2.6f;
			break;
		case Language.Dutch:
			characterSpacing = 2.2f;
			break;
		case Language.Turkish:
			characterSpacing = 2.8f;
			break;
		case Language.Norwegian:
			characterSpacing = 2.3f;
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
			characterSpacing = 3f;
			break;
		case Language.Japanese:
			characterSpacing = 2.5f;
			break;
		case Language.Korean:
			characterSpacing = 3f;
			break;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
			iText.SetCharacterSize(characterSize);
			iText.CharacterSpacing = characterSpacing;
		}
	}

	public void SetIntroFont(SpriteText iText)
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
		case Language.Russian:
			textAsset = GetCalibriFont();
			material = GetCalibriMaterial();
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

	public void SetHUDTabFont(SpriteText iText)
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
		if (language == Language.Russian)
		{
			characterSize = 0.06f;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
			iText.SetCharacterSize(characterSize);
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

	public void SetHUDEditWeaponAndBossFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		float characterSize = 0.06f;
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
			characterSize = 0.05f;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
			iText.SetCharacterSize(characterSize);
		}
	}

	public void SetHUDCrownBossScheduleFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		float characterSize = 0.06f;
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
		if (language != Language.ChineseSimp && language != Language.ChineseTrad && language != 0)
		{
			characterSize = 0.045f;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
			iText.SetCharacterSize(characterSize);
		}
	}

	public void SetHUDCrownBossSchedule2Font(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		float characterSize = 0.05f;
		float lineSpacing = 0.9f;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			lineSpacing = 0.5f;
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
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
			iText.SetCharacterSize(characterSize);
			iText.SetLineSpacing(lineSpacing);
		}
	}

	public void SetHUDNoAdsFont(SpriteText iText)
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

	public void SetHUDLevelUpFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		Color color = Color.white;
		float characterSpacing = 0.8f;
		float characterSize = 0.06f;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			color = Color.black;
			characterSpacing = 1f;
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Japanese:
			textAsset = GetHeiticFont();
			material = GetHeiticMaterial();
			color = Color.black;
			characterSpacing = 1f;
			break;
		case Language.German:
		case Language.Swedish:
		case Language.Russian:
		case Language.Italian:
		case Language.Danish:
		case Language.Dutch:
			textAsset = GetMyriadFont();
			material = GetMyriadMaterial();
			color = Color.black;
			characterSpacing = 0.9f;
			switch (language)
			{
			case Language.Russian:
				characterSpacing = 1f;
				break;
			case Language.Italian:
				characterSize = 0.05f;
				characterSpacing = 1f;
				break;
			}
			break;
		default:
			textAsset = GetCooperYellowGreenFont();
			material = GetCooperYellowGreenMaterial();
			if (language == Language.French || language == Language.Spanish || language == Language.Danish || language == Language.Turkish)
			{
				characterSize = 0.052f;
				characterSpacing = 0.83f;
			}
			break;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
			iText.SetColor(color);
			iText.characterSpacing = characterSpacing;
			iText.SetCharacterSize(characterSize);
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

	public void SetHUDStageBuyTicketFont(SpriteText iText)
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

	public void SetHUDStageArrivingFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		float characterSize = 0.055f;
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
		if (language == Language.Russian)
		{
			characterSize = 0.04f;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
			iText.SetCharacterSize(characterSize);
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
		case Language.Russian:
			textAsset = GetMyriadFont();
			material = GetMyriadMaterial();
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
			characterSize = 0.1f;
			if (language == Language.Russian)
			{
				characterSize = 0.07f;
			}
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

	public void SetHUDFlurryFreeCoinFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		float characterSize = 0.1f;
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
		if (language != 0)
		{
			characterSize = 0.085f;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
			iText.SetCharacterSize(characterSize);
		}
	}

	public void SetHUDScratchCardFont(SpriteText iText)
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
		default:
			textAsset = GetMyriadFont();
			material = GetMyriadMaterial();
			break;
		}
		if (language == Language.Japanese || language == Language.Dutch)
		{
			characterSize = 0.06f;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
			iText.SetCharacterSize(characterSize);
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
			textAsset = GetMyriadBrownOutlineFont();
			material = GetMyriadBrownOutlineMaterial();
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
		float lineSpacing = 1f;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			lineSpacing = 0.6f;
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
			iText.SetLineSpacing(lineSpacing);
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

	public void SetOptionPanelPushNotificationTextFont(SpriteText iText)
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
		float characterSize = 0.09f;
		float lineSpacing = 0.8f;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			characterSize = 0.08f;
			lineSpacing = 0.6f;
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Japanese:
			textAsset = GetHeiticFont();
			material = GetHeiticMaterial();
			characterSize = 0.08f;
			break;
		default:
			textAsset = GetCalibriFont();
			material = GetCalibriMaterial();
			break;
		}
		if (language == Language.Danish || language == Language.Dutch || language == Language.French || language == Language.German || language == Language.Italian || language == Language.Norwegian || language == Language.Russian || language == Language.Spanish || language == Language.Swedish || language == Language.Turkish)
		{
			characterSize = 0.08f;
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
		float characterSize = 0.1f;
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
			iText.SetCharacterSize(characterSize);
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
			textAsset = GetMyriadFont();
			material = GetMyriadMaterial();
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

	public void SetFundingPanelFreeFont(SpriteText iText)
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
		if (language == Language.German || language == Language.Dutch || language == Language.Danish || language == Language.Italian || language == Language.Spanish || language == Language.Norwegian || language == Language.Russian || language == Language.Swedish || language == Language.French || language == Language.Turkish)
		{
			characterSize = 0.08f;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
			iText.SetCharacterSize(characterSize);
		}
	}

	public void SetInventoryPanelTitleFont(SpriteText iText)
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

	public void SetInventoryPanelBuySellFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		float characterSize = 0.1f;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			characterSize = 0.07f;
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
		if (language == Language.German || language == Language.Dutch || language == Language.Danish || language == Language.Italian || language == Language.Spanish || language == Language.French || language == Language.Russian)
		{
			characterSize = 0.085f;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
			iText.SetCharacterSize(characterSize);
		}
	}

	public void SetUniqueWeaponPanelTitleFont(SpriteText iText)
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
		case Language.Russian:
			textAsset = GetMyriadFont();
			material = GetMyriadMaterial();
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

	public void SetUniqueWeaponPanelSpeedUpGetItNowFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		float characterSize = 0.075f;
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
		if (language == Language.German || language == Language.Spanish || language == Language.Italian || language == Language.Dutch || language == Language.Turkish || language == Language.Japanese)
		{
			characterSize = 0.06f;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
			iText.SetCharacterSize(characterSize);
		}
	}

	public void SetUniqueWeaponPanelRequirementFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		float characterSize = 0.05f;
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
			textAsset = GetMyriadFont();
			material = GetMyriadMaterial();
			break;
		default:
			textAsset = GetCooperFont();
			material = GetCooperMaterial();
			break;
		}
		if (language == Language.German || language == Language.Spanish || language == Language.Turkish)
		{
			characterSize = 0.04f;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
			iText.SetCharacterSize(characterSize);
		}
	}

	public void SetUniqueWeaponPanelOwnsFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		float characterSize = 0.055f;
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
		case Language.Russian:
		case Language.Italian:
		case Language.Turkish:
			characterSize = 0.04f;
			break;
		case Language.Japanese:
		case Language.Spanish:
		case Language.Dutch:
			characterSize = 0.05f;
			break;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
			iText.SetCharacterSize(characterSize);
		}
	}

	public void SetCrownBossTitleFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		float characterSize = 0.1f;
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
		if (language != Language.ChineseSimp && language != Language.ChineseTrad && language != 0)
		{
			characterSize = 0.08f;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
			iText.SetCharacterSize(characterSize);
		}
	}

	public void SetCrownBossDescriptionFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		float characterSize = 0.08f;
		float lineSpacing = 0.9f;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			lineSpacing = 0.4f;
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
		if (language != Language.ChineseSimp && language != Language.ChineseTrad && language != 0)
		{
			characterSize = 0.08f;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
			iText.SetCharacterSize(characterSize);
			iText.SetLineSpacing(lineSpacing);
		}
	}

	public void SetNewBossFont(SpriteText iText)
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

	public void SetReplayFont(SpriteText iText)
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
		if (language != Language.ChineseSimp && language != Language.ChineseTrad && language != 0)
		{
			characterSize = 0.09f;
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
			textAsset = GetCalibriFont();
			material = GetCalibriMaterial();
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

	public void SetBossCustomizationBuyFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		float characterSize = 0.092f;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			characterSize = 0.08f;
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Japanese:
			textAsset = GetHeiticFont();
			material = GetHeiticMaterial();
			characterSize = 0.083f;
			break;
		default:
			textAsset = GetMyriadFont();
			material = GetMyriadMaterial();
			break;
		}
		if (language == Language.German || language == Language.French || language == Language.Spanish || language == Language.Russian || language == Language.Italian || language == Language.Turkish)
		{
			characterSize = 0.067f;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
			iText.SetCharacterSize(characterSize);
		}
	}

	public void SetBossCustomizationLockedFont(SpriteText iText)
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
			textAsset = GetCooperYellowGreenFont();
			material = GetCooperYellowGreenMaterial();
			break;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
		}
	}

	public void SetBossCustomizationNameFont(SpriteText iText)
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

	public void SetWeaponCustomizationPaintFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		float characterSize = 0.092f;
		switch (language)
		{
		case Language.Korean:
			textAsset = GetKoreanFont();
			material = GetKoreanMaterial();
			characterSize = 0.08f;
			break;
		case Language.ChineseTrad:
		case Language.ChineseSimp:
		case Language.Japanese:
			textAsset = GetHeiticFont();
			material = GetHeiticMaterial();
			characterSize = 0.083f;
			break;
		default:
			textAsset = GetMyriadFont();
			material = GetMyriadMaterial();
			break;
		}
		if (language == Language.French || language == Language.Spanish || language == Language.Russian || language == Language.Italian || language == Language.Turkish)
		{
			characterSize = 0.067f;
		}
		if (textAsset != null && material != null && iText != null)
		{
			iText.SetFont(textAsset, material);
			iText.SetCharacterSize(characterSize);
		}
	}

	public void SetWeaponCustomizationFREEFont(SpriteText iText)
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

	public void SetWeaponCustomizationWeaponNotEditableFont(SpriteText iText)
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

	public void SetScratchCardBuyFont(SpriteText iText)
	{
		Language language = GameModel.language;
		TextAsset textAsset = null;
		Material material = null;
		float characterSize = 0.1f;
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
			iText.SetCharacterSize(characterSize);
		}
	}
}
