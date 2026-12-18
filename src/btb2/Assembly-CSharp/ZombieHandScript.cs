using System.Collections;
using UnityEngine;

public class ZombieHandScript : StageObjectScript
{
	public float triggerCoolDownTime = 5f;

	public float jumpHeight = 0.5f;

	public bool hasCollidedBoss;

	public bool activateTriggerStay = true;

	private Vector3 initPos = Vector3.zero;

	public GameObject zombieHands;

	public GameObject zombieHandImage;

	public GameObject zombieClaws;

	public GameObject zombieHold;

	public bool canAttack = true;

	public int hitCount;

	public int maxHitCount = 10;

	public bool canGrabBoss = true;

	public float buryDistance = 0.8f;

	public float buryTime = 3f;

	public int burySteps = 20;

	public GameObject buriedBossPS;

	public GameObject BossEscapePS;

	public Transform drinkSpot;

	private Vector3 holdPos = Vector3.zero;

	protected bool isDrinking;

	protected override void Awake()
	{
	}

	protected override void Start()
	{
		ZombieHandWeaponScript component = zombieClaws.GetComponent<ZombieHandWeaponScript>();
		component.registerHit = RegisterHitHandler;
		holdPos = zombieHold.gameObject.transform.position;
	}

	public void OnTriggerEnter(Collider iCollider)
	{
		if (iCollider.gameObject.tag == GHConst.TAG_BODY_PART && !hasCollidedBoss && canAttack && !isDrinking)
		{
			hasCollidedBoss = true;
			StopCoroutine("RunHitCoolDownTimer");
			StartCoroutine(RunHitCoolDownTimer());
			isDrinking = true;
			DoZombieAttack(iCollider);
		}
		if ((bool)iCollider.gameObject.GetComponent<WeaponScript>() && iCollider.gameObject.GetComponent<WeaponScript>().weaponID == WeaponID.LiquorBottles && !isDrinking)
		{
			isDrinking = true;
			DoZombieDrink(iCollider);
		}
		if (!canAttack)
		{
			Vector3 position = zombieHands.gameObject.transform.position;
			position.x = -50f;
			zombieHands.gameObject.transform.position = position;
		}
	}

	public void OnTriggerStay(Collider iCollider)
	{
		if (activateTriggerStay && iCollider.gameObject.tag == GHConst.TAG_BODY_PART && !hasCollidedBoss && canAttack)
		{
			hasCollidedBoss = true;
			StopCoroutine("RunHitCoolDownTimer");
			StartCoroutine(RunHitCoolDownTimer());
			DoZombieAttack(iCollider);
		}
		if (!canAttack)
		{
			Vector3 position = zombieHands.gameObject.transform.position;
			position.x = -50f;
			zombieHands.gameObject.transform.position = position;
		}
	}

	public void DoZombieAttack(Collider iCollider)
	{
		initPos = zombieHands.gameObject.transform.position;
		initPos.x = iCollider.gameObject.transform.position.x - 0.4f;
		zombieHands.transform.position = initPos;
		StopCoroutine("ZombieHandAttack");
		StartCoroutine(ZombieHandAttack());
	}

	public void DoZombieAttack(Vector3 iVector)
	{
		initPos = zombieHands.gameObject.transform.position;
		initPos.x = iVector.x - 0.2f;
		zombieHands.transform.position = initPos;
		StopCoroutine("ZombieHandAttack");
		StartCoroutine(ZombieHandAttack());
	}

	public void RegisterHitHandler()
	{
		hitCount++;
		if (Random.Range(1, 100) < 7 && hitCount > maxHitCount && canGrabBoss)
		{
			BossScript boss = PlayScene.instance.GetBoss();
			if (!boss.IsBossDead() && !boss.isBossDrasticEffect && !boss.canFruitNinjaKill)
			{
				canGrabBoss = false;
				StartCoroutine(PullBossToGround());
			}
			else
			{
				hitCount = Mathf.FloorToInt((float)hitCount * 0.5f);
			}
		}
	}

