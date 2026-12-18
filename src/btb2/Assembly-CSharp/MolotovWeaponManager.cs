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
}
