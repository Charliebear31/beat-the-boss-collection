using UnityEngine;

public class PlungerRopeStraightScript : MonoBehaviour
{
	public GameObject ropePart;

	public GameObject Plunger;

	public GameObject ropeSpot;

	private bool hasSpawned;

	public int count = 2;

	private void Start()
	{
		if (!hasSpawned && count > 0)
		{
			GameObject gameObject = Object.Instantiate(ropePart, ropeSpot.transform.position, Quaternion.identity) as GameObject;
			Quaternion rotation = base.gameObject.transform.rotation;
			gameObject.transform.rotation = rotation;
			gameObject.GetComponent<PlungerRopeStraightScript>().Plunger = Plunger;
			gameObject.gameObject.GetComponent<PlungerRopeStraightScript>().count = count - 1;
			gameObject.transform.parent = Plunger.gameObject.transform;
			hasSpawned = true;
		}
	}

	private void Update()
	{
	}
}
