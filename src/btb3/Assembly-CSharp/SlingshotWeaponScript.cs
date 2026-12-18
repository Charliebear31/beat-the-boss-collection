using UnityEngine;

public class SlingshotWeaponScript : WeaponScript
{
	public int playSoundLimit = 3;

	public float dizzyChance = 0.15f;

	protected override void OnCollisionEnter(Collision iCollision)
	{
		if (!hasCollided)
		{
			GameObject gameObject = null;
			if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
			{
				gameObject = GetExplosionPrefabOnBoss();
				SendBossDamage(iCollision);
				RockForce(iCollision.gameObject.GetComponent<Rigidbody>());
				if (Random.value < dizzyChance)
				{
					PlayScene.instance.GetBoss().PlayDizzyAction();
				}
			}
			else
			{
				gameObject = GetExplosionPrefabOnWall();
			}
			Vector3 position = theTransform.position;
			if (explosionPSInFrontOfBoss)
			{
				position.z = -0.7f;
			}
			if (gameObject != null)
			{
				PlayScene.instance.InstantiateManagedGO(gameObject, position, Quaternion.identity);
			}
			SoundManager.instance.PlaySound(explosionSounds, theTransform.position);
			if (remainPrefabs.Length > 0)
			{
				CreateRemains(iCollision.gameObject, iCollision.transform.position, remainPrefabs[0]);
			}
		}
		hasCollided = true;
		if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			PlaySound(collideBossSounds, iCollision.transform.position, 1f);
		}
		else
		{
			PlaySound(collideWallSounds, iCollision.transform.position, 0.5f);
		}
	}

	protected void RockForce(Rigidbody target)
	{
		target.AddTorque(0f, 0f, explosionTorque);
		target.AddExplosionForce(explosionForce, theTransform.position, explosionRadius);
	}

	protected void PlaySound(AudioClip[] clips, Vector3 pos, float volume)
	{
		if (playSoundLimit > 0)
		{
			SoundManager.instance.PlaySound(clips, pos, volume);
			playSoundLimit--;
		}
	}
}
