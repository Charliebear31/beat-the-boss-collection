using System.Collections;
using UnityEngine;

public class FastFoodFoodWeaponScript : WeaponScript
{
	public float velocityToDestroy = 1.1f;

	private bool enabledFood;

	protected override void Start()
	{
		base.Start();
		StartCoroutine(waitAndEnable(0.5f));
	}

	protected IEnumerator waitAndEnable(float time)
	{
		yield return new WaitForSeconds(time);
		enabledFood = true;
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		if (enabledFood)
		{
			if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
			{
				PlayScene.instance.GetBoss().MakeBossFatWithChanceToPukeAndExplode(25);
				PlayScene.instance.GetBoss().PlayChewingAction(3);
				PlayScene.instance.InstantiateManagedGO(destroyPSPrefab, PlayScene.instance.GetBoss().head.gameObject.transform.position + Vector3.down * 0.1f + Vector3.back * 0.2f, base.transform.rotation);
				DestroyWeapon();
			}
			else if (!(iCollision.relativeVelocity.sqrMagnitude > velocityToDestroy))
			{
			}
		}
	}

	public override void DestroyWeapon()
	{
		base.DestroyWeapon();
	}
}
