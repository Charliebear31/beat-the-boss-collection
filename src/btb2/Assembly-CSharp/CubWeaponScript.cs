using System.Collections;
using UnityEngine;

public class CubWeaponScript : MeleeWeaponScript
{
	public WeaponID[] AcceptedWeaponIDs;

	public GameObject gunJoint;

	public Transform mouth;

	public GameObject shovel;

	private BossScript boss;

	public float[] betweenStep;

	public float stepAmount = 1.25f;

	public int numOfStepsMin = 10;

	public int numOfStepsMax = 20;

	private int numOfSteps;

	private int currentStep;

	private bool dirRight = true;

	private float lastPosX;

	public string shovelUpImage;

	public string shovelDownImage;

	public float shovelForce;

	public float shovelForceObj;

	public AudioClip flipSound;

	public GameObject[] bars;

	private int barCount;

	public GameObject garbageBox;

	public Transform garbageSpot;

	private int[] garbageImagesID = new int[6];

	private tk2dSpriteCollectionData[] garbageCollectionID = new tk2dSpriteCollectionData[6];

	private GameObject[] CollectedGOs = new GameObject[6];

	public float[] eatTime;

	private bool isFlipping;

	private bool isEating;

	private bool isShooting;

	public AudioClip barAddSound;

	public AudioClip cubePopSound;

	public AudioClip eatItemSound;

	public AudioClip blowUpSound;

	protected override void Awake()
	{
		base.Awake();
	}

	protected override void Start()
	{
		base.Start();
		base.transform.rotation = Quaternion.identity;
		boss = PlayScene.instance.GetCurrentBoss();
		GameObject[] array = bars;
		foreach (GameObject gameObject in array)
		{
			gameObject.SetActive(value: false);
		}
		numOfSteps = Random.Range(numOfStepsMin, numOfStepsMax);
		StartCoroutine(WalkAround());
	}

	protected override void Update()
	{
		base.Update();
		AimAtBoss();
	}

	protected void AimAtBoss()
	{
		if (gunJoint != null)
		{
			if (boss == null)
			{
				boss = PlayScene.instance.GetCurrentBoss();
			}
			Vector3 forward = boss.head.transform.position - gunJoint.transform.position;
			if (!dirRight)
			{
				forward.x *= -1f;
				Vector3 localScale = base.transform.localScale;
				Vector3 localScale2 = localScale;
				localScale2.x *= -1f;
				base.transform.localScale = localScale2;
				Quaternion rotation = Quaternion.LookRotation(forward, new Vector3(0f, 0f, -1f));
				rotation.x = 0f;
				rotation.y = 0f;
				gunJoint.transform.rotation = rotation;
				base.transform.localScale = localScale;
			}
			else
			{
				Quaternion rotation2 = Quaternion.LookRotation(forward, new Vector3(0f, 0f, -1f));
				rotation2.x = 0f;
				rotation2.y = 0f;
				gunJoint.transform.rotation = rotation2;
			}
		}
	}

	private IEnumerator FireAtBossEnum()
	{
		isShooting = true;
		yield return new WaitForSeconds(0.5f);
		GameObject[] array = bars;
		foreach (GameObject bar in array)
		{
			bar.SetActive(value: false);
		}
		StartCoroutine(ShootBullets());
	}

	private IEnumerator ShootBullets()
	{
		for (int i = 0; i < 6; i++)
		{
			Vector3 aimPosition = boss.head.transform.position - gunJoint.transform.position;
			GameObject newMissile = WeaponManagerHandler.InstantiateWeapon(CollectedGOs[i], gunJoint.transform.position);
			newMissile.rigidbody.AddForce(aimPosition.normalized * 10f * newMissile.rigidbody.mass, ForceMode.Impulse);
			yield return new WaitForSeconds(0.2f);
		}
		isShooting = false;
	}

	private void FlipperUp(bool withSound)
	{
		isFlipping = true;
		GHTool.SwitchImageTo(shovel, shovelUpImage);
		if (withSound)
		{
			GHTool.PlaySound(flipSound, base.transform.position);
		}
		StartCoroutine(FlipperDownEnum());
	}

	private IEnumerator FlipperDownEnum()
	{
		yield return new WaitForSeconds(0.5f);
		GHTool.SwitchImageTo(shovel, shovelDownImage);
		yield return new WaitForSeconds(0.25f);
		isFlipping = false;
	}

	private void ApplyForceToBoss()
	{
		if (boss == null)
		{
			boss = PlayScene.instance.GetCurrentBoss();
		}
		boss.body.rigidbody.AddForce(Random.Range(-50, 50), shovelForce, 0f, ForceMode.Impulse);
	}

