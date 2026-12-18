using UnityEngine;

public class DubstepGunWeaponScript : GunWeaponScript
{
	protected override void OnCollisionEnter(Collision iCollision)
	{
		base.OnCollisionEnter(iCollision);
		if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			BossScript currentBoss = PlayScene.instance.GetCurrentBoss();
			if (currentBoss != null)
			{
				currentBoss.PlayDancingAction(0.3f);
			}
		}
	}
}
