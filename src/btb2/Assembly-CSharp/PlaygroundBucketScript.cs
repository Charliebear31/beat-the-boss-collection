using UnityEngine;

public class PlaygroundBucketScript : StageObjectScript
{
	private const int NUM_BUCKET_POSITIONS = 4;

	public GameObject sandPrefab;

	private Vector3[] bucketPositions = new Vector3[4];

	private GameObject[] allSandGO = new GameObject[4];

	private int currentPositionIndex;

	private Vector3 SMALLER_SCALE = new Vector3(0.5f, 0.5f, 1f);

	private Vector3 SMALLER_POS = new Vector3(-0.12f, -0.37f, 0f);

	private bool isInFarEnd = true;

	public AudioClip bucketSound;

	protected override void Start()
	{
		base.Start();
		if (theTransform == null)
		{
			theTransform = base.transform;
		}
		ref Vector3 reference = ref bucketPositions[0];
		reference = new Vector3(-0.67f, -0.8f, 0f);
		ref Vector3 reference2 = ref bucketPositions[1];
		reference2 = new Vector3(0.2f, -0.73f, 0f);
		ref Vector3 reference3 = ref bucketPositions[2];
		reference3 = new Vector3(-0.3f, -0.73f, 0f);
		ref Vector3 reference4 = ref bucketPositions[3];
		reference4 = new Vector3(0.57f, -0.8f, 0f);
		PlaceBucketInFarEnd();
	}

	protected override void Update()
	{
		base.Update();
		if (GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective2).objectiveState != ObjectiveState.Showing)
		{
			return;
		}
		bool flag = false;
		for (int i = 0; i < 4; i++)
		{
			if (allSandGO[i] == null || !allSandGO[i].GetComponent<PlaygroundSandScript>().beenHit)
			{
				return;
			}
			if (allSandGO[i].GetComponent<PlaygroundSandScript>().beenHitWithSwing)
			{
				flag = true;
			}
		}
		if (flag)
		{
			GameModel.instance.CompleteObjective(ObjectiveID.Objective2);
		}
	}

	private void PlaceBucketInFarEnd()
	{
		isInFarEnd = true;
		theTransform.localPosition = SMALLER_POS;
		theTransform.localScale = SMALLER_SCALE;
	}

	protected override void ClickAction(Vector3 iBeganPos, Vector3 iCurrentPos)
	{
		if (allSandGO[currentPositionIndex] == null && !isInFarEnd)
		{
			GameObject gameObject = Object.Instantiate(sandPrefab) as GameObject;
			gameObject.transform.parent = theTransform.parent;
			Vector3 localPosition = theTransform.localPosition;
			localPosition.z += 0.1f;
			gameObject.transform.localPosition = localPosition;
			allSandGO[currentPositionIndex] = gameObject;
		}
		else
		{
			MonoBehaviour.print("Already has sand, don't create more");
		}
		if (CanCreateMorePiles())
		{
			bool flag = false;
			while (!flag)
			{
				int num = Random.Range(0, bucketPositions.Length);
				if (num != currentPositionIndex && allSandGO[num] == null)
				{
					currentPositionIndex = num;
					theTransform.localScale = new Vector3(1f, 1f, 1f);
					flag = true;
					isInFarEnd = false;
				}
			}
			theTransform.localPosition = bucketPositions[currentPositionIndex];
			GHTool.PlaySound(bucketSound, theTransform.position);
		}
		else
		{
			PlaceBucketInFarEnd();
			if (GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective1).objectiveState == ObjectiveState.Showing)
			{
				GameModel.instance.CompleteObjective(ObjectiveID.Objective1);
			}
		}
	}

	private bool CanCreateMorePiles()
	{
		for (int i = 0; i < 4; i++)
		{
			if (allSandGO[i] == null)
			{
				return true;
			}
		}
		return false;
	}
}
