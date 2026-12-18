using UnityEngine;

public class CandleDropScript : GunWeaponScript
{
	public GameObject puddle;

	public float puddleChance;

	protected override void OnCollisionEnter(Collision iCollision)
	{
		if (iCollision.collider.tag == GHConst.TAG_WALL && Random.value < puddleChance)
		{
			Vector3 point = iCollision.contacts[0].point;
			point.y += 0.01f;
			GameObject gameObject = Object.Instantiate(puddle, point, Quaternion.identity);
		}
		base.OnCollisionEnter(iCollision);
	}
}
