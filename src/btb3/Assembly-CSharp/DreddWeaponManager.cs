using UnityEngine;

public class DreddWeaponManager : GunWeaponManager
{
	public GameObject[] pumps = new GameObject[6];

	protected override void Awake()
	{
		base.Awake();
		GameObject[] array = pumps;
		foreach (GameObject gameObject in array)
		{
			gameObject.SetActive(value: false);
		}
	}

	protected override void Update()
	{
		float deltaTime = Time.deltaTime;
		if (weaponActive)
		{
			if (coolDownTimer >= 0f)
			{
				coolDownTimer -= deltaTime;
			}
			if (initialAutoFireTimer >= 0f)
			{
				initialAutoFireTimer -= deltaTime;
			}
		}
		if (swipeTimer >= 0f)
		{
			swipeTimer -= deltaTime;
		}
		if (recoilStart > 0f)
		{
			ExecuteRecoil();
		}
		if (followCamera)
		{
			Vector3 vector = PlayScene.instance.mainCamera.transform.position - lastCameraPos;
			lastCameraPos = PlayScene.instance.mainCamera.transform.position;
			base.transform.position += vector;
		}
		if (!weaponActive)
		{
			return;
		}
		for (int i = 0; i < pumps.Length; i++)
		{
			if (initialAutoFireTimer > 0f)
			{
				if (initialAutoFireTimer < (float)i * (coolDownAutoFire[GetWeaponLevel()] / 6f))
				{
					pumps[i].SetActive(value: true);
				}
				else
				{
					pumps[i].SetActive(value: false);
				}
			}
			else if (coolDownTimer < (float)i * (coolDownAutoFire[GetWeaponLevel()] / 6f))
			{
				pumps[i].SetActive(value: true);
			}
			else
			{
				pumps[i].SetActive(value: false);
			}
		}
	}

	public override void WeaponManagerAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		base.WeaponManagerAction(iTouchedGO, iBeganPos, iEndedPos, iTouchType);
	}
}
