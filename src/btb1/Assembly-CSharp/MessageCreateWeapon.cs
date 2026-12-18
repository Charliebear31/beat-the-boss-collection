using UnityEngine;

public class MessageCreateWeapon : Message
{
	public WeaponType weaponType { get; private set; }

	public int createCount { get; private set; }

	public Vector3 position { get; private set; }

	public int subType { get; private set; }

	public MessageCreateWeapon(WeaponType _weaponType, int _createCount, Vector3 _position, int _subType)
	{
		weaponType = _weaponType;
		createCount = _createCount;
		position = _position;
		subType = _subType;
		register("MSG_CREATE_WEAPON");
	}
}
