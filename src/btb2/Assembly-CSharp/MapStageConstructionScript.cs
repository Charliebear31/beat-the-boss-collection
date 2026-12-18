using UnityEngine;

public class MapStageConstructionScript : MapStagePanelScript
{
	public tk2dSprite progressBarForeground;

	private float doneConstructingPercentage;

	private bool isConstructing;

	public tk2dButton speedBuildButton;

	public SpriteText speedBuildAmount;

	public SpriteText timeLeftLabel;

	public SpriteText nowBuildingDescription;

	public SpriteText speedUpDescription;

	public override void InitializePanel(StageID theStageID, MapStageScript iCallingButton)
	{
		base.InitializePanel(theStageID, iCallingButton);
		SetFont();
		doneConstructingPercentage = (float)((GameModel.instance.GetCurrentDateTime() - myInfo.constructionStartTime).TotalSeconds / myInfo.constructionDuration.TotalSeconds);
		if (doneConstructingPercentage > 1f)
		{
			doneConstructingPercentage = 1f;
		}
		Vector3 one = Vector3.one;
		one.x = doneConstructingPercentage;
		progressBarForeground.scale = one;
		float diamondCostToSpeedUpAssemble = GameModel.instance.GetDiamondCostToSpeedUpAssemble((float)(myInfo.constructionDuration - (GameModel.instance.GetCurrentDateTime() - myInfo.constructionStartTime)).TotalMinutes);
		speedBuildAmount.Text = Mathf.CeilToInt(diamondCostToSpeedUpAssemble).ToString();
		speedBuildButton.ButtonPressedEvent += SpeedBuildDelegate;
		speedBuildButton.viewCamera = PlayScene.instance.HUDCamera;
		speedUpDescription.Text = Localization.GetLocalizedString(78) + "!";
		nowBuildingDescription.Text = Localization.GetLocalizedString(108) + "...";
		isConstructing = true;
		initialized = true;
	}

	private void SetFont()
	{
		FontModel fontModel = GameModel.instance.fontModel;
		fontModel.SetMapSpeedUpFont(speedUpDescription);
		fontModel.SetMapBuildNowFont(nowBuildingDescription);
	}

	public void SpeedBuildDelegate(tk2dButton iSender)
	{
		if (initialized)
		{
			float diamondCostToSpeedUpAssemble = GameModel.instance.GetDiamondCostToSpeedUpAssemble((float)(myInfo.constructionDuration - (GameModel.instance.GetCurrentDateTime() - myInfo.constructionStartTime)).TotalMinutes);
			if (GameModel.instance.playerInfo.diamonds >= diamondCostToSpeedUpAssemble)
			{
				GHTool.PlaySound(Sound.soundPurchase);
				GameModel.instance.statsHandler.IncrementDiamondSpentStageSpeedUp(diamondCostToSpeedUpAssemble);
				GameModel.instance.SpendDiamonds(diamondCostToSpeedUpAssemble);
				GameModel.instance.GetStageInfo(stageID).UnlockStageWithSpeedUp();
				callingButton.updateStageState();
				Object.Destroy(base.gameObject);
			}
			else
			{
				GHTool.PlaySound(Sound.soundFail);
				GameModel.instance.ShowNeedMoreDiamondsPanel(diamondCostToSpeedUpAssemble - GameModel.instance.playerInfo.diamonds, IAPConvertType.StageSpeedUp, stageID.ToString());
			}
		}
		else
		{
			Debug.LogWarning("Trying to do things on uninitialized panel");
		}
	}

	private void Update()
	{
		if (!isConstructing)
		{
			return;
		}
		StageInfo stageInfo = GameModel.instance.GetStageInfo(stageID);
		if (stageInfo != null)
		{
			float num = (float)((GameModel.instance.GetCurrentDateTime() - myInfo.constructionStartTime).TotalSeconds / myInfo.constructionDuration.TotalSeconds);
			Vector3 one = Vector3.one;
			one.x = num;
			progressBarForeground.scale = one;
			timeLeftLabel.Text = GHTool.GetTimeSpanInString(stageInfo.constructionDuration - (GameModel.instance.GetCurrentDateTime() - stageInfo.constructionStartTime));
			float diamondCostToSpeedUpAssemble = GameModel.instance.GetDiamondCostToSpeedUpAssemble((float)(stageInfo.constructionDuration - (GameModel.instance.GetCurrentDateTime() - myInfo.constructionStartTime)).TotalMinutes);
			speedBuildAmount.Text = string.Empty + diamondCostToSpeedUpAssemble;
			if (num >= 1f)
			{
				isConstructing = false;
				one = Vector3.one;
				progressBarForeground.scale = one;
				callingButton.updateStageState();
				GameModel.instance.GetStageInfo(stageID).UnlockAfterConstruction();
				Object.Destroy(base.gameObject);
			}
		}
	}
}
