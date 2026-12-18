using UnityEngine;

public class FlakCannonWeaponScript : GunWeaponScript
{
	public int maxBounces = 2;

	private int bounceCount;

	public bool randomBouncesOffWalls;

	private Vector3 vel;

	private Rigidbody rb;

	protected override void Start()
	{
		base.Start();
		rb = base.gameObject.rigidbody;
	}

	protected override void Update()
	{
		vel = rb.velocity;
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		if (iCollision.gameObject.tag == GHConst.TAG_WALL)
		{
			bounceCount++;
			Vector3 velocity = vel;
			if (iCollision.collider.name == "LeftWall" || iCollision.collider.name == "RightWall")
			{
				velocity.x *= -1f;
				velocity.y *= ((Random.value <= 0.5f || !randomBouncesOffWalls) ? 1 : (-1));
			}
			else if (iCollision.collider.name == "TopWall" || iCollision.collider.name == "BottomWall")
			{
				velocity.y *= -1f;
				velocity.x *= ((Random.value <= 0.5f || !randomBouncesOffWalls) ? 1 : (-1));
			}
			base.gameObject.rigidbody.velocity = velocity;
		}
		if (bounceCount > maxBounces || iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			base.OnCollisionEnter(iCollision);
		}
	}
}
