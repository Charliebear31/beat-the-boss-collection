using System.Collections;
using UnityEngine;

public class CannonWeaponScript : WeaponScript
{
	public Vector3 initialPosition = Vector3.left;

	protected Vector3 driveToPosition = Vector3.zero;

	public Vector3 driveToPositiionIphone5 = Vector3.zero;

	public Vector3 driveToPositiionIphone = Vector3.zero;

	public Vector3 driveToPositiionAndroid = Vector3.zero;

	public Vector3 driveToPositiionIpad = Vector3.zero;

	public float driveTime = 1.5f;

	public float[] reloadTime = new float[2] { 1f, 1f };

	public int[] ammoByLevel = new int[2] { 5, 10 };

	protected int currentAmmo;

	protected bool driving;

	protected GameObject barrel;

	protected GameObject tankGun;

	protected GameObject turretRotationPoint;

	protected GameObject fuse;

	protected Vector3 fuseLocalPos = Vector3.zero;

	protected GameObject tankBody;

	protected bool directionFlag;

	public float rotateLeftMaximum = 15f;

	public float rotateRightMaximum = 160f;

	public GameObject prefabToShoot;

	public float[] timeBetweenShots = new float[2] { 1f, 1f };

	protected float betweenShotsTimer;

	public Vector3 cockToPosition = Vector3.right;

	public float explosionCoolDownTime = 0.2f;

	protected float explosionCoolDownTimer;

	public float launchForce = 200f;

	private float yiPadOffset;

	protected Vector3 aimPosition = Vector3.zero;

	private Vector3 lastCameraPos = Vector3.zero;

	public GameObject muzzleFlashPS;

	protected bool isShooting;

	public bool isInPosition { get; protected set; }

	protected override void Start()
	{
		base.Start();
		if (GameModel.screenRatioHUD.Equals(ScreenRatioHUD.iPad))
		{
			GameObject bottomWall = PlayScene.instance.GetCurrentStage().bottomWall;
			initialPosition.y = driveToPositiionIpad.y;
			Vector3 position = base.transform.position;
			position.y = driveToPositiionIpad.y;
			base.transform.position = position;
		}
	}

	public override void InitWeaponScript(Vector3 iWeaponPosition, int iWeaponLevel)
	{
		if (GameModel.screenRatio == ScreenRatio.iPad)
		{
			driveToPosition = driveToPositiionIpad;
		}
		else if (GameModel.screenRatio == ScreenRatio.iPhoneNarrow)
		{
			driveToPosition = driveToPositiionIphone;
		}
		else if (GameModel.screenRatio == ScreenRatio.iPhoneWide)
		{
			driveToPosition = driveToPositiionIphone5;
		}
		else
		{
			driveToPosition = driveToPositiionAndroid;
		}
		Vector3 position = PlayScene.instance.mainCamera.transform.position;
		if (GameModel.screenRatioHUD.Equals(ScreenRatioHUD.iPad))
		{
			position.y = yiPadOffset;
		}
		base.transform.position = position + initialPosition;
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
					transform = barrel.transform.FindChild("Fuse");
					if (transform != null)
					{
						fuse = transform.gameObject;
						fuseLocalPos = fuse.transform.localPosition;
						fuse.transform.localPosition = GHConst.POS_OFF_SCREEN;
					}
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
		if (turretRotationPoint != null && tankGun != null)
		{
			aimPosition = turretRotationPoint.transform.position - iEndedPos;
			float num = 57.29578f * Mathf.Atan2(aimPosition.y, aimPosition.x);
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
			if (!driving && !isShooting)
			{
				moveOutOfPosition();
			}
		}
		else
		{
			doShot();
		}
	}

	protected override void Update()
	{
		base.Update();
		explosionCoolDownTimer -= Time.deltaTime;
		betweenShotsTimer -= Time.deltaTime;
		Vector3 vector = PlayScene.instance.mainCamera.transform.position - lastCameraPos;
		vector.y = 0f;
		lastCameraPos = PlayScene.instance.mainCamera.transform.position;
		lastCameraPos.y = 0f;
		if (vector.sqrMagnitude > 0f && !driving)
		{
			if (vector.x > 0f)
			{
				startTreadsClockwise();
			}
			else
			{
				startTreadsCounterClockwise();
			}
		}
		else if (vector.sqrMagnitude == 0f && !driving)
		{
			stopTreads();
		}
		base.transform.position += vector;
	}

	protected void doShot()
	{
		if (betweenShotsTimer <= 0f)
		{
			currentAmmo--;
			betweenShotsTimer = timeBetweenShots[base.weaponLevelInInt];
			StartCoroutine(burnFuseAndShoot());
		}
	}

	protected IEnumerator moveFuseDown(float time, float distance)
	{
		float origTime = time;
		while (time > 0f)
		{
			time -= Time.deltaTime;
			fuse.transform.localPosition = fuseLocalPos - Vector3.up * (distance * (1f - time / origTime));
			yield return new WaitForSeconds(0.01f);
		}
	}

