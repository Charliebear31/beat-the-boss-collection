using UnityEngine;

public class StageSecretScript : StageScript
{
	public GameObject[] highlights;

	public GameObject leftBall;

	public GameObject rightBall;

	protected Vector3[] highlightStartPOS;

	protected Vector3[] highlightEndPOS;

	protected Vector3 leftBallStartPOS;

	protected Vector3 rightBallStartPOS;

	protected int centerHighlightIndex = 3;

	protected override void Awake()
	{
		base.Awake();
		highlightStartPOS = new Vector3[highlights.Length];
		highlightEndPOS = new Vector3[highlights.Length];
		float num = HUD.instance.hudCamera.orthographicSize * HUD.instance.hudCamera.aspect;
		for (int i = 0; i < highlights.Length; i++)
		{
			ref Vector3 reference = ref highlightStartPOS[i];
			reference = highlights[i].transform.localPosition;
			if (highlightStartPOS[i].x < 0f)
			{
				highlightStartPOS[i].x = 0f - num - 0.5f;
			}
			else
			{
				highlightStartPOS[i].x = num + 0.5f;
			}
			ref Vector3 reference2 = ref highlightEndPOS[i];
			reference2 = highlights[i].transform.localPosition;
			highlightEndPOS[i].x = 0f - highlightStartPOS[i].x;
		}
		leftBallStartPOS = leftBall.transform.localPosition;
		rightBallStartPOS = rightBall.transform.localPosition;
	}

	protected override void Start()
	{
		base.Start();
		InvokeRepeating("MoveAllSmallHighlights", 1f, 3f);
		InvokeRepeating("MoveCenterHighlight", 1f, 4f);
	}

	protected override void Update()
	{
		base.Update();
		leftBall.transform.localPosition = leftBallStartPOS + Vector3.up * Mathf.Sin(Time.time) * 0.5f;
		rightBall.transform.localPosition = rightBallStartPOS + Vector3.up * Mathf.Cos(Time.time) * 0.5f;
	}

	protected void MoveAllSmallHighlights()
	{
		for (int i = 0; i < highlights.Length; i++)
		{
			if (i != centerHighlightIndex)
			{
				MoveHightlight(highlights[i], highlightStartPOS[i], highlightEndPOS[i], 2f);
			}
		}
	}

	protected void MoveCenterHighlight()
	{
		MoveHightlight(highlights[centerHighlightIndex], highlightStartPOS[centerHighlightIndex], highlightEndPOS[centerHighlightIndex], 3f);
	}

	protected void MoveHightlight(GameObject highLight, Vector3 startPOS, Vector3 endPOS, float moveTime)
	{
		highLight.transform.localPosition = startPOS;
		GHTool.MoveTo(highLight, endPOS, moveTime);
	}
}
