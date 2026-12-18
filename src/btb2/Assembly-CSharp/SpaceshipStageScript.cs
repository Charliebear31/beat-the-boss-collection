using System;
using System.Collections;
using UnityEngine;

public class SpaceshipStageScript : StageScript
{
	public GameObject BackgroundSpace;

	private Vector3 STAGE_POS = new Vector3(0f, -0.33f, 0f);

	protected override void Start()
	{
		BossHandler.spawnBossDelegate = (BossHandler.SpawnBossDelegate)Delegate.Combine(BossHandler.spawnBossDelegate, new BossHandler.SpawnBossDelegate(SpawnBossHandler));
		base.Start();
		if (GameModel.screenRatio == ScreenRatio.iPad)
		{
			base.gameObject.transform.localPosition = STAGE_POS;
		}
		StartCoroutine(rotateSpaceBackground());
		StartCoroutine(DelayedStart());
	}

	protected void OnDestroy()
	{
		BossHandler.spawnBossDelegate = (BossHandler.SpawnBossDelegate)Delegate.Remove(BossHandler.spawnBossDelegate, new BossHandler.SpawnBossDelegate(SpawnBossHandler));
		PlaySceneController.SetGravity(9.8f);
		BossScript.SetBossStandable(canStand: true);
	}

	protected void SpawnBossHandler(BossID iBossID)
	{
		StartCoroutine(DelayedStart());
	}

	protected IEnumerator DelayedStart()
	{
		yield return new WaitForSeconds(0.1f);
		PlaySceneController.SetGravity(0f);
		BossScript.SetBossStandable(canStand: false);
		BossScript boss = PlayScene.instance.GetBoss();
		if (boss != null && boss.head != null)
		{
			boss.head.rigidbody.AddForce(0f, -100f, 0f);
		}
	}

	private IEnumerator rotateSpaceBackground()
	{
		while (base.gameObject.activeSelf && BackgroundSpace != null)
		{
			GHTool.RotateBy(BackgroundSpace, new Vector3(0f, 0f, 30f), 60f);
			yield return new WaitForSeconds(60f);
		}
	}
}
