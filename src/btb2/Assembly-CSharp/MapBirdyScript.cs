using System.Collections.Generic;
using UnityEngine;

public class MapBirdyScript : MonoBehaviour
{
	private static List<MapBirdyScript> bees = new List<MapBirdyScript>();

	private static int currentIDAssignment = 0;

	private static int totalIDs = 3;

	private static int currentUpdateID = 0;

	private static int totalBeesUpdated = 0;

	public float cohesionFactor = 0.6f;

	public float alignFactor = 0.2f;

	public float separateFactor = 0.7f;

	public float minCohesionDist = 0.9f;

	public float maxSeparateDist = 0.15f;

	public float beeAcc = 10f;

	public float maxSpeed = 0.99f;

	private static float leftBound = -1.5f;

	private static float rightBound = 1.5f;

	private static float topBound = 0.9f;

	private static float botBound = -0.9f;

	private bool alive = true;

	private Vector3 forceToAdd = new Vector3(0f, 0f, 0f);

	private Vector3 randomPos = new Vector3(0f, 0f, 0f);

	private static Vector3 upVector = new Vector3(0f, 0f, 0f);

	private int id;

	protected Rigidbody thePhysics;

	protected Vector3 PrevAlignForce = new Vector3(0f, 0f, 0f);

	public float randRange = 0.1f;

	public float reducedSpeed = 0.25f;

	public float reducedFactor = 0.5f;

	public void Start()
	{
		thePhysics = base.gameObject.GetComponent<Rigidbody>();
		id = currentIDAssignment;
		currentIDAssignment = ++currentIDAssignment % totalIDs;
		GetComponent<SphereCollider>().isTrigger = true;
		bees.Add(this);
		randomPos = BirdyManager.GetNextLocation();
		base.transform.localPosition = randomPos;
		Vector3 vector = new Vector3(Random.Range(0f - randRange, randRange), Random.Range(0f - randRange, randRange), 0f);
		base.transform.localPosition += vector;
	}

	public void OnDestroy()
	{
		bees.Remove(this);
	}

	public static void IncrementCurrentUpdateID()
	{
		totalBeesUpdated++;
		if (totalBeesUpdated >= bees.Count)
		{
			totalBeesUpdated = 0;
			currentUpdateID = ++currentUpdateID % totalIDs;
		}
	}

	public void Update()
	{
		if (alive)
		{
			if (currentUpdateID == id)
			{
				CalculateSwarmBehaviour();
			}
			if (thePhysics.velocity.magnitude > maxSpeed)
			{
				thePhysics.velocity.Normalize();
				thePhysics.velocity *= maxSpeed;
			}
			GHTool.RotateTo(base.gameObject, upVector, 1f);
			if ((thePhysics.velocity.x > 0f && base.transform.localScale.x > 0f) || (thePhysics.velocity.x < 0f && base.transform.localScale.x < 0f))
			{
				Vector3 localScale = base.transform.localScale;
				localScale.x *= -1f;
				base.transform.localScale = localScale;
			}
		}
		IncrementCurrentUpdateID();
	}

	private void CalculateSwarmBehaviour()
	{
		forceToAdd = new Vector3(0f, 0f, 0f);
		Vector3 localPosition = base.transform.localPosition;
		Vector3 vector = new Vector3(0f, 0f, 0f);
		Vector3 vector2 = new Vector3(0f, 0f, 0f);
		Vector3 vector3 = new Vector3(0f, 0f, 0f);
		foreach (MapBirdyScript bee in bees)
		{
			if (bee.alive && !(bee == this))
			{
				Vector3 position = bee.transform.position;
				float magnitude = (position - localPosition).magnitude;
				if (magnitude < minCohesionDist && magnitude > maxSeparateDist)
				{
					vector += (position - localPosition).normalized / magnitude;
				}
				if (magnitude < maxSeparateDist)
				{
					vector2 += (localPosition - position).normalized / magnitude;
				}
			}
		}
		if (bees.Count > 1)
		{
			vector.Normalize();
			vector *= beeAcc;
			vector *= cohesionFactor;
			forceToAdd += vector;
			vector2.Normalize();
			vector2 *= beeAcc;
			vector2 *= separateFactor;
			forceToAdd += vector2;
		}
		randomPos = BirdyManager.GetNextLocation();
		Vector3 vector4 = randomPos;
		vector4.x += Random.Range(0f - randRange, randRange);
		vector4.y += Random.Range(0f - randRange, randRange);
		vector3 = vector4 - localPosition;
		if (PrevAlignForce != Vector3.zero && (PrevAlignForce.x * vector3.x < 0f || PrevAlignForce.y * vector3.y < 0f) && thePhysics.velocity.magnitude > reducedSpeed)
		{
			thePhysics.velocity *= reducedFactor;
		}
		PrevAlignForce = vector3;
		vector3.Normalize();
		vector3 *= beeAcc;
		vector3 *= alignFactor;
		forceToAdd += vector3;
		thePhysics.AddForce(forceToAdd);
	}
}
