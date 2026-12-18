using UnityEngine;

public class HauntedHouseStageScript : StageScript
{
	public GameObject standingCoffin;

	public GameObject horizontalCoffin;

	public GameObject skyBG;

	public GameObject treesBG;

	private Vector3 STAGE_POS = new Vector3(0f, -0.297f, 0f);

	private Vector3 SKY_BG_POS = new Vector3(-0.0017f, 0.754f, 0f);

	private Vector3 TREES_BG_POS = new Vector3(-0.415f, 0.385f, -0.1f);

	private Vector3 STANDING_COFFIN_POS = new Vector3(1.221f, -0.499f, 0.3319903f);

	private Vector3 HORIZONTAL_COFFIN_POS = new Vector3(0.941f, -0.705f, 0.994f);

	protected override void Awake()
	{
		base.Awake();
	}

	protected override void Start()
	{
		base.Start();
		if (bottomWall == null)
		{
			Debug.LogError("Bottom Wall Reference missing!");
		}
		if (GameModel.screenRatio == ScreenRatio.iPhoneNarrow)
		{
			if (standingCoffin != null)
			{
				standingCoffin.transform.localPosition = STANDING_COFFIN_POS;
			}
			if (horizontalCoffin != null)
			{
				horizontalCoffin.transform.localPosition = HORIZONTAL_COFFIN_POS;
			}
		}
		else if (GameModel.screenRatio == ScreenRatio.iPad)
		{
			base.gameObject.transform.localPosition = STAGE_POS;
			skyBG.transform.localPosition = SKY_BG_POS;
			treesBG.transform.localPosition = TREES_BG_POS;
			CameraFollowScript component = base.gameObject.GetComponent<CameraFollowScript>();
			if (component != null)
			{
				component.minY *= 1.333f;
				component.maxY = 1.333f;
			}
		}
	}

	protected override void Update()
	{
		base.Update();
	}
}
