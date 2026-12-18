using System.Collections;
using UnityEngine;

public class MortarBallJuniorWeaponScript : ArrowWeaponScript
{
	public float waitExplosionTime = 0.5f;

	protected override void Start()
	{
		base.Start();
		base.collider.enabled = false;
		StartCoroutine(waitAndEnableCollider());
	}

	protected IEnumerator waitAndEnableCollider()
	{
		yield return new WaitForSeconds(waitExplosionTime);
		base.collider.enabled = true;
	}
}
