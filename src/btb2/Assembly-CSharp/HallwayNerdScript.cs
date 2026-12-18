using System.Collections;
using UnityEngine;

public class HallwayNerdScript : StageObjectScript
{
	public AudioClip[] soundNerdThanks = new AudioClip[3];

	public static int savedNerds;

	public HallwayLockerScript parentLocker { get; set; }

	protected override void Start()
	{
		base.Start();
		canClick = true;
		savedNerds = GameModel.instance.GetStageSavedVar(StageID.Hallway, StageSavedVar.PlaygroundTestPylonFlicked);
	}

	protected override void ClickAction(Vector3 iBeganPos, Vector3 iCurrentPos)
	{
		if (parentLocker.state != HallwayLockerScript.LockerState.LOCKER_CLOSED)
		{
			GHTool.PlaySound(soundNerdThanks[Random.Range(0, soundNerdThanks.Length)], theTransform.position);
			parentLocker.nerd = null;
			parentLocker.nerdLocker = false;
			GHTool.FadeTo(base.gameObject, 0f, 0.25f);
			StartCoroutine(DestroyAfterFade());
			savedNerds++;
			MonoBehaviour.print("Nerd Saved: " + savedNerds);
			GameModel.instance.SetStageSavedVar(StageID.Hallway, StageSavedVar.PlaygroundTestPylonFlicked, savedNerds);
			if (GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective24).objectiveState == ObjectiveState.Showing)
			{
				GameModel.instance.CompleteObjective(ObjectiveID.Objective24);
			}
		}
	}

	protected IEnumerator DestroyAfterFade()
	{
		yield return new WaitForSeconds(0.3f);
		Object.Destroy(base.gameObject);
	}
}
