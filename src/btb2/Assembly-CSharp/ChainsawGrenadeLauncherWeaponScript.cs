using System.Collections;
using UnityEngine;

public class ChainsawGrenadeLauncherWeaponScript : PointTowardsBossActionMeleeWeapon
{
	private bool isRevvedUp;

	public float timeToRevUp = 0.5f;

	public float[] timeToRevDownByLevel = new float[2] { 2f, 4.5f };

	private bool firstGrab = true;

	public AudioClip onSound;

	public AudioClip offSound;

	private int hitCount;

	private bool isRatedR;

	public float[] betweenShotsTime = new float[2] { 0.5f, 0.4f };

	public float minDistanceToShoot = 0.5f;

	public GameObject prefabToShoot;

	private float betweenShotsTimer;

	public Transform muzzle;

	public float launchForce = 250f;

	public GameObject muzzleFlashPS;

	public GameObject loader;

	public AudioClip reloadSound;

	public GameObject bloodPrefab;

	public string bloodStringName;

	private int bloodLevel;

	protected override void Start()
	{
		base.Start();
		stopBlades();
		if (GameModel.IsRatedR())
		{
			isRatedR = true;
		}
	}

	protected override void Update()
	{
		base.Update();
		betweenShotsTimer -= Time.deltaTime;
	}

	protected override void OnDragBegin()
	{
		base.OnDragBegin();
		if (firstGrab)
		{
			firstGrab = false;
			if (onSound != null)
			{
				GHTool.PlaySound(onSound);
			}
			startBlades();
			StartCoroutine(revUpEnum(timeToRevUp));
		}
		else
		{
			StopAllCoroutines();
		}
	}

	protected override void OnDragMoved()
	{
		base.OnDragMoved();
		Vector3 vector = PlayScene.instance.GetBoss().head.transform.position - base.transform.position;
		if (vector.sqrMagnitude > minDistanceToShoot)
		{
			float z = base.transform.rotation.eulerAngles.z;
			float num = 0f;
			if (onRight)
			{
				num = Mathf.Abs(z - 270f);
				z += num * (vector.sqrMagnitude / 8f);
			}
			else
			{
				num = Mathf.Abs(z - 90f);
				z += (0f - num) * (vector.sqrMagnitude / 8f);
			}
			Vector3 zero = Vector3.zero;
			zero.z = z;
			base.transform.rotation = Quaternion.Euler(zero);
		}
		doShot();
	}

	private void doShot()
	{
		if (!(betweenShotsTimer <= 0f) || !((PlayScene.instance.GetBoss().head.transform.position - base.transform.position).sqrMagnitude > minDistanceToShoot) || !(prefabToShoot != null) || !(muzzle != null))
		{
			return;
		}
		GameObject gameObject = WeaponManagerHandler.InstantiateWeapon(prefabToShoot, muzzle.position);
		WeaponScript component = gameObject.GetComponent<WeaponScript>();
		if (gameObject != null)
		{
			if (muzzleFlashPS != null)
			{
				PlayScene.instance.InstantiateManagedGO(muzzleFlashPS, muzzle.transform.position, base.transform.rotation);
			}
			gameObject.transform.rotation = muzzle.transform.rotation;
			component.InitWeaponScript(muzzle.transform.position, base.weaponLevelInInt);
			gameObject.rigidbody.AddForce(muzzle.transform.rotation * Vector3.up * launchForce, ForceMode.Acceleration);
			betweenShotsTimer = betweenShotsTime[base.weaponLevelInInt];
		}
		StartCoroutine(doReload());
	}

	private IEnumerator doReload()
	{
		if (!(loader != null))
		{
			yield break;
		}
		tk2dSprite loaderSprite = loader.GetComponent<tk2dSprite>();
		if (loaderSprite != null)
		{
			yield return new WaitForSeconds(0.3f);
			if (reloadSound != null)
			{
				GHTool.PlaySound(reloadSound, base.transform.position);
			}
			loaderSprite.spriteId = loaderSprite.GetSpriteIdByName("CSGLLoader1");
			yield return new WaitForSeconds(0.1f);
			loaderSprite.spriteId = loaderSprite.GetSpriteIdByName("CSGLLoader0");
		}
	}

	protected override void OnDragEnd()
	{
		base.OnDragEnd();
		StartCoroutine(revDownEnum(timeToRevDownByLevel[base.weaponLevelInInt]));
	}

