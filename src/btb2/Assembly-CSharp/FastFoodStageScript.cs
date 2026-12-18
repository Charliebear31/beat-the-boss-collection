using UnityEngine;

public class FastFoodStageScript : StageScript
{
	private Vector3 STAGE_POS = new Vector3(0f, -0.333f, 0f);

	protected override void Start()
	{
		base.Start();
		if (GameModel.screenRatio == ScreenRatio.iPad)
		{
			base.gameObject.transform.localPosition = STAGE_POS;
		}
	}
}
