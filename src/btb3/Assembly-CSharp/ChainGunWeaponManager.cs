using System.Collections;
using UnityEngine;

public class ChainGunWeaponManager : GunWeaponManager
{
	public float spinUpTime = 6f;

	public float[] coolDownAutoFireLower = new float[2];

	protected float[] coolDownAutoFireUpper = new float[2];

	protected float currentCoolDownRate;

	protected float previousInitialAutoFireTimer;

	protected float clickDownTime = -1f;

	public tk2dSprite bulletSprite;

	protected int bulletFrame;

	public string[] bulletSpriteNames = new string[2] { "BulletChain0", "BulletChain1" };

	protected override void Awake()
	{
		base.Awake();
		for (int i = 0; i < 2; i++)
		{
			coolDownAutoFireUpper[i] = coolDownAutoFire[i];
		}
	}

	protected override void Update()
	{
		base.Update();
		if (initialAutoFireTimer <= 0f && weaponActive)
		{
			if (previousInitialAutoFireTimer > 0f || ammoRemain == ammoCount[GetWeaponLevel()])
			{
				clickDownTime = Time.time;
			}
			if (Time.time <= clickDownTime + spinUpTime)
			{
				float num = 1f - (Time.time - clickDownTime) / spinUpTime;
				coolDownAutoFire[GetWeaponLevel()] = coolDownAutoFireLower[GetWeaponLevel()] + num * (coolDownAutoFireUpper[GetWeaponLevel()] - coolDownAutoFireLower[GetWeaponLevel()]);
			}
			else
			{
				coolDownAutoFire[GetWeaponLevel()] = coolDownAutoFireLower[GetWeaponLevel()];
			}
		}
		else
		{
			clickDownTime = -1f;
		}
		if (!weaponActive || ammoRemain <= 1)
		{
			coolDownAutoFire[GetWeaponLevel()] = coolDownAutoFireUpper[GetWeaponLevel()];
		}
		previousInitialAutoFireTimer = initialAutoFireTimer;
	}

	protected override void DoRecoil(Vector3 direction)
	{
		ChangeBulletSprite();
		base.DoRecoil(direction);
	}

	protected virtual void ChangeBulletSprite()
	{
		if (bulletSprite != null)
		{
			if (bulletFrame == 0)
			{
				bulletSprite.spriteId = bulletSprite.GetSpriteIdByName(bulletSpriteNames[0]);
				bulletFrame = 1;
			}
			else
			{
				bulletSprite.spriteId = bulletSprite.GetSpriteIdByName(bulletSpriteNames[1]);
				bulletFrame = 0;
			}
		}
	}

	protected override void ReloadGun()
	{
		if (bulletSprite != null)
		{
			bulletSprite.color = Vector4.zero;
		}
		base.ReloadGun();
		StartCoroutine(showBulletsAgain(reloadTime[GetWeaponLevel()] - 0.25f));
	}

	protected IEnumerator showBulletsAgain(float time)
	{
		yield return new WaitForSeconds(time);
		if (bulletSprite != null)
		{
			bulletSprite.color = Color.white;
		}
	}
}
