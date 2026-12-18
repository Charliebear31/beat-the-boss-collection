using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FlowerPetalScript : WeaponScript
{
	private static List<FlowerPetalScript> bees = new List<FlowerPetalScript>();

	private static int currentIDAssignment = 0;

	private static int totalIDs = 3;

	private static int currentUpdateID = 0;

	private static int totalBeesUpdated = 0;

	private static float cohesionFactor = 0.6f;

	private static float alignFactor = 0.2f;

	private static float separateFactor = 0.7f;

	private static float[] beeAcc = new float[2] { 10f, 20f };

	private static float minCohesionDist = 0.9f;

	private static float maxSeparateDist = 0.15f;

	private static float[] maxSpeed = new float[2] { 0.99f, 0.99f };

	private static Vector3 upVector = new Vector3(0f, 0f, 0f);

	protected Rigidbody thePhysics;

	public float deathTime = 2f;

	private int id;

	private bool alive = true;

	private Vector3 forceToAdd = new Vector3(0f, 0f, 0f);

	private Vector3 randomPos = new Vector3(0f, 0f, 0f);

	public int health = 1;

	protected int hitCount;

	protected override void Start()
	{
		base.Start();
		thePhysics = base.gameObject.GetComponent<Rigidbody>();
		hitCount = 0;
		id = currentIDAssignment;
		currentIDAssignment = ++currentIDAssignment % totalIDs;
		GetComponent<SphereCollider>().isTrigger = true;
		StartCoroutine(NotTrigger());
		bees.Add(this);
	}

	protected IEnumerator NotTrigger()
	{
		yield return new WaitForSeconds(1f);
		GetComponent<SphereCollider>().isTrigger = false;
	}

	protected override void OnDestroy()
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

	protected override void Update()
	{
		if (alive)
		{
			if (currentUpdateID == id)
			{
				CalculateSwarmBehaviour();
			}
			thePhysics.AddForce(forceToAdd);
			if (thePhysics.velocity.magnitude > maxSpeed[base.weaponLevelInInt])
			{
				thePhysics.velocity.Normalize();
				thePhysics.velocity *= maxSpeed[base.weaponLevelInInt];
			}
			GHTool.RotateTo(base.gameObject, upVector, 1f);
			if (thePhysics.velocity.x > 0f)
			{
				theTransform.localScale = new Vector3(-1f, 1f, 1f);
			}
			else
			{
				theTransform.localScale = new Vector3(1f, 1f, 1f);
			}
		}
		else
		{
			Object.Destroy(base.gameObject);
		}
		IncrementCurrentUpdateID();
	}

	private void CalculateSwarmBehaviour()
	{
		forceToAdd = new Vector3(0f, 0f, 0f);
		Vector3 position = theTransform.position;
		Vector3 vector = new Vector3(0f, 0f, 0f);
		Vector3 vector2 = new Vector3(0f, 0f, 0f);
		Vector3 vector3 = new Vector3(0f, 0f, 0f);
		foreach (FlowerPetalScript bee in bees)
		{
			if (bee.alive && !(bee == this))
			{
				Vector3 position2 = bee.transform.position;
				float magnitude = (position2 - position).magnitude;
				if (magnitude < minCohesionDist && magnitude > maxSeparateDist)
				{
					vector += (position2 - position).normalized / magnitude;
				}
				if (magnitude < maxSeparateDist)
				{
					vector2 += (position - position2).normalized / magnitude;
				}
			}
		}
		if (bees.Count > 1)
		{
			vector.Normalize();
			vector *= beeAcc[base.weaponLevelInInt];
			vector *= cohesionFactor;
			forceToAdd += vector;
			vector2.Normalize();
			vector2 *= beeAcc[base.weaponLevelInInt];
			vector2 *= separateFactor;
			forceToAdd += vector2;
		}
		BossScript boss = PlayScene.instance.GetBoss();
		randomPos = boss.head.gameObject.transform.position;
		randomPos += new Vector3(Random.Range(-0.6f, 0.6f), Random.Range(-0.03f, 0.6f), 0f);
		vector3 = randomPos - position;
		vector3.Normalize();
		vector3 *= beeAcc[base.weaponLevelInInt];
		vector3 *= alignFactor;
		forceToAdd += vector3;
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		if (!alive || theTransform == null)
		{
			return;
		}
		GameObject gameObject = null;
		if (hitCount < health && iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			gameObject = PlayScene.instance.InstantiateManagedGO(explosionPSOnBossPrefab[base.weaponLevelInInt], base.transform.position, Quaternion.identity);
			if (gameObject != null)
			{
				gameObject.transform.position = theTransform.position;
			}
			SendBossDamage(iCollision);
			float value = Random.value;
			if (value < 0.1f)
			{
				PlayScene.instance.GetCurrentBoss().PlayDazzledAction();
			}
			else if (value < 0.2f)
			{
				PlayScene.instance.GetCurrentBoss().PlayLaughShort0Action();
			}
			hitCount++;
		}
		if (hitCount >= health)
		{
			alive = false;
			thePhysics.useGravity = true;
			thePhysics.mass = 0.8f;
			GHTool.SetNewColor(base.gameObject.GetComponent<tk2dSprite>(), new Color(0.6f, 0.5f, 0.4f, 0.9f));
			DoExplosion(gameObject, explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, theTransform.position);
			if ((bool)iCollision.gameObject.rigidbody)
			{
				iCollision.gameObject.rigidbody.AddExplosionForce(2000f, theTransform.position, 5f, 0f);
			}
		}
		if (health == 1 && iCollision.gameObject.GetComponent<WeaponScript>() != null)
		{
			gameObject = PlayScene.instance.InstantiateManagedGO(explosionPSOnBossPrefab[base.weaponLevelInInt], base.transform.position, Quaternion.identity);
			if (gameObject != null)
			{
				gameObject.transform.position = theTransform.position;
			}
			hasCollided = true;
			alive = false;
			thePhysics.useGravity = true;
			thePhysics.mass = 0.8f;
			GHTool.SetNewColor(base.gameObject.GetComponent<tk2dSprite>(), new Color(0.6f, 0.5f, 0.4f, 0.9f));
			DoExplosion(gameObject, explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, theTransform.position);
			if ((bool)iCollision.gameObject.rigidbody)
			{
				iCollision.gameObject.rigidbody.AddExplosionForce(2000f, theTransform.position, 5f, 0f);
			}
		}
	}
}
