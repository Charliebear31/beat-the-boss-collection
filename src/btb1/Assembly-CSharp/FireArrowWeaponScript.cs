using UnityEngine;

public class FireArrowWeaponScript : GunWeaponScript
{
	public float timeToExplode;

	public GameObject firePS;

	protected override void Start()
	{
		base.Start();
	}

	protected override void Update()
	{
		base.Update();
		if (timeToExplode < 0f)
		{
			DoExplosionWithDamage(explosionRadius, explosionForce, explosionUpwardMult, base.transform.position);
		}
		else
		{
			timeToExplode -= Time.deltaTime;
		}
	}

	protected override void OnCollisionEnter(Collision collision)
	{
		if (collision.gameObject.tag == "Launcher")
		{
			return;
		}
		bool flag = false;
		if (!hasAttached)
		{
			bool flag2 = false;
			Vector3 position = base.transform.position;
			if (collision.gameObject.tag == "BodyPart")
			{
				position = (base.transform.position + collision.transform.position) / 2f;
				hasStabbedBoss = true;
				SendBossDamage(collision);
				if (willAttachToBoss)
				{
					flag2 = true;
					base.transform.parent = collision.transform;
				}
				GHUtility.PlaySound(collideBossSounds, base.transform.position);
			}
			else if (collision.gameObject.tag == "Wall")
			{
				if (!firstWallGrabbed)
				{
					firstWallGO = collision.gameObject;
					firstWallGrabbed = true;
					flag = true;
				}
				if (firstWallGrabbed && firstWallGO == collision.gameObject)
				{
					flag = true;
				}
				if (!flag)
				{
					if (willAttachToWall)
					{
						flag2 = true;
						base.transform.parent = collision.transform;
						prefabExplosion = PrefabPSWall;
					}
					GHUtility.PlaySound(collideWallSounds, base.transform.position);
				}
			}
			else
			{
				if (willAttachToWall)
				{
					flag2 = true;
					base.transform.parent = collision.transform;
					prefabExplosion = PrefabPSWall;
				}
				GHUtility.PlaySound(collideWallSounds, base.transform.position);
			}
			if (!flag && flag2)
			{
				Object.Destroy(base.rigidbody);
			}
		}
		if (!flag)
		{
			hasAttached = true;
			if (destroyColliderAfterStabbed)
			{
				StartCoroutine(MakeWeaponLight());
			}
		}
	}

	public virtual void DoExplosionWithDamage(float iRadius, float iPower, float iUpwardMult, Vector3 iPosition)
	{
		Vector3 iPosition2 = iPosition;
		if (destroyAnimationInFrontOfBoss)
		{
			iPosition2.z = -0.54f;
		}
		GameObject currentExplosionPrefab = GetCurrentExplosionPrefab();
		if (currentExplosionPrefab != null)
		{
			GameController.instance.InstantiatePS(currentExplosionPrefab, iPosition2, Quaternion.identity);
			if (explosionSounds.Length > 0)
			{
				GHUtility.PlaySound(explosionSounds, base.transform.position);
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
						if ((bool)component && component.bodyPartType == BodyPartType.Body)
						{
							SendBossDamage(component);
						}
						if ((bool)collider.rigidbody)
						{
							collider.rigidbody.AddExplosionForce(iPower, iPosition, iRadius, iUpwardMult);
						}
						DetonateObject(collider.gameObject);
					}
				}
			}
		}
		DestroyWeapon();
	}
}
