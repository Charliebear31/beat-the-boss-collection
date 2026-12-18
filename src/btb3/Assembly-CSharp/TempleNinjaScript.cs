using UnityEngine;

public class TempleNinjaScript : StageObjectScript
{
	public StageTempleScript templeStage;

	protected override void ClickAction(Vector3 iBeganPos, Vector3 iCurrentPos)
	{
		base.ClickAction(iBeganPos, iCurrentPos);
		templeStage.NinjaClicked();
	}
}
