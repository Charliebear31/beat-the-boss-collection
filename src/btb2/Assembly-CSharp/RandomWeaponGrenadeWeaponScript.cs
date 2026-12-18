using System;
using UnityEngine;

public class RandomWeaponGrenadeWeaponScript : GrenadeWeaponScript
{
	public GameObject[] spawnablePrefabs = new GameObject[1];

	public override void DoExplosionWithDamage(float iRadius, float iPower, float iUpwardMult, Vector3 iPosition)
	{
		SpawnWeapon(PrefabToSpawn(), iPosition);
		destroyWeaponDelegate = null;
		base.DoExplosionWithDamage(iRadius, iPower, iUpwardMult, iPosition);
	}

	private GameObject PrefabToSpawn()
	{
		int num = spawnablePrefabs.Length - 1;
		int num2 = (int)(UnityEngine.Random.value * (float)num);
		Debug.Log("Spawning prefab " + num2);
		return spawnablePrefabs[num2];
	}

	private WeaponScript SpawnWeapon(GameObject spawnGO, Vector3 iPosition)
	{
		WeaponScript weaponScript = null;
		GameObject gameObject = WeaponManagerHandler.InstantiateWeapon(spawnGO);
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
