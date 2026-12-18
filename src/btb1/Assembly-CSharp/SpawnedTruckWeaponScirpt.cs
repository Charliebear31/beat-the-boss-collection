using System.Collections;
using UnityEngine;

public class SpawnedTruckWeaponScirpt : SpawnedCarWeaponScript
{
	public Vector3 carCenterPosition = Vector3.one;

	public float timeForTruckToPause = 1f;

	private float truckPauseTimer;

	protected bool binTrigger;

	public GameObject truckBin;

	private bool binBeenBounced;

	public GameObject wheel3;

	public AudioClip idleSound;

	public float chanceOfTruckStop = 0.2f;

	public bool doesTruckStop;

	public override void InitializeCar()
	{
		carStartPosition.z = -0.54f;
		carEndPosition.z = -0.54f;
		if (chanceOfTruckStop >= Random.value)
		{
			doesTruckStop = true;
		}
		if (Random.Range(0, 2) < 1)
		{
			Vector3 localScale = base.transform.localScale;
			localScale.x *= -1f;
			base.transform.localScale = localScale;
			base.transform.position = carEndPosition;
			GHUtility.MoveTo(base.gameObject, carCenterPosition, carDriveTime);
			directionFlag = true;
			wheel1.GetComponent<AutoRotate>().rotateSpeedZ *= -1f;
			wheel2.GetComponent<AutoRotate>().rotateSpeedZ *= -1f;
			wheel3.GetComponent<AutoRotate>().rotateSpeedZ *= -1f;
		}
		else
		{
			base.transform.position = carStartPosition;
			GHUtility.MoveTo(base.gameObject, carCenterPosition, carDriveTime);
			directionFlag = false;
		}
		Vector3 position = wheel2.transform.position;
		position.y = -2.5f;
		if (directionFlag)
		{
			position.x += 0.5f;
		}
		else
		{
			position.x -= 0.5f;
		}
		position.z += 1.3f;
		exhaust = Object.Instantiate(CarExhaust, position, Quaternion.identity) as GameObject;
		exhaust.transform.parent = base.gameObject.transform;
		tk2dSprite component = CarBossHead.GetComponent<tk2dSprite>();
		CostumeType costumeType = CostumeType.BossJoe;
		switch (Random.Range(0, 4))
		{
		case 0:
			costumeType = CostumeType.BossAmber;
			break;
		case 1:
			costumeType = CostumeType.BossDavid;
			break;
		case 2:
			costumeType = CostumeType.BossDmitry;
			break;
		case 3:
			costumeType = CostumeType.BossJoe;
			break;
		case 4:
			costumeType = CostumeType.BossRosenberg;
			break;
		}
		while (GameController.instance.currentBossRef.costumeType == costumeType)
		{
			switch (Random.Range(0, 4))
			{
			case 0:
				costumeType = CostumeType.BossAmber;
				break;
			case 1:
				costumeType = CostumeType.BossDavid;
				break;
			case 2:
				costumeType = CostumeType.BossDmitry;
				break;
			case 3:
				costumeType = CostumeType.BossJoe;
				break;
			case 4:
				costumeType = CostumeType.BossRosenberg;
				break;
			}
		}
		string text = "carHeadJoe";
		if (costumeType == CostumeType.BossAmber)
		{
			text = "carHeadAmber";
		}
		if (costumeType == CostumeType.BossDavid)
		{
			text = "carHeadSato";
		}
		if (costumeType == CostumeType.BossDmitry)
		{
			text = "carHeadDmitry";
		}
		if (costumeType == CostumeType.BossJoe)
		{
			text = "carHeadJoe";
		}
		if (costumeType == CostumeType.BossRosenberg)
		{
			text = "carHeadRosenberg";
		}
		int spriteIdByName = component.GetSpriteIdByName(text);
		if (spriteIdByName != 0)
		{
			component.spriteId = spriteIdByName;
		}
	}

	protected override void Update()
	{
		base.Update();
		explosionCoolDownTimer -= Time.deltaTime;
		if (truckPauseTimer > 0f)
		{
			truckPauseTimer -= Time.deltaTime;
		}
		if (!binBeenBounced && truckBin.GetComponent<GHTriggerFlagScript>().HasBeenTriggered)
		{
			binBeenBounced = true;
		}
		if (base.transform.position == carEndPosition && !directionFlag)
		{
			if (CarWeaponController != null)
			{
				CarWeaponScript component = CarWeaponController.GetComponent<CarWeaponScript>();
				component.SafeRemoveOldCar();
				exhaust.transform.parent = null;
				Object.DestroyObject(base.gameObject);
			}
		}
		else if (base.transform.position == carStartPosition && directionFlag)
		{
			if (CarWeaponController != null)
			{
				CarWeaponScript component2 = CarWeaponController.GetComponent<CarWeaponScript>();
				component2.SafeRemoveOldCar();
				exhaust.transform.parent = null;
				Object.DestroyObject(base.gameObject);
			}
		}
		else
		{
			if (!(base.transform.position == carCenterPosition))
			{
				return;
			}
			GHTriggerFlagScript component3 = truckBin.GetComponent<GHTriggerFlagScript>();
			if (truckPauseTimer == 0f && doesTruckStop)
			{
				truckPauseTimer = timeForTruckToPause;
				if (idleSound != null)
				{
					GHUtility.PlaySound(idleSound);
				}
				wheel1.GetComponent<AutoRotate>().RotateFlag = false;
				wheel2.GetComponent<AutoRotate>().RotateFlag = false;
				wheel3.GetComponent<AutoRotate>().RotateFlag = false;
			}
			if (truckPauseTimer <= 0f)
			{
				if (directionFlag)
				{
					GHUtility.MoveTo(base.gameObject, carStartPosition, carDriveTime);
				}
				else
				{
					GHUtility.MoveTo(base.gameObject, carEndPosition, carDriveTime);
				}
				AudioClip[] array = creationSounds;
				foreach (AudioClip iAudioClip in array)
				{
					GHUtility.PlaySound(iAudioClip);
				}
				wheel1.GetComponent<AutoRotate>().RotateFlag = true;
				wheel2.GetComponent<AutoRotate>().RotateFlag = true;
				wheel3.GetComponent<AutoRotate>().RotateFlag = true;
			}
		}
	}

	private void bounceBin()
	{
		StartCoroutine(BounceBinHelper());
		MonoBehaviour.print("Bin Bouncing!");
	}

	private IEnumerator BounceBinHelper()
	{
		GHUtility.MoveTo(truckBin, new Vector3(0f, 0.1f, 0f), 0.1f);
		yield return new WaitForSeconds(0.1f);
		GHUtility.MoveTo(truckBin, new Vector3(0f, 0f, 0f), 0.1f);
		yield return new WaitForSeconds(0.1f);
		GHUtility.MoveTo(truckBin, new Vector3(0f, 0.1f, 0f), 0.1f);
		yield return new WaitForSeconds(0.3f);
		GHUtility.MoveTo(truckBin, new Vector3(0f, 0f, 0f), 0.1f);
	}
}
