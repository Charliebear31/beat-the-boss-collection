using System.Collections;
using UnityEngine;

public class BirdyManager : MonoBehaviour
{
	public Vector3[] birdLocations;

	protected static Vector3 currrentLocation = new Vector3(0f, 0f, 0f);

	public GameObject birdyPrefab;

	public int numOfBirds = 10;

	public float changeLocationDelay = 5f;

	public void Start()
	{
		SwitchRandLocation();
		for (int i = 0; i < numOfBirds; i++)
		{
			CreateBirdy();
		}
		StartCoroutine(changeLocation(changeLocationDelay));
	}

	public void Update()
	{
	}

	private void CreateBirdy()
	{
		GameObject gameObject = WeaponManagerHandler.InstantiateWeapon(birdyPrefab);
		if (gameObject != null)
		{
			gameObject.transform.parent = base.transform;
		}
	}

	public static Vector3 GetNextLocation()
	{
		return currrentLocation;
	}

	public void SwitchRandLocation()
	{
		int num = Random.Range(0, birdLocations.Length);
		currrentLocation = birdLocations[num];
	}

	protected IEnumerator changeLocation(float delay)
	{
		yield return new WaitForSeconds(delay);
		SwitchRandLocation();
		StartCoroutine(changeLocation(changeLocationDelay));
	}
}
