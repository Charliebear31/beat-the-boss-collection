using UnityEngine;

public class AnnoyingWifeDraggerScript : GHDraggableObject
{
	public GameObject MainWifeObject;

	public override void touchBegan(Vector3 iPosition)
	{
		base.touchBegan(iPosition);
		MainWifeObject.GetComponent<AnnoyingWifeWeaponScript>().ResetAnnoyingWife();
	}
}
