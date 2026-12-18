using UnityEngine;

public class MessageAddWeaponToArray : Message
{
	public GameObject weaponGameObject;

	public WeaponArray theArray { get; private set; }

	public MessageAddWeaponToArray(WeaponArray iTheArray, GameObject iWeaponGameObject)
	{
		theArray = iTheArray;
		weaponGameObject = iWeaponGameObject;
		register("MSG_ADD_WEAPON_ARRAY");
	}
}
