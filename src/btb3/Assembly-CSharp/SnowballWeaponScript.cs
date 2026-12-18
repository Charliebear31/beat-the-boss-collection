using UnityEngine;

public class SnowballWeaponScript : FoodWeaponScript
{
	public float changeColorTime = 1.5f;

	public float changeColorDuration = 3.5f;

	protected BossScript boss;

	protected override void Start()
	{
		base.Start();
		boss = PlayScene.instance.GetBoss();
	}

	protected override void OnCollisionEnter(Collision collision)
	{
		base.OnCollisionEnter(collision);
		if (!hasCollided && collision.gameObject.tag == GHConst.TAG_BODY_PART && boss != null)
		{
			boss.ChangeBossColour_New(new Color(0.3f, 0.6f, 1f, 1f), changeColorTime, changeColorDuration);
		}
		hasCollided = true;
	}

	protected override void DoExplosion(GameObject iExplosionPrefab, float iForce, float iTorque, float iRadius, float iUpwardMult, Vector3 iPosition)
	{
		Collider[] array = Physics.OverlapSphere(iPosition, 0.1f);
		Collider[] array2 = array;
		foreach (Collider collider in array2)
		{
			if (!(collider == null))
			{
				MolotovFireScript component = collider.gameObject.GetComponent<MolotovFireScript>();
				if (component != null)
				{
					Object.Destroy(component.gameObject);
					Debug.Log("Objective Complete: Put out fire with snowball.");
				}
			}
		}
		base.DoExplosion(iExplosionPrefab, iForce, iTorque, iRadius, iUpwardMult, iPosition);
	}
}
