using UnityEngine;

public class SlingshotWeaponManager : BowAndArrowWeaponManager
{
	private float flipScale = 1f;

	protected override void RotateBow(Vector3 aimVector)
	{
		base.RotateBow(aimVector);
		flipScale = ((aimVector.x > 0f) ? 1 : (-1));
		Vector3 localScale = theTransform.localScale;
		theTransform.localScale = new Vector3(flipScale * Mathf.Abs(localScale.x), localScale.y, localScale.z);
	}

	protected override WeaponScript CreateWeapon(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float iLaunchForce, TouchType iTouchType)
	{
		WeaponScript weaponScript = base.CreateWeapon(iTouchedGO, iBeganPos, iEndedPos, iLaunchForce, iTouchType);
		Vector3 localScale = weaponScript.transform.localScale;
		weaponScript.transform.localScale = new Vector3(flipScale * Mathf.Abs(localScale.x), localScale.y, localScale.z);
		return weaponScript;
	}

	protected override void LoadBow()
	{
		base.LoadBow();
		slowNextArrow = false;
	}
}
