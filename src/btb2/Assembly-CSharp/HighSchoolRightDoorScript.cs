using UnityEngine;

public class HighSchoolRightDoorScript : StageObjectScript
{
	public HighSchoolVPScript theVP;

	public AudioClip soundDoorOpen;

	public AudioClip soundDoorClose;

	public string openDoorImageName;

	public string closedDoorImageName;

	public Transform doorOpenColTran;

	protected Vector3 doorCloseColPos;

	protected Vector3 doorClosePos;

	protected bool doorOpen;

	private bool changeFromSave;

	public bool isDoorOpen()
	{
		return doorOpen;
	}

	protected override void Start()
	{
		base.Start();
		doorClosePos = base.transform.localPosition;
		if ((bool)GetComponent<BoxCollider>())
		{
			doorCloseColPos = GetComponent<BoxCollider>().center;
		}
		if (GameModel.instance.GetStageSavedVar(StageID.HighSchool, StageSavedVar.PlaygroundSeasawPartCollect) == 1)
		{
			canClick = true;
		}
		else if (GameModel.instance.GetStageSavedVar(StageID.HighSchool, StageSavedVar.PlaygroundSeasawPartCollect) == 2)
		{
			canClick = true;
			changeFromSave = true;
			OpenDoor();
			changeFromSave = false;
		}
	}

	protected override void ClickAction(Vector3 iBeganPos, Vector3 iCurrentPos)
	{
		base.ClickAction(iBeganPos, iCurrentPos);
		if (doorOpen)
		{
			if (theVP != null)
			{
				theVP.resetTheVP();
			}
			CloseDoor();
		}
		else
		{
			OpenDoor();
		}
	}

	public void OpenDoor()
	{
		doorOpen = true;
		if (!changeFromSave)
		{
			GHTool.PlaySound(soundDoorOpen, base.transform.position);
		}
		GHTool.SwitchImageTo(base.gameObject, openDoorImageName);
		Vector3 localPosition = theTransform.localPosition;
		localPosition.z = 0.7f;
		theTransform.localPosition = localPosition;
		if ((bool)GetComponent<BoxCollider>() && doorOpenColTran != null)
		{
			GetComponent<BoxCollider>().center = doorOpenColTran.localPosition;
		}
		canClick = true;
		GameModel.instance.SetStageSavedVar(StageID.HighSchool, StageSavedVar.PlaygroundSeasawPartCollect, 2);
		if (GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective4).objectiveState == ObjectiveState.Showing)
		{
			if (GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective9).objectiveState == ObjectiveState.Locked)
			{
				GameModel.instance.UnlockObjective(ObjectiveID.Objective9);
			}
			GameModel.instance.CompleteObjective(ObjectiveID.Objective4);
		}
	}

	public void CloseDoor()
	{
		doorOpen = false;
		GHTool.PlaySound(soundDoorClose, base.transform.position);
		GHTool.SwitchImageTo(base.gameObject, closedDoorImageName);
		theTransform.localPosition = doorClosePos;
		if ((bool)GetComponent<BoxCollider>())
		{
			GetComponent<BoxCollider>().center = doorCloseColPos;
		}
		GameModel.instance.SetStageSavedVar(StageID.HighSchool, StageSavedVar.PlaygroundSeasawPartCollect, 1);
	}
}
