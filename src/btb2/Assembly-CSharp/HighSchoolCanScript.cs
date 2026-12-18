using System;
using System.Collections;
using UnityEngine;

public class HighSchoolCanScript : StageObjectScript
{
	public AudioClip soundHeadIn;

	public GameObject LidOn;

	public GameObject LidOff;

	public GameObject Trash;

	public Transform stuffTran;

	public Transform frontTran;

	public float forceToBreakJoint;

	public float torqueToBreakJoint;

	public float AddYToHead = 0.1f;

	public float minSqrMag = 10f;

	protected BossScript bossScript;

	protected bool isBossTouchingCan;

	protected bool isBossInCan;

	protected bool isLidOpen;

	protected FixedJoint canBossJoint;

	protected float ZoffSet = 0.38f;

	protected override void Start()
	{
		base.Start();
		isBossInCan = false;
		isLidOpen = false;
		bossScript = PlayScene.instance.GetCurrentBoss();
		BossHandler.spawnBossDelegate = (BossHandler.SpawnBossDelegate)Delegate.Combine(BossHandler.spawnBossDelegate, new BossHandler.SpawnBossDelegate(SpawnBossHandler));
		if (LidOff != null && LidOff.GetComponent<tk2dSprite>() != null)
		{
			LidOff.GetComponent<tk2dSprite>().color = new Color(0f, 0f, 0f, 0f);
			LidOff.collider.enabled = false;
		}
		if (Trash != null && Trash.GetComponent<tk2dSprite>() != null)
		{
			Trash.GetComponent<tk2dSprite>().color = new Color(0f, 0f, 0f, 0f);
		}
	}

	protected override void Update()
	{
		base.Update();
		if (isBossInCan)
		{
			if (canBossJoint == null)
			{
				bossScript.head.transform.localScale = new Vector3(1f, 1f, 1f);
				Vector3 position = bossScript.head.transform.position;
				bossScript.head.transform.position = new Vector3(position.x, position.y, position.z - ZoffSet);
				Vector3 position2 = bossScript.body.transform.position;
				Vector3 center = bossScript.body.GetComponent<CapsuleCollider>().center;
				bossScript.body.transform.position = new Vector3(position2.x, position2.y, position2.z - ZoffSet);
				bossScript.body.GetComponent<CapsuleCollider>().center = new Vector3(center.x, center.y, center.z + ZoffSet);
				Vector3 position3 = bossScript.leftHand.transform.position;
				bossScript.leftHand.transform.position = new Vector3(position3.x, position3.y, position3.z - ZoffSet);
				Vector3 position4 = bossScript.leftFoot.transform.position;
				bossScript.leftFoot.transform.position = new Vector3(position4.x, position4.y, position4.z - ZoffSet);
				Vector3 position5 = bossScript.rightHand.transform.position;
				bossScript.rightHand.transform.position = new Vector3(position5.x, position5.y, position5.z - ZoffSet);
				Vector3 position6 = bossScript.rightFoot.transform.position;
				bossScript.rightFoot.transform.position = new Vector3(position6.x, position6.y, position6.z - ZoffSet);
				isBossInCan = false;
				bossScript.head.collider.isTrigger = false;
			}
			if ((PlayScene.instance.GetBoss().IsBossDead() || PlayScene.instance.GetBoss().isFruitNinjaKill) && canBossJoint != null)
			{
				canBossJoint.breakForce = 0f;
				canBossJoint.breakForce = 0f;
			}
		}
	}

