using System.Collections;
using UnityEngine;

public class SpinningTurretWeaponScript : WeaponScript
{
	protected GameObject spinner;

	protected DraggableObject dragger;

	public Transform[] muzzles;

	public float maxSpinSpeed = 9f;

	public float minSpeedToShoot = 6f;

	public AudioClip spinUpSound;

	public AudioClip spinDownSound;

	public AudioClip fireSound;

	public SpinningTurretWeaponManager manager;

	public float[] shotCoolDownTime = new float[2] { 0.4f, 0.3f };

	protected float shotCoolDownTimer;

	public float forceToImpulse = 2f;

	protected bool isSpinning;

	public GameObject prefabToShoot;

	public GameObject muzzleFlashPS;

	public float launchForce = 400f;

	protected override void Start()
	{
		base.Start();
		Transform transform = base.gameObject.transform.FindChild("SpinningTurretSpinner");
		if (transform != null)
		{
			spinner = transform.gameObject;
			spinner.rigidbody.AddTorque(Vector3.forward * 3f, ForceMode.VelocityChange);
			spinner.rigidbody.maxAngularVelocity = maxSpinSpeed;
		}
		dragger = base.gameObject.GetComponent<DraggableObject>();
		if (dragger == null)
		{
			Debug.LogError("No dragger on spinning turret");
		}
	}

	protected override void Update()
	{
		base.Update();
		shotCoolDownTimer -= Time.deltaTime;
		if (dragger.isBeingDragged)
		{
			spinner.rigidbody.AddTorque(Vector3.forward * forceToImpulse * Time.deltaTime, ForceMode.Impulse);
			if (!isSpinning)
			{
				isSpinning = true;
				if (spinUpSound != null)
				{
					GHTool.PlaySound(spinUpSound, base.transform.position);
				}
				StartCoroutine(waitAndStartAudioRepeat(spinUpSound.length));
			}
		}
		else if (isSpinning && spinner.rigidbody.angularVelocity.z <= minSpeedToShoot / 2f)
		{
			isSpinning = false;
			if (spinDownSound != null)
			{
				GHTool.PlaySound(spinDownSound, base.transform.position);
				StartCoroutine(waitAndStop(spinDownSound.length));
			}
			AudioRepeatScript component = GetComponent<AudioRepeatScript>();
			if (component != null)
			{
				component.StopLoop();
			}
		}
		if (shotCoolDownTimer <= 0f && spinner.rigidbody.angularVelocity.z >= minSpeedToShoot)
		{
			DoShot();
		}
	}

	public float getDamage()
	{
		return manager.getDamage();
	}

	public float getCoin()
	{
		return manager.getCoin();
	}

	protected IEnumerator waitAndStop(float waitFor)
	{
		yield return new WaitForSeconds(waitFor);
		spinner.rigidbody.angularVelocity = Vector3.zero;
	}

	protected IEnumerator waitAndStartAudioRepeat(float waitFor)
	{
		yield return new WaitForSeconds(waitFor);
		AudioRepeatScript repeat = GetComponent<AudioRepeatScript>();
		if (repeat != null)
		{
			repeat.StartLoop();
		}
	}

	protected void DoShot()
	{
		ResetDestroyTimer(destroyTime);
		if (prefabToShoot != null)
		{
			if (fireSound != null)
			{
				GHTool.PlaySound(fireSound, base.transform.position);
			}
			Transform[] array = muzzles;
			foreach (Transform transform in array)
			{
				Vector3 vector = transform.position + transform.rotation * Vector3.up - transform.position;
				if (muzzleFlashPS != null)
				{
					PlayScene.instance.InstantiateManagedGO(muzzleFlashPS, transform.position, transform.rotation);
				}
				Vector3 position = transform.position;
				position.z = -0.54f;
				GameObject gameObject = WeaponManagerHandler.InstantiateWeapon(prefabToShoot);
				gameObject.transform.rotation = transform.rotation;
				gameObject.GetComponent<SpinningTurretBulletWeaponScript>().InitWeaponScript(position, base.weaponLevelInInt);
				gameObject.GetComponent<SpinningTurretBulletWeaponScript>().parentScript = this;
				vector.z = 0f;
				Vector3 normalized = vector.normalized;
				gameObject.rigidbody.AddForce(normalized * launchForce, ForceMode.Acceleration);
			}
		}
		shotCoolDownTimer = shotCoolDownTime[base.weaponLevelInInt];
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
	}

	public override void DestroyWeapon()
	{
		base.DestroyWeapon();
	}

	protected override void OnDestroy()
	{
		base.OnDestroy();
		PlayScene.instance.InstantiateManagedGO(explosionPSOnWallPrefab[base.weaponLevelInInt], base.transform.position, base.transform.rotation);
	}
}
