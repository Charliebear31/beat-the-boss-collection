using System.Collections;
using UnityEngine;

public class StakeLauncherWeaponManagerScript : FPSWeaponManager
{
	public float[] returnStakeTime = new float[2];

	public GameObject stakeLoaded;

	protected Transform stakeLoadedT;

	protected override void Start()
	{
		base.Start();
		if (stakeLoaded != null)
		{
			stakeLoadedT = stakeLoaded.transform;
			stakeLoadedT.localPosition = new Vector3(stakeLoadedT.localPosition.x, stakeLoadedT.localPosition.y, -0.1f);
		}
	}

	protected override void LaunchWeapon(WeaponScript iWeaponScript, Vector3 iLaunchVector, float iLaunchForce, bool iTapToAutoAim)
	{
		if (stakeLoaded != null)
		{
			stakeLoadedT.localPosition = new Vector3(stakeLoadedT.localPosition.x, stakeLoadedT.localPosition.y, -100.1f);
		}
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
		StartCoroutine(ReturnStake());
	}

	private IEnumerator ReturnStake()
	{
		yield return new WaitForSeconds(returnStakeTime[GetWeaponLevel()]);
		if (stakeLoaded != null)
		{
			stakeLoadedT.localPosition = new Vector3(stakeLoadedT.localPosition.x, stakeLoadedT.localPosition.y, -0.1f);
		}
	}
}
