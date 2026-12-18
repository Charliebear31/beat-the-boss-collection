using UnityEngine;

public class MapStageUnavailablePanelScript : MapStagePanelScript
{
	public SpriteText buyNowLabel;

	public SpriteText buildNowLabel;

	public tk2dSprite buildNowSprite;

	public tk2dSprite requiredStageSprite;

	public tk2dButton instantBuyButton;

	public override void InitializePanel(StageID theStageID, MapStageScript iCallingButton)
	{
		base.InitializePanel(theStageID, iCallingButton);
		buildNowLabel.Text = string.Empty + (int)myInfo.costCoins;
		buyNowLabel.Text = string.Empty + (int)myInfo.costDiamonds;
		buildNowSprite.color = GHConst.COLOR_DISABLED;
		buildNowLabel.Color = GHConst.COLOR_DISABLED;
		requiredStageSprite.spriteId = requiredStageSprite.GetSpriteIdByName("stageThumb" + myInfo.reqStage);
		instantBuyButton.ButtonPressedEvent += InstantBuyDelegate;
		instantBuyButton.viewCamera = PlayScene.instance.HUDCamera;
		initialized = true;
	}

	public void InstantBuyDelegate(tk2dButton iSender)
	{
		if (initialized)
		{
			if (GameModel.instance.playerInfo.diamonds >= myInfo.costDiamonds)
			{
				GHTool.PlaySound(Sound.soundPurchase);
				GameModel.instance.statsHandler.IncrementDiamondSpentStageBuy(myInfo.costDiamonds);
				GameModel.instance.SpendDiamonds(myInfo.costDiamonds);
				GameModel.instance.GetStageInfo(stageID).UnlockStageWithDiamonds();
				callingButton.doInstantBuyAnimation();
				Object.Destroy(base.gameObject.transform.parent.parent.parent.gameObject);
			}
			else
			{
				GHTool.PlaySound(Sound.soundFail);
				GameModel.instance.ShowNeedMoreDiamondsPanel(myInfo.costDiamonds - GameModel.instance.playerInfo.diamonds, IAPConvertType.StageDiamonBuy, stageID.ToString());
			}
		}
		else
		{
			Debug.LogWarning("Trying to do things on uninitialized panel");
		}
	}
}
