using UnityEngine;

public class NeedleWeaponScript : ArrowWeaponScript
{
	public GameObject needleOnStabPSPrefab;

	protected override void Update()
	{
		base.Update();
	}

	public override void DoExplosion(float iRadius, float iPower, float iUpwardMult, Vector3 iPosition, GameObject collisionGO)
	{
		base.DoExplosion(iRadius, iPower, iUpwardMult, iPosition, collisionGO);
	}

	protected override void OnCollisionEnter(Collision collision)
	{
		bool flag = false;
		if (firstWallGO != null)
		{
			MonoBehaviour.print("first wall name:" + firstWallGO.name);
		}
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
				DoExplosion(explosionRadius, explosionForce, explosionUpwardMult, position, collision.gameObject);
				GameObject gameObject = GameController.instance.InstantiatePS(needleOnStabPSPrefab, Vector3.zero, Quaternion.identity);
				gameObject.transform.parent = base.gameObject.transform;
				gameObject.transform.localPosition = new Vector3(0f, 0.43f, 0f);
			}
			else if (collision.gameObject.tag == "Wall")
			{
				MonoBehaviour.print("firt wall grabbed:" + firstWallGrabbed);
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
					DoExplosion(explosionRadius, explosionForce, explosionUpwardMult, position);
					MonoBehaviour.print("explode at wall:" + collision.gameObject.name);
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
				DoExplosion(explosionRadius, explosionForce, explosionUpwardMult, position);
				MonoBehaviour.print("explode at other object:" + collision.gameObject.name);
			}
			if (!flag && flag2)
			{
				Object.Destroy(base.rigidbody);
			}
		}
		MonoBehaviour.print("roard: is first wall:" + flag);
		if (!flag)
		{
			hasAttached = true;
			if (destroyColliderAfterStabbed)
			{
				StartCoroutine(MakeWeaponLight());
			}
			if (willDetonateOtherObjects)
			{
				DetonateObject(collision.gameObject);
			}
			if (DESTROY_AFTER_EXPLOSION)
			{
				DestroyWeapon();
			}
		}
	}

	protected override void AddWallRemains(Vector3 iPosition)
	{
		base.AddWallRemains(iPosition);
	}
}
