using System.Collections;
using UnityEngine;

public class GrenadeLauncherWeaponScript : GrenadeWeaponScript
{
	public ParticleSystem trailPS;

	private bool showParticleSystem;

	public float particleSystemDelay;

	private new void Start()
	{
		base.Start();
		if (particleSystemDelay > 0f)
		{
			showParticleSystem = false;
		}
		if (trailPS != null && !showParticleSystem)
		{
			trailPS.enableEmission = false;
			StartCoroutine(WaitAndShowPS(particleSystemDelay));
		}
	}

	protected IEnumerator WaitAndShowPS(float delay)
	{
		yield return new WaitForSeconds(delay);
		if (trailPS != null)
		{
			trailPS.enableEmission = true;
		}
	}
}
