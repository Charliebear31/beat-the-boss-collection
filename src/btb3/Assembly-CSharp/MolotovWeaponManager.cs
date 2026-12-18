using UnityEngine;

public class MolotovWeaponManager : WeaponManager
{
	public AudioClip loopingFire;

	public static int shardCount;

	protected bool fireSoundPlaying;

	protected override void Start()
	{
		base.Start();
	}

	protected override void Update()
	{
		base.Update();
		if (fireSoundPlaying && shardCount <= 0 && GetWeaponCount() <= 0)
		{
			GetComponent<AudioRepeatScript>().StopLoop();
			fireSoundPlaying = false;
			shardCount = 0;
		}
		else if (!fireSoundPlaying && GetWeaponCount() > 0)
		{
			GetComponent<AudioRepeatScript>().StartLoop();
			fireSoundPlaying = true;
		}
	}

	protected override void LaunchWeapon(WeaponScript iWeaponScript, Vector3 iLaunchVector, float iLaunchForce, bool iTapToAutoAim)
	{
		base.LaunchWeapon(iWeaponScript, iLaunchVector, iLaunchForce, iTapToAutoAim);
		if (iLaunchVector.sqrMagnitude >= 0.001f)
		{
			iWeaponScript.GetComponent<Rigidbody>().angularVelocity = ((!(iLaunchVector.x < 0f)) ? Vector3.back : Vector3.forward) * Random.Range(15f, 30f);
		}
	}
}
