using System.Collections;
using UnityEngine;

public class MolotovWeaponScript : ShardMakerWeaponScript
{
	public AudioClip explosionSound;

	public int GlobalMaxNumOfShards = 10;

	public GameObject Fire;

	private bool shotByGun;

	private int stacked;

	private MolotovWeaponScript below;

	private const int FIRECOUNT_MIN = 2;

	private const int FIRECOUNT_MAX = 10;

	private const int FIRECOUNT_TOTAL_TOP = 50;

	private static int CurrentFireCount;

	protected override void Start()
	{
		base.Start();
		if (MolotovWeaponManager.shardCount >= GlobalMaxNumOfShards)
		{
			GameObject[] array = allShards;
			foreach (GameObject obj in array)
			{
				Object.Destroy(obj);
			}
			numOfShards = 0;
		}
	}

	private void FixedUpdate()
	{
		if (stacked > 0 && Mathf.Abs(base.transform.rotation.eulerAngles.z - 180f) < 165f)
		{
			SetStacked(0);
		}
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		if (iCollision.gameObject.GetComponent<GunWeaponScript>() != null)
		{
			shotByGun = true;
		}
		base.OnCollisionEnter(iCollision);
		if (exploded || !(Mathf.Abs(base.transform.rotation.eulerAngles.z - 180f) > 165f))
		{
			return;
		}
		MolotovWeaponScript component = iCollision.contacts[0].otherCollider.GetComponent<MolotovWeaponScript>();
		if (component != null && component.weaponID == weaponID && (double)component.transform.position.y > (double)base.transform.position.y + 0.3 && Mathf.Abs(component.transform.rotation.eulerAngles.z - 180f) > 165f)
		{
			if (stacked == 0)
			{
				SetStacked(1);
			}
			component.SetStacked(stacked + 1);
			component.SetBelow(this);
		}
	}

	public void SetStacked(int n)
	{
		stacked = n;
		if (GameModel.isTestMode)
		{
			Debug.Log("SetStack " + n);
		}
		if (n >= 3)
		{
			Invoke("CheckIfStillStacked", 2f);
		}
	}

	public void SetBelow(MolotovWeaponScript script)
	{
		below = script;
	}

	private void CheckIfStillStacked()
	{
		if (stacked >= 3)
		{
			if (GameModel.isTestMode)
			{
				Debug.Log("MOLOTOV STACKING COMPLETE!");
			}
			ObjectiveModel.instance.AddToObjective(ObjectiveID.ObjTrivia20, 1);
			ExplodeStack();
		}
	}

	public void ExplodeStack()
	{
		DoExplosion(explosionPS[base.weaponLevelInInt], explosionForce * 2.5f, explosionTorque, explosionRadius, explosionUpwardMult, base.transform.position);
		if (below != null)
		{
			below.ExplodeStack();
		}
		DestroyWeapon();
	}

	public static void FireDestroyed()
	{
		CurrentFireCount--;
		if (GameModel.isTestMode)
		{
			Debug.Log("Current Fire Count: " + CurrentFireCount);
		}
		if (CurrentFireCount < 0)
		{
			CurrentFireCount = 0;
		}
	}

	protected override void DoExplosion(GameObject iExplosionPrefab, float iForce, float iTorque, float iRadius, float iUpwardMult, Vector3 iPosition)
	{
		int num = (int)Mathf.Round(-0.16f * (float)CurrentFireCount + 10f + Random.Range(-2f, 2f));
		CurrentFireCount += num;
		if (GameModel.isTestMode)
		{
			Debug.Log("Spawn fire: " + num);
		}
		if (GameModel.isTestMode)
		{
			Debug.Log("Current Fire Count: " + CurrentFireCount);
		}
		for (int i = 0; i < num; i++)
		{
			Object.Instantiate(position: iPosition + new Vector3(Random.Range(-0.1f, 0.1f), Random.Range(-0.1f, 0.1f), 0f), original: Fire, rotation: Quaternion.identity);
		}
		Vector3 position2 = iPosition;
		if (explosionPSInFrontOfBoss)
		{
			position2.z = -0.7f;
		}
		if (iExplosionPrefab != null)
		{
			Object.Instantiate(iExplosionPrefab, position2, Quaternion.identity);
		}
		SoundManager.instance.PlaySound(explosionSounds, iPosition);
		int num2 = 1;
		if (explosionForce > 1f)
		{
			Collider[] array = Physics.OverlapSphere(iPosition, iRadius);
			Collider[] array2 = array;
			foreach (Collider collider in array2)
			{
				if (collider == null)
				{
					continue;
				}
				if (collider.GetComponent<Rigidbody>() != null)
				{
					collider.GetComponent<Rigidbody>().AddExplosionForce(iForce, iPosition, iRadius, iUpwardMult);
				}
				if (shotByGun && collider.gameObject.GetComponent<MolotovWeaponScript>() != null)
				{
					MolotovWeaponScript component = collider.gameObject.GetComponent<MolotovWeaponScript>();
					if (component != this)
					{
						component.ExplodeSoon(0.15f);
						num2++;
					}
				}
			}
		}
		if (shotByGun && num2 >= 5)
		{
			ObjectiveModel.instance.AddToObjective(ObjectiveID.ObjTrivia15, 1);
		}
		GameObject[] array3 = allShards;
		foreach (GameObject gameObject in array3)
		{
			if (!(gameObject == null))
			{
				gameObject.GetComponent<ShardsWeaponScript>().addToShardCount();
				gameObject.active = true;
				Vector3 position3 = iPosition;
				float num3 = 0.6f;
				position3.x += (Random.value - 0.5f) * num3;
				position3.y += Random.value * num3;
				position3.z = -0.54f;
				gameObject.transform.position = position3;
				if (gameObject != null && gameObject.GetComponent<Rigidbody>() != null)
				{
					gameObject.GetComponent<Rigidbody>().AddExplosionForce(100f * (Random.value * 0.5f + 0.5f), iPosition, 2.5f);
				}
			}
		}
		FlammableScript.StartFire(base.transform.position, iRadius);
		SoundManager.instance.PlaySound(explosionSound, base.transform.position);
		for (int l = 0; l < numOfShards; l++)
		{
			MolotovWeaponManager.shardCount++;
		}
	}

	public void ExplodeSoon(float delay)
	{
		StartCoroutine(ExplodeSoonHelp(delay));
	}

	private IEnumerator ExplodeSoonHelp(float delay)
	{
		yield return new WaitForSeconds(delay);
		SetIsExploded(e: true);
		DoExplosion(GetExplosionPrefabOnBoss(), explosionForce, explosionTorque, 0f, explosionUpwardMult, base.transform.position);
		DestroyWeapon();
	}
}
