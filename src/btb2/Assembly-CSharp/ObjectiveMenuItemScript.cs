using System.Collections;
using UnityEngine;

public class ObjectiveMenuItemScript : MonoBehaviour
{
	public delegate void CollectNowButtonPressedDelegate(ObjectiveID iObjectiveID);

	public tk2dSprite icon;

	public SpriteText title;

	public SpriteText description;

	public tk2dSprite[] rewardIcon;

	public SpriteText[] rewardLabel;

	public UIButton collectNowButton;

	public tk2dSprite collectNowButtonSprite;

	public SpriteText collectNowButtonText;

	public string[] iconImageNames;

	private ObjectiveID theObjectiveID = ObjectiveID.None;

	private int rewardCount;

	private GameObject reward1GO;

	private GameObject reward2GO;

	private int MAX_REWARDS = 2;

	private Vector3 REWARD_TOP_POS = new Vector3(1.1f, 0.12f, 0f);

	private Vector3 REWARD_BOTTOM_POS = new Vector3(1.1f, 0.02f, 0f);

	private Vector3 REWARD_MIDDLE_POS = new Vector3(1.1f, 0.02f, 0f);

	private Vector3 COLLECT_NOW_BUTTON_IN_POS = new Vector3(1.01f, -0.1f, -0.06f);

	private Vector3 COLLECT_NOW_BUTTON_OUT_POS = new Vector3(1.01f, -0.1f, 10.2f);

	public CollectNowButtonPressedDelegate collectNowButtonPressedDelegate;

	public ObjectiveID objectiveID => theObjectiveID;

	public void InitScript(ObjectiveID iObjectiveID)
	{
		ObjectiveInfo objectiveInfo = GameModel.instance.GetObjectiveInfo(iObjectiveID);
		theObjectiveID = iObjectiveID;
		base.gameObject.name = iObjectiveID.ToString();
		title.Text = objectiveInfo.GetObjectiveTitle();
		description.Text = objectiveInfo.GetObjectiveDescription();
		ShowRewards(objectiveInfo);
		if (objectiveInfo.objectiveState == ObjectiveState.Completed)
		{
			ShowCollectNowButton();
		}
		else
		{
			HideCollectNowButton();
		}
		if (objectiveInfo.bossFace != BossID.None)
		{
			GHTool.SwitchImageTo(icon.gameObject, iconImageNames[(int)objectiveInfo.bossFace]);
		}
		collectNowButton.AddInputDelegate(CollectNowButtonPressedHandler);
	}

	private void ShowRewards(ObjectiveInfo iObjectiveInfo)
	{
		FontModel fontModel = GameModel.instance.fontModel;
		int num = 0;
		if (iObjectiveInfo.rewardCoin > 0)
		{
			rewardLabel[num].Text = "+" + iObjectiveInfo.rewardCoin;
			rewardLabel[num].Color = GHConst.COLOR_COIN;
			GHTool.ChangeSprite(rewardIcon[num].gameObject, "objectivePanelRewardCoin");
			num++;
		}
		if (iObjectiveInfo.rewardDiamond > 0 && num < MAX_REWARDS)
		{
			rewardLabel[num].Text = "+" + iObjectiveInfo.rewardDiamond;
			rewardLabel[num].Color = GHConst.COLOR_DIAMOND;
			GHTool.ChangeSprite(rewardIcon[num].gameObject, "objectivePanelRewardDiamond");
			num++;
		}
		if (iObjectiveInfo.rewardHeart > 0 && num < MAX_REWARDS)
		{
			rewardLabel[num].Text = "+" + iObjectiveInfo.rewardHeart;
			rewardLabel[num].Color = GHConst.COLOR_HEART;
			GHTool.ChangeSprite(rewardIcon[num].gameObject, "objectivePanelRewardHeart");
			num++;
		}
		if (iObjectiveInfo.rewardXP > 0 && num < MAX_REWARDS)
		{
			rewardLabel[num].Text = "+" + iObjectiveInfo.rewardXP;
			rewardLabel[num].Color = GHConst.COLOR_XP;
			GHTool.ChangeSprite(rewardIcon[num].gameObject, "objectivePanelRewardXP");
			num++;
		}
		rewardCount = num;
		switch (num)
		{
		case 0:
			reward1GO = null;
			reward2GO = null;
			return;
		case 1:
			rewardLabel[0].transform.localPosition = REWARD_MIDDLE_POS;
			rewardLabel[1].Text = string.Empty;
			rewardIcon[1].color = GHConst.COLOR_HIDDEN;
			reward1GO = rewardIcon[0].gameObject;
			reward2GO = null;
			return;
		}
		if (rewardCount == 2)
		{
			rewardLabel[0].transform.localPosition = REWARD_TOP_POS;
			rewardLabel[1].transform.localPosition = REWARD_BOTTOM_POS;
			reward1GO = rewardIcon[0].gameObject;
			reward2GO = rewardIcon[1].gameObject;
		}
	}

