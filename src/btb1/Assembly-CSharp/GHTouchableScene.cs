using UnityEngine;

public abstract class GHTouchableScene : MonoBehaviour
{
	public bool IsSceneTouchable = true;

	public int maxFingers = 3;

	public bool ENABLE_MOUSE;

	public float HOLD_DISTANCE = 20f;

	public float HOLD_TIME_FIRST = 1f;

	public float HOLD_TIME = 0.5f;

	private float[] holdTimer;

	protected bool[] isHolding;

	protected Vector3[] touchBeganPositions;

	protected Vector3[] previousTouchPositions;

	private float prevPositionTimer;

	private float PREVIOUS_POSITION_DELTA = 0.2f;

	protected virtual void Start()
	{
		touchBeganPositions = new Vector3[maxFingers + 1];
		previousTouchPositions = new Vector3[maxFingers + 1];
		holdTimer = new float[maxFingers + 1];
		isHolding = new bool[maxFingers + 1];
		for (int i = 0; i < maxFingers + 1; i++)
		{
			holdTimer[i] = 0f;
			isHolding[i] = false;
		}
		if (Application.isEditor)
		{
			ENABLE_MOUSE = true;
		}
	}

	protected virtual void Update()
	{
		touchesUpdate();
		if (prevPositionTimer >= 0f)
		{
			prevPositionTimer -= Time.deltaTime;
		}
		for (int i = 0; i < maxFingers + 1; i++)
		{
			if (holdTimer[i] >= 0f)
			{
				holdTimer[i] -= Time.deltaTime;
			}
		}
	}

	protected virtual void FixedUpdate()
	{
	}

	protected virtual void touchBegan(int touchIndex, Vector3 touchPosition)
	{
	}

	protected virtual void touchMoved(int touchIndex, Vector3 touchPosition)
	{
	}

	protected virtual void touchEnded(int touchIndex, Vector3 touchPosition)
	{
	}

	protected virtual void touchStationary(int touchIndex, Vector3 touchPosition)
	{
	}

	private void touchesUpdate()
	{
		bool flag = false;
		if (prevPositionTimer <= 0f)
		{
			flag = true;
			prevPositionTimer = PREVIOUS_POSITION_DELTA;
		}
		int touchCount = Input.touchCount;
		if (touchCount > maxFingers)
		{
			touchCount = maxFingers;
		}
		for (int i = 0; i < touchCount; i++)
		{
			ENABLE_MOUSE = false;
			Touch touch = Input.GetTouch(i);
			int num = i;
			Vector3 vector = touch.position;
			if (touch.phase == TouchPhase.Began)
			{
				touchBeganPositions[num] = vector;
				touchBegan(num, vector);
				previousTouchPositions[num] = vector;
				holdTimer[num] = HOLD_TIME_FIRST;
				isHolding[num] = false;
			}
			else if (touch.phase == TouchPhase.Moved || touch.phase == TouchPhase.Stationary)
			{
				if (flag)
				{
					float num2 = Vector3.Distance(previousTouchPositions[num], vector);
					if (isHolding[num])
					{
						if (num2 / PREVIOUS_POSITION_DELTA > HOLD_DISTANCE)
						{
							isHolding[num] = false;
							holdTimer[num] = HOLD_TIME;
						}
					}
					else if (num2 / PREVIOUS_POSITION_DELTA <= HOLD_DISTANCE && holdTimer[num] < 0f)
					{
						isHolding[num] = true;
					}
					previousTouchPositions[num] = vector;
				}
				if (isHolding[num])
				{
					touchStationary(num, vector);
				}
				else
				{
					touchMoved(num, vector);
				}
			}
			else if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
			{
				touchEnded(num, vector);
			}
		}
		if (!ENABLE_MOUSE)
		{
			return;
		}
		int num3 = maxFingers;
		Vector3 mousePosition = Input.mousePosition;
		if (Input.GetMouseButtonDown(0))
		{
			touchBeganPositions[num3] = mousePosition;
			touchBegan(num3, mousePosition);
			previousTouchPositions[num3] = mousePosition;
			holdTimer[num3] = HOLD_TIME_FIRST;
			isHolding[num3] = false;
		}
		else if (Input.GetMouseButton(0))
		{
			if (flag)
			{
				float num4 = Vector3.Distance(previousTouchPositions[num3], mousePosition);
				if (isHolding[num3])
				{
					if (num4 / PREVIOUS_POSITION_DELTA > HOLD_DISTANCE)
					{
						isHolding[num3] = false;
						holdTimer[num3] = HOLD_TIME;
					}
				}
				else if (num4 / PREVIOUS_POSITION_DELTA <= HOLD_DISTANCE && holdTimer[num3] < 0f)
				{
					isHolding[num3] = true;
				}
				previousTouchPositions[num3] = mousePosition;
			}
			if (isHolding[num3])
			{
				touchStationary(num3, mousePosition);
			}
			else
			{
				touchMoved(num3, mousePosition);
			}
		}
		else if (Input.GetMouseButtonUp(0))
		{
			touchEnded(num3, mousePosition);
		}
	}
}
