using UnityEngine;

public class IcicleWeaponScript : ArrowWeaponScript
{
	public GameObject frostTrailPS;

	protected override void OnCollisionEnter(Collision iCollision)
	{
		if (iCollision.gameObject.tag == "Launcher")
		{
			return;
		}
		bool flag = false;
		if (firstWallGO != null)
		{
		}
		if (!hasAttached)
		{
			bool flag2 = false;
			Vector3 position = base.transform.position;
			if (iCollision.gameObject.tag == "BodyPart")
			{
				position = (base.transform.position + iCollision.transform.position) / 2f;
				hasStabbedBoss = true;
				SendBossDamage(iCollision);
				if (willAttachToBoss)
				{
					flag2 = true;
					base.transform.parent = iCollision.transform;
				}
				GameController.instance.currentBossRef.changeEntireBossColour(new Color(0.7f, 1f, 1f, 1f), 0.5f, dontHealColourUntilNextDeath: false, autoHealColor: true, 1f);
				GHUtility.PlaySound(collideBossSounds, base.transform.position);
				DoExplosion(explosionRadius, explosionForce, explosionUpwardMult, position, iCollision.gameObject);
			}
			else if (iCollision.gameObject.tag == "Wall")
			{
				if (!firstWallGrabbed)
				{
					firstWallGO = iCollision.gameObject;
					firstWallGrabbed = true;
					flag = true;
				}
				if (firstWallGrabbed && firstWallGO == iCollision.gameObject)
				{
					flag = true;
				}
				if (!flag)
				{
					if (willAttachToWall)
					{
						flag2 = true;
						base.transform.parent = iCollision.transform;
						prefabExplosion = PrefabPSWall;
					}
					GHUtility.PlaySound(collideWallSounds, base.transform.position);
					DoExplosion(explosionRadius, explosionForce, explosionUpwardMult, position);
				}
			}
			else
			{
				if (willAttachToWall)
				{
					flag2 = true;
					base.transform.parent = iCollision.transform;
					prefabExplosion = PrefabPSWall;
				}
				GHUtility.PlaySound(collideWallSounds, base.transform.position);
				DoExplosion(explosionRadius, explosionForce, explosionUpwardMult, position);
				MonoBehaviour.print("explode at other object:" + iCollision.gameObject.name);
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
			if (willDetonateOtherObjects)
			{
				DetonateObject(iCollision.gameObject);
			}
			if (DESTROY_AFTER_EXPLOSION)
			{
				DestroyWeapon();
			}
		}
	}
}
