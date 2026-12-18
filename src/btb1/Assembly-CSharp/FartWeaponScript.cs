using UnityEngine;

public class FartWeaponScript : WeaponScript
{
	public float[] COOL_DOWN_RAPID_CLICK = new float[3] { 0.4f, 0.35f, 0.3f };

	protected override void Start()
	{
		base.Start();
		GHUtility.PlaySound(creationSounds, base.transform.position, 0.333f * (float)(currentLevel + 1));
		Collider[] array = Physics.OverlapSphere(base.transform.position, explosionRadius);
		Collider[] array2 = array;
		foreach (Collider collider in array2)
		{
			if (collider.rigidbody != null)
			{
				if (torqueToOthers > 0.1f)
				{
					collider.rigidbody.AddTorque(0f, 0f, torqueToOthers);
				}
				if (explosionForce > 0.1f)
				{
					collider.rigidbody.AddExplosionForce(explosionForce, base.transform.position, explosionRadius, explosionUpwardMult);
				}
			}
			AttackObject(collider.gameObject);
		}
	}

	public void AttackObject(GameObject attachToObject)
	{
		if (!(attachToObject == null) && attachToObject.tag == "BodyPart" && attachToObject.GetComponent<BodyPart>().bodyPartType == BodyPartType.Head)
		{
			SendBossDamage(attachToObject.GetComponent<BodyPart>());
		}
	}

	public override void InitialLaunch(Vector3 aimPosition, float force)
	{
	}
}
