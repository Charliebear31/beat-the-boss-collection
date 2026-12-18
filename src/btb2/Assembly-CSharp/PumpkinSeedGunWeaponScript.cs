using System.Collections;
using UnityEngine;

public class PumpkinSeedGunWeaponScript : ArrowWeaponScript
{
	protected override void Start()
	{
		base.Start();
		hasAttached = false;
		boss = PlayScene.instance.GetBoss();
		initialRotation = theTransform.rotation;
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		if (!hasAttached)
		{
			hasAttached = true;
			Object.Destroy(base.rigidbody);
			theTransform.parent = iCollision.transform;
			if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
			{
				StartCoroutine(WaitAndEat(iCollision, 2));
			}
			else
			{
				StartCoroutine(WaitAndExplode(iCollision, 1));
			}
		}
	}

	protected IEnumerator WaitAndExplode(Collision iCollision, int delay)
	{
		yield return new WaitForSeconds(delay);
		base.OnCollisionEnter(iCollision);
	}

	protected IEnumerator WaitAndEat(Collision iCollision, int delay)
	{
		SendBossDamage(iCollision);
		yield return new WaitForSeconds(delay);
		if (!boss.IsBossDead())
		{
			boss.PlayChewingAction(3);
			PlayScene.instance.InstantiateManagedGO(destroyPSPrefab, PlayScene.instance.GetBoss().head.gameObject.transform.position + Vector3.down * 0.1f + Vector3.back * 0.2f, base.transform.rotation);
			Color orangeColor = new Color(1f, 0.5f, 0f);
			PlayScene.instance.GetBoss().changeBossColourTowards(orangeColor, 0.02f);
			DestroyWeapon();
		}
	}
}
