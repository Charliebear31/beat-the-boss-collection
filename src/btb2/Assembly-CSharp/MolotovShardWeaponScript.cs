using UnityEngine;

public class MolotovShardWeaponScript : ShardsWeaponScript
{
	public GameObject shardFirePS;

	protected GameObject shardFireGO;

	protected override void Start()
	{
		base.Start();
		shardFireGO = null;
		if (shardFirePS != null)
		{
			shardFireGO = PlayScene.instance.InstantiateManagedGO(shardFirePS, base.rigidbody.position, base.rigidbody.rotation);
			if (shardFireGO != null)
			{
				shardFireGO.transform.parent = base.transform;
			}
		}
	}

	public override void DestroyWeapon()
	{
		base.DestroyWeapon();
		MolotovWeaponManager.shardCount--;
	}
}
