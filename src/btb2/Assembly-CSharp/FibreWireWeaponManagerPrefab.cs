using System;
using System.Collections;
using UnityEngine;

public class FibreWireWeaponManagerPrefab : WeaponManager
{
	public GameObject FibreWire;

	private GameObject lastEndPoint;

	public static ArrayList pointsList = new ArrayList();

	public int iteratingPointID;

	protected override WeaponScript CreateWeapon(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float iLaunchForce, TouchType iTouchType)
	{
		WeaponScript weaponScript = null;
		int num = GetWeaponLevel();
		bool flag = false;
		if (currentWeaponCount < maximumCount[num] || !maxCountPreventsCreation)
		{
			flag = true;
		}
		if (flag && currentWeaponCount >= maximumCount[num] && !maxCountPreventsCreation && weaponPrefab.GetComponent<WeaponScript>() != null)
		{
			WeaponManagerHandler.RemoveWeaponGO(weaponID, weaponPrefab.GetComponent<WeaponScript>().destroyTime);
			currentWeaponCount--;
		}
		if (flag)
		{
			GameObject gameObject = null;
			gameObject = ((!registerWeapon) ? (UnityEngine.Object.Instantiate(weaponPrefab) as GameObject) : WeaponManagerHandler.InstantiateWeapon(weaponPrefab));
			if (gameObject != null)
			{
				weaponScript = gameObject.GetComponent<WeaponScript>();
				WeaponScript weaponScript2 = weaponScript;
				weaponScript2.destroyWeaponDelegate = (WeaponScript.DestroyWeaponDelegate)Delegate.Combine(weaponScript2.destroyWeaponDelegate, new WeaponScript.DestroyWeaponDelegate(DestroyWeaponHandler));
				currentWeaponCount++;
				FibreWireWeaponScript component = gameObject.GetComponent<FibreWireWeaponScript>();
				component.myPointID = iteratingPointID;
				iteratingPointID++;
				component.registerDestroyPointHandler = (FibreWireWeaponScript.RegisterDestroyPointHandler)Delegate.Combine(component.registerDestroyPointHandler, new FibreWireWeaponScript.RegisterDestroyPointHandler(RegisterDestroyPointHandler));
				pointsList.Add(gameObject);
				weaponScript.InitWeaponScript(iTouchedGO, iEndedPos, (WeaponLevel)GetWeaponLevel());
				LaunchWeapon(weaponScript, iEndedPos - iBeganPos, iLaunchForce, tapToAutoAim);
				if (currentWeaponCount > 1 && lastEndPoint != null)
				{
					FibreWireWeaponScript component2 = lastEndPoint.GetComponent<FibreWireWeaponScript>();
					component2.RescaleRope(gameObject);
				}
				lastEndPoint = gameObject;
			}
		}
		return weaponScript;
	}

	public ArrayList getPointsArray()
	{
		return pointsList;
	}

	public void RegisterDestroyPointHandler(int pointID)
	{
		try
		{
			for (int i = 0; i < pointsList.Count; i++)
			{
				GameObject gameObject = pointsList[i] as GameObject;
				if (gameObject.GetComponent<FibreWireWeaponScript>().myPointID == pointID)
				{
					pointsList.RemoveAt(i);
					break;
				}
			}
		}
		catch (Exception)
		{
		}
	}
}
