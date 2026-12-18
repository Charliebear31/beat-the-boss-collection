using UnityEngine;

public class MeleeWeaponScript : WeaponScript
{
	public int subType;

	public bool onlyExplodeOnDragged = true;

	public Collider wallCollider;

	public GameObject forceDrivingObject;

	public float velocityToExplode;

	public int maximumExplosionTimes = -1;

	public float explosionCoolDown = 0.5f;

	public bool canOnlySlashBoss = true;

	public AudioClip[] allSoundSwing;

	public float MIN_SWING_VELOCITY = 20f;

	public float SWING_SOUND_COOL_DOWN = 0.5f;

	protected float swingCDTimer;

	public GHDraggableObject dragger;

	protected float explosionCoolDownTimer;

	protected int explosionCount;

	protected override void Reset()
	{
		base.Reset();
	}

	protected override void Awake()
	{
		base.Awake();
		forceDrivingObject = base.gameObject;
	}

	protected override void Start()
	{
		base.Start();
	}

	protected override void Update()
	{
		base.Update();
		if (swingCDTimer <= 0f && dragger != null && dragger.isBeingDragged && allSoundSwing.Length > 0)
		{
			float sqrMagnitude = forceDrivingObject.rigidbody.velocity.sqrMagnitude;
			if (sqrMagnitude >= MIN_SWING_VELOCITY)
			{
				GHUtility.PlaySound(allSoundSwing[0], base.transform.position);
				swingCDTimer = SWING_SOUND_COOL_DOWN;
			}
		}
		else
		{
			swingCDTimer -= Time.deltaTime;
		}
		if (explosionCoolDownTimer >= 0f)
		{
			explosionCoolDownTimer -= Time.deltaTime;
		}
		if (wallCollider != null)
		{
			wallCollider.enabled = !dragger.isBeingDragged;
		}
	}

	public override void InitialLaunch(Vector3 aimPosition, float force)
	{
		aimPosition = new Vector3(0f, 1f, 0f);
		base.gameObject.rigidbody.AddForce(aimPosition.normalized * force * base.gameObject.rigidbody.mass);
		Quaternion rotation = Quaternion.LookRotation(aimPosition, new Vector3(0f, 0f, -1f));
		rotation.x = 0f;
		rotation.y = 0f;
		base.gameObject.transform.rotation = rotation;
		GHUtility.PlaySound(creationSounds, base.transform.position);
	}

	protected override void OnCollisionEnter(Collision collision)
	{
		if ((explosionCount >= maximumExplosionTimes && maximumExplosionTimes != -1) || !(explosionCoolDownTimer <= 0f) || (dragger != null && !dragger.isBeingDragged && onlyExplodeOnDragged))
		{
			return;
		}
		float sqrMagnitude = collision.relativeVelocity.sqrMagnitude;
		if (sqrMagnitude >= velocityToExplode && collision.gameObject.tag == "BodyPart")
		{
			if (dragger != null && dragger.isBeingDragged)
			{
				SendBossDamage(collision);
			}
			else
			{
				BodyPart component = collision.gameObject.GetComponent<BodyPart>();
				new MessageAttackBoss(component, damage[currentLevel], weaponType, woundType, coinsPerHit[currentLevel] * 0.4f, criticalMultiplier);
			}
			GHUtility.PlaySound(collideBossSounds, base.transform.position);
			DoExplosion(explosionRadius, explosionForce, explosionUpwardMult, base.gameObject.transform.position);
			explosionCoolDownTimer = explosionCoolDown;
			explosionCount++;
		}
	}
}
