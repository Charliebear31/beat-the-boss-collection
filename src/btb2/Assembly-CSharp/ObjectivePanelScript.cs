using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ObjectivePanelScript : MonoBehaviour
{
	public delegate void NewEventInObjectivePanelDelegate(ObjectiveID iObjectiveID);

	public delegate void ClosedObjectivePanelDelegate();

	private const int MAX_SLOT = 3;

	public UIScrollList scrollList;

	public GameObject prefabObjectiveItem;

	public tk2dButton closeButton;

	public tk2dButton darkScreenButton;

	public SpriteText panelTitle;

	public GameObject fakeButton;

	public SpriteText playerCompletedCount;

	public SpriteText totalCount;

	public GameObject frameBottom;

	public GameObject frameLeft;

	public GameObject frameRight;

	public GameObject frameCenter;

	private Vector3 FRAME_BOTTOM_POS = new Vector3(0f, -0.96f, 0f);

	private Vector3 FRAME_LEFT_SCALE = new Vector3(1f, 1f, 1f);

	private Vector3 FRAME_RIGHT_SCALE = new Vector3(1f, 1f, 1f);

	private Vector3 FRAME_CENTER_SCALE = new Vector3(110f, 1f, 1f);

	private Vector3 FAKE_BUTTON_POS = new Vector3(0f, 0f, 0.152f);

	private Vector3 FAKE_BUTTON_SCALE = new Vector3(1f, 1f, 1f);

	private Vector3 SCROLL_LIST_POS = new Vector3(0f, -0.1f, -0.05f);

	private Vector3 SCROLL_LIST_SCALE = new Vector2(2.65f, 1.6f);

	private Dictionary<ObjectiveID, ObjectiveMenuItemScript> objectiveMenuItem = new Dictionary<ObjectiveID, ObjectiveMenuItemScript>();

	private int filledSlotCount;

	private Vector3 OBJECTIVE_PANEL_OUT_POS = GHConst.POS_OFF_SCREEN;

	private bool hasBeenLoaded;

	public static NewEventInObjectivePanelDelegate newEventInObjectivePanelDelegate;

	public static ClosedObjectivePanelDelegate closedObjectivePanelDelegate;

	private void Start()
	{
		if (GameModel.screenRatioHUD == ScreenRatioHUD.iPad)
		{
			FRAME_BOTTOM_POS = new Vector3(0f, -1.617f, 0f);
			FRAME_LEFT_SCALE = new Vector3(1f, 1.427f, 1f);
			FRAME_RIGHT_SCALE = new Vector3(1f, 1.427f, 1f);
			FRAME_CENTER_SCALE = new Vector3(110f, 1.4f, 1f);
			FAKE_BUTTON_POS = new Vector3(0f, -0.3f, 0.152f);
			FAKE_BUTTON_SCALE = new Vector3(1f, 1.4f, 1f);
		}
		frameBottom.transform.localPosition = FRAME_BOTTOM_POS;
		frameLeft.transform.localScale = FRAME_LEFT_SCALE;
		frameRight.transform.localScale = FRAME_RIGHT_SCALE;
		frameCenter.transform.localScale = FRAME_CENTER_SCALE;
		fakeButton.transform.localPosition = FAKE_BUTTON_POS;
		fakeButton.transform.localScale = FAKE_BUTTON_SCALE;
		ObjectiveInfo.completeObjectiveDelegate = (ObjectiveInfo.CompleteObjectiveDelegate)Delegate.Combine(ObjectiveInfo.completeObjectiveDelegate, new ObjectiveInfo.CompleteObjectiveDelegate(CompleteObjectiveHandler));
		ObjectiveInfo.collectRewardNowDelegate = (ObjectiveInfo.CollectRewardNowDelegate)Delegate.Combine(ObjectiveInfo.collectRewardNowDelegate, new ObjectiveInfo.CollectRewardNowDelegate(CollectRewardNowHandler));
		closeButton.ButtonPressedEvent += CloseButtonHandler;
		darkScreenButton.ButtonPressedEvent += CloseButtonHandler;
		GameModel.autoShowObjectiveDelegate = (GameModel.AutoShowObjectiveDelegate)Delegate.Combine(GameModel.autoShowObjectiveDelegate, new GameModel.AutoShowObjectiveDelegate(AutoShowObjectiveHandler));
		GameModel.changedLanguageDelegate = (GameModel.ChangedLanguageDelegate)Delegate.Combine(GameModel.changedLanguageDelegate, new GameModel.ChangedLanguageDelegate(ChangedLanguageDelegateHandler));
		LoadObjectivePanel();
		UpdateObjectivesCompletedAndCollectedCount();
		totalCount.Text = GHConst.OBJECTIVE_ID_COUNT - 1 + string.Empty;
	}

	private void LoadObjectivePanel()
	{
		GameModel instance = GameModel.instance;
		ObjectiveID[] allObjectiveIDs = instance.allObjectiveIDs;
		for (int i = 0; i < allObjectiveIDs.Length; i++)
		{
			if (allObjectiveIDs[i] == ObjectiveID.None)
			{
				continue;
			}
			ObjectiveInfo objectiveInfo = instance.GetObjectiveInfo(allObjectiveIDs[i]);
			if (objectiveInfo != null)
			{
				if (objectiveInfo.objectiveState == ObjectiveState.Showing)
				{
					AddShowingObjectiveToScrollList(allObjectiveIDs[i]);
				}
				if (objectiveInfo.objectiveState == ObjectiveState.Completed)
				{
					AddCompletedObjectiveToScrollList(allObjectiveIDs[i]);
				}
			}
		}
		int num = 0;
		ObjectiveID objectiveID = ObjectiveID.None;
		while (filledSlotCount < 3 && num <= GHConst.OBJECTIVE_ID_COUNT)
		{
			objectiveID = instance.GetNextUnlockedObjective();
			if (objectiveID == ObjectiveID.None)
			{
				Debug.Log("Objective slot is not full and NO MORE next unlocked objectives");
			}
			else
			{
				AddShowingObjectiveToScrollList(objectiveID);
			}
			num++;
		}
		hasBeenLoaded = true;
	}

	private GameObject AddShowingObjectiveToScrollList(ObjectiveID iObjectiveID)
	{
		GameObject gameObject = UnityEngine.Object.Instantiate(prefabObjectiveItem) as GameObject;
		ObjectiveMenuItemScript component = gameObject.GetComponent<ObjectiveMenuItemScript>();
		component.InitScript(iObjectiveID);
		scrollList.AddItem(gameObject);
		if (hasBeenLoaded)
		{
			component.UpdateLanguage();
		}
		objectiveMenuItem[iObjectiveID] = component;
		GameModel.instance.ShowObjective(iObjectiveID);
		filledSlotCount++;
		return gameObject;
	}

	private GameObject AddCompletedObjectiveToScrollList(ObjectiveID iObjectiveID)
	{
		GameObject gameObject = UnityEngine.Object.Instantiate(prefabObjectiveItem) as GameObject;
		UIListItemContainer component = gameObject.GetComponent<UIListItemContainer>();
		ObjectiveMenuItemScript component2 = gameObject.GetComponent<ObjectiveMenuItemScript>();
		component2.InitScript(iObjectiveID);
		scrollList.InsertItem(component, 0);
		objectiveMenuItem[iObjectiveID] = component2;
		filledSlotCount++;
		MonoBehaviour.print("filledSlotCount " + filledSlotCount);
		return gameObject;
	}

	private void UpdateObjectivesCompletedAndCollectedCount()
	{
		playerCompletedCount.Text = GameModel.instance.GetObjectiveCollectedCount() + GameModel.instance.GetObjectiveCompletedCount() + string.Empty;
	}

	private void DarkScreenButtonHandler(tk2dButton iButton)
	{
		base.gameObject.transform.position = OBJECTIVE_PANEL_OUT_POS;
		if (closedObjectivePanelDelegate != null)
		{
			closedObjectivePanelDelegate();
		}
	}

	private void CloseButtonHandler(tk2dButton iButton)
	{
		GHTool.PlaySound(Sound.soundButtonClick);
		base.gameObject.transform.position = OBJECTIVE_PANEL_OUT_POS;
		if (closedObjectivePanelDelegate != null)
		{
			closedObjectivePanelDelegate();
		}
	}

	private void CompleteObjectiveHandler(ObjectiveID iObjectiveID)
	{
		if (!objectiveMenuItem.ContainsKey(iObjectiveID))
		{
			Debug.LogWarning("GH: ObjectiveHandler: given ObjectiveID got completed but it is NOT Showing in Objective Panel!");
			return;
		}
		objectiveMenuItem[iObjectiveID].ShowCollectNowButton();
		UpdateObjectivesCompletedAndCollectedCount();
	}

	private void CollectRewardNowHandler(ObjectiveID iObjectiveID)
	{
		GHTool.PlaySound(Sound.soundImpact16);
		StartCoroutine(RemoveAndInsertNewObjectiveEnum(iObjectiveID));
	}

	private void AutoShowObjectiveHandler(ObjectiveID iObjectiveID)
	{
		MonoBehaviour.print("AUTO SHOW " + iObjectiveID);
		if (GameModel.instance.GetObjectiveInfo(iObjectiveID).objectiveState == ObjectiveState.Unlocked)
		{
			GameModel.instance.ShowObjective(iObjectiveID);
			AddShowingObjectiveToScrollList(iObjectiveID);
		}
	}

	private IEnumerator RemoveAndInsertNewObjectiveEnum(ObjectiveID iObjectiveID)
	{
		yield return new WaitForSeconds(0.4f);
		UIListItemContainer objectiveContainer2 = objectiveMenuItem[iObjectiveID].gameObject.GetComponent<UIListItemContainer>();
		scrollList.RemoveItem(objectiveContainer2, destroy: true, doEasing: true);
		filledSlotCount--;
		MonoBehaviour.print("filledSlotCount " + filledSlotCount);
		yield return new WaitForSeconds(0.6f);
		if (filledSlotCount < 3)
		{
			ObjectiveID nextObjectiveID = GameModel.instance.GetNextUnlockedObjective();
			GameObject objectiveItemGO = AddShowingObjectiveToScrollList(nextObjectiveID);
			if (newEventInObjectivePanelDelegate != null)
			{
				newEventInObjectivePanelDelegate(nextObjectiveID);
			}
			objectiveContainer2 = objectiveItemGO.GetComponent<UIListItemContainer>();
			scrollList.ScrollToItem(objectiveContainer2, 0.5f);
			GHTool.PlaySound(Sound.soundBlop);
		}
		else
		{
			MonoBehaviour.print("GH: Objective slots are full");
		}
	}

	private void ChangedLanguageDelegateHandler(Language iLanguage)
	{
		UpdateLanguage();
	}

	private void UpdateLanguage()
	{
		panelTitle.Text = string.Empty;
		FontModel fontModel = GameModel.instance.fontModel;
		fontModel.SetObjectivePanelTitleFont(panelTitle);
		panelTitle.Text = Localization.GetLocalizedString(100);
		foreach (ObjectiveMenuItemScript value in objectiveMenuItem.Values)
		{
			ObjectiveInfo objectiveInfo = GameModel.instance.GetObjectiveInfo(value.objectiveID);
			if (objectiveInfo != null && (objectiveInfo.objectiveState == ObjectiveState.Completed || objectiveInfo.objectiveState == ObjectiveState.Showing))
			{
				value.UpdateLanguage();
			}
		}
	}
}
