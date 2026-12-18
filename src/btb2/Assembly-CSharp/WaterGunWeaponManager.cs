using System.Collections;
using UnityEngine;

public class WaterGunWeaponManager : GunWeaponManager
{
	public GameObject waterGunPump;

	public tk2dSprite hotWaterTank;

	public GameObject hotWaterCreatePS;

	protected float pumpDelayTime;

	protected bool pumped;

	protected bool pumping;

	protected bool start_pump;

	protected int times = 3;

	protected int times_cur;

	protected float initialDelay;

	protected float setDelay = 1f;

	public float waterSpeed = 10f;

	public AudioClip waterReload1;

	public AudioClip waterReload2;

	public GameObject waterGunIPADPS;

	private float ratio = 1f;

	protected float threshold = 0.3f;

	private bool isHotWater;

	private bool changingColor;

	private float lastHitTimeStamp;

	private Color COLOR_ORIGINAL = new Color(1f, 1f, 1f, 1f);

	private bool HotWaterTutorial = true;

	public float chanceForHotWater = 0.5f;

	protected override void Update()
	{
		base.Update();
		if (pumpDelayTime > 0f)
		{
			if (!pumping && !pumped)
			{
				GHTool.MoveTo(waterGunPump, waterGunPump.transform.localPosition + new Vector3(0f, 1f * pumpDist, 0f), pumpDelayTime / (float)(times * 2));
				pumping = true;
				pumped = true;
				if ((bool)waterReload1)
				{
					GHTool.PlaySound(waterReload1, theTransform.position);
				}
			}
			else if (!pumping)
			{
				GHTool.MoveTo(waterGunPump, waterGunPump.transform.localPosition - new Vector3(0f, 1f * pumpDist, 0f), pumpDelayTime / (float)(times * 2));
				pumping = true;
				pumped = false;
				times_cur++;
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
		if ((GameModel.IsRatedR() && Random.value < chanceForHotWater) || (GameModel.IsRatedR() && HotWaterTutorial && GameModel.instance.playerInfo.level <= 5))
		{
			isHotWater = true;
			HotWaterTutorial = false;
			if (hotWaterTank != null)
			{
				GHTool.FadeTo(hotWaterTank.gameObject, 1f, reloadTime[GetWeaponLevel()] * 0.6f);
			}
		}
		else
		{
			isHotWater = false;
		}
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
			if (isHotWater && weaponScript != null)
			{
				weaponScript.GetComponent<WaterGunWeaponScript>().isHotWater = isHotWater;
				weaponScript.GetComponent<WaterGunWeaponScript>().WaterGunManager = GetComponent<WaterGunWeaponManager>();
				GameObject gameObject2 = PlayScene.instance.InstantiateManagedGO(hotWaterCreatePS, muzzleTransform.position, Quaternion.identity);
				if (gameObject2 != null)
				{
					gameObject2.transform.parent = muzzleTransform;
				}
			}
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
			GameObject gameObject3 = null;
			gameObject3 = shotPSOnBulletCreationPrefab[num];
			if (GameModel.IsHudIPad() && waterGunIPADPS != null)
			{
				gameObject3 = waterGunIPADPS;
			}
			if (gameObject3 != null)
			{
				Vector3 position = muzzleTransform.position;
				position.z = -0.7f;
				Quaternion iRotation = Quaternion.LookRotation(vector, new Vector3(0f, 0f, 1f));
				iRotation.x = 0f;
				iRotation.y = 0f;
				gameObject3 = PlayScene.instance.InstantiateManagedGO(gameObject3, position, iRotation);
				Transform transform = null;
				if (gameObject3 != null)
				{
					transform = gameObject3.transform;
				}
				if (transform != null)
				{
					transform.particleSystem.transform.Rotate(90f, 90f, 0f);
					ratio = 1f;
					if ((float)ammoRemain < (float)ammoCount[GetWeaponLevel()] * threshold)
					{
						ratio = (float)ammoRemain / ((float)ammoCount[GetWeaponLevel()] * threshold);
					}
					transform.particleSystem.startSpeed = waterSpeed * ratio;
					transform.particleSystem.emissionRate = transform.particleSystem.emissionRate * (ratio + 0.1f);
					if (num == 1)
					{
						transform.Find("Pool").particleSystem.startSize = 0.1f;
					}
				}
			}
			float num2 = (float)ammoRemain / ((float)ammoCount[GetWeaponLevel()] * 0.2f);
			if (isHotWater && num2 < 1f)
			{
				hotWaterTank.color = new Color(1f, 1f, 1f, num2);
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

	protected IEnumerator ChangeColorBack()
	{
		changingColor = true;
		while (true)
		{
			yield return new WaitForSeconds(1f);
			if (Time.time - lastHitTimeStamp > 3f)
			{
				break;
			}
			if (PlayScene.instance.GetBoss().head.GetBodyPartSprite().color == COLOR_ORIGINAL)
			{
				changingColor = false;
			}
		}
		PlayScene.instance.GetBoss().changeEntireBossColour(COLOR_ORIGINAL, 0.5f, dontHealColourUntilNextDeath: true);
		yield return new WaitForSeconds(0.5f);
		changingColor = false;
	}

	public void updateHitTimeStamp()
	{
		lastHitTimeStamp = Time.time;
	}

	public void changeColorBack()
	{
		StartCoroutine(ChangeColorBack());
	}

	public bool colorHasChanged()
	{
		return changingColor;
	}
}
