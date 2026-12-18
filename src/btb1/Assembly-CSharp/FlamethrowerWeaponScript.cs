public class FlamethrowerWeaponScript : GunWeaponScript
{
	public float[] destoryTime;

	protected override void Start()
	{
		base.Start();
		if (!lastForever)
		{
			StartCoroutine(AutoDestroyWeapon(destoryTime[currentLevel]));
		}
	}
}
