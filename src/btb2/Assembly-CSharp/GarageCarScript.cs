using System.Collections;
using UnityEngine;

public class GarageCarScript : DetonatableObjectScript
{
	public GameObject Bumper;

	public GameObject Door;

	public GameObject Headlights;

	public GameObject Hood;

	public GameObject Scratches;

	public GameObject Wheel;

	public GameObject Window;

	public GameObject carHitPS;

	public GameObject WheelPlate;

	public GameObject LeftHeadLight;

	public GameObject RightHeadLight;

	public GameObject HoodJoint;

	public GameObject EngineSparkPS;

	public GameObject glassPrefab;

	public GameObject flyingPiecePrefab;

	public GameObject carExplosionPS;

	public bool canFlattenBoss;

	public AudioClip[] hitCarSounds;

	public AudioClip glassBreakSound;

	public AudioClip popBossSound;

	protected int hitsToDamageCar = 6;

	protected float timeBetweenTriggers = 0.5f;

	protected BossScript boss;

	protected int hits;

	protected bool recentlyTriggered;

	protected float recentlyTriggeredCooldownTimer;

	protected Vector3[] CAR_BUMPER_POS = new Vector3[2]
	{
		new Vector3(-0.302f, -0.236f, -0.0001f),
		new Vector3(-0.386f, -0.337f, -0.0001f)
	};

	protected Vector3[] CAR_DOOR_POS = new Vector3[2]
	{
		new Vector3(0.655f, 0.0835f, -0.0001f),
		new Vector3(0.665f, 0.0281f, -0.0001f)
	};

	protected Vector3[] CAR_HOOD_POS = new Vector3[2]
	{
		new Vector3(-0.146f, 0.2f, -0.0001f),
		new Vector3(-0.165f, 0.362f, -0.0001f)
	};

	protected Vector3[] CAR_WHEEL_POS = new Vector3[3]
	{
		new Vector3(0.421f, -0.139f, -0.0001f),
		new Vector3(0.388f, -0.147f, -0.0001f),
		new Vector3(0.388f, -0.147f, -0.0001f)
	};

	protected Vector3 ENGINE_SPARK_PS_POS = new Vector3(-0.309f, 0.127f, -0.001f);

	protected float HITCHANCE_GUNS = 0.3f;

	protected float HITCHANCE_MELEE = 0.5f;

	protected float HITCHANCE_EXPLOSIVES = 0.7f;

	protected Color COLOR_CHARRED = new Color(0.5f, 0.5f, 0.5f, 1f);

	private int[] currentDmgLevel = new int[7] { 1, 1, 1, 1, 0, 1, 1 };

	private int[] maxDmgLevel = new int[7] { 3, 3, 3, 4, 2, 4, 4 };

	private int partsRemaining = 7;

	private bool carDestroyed;

	protected void Update()
	{
		if (recentlyTriggered)
		{
			if (recentlyTriggeredCooldownTimer > 0f)
			{
				recentlyTriggeredCooldownTimer -= Time.deltaTime;
			}
			else
			{
				recentlyTriggered = false;
			}
		}
		if (boss == null)
		{
			boss = PlayScene.instance.GetBoss();
		}
	}

	protected void OnTriggerEnter(Collider iCollider)
	{
		if (canFlattenBoss && iCollider.gameObject.tag == GHConst.TAG_BODY_PART && !boss.IsBeingDragged())
		{
			canFlattenBoss = false;
			boss.FlattenBoss(3f);
			if (boss.bossState == BossState.Flatten)
			{
				StartCoroutine(playPopSound(3f));
				boss.PlaySurpriseAction();
				boss.transform.position = new Vector3(0f, PlayScene.instance.GetCurrentStage().transform.position.y - 0.5f, 1f);
			}
		}
		if (!recentlyTriggered)
		{
			if (iCollider.GetComponent<GunWeaponScript>() != null && Random.value < HITCHANCE_GUNS)
			{
				createCarHitPS(iCollider.GetComponent<GunWeaponScript>().transform.position);
				hitCar(1);
				StartCoroutine(shakeCar(iCollider.transform.position, tiltSideways: true));
			}
			else if (iCollider.GetComponent<MeleeWeaponScript>() != null && Random.value < HITCHANCE_MELEE)
			{
				createCarHitPS(iCollider.GetComponent<MeleeWeaponScript>().transform.position);
				hitCar(1);
				StartCoroutine(shakeCar(iCollider.transform.position, tiltSideways: true));
			}
		}
	}