	protected void OnTriggerStay(Collider iCollider)
	{
		if (!isLidOpen || !(iCollider.gameObject.name == "head") || !(iCollider.gameObject.rigidbody.velocity.sqrMagnitude > minSqrMag))
		{
			return;
		}
		Vector3 vector = base.transform.position - PlayScene.instance.GetBossHeadTransform().position;
		Vector3 velocity = iCollider.gameObject.rigidbody.velocity;
		if (vector.y * velocity.y >= 0f && !PlayScene.instance.GetBoss().IsBossDead())
		{
			AttachBossToCan();
			if (GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective12).objectiveState == ObjectiveState.Showing)
			{
				GameModel.instance.CompleteObjective(ObjectiveID.Objective12);
			}
		}
	}

	protected void AttachBossToCan()
	{
		GHTool.PlaySound(soundHeadIn, base.transform.position);
		bossScript.head.transform.localScale = new Vector3(0.6f, 0.6f, 0.6f);
		Vector3 position = bossScript.head.transform.position;
		bossScript.head.transform.position = new Vector3(theTransform.position.x, theTransform.position.y + AddYToHead, position.z + ZoffSet);
		Vector3 position2 = bossScript.body.transform.position;
		Vector3 center = bossScript.body.GetComponent<CapsuleCollider>().center;
		bossScript.body.transform.position = new Vector3(position2.x, position2.y, position2.z + ZoffSet);
		bossScript.body.GetComponent<CapsuleCollider>().center = new Vector3(center.x, center.y, center.z - ZoffSet);
		Vector3 position3 = bossScript.leftHand.transform.position;
		bossScript.leftHand.transform.position = new Vector3(position3.x, position3.y, position3.z + ZoffSet);
		Vector3 position4 = bossScript.leftFoot.transform.position;
		bossScript.leftFoot.transform.position = new Vector3(position4.x, position4.y, position4.z + ZoffSet);
		Vector3 position5 = bossScript.rightHand.transform.position;
		bossScript.rightHand.transform.position = new Vector3(position5.x, position5.y, position5.z + ZoffSet);
		Vector3 position6 = bossScript.rightFoot.transform.position;
		bossScript.rightFoot.transform.position = new Vector3(position6.x, position6.y, position6.z + ZoffSet);
		Quaternion identity = Quaternion.identity;
		identity.eulerAngles = new Vector3(0f, 0f, 180f);
		bossScript.head.transform.rotation = identity;
		bossScript.head.collider.isTrigger = true;
		canBossJoint = base.gameObject.AddComponent<FixedJoint>();
		canBossJoint.connectedBody = bossScript.head.rigidbody;
		StartCoroutine(DelayDestroyJoint(1f));
	}

	protected override void ClickAction(Vector3 iBeganPos, Vector3 iCurrentPos)
	{
		base.ClickAction(iBeganPos, iCurrentPos);
		if (isLidOpen && !isBossInCan && LidOn != null && LidOff != null && Trash != null)
		{
			if (LidOn.GetComponent<tk2dSprite>() != null)
			{
				LidOn.GetComponent<tk2dSprite>().color = new Color(1f, 1f, 1f, 1f);
			}
			if (LidOff.GetComponent<tk2dSprite>() != null)
			{
				LidOff.GetComponent<tk2dSprite>().color = new Color(0f, 0f, 0f, 0f);
			}
			if (Trash.GetComponent<tk2dSprite>() != null)
			{
				Trash.GetComponent<tk2dSprite>().color = new Color(0f, 0f, 0f, 0f);
			}
			isLidOpen = false;
			LidOff.collider.enabled = false;
			GHTool.PlaySound(soundHeadIn, base.transform.position);
		}
		else if (LidOn != null && LidOff != null && Trash != null)
		{
			if (LidOn.GetComponent<tk2dSprite>() != null)
			{
				LidOn.GetComponent<tk2dSprite>().color = new Color(0f, 0f, 0f, 0f);
			}
			if (LidOff.GetComponent<tk2dSprite>() != null)
			{
				LidOff.GetComponent<tk2dSprite>().color = new Color(1f, 1f, 1f, 1f);
			}
			if (Trash.GetComponent<tk2dSprite>() != null)
			{
				Trash.GetComponent<tk2dSprite>().color = new Color(1f, 1f, 1f, 1f);
			}
			isLidOpen = true;
			LidOff.collider.enabled = true;
			GHTool.PlaySound(soundHeadIn, base.transform.position);
		}
	}

	protected IEnumerator DelayDestroyJoint(float iInterval)
	{
		yield return new WaitForSeconds(iInterval);
		isBossInCan = true;
		if (forceToBreakJoint > 0f)
		{
			canBossJoint.breakForce = forceToBreakJoint;
		}
		if (torqueToBreakJoint > 0f)
		{
			canBossJoint.breakForce = torqueToBreakJoint;
		}
	}

	public virtual void clickCan()
	{
		ClickAction(base.transform.position, base.transform.position);
	}

	private void SpawnBossHandler(BossID iBossID)
	{
		bossScript = PlayScene.instance.GetCurrentBoss();
	}
}
