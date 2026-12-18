using UnityEngine;

public class CreateSubWeaponScript : MonoBehaviour
{
	public GameObject[] allSubWeaponPrefabs;

	public float flyOutForce = 300f;

	private bool subWeaponsCreated;

	public float randomMag = 0.6f;

	public GameObject explosionPrefab;

	public AudioClip[] explosionSound;

	public bool addToMeleeWeaponArray;

	public bool addToProjectileWeaponArray;

	public Transform parentTransform;

	private void Start()
	{
	}

	private void Update()
	{
	}

	public void CreateAllSubWeapons()
	{
		if (subWeaponsCreated)
		{
			return;
		}
		subWeaponsCreated = true;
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
			gameObject.rigidbody.AddExplosionForce(flyOutForce * (Random.value * 0.5f + 0.5f), base.transform.position, 2.5f);
			if (addToMeleeWeaponArray)
			{
				new MessageAddWeaponToArray(WeaponArray.Melee, gameObject);
			}
			if (addToProjectileWeaponArray)
			{
				new MessageAddWeaponToArray(WeaponArray.Projectile, gameObject);
			}
		}
	}
}
