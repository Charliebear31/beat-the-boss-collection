using System.Collections;
using UnityEngine;

public class SeedBombWeaponScript : GrenadeWeaponScript
{
	public GameObject SeedBombSeeds;

	public GameObject SeedBombLeft;

	public GameObject SeedBombRight;

	public GameObject SeedBombTop;

	public GameObject SeedBombBottom;

	public GameObject SeedBombCenter;

	public GameObject SeedBombFull;

	public Transform SeedBombLeftPosition;

	public Transform SeedBombRightPosition;

	public Transform SeedBombTopPosition;

	public Transform SeedBombBottomPosition;

	public Transform SeedBombCenterPosition;

	public float SeedBombLeftRotation;

	public float SeedBombRightRotation;

	public float SeedBombTopRotation;

	public float SeedBombBottomRotation;

	public float SeedBombCenterRotation;

	public float moveForce = 100f;

	public float movePartForce = 25f;

	public float antiGravityForce = 1f;

	public float torqueMultiplier = 0.1f;

	public Transform[] launcherPositions;

	public int baseLaunchers;

	public float seedLaunchForce = 200f;

	public float seedLaunchForceAqua = 75f;

	public float seedSideForce = 50f;

	public float preExplosionTime = 1f;

	public float movePartTime = 0.25f;

	public float minBossDistance = 0.3f;

	public float minBossDistanceAqua = 0.5f;

	protected BossScript boss;

	protected float separateHeight = 1f;

	protected bool moveBombStarted;

	public float seedSpreadTime = 0.1f;

	protected override void Start()
	{
		base.Start();
		float orthographicSize = PlayScene.instance.mainCamera.orthographicSize;
		separateHeight = orthographicSize * 0.7f;
		boss = PlayScene.instance.GetBoss();
		if (PlayScene.instance.GetCurrentStageID() == StageID.Aquarium)
		{
			antiGravityForce = 0f;
			seedLaunchForce = seedLaunchForceAqua;
			minBossDistance = minBossDistanceAqua;
		}
		if (SeedBombLeft != null && SeedBombRight != null && SeedBombTop != null && SeedBombBottom != null && SeedBombCenter != null)
		{
			SeedBombLeft.SetActive(value: false);
			SeedBombRight.SetActive(value: false);
			SeedBombTop.SetActive(value: false);
			SeedBombBottom.SetActive(value: false);
			SeedBombCenter.SetActive(value: false);
		}
	}

	protected override void Update()
	{
		base.Update();
		if (boss == null)
		{
			boss = PlayScene.instance.GetBoss();
		}
		if (Mathf.Abs(theTransform.position.x - boss.head.transform.position.x) <= minBossDistance && !moveBombStarted)
		{
			moveBombStarted = true;
			StartCoroutine(MoveBomb());
		}
	}

	protected virtual IEnumerator MoveBomb()
	{
		Rigidbody bombRB = base.gameObject.GetComponent<Rigidbody>();
		Vector3 moveAmount = Vector3.right;
		if (bombRB != null && bombRB.velocity.x < 0f)
		{
			moveAmount = Vector3.left;
		}
		if (SeedBombFull != null)
		{
			SeedBombFull.SetActive(value: false);
		}
		if (SeedBombLeft != null && SeedBombRight != null && SeedBombTop != null && SeedBombBottom != null && SeedBombCenter != null)
		{
			SeedBombLeft.SetActive(value: true);
			SeedBombRight.SetActive(value: true);
			SeedBombTop.SetActive(value: true);
			SeedBombBottom.SetActive(value: true);
			SeedBombCenter.SetActive(value: true);
			StartCoroutine(MoveBombPart(SeedBombLeft, SeedBombLeftPosition, SeedBombLeftRotation, movePartTime, moveAmount));
			StartCoroutine(MoveBombPart(SeedBombRight, SeedBombRightPosition, SeedBombRightRotation, movePartTime, moveAmount));
			StartCoroutine(MoveBombPart(SeedBombTop, SeedBombTopPosition, SeedBombTopRotation, movePartTime, moveAmount));
			StartCoroutine(MoveBombPart(SeedBombBottom, SeedBombBottomPosition, SeedBombBottomRotation, movePartTime, moveAmount));
			StartCoroutine(MoveBombPart(SeedBombCenter, SeedBombCenterPosition, SeedBombCenterRotation, movePartTime, moveAmount));
		}
		StartCoroutine(SpreadSeeds(moveAmount));
		yield return new WaitForSeconds(movePartTime);
		DestroyWeapon();
	}

