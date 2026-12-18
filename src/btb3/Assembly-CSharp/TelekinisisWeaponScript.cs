using UnityEngine;

public class TelekinisisWeaponScript : SlashWeaponScript
{
	private bool isBeingDragged;

	private Vector3 fingerStartPosition = default(Vector3);

	private Vector3 bossStartPosition = new Vector3(0f, 0f, 0f);

	public float multiplier = 2f;

	private BossScript boss;

	private bool targetBoss;

	private SpringJoint bossJoint;

	public GameObject energyPSPrefab;

	private GameObject fingerPS;

	private GameObject bodyPS;

	private GameObject headPS;

	private float attackTime = 1f;

	private float currentAttackTime;

	protected override void Start()
	{
		base.Start();
		boss = PlayScene.instance.GetCurrentBoss();
		currentAttackTime = attackTime;
	}

	protected override void Update()
	{
		base.Update();
		if (isBeingDragged && !boss.IsBossDead())
		{
			currentAttackTime -= Time.deltaTime;
			if (currentAttackTime <= 0f)
			{
				currentAttackTime = attackTime;
				SendBossDamage(boss.head);
			}
		}
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
	}

	protected override void OnTriggerEnter(Collider icollider)
	{
	}

	public override void DoSlash(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos)
	{
		if (!isBeingDragged)
		{
			isBeingDragged = true;
			targetBoss = true;
			fingerStartPosition = iEndedPos;
			fingerPS = Object.Instantiate(energyPSPrefab);
			return;
		}
		if (!boss)
		{
			boss = PlayScene.instance.GetCurrentBoss();
		}
		if (targetBoss)
		{
			Vector3 position = boss.bodyTransform.position;
			Vector3 position2 = base.gameObject.transform.position;
			position.z = -0.54f;
			if (Vector3.Distance(position2, position) < 0.1f)
			{
				targetBoss = false;
				bossJoint = base.gameObject.AddComponent<SpringJoint>();
				if ((bool)bossJoint)
				{
					bossJoint.connectedBody = boss.bodyTransform.GetComponent<Rigidbody>();
				}
				if ((bool)bossJoint)
				{
					bossJoint.spring = 500f;
				}
				if ((bool)bossJoint)
				{
					bossJoint.maxDistance = 0.001f;
				}
			}
			else
			{
				base.gameObject.transform.position = position;
			}
		}
		else
		{
			Vector3 vector = iEndedPos - fingerStartPosition;
			Vector3 position3 = bossStartPosition;
			position3.x += vector.x * multiplier;
			position3.y += vector.y * multiplier;
			position3.z = -0.54f;
			base.gameObject.transform.position = position3;
			if (!bodyPS)
			{
				bodyPS = Object.Instantiate(energyPSPrefab);
				bodyPS.transform.parent = boss.bodyTransform;
				bodyPS.transform.localPosition = Vector3.forward * 0.1f;
			}
			if (!headPS)
			{
				headPS = Object.Instantiate(energyPSPrefab);
				headPS.transform.parent = boss.headTransform;
				headPS.transform.localPosition = Vector3.forward * 0.1f;
			}
		}
		Vector3 position4 = iEndedPos;
		position4.z = -0.7f;
		fingerPS.transform.position = position4;
	}

	public override void DoneSlash()
	{
		isBeingDragged = false;
		if ((bool)bossJoint)
		{
			bossJoint.breakForce = 0.001f;
		}
		GetComponent<Rigidbody>().velocity = Vector3.zero;
		Object.Destroy(fingerPS);
		Object.Destroy(bodyPS);
		Object.Destroy(headPS);
	}
}
