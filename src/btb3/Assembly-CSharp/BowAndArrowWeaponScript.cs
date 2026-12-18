using UnityEngine;

public class BowAndArrowWeaponScript : ArrowWeaponScript
{
	public enum ArrowType
	{
		Normal,
		Fire,
		Ice
	}

	public delegate void ArrowHitDelegate(bool HitBoss);

	public ParticleSystem trailEffect;

	public ArrowType arrowType;

	public ArrowHitDelegate arrowHitDelegate;

	private bool hasHit;

	protected override void OnCollisionEnter(Collision iCollision)
	{
		base.OnCollisionEnter(iCollision);
		if (weaponID == WeaponID.BowAndArrow && arrowHitDelegate != null && !hasHit)
		{
			if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
			{
				arrowHitDelegate(HitBoss: true);
			}
			else if (iCollision.gameObject.tag == GHConst.TAG_WALL)
			{
				arrowHitDelegate(HitBoss: false);
			}
			hasHit = true;
		}
	}

	public override void DestroyWeapon()
	{
		if (trailEffect != null)
		{
			trailEffect.transform.parent = null;
			trailEffect.enableEmission = false;
		}
		base.DestroyWeapon();
	}
}
