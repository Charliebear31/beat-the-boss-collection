using System.Collections;
using UnityEngine;

public class HoveringMissileWeaponScript : ArrowWeaponScript
{
	private const float OSCILLATION = 5f;

	private const float AUTO_ROTATE_TIME = 0.1f;

	public float[] HOVERING_TIME = new float[3];

	public ParticleSystem psFire;

	public AudioClip launchSound;

	private float autoRotateTimer;

	private bool isLaunching;

	protected override void Awake()
	{
		base.Awake();
	}

	protected override void Start()
	{
		base.Start();
	}

	protected override void Update()
	{
		base.Update();
		if (!isLaunching)
		{
			if (autoRotateTimer > 0f && bossBody.transform != null)
			{
				autoRotateTimer -= Time.deltaTime;
				Quaternion rotation = Quaternion.LookRotation((bossBody.transform.position - base.gameObject.transform.position).normalized, new Vector3(0f, 0f, -1f));
				rotation.x = 0f;
				rotation.y = 0f;
				base.gameObject.transform.rotation = rotation;
			}
			else
			{
				autoRotateTimer = 0.1f;
			}
		}
	}

	public override void InitialLaunch(Vector3 aimPosition, float force)
	{
		float iDuration = timeToDestroy - 2f;
		StartCoroutine(HoverMissile(iDuration, aimPosition, force));
	}

	protected IEnumerator HoverMissile(float iDuration, Vector3 aimPosition, float force)
	{
		if (bossBody != null)
		{
			Vector3 randomBossPosition = (bossHead.transform.position - bossBody.transform.position) * Random.value + bossBody.transform.position;
			Vector3 initialTargetPosition = randomBossPosition - base.gameObject.transform.position;
			Quaternion rotation = Quaternion.LookRotation(initialTargetPosition, new Vector3(0f, 0f, -1f));
			rotation.x = 0f;
			rotation.y = 0f;
			base.gameObject.transform.rotation = rotation;
		}
		yield return new WaitForSeconds(0.2f);
		iDuration = HOVERING_TIME[currentLevel];
		yield return new WaitForSeconds(iDuration);
		LaunchHoveringMissile();
	}

	public void LaunchHoveringMissile()
	{
		if (!isLaunching)
		{
			StartCoroutine(LaunchHoveringMissileHelper());
		}
	}

	protected IEnumerator LaunchHoveringMissileHelper()
	{
		if (psFire != null)
		{
			psFire.startSize = 0.6f;
		}
		GHUtility.PlaySound(launchSound, base.gameObject.transform.position);
		base.gameObject.layer = 21;
		yield return new WaitForSeconds(0.5f);
		homingEnabled = true;
		isLaunching = true;
	}
}
