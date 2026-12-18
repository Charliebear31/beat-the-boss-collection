using System.Collections;
using UnityEngine;

public class ArcadeStageScript : StageScript
{
	public GameObject scoreboard;

	public int maxScore = 999999;

	private int ObjectiveScore = 200;

	public GameObject basketball;

	public float basketballDelaySpawn = 60f;

	protected bool allowMachine = true;

	protected GameObject ballGO;

	private Vector3 STAGE_POS = new Vector3(0f, -0.333f, 0f);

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
			CameraFollowScript component = base.gameObject.GetComponent<CameraFollowScript>();
			if (component != null)
			{
				component.minY *= 1.333f;
				component.maxY = 1.333f;
			}
		}
		arcadeUpdateScore(0);
		StartCoroutine(runBasketball());
	}

	public void arcadeUpdateScore(int num)
	{
		int stageSavedVar = GameModel.instance.GetStageSavedVar(StageID.Arcade, StageSavedVar.PlaygroundSeasawPartCollect);
		if (stageSavedVar < maxScore)
		{
			stageSavedVar += num;
			if (scoreboard != null && scoreboard.GetComponent<tk2dTextMesh>() != null)
			{
				scoreboard.GetComponent<tk2dTextMesh>().kerning = true;
				scoreboard.GetComponent<tk2dTextMesh>().text = stageSavedVar.ToString().PadLeft(6, '0');
				scoreboard.GetComponent<tk2dTextMesh>().Commit();
			}
			GameModel.instance.SetStageSavedVar(StageID.Arcade, StageSavedVar.PlaygroundSeasawPartCollect, stageSavedVar);
			if (GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective36).objectiveState == ObjectiveState.Showing && stageSavedVar >= ObjectiveScore)
			{
				GameModel.instance.CompleteObjective(ObjectiveID.Objective36);
			}
		}
	}

	public virtual bool canTurnOnMachine()
	{
		return allowMachine;
	}

	public virtual void disableMachine()
	{
		allowMachine = false;
	}

	public virtual void enableMachine()
	{
		allowMachine = true;
	}

	private IEnumerator runBasketball()
	{
		while (base.gameObject.active)
		{
			yield return new WaitForSeconds(basketballDelaySpawn);
			if (basketball != null && ballGO == null)
			{
				ballGO = Object.Instantiate(basketball, defaultSpawnPos, Quaternion.identity) as GameObject;
				if (ballGO != null)
				{
					ballGO.transform.parent = base.transform;
				}
			}
		}
	}

	public void checkAllMech()
	{
		if (GameModel.instance.GetStageSavedVar(StageID.Arcade, StageSavedVar.PlaygroundTestPylonFlicked) == 1 && GameModel.instance.GetStageSavedVar(StageID.Arcade, StageSavedVar.HallwayWeaponPart) == 1 && GameModel.instance.GetStageSavedVar(StageID.Arcade, StageSavedVar.HallwayLastGoodBundleVersion) == 1 && GameModel.instance.GetStageSavedVar(StageID.Arcade, StageSavedVar.ArcadePinBallMech) == 1 && GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective35).objectiveState == ObjectiveState.Showing)
		{
			GameModel.instance.CompleteObjective(ObjectiveID.Objective35);
		}
	}
}
