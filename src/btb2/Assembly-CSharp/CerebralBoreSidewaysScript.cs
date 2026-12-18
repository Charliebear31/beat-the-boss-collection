using System;
using System.Collections;
using UnityEngine;

public class CerebralBoreSidewaysScript : WeaponScript
{
	public AudioClip drillSound;

	public GameObject[] drillPSPrefab = new GameObject[2];

	public GameObject[] drillFinishPSPrefab = new GameObject[2];

	protected double updateTime = 0.02;

	protected double timestamp;

	protected bool directionflag;

	public GameObject JumpPoint;

	public float jumpTime = 1f;

	public float drillChange = 85f;

	protected double Jumptimestamp;

	protected bool isGrounded = true;

	public int jumpFource = 500;

	public int jumpForwardForce = 500;

	public int jumpMultitude = 5;

	public int jumpShock = 1;

	public int jumpCount = -1;

	public float bloodMultFactor = 1.4f;

	public bool keepLooking = true;

	public bool drilling;

	public GameObject body;

	public float timeBetweenDrills = 0.1f;

	public float bossHeadRadius = 0.32f;

	public int drillCount = 3;

	public float drillTime = 0.1f;

	public GameObject AttachRemainFish;

	public Transform mouth;

	protected BossScript boss;

	protected override void Awake()
	{
		base.Awake();
		Jumptimestamp = Time.time;
	}

	protected override void Start()
	{
		base.Start();
		StartCoroutine(SetLookAtBoss());
	}

	protected IEnumerator SetLookAtBoss()
	{
		yield return new WaitForSeconds(0.5f);
		keepLooking = true;
		GetComponent<AutoShakeScript>().shakeFlag = true;
	}

