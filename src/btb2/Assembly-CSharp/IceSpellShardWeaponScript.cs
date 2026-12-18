using UnityEngine;

public class IceSpellShardWeaponScript : WeaponScript
{
	public GameObject IceSpikes;

	private int SpawnCount = 1;

	protected override void OnCollisionEnter(Collision iCollision)
	{
		base.OnCollisionEnter(iCollision);
		if (iCollision.gameObject.tag == GHConst.TAG_WALL && SpawnCount > 0)
		{
			base.gameObject.rigidbody.isKinematic = true;
			SpawnCount--;
		}
		if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART && SpawnCount > 0)
		{
			base.gameObject.rigidbody.isKinematic = true;
			base.gameObject.rigidbody.useGravity = false;
			Vector3 forward = iCollision.gameObject.transform.position - base.gameObject.transform.position;
			Quaternion rotation = Quaternion.LookRotation(forward, new Vector3(0f, 0f, -1f));
			rotation.x = 0f;
			rotation.y = 0f;
			base.transform.rotation = rotation;
			base.gameObject.transform.parent = iCollision.gameObject.transform;
			SpawnCount--;
		}
	}
}
