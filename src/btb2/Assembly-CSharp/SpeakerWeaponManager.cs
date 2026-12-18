using UnityEngine;

public class SpeakerWeaponManager : WeaponManager
{
	protected override void LaunchWeapon(WeaponScript iWeaponScript, Vector3 iLaunchVector, float iLaunchForce, bool iTapToAutoAim)
	{
		iWeaponScript.gameObject.transform.rotation = Quaternion.identity;
		Vector3 position = Vector3.up * 2f;
		position.x = iWeaponScript.transform.position.x;
		position.z = ((!iWeaponScript.weaponInFrontOfBoss) ? (-0.48f) : (-0.54f));
		iWeaponScript.gameObject.transform.position = position;
		iWeaponScript.transform.parent = PlayScene.instance.GetCurrentStage().transform;
		if (PlayScene.instance.GetCurrentStageID() == StageID.Spaceship && iWeaponScript.gameObject.rigidbody != null)
		{
			iWeaponScript.gameObject.rigidbody.velocity = new Vector3(0f, -4f, 0f);
		}
	}
}