	private IEnumerator EatItemEnum(WeaponScript iWeaponScript)
	{
		isEating = true;
		bool canEat = false;
		for (int i = 0; i < AcceptedWeaponIDs.Length; i++)
		{
			if (iWeaponScript.weaponID == AcceptedWeaponIDs[i])
			{
				canEat = true;
			}
		}
		if (canEat && iWeaponScript != null)
		{
			if (barCount < 6)
			{
				CollectedGOs[barCount] = GetWeaponPrefab(iWeaponScript.gameObject);
				if ((bool)iWeaponScript.gameObject.GetComponent<tk2dSprite>())
				{
					garbageImagesID[barCount] = iWeaponScript.gameObject.GetComponent<tk2dSprite>().spriteId;
					garbageCollectionID[barCount] = iWeaponScript.gameObject.GetComponent<tk2dSprite>().Collection;
				}
			}
			GHTool.MoveTo(iWeaponScript.gameObject, mouth.position, eatTime[base.weaponLevelInInt]);
			GHTool.ScaleTo(iWeaponScript.gameObject, Vector3.zero, eatTime[base.weaponLevelInInt]);
			GHTool.PlaySound(eatItemSound, base.transform.position);
			yield return new WaitForSeconds(eatTime[base.weaponLevelInInt] * 0.25f);
			FlipperUp(withSound: false);
			yield return new WaitForSeconds(eatTime[base.weaponLevelInInt] * 0.75f);
			if (iWeaponScript != null)
			{
				Object.Destroy(iWeaponScript.gameObject);
			}
			AddBar();
		}
		else if (iWeaponScript.gameObject.tag != GHConst.TAG_WALL && (bool)iWeaponScript.gameObject.rigidbody)
		{
			FlipperUp(withSound: true);
			iWeaponScript.gameObject.rigidbody.AddForce(Random.Range(-50, 50), shovelForceObj * iWeaponScript.gameObject.rigidbody.mass, 0f, ForceMode.Impulse);
		}
		isEating = false;
	}

	private void PopOutBox()
	{
		GameObject gameObject = Object.Instantiate(garbageBox) as GameObject;
		if ((bool)gameObject.GetComponent<CubGarbageBox>())
		{
			gameObject.GetComponent<CubGarbageBox>().SetGarbageImages(garbageImagesID, garbageCollectionID);
		}
		Vector3 position = garbageSpot.position;
		gameObject.transform.position = position;
		Vector3 zero = Vector3.zero;
		gameObject.rigidbody.AddForce(zero * gameObject.rigidbody.mass, ForceMode.Impulse);
		GHTool.PlaySound(cubePopSound, base.transform.position);
	}

	protected IEnumerator WalkAround()
	{
		while (true)
		{
			yield return new WaitForSeconds(betweenStep[base.weaponLevelInInt] / 2f);
			if ((double)Mathf.Abs(lastPosX - base.transform.position.x) < 0.001)
			{
				currentStep = numOfSteps;
			}
			lastPosX = base.transform.position.x;
			if (currentStep >= numOfSteps)
			{
				SwitchDirection();
				currentStep = 0;
				numOfSteps = Random.Range(numOfStepsMin, numOfStepsMax);
			}
			yield return new WaitForSeconds(betweenStep[base.weaponLevelInInt] / 2f);
			float push = stepAmount;
			if (!dirRight)
			{
				push *= -1f;
			}
			base.transform.rigidbody.velocity = new Vector3(push, 0f, 0f);
			currentStep++;
		}
	}

	protected void SwitchDirection()
	{
		Vector3 localScale = base.transform.localScale;
		localScale.x *= -1f;
		base.transform.localScale = localScale;
		dirRight = !dirRight;
	}

	private void AddBar()
	{
		barCount++;
		if (barCount > bars.Length)
		{
			barCount = 0;
			StartCoroutine(FireAtBossEnum());
			PopOutBox();
		}
		else
		{
			GHTool.PlaySound(barAddSound, base.transform.position, 0.1f);
			bars[barCount - 1].SetActive(value: true);
		}
	}

	public static GameObject GetWeaponPrefab(GameObject iGO)
	{
		string text = iGO.name;
		string empty = string.Empty;
		GameObject gameObject = null;
		if (text.Contains("("))
		{
			int length = text.IndexOf("(");
			empty = "Weapons/" + text.Substring(0, length);
		}
		else
		{
			empty = "Weapons/" + text;
		}
		MonoBehaviour.print(empty);
		return Resources.Load(empty) as GameObject;
	}

	public override void WeaponAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		base.WeaponAction(iTouchedGO, iBeganPos, iEndedPos, iTouchType);
	}

	protected void OnCollisionStay(Collision iCollision)
	{
		if (iCollision.contacts.Length >= 1 && iCollision.contacts[0].thisCollider.name == "Shovel" && !isShooting && !isFlipping && !isEating)
		{
			if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
			{
				FlipperUp(withSound: true);
				ApplyForceToBoss();
			}
			else if ((bool)iCollision.gameObject.GetComponent<WeaponScript>())
			{
				StartCoroutine(EatItemEnum(iCollision.gameObject.GetComponent<WeaponScript>()));
			}
		}
	}
}
