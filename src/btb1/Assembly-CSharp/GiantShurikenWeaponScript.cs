using System.Collections;
using UnityEngine;

public class GiantShurikenWeaponScript : ArrowWeaponScript
{
	private const float ATTACK_TIME_MAX = 0.6f;

	private const float RELAUNCH_TIME_MAX = 3f;

	public GameObject giantShurikenSprite;

	public float rotateSpeedX;

	public float rotateSpeedY;

	public float rotateSpeedZ = 90f;

	private float attackTimer;

	private float relaunchTimer;

	private bool isLaunching;

	private Transform goTransform;

	protected override void Awake()
	{
		base.Awake();
	}

	protected override void Start()
	{
		base.Start();
		goTransform = base.gameObject.transform;
		if (giantShurikenSprite == null)
		{
			Transform transform = goTransform.FindChild("Sprite");
			if (transform != null)
			{
				giantShurikenSprite = transform.gameObject;
			}
		}
	}

	protected override void Update()
	{
		base.Update();
		Vector3 vector = new Vector3(rotateSpeedX, rotateSpeedY, rotateSpeedZ);
		base.transform.Rotate(vector * Time.deltaTime);
		if (hasStabbedBoss)
		{
			if (attackTimer > 0f)
			{
				attackTimer -= Time.deltaTime;
			}
			else
			{
				attackTimer = 0.6f;
				hasStabbedBoss = false;
			}
		}
		if (!isLaunching)
		{
			if (relaunchTimer > 0f)
			{
				relaunchTimer -= Time.deltaTime;
				return;
			}
			relaunchTimer = 3f;
			isLaunching = true;
			InitialLaunch(Vector3.zero, initialForce);
		}
	}

	public override void InitialLaunch(Vector3 aimPosition, float force)
	{
		float iDuration = timeToDestroy - 2f;
		StartCoroutine(HoveringKnife(iDuration, aimPosition, force));
	}

	protected IEnumerator HoveringKnife(float iDuration, Vector3 aimPosition, float force)
	{
		yield return new WaitForSeconds(0.2f);
		iDuration = COOL_DOWN_AUTO_FIRE[currentLevel];
		yield return new WaitForSeconds(iDuration);
		LaunchHoveringKnife();
	}

	public void LaunchHoveringKnife()
	{
		isLaunching = true;
		base.gameObject.rigidbody.isKinematic = false;
		base.InitialLaunch(Vector3.zero, initialForce);
		base.gameObject.layer = 18;
	}

	protected override void OnCollisionEnter(Collision collision)
	{
		if (!hasStabbedBoss)
		{
			Vector3 position = base.transform.position;
			if (collision.gameObject.tag == "BodyPart")
			{
				position = (base.transform.position + collision.transform.position) / 2f;
				hasStabbedBoss = true;
				SendBossDamage(collision);
				GHUtility.PlaySound(collideBossSounds, base.transform.position);
				DoExplosion(explosionRadius, explosionForce, explosionUpwardMult, position, collision.gameObject);
				StartCoroutine(MakeStationery());
			}
			else
			{
				isLaunching = false;
			}
		}
	}

	protected IEnumerator MakeStationery()
	{
		yield return new WaitForSeconds(0.3f);
		base.gameObject.rigidbody.isKinematic = true;
		InitialLaunch(Vector3.zero, initialForce);
	}
}
