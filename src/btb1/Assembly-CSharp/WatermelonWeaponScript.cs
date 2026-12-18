using UnityEngine;

public class WatermelonWeaponScript : FruitWeaponScript
{
	public const int STATE_FULL = 0;

	public const int STATE_CRACKED = 1;

	public const int STATE_EXPLODED = 2;

	public const float CHANCE_EXPLODE = 0.3f;

	private int explodedState;

	private bool canFullWatermelonExplode;

	protected override void Reset()
	{
		base.Reset();
	}

	protected override void Awake()
	{
		base.Awake();
	}

	protected override void Start()
	{
		base.Start();
		if (Random.value < 0.3f)
		{
			canFullWatermelonExplode = true;
		}
	}

	protected override void Update()
	{
		base.Update();
	}

	protected override void OnCollisionEnter(Collision collision)
	{
		if (explodedState == 2 || !(collision.rigidbody.mass > 2f))
		{
			return;
		}
		float sqrMagnitude = collision.relativeVelocity.sqrMagnitude;
		if (explodedState == 0 && sqrMagnitude >= velocityToExplode)
		{
			tk2dSprite component = base.gameObject.GetComponent<tk2dSprite>();
			component.spriteId = component.GetSpriteIdByName("watermelon1");
			explodedState = 1;
			GHUtility.PlaySound(collideBossSounds, base.transform.position);
		}
		else if ((explodedState == 0 && canFullWatermelonExplode && sqrMagnitude >= velocityToExplode) || (explodedState == 1 && sqrMagnitude >= velocityToExplode))
		{
			if (collision.gameObject.tag == "BodyPart")
			{
				SendBossDamage(collision);
			}
			DoExplosion(explosionRadius, explosionForce, explosionUpwardMult, base.gameObject.transform.position);
			GHUtility.PlaySound(collideBossSounds, base.transform.position);
			explodedState = 2;
			new MessageCreateWeapon(WeaponType.WatermelonPiece, currentLevel + 3, base.gameObject.transform.position, 1);
			new MessageCreateWeapon(WeaponType.WatermelonPiece, currentLevel + 3, base.gameObject.transform.position, 2);
			DestroyWeapon();
		}
	}
}
