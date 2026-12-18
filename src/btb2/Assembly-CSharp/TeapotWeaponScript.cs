using System.Collections;
using UnityEngine;

public class TeapotWeaponScript : ShardMakerWeaponScript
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

	public GameObject handle;

	private float holdTime = 0.3f;

	private float holdTimer = 0.3f;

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
		if (holdTimer >= 0f)
		{
			holdTimer -= Time.deltaTime;
			if (holdTimer < 0f)
			{
				base.rigidbody.constraints = (RigidbodyConstraints)56;
			}
		}
		base.Update();
	}

	public override void WeaponAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		AimCup();
		if (iTouchType == TouchType.OnEnded)
		{
			base.rigidbody.constraints = (RigidbodyConstraints)56;
			return;
		}
		base.rigidbody.constraints = RigidbodyConstraints.FreezeAll;
		base.gameObject.transform.position = new Vector3(iEndedPos.x, iEndedPos.y, theTransform.position.z) - handle.transform.localPosition;
		holdTimer = holdTime;
	}

	protected virtual void AimCup()
	{
		Transform bossBodyTransform = PlayScene.instance.GetBossBodyTransform();
		Vector3 zero = Vector3.zero;
		if (bossBodyTransform != null)
		{
			zero = (bossBodyTransform.position - cupTip.position).normalized;
			if (zero.x <= screenWidth / 4f && zero.x >= (0f - screenWidth) / 4f)
			{
				float z = zero.x / screenWidth * 4f * 180f + 180f;
				Quaternion to = Quaternion.Euler(0f, 0f, z);
				theTransform.rotation = Quaternion.Slerp(theTransform.rotation, to, 10f * Time.deltaTime);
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
		if (z >= 90f && z <= 270f && spillingPrefab != null)
		{
			if (coffeeLiquidFastPrefabPS != null && theTransform.rigidbody.velocity.sqrMagnitude >= fastSpillSpeed)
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
		GHTool.PlaySound(explosionSounds, iPosition);
		if (explosionForce > 1f)
		{
			Collider[] array = Physics.OverlapSphere(iPosition, iRadius);
			Collider[] array2 = array;
			foreach (Collider collider in array2)
			{
				if (!(collider == null) && collider.rigidbody != null)
				{
					collider.rigidbody.AddExplosionForce(iForce, iPosition, iRadius, iUpwardMult);
				}
			}
		}
		if (!GameModel.IsRatedR())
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
				gameObject.SetActive(value: true);
				Vector3 position2 = iPosition;
				float num = 0.6f;
				position2.x += (Random.value - 0.5f) * num;
				position2.y += Random.value * num;
				position2.z = -0.54f;
				gameObject.transform.position = position2;
				gameObject.rigidbody.AddExplosionForce(100f * (Random.value * 0.5f + 0.5f), iPosition, 2.5f);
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
}