	protected override void Update()
	{
		base.Update();
		if (!(base.rigidbody != null) || drilling)
		{
			return;
		}
		if (jumpCount > 0 || jumpCount == -1)
		{
			if ((double)Time.fixedTime - Jumptimestamp > (double)jumpTime)
			{
				Jumptimestamp = Time.time;
				if (boss == null)
				{
					boss = PlayScene.instance.GetCurrentBoss();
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
		try
		{
			Vector3 forward = PlayScene.instance.GetCurrentBoss().head.transform.position - base.transform.position;
			if (PlayScene.instance.GetCurrentBoss().head.transform.position.x > base.transform.position.x && !directionflag)
			{
				Vector3 localScale = base.transform.localScale;
				localScale.x *= -1f;
				base.transform.localScale = localScale;
				directionflag = true;
			}
			else if (PlayScene.instance.GetCurrentBoss().head.transform.position.x < base.transform.position.x && directionflag)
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
		catch (Exception)
		{
		}
	}

	protected override void OnCollisionEnter(Collision collision)
	{
		float sqrMagnitude = collision.relativeVelocity.sqrMagnitude;
		if (!(collision.gameObject.tag == "BodyPart"))
		{
			return;
		}
		Jumptimestamp = Time.time;
		SendBossDamage(collision);
		GHTool.PlaySound(collideBossSounds, base.transform.position);
		if (explosionPSOnBossPrefab != null)
		{
			Vector3 vector = (base.transform.position + collision.transform.position) / 2f;
			vector.z = -0.7f;
			DoExplosion(explosionPSOnBossPrefab[base.weaponLevelInInt], explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, theTransform.position);
		}
		float num = 1f;
		float num2 = 0.3f;
		if (collision.gameObject.name == "head")
		{
			GetComponent<AutoShakeScript>().shakeFlag = false;
			if ((float)UnityEngine.Random.Range(0, 100) < drillChange)
			{
				Transform transform = collision.gameObject.transform;
				Quaternion rotation = Quaternion.LookRotation(transform.position - theTransform.position, new Vector3(0f, 0f, -1f));
				rotation.x = 0f;
				rotation.y = 0f;
				theTransform.rotation = rotation;
				theTransform.position = transform.position + (theTransform.position - transform.position).normalized * bossHeadRadius;
				theTransform.parent = collision.gameObject.transform;
				drilling = true;
				ResetDestroyTimer(7f);
				UnityEngine.Object.Destroy(base.rigidbody);
				UnityEngine.Object.Destroy(GetComponent<DraggableObject>());
				StartCoroutine(Drill(collision));
			}
		}
		else
		{
			num = 0.5f;
			num2 = 0.2f;
		}
	}

	private IEnumerator Drill(Collision collision)
	{
		Transform bossHeadT = collision.gameObject.transform;
		float drillAmount = (bossHeadRadius - 0.1f) / (float)drillCount;
		yield return new WaitForSeconds(drillTime);
		if (GameModel.instance.serverVars.isInReview || GameModel.instance.BelowLevelToHaveBlood())
		{
			drillPSPrefab[base.weaponLevelInInt] = explosionPSOnWallPrefab[0];
		}
		GameObject drillPS = PlayScene.instance.InstantiateManagedGO(drillPSPrefab[base.weaponLevelInInt], mouth.position, theTransform.rotation);
		drillPS.transform.rotation = theTransform.rotation;
		drillPS.transform.parent = bossHeadT.transform;
		ParticleSystem[] ps = drillPS.GetComponentsInChildren<ParticleSystem>();
		for (int i = 0; i < drillCount; i++)
		{
			float localPosMag = theTransform.localPosition.magnitude;
			Vector3 newLocalPos = theTransform.localPosition.normalized * (localPosMag - drillAmount);
			newLocalPos.z = theTransform.localPosition.z;
			if (drillSound != null)
			{
				GHTool.PlaySound(drillSound, theTransform.position);
			}
			ParticleSystem[] array = ps;
			foreach (ParticleSystem ps3 in array)
			{
				if (!GameModel.instance.serverVars.isInReview && !GameModel.instance.BelowLevelToHaveBlood())
				{
					ps3.enableEmission = true;
					ps3.Play();
				}
			}
			GetComponent<AutoShakeScript>().shakeFlag = true;
			StartCoroutine(DrillAnim(newLocalPos));
			yield return new WaitForSeconds(drillTime * 0.4f);
			ParticleSystem[] array2 = ps;
			foreach (ParticleSystem ps2 in array2)
			{
				if (!GameModel.instance.serverVars.isInReview && !GameModel.instance.BelowLevelToHaveBlood())
				{
					ps2.emissionRate *= bloodMultFactor;
					ps2.enableEmission = false;
				}
			}
			yield return new WaitForSeconds(drillTime * 0.6f + 0.01f);
			SendBossDamage(collision);
			theTransform.localPosition = newLocalPos;
			GetComponent<AutoShakeScript>().shakeFlag = false;
			yield return new WaitForSeconds(timeBetweenDrills);
		}
		DestroyWeapon();
	}

	private IEnumerator DrillAnim(Vector3 newLocalPos)
	{
		for (float timeSoFar = 0f; timeSoFar < drillTime - 0.1f; timeSoFar += 0.016666f)
		{
			yield return new WaitForSeconds(0.016666f);
			theTransform.localPosition += (newLocalPos - theTransform.localPosition) * (timeSoFar / drillTime);
		}
	}

	public override void DestroyWeapon()
	{
		StartCoroutine(SelfDestruct());
	}

	private IEnumerator SelfDestruct()
	{
		if (base.rigidbody != null)
		{
			if (UnityEngine.Random.Range(0, 100) < 50)
			{
				GetComponent<Rigidbody>().AddForce(900f, 660f, 0f);
			}
			else
			{
				GetComponent<Rigidbody>().AddForce(-900f, 660f, 0f);
			}
		}
		GetComponent<Collider>().isTrigger = true;
		yield return new WaitForSeconds(1.5f);
		UnityEngine.Object.Destroy(base.gameObject);
	}
}
