using UnityEngine;

public class NinjaStarWeaponScript : WeaponScript
{
	public float[] AttackCD = new float[2] { 2f, 1.3f };

	private float AttackCDTimer;

	private float moveSpeed = 7.5f;

	private bool isMoving;

	private Vector3 moveStart = Vector3.zero;

	private Vector3 moveTowards = Vector3.zero;

	private float startMoveTime;

	private float totalMoveTime;

	private float SpinSpeed = 20f;

	private float AttackFlyTime = 0.5f;

	private float xSize;

	private float ySize;

	private Vector3 iPadOffset = Vector3.zero;

	private BossScript boss;

	protected override void Start()
	{
		base.Start();
		base.gameObject.GetComponent<Rigidbody>().angularVelocity = Vector3.back * SpinSpeed;
		AttackCDTimer = AttackCD[base.weaponLevelInInt];
		ySize = PlayScene.instance.mainCamera.orthographicSize * 2f;
		xSize = ySize * PlayScene.instance.mainCamera.aspect;
		ySize -= 0.4f;
		xSize -= 0.4f;
		if (GameModel.IsIPad())
		{
			iPadOffset = new Vector3(0f, -0.15f, 0f);
			ySize -= 0.3f;
		}
	}

	protected override void Update()
	{
		base.Update();
		AttackCDTimer -= Time.deltaTime;
		if (AttackCDTimer <= 0f)
		{
			AttackCDTimer = AttackCD[base.weaponLevelInInt];
			Attack();
		}
		if (isMoving)
		{
			float num = (Time.time - startMoveTime) / totalMoveTime;
			if (num >= 1f)
			{
				theTransform.position = moveTowards;
				isMoving = false;
				base.gameObject.GetComponent<Rigidbody>().angularVelocity = Vector3.back * SpinSpeed;
			}
			else
			{
				theTransform.position = Vector3.Lerp(moveStart, moveTowards, num);
			}
		}
	}

	private void Attack()
	{
		if (boss == null)
		{
			boss = PlayScene.instance.GetBoss();
		}
		if (!(boss == null))
		{
			Vector3 position = boss.head.transform.position;
			Vector3 vector = (position - base.transform.position).normalized * 0.2f;
			Bounds bounds = new Bounds(PlayScene.instance.mainCamera.transform.position + iPadOffset, new Vector3(xSize, ySize, 2f));
			Vector3 point;
			for (point = position; bounds.Contains(point); point += vector)
			{
			}
			point += vector * -0.2f * Random.value;
			hasCollided = false;
			moveStart = base.transform.position;
			moveTowards = point;
			totalMoveTime = (moveTowards - moveStart).magnitude / moveSpeed;
			startMoveTime = Time.time;
			isMoving = true;
		}
	}
}