	public IEnumerator PullBossToGround()
	{
		BossScript BS = PlayScene.instance.GetBoss();
		Vector3 bodyPos = BS.body.gameObject.transform.position;
		BS.LockBoss(fixBodyPartRotationPosition: true);
		BS.gameObject.transform.position = bodyPos;
		Vector3 ipos = zombieHold.gameObject.transform.position;
		ipos.x = zombieHands.transform.position.x + (BS.body.gameObject.transform.position.x - zombieHands.transform.position.x) / 2f;
		GHTool.MoveTo(BS.gameObject, ipos, 0.3f);
		ipos.y -= buryDistance;
		BS.PlaySound(BossSound.Ah);
		GHTool.ChangeSprite(zombieHandImage.gameObject, "ZombieHands1");
		Quaternion reverseRotation = zombieHands.transform.rotation;
		reverseRotation.z = 0f;
		zombieHands.transform.rotation = reverseRotation;
		DoZombieAttack(zombieHands.transform.position);
		BS.PlayGettingBuriedAnimation();
		StartCoroutine(MoveBossDown(buryTime, burySteps, zombieHold.gameObject.transform.position, ipos));
		GameObject buryPS = Object.Instantiate(buriedBossPS) as GameObject;
		Vector3 iposPS = ipos;
		iposPS.y = -1f;
		iposPS.z = -0.5f;
		buryPS.transform.position = iposPS;
		yield return new WaitForSeconds(10f);
		BS = PlayScene.instance.GetBoss();
		canAttack = true;
		BS.UnlockBoss();
		BS.PlaySurpriseAction();
		GameObject unburyPS = Object.Instantiate(BossEscapePS) as GameObject;
		unburyPS.transform.position = BS.head.gameObject.transform.position;
		GHTool.MoveTo(BS.gameObject, new Vector3(BS.gameObject.transform.position.x + 0.4f, BS.gameObject.transform.position.y, -0.5f), 0.1f);
		canGrabBoss = true;
		hitCount = 0;
	}

	public IEnumerator MoveBossDown(float iTime, int totalSteps, Vector3 currentPos, Vector3 targetPos)
	{
		BossScript theBoss = PlayScene.instance.GetBoss();
		int steps = 0;
		float deltaY = (currentPos - targetPos).y / (float)totalSteps;
		for (; steps < totalSteps; steps++)
		{
			yield return new WaitForSeconds(iTime / (float)totalSteps);
			Vector3 ipos = theBoss.gameObject.transform.position;
			ipos.y -= deltaY;
			theBoss.gameObject.transform.position = ipos;
		}
	}

	public void EndGrapple(FixedJoint iJoint)
	{
		if (iJoint != null)
		{
			Object.DestroyObject(iJoint);
		}
	}

	private IEnumerator BreakGrapple(float grappleTime, FixedJoint iJoint)
	{
		yield return new WaitForSeconds(grappleTime);
		EndGrapple(iJoint);
		yield return new WaitForSeconds(5f);
		canAttack = true;
	}

	protected IEnumerator RunHitCoolDownTimer()
	{
		yield return new WaitForSeconds(Random.Range(triggerCoolDownTime, triggerCoolDownTime + 10f));
		hasCollidedBoss = false;
	}

