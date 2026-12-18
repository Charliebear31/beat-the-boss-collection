using System;
using UnityEngine;

public class PanelScript : MonoBehaviour
{
	public delegate void YesButtonDelegate(PanelScript iPanelScript);

	public delegate void NoButtonDelegate(PanelScript iPanelScript);

	public tk2dSprite image;

	public SpriteText message;

	public UIButton yesButton;

	public UIButton noButton;

	public YesButtonDelegate yesButtonDelegate;

	public NoButtonDelegate noButtonDelegate;

	private void Start()
	{
		yesButton.AddInputDelegate(YesButtonHandler);
		noButton.AddInputDelegate(NoButtonHandler);
	}

	public void InitPanel(string iAdsMessage, string iImageString, YesButtonDelegate iYesButtonDelegate, NoButtonDelegate noButtonDelegate)
	{
		message.Text = iAdsMessage;
		yesButtonDelegate = (YesButtonDelegate)Delegate.Combine(yesButtonDelegate, iYesButtonDelegate);
		noButtonDelegate = (NoButtonDelegate)Delegate.Combine(noButtonDelegate, noButtonDelegate);
		if (iImageString != null && iImageString != string.Empty)
		{
			image.spriteId = image.GetSpriteIdByName(iImageString);
		}
	}

	private void YesButtonHandler(ref POINTER_INFO ptr)
	{
		if (ptr.evt == POINTER_INFO.INPUT_EVENT.TAP)
		{
			GHUtility.PlaySound(Sound.soundButtonClick1);
			if (yesButtonDelegate != null)
			{
				yesButtonDelegate(this);
			}
			UnityEngine.Object.Destroy(base.gameObject);
		}
	}

	private void NoButtonHandler(ref POINTER_INFO ptr)
	{
		if (ptr.evt == POINTER_INFO.INPUT_EVENT.TAP)
		{
			GHUtility.PlaySound(Sound.soundButtonClick1);
			if (noButtonDelegate != null)
			{
				noButtonDelegate(this);
			}
			UnityEngine.Object.Destroy(base.gameObject);
		}
	}
}
