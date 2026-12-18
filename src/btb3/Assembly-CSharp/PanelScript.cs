using UnityEngine;

public class PanelScript : MonoBehaviour
{
	public delegate void YesButtonDelegate(PanelScript iPanelScript);

	public delegate void NoButtonDelegate(PanelScript iPanelScript);

	public delegate void CloseButtonDelegate(PanelScript iPanelScript);

	public delegate void BackgroundCloseButtonDelegate(PanelScript iPanelScript);

	public delegate void CheckBoxButtonDelegate(bool iValue);

	public tk2dButton yesButton;

	public tk2dButton noButton;

	public tk2dButton smallCloseButton;

	public tk2dButton bigCloseButton;

	public SpriteText title;

	public SpriteText description;

	public SpriteText yesButtonText;

	public SpriteText noButtonText;

	public BoxCollider doNotCloseCollider;

	public tk2dSlicedSprite backgroundSprite;

	public Transform theTransform;

	public bool playClickSound = true;

	public bool pressButtonDestroyPanel = true;

	public bool bigCloseButtonNeedToDestroyPanel = true;

	public object parameter1;

	public object parameter2;

	public object parameter3;

	private float PANEL_TEXT_BORDER_SIZE = 0.5f;

	private float PIXEL_TO_UNITY_UNIT_RATIO = 0.003333f;

	private float defaultButtonZ = -0.02f;

	public YesButtonDelegate yesButtonDelegate;

	public NoButtonDelegate noButtonDelegate;

	public CloseButtonDelegate closeButtonDelegate;

	public BackgroundCloseButtonDelegate backgroundCloseButtonDelegate;

	public CheckBoxButtonDelegate checkBoxButtonDelegate;

	protected virtual void Awake()
	{
		theTransform = base.transform;
	}

	protected virtual void Start()
	{
		if (yesButton != null)
		{
			yesButton.ButtonPressedEvent += YesButtonHandler;
			yesButton.viewCamera = HUD.instance.hudCamera;
		}
		if (noButton != null)
		{
			noButton.ButtonPressedEvent += NoButtonHandler;
			noButton.viewCamera = HUD.instance.hudCamera;
		}
		if (smallCloseButton != null)
		{
			smallCloseButton.ButtonPressedEvent += SmallCloseButtonHandler;
			smallCloseButton.viewCamera = HUD.instance.hudCamera;
		}
		if (bigCloseButton != null)
		{
			bigCloseButton.ButtonPressedEvent += BigCloseButtonHandler;
			bigCloseButton.viewCamera = HUD.instance.hudCamera;
		}
	}

	protected virtual void Update()
	{
		if (Input.GetKeyDown(KeyCode.Escape))
		{
			Object.Destroy(base.gameObject);
		}
	}

	private void OnDestroy()
	{
	}

	public void SetYesButtonText(string iString)
	{
		if (yesButtonText != null)
		{
			yesButtonText.Text = iString;
		}
	}

	public void SetNoButtonText(string iString)
	{
		if (noButtonText != null)
		{
			noButtonText.Text = iString;
		}
	}

	public void HideSmallCloseButton()
	{
		smallCloseButton.gameObject.SetActive(value: false);
	}

	protected virtual void SetGOToNewLocation(GameObject iGO, Vector2 iOldBackgroundSizeInPixels, Vector2 iNewBackgroundSizeInPixels)
	{
		if (iGO != null)
		{
			Transform transform = iGO.transform;
			transform.localPosition = new Vector3(transform.localPosition.x * iNewBackgroundSizeInPixels.x / iOldBackgroundSizeInPixels.x, transform.localPosition.y * iNewBackgroundSizeInPixels.y / iOldBackgroundSizeInPixels.y, defaultButtonZ);
		}
	}

	protected virtual void SetTextMaxWidth(SpriteText iText, Vector2 iNewBackgroundSize)
	{
		iText.maxWidthInPixels = false;
		iText.maxWidth = iNewBackgroundSize.x - PANEL_TEXT_BORDER_SIZE;
	}

	public void SetTitle(string iString)
	{
		if (title == null)
		{
			Debug.LogWarning(base.name + "title is null! Go drag it in!");
			return;
		}
		title.Text = string.Empty;
		GameModel.instance.fontModel.SetAlertPanelDescriptionFont(title);
		title.Text = iString;
	}

	public void SetDescription(string iDescription)
	{
		if (description == null)
		{
			Debug.LogWarning(base.name + "description is null! Go drag it in!");
			return;
		}
		description.Text = string.Empty;
		GameModel.instance.fontModel.SetAlertPanelDescriptionFont(description);
		if (iDescription.Length > 0 && iDescription.Substring(0, 2) == "[#")
		{
			description.Text = iDescription;
		}
		else
		{
			description.Text = GHConst.EZ_TEXT_PANEL_DESCRIPTION + iDescription;
		}
	}

	public void ShowSmallCloseButton(bool iShow)
	{
		smallCloseButton.gameObject.SetActive(iShow);
	}

	public void HideNoButton()
	{
		noButton.gameObject.SetActive(value: false);
		Vector3 localPosition = yesButton.transform.localPosition;
		localPosition.x = 0f;
		yesButton.transform.localPosition = localPosition;
		yesButtonText.Text = "OK";
	}

	public void SetTitleAlignCenter()
	{
		title.SetAlignment(SpriteText.Alignment_Type.Center);
		title.SetAnchor(SpriteText.Anchor_Pos.Middle_Center);
		Vector3 localPosition = title.transform.localPosition;
		localPosition.x = 0f;
		title.transform.localPosition = localPosition;
	}

	public void SetDescriptionAlignCenter()
	{
		description.SetAlignment(SpriteText.Alignment_Type.Center);
		description.SetAnchor(SpriteText.Anchor_Pos.Middle_Center);
		Vector3 localPosition = description.transform.localPosition;
		localPosition.x = 0f;
		description.transform.localPosition = localPosition;
	}

	protected virtual void YesButtonHandler(tk2dButton iButton)
	{
		if (playClickSound)
		{
			SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
		}
		if (yesButtonDelegate != null)
		{
			yesButtonDelegate(this);
		}
		if (pressButtonDestroyPanel)
		{
			Object.Destroy(base.gameObject);
		}
	}

	protected virtual void NoButtonHandler(tk2dButton iButton)
	{
		if (playClickSound)
		{
			SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
		}
		if (noButtonDelegate != null)
		{
			noButtonDelegate(this);
		}
		if (pressButtonDestroyPanel)
		{
			Object.Destroy(base.gameObject);
		}
	}

	protected virtual void SmallCloseButtonHandler(tk2dButton iButton)
	{
		if (playClickSound)
		{
			SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
		}
		if (closeButtonDelegate != null)
		{
			closeButtonDelegate(this);
		}
		Object.Destroy(base.gameObject);
	}

	protected virtual void BigCloseButtonHandler(tk2dButton iButton)
	{
		if (playClickSound && bigCloseButtonNeedToDestroyPanel)
		{
			SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
		}
		if (closeButtonDelegate != null)
		{
			closeButtonDelegate(this);
		}
		if (bigCloseButtonNeedToDestroyPanel)
		{
			Object.Destroy(base.gameObject);
		}
	}
}