	protected IEnumerator burnFuseAndShoot()
	{
		isShooting = true;
		if (fuse != null)
		{
			fuse.transform.localPosition = fuseLocalPos;
			fuse.GetComponentInChildren<ParticleEmitter>().emit = true;
			StartCoroutine(moveFuseDown(timeBetweenShots[base.weaponLevelInInt] / 2f, 0.14f));
		}
		yield return new WaitForSeconds(timeBetweenShots[base.weaponLevelInInt] / 2f);
		fuse.GetComponentInChildren<ParticleEmitter>().emit = false;
		Vector3 aimVector = -aimPosition;
		if (!(prefabToShoot != null))
		{
			yield break;
		}
		Transform[] transforms = GetComponentsInChildren<Transform>();
		Transform muzzleTransform = null;
		Transform[] array = transforms;
		foreach (Transform transform in array)
		{
			if (transform.gameObject.name == "Muzzle")
			{
				muzzleTransform = transform;
			}
		}
		if (muzzleTransform != null)
		{
			if (muzzleFlashPS != null)
			{
				PlayScene.instance.InstantiateManagedGO(muzzleFlashPS, muzzleTransform.position, muzzleTransform.rotation);
			}
			Vector3 pos = muzzleTransform.position;
			pos.z = -0.54f;
			GameObject newMissile = WeaponManagerHandler.InstantiateWeapon(prefabToShoot);
			newMissile.transform.rotation = muzzleTransform.rotation;
			newMissile.GetComponent<WeaponScript>().InitWeaponScript(pos, base.weaponLevelInInt);
			aimVector.z = 0f;
			Vector3 normalAim = aimVector.normalized;
			newMissile.rigidbody.AddForce(normalAim * launchForce, ForceMode.Acceleration);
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
			driving = true;
			if (directionFlag)
			{
				startTreadsCounterClockwise();
			}
			else
			{
				startTreadsClockwise();
			}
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
			driving = false;
		}
		else
		{
			yield return new WaitForSeconds(timeBetweenShots[base.weaponLevelInInt]);
		}
		isShooting = false;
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

	protected virtual void switchDirection()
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
		Vector3 position = PlayScene.instance.mainCamera.transform.position;
		position.y = 0f;
		base.transform.position = position + initialPosition;
		Transform transform = tankBody.transform.FindChild("TurretPosition");
		turretRotationPoint.transform.position = transform.position;
		float num = (directionFlag ? 180 : 0);
		tankGun.transform.RotateAround(turretRotationPoint.transform.position, Vector3.forward, num - tankGun.transform.rotation.eulerAngles.z);
		localScale = barrel.transform.localScale;
		localScale.y *= -1f;
		barrel.transform.localScale = localScale;
	}

	public void moveIntoPosition()
	{
		StartCoroutine(driveIntoPosition());
	}

	protected IEnumerator driveIntoPosition()
	{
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
		Vector3 camera2 = PlayScene.instance.mainCamera.transform.position;
		camera2.y = 0f;
		GHTool.MoveTo(base.gameObject, camera2 + driveToPosition, driveTime);
		yield return new WaitForSeconds(driveTime);
		if (base.transform.position != PlayScene.instance.mainCamera.transform.position + driveToPosition)
		{
			camera2 = PlayScene.instance.mainCamera.transform.position;
			camera2.y = 0f;
			GHTool.MoveTo(base.gameObject, camera2 + driveToPosition, 0.1f);
			yield return new WaitForSeconds(0.1f);
		}
		isInPosition = true;
		driving = false;
		stopTreads();
	}

	public void moveOutOfPosition()
	{
		StartCoroutine(driveOutOfPosition());
	}

	protected IEnumerator driveOutOfPosition()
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
		Vector3 camera2 = PlayScene.instance.mainCamera.transform.position;
		camera2.y = 0f;
		GHTool.MoveTo(base.gameObject, camera2 + initialPosition, driveTime);
		yield return new WaitForSeconds(driveTime);
		if (base.transform.position != PlayScene.instance.mainCamera.transform.position + initialPosition)
		{
			camera2 = PlayScene.instance.mainCamera.transform.position;
			camera2.y = 0f;
			GHTool.MoveTo(base.gameObject, camera2 + initialPosition, 0.1f);
			yield return new WaitForSeconds(0.1f);
		}
		driving = false;
		stopTreads();
		switchDirection();
		reload();
	}

	public void reload()
	{
		StartCoroutine(reloadTank());
	}

	protected IEnumerator reloadTank()
	{
		yield return new WaitForSeconds(reloadTime[base.weaponLevelInInt]);
		currentAmmo = ammoByLevel[base.weaponLevelInInt];
	}

	protected void playDriveSound()
	{
		AudioClip[] array = creationSounds;
		foreach (AudioClip iAudioClip in array)
		{
			GHTool.PlaySound(iAudioClip, 0.5f);
		}
	}

	protected void stopTreads()
	{
		AutoRotateScript[] componentsInChildren = GetComponentsInChildren<AutoRotateScript>();
		AutoRotateScript[] array = componentsInChildren;
		foreach (AutoRotateScript autoRotateScript in array)
		{
			autoRotateScript.RotateFlag = false;
		}
	}

	protected void startTreadsClockwise()
	{
		AutoRotateScript[] componentsInChildren = GetComponentsInChildren<AutoRotateScript>();
		AutoRotateScript[] array = componentsInChildren;
		foreach (AutoRotateScript autoRotateScript in array)
		{
			autoRotateScript.RotateFlag = true;
			autoRotateScript.rotateSpeedZ = -90f;
		}
	}

	protected void startTreadsCounterClockwise()
	{
		AutoRotateScript[] componentsInChildren = GetComponentsInChildren<AutoRotateScript>();
		AutoRotateScript[] array = componentsInChildren;
		foreach (AutoRotateScript autoRotateScript in array)
		{
			autoRotateScript.RotateFlag = true;
			autoRotateScript.rotateSpeedZ = 90f;
		}
	}
}
