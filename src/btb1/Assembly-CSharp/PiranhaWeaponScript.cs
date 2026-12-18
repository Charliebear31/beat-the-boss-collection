using System.Collections;
using UnityEngine;

public class PiranhaWeaponScript : FruitWeaponScript
{
	private double updateTime = 0.02;

	private double timestamp;

	private bool directionflag;

	public GameObject JumpPoint;

	public float jumpTime = 1f;

	private double Jumptimestamp;

	private bool isGrounded = true;

	public int jumpFource = 500;

	public int jumpForwardForce = 500;

	public int jumpMultitude = 5;

	public int jumpShock = 1;

	public GameObject body;

	public GameObject WaterSprite;

	protected override void Awake()
	{
		base.Awake();
		Jumptimestamp = Time.time;
		WaterSprite.GetComponent<ParticleEmitter>().emit = false;
	}

	protected override void Start()
	{
		base.Start();
	}

	protected override void Update()
	{
		base.Update();
		if ((double)Time.fixedTime - Jumptimestamp > (double)jumpTime)
		{
			Jumptimestamp = Time.time;
			if (directionflag)
			{
				base.gameObject.GetComponent<Rigidbody>().AddForce(jumpForwardForce, 0f, 0f);
				base.gameObject.GetComponent<Rigidbody>().AddForce(0f, jumpFource, 0f);
			}
			else
			{
				base.gameObject.GetComponent<Rigidbody>().AddForce(-jumpForwardForce, 0f, 0f);
				base.gameObject.GetComponent<Rigidbody>().AddForce(0f, jumpFource, 0f);
			}
			StartCoroutine(JumpPS());
		}
		if ((double)Time.fixedTime - timestamp > updateTime)
		{
			timestamp = Time.time;
			Vector3 forward = GameController.instance.currentBossRef.head.transform.position - base.transform.position;
			if (GameController.instance.currentBossRef.head.transform.position.x > base.transform.position.x && !directionflag)
			{
				Vector3 localScale = base.transform.localScale;
				localScale.x *= -1f;
				base.transform.localScale = localScale;
				directionflag = true;
			}
			else if (GameController.instance.currentBossRef.head.transform.position.x < base.transform.position.x && directionflag)
			{
				Vector3 localScale2 = base.transform.localScale;
				localScale2.x *= -1f;
				base.transform.localScale = localScale2;
				directionflag = false;
			}
			Quaternion rotation = Quaternion.LookRotation(forward, new Vector3(0f, 0f, -1f));
			rotation.x = 0f;
			rotation.y = 0f;
			base.transform.rotation = rotation;
		}
	}

	private IEnumerator JumpPS()
	{
		WaterSprite.GetComponent<ParticleEmitter>().emit = true;
		yield return new WaitForSeconds(jumpTime);
		WaterSprite.GetComponent<ParticleEmitter>().emit = false;
	}

	protected override void OnCollisionEnter(Collision collision)
	{
		float sqrMagnitude = collision.relativeVelocity.sqrMagnitude;
		if (collision.gameObject.tag == "BodyPart")
		{
			Jumptimestamp = Time.time;
			SendBossDamage(collision);
			GHUtility.PlaySound(collideBossSounds, base.transform.position);
			if (GetCurrentExplosionPrefab() != null)
			{
				Vector3 iPosition = (base.transform.position + collision.transform.position) / 2f;
				iPosition.z = -0.7f;
				DoExplosion(explosionRadius, explosionForce, explosionUpwardMult, iPosition);
			}
			float num = 1f;
			float num2 = 0.3f;
			if (collision.gameObject.name == "head")
			{
				if (Random.Range(0, 100) < 3)
				{
					GameObject gameObject = Object.Instantiate(prefabFruitRemainsOnHead[0], base.gameObject.transform.position, Quaternion.identity) as GameObject;
					if (directionflag)
					{
						Vector3 localScale = gameObject.transform.localScale;
						localScale.x *= -1f;
						gameObject.transform.localScale = localScale;
						gameObject.transform.rotation = base.transform.rotation;
						gameObject.transform.Rotate(0f, 0f, 90f);
					}
					else
					{
						gameObject.transform.rotation = base.transform.rotation;
						gameObject.transform.Rotate(0f, 0f, -90f);
					}
					tk2dSprite component = gameObject.GetComponent<tk2dSprite>();
					component.SwitchCollectionAndSprite(body.GetComponent<tk2dSprite>().collection, 5);
					int spriteIdByName = component.GetSpriteIdByName("pIranha2");
					component.spriteId = spriteIdByName;
					gameObject.transform.parent = collision.gameObject.transform;
					gameObject.GetComponent<AutoDestroyObject>().destroyTime = 12f;
					GHSpriteAnimationScript component2 = gameObject.GetComponent<GHSpriteAnimationScript>();
					component2.AnimationRate = 0.2f;
					component2.currentFrame = 2;
					component2.minframe = 2;
					component2.maxframe = 3;
					component2.spriteName = "pIranha";
					component2.isAnimating = true;
					Object.Destroy(base.gameObject);
				}
			}
			else
			{
				num = 0.5f;
				num2 = 0.2f;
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
		if (collision.gameObject.tag == "Bottom Wall")
		{
			MonoBehaviour.print("i'm on the ground!!!");
		}
	}
}
