using UnityEngine;

public class TaserGunWeaponScript : ArrowWeaponScript
{
	public float electrifiedTime = 1f;

	public AudioClip destroySound;

	protected override void OnCollisionEnter(Collision iCollision)
	{
		base.OnCollisionEnter(iCollision);
		if (hasStabbedBoss)
		{
			boss.PlayElectrifiedAction(electrifiedTime);
		}
	}

	public override void DestroyWeapon()
	{
		if (hasStabbedBoss)
		{
			SoundManager.instance.PlaySound(destroySound);
		}
		base.DestroyWeapon();
	}
}
