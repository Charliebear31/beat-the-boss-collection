using UnityEngine;

public class AirStrikeSpawnedPlaneWeaponScript : WeaponScript
{
	public float explosionCoolDownTime = 0.2f;

	protected float explosionCoolDownTimer;

	public Vector3 planeStartPosition = Vector3.zero;

	public Vector3 planeEndPosition = Vector3.one;

	public float planeDriveTime = 2.5f;

	protected bool directionFlag;

	protected GameObject PlaneWeaponController;

	public Color[] randomColoursBody;

	public float[] randomColourBodyPercentage;

	public Color[] randomColoursFlair;

	public float[] randomColourFlairPercentage;

	public GameObject missleToLaunchPrefab;

	public GameObject missleToStraightShootPrefab;

	public GameObject missileToHomingPrefab;

	public GameObject[] missileToCarpetBombPrefab;

	private Vector3 targetPosition = Vector3.zero;

	private bool hasFiredMissiles;

	private AirStrikeAttackMode attackMode = AirStrikeAttackMode.drop;

	public float carpetBombDelayTime = 0.5f;

	private float carpetBombDelayTimer;

	private bool canDropBombs;

	private int carpetBombToBomb;

	protected override void Start()
	{
		base.Start();
		currentLevel = GameController.instance.GetAllWeaponLevels()[90];
		if (creationSounds.Length > 0)
		{
			GHUtility.PlaySound(creationSounds[Random.Range(0, creationSounds.Length)]);
		}
		if (randomColoursBody != null && randomColourBodyPercentage != null)
		{
			float value = Random.value;
			float num = 0f;
			for (int i = 0; i < randomColourBodyPercentage.Length; i++)
			{
				num += randomColourBodyPercentage[i];
				if (value <= num)
				{
					GetComponent<tk2dSprite>().color = randomColoursBody[i];
					break;
				}
			}
		}
		if (randomColoursFlair == null || randomColourFlairPercentage == null)
		{
			return;
		}
		float value2 = Random.value;
		float num2 = 0f;
		for (int j = 0; j < randomColourFlairPercentage.Length; j++)
		{
			num2 += randomColourFlairPercentage[j];
			if (!(value2 <= num2))
			{
				continue;
			}
			tk2dSprite[] componentsInChildren = GetComponentsInChildren<tk2dSprite>();
			tk2dSprite[] array = componentsInChildren;
			foreach (tk2dSprite tk2dSprite2 in array)
			{
				if (tk2dSprite2.gameObject.name == "Flair")
				{
					tk2dSprite2.color = randomColoursFlair[j];
				}
			}
			break;
		}
	}

	public virtual void InitializePlane(Vector3 target, AirStrikeAttackMode attackMode)
	{
		planeStartPosition.z = -0.54f;
		planeEndPosition.z = -0.54f;
		planeEndPosition.y += Random.value - 0.5f;
		planeStartPosition.y += Random.value - 0.5f;
		planeDriveTime -= Random.value;
		targetPosition = target;
		this.attackMode = attackMode;
		if (this.attackMode == AirStrikeAttackMode.homing)
		{
			targetPosition = (planeStartPosition + planeEndPosition) * 0.5f;
		}
		if (attackMode == AirStrikeAttackMode.carpetBomb)
		{
			carpetBombToBomb = Random.Range(0, missileToCarpetBombPrefab.Length);
		}
		if (attackMode == AirStrikeAttackMode.straightShot)
		{
			if (targetPosition.x >= 0f)
			{
				Vector3 localScale = base.transform.localScale;
				localScale.x *= -1f;
				base.transform.localScale = localScale;
				base.transform.position = planeEndPosition;
				GHUtility.MoveTo(base.gameObject, planeStartPosition, planeDriveTime);
				directionFlag = true;
			}
			else
			{
				base.transform.position = planeStartPosition;
				GHUtility.MoveTo(base.gameObject, planeEndPosition, planeDriveTime);
				directionFlag = false;
			}
		}
		else if (Random.Range(0, 2) < 1)
		{
			Vector3 localScale2 = base.transform.localScale;
			localScale2.x *= -1f;
			base.transform.localScale = localScale2;
			base.transform.position = planeEndPosition;
			GHUtility.MoveTo(base.gameObject, planeStartPosition, planeDriveTime);
			directionFlag = true;
		}
		else
		{
			base.transform.position = planeStartPosition;
			GHUtility.MoveTo(base.gameObject, planeEndPosition, planeDriveTime);
			directionFlag = false;
		}
	}

