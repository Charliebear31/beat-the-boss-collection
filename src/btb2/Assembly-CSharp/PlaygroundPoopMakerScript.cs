using System.Collections;
using UnityEngine;

public class PlaygroundPoopMakerScript : StageObjectScript
{
	public GameObject poop;

	public GameObject face;

	public Transform poopMuzzle;

	public AudioClip poopSound;

	public Transform positionLeft;

	public Transform positionRight;

	protected bool canPoop = true;

	public AudioClip ouchSound;

	protected bool isAtLeft;

	protected override void ClickAction(Vector3 iBeganPos, Vector3 iCurrentPos)
	{
		base.ClickAction(iBeganPos, iCurrentPos);
		if (canPoop && poop != null && poopMuzzle != null)
		{
			StartCoroutine(doExpression());
			Object.Instantiate(poop, new Vector3(poopMuzzle.position.x, poopMuzzle.position.y, -0.6f), Quaternion.identity);
			canPoop = false;
			if (poopSound != null)
			{
				GHTool.PlaySound(poopSound, base.transform.position);
			}
			StartCoroutine(doCooldown());
		}
	}

	private IEnumerator doCooldown()
	{
		yield return new WaitForSeconds(0.5f);
		canPoop = true;
	}

	private IEnumerator doExpression()
	{
		if (face != null && face.GetComponent<tk2dSprite>() != null)
		{
			face.GetComponent<tk2dSprite>().color = new Color(1f, 1f, 1f, 1f);
			yield return new WaitForSeconds(0.5f);
			face.GetComponent<tk2dSprite>().color = new Color(0f, 0f, 0f, 0f);
		}
		yield return null;
	}

	public void DoFlyAction(float flytime)
	{
		if (isAtLeft && positionRight != null)
		{
			base.transform.localScale = new Vector3(-1f, 1f, 1f);
			GHTool.MoveTo(base.gameObject, positionRight.localPosition, flytime);
			isAtLeft = false;
		}
		else if (positionLeft != null)
		{
			base.transform.localScale = new Vector3(1f, 1f, 1f);
			GHTool.MoveTo(base.gameObject, positionLeft.localPosition, flytime);
			isAtLeft = true;
		}
	}

	public void DoAttackedAction()
	{
		GHTool.PlaySound(ouchSound, base.transform.position);
		StartCoroutine(doExpression());
		GHTool.MoveBy(base.gameObject, Vector3.up, 0.5f);
		StartCoroutine(attackedActionHelper(0.5f));
		if (GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective67).objectiveState == ObjectiveState.Showing)
		{
			GameModel.instance.CompleteObjective(ObjectiveID.Objective67);
		}
	}

	private IEnumerator attackedActionHelper(float time)
	{
		for (int i = 0; i < 5; i++)
		{
			if (i < 4)
			{
				for (int j = 0; j < 3; j++)
				{
					GameObject thePoop = Object.Instantiate(poop, new Vector3(poopMuzzle.position.x + 0.4f * (Random.value - 0.5f), poopMuzzle.position.y - 0.1f, -0.6f), Quaternion.identity) as GameObject;
					thePoop.rigidbody.AddForce(Vector3.right * (250f * (Random.value - 0.5f)), ForceMode.Acceleration);
					thePoop.GetComponent<PlaygroundPoopScript>().playLaughSound = false;
				}
			}
			yield return new WaitForSeconds(time / 5f);
		}
		if (isAtLeft)
		{
			base.transform.localPosition = positionLeft.localPosition;
		}
		else
		{
			base.transform.localPosition = positionRight.localPosition;
		}
	}
}
