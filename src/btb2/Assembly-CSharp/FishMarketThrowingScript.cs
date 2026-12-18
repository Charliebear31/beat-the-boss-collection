using System;
using System.Collections;
using UnityEngine;

public class FishMarketThrowingScript : StageObjectScript
{
	protected enum Mode
	{
		Ready,
		Attacking,
		Clicked,
		Hit,
		Idle
	}

	public GameObject weaponObj;

	public float timeToAttack = 2f;

	public float timeToHit = 1f;

	public GameObject screenCrack;

	public AudioClip ScreenBreakSound;

	protected Mode mode;

	protected BossScript boss;

	protected FishMarketStageScript stage;

	protected float hitTimer;

	protected float scaleDifference;

	protected bool bossIsDead;

	protected float cameraDist;

	protected Transform cameraT;

	protected float cameraRatio = 1f;

	protected float differenceX;

	protected float differenceY;

	protected override void Start()
	{
		base.Start();
		stage = GameObject.Find("StageFishMarket").GetComponent<FishMarketStageScript>();
		cameraDist = PlayScene.instance.mainCamera.nearClipPlane;
		cameraT = PlayScene.instance.mainCamera.transform;
		cameraRatio = PlayScene.instance.mainCamera.aspect;
		boss = PlayScene.instance.GetBoss();
		BossScript.bossDeathDelegate = (BossScript.BossDeathDelegate)Delegate.Combine(BossScript.bossDeathDelegate, new BossScript.BossDeathDelegate(bossDeathHandler));
		BossScript.bossWokeUpDelegate = (BossScript.BossWokeUpDelegate)Delegate.Combine(BossScript.bossWokeUpDelegate, new BossScript.BossWokeUpDelegate(bossWokeUpHandler));
		scaleDifference = 1f - base.transform.localScale.x;
		StartCoroutine(attack());
	}

	protected void bossDeathHandler(bool iIsDramaticKill, BossID iBossID, WeaponID iWeaponID, BodyPart iBodyPart)
	{
		bossIsDead = true;
	}

	protected void bossWokeUpHandler(BossID iBossID)
	{
		bossIsDead = false;
	}

	protected override void Update()
	{
		base.Update();
		float deltaTime = Time.deltaTime;
		if (mode == Mode.Ready)
		{
			base.transform.Rotate(Vector3.forward * 360f * deltaTime);
		}
		else if (mode == Mode.Hit)
		{
			StartCoroutine(PlayerHit());
			mode = Mode.Idle;
		}
		else if (mode == Mode.Attacking)
		{
			base.transform.Rotate(Vector3.forward * 360f * deltaTime);
			hitTimer += deltaTime;
			base.transform.parent = null;
			base.transform.position -= new Vector3(differenceX * deltaTime, differenceY * deltaTime, 0f);
			base.transform.localScale += new Vector3(scaleDifference / timeToHit * deltaTime, scaleDifference / timeToHit * deltaTime, 0f);
			if (hitTimer >= timeToHit)
			{
				mode = Mode.Hit;
				hitTimer = 0f;
			}
		}
	}

	protected override void ClickAction(Vector3 iBeganPos, Vector3 iCurrentPos)
	{
		if (mode != Mode.Attacking)
		{
			return;
		}
		base.ClickAction(iBeganPos, iCurrentPos);
		mode = Mode.Clicked;
		if (weaponObj != null)
		{
			UnityEngine.Object.Instantiate(weaponObj, base.transform.position, Quaternion.identity);
		}
		UnityEngine.Object.Destroy(base.gameObject);
		if (stage.hitBackToBack)
		{
			if (GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective18).objectiveState == ObjectiveState.Showing)
			{
				GameModel.instance.CompleteObjective(ObjectiveID.Objective18);
			}
			return;
		}
		if (GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective16).objectiveState == ObjectiveState.Showing)
		{
			if (GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective18).objectiveState == ObjectiveState.Locked)
			{
				GameModel.instance.UnlockObjective(ObjectiveID.Objective18);
			}
			GameModel.instance.CompleteObjective(ObjectiveID.Objective16);
		}
		stage.SetHitTrue();
	}

	protected IEnumerator PlayerHit()
	{
		base.transform.parent = PlayScene.instance.GetCurrentStage().transform;
		if (boss != null)
		{
			boss.PlayLaughLongAction();
		}
		GameObject crack = null;
		if (screenCrack != null)
		{
			crack = UnityEngine.Object.Instantiate(screenCrack, new Vector3(base.transform.position.x, base.transform.position.y, cameraDist), Quaternion.identity) as GameObject;
		}
		if (crack != null)
		{
			crack.transform.parent = cameraT;
			crack.transform.Rotate(Vector3.forward * UnityEngine.Random.Range(0f, 360f));
		}
		PlayScene.instance.mainCameraScript.shakeCamera(0.3f, 0.03f);
		float coinsToRemove = 0f;
		if (GameModel.instance.playerInfo.coins >= 5f)
		{
			coinsToRemove = UnityEngine.Random.Range(5, 11);
		}
		else if (GameModel.instance.playerInfo.coins > 0f)
		{
			coinsToRemove = GameModel.instance.playerInfo.coins;
		}
		if (coinsToRemove > 0f)
		{
			PlayScene.instance.DropCoinsOnGround(coinsToRemove, GameModel.instance.GetMenuCoinPositionInPlayScene());
			GameModel.instance.SpendCoins(coinsToRemove);
		}
		if (ScreenBreakSound != null)
		{
			GHTool.PlaySound(ScreenBreakSound, base.transform.position);
		}
		base.collider.enabled = false;
		yield return new WaitForSeconds(2f);
		base.gameObject.AddComponent<Rigidbody>();
		yield return new WaitForSeconds(2f);
		UnityEngine.Object.Destroy(base.gameObject);
	}

	protected IEnumerator attack()
	{
		if (boss != null)
		{
			boss.SetBossExpression(BossExpression.Angry, iForceExpressionChange: false, timeToAttack + timeToHit);
		}
		yield return new WaitForSeconds(timeToAttack);
		while (boss != null && (boss.isPlayingAction || bossIsDead))
		{
			yield return new WaitForSeconds(1f);
		}
		if (mode == Mode.Ready)
		{
			differenceX = (cameraRatio * UnityEngine.Random.Range(-0.8f, 0.8f) + base.transform.position.x) / timeToHit;
			differenceY = (UnityEngine.Random.Range(-0.8f, 0.8f) + base.transform.position.y) / timeToHit;
			mode = Mode.Attacking;
			if (boss != null && base.transform.parent == PlayScene.instance.GetBossLeftHandTransform())
			{
				boss.PlayWaveHandAction(iIsLeftHand: true);
			}
			else if (boss != null)
			{
				boss.PlayWaveHandAction(iIsLeftHand: false);
			}
		}
	}
}
