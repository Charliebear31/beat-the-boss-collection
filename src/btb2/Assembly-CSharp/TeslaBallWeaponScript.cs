using UnityEngine;

public class TeslaBallWeaponScript : GunWeaponScript
{
	protected override void OnCollisionEnter(Collision iCollision)
	{
		if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			BossScript boss = PlayScene.instance.GetBoss();
			boss.PlayElectrifiedAction(iPlayUntilStopped: false);
		}
		base.OnCollisionEnter(iCollision);
	}
}
