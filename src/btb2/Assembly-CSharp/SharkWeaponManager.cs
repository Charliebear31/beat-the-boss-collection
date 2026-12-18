using System.Collections;
using UnityEngine;

public class SharkWeaponManager : WeaponManager
{
	protected GameObject Shark;

	protected override void Awake()
	{
		base.Awake();
	}

	protected override WeaponScript CreateWeapon(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float iLaunchForce, TouchType iTouchType)
	{
		return null;
	}

	public override void DeselectWeaponManager()
	{
		if (Shark != null)
		{
			StartCoroutine(destroyShark());
		}
	}

	protected IEnumerator destroyShark()
	{
		yield return new WaitForSeconds(2f);
		GameObject temp = Shark;
		Shark = null;
		Object.Destroy(temp);
	}

	protected override void DestroyWeaponHandler(WeaponScript iWeaponScript)
	{
		base.DestroyWeaponHandler(iWeaponScript);
	}

	protected override IEnumerator DestroyManagerSoon()
	{
		return base.DestroyManagerSoon();
	}

	public override void InitWeaponManager(WeaponID iWeaponID)
	{
		base.InitWeaponManager(iWeaponID);
	}

	public void CreateShark()
	{
		Shark = WeaponManagerHandler.InstantiateWeapon(weaponPrefab);
		Shark.GetComponent<WeaponScript>().InitWeaponScript(Vector3.zero, GetWeaponLevel());
		Shark.GetComponent<SharkWeaponScript>().moveIntoPosition();
	}

	protected override void LaunchWeapon(WeaponScript iWeaponScript, Vector3 iLaunchVector, float iLaunchForce, bool iTapToAutoAim)
	{
	}

	public override void ReselectWeaponManager()
	{
		if (Shark == null)
		{
			InitWeaponManager(weaponID);
		}
	}

	protected override void Start()
	{
	}

	protected override void Update()
	{
	}

	public override void WeaponManagerAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		bool flag = false;
		if (iTouchType == TouchType.OnBegan)
		{
			initialAutoFireTimer = coolDownInitialAutoFire;
			isAutoFiring = false;
			swipeTimer = 1f;
			flag = true;
		}
		else if (!(coolDownTimer > 0f))
		{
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
			}
		}
		if (flag)
		{
			WeaponScript weaponScript = base.CreateWeapon(weaponPrefab, iBeganPos, iEndedPos, 0f, TouchType.OnBegan);
			if (weaponScript != null)
			{
				weaponScript.InitWeaponScript(Vector3.zero, GetWeaponLevel());
				weaponScript.GetComponent<SharkWeaponScript>().moveIntoPosition();
			}
		}
	}
}
