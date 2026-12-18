using UnityEngine;

public class BloodGunWeaponManager : GunWeaponManager
{
	public GameObject waterGunPump;

	public GameObject flesh;

	protected float pumpDelayTime;

	protected bool pumped;

	protected bool pumping;

	protected bool start_pump;

	protected int times = 4;

	protected int times_cur;

	protected float initialDelay;

	protected float setDelay = 1f;

	public float waterSpeed = 10f;

	public AudioClip waterReload1;

	public AudioClip waterReload2;

	public float fleshFlyOutChance = 0.02f;

	private float ratio = 1f;

	private float scaleRatio;

	private Vector3 originalScale = Vector3.one;

	protected float threshold = 0.3f;

	public GameObject bloodGunIPADPS;

	protected override void Start()
	{
		base.Start();
		if (waterGunPump != null)
		{
			scaleRatio = (waterGunPump.transform.localScale.y - 1f) / (float)ammoCount[GetWeaponLevel()];
			originalScale = waterGunPump.transform.localScale;
		}
	}

	protected override void Update()
	{
		base.Update();
		if (pumpDelayTime > 0f)
		{
			if (!pumping && !pumped)
			{
				GHTool.FadeTo(waterGunPump, 0f, pumpDelayTime / (float)(times * 2));
				pumping = true;
				pumped = true;
				if ((bool)waterReload1)
				{
					GHTool.PlaySound(waterReload1, theTransform.position);
				}
			}
			else if (!pumping)
			{
				times_cur++;
				if (times_cur >= times && waterGunPump != null)
				{
					waterGunPump.transform.localScale = originalScale;
				}
				GHTool.FadeTo(waterGunPump, 1f, pumpDelayTime / (float)(times * 2));
				pumping = true;
				pumped = false;
				if ((bool)waterReload2)
				{
					GHTool.PlaySound(waterReload2, theTransform.position);
				}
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
			weaponScript.InitWeaponScript(iTouchedGO, muzzleTransform.position, (WeaponLevel)GetWeaponLevel());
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
			if (Random.Range(0f, 1f) <= fleshFlyOutChance && flesh != null)
			{
				GameObject gameObject2 = PlayScene.instance.InstantiateManagedGO(flesh, muzzleTransform.position, Quaternion.identity);
				if (gameObject2 != null)
				{
					gameObject2.rigidbody.AddForce(vector.normalized * iLaunchForce * ratio, ForceMode.Acceleration);
				}
			}
			GameObject gameObject3 = null;
			gameObject3 = shotPSOnBulletCreationPrefab[num];
			if (GameModel.IsHudIPad() && bloodGunIPADPS != null)
			{
				gameObject3 = bloodGunIPADPS;
			}
			if (gameObject3 != null)
			{
				Vector3 position = muzzleTransform.position;
				Quaternion iRotation = Quaternion.LookRotation(vector, new Vector3(0f, 0f, 1f));
				iRotation.x = 0f;
				iRotation.y = 0f;
				gameObject3 = PlayScene.instance.InstantiateManagedGO(gameObject3, position, iRotation);
				Transform transform = gameObject3.transform;
				transform.particleSystem.transform.Rotate(90f, 90f, 0f);
				ratio = 1f;
				if ((float)ammoRemain < (float)ammoCount[GetWeaponLevel()] * threshold)
				{
					ratio = (float)ammoRemain / ((float)ammoCount[GetWeaponLevel()] * threshold);
				}
				transform.particleSystem.startSpeed = waterSpeed * ratio;
				switch (num)
				{
				case 0:
					transform.particleSystem.emissionRate = transform.particleSystem.emissionRate * (ratio + 0.1f);
					break;
				case 1:
					transform.particleSystem.emissionRate = transform.particleSystem.emissionRate * 6f * (ratio + 0.1f);
					break;
				}
				if (waterGunPump != null)
				{
					waterGunPump.transform.localScale = new Vector3(1f, waterGunPump.transform.localScale.y - scaleRatio, 1f);
				}
			}
		}
		return weaponScript;
	}

	protected override void LaunchWeapon(WeaponScript iWeaponScript, Vector3 iLaunchVector, float iLaunchForce, bool iTapToAutoAim)
	{
		Vector3 zero = Vector3.zero;
		zero = iLaunchVector;
		iWeaponScript.rigidbody.AddForce(zero.normalized * iLaunchForce * ratio, ForceMode.Acceleration);
		Quaternion rotation = Quaternion.LookRotation(zero, new Vector3(0f, 0f, -1f));
		rotation.x = 0f;
		rotation.y = 0f;
		iWeaponScript.transform.rotation = rotation;
	}
}
