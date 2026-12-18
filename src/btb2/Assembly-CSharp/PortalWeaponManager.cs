using UnityEngine;

public class PortalWeaponManager : GunWeaponManager
{
	public float pumpDrawTime = 0.5f;

	public GameObject[] pumps = new GameObject[6];

	private float zHide = 0.5f;

	private bool oldWeaponActive;

	public AudioClip charging;

	private bool startedChargingSound;

	protected override void Awake()
	{
		base.Awake();
		GameObject[] array = pumps;
		foreach (GameObject gameObject in array)
		{
			if (gameObject != null)
			{
				gameObject.SetActive(value: false);
			}
		}
		if (pump != null)
		{
			pumpT.position = new Vector3(pumpT.position.x, pumpT.position.y, zHide);
		}
	}

	protected override void WaitAndPump()
	{
		if (!weaponActive && oldWeaponActive)
		{
			GameObject[] array = pumps;
			foreach (GameObject gameObject in array)
			{
				gameObject.SetActive(value: false);
			}
		}
		else
		{
			if ((weaponActive && !oldWeaponActive) || justReloaded)
			{
				pumpStart = Time.time + reloadTime[GetWeaponLevel()] * 0.3f;
				GameObject[] array2 = pumps;
				foreach (GameObject gameObject2 in array2)
				{
					gameObject2.SetActive(value: false);
				}
				startedChargingSound = false;
			}
			if (pumpStart >= 0f && Time.time >= pumpStart)
			{
				float num = pumpStart + reloadTime[GetWeaponLevel()] * 0.7f;
				if (Time.time <= num)
				{
					int num2 = (int)Mathf.Ceil(6f * ((Time.time - pumpStart) / (num - pumpStart)));
					if (num2 == 3 && !startedChargingSound)
					{
						startedChargingSound = true;
						GHTool.PlaySound(charging, base.transform.position);
					}
					for (int k = 0; k < num2; k++)
					{
						pumps[k].SetActive(value: true);
					}
				}
				if (Time.time > num)
				{
					GameObject[] array3 = pumps;
					foreach (GameObject gameObject3 in array3)
					{
						gameObject3.SetActive(value: false);
					}
					pumpStart = -1f;
				}
			}
		}
		oldWeaponActive = weaponActive;
	}
}
