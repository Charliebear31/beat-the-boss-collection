using UnityEngine;

public class MirroredGunWeaponScript : GunWeaponScript
{
	protected override void OnCollisionEnter(Collision iCollision)
	{
		if (!hasCollided)
		{
			GameObject gameObject = null;
			if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
			{
				gameObject = GetExplosionPrefabOnBoss();
				GHTool.PlaySound(collideBossSounds, iCollision.transform.position);
				SendBossDamage(iCollision);
				bool flag = false;
				if (iCollision.gameObject.transform.position.x < 0f)
				{
					flag = true;
				}
				float num = 3f;
				Vector3 velocity = iCollision.gameObject.rigidbody.velocity;
				if (flag)
				{
					if (velocity.x <= num)
					{
						velocity.x = num;
					}
					else
					{
						velocity.x += num;
					}
				}
				else if (velocity.x >= -1f * num)
				{
					velocity.x = -1f * num;
				}
				else
				{
					velocity.x -= num;
				}
				iCollision.gameObject.rigidbody.velocity = velocity;
			}
			else if (iCollision.gameObject.tag == GHConst.TAG_WALL || doWallExplosionOnOthers)
			{
				gameObject = GetExplosionPrefabOnWall();
				GHTool.PlaySound(collideWallSounds, iCollision.transform.position);
			}
			else
			{
				gameObject = GetExplosionPrefabOnWall();
				GHTool.PlaySound(collideWallSounds, iCollision.transform.position);
			}
			DoExplosion(gameObject, explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, theTransform.position);
			if (remainPrefabs.Length > 0)
			{
				CreateRemains(iCollision.gameObject, iCollision.transform.position, remainPrefabs[0]);
			}
		}
		hasCollided = true;
		if (destroyOnCollision)
		{
			DestroyWeapon();
		}
	}
}
