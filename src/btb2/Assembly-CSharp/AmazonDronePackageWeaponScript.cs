using UnityEngine;

public class AmazonDronePackageWeaponScript : WeaponScript
{
	public GameObject[] explosionPrefab = new GameObject[2];

	protected override void OnCollisionEnter(Collision iCollision)
	{
		if (!hasCollided)
		{
			GameObject gameObject = null;
			DoExplosion(base.transform.position);
		}
		hasCollided = true;
	}

	public override void DoExplosion(Vector3 iPosition)
	{
		DoExplosionWithDamage(explosionRadius, explosionForce, explosionUpwardMult, base.gameObject.transform.position);
	}

	public virtual void DoExplosionWithDamage(float iRadius, float iPower, float iUpwardMult, Vector3 iPosition)
	{
		Vector3 position = iPosition;
		if (explosionPSInFrontOfBoss)
		{
			position.z = -0.54f;
		}
		if (explosionPrefab[base.weaponLevelInInt] != null)
		{
			Object.Instantiate(explosionPrefab[base.weaponLevelInInt], position, Quaternion.identity);
		}
		if (explosionSounds.Length > 0)
		{
			GHTool.PlaySound(explosionSounds, base.transform.position);
		}
		if (explosionForce > 1f)
		{
			Collider[] array = Physics.OverlapSphere(iPosition, iRadius);
			Collider[] array2 = array;
			foreach (Collider collider in array2)
			{
				if ((bool)collider)
				{
					BodyPart component = collider.gameObject.GetComponent<BodyPart>();
					if (component != null && component.bodyPartType == BodyPartType.Head)
					{
						SendBossDamage(component);
					}
					if ((bool)collider.rigidbody)
					{
						collider.rigidbody.AddExplosionForce(iPower, iPosition, iRadius, iUpwardMult, ForceMode.Acceleration);
						collider.rigidbody.AddTorque(0f, 0f, explosionTorque);
					}
					if (canDetonateOtherObject)
					{
						DetonateObject(collider.gameObject);
					}
				}
			}
		}
		DestroyWeapon();
	}
}
