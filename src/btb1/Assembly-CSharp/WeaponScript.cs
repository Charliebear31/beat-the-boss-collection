using System.Collections;
using UnityEngine;

public class WeaponScript : MonoBehaviour
{
	public WeaponType weaponType;

	public bool maxCountPreventsCreation;

	public int[] maximumCount = new int[3] { -1, -1, -1 };

	public int currentLevel;

	public float[] damage = new float[3] { 1f, 1f, 1f };

	public float[] coinsPerHit = new float[3] { 1f, 1.5f, 2f };

	public WoundType woundType;

	public float initialForce = 200f;

	public bool weaponInFrontOfBoss = true;

	protected bool hasCollided;

	public bool destroyAnimationInFrontOfBoss = true;

	public GameObject prefabExplosion;

	public GameObject[] prefabExplosionByLevel = new GameObject[3];

	public float[] explosionOnWallPercentage;

	public GameObject[] prefabExplosionOnWall;

	public float torqueToOthers;

	public float explosionForce;

	public float explosionRadius = 2f;

	public float explosionUpwardMult = 1f;

	public bool lastForever;

	public float timeToDestroy = 30f;

	public GameObject prefabDestroyAnimation;

	public AudioClip[] creationSounds;

	public AudioClip[] collideWallSounds;

	public AudioClip[] collideBossSounds;

	public AudioClip[] explosionSounds;

	public bool randomImageRestrictedByLevel = true;

	public string[] randomImageNames;

	public float[] randomImagePercentage;

	public float[] randomImageCriticalMultiplier;

	protected int randomImageIndex = -1;

	protected float criticalMultiplier;

	protected BodyPart bossBody;

	protected BodyPart bossHead;

	public bool willDetonateOtherObjects;

	protected virtual void Reset()
	{
	}

	protected virtual void Awake()
	{
		if (GameController.instance != null && GameController.instance.currentBossRef != null)
		{
			bossHead = GameController.instance.currentBossRef.head;
			bossBody = GameController.instance.currentBossRef.body;
		}
	}

	protected virtual void Start()
	{
		if (!lastForever)
		{
			StartCoroutine(AutoDestroyWeapon(timeToDestroy));
		}
		base.gameObject.name = weaponType.ToString();
		SetRandomImage();
		prefabExplosion = GetCurrentExplosionPrefab();
		if (GameController.instance != null && GameController.instance.currentBossRef != null)
		{
			bossHead = GameController.instance.currentBossRef.head;
			bossBody = GameController.instance.currentBossRef.body;
		}
	}

	protected virtual void Update()
	{
		if (bossHead == null && GameController.instance.currentBossRef != null)
		{
			bossHead = GameController.instance.currentBossRef.head;
			bossBody = GameController.instance.currentBossRef.body;
		}
	}

	protected virtual void FixedUpdate()
	{
	}

	protected virtual void OnCollisionEnter(Collision collision)
	{
	}

	public int GetMaximumCount()
	{
		return maximumCount[currentLevel];
	}

	protected virtual void SetRandomImage()
	{
		float num = Random.value;
		int num2 = randomImagePercentage.Length;
		if (randomImageRestrictedByLevel && currentLevel < 2 && num2 > currentLevel)
		{
			num2 = currentLevel;
		}
		for (int i = 0; i < num2; i++)
		{
			if (num > randomImagePercentage[i])
			{
				num -= randomImagePercentage[i];
				continue;
			}
			tk2dSprite component = base.gameObject.GetComponent<tk2dSprite>();
			if (component != null && i < randomImageNames.Length && randomImageNames[i] != null && randomImageNames[i].Trim() != string.Empty)
			{
				int spriteIdByName = component.GetSpriteIdByName(randomImageNames[i]);
				if (spriteIdByName > 0)
				{
					component.spriteId = spriteIdByName;
					base.gameObject.name = base.gameObject.name + "_" + randomImageNames[i];
					randomImageIndex = i;
				}
			}
			if (i < randomImageCriticalMultiplier.Length)
			{
				criticalMultiplier = randomImageCriticalMultiplier[i];
			}
			break;
		}
	}

	protected void SendBossDamage(BodyPart bodyPart)
	{
		new MessageAttackBoss(bodyPart, damage[currentLevel], weaponType, woundType, coinsPerHit[currentLevel], criticalMultiplier);
	}

	protected void SendBossDamage(Collision collision, float coin)
	{
		BodyPart component = collision.gameObject.GetComponent<BodyPart>();
		new MessageAttackBoss(component, damage[currentLevel], weaponType, woundType, coin, criticalMultiplier);
	}

	protected void SendBossDamage(Collision collision)
	{
		BodyPart component = collision.gameObject.GetComponent<BodyPart>();
		new MessageAttackBoss(component, damage[currentLevel], weaponType, woundType, coinsPerHit[currentLevel], criticalMultiplier);
	}

	protected void SendBossDamage(Collider collision)
	{
		BodyPart component = collision.gameObject.GetComponent<BodyPart>();
		new MessageAttackBoss(component, damage[currentLevel], weaponType, woundType, coinsPerHit[currentLevel], criticalMultiplier);
	}

	protected IEnumerator AutoDestroyWeapon(float iWait)
	{
		yield return new WaitForSeconds(iWait);
		DestroyWeapon(autoDestoried: true);
	}

	public virtual void DestroyWeapon(bool autoDestoried)
	{
		if (prefabDestroyAnimation != null)
		{
			Vector3 position = base.gameObject.transform.position;
			if (destroyAnimationInFrontOfBoss)
			{
				position.z = -0.54f;
			}
			GameController.instance.InstantiatePS(prefabDestroyAnimation, position, Quaternion.identity);
		}
		Object.Destroy(base.gameObject);
	}

