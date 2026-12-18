using UnityEngine;

public class ArcadePinballButtonStageScript : StageObjectScript
{
	public GameObject flipper;

	protected override void ClickAction(Vector3 iBeganPos, Vector3 iCurrentPos)
	{
		base.ClickAction(iBeganPos, iCurrentPos);
		if (flipper != null && flipper.GetComponent<ArcadePinballStageObjectScript>() != null)
		{
			flipper.GetComponent<ArcadePinballStageObjectScript>().buttonClick(iBeganPos, iCurrentPos);
		}
	}
}
