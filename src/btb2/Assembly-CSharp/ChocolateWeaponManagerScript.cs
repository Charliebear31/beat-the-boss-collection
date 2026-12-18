using UnityEngine;

public class ChocolateWeaponManagerScript : WeaponManager
{
	public GameObject poopPrefab;

	public float chanceToThrowPoop = 0.1f;

	public GameObject chocolateBoxPrefab;

	public float chanceToThrowChocolateBox = 0.2f;

	protected override WeaponScript CreateWeapon(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float iLaunchForce, TouchType iTouchType)
	{
		int num = GetWeaponLevel();
		if (currentWeaponCount < maximumCount[num] || maximumCount[num] < 0 || !maxCountPreventsCreation)
		{
			if (num > 0 && Random.value < chanceToThrowPoop && poopPrefab != null)
			{
				GameObject gameObject = Object.Instantiate(poopPrefab, new Vector3(iEndedPos.x, iEndedPos.y, -0.54f), Quaternion.identity) as GameObject;
				if (gameObject != null)
				{
					gameObject.rigidbody.AddForce((iEndedPos - iBeganPos) * iLaunchForce, ForceMode.Acceleration);
					Quaternion rotation = Quaternion.LookRotation(iEndedPos - iBeganPos, new Vector3(0f, 0f, -1f));
					rotation.x = 0f;
					rotation.y = 0f;
					gameObject.transform.rotation = rotation;
				}
			}
			else
			{
				if (num <= 0 || !(chocolateBoxPrefab != null) || !(Random.value < chanceToThrowChocolateBox))
				{
					return base.CreateWeapon(iTouchedGO, iBeganPos, iEndedPos, iLaunchForce, iTouchType);
				}
				Vector3 vector = new Vector3(iEndedPos.x, iEndedPos.y, -0.54f);
				GameObject gameObject2 = Object.Instantiate(chocolateBoxPrefab, vector, Quaternion.identity) as GameObject;
				if (gameObject2 != null)
				{
					gameObject2.GetComponent<WeaponScript>().InitWeaponScript(vector, GetWeaponLevel());
					gameObject2.rigidbody.AddForce((iEndedPos - iBeganPos) * iLaunchForce, ForceMode.Acceleration);
					Quaternion rotation2 = Quaternion.LookRotation(iEndedPos - iBeganPos, new Vector3(0f, 0f, -1f));
					rotation2.x = 0f;
					rotation2.y = 0f;
					gameObject2.transform.rotation = rotation2;
				}
			}
		}
		return null;
	}
}
