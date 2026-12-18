using System.Collections;
using UnityEngine;

public class SquidWeaponManager : GunWeaponManager
{
	public GameObject gunImage;

	protected float pumpDelayTime;

	protected bool pumped;

	protected bool pumping;

	protected bool start_pump;

	protected int times = 3;

	protected int times_cur;

	protected float initialDelay;

	protected float setDelay = 0.2f;

	public float waterSpeed = 10f;

	public AudioClip Squeeze;

	private float ratio = 1f;

	protected float threshold = 0.3f;

	private float lastHitTimeStamp;

	private int counter;

	public static int WeaponNumbner;

	private bool justReloaded;

	public GameObject baseSprite;

	public GameObject customSprite1;

	public float chanceForHotWater = 0.5f;

	public override void WeaponManagerAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		float num = coolDownClick[GetWeaponLevel()];
		float num2 = coolDownAutoFire[GetWeaponLevel()];
		bool flag = false;
		justReloaded = false;
		if (!boss)
		{
			boss = PlayScene.instance.GetBoss();
		}
		switch (iTouchType)
		{
		case TouchType.OnBegan:
		{
			weaponActive = true;
			int num3 = GetWeaponLevel();
			if (num3 == 1)
			{
				WeaponNumbner = 0;
			}
			if (baseSprite != null && customSprite1 != null)
			{
				GHTool.SwitchImageTo(baseSprite, "Squid_full");
			}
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
			if (boss != null)
			{
				RotateLauncher(theTransform.localPosition - boss.head.transform.position);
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
			if (initialAutoFireTimer <= 0f && coolDownTimer <= 0f)
			{
				flag = true;
				coolDownTimer = num2;
			}
			break;
		}
		case TouchType.OnEnded:
			if (allowManualFiring && coolDownTimer <= 0f)
			{
				flag = true;
				coolDownTimer = num;
			}
			break;
		}
		if (ammoRemain <= 0)
		{
			ReloadGun();
			flag = false;
			if (baseSprite != null && customSprite1 != null && TriggerRotated)
			{
				GHTool.SwitchImageTo(baseSprite, "Squid_full");
				TriggerRotated = false;
			}
		}
		if (flag)
		{
			ammoRemain--;
			if (baseSprite != null && customSprite1 != null && !TriggerRotated)
			{
				SoundManager.instance.PlaySound(Squeeze, theTransform.position);
				GHTool.SwitchImageTo(baseSprite, "Squid_empty");
				TriggerRotated = true;
			}
			WeaponScript weaponScript = CreateWeapon(iTouchedGO, theTransform.position, iEndedPos, launchForce, iTouchType);
			if (weaponScript == null)
			{
				return;
			}
			if (bulletShellPrefab != null && bulletShellPopTransform != null)
			{
				PopBulletShell(bulletShellPopTransform.position);
			}
		}
		if (iTouchType == TouchType.OnEnded)
		{
			theTransform.position = GHConst.POS_OFF_SCREEN;
			if (WeaponTrigger != null && TriggerRotated)
			{
				WeaponTrigger.transform.Rotate(0f, 0f, flipScale * Mathf.Abs(TriggerRotation));
				TriggerRotated = false;
			}
			weaponActive = false;
		}
	}

	protected override void Update()
	{
		base.Update();
		if (pumpDelayTime > 0f)
		{
			if (!pumping && !pumped)
			{
				pumping = true;
				pumped = true;
			}
			else if (!pumping)
			{
				pumping = true;
				pumped = false;
				times_cur++;
			}
		}
		if (initialDelay > 0f)
		{
			initialDelay -= Time.deltaTime;
		}
		if (initialDelay <= 0f && pumpDelayTime > 0f)
		{
			pumpDelayTime -= Time.deltaTime;
		}
		if (start_pump && initialDelay <= 0f && pumpDelayTime <= 0f)
		{
			pumping = false;
			if (times_cur < times)
			{
				pumpDelayTime = (reloadTime[GetWeaponLevel()] - setDelay) / (float)(times * 2);
			}
			else if (times_cur >= times)
			{
				times_cur = 0;
				start_pump = false;
			}
		}
	}

	protected override void ReloadGun()
	{
		initialDelay = setDelay;
		start_pump = true;
		base.ReloadGun();
		StartCoroutine(MakeSquidMove());
	}

