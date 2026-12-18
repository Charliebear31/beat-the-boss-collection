using System.Collections;
using UnityEngine;

public class TankWeaponScript : WeaponScript
{
	public int[] shotsUntilRelaod = new int[3] { 5, 10, 15 };

	private int shotCount;

	public GameObject prefabToShoot;

	public float[] timeBetweenShots = new float[3] { 1f, 1f, 1f };

	private float betweenShotsTimer;

	private bool isInPosition;

	public Vector3 initialPosition = Vector3.zero;

	public Vector3 driveToPosition = Vector3.left;

	public float driveTime = 1.5f;

	private bool reloadFlag;

	private bool destroyFlag;

	public float explosionCoolDownTime = 0.2f;

	protected float explosionCoolDownTimer;

	private GameObject barrel;

	public Vector3 cockToPosition = Vector3.right;

	private bool directionFlag;

	private GameObject tankGun;

	private GameObject tankBody;

	private GameObject turretRotationPoint;

	private int levelThreeTimer;

	public float levelThreeBigTime = 0.8f;

	public float rotateLeftMaximum = 15f;

	public float rotateRightMaximum = 160f;

	public float iPadAdditionalY = 0.5f;

	protected override void Start()
	{
		if (GameController.instance.deviceType == DeviceType.iPad)
		{
			initialPosition += Vector3.down * iPadAdditionalY;
			driveToPosition += Vector3.down * iPadAdditionalY;
		}
		Transform transform = base.gameObject.transform.FindChild("GunRotationPointTransform");
		if (transform != null)
		{
			turretRotationPoint = transform.gameObject;
			transform = turretRotationPoint.transform.FindChild("TankGun");
			if (transform != null)
			{
				tankGun = transform.gameObject;
				transform = tankGun.transform.FindChild("TankGunBarrel");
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
		if (Random.value > 0.5f)
		{
			switchDirection();
			startTreadsClockwise();
		}
		base.Start();
		base.transform.position = initialPosition;
		GHUtility.MoveTo(base.gameObject, driveToPosition, driveTime);
		playDriveSound();
	}

	protected override void Update()
	{
		base.Update();
		explosionCoolDownTimer -= Time.deltaTime;
		betweenShotsTimer -= Time.deltaTime;
		if (!isInPosition)
		{
			if (reloadFlag && base.transform.position == initialPosition)
			{
				switchDirection();
				GHUtility.MoveTo(base.gameObject, driveToPosition, driveTime);
				playDriveSound();
				reloadFlag = false;
				if (directionFlag)
				{
					startTreadsClockwise();
				}
				else
				{
					startTreadsCounterClockwise();
				}
			}
			if (destroyFlag && base.transform.position == initialPosition)
			{
				Object.Destroy(base.gameObject);
				MonoBehaviour.print("Tank Destroy");
			}
			if (base.transform.position == driveToPosition && !reloadFlag && !destroyFlag)
			{
				isInPosition = true;
				stopTreads();
				shotCount = shotsUntilRelaod[currentLevel];
			}
		}
		else if (shotCount <= 0)
		{
			if (directionFlag)
			{
				startTreadsCounterClockwise();
			}
			else
			{
				startTreadsClockwise();
			}
			GHUtility.MoveTo(base.gameObject, initialPosition, driveTime);
			playDriveSound();
			isInPosition = false;
			reloadFlag = true;
		}
	}

	public void WeaponDeselectAction()
	{
		MonoBehaviour.print("tank deselect action");
		if (directionFlag)
		{
			startTreadsCounterClockwise();
		}
		else
		{
			startTreadsClockwise();
		}
		GHUtility.MoveTo(base.gameObject, initialPosition, driveTime);
		isInPosition = false;
		reloadFlag = false;
		destroyFlag = true;
		playDriveSound();
	}

	public void WeaponAction(Vector3 iTouchEndedPosition, TouchType iTouchType)
	{
		if (turretRotationPoint != null && tankGun != null)
		{
			Vector3 vector = turretRotationPoint.transform.position - GameController.instance.ghTool.GetWorldPos(iTouchEndedPosition);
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
		if (!isInPosition || shotCount <= 0 || !(betweenShotsTimer <= 0f))
		{
			return;
		}
		shotCount--;
		betweenShotsTimer = timeBetweenShots[currentLevel];
		if (currentLevel == 2)
		{
			levelThreeTimer++;
			if (levelThreeTimer >= 3)
			{
				betweenShotsTimer = levelThreeBigTime;
				levelThreeTimer = 0;
			}
		}
		if (!(prefabToShoot != null))
		{
			return;
		}
		Transform[] componentsInChildren = GetComponentsInChildren<Transform>();
		Transform transform = null;
		Transform[] array = componentsInChildren;
		foreach (Transform transform2 in array)
		{
			if (transform2.gameObject.name == "EndOfBarrelTransform")
			{
				transform = transform2;
			}
		}
		if (transform != null)
		{
			Vector3 position = transform.position;
			position.z = -0.48f;
			GameObject gameObject = Object.Instantiate(prefabToShoot, position, transform.rotation) as GameObject;
			Vector3 aimPosition = transform.position + transform.rotation * Vector3.up;
			gameObject.GetComponent<ArrowWeaponScript>().InitialLaunch(aimPosition, 200f);
			gameObject.GetComponent<ArrowWeaponScript>().currentLevel = currentLevel;
			Recoil();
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

	private void playDriveSound()
	{
		AudioClip[] array = creationSounds;
		foreach (AudioClip iAudioClip in array)
		{
			GHUtility.PlaySound(iAudioClip);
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
			GHUtility.MoveTo(barrel, barrel.transform.localPosition + cockToPosition, timeBetweenShots[currentLevel] / 22f);
			GHUtility.MoveTo(base.gameObject, base.transform.localPosition + ((!directionFlag) ? cockToPosition : (-cockToPosition)), timeBetweenShots[currentLevel] / 22f);
			yield return new WaitForSeconds(timeBetweenShots[currentLevel] / 8f);
			GHUtility.MoveTo(barrel, barrel.transform.localPosition - cockToPosition, timeBetweenShots[currentLevel] / 5f);
			GHUtility.MoveTo(base.gameObject, base.transform.localPosition - ((!directionFlag) ? cockToPosition : (-cockToPosition)), timeBetweenShots[currentLevel] / 5f);
			if (shotCount > 0)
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
			yield return new WaitForSeconds(timeBetweenShots[currentLevel] / 5f);
			if (shotCount > 0)
			{
				stopTreads();
			}
		}
		else
		{
			yield return new WaitForSeconds(timeBetweenShots[currentLevel]);
		}
	}

	protected override void OnCollisionEnter(Collision collision)
	{
		if (explosionCoolDownTimer <= 0f)
		{
			explosionCoolDownTimer = explosionCoolDownTime;
			DoExplosion(explosionRadius, explosionForce, explosionUpwardMult, collision.transform.position, collision.gameObject);
			if (collision.collider.gameObject.tag == "BodyPart")
			{
				SendBossDamage(collision);
			}
		}
	}

	private void stopTreads()
	{
		GetComponentInChildren<GHSpriteAnimationScript>().isAnimating = false;
		AutoRotate[] componentsInChildren = GetComponentsInChildren<AutoRotate>();
		AutoRotate[] array = componentsInChildren;
		foreach (AutoRotate autoRotate in array)
		{
			autoRotate.RotateFlag = false;
		}
	}

	private void startTreadsClockwise()
	{
		GetComponentInChildren<GHSpriteAnimationScript>().isAnimating = true;
		AutoRotate[] componentsInChildren = GetComponentsInChildren<AutoRotate>();
		AutoRotate[] array = componentsInChildren;
		foreach (AutoRotate autoRotate in array)
		{
			autoRotate.RotateFlag = true;
			autoRotate.rotateSpeedZ = -90f;
		}
	}

	private void startTreadsCounterClockwise()
	{
		GetComponentInChildren<GHSpriteAnimationScript>().isAnimating = true;
		AutoRotate[] componentsInChildren = GetComponentsInChildren<AutoRotate>();
		AutoRotate[] array = componentsInChildren;
		foreach (AutoRotate autoRotate in array)
		{
			autoRotate.RotateFlag = true;
			autoRotate.rotateSpeedZ = 90f;
		}
	}

	public override void InitialLaunch(Vector3 aimPosition, float force)
	{
	}
}
