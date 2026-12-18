using UnityEngine;

public class DollPrefabCreateScript : CreateSubWeaponScript
{
	public bool firstDoll;

	public GameObject DollMaster;

	private DollMasterControllerScript CurrentDollController;

	private GameObject DollMasterObject;

	private bool createdDolls;

	public void CreateSubWeapons()
	{
		if (!createdDolls)
		{
			createdDolls = true;
			if (firstDoll && DollMaster != null)
			{
				CreateMasterDollPrefab();
				MonoBehaviour.print("master controller created!!!!!!!");
				CreateAllDollPrefab();
			}
			else if (DollMaster != null)
			{
				DollMasterObject = DollMaster;
				CreateAllDollPrefab();
			}
		}
	}

	public void CreateAllDollPrefab()
	{
		Vector3 position = base.transform.position;
		position.z = -0.54f;
		if (explosionPrefab != null)
		{
			Object.Instantiate(explosionPrefab, position, Quaternion.identity);
		}
		if (explosionSound != null)
		{
			GHUtility.PlaySound(explosionSound, position);
		}
		GameObject[] array = allSubWeaponPrefabs;
		foreach (GameObject original in array)
		{
			GameObject gameObject = Object.Instantiate(original) as GameObject;
			Vector3 position2 = base.transform.position;
			position2.x += (Random.value - 0.5f) * randomMag * 2f;
			position2.y += Random.value * randomMag;
			position2.z = -0.54f;
			gameObject.transform.position = position2;
			if (parentTransform != null)
			{
				gameObject.transform.parent = parentTransform;
			}
			if (gameObject.GetComponent<RussianDollWeaponScript>() != null)
			{
				DollPrefabCreateScript component = gameObject.GetComponent<DollPrefabCreateScript>();
				if (component != null)
				{
					component.DollMaster = DollMasterObject;
				}
			}
			if (gameObject.GetComponent<DollPuppetControllerScript>() != null)
			{
				DollMasterObject.GetComponent<DollMasterControllerScript>().AddDollPiece(gameObject.gameObject);
				DollPuppetControllerScript component2 = gameObject.GetComponent<DollPuppetControllerScript>();
				component2.DollMaster = DollMasterObject;
			}
			gameObject.rigidbody.AddExplosionForce(flyOutForce * (Random.value * 0.5f + 0.5f), base.transform.position, 2.5f);
			if (addToMeleeWeaponArray)
			{
				MonoBehaviour.print("adding to melee weapon array");
				new MessageAddWeaponToArray(WeaponArray.Melee, gameObject);
			}
			if (addToProjectileWeaponArray)
			{
				MonoBehaviour.print("adding to projectile weapon array");
				new MessageAddWeaponToArray(WeaponArray.Projectile, gameObject);
			}
		}
	}

	public void CreateMasterDollPrefab()
	{
		Vector3 position = base.transform.position;
		position.z = -0.54f;
		if (explosionPrefab != null)
		{
			Object.Instantiate(explosionPrefab, position, Quaternion.identity);
		}
		if (explosionSound != null)
		{
			GHUtility.PlaySound(explosionSound, position);
		}
		GameObject gameObject = Object.Instantiate(DollMaster, base.transform.position, Quaternion.identity) as GameObject;
		Vector3 position2 = base.transform.position;
		position2.x += (Random.value - 0.5f) * randomMag * 2f;
		position2.y += Random.value * randomMag;
		position2.z = -0.54f;
		gameObject.transform.position = position2;
		if (parentTransform != null)
		{
			gameObject.transform.parent = parentTransform;
		}
		gameObject.rigidbody.AddExplosionForce(flyOutForce * (Random.value * 0.5f + 0.5f), base.transform.position, 2.5f);
		if (addToMeleeWeaponArray)
		{
			MonoBehaviour.print("adding to melee weapon array2");
			new MessageAddWeaponToArray(WeaponArray.Melee, gameObject);
		}
		if (addToProjectileWeaponArray)
		{
			MonoBehaviour.print("adding to projectile weapon array2");
			new MessageAddWeaponToArray(WeaponArray.Projectile, gameObject);
		}
		DollMasterObject = gameObject;
		gameObject.GetComponent<DollPuppetControllerScript>().DollMaster = gameObject.gameObject;
		DollMasterObject.GetComponent<DollMasterControllerScript>().AddDollPiece(gameObject.gameObject);
	}
}
