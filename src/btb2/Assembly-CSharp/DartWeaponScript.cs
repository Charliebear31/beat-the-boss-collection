using UnityEngine;

public class DartWeaponScript : ArrowMultiColouredWeaponScript
{
	public GameObject RatedRBloodSpurtPrefab;

	public float chanceToBloodSpurt = 0.33f;

	protected override void OnCollisionEnter(Collision iCollision)
	{
		Transform transform = iCollision.transform;
		base.OnCollisionEnter(iCollision);
		if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			if (!hasAttached && willAttachToBoss)
			{
				hasAttached = true;
				hasStabbedBoss = true;
			}
			if (!PlayScene.instance.IsBackWall(transform.position))
			{
			}
		}
		else if (iCollision.gameObject.tag == GHConst.TAG_WALL || doWallExplosionOnOthers)
		{
			if (!hasAttached && willAttachToWall && canCollideWall)
			{
				hasAttached = true;
			}
		}
		else if (!hasAttached && willAttachToWall && canCollideWall)
		{
			hasAttached = true;
		}
		if (hasAttached)
		{
			Object.Destroy(base.gameObject.rigidbody);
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
			if (destroyColliderAfterStabbed)
			{
				base.gameObject.collider.enabled = false;
			}
		}
		if (GameModel.instance.serverVars.isInReview || GameModel.instance.BelowLevelToHaveBlood())
		{
			RatedRBloodSpurtPrefab = null;
		}
		if (GameModel.IsRatedR() && hasStabbedBoss && Random.value < chanceToBloodSpurt && RatedRBloodSpurtPrefab != null)
		{
			GameObject gameObject = Object.Instantiate(RatedRBloodSpurtPrefab, base.transform.position, base.transform.rotation) as GameObject;
			gameObject.transform.parent = base.transform;
		}
		if (destroyAfterExplosion)
		{
			DestroyWeapon();
		}
	}
}
