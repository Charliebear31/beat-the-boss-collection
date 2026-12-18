using UnityEngine;

public class SpawnedCarWeaponScript : WeaponScript
{
	public float explosionCoolDownTime = 0.2f;

	protected float explosionCoolDownTimer;

	public Vector3 carStartPosition = Vector3.zero;

	public Vector3 carEndPosition = Vector3.one;

	public float carDriveTime = 2.5f;

	protected bool directionFlag;

	protected GameObject CarWeaponController;

	public GameObject CarBossHead;

	public GameObject wheel1;

	public GameObject wheel2;

	public GameObject CarExhaust;

	protected GameObject exhaust;

	public Color[] randomColours;

	public float[] randomColourPercentage;

	protected override void Start()
	{
		base.Start();
		AudioClip[] array = creationSounds;
		foreach (AudioClip iAudioClip in array)
		{
			GHUtility.PlaySound(iAudioClip);
		}
		if (randomColours == null || randomColourPercentage == null)
		{
			return;
		}
		float value = Random.value;
		float num = 0f;
		for (int j = 0; j < randomColourPercentage.Length; j++)
		{
			num += randomColourPercentage[j];
			if (value <= num)
			{
				GetComponent<tk2dSprite>().color = randomColours[j];
				break;
			}
		}
	}

	public virtual void InitializeCar()
	{
		carStartPosition.z = -0.54f;
		carEndPosition.z = -0.54f;
		carDriveTime -= Random.value;
		if (currentLevel == 0)
		{
			carDriveTime -= Random.value;
		}
		if (Random.Range(0, 2) < 1)
		{
			Vector3 localScale = base.transform.localScale;
			localScale.x *= -1f;
			base.transform.localScale = localScale;
			base.transform.position = carEndPosition;
			GHUtility.MoveTo(base.gameObject, carStartPosition, carDriveTime);
			directionFlag = true;
			wheel1.GetComponent<AutoRotate>().rotateSpeedZ *= -1f;
			wheel2.GetComponent<AutoRotate>().rotateSpeedZ *= -1f;
		}
		else
		{
			base.transform.position = carStartPosition;
			GHUtility.MoveTo(base.gameObject, carEndPosition, carDriveTime);
			directionFlag = false;
		}
		Vector3 position = base.transform.position;
		position.y = -2.5f;
		if (directionFlag)
		{
			position.x += 1.3f;
		}
		else
		{
			position.x -= -1.3f;
		}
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
		if (base.transform.position == carEndPosition && !directionFlag)
		{
			if (CarWeaponController != null)
			{
				CarWeaponScript component = CarWeaponController.GetComponent<CarWeaponScript>();
				component.SafeRemoveOldCar();
				exhaust.transform.parent = null;
				Object.DestroyObject(base.gameObject);
			}
			else
			{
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
			else
			{
				Object.DestroyObject(base.gameObject);
			}
		}
	}

	public void setCarWeaponController(GameObject iCarControllerGO)
	{
		CarWeaponController = iCarControllerGO;
	}

	protected override void OnCollisionEnter(Collision collision)
	{
		if (explosionCoolDownTimer <= 0f)
		{
			explosionCoolDownTimer = explosionCoolDownTime;
			DoExplosion(explosionRadius, explosionForce, explosionUpwardMult, collision.transform.position, collision.gameObject);
			if (collision.collider.gameObject.tag == "BodyPart")
			{
				SendBossDamage(collision);
			}
		}
	}
}
