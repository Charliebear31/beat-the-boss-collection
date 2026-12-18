using System.Collections;
using UnityEngine;

public class PlaygroundSwingTireScript : StageObjectScript
{
	protected const float MAX_TIME_BOSS_TOUCHING_TIRE = 1f;

	protected const float MAX_BREAK_FORCE_BOSS_SWING = 300f;

	protected Rigidbody theRigidbody;

	public AudioClip impactScreenSound;

	protected float bossTouchingTireTimer;

	protected bool isBossTouchingTire;

	public FixedJoint swingBossJoint;

	protected int swingBossRevolution;

	protected float collisionCoolDownTime = 1f;

	protected bool isCollsionInCoolDown;

	protected HingeJoint swingJoint;

	protected int timesAround;

	protected bool wentAround;

	public GameObject swingWall;

	private Vector3 SWING_WALL_IN_POS = new Vector3(1.28f, 0.084f, -0.2f);

	private Vector3 SWING_WALL_OUT_POS = GHConst.POS_OFF_SCREEN;

	public bool isBossInSwing { get; private set; }

	protected override void Start()
	{
		base.Start();
		if (theRigidbody == null)
		{
			theRigidbody = base.rigidbody;
		}
		isBossTouchingTire = false;
		isBossInSwing = false;
		swingJoint = base.transform.parent.gameObject.GetComponent<HingeJoint>();
		swingWall.transform.localPosition = SWING_WALL_OUT_POS;
	}

