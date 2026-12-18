using UnityEngine;

public class SantaStrikeWeaponScript : SlashWeaponScript
{
	public GameObject[] carPrefabs;

	private GameObject spawnedCar;

	public Vector3 carStartPosition = Vector3.zero;

	public float[] coolDownTime = new float[3] { 1f, 1f, 1f };

	private float coolDownTimer;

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
			AirStrikeAttackMode airStrikeAttackMode = AirStrikeAttackMode.straightShot;
			airStrikeAttackMode = ((currentLevel >= 1 && Random.value < chanceOfHoming) ? AirStrikeAttackMode.homing : ((!(Random.value < chanceOfSpecialDrop)) ? AirStrikeAttackMode.drop : AirStrikeAttackMode.carpetBomb));
			int num = Random.Range(0, carPrefabs.Length);
			spawnedCar = Object.Instantiate(carPrefabs[num], carStartPosition, Quaternion.identity) as GameObject;
			SantaStrikeSantaScript component = spawnedCar.GetComponent<SantaStrikeSantaScript>();
			component.setPlaneWeaponController(base.gameObject);
			component.InitializePlane(target, airStrikeAttackMode);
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
