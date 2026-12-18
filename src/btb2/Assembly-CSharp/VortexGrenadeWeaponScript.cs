using System;
using UnityEngine;

public class VortexGrenadeWeaponScript : GrenadeWeaponScript
{
	public GameObject vortexPrefab;

	public override void DoExplosionWithDamage(float iRadius, float iPower, float iUpwardMult, Vector3 iPosition)
	{
		SpawnVortex(iPosition);
		destroyWeaponDelegate = null;
		base.DoExplosionWithDamage(iRadius, iPower, iUpwardMult, iPosition);
	}

	protected WeaponScript SpawnVortex(Vector3 iPosition)
	{
		WeaponScript weaponScript = null;
		GameObject gameObject = WeaponManagerHandler.InstantiateWeapon(vortexPrefab);
		if (gameObject != null)
		{
			weaponScript = gameObject.GetComponent<WeaponScript>();
			WeaponScript weaponScript2 = weaponScript;
			weaponScript2.destroyWeaponDelegate = (DestroyWeaponDelegate)Delegate.Combine(weaponScript2.destroyWeaponDelegate, destroyWeaponDelegate);
			weaponScript.InitWeaponScript(iPosition, base.weaponLevelInInt);
		}
		return weaponScript;
	}
}
