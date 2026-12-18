using UnityEngine;

public class HitBossBox : MonoBehaviour
{
	protected void OnCollisionEnter(Collision iCollision)
	{
		BossScript currentBoss = PlayScene.instance.GetCurrentBoss();
		if (!(currentBoss == null) && iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			float iVolume = 0.2f;
			if (Random.value < 0.5f)
			{
				GHTool.PlaySound(Sound.soundPunch1, base.transform.position, iVolume);
			}
			else
			{
				GHTool.PlaySound(Sound.soundPunch2, base.transform.position, iVolume);
			}
			currentBoss.AttackBoss(1f, 0.1f, WoundID.NoWound, WeaponID.None, currentBoss.head);
		}
	}
}
