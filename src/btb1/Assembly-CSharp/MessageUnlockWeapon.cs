public class MessageUnlockWeapon : Message
{
	public WeaponType weaponType;

	public MessageUnlockWeapon(WeaponType iWeaponType)
	{
		weaponType = iWeaponType;
		register("MSG_UNLOCK_WEAPON");
	}
}
