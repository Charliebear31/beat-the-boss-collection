using UnityEngine;

public class GatlingGunLauncherScript : LauncherScript
{
	public GunWeaponScript beamGunWeaponScript;

	public GameObject[] createThis;

	public float xWidth;

	public float yWidth;

	public float zWidth;

	public float xRotMax;

	public float yRotMax = 180f;

	public float zRotMax;

	public bool allUseSameRotation;

	public bool detachToWorld;

	private float thisManyTimes = 150f;

	private float overThisTime = 5f;

	private float x_cur;

	private float y_cur;

	private float z_cur;

	private float xRotCur;

	private float yRotCur;

	private float zRotCur;

	private float timeCounter;

	private int effectCounter;

	private float trigger;

	private int randomNum;

	private bool allRotationDecided;

	protected void Awake()
	{
	}

	protected override void Start()
	{
		base.Start();
		if (beamGunWeaponScript != null)
		{
			thisManyTimes = AMMO[base.CurrentLevel];
			overThisTime = (float)AMMO[base.CurrentLevel] * beamGunWeaponScript.COOL_DOWN_AUTO_FIRE[base.CurrentLevel];
		}
		trigger = overThisTime / thisManyTimes;
	}

	protected override void Update()
	{
		base.Update();
		timeCounter += Time.deltaTime;
	}

	public override bool DecrementAmmoAndReload()
	{
		if (ammoRemain <= 0)
		{
			timeCounter = 0f;
			effectCounter = 0;
		}
		return base.DecrementAmmoAndReload();
	}
}
