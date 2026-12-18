using UnityEngine;

public class FirecrackerWeaponScript : MeleeWeaponScript
{
	public GrenadeWeaponScript[] firecrackers;

	public GameObject firecrackerString;

	public GameObject firecrackerFirePS;

	public float WAIT_TO_START_COMPRESS = 1f;

	public float UPDATE_TIME = 0.04f;

	private Transform firecrackerStringTransform;

	private Transform firecrackerFirePSTransform;

	private float waitStartTimer;

	private float updateTimer;

	private float stringCompressPerUpdate = 0.8f;

	private float firePSMoveUpPerUpdate = 1.8f;

	public ParticleEmitter firePS;

	private bool playedStartSound;

	protected override void Awake()
	{
		base.Awake();
		float num = WAIT_TO_START_COMPRESS + 1f;
		for (int i = 0; i < firecrackers.Length; i++)
		{
			firecrackers[i].explosionTime = num;
			num += 0.25f;
		}
		firecrackerStringTransform = firecrackerString.transform;
		firecrackerFirePSTransform = firecrackerFirePS.transform;
		updateTimer = UPDATE_TIME;
		waitStartTimer = WAIT_TO_START_COMPRESS;
	}

	protected override void Start()
	{
		base.Start();
	}

	protected override void Update()
	{
		base.Update();
		if (waitStartTimer > 0f)
		{
			waitStartTimer -= Time.deltaTime;
		}
		else if (updateTimer > 0f)
		{
			if (!playedStartSound)
			{
				firePS.emit = true;
				playedStartSound = true;
				GHUtility.PlaySound(Sound.soundMissleFlying1);
				for (int i = 0; i < firecrackers.Length; i++)
				{
					WeaponScript component = firecrackers[i].GetComponent<WeaponScript>();
					component.SetLevel(currentLevel);
				}
			}
			updateTimer -= Time.deltaTime;
		}
		else
		{
			if (firecrackerStringTransform.localScale.y > 0f)
			{
				firecrackerStringTransform.localScale -= new Vector3(0f, stringCompressPerUpdate * Time.deltaTime, 0f);
			}
			if (firecrackerFirePSTransform.localPosition.y < 0f)
			{
				firecrackerFirePSTransform.localPosition += new Vector3(0f, firePSMoveUpPerUpdate * Time.deltaTime, 0f);
			}
			updateTimer = UPDATE_TIME;
		}
	}

	protected override void OnCollisionEnter(Collision collision)
	{
		base.OnCollisionEnter(collision);
	}
}
