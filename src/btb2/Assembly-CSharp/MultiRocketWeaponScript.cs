using System.Collections;
using UnityEngine;

public class MultiRocketWeaponScript : WeaponScript
{
	public GameObject MissilePrefab;

	public GameObject MissileCreatePS;

	public GameObject WheelFront;

	public GameObject WheelBack;

	public GameObject MissileBarrel;

	public Transform[] Muzzles;

	public int[] MissilesPerSalvo = new int[2] { 12, 24 };

	public float[] timeBetweenMissiles = new float[2] { 0.2f, 0.1f };

	public float[] timeBetweenSalvos = new float[2] { 2f, 2f };

	public float[] timeBetweenSetsOfMissiles = new float[2] { 0.5f, 0.25f };

	public float ActiveTime = 120f;

	protected bool canFire = true;

	protected float flipScale = 1f;

	protected float xOffset = 0.4f;

	protected float moveTime = 1f;

	protected bool needToSwitchSides = true;

	protected int numOfSideChanges = 4;

	protected int currNumOFSideChanges;

	private float CameraAspect;

	private float StageFloorY;

	private Vector3 StartingLeftPOS;

	private Vector3 StartingRightPOS;

	private Vector3 InitialCameraPOS;

	private Transform CameraT;

	protected override void Start()
	{
		base.Start();
		StartCoroutine(moveIntoPosition());
		if (PlayScene.instance.GetCurrentStageID() == StageID.Hallway)
		{
			CameraT = PlayScene.instance.mainCamera.transform;
			base.transform.parent = CameraT;
			InitialCameraPOS = CameraT.position;
			StartCoroutine(followCamera());
		}
	}

