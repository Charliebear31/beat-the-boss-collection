public class ShaverOfficeWeaponScript : OfficeWeaponScript
{
	protected bool isAvailable = true;

	protected override void Start()
	{
		if (GameController.instance.GetWeaponLevel(WeaponType.Shaver) < 0)
		{
			isAvailable = false;
			base.gameObject.transform.localPosition = GHConst.OFF_SCREEN_VECTOR3;
		}
		base.Start();
	}

	public override void OfficeWeaponAction()
	{
		if (isAvailable)
		{
			base.OfficeWeaponAction();
		}
	}

	public override void OfficeWeaponDeselectAction()
	{
		if (isAvailable)
		{
			base.OfficeWeaponDeselectAction();
		}
	}
}
