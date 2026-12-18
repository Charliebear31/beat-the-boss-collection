using UnityEngine;

public class CarWeaponScript : SlashWeaponScript
{
	public GameObject[] carPrefabs;

	private GameObject spawnedCar;

	public Vector3 carStartPosition = Vector3.zero;

	public float coolDownTime = 1f;

	private float coolDownTimer;

	private float car1Chance = 0.5f;

	private float car2Chance = 0.35f;

	private float car3Chance = 0.15f;

	public override void WeaponAction(Vector3 iTouchEndedPosition, TouchType iTouchType)
	{
		base.WeaponAction(iTouchEndedPosition, iTouchType);
		if (iTouchType == TouchType.OnBegan)
		{
			SpawnCars();
		}
		if (iTouchType == TouchType.OnMoved)
		{
			SpawnCars();
		}
	}

	protected void SpawnCars()
	{
		if (!(coolDownTimer <= 0f))
		{
			return;
		}
		int num = 0;
		float value = Random.value;
		if (currentLevel == 1)
		{
			if ((double)value < 0.3)
			{
				num = 1;
			}
		}
		else if (currentLevel == 2)
		{
			num = ((!(value < car1Chance)) ? ((value < car1Chance + car2Chance) ? 1 : 2) : 0);
		}
		spawnedCar = Object.Instantiate(carPrefabs[num], carStartPosition, Quaternion.identity) as GameObject;
		SpawnedCarWeaponScript component = spawnedCar.GetComponent<SpawnedCarWeaponScript>();
		component.setCarWeaponController(base.gameObject);
		component.InitializeCar();
		if (num == 2)
		{
			if (spawnedCar.GetComponent<SpawnedTruckWeaponScirpt>().doesTruckStop)
			{
				coolDownTimer = 8f;
			}
			else
			{
				coolDownTimer = 3f;
			}
		}
		else
		{
			coolDownTimer = coolDownTime;
		}
	}

	protected override void Update()
	{
		base.Update();
		if (spawnedCar == null)
		{
		}
		coolDownTimer -= Time.deltaTime;
	}

	public void SafeRemoveOldCar()
	{
		spawnedCar = null;
	}
}