	private IEnumerator MakeSquidMove()
	{
		for (int countTmp = 0; countTmp != 2; countTmp++)
		{
			if (!(baseSprite != null))
			{
				break;
			}
			if (!(customSprite1 != null))
			{
				break;
			}
			yield return new WaitForSeconds(0.1f);
			GHTool.SwitchImageTo(baseSprite, "Squid_full1");
			yield return new WaitForSeconds(0.1f);
			GHTool.SwitchImageTo(baseSprite, "Squid_full2");
		}
	}

	public void PublicCreateWeapon(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float iLaunchForce, TouchType iTouchType)
	{
		ammoRemain = ammoCount[GetWeaponLevel()];
		CreateWeapon(iTouchedGO, iBeganPos, iEndedPos, iLaunchForce, iTouchType);
	}

	protected override WeaponScript CreateWeapon(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float iLaunchForce, TouchType iTouchType)
	{
		WeaponScript weaponScript = null;
		int num = GetWeaponLevel();
		GameObject gameObject = WeaponManagerHandler.InstantiateWeapon(weaponPrefab);
		if (gameObject != null)
		{
			weaponScript = gameObject.GetComponent<WeaponScript>();
			weaponScript.InitWeaponScript(muzzleTransform.position, GetWeaponLevel());
			weaponScript.GetComponent<SquidWeaponScript>().WeaponNumber = WeaponNumbner;
			Vector3 vector = iBeganPos - iEndedPos;
			vector.z = 0f;
			if (accuracyAngle[num] == 0f)
			{
				LaunchWeapon(weaponScript, vector, iLaunchForce, tapToAutoAim);
			}
			else
			{
				float z = Random.Range((0f - accuracyAngle[num]) * 0.5f, accuracyAngle[num] * 0.5f);
				vector = Quaternion.Euler(0f, 0f, z) * vector;
				LaunchWeapon(weaponScript, vector, iLaunchForce, tapToAutoAim);
			}
			GameObject gameObject2 = null;
			gameObject2 = shotPSOnBulletCreationPrefab[WeaponNumbner];
			if (gameObject2 != null)
			{
				Vector3 position = muzzleTransform.position;
				position.z = -0.7f;
				Quaternion iRotation = Quaternion.LookRotation(vector, new Vector3(0f, 0f, 1f));
				iRotation.x = 0f;
				iRotation.y = 0f;
				gameObject2 = PlayScene.instance.InstantiateManagedGO(gameObject2, position, iRotation);
				Transform transform = null;
				if (gameObject2 != null)
				{
					transform = gameObject2.transform;
				}
				if (transform != null)
				{
					transform.GetComponent<ParticleSystem>().transform.Rotate(90f, 90f, 0f);
					ratio = 1f;
					if ((float)ammoRemain < (float)ammoCount[GetWeaponLevel()] * threshold)
					{
						ratio = (float)ammoRemain / ((float)ammoCount[GetWeaponLevel()] * threshold);
					}
					transform.GetComponent<ParticleSystem>().startSpeed = waterSpeed * ratio;
					transform.GetComponent<ParticleSystem>().emissionRate = transform.GetComponent<ParticleSystem>().emissionRate * (ratio + 0.1f);
					if (num == 1)
					{
						transform.Find("Pool").GetComponent<ParticleSystem>().startSize = 0.1f;
					}
				}
			}
			float num2 = (float)ammoRemain / ((float)ammoCount[GetWeaponLevel()] * 0.2f);
		}
		return weaponScript;
	}

	protected override void LaunchWeapon(WeaponScript iWeaponScript, Vector3 iLaunchVector, float iLaunchForce, bool iTapToAutoAim)
	{
		Vector3 zero = Vector3.zero;
		zero = iLaunchVector;
		iWeaponScript.GetComponent<Rigidbody>().AddForce(zero.normalized * iLaunchForce * ratio, ForceMode.Acceleration);
		Quaternion rotation = Quaternion.LookRotation(zero, new Vector3(0f, 0f, -1f));
		rotation.x = 0f;
		rotation.y = 0f;
		iWeaponScript.transform.rotation = rotation;
	}

	public void updateHitTimeStamp()
	{
		lastHitTimeStamp = Time.time;
	}

	public new int weaponLevel()
	{
		return WeaponNumbner;
	}
}
