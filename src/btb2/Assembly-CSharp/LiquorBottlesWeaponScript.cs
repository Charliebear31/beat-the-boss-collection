using UnityEngine;

public class LiquorBottlesWeaponScript : ShardMakerWeaponScript
{
	public static int shotBottleCount;

	protected override void Update()
	{
		base.Update();
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		if (base.gameObject.GetComponent<DraggableObject>().isBeingDragged)
		{
			float sqrMagnitude = iCollision.relativeVelocity.sqrMagnitude;
			if (sqrMagnitude >= velocityToExplode)
			{
				GHTool.PlaySound(collideBossSounds, base.transform.position);
				DoExplosion(explosionPS[base.weaponLevelInInt], explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, base.transform.position);
				DestroyWeapon();
			}
			if (iCollision.gameObject.tag == GHConst.TAG_WALL)
			{
				GHTool.PlaySound(collideWallSounds, base.transform.position);
			}
			if (!(sqrMagnitude >= velocityToExplode))
			{
				return;
			}
			if (iCollision.gameObject.tag == "BodyPart")
			{
				SendBossDamage(iCollision, iCanSetExpression: false);
				if (!PlayScene.instance.GetBoss().IsBossDead())
				{
					PlayScene.instance.GetBoss().SetBossExpressionWithSound(BossExpression.Happy, BossSound.Eating);
				}
			}
			LiquorBottleWeaponManager.hitCount++;
			return;
		}
		base.OnCollisionEnter(iCollision);
		if (iCollision.gameObject.GetComponent<GunWeaponScript>() != null)
		{
			shotBottleCount++;
			if (shotBottleCount >= 4 && GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective61).objectiveState == ObjectiveState.Showing)
			{
				GameModel.instance.CompleteObjective(ObjectiveID.Objective61);
			}
		}
	}
}
