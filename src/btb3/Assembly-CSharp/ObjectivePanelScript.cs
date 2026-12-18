using System;
using System.Collections;
using UnityEngine;

public class ObjectivePanelScript : MonoBehaviour
{
	public SpriteText title;

	public tk2dButton closeButton;

	public tk2dButton darkScreenButton;

	public GameObject objectiveContainer;

	public Transform positionA;

	public Transform positionB;

	public Transform positionC;

	public SpriteText collectedCount;

	public SpriteText collectedLabel;

	private bool canCollect = true;

	private ObjectiveModel objectiveModel;

	public GameObject progressBarContainer;

	public tk2dSprite progressBarLeftSprite;

	public tk2dSprite progressBarRightSpriteSprite;

	public tk2dSprite progressBarCenterSprite;

	public SpriteText unlockSecretStageText;

	public SpriteText localizationComingSoonText;

	private float progressBarFullScale = 30.8f;

	public tk2dButton prestigeButton;

	public SpriteText prestigeButtonText;

	public Transform prestigeSpot;

	public float prestigeIconDistance;

	public GameObject prestigeIconPrefab;

	public GameObject prestigeFireWorks;

	public SpriteText prestigeText1;

	public SpriteText prestigeText2;

	public GameObject prestigeModeGO;

	public ObjectiveContainerScript containerA { get; private set; }

	public ObjectiveContainerScript containerB { get; private set; }

	public ObjectiveContainerScript containerC { get; private set; }

	private void Start()
	{
		Camera hudCamera = HUD.instance.hudCamera;
		darkScreenButton.viewCamera = hudCamera;
		closeButton.viewCamera = hudCamera;
		darkScreenButton.ButtonPressedEvent += CloseButtonHandler;
		closeButton.ButtonPressedEvent += CloseButtonHandler;
		prestigeButton.viewCamera = hudCamera;
		prestigeButton.ButtonPressedEvent += PrestigeButtonHandler;
		objectiveModel = GameModel.instance.objectiveModel;
		collectedCount.Text = objectiveModel.numCollectedObjective + string.Empty;
		InitObjectiveContainer();
		int prestigeModeCount = GameModel.instance.objectiveModel.prestigeModeCount;
		if (prestigeModeCount < 1)
		{
			progressBarContainer.gameObject.SetActive(value: true);
		}
		else
		{
			progressBarContainer.gameObject.SetActive(value: false);
		}
		SetUpPrestigeIcons();
		RefreshLocalizationComingSoonText();
		HUD.instance.HideCompleteIcon();
		GameModel.changedLanguageDelegate = (GameModel.ChangedLanguageDelegate)Delegate.Combine(GameModel.changedLanguageDelegate, new GameModel.ChangedLanguageDelegate(UpdateLanguage));
		UpdateLanguage(GameModel.language);
		UpdateUnlockBar();
	}

	private void RefreshLocalizationComingSoonText()
	{
		if (true)
		{
			FontModel fontModel = GameModel.instance.fontModel;
			fontModel.SetHUDStageNameFont(localizationComingSoonText);
			if (GameModel.language != 0)
			{
				string text = Localization.GetLocalizedString(209) + " " + Localization.GetLocalizedString(99);
				localizationComingSoonText.text = text;
			}
			else
			{
				localizationComingSoonText.text = string.Empty;
			}
		}
	}

	private void InitObjectiveContainer()
	{
		ObjectiveID objectiveA = GameModel.instance.objectiveModel.objectiveA;
		ObjectiveID objectiveB = GameModel.instance.objectiveModel.objectiveB;
		ObjectiveID objectiveC = GameModel.instance.objectiveModel.objectiveC;
		if (objectiveModel.numCollectedObjective >= objectiveModel.totalNumObjective)
		{
			prestigeModeGO.gameObject.SetActive(value: true);
			return;
		}
		prestigeModeGO.gameObject.SetActive(value: false);
		int num = 1;
		for (int i = 1; i <= 3; i++)
		{
			switch (i)
			{
			case 1:
			{
				ObjectiveInfo objectiveInfo3 = objectiveModel.GetObjectiveInfo(objectiveA);
				if (objectiveInfo3 != null && objectiveInfo3.objectiveState != ObjectiveState.Hidden)
				{
					CreateContainerAt(objectiveA, num, 0.1f);
					num++;
				}
				break;
			}
			case 2:
			{
				ObjectiveInfo objectiveInfo2 = objectiveModel.GetObjectiveInfo(objectiveB);
				if (objectiveInfo2 != null && objectiveInfo2.objectiveState != ObjectiveState.Hidden)
				{
					CreateContainerAt(objectiveB, num, 0.1f);
					num++;
				}
				break;
			}
			case 3:
			{
				ObjectiveInfo objectiveInfo = objectiveModel.GetObjectiveInfo(objectiveC);
				if (objectiveInfo != null && objectiveInfo.objectiveState != ObjectiveState.Hidden)
				{
					CreateContainerAt(objectiveC, num, 0.1f);
					num++;
				}
				break;
			}
			}
		}
	}

