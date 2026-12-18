using UnityEngine;

public class PlaygroundStageScript : StageScript
{
	public GameObject skyBG1;

	public GameObject skyBG2;

	private Vector3 STAGE_POS = new Vector3(0f, -0.297f, 0f);

	private Vector3 SKY_BG1_SCALE = new Vector3(1f, 1.3f, 1f);

	private Vector3 SKY_BG2_SCALE = new Vector3(1f, 1.3f, 1f);

	protected override void Awake()
	{
		base.Awake();
	}

	protected override void Start()
	{
		base.Start();
		if (GameModel.screenRatio == ScreenRatio.iPad)
		{
			base.gameObject.transform.localPosition = STAGE_POS;
			skyBG1.transform.localScale = SKY_BG1_SCALE;
			skyBG2.transform.localScale = SKY_BG2_SCALE;
		}
	}

	protected override void Update()
	{
		base.Update();
	}
}
