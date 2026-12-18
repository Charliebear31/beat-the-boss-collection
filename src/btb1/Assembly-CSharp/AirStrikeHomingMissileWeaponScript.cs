using UnityEngine;

public class AirStrikeHomingMissileWeaponScript : MonoBehaviour
{
	public WeaponType weaponType = WeaponType.AirStrike;

	private void Start()
	{
		ArrowWeaponScript[] componentsInChildren = GetComponentsInChildren<ArrowWeaponScript>();
		ArrowWeaponScript[] array = componentsInChildren;
		foreach (ArrowWeaponScript arrowWeaponScript in array)
		{
			Vector3 aimPosition = arrowWeaponScript.gameObject.transform.position + arrowWeaponScript.gameObject.transform.rotation * Vector3.up;
			arrowWeaponScript.InitialLaunch(aimPosition, arrowWeaponScript.initialForce);
			arrowWeaponScript.currentLevel = GameController.instance.GetAllWeaponLevels()[(int)weaponType];
		}
	}
}
