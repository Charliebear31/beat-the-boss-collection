using System;
using System.Collections;
using UnityEngine;

public class ObjectiveContainerScript : MonoBehaviour
{
	public tk2dSlicedSprite background;

	public tk2dButton collectButton;

	public SpriteText collectText;

	public tk2dSlicedSprite collectButtonSprite;

	public tk2dSprite titleIcon;

	public SpriteText title;

	public SpriteText description;

	public GameObject progress;

	public SpriteText totalProgress;

	public tk2dSprite rewardIcon1;

	public SpriteText rewardAmount1;

	public tk2dSprite rewardIcon2;

	public SpriteText rewardAmount2;

	public tk2dSprite skipIcon;

	public SpriteText skipAmount;

	private ObjectivePanelScript objectivePanel;

	private ObjectiveModel objectiveModel;

	private string coinIconName = "hudCoinIcon";

	private string diamondIconName = "hudDiamondIcon";

	private string heartIconName = "gameHeart";

	private string xpIconName = "hudXpIcon";

	private bool playButtonAnim;

	public ObjectiveID objectiveID { get; private set; }

	public int panelSpot { get; private set; }

	private void Start()
	{
		collectButton.viewCamera = HUD.instance.hudCamera;
		collectButton.ButtonPressedEvent += CollectButtonHandler;
		objectivePanel = base.gameObject.transform.parent.gameObject.GetComponent<ObjectivePanelScript>();
		objectiveModel = GameModel.instance.objectiveModel;
		GameModel.changedLanguageDelegate = (GameModel.ChangedLanguageDelegate)Delegate.Combine(GameModel.changedLanguageDelegate, new GameModel.ChangedLanguageDelegate(UpdateLanguage));
		StartCoroutine("PlayButtonPulseAnim");
	}

	private void OnDestroy()
	{
		StopCoroutine("PlayButtonPulseAnim");
		collectButton.ButtonPressedEvent -= CollectButtonHandler;
		GameModel.changedLanguageDelegate = (GameModel.ChangedLanguageDelegate)Delegate.Remove(GameModel.changedLanguageDelegate, new GameModel.ChangedLanguageDelegate(UpdateLanguage));
	}

	public void InitScript(ObjectiveID iID, int iSpot)
	{
		objectiveID = iID;
		panelSpot = iSpot;
		ObjectiveInfo objectiveInfo = GameModel.instance.objectiveModel.GetObjectiveInfo(iID);
		description.Text = GetDescriptionString();
		string text = string.Empty + objectiveInfo.currentProgress + " / " + objectiveInfo.totalProgress + string.Empty;
		totalProgress.text = text;
		SetUpReward(objectiveInfo);
		SetUpButton(objectiveInfo);
		SetUpTitle(objectiveInfo);
		UpdateLanguage(GameModel.language);
	}

	private void CollectButtonHandler(tk2dButton iButton)
	{
		if (!objectivePanel.CanCollect())
		{
			return;
		}
		switch (objectiveModel.GetObjectiveInfo(objectiveID).objectiveState)
		{
		case ObjectiveState.InProgress:
			if (objectiveModel.PayToSkipObjective(objectiveID))
			{
				objectivePanel.DenyCollection();
				objectiveModel.SkipObjective(objectiveID);
				ContainerSkipHandler();
				GameModel.instance.saveModel.SetNeedToSaveObjectiveModel();
				SoundManager.instance.PlaySound(SoundEnum.soundPurchase);
			}
			else
			{
				MonoBehaviour.print("NOT SKIPPED");
			}
			break;
		case ObjectiveState.Complete:
			objectivePanel.DenyCollection();
			objectiveModel.CollectObjective(objectiveID);
			ContainerCollectHandler();
			GameModel.instance.saveModel.SetNeedToSaveObjectiveModel();
			SoundManager.instance.PlaySound(SoundEnum.soundGetItem);
			break;
		default:
			MonoBehaviour.print("THIS OBJECTIVE SHOULD NOT BE HERE OR IS IN THE WRONG STATE");
			break;
		}
	}

	private void ContainerCollectHandler()
	{
		StartCoroutine(PlayCompleteAnim());
	}

	private void ContainerSkipHandler()
	{
		StartCoroutine(PlaySkipAnim());
	}

