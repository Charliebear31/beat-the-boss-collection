using UnityEngine;

public class PlaygroundPylonScript : StageObjectScript
{
	public GameObject truckScriptGO;

	public float pylonMoveDuration;

	public AudioClip shakeSound;

	public AudioClip flyAwaySound;

	protected PlaygroundTruckScript truckScript;

	protected override void Awake()
	{
		base.Awake();
		if (truckScriptGO == null)
		{
			Debug.LogError("Drag in PlaygroundTruckScript GO. It is null!");
		}
		else
		{
			truckScript = truckScriptGO.GetComponent<PlaygroundTruckScript>();
		}
	}

	protected override void ClickAction(Vector3 iBeganPos, Vector3 iCurrentPos)
	{
		Vector3 iMagnitude = new Vector3(10f, 10f, 10f);
		float iOscillation = 4f;
		float iDuration = 0.7f;
		float iDelay = 0f;
		GHTool.Shake(base.gameObject, iMagnitude, iOscillation, iDuration, iDelay);
		GHTool.PlaySound(shakeSound, base.gameObject.transform.position);
	}

	protected override void SwipeAction(Vector2 iSwipeNormalizedDirection, float iSwipeForce)
	{
		float num = -0.7f;
		float num2 = 0.7f;
		float num3 = 0f;
		if (!(num < iSwipeNormalizedDirection.x) || !(iSwipeNormalizedDirection.x < num2) || !(iSwipeNormalizedDirection.y > num3))
		{
			return;
		}
		truckScript.StartMovingTruck();
		MonoBehaviour.print(string.Concat("swipe normalize dir: ", iSwipeNormalizedDirection, "   force:", iSwipeForce));
		GHTool.MoveBy(base.gameObject, new Vector3(0f, 2f, 0f), pylonMoveDuration);
		GHTool.PlaySound(flyAwaySound, base.gameObject.transform.position);
		if (GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective8).objectiveState == ObjectiveState.Showing)
		{
			if (GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective11).objectiveState == ObjectiveState.Locked)
			{
				GameModel.instance.UnlockObjective(ObjectiveID.Objective11);
			}
			GameModel.instance.CompleteObjective(ObjectiveID.Objective8);
		}
	}
}