	protected override void Update()
	{
		base.Update();
		if (attackMode == AirStrikeAttackMode.drop || attackMode == AirStrikeAttackMode.homing)
		{
			if ((int)(base.transform.position + ((!directionFlag) ? Vector3.left : Vector3.right)).x == (int)targetPosition.x && !hasFiredMissiles)
			{
				int num = 0;
				Vector3 position = base.transform.position;
				Vector3 vector = Vector3.right * 0.7f;
				if (attackMode == AirStrikeAttackMode.drop)
				{
					num = currentLevel + 3;
					position += ((!directionFlag) ? Vector3.left : Vector3.right);
					position.z += 0.3f;
					position.y -= 0.3f;
					position -= vector * ((float)(num - 3) * 0.5f + 1f);
					if (missleToLaunchPrefab != null)
					{
						for (int i = 0; i < num; i++)
						{
							GameObject gameObject = Object.Instantiate(missleToLaunchPrefab, position, (!directionFlag) ? Quaternion.AngleAxis(90f, Vector3.forward) : Quaternion.AngleAxis(-90f, Vector3.forward)) as GameObject;
							gameObject.rigidbody.AddForce(1000f * ((!directionFlag) ? Vector3.left : Vector3.right));
							gameObject.rigidbody.AddTorque(80f * ((!directionFlag) ? Vector3.forward : Vector3.back));
							position += vector;
						}
					}
				}
				else if (attackMode == AirStrikeAttackMode.homing)
				{
					num = 1;
					position.z += 0.05f;
					position.y -= 0.5f;
					position.x += ((!directionFlag) ? (-2) : 2);
					if (missileToHomingPrefab != null)
					{
						for (int j = 0; j < num; j++)
						{
							GameObject gameObject2 = Object.Instantiate(missileToHomingPrefab, position, (!directionFlag) ? Quaternion.AngleAxis(90f, Vector3.forward) : Quaternion.AngleAxis(-90f, Vector3.forward)) as GameObject;
							position += vector;
						}
					}
				}
				hasFiredMissiles = true;
			}
		}
		else if (attackMode == AirStrikeAttackMode.straightShot)
		{
			if ((int)(base.transform.position + ((!directionFlag) ? Vector3.left : Vector3.right)).x == 0 && !hasFiredMissiles)
			{
				Vector3 position2 = base.transform.position;
				position2.z += 0.05f;
				position2.y -= 0.5f;
				GameObject gameObject3 = Object.Instantiate(missleToStraightShootPrefab, position2, (!directionFlag) ? Quaternion.AngleAxis(90f, Vector3.forward) : Quaternion.AngleAxis(-90f, Vector3.forward)) as GameObject;
				gameObject3.GetComponent<ArrowWeaponScript>().InitialLaunch(targetPosition, 200f);
				hasFiredMissiles = true;
			}
		}
		else if (attackMode == AirStrikeAttackMode.carpetBomb)
		{
			carpetBombDelayTimer -= Time.deltaTime;
			if (carpetBombDelayTimer <= 0f)
			{
				if (missileToCarpetBombPrefab != null && canDropBombs)
				{
					Vector3 position3 = base.transform.position;
					position3.z += 0.05f;
					GameObject gameObject4 = Object.Instantiate(missileToCarpetBombPrefab[carpetBombToBomb], position3, Quaternion.identity) as GameObject;
				}
				carpetBombDelayTimer = carpetBombDelayTime;
				Collider[] array = Physics.OverlapSphere(base.transform.position, 0.25f);
				canDropBombs = true;
				Collider[] array2 = array;
				foreach (Collider collider in array2)
				{
					if (collider.gameObject.tag == "Wall" && collider.gameObject.name != "Top Wall")
					{
						canDropBombs = false;
					}
				}
			}
		}
		if (base.transform.position == planeEndPosition && !directionFlag)
		{
			if (PlaneWeaponController != null)
			{
				AirStrikeWeaponScript component = PlaneWeaponController.GetComponent<AirStrikeWeaponScript>();
				component.SafeRemoveOldPlane();
				Object.DestroyObject(base.gameObject);
			}
			else
			{
				Object.DestroyObject(base.gameObject);
			}
		}
		else if (base.transform.position == planeStartPosition && directionFlag)
		{
			if (PlaneWeaponController != null)
			{
				AirStrikeWeaponScript component2 = PlaneWeaponController.GetComponent<AirStrikeWeaponScript>();
				component2.SafeRemoveOldPlane();
				Object.DestroyObject(base.gameObject);
			}
			else
			{
				Object.DestroyObject(base.gameObject);
			}
		}
	}

	public void setPlaneWeaponController(GameObject iPlaneControllerGO)
	{
		PlaneWeaponController = iPlaneControllerGO;
	}
}
