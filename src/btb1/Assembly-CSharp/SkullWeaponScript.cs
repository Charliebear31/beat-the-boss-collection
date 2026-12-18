using System.Collections;
using UnityEngine;

public class SkullWeaponScript : FruitWeaponScript
{
	public GameObject toothPrefab;

	private double updateTime = 0.02;

	private double timestamp;

	private bool canDoJumpPS;

	private bool directionflag;

	public GameObject JumpPoint;

	public float jumpTime = 1f;

	private double Jumptimestamp;

	public int jumpFource = 800;

	public int jumpForwardForce = 800;

	public int jumpMultitude = 5;

	public int jumpShock = 1;

	public GameObject WaterSprite;

	public tk2dSprite topSkull;

	public tk2dSprite bottomSkull;

	private bool animateBiting = true;

	private bool hasBitten;

	private float MOUTH_MAX_ANGLE = 20f;

	private float BOTTOM_MOUTH_MAX_ANGLE = 5f;

	private float MOUTH_MAX_ANGLE_OFFSET;

	private float ROTATE_DUR = 0.1f;

	private bool isOpening;

	protected override void Awake()
	{
		base.Awake();
		Jumptimestamp = Time.time;
		WaterSprite.GetComponent<ParticleEmitter>().emit = false;
	}

	protected override void Start()
	{
		base.Start();
		StartCoroutine(StartBiting());
		AdjustDirection();
	}

	private IEnumerator StartBiting()
	{
		while (animateBiting)
		{
			if (isOpening)
			{
				GHUtility.RotateTo(topSkull.gameObject, new Vector3(0f, 0f, MOUTH_MAX_ANGLE + MOUTH_MAX_ANGLE_OFFSET), ROTATE_DUR);
				GHUtility.RotateTo(bottomSkull.gameObject, new Vector3(0f, 0f, 0f - BOTTOM_MOUTH_MAX_ANGLE + MOUTH_MAX_ANGLE_OFFSET), ROTATE_DUR);
				isOpening = false;
			}
			else
			{
				GHUtility.RotateTo(topSkull.gameObject, new Vector3(0f, 0f, 0f - MOUTH_MAX_ANGLE + MOUTH_MAX_ANGLE_OFFSET), ROTATE_DUR);
				GHUtility.RotateTo(bottomSkull.gameObject, new Vector3(0f, 0f, BOTTOM_MOUTH_MAX_ANGLE + MOUTH_MAX_ANGLE_OFFSET), ROTATE_DUR);
				isOpening = true;
			}
			yield return new WaitForSeconds(ROTATE_DUR);
		}
	}

	protected void AdjustDirection()
	{
		base.transform.rotation = Quaternion.identity;
		if (GameController.instance.currentBossRef.head.transform.position.x > base.transform.position.x && !directionflag)
		{
			GHUtility.RotateTo(topSkull.gameObject, new Vector3(0f, 0f, 0f), 0f);
			GHUtility.RotateTo(bottomSkull.gameObject, new Vector3(0f, 0f, 0f), 0f);
			Vector3 localScale = base.transform.localScale;
			localScale.x *= -1f;
			base.transform.localScale = localScale;
			directionflag = true;
		}
		else if (GameController.instance.currentBossRef.head.transform.position.x < base.transform.position.x && directionflag)
		{
			GHUtility.RotateTo(topSkull.gameObject, new Vector3(0f, 0f, 0f), 0f);
			GHUtility.RotateTo(bottomSkull.gameObject, new Vector3(0f, 0f, 0f), 0f);
			Vector3 localScale2 = base.transform.localScale;
			localScale2.x *= -1f;
			base.transform.localScale = localScale2;
			directionflag = false;
		}
	}

	protected override void Update()
	{
		if (hasBitten)
		{
			return;
		}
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
			if (canDoJumpPS)
			{
				StartCoroutine(JumpPS());
			}
			AdjustDirection();
		}
		if ((double)Time.fixedTime - timestamp > updateTime)
		{
			timestamp = Time.time;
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
		if (hasBitten)
		{
			return;
		}
		if (collision.gameObject.tag == "BodyPart")
		{
			canDoJumpPS = true;
			Jumptimestamp = Time.time;
			SendBossDamage(collision);
			if ((double)Random.value < 0.15)
			{
				StartCoroutine(StartFlyingOutTeeth());
			}
			GHUtility.PlaySound(collideBossSounds, base.transform.position);
			if (GetCurrentExplosionPrefab() != null)
			{
				Vector3 iPosition = (base.transform.position + collision.transform.position) / 2f;
				iPosition.z = -0.7f;
				DoExplosion(explosionRadius, explosionForce, explosionUpwardMult, iPosition);
			}
			if (collision.gameObject.name == "head" && (double)Random.value < 0.1)
			{
				Object.Destroy(base.collider);
				animateBiting = false;
				base.transform.parent = collision.transform;
				Object.Destroy(base.rigidbody);
				hasBitten = true;
				Quaternion rotation = Quaternion.LookRotation(collision.transform.position, new Vector3(0f, 0f, 1f));
				rotation.x = 0f;
				rotation.y = 0f;
				base.transform.rotation = rotation;
				AudioRepeat component = base.gameObject.GetComponent<AudioRepeat>();
				component.isEnabled = false;
				DestroyIfTooFarFromBossScript component2 = base.gameObject.GetComponent<DestroyIfTooFarFromBossScript>();
				component2.CheckIfTooFar(collision.gameObject);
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

	private IEnumerator StartFlyingOutTeeth()
	{
		for (int i = 0; i < 3; i++)
		{
			GameObject toothGO = GameController.instance.InstantiatePS(toothPrefab, base.transform.position, Quaternion.identity);
			float X_AMOUNT = 200f;
			float finalXAmount = Random.Range(0f - X_AMOUNT, X_AMOUNT);
			float Y_AMOUNT = 200f;
			if (toothGO != null)
			{
				toothGO.rigidbody.AddForce(finalXAmount, Y_AMOUNT, 0f);
			}
			yield return new WaitForSeconds(0.2f);
		}
	}
}
