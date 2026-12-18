using UnityEngine;

public class DragonBulletScript : ArrowWeaponScript
{
	public GameObject flameRemainsPS;

	private GameObject flameRemainsGO;

	public float forceX = 100f;

	public bool pushRight = true;

	public bool psRemain = true;

	public WoundID woundType = WoundID.Burn;

	private bool setWoundType;

	protected override void OnCollisionEnter(Collision iCollision)
	{
		if (!setWoundType)
		{
			woundID = woundType;
			setWoundType = true;
		}
		base.OnCollisionEnter(iCollision);
		if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			if (!pushRight)
			{
				forceX *= -1f;
			}
			iCollision.gameObject.rigidbody.AddForce(forceX, 0f, 0f);
			if (psRemain)
			{
				flameRemainsGO = PlayScene.instance.InstantiateManagedGO(flameRemainsPS, iCollision.contacts[0].point, Quaternion.identity);
				if (flameRemainsGO != null)
				{
					flameRemainsGO.transform.parent = iCollision.gameObject.transform;
				}
			}
		}
		else if (psRemain && Random.value > 0.5f)
		{
			flameRemainsGO = PlayScene.instance.InstantiateManagedGO(flameRemainsPS, iCollision.contacts[0].point, Quaternion.identity);
			if (flameRemainsGO != null)
			{
				flameRemainsGO.transform.parent = iCollision.gameObject.transform;
			}
		}
	}
}
