using UnityEngine;

public class OrnamentWeaponScript : FruitWeaponScript
{
	public bool destroyOnHit = true;

	public AudioClip[] jingles;

	private static int jingleNotes = -6;

	private bool isAttachedToCeiling;

	public GameObject snowSpawnPS;

	private static int attachedToCeilingNum;

	public int maxAttachToCeiling = 7;

	public GameObject attachmentPS;

	public GameObject miniExplodePS;

	private static int totalOrnaments;

	public int maxOrnaments = 20;

	protected override void Start()
	{
		base.Start();
		totalOrnaments++;
		if (totalOrnaments > maxOrnaments)
		{
			Object.Destroy(base.gameObject);
		}
	}

	protected override void OnCollisionEnter(Collision collision)
	{
		float sqrMagnitude = collision.relativeVelocity.sqrMagnitude;
		if (collision.gameObject.tag == "BodyPart" && sqrMagnitude > velocityToExplode)
		{
			SendBossDamage(collision);
			if (GetCurrentExplosionPrefab() != null)
			{
				Vector3 iPosition = (base.transform.position + collision.transform.position) / 2f;
				iPosition.z = -0.7f;
				if (!isAttachedToCeiling)
				{
					DoExplosion(explosionRadius, explosionForce, explosionUpwardMult, iPosition);
				}
				else
				{
					GameObject gameObject = Object.Instantiate(miniExplodePS, base.gameObject.transform.position, Quaternion.identity) as GameObject;
				}
				if (collision.gameObject.name == "head")
				{
					int num = 0;
					if (jingleNotes > 0)
					{
						num = jingleNotes;
					}
					GHUtility.PlaySound(jingles[num], base.transform.position);
					jingleNotes++;
					if (jingleNotes > 4)
					{
						jingleNotes = -7;
					}
				}
				else
				{
					int num2 = 0;
					if (jingleNotes > 0)
					{
						num2 = jingleNotes;
					}
					GHUtility.PlaySound(jingles[num2], base.transform.position);
				}
			}
			if (destroyOnHit)
			{
				DestroyWeapon();
			}
		}
		if (collision.gameObject.name == "Top Wall" && attachedToCeilingNum < maxAttachToCeiling)
		{
			GameObject gameObject2 = Object.Instantiate(attachmentPS, base.gameObject.transform.position, Quaternion.identity) as GameObject;
			Vector3 position = base.gameObject.transform.position;
			position.y -= 0.3f;
			base.gameObject.transform.position = position;
			FixedJoint fixedJoint = base.gameObject.AddComponent<FixedJoint>();
			fixedJoint.connectedBody = collision.gameObject.rigidbody;
			isAttachedToCeiling = true;
			attachedToCeilingNum++;
			int num3 = 0;
			if (jingleNotes > 0)
			{
				num3 = jingleNotes;
			}
			GHUtility.PlaySound(jingles[num3], base.transform.position);
			jingleNotes++;
			if (jingleNotes > 4)
			{
				jingleNotes = -7;
			}
		}
	}

	public override void DoExplosion(float iRadius, float iPower, float iUpwardMult, Vector3 iPosition, GameObject collisionGO)
	{
		Vector3 iPosition2 = iPosition;
		if (destroyAnimationInFrontOfBoss)
		{
			iPosition2.z = -0.7f;
		}
		if (prefabExplosion != null && !isAttachedToCeiling)
		{
			GameObject gameObject = GameController.instance.InstantiatePS(prefabExplosion, iPosition2, Quaternion.identity);
			if (collisionGO != null && gameObject != null)
			{
				gameObject.transform.parent = collisionGO.transform;
			}
		}
		GHUtility.PlaySound(explosionSounds, iPosition);
		AddForceAndTorque(torqueToOthers, iRadius, iPower, iUpwardMult, iPosition);
		AddWallRemains(iPosition);
	}

	public override void DestroyWeapon()
	{
		if (isAttachedToCeiling)
		{
			GameObject gameObject = Object.Instantiate(snowSpawnPS, base.gameObject.transform.position, Quaternion.identity) as GameObject;
		}
		DestroyWeapon(autoDestoried: false);
	}

	public override void DestroyWeapon(bool autoDestoried)
	{
		if (prefabDestroyAnimation != null && !isAttachedToCeiling)
		{
			Vector3 position = base.gameObject.transform.position;
			if (destroyAnimationInFrontOfBoss)
			{
				position.z = -0.54f;
			}
			GameController.instance.InstantiatePS(prefabDestroyAnimation, position, Quaternion.identity);
		}
		Object.Destroy(base.gameObject);
	}

	public void OnDestroy()
	{
		if (isAttachedToCeiling)
		{
			attachedToCeilingNum--;
		}
		totalOrnaments--;
	}
}
