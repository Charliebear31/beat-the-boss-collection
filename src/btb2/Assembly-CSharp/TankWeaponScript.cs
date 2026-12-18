using System.Collections;
using UnityEngine;

public class TankWeaponScript : WeaponScript
{
	public Vector3 initialPosition = Vector3.left;

	public Vector3 driveToPosition = Vector3.zero;

	public float driveTime = 1.5f;

	public float[] reloadTime = new float[2] { 1f, 1f };

	public int[] ammoByLevel = new int[2] { 5, 10 };

	protected int currentAmmo;

	private bool driving;

	private GameObject barrel;

	private GameObject tankGun;

	private GameObject turretRotationPoint;

	private GameObject tankBody;

	private bool directionFlag;

	public float rotateLeftMaximum = 15f;

	public float rotateRightMaximum = 160f;

	public GameObject prefabToShoot;

	public float[] timeBetweenShots = new float[2] { 1f, 1f };

	private float betweenShotsTimer;

	public Vector3 cockToPosition = Vector3.right;

	public float explosionCoolDownTime = 0.2f;

	protected float explosionCoolDownTimer;

	public float launchForce = 200f;

	public bool isInPosition { get; private set; }

	public override void InitWeaponScript(Vector3 iWeaponPosition, int iWeaponLevel)
	{
		base.transform.position = initialPosition;
		base.weaponLevelInInt = iWeaponLevel;
		isInPosition = false;
		currentAmmo = ammoByLevel[iWeaponLevel];
		Transform transform = base.gameObject.transform.FindChild("RotationPoint");
		if (transform != null)
		{
			turretRotationPoint = transform.gameObject;
			transform = turretRotationPoint.transform.FindChild("GunBase");
			if (transform != null)
			{
				tankGun = transform.gameObject;
				transform = tankGun.transform.FindChild("Barrel");
				if (transform != null)
				{
					barrel = transform.gameObject;
				}
			}
		}
		transform = base.gameObject.transform.FindChild("TankBody");
		if (transform != null)
		{
			tankBody = transform.gameObject;
		}
		switchDirection();
		if (Random.value > 0.5f)
		{
			switchDirection();
			startTreadsClockwise();
		}
	}