	protected void OnTriggerStay(Collider iCollider)
	{
		if (!recentlyTriggered && iCollider.GetComponent<BGEWeaponScript>() != null && iCollider.GetComponent<BGEWeaponScript>().isBGEPunching())
		{
			createCarHitPS(iCollider.GetComponent<BGEWeaponScript>().transform.Find("BoxingGlovePrefab").transform.position);
			hitCar(1);
			recentlyTriggeredCooldownTimer += Random.Range(0.5f, 1f);
			StartCoroutine(shakeCar(iCollider.transform.position, tiltSideways: true));
		}
	}

	protected IEnumerator playPopSound(float time)
	{
		yield return new WaitForSeconds(time);
		if (popBossSound != null)
		{
			GHTool.PlaySound(popBossSound);
		}
	}

	public override void DetonateNow()
	{
		if (!recentlyTriggered && !(Random.value > HITCHANCE_EXPLOSIVES))
		{
			hitCar(2);
			StartCoroutine(shakeCar(Vector3.zero, tiltSideways: false));
			createCarHitPS(base.gameObject.transform.position + new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(-0.2f, 0.2f), -1f));
		}
	}

	protected IEnumerator shakeCar(Vector3 position, bool tiltSideways)
	{
		base.transform.localPosition += new Vector3(0f, 0.005f, 0f);
		yield return new WaitForSeconds(0.03f);
		base.transform.localPosition -= new Vector3(0f, 0.005f, 0f);
	}

	protected void createCarHitPS(Vector3 position)
	{
		if (carHitPS != null)
		{
			PlayScene.instance.InstantiateManagedGO(carHitPS, position, Quaternion.identity);
		}
	}

	protected void hitCar(int iHits)
	{
		hits += iHits;
		if (hitCarSounds != null)
		{
			GHTool.PlaySound(hitCarSounds[Random.Range(0, hitCarSounds.Length)], base.transform.position);
		}
		recentlyTriggered = true;
		recentlyTriggeredCooldownTimer = timeBetweenTriggers;
		if (hits < hitsToDamageCar)
		{
			return;
		}
		hits = 0;
		if (partsRemaining > 0)
		{
			bool flag = false;
			int num = 0;
			while (!flag)
			{
				num = Random.Range(0, 7);
				if (currentDmgLevel[num] < maxDmgLevel[num])
				{
					currentDmgLevel[num]++;
					if (currentDmgLevel[num] == maxDmgLevel[num])
					{
						partsRemaining--;
					}
					flag = true;
				}
			}
			if (num == 0 && Bumper != null)
			{
				Bumper.GetComponent<tk2dSprite>().spriteId = Bumper.GetComponent<tk2dSprite>().GetSpriteIdByName("GarageCarBumper0" + currentDmgLevel[num]);
				Bumper.transform.localPosition = CAR_BUMPER_POS[currentDmgLevel[num] - 2];
				if (currentDmgLevel[num] == 2)
				{
					Bumper.rigidbody.isKinematic = false;
				}
				else if (currentDmgLevel[num] == 3)
				{
					Object.Destroy(Bumper.GetComponent<FixedJoint>());
					Bumper.transform.position += new Vector3(0f, 0f, -1f);
					Bumper.rigidbody.AddForce(Random.Range(-2f, 2f), 4f, 0f, ForceMode.VelocityChange);
					Bumper.rigidbody.AddTorque(0f, 0f, Random.Range(-10f, 10f), ForceMode.VelocityChange);
					Bumper.AddComponent<destroyThisTimed>().destroyTime = 5f;
				}
			}
			else if (num == 1 && Door != null)
			{
				Door.GetComponent<tk2dSprite>().spriteId = Door.GetComponent<tk2dSprite>().GetSpriteIdByName("GarageCarDoor0" + currentDmgLevel[num]);
				Door.transform.localPosition = CAR_DOOR_POS[currentDmgLevel[num] - 2];
			}
			else if (num == 2 && Headlights != null)
			{
				Headlights.GetComponent<tk2dSprite>().spriteId = Headlights.GetComponent<tk2dSprite>().GetSpriteIdByName("GarageCarLights0" + currentDmgLevel[num]);
				if (currentDmgLevel[num] == 3)
				{
					if (LeftHeadLight != null)
					{
						LeftHeadLight.GetComponent<tk2dSprite>().color = new Color(1f, 1f, 1f, 1f);
						LeftHeadLight.transform.Find("Joint").GetComponent<ConfigurableJoint>().angularZMotion = ConfigurableJointMotion.Free;
					}
					if (RightHeadLight != null)
					{
						RightHeadLight.GetComponent<tk2dSprite>().color = new Color(1f, 1f, 1f, 1f);
						RightHeadLight.transform.Find("Joint").GetComponent<ConfigurableJoint>().angularZMotion = ConfigurableJointMotion.Free;
					}
				}
			}
			else if (num == 3 && Hood != null)
			{
				if (currentDmgLevel[num] != 4)
				{
					Hood.GetComponent<tk2dSprite>().spriteId = Hood.GetComponent<tk2dSprite>().GetSpriteIdByName("GarageCarHood0" + currentDmgLevel[num]);
					Hood.transform.localPosition = CAR_HOOD_POS[currentDmgLevel[num] - 2];
				}
				if (currentDmgLevel[num] == 3 && HoodJoint != null)
				{
					Hood.AddComponent<FixedJoint>().connectedBody = HoodJoint.rigidbody;
					Hood.rigidbody.isKinematic = false;
				}
				else if (currentDmgLevel[num] == 4)
				{
					GameObject gameObject = null;
					if (EngineSparkPS != null)
					{
						gameObject = Object.Instantiate(EngineSparkPS, GHConst.POS_OFF_SCREEN, Quaternion.identity) as GameObject;
					}
					if (gameObject != null)
					{
						gameObject.transform.parent = base.transform;
						gameObject.transform.localPosition = ENGINE_SPARK_PS_POS;
					}
					Object.Destroy(Hood.GetComponent<FixedJoint>());
					Hood.transform.position += new Vector3(0f, 0f, -1f);
					Hood.rigidbody.AddForce(Random.Range(-2f, 2f), 4f, 0f, ForceMode.VelocityChange);
					Hood.rigidbody.AddTorque(0f, 0f, Random.Range(-10f, 10f), ForceMode.VelocityChange);
					Hood.AddComponent<destroyThisTimed>().destroyTime = 5f;
				}
			}
			else if (num == 4 && Scratches != null)
			{
				Scratches.GetComponent<tk2dSprite>().spriteId = Scratches.GetComponent<tk2dSprite>().GetSpriteIdByName("GarageCarScratch0" + currentDmgLevel[num]);
			}
			else if (num == 5 && Wheel != null)
			{
				Wheel.GetComponent<tk2dSprite>().spriteId = Wheel.GetComponent<tk2dSprite>().GetSpriteIdByName("GarageCarWheel0" + currentDmgLevel[num]);
				Wheel.transform.localPosition = CAR_WHEEL_POS[currentDmgLevel[num] - 2];
				if (currentDmgLevel[num] == 3 && WheelPlate != null)
				{
					GameObject gameObject2 = Object.Instantiate(WheelPlate, GHConst.POS_OFF_SCREEN, Quaternion.identity) as GameObject;
					if (gameObject2 != null)
					{
						gameObject2.transform.position = Wheel.transform.position + new Vector3(0f, 0f, -1f);
						gameObject2.rigidbody.AddForce(Random.Range(1f, 2f), 4f, 0f, ForceMode.VelocityChange);
						gameObject2.rigidbody.AddTorque(0f, 0f, Random.Range(5f, 10f), ForceMode.VelocityChange);
						gameObject2.AddComponent<destroyThisTimed>().destroyTime = 5f;
					}
				}
				else if (currentDmgLevel[num] == 4)
				{
					Wheel.AddComponent<Rigidbody>();
					Wheel.transform.position += new Vector3(0f, 0f, -1f);
					Wheel.rigidbody.AddForce(Random.Range(1f, 2f), 4f, 0f, ForceMode.VelocityChange);
					Wheel.rigidbody.AddTorque(0f, 0f, Random.Range(5f, 10f), ForceMode.VelocityChange);
					Wheel.AddComponent<destroyThisTimed>().destroyTime = 5f;
				}
			}
			else
			{
				if (num != 6 || !(Window != null))
				{
					return;
				}
				if (glassBreakSound != null)
				{
					GHTool.PlaySound(glassBreakSound);
				}
				if (currentDmgLevel[num] > 2 && glassPrefab != null)
				{
					for (int i = 0; i < 3; i++)
					{
						GameObject gameObject3 = PlayScene.instance.InstantiateManagedGO(glassPrefab, Window.transform.position, Quaternion.identity);
						if (gameObject3 != null)
						{
							gameObject3.transform.position += new Vector3(0f, 0f, -1f);
							gameObject3.GetComponent<tk2dSprite>().spriteId = gameObject3.GetComponent<tk2dSprite>().GetSpriteIdByName("GarageCarGlass0" + Random.Range(1, 5));
							gameObject3.rigidbody.AddForce(Random.Range(-2f, 2f), 4f, 0f, ForceMode.VelocityChange);
							gameObject3.rigidbody.AddTorque(0f, 0f, Random.Range(-10f, 10f), ForceMode.VelocityChange);
							gameObject3.AddComponent<destroyThisTimed>().destroyTime = 5f;
						}
					}
				}
				Window.GetComponent<tk2dSprite>().spriteId = Window.GetComponent<tk2dSprite>().GetSpriteIdByName("GarageCarWindow0" + currentDmgLevel[num]);
			}
		}
		else if (!carDestroyed)
		{
			carDestroyed = true;
			if (carExplosionPS != null)
			{
				Object.Instantiate(carExplosionPS, base.transform.position, Quaternion.identity);
			}
			if (Headlights != null)
			{
				Headlights.GetComponent<tk2dSprite>().color = COLOR_CHARRED;
			}
			if (Door != null)
			{
				Door.GetComponent<tk2dSprite>().color = COLOR_CHARRED;
			}
			GetComponent<tk2dSprite>().color = COLOR_CHARRED;
		}
		else if (flyingPiecePrefab != null && Random.value < 0.5f)
		{
			GameObject gameObject4 = PlayScene.instance.InstantiateManagedGO(flyingPiecePrefab, base.transform.position + new Vector3(0f, 0f, -1f), Quaternion.identity);
			if (gameObject4 != null)
			{
				gameObject4.transform.position += CAR_HOOD_POS[0];
				gameObject4.transform.position += new Vector3(0f, 0f, -1f);
				gameObject4.GetComponent<tk2dSprite>().spriteId = gameObject4.GetComponent<tk2dSprite>().GetSpriteIdByName("GarageCarFlyingPiece0" + Random.Range(1, 3));
				gameObject4.rigidbody.AddForce(Random.Range(-2f, 2f), 2f, 0f, ForceMode.VelocityChange);
				gameObject4.rigidbody.AddTorque(0f, 0f, Random.Range(-10f, 10f), ForceMode.VelocityChange);
				gameObject4.AddComponent<destroyThisTimed>().destroyTime = 5f;
			}
		}
	}
}
