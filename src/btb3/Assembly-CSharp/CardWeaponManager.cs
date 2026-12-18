using UnityEngine;

public class CardWeaponManager : FPSWeaponManager
{
	public float cardAngle = 60f;

	public override void WeaponManagerAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		base.WeaponManagerAction(iTouchedGO, iBeganPos, iEndedPos, iTouchType);
		float sqrMagnitude = (iEndedPos - iBeganPos).sqrMagnitude;
		sqrMagnitude /= 30f;
		iEndedPos -= maincamera.transform.position;
		Vector3 forward = iEndedPos - base.transform.position;
		Quaternion quaternion = Quaternion.LookRotation(forward, new Vector3(0f, 0f, -1f));
		quaternion.x = 0f;
		quaternion.y = 0f;
		quaternion *= Quaternion.Euler(cardAngle, 0f, 0f);
		quaternion.y = 0f;
		GHTool.RotateTo(base.gameObject, quaternion.eulerAngles, rotateToSpeed);
	}

	protected override void LaunchWeapon(WeaponScript iWeaponScript, Vector3 iLaunchVector, float iLaunchForce, bool iTapToAutoAim)
	{
		Vector3 zero = Vector3.zero;
		float sqrMagnitude = iLaunchVector.sqrMagnitude;
		sqrMagnitude /= 30f;
		zero = iLaunchVector - theTransform.position;
		zero.z = 0f;
		iWeaponScript.GetComponent<Rigidbody>().AddForce(zero.normalized * iLaunchForce, ForceMode.Acceleration);
		Quaternion rotation = Quaternion.LookRotation(zero, new Vector3(0f, 0f, -1f));
		rotation *= Quaternion.Euler(30f, 90f, 0f);
		iWeaponScript.transform.rotation = rotation;
		GameObject gameObject = PlayScene.instance.PickGameObject(PlayScene.instance.mainCamera.WorldToScreenPoint(iLaunchVector));
		if (!(gameObject != null) || GameModel.isTestMode)
		{
		}
		if (iWeaponScript.gameObject.GetComponent<FPSWeaponScript>() != null)
		{
			iWeaponScript.gameObject.GetComponent<FPSWeaponScript>().AttackOnObject(gameObject);
		}
		if (muzzleTransform != null && fpscamera != null)
		{
			iWeaponScript.transform.position = PlayScene.instance.mainCamera.ScreenToWorldPoint(fpscamera.WorldToScreenPoint(muzzleTransform.position));
		}
	}
}
