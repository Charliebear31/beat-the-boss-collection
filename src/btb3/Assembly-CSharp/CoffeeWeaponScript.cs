using System.Collections;
using UnityEngine;

public class CoffeeWeaponScript : ShardMakerWeaponScript
{
	public GameObject spillingPrefab;

	public GameObject spillingFastPrefab;

	public GameObject steamPrefab;

	public GameObject coffeeLiquidWeapon;

	public GameObject emptyExplosionPS;

	public Transform cupTip;

	public float spillTime = 0.1f;

	public int spillWeaponFactor = 3;

	public int coffeeAmount = 10;

	public float fastSpillSpeed = 2f;

	protected bool spillReady = true;

	protected int spillTimeCount = 3;

	protected int coffeeCount;

	protected float screenWidth;

	protected GameObject coffeeSteamPrefab;

	protected GameObject coffeeLiquidPrefab;

	protected GameObject coffeeLiquidFastPrefab;

	protected ParticleSystem coffeeLiquidPrefabPS;

	protected ParticleSystem coffeeLiquidFastPrefabPS;

	private Vector3 cupPosition = Vector3.zero;

	public int towerHeight = 5;

	public static FixedJoint[] theTower;

	public float towerTime = 5f;

	public float towerDistance = 0.5f;

	public float jointBreakForce = 1f;

	protected FixedJoint towerJoint;

	protected bool jointBelow;

	protected float cupHeight = 0.1f;

	public GameObject largeExplosionPS;

	public float largeExplosionForce = 1000f;

	public float largeExplosionTorque = 1f;

	public float largeExplosionRadius = 2f;

	public float largeExplosionUpwardMult = 10f;

	private bool shotByGun;

	protected override void Start()
	{
		spillReady = true;
		spillTimeCount = 3;
		coffeeCount = 0;
		float orthographicSize = PlayScene.instance.mainCamera.orthographicSize;
		screenWidth = orthographicSize * PlayScene.instance.mainCamera.aspect;
		if (cupTip != null)
		{
			cupPosition = cupTip.transform.position;
		}
		else
		{
			cupPosition = base.gameObject.transform.position;
		}
		base.Start();
		if (steamPrefab != null)
		{
			coffeeSteamPrefab = PlayScene.instance.InstantiateManagedGO(steamPrefab, cupPosition, Quaternion.identity);
		}
		if (spillingPrefab != null)
		{
			coffeeLiquidPrefab = PlayScene.instance.InstantiateManagedGO(spillingPrefab, cupPosition, Quaternion.identity);
		}
		if (coffeeLiquidPrefab != null)
		{
			coffeeLiquidPrefabPS = (ParticleSystem)coffeeLiquidPrefab.GetComponent("ParticleSystem");
		}
		if (coffeeLiquidPrefabPS != null)
		{
			coffeeLiquidPrefabPS.enableEmission = false;
		}
		if (spillingFastPrefab != null)
		{
			coffeeLiquidFastPrefab = PlayScene.instance.InstantiateManagedGO(spillingFastPrefab, cupPosition, Quaternion.identity);
		}
		if (coffeeLiquidFastPrefab != null)
		{
			coffeeLiquidFastPrefabPS = (ParticleSystem)coffeeLiquidFastPrefab.GetComponent("ParticleSystem");
		}
		if (coffeeLiquidFastPrefabPS != null)
		{
			coffeeLiquidFastPrefabPS.enableEmission = false;
		}
		if (theTower == null)
		{
			theTower = new FixedJoint[towerHeight - 1];
		}
		BoxCollider component = base.gameObject.GetComponent<BoxCollider>();
		if (component != null)
		{
			cupHeight = component.size.y / 2f;
		}
	}

	protected override void Update()
	{
		if (coffeeCount < coffeeAmount)
		{
			if (cupTip != null)
			{
				cupPosition = cupTip.transform.position;
			}
			else
			{
				cupPosition = base.gameObject.transform.position;
			}
			SpillCoffee();
			if (coffeeSteamPrefab != null)
			{
				coffeeSteamPrefab.transform.position = cupPosition;
			}
			if (coffeeLiquidPrefab != null)
			{
				coffeeLiquidPrefab.transform.position = cupPosition;
			}
			if (coffeeLiquidFastPrefab != null)
			{
				coffeeLiquidFastPrefab.transform.position = cupPosition;
			}
		}
		if (towerJoint != null)
		{
			checkJoint();
		}
		base.Update();
	}

