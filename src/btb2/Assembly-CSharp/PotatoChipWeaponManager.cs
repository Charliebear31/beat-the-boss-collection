using System;
using UnityEngine;

public class PotatoChipWeaponManager : WeaponManager
{
	private static GameObject ChipsBag;

	public GameObject chipsBagPrefab;

	protected override void Start()
	{
		base.Start();
		if (ChipsBag == null && chipsBagPrefab != null)
		{
			GameObject gameObject = (ChipsBag = WeaponManagerHandler.InstantiateWeapon(chipsBagPrefab));
			if (gameObject != null)
			{
				gameObject.transform.parent = base.transform;
				WeaponScript component = gameObject.GetComponent<WeaponScript>();
				component.destroyWeaponDelegate = (WeaponScript.DestroyWeaponDelegate)Delegate.Combine(component.destroyWeaponDelegate, new WeaponScript.DestroyWeaponDelegate(DestroyWeaponHandler));
				currentWeaponCount++;
				Vector3 zero = Vector3.zero;
				zero.z = -0.54f;
				zero.x = 1000f;
				zero.y = 1000f;
				ChipsBag.transform.position = zero;
			}
		}
	}

	protected WeaponScript CreateChipBag(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float iLaunchForce, TouchType iTouchType)
	{
		if (chipsBagPrefab == null)
		{
			return null;
		}
		WeaponScript weaponScript = null;
		bool flag = false;
		if (ChipsBag == null)
		{
			flag = true;
		}
		if (flag)
		{
			GameObject gameObject = (ChipsBag = WeaponManagerHandler.InstantiateWeapon(chipsBagPrefab));
			if (gameObject != null)
			{
				gameObject.transform.parent = base.transform;
				weaponScript = gameObject.GetComponent<WeaponScript>();
				WeaponScript weaponScript2 = weaponScript;
				weaponScript2.destroyWeaponDelegate = (WeaponScript.DestroyWeaponDelegate)Delegate.Combine(weaponScript2.destroyWeaponDelegate, new WeaponScript.DestroyWeaponDelegate(DestroyWeaponHandler));
				currentWeaponCount++;
				weaponScript.InitWeaponScript(iTouchedGO, iEndedPos, (WeaponLevel)GetWeaponLevel());
			}
		}
		return weaponScript;
	}

	public override void WeaponManagerAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		float sqrMagnitude = (iEndedPos - iBeganPos).sqrMagnitude;
		if (iTouchType == TouchType.OnBegan)
		{
			base.gameObject.GetComponent<AudioRepeatScript>().StartLoop();
			initialAutoFireTimer = coolDownInitialAutoFire;
			isAutoFiring = false;
			swipeTimer = 1f;
			if (ChipsBag != null)
			{
				Vector3 position = iBeganPos;
				position.z = -0.54f;
				ChipsBag.transform.position = position;
			}
		}
		else if (!(coolDownTimer > 0f))
		{
			bool flag = false;
			switch (iTouchType)
			{
			case TouchType.OnMoved:
				if (initialAutoFireTimer < 0f && canAutoFire)
				{
					flag = true;
					isAutoFiring = true;
					coolDownTimer = coolDownAutoFire[GetWeaponLevel()];
				}
				break;
			case TouchType.OnEnded:
				if (ChipsBag != null)
				{
					Vector3 position2 = iEndedPos;
					position2.z = -0.54f;
					position2.x = 1000f;
					position2.y = 1000f;
					ChipsBag.transform.position = position2;
				}
				if (swipeTimer > 0f)
				{
					if (sqrMagnitude > 400f)
					{
						flag = true;
						coolDownTimer = coolDownClick[GetWeaponLevel()];
					}
					else if (coolDownTimer <= 0f && !isAutoFiring)
					{
						flag = true;
						coolDownTimer = coolDownClick[GetWeaponLevel()];
					}
				}
				break;
			}
			if (flag)
			{
				float num = sqrMagnitude / Mathf.Pow(1f - swipeTimer, 2f);
				num /= 30f;
				float iLaunchForce = launchForce;
				if (tapToAutoAim)
				{
					iLaunchForce = launchForce;
				}
				else if (num < 0.1f)
				{
					iLaunchForce = launchForce * 0.1f;
				}
				else if (num < 1f)
				{
					iLaunchForce = launchForce * num;
				}
				if (ChipsBag == null)
				{
					CreateChipBag(iTouchedGO, iBeganPos, iEndedPos, iLaunchForce, iTouchType);
				}
				WeaponScript weaponScript = CreateWeapon(iTouchedGO, iEndedPos, iEndedPos, 0f, iTouchType);
				if (weaponScript != null)
				{
					weaponScript.transform.position += new Vector3(-0.45f, -0.4f, 0f);
				}
			}
		}
		if (ChipsBag != null)
		{
			Vector3 position3 = iEndedPos;
			position3.z = -0.54f;
			ChipsBag.transform.position = position3;
		}
		if (iTouchType == TouchType.OnEnded && ChipsBag != null)
		{
			Vector3 position4 = iEndedPos;
			position4.z = -0.54f;
			position4.x = 1000f;
			position4.y = 1000f;
			ChipsBag.transform.position = position4;
			base.gameObject.GetComponent<AudioRepeatScript>().StopLoop();
		}
	}
}
