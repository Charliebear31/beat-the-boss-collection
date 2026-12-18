using UnityEngine;

public class PumpkinGrenadeWeaponScript : GrenadeWeaponScript
{
	public GameObject pumpkinSeedPrefab;

	public float flipScale = -1f;

	public float pumpkinSeedPopForce = 200f;

	protected override void Start()
	{
		base.Start();
	}

	public override void DoExplosionWithDamage(float iRadius, float iPower, float iUpwardMult, Vector3 iPosition)
	{
		SpreadPumpkinSeeds(base.gameObject.transform.position);
		base.DoExplosionWithDamage(iRadius, iPower, iUpwardMult, iPosition);
	}

	public void SpreadPumpkinSeeds(Vector3 launcherPosition)
	{
		if (!(pumpkinSeedPrefab != null))
		{
			return;
		}
		Vector3 position = launcherPosition;
		position.z = -0.541f;
		for (int i = -2; i <= 2; i++)
		{
			GameObject gameObject = WeaponManagerHandler.InstantiateWeapon(pumpkinSeedPrefab, isPermanent: false);
			if (gameObject != null)
			{
				gameObject.transform.position = position;
				gameObject.rigidbody.AddRelativeForce(new Vector3(-200 * i, 0f, 0f) * Mathf.Abs(pumpkinSeedPopForce));
			}
		}
	}
}
