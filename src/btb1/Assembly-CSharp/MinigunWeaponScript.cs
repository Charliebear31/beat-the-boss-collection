using System.Collections;
using UnityEngine;

public class MinigunWeaponScript : LauncherScript
{
	public GameObject fire1PS;

	public GameObject fire2PS;

	public GameObject smokePS;

	public GameObject gunBarrel;

	protected float orientation;

	protected override void Start()
	{
		base.Start();
		orientation = base.gameObject.transform.localScale.x;
	}

	public override bool IsReloadingAmmo()
	{
		if (AMMO[base.CurrentLevel] == -1)
		{
			return false;
		}
		return ammoReloadTimer > 0f;
	}

	protected override void Update()
	{
		base.Update();
	}

	public override void FireLauncherAction()
	{
		DoMinigunHelper();
	}

	public void DoMinigunHelper()
	{
		StartCoroutine(MinigunHelper());
	}

	private IEnumerator MinigunHelper()
	{
		if (ammoRemain <= 2)
		{
			if (fire1PS != null)
			{
				fire1PS.GetComponent<ParticleEmitter>().emit = false;
			}
			if (fire2PS != null)
			{
				fire2PS.GetComponent<ParticleEmitter>().emit = false;
			}
			if (smokePS != null)
			{
				smokePS.GetComponent<ParticleEmitter>().emit = false;
			}
			if (gunBarrel != null)
			{
				gunBarrel.GetComponent<GHSpriteAnimationScript>().AnimationRate = 0.3f;
			}
			GetComponent<ShaverBladeWeaponScript>().shakeFlag = false;
			float duration = AMMO_RELOAD_TIME[base.CurrentLevel];
			yield return new WaitForSeconds(duration);
		}
		else
		{
			if (fire1PS != null)
			{
				fire1PS.GetComponent<ParticleEmitter>().emit = true;
			}
			if (fire2PS != null)
			{
				fire2PS.GetComponent<ParticleEmitter>().emit = true;
			}
			if (smokePS != null)
			{
				smokePS.GetComponent<ParticleEmitter>().emit = true;
			}
			if (gunBarrel != null)
			{
				gunBarrel.GetComponent<GHSpriteAnimationScript>().AnimationRate = 0.07f;
			}
			GetComponent<ShaverBladeWeaponScript>().shakeFlag = true;
		}
	}
}
