using System.Collections;
using UnityEngine;

public class ArcadePinballInsertCoinScript : InsertCoinScript
{
	public GameObject flippers;

	public GameObject screenOn;

	public float useTime = 30f;

	protected bool machineIsOn;

	protected GameObject pinballGO;

	protected ArcadeStageScript stageScript;

	protected override void Start()
	{
		base.Start();
	}

	protected override void Update()
	{
		base.Update();
	}

	public override void InsertCoinAction()
	{
		stageScript = PlayScene.instance.GetCurrentStage().GetComponent<ArcadeStageScript>();
		if (machineIsOn || !(stageScript != null) || !stageScript.canTurnOnMachine())
		{
			return;
		}
		if (GameModel.instance.HasEnoughCoins(coinChargedAmount))
		{
			machineIsOn = true;
			base.InsertCoinAction();
			stageScript.disableMachine();
			if (GameModel.instance.GetStageSavedVar(StageID.Arcade, StageSavedVar.ArcadePinBallMech) == 0)
			{
				GameModel.instance.SetStageSavedVar(StageID.Arcade, StageSavedVar.ArcadePinBallMech, 1);
			}
			stageScript.checkAllMech();
			StartCoroutine(runGame());
		}
		else
		{
			PlayScene.instance.GetCurrentBoss().PlayNeedCashAction();
		}
	}

	protected IEnumerator runGame()
	{
		if (screenOn != null && screenOn.GetComponent<tk2dSprite>() != null)
		{
			screenOn.GetComponent<tk2dSprite>().color = new Color(0f, 0f, 0f, 0f);
		}
		if (flippers != null)
		{
			GHTool.MoveBy(flippers, new Vector3(0f, 1f, 0f), 1f);
			yield return new WaitForSeconds(useTime);
		}
		StartCoroutine(endGame());
		yield return null;
	}

	protected IEnumerator endGame()
	{
		machineIsOn = false;
		stageScript = PlayScene.instance.GetCurrentStage().GetComponent<ArcadeStageScript>();
		if (stageScript != null)
		{
			stageScript.enableMachine();
		}
		if (flippers != null)
		{
			GHTool.MoveBy(flippers, new Vector3(0f, -1f, 0f), 1f);
			yield return new WaitForSeconds(1f);
		}
		if (screenOn != null && screenOn.GetComponent<tk2dSprite>() != null)
		{
			screenOn.GetComponent<tk2dSprite>().color = new Color(1f, 1f, 1f, 1f);
		}
		yield return null;
	}
}
