using UnityEngine;

public class HighSchoolCanLidScript : StageObjectScript
{
	protected override void ClickAction(Vector3 iBeganPos, Vector3 iCurrentPos)
	{
		base.ClickAction(iBeganPos, iCurrentPos);
		if (base.transform.parent.gameObject.GetComponent<HighSchoolCanScript>() != null)
		{
			base.transform.parent.gameObject.GetComponent<HighSchoolCanScript>().clickCan();
		}
	}
}
