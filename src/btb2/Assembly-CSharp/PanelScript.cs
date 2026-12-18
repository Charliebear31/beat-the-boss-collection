using UnityEngine;

public class PanelScript : MonoBehaviour
{
	public delegate void YesButtonDelegate(PanelScript iPanelScript);

	public delegate void NoButtonDelegate(PanelScript iPanelScript);

	public delegate void CloseButtonDelegate(PanelScript iPanelScript);

	public delegate void BackgroundCloseButtonDelegate(PanelScript iPanelScript);

	public delegate void CheckBoxButtonDelegate(bool iValue);

	private const float ROW1_Y = 100f;

	private const float ROW2_Y = 34f;

	private const float ROW3_Y = -10f;

	public UIButton yesButton;

	public UIButton noButton;

	public UIButton closeButton;

	public UIButton darkBackButton;

	public UIButton backgroundCloseButton;

	public UIButton CheckBox;

	public SpriteText title;

	public SpriteText description;

	public SpriteText CheckBoxDescription;

	public SpriteText yesButtonLabel;

	public SpriteText noButtonLabel;

	public bool pressButtonDestroyPanel = true;

	public tk2dSprite checkBoxEnabledSprite;

	private bool checkBoxEnabled;

	public object parameter1;

	public object parameter2;

	public object parameter3;

	public YesButtonDelegate yesButtonDelegate;

	public NoButtonDelegate noButtonDelegate;

	public CloseButtonDelegate closeButtonDelegate;

	public BackgroundCloseButtonDelegate backgroundCloseButtonDelegate;

	public CheckBoxButtonDelegate checkBoxButtonDelegate;

	private void Start()
	{
		SetFont();
		if (yesButton != null)
		{
			yesButton.AddInputDelegate(YesButtonHandler);
		}
		if (noButton != null)
		{
			noButton.AddInputDelegate(NoButtonHandler);
		}
		if (closeButton != null)
		{
			closeButton.AddInputDelegate(CloseButtonHandler);
		}
		if (darkBackButton != null)
		{
			darkBackButton.AddInputDelegate(BackgroundCloseButtonHandler);
		}
		if (backgroundCloseButton != null)
		{
			backgroundCloseButton.AddInputDelegate(BackgroundCloseButtonHandler);
		}
		if (CheckBox != null)
		{
			CheckBox.AddInputDelegate(CheckBoxButtonHandler);
		}
	}

	private void Update()
	{
	}

	private void OnDestroy()
	{
		if (checkBoxButtonDelegate != null)
		{
			checkBoxButtonDelegate(checkBoxEnabled);
		}
	}

	private void SetFont()
	{
		FontModel fontModel = GameModel.instance.fontModel;
		fontModel.SetAlertPanelTitleFont(title);
		fontModel.SetAlertPanelDescriptionFont(description);
		fontModel.SetAlertPanelOkayFont(yesButtonLabel);
		fontModel.SetAlertPanelCancelFont(noButtonLabel);
		fontModel.SetAlertPanelDescriptionFont(CheckBoxDescription);
	}

	private void YesButtonHandler(ref POINTER_INFO ptr)
	{
		if (ptr.evt == POINTER_INFO.INPUT_EVENT.TAP)
		{
			GHTool.PlaySound(Sound.soundButtonClick);
			MonoBehaviour.print("Yes Button Tapped");
			if (yesButtonDelegate != null)
			{
				yesButtonDelegate(this);
			}
			if (pressButtonDestroyPanel)
			{
				Object.Destroy(base.gameObject);
			}
		}
	}

	private void NoButtonHandler(ref POINTER_INFO ptr)
	{
		if (ptr.evt == POINTER_INFO.INPUT_EVENT.TAP)
		{
			GHTool.PlaySound(Sound.soundButtonClick);
			if (noButtonDelegate != null)
			{
				noButtonDelegate(this);
			}
			if (pressButtonDestroyPanel)
			{
				Object.Destroy(base.gameObject);
			}
		}
	}

	private void CloseButtonHandler(ref POINTER_INFO ptr)
	{
		if (ptr.evt == POINTER_INFO.INPUT_EVENT.TAP)
		{
			GHTool.PlaySound(Sound.soundButtonClick);
			if (closeButtonDelegate != null)
			{
				closeButtonDelegate(this);
			}
			if (pressButtonDestroyPanel)
			{
				Object.Destroy(base.gameObject);
			}
		}
	}

	private void BackgroundCloseButtonHandler(ref POINTER_INFO ptr)
	{
		if (ptr.evt == POINTER_INFO.INPUT_EVENT.TAP)
		{
			if (closeButtonDelegate != null)
			{
				closeButtonDelegate(this);
			}
			if (pressButtonDestroyPanel)
			{
				Object.Destroy(base.gameObject);
			}
		}
	}

	private void CheckBoxButtonHandler(ref POINTER_INFO ptr)
	{
		if (ptr.evt != POINTER_INFO.INPUT_EVENT.TAP)
		{
			return;
		}
		if (checkBoxEnabled)
		{
			checkBoxEnabled = false;
			if (checkBoxEnabledSprite != null)
			{
				checkBoxEnabledSprite.color = Color.clear;
			}
		}
		else
		{
			checkBoxEnabled = true;
			if (checkBoxEnabledSprite != null)
			{
				checkBoxEnabledSprite.color = Color.white;
			}
		}
	}

	public void SetTitle(string iString, bool iUpdatePosition)
	{
		title.text = iString;
		if (iUpdatePosition)
		{
			UpdateTextPosition();
		}
	}

	public void SetDescription(string iDescription, bool iUpdatePosition)
	{
		description.text = GHConst.EZ_TEXT_PANEL_DESCRIPTION + iDescription;
		if (iUpdatePosition)
		{
			UpdateTextPosition();
		}
	}

	public void SetCheckBoxDescription(string iDescription, bool iUpdatePosition)
	{
		CheckBoxDescription.text = GHConst.EZ_TEXT_PANEL_DESCRIPTION + iDescription;
		if (iUpdatePosition)
		{
			UpdateTextPosition();
		}
	}

	public void SetYesButtonText(string iText)
	{
		yesButtonLabel.Text = iText;
	}

	public void SetNoButtonText(string iText)
	{
		noButtonLabel.Text = iText;
	}

	private void UpdateTextPosition()
	{
	}
}
