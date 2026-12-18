using System.Collections;
using UnityEngine;

public class ToiletBrushArrowWeaponScript : ArrowWeaponScript
{
	private Vector3 startPos;

	private Vector3 endPos;

	public float explosionTime;

	public GameObject[] explosionPrefab;

	public float[] chanceToSeverLimbsOnHit;

	private bool isDirty;

	public tk2dSprite arrowSprite;

	public GameObject[] poopRemains;

	public GameObject poopCollidePS;

	public void SetDirty(bool isDirty)
	{
		this.isDirty = isDirty;
		if (isDirty)
		{
			arrowSprite.SetSprite("ToiletBrushDirty");
		}
	}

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
		Object.Destroy(base.collider);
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
			if (isDirty)
			{
				GameObject gameObject = null;
				if (poopRemains.Length > 0)
				{
					gameObject = Object.Instantiate(poopRemains[Random.Range(0, poopRemains.Length)], GHConst.POS_OFF_SCREEN, Quaternion.identity) as GameObject;
				}
				if (gameObject != null)
				{
					float num = 0f;
					if (iCollision.gameObject.name.Contains("head"))
					{
						gameObject.transform.parent = PlayScene.instance.GetBossHeadTransform();
						num = 0.15f;
					}
					else
					{
						gameObject.transform.parent = PlayScene.instance.GetBossBodyTransform();
						num = 0.1f;
					}
					gameObject.transform.localPosition = new Vector3(Random.Range(0f - num, num), Random.Range(0f - num, num), -0.01f);
					gameObject.transform.Rotate(Vector3.forward, Random.Range(0f, 360f));
				}
			}
		}
		else if (iCollision.gameObject.tag == GHConst.TAG_WALL)
		{
			GHTool.PlaySound(collideWallSounds[0]);
		}
		if (isDirty)
		{
			PlayScene.instance.InstantiateManagedGO(poopCollidePS, base.collider.bounds.center, Quaternion.identity);
		}
		else
		{
			PlayScene.instance.InstantiateManagedGO(GetExplosionPrefabOnBoss(), base.collider.bounds.center, Quaternion.identity);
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
