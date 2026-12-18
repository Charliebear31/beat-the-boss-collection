using System.Collections;
using UnityEngine;

public class StageObjectScript : MonoBehaviour
{
	protected const float MAX_SWIPE_TIME = 0.3f;

	protected const float MAX_SWIPE_DISTANCE = 0.005f;

	protected const float SWIPE_NORMALIZE_FACTOR = 40f;

	protected Transform theTransform;

	public bool canClick = true;

	private bool isClicking;

	public bool canSwipe;

	protected float swipeTimer;

	public bool canApplyStageObject;

	public bool canHaveRemains;

	protected virtual void Awake()
	{
		theTransform = base.transform;
	}

	protected virtual void Start()
	{
	}

	protected virtual void Update()
	{
		if (canSwipe && swipeTimer >= 0f)
		{
			swipeTimer -= Time.deltaTime;
		}
	}

	public virtual void TouchAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iCurrentPos, TouchType iTouchType)
	{
		if (canClick)
		{
			switch (iTouchType)
			{
			case TouchType.OnBegan:
				isClicking = true;
				StopCoroutine("EndClickingSoon");
				StartCoroutine("EndClickingSoon");
				break;
			case TouchType.OnEnded:
				if (isClicking && (iCurrentPos - iBeganPos).sqrMagnitude < 0.005f)
				{
					isClicking = false;
					ClickAction(iBeganPos, iCurrentPos);
				}
				break;
			}
		}
		if (canSwipe)
		{
			switch (iTouchType)
			{
			case TouchType.OnBegan:
				swipeTimer = 0.3f;
				break;
			case TouchType.OnEnded:
				if (swipeTimer > 0f)
				{
					float sqrMagnitude = (iCurrentPos - iBeganPos).sqrMagnitude;
					float num = sqrMagnitude / Mathf.Pow(0.3f - swipeTimer, 2f);
					num /= 40f;
					if (num > 1f)
					{
						num = 1f;
					}
					Vector2 iSwipeNormalizedDirection = (iCurrentPos - iBeganPos).normalized;
					SwipeAction(iSwipeNormalizedDirection, num);
				}
				break;
			}
		}
		if (canApplyStageObject)
		{
			switch (iTouchType)
			{
			case TouchType.OnBegan:
				MonoBehaviour.print("stage obj:" + base.gameObject.name);
				PlayScene.instance.StartDraggingDots(theTransform.position, iIsDotsDraggingFromCoins: false);
				break;
			case TouchType.OnEnded:
				ApplyStageObjectAction(iTouchedGO);
				break;
			}
		}
	}

	private IEnumerator EndClickingSoon()
	{
		yield return new WaitForSeconds(0.2f);
		isClicking = false;
	}

	protected virtual void ClickAction(Vector3 iBeganPos, Vector3 iCurrentPos)
	{
	}

	protected virtual void SwipeAction(Vector2 iSwipeNormalizedDirection, float iSwipeForce)
	{
	}

	protected virtual void ApplyStageObjectAction(GameObject iTouchedStageObject)
	{
	}
}