	public virtual void DestroyWeapon()
	{
		DestroyWeapon(autoDestoried: false);
	}

	public virtual void InitialLaunch(Vector3 aimPosition, float force)
	{
		Vector3 zero = Vector3.zero;
		if (aimPosition == Vector3.zero)
		{
			float num = -0.3f;
			float num2 = 0.3f;
			float x = (num - num2) * Random.value + num2;
			zero = new Vector3(x, 1f, 0f);
		}
		else
		{
			zero = aimPosition - base.transform.position;
		}
		force *= initialForce;
		base.gameObject.rigidbody.AddForce(zero.normalized * force * base.gameObject.rigidbody.mass);
		Quaternion rotation = Quaternion.LookRotation(zero, new Vector3(0f, 0f, -1f));
		rotation.x = 0f;
		rotation.y = 0f;
		base.gameObject.transform.rotation = rotation;
	}

	public virtual void SetLevel(int newLevel)
	{
		currentLevel = newLevel;
	}

	public virtual void DoExplosion(float iRadius, float iPower, float iUpwardMult, Vector3 iPosition, GameObject collisionGO)
	{
		Vector3 iPosition2 = iPosition;
		if (destroyAnimationInFrontOfBoss)
		{
			iPosition2.z = -0.7f;
		}
		if (prefabExplosion != null)
		{
			GameObject gameObject = GameController.instance.InstantiatePS(prefabExplosion, iPosition2, Quaternion.identity);
			if (collisionGO != null && gameObject != null)
			{
				gameObject.transform.parent = collisionGO.transform;
			}
		}
		GHUtility.PlaySound(explosionSounds, iPosition);
		AddForceAndTorque(torqueToOthers, iRadius, iPower, iUpwardMult, iPosition);
		AddWallRemains(iPosition);
	}

	public virtual void DoExplosion(float iRadius, float iPower, float iUpwardMult, Vector3 iPosition)
	{
		DoExplosion(iPosition);
		AddForceAndTorque(torqueToOthers, iRadius, iPower, iUpwardMult, iPosition);
	}

	public virtual void DoExplosion(Vector3 iPosition)
	{
		Vector3 iPosition2 = iPosition;
		if (destroyAnimationInFrontOfBoss)
		{
			iPosition2.z = -0.7f;
		}
		if (prefabExplosion != null)
		{
			GameController.instance.InstantiatePS(prefabExplosion, iPosition2, Quaternion.identity);
		}
		GHUtility.PlaySound(explosionSounds, iPosition);
		AddWallRemains(iPosition);
	}

	protected void AddForceAndTorque(float iTorque, float iRadius, float iPower, float iUpwardMult, Vector3 iPosition)
	{
		if (!(iPower > 0.1f) && !(iTorque > 0.1f))
		{
			return;
		}
		Collider[] array = Physics.OverlapSphere(iPosition, iRadius);
		Collider[] array2 = array;
		foreach (Collider collider in array2)
		{
			if (collider == null)
			{
				continue;
			}
			if (willDetonateOtherObjects)
			{
				DetonateObject(collider.gameObject);
			}
			if (collider.rigidbody != null)
			{
				if (iTorque > 0.1f)
				{
					collider.rigidbody.AddTorque(0f, 0f, iTorque);
				}
				if (iPower > 0.1f)
				{
					collider.rigidbody.AddExplosionForce(iPower, iPosition, iRadius, iUpwardMult);
				}
			}
		}
	}

	protected virtual void AddWallRemains(Vector3 iPosition)
	{
		float num = Random.value;
		for (int i = 0; i < explosionOnWallPercentage.Length; i++)
		{
			if (num > explosionOnWallPercentage[i])
			{
				num -= explosionOnWallPercentage[i];
			}
			else
			{
				if (prefabExplosionOnWall == null || prefabExplosionOnWall.Length <= 0)
				{
					continue;
				}
				int num2 = Random.Range(0, prefabExplosionOnWall.Length);
				if (!(prefabExplosionOnWall[num2] != null))
				{
					continue;
				}
				Vector3 position = GameController.instance.explosionRemainsWall.transform.position;
				Vector3 size = GameController.instance.explosionRemainsWall.collider.bounds.size;
				float num3 = position.x - size.x / 2f;
				float num4 = position.x + size.x / 2f;
				float num5 = position.y + size.y / 2f;
				float num6 = position.y - size.y / 2f;
				if (iPosition.x > num3 && iPosition.x < num4 && iPosition.y > num6 && iPosition.y < num5)
				{
					GameObject gameObject = GameController.instance.CreateFruitRemains(prefabExplosionOnWall[num2], GameController.instance.explosionRemainsWall.transform, iPosition, 0.8f);
					if (gameObject != null)
					{
						gameObject.transform.localPosition = new Vector3(gameObject.transform.localPosition.x, gameObject.transform.localPosition.y, 0f);
					}
				}
			}
		}
	}

	public virtual void DragEndedOnMenuButton()
	{
	}

	public void DetonateObject(GameObject iGameObject)
	{
		DetonatableScript component = iGameObject.GetComponent<DetonatableScript>();
		if (component != null && component.canDetonate)
		{
			component.DetonateNow();
		}
	}

	public virtual GameObject GetCurrentExplosionPrefab()
	{
		if (currentLevel > prefabExplosionByLevel.Length || prefabExplosionByLevel[currentLevel] == null)
		{
			return prefabExplosion;
		}
		return prefabExplosionByLevel[currentLevel];
	}
}
