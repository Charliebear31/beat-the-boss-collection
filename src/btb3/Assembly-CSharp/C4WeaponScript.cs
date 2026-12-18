using UnityEngine;

public class C4WeaponScript : WeaponScript
{
	public float[] chanceToSeverLimbsOnHit = new float[2];

	public override void InitWeaponScript(Vector3 iWeaponPosition, int iWeaponLevel)
	{
		base.InitWeaponScript(iWeaponPosition, iWeaponLevel);
		Vector3 position = theTransform.position;
		position.z += Random.Range(-0.005f, 0.005f);
		theTransform.position = position;
		theTransform.rotation = Quaternion.Euler(0f, 0f, Random.Range(-90f, 90f));
	}

	public void Explode()
	{
		if (explosionSounds.Length > 0)
		{
			SoundManager.instance.PlaySound(explosionSounds, base.transform.position);
		}
		if (explosionForce > 1f)
		{
			Collider[] array = Physics.OverlapSphere(theTransform.position, explosionRadius);
			Collider[] array2 = array;
			foreach (Collider collider in array2)
			{
				if (!collider)
				{
					continue;
				}
				BodyPart component = collider.gameObject.GetComponent<BodyPart>();
				if (component != null)
				{
					if (component.bodyPartType == BodyPartType.Head)
					{
						SendBossDamage(component);
					}
					else if (GameModel.IsRatedR() && Random.value < chanceToSeverLimbsOnHit[base.weaponLevelInInt])
					{
						PlayScene.instance.GetBoss().SeverBossLimb(component.gameObject);
					}
				}
				if ((bool)collider.GetComponent<Rigidbody>())
				{
					collider.GetComponent<Rigidbody>().AddExplosionForce(explosionForce, theTransform.position, explosionRadius, explosionUpwardMult);
				}
			}
		}
		DestroyWeapon();
	}
}
