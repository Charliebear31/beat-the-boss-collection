using UnityEngine;

public class VirusWeaponScript : HomingWeaponScript
{
	public delegate void VirusHitDelegate();

	public float wanderDelay = 0.2f;

	public float homingDelay = 0.7f;

	public float sickDuration = 4f;

	public Color[] sickColor = new Color[2]
	{
		new Color(0.38f, 0.7f, 0.28f, 1f),
		new Color(0.66f, 0.23f, 0.28f, 1f)
	};

	protected float changeColorTime = 1.5f;

	public float vomitChance = 0.03f;

	protected bool isWandering;

	public VirusHitDelegate virusHitDelegate;

	protected override void Start()
	{
		base.Start();
		homingEnabled = false;
		Invoke("StartWandering", wanderDelay);
		Invoke("StartHoming", homingDelay);
	}

	protected override void FixedUpdate()
	{
		base.FixedUpdate();
		if (isWandering)
		{
			Vector3 b = Random.insideUnitCircle.normalized * homingMaximumSpeed;
			GetComponent<Rigidbody>().velocity = Vector3.Slerp(GetComponent<Rigidbody>().velocity, b, Time.deltaTime * homingRotateSpeed);
		}
	}

	public override void InitWeaponScript(Vector3 iWeaponPosition, int iWeaponLevel)
	{
		base.InitWeaponScript(iWeaponPosition, iWeaponLevel);
		if (base.weaponLevelInInt == 1 && weaponID == WeaponID.Virus)
		{
			GetComponent<tk2dSprite>().SetSprite("VirusRed");
		}
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART && boss != null)
		{
			boss.ChangeBossColour_New(sickColor[base.weaponLevelInInt], changeColorTime, sickDuration);
			if (virusHitDelegate != null)
			{
				virusHitDelegate();
			}
			if (Random.value < vomitChance)
			{
				boss.PlayPukingAction();
			}
		}
		base.OnCollisionEnter(iCollision);
	}

	protected void StartWandering()
	{
		isWandering = true;
	}

	protected void StartHoming()
	{
		homingEnabled = true;
		isWandering = false;
	}
}
