using System.Collections;
using UnityEngine;

public class UnicornFartWeaponManager : GunWeaponManager
{
	public GameObject unicornImage;

	public ParticleSystem rainbowPooPS;

	public GameObject rainbowFartPS;

	public AudioClip[] fartSounds;

	public AudioClip pooSound;

	public float[] cooldownDivisorPerLevel = new float[2];

	private bool pooping;

	private new void Start()
	{
		rainbowPooPS.enableEmission = false;
	}

	public override void WeaponManagerAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		bool flag = pooping && coolDownTimer <= 0f;
		if (!boss)
		{
			boss = PlayScene.instance.GetBoss();
		}
		switch (iTouchType)
		{
		case TouchType.OnBegan:
		{
			weaponActive = true;
			Vector3 vector = Vector3.zero;
			if (boss != null)
			{
				vector = (boss.head.transform.position - iBeganPos).normalized;
			}
			Vector3 position = iBeganPos + vector * 0.3f;
			if (isGunInFrontOfBoss)
			{
				position.z = -0.54f;
			}
			else
			{
				position.z = -0.48f;
			}
			theTransform.position = position;
			recoilOrigin = theTransform.localPosition;
			StartCoroutine("ChargeUpFart");
			if (boss != null)
			{
				RotateLauncher(theTransform.position - boss.head.transform.position);
				flipScale = 1f;
				if (boss.head.transform.position.x < theTransform.position.x)
				{
					flipScale = -1f;
				}
				Vector3 localScale = theTransform.localScale;
				theTransform.localScale = new Vector3(flipScale * Mathf.Abs(localScale.x), localScale.y, localScale.z);
			}
			initialAutoFireTimer = coolDownInitialAutoFire;
			break;
		}
		case TouchType.OnMoved:
		{
			Vector3 aimPosition = iEndedPos - theTransform.position;
			RotateLauncher(aimPosition);
			break;
		}
		case TouchType.OnEnded:
			StopCoroutine("ChargeUpFart");
			if (allowManualFiring && coolDownTimer <= 0f)
			{
				flag = true;
			}
			break;
		}
		if (flag)
		{
			ammoRemain--;
			WeaponScript weaponScript = CreateWeapon(iTouchedGO, theTransform.position, iEndedPos, launchForce, iTouchType);
			if (weaponScript == null)
			{
				return;
			}
			SoundManager.instance.PlaySound(fartSounds[Random.Range(0, fartSounds.Length - 1)]);
			coolDownTimer = (float)Random.Range(1, 3) / cooldownDivisorPerLevel[(base.weaponLevel == WeaponLevel.Maxed) ? 1u : 0u];
		}
		if (iTouchType == TouchType.OnEnded)
		{
			recoilStart = -1f;
			theTransform.position = GHConst.POS_OFF_SCREEN;
			rainbowPooPS.enableEmission = false;
			pooping = false;
			weaponActive = false;
		}
	}

	private IEnumerator ChargeUpFart()
	{
		tk2dSprite unicornSprite = unicornImage.GetComponent<tk2dSprite>();
		unicornSprite.SetSprite("UnicornIdle");
		yield return new WaitForSeconds(0.5f);
		Shake.Do(unicornImage, new Vector3(0.02f, 0.03f, 0f), 17f, 1.6f, 0f, null, null);
		Debug.Log("Shake Unicorn");
		yield return new WaitForSeconds(1.8f);
		unicornSprite.SetSprite("UnicornPooping");
		Shake.Do(unicornImage, new Vector3(0.02f, 0f, 0f), 1f, 0.1f, 0f, null, null);
		SoundManager.instance.PlaySound(fartSounds[Random.Range(0, fartSounds.Length - 1)]);
		GameObject fart = Object.Instantiate(rainbowFartPS);
		fart.transform.position = muzzleTransform.position;
		fart.transform.eulerAngles = muzzleTransform.eulerAngles;
		fart.transform.parent = base.gameObject.transform;
		Debug.Log("Tiny fart");
		yield return new WaitForSeconds(0.3f);
		unicornSprite.SetSprite("UnicornIdle");
		yield return new WaitForSeconds(0.7f);
		unicornSprite.SetSprite("UnicornPooping");
		Shake.Do(unicornImage, new Vector3(0.02f, 0f, 0f), 1f, 0.1f, 0f, null, CompleteSuperFartAnimation);
		rainbowPooPS.enableEmission = true;
		SoundManager.instance.PlaySound(pooSound);
		pooping = true;
		Debug.Log("Super fart");
	}

	private void CompleteSuperFartAnimation(EZAnimation iAnimation)
	{
		if (weaponActive)
		{
			Shake.Do(unicornImage, new Vector3(0.02f, 0f, 0f), 1f, 0.1f, 0f, null, CompleteSuperFartAnimation);
			return;
		}
		recoilStart = -1f;
		theTransform.position = GHConst.POS_OFF_SCREEN;
		if (WeaponTrigger != null && TriggerRotated)
		{
			WeaponTrigger.transform.Rotate(0f, 0f, flipScale * Mathf.Abs(TriggerRotation));
			TriggerRotated = false;
		}
		rainbowPooPS.enableEmission = false;
		pooping = false;
		weaponActive = false;
	}
}
