using UnityEngine;

public class FontController : MonoBehaviour
{
	public Material blackArialBevelMaterial;

	public TextAsset blackArialBevelFont;

	public Material brownStencilMaterial;

	public TextAsset brownStencilFont;

	public Material cooperBlackMaterial;

	public TextAsset cooperBlackFont;

	public Material papyrusMaterial;

	public TextAsset papyrusFont;

	public Material typeWriterBlackMaterial;

	public TextAsset typeWriterBlackFont;

	public Material heiticMaterial;

	public TextAsset heiticFont;

	public Material koreanMaterial;

	public TextAsset koreanFont;

	public Material coinCostMaterial;

	public TextAsset coinCostFont;

	public Material diamondCostMaterial;

	public TextAsset diamondCostFont;

	public Material GetWeaponNameMaterial()
	{
		Language playerLanguage = GameController.instance.playerLanguage;
		if (playerLanguage == Language.Korean && koreanMaterial != null)
		{
			return koreanMaterial;
		}
		if ((playerLanguage == Language.Chinese_Trad || playerLanguage == Language.Chinese_Simp || playerLanguage == Language.Japanese) && heiticMaterial != null)
		{
			return heiticMaterial;
		}
		return typeWriterBlackMaterial;
	}

	public TextAsset GetWeaponNameFont()
	{
		Language playerLanguage = GameController.instance.playerLanguage;
		if (playerLanguage == Language.Korean && koreanFont != null)
		{
			return koreanFont;
		}
		if ((playerLanguage == Language.Chinese_Trad || playerLanguage == Language.Chinese_Simp || playerLanguage == Language.Japanese) && heiticFont != null)
		{
			return heiticFont;
		}
		return typeWriterBlackFont;
	}

	public Material GetStoreItemNameMaterial()
	{
		Language playerLanguage = GameController.instance.playerLanguage;
		if (playerLanguage == Language.Korean && koreanMaterial != null)
		{
			return koreanMaterial;
		}
		if ((playerLanguage == Language.Chinese_Trad || playerLanguage == Language.Chinese_Simp || playerLanguage == Language.Japanese) && heiticMaterial != null)
		{
			return heiticMaterial;
		}
		return brownStencilMaterial;
	}

	public TextAsset GetStoreItemNameFont()
	{
		Language playerLanguage = GameController.instance.playerLanguage;
		if (playerLanguage == Language.Korean && koreanFont != null)
		{
			return koreanFont;
		}
		if ((playerLanguage == Language.Chinese_Trad || playerLanguage == Language.Chinese_Simp || playerLanguage == Language.Japanese) && heiticFont != null)
		{
			return heiticFont;
		}
		return brownStencilFont;
	}

	public Material GetStoreItemDescriptionMaterial()
	{
		Language playerLanguage = GameController.instance.playerLanguage;
		if (playerLanguage == Language.Korean && koreanMaterial != null)
		{
			return koreanMaterial;
		}
		if ((playerLanguage == Language.Chinese_Trad || playerLanguage == Language.Chinese_Simp || playerLanguage == Language.Japanese) && heiticMaterial != null)
		{
			return heiticMaterial;
		}
		return blackArialBevelMaterial;
	}

	public TextAsset GetStoreItemDescriptionFont()
	{
		Language playerLanguage = GameController.instance.playerLanguage;
		if (playerLanguage == Language.Korean && koreanFont != null)
		{
			return koreanFont;
		}
		if ((playerLanguage == Language.Chinese_Trad || playerLanguage == Language.Chinese_Simp || playerLanguage == Language.Japanese) && heiticFont != null)
		{
			return heiticFont;
		}
		return blackArialBevelFont;
	}

	public Material GetCoinCostMaterial()
	{
		return coinCostMaterial;
	}

	public TextAsset GetCoinCostFont()
	{
		return coinCostFont;
	}

	public Material GetDiamondCostMaterial()
	{
		return diamondCostMaterial;
	}

	public TextAsset GetDiamondCostFont()
	{
		return diamondCostFont;
	}

	public Material GetBubbleMaterial()
	{
		Language playerLanguage = GameController.instance.playerLanguage;
		if (playerLanguage == Language.Korean && koreanMaterial != null)
		{
			return koreanMaterial;
		}
		if ((playerLanguage == Language.Chinese_Trad || playerLanguage == Language.Chinese_Simp || playerLanguage == Language.Japanese) && heiticMaterial != null)
		{
			return heiticMaterial;
		}
		return cooperBlackMaterial;
	}

	public TextAsset GetBubbleFont()
	{
		Language playerLanguage = GameController.instance.playerLanguage;
		if (playerLanguage == Language.Korean && koreanFont != null)
		{
			return koreanFont;
		}
		if ((playerLanguage == Language.Chinese_Trad || playerLanguage == Language.Chinese_Simp || playerLanguage == Language.Japanese) && heiticFont != null)
		{
			return heiticFont;
		}
		return cooperBlackFont;
	}

	public Material GetAlertPanelTitleMaterial()
	{
		Language playerLanguage = GameController.instance.playerLanguage;
		if (playerLanguage == Language.Korean && koreanMaterial != null)
		{
			return koreanMaterial;
		}
		if ((playerLanguage == Language.Chinese_Trad || playerLanguage == Language.Chinese_Simp || playerLanguage == Language.Japanese) && heiticMaterial != null)
		{
			return heiticMaterial;
		}
		return brownStencilMaterial;
	}

