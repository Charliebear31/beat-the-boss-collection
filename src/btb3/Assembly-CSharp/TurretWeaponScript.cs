using System.Collections;
using UnityEngine;

public class TurretWeaponScript : WeaponScript
{
	public GameObject gunJoint;

	public GameObject gunTop;

	public GameObject gunBottom;

	public GameObject legFront;

	public GameObject legBack;

	public Transform muzzleTop;

	public Transform muzzleBottom;

	public GameObject laser;

	public float laserSpeed;

	public float[] coolDown;

	private float currentCoolDownTop;

	private float currentCoolDownBottom;

	private bool canAim;

	private float wallBuffer = 0.15f;

	private bool onFloor;

	private bool onCeiling;

	private bool onRightWall;

	private bool onLeftWall;

	private BossScript boss;

	protected override void Start()
	{
		base.Start();
		float num = ((!GameModel.IsIPad()) ? 1f : 1.3333334f);
		float num2 = num * PlayScene.instance.mainCamera.aspect;
		Vector3 position = base.transform.position;
		if (num2 - Mathf.Abs(position.x) < num - Mathf.Abs(position.y))
		{
			if (position.x > 0f)
			{
				onRightWall = true;
				position.x = num2 - wallBuffer;
			}
			else
			{
				onLeftWall = true;
				position.x = 0f - num2 + wallBuffer;
			}
		}
		else if (position.y > 0f)
		{
			onCeiling = true;
			position.y = num - wallBuffer;
		}
		else
		{
			onFloor = true;
			position.y = 0f - num + wallBuffer;
		}
		base.transform.position = position;
		Quaternion identity = Quaternion.identity;
		Vector3 eulerAngles = identity.eulerAngles;
		if (onRightWall)
		{
			eulerAngles.z = 90f;
		}
		else if (onCeiling)
		{
			eulerAngles.z = 180f;
		}
		else if (onLeftWall)
		{
			eulerAngles.z = 270f;
		}
		identity.eulerAngles = eulerAngles;
		base.transform.rotation = identity;
		currentCoolDownTop = coolDown[base.weaponLevelInInt];
		currentCoolDownBottom = coolDown[base.weaponLevelInInt] * 1.5f;
		StartCoroutine(Unpack());
	}

	protected override void Update()
	{
		if (!canAim)
		{
			return;
		}
		if (!boss)
		{
			boss = PlayScene.instance.GetCurrentBoss();
		}
		Vector3 forward = boss.bodyTransform.position - gunJoint.transform.position;
		Quaternion b = Quaternion.LookRotation(forward, new Vector3(0f, 0f, -1f));
		b.x = 0f;
		b.y = 0f;
		gunJoint.transform.rotation = Quaternion.Slerp(gunJoint.transform.rotation, b, Time.deltaTime * 8f);
		if (currentCoolDownTop >= 0f)
		{
			currentCoolDownTop -= Time.deltaTime;
		}
		else
		{
			currentCoolDownTop = coolDown[base.weaponLevelInInt];
			if (!boss.IsBossDead())
			{
				GameObject gameObject = Object.Instantiate(laser);
				WeaponScript component = gameObject.GetComponent<WeaponScript>();
				component.InitWeaponScript(muzzleTop.position, base.weaponLevelInInt);
				StartCoroutine(FireAnim(gunTop));
				gameObject.GetComponent<Rigidbody>().velocity = gunJoint.transform.up.normalized * laserSpeed;
				gameObject.transform.rotation = gunJoint.transform.rotation;
			}
		}
		if (currentCoolDownBottom >= 0f)
		{
			currentCoolDownBottom -= Time.deltaTime;
			return;
		}
		currentCoolDownBottom = coolDown[base.weaponLevelInInt];
		if (!boss.IsBossDead())
		{
			GameObject gameObject2 = Object.Instantiate(laser);
			WeaponScript component2 = gameObject2.GetComponent<WeaponScript>();
			component2.InitWeaponScript(muzzleBottom.position, base.weaponLevelInInt);
			StartCoroutine(FireAnim(gunBottom));
			gameObject2.GetComponent<Rigidbody>().velocity = gunJoint.transform.up.normalized * laserSpeed;
			gameObject2.transform.rotation = gunJoint.transform.rotation;
		}
	}

	protected IEnumerator Unpack()
	{
		GHTool.MoveBy(iPosition: new Vector3(0.21f, 0.17f, 0f), iGameObject: gunJoint, iDuration: 1f);
		Vector3 legFrontMove = new Vector3(-0.27f, -0.17f, 0f);
		Vector3 legBackMove = new Vector3(0.55f, -0.18f, 0f);
		GHTool.MoveBy(legFront, legFrontMove, 1f);
		GHTool.MoveBy(legBack, legBackMove, 1f);
		yield return new WaitForSeconds(1f);
		Vector3 gunTopMove = new Vector3(-0.72f, 0f, 0f);
		Vector3 gunBottomMove = new Vector3(-0.32f, 0f, 0f);
		GHTool.MoveBy(gunTop, gunTopMove, 1f);
		GHTool.MoveBy(gunBottom, gunBottomMove, 1f);
		yield return new WaitForSeconds(1f);
		canAim = true;
	}

	protected IEnumerator FireAnim(GameObject iGun)
	{
		Vector3 moveTo = new Vector3(0.4f, 0f, 0f);
		GHTool.MoveBy(iGun, moveTo, 0.1f);
		yield return new WaitForSeconds(0.25f);
		GHTool.MoveBy(iGun, -moveTo, 0.25f);
	}
}