	public override void WeaponAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		AimCup();
	}

	protected virtual void AimCup()
	{
		Transform bossBodyTransform = PlayScene.instance.GetBossBodyTransform();
		Vector3 zero = Vector3.zero;
		if (bossBodyTransform != null)
		{
			zero = (bossBodyTransform.position - theTransform.position).normalized;
			if (zero.x <= screenWidth / 4f && zero.x >= (0f - screenWidth) / 4f)
			{
				float z = zero.x / screenWidth * 4f * 180f + 180f;
				Quaternion b = Quaternion.Euler(0f, 0f, z);
				theTransform.rotation = Quaternion.Slerp(theTransform.rotation, b, 10f * Time.deltaTime);
			}
			else
			{
				theTransform.rotation = Quaternion.Slerp(theTransform.rotation, Quaternion.Euler(0f, 0f, 0f), 1f);
			}
		}
	}

	protected virtual void SpillCoffee()
	{
		if (!spillReady)
		{
			return;
		}
		float z = base.gameObject.transform.rotation.eulerAngles.z;
		if (spillTimeCount <= spillWeaponFactor)
		{
			spillTimeCount++;
		}
		Quaternion rotation = base.gameObject.transform.rotation;
		if (z >= 90f && z <= 270f && spillingPrefab != null)
		{
			if (coffeeLiquidFastPrefabPS != null && theTransform.GetComponent<Rigidbody>().velocity.sqrMagnitude >= fastSpillSpeed)
			{
				coffeeLiquidFastPrefabPS.enableEmission = true;
			}
			else if (coffeeLiquidPrefabPS != null)
			{
				coffeeLiquidPrefabPS.enableEmission = true;
			}
			spillReady = false;
			InitializeCoffeeLiquid(cupPosition);
		}
		else
		{
			if (coffeeLiquidPrefabPS != null)
			{
				coffeeLiquidPrefabPS.enableEmission = false;
			}
			if (coffeeLiquidFastPrefabPS != null)
			{
				coffeeLiquidFastPrefabPS.enableEmission = false;
			}
			spillReady = false;
		}
		StartCoroutine("SpillTimer");
	}

	public virtual void InitializeCoffeeLiquid(Vector3 cupPosition)
	{
		if (!(coffeeLiquidWeapon != null) || spillTimeCount < spillWeaponFactor)
		{
			return;
		}
		GameObject gameObject = WeaponManagerHandler.InstantiateWeapon(coffeeLiquidWeapon, isPermanent: false);
		if (gameObject != null)
		{
			gameObject.transform.position = cupPosition;
		}
		spillTimeCount = 0;
		coffeeCount++;
		if (coffeeCount >= coffeeAmount)
		{
			destroyPSPrefab = emptyExplosionPS;
			if (coffeeSteamPrefab != null)
			{
				Object.Destroy(coffeeSteamPrefab);
			}
			if (coffeeLiquidPrefab != null)
			{
				Object.Destroy(coffeeLiquidPrefab);
			}
			if (coffeeLiquidFastPrefab != null)
			{
				Object.Destroy(coffeeLiquidFastPrefab);
			}
		}
	}

	protected virtual IEnumerator SpillTimer()
	{
		yield return new WaitForSeconds(spillTime);
		spillReady = true;
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		if (iCollision.gameObject.GetComponent<GunWeaponScript>() != null)
		{
			shotByGun = true;
		}
		base.OnCollisionEnter(iCollision);
		if ((bool)iCollision.contacts[0].otherCollider.GetComponent<WeaponScript>() && iCollision.contacts[0].otherCollider.GetComponent<WeaponScript>().weaponID == weaponID && iCollision.contacts[0].point.y > base.transform.position.y && (double)Vector3.Distance(iCollision.contacts[0].point, base.transform.position) < 0.2 && (double)Vector3.Distance(iCollision.contacts[0].point, iCollision.contacts[0].otherCollider.transform.position) < 0.2)
		{
			FixedJoint fixedJoint = base.gameObject.AddComponent<FixedJoint>();
			Vector3 position = base.transform.position;
			position.y += 0.1f;
			position = iCollision.transform.position;
			fixedJoint.anchor = position;
			fixedJoint.breakForce = jointBreakForce;
			fixedJoint.connectedBody = iCollision.contacts[0].otherCollider.GetComponent<Rigidbody>();
			addToTower(fixedJoint);
			towerJoint = fixedJoint;
			if (iCollision.gameObject.transform.position.y < theTransform.position.y)
			{
				jointBelow = true;
			}
			else
			{
				jointBelow = false;
			}
		}
	}

	protected override void DoExplosion(GameObject iExplosionPrefab, float iForce, float iTorque, float iRadius, float iUpwardMult, Vector3 iPosition)
	{
		Vector3 position = iPosition;
		if (explosionPSInFrontOfBoss)
		{
			position.z = -0.7f;
		}
		if (iExplosionPrefab != null)
		{
			Object.Instantiate(iExplosionPrefab, position, Quaternion.identity);
		}
		SoundManager.instance.PlaySound(explosionSounds, iPosition);
		if (explosionForce > 1f)
		{
			Collider[] array = Physics.OverlapSphere(iPosition, iRadius);
			Collider[] array2 = array;
			foreach (Collider collider in array2)
			{
				if (!(collider == null) && collider.GetComponent<Rigidbody>() != null)
				{
					collider.GetComponent<Rigidbody>().AddExplosionForce(iForce, iPosition, iRadius, iUpwardMult);
				}
			}
		}
		if (!GameModel.instance.CanDoBlood())
		{
			return;
		}
		GameObject[] array3 = allShards;
		foreach (GameObject gameObject in array3)
		{
			if (!(gameObject == null))
			{
				ShardsWeaponScript component = gameObject.GetComponent<ShardsWeaponScript>();
				component.addToShardCount();
				component.weaponID = weaponID;
				gameObject.active = true;
				Vector3 position2 = iPosition;
				float num = 0.6f;
				position2.x += (Random.value - 0.5f) * num;
				position2.y += Random.value * num;
				position2.z = -0.54f;
				gameObject.transform.position = position2;
				if (shotByGun)
				{
					ObjectiveModel.instance.AddToObjective(ObjectiveID.ObjTrivia16, 1);
					gameObject.GetComponent<Rigidbody>().AddExplosionForce(1000f * (Random.value * 0.5f + 0.5f), iPosition, 2.5f);
				}
				else
				{
					gameObject.GetComponent<Rigidbody>().AddExplosionForce(100f * (Random.value * 0.5f + 0.5f), iPosition, 2.5f);
				}
			}
		}
	}

	protected virtual void addToTower(FixedJoint iFixedJoint)
	{
		if (theTower == null)
		{
			return;
		}
		bool flag = true;
		int num = 0;
		while (flag)
		{
			if (theTower[num] == null)
			{
				theTower[num] = iFixedJoint;
				flag = false;
				checkTowerComplete(towerHeld: false);
			}
			if (num < towerHeight - 2)
			{
				num++;
			}
			else
			{
				flag = false;
			}
		}
	}

	protected virtual void checkTowerComplete(bool towerHeld)
	{
		if (theTower == null)
		{
			return;
		}
		bool flag = true;
		FixedJoint[] array = theTower;
		foreach (FixedJoint fixedJoint in array)
		{
			if (fixedJoint == null)
			{
				flag = false;
			}
		}
		if (!flag)
		{
			return;
		}
		float num = 0f;
		for (int j = 0; j <= theTower.Length - 2; j++)
		{
			for (int k = j + 1; k <= theTower.Length - 1; k++)
			{
				float num2 = Vector3.Distance(theTower[j].gameObject.transform.position, theTower[k].gameObject.transform.position);
				if (num2 > num)
				{
					num = num2;
				}
			}
		}
		if ((double)num < 0.5)
		{
			flag = false;
			MonoBehaviour.print("Fail on teh distace:" + num);
		}
		if (!flag)
		{
			return;
		}
		if (towerHeld)
		{
			ObjectiveModel.instance.AddToObjective(ObjectiveID.ObjTrivia7, 1);
			if (largeExplosionPS != null)
			{
				DoCoffeeExplosionWithDamage(largeExplosionRadius, largeExplosionForce, largeExplosionUpwardMult, theTransform.position);
			}
		}
		else
		{
			StartCoroutine(HoldTower());
		}
	}

	protected virtual IEnumerator HoldTower()
	{
		yield return new WaitForSeconds(towerTime);
		checkTowerComplete(towerHeld: true);
	}

	protected virtual void checkJoint()
	{
		if (towerJoint != null && towerJoint.connectedBody != null)
		{
			Vector3 position = towerJoint.connectedBody.gameObject.transform.position;
			float num = theTransform.position.y - position.y;
			if (!jointBelow && num >= 0f - cupHeight)
			{
				Object.DestroyObject(towerJoint);
			}
			else if (jointBelow && num <= cupHeight)
			{
				Object.DestroyObject(towerJoint);
			}
		}
	}

	protected override void OnDestroy()
	{
		if (coffeeSteamPrefab != null)
		{
			Object.Destroy(coffeeSteamPrefab);
		}
		if (coffeeLiquidPrefab != null)
		{
			Object.Destroy(coffeeLiquidPrefab);
		}
		if (coffeeLiquidFastPrefab != null)
		{
			Object.Destroy(coffeeLiquidFastPrefab);
		}
		base.OnDestroy();
	}

	public virtual void DoCoffeeExplosionWithDamage(float iRadius, float iPower, float iUpwardMult, Vector3 iPosition)
	{
		Vector3 position = iPosition;
		if (explosionPSInFrontOfBoss)
		{
			position.z = -0.54f;
		}
		if (largeExplosionPS != null)
		{
			Object.Instantiate(largeExplosionPS, position, Quaternion.identity);
			if (explosionSounds.Length > 0)
			{
				SoundManager.instance.PlaySound(explosionSounds, base.transform.position);
			}
			if (iPower > 1f)
			{
				Collider[] array = Physics.OverlapSphere(iPosition, iRadius);
				Collider[] array2 = array;
				foreach (Collider collider in array2)
				{
					if ((bool)collider)
					{
						BodyPart component = collider.gameObject.GetComponent<BodyPart>();
						if (component != null && component.bodyPartType == BodyPartType.Head)
						{
							SendBossDamage(component);
						}
						if ((bool)collider.GetComponent<Rigidbody>())
						{
							collider.GetComponent<Rigidbody>().AddExplosionForce(iPower, iPosition, iRadius, iUpwardMult);
						}
						if (canDetonateOtherObject)
						{
							DetonateObject(collider.gameObject);
						}
					}
				}
			}
		}
		DestroyWeapon();
	}
}
