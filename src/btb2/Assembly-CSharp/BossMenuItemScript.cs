using System;
using UnityEngine;

public class BossMenuItemScript : MonoBehaviour
{
	public delegate void BossMenuItemClickedDelegate(BossID iBossID);

	public BossID bossID = BossID.None;

	public tk2dSprite bossIcon;

	public SpriteText bossName;

	public tk2dSprite costIcon;

	public SpriteText costLabel;

	public UIButton clickArea;

	public BossMenuItemClickedDelegate bossMenuItemClickedDelegate;

	public void InitScript(BossID iBossID, BossMenuItemClickedDelegate iBossMenuItemClickedDelegate)
	{
		BossInfo bossInfo = GameModel.instance.GetBossInfo(iBossID);
		if (bossInfo == null)
		{
			Debug.LogError("GH: BossScript.InitScript: Missing Boss info: " + iBossID);
			return;
		}
		bossID = iBossID;
		GHTool.ChangeSprite(bossIcon.gameObject, "hudStore" + iBossID);
		bossName.Text = bossInfo.GetBossName();
		if (bossInfo.bossPurchaseState == BossPurchaseState.Locked)
		{
			bossIcon.color = GHConst.COLOR_DISABLED;
			costIcon.color = GHConst.COLOR_REGULAR;
			FontModel fontModel = GameModel.instance.fontModel;
			if (bossInfo.costDiamond > 0f)
			{
				costLabel.Text = bossInfo.costDiamond.ToString();
				costLabel.Color = GHConst.COLOR_REGULAR;
				costLabel.SetFont(fontModel.diamondFatFont, fontModel.diamondFatMaterial);
				GHTool.ChangeSprite(costIcon.gameObject, "hudDiamondIcon");
			}
			else if (bossInfo.costCoin > 0f)
			{
				costLabel.Text = bossInfo.costCoin.ToString();
				costLabel.Color = GHConst.COLOR_REGULAR;
				GHTool.ChangeSprite(costIcon.gameObject, "hudCoinIcon");
			}
		}
		else if (bossInfo.bossPurchaseState == BossPurchaseState.Unlocked)
		{
			UnlockBossMenuIcon();
		}
		clickArea.AddInputDelegate(ClickBossMenuItemAction);
		bossMenuItemClickedDelegate = (BossMenuItemClickedDelegate)Delegate.Combine(bossMenuItemClickedDelegate, iBossMenuItemClickedDelegate);
	}

	private void ClickBossMenuItemAction(ref POINTER_INFO ptr)
	{
		if (ptr.evt == POINTER_INFO.INPUT_EVENT.TAP && bossMenuItemClickedDelegate != null)
		{
			bossMenuItemClickedDelegate(bossID);
		}
	}

	public void UnlockBossMenuIcon()
	{
		bossIcon.color = GHConst.COLOR_REGULAR;
		costIcon.color = GHConst.COLOR_HIDDEN;
		costLabel.Color = GHConst.COLOR_HIDDEN;
	}

	public void PlayUnlockBossAnimation()
	{
		UnlockBossMenuIcon();
		GHTool.PlaySound(Sound.soundPurchase);
	}

	public void UpdateLanguage()
	{
		bossName.Text = string.Empty;
		FontModel fontModel = GameModel.instance.fontModel;
		fontModel.SetHUDBossIconFont(bossName);
		BossInfo bossInfo = GameModel.instance.GetBossInfo(bossID);
		bossName.Text = bossInfo.GetBossName();
	}
}
