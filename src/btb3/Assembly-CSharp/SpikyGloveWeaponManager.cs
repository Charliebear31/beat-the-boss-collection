using System;
using UnityEngine;

public class SpikyGloveWeaponManager : WeaponManager
{
	public float maxArcableDistance = 1.5f;

	public float arcAngle = 55f;

	protected BossScript boss;

	protected override void Start()
	{
		base.Start();
		boss = PlayScene.instance.GetBoss();
	}

	protected override WeaponScript CreateWeapon(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float iLaunchForce, TouchType iTouchType)
	{
		WeaponScript weaponScript = null;
		int iWeaponLevel = GetWeaponLevel();
		GameObject gameObject = null;
		gameObject = ((!registerWeapon) ? UnityEngine.Object.Instantiate(weaponPrefab) : WeaponManagerHandler.InstantiateWeapon(weaponPrefab));
		if (gameObject != null)
		{
			weaponScript = gameObject.GetComponent<WeaponScript>();
			WeaponScript weaponScript2 = weaponScript;
			weaponScript2.destroyWeaponDelegate = (WeaponScript.DestroyWeaponDelegate)Delegate.Combine(weaponScript2.destroyWeaponDelegate, new WeaponScript.DestroyWeaponDelegate(DestroyWeaponHandler));
			currentWeaponCount++;
			if (boss == null)
			{
				boss = PlayScene.instance.GetBoss();
			}
			if (boss == null)
			{
				return null;
			}
			Vector3 position = boss.head.transform.position;
			Vector3 iWeaponPosition = Vector3.MoveTowards(position, iEndedPos, maxArcableDistance);
			weaponScript.InitWeaponScript(iWeaponPosition, iWeaponLevel);
			if (isCustomizable)
			{
				weaponScript.InitializeCustomization(currentSkin);
			}
			LaunchWeapon(weaponScript, iEndedPos - iBeganPos, iLaunchForce, tapToAutoAim);
		}
		return weaponScript;
	}

	protected override void LaunchWeapon(WeaponScript iWeaponScript, Vector3 iLaunchVector, float iLaunchForce, bool iTapToAutoAim)
	{
		Vector3 zero = Vector3.zero;
		Vector3 vector = Vector3.zero;
		if (boss == null)
		{
			boss = PlayScene.instance.GetBoss();
		}
		if (!(boss == null))
		{
			Vector3 vector2 = (boss.head.transform.position - boss.body.transform.position) * UnityEngine.Random.value + boss.body.transform.position;
			Vector3 position = iWeaponScript.transform.position;
			zero = vector2 - position;
			switch (UnityEngine.Random.Range(0, 3))
			{
			case 0:
				vector = Quaternion.Euler(0f, 0f, arcAngle) * zero;
				((SpikyGloveWeaponScript)iWeaponScript).setPunchType(SpikyGloveWeaponScript.PunchType.Up);
				break;
			case 1:
				vector = zero;
				((SpikyGloveWeaponScript)iWeaponScript).setPunchType(SpikyGloveWeaponScript.PunchType.Straight);
				break;
			case 2:
				vector = Quaternion.Euler(0f, 0f, arcAngle * -1f) * zero;
				((SpikyGloveWeaponScript)iWeaponScript).setPunchType(SpikyGloveWeaponScript.PunchType.Down);
				break;
			}
			((SpikyGloveWeaponScript)iWeaponScript).setAdjustmentDirection(zero, vector);
			iWeaponScript.GetComponent<Rigidbody>().AddForce(vector.normalized * iLaunchForce, ForceMode.Acceleration);
			Quaternion rotation = Quaternion.LookRotation(vector, new Vector3(0f, 0f, -1f));
			rotation.x = 0f;
			rotation.y = 0f;
			iWeaponScript.transform.rotation = rotation;
		}
	}
}
