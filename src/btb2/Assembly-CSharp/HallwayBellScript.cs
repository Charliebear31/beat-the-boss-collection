using System.Collections;
using UnityEngine;

public class HallwayBellScript : StageObjectScript
{
	public AudioClip bellSound;

	protected bool alreadyFound;

	public GameObject dragToObject { get; set; }

	protected override void Start()
	{
		base.Start();
		alreadyFound = false;
		if (GameModel.instance.GetStageSavedVar(StageID.Hallway, StageSavedVar.PlaygroundSeasawPartCollect) == 1)
		{
			alreadyFound = true;
			theTransform.position = new Vector3(-2.861f, 0.7488f, 1f);
			GetComponent<tk2dSprite>().scale = new Vector3(0.75f, 0.75f, 0.75f);
			canClick = true;
			canApplyStageObject = false;
			MonoBehaviour.print("Already Got the Bell");
		}
	}

	protected override void ClickAction(Vector3 iBeganPos, Vector3 iCurrentPos)
	{
		if (alreadyFound)
		{
			ApplyStageObjectAction(null);
		}
	}

	protected override void ApplyStageObjectAction(GameObject iTouchedStageObject)
	{
		if (dragToObject == null)
		{
			dragToObject = GameObject.Find("StageHighschoolBell");
		}
		if (iTouchedStageObject == dragToObject || alreadyFound)
		{
			theTransform.position += new Vector3(0f, 30f, 30f);
			Transform transform = dragToObject.transform.FindChild("StageHighschoolBellTop");
			GameObject gameObject = dragToObject.transform.FindChild("StageHighschoolBellHit").gameObject;
			gameObject.GetComponent<AutoShakeScript>().shakeFlag = true;
			transform.localPosition = new Vector3(transform.localPosition.x, transform.localPosition.y, -0.01f);
			GetComponent<AudioRepeatScript>().StartLoop();
			StartCoroutine(WaitAndUnlock());
			if (GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective22).objectiveState == ObjectiveState.Showing)
			{
				GameModel.instance.CompleteObjective(ObjectiveID.Objective22);
			}
			if (!alreadyFound)
			{
				GameModel.instance.SetStageSavedVar(StageID.Hallway, StageSavedVar.PlaygroundSeasawPartCollect, 1);
			}
		}
	}

	protected IEnumerator WaitAndUnlock()
	{
		yield return new WaitForSeconds(3.4f);
		GetComponent<AudioRepeatScript>().StopLoop();
		for (int i = 0; i < HallwayLockerScript.lockers.Count; i++)
		{
			HallwayLockerScript locker = (HallwayLockerScript)HallwayLockerScript.lockers[i];
			if (!locker.nerdLocker)
			{
				locker.Unlock();
			}
		}
		GameObject top = dragToObject.transform.FindChild("StageHighschoolBellTop").gameObject;
		top.GetComponent<AutoShakeScript>().shakeFlag = false;
		top.transform.localPosition = new Vector3(0f, 0.1559176f, -0.01f);
		top.GetComponentInChildren<ParticleEmitter>().emit = false;
		GameObject knock = dragToObject.transform.FindChild("StageHighschoolBellHit").gameObject;
		knock.GetComponent<AutoShakeScript>().stopShake();
		Object.Destroy(base.gameObject);
	}
}
