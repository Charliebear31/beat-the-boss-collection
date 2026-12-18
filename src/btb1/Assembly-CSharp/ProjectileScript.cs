public class ProjectileScript : WeaponScript
{
	protected override void Reset()
	{
		base.Reset();
		lastForever = false;
		timeToDestroy = 30f;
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
}
