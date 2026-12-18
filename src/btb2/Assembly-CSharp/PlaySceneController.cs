using UnityEngine;

public class PlaySceneController : MonoBehaviour
{
	public static int maxFingers = 6;

	public bool ENABLE_MOUSE;

	private static bool touchEnabled = true;

	protected Vector3[] touchBeganPositions;

	protected Vector3[] previousTouchPositions;

	private float prevPositionTimer;

	private float PREVIOUS_POSITION_DELTA = 0.2f;

	private static bool useGravity = true;

	private static float GRAVITY_FORCE = 9.8f;

	private void Start()
	{
		touchBeganPositions = new Vector3[maxFingers + 1];
		previousTouchPositions = new Vector3[maxFingers + 1];
		if (Application.isEditor)
		{
			ENABLE_MOUSE = true;
		}
	}

	private void Update()
	{
		TouchesUpdate();
		if (prevPositionTimer >= 0f)
		{
			prevPositionTimer -= Time.deltaTime;
		}
		if (useGravity)
		{
			float num = -1f * Input.acceleration.x;
			float num2 = Input.acceleration.y;
			if (num > 0f)
			{
				num2 *= -1f;
			}
			Physics.gravity = new Vector3((0f - num2) * GRAVITY_FORCE / 8f, 0f - GRAVITY_FORCE, 0f);
		}
	}

	protected void TouchesUpdate()
	{
		bool flag = false;
		if (prevPositionTimer <= 0f)
		{
			flag = true;
			prevPositionTimer = PREVIOUS_POSITION_DELTA;
		}
		int num = Input.touchCount;
		if (num > maxFingers)
		{
			num = maxFingers;
		}
		if (!touchEnabled)
		{
			num = 0;
		}
		for (int i = 0; i < num; i++)
		{
			ENABLE_MOUSE = false;
			Touch touch = Input.GetTouch(i);
			int fingerId = touch.fingerId;
			fingerId %= maxFingers;
			Vector3 vector = touch.position;
			if (touch.phase == TouchPhase.Began)
			{
				touchBeganPositions[fingerId] = vector;
				TouchBegan(fingerId, vector);
				previousTouchPositions[fingerId] = vector;
			}
			else if (touch.phase == TouchPhase.Moved || touch.phase == TouchPhase.Stationary)
			{
				if (flag && fingerId < previousTouchPositions.Length)
				{
					previousTouchPositions[fingerId] = vector;
				}
				TouchMoved(fingerId, vector);
			}
			else if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
			{
				TouchEnded(fingerId, vector);
			}
		}
		if (!ENABLE_MOUSE || !touchEnabled)
		{
			return;
		}
		int num2 = maxFingers;
		Vector3 mousePosition = Input.mousePosition;
		if (Input.GetMouseButtonDown(0))
		{
			touchBeganPositions[num2] = mousePosition;
			TouchBegan(num2, mousePosition);
			previousTouchPositions[num2] = mousePosition;
		}
		else if (Input.GetMouseButton(0))
		{
			if (flag)
			{
				previousTouchPositions[num2] = mousePosition;
			}
			TouchMoved(num2, mousePosition);
		}
		else if (Input.GetMouseButtonUp(0))
		{
			TouchEnded(num2, mousePosition);
		}
	}

	protected void TouchBegan(int iTouchIndex, Vector3 iTouchPosition)
	{
		PlayScene.instance.TouchBegan(iTouchIndex, iTouchPosition);
	}

	protected void TouchMoved(int iTouchIndex, Vector3 iTouchPosition)
	{
		if (iTouchIndex < touchBeganPositions.Length)
		{
			PlayScene.instance.TouchMoved(iTouchIndex, touchBeganPositions[iTouchIndex], iTouchPosition);
		}
	}

	protected void TouchEnded(int iTouchIndex, Vector3 iTouchPosition)
	{
		if (iTouchIndex < touchBeganPositions.Length)
		{
			PlayScene.instance.TouchEnded(iTouchIndex, touchBeganPositions[iTouchIndex], iTouchPosition);
		}
	}

	public static void SetTouchEnabled(bool iEnable)
	{
		touchEnabled = iEnable;
		MonoBehaviour.print("GH: Set touch enabled:" + iEnable);
	}

	public static void SetGravity(float gravity)
	{
		if (gravity == 0f)
		{
			useGravity = false;
			GRAVITY_FORCE = gravity;
			Physics.gravity = Vector3.zero;
		}
		else
		{
			useGravity = true;
			GRAVITY_FORCE = gravity;
		}
	}
}