	public override void WeaponAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		if (canFire && !needToSwitchSides)
		{
			canFire = false;
			StartCoroutine(fireSalvo());
		}
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		GameObject gameObject = null;
		if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			gameObject = GetExplosionPrefabOnBoss();
			GHTool.PlaySound(collideBossSounds, iCollision.transform.position);
			SendBossDamage(iCollision);
			DoExplosion(gameObject, explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, theTransform.position);
		}
	}

	private IEnumerator moveIntoPosition()
	{
		yield return new WaitForSeconds(1f);
		CameraAspect = PlayScene.instance.mainCamera.aspect * PlayScene.instance.mainCamera.orthographicSize;
		StageFloorY = PlayScene.instance.getStageFloorY();
		StartingLeftPOS = new Vector3(0f - CameraAspect - 0.2f, StageFloorY + 0.2f, -0.54f);
		StartingRightPOS = new Vector3(CameraAspect + 0.2f, StageFloorY + 0.2f, -0.54f);
		if (PlayScene.instance.GetCurrentStageID() == StageID.Arcade)
		{
			StartingRightPOS = new Vector3(CameraAspect - 0.2f, StageFloorY + 0.2f, -0.54f);
		}
		while (currNumOFSideChanges < numOfSideChanges)
		{
			if (currNumOFSideChanges % 2 == 0)
			{
				base.transform.localPosition = StartingRightPOS;
			}
			else
			{
				base.transform.localPosition = StartingLeftPOS;
			}
			base.transform.localScale = new Vector3(flipScale, 1f, 1f);
			MissileBarrel.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
			GHTool.MoveBy(base.gameObject, new Vector3(xOffset * (0f - flipScale), 0f, 0f), moveTime);
			StartCoroutine(turnWheels(moveTime, 180f * flipScale));
			yield return new WaitForSeconds(moveTime);
			if (MissileBarrel != null)
			{
				GHTool.RotateTo(MissileBarrel, new Vector3(0f, 0f, -20f * flipScale), 0.5f);
				yield return new WaitForSeconds(0.5f);
				GHTool.StopAnimation(MissileBarrel);
				MissileBarrel.transform.localScale *= 1f;
				MissileBarrel.transform.rotation = Quaternion.Euler(0f, 0f, -20f);
			}
			needToSwitchSides = false;
			yield return new WaitForSeconds(ActiveTime / 4f);
			needToSwitchSides = true;
			while (!canFire)
			{
				yield return new WaitForSeconds(0.5f);
			}
			if (MissileBarrel != null)
			{
				GHTool.RotateBy(MissileBarrel, new Vector3(0f, 0f, 20f * flipScale), 0.5f);
				yield return new WaitForSeconds(0.5f);
			}
			GHTool.MoveBy(base.gameObject, new Vector3(xOffset * 2f * flipScale, 0f, 0f), moveTime);
			StartCoroutine(turnWheels(moveTime, 180f * (0f - flipScale)));
			yield return new WaitForSeconds(moveTime);
			yield return new WaitForSeconds(1f);
			flipScale *= -1f;
			currNumOFSideChanges++;
		}
		DestroyWeapon();
		yield return null;
	}

	private IEnumerator doCooldown()
	{
		yield return new WaitForSeconds(timeBetweenSalvos[base.weaponLevelInInt]);
		canFire = true;
	}

	private IEnumerator turnWheels(float time, float turnSpeed)
	{
		AutoRotateScript frontWheel = null;
		AutoRotateScript backWheel = null;
		if (WheelFront != null)
		{
			frontWheel = WheelFront.GetComponent<AutoRotateScript>();
		}
		if (WheelBack != null)
		{
			backWheel = WheelBack.GetComponent<AutoRotateScript>();
		}
		if (frontWheel != null && backWheel != null)
		{
			frontWheel.rotateSpeedZ = turnSpeed;
			backWheel.rotateSpeedZ = turnSpeed;
			frontWheel.RotateFlag = true;
			backWheel.RotateFlag = true;
			yield return new WaitForSeconds(time);
			frontWheel.RotateFlag = false;
			backWheel.RotateFlag = false;
		}
		yield return null;
	}

	private IEnumerator fireSalvo()
	{
		if (Muzzles != null && Muzzles.Length > 0)
		{
			int missilesRemaining = MissilesPerSalvo[base.weaponLevelInInt];
			bool[] missileFired = new bool[Muzzles.Length];
			int currNum2 = Muzzles.Length;
			int toFire2 = 0;
			while (missilesRemaining > 0)
			{
				currNum2 = Muzzles.Length;
				for (int i = 0; i < Muzzles.Length; i++)
				{
					missileFired[i] = false;
				}
				while (currNum2 > 0)
				{
					toFire2 = Random.Range(0, Muzzles.Length);
					if (!missileFired[toFire2])
					{
						missileFired[toFire2] = true;
						fireMissile(toFire2);
						missilesRemaining--;
						currNum2--;
						yield return new WaitForSeconds(timeBetweenMissiles[base.weaponLevelInInt]);
					}
				}
				yield return new WaitForSeconds(timeBetweenSetsOfMissiles[base.weaponLevelInInt]);
			}
		}
		StartCoroutine(doCooldown());
		yield return null;
	}

	private void fireMissile(int num)
	{
		if (!(MissilePrefab == null) && !(Muzzles[num] == null))
		{
			Quaternion rotation = Muzzles[num].rotation;
			rotation.z *= flipScale;
			GameObject gameObject = Object.Instantiate(MissilePrefab, Muzzles[num].position, rotation) as GameObject;
			gameObject.GetComponent<WeaponScript>().InitWeaponScript(gameObject.transform.position, base.weaponLevelInInt);
			gameObject.rigidbody.AddRelativeForce(Vector3.up * 400f, ForceMode.Acceleration);
			if (MissileCreatePS != null)
			{
				PlayScene.instance.InstantiateManagedGO(MissileCreatePS, Muzzles[num].position + new Vector3(0f, 0f, 0.01f), rotation);
			}
		}
	}

	private IEnumerator followCamera()
	{
		while (base.gameObject.active)
		{
			yield return new WaitForSeconds(0.1f);
			if (CameraT.position.x != InitialCameraPOS.x)
			{
				if (CameraT.position.x > InitialCameraPOS.x)
				{
					StartCoroutine(turnWheels(0.1f, -180f));
				}
				else
				{
					StartCoroutine(turnWheels(0.1f, 180f));
				}
				InitialCameraPOS = CameraT.position;
			}
		}
	}
}