	protected virtual IEnumerator MoveBombPart(GameObject bombPart, Transform newPosTransform, float newRotationDegree, float moveTime, Vector3 bombAim)
	{
		if (bombPart != null)
		{
			Vector3 vector = Vector3.zero;
			if (newPosTransform != null)
			{
				Vector3 localPosition = newPosTransform.localPosition;
				_ = localPosition - bombPart.transform.localPosition;
				localPosition = newPosTransform.position;
				vector = localPosition - bombPart.transform.position;
			}
			if (newRotationDegree != 0f)
			{
			}
			float x = bombPart.transform.localPosition.x;
			bombPart.transform.parent = null;
			Rigidbody component = bombPart.GetComponent<Rigidbody>();
			if (component != null)
			{
				component.isKinematic = false;
				component.AddForce(vector.normalized * movePartForce, ForceMode.Acceleration);
				component.AddForce(bombAim.normalized * moveForce, ForceMode.Acceleration);
				component.AddForce(Vector3.up * antiGravityForce, ForceMode.Acceleration);
				if (x != 0f)
				{
					if (bombAim.x > 0f)
					{
						component.AddTorque(Vector3.forward * moveForce * torqueMultiplier * x, ForceMode.Acceleration);
					}
					else
					{
						component.AddTorque(Vector3.back * moveForce * torqueMultiplier * x, ForceMode.Acceleration);
					}
				}
				else if (Random.value <= 0.5f)
				{
					component.AddTorque(Vector3.back * moveForce * torqueMultiplier * 0.01f, ForceMode.Acceleration);
				}
				else
				{
					component.AddTorque(Vector3.forward * moveForce * torqueMultiplier * 0.01f, ForceMode.Acceleration);
				}
			}
		}
		yield return new WaitForSeconds(moveTime);
	}

	public IEnumerator SpreadSeeds(Vector3 bombAim)
	{
		if (SeedBombSeeds != null)
		{
			int num = launcherPositions.Length;
			if (baseLaunchers < num && base.weaponLevelInInt == 0)
			{
				num = baseLaunchers;
			}
			for (int i = 0; i < num; i++)
			{
				Vector3 position = launcherPositions[i].position;
				position.z = -0.541f;
				GameObject gameObject = WeaponManagerHandler.InstantiateWeapon(SeedBombSeeds, isPermanent: false);
				if (gameObject != null)
				{
					WeaponScript component = gameObject.GetComponent<WeaponScript>();
					if (component != null)
					{
						component.InitWeaponScript(position, base.weaponLevelInInt);
						component.InitializeCustomization(currentSkin);
					}
					gameObject.transform.rotation = theTransform.rotation;
					gameObject.GetComponent<Rigidbody>().AddForce(bombAim.normalized * seedLaunchForce, ForceMode.Acceleration);
					Vector3 force = Vector3.Cross(bombAim, Vector3.back * launcherPositions[i].localPosition.x * bombAim.x).normalized * seedSideForce;
					force *= Mathf.Abs(launcherPositions[i].localPosition.x);
					gameObject.GetComponent<Rigidbody>().AddForce(force, ForceMode.Acceleration);
				}
			}
		}
		yield return new WaitForSeconds(seedSpreadTime);
	}
}
