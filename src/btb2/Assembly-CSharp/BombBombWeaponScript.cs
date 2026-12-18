using System.Collections;
using UnityEngine;

public class BombBombWeaponScript : GrenadeWeaponScript
{
	public GameObject fuse;

	public float distance;

	protected override void Start()
	{
		base.Start();
		StartCoroutine(burnFuse());
	}

	protected IEnumerator burnFuse()
	{
		while (true)
		{
			Vector3 fuseLocalPos = fuse.transform.localPosition;
			fuse.transform.localPosition = fuseLocalPos - Vector3.up * distance;
			yield return new WaitForSeconds(0.01f);
		}
	}

	public override void DoExplosionWithDamage(float iRadius, float iPower, float iUpwardMult, Vector3 iPosition)
	{
		PlayScene.instance.GetCurrentBoss().PlayTwitchingAction();
		base.DoExplosionWithDamage(iRadius, iPower, iUpwardMult, iPosition);
	}
}
