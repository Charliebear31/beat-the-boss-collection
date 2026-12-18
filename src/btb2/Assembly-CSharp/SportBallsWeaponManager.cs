using System;
using UnityEngine;

public class SportBallsWeaponManager : FPSWeaponManager
{
	public GameObject[] sportBalls;

	public float forceMulti = 10f;

	public float torqueMulti = 10f;

	public float shotCoolDown = 0.5f;

	protected Vector3 offScreenPos;

	protected override void Start()
	{
		offScreenPos = GetInitialPosition();
		offScreenPos.y -= 0.5f;
		base.transform.position = offScreenPos;
		base.Start();
	}

	protected override WeaponScript CreateWeapon(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float iLaunchForce, TouchType iTouchType)
	{
		WeaponScript weaponScript = null;
		int num = GetWeaponLevel();
		bool flag = false;
		if (currentWeaponCount < maximumCount[num] || !maxCountPreventsCreation)
		{
			flag = true;
		}
		if (flag && iTouchedGO != null && iTouchType == TouchType.OnMoved)
		{
			flag = false;
		}
		if (flag && currentWeaponCount >= maximumCount[num] && !maxCountPreventsCreation && weaponPrefab.GetComponent<WeaponScript>() != null)
		{
			WeaponManagerHandler.RemoveWeaponGO(weaponID, weaponPrefab.GetComponent<WeaponScript>().destroyTime);
		}
		if (flag)
		{
			int num2 = UnityEngine.Random.Range(0, sportBalls.Length);
			GameObject gameObject = WeaponManagerHandler.InstantiateWeapon(sportBalls[num2]);
			if (gameObject != null)
			{
				gameObject.transform.rigidbody.SetMaxAngularVelocity(10f);
				weaponScript = gameObject.GetComponent<WeaponScript>();
				WeaponScript weaponScript2 = weaponScript;
				weaponScript2.destroyWeaponDelegate = (WeaponScript.DestroyWeaponDelegate)Delegate.Combine(weaponScript2.destroyWeaponDelegate, new WeaponScript.DestroyWeaponDelegate(DestroyWeaponHandler));
				currentWeaponCount++;
				Vector3 position = muzzleTransform.position;
				weaponScript.InitWeaponScript(iTouchedGO, position, (WeaponLevel)GetWeaponLevel());
				LaunchWeapon(weaponScript, iEndedPos, iLaunchForce, tapToAutoAim);
			}
		}
		return weaponScript;
	}

	protected override void LaunchWeapon(WeaponScript iWeaponScript, Vector3 iLaunchVector, float iLaunchForce, bool iTapToAutoAim)
	{
		Vector3 iPosition = iLaunchVector;
		iPosition.z = -0.54f;
		GHTool.MoveTo(iWeaponScript.gameObject, iPosition, 0.25f);
		Vector3 vector = new Vector3(UnityEngine.Random.value * 2f - 1f, UnityEngine.Random.value * 2f - 1f, UnityEngine.Random.value * 2f - 1f);
		iWeaponScript.rigidbody.AddTorque(vector * torqueMulti);
		base.transform.position = offScreenPos;
	}

	public override void WeaponManagerAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		base.WeaponManagerAction(iTouchedGO, iBeganPos, iEndedPos, iTouchType);
	}
}
