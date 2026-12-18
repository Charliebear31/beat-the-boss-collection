using System.Collections;
using UnityEngine;

public class ChalkWeaponScript : WeaponScript
{
	public float velocityToExplode = 20f;

	public GameObject[] prefabFruitRemainsOnHead;

	public GameObject[] prefabFruitRemainsOnBody;

	public GameObject[] prefabFruitRemainsOnWall;

	public float explosionCoolDown = 0.3f;

	public int maximumExplosionTimes = -1;

	private float DRAG_WAIT_TIME = 0.8f;

	protected float explosionCoolDownTimer;

	protected int explosionCount;

	protected override void Reset()
	{
		base.Reset();
	}

	protected override void Awake()
	{
		base.Awake();
	}

	protected override void Start()
	{
		base.Start();
	}

	protected override void Update()
	{
		base.Update();
		if (explosionCoolDownTimer >= 0f)
		{
			explosionCoolDownTimer -= Time.deltaTime;
		}
		if (explosionCount >= maximumExplosionTimes && maximumExplosionTimes != -1)
		{
			DestroyWeapon(autoDestoried: true);
		}
	}

	protected override void OnCollisionEnter(Collision collision)
	{
		float sqrMagnitude = collision.relativeVelocity.sqrMagnitude;
		if (!(sqrMagnitude >= velocityToExplode))
		{
			return;
		}
		if (collision.gameObject.tag == "BodyPart")
		{
			if ((explosionCount < maximumExplosionTimes || maximumExplosionTimes == -1) && explosionCoolDownTimer <= 0f)
			{
				GHUtility.PlaySound(collideBossSounds, base.transform.position);
				explosionCoolDownTimer = explosionCoolDown;
				explosionCount++;
				SendBossDamage(collision);
				if (GetCurrentExplosionPrefab() != null)
				{
					Vector3 iPosition = (base.transform.position + collision.transform.position) / 2f;
					iPosition.z = -0.7f;
					DoExplosion(explosionRadius, explosionForce, explosionUpwardMult, iPosition, collision.gameObject);
				}
				float randomScale = 1f;
				float randomPos = 0.3f;
				if (collision.gameObject.name == "head")
				{
					ShowFruitRemains(prefabFruitRemainsOnHead, bossHead.transform.position, bossHead.gameObject, randomScale, randomPos);
					return;
				}
				randomScale = 0.8f;
				randomPos = 0.2f;
				ShowFruitRemains(prefabFruitRemainsOnBody, bossBody.transform.position, bossBody.gameObject, randomScale, randomPos);
			}
		}
		else
		{
			GHUtility.PlaySound(collideWallSounds, base.transform.position);
			if (GetCurrentExplosionPrefab() != null)
			{
				Vector3 position = base.transform.position;
				position.z = -0.7f;
				DoExplosion(explosionRadius, explosionForce, explosionUpwardMult, position);
			}
		}
	}

	private IEnumerator WaitAndEnableDragging(float seconds, GHDraggableObject dragScript)
	{
		yield return new WaitForSeconds(seconds);
		dragScript.isDraggable = true;
	}

	protected override void SetRandomImage()
	{
		float num = Random.value;
		int num2 = randomImagePercentage.Length;
		if (currentLevel <= 2 && num2 > currentLevel)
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
			if (i < randomImageNames.Length && randomImageNames[i] != null && randomImageNames[i].Trim() != string.Empty)
			{
				int spriteIdByName = component.GetSpriteIdByName(randomImageNames[i]);
				if (spriteIdByName > 0)
				{
					component.spriteId = spriteIdByName;
				}
			}
			if (i < randomImageCriticalMultiplier.Length)
			{
				criticalMultiplier = randomImageCriticalMultiplier[i];
			}
			break;
		}
	}

	protected void ShowFruitRemains(GameObject[] iFruitRemains, Vector3 iPos, GameObject iObjectToAttach, float randomScale, float randomPos)
	{
		if (iFruitRemains != null && iFruitRemains.Length != 0)
		{
			Vector3 position = new Vector3(Random.Range(iPos.x - randomPos, iPos.x + randomPos), Random.Range(iPos.y - randomPos, iPos.y + randomPos), -1.002f);
			int num = (int)((float)iFruitRemains.Length * Random.value);
			GameObject gameObject = Object.Instantiate(iFruitRemains[num], position, Quaternion.identity) as GameObject;
			float num2 = Random.Range(randomScale, 1f);
			Vector3 localScale = new Vector3(num2, num2, num2);
			gameObject.transform.localScale = localScale;
			float num3 = 180f;
			Vector3 zero = Vector3.zero;
			zero.z = Random.Range(0f - num3, num3);
			gameObject.transform.eulerAngles = zero;
			gameObject.transform.parent = iObjectToAttach.transform;
		}
	}
}