	public override void WeaponAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		Vector3 vector = Vector3.zero;
		if (turretRotationPoint != null && tankGun != null)
		{
			vector = turretRotationPoint.transform.position - iEndedPos;
			float num = 57.29578f * Mathf.Atan2(vector.y, vector.x);
			float num2 = ((!directionFlag) ? rotateRightMaximum : rotateLeftMaximum);
			if (num < 360f && num >= num2)
			{
				if (num <= rotateRightMaximum)
				{
					num = rotateRightMaximum;
				}
			}
			else if (num >= 0f && num < num2 && num > rotateLeftMaximum)
			{
				num = rotateLeftMaximum;
			}
			tankGun.transform.RotateAround(turretRotationPoint.transform.position, Vector3.forward, num - tankGun.transform.rotation.eulerAngles.z);
		}
		if (!isInPosition && currentAmmo > 0 && !driving)
		{
			moveIntoPosition();
		}
		if (!isInPosition)
		{
			return;
		}
		if (currentAmmo <= 0)
		{
			if (!driving)
			{
				moveOutOfPosition();
			}
		}
		else
		{
			doShot(-vector);
		}
	}

	protected override void Update()
	{
		base.Update();
		explosionCoolDownTimer -= Time.deltaTime;
		betweenShotsTimer -= Time.deltaTime;
	}

	protected void doShot(Vector3 aimVector)
	{
		if (!(betweenShotsTimer <= 0f))
		{
			return;
		}
		MonoBehaviour.print("tank fire!!!!");
		currentAmmo--;
		betweenShotsTimer = timeBetweenShots[base.weaponLevelInInt];
		if (!(prefabToShoot != null))
		{
			return;
		}
		Transform[] componentsInChildren = GetComponentsInChildren<Transform>();
		Transform transform = null;
		Transform[] array = componentsInChildren;
		foreach (Transform transform2 in array)
		{
			if (transform2.gameObject.name == "Muzzle")
			{
				transform = transform2;
			}
		}
		if (transform != null)
		{
			Vector3 position = transform.position;
			position.z = -0.54f;
			GameObject gameObject = WeaponManagerHandler.InstantiateWeapon(prefabToShoot);
			gameObject.transform.rotation = transform.rotation;
			gameObject.GetComponent<WeaponScript>().InitWeaponScript(position, base.weaponLevelInInt);
			aimVector.z = 0f;
			Vector3 normalized = aimVector.normalized;
			gameObject.rigidbody.AddForce(normalized * launchForce, ForceMode.Acceleration);
			Recoil();
		}
	}

	protected void Recoil()
	{
		StartCoroutine(RecoilHelper());
	}

	protected IEnumerator RecoilHelper()
	{
		if (barrel != null)
		{
			GHTool.MoveTo(barrel, barrel.transform.localPosition + cockToPosition, timeBetweenShots[base.weaponLevelInInt] / 22f);
			GHTool.MoveTo(base.gameObject, base.transform.localPosition + ((!directionFlag) ? cockToPosition : (-cockToPosition)), timeBetweenShots[base.weaponLevelInInt] / 22f);
			yield return new WaitForSeconds(timeBetweenShots[base.weaponLevelInInt] / 8f);
			GHTool.MoveTo(barrel, barrel.transform.localPosition - cockToPosition, timeBetweenShots[base.weaponLevelInInt] / 5f);
			GHTool.MoveTo(base.gameObject, base.transform.localPosition - ((!directionFlag) ? cockToPosition : (-cockToPosition)), timeBetweenShots[base.weaponLevelInInt] / 5f);
			if (currentAmmo > 0)
			{
				if (directionFlag)
				{
					startTreadsClockwise();
				}
				else
				{
					startTreadsCounterClockwise();
				}
			}
			yield return new WaitForSeconds(timeBetweenShots[base.weaponLevelInInt] / 5f);
			if (currentAmmo > 0)
			{
				stopTreads();
			}
		}
		else
		{
			yield return new WaitForSeconds(timeBetweenShots[base.weaponLevelInInt]);
		}
	}

	protected override void OnCollisionEnter(Collision collision)
	{
		if (explosionCoolDownTimer <= 0f)
		{
			explosionCoolDownTimer = explosionCoolDownTime;
			DoExplosion(explosionPSOnBossPrefab[base.weaponLevelInInt], explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, collision.transform.position);
			GHTool.PlaySound(collideBossSounds, collision.transform.position);
			if (collision.collider.gameObject.tag == "BodyPart")
			{
				SendBossDamage(collision);
			}
		}
	}

	protected void switchDirection()
	{
		directionFlag = !directionFlag;
		Vector3 localScale = tankBody.transform.localScale;
		localScale.x *= -1f;
		tankBody.transform.localScale = localScale;
		localScale = GetComponent<SphereCollider>().center;
		localScale.x *= -1f;
		GetComponent<SphereCollider>().center = localScale;
		initialPosition.x *= -1f;
		driveToPosition.x *= -1f;
		base.transform.position = initialPosition;
		Transform transform = tankBody.transform.FindChild("TurretPosition");
		turretRotationPoint.transform.position = transform.position;
		float num = (directionFlag ? 180 : 0);
		tankGun.transform.RotateAround(turretRotationPoint.transform.position, Vector3.forward, num - tankGun.transform.rotation.eulerAngles.z);
	}

	public void moveIntoPosition()
	{
		StartCoroutine(driveIntoPosition());
	}

	private IEnumerator driveIntoPosition()
	{
		GetComponent<AudioRepeatScript>().StartLoop();
		driving = true;
		if (directionFlag)
		{
			startTreadsClockwise();
		}
		else
		{
			startTreadsCounterClockwise();
		}
		playDriveSound();
		GHTool.MoveTo(base.gameObject, driveToPosition, driveTime);
		yield return new WaitForSeconds(driveTime);
		isInPosition = true;
		driving = false;
		stopTreads();
	}

	public void moveOutOfPosition()
	{
		StartCoroutine(driveOutOfPosition());
	}

	private IEnumerator driveOutOfPosition()
	{
		driving = true;
		if (directionFlag)
		{
			startTreadsCounterClockwise();
		}
		else
		{
			startTreadsClockwise();
		}
		isInPosition = false;
		playDriveSound();
		GHTool.MoveTo(base.gameObject, initialPosition, driveTime);
		yield return new WaitForSeconds(driveTime);
		driving = false;
		stopTreads();
		GetComponent<AudioRepeatScript>().StopLoop();
		switchDirection();
		reload();
	}

	public void reload()
	{
		StartCoroutine(reloadTank());
	}

	private IEnumerator reloadTank()
	{
		yield return new WaitForSeconds(reloadTime[base.weaponLevelInInt]);
		currentAmmo = ammoByLevel[base.weaponLevelInInt];
	}

	private void playDriveSound()
	{
		AudioClip[] array = creationSounds;
		foreach (AudioClip iAudioClip in array)
		{
			GHTool.PlaySound(iAudioClip, 0.5f);
		}
	}

	private void stopTreads()
	{
		GetComponentInChildren<SpriteAnimationScript>().isAnimating = false;
		AutoRotateScript[] componentsInChildren = GetComponentsInChildren<AutoRotateScript>();
		AutoRotateScript[] array = componentsInChildren;
		foreach (AutoRotateScript autoRotateScript in array)
		{
			autoRotateScript.RotateFlag = false;
		}
	}

	private void startTreadsClockwise()
	{
		GetComponentInChildren<SpriteAnimationScript>().isAnimating = true;
		AutoRotateScript[] componentsInChildren = GetComponentsInChildren<AutoRotateScript>();
		AutoRotateScript[] array = componentsInChildren;
		foreach (AutoRotateScript autoRotateScript in array)
		{
			autoRotateScript.RotateFlag = true;
			autoRotateScript.rotateSpeedZ = -90f;
		}
	}

	private void startTreadsCounterClockwise()
	{
		GetComponentInChildren<SpriteAnimationScript>().isAnimating = true;
		AutoRotateScript[] componentsInChildren = GetComponentsInChildren<AutoRotateScript>();
		AutoRotateScript[] array = componentsInChildren;
		foreach (AutoRotateScript autoRotateScript in array)
		{
			autoRotateScript.RotateFlag = true;
			autoRotateScript.rotateSpeedZ = 90f;
		}
	}
}