	protected override void OnCollisionEnter(Collision collision)
	{
		if (collision.gameObject.tag == "BodyPart" && isRevvedUp && !hasCollidedBoss)
		{
			hasCollidedBoss = true;
			StartCoroutine(RunHitCoolDownTimer());
			SendBossDamage(collision);
			DoExplosion(explosionPSOnBossPrefab[Random.Range(0, explosionPSOnBossPrefab.Length)], explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, base.transform.position);
			GHTool.PlaySound(collideBossSounds, base.transform.position);
			hitCount++;
			int num = (int)(Random.value * 100f);
			if (hitCount >= 9)
			{
				AddBlood();
				hitCount = 0;
			}
			else if (hitCount >= 6 && num < 30)
			{
				AddBlood();
			}
			else if (hitCount >= 3 && num < 10)
			{
				AddBlood();
			}
		}
	}

	protected void OnCollisionStay(Collision collision)
	{
		if (!(collision.gameObject.tag == "BodyPart") || !isRevvedUp || hasCollidedBoss)
		{
			return;
		}
		hasCollidedBoss = true;
		StartCoroutine(RunHitCoolDownTimer());
		SendBossDamage(collision);
		GHTool.PlaySound(collideBossSounds, base.transform.position);
		DoExplosion(explosionPSOnBossPrefab[Random.Range(0, explosionPSOnBossPrefab.Length)], explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, collision.transform.position);
		hitCount++;
		int num = (int)(Random.value * 100f);
		if (hitCount >= 9)
		{
			AddBlood();
			hitCount = 0;
		}
		else if (hitCount >= 6 && num < 30)
		{
			AddBlood();
		}
		else if (hitCount >= 3 && num < 10)
		{
			AddBlood();
		}
		if (isRatedR && Random.value < 0.1f)
		{
			if (PlayScene.instance.GetBoss().IsBossDead())
			{
				PlayScene.instance.GetBoss().SeverBossLimb(collision.gameObject, doEvenIfDead: true);
			}
			else if (!collision.gameObject.name.Contains("head"))
			{
				PlayScene.instance.GetBoss().SeverBossLimb(collision.gameObject, doEvenIfDead: true);
			}
		}
	}

	protected virtual void AddBlood()
	{
		Transform transform = base.gameObject.transform.FindChild("Blood");
		GameObject gameObject;
		if (transform == null)
		{
			gameObject = Object.Instantiate(bloodPrefab) as GameObject;
			gameObject.name = "Blood";
			gameObject.transform.parent = base.gameObject.transform;
			gameObject.transform.localPosition = Vector3.back * 0.005f;
			gameObject.transform.localRotation = Quaternion.identity;
			gameObject.transform.localScale = new Vector3(1f, 1f, 1f);
			bloodLevel = 0;
		}
		else
		{
			gameObject = transform.gameObject;
			bloodLevel++;
		}
		tk2dSprite component = gameObject.GetComponent<tk2dSprite>();
		int num = 0;
		if (bloodLevel >= 3)
		{
			num = component.GetSpriteIdByName(bloodStringName + "2");
		}
		else if (bloodLevel == 2)
		{
			num = component.GetSpriteIdByName(bloodStringName + "1");
		}
		else if (bloodLevel <= 1)
		{
			num = component.GetSpriteIdByName(bloodStringName + "0");
		}
		if (num != 0)
		{
			component.spriteId = num;
		}
		AutoDestroyObject component2 = gameObject.GetComponent<AutoDestroyObject>();
		component2.ResetDestroyTimer();
	}

	private void stopBlades()
	{
		GetComponentInChildren<SpriteAnimationScript>().isAnimating = false;
		GetComponent<AudioRepeatScript>().StopLoop();
		if (offSound != null && !firstGrab)
		{
			GHTool.PlaySound(offSound, base.transform.position);
		}
	}

	private void startBlades()
	{
		GetComponentInChildren<SpriteAnimationScript>().isAnimating = true;
		GetComponent<AudioRepeatScript>().StartLoop();
	}

	private IEnumerator revUpEnum(float revTime)
	{
		yield return new WaitForSeconds(revTime);
		isRevvedUp = true;
	}

	private IEnumerator revDownEnum(float revTime)
	{
		yield return new WaitForSeconds(revTime);
		isRevvedUp = false;
		firstGrab = true;
		if (offSound != null)
		{
			GHTool.PlaySound(offSound);
		}
		stopBlades();
	}
}