	public TextAsset GetAlertPanelTitleFont()
	{
		Language playerLanguage = GameController.instance.playerLanguage;
		if (playerLanguage == Language.Korean && koreanFont != null)
		{
			return koreanFont;
		}
		if ((playerLanguage == Language.Chinese_Trad || playerLanguage == Language.Chinese_Simp || playerLanguage == Language.Japanese) && heiticFont != null)
		{
			return heiticFont;
		}
		return brownStencilFont;
	}

	public Material GetAlertPanelDescriptionMaterial()
	{
		Language playerLanguage = GameController.instance.playerLanguage;
		if (playerLanguage == Language.Korean && koreanMaterial != null)
		{
			return koreanMaterial;
		}
		if ((playerLanguage == Language.Chinese_Trad || playerLanguage == Language.Chinese_Simp || playerLanguage == Language.Japanese) && heiticMaterial != null)
		{
			return heiticMaterial;
		}
		return blackArialBevelMaterial;
	}

	public TextAsset GetAlertPanelDescriptionFont()
	{
		Language playerLanguage = GameController.instance.playerLanguage;
		if (playerLanguage == Language.Korean && koreanFont != null)
		{
			return koreanFont;
		}
		if ((playerLanguage == Language.Chinese_Trad || playerLanguage == Language.Chinese_Simp || playerLanguage == Language.Japanese) && heiticFont != null)
		{
			return heiticFont;
		}
		return blackArialBevelFont;
	}

	public Material GetHintMaterial()
	{
		Language playerLanguage = GameController.instance.playerLanguage;
		if (playerLanguage == Language.Korean && koreanMaterial != null)
		{
			return koreanMaterial;
		}
		if ((playerLanguage == Language.Chinese_Trad || playerLanguage == Language.Chinese_Simp || playerLanguage == Language.Japanese) && heiticMaterial != null)
		{
			return heiticMaterial;
		}
		return papyrusMaterial;
	}

	public TextAsset GetHintFont()
	{
		Language playerLanguage = GameController.instance.playerLanguage;
		if (playerLanguage == Language.Korean && koreanFont != null)
		{
			return koreanFont;
		}
		if ((playerLanguage == Language.Chinese_Trad || playerLanguage == Language.Chinese_Simp || playerLanguage == Language.Japanese) && heiticFont != null)
		{
			return heiticFont;
		}
		return papyrusFont;
	}

	public float GetWeaponNameFontSize()
	{
		float num = 0.17f;
		switch (GameController.instance.playerLanguage)
		{
		case Language.Korean:
			return 0.18f;
		case Language.Chinese_Trad:
		case Language.Chinese_Simp:
		case Language.Japanese:
			return 0.18f;
		default:
			return 0.17f;
		}
	}

	public float GetStoreItemNameFontSize()
	{
		float num = 0.2f;
		switch (GameController.instance.playerLanguage)
		{
		case Language.Korean:
			return 0.2f;
		case Language.Chinese_Trad:
		case Language.Chinese_Simp:
		case Language.Japanese:
			if (heiticMaterial != null)
			{
				return 0.2f;
			}
			break;
		}
		return 0.2f;
	}

	public float GetStoreItemDescriptionFontSize()
	{
		float num = 0.15f;
		switch (GameController.instance.playerLanguage)
		{
		case Language.Korean:
			return 0.15f;
		case Language.Chinese_Trad:
		case Language.Chinese_Simp:
		case Language.Japanese:
			return 0.15f;
		default:
			return 0.15f;
		}
	}

	public float GetBubbleFontSize()
	{
		float num = 0.18f;
		switch (GameController.instance.playerLanguage)
		{
		case Language.Korean:
			return 0.18f;
		case Language.Chinese_Trad:
		case Language.Chinese_Simp:
		case Language.Japanese:
			return 0.22f;
		default:
			return 0.18f;
		}
	}

	public float GetAlertPanelTitleFontSize()
	{
		float num = 0.4f;
		switch (GameController.instance.playerLanguage)
		{
		case Language.Korean:
			return 0.3f;
		case Language.Chinese_Trad:
		case Language.Chinese_Simp:
		case Language.Japanese:
			return 0.3f;
		case Language.German:
			return 0.25f;
		default:
			return 0.4f;
		}
	}

	public float GetAlertPanelDescriptionFontSize()
	{
		float num = 0.25f;
		switch (GameController.instance.playerLanguage)
		{
		case Language.Korean:
			return 0.22f;
		case Language.Chinese_Trad:
		case Language.Chinese_Simp:
		case Language.Japanese:
			return 0.25f;
		default:
			return 0.25f;
		}
	}

	public float GetHintFontSize()
	{
		float num = 0.25f;
		switch (GameController.instance.playerLanguage)
		{
		case Language.Korean:
			return 0.25f;
		case Language.Chinese_Trad:
		case Language.Chinese_Simp:
		case Language.Japanese:
			return 0.25f;
		default:
			return 0.25f;
		}
	}
}
