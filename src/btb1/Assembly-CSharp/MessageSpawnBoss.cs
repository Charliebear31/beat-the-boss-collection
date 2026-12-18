using UnityEngine;

public class MessageSpawnBoss : Message
{
	public CostumeType costumeType;

	public Vector3 spawnPosition;

	public bool forceSpawn;

	public bool resetPosition;

	public MessageSpawnBoss(CostumeType _costumeType, Vector3 _spawnPosition, bool _forceSpawn, bool _resetPosition)
	{
		costumeType = _costumeType;
		spawnPosition = _spawnPosition;
		forceSpawn = _forceSpawn;
		resetPosition = _resetPosition;
		register("MSG_SPAWN_BOSS");
	}

	public MessageSpawnBoss(CostumeType _costumeType, Vector3 _spawnPosition)
	{
		costumeType = _costumeType;
		spawnPosition = _spawnPosition;
		forceSpawn = false;
		register("MSG_SPAWN_BOSS");
	}
}
