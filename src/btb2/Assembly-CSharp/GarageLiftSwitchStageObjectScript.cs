using UnityEngine;

public class GarageLiftSwitchStageObjectScript : StageObjectScript
{
	protected bool switchOn;

	private GarageStageScript stageScript;

	protected override void Start()
	{
		base.Start();
		stageScript = PlayScene.instance.GetCurrentStage().GetComponent<GarageStageScript>();
	}

	protected override void ClickAction(Vector3 iBeganPos, Vector3 iCurrentPos)
	{
		if (!(stageScript == null) && !switchOn)
		{
			GetComponent<tk2dSprite>().color = new Color(1f, 1f, 1f, 1f);
			switchOn = true;
			stageScript.SwapNewCar();
		}
	}

	public void resetSwitch()
	{
		GetComponent<tk2dSprite>().color = new Color(0f, 0f, 0f, 0f);
		switchOn = false;
	}
}