	protected IEnumerator ZombieHandAttack()
	{
		Vector3 zombieHandsOrigPosition = zombieHands.gameObject.transform.position;
		zombieHandsOrigPosition.y = -1.5f;
		if (GameModel.screenRatio == ScreenRatio.iPad)
		{
			zombieHandsOrigPosition.y = -1.83f;
		}
		zombieHands.gameObject.transform.position = zombieHandsOrigPosition;
		Vector3 attackPos = zombieHands.gameObject.transform.position;
		attackPos.y += jumpHeight;
		Vector3[] pathNodes = new Vector3[3]
		{
			Vector3.zero,
			Vector3.zero,
			Vector3.zero
		};
		pathNodes[0] = zombieHandsOrigPosition;
		pathNodes[1] = attackPos;
		pathNodes[2] = zombieHandsOrigPosition;
		iTween.MoveTo(zombieHands.gameObject, iTween.Hash("path", pathNodes, "time", 5.3f));
		GHTool.RotateBy(zombieHands.gameObject, new Vector3(0f, 0f, -75f), 1f);
		yield return new WaitForSeconds(0.6f);
		GHTool.ChangeSprite(zombieHandImage.gameObject, "ZombieHands2");
		yield return new WaitForSeconds(1.5f);
		GHTool.ChangeSprite(zombieHandImage.gameObject, "ZombieHands1");
		Quaternion reverseRotation = zombieHands.transform.rotation;
		reverseRotation.z = 0f;
		zombieHands.transform.rotation = reverseRotation;
		isDrinking = false;
	}

	public void DoZombieDrink(Collider iCollider)
	{
		initPos = zombieHands.gameObject.transform.position;
		initPos.x = iCollider.gameObject.transform.position.x - 0.4f;
		zombieHands.transform.position = initPos;
		StopCoroutine("ZombieDrink");
		StartCoroutine(ZombieDrink(iCollider));
	}

	protected IEnumerator ZombieDrink(Collider iCollider)
	{
		GameObject drink = iCollider.gameObject;
		bool gotDrink = false;
		Vector3 zombieHandsOrigPosition = zombieHands.gameObject.transform.position;
		zombieHandsOrigPosition.y = -1.5f;
		if (GameModel.screenRatio == ScreenRatio.iPad)
		{
			zombieHandsOrigPosition.y = -1.83f;
		}
		zombieHandsOrigPosition.y = -1.5f;
		if (GameModel.screenRatio == ScreenRatio.iPad)
		{
			zombieHandsOrigPosition.y = -1.83f;
		}
		zombieHands.gameObject.transform.position = zombieHandsOrigPosition;
		yield return new WaitForSeconds(1f);
		Vector3 attackPos;
		if (drink == null)
		{
			attackPos = zombieHands.gameObject.transform.position;
			attackPos.y += jumpHeight;
		}
		else
		{
			attackPos = drink.transform.position;
			attackPos.y -= 0.4f;
		}
		Vector3[] pathNodes = new Vector3[3]
		{
			Vector3.zero,
			Vector3.zero,
			Vector3.zero
		};
		pathNodes[0] = zombieHandsOrigPosition;
		pathNodes[1] = attackPos;
		pathNodes[2] = zombieHandsOrigPosition;
		iTween.MoveTo(zombieHands.gameObject, iTween.Hash("path", pathNodes, "time", 5.3f));
		GHTool.RotateBy(zombieHands.gameObject, new Vector3(0f, 0f, -75f), 1f);
		yield return new WaitForSeconds(0.6f);
		GHTool.ChangeSprite(zombieHandImage.gameObject, "ZombieHands2");
		if (drink != null && (double)Vector3.Distance(zombieHands.gameObject.transform.position, drink.transform.position) < 0.7)
		{
			Vector3 rotateTo = new Vector3(0f, 0f, 40f);
			Object.Destroy(drink.collider);
			Object.Destroy(drink.rigidbody);
			drink.transform.parent = zombieHands.gameObject.transform;
			drink.transform.position = drinkSpot.position;
			drink.transform.Rotate(rotateTo);
			gotDrink = true;
		}
		yield return new WaitForSeconds(1.5f);
		GHTool.ChangeSprite(zombieHandImage.gameObject, "ZombieHands1");
		Quaternion reverseRotation = zombieHands.transform.rotation;
		reverseRotation.z = 0f;
		zombieHands.transform.rotation = reverseRotation;
		isDrinking = false;
		if (gotDrink)
		{
			Object.Destroy(drink);
			if (GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective57).objectiveState == ObjectiveState.Showing)
			{
				GameModel.instance.CompleteObjective(ObjectiveID.Objective57);
			}
		}
	}
}
