using System.Collections;
using UnityEngine;

public class BatsWeaponManagerScript : WeaponManager
{
	public AudioClip creationSound;

	protected float startingYPos;

	protected float startingXPos;

	protected Vector3 startPosition;

	protected override void LaunchWeapon(WeaponScript iWeaponScript, Vector3 iLaunchVector, float iLaunchForce, bool iTapToAutoAim)
	{
	}

	protected override WeaponScript CreateWeapon(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float iLaunchForce, TouchType iTouchType)
	{
		WeaponScript weaponScript = null;
		if (currentWeaponCount < 1)
		{
			StartCoroutine(WaitAndLaunch(iTouchedGO, iEndedPos, iEndedPos, iLaunchForce, iTouchType));
			startingYPos = PlayScene.instance.mainCamera.orthographicSize * 1.2f;
			startingXPos = startingYPos * PlayScene.instance.mainCamera.aspect;
			startPosition = new Vector3(0f, startingYPos, 0f);
			weaponScript = base.CreateWeapon(iTouchedGO, startPosition, startPosition, iLaunchForce, iTouchType);
			if (weaponScript != null)
			{
				GHTool.PlaySound(creationSound);
			}
		}
		return weaponScript;
	}

	protected IEnumerator WaitAndLaunch(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float iLaunchForce, TouchType iTouchType)
	{
		if (GetWeaponLevel() == 0)
		{
			yield return new WaitForSeconds(0.5f);
			startPosition.x = 0f - startingXPos;
			base.CreateWeapon(iTouchedGO, startPosition, startPosition, iLaunchForce, iTouchType);
			yield return new WaitForSeconds(0.5f);
			startPosition.x = startingXPos;
			base.CreateWeapon(iTouchedGO, startPosition, startPosition, iLaunchForce, iTouchType);
			yield return new WaitForSeconds(0.5f);
			startPosition.x = 0f - startingXPos;
			startPosition.y = 0f - startingYPos;
			base.CreateWeapon(iTouchedGO, startPosition, startPosition, iLaunchForce, iTouchType);
			yield return new WaitForSeconds(0.5f);
			startPosition.x = startingXPos;
			base.CreateWeapon(iTouchedGO, startPosition, startPosition, iLaunchForce, iTouchType);
		}
		else
		{
			yield return new WaitForSeconds(0.4f);
			startPosition.x = 0f - startingXPos;
			base.CreateWeapon(iTouchedGO, startPosition, startPosition, iLaunchForce, iTouchType);
			yield return new WaitForSeconds(0.4f);
			startPosition.x = startingXPos;
			base.CreateWeapon(iTouchedGO, startPosition, startPosition, iLaunchForce, iTouchType);
			yield return new WaitForSeconds(0.4f);
			startPosition.x = 0f - startingXPos;
			startPosition.y = 0f - startingYPos;
			base.CreateWeapon(iTouchedGO, startPosition, startPosition, iLaunchForce, iTouchType);
			yield return new WaitForSeconds(0.4f);
			startPosition.x = startingXPos;
			base.CreateWeapon(iTouchedGO, startPosition, startPosition, iLaunchForce, iTouchType);
			yield return new WaitForSeconds(0.4f);
			startPosition.x = 0f - startingXPos;
			startPosition.y = 0f;
			base.CreateWeapon(iTouchedGO, startPosition, startPosition, iLaunchForce, iTouchType);
			yield return new WaitForSeconds(0.4f);
			startPosition.x = startingXPos;
			base.CreateWeapon(iTouchedGO, startPosition, startPosition, iLaunchForce, iTouchType);
		}
	}
}
