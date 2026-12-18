using System.Collections;
using UnityEngine;

public class ArcadeMoleInsertCoinScript : InsertCoinScript
{
	public GameObject mole;

	public Transform[] holes;

	public GameObject createPS;

	public float gameTime = 60f;

	public GameObject screenOn;

	protected bool machineIsOn;

	protected GameObject[] moleGO;

	protected ArcadeStageScript stageScript;

	protected override void Start()
	{
		base.Start();
		moleGO = new GameObject[holes.Length];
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
			if (GameModel.instance.GetStageSavedVar(StageID.Arcade, StageSavedVar.HallwayLastGoodBundleVersion) == 0)
			{
				GameModel.instance.SetStageSavedVar(StageID.Arcade, StageSavedVar.HallwayLastGoodBundleVersion, 1);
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
			screenOn.GetComponent<tk2dSprite>().color = new Color(1f, 1f, 1f, 1f);
		}
		if (holes.Length > 0)
		{
			bool[] used = new bool[holes.Length];
			for (int j = 0; j < holes.Length; j++)
			{
				used[j] = false;
			}
			for (int i = 0; i < holes.Length; i++)
			{
				if (!(mole != null) || !(holes[i] != null))
				{
					continue;
				}
				if (createPS != null)
				{
					PlayScene.instance.InstantiateManagedGO(createPS, holes[i].position, Quaternion.identity);
				}
				moleGO[i] = Object.Instantiate(mole, holes[i].position, Quaternion.identity) as GameObject;
				if (moleGO[i] != null)
				{
					int randomNum;
					do
					{
						randomNum = Random.Range(0, holes.Length);
					}
					while (used[randomNum]);
					moleGO[i].GetComponent<ArcadeMoleStageObjectScript>().initialDelay = 5 * randomNum + 5;
					used[randomNum] = true;
				}
			}
			StartCoroutine(endGame());
		}
		yield return null;
	}

	protected IEnumerator endGame()
	{
		yield return new WaitForSeconds(gameTime);
		GameObject[] array = moleGO;
		foreach (GameObject mole2 in array)
		{
			mole2.GetComponent<ArcadeMoleStageObjectScript>().prepareToDestroy();
		}
		yield return new WaitForSeconds(2f);
		GameObject[] array2 = moleGO;
		foreach (GameObject mole in array2)
		{
			mole.GetComponent<ArcadeMoleStageObjectScript>().endGame();
		}
		yield return new WaitForSeconds(1f);
		machineIsOn = false;
		stageScript = PlayScene.instance.GetCurrentStage().GetComponent<ArcadeStageScript>();
		if (stageScript != null)
		{
			stageScript.enableMachine();
		}
		if (screenOn != null && screenOn.GetComponent<tk2dSprite>() != null)
		{
			screenOn.GetComponent<tk2dSprite>().color = new Color(0f, 0f, 0f, 0f);
		}
		yield return null;
	}
}
