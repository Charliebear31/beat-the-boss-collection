using UnityEngine;

public class PineappleWeaponScript : FruitWeaponScript
{
	public const int STATE_FULL = 0;

	public const int STATE_CRACKED = 1;

	public const int STATE_EXPLODED = 2;

	public const float CRACK_TIMER_DELAY = 0.8f;

	private int explodedState;

	private float crackTimer;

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
	}

	protected override void Update()
	{
		base.Update();
		if (crackTimer <= 0.8f)
		{
			crackTimer -= Time.deltaTime;
		}
	}

	protected override void OnCollisionEnter(Collision collision)
	{
		if (explodedState == 2 || !(collision.rigidbody.mass > 1f))
		{
			return;
		}
		float sqrMagnitude = collision.relativeVelocity.sqrMagnitude;
		if (explodedState == 0 && sqrMagnitude >= velocityToExplode)
		{
			tk2dSprite component = base.gameObject.GetComponent<tk2dSprite>();
			component.spriteId = component.GetSpriteIdByName("pineapple" + Random.Range(1, 3));
			explodedState = 1;
			GHUtility.PlaySound(collideBossSounds, base.transform.position);
		}
		else if (explodedState == 1 && sqrMagnitude >= velocityToExplode)
		{
			if (collision.gameObject.tag == "BodyPart")
			{
				SendBossDamage(collision);
			}
			DoExplosion(explosionRadius, explosionForce, explosionUpwardMult, base.gameObject.transform.position);
			GHUtility.PlaySound(collideBossSounds, base.transform.position);
			explodedState = 2;
			DestroyWeapon();
			new MessageCreateWeapon(WeaponType.Pinecone, 0, base.gameObject.transform.position, 0);
		}
	}

	public void LightUpPineapple()
	{
		DoExplosion(explosionRadius, explosionForce, explosionUpwardMult, base.gameObject.transform.position);
		GHUtility.PlaySound(collideBossSounds, base.transform.position);
		explodedState = 2;
		DestroyWeapon();
		new MessageCreateWeapon(WeaponType.Pinecone, 0, base.gameObject.transform.position, 0);
	}
}
