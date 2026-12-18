using UnityEngine;

public class FireExtinguisherSlashWeaponManager : WeaponManager
{
	protected FireExtinguisherWeaponScript slashWeaponScript;

	protected override void Start()
	{
		base.Start();
	}

	protected override void Update()
	{
		base.Update();
	}

	protected override WeaponScript CreateWeapon(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float iLaunchForce, TouchType iTouchType)
	{
		WeaponScript weaponScript = null;
		int iWeaponLevel = GetWeaponLevel();
		GameObject gameObject = WeaponManagerHandler.InstantiateWeapon(weaponPrefab);
		if (gameObject != null)
		{
			weaponScript = gameObject.GetComponent<WeaponScript>();
		}
		if (weaponScript != null)
		{
			weaponScript.InitWeaponScript(GHConst.POS_OFF_SCREEN, iWeaponLevel);
		}
		if (isCustomizable && weaponScript != null)
		{
			weaponScript.InitializeCustomization(currentSkin);
		}
		return weaponScript;
	}

	public override void WeaponManagerAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		switch (iTouchType)
		{
		case TouchType.OnBegan:
			if (slashWeaponScript == null)
			{
				slashWeaponScript = CreateWeapon(iTouchedGO, iBeganPos, iEndedPos, launchForce, iTouchType) as FireExtinguisherWeaponScript;
				slashWeaponScript.Handle.SetActive(value: true);
				slashWeaponScript.GetComponent<AudioRepeatScript>().StartLoop();
			}
			else if (slashWeaponScript != null)
			{
				if (slashWeaponScript.creationSounds != null)
				{
					SoundManager.instance.PlaySound(slashWeaponScript.creationSounds, iEndedPos);
				}
				slashWeaponScript.gameObject.transform.position = iEndedPos;
				slashWeaponScript.GetComponent<AudioRepeatScript>().StartLoop();
			}
			break;
		case TouchType.OnMoved:
			if (slashWeaponScript != null)
			{
				slashWeaponScript.DoSlash(iTouchedGO, iBeganPos, iEndedPos);
			}
			break;
		case TouchType.OnEnded:
			if (slashWeaponScript != null)
			{
				slashWeaponScript.gameObject.transform.position = GHConst.POS_OFF_SCREEN;
				slashWeaponScript.GetComponent<AudioRepeatScript>().StopLoop();
			}
			break;
		}
	}
}
