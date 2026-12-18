using UnityEngine;

public class SwingMeleeWeaponScript : MeleeWeaponScript
{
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
		if (swingCDTimer <= 0f && dragger.isBeingDragged && allSoundSwing.Length > 0)
		{
			float magnitude = base.gameObject.rigidbody.angularVelocity.magnitude;
			if (magnitude >= MIN_SWING_VELOCITY)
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
	}

	protected override void OnCollisionEnter(Collision collision)
	{
		if ((explosionCount < maximumExplosionTimes || maximumExplosionTimes == -1) && explosionCoolDownTimer <= 0f && (dragger.isBeingDragged || !onlyExplodeOnDragged))
		{
			float magnitude = base.gameObject.rigidbody.angularVelocity.magnitude;
			MonoBehaviour.print("swing: " + magnitude);
			if (magnitude >= velocityToExplode && collision.gameObject.tag == "BodyPart")
			{
				SendBossDamage(collision);
				GHUtility.PlaySound(collideBossSounds, base.transform.position);
				DoExplosion(explosionRadius, explosionForce, explosionUpwardMult, base.gameObject.transform.position);
				explosionCoolDownTimer = explosionCoolDown;
			}
		}
	}
}
