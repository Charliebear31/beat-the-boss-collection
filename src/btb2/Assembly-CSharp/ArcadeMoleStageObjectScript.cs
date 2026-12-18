using System.Collections;
using UnityEngine;

public class ArcadeMoleStageObjectScript : StageObjectScript
{
	public GameObject mole;

	public GameObject hammer;

	public float initialDelay;

	protected float delayTime = 5f;

	protected float holdTime = 2f;

	protected float speed = 2f;

	protected float timer;

	protected float max_Y = 0.17f;

	protected float min_Y = -0.2f;

	protected float speedIncrease = 0.2f;

	protected float maxSpeedIncrease = 3f;

	protected float direction = 1f;

	protected bool canMove;

	protected bool readyToDestroy;

	protected Vector3 orgPos;

	protected int reps;

	protected override void Start()
	{
		base.Start();
		base.transform.parent = PlayScene.instance.GetCurrentStage().transform;
		base.transform.position -= new Vector3(0f, 0.2f, 0f);
		GHTool.MoveBy(base.gameObject, new Vector3(0f, 0.2f, 0f), 0.5f);
		orgPos = mole.transform.localPosition;
		mole.transform.localPosition = new Vector3(0f, min_Y, 0f);
		timer = initialDelay;
	}

	protected override void Update()
	{
		base.Update();
		if (timer > 0f)
		{
			timer -= Time.deltaTime;
		}
		if (timer <= 0f && !canMove)
		{
			canMove = true;
			StartCoroutine(moveMole());
			if (direction == 1f)
			{
				base.gameObject.GetComponent<StageObjectScript>().canClick = true;
				base.gameObject.collider.enabled = true;
			}
		}
		if (mole.transform.localPosition.y >= max_Y && canMove && direction == 1f)
		{
			float num = 1f + (float)reps * speedIncrease;
			if (num > maxSpeedIncrease)
			{
				num = maxSpeedIncrease;
			}
			timer = holdTime * Random.Range(0.7f, 1.2f) / num;
			canMove = false;
			direction *= -1f;
		}
		if (mole.transform.localPosition.y <= min_Y && canMove && direction == -1f && !readyToDestroy)
		{
			float num2 = 1f + (float)reps * speedIncrease;
			if (num2 > maxSpeedIncrease)
			{
				num2 = maxSpeedIncrease;
			}
			timer = delayTime * Random.Range(0.7f, 1.2f) / num2;
			canMove = false;
			direction *= -1f;
			reps++;
			base.gameObject.GetComponent<StageObjectScript>().canClick = false;
			base.gameObject.collider.enabled = false;
		}
	}

	protected override void ClickAction(Vector3 iBeganPos, Vector3 iCurrentPos)
	{
		base.ClickAction(iBeganPos, iCurrentPos);
		if (hammer != null)
		{
			Object.Instantiate(hammer, base.transform.position + new Vector3(0f, 0f, -0.01f), Quaternion.identity);
		}
		base.gameObject.GetComponent<StageObjectScript>().canClick = false;
	}

	public virtual void setHit()
	{
		GHTool.StopAnimation(mole);
		canMove = true;
		mole.transform.localPosition = new Vector3(0f, min_Y, 0f);
	}

	public virtual void prepareToDestroy()
	{
		GHTool.StopAnimation(mole);
		readyToDestroy = true;
		direction = -1f;
		StartCoroutine(moveMole());
	}

	public virtual void endGame()
	{
		StartCoroutine(destroyMole());
	}

	private IEnumerator destroyMole()
	{
		GHTool.MoveBy(mole, new Vector3(0f, -0.2f, 0f), 0.5f);
		yield return new WaitForSeconds(1f);
		GHTool.MoveBy(base.gameObject, new Vector3(0f, -0.2f, 0f), 0.5f);
		yield return new WaitForSeconds(1f);
		Object.Destroy(base.gameObject);
	}

	private IEnumerator moveMole()
	{
		if (direction == 1f)
		{
			GHTool.MoveTo(mole, orgPos + new Vector3(0f, max_Y, 0f), 0.5f, 0f, EZAnimation.EASING_TYPE.Spring, null, null);
		}
		else
		{
			GHTool.MoveTo(mole, orgPos + new Vector3(0f, min_Y, 0f), 0.5f, 0f, EZAnimation.EASING_TYPE.Spring, null, null);
		}
		yield return null;
	}
}
