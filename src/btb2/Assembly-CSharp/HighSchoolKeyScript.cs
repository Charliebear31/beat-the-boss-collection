using UnityEngine;

public class HighSchoolKeyScript : StageObjectScript
{
	public GameObject rightDoorPrefab;

	protected bool keyUsed;

	protected override void Start()
	{
		base.Start();
		base.gameObject.active = false;
		base.gameObject.collider.enabled = false;
		if (GameModel.instance.GetStageSavedVar(StageID.HighSchool, StageSavedVar.PlaygroundSeasawPartCollect) != 0)
		{
			keyUsed = true;
		}
		else
		{
			keyUsed = false;
		}
	}

	public void Hide()
	{
		base.gameObject.active = false;
	}

	public void Show()
	{
		if (!keyUsed)
		{
			base.gameObject.active = true;
		}
	}

	protected override void ApplyStageObjectAction(GameObject iTouchedStageObject)
	{
		if (iTouchedStageObject != null)
		{
			base.ApplyStageObjectAction(iTouchedStageObject);
			if (iTouchedStageObject == rightDoorPrefab)
			{
				rightDoorPrefab.GetComponent<HighSchoolRightDoorScript>().OpenDoor();
				keyUsed = true;
				base.gameObject.collider.enabled = false;
				Hide();
			}
		}
	}
}
