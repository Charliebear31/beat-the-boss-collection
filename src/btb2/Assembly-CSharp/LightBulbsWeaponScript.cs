using UnityEngine;

public class LightBulbsWeaponScript : ShardMakerWeaponScript
{
	public int numOfPieces = 2;

	public GameObject brokenLights;

	public GameObject lightGlow;

	public AudioClip SuperBulbSound;

	protected bool isGlowing;

	protected string weaponName;

	protected GameObject[] allPieces;

	protected Transform lightsTransform;

	protected override void Start()
	{
		base.Start();
		weaponName = base.name;
		allPieces = new GameObject[numOfPieces];
		lightsTransform = base.transform;
		if (weaponName == "LightBulbs0Prefab" && Random.value > 0.65f && lightGlow != null)
		{
			isGlowing = true;
			GameObject gameObject = PlayScene.instance.InstantiateManagedGO(lightGlow, lightsTransform.position, Quaternion.identity);
			Vector3 position = gameObject.transform.position;
			position.y -= 0.05f;
			gameObject.transform.position = position;
			gameObject.transform.parent = base.transform;
		}
		if (!(weaponName == "LightBulbs1Prefab"))
		{
			return;
		}
		for (int i = 0; i < numOfPieces; i++)
		{
			if (brokenLights != null)
			{
				GameObject gameObject2 = PlayScene.instance.InstantiateManagedGO(brokenLights, new Vector3(1000f, 1000f, 100000f), Quaternion.identity);
				gameObject2.SetActive(value: false);
				allPieces[i] = gameObject2;
				float num = 90f;
				Vector3 zero = Vector3.zero;
				zero.z = (float)(-(i + (i - 1))) * num;
				gameObject2.transform.eulerAngles = zero;
			}
		}
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		base.OnCollisionEnter(iCollision);
		float sqrMagnitude = iCollision.relativeVelocity.sqrMagnitude;
		if (!(sqrMagnitude >= velocityToExplode))
		{
			return;
		}
		if (weaponName == "LightBulbs0Prefab" && isGlowing)
		{
			GameObject gameObject = PlayScene.instance.InstantiateManagedGO(explosionPSOnBossPrefab[0], base.transform.position, Quaternion.identity);
			if (SuperBulbSound != null)
			{
				GHTool.PlaySound(SuperBulbSound, base.transform.position);
			}
			PlayScene.instance.GetBoss().PlayElectrifiedAction(iPlayUntilStopped: false);
		}
		else if (weaponName == "LightBulbs1Prefab")
		{
			bool flag = true;
			GameObject[] array = allPieces;
			foreach (GameObject gameObject2 in array)
			{
				gameObject2.SetActive(value: true);
				Vector3 position = lightsTransform.position;
				if (flag)
				{
					position.x += 0.1f;
					flag = false;
				}
				else
				{
					position.x -= 0.1f;
					flag = true;
				}
				gameObject2.transform.position = position;
			}
		}
		DestroyWeapon();
	}

	protected override void OnDestroy()
	{
		for (int i = 0; i < numOfPieces; i++)
		{
			if (allPieces[i] != null)
			{
				Object.Destroy(allPieces[i]);
			}
		}
		base.OnDestroy();
	}
}
