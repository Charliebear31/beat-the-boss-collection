using UnityEngine;

public class CerebralBoreWeaponManagerScript : FPSWeaponManager
{
	protected bool fired;

	protected override void Update()
	{
		base.Update();
		if (fired && coolDownTimer <= 0.3f)
		{
			fired = false;
			if (GetComponent<tk2dSprite>() != null)
			{
				GetComponent<tk2dSprite>().color = new Color(1f, 1f, 1f, 1f);
			}
		}
	}

	protected override void LaunchWeapon(WeaponScript iWeaponScript, Vector3 iLaunchVector, float iLaunchForce, bool iTapToAutoAim)
	{
		if (GetComponent<tk2dSprite>() != null)
		{
			GetComponent<tk2dSprite>().color = new Color(0f, 0f, 0f, 0f);
		}
		fired = true;
		GameObject gameObject = PlayScene.instance.PickGameObject(PlayScene.instance.mainCamera.WorldToScreenPoint(iLaunchVector));
		if (gameObject != null)
		{
			Debug.Log("FPS Attack: " + gameObject.name);
		}
		if (iWeaponScript.gameObject.GetComponent<FPSWeaponScript>() != null)
		{
			iWeaponScript.gameObject.GetComponent<FPSWeaponScript>().AttackOnObject(gameObject);
		}
		if (muzzleTransform != null && fpscamera != null)
		{
			iWeaponScript.transform.position = PlayScene.instance.mainCamera.ScreenToWorldPoint(fpscamera.WorldToScreenPoint(muzzleTransform.position));
		}
		Vector3 vector = new Vector3(muzzleTransform.position.x + maincamera.transform.position.x, muzzleTransform.position.y + maincamera.transform.position.y, muzzleTransform.position.z);
		Quaternion rotation = Quaternion.LookRotation(iLaunchVector - vector, new Vector3(0f, 0f, -1f));
		rotation.x = 0f;
		rotation.y = 0f;
		iWeaponScript.transform.rotation = rotation;
	}
}
