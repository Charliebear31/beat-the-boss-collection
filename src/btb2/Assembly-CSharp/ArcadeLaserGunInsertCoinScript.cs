using System.Collections;
using UnityEngine;

public class ArcadeLaserGunInsertCoinScript : InsertCoinScript
{
	protected bool machineIsOn;

	public GameObject laserGun;

	public GameObject screenOn;

	public float useTime = 30f;

	private ArcadeStageScript stageScript;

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
		if (machineIsOn)
		{
			return;
		}
		if (GameModel.instance.HasEnoughCoins(coinChargedAmount))
		{
			base.InsertCoinAction();
			machineIsOn = true;
			stageScript = PlayScene.instance.GetCurrentStage().GetComponent<ArcadeStageScript>();
			if (GameModel.instance.GetStageSavedVar(StageID.Arcade, StageSavedVar.HallwayWeaponPart) == 0)
			{
				GameModel.instance.SetStageSavedVar(StageID.Arcade, StageSavedVar.HallwayWeaponPart, 1);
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
		if (laserGun != null && laserGun.GetComponent<StageObjectScript>() != null)
		{
			laserGun.GetComponent<StageObjectScript>().canClick = true;
			laserGun.collider.enabled = true;
		}
		yield return new WaitForSeconds(useTime);
		StartCoroutine(endGame());
		yield return null;
	}

	protected IEnumerator endGame()
	{
		machineIsOn = false;
		if (laserGun != null)
		{
			laserGun.collider.enabled = false;
			ArcadeLaserGunStageObjectScript gunScript = laserGun.GetComponent<ArcadeLaserGunStageObjectScript>();
			while (gunScript != null && gunScript.checkFiring())
			{
				yield return new WaitForSeconds(0.5f);
			}
		}
		if (screenOn != null && screenOn.GetComponent<tk2dSprite>() != null)
		{
			screenOn.GetComponent<tk2dSprite>().color = new Color(0f, 0f, 0f, 0f);
		}
		yield return null;
	}
}
