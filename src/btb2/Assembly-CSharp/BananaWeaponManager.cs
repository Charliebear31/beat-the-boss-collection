using System.Collections;
using UnityEngine;

public class BananaWeaponManager : WeaponManager
{
	public static bool bossSlipping;

	public static bool hasBananaDick;

	protected override void Start()
	{
		base.Start();
		bossSlipping = false;
		hasBananaDick = false;
		StartCoroutine(CanSlip(2f));
	}

	protected IEnumerator CanSlip(float iInterval)
	{
		while (true)
		{
			yield return new WaitForSeconds(iInterval);
			bossSlipping = false;
		}
	}

	protected override WeaponScript CreateWeapon(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float iLaunchForce, TouchType iTouchType)
	{
		WeaponScript result = base.CreateWeapon(iTouchedGO, iBeganPos, iEndedPos, iLaunchForce, iTouchType);
		StopCoroutine("DestroyWeapon");
		return result;
	}

	public override void DeselectWeaponManager()
	{
		StopCoroutine("DestroyWeapon");
		StartCoroutine("DestroyWeapon", 180f);
	}

	public override void ReselectWeaponManager()
	{
		StopCoroutine("DestroyWeapon");
	}

	protected IEnumerator DestroyWeapon(float iInterval)
	{
		yield return new WaitForSeconds(iInterval);
		Object.Destroy(base.gameObject);
	}
}
