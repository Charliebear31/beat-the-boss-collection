using System.Collections;
using UnityEngine;

public class SteamPunkWeaponManager : GunWeaponManager
{
	public ParticleSystem backPS;

	public ParticleSystem topPS;

	public Transform backPSCreatePos;

	public Transform topPSCreatePos;

	public GameObject sprite;

	protected override void Start()
	{
		base.Start();
		if (topPS != null)
		{
			topPS.Play();
		}
		StartCoroutine("ShakeGun");
	}

	protected override void LaunchWeapon(WeaponScript iWeaponScript, Vector3 iLaunchVector, float iLaunchForce, bool iTapToAutoAim)
	{
		GameObject gameObject = Object.Instantiate(backPS.gameObject, Vector3.zero, base.transform.rotation);
		if (gameObject != null)
		{
			gameObject.transform.parent = base.gameObject.transform;
			gameObject.transform.localPosition = new Vector3(backPSCreatePos.localPosition.x, backPSCreatePos.localPosition.y, 0.5f);
			ParticleSystem component = gameObject.GetComponent<ParticleSystem>();
			component.Play();
		}
		base.LaunchWeapon(iWeaponScript, iLaunchVector, iLaunchForce, iTapToAutoAim);
	}

	protected override void ReloadGun()
	{
		base.ReloadGun();
	}

	private IEnumerator ShakeGun()
	{
		float twitchDur = 0.1f;
		Vector3 origin = sprite.transform.localPosition;
		while (true)
		{
			Vector3 next = origin;
			next.y += Random.Range(-0.02f, 0.02f);
			next.x += Random.Range(-0.02f, 0.02f);
			sprite.transform.localPosition = next;
			yield return new WaitForSeconds(twitchDur);
			sprite.transform.localPosition = origin;
			yield return new WaitForSeconds(twitchDur);
		}
	}

	protected override void OnDestroy()
	{
		StopCoroutine("ShakeGun");
		base.OnDestroy();
	}
}
