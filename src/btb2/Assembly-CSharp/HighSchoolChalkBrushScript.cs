using UnityEngine;

public class HighSchoolChalkBrushScript : StageObjectScript
{
	protected override void Start()
	{
		base.Start();
		if (GameModel.instance.GetStageSavedVar(StageID.HighSchool, StageSavedVar.PlaygroundTestPylonFlicked) == 1)
		{
			base.gameObject.active = false;
		}
	}

	protected override void ClickAction(Vector3 iBeganPos, Vector3 iCurrentPos)
	{
		base.ClickAction(iBeganPos, iCurrentPos);
		base.gameObject.active = false;
		GameModel.instance.SetStageSavedVar(StageID.HighSchool, StageSavedVar.PlaygroundTestPylonFlicked, 1);
		MonoBehaviour.print("You Got The Chalk Brush");
	}
}
