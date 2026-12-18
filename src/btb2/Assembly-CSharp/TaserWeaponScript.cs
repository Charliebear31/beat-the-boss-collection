using UnityEngine;

public class TaserWeaponScript : PointTowardsBossActionMeleeWeapon
{
	protected override void OnCollisionEnter(Collision iCollision)
	{
		float sqrMagnitude = base.gameObject.rigidbody.velocity.sqrMagnitude;
		GameObject gameObject = null;
		if (!hasCollidedBoss && iCollision.gameObject.tag == GHConst.TAG_BODY_PART && sqrMagnitude >= hitBossVelocitySquare && IsBeingDragged && !hasCollidedBoss)
		{
			gameObject = explosionPSOnBossPrefab[base.weaponLevelInInt];
			hasCollidedBoss = true;
			SendBossDamage(iCollision);
			BossScript boss = PlayScene.instance.GetBoss();
			StopCoroutine("RunHitCoolDownTimer");
			StartCoroutine(RunHitCoolDownTimer());
			if (Random.Range(1, 100) < 15 * (1 + base.weaponLevelInInt))
			{
				boss.PlayElectrifiedAction(iPlayUntilStopped: false);
			}
			else
			{
				boss.PlayTwitchingAction();
			}
			DoExplosion(gameObject, explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, iCollision.gameObject.transform.position);
			GHTool.PlaySound(collideBossSounds, base.transform.position);
		}
		else if (sqrMagnitude >= hitWallVelocitySquare && iCollision.gameObject.tag == GHConst.TAG_WALL)
		{
			gameObject = explosionPSOnWallPrefab[base.weaponLevelInInt];
			DoExplosion(gameObject, explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, theTransform.position);
		}
	}
}
