using UnityEngine;

public class AirStrikeStraightShotWeaponScript : ArrowWeaponScript
{
	public float timeTilEnableCollider = 0.5f;

	private float enableColliderTimer;

	public float[] scaleByLevel = new float[3] { 1f, 1f, 1f };

	protected override void Start()
	{
		currentLevel = GameController.instance.GetAllWeaponLevels()[(int)weaponType];
		base.Start();
		GetComponent<Collider>().enabled = false;
		base.transform.localScale *= scaleByLevel[currentLevel];
	}

	protected override void Update()
	{
		base.Update();
		enableColliderTimer += Time.deltaTime;
		if (enableColliderTimer > timeTilEnableCollider)
		{
			GetComponent<Collider>().enabled = true;
		}
	}

	public override void DoExplosion(float iRadius, float iPower, float iUpwardMult, Vector3 iPosition)
	{
		base.DoExplosion(iRadius, iPower, iUpwardMult, iPosition);
		AddExplosionToBoss(torqueToOthers, iRadius, iPower, iUpwardMult, iPosition);
	}

	protected void AddExplosionToBoss(float iTorque, float iRadius, float iPower, float iUpwardMult, Vector3 iPosition)
	{
		if (!(iPower > 0.1f) && !(iTorque > 0.1f))
		{
			return;
		}
		Collider[] array = Physics.OverlapSphere(iPosition, iRadius);
		Collider[] array2 = array;
		foreach (Collider collider in array2)
		{
			if (!(collider == null) && collider.gameObject.tag == "BodyPart")
			{
				MonoBehaviour.print("Expldoed near boss");
				SendBossDamage(collider);
				break;
			}
		}
	}
}