	public IEnumerator PlayCompleteAnim()
	{
		GHTool.FadeTo(rewardIcon1.gameObject, 0f, 0.5f);
		GHTool.FadeText(rewardAmount1, 0f, 0.5f);
		GHTool.MoveBy(rewardIcon1.gameObject, Vector3.up * 0.2f, 0.5f);
		if (rewardIcon2.gameObject.activeInHierarchy)
		{
			GHTool.FadeTo(rewardIcon2.gameObject, 0f, 0.5f);
			GHTool.FadeText(rewardAmount2, 0f, 0.5f);
			GHTool.MoveBy(rewardIcon2.gameObject, Vector3.up * 0.2f, 0.5f);
		}
		yield return new WaitForSeconds(0.5f);
		GHTool.ScaleTo(iScale: new Vector3(0.01f, 0.01f, 0.01f), iGameObject: base.gameObject, iDuration: 0.4f);
		yield return new WaitForSeconds(0.4f);
		if ((bool)objectivePanel)
		{
			objectivePanel.ShiftContainers(panelSpot);
		}
		UnityEngine.Object.Destroy(base.gameObject);
	}

	public IEnumerator PlaySkipAnim()
	{
		GHTool.ScaleTo(iScale: new Vector3(0.01f, 0.01f, 0.01f), iGameObject: base.gameObject, iDuration: 0.4f);
		yield return new WaitForSeconds(0.4f);
		if ((bool)objectivePanel)
		{
			objectivePanel.ShiftContainers(panelSpot);
		}
		UnityEngine.Object.Destroy(base.gameObject);
	}

	public IEnumerator PlayButtonPulseAnim()
	{
		yield return new WaitForSeconds(0.5f);
		if (!playButtonAnim)
		{
			yield break;
		}
		Vector3 SCALE_UP = new Vector3(1.1f, 1.1f, 1.1f);
		Vector3 SCALE_DOWN = new Vector3(0.93f, 0.93f, 0.93f);
		Vector3 SCALE_ORIGINAL = new Vector3(1f, 1f, 1f);
		float DUR_UP = 0.25f;
		float DUR_DOWN = 0.06f;
		float DUR_ORIGINAL = 0.01f;
		float WAIT_NEXT_OSCIL = 0.4f;
		int OSCIL = 3;
		GameObject button = collectButton.gameObject;
		while (true)
		{
			for (int i = 0; i < OSCIL; i++)
			{
				GHTool.ScaleTo(button, SCALE_UP, DUR_UP);
				GHTool.ScaleTo(button, SCALE_UP, DUR_UP);
				GHTool.ScaleTo(button, SCALE_UP, DUR_UP);
				yield return new WaitForSeconds(DUR_UP + 0.005f);
				GHTool.ScaleTo(button, SCALE_DOWN, DUR_DOWN);
				GHTool.ScaleTo(button, SCALE_DOWN, DUR_DOWN);
				GHTool.ScaleTo(button, SCALE_DOWN, DUR_DOWN);
				yield return new WaitForSeconds(DUR_DOWN + 0.005f);
				GHTool.ScaleTo(button, SCALE_ORIGINAL, DUR_ORIGINAL);
				GHTool.ScaleTo(button, SCALE_ORIGINAL, DUR_ORIGINAL);
				GHTool.ScaleTo(button, SCALE_ORIGINAL, DUR_ORIGINAL);
				yield return new WaitForSeconds(DUR_ORIGINAL + 0.005f);
			}
			yield return new WaitForSeconds(WAIT_NEXT_OSCIL);
		}
	}

	public void UpdateSpot(int spot)
	{
		panelSpot = spot;
	}

	private void SetUpReward(ObjectiveInfo iInfo)
	{
		int num = 1;
		if (iInfo.rewardCoin > 0)
		{
			GHTool.ChangeSprite(rewardIcon1, coinIconName);
			rewardAmount1.Text = iInfo.rewardCoin + string.Empty;
			num++;
		}
		if (iInfo.rewardDiamond > 0)
		{
			if (num == 1)
			{
				GHTool.ChangeSprite(rewardIcon1, diamondIconName);
				rewardAmount1.Text = iInfo.rewardDiamond + string.Empty;
			}
			else
			{
				GHTool.ChangeSprite(rewardIcon2, diamondIconName);
				rewardAmount2.Text = iInfo.rewardDiamond + string.Empty;
			}
			num++;
		}
		if (iInfo.rewardHeart > 0)
		{
			switch (num)
			{
			case 1:
				GHTool.ChangeSprite(rewardIcon1, heartIconName);
				rewardAmount1.Text = iInfo.rewardHeart + string.Empty;
				break;
			case 2:
				GHTool.ChangeSprite(rewardIcon2, heartIconName);
				rewardAmount2.Text = iInfo.rewardHeart + string.Empty;
				break;
			}
			num++;
		}
		if (iInfo.rewardXP > 0)
		{
			switch (num)
			{
			case 1:
				GHTool.ChangeSprite(rewardIcon1, xpIconName);
				rewardAmount1.Text = iInfo.rewardXP + string.Empty;
				break;
			case 2:
				GHTool.ChangeSprite(rewardIcon2, xpIconName);
				rewardAmount2.Text = iInfo.rewardXP + string.Empty;
				break;
			}
			num++;
		}
		if (num == 2)
		{
			rewardIcon2.gameObject.SetActive(value: false);
			Vector3 localPosition = rewardIcon1.transform.localPosition;
			localPosition.x = 0.95f;
			rewardIcon1.transform.localPosition = localPosition;
		}
	}

