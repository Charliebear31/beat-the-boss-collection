using System.Collections;
using UnityEngine;

public class TeethToyWeaponScript : WeaponScript
{
	protected double updateTime = 0.02;

	protected double timestamp;

	protected bool directionflag;

	public GameObject JumpPoint;

	public float jumpTime = 1f;

	protected double Jumptimestamp;

	protected bool isGrounded = true;

	public int jumpFource = 500;

	public int jumpForwardForce = 500;

	public int jumpMultitude = 5;

	public int jumpShock = 1;

	public int jumpCount = -1;

	public bool keepLooking = true;

	public GameObject body;

	public GameObject AttachRemainFish;

	protected BossScript boss;

	private bool hasCollidedBoss;

	public float[] hitCoolDownTimeByLevel = new float[2];

	protected override void Awake()
	{
		base.Awake();
		Jumptimestamp = Time.time;
	}

	protected override void Start()
	{
		base.Start();
	}

	protected override void Update()
	{
		base.Update();
		if (jumpCount > 0 || jumpCount == -1)
		{
			if ((double)Time.fixedTime - Jumptimestamp > (double)jumpTime)
			{
				Jumptimestamp = Time.time;
				if (boss == null)
				{
					boss = PlayScene.instance.GetCurrentBoss();
				}
				if (boss != null && Random.value > 0.8f && !boss.IsBossDead() && Vector3.Distance(base.transform.position, boss.bodyTransform.position) > 1.5f)
				{
					boss.SetBossExpressionWithSound(BossExpression.Surprised, BossSound.Ah);
				}
				if (boss != null && PlayScene.instance.GetCurrentStageID() == StageID.Spaceship)
				{
					base.gameObject.GetComponent<Rigidbody>().AddForce(boss.body.transform.position - theTransform.position, ForceMode.VelocityChange);
				}
				else if (directionflag)
				{
					base.gameObject.GetComponent<Rigidbody>().AddForce(jumpForwardForce, 0f, 0f);
					base.gameObject.GetComponent<Rigidbody>().AddForce(0f, jumpFource, 0f);
				}
				else
				{
					base.gameObject.GetComponent<Rigidbody>().AddForce(-jumpForwardForce, 0f, 0f);
					base.gameObject.GetComponent<Rigidbody>().AddForce(0f, jumpFource, 0f);
				}
			}
			if (jumpCount > 0)
			{
				jumpCount--;
			}
		}
		if (!keepLooking || !((double)Time.fixedTime - timestamp > updateTime))
		{
			return;
		}
		timestamp = Time.time;
		if ((bool)PlayScene.instance.GetCurrentBoss())
		{
			Vector3 position = PlayScene.instance.GetCurrentBoss().head.transform.position;
			Vector3 forward = position - base.transform.position;
			if (position.x > base.transform.position.x && !directionflag)
			{
				Vector3 localScale = base.transform.localScale;
				localScale.x *= -1f;
				base.transform.localScale = localScale;
				directionflag = true;
			}
			else if (position.x < base.transform.position.x && directionflag)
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

	protected override void OnCollisionEnter(Collision collision)
	{
		float sqrMagnitude = collision.relativeVelocity.sqrMagnitude;
		if (collision.gameObject.tag == "BodyPart" && !hasCollidedBoss)
		{
			Jumptimestamp = Time.time;
			hasCollidedBoss = true;
			StopCoroutine("RunHitCoolDownTimer");
			StartCoroutine("RunHitCoolDownTimer");
			SendBossDamage(collision);
			GHTool.PlaySound(collideBossSounds, base.transform.position);
			if (explosionPSOnBossPrefab != null)
			{
				Vector3 vector = (base.transform.position + collision.transform.position) / 2f;
				vector.z = -0.7f;
				DoExplosion(explosionPSOnBossPrefab[base.weaponLevelInInt], explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, collision.transform.position);
			}
			float num = 1f;
			float num2 = 0.3f;
			if (collision.gameObject.name == "head")
			{
				if (Random.Range(0, 100) >= 3)
				{
				}
			}
			else
			{
				num = 0.5f;
				num2 = 0.2f;
			}
		}
		if (collision.gameObject.tag == "Bottom Wall")
		{
			MonoBehaviour.print("i'm on the ground!!!");
		}
	}

	public override void DestroyWeapon()
	{
		StartCoroutine(SelfDestruct());
	}

	private IEnumerator SelfDestruct()
	{
		if (Random.Range(0, 100) < 50)
		{
			GetComponent<Rigidbody>().AddForce(900f, 660f, 0f);
		}
		else
		{
			GetComponent<Rigidbody>().AddForce(-900f, 660f, 0f);
		}
		GetComponent<Collider>().isTrigger = true;
		yield return new WaitForSeconds(1.5f);
		Object.Destroy(base.gameObject);
	}

	protected IEnumerator RunHitCoolDownTimer()
	{
		if (hitCoolDownTimeByLevel[base.weaponLevelInInt] > 0f)
		{
			yield return new WaitForSeconds(hitCoolDownTimeByLevel[base.weaponLevelInInt]);
		}
		else
		{
			yield return new WaitForSeconds(1f);
		}
		hasCollidedBoss = false;
	}
}
