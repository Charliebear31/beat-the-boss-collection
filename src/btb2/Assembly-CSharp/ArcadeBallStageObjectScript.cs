using System.Collections;
using UnityEngine;

public class ArcadeBallStageObjectScript : StageObjectScript
{
	public GameObject ball;

	public int maxMult = 10;

	public float destroyTime = 10f;

	public AudioClip scoreSound;

	public GameObject createPS;

	public GameObject destroyPS;

	protected bool scored;

	protected bool hitTop;

	protected int currMult = 1;

	protected override void Start()
	{
		base.Start();
		if (createPS != null)
		{
			PlayScene.instance.InstantiateManagedGO(createPS, base.transform.position, Quaternion.identity);
		}
		StartCoroutine("destroyTimed");
	}

	protected override void SwipeAction(Vector2 iSwipeNormalizedDirection, float iSwipeForce)
	{
		scored = false;
		if (iSwipeForce < 0.5f)
		{
			iSwipeForce *= 10f;
		}
		if (iSwipeForce > 1f)
		{
			iSwipeForce = 1f;
		}
		base.SwipeAction(iSwipeNormalizedDirection, iSwipeForce);
		if (ball != null)
		{
			ball.rigidbody.AddForce(iSwipeNormalizedDirection * iSwipeForce * 7f, ForceMode.VelocityChange);
		}
		StopCoroutine("destroyTimed");
		StartCoroutine("destroyTimed");
	}

	protected virtual void OnTriggerEnter(Collider iCollider)
	{
		if (iCollider.name.Contains("HoopBottom") && hitTop)
		{
			hitTop = false;
			if (PlayScene.instance.GetCurrentStage().gameObject.GetComponent<ArcadeStageScript>() != null)
			{
				PlayScene.instance.GetCurrentStage().gameObject.GetComponent<ArcadeStageScript>().arcadeUpdateScore(currMult);
			}
			if (scoreSound != null)
			{
				GHTool.PlaySound(scoreSound, base.transform.position);
			}
			if (currMult < maxMult)
			{
				currMult++;
			}
			scored = true;
			GameModel.instance.AddCoins(currMult / 2, IncomeType.None);
			if (GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective37).objectiveState == ObjectiveState.Showing && currMult > 3)
			{
				GameModel.instance.CompleteObjective(ObjectiveID.Objective37);
			}
		}
		else if (iCollider.name.Contains("HoopTop"))
		{
			hitTop = true;
		}
		else if (iCollider.name.Contains("BottomWall"))
		{
			hitTop = false;
			if (!scored)
			{
				currMult = 1;
			}
		}
	}

	private IEnumerator destroyTimed()
	{
		if (!(destroyTime <= 0f))
		{
			yield return new WaitForSeconds(destroyTime);
			if (destroyPS != null)
			{
				PlayScene.instance.InstantiateManagedGO(destroyPS, base.transform.position, Quaternion.identity);
			}
			Object.Destroy(base.transform.parent.gameObject);
		}
	}
}
