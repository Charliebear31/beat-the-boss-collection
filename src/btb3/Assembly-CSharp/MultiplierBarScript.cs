using System;
using UnityEngine;

public class MultiplierBarScript : MonoBehaviour
{
	public Color bluegray = new Color(0f, 0f, 0f);

	public Color green = new Color(0f, 1f, 0f);

	public Color orange = new Color(1f, 0f, 0f);

	public Color red = new Color(1f, 0f, 0f);

	public float maxBarWidth = 100f;

	public tk2dSprite backBar;

	public tk2dSprite backBarLeft;

	public tk2dSprite backBarRight;

	public tk2dSprite frontBar;

	public tk2dSprite frontBarLeft;

	public tk2dSprite frontBarRight;

	public SpriteText percentageText;

	public SpriteText descriptionText;

	public GameObject increaseMultiplierPrefab;

	protected int previousPercentage = 9001;

	private void Start()
	{
		int multiplierAsInt = GameModel.instance.playerModel.playerInfo.GetMultiplierAsInt();
		UpdateBar(multiplierAsInt);
		PlayerInfo.updateMultiplierDelegate = (PlayerInfo.UpdateMultiplierDelegate)Delegate.Combine(PlayerInfo.updateMultiplierDelegate, new PlayerInfo.UpdateMultiplierDelegate(UpdateMultiplierHandler));
		UpdateDescriptionText(GameModel.language);
		GameModel.changedLanguageDelegate = (GameModel.ChangedLanguageDelegate)Delegate.Combine(GameModel.changedLanguageDelegate, new GameModel.ChangedLanguageDelegate(UpdateDescriptionText));
	}

	private void UpdateMultiplierHandler(double newMultiplier, int percentage)
	{
		UpdateBar(percentage, percentage > previousPercentage);
	}

	protected void UpdateBar(int percentage)
	{
		UpdateBar(percentage, playEffect: false);
	}

	protected void UpdateBar(int percentage, bool playEffect)
	{
		previousPercentage = percentage;
		if (backBar != null)
		{
			Vector3 scale = backBar.scale;
			scale.x = maxBarWidth;
			backBar.scale = scale;
		}
		if (frontBar != null)
		{
			Vector3 scale = frontBar.scale;
			scale.x = ((percentage != 100) ? ((float)percentage % 100f / 100f * maxBarWidth) : maxBarWidth);
			frontBar.scale = scale;
		}
		if (percentageText != null)
		{
			percentageText.Text = string.Empty + percentage + "%";
		}
		if (percentage / 100 == 0 || percentage == 100)
		{
			if (backBar != null)
			{
				backBar.color = bluegray;
			}
			if (backBarLeft != null)
			{
				backBarLeft.color = bluegray;
			}
			if (backBarRight != null)
			{
				backBarRight.color = bluegray;
			}
			if (frontBar != null)
			{
				frontBar.color = green;
			}
			if (frontBarLeft != null)
			{
				frontBarLeft.color = green;
			}
			if (frontBarRight != null)
			{
				frontBarRight.color = green;
			}
		}
		else if (percentage / 100 == 1 || percentage == 200)
		{
			if (backBar != null)
			{
				backBar.color = green;
			}
			if (backBarLeft != null)
			{
				backBarLeft.color = green;
			}
			if (backBarRight != null)
			{
				backBarRight.color = green;
			}
			if (frontBar != null)
			{
				frontBar.color = orange;
			}
			if (frontBarLeft != null)
			{
				frontBarLeft.color = orange;
			}
			if (frontBarRight != null)
			{
				frontBarRight.color = orange;
			}
		}
		else if (percentage / 100 == 2 || percentage == 300)
		{
			if (backBar != null)
			{
				backBar.color = orange;
			}
			if (backBarLeft != null)
			{
				backBarLeft.color = orange;
			}
			if (backBarRight != null)
			{
				backBarRight.color = orange;
			}
			if (frontBar != null)
			{
				frontBar.color = red;
			}
			if (frontBarLeft != null)
			{
				frontBarLeft.color = red;
			}
			if (frontBarRight != null)
			{
				frontBarRight.color = red;
			}
		}
		if ((percentage % 100 != 0 || percentage == 0) && frontBarRight != null)
		{
			frontBarRight.color = Vector4.zero;
		}
		if (playEffect && increaseMultiplierPrefab != null && GameModel.instance.playerModel.playerInfo.GetLevel() >= GHConst.LEVEL_TO_BE_SHOWN_MULTIPLIER)
		{
			PlayScene.instance.InstantiateManagedGO(increaseMultiplierPrefab, base.gameObject.transform.position, Quaternion.identity);
		}
	}

	private void UpdateDescriptionText(Language lang)
	{
		SetFont();
		if (descriptionText != null)
		{
			descriptionText.Text = "x " + Localization.GetLocalizedString(112);
		}
	}

	private void SetFont()
	{
		FontModel fontModel = GameModel.instance.fontModel;
		fontModel.SetHUDMultiplierDescriptionFont(descriptionText);
	}
}
