using System;
using UnityEngine;

public class MeteorWeaponManager : WeaponManager
{
	public float[] multiMeteorChance = new float[2] { 0.15f, 0.3f };

	public float smallMeteorGap = 0.55f;

	public float smallMeteorAngle = 65f;

	public float smallMeteorScale = 0.8f;

	protected override WeaponScript CreateWeapon(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float iLaunchForce, TouchType iTouchType)
	{
		int num = GetWeaponLevel();
		GameObject gameObject = UnityEngine.Object.Instantiate(weaponPrefab);
		WeaponScript component = gameObject.GetComponent<WeaponScript>();
		component.destroyWeaponDelegate = (WeaponScript.DestroyWeaponDelegate)Delegate.Combine(component.destroyWeaponDelegate, new WeaponScript.DestroyWeaponDelegate(DestroyWeaponHandler));
		Vector3 position = PlayScene.instance.mainCamera.transform.position;
		Vector3 vector = iEndedPos - iBeganPos;
		Vector3 vector2;
		bool flag;
		if (vector.sqrMagnitude > 0.001f)
		{
			vector2 = iBeganPos + vector * UnityEngine.Random.value;
			flag = vector.x < 0f;
		}
		else
		{
			vector2 = iEndedPos;
			flag = position.x > vector2.x;
		}
		float num2 = ((!flag) ? (-1f) : 1f);
		Vector3 vector3 = new Vector3(position.x + UnityEngine.Random.Range(0.75f, 2f) * num2, position.y + 1.5f, 0f);
		component.InitWeaponScript(vector3, num);
		if (isCustomizable)
		{
			component.InitializeCustomization(currentSkin);
		}
		Vector3 vector4 = vector2 - vector3;
		LaunchWeapon(component, vector4, launchForce, tapToAutoAim);
		if (UnityEngine.Random.value < multiMeteorChance[num])
		{
			Vector3 vector5 = (vector4 * -1f).normalized * smallMeteorGap;
			for (int i = -1; i <= 1; i += 2)
			{
				for (int j = 1; j <= 2 && j <= num + 1; j++)
				{
					GameObject gameObject2 = UnityEngine.Object.Instantiate(weaponPrefab);
					MeteorWeaponScript component2 = gameObject2.GetComponent<MeteorWeaponScript>();
					component2.destroyWeaponDelegate = (WeaponScript.DestroyWeaponDelegate)Delegate.Combine(component2.destroyWeaponDelegate, new WeaponScript.DestroyWeaponDelegate(DestroyWeaponHandler));
					component2.InitWeaponScript(vector3 + Quaternion.Euler(0f, 0f, smallMeteorAngle * (float)i) * vector5 * j, num);
					if (isCustomizable)
					{
						component2.InitializeCustomization(currentSkin);
					}
					component2.SetScale(smallMeteorScale);
					LaunchWeapon(component2, vector4, launchForce, tapToAutoAim);
				}
			}
		}
		return component;
	}
}
