using System.Collections;
using UnityEngine;

public class CrossbowArrowWeaponScript : ArrowWeaponScript
{
	private Vector3 startPos;

	private Vector3 endPos;

	public float explosionTime;

	public GameObject[] explosionPrefab;

	public float[] chanceToSeverLimbsOnHit;

	protected override void Start()
	{
		base.Start();
		startPos = base.transform.position;
		Vector3 eulerAngles = initialRotation.eulerAngles;
		eulerAngles.z += 180f;
		initialRotation.eulerAngles = eulerAngles;
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		if (hasAttached)
		{
			return;
		}
		hasAttached = true;
		endPos = base.transform.position;
		Object.Destroy(base.rigidbody);
		Object.Destroy(base.collider);
		StartCoroutine(StartCountDown());
		if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			SendBossDamage(iCollision);
			GHTool.PlaySound(collideBossSounds[0]);
			Vector3 vector = endPos - startPos;
			vector.z = 0f;
			vector = vector.normalized;
			vector *= explosionForce;
			iCollision.gameObject.rigidbody.AddForce(vector);
			Vector3 zero = Vector3.zero;
			zero.z = explosionTorque;
			if ((double)Random.value > 0.5)
			{
				zero.z *= -1f;
			}
			PlayScene.instance.GetCurrentBoss().body.rigidbody.AddTorque(zero);
		}
		else if (iCollision.gameObject.tag == GHConst.TAG_WALL)
		{
			GHTool.PlaySound(collideWallSounds[0]);
		}
		if (hasAttached)
		{
			theTransform.parent = iCollision.transform;
			Vector3 localPosition = theTransform.localPosition;
			if (weaponInFrontOfBoss)
			{
				localPosition.z = -0.03f;
			}
			else
			{
				localPosition.z = 0.03f;
			}
			theTransform.localPosition = localPosition;
			theTransform.rotation = initialRotation;
		}
	}

	protected IEnumerator StartCountDown()
	{
		yield return new WaitForSeconds(explosionTime);
		Boom();
	}

	private void Boom()
	{
		float radius = explosionRadius;
		float num = explosionForce;
		float upwardsModifier = explosionUpwardMult;
		Vector3 position = base.gameObject.transform.position;
		Vector3 position2 = position;
		if (explosionPSInFrontOfBoss)
		{
			position2.z = -0.54f;
		}
		if (explosionPrefab[base.weaponLevelInInt] != null)
		{
			Object.Instantiate(explosionPrefab[base.weaponLevelInInt], position2, Quaternion.identity);
			if (explosionSounds.Length > 0)
			{
				GHTool.PlaySound(explosionSounds, base.transform.position);
			}
			if (explosionForce > 1f)
			{
				Collider[] array = Physics.OverlapSphere(position, radius);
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
						collider.rigidbody.AddExplosionForce(num, position, radius, upwardsModifier);
					}
				}
			}
		}
		DestroyWeapon();
	}
}
