using System.Collections;
using UnityEngine;

public class IceBlockCubeWeaponScript : FastFoodIceCubeWeaponScript
{
	protected override void Start()
	{
		base.Start();
		StartCoroutine(delayCollider());
	}

	protected IEnumerator delayCollider()
	{
		base.collider.enabled = false;
		yield return new WaitForSeconds(0.5f);
		if (Random.value < 0.7f)
		{
			base.collider.enabled = true;
		}
	}
}
