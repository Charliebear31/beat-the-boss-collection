using System.Collections;
using UnityEngine;

public class ShurikenWeaponScript : WeaponScript
{
	public bool autoAim = true;

	protected Transform bossBodyTransform;

	protected Transform bossHeadTransform;

	public bool homingEnabled = true;

	public float homingForce = 100f;

	public float homingMaximumSpeed = 40f;

	public float homingRotateSpeed = 500f;

	public float doHomingWait = 1f;

	protected float weaponTimer;

	public GameObject shurikenGraphic;

	public int hitTimes = 3;

	protected override void Reset()
	{
		base.Reset();
		lastForever = false;
	}

	protected override void Awake()
	{
		base.Awake();
		bossBodyTransform = bossBody.transform;
		bossHeadTransform = bossHead.transform;
	}

	protected override void Start()
	{
		base.Start();
	}

	protected override void Update()
	{
		weaponTimer += Time.deltaTime;
		if (homingEnabled && base.rigidbody != null)
		{
			float num = homingForce * Time.deltaTime * base.gameObject.rigidbody.mass;
			Vector3 vector = GameController.instance.currentBossRef.body.transform.position - base.transform.position;
			base.gameObject.rigidbody.AddForce(vector * vector.sqrMagnitude * num, ForceMode.Force);
			if (base.gameObject.rigidbody.velocity.magnitude > homingMaximumSpeed)
			{
				base.gameObject.rigidbody.velocity = base.gameObject.rigidbody.velocity.normalized * homingMaximumSpeed;
			}
		}
		Vector3 eulerAngles = shurikenGraphic.transform.rotation.eulerAngles;
		eulerAngles.z -= Time.deltaTime * 700f;
		shurikenGraphic.transform.eulerAngles = eulerAngles;
	}

	public override void InitialLaunch(Vector3 aimPosition, float force)
	{
		Vector3 zero = Vector3.zero;
		GameObject gameObject = base.gameObject;
		if (autoAim || aimPosition == Vector3.zero)
		{
			Vector3 vector = (bossHeadTransform.position - bossBodyTransform.position) * Random.value + bossBodyTransform.position;
			zero = vector - gameObject.transform.position;
		}
		else
		{
			zero = aimPosition - gameObject.transform.position;
		}
		gameObject.rigidbody.AddForce(zero.normalized * initialForce * gameObject.rigidbody.mass);
		Quaternion rotation = Quaternion.LookRotation(zero, new Vector3(0f, 0f, -1f));
		rotation.x = 0f;
		rotation.y = 0f;
		gameObject.transform.rotation = rotation;
		GHUtility.PlaySound(creationSounds, base.transform.position);
	}

	protected override void OnCollisionEnter(Collision collision)
	{
		if (collision.gameObject.tag == "BodyPart")
		{
			DoExplosion(explosionRadius, explosionForce, explosionUpwardMult, base.gameObject.transform.position);
			SendBossDamage(collision);
			GHUtility.PlaySound(collideBossSounds, base.transform.position);
			homingEnabled = false;
			base.collider.enabled = false;
			StartCoroutine(doHomingAgain());
			hitTimes--;
			if (hitTimes <= 0)
			{
				StartCoroutine(DestorySoonAction());
			}
		}
	}

	private IEnumerator doHomingAgain()
	{
		yield return new WaitForSeconds(doHomingWait);
		homingEnabled = true;
		base.collider.enabled = true;
	}

	private IEnumerator DestorySoonAction()
	{
		yield return new WaitForSeconds(1f);
		Object.Destroy(base.gameObject);
	}
}
