using UnityEngine;

public class RocketWeaponScript : ArrowWeaponScript
{
	public GameObject[] explosionPrefab = new GameObject[2];

	public float[] chanceToSeverLimbsOnHit = new float[2];

	public GameObject smokeRemainPS;

	protected override void OnCollisionEnter(Collision iCollision)
	{
		DoExplosionWithDamage(explosionRadius, explosionForce, explosionUpwardMult, base.gameObject.transform.position);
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
					if ((bool)collider.rigidbody)
					{
						collider.rigidbody.AddExplosionForce(iPower, iPosition, iRadius, iUpwardMult);
					}
					if (canDetonateOtherObject)
					{
						DetonateObject(collider.gameObject);
					}
				}
			}
		}
		PlayScene.instance.mainCameraScript.shakeCamera(0.115f, 0.007f);
		if (smokeRemainPS != null)
		{
			smokeRemainPS.transform.parent = null;
			smokeRemainPS.particleSystem.enableEmission = false;
			smokeRemainPS.AddComponent<destroyThisTimed>().destroyTime = 2f;
		}
		DestroyWeapon();
	}
}
