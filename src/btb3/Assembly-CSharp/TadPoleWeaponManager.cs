using System;
using UnityEngine;

public class TadPoleWeaponManager : WeaponManager
{
	public float maxArcableDistance = 15f;

	public float arcAngle = 55f;

	public GameObject image;

	public Transform mouth;

	protected BossScript boss;

	protected override void Start()
	{
		base.Start();
		boss = PlayScene.instance.GetBoss();
	}

	public override void WeaponManagerAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		base.WeaponManagerAction(iTouchedGO, iBeganPos, iEndedPos, iTouchType);
		if (boss == null)
		{
			boss = PlayScene.instance.GetBoss();
		}
		switch (iTouchType)
		{
		case TouchType.OnBegan:
		case TouchType.OnMoved:
		{
			base.gameObject.gameObject.transform.position = iEndedPos;
			if (base.transform.position.x > boss.bodyTransform.position.x)
			{
				if (image.transform.localScale.y < 0f)
				{
					Vector3 localScale = image.transform.localScale;
					localScale.y *= -1f;
					image.transform.localScale = localScale;
				}
			}
			else if (image.transform.localScale.y > 0f)
			{
				Vector3 localScale2 = image.transform.localScale;
				localScale2.y *= -1f;
				image.transform.localScale = localScale2;
			}
			Quaternion b = Quaternion.LookRotation(boss.body.transform.position - base.gameObject.transform.position, new Vector3(0f, 0f, -1f));
			b.x = 0f;
			b.y = 0f;
			base.gameObject.transform.rotation = Quaternion.Slerp(base.gameObject.transform.rotation, b, Time.deltaTime * 8f);
			break;
		}
		case TouchType.OnEnded:
			base.gameObject.gameObject.transform.position = GHConst.POS_OFF_SCREEN;
			break;
		}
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
			Vector3 position2 = mouth.position;
			weaponScript.InitWeaponScript(position2, iWeaponLevel);
			if (isCustomizable)
			{
				weaponScript.InitializeCustomization(currentSkin);
			}
			LaunchWeapon(weaponScript, iEndedPos, iLaunchForce, tapToAutoAim);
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
				((TadPoleWeaponScript)iWeaponScript).setPunchType(TadPoleWeaponScript.PunchType.Up);
				break;
			case 1:
				vector = zero;
				((TadPoleWeaponScript)iWeaponScript).setPunchType(TadPoleWeaponScript.PunchType.Straight);
				break;
			case 2:
				vector = Quaternion.Euler(0f, 0f, arcAngle * -1f) * zero;
				((TadPoleWeaponScript)iWeaponScript).setPunchType(TadPoleWeaponScript.PunchType.Down);
				break;
			}
			((TadPoleWeaponScript)iWeaponScript).setAdjustmentDirection(zero, vector);
			iWeaponScript.GetComponent<Rigidbody>().AddForce(vector.normalized * iLaunchForce, ForceMode.Acceleration);
			Quaternion rotation = Quaternion.LookRotation(vector, new Vector3(0f, 0f, -1f));
			rotation.x = 0f;
			rotation.y = 0f;
			iWeaponScript.transform.rotation = rotation;
		}
	}
}
