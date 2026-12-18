public class MessageSelectWeapon : Message
{
	public WeaponType weaponType { get; private set; }

	public MessageSelectWeapon(WeaponType iWeaponType)
	{
		weaponType = iWeaponType;
		register("MSG_SELECT_WEAPON");
	}
}
