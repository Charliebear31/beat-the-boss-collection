using UnityEngine;

public class StickersWeaponManager : WeaponManager
{
	public float rotationAngleRange = 30f;

	public override void WeaponManagerAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		if (iTouchType == TouchType.OnBegan && coolDownTimer <= 0f)
		{
			coolDownTimer = coolDownClick[GetWeaponLevel()];
			CreateWeapon(iTouchedGO, iBeganPos, iEndedPos, launchForce, iTouchType);
		}
	}

	protected override void LaunchWeapon(WeaponScript iWeaponScript, Vector3 iLaunchVector, float iLaunchForce, bool iTapToAutoAim)
	{
		Vector3 zero = Vector3.zero;
		float z = Random.Range(0f - rotationAngleRange, rotationAngleRange);
		zero.z = z;
		iWeaponScript.transform.eulerAngles = zero;
	}
}
