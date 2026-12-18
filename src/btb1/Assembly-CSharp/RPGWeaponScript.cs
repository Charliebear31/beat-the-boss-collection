using System.Collections;
using UnityEngine;

public class RPGWeaponScript : GunWeaponScript
{
	private const float OSCILLATION = 5f;

	private const float AUTO_ROTATE_TIME = 0.1f;

	public float[] HOVERING_TIME = new float[3];

	public ParticleSystem psFire;

	public AudioClip launchSound;

	protected GameObject RPGBack;

	protected float autoRotateTimer;

	protected bool isLaunching;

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
	}

	public override void FireBullet()
	{
		InitialHover(new Vector3(0f, 0f, 0f), initialForce);
	}

	protected void InitialHover(Vector3 aimPosition, float force)
	{
		float iDuration = HOVERING_TIME[currentLevel];
		StartCoroutine(HoverMissile(iDuration, aimPosition, force));
	}

	protected IEnumerator HoverMissile(float iDuration, Vector3 aimPosition, float force)
	{
		Transform t = base.gameObject.transform;
		t.localRotation = Quaternion.identity;
		t.localPosition = new Vector3(MuzzlePosition.y, 0f - MuzzlePosition.x, MuzzlePosition.z);
		t.localScale = new Vector3(1f, 1f, 1f);
		GHUtility.PlaySound(Sound.soundGunReload2, base.transform.position, 0.4f);
		yield return new WaitForSeconds(0.1f);
		yield return new WaitForSeconds(iDuration);
		LaunchHoveringMissile(aimPosition);
	}

	public void LaunchHoveringMissile(Vector3 aimPosition)
	{
		if (!isLaunching)
		{
			StartCoroutine(LaunchHoveringMissileHelper(aimPosition));
		}
	}

	protected IEnumerator LaunchHoveringMissileHelper(Vector3 aimPosition)
	{
		if (psFire != null)
		{
			psFire.startSize = 0.6f;
		}
		GHUtility.PlaySound(launchSound, base.gameObject.transform.position);
		base.gameObject.layer = 0;
		base.gameObject.rigidbody.isKinematic = false;
		base.FireBullet();
		yield return new WaitForSeconds(0.1f);
		isLaunching = true;
	}
}
