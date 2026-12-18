using UnityEngine;

public class HighSchoolWaterScript : FastFoodIceCubeWeaponScript
{
	protected override void OnCollisionEnter(Collision iCollision)
	{
		hasHitFloor = true;
		base.OnCollisionEnter(iCollision);
	}

	protected override void Start()
	{
		base.Start();
		base.transform.localScale = Vector3.one * 0.1f;
		GHTool.ScaleTo(base.gameObject, Vector3.one, 1f);
	}
}