	private void SetUpButton(ObjectiveInfo iInfo)
	{
		if (iInfo.objectiveState == ObjectiveState.Complete)
		{
			if (collectButtonSprite != null)
			{
				collectButtonSprite.SetSprite(collectButtonSprite.GetSpriteIdByName("menuButtonGreen"));
				collectButtonSprite.color = Color.white;
			}
			collectText.Text = Localization.GetLocalizedString("Collect");
			skipIcon.gameObject.SetActive(value: false);
			playButtonAnim = true;
		}
		else
		{
			if (collectButtonSprite != null)
			{
				collectButtonSprite.SetSprite(collectButtonSprite.GetSpriteIdByName("menuButtonWhite"));
				collectButtonSprite.color = new Color(0.985f, 0.455f, 0.122f);
			}
			collectText.Text = Localization.GetLocalizedString("Skip");
			skipAmount.Text = iInfo.skipDiamond + string.Empty;
		}
	}

	private void SetUpTitle(ObjectiveInfo iInfo)
	{
		title.Text = iInfo.GetCurrentTitle();
		switch (iInfo.objectiveCategory)
		{
		case ObjectiveCategory.BossCustomization:
			GHTool.ChangeSprite(titleIcon, "ObjectiveCategoryBossCustomization");
			break;
		case ObjectiveCategory.BossKill:
			GHTool.ChangeSprite(titleIcon, "ObjectiveCategoryBossKill");
			break;
		case ObjectiveCategory.Money:
			GHTool.ChangeSprite(titleIcon, "ObjectiveCategoryBossKill");
			break;
		case ObjectiveCategory.Tutorial:
			GHTool.ChangeSprite(titleIcon, "ObjectiveCategoryTutorial");
			break;
		case ObjectiveCategory.WeaponCustomization:
			GHTool.ChangeSprite(titleIcon, "ObjectiveCategoryWeaponCustomization");
			break;
		case ObjectiveCategory.WeaponExplosive:
			GHTool.ChangeSprite(titleIcon, "ObjectiveCategoryExplosive");
			break;
		case ObjectiveCategory.WeaponGun:
			GHTool.ChangeSprite(titleIcon, "ObjectiveCategoryGun");
			break;
		case ObjectiveCategory.WeaponKnife:
			GHTool.ChangeSprite(titleIcon, "ObjectiveCategoryKnife");
			break;
		case ObjectiveCategory.WeaponMagic:
			GHTool.ChangeSprite(titleIcon, "ObjectiveCategoryMagic");
			break;
		case ObjectiveCategory.WeaponOffice:
			GHTool.ChangeSprite(titleIcon, "ObjectiveCategoryOffice");
			break;
		case ObjectiveCategory.WeaponUpgrade:
			GHTool.ChangeSprite(titleIcon, "ObjectiveCategoryUpgrade");
			break;
		case ObjectiveCategory.BossWakeUp:
			break;
		}
	}

	public void ConvertToCompleteColor()
	{
		Color color = new Color(0.50390625f, 0.69140625f, 7f / 64f, 1f);
		background.color = color;
	}

	public void UpdateLanguage(Language iLanguage)
	{
		title.Text = string.Empty;
		description.Text = string.Empty;
		collectText.Text = string.Empty;
		FontModel fontModel = GameModel.instance.fontModel;
		fontModel.SetDefaultMyraidFont(title);
		fontModel.SetObjectiveDescriptionFont(description);
		fontModel.SetObjectiveSkipButtonFont(collectText);
		ObjectiveInfo objectiveInfo = GameModel.instance.objectiveModel.GetObjectiveInfo(objectiveID);
		title.Text = objectiveInfo.GetCurrentTitle();
		description.Text = GetDescriptionString();
		if (objectiveInfo.objectiveState == ObjectiveState.Complete)
		{
			collectText.Text = Localization.GetLocalizedString(85);
		}
		else
		{
			collectText.Text = Localization.GetLocalizedString(233);
		}
	}

	private string GetDescriptionString()
	{
		ObjectiveInfo objectiveInfo = GameModel.instance.objectiveModel.GetObjectiveInfo(objectiveID);
		string iOriginalString = objectiveInfo.GetCurrentDescription();
		if (objectiveInfo.weapon != 0)
		{
			iOriginalString = GHTool.ReplaceStringInString(iOriginalString, "[weapon]", GameModel.instance.weaponModel.GetWeaponInfo(objectiveInfo.weapon).GetWeaponName());
		}
		return GHTool.ReplaceStringInString(iOriginalString, "[amount]", objectiveInfo.totalProgress + string.Empty);
	}
}
