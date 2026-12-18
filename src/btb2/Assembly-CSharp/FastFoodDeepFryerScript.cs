using System.Collections;
using UnityEngine;

public class FastFoodDeepFryerScript : StageObjectScript
{
	public Transform bossHoldPosition;

	public float timeToHold = 1f;

	protected float timerToHold;

	public float fryBossTime = 1f;

	public GameObject bigBubblePS;

	protected bool isFrying;

	public float deepFryerDamage = 15f;

	public float coinPerDamage = 3f;

	public AudioClip boilingSound;

	public AudioClip beepSound;

	public GameObject bossButtSmokePrefab;

	protected virtual void OnTriggerStay(Collider iCollider)
	{
		if (!(iCollider.gameObject.tag == GHConst.TAG_BODY_PART))
		{
			return;
		}
		DraggableObject component = iCollider.gameObject.GetComponent<DraggableObject>();
		if (component != null && component.isBeingDragged)
		{
			timerToHold += Time.deltaTime;
			if (timerToHold >= timeToHold && !isFrying)
			{
				timerToHold = 0f;
				StartBossFryer();
			}
		}
	}

	protected virtual void OnTriggerExit(Collider iCollider)
	{
		if (iCollider.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			DraggableObject component = iCollider.gameObject.GetComponent<DraggableObject>();
			if (component != null && component.isBeingDragged)
			{
				timerToHold = 0f;
				MonoBehaviour.print("cancelling boss fry");
			}
		}
	}

	protected virtual void StartBossFryer()
	{
		isFrying = true;
		PlayScene.instance.GetBoss().LockBoss(fixBodyPartRotationPosition: true);
		PlayScene.instance.GetBoss().gameObject.transform.position = bossHoldPosition.position;
		PlayScene.instance.GetBoss().transform.localScale = Vector3.one * 0.8f;
		if (bigBubblePS != null)
		{
			bigBubblePS.GetComponent<ParticleEmitter>().emit = true;
		}
		StartCoroutine(FryBoss(fryBossTime));
		if (GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective13).objectiveState == ObjectiveState.Showing)
		{
			GameModel.instance.CompleteObjective(ObjectiveID.Objective13);
		}
	}

	protected IEnumerator FryBoss(float time)
	{
		if (boilingSound != null)
		{
			GHTool.PlaySound(boilingSound, base.transform.position);
		}
		PlayScene.instance.GetBoss().changeBossColour(new Color(1f, 0.3f, 0.3f, 1f), time);
		int damageBossIterations = 5;
		for (int i = 0; i < damageBossIterations; i++)
		{
			PlayScene.instance.GetBoss().AttackBoss(deepFryerDamage, coinPerDamage, WoundID.None, WeaponID.StageWeapon, PlayScene.instance.GetBoss().head);
			yield return new WaitForSeconds(time / (float)damageBossIterations);
		}
		if (beepSound != null)
		{
			GHTool.PlaySound(beepSound, base.transform.position);
			yield return new WaitForSeconds(beepSound.length);
		}
		EndBossFryer();
	}

	protected virtual void EndBossFryer()
	{
		if (bigBubblePS != null)
		{
			bigBubblePS.GetComponent<ParticleEmitter>().emit = false;
		}
		timerToHold = 0f;
		if (bossButtSmokePrefab != null)
		{
			GameObject gameObject = Object.Instantiate(bossButtSmokePrefab, PlayScene.instance.GetBoss().body.transform.position + Vector3.forward * 0.01f, Quaternion.identity) as GameObject;
			gameObject.transform.parent = PlayScene.instance.GetBoss().body.transform;
		}
		PlayScene.instance.GetBoss().UnlockBoss();
		isFrying = false;
		GHTool.MoveTo(PlayScene.instance.GetBoss().gameObject, Vector3.forward * -0.5f, 0.1f);
		GHTool.ScaleTo(PlayScene.instance.GetBoss().gameObject, Vector3.one, 0.4f);
		StartCoroutine(addSpinToBoss(5));
	}

	protected IEnumerator addSpinToBoss(int iterations)
	{
		float angle = 155f;
		for (int i = 0; i < iterations; i++)
		{
			PlayScene.instance.GetBoss().body.gameObject.rigidbody.AddTorque(Vector3.forward * 1000f);
			Quaternion rotation = Quaternion.AngleAxis(angle * (float)i, Vector3.forward);
			PlayScene.instance.GetBoss().body.gameObject.rigidbody.AddForce(rotation * (Vector3.up * 2000f), ForceMode.Acceleration);
			yield return new WaitForSeconds(0.4f);
		}
	}
}
