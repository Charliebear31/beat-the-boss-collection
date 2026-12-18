using UnityEngine;

public class BearTrapWeaponManagerScript : WeaponManager
{
	public override void WeaponManagerAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		float sqrMagnitude = (iEndedPos - iBeganPos).sqrMagnitude;
		if (iTouchType == TouchType.OnBegan)
		{
			initialAutoFireTimer = coolDownInitialAutoFire;
			isAutoFiring = false;
			swipeTimer = 1f;
		}
		else
		{
			if (coolDownTimer > 0f)
			{
				return;
			}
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
				CreateWeapon(iTouchedGO, iEndedPos, iEndedPos, iLaunchForce, iTouchType);
			}
		}
	}
}
