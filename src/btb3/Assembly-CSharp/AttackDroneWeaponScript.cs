using System.Collections;
using UnityEngine;

public class AttackDroneWeaponScript : WeaponScript
{
	public float[] randomPositionRangeX = new float[2] { -1.8f, 1.8f };

	public float[] randomPositionRangeY = new float[2] { 1.5f, 1.5f };

	protected bool isMoving = true;

	protected float startMoveTime;

	public float moveSpeed = 1f;

	protected Vector3 moveStart = Vector3.zero;

	protected Vector3 moveTowards = Vector3.zero;

	public float hoveringMovementFrequency = 0.5f;

	public float hoveringVelocity = 0.15f;

	private bool hoveringUp = true;

	private Vector3 hoveringVelocityUp;

	private Vector3 hoveringVelocityDown;

	public float initialCooldown = 1f;

	public float[] shootCooldown = new float[2] { 1.5f, 1f };

	private bool inCooldown = true;

	public GameObject laser;

	public float[] laserSpeed = new float[2] { 3f, 5f };

	public float[] rotateSpeed = new float[2] { 0.5f, 1f };

	public Transform laserEmitter;

	protected BossScript boss;

	protected override void Start()
	{
		base.Start();
		hoveringVelocityUp = Vector3.up * hoveringVelocity;
		hoveringVelocityDown = Vector3.down * hoveringVelocity;
		InvokeRepeating("ChangeHoveringDirection", 0f, hoveringMovementFrequency);
		if (boss == null)
		{
			boss = PlayScene.instance.GetBoss();
		}
		destroyFadeOut = true;
		destroyFadeOutTime = 1f / moveSpeed;
		Invoke("FlyAway", destroyTime);
		StartCoroutine(BlinkImage());
	}

	protected override void Update()
	{
		base.Update();
		if (isMoving)
		{
			float num = (Time.time - startMoveTime) * moveSpeed / 1f;
			if (num >= 1f)
			{
				theTransform.position = moveTowards;
				Invoke("Cooldown", initialCooldown);
				isMoving = false;
			}
			else
			{
				theTransform.position = Vector3.Slerp(moveStart, moveTowards, num);
			}
		}
		else if (!inCooldown)
		{
			GameObject gameObject = Object.Instantiate(laser);
			WeaponScript component = gameObject.GetComponent<WeaponScript>();
			component.InitWeaponScript(laserEmitter.position, base.weaponLevelInInt);
			gameObject.transform.rotation = base.transform.rotation;
			gameObject.GetComponent<Rigidbody>().velocity = base.transform.up.normalized * laserSpeed[base.weaponLevelInInt];
			inCooldown = true;
			Invoke("Cooldown", shootCooldown[base.weaponLevelInInt]);
		}
	}

	protected void FixedUpdate()
	{
		if (boss == null)
		{
			boss = PlayScene.instance.GetBoss();
		}
		Quaternion b = Quaternion.LookRotation(boss.body.transform.position - base.gameObject.transform.position, new Vector3(0f, 0f, -1f));
		b.x = 0f;
		b.y = 0f;
		base.gameObject.transform.rotation = Quaternion.Slerp(base.gameObject.transform.rotation, b, Time.deltaTime * rotateSpeed[base.weaponLevelInInt]);
	}

	public override void InitWeaponScript(Vector3 iWeaponPosition, int iWeaponLevel)
	{
		base.weaponLevelInInt = iWeaponLevel;
		SetAlternateImage();
		moveStart.x = Random.Range(randomPositionRangeX[0], randomPositionRangeX[1]);
		moveStart.y = Random.Range(randomPositionRangeY[0], randomPositionRangeY[1]);
		moveStart.z = ((!weaponInFrontOfBoss) ? (-0.48f) : (-0.54f));
		moveStart.z += Random.Range(1E-05f, 0.001f);
		theTransform.position = moveStart;
		moveTowards = iWeaponPosition;
		moveTowards.z = moveStart.z;
		isMoving = true;
		startMoveTime = Time.time;
	}

	private void ChangeHoveringDirection()
	{
		if (!isMoving)
		{
			hoveringUp = !hoveringUp;
			if (hoveringUp)
			{
				base.gameObject.GetComponent<Rigidbody>().velocity = hoveringVelocityUp;
			}
			else
			{
				base.gameObject.GetComponent<Rigidbody>().velocity = hoveringVelocityDown;
			}
		}
	}

	private void Cooldown()
	{
		inCooldown = false;
	}

	private void FlyAway()
	{
		Vector3 vector = moveStart;
		moveStart = moveTowards;
		moveTowards = vector;
		isMoving = true;
		startMoveTime = Time.time;
		CancelInvoke("Cooldown");
		inCooldown = true;
	}

	private IEnumerator BlinkImage()
	{
		tk2dSprite sprite = GetComponent<tk2dSprite>();
		while (true)
		{
			sprite.SetSprite("AttackDrone1");
			yield return new WaitForSeconds(0.3f);
			sprite.SetSprite("AttackDrone2");
			yield return new WaitForSeconds(0.3f);
		}
	}
}
