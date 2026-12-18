using UnityEngine;

public class SantaStrikeSantaScript : WeaponScript
{
	public float explosionCoolDownTime = 0.2f;

	protected float explosionCoolDownTimer;

	public Vector3 planeStartPosition = Vector3.zero;

	public Vector3 planeEndPosition = Vector3.one;

	public float planeDriveTime = 2.5f;

	protected bool directionFlag;

	public AudioClip hohohoSound;

	protected GameObject PlaneWeaponController;

	public GameObject missleToLaunchPrefab;

	public GameObject missleToStraightShootPrefab;

	public GameObject missileToHomingPrefab;

	public GameObject[] missileToCarpetBombPrefab;

	public float chanceToCarpetBombOther = 0.1f;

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
		currentLevel = GameController.instance.GetAllWeaponLevels()[143];
		if (creationSounds.Length > 0)
		{
			GHUtility.PlaySound(creationSounds[Random.Range(0, creationSounds.Length)]);
		}
	}

	public virtual void InitializePlane(Vector3 target, AirStrikeAttackMode attackMode)
	{
		planeStartPosition.z = -0.54f;
		planeEndPosition.z = -0.54f;
		planeEndPosition.y += Random.value - 0.5f;
		planeStartPosition.y += Random.value - 0.5f;
		planeDriveTime -= Random.value * 0.25f;
		targetPosition = target;
		this.attackMode = attackMode;
		if (this.attackMode == AirStrikeAttackMode.homing)
		{
			targetPosition = (planeStartPosition + planeEndPosition) * 0.5f;
		}
		if (attackMode == AirStrikeAttackMode.carpetBomb)
		{
			if (Random.value < chanceToCarpetBombOther)
			{
				carpetBombToBomb = Random.Range(1, missileToCarpetBombPrefab.Length);
			}
			else
			{
				carpetBombToBomb = 0;
			}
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
				if (hohohoSound != null)
				{
					GHUtility.PlaySound(hohohoSound, base.transform.position);
				}
				if (attackMode == AirStrikeAttackMode.drop)
				{
					num = (currentLevel + 1) * 2;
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
							if (gameObject.GetComponent<WeaponScript>() != null)
							{
								MonoBehaviour.print("WOWOWOWOW" + GameController.instance.GetWeaponLevel(WeaponType.SantaStrike));
								gameObject.GetComponent<WeaponScript>().SetLevel(GameController.instance.GetWeaponLevel(WeaponType.SantaStrike));
							}
						}
					}
				}
				else if (attackMode == AirStrikeAttackMode.homing)
				{
					num = 1;
					MonoBehaviour.print("firing " + num + "Missiles");
					position.z += 0.05f;
					position.y -= 0.5f;
					position.x += ((!directionFlag) ? (-2) : 2);
					if (missileToHomingPrefab != null)
					{
						for (int j = 0; j < num; j++)
						{
							GameObject gameObject2 = Object.Instantiate(missileToHomingPrefab, position, (!directionFlag) ? Quaternion.AngleAxis(90f, Vector3.forward) : Quaternion.AngleAxis(-90f, Vector3.forward)) as GameObject;
							position += vector;
							if (gameObject2.GetComponent<WeaponScript>() != null)
							{
								gameObject2.GetComponent<WeaponScript>().SetLevel(GameController.instance.GetWeaponLevel(WeaponType.SantaStrike));
								MonoBehaviour.print("missle level : " + gameObject2.GetComponent<WeaponScript>().currentLevel);
							}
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
				SantaStrikeWeaponScript component = PlaneWeaponController.GetComponent<SantaStrikeWeaponScript>();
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
				SantaStrikeWeaponScript component2 = PlaneWeaponController.GetComponent<SantaStrikeWeaponScript>();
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
