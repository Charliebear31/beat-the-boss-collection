using System.Collections;
using UnityEngine;

public class FruitWeaponScript : WeaponScript
{
	protected const float DRAG_WAIT_TIME = 0.8f;

	protected const float NON_EXPLOSION_COLLIDE_MIN_TIME = 0.8f;

	public float[] COOL_DOWN_RAPID_CLICK = new float[3] { 0.8f, 0.4f, 0.2f };

	public bool destoryOnHit = true;

	public float velocityToExplode = 20f;

	public GameObject[] prefabFruitRemainsOnHead;

	public GameObject[] prefabFruitRemainsOnBody;

	public GameObject[] prefabFruitRemainsOnWall;

	public bool canExplodeMultipleTimes;

	public AudioClip[] nonExplosionCollideSound;

	private float nonExplosionCollideTimer;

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
		GHDraggableObject component = base.gameObject.GetComponent<GHDraggableObject>();
		if (component != null)
		{
			component.isDraggable = false;
			StartCoroutine(WaitAndEnableDragging(0.8f, component));
		}
	}

	protected override void Update()
	{
		base.Update();
		if (nonExplosionCollideTimer > 0f)
		{
			nonExplosionCollideTimer -= Time.deltaTime;
		}
	}

	public override void InitialLaunch(Vector3 aimPosition, float force)
	{
		base.InitialLaunch(aimPosition, force);
		GHUtility.PlaySound(creationSounds, base.transform.position);
	}

	protected override void OnCollisionEnter(Collision collision)
	{
		float sqrMagnitude = collision.relativeVelocity.sqrMagnitude;
		if (sqrMagnitude >= velocityToExplode)
		{
			if (collision.gameObject.tag == "BodyPart")
			{
				SendBossDamage(collision);
				GHUtility.PlaySound(collideBossSounds, base.transform.position);
				if (GetCurrentExplosionPrefab() != null)
				{
					Vector3 iPosition = (base.transform.position + collision.transform.position) / 2f;
					iPosition.z = -0.7f;
					DoExplosion(explosionRadius, explosionForce, explosionUpwardMult, iPosition);
				}
				float randomScale = 1f;
				float randomPos = 0.3f;
				if (collision.gameObject.name == "head")
				{
					if (bossHead != null)
					{
						ShowFruitRemains(prefabFruitRemainsOnHead, bossHead.transform.position, bossHead.gameObject, randomScale, randomPos);
					}
				}
				else
				{
					randomScale = 0.5f;
					randomPos = 0.2f;
					if (bossBody != null)
					{
						ShowFruitRemains(prefabFruitRemainsOnBody, bossBody.transform.position, bossBody.gameObject, randomScale, randomPos);
					}
				}
				if (destoryOnHit)
				{
					DestroyWeapon();
				}
				else if (!canExplodeMultipleTimes)
				{
					velocityToExplode = 100000f;
				}
			}
			else if (collision.gameObject.name == "Top Wall" || collision.gameObject.name == "Left Wall" || collision.gameObject.name == "Right Wall")
			{
				if (sqrMagnitude >= velocityToExplode * 2f)
				{
					GHUtility.PlaySound(collideWallSounds, base.transform.position);
					if (GetCurrentExplosionPrefab() != null)
					{
						Vector3 position = base.transform.position;
						position.z = -0.7f;
						DoExplosion(explosionRadius, explosionForce, explosionUpwardMult, position);
					}
					if (destoryOnHit)
					{
						DestroyWeapon();
					}
					else if (!canExplodeMultipleTimes)
					{
						velocityToExplode = 100000f;
					}
				}
			}
			else
			{
				GHUtility.PlaySound(collideWallSounds, base.transform.position);
				if (GetCurrentExplosionPrefab() != null)
				{
					Vector3 position2 = base.transform.position;
					position2.z = -0.7f;
					DoExplosion(explosionRadius, explosionForce, explosionUpwardMult, position2);
				}
				if (destoryOnHit)
				{
					DestroyWeapon();
				}
				else if (!canExplodeMultipleTimes)
				{
					velocityToExplode = 100000f;
				}
			}
		}
		else if (sqrMagnitude > 20f && nonExplosionCollideTimer <= 0f)
		{
			GHUtility.PlaySound(nonExplosionCollideSound, base.gameObject.transform.position, 0.5f);
			nonExplosionCollideTimer = 0.8f;
		}
	}

	private IEnumerator WaitAndEnableDragging(float seconds, GHDraggableObject dragScript)
	{
		yield return new WaitForSeconds(seconds);
		dragScript.isDraggable = true;
	}

	protected virtual void ShowFruitRemains(GameObject[] iFruitRemains, Vector3 iPos, GameObject iObjectToAttach, float randomScale, float randomPos)
	{
		if (iFruitRemains != null && iFruitRemains.Length != 0)
		{
			Vector3 iPosition = new Vector3(Random.Range(iPos.x - randomPos, iPos.x + randomPos), Random.Range(iPos.y - randomPos, iPos.y + randomPos), -1.002f);
			int num = (int)((float)iFruitRemains.Length * Random.value);
			GameController.instance.CreateFruitRemains(iFruitRemains[num], iObjectToAttach.transform, iPosition, randomScale);
		}
	}
}