	protected override void Update()
	{
		base.Update();
		if (bossTouchingTireTimer > 0f)
		{
			bossTouchingTireTimer -= Time.deltaTime;
		}
		else if (isBossTouchingTire && !isBossInSwing)
		{
			BossScript boss = PlayScene.instance.GetBoss();
			if (!boss.isBossDrasticEffect)
			{
				AttachBossToSwing();
				isBossTouchingTire = false;
				isBossInSwing = true;
			}
		}
		if (isBossInSwing)
		{
			float sqrMagnitude = theRigidbody.velocity.sqrMagnitude;
			if (sqrMagnitude > 300f)
			{
				DetachBossFromSwing();
				isBossInSwing = false;
			}
			if (swingBossJoint != null && swingBossJoint.connectedBody == null)
			{
				Object.Destroy(swingBossJoint);
				isBossInSwing = false;
			}
		}
		if (wentAround && (bool)swingJoint && (swingJoint.angle > 150f || swingJoint.angle < -150f))
		{
			timesAround++;
			wentAround = false;
			if (timesAround >= 5 && GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective52).objectiveState == ObjectiveState.Showing)
			{
				GameModel.instance.CompleteObjective(ObjectiveID.Objective52);
			}
		}
		if ((bool)swingJoint && swingJoint.angle < 30f && swingJoint.angle > -30f)
		{
			wentAround = true;
		}
	}

	public override void TouchAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iCurrentPos, TouchType iTouchType)
	{
		timesAround = 0;
		base.TouchAction(iTouchedGO, iBeganPos, iCurrentPos, iTouchType);
	}

	protected override void ClickAction(Vector3 iBeganPos, Vector3 iCurrentPos)
	{
		timesAround = 0;
		BossScript boss = PlayScene.instance.GetBoss();
		float num = 1000f;
		if (isBossInSwing)
		{
			swingBossRevolution++;
			num *= (float)swingBossRevolution;
			boss.body.collider.isTrigger = true;
			boss.leftFoot.collider.isTrigger = true;
			boss.rightFoot.collider.isTrigger = true;
			boss.leftHand.collider.isTrigger = true;
			boss.rightHand.collider.isTrigger = true;
		}
		theRigidbody.AddForce(num, 0f, 0f, ForceMode.Acceleration);
	}

	public void SetBossNotInSwing()
	{
		isBossInSwing = false;
	}

	protected void OnCollisionEnter(Collision iCollision)
	{
		timesAround = 0;
		BossScript boss = PlayScene.instance.GetBoss();
		if (boss != null && boss.IsBeingDragged() && (iCollision.gameObject.name == "head" || iCollision.gameObject.name == "body"))
		{
			bossTouchingTireTimer = 1f;
			isBossTouchingTire = true;
		}
		if (!isCollsionInCoolDown && (bool)iCollision.rigidbody)
		{
			float sqrMagnitude = iCollision.rigidbody.velocity.sqrMagnitude;
			if (sqrMagnitude > 20f && sqrMagnitude < 100f)
			{
				GHTool.PlaySound(Sound.soundPunch1, sqrMagnitude / 100f);
				StartCoroutine(StartCollisionCoolDown());
			}
			else if (sqrMagnitude > 100f)
			{
				GHTool.PlaySound(Sound.soundPunch2);
				StartCoroutine(StartCollisionCoolDown());
			}
		}
	}

	private IEnumerator StartCollisionCoolDown()
	{
		isCollsionInCoolDown = true;
		yield return new WaitForSeconds(collisionCoolDownTime);
		isCollsionInCoolDown = false;
	}

	protected void OnCollisionExit(Collision iCollision)
	{
		if (iCollision.gameObject.name == "head" || iCollision.gameObject.name == "body")
		{
			isBossTouchingTire = false;
		}
	}

	protected void AttachBossToSwing()
	{
		MonoBehaviour.print("boss is inside tire");
		BossScript currentBoss = PlayScene.instance.GetCurrentBoss();
		if (!(currentBoss == null))
		{
			DraggableObject component = base.gameObject.GetComponent<DraggableObject>();
			component.isDraggable = false;
			currentBoss.isBossDrasticEffect = true;
			theTransform.localScale = new Vector3(1.4f, 1.4f, 1.4f);
			currentBoss.head.transform.position = new Vector3(theTransform.position.x, theTransform.position.y, currentBoss.head.transform.position.z);
			currentBoss.head.collider.isTrigger = true;
			swingBossJoint = base.gameObject.AddComponent<FixedJoint>();
			swingBossJoint.connectedBody = currentBoss.head.rigidbody;
			swingWall.transform.localPosition = SWING_WALL_IN_POS;
			if (GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective3).objectiveState == ObjectiveState.Showing)
			{
				MonoBehaviour.print("Completed Objective 3");
				GameModel.instance.CompleteObjective(ObjectiveID.Objective3);
			}
		}
	}

	public void DetachBossFromSwingNoFlyToScreen()
	{
		BossScript currentBoss = PlayScene.instance.GetCurrentBoss();
		if (!(currentBoss == null))
		{
			isBossInSwing = false;
			currentBoss.isBossDrasticEffect = false;
			Object.Destroy(swingBossJoint);
			theTransform.localScale = new Vector3(1f, 1f, 1f);
			swingBossRevolution = 0;
			currentBoss.head.collider.isTrigger = true;
			currentBoss.body.rigidbody.isKinematic = true;
			DraggableObject component = base.gameObject.GetComponent<DraggableObject>();
			component.isDraggable = true;
			swingWall.transform.localPosition = SWING_WALL_OUT_POS;
			currentBoss.body.rigidbody.isKinematic = false;
			currentBoss.head.collider.isTrigger = false;
			currentBoss.body.collider.isTrigger = false;
			currentBoss.leftFoot.collider.isTrigger = false;
			currentBoss.rightFoot.collider.isTrigger = false;
			currentBoss.leftHand.collider.isTrigger = false;
			currentBoss.rightHand.collider.isTrigger = false;
		}
	}

	protected void DetachBossFromSwing()
	{
		BossScript currentBoss = PlayScene.instance.GetCurrentBoss();
		if (!(currentBoss == null))
		{
			currentBoss.isBossDrasticEffect = false;
			DraggableObject component = base.gameObject.GetComponent<DraggableObject>();
			component.isDraggable = true;
			Object.Destroy(swingBossJoint);
			theTransform.localScale = new Vector3(1f, 1f, 1f);
			swingBossRevolution = 0;
			currentBoss.head.collider.isTrigger = true;
			currentBoss.body.rigidbody.isKinematic = true;
			swingWall.transform.localPosition = SWING_WALL_OUT_POS;
			StartCoroutine(WaitAndMakeBossFly());
		}
	}

	protected IEnumerator WaitAndMakeBossFly()
	{
		float totalDamage = 3f;
		float coins = 15f;
		float duration2 = 0.16f;
		int maxSpins = 5;
		BossScript bossScript5 = PlayScene.instance.GetCurrentBoss();
		GHTool.MoveTo(bossScript5.body.gameObject, new Vector3(0f, 0f, 0f), duration2 * (float)maxSpins);
		GHTool.ScaleTo(bossScript5.gameObject, new Vector3(2f, 2f, 2f), duration2 * (float)maxSpins);
		for (int k = 0; k < maxSpins; k++)
		{
			GHTool.RotateBy(PlayScene.instance.GetCurrentBoss().body.gameObject, new Vector3(Random.Range(-0.4f, 0.4f), -0.3f, 270f), duration2);
			yield return new WaitForSeconds(duration2);
		}
		GHTool.PlaySound(impactScreenSound);
		yield return new WaitForSeconds(0.3f);
		GHTool.PlaySound(impactScreenSound);
		bossScript5 = PlayScene.instance.GetCurrentBoss();
		bossScript5.AttackBoss(totalDamage, coins, WoundID.Bruise, WeaponID.None, bossScript5.head);
		bossScript5 = PlayScene.instance.GetCurrentBoss();
		duration2 /= 2f;
		float x = Random.Range(-0.8f, 0.8f);
		GHTool.MoveTo(bossScript5.body.gameObject, new Vector3(x, 0.9f, 0f), duration2 * (float)maxSpins);
		GHTool.ScaleTo(bossScript5.gameObject, new Vector3(1.4f, 1.4f, 1.4f), duration2 * (float)maxSpins);
		for (int j = 0; j < maxSpins; j++)
		{
			GHTool.RotateBy(bossScript5.body.gameObject, new Vector3(0f, 0f, 270f), duration2);
			yield return new WaitForSeconds(duration2);
		}
		bossScript5 = PlayScene.instance.GetCurrentBoss();
		GHTool.MoveTo(bossScript5.body.gameObject, new Vector3(x, -0.2f, 0f), duration2 * (float)maxSpins);
		GHTool.ScaleTo(bossScript5.gameObject, new Vector3(1f, 1f, 1f), duration2 * (float)maxSpins);
		for (int i = 0; i < maxSpins; i++)
		{
			GHTool.RotateBy(bossScript5.body.gameObject, new Vector3(0f, 0f, 270f), duration2);
			yield return new WaitForSeconds(duration2);
		}
		bossScript5 = PlayScene.instance.GetCurrentBoss();
		bossScript5.body.rigidbody.isKinematic = false;
		bossScript5.head.collider.isTrigger = false;
		bossScript5.body.collider.isTrigger = false;
		bossScript5.leftFoot.collider.isTrigger = false;
		bossScript5.rightFoot.collider.isTrigger = false;
		bossScript5.leftHand.collider.isTrigger = false;
		bossScript5.rightHand.collider.isTrigger = false;
	}
}
