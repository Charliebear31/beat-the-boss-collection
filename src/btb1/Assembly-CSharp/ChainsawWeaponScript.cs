using UnityEngine;

public class ChainsawWeaponScript : MeleeWeaponScript
{
	public float[] scaleByLevel = new float[3] { 0.7f, 1f, 1.3f };

	private bool isRevvedUp;

	public float timeToRevUp = 0.5f;

	public float[] timeToRevDownByLevel = new float[3] { 1.5f, 3f, 4.5f };

	private float revUpTimer;

	private float revDownTimer;

	private bool physicsOn = true;

	private bool firstGrab = true;

	public AudioClip onSound;

	public AudioClip offSound;

	public string bloodStringName;

	public GameObject bloodPrefab;

	private int bloodLevel;

	private int hitCount;

	private bool onRight;

	public float flipCoolDownTime = 0.3f;

	private float flipCoolDownTimer;

	private Vector3 draggerInitialPosiition = Vector3.zero;

	protected override void Start()
	{
		base.Start();
		stopBlades();
		base.transform.localScale = new Vector3(scaleByLevel[currentLevel], scaleByLevel[currentLevel], base.transform.lossyScale.z);
		ShaverBladeWeaponScript[] componentsInChildren = GetComponentsInChildren<ShaverBladeWeaponScript>();
		ShaverBladeWeaponScript[] array = componentsInChildren;
		foreach (ShaverBladeWeaponScript shaverBladeWeaponScript in array)
		{
			shaverBladeWeaponScript.shake_x *= scaleByLevel[currentLevel];
		}
		draggerInitialPosiition = GetComponentInChildren<GHDraggableNoPhysics>().transform.localPosition;
		if (currentLevel < 1)
		{
			prefabExplosionOnWall[3] = null;
		}
		if (currentLevel < 2)
		{
			prefabExplosionOnWall[5] = null;
		}
	}

	protected override void Update()
	{
		explosionCoolDownTimer -= Time.deltaTime;
		flipCoolDownTimer -= Time.deltaTime;
		if (GetComponentInChildren<GHDraggableNoPhysics>().isBeingDragged)
		{
			if (firstGrab)
			{
				firstGrab = false;
				if (onSound != null)
				{
					GHUtility.PlaySound(onSound);
				}
			}
			if (physicsOn)
			{
				turnPhysicsOff();
			}
			rotateTowardsBoss();
			if (!isRevvedUp)
			{
				revUpTimer += Time.deltaTime;
				if (revUpTimer > timeToRevUp)
				{
					isRevvedUp = true;
					startBlades();
				}
			}
			else
			{
				revDownTimer = timeToRevDownByLevel[currentLevel];
			}
			return;
		}
		GetComponentInChildren<GHDraggableNoPhysics>().transform.localPosition = draggerInitialPosiition;
		if (!physicsOn)
		{
			turnPhysicsOn();
		}
		if (isRevvedUp)
		{
			revDownTimer -= Time.deltaTime;
			if (revDownTimer <= 0f)
			{
				stopBlades();
				isRevvedUp = false;
				firstGrab = true;
				revUpTimer = 0f;
			}
		}
	}

	private void turnPhysicsOff()
	{
		base.rigidbody.useGravity = false;
		GetComponentInChildren<Rigidbody>().useGravity = false;
		base.rigidbody.isKinematic = true;
		physicsOn = false;
	}

	private void turnPhysicsOn()
	{
		base.rigidbody.useGravity = true;
		GetComponentInChildren<Rigidbody>().useGravity = true;
		base.rigidbody.isKinematic = false;
		physicsOn = true;
	}

	private void stopBlades()
	{
		GetComponentInChildren<AutoRotate>().RotateFlag = false;
		ShaverBladeWeaponScript[] componentsInChildren = GetComponentsInChildren<ShaverBladeWeaponScript>();
		ShaverBladeWeaponScript[] array = componentsInChildren;
		foreach (ShaverBladeWeaponScript shaverBladeWeaponScript in array)
		{
			shaverBladeWeaponScript.shakeFlag = false;
		}
		GetComponent<AudioRepeat>().isEnabled = false;
		if (offSound != null && !firstGrab)
		{
			GHUtility.PlaySound(offSound);
		}
	}

	private void startBlades()
	{
		GetComponentInChildren<AutoRotate>().RotateFlag = true;
		ShaverBladeWeaponScript[] componentsInChildren = GetComponentsInChildren<ShaverBladeWeaponScript>();
		ShaverBladeWeaponScript[] array = componentsInChildren;
		foreach (ShaverBladeWeaponScript shaverBladeWeaponScript in array)
		{
			shaverBladeWeaponScript.shakeFlag = true;
		}
		GetComponent<AudioRepeat>().isEnabled = true;
	}