	public void CreateContainerAt(ObjectiveID iObjective, int iSpot, float delayShow)
	{
		if (iObjective == ObjectiveID.None)
		{
			switch (iSpot)
			{
			case 3:
				containerC = null;
				break;
			case 2:
				containerB = null;
				break;
			default:
				containerA = null;
				break;
			}
		}
		else if (objectiveContainer != null)
		{
			GameObject gameObject = UnityEngine.Object.Instantiate(objectiveContainer);
			gameObject.transform.parent = base.gameObject.transform;
			gameObject.GetComponent<ObjectiveContainerScript>().InitScript(iObjective, iSpot);
			Vector3 position = Vector3.zero;
			switch (iSpot)
			{
			case 1:
				position = positionA.position;
				containerA = gameObject.GetComponent<ObjectiveContainerScript>();
				break;
			case 2:
				position = positionB.position;
				containerB = gameObject.GetComponent<ObjectiveContainerScript>();
				break;
			case 3:
				position = positionC.position;
				containerC = gameObject.GetComponent<ObjectiveContainerScript>();
				break;
			}
			gameObject.transform.position = position;
			StartCoroutine(DelayShow(delayShow, gameObject));
		}
		else
		{
			Debug.Log(" Objective panel script objectiveContainer is NULL! Go link it");
		}
	}

	private IEnumerator DelayShow(float time, GameObject container)
	{
		if (time > 0f)
		{
			container.SetActive(value: false);
			yield return new WaitForSeconds(time);
			container.SetActive(value: true);
		}
		yield return new WaitForSeconds(0.01f);
	}

	public void ShiftContainers(int iContainerRemoved)
	{
		collectedCount.Text = objectiveModel.numCollectedObjective + string.Empty;
		switch (iContainerRemoved)
		{
		case 1:
			if (containerB != null)
			{
				containerA = containerB;
				containerA.UpdateSpot(1);
			}
			else
			{
				containerA = null;
			}
			if (containerC != null)
			{
				containerB = containerC;
				containerB.UpdateSpot(2);
			}
			else
			{
				containerB = null;
			}
			break;
		case 2:
			if (containerC != null)
			{
				containerB = containerC;
				containerB.UpdateSpot(2);
			}
			else
			{
				containerB = null;
			}
			break;
		}
		if (objectiveModel.numCollectedObjective >= objectiveModel.totalNumObjective)
		{
			prestigeModeGO.gameObject.SetActive(value: true);
		}
		CreateContainerAt(objectiveModel.newestObjective, 3, 1f);
		StartCoroutine("ShiftContainersEnum");
	}

	private IEnumerator ShiftContainersEnum()
	{
		if (containerA != null)
		{
			GHTool.MoveTo(containerA.gameObject, positionA.localPosition, 0.6f);
		}
		if (containerB != null)
		{
			GHTool.MoveTo(containerB.gameObject, positionB.localPosition, 0.6f);
		}
		yield return new WaitForSeconds(0.6f);
		AllowCollection();
	}

	private void UpdateUnlockBar()
	{
		if (progressBarContainer.gameObject.activeInHierarchy)
		{
			int numCollectedObjective = ObjectiveModel.instance.numCollectedObjective;
			int totalNumObjective = ObjectiveModel.instance.totalNumObjective;
			if (numCollectedObjective <= 0)
			{
				progressBarLeftSprite.color = Vector4.zero;
				progressBarRightSpriteSprite.color = Vector4.zero;
				progressBarCenterSprite.color = Vector4.zero;
			}
			else if (numCollectedObjective >= totalNumObjective)
			{
				progressBarLeftSprite.color = Color.white;
				progressBarRightSpriteSprite.color = Color.white;
				progressBarCenterSprite.color = Color.white;
				progressBarCenterSprite.scale = new Vector3(1f * progressBarFullScale, 1.02f, 1f);
			}
			else
			{
				float num = (float)numCollectedObjective / (float)totalNumObjective;
				progressBarLeftSprite.color = Color.white;
				progressBarRightSpriteSprite.color = Vector4.zero;
				progressBarCenterSprite.color = Color.white;
				progressBarCenterSprite.scale = new Vector3(num * progressBarFullScale, 1.02f, 1f);
			}
		}
	}

