using UnityEngine;

public class PopcornGrenadeWeaponManager : WeaponManager
{
	public AudioClip[] creationSounds;

	public GameObject poppedManagerPrefab;

	protected PopcornGrenadePoppedManager poppedManager;

	protected override void Start()
	{
		base.Start();
		if (poppedManager == null && poppedManagerPrefab != null)
		{
			GameObject gameObject = Object.Instantiate(poppedManagerPrefab);
			poppedManager = gameObject.GetComponent<PopcornGrenadePoppedManager>();
		}
	}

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
			if (!flag)
			{
				return;
			}
			float num = sqrMagnitude / Mathf.Pow(1f - swipeTimer, 2f);
			num /= 30f;
			float num2 = launchForce;
			SoundManager.instance.PlaySound(creationSounds, base.transform.position);
			if (tapToAutoAim)
			{
				num2 = launchForce;
				for (int i = 0; i < 2; i++)
				{
					WeaponScript weaponScript = CreateWeapon(iTouchedGO, iBeganPos, iEndedPos, num2, iTouchType);
					if (weaponScript != null)
					{
						PopcornGrenadeWeaponScript component = weaponScript.gameObject.GetComponent<PopcornGrenadeWeaponScript>();
						if (component != null)
						{
							component.poppedManager = poppedManager;
						}
					}
				}
			}
			else if (num < 0.1f)
			{
				num2 = launchForce * 0.1f;
				for (int j = 0; j < 2; j++)
				{
					WeaponScript weaponScript2 = CreateWeapon(iTouchedGO, iBeganPos, iEndedPos, num2, iTouchType);
					if (weaponScript2 != null)
					{
						PopcornGrenadeWeaponScript component2 = weaponScript2.gameObject.GetComponent<PopcornGrenadeWeaponScript>();
						if (component2 != null)
						{
							component2.poppedManager = poppedManager;
						}
					}
				}
			}
			else
			{
				if (!(num < 1f))
				{
					return;
				}
				num2 = launchForce * num;
				for (int k = 0; k < 5; k++)
				{
					WeaponScript weaponScript3 = CreateWeapon(iTouchedGO, iBeganPos, iEndedPos, num2, iTouchType);
					if (weaponScript3 != null)
					{
						PopcornGrenadeWeaponScript component3 = weaponScript3.gameObject.GetComponent<PopcornGrenadeWeaponScript>();
						if (component3 != null)
						{
							component3.poppedManager = poppedManager;
						}
					}
				}
			}
		}
	}

	protected override void OnDestroy()
	{
		poppedManager.DestroyPopppedManager();
		base.OnDestroy();
	}
}
