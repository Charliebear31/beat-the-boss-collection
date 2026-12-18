using System.Collections;
using UnityEngine;

public class ArcadeHadokenInsertCoinScript : InsertCoinScript
{
	protected bool machineIsOn;

	public GameObject buttons;

	public int numOfHadoken = 10;

	protected int hadokenLeft;

	public GameObject screenOn;

	private ArcadeStageScript stageScript;

	protected override void Start()
	{
		base.Start();
	}

	protected override void Update()
	{
		base.Update();
		if (hadokenLeft <= 0)
		{
			StartCoroutine(endGame());
		}
	}

	public override void InsertCoinAction()
	{
		if (machineIsOn)
		{
			return;
		}
		if (GameModel.instance.HasEnoughCoins(coinChargedAmount))
		{
			base.InsertCoinAction();
			machineIsOn = true;
			stageScript = PlayScene.instance.GetCurrentStage().GetComponent<ArcadeStageScript>();
			if (GameModel.instance.GetStageSavedVar(StageID.Arcade, StageSavedVar.PlaygroundTestPylonFlicked) == 0)
			{
				GameModel.instance.SetStageSavedVar(StageID.Arcade, StageSavedVar.PlaygroundTestPylonFlicked, 1);
			}
			stageScript.checkAllMech();
			StartCoroutine(runGame());
		}
		else
		{
			PlayScene.instance.GetCurrentBoss().PlayNeedCashAction();
		}
	}

	public virtual int getHadokenLeft()
	{
		return hadokenLeft;
	}

	public virtual void useHadoken()
	{
		hadokenLeft--;
	}

	protected IEnumerator runGame()
	{
		hadokenLeft = numOfHadoken;
		if (screenOn != null && screenOn.GetComponent<tk2dSprite>() != null)
		{
			screenOn.GetComponent<tk2dSprite>().color = new Color(1f, 1f, 1f, 1f);
		}
		if (buttons != null && buttons.GetComponent<StageObjectScript>() != null)
		{
			buttons.GetComponent<StageObjectScript>().canClick = true;
			buttons.collider.enabled = true;
		}
		yield return null;
	}

	protected IEnumerator endGame()
	{
		machineIsOn = false;
		if (screenOn != null && screenOn.GetComponent<tk2dSprite>() != null)
		{
			screenOn.GetComponent<tk2dSprite>().color = new Color(0f, 0f, 0f, 0f);
		}
		if (buttons != null)
		{
			buttons.collider.enabled = false;
		}
		yield return null;
	}
}
