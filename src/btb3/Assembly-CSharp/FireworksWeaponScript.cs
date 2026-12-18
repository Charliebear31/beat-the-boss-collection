using UnityEngine;

public class FireworksWeaponScript : WeaponScript
{
	public delegate void FireworksExploded(string name);

	public GameObject[] fireworksPrefab;

	public int upgradedPrefabGate;

	private static int LAYER_ONLYCOLLIDEBOSSWALL = 20;

	public FireworksExploded fireworksExploded;

	protected override void Start()
	{
		base.Start();
		Invoke("SetCollideWall", 0.4f);
	}

	public override void InitWeaponScript(Vector3 iWeaponPosition, int iWeaponLevel)
	{
		base.InitWeaponScript(iWeaponPosition, iWeaponLevel);
		explosionPSOnBossPrefab[0] = fireworksPrefab[Random.Range(0, Mathf.Min(fireworksPrefab.Length, upgradedPrefabGate))];
		explosionPSOnBossPrefab[1] = fireworksPrefab[Random.Range(0, fireworksPrefab.Length)];
		explosionPSOnWallPrefab[0] = fireworksPrefab[Random.Range(0, Mathf.Min(fireworksPrefab.Length, upgradedPrefabGate))];
		explosionPSOnWallPrefab[1] = fireworksPrefab[Random.Range(0, fireworksPrefab.Length)];
		if (explosionPSOnBossPrefab[0] == null)
		{
			Debug.Log("null");
		}
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		base.OnCollisionEnter(iCollision);
		DestroyWeapon();
	}

	private void SetCollideWall()
	{
		base.gameObject.layer = LAYER_ONLYCOLLIDEBOSSWALL;
	}

	protected override void DoExplosion(GameObject iExplosionPrefab, float iForce, float iTorque, float iRadius, float iUpwardMult, Vector3 iPosition)
	{
		if (fireworksExploded != null)
		{
			fireworksExploded(iExplosionPrefab.name);
		}
		base.DoExplosion(iExplosionPrefab, iForce, iTorque, iRadius, iUpwardMult, iPosition);
	}
}
