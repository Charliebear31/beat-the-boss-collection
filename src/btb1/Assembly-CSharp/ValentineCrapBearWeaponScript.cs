using UnityEngine;

public class ValentineCrapBearWeaponScript : MeleeWeaponScript
{
	public AudioClip squeekSound;

	public float velocityToSqueek = 9f;

	public float squeekCoolDownTime = 0.2f;

	protected float squeekCoolDownTimer;

	public float[] COOL_DOWN_RAPID_CLICK = new float[3] { 0.8f, 0.4f, 0.2f };

	protected override void Update()
	{
		base.Update();
		squeekCoolDownTimer -= Time.deltaTime;
	}

	public override void InitialLaunch(Vector3 aimPosition, float force)
	{
		Vector3 zero = Vector3.zero;
		if (aimPosition == Vector3.zero)
		{
			float num = -0.3f;
			float num2 = 0.3f;
			float x = (num - num2) * Random.value + num2;
			zero = new Vector3(x, 1f, 0f);
		}
		else
		{
			zero = aimPosition - base.transform.position;
		}
		force *= initialForce;
		base.gameObject.rigidbody.AddForce(zero.normalized * force * base.gameObject.rigidbody.mass);
		Quaternion rotation = Quaternion.LookRotation(zero, new Vector3(0f, 0f, -1f));
		rotation.x = 0f;
		rotation.y = 0f;
		base.gameObject.transform.rotation = rotation;
		GHUtility.PlaySound(creationSounds, base.transform.position);
	}

	protected override void OnCollisionEnter(Collision collision)
	{
		float sqrMagnitude = collision.relativeVelocity.sqrMagnitude;
		if (sqrMagnitude >= velocityToSqueek && squeekCoolDownTimer <= 0f)
		{
			GHUtility.PlaySound(squeekSound, base.transform.position, (sqrMagnitude - velocityToSqueek) / velocityToSqueek);
			squeekCoolDownTimer = squeekCoolDownTime;
		}
		if ((explosionCount < maximumExplosionTimes || maximumExplosionTimes == -1) && explosionCoolDownTimer <= 0f && (!(dragger != null) || dragger.isBeingDragged || !onlyExplodeOnDragged) && sqrMagnitude >= velocityToExplode && collision.gameObject.tag == "BodyPart")
		{
			BodyPart component = collision.gameObject.GetComponent<BodyPart>();
			new MessageAttackBoss(component, damage[currentLevel], weaponType, woundType, coinsPerHit[currentLevel] * 0.4f, criticalMultiplier);
			GHUtility.PlaySound(collideBossSounds, base.transform.position);
			DoExplosion(explosionRadius, explosionForce, explosionUpwardMult, base.gameObject.transform.position);
			explosionCoolDownTimer = explosionCoolDown;
			explosionCount++;
			if (explosionCount >= maximumExplosionTimes)
			{
				DestroyWeapon();
			}
		}
	}
}