	protected override void OnCollisionEnter(Collision collision)
	{
		if (collision.gameObject.tag == "BodyPart" && isRevvedUp && explosionCoolDownTimer <= 0f)
		{
			explosionCoolDownTimer = explosionCoolDown;
			SendBossDamage(collision);
			DoExplosion(explosionRadius, explosionForce, explosionUpwardMult, collision.transform.position - 0.5f * (collision.transform.position - GetComponentInChildren<AutoRotate>().gameObject.transform.position));
			GHUtility.PlaySound(collideBossSounds[Random.Range(0, collideBossSounds.Length)]);
			AddWallRemains(collision.gameObject.transform.position);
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
		if (collision.gameObject.tag == "BodyPart" && isRevvedUp && explosionCoolDownTimer <= 0f)
		{
			explosionCoolDownTimer = explosionCoolDown;
			SendBossDamage(collision);
			DoExplosion(explosionRadius, explosionForce, explosionUpwardMult, collision.transform.position - 0.5f * (collision.transform.position - GetComponentInChildren<AutoRotate>().gameObject.transform.position));
			GHUtility.PlaySound(collideBossSounds[Random.Range(0, collideBossSounds.Length)]);
			AddWallRemains(collision.gameObject.transform.position);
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

	protected void rotateTowardsBoss()
	{
		if (bossHead == null)
		{
			bossHead = GameController.instance.currentBossRef.head;
		}
		Vector3 forward = bossHead.transform.position + new Vector3(0f, 0.4f, 0f) - base.transform.position;
		Vector3 position = GetComponentInChildren<GHDraggableNoPhysics>().gameObject.GetComponentInChildren<SphereCollider>().transform.position;
		position.z = -0.5f;
		Quaternion rotation = Quaternion.LookRotation(forward, new Vector3(0f, 0f, -1f));
		rotation.x = 0f;
		rotation.y = 0f;
		if (forward.sqrMagnitude > 2.5f)
		{
			base.transform.rotation = rotation;
			if (base.transform.position.x > bossHead.transform.position.x)
			{
				if (onRight && flipCoolDownTimer <= 0f)
				{
					onRight = false;
					Vector3 localScale = base.transform.localScale;
					localScale.x *= -1f;
					base.transform.localScale = localScale;
					flipCoolDownTimer = flipCoolDownTime;
				}
			}
			else if (!onRight && flipCoolDownTimer <= 0f)
			{
				onRight = true;
				Vector3 localScale2 = base.transform.localScale;
				localScale2.x *= -1f;
				base.transform.localScale = localScale2;
				flipCoolDownTimer = flipCoolDownTime;
			}
		}
		base.transform.position = position;
	}

	protected override void AddWallRemains(Vector3 iPosition)
	{
		float value = Random.value;
		float num = 0f;
		for (int i = 0; i < explosionOnWallPercentage.Length; i++)
		{
			num += explosionOnWallPercentage[i];
			if (!(value <= num))
			{
				continue;
			}
			if (prefabExplosionOnWall == null || prefabExplosionOnWall.Length <= 0 || !(prefabExplosionOnWall[i] != null))
			{
				break;
			}
			Vector3 position = GameController.instance.explosionRemainsWall.transform.position;
			Vector3 size = GameController.instance.explosionRemainsWall.collider.bounds.size;
			float num2 = position.x - size.x / 2f;
			float num3 = position.x + size.x / 2f;
			float num4 = position.y + size.y / 2f;
			float num5 = position.y - size.y / 2f;
			if (!(iPosition.x > num2) || !(iPosition.x < num3) || !(iPosition.y > num5) || !(iPosition.y < num4))
			{
				break;
			}
			GameObject gameObject = GameController.instance.CreateFruitRemains(prefabExplosionOnWall[i], GameController.instance.explosionRemainsWall.transform, iPosition, 0.8f);
			if (gameObject != null)
			{
				gameObject.transform.localPosition = new Vector3(gameObject.transform.localPosition.x, gameObject.transform.localPosition.y, 0f);
				if (i == 5 && GameController.instance.currentBossRef.bossState != 0 && GameController.instance.currentBossRef.bossState != BossState.Recovering)
				{
					Vector3 position2 = gameObject.GetComponentInChildren<Rigidbody>().gameObject.transform.position;
					position2 = bossHead.transform.position + Vector3.up * 1.5f;
					position2.z = -0.54f;
					gameObject.GetComponentInChildren<Rigidbody>().gameObject.transform.position = position2;
					Vector3 force = Vector3.up * 2500f;
					gameObject.GetComponentInChildren<Rigidbody>().AddForce(force);
					new MessageCreateCoins(3f, base.transform);
				}
			}
			break;
		}
	}

	protected virtual void AddBlood()
	{
		Transform transform = base.gameObject.transform.FindChild("Blood");
		MonoBehaviour.print("transform blood: " + transform);
		GameObject gameObject;
		if (transform == null)
		{
			gameObject = Object.Instantiate(bloodPrefab) as GameObject;
			gameObject.name = "Blood";
			gameObject.transform.parent = base.gameObject.transform;
			gameObject.transform.localPosition = new Vector3(0f, 0f, -0.1f);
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
}