	public void ShowCollectNowButton()
	{
		collectNowButton.enabled = true;
		collectNowButton.transform.localPosition = COLLECT_NOW_BUTTON_IN_POS;
		collectNowButtonSprite.color = GHConst.COLOR_REGULAR;
	}

	private void HideCollectNowButton()
	{
		collectNowButton.enabled = false;
		collectNowButton.transform.localPosition = COLLECT_NOW_BUTTON_OUT_POS;
		collectNowButtonSprite.color = GHConst.COLOR_HIDDEN;
	}

	private void CollectNowButtonPressedHandler(ref POINTER_INFO ptr)
	{
		if (ptr.evt != POINTER_INFO.INPUT_EVENT.TAP)
		{
			return;
		}
		ObjectiveInfo objectiveInfo = GameModel.instance.GetObjectiveInfo(objectiveID);
		if (objectiveInfo.objectiveState == ObjectiveState.Completed)
		{
			GameModel.instance.CollectObjectiveReward(objectiveID);
			if (reward1GO != null)
			{
				StartCoroutine(CollectRewardNowEnum(reward1GO));
			}
			if (reward2GO != null)
			{
				StartCoroutine(CollectRewardNowEnum(reward2GO));
			}
		}
	}

	private IEnumerator CollectRewardNowEnum(GameObject iRewardGO)
	{
		float FLY_TIME = 1.3f;
		GameObject tempRewardGO = Object.Instantiate(iRewardGO, iRewardGO.transform.position, Quaternion.identity) as GameObject;
		tempRewardGO.layer = 8;
		GHTool.MoveTo(tempRewardGO, new Vector3(1.2f, 4f, iRewardGO.transform.position.z), FLY_TIME);
		GHTool.FadeTo(tempRewardGO, 0f, FLY_TIME);
		yield return new WaitForSeconds(FLY_TIME);
		Object.Destroy(tempRewardGO);
	}

	public void UpdateLanguage()
	{
		ObjectiveInfo objectiveInfo = GameModel.instance.GetObjectiveInfo(objectiveID);
		title.Text = string.Empty;
		description.Text = string.Empty;
		collectNowButtonText.Text = string.Empty;
		FontModel fontModel = GameModel.instance.fontModel;
		fontModel.SetObjectiveItemTitleFont(title);
		fontModel.SetObjectiveItemDescriptionFont(description);
		fontModel.SetObjectiveItemCollectNowFont(collectNowButtonText);
		if (objectiveInfo != null && objectiveInfo.objectiveState != ObjectiveState.Collected)
		{
			MonoBehaviour.print("title: -----" + objectiveInfo.GetObjectiveTitle());
			title.Text = objectiveInfo.GetObjectiveTitle();
			description.Text = objectiveInfo.GetObjectiveDescription();
			collectNowButtonText.Text = Localization.GetLocalizedString(85);
		}
	}
}
