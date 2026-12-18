using UnityEngine;

public class MapStageLockedPanelScript : MapStagePanelScript
{
	public SpriteText buyNowLabel;

	public tk2dButton instantBuyButton;

	public SpriteText buyNowDescription;

	public SpriteText buildNowLabel;

	public tk2dSprite buildNowSprite;

	public tk2dSlicedSprite buildNowBackground;

	public tk2dButton buildNowButton;

	public SpriteText buildNowDescription;

	public SpriteText levelRequireementLabel;

	public SpriteText levelRequirementDescriptionLabel;

	public SpriteText lockedLabel;

	public SpriteText requirementsLabel;

	public tk2dSprite levelRequirementBackground;

	public tk2dSprite weaponRequierment1Sprite;

	public tk2dSprite weaponRequirement1Background;

	public tk2dSprite weaponRequirement2Sprite;

	public tk2dSprite weaponRequirement2Background;

	public GameObject levelRequirementPanel;

	public GameObject weapon1RequirementPanel;

	public GameObject weapon2RequirementPanel;

	private bool requirementsMet = true;

	public override void InitializePanel(StageID theStageID, MapStageScript iCallingButton)
	{
		base.InitializePanel(theStageID, iCallingButton);
		SetFont();
		buildNowLabel.Text = string.Empty + (int)myInfo.costCoins;
		buyNowLabel.Text = string.Empty + (int)myInfo.costDiamonds;
		buyNowDescription.Text = Localization.GetLocalizedString(97);
		buildNowDescription.Text = Localization.GetLocalizedString(98);
		lockedLabel.Text = Localization.GetLocalizedString(94).ToUpper();
		requirementsLabel.Text = Localization.GetLocalizedString(95).ToUpper();
		levelRequirementDescriptionLabel.Text = Localization.GetLocalizedString(96).ToUpper();
		instantBuyButton.ButtonPressedEvent += InstantBuyDelegate;
		instantBuyButton.viewCamera = PlayScene.instance.HUDCamera;
		buildNowButton.ButtonPressedEvent += BuildNowDelegate;
		buildNowButton.viewCamera = PlayScene.instance.HUDCamera;
		levelRequireementLabel.Text = string.Empty + myInfo.reqLevel;
		if (GameModel.instance.playerInfo.level < myInfo.reqLevel)
		{
			requirementsMet = false;
			levelRequirementBackground.color = GHConst.COLOR_DISABLED;
		}
		WeaponID[] array = myInfo.reqWeapons.ToArray();
		if (array.Length == 1 && array[0] == WeaponID.None)
		{
			weaponRequierment1Sprite.color = GHConst.COLOR_HIDDEN;
			weaponRequirement1Background.color = GHConst.COLOR_HIDDEN;
			weaponRequirement2Sprite.color = GHConst.COLOR_HIDDEN;
			weaponRequirement2Background.color = GHConst.COLOR_HIDDEN;
			levelRequirementPanel.transform.position = weapon2RequirementPanel.transform.position;
		}
		else if (array.Length == 1 && array[0] != WeaponID.None)
		{
			weaponRequirement2Sprite.color = GHConst.COLOR_HIDDEN;
			weaponRequirement2Background.color = GHConst.COLOR_HIDDEN;
			if (GameModel.instance.GetWeaponInfo(array[0]).weaponLevel != 0 && GameModel.instance.GetWeaponInfo(array[0]).weaponLevel != WeaponLevel.Maxed)
			{
				requirementsMet = false;
				weaponRequierment1Sprite.color = GHConst.COLOR_DISABLED;
				weaponRequirement1Background.color = GHConst.COLOR_DISABLED;
			}
			weapon1RequirementPanel.transform.position += (weapon2RequirementPanel.transform.position - weapon1RequirementPanel.transform.position) * 0.5f;
			levelRequirementPanel.transform.position += (weapon2RequirementPanel.transform.position - levelRequirementPanel.transform.position) * 0.5f;
		}
		else
		{
			if (GameModel.instance.GetWeaponInfo(array[0]).weaponLevel != 0 && GameModel.instance.GetWeaponInfo(array[0]).weaponLevel != WeaponLevel.Maxed)
			{
				requirementsMet = false;
				weaponRequierment1Sprite.color = GHConst.COLOR_DISABLED;
				weaponRequirement1Background.color = GHConst.COLOR_DISABLED;
			}
			if (GameModel.instance.GetWeaponInfo(array[1]).weaponLevel != 0 && GameModel.instance.GetWeaponInfo(array[1]).weaponLevel != WeaponLevel.Maxed)
			{
				requirementsMet = false;
				weaponRequirement2Sprite.color = GHConst.COLOR_DISABLED;
				weaponRequirement2Background.color = GHConst.COLOR_DISABLED;
			}
		}
		if (!requirementsMet)
		{
			buildNowSprite.color = GHConst.COLOR_DISABLED;
			buildNowDescription.Color = GHConst.COLOR_DISABLED;
			buildNowLabel.Color = GHConst.COLOR_DISABLED;
			buildNowBackground.color = GHConst.COLOR_DISABLED;
		}
		initialized = true;
	}

	private void SetFont()
	{
		FontModel fontModel = GameModel.instance.fontModel;
		fontModel.SetMapBuyNowFont(buyNowDescription);
		fontModel.SetMapBuildNowFont(buildNowDescription);
		fontModel.SetMapLockedLabelFont(lockedLabel);
		fontModel.SetMapRequirementsLabelFont(requirementsLabel);
		fontModel.SetMapRequirementLevelFont(levelRequirementDescriptionLabel);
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
				BossID[] allBossIDs = GameModel.instance.allBossIDs;
				for (int i = 0; i < allBossIDs.Length; i++)
				{
					BossInfo bossInfo = GameModel.instance.GetBossInfo(allBossIDs[i]);
					if (bossInfo != null && bossInfo.reqStage == stageID)
					{
						bossInfo.UnlockBoss();
					}
				}
				callingButton.doInstantBuyAnimation();
				Object.Destroy(base.gameObject);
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

	public void BuildNowDelegate(tk2dButton iSender)
	{
		if (initialized)
		{
			if (requirementsMet)
			{
				if (GameModel.instance.playerInfo.coins >= myInfo.costCoins)
				{
					GHTool.PlaySound(Sound.soundButtonClick);
					GameModel.instance.SpendCoins(myInfo.costCoins);
					GameModel.instance.GetStageInfo(stageID).ConstructStageWithCoins();
					GameObject gameObject = Object.Instantiate(base.transform.parent.gameObject.GetComponent<MapPanel>().constructionPanel) as GameObject;
					gameObject.transform.parent = base.transform.parent;
					gameObject.transform.localPosition = Vector3.zero + Vector3.back * 0.7f;
					gameObject.GetComponent<MapStagePanelScript>().InitializePanel(stageID, callingButton);
					callingButton.updateStageState();
					Object.Destroy(base.gameObject);
				}
				else
				{
					GameModel.instance.ShowNeedMoreCoinsPanel(myInfo.costCoins - GameModel.instance.playerInfo.coins, IAPConvertType.StageCoinBuy, myInfo.stageID.ToString());
				}
			}
		}
		else
		{
			Debug.LogWarning("Trying to do things on uninitialized panel");
		}
	}
}
