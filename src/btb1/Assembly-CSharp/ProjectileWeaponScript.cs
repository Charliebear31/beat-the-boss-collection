using UnityEngine;

public class ProjectileWeaponScript : WeaponScript
{
	public float[] COOL_DOWN_RAPID_CLICK = new float[4] { 0.4f, 0.3f, 0.2f, 0.1f };

	public float[] COOL_DOWN_AUTO_FIRE = new float[4] { 0.45f, 0.4f, 0.35f, 0.3f };

	public float AUTO_FIRE_WAIT = 0.5f;

	public bool DESTROY_AFTER_EXPLOSION = true;

	public bool willAttachToBoss = true;

	public bool willAttachToWall = true;

	protected float MIN_FLY_TIME_TO_STAB_WALL = 0.02f;

	protected FixedJoint stabJoint;

	protected override void Reset()
	{
		base.Reset();
		lastForever = false;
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
	}

	protected override void OnCollisionEnter(Collision collision)
	{
		if (DESTROY_AFTER_EXPLOSION)
		{
			DestroyWeapon();
		}
	}
}