	private void PrestigeButtonHandler(tk2dButton iButton)
	{
		objectiveModel.ResetObjectiveForPrestige();
		if (ObjectiveModel.instance.prestigeModeCount == 1)
		{
			GameModel.instance.GetStageInfo(StageID.Secret).BuyStage();
			GameModel.instance.GetStageInfo(StageID.Secret).UnlockStageWithSpeedUp();
			HUD.instance.mainMenu.LoadStageTab();
			PlayScene.instance.SelectStage(StageID.Secret);
		}
		GameObject gameObject = UnityEngine.Object.Instantiate(prestigeFireWorks);
		gameObject.transform.position = Vector3.back;
		string text = Localization.GetLocalizedString(218);
		if (GameModel.instance.objectiveModel.prestigeModeCount == 1)
		{
			text = text + " " + Localization.GetLocalizedString(219);
		}
		text = GHTool.ReplaceStringInString(text, "[number]", string.Empty + GameModel.instance.objectiveModel.prestigeModeCount);
		HUD.instance.panelModel.CreateAlertPanel(Localization.GetLocalizedString(216), text);
		CloseButtonHandler(null);
	}

	private void SetUpPrestigeIcons()
	{
		for (int i = 0; i < ObjectiveModel.instance.prestigeModeCount; i++)
		{
			GameObject gameObject = UnityEngine.Object.Instantiate(prestigeIconPrefab);
			gameObject.transform.parent = base.transform;
			Vector3 position = prestigeSpot.position;
			position.x -= prestigeIconDistance * (float)i;
			gameObject.transform.position = position;
		}
	}

	public void DenyCollection()
	{
		canCollect = false;
	}

	private void AllowCollection()
	{
		canCollect = true;
		UpdateUnlockBar();
	}

	public bool CanCollect()
	{
		return canCollect;
	}

	private void CloseButtonHandler(tk2dButton iButton)
	{
		SoundManager.instance.PlaySound(SoundEnum.soundButtonClick);
		UnityEngine.Object.Destroy(base.gameObject);
	}

	private void OnDestroy()
	{
		darkScreenButton.ButtonPressedEvent -= CloseButtonHandler;
		closeButton.ButtonPressedEvent -= CloseButtonHandler;
		GameModel.changedLanguageDelegate = (GameModel.ChangedLanguageDelegate)Delegate.Remove(GameModel.changedLanguageDelegate, new GameModel.ChangedLanguageDelegate(UpdateLanguage));
	}

	private void UpdateLanguage(Language iLanguage)
	{
		title.Text = string.Empty;
		collectedLabel.Text = string.Empty;
		unlockSecretStageText.Text = string.Empty;
		prestigeButtonText.Text = string.Empty;
		prestigeText1.Text = string.Empty;
		prestigeText2.Text = string.Empty;
		FontModel fontModel = GameModel.instance.fontModel;
		fontModel.SetDefaultMyraidFont(title);
		fontModel.SetDefaultMyraidFont(collectedLabel);
		fontModel.SetObjectiveSecretStageFont(unlockSecretStageText);
		fontModel.SetDefaultMyraidFont(prestigeButtonText);
		fontModel.SetDefaultMyraidFont(prestigeText1);
		fontModel.SetDefaultMyraidFont(prestigeText2);
		title.Text = Localization.GetLocalizedString(227);
		collectedLabel.Text = Localization.GetLocalizedString(228);
		unlockSecretStageText.Text = Localization.GetLocalizedString(229);
		prestigeText1.Text = Localization.GetLocalizedString(124) + "! " + Localization.GetLocalizedString(215);
		if (GameModel.instance.objectiveModel.prestigeModeCount < 1)
		{
			prestigeText2.Text = Localization.GetLocalizedString(217);
		}
		else
		{
			prestigeText2.Text = string.Empty;
		}
		prestigeButtonText.Text = Localization.GetLocalizedString(216);
		RefreshLocalizationComingSoonText();
	}
}
