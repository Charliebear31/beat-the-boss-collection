using System.Collections.Generic;
using UnityEngine;

public class OfficeScript : MonoBehaviour
{
	public Vector3 globalPosition;

	public Vector3 LeftWallPos;

	public Vector3 RightWallPos;

	public Vector3 TopWallPos;

	public Vector3 BottomWallPos;

	public OfficeWeaponScript[] allOfficeWeapons;

	protected Dictionary<WeaponType, OfficeWeaponScript> allOfficeWeaponsDict = new Dictionary<WeaponType, OfficeWeaponScript>();

	private void Awake()
	{
		base.transform.position = globalPosition;
		for (int i = 0; i < allOfficeWeapons.Length; i++)
		{
			WeaponType weaponType = allOfficeWeapons[i].weaponType;
			allOfficeWeaponsDict[weaponType] = allOfficeWeapons[i];
		}
		WallScript[] array = Object.FindSceneObjectsOfType(typeof(WallScript)) as WallScript[];
		WallScript[] array2 = array;
		foreach (WallScript wallScript in array2)
		{
			GameObject gameObject = wallScript.gameObject;
			if (gameObject.name == "Bottom Wall")
			{
				gameObject.transform.localPosition = BottomWallPos;
			}
			else if (gameObject.name == "Top Wall")
			{
				gameObject.transform.localPosition = TopWallPos;
			}
			else if (gameObject.name == "Left Wall")
			{
				gameObject.transform.localPosition = LeftWallPos;
			}
			else if (gameObject.name == "Right Wall")
			{
				gameObject.transform.localPosition = RightWallPos;
			}
		}
	}

	private void Update()
	{
	}

	public OfficeWeaponScript GetOfficeWeaponByType(WeaponType iWeaponType)
	{
		if (allOfficeWeaponsDict.ContainsKey(iWeaponType))
		{
			return allOfficeWeaponsDict[iWeaponType];
		}
		return null;
	}
}
