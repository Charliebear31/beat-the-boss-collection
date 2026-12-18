using UnityEngine;

public class DreddWeaponManager : GunWeaponManager
{
	public float pumpDrawTime = 0.5f;

	public GameObject[] pumps = new GameObject[6];

	private float zDraw;

	private float zHide = 0.5f;

	private bool oldWeaponActive;

	protected override void Awake()
	{
		base.Awake();
		GameObject[] array = pumps;
		foreach (GameObject gameObject in array)
		{
			gameObject.active = false;
		}
		zDraw = theTransform.position.z;
		if (pump != null)
		{
			pumpT.position = new Vector3(pumpT.position.x, pumpT.position.y, zHide);
		}
	}

	protected override void DoPump(float ipumpDelay)
	{
	}

	protected override void WaitAndPump()
	{
		if (!weaponActive && oldWeaponActive)
		{
			GameObject[] array = pumps;
			foreach (GameObject gameObject in array)
			{
				gameObject.active = false;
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
					gameObject2.active = false;
				}
			}
			if (pumpStart >= 0f && Time.time >= pumpStart)
			{
				float num = pumpStart + reloadTime[GetWeaponLevel()] * 0.7f;
				if (Time.time <= num)
				{
					for (int k = 0; k < (int)Mathf.Ceil(6f * ((Time.time - pumpStart) / (num - pumpStart))); k++)
					{
						pumps[k].active = true;
					}
				}
				if (Time.time > num)
				{
					GameObject[] array3 = pumps;
					foreach (GameObject gameObject3 in array3)
					{
						gameObject3.active = false;
					}
					pumpStart = -1f;
				}
			}
		}
		oldWeaponActive = weaponActive;
	}
}
