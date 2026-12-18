using UnityEngine;

public class AirStrikeWeaponScript : SlashWeaponScript
{
	public GameObject[] carPrefabs;

	private GameObject spawnedCar;

	public Vector3 carStartPosition = Vector3.zero;

	public float[] coolDownTime = new float[3] { 1f, 1f, 1f };

	private float coolDownTimer;

	public float chanceOfMultiDrop = 0.4f;

	public float chanceOfHoming = 0.1f;

	public float chanceOfSpecialDrop = 0.03f;

	public override void WeaponAction(Vector3 iTouchEndedPosition, TouchType iTouchType)
	{
		base.WeaponAction(iTouchEndedPosition, iTouchType);
		if (iTouchType == TouchType.OnBegan)
		{
			SpawnPlane(GameController.instance.ghTool.GetWorldPos(iTouchEndedPosition));
		}
		if (iTouchType == TouchType.OnMoved)
		{
			SpawnPlane(GameController.instance.ghTool.GetWorldPos(iTouchEndedPosition));
		}
	}

	protected void SpawnPlane(Vector3 target)
	{
		if (coolDownTimer <= 0f)
		{
			AirStrikeAttackMode attackMode = AirStrikeAttackMode.straightShot;
			if (Random.value < chanceOfMultiDrop)
			{
				attackMode = AirStrikeAttackMode.drop;
			}
			if (currentLevel > 0 && Random.value < chanceOfHoming)
			{
				attackMode = AirStrikeAttackMode.homing;
			}
			if (currentLevel > 0 && Random.value < chanceOfSpecialDrop)
			{
				attackMode = AirStrikeAttackMode.carpetBomb;
			}
			int num = Random.Range(0, carPrefabs.Length);
			spawnedCar = Object.Instantiate(carPrefabs[num], carStartPosition, Quaternion.identity) as GameObject;
			AirStrikeSpawnedPlaneWeaponScript component = spawnedCar.GetComponent<AirStrikeSpawnedPlaneWeaponScript>();
			component.setPlaneWeaponController(base.gameObject);
			component.InitializePlane(target, attackMode);
			coolDownTimer = coolDownTime[currentLevel];
		}
	}

	protected override void Update()
	{
		base.Update();
		coolDownTimer -= Time.deltaTime;
	}

	public void SafeRemoveOldPlane()
	{
		spawnedCar = null;
	}
}
