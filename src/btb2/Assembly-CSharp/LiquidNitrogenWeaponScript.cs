using UnityEngine;

public class LiquidNitrogenWeaponScript : WeaponScript
{
	protected override void OnCollisionEnter(Collision iCollision)
	{
		base.OnCollisionEnter(iCollision);
		Object.Destroy(base.gameObject);
	}
}
