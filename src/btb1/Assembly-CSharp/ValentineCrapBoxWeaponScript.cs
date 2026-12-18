using UnityEngine;

public class ValentineCrapBoxWeaponScript : MeleeWeaponScript
{
	public float[] COOL_DOWN_RAPID_CLICK = new float[3] { 0.8f, 0.4f, 0.2f };

	public GameObject chocolatePrefab;

	public GameObject heartPrefab;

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
		if ((explosionCount >= maximumExplosionTimes && maximumExplosionTimes != -1) || !(explosionCoolDownTimer <= 0f) || (dragger != null && !dragger.isBeingDragged && onlyExplodeOnDragged) || !(sqrMagnitude >= velocityToExplode))
		{
			return;
		}
		if (collision.gameObject.tag == "BodyPart")
		{
			BodyPart component = collision.gameObject.GetComponent<BodyPart>();
			new MessageAttackBoss(component, damage[currentLevel], weaponType, woundType, coinsPerHit[currentLevel] * 0.4f, criticalMultiplier);
			GHUtility.PlaySound(collideBossSounds, base.transform.position);
			DoExplosion(explosionRadius, explosionForce, explosionUpwardMult, base.gameObject.transform.position);
			explosionCoolDownTimer = explosionCoolDown;
			explosionCount++;
			if (explosionCount >= maximumExplosionTimes)
			{
				DoChocolateExplosion();
			}
		}
		else
		{
			GHUtility.PlaySound(collideWallSounds, base.transform.position);
			explosionCoolDownTimer = explosionCoolDown;
			explosionCount++;
			if (explosionCount >= maximumExplosionTimes)
			{
				DoChocolateExplosion();
			}
		}
	}

	protected void DoChocolateExplosion()
	{
		int num = Random.Range(1, 5);
		float num2 = 37.9f;
		for (int i = 0; i < num; i++)
		{
			float angle = num2 * (float)i - num2 * (float)i / 2f;
			Vector3 vector = Quaternion.AngleAxis(angle, Vector3.forward) * Vector3.up;
			if (Random.value < 0.5f)
			{
				GameObject gameObject = Object.Instantiate(chocolatePrefab, base.transform.position + vector * 0.95f, Quaternion.identity) as GameObject;
				gameObject.rigidbody.AddForce(vector * 350f, ForceMode.Acceleration);
			}
			else
			{
				GameObject gameObject2 = Object.Instantiate(heartPrefab, base.transform.position + vector * 0.95f, Quaternion.identity) as GameObject;
				gameObject2.rigidbody.AddForce(vector * 350f, ForceMode.Acceleration);
			}
		}
		DestroyWeapon();
	}
}
