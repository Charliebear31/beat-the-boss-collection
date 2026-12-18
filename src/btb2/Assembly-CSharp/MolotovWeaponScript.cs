using UnityEngine;

public class MolotovWeaponScript : ShardMakerWeaponScript
{
	public GameObject topFlamePS;

	protected GameObject topFlameGO;

	public AudioClip explosionSound;

	protected float ADD_TO_Y = 0.17f;

	protected Vector3 bottlePos;

	protected Vector3 zeroVec = Vector3.zero;

	public int GlobalMaxNumOfShards = 10;

	protected override void Start()
	{
		base.Start();
		if (MolotovWeaponManager.shardCount >= GlobalMaxNumOfShards)
		{
			GameObject[] array = allShards;
			foreach (GameObject obj in array)
			{
				Object.Destroy(obj);
			}
			numOfShards = 0;
		}
		if (topFlamePS != null)
		{
			bottlePos = base.rigidbody.position;
			bottlePos.y += ADD_TO_Y;
			base.transform.eulerAngles = zeroVec;
			topFlameGO = PlayScene.instance.InstantiateManagedGO(topFlamePS, bottlePos, base.rigidbody.rotation);
			if (topFlameGO != null)
			{
				topFlameGO.transform.parent = base.transform;
			}
		}
	}

	protected override void DoExplosion(GameObject iExplosionPrefab, float iForce, float iTorque, float iRadius, float iUpwardMult, Vector3 iPosition)
	{
		base.DoExplosion(iExplosionPrefab, iForce, iTorque, iRadius, iUpwardMult, iPosition);
		GHTool.PlaySound(explosionSound, base.transform.position);
		for (int i = 0; i < numOfShards; i++)
		{
			MolotovWeaponManager.shardCount++;
		}
	}
}
