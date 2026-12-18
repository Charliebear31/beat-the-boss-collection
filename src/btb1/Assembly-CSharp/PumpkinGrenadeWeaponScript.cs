using System.Collections;
using UnityEngine;

public class PumpkinGrenadeWeaponScript : GrenadeWeaponScript
{
	public GameObject sparkGO;

	public GameObject fuseGO;

	private float sparkMoveY = 0.3f;

	private float WAIT_TIME = 0.5f;

	public AudioClip pssSound;

	public ParticleEmitter sparkEmitter;

	public bool isCuteType;

	protected override void Start()
	{
		base.Start();
		if (!isCuteType)
		{
			sparkEmitter.enabled = false;
			StartCoroutine(StartPssSoundSoon());
		}
	}

	private IEnumerator StartPssSoundSoon()
	{
		yield return new WaitForSeconds(WAIT_TIME);
		GHUtility.MoveBy(sparkGO, new Vector3(0f, 0f - sparkMoveY, 0f), explosionTime - WAIT_TIME);
		GHUtility.MoveBy(fuseGO, new Vector3(0f, 0f - sparkMoveY, 0f), explosionTime - WAIT_TIME);
		GHUtility.ScaleTo(fuseGO, new Vector3(1f, 0.001f, 1f), explosionTime - WAIT_TIME);
		sparkEmitter.enabled = true;
		sparkEmitter.Emit();
		GHUtility.PlaySound(pssSound, base.transform.position);
	}

	public override void DestroyWeapon()
	{
		if (isCuteType)
		{
			new MessageCreateCoins(1f, base.transform);
		}
		base.DestroyWeapon();
	}
}
