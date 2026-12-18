using System.Collections;
using UnityEngine;

public class PopcornGrenadeWeaponScript : GrenadeWeaponScript
{
	public GameObject popcornPoppedPrefab;

	public string[] popcornPoppedNames;

	public string[] popcornKernelNames;

	public PopcornGrenadePoppedManager poppedManager;

	protected tk2dSprite mySprite;

	public float flipScale = -1f;

	public float popcornKernelPopForce = 200f;

	protected override void Start()
	{
		int num = popcornKernelNames.Length - 1;
		if (num > 0)
		{
			int num2 = 0;
			num2 = Random.Range(0, popcornKernelNames.Length);
			mySprite = GetComponent<tk2dSprite>();
			int spriteIdByName = mySprite.GetSpriteIdByName(popcornKernelNames[num2]);
			if (spriteIdByName != 0)
			{
				mySprite.spriteId = spriteIdByName;
			}
		}
		base.Start();
	}

	public override void DoExplosionWithDamage(float iRadius, float iPower, float iUpwardMult, Vector3 iPosition)
	{
		SpreadPopcornKernels(base.gameObject.transform.position);
		base.DoExplosionWithDamage(iRadius, iPower, iUpwardMult, iPosition);
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		if (!hasCollided)
		{
			GameObject gameObject = null;
			if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
			{
				gameObject = GetExplosionPrefabOnBoss();
				SoundManager.instance.PlaySound(collideBossSounds, iCollision.transform.position);
				SendBossDamage(iCollision);
			}
			else if (iCollision.gameObject.tag == GHConst.TAG_WALL || doWallExplosionOnOthers)
			{
				SoundManager.instance.PlaySound(collideWallSounds, iCollision.transform.position);
			}
			if (remainPrefabs.Length > 0)
			{
				CreateRemains(iCollision.gameObject, iCollision.transform.position, remainPrefabs[0]);
			}
		}
		hasCollided = true;
	}

	public void SpreadPopcornKernels(Vector3 launcherPosition)
	{
		if (!(popcornPoppedPrefab != null))
		{
			return;
		}
		Vector3 position = launcherPosition;
		position.z = -0.541f;
		for (int i = -2; i <= 2; i++)
		{
			GameObject gameObject;
			if (poppedManager != null)
			{
				gameObject = Object.Instantiate(popcornPoppedPrefab);
				poppedManager.registerPopcorn(gameObject);
				PopcornGrenadePoppedScript component = gameObject.GetComponent<PopcornGrenadePoppedScript>();
				component.poppedManager = poppedManager;
			}
			else
			{
				gameObject = WeaponManagerHandler.InstantiateWeapon(popcornPoppedPrefab, isPermanent: false);
			}
			if (!(gameObject != null))
			{
				continue;
			}
			gameObject.transform.position = position;
			int num = popcornPoppedNames.Length - 1;
			if (num > 0)
			{
				int num2 = 0;
				num2 = Random.Range(0, popcornPoppedNames.Length);
				mySprite = gameObject.GetComponent<tk2dSprite>();
				if (mySprite != null)
				{
					int spriteIdByName = mySprite.GetSpriteIdByName(popcornPoppedNames[num2]);
					if (spriteIdByName != 0)
					{
						mySprite.spriteId = spriteIdByName;
					}
				}
			}
			destroyThisTimed component2 = gameObject.GetComponent<destroyThisTimed>();
			float num3 = component2.destroyTime;
			float num4 = num3 * (1f + Random.value);
			component2.destroyTime = num4;
		}
	}

	protected override IEnumerator WaitAndExplode(float seconds)
	{
		float randomTime2 = seconds;
		randomTime2 += 2f * Random.value;
		yield return new WaitForSeconds(randomTime2);
		DoExplosionWithDamage(explosionRadius, explosionForce, explosionUpwardMult, base.gameObject.transform.position);
	}
}
