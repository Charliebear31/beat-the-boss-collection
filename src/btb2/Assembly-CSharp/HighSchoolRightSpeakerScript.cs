using System.Collections;
using UnityEngine;

public class HighSchoolRightSpeakerScript : HighSchoolSpeakerScript
{
	public AudioClip soundShocking;

	public GameObject hitEffectPrefab;

	public float shockTime = 3f;

	protected bool beingShocked;

	protected FixedJoint speakerHeadJoint;

	protected BossScript bossScript;

	protected override void Start()
	{
		base.Start();
		beingShocked = false;
	}

	protected override void OnBrokenCollisionEnter(Collision iCollision)
	{
		if (beingShocked || !(iCollision.gameObject.name == "head"))
		{
			return;
		}
		bossScript = iCollision.gameObject.GetComponent<BodyPart>().bossScript;
		if (!(bossScript != null))
		{
			return;
		}
		Quaternion quaternion = Quaternion.LookRotation((bossScript.head.transform.position - base.transform.position).normalized, new Vector3(0f, 0f, -1f));
		quaternion.x = 0f;
		quaternion.y = 0f;
		if (!(quaternion.eulerAngles.z < 180f))
		{
			return;
		}
		speakerHeadJoint = base.gameObject.AddComponent<FixedJoint>();
		if (speakerHeadJoint != null && bossScript != null)
		{
			bossScript.PlayElectrifiedAction(iPlayUntilStopped: true);
			StartCoroutine(DelayDamage(iCollision));
			speakerHeadJoint.connectedBody = bossScript.head.rigidbody;
			beingShocked = true;
			StartCoroutine(DelayDropBoss(shockTime));
			Vector3 position = base.transform.position;
			position.z = -0.61f;
			GHTool.PlaySound(soundShocking, base.transform.position);
			PlayScene.instance.InstantiateManagedGO(hitEffectPrefab, position, Quaternion.identity);
			if (GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective10).objectiveState == ObjectiveState.Showing)
			{
				GameModel.instance.CompleteObjective(ObjectiveID.Objective10);
			}
		}
	}

	protected IEnumerator DelayDropBoss(float iInterval)
	{
		yield return new WaitForSeconds(iInterval);
		speakerHeadJoint.breakForce = 0.001f;
		bossScript.StopElectrifiedAction();
		StartCoroutine(DelayTurnShockOn(1f));
	}

	protected IEnumerator DelayTurnShockOn(float iInterval)
	{
		yield return new WaitForSeconds(iInterval);
		beingShocked = false;
	}

	protected IEnumerator DelayDamage(Collision iCollision)
	{
		for (int i = 0; i < 5; i++)
		{
			yield return new WaitForSeconds(shockTime / 5f);
			bossScript.AttackBoss(2f, 1f, WoundID.Cut, WeaponID.Taser, iCollision.gameObject.GetComponent<BodyPart>(), 1f);
		}
	}
}
